using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Multi-layer vector &amp; optical-glass painter for <see cref="OrbitMenu"/> on AwAUI's <see cref="DrawingSurface"/>:
/// 1. Symmetric expanding arc track (<c>OrbitMenuTrack</c>)
/// 2. Arc-gliding selection lens (<c>OrbitMenuLens</c>) with danger OKLab tint &amp; Gaussian magnet pull
/// 3. Morphing center trigger (<c>OrbitMenuTrigger</c> + 3-line <c>OrbitMenuGlyph</c>) with frosted glass when open
/// 4. Swirling spring-deployed satellite action nodes (<c>OrbitMenuAction</c>) with launch blur, magnetic growth &amp; lens handoff
/// 5. Frosted-glass label pill (<c>OrbitMenuPill</c>) with springing width, BlurSwap text transition, and confirmation check
/// </summary>
internal static class OrbitMenuPainter
{
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly Stroke s_hairlineStroke = new(1f);
    private static readonly Stroke s_focusRingStroke = new((float)OrbitMenuGeometry.TriggerFocusRingThickness);
    private static readonly ConcurrentDictionary<SvgDocument, SvgDocument> s_actionGlyphCache = new();
    private static readonly ConcurrentDictionary<int, Filter> s_blurFilterCache = new();
    private static readonly Filter s_glassBackdropFilter = new(
        FilterOperation.Blur(10.8f), // ~18px CSS backdrop blur (sigma ≈ r * 0.577 + 0.5)
        FilterOperation.Saturate(1.6f));

    // Shadows matching ArcDesignTokens.ShadowRaised
    private static readonly BoxShadow s_raisedLight1 = new(0f, 6f, 18f, 0f, Color.FromRgba(0, 0, 0, 20));
    private static readonly BoxShadow s_raisedLight2 = new(0f, 1f, 3f, 0f, Color.FromRgba(0, 0, 0, 12));
    private static readonly BoxShadow s_raisedDark1 = new(0f, 8f, 22f, 0f, Color.FromRgba(0, 0, 0, 72));
    private static readonly BoxShadow s_raisedDark2 = new(0f, 2f, 6f, 0f, Color.FromRgba(0, 0, 0, 40));

    public static void Paint(
        DrawingContext dc,
        TextEngine? textEngine,
        Point center,
        double radius,
        double directionDegrees,
        double spreadDegrees,
        IReadOnlyList<OrbitActionSlot> slots,
        double trackProgress,
        double lensAngle,
        double lensPresence,
        double lensDangerBlend,
        double lensScale,
        Point lensOffset,
        double lensOpacity,
        double triggerScale,
        double triggerOpenBlend,
        double triggerHoverBlend,
        bool triggerDisabled,
        bool showTriggerFocusRing,
        OrbitGlyphMorph glyph,
        OrbitPillState pill,
        ArcMotionLevel motionLevel,
        ArcDesignTokens tokens)
    {
        bool fullMotion = motionLevel == ArcMotionLevel.Full;
        bool isDark = tokens.IsDark;

        // Layer 1: Track arc (drawn under trigger and actions)
        PaintTrack(dc, center, radius, directionDegrees, OrbitMenuGeometry.TrackHalfSweep(slots.Count, spreadDegrees), trackProgress, tokens);

        // Layer 2: Gliding selection lens (under actions, above track)
        PaintLens(dc, center, lensOffset, lensScale, lensOpacity, lensDangerBlend, isDark, tokens);

        // Layer 3: Center trigger (solid inverse when closed, frosted glass when open)
        PaintTrigger(dc, center, triggerScale, triggerOpenBlend, triggerHoverBlend, triggerDisabled, showTriggerFocusRing, glyph, isDark, tokens);

        // Layer 4: Satellite action nodes (untargeted first, targeted on top so magnified node never clips behind neighbors)
        int targetedIdx = -1;
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i].IsTargeted)
            {
                targetedIdx = i;
                continue;
            }
            PaintAction(dc, center, slots[i], fullMotion, triggerDisabled, isDark, tokens);
        }
        if (targetedIdx >= 0 && targetedIdx < slots.Count)
        {
            PaintAction(dc, center, slots[targetedIdx], fullMotion, triggerDisabled, isDark, tokens);
        }

        // Layer 5: Glass label pill (on top of everything)
        PaintPill(dc, textEngine, center, radius, directionDegrees, pill, motionLevel, isDark, tokens);
    }

    private static void PaintTrack(
        DrawingContext dc,
        Point center,
        double radius,
        double directionDegrees,
        double halfSweepDegrees,
        double progress,
        ArcDesignTokens tokens)
    {
        double clamped = Math.Clamp(progress, 0.0, 1.0);
        if (clamped <= 0.002 || radius <= 1.0 || Math.Abs(halfSweepDegrees) < 1e-3)
        {
            return;
        }
        float alpha = (float)Math.Min(1.0, 1.6 * clamped);
        Color strokeColor = ArcSpecialParts.WithAlpha(tokens.BorderStrong, tokens.BorderStrong.A * alpha);
        var stroke = new Stroke((float)OrbitMenuGeometry.TrackThickness, StrokeCap.Round, StrokeJoin.Round);
        double dirRad = directionDegrees * (Math.PI / 180.0);

        for (int side = -1; side <= 1; side += 2)
        {
            double sweepRad = halfSweepDegrees * side * clamped * (Math.PI / 180.0);
            if (Math.Abs(sweepRad) < 1e-4) continue;
            var path = ArcSpecialParts.BuildArcPath(center.X, center.Y, (float)radius, dirRad, sweepRad, segments: 56);
            dc.StrokePath(path, strokeColor, stroke);
        }
    }

    private static void PaintLens(
        DrawingContext dc,
        Point center,
        Point lensOffset,
        double scale,
        double opacity,
        double dangerBlend,
        bool isDark,
        ArcDesignTokens tokens)
    {
        float alpha = (float)Math.Clamp(opacity, 0.0, 1.0);
        if (alpha <= 0.01f || scale <= 0.02)
        {
            return;
        }

        float r = (float)(OrbitMenuGeometry.ActionSize * 0.5 * scale);
        if (r <= 0.5f)
        {
            return;
        }

        float cx = center.X + lensOffset.X;
        float cy = center.Y + lensOffset.Y;
        var rect = new Rect(cx - r, cy - r, r * 2f, r * 2f);
        var shape = new RoundRect(rect, r);

        DrawRaisedShadow(dc, in shape, isDark, alpha);

        Color neutralFill = tokens.Foreground;
        Color dangerFill = Oklch.MixOklab(tokens.SurfaceRaised, tokens.Danger, 0.14);
        Color fill = dangerBlend <= 0.001
            ? neutralFill
            : dangerBlend >= 0.999
                ? dangerFill
                : Oklch.MixOklab(neutralFill, dangerFill, dangerBlend);

        dc.FillRoundRect(shape, ArcSpecialParts.WithAlpha(fill, fill.A * alpha));
    }

    private static void PaintTrigger(
        DrawingContext dc,
        Point center,
        double scale,
        double openBlend,
        double hoverBlend,
        bool disabled,
        bool showFocusRing,
        OrbitGlyphMorph glyph,
        bool isDark,
        ArcDesignTokens tokens)
    {
        float baseR = (float)(OrbitMenuGeometry.TriggerSize * 0.5);
        float r = baseR * (float)Math.Max(0.1, scale);
        float opacity = disabled ? 0.45f : 1f;

        if (showFocusRing && !disabled)
        {
            float ringR = r + (float)(OrbitMenuGeometry.TriggerFocusRingOffset + OrbitMenuGeometry.TriggerFocusRingThickness * 0.5);
            dc.StrokePath(
                VectorPath.FromEllipse(new Rect(center.X - ringR, center.Y - ringR, ringR * 2f, ringR * 2f)),
                tokens.FocusRing,
                s_focusRingStroke);
        }

        var rect = new Rect(center.X - r, center.Y - r, r * 2f, r * 2f);
        var shape = new RoundRect(rect, r);

        bool pushedOpacity = opacity < 0.999f;
        if (pushedOpacity)
        {
            dc.PushLayer(new LayerOptions(opacity, BlendMode.SrcOver, rect.Inflate(24f)));
        }

        // Raised shadow under trigger
        DrawRaisedShadow(dc, in shape, isDark, 1f);

        // Real frosted-glass backdrop when open (blended smoothly with openBlend)
        float glassWeight = (float)Math.Clamp(openBlend, 0.0, 1.0);
        if (glassWeight > 0.02f)
        {
            dc.DrawBackdrop(shape, s_glassBackdropFilter, glassWeight);
        }

        // Closed fill: Foreground (mixed 14% toward Background on hover)
        // Open fill: frosted translucent SurfaceRaised (α 0.78 over real backdrop blur, matching Arc's 0.76 + blur(18px) saturate(1.6))
        Color closedRest = tokens.Foreground;
        Color closedHover = Oklch.MixOklab(tokens.Foreground, tokens.Background, 0.14);
        Color closedFill = hoverBlend > 0.001
            ? Oklch.MixOklab(closedRest, closedHover, Math.Clamp(hoverBlend, 0.0, 1.0))
            : closedRest;
        Color openGlassFill = Oklch.WithAlpha(tokens.SurfaceRaised, isDark ? 0.76 : 0.78);
        Color fill = glassWeight <= 0.001f
            ? closedFill
            : glassWeight >= 0.999f
                ? openGlassFill
                : Oklch.MixOklab(closedFill, openGlassFill, glassWeight);

        dc.FillRoundRect(shape, fill);

        // Subtle glass specular glaze when open
        if (glassWeight > 0.02f)
        {
            dc.Save();
            dc.ClipRoundRect(shape);
            Color white = new(1f, 1f, 1f, 1f);
            var glaze = new LinearGradientBrush(
                new Point(center.X, rect.Top),
                new Point(center.X, rect.Top + rect.Height * 0.58f),
                [
                    new GradientStop(0f, ArcSpecialParts.WithAlpha(white, (isDark ? 0.12f : 0.42f) * glassWeight)),
                    new GradientStop(1f, ArcSpecialParts.WithAlpha(white, 0f)),
                ]);
            dc.FillRect(new Rect(rect.Left, rect.Top, rect.Width, rect.Height * 0.58f), new Paint(glaze));
            dc.Restore();

            // Hairline border on open glass trigger
            Color glassEdge = Oklch.WithAlpha(tokens.BorderStrong, 0.55 * glassWeight);
            var inner = new RoundRect(rect.Inflate(-0.5f), MathF.Max(0f, r - 0.5f));
            dc.StrokeRoundRect(inner, glassEdge, s_hairlineStroke);
        }

        // Morphing 3-line glyph (Background ink when closed, Foreground ink when open)
        Color glyphColor = glassWeight <= 0.001f
            ? tokens.Background
            : glassWeight >= 0.999f
                ? tokens.Foreground
                : Oklch.MixOklab(tokens.Background, tokens.Foreground, glassWeight);

        PaintTriggerGlyph(dc, center, OrbitMenuGeometry.TriggerGlyphSize * scale, glyph, glyphColor);

        if (pushedOpacity)
        {
            dc.PopLayer();
        }
    }

    private static void PaintTriggerGlyph(
        DrawingContext dc,
        Point center,
        double size,
        OrbitGlyphMorph glyph,
        Color color)
    {
        if (size <= 1.0)
        {
            return;
        }
        ReadOnlySpan<double> v = glyph.CurrentValues;
        float scale = (float)(size / 24.0);
        float strokeWidth = (float)Math.Max(0.5, v[12]);
        float rotRad = (float)(v[13] * (Math.PI / 180.0));
        var stroke = new Stroke(strokeWidth, StrokeCap.Round, StrokeJoin.Round);

        dc.Save();
        // Transform from 24×24 glyph grid (centered at 12,12) to trigger center
        var m = Matrix3x2.CreateTranslation(-12f, -12f)
            * Matrix3x2.CreateRotation(rotRad)
            * Matrix3x2.CreateScale(scale, scale)
            * Matrix3x2.CreateTranslation(center.X, center.Y);
        dc.Transform(m);

        for (int line = 0; line < 3; line++)
        {
            int o = line * 4;
            dc.DrawLine(
                new Point((float)v[o], (float)v[o + 1]),
                new Point((float)v[o + 2], (float)v[o + 3]),
                color,
                stroke);
        }

        dc.Restore();
    }

    private static void PaintAction(
        DrawingContext dc,
        Point center,
        OrbitActionSlot slot,
        bool fullMotion,
        bool menuDisabled,
        bool isDark,
        ArcDesignTokens tokens)
    {
        if (!slot.IsShown)
        {
            return;
        }
        float fade = (float)Math.Clamp(slot.Fade.Value, 0.0, 1.0);
        if (fade <= 0.005f)
        {
            return;
        }

        bool enabled = slot.Action.IsEnabled && !menuDisabled;
        float effectiveOpacity = enabled ? fade : fade * 0.45f;
        float radius = (float)(OrbitMenuGeometry.ActionSize * 0.5 * Math.Max(0.05, slot.VisualScale));
        float cx = center.X + slot.VisualOffset.X;
        float cy = center.Y + slot.VisualOffset.Y;
        var rect = new Rect(cx - radius, cy - radius, radius * 2f, radius * 2f);
        var shape = new RoundRect(rect, radius);

        float blur = fullMotion ? (float)slot.LaunchBlur : 0f;
        bool useFilterLayer = blur > 0.08f;
        bool useOpacityLayer = !useFilterLayer && effectiveOpacity < 0.999f;

        if (useFilterLayer)
        {
            dc.PushLayer(new LayerOptions(effectiveOpacity, BlendMode.SrcOver, rect.Inflate(12f), GetBlurFilter(blur)));
        }
        else if (useOpacityLayer)
        {
            dc.PushLayer(new LayerOptions(effectiveOpacity, BlendMode.SrcOver, rect.Inflate(24f)));
        }

        double targetBlend = Math.Clamp(slot.TargetBlend.Value, 0.0, 1.0);
        float faceWeight = (float)(1.0 - targetBlend);
        if (faceWeight > 0.01f)
        {
            // Untargeted shadow drops immediately when targeted (matching TKCode.Arc: lens brings its own shadow)
            if (!slot.IsTargeted)
            {
                DrawRaisedShadow(dc, in shape, isDark, faceWeight);
            }

            Color faceFill = Oklch.WithAlpha(tokens.SurfaceRaised, 0.94 * faceWeight);
            Color faceEdge = Oklch.WithAlpha(tokens.BorderStrong, 0.55 * faceWeight);
            dc.FillRoundRect(shape, faceFill);
            var inner = new RoundRect(rect.Inflate(-0.5f), MathF.Max(0f, radius - 0.5f));
            dc.StrokeRoundRect(inner, faceEdge, s_hairlineStroke);
        }

        // Action glyph (20px scaled by action scale & icon launch scale, 1.75px stroke)
        if (slot.Action.Glyph is { } glyphDoc && slot.IconOpacity > 0.01)
        {
            bool isDanger = slot.Action.Tone == OrbitMenuActionTone.Danger;
            Color ink;
            if (isDanger)
            {
                ink = tokens.Danger;
            }
            else if (targetBlend <= 0.001)
            {
                ink = tokens.Foreground;
            }
            else if (targetBlend >= 0.999)
            {
                ink = tokens.Background;
            }
            else
            {
                ink = Oklch.MixOklab(tokens.Foreground, tokens.Background, targetBlend);
            }

            double glyphSize = OrbitMenuGeometry.ActionGlyphSize * slot.VisualScale * slot.IconScale;
            DrawStrokedActionGlyph(dc, glyphDoc, new Point(cx, cy), glyphSize, ink, slot.IconOpacity);
        }

        if (useFilterLayer || useOpacityLayer)
        {
            dc.PopLayer();
        }
    }

    private static void PaintPill(
        DrawingContext dc,
        TextEngine? textEngine,
        Point center,
        double radius,
        double directionDegrees,
        OrbitPillState pill,
        ArcMotionLevel motionLevel,
        bool isDark,
        ArcDesignTokens tokens)
    {
        float fade = (float)Math.Clamp(pill.FadeValue, 0.0, 1.0);
        if (fade <= 0.01f || string.IsNullOrEmpty(pill.Text))
        {
            return;
        }

        bool fullMotion = motionLevel == ArcMotionLevel.Full;
        EnsurePillLayouts(pill, textEngine, tokens.Foreground);

        double desiredWidth = MeasurePillWidth(pill.CurrentLayout, pill.Text, pill.IsDone);
        pill.UpdateMeasuredWidth(desiredWidth, fullMotion);

        double pillW = Math.Max(32.0, pill.Width.Value);
        double pillH = OrbitMenuGeometry.PillHeight;

        double heading = directionDegrees * (Math.PI / 180.0);
        double triggerR = OrbitMenuGeometry.TriggerSize * 0.5;
        double actionR = OrbitMenuGeometry.ActionSize * 0.5;
        Point anchor = OrbitMenuGeometry.ComputePillAnchor(
            heading,
            pillW,
            pillH,
            near: triggerR + OrbitMenuGeometry.PillGap,
            arcInner: radius - actionR - OrbitMenuGeometry.PillGap,
            arcOuter: radius + actionR + OrbitMenuGeometry.PillGap);

        double presence = pill.PresenceValue;
        double scale = fullMotion ? OrbitMenuGeometry.PillEnterScale + (1.0 - OrbitMenuGeometry.PillEnterScale) * presence : 1.0;
        double riseY = fullMotion ? OrbitMenuGeometry.PillEnterOffsetY * (1.0 - presence) : 0.0;
        double pillBlur = fullMotion ? OrbitMenuGeometry.LaunchBlur * Math.Clamp(1.0 - fade, 0.0, 1.0) : 0.0;

        float cx = center.X + anchor.X;
        float cy = center.Y + anchor.Y + (float)riseY;
        float scaledW = (float)(pillW * scale);
        float scaledH = (float)(pillH * scale);
        var rect = new Rect(cx - scaledW * 0.5f, cy - scaledH * 0.5f, scaledW, scaledH);
        float cornerR = scaledH * 0.5f;
        var shape = new RoundRect(rect, cornerR);

        bool useBlurLayer = pillBlur > 0.08;
        bool useOpacityLayer = !useBlurLayer && fade < 0.999f;

        if (useBlurLayer)
        {
            dc.PushLayer(new LayerOptions(fade, BlendMode.SrcOver, rect.Inflate(16f), GetBlurFilter((float)pillBlur)));
        }
        else if (useOpacityLayer)
        {
            dc.PushLayer(new LayerOptions(fade, BlendMode.SrcOver, rect.Inflate(24f)));
        }

        // Raised shadow + real frosted-glass backdrop + glass fill + subtle glaze + hairline border
        DrawRaisedShadow(dc, in shape, isDark, 1f);
        dc.DrawBackdrop(shape, s_glassBackdropFilter, 1f);

        Color glassFill = Oklch.WithAlpha(tokens.SurfaceRaised, isDark ? 0.78 : 0.80);
        dc.FillRoundRect(shape, glassFill);

        dc.Save();
        dc.ClipRoundRect(shape);

        // Subtle glass highlight across top half
        Color white = new(1f, 1f, 1f, 1f);
        var glaze = new LinearGradientBrush(
            new Point(cx, rect.Top),
            new Point(cx, rect.Top + rect.Height * 0.55f),
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(white, isDark ? 0.10f : 0.36f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(white, 0f)),
            ]);
        dc.FillRect(new Rect(rect.Left, rect.Top, rect.Width, rect.Height * 0.55f), new Paint(glaze));

        // Content scaled around pill center
        dc.Save();
        if (Math.Abs(scale - 1.0) > 1e-4)
        {
            dc.Transform(Matrix3x2.CreateScale((float)scale, (float)scale) * Matrix3x2.CreateTranslation(cx, cy));
        }
        else
        {
            dc.Translate(cx, cy);
        }

        double swapT = Math.Clamp(pill.SwapProgress, 0.0, 1.0);
        if (swapT < 0.999 && !string.IsNullOrEmpty(pill.PreviousText))
        {
            // Outgoing row: slides up 5.6px + blurs 2px (Full) or crossfades (Reduced)
            float outAlpha = (float)(1.0 - swapT);
            float outShiftY = fullMotion ? (float)(-OrbitMenuGeometry.PillTextSwapShiftY * swapT) : 0f;
            float outBlur = fullMotion ? (float)(OrbitMenuGeometry.PillTextSwapBlur * swapT) : 0f;
            PaintPillRow(dc, pill.PreviousLayout, pill.PreviousDone, outShiftY, outAlpha, outBlur, tokens);

            // Incoming row: rises from +5.6px + de-blurs from 2px
            float inAlpha = (float)swapT;
            float inShiftY = fullMotion ? (float)(OrbitMenuGeometry.PillTextSwapShiftY * (1.0 - swapT)) : 0f;
            float inBlur = fullMotion ? (float)(OrbitMenuGeometry.PillTextSwapBlur * (1.0 - swapT)) : 0f;
            PaintPillRow(dc, pill.CurrentLayout, pill.IsDone, inShiftY, inAlpha, inBlur, tokens);
        }
        else
        {
            PaintPillRow(dc, pill.CurrentLayout, pill.IsDone, 0f, 1f, 0f, tokens);
        }

        dc.Restore(); // scale/translate
        dc.Restore(); // clip

        // 1px glass edge
        Color glassEdge = Oklch.WithAlpha(tokens.BorderStrong, 0.55);
        var inner = new RoundRect(rect.Inflate(-0.5f), MathF.Max(0f, cornerR - 0.5f));
        dc.StrokeRoundRect(inner, glassEdge, s_hairlineStroke);

        if (useBlurLayer || useOpacityLayer)
        {
            dc.PopLayer();
        }
    }

    private static void PaintPillRow(
        DrawingContext dc,
        TextLayout? layout,
        bool done,
        float offsetY,
        float alpha,
        float blurPx,
        ArcDesignTokens tokens)
    {
        if (layout is null || alpha <= 0.01f)
        {
            return;
        }

        double checkSize = done ? OrbitMenuGeometry.PillGlyphSize : 0.0;
        double spacing = done ? OrbitMenuGeometry.PillSpacing : 0.0;
        double contentW = checkSize + spacing + layout.Width;
        float startX = (float)(-contentW * 0.5);

        bool useFilter = blurPx > 0.08f;
        if (useFilter)
        {
            var rowBounds = new Rect(startX - 8f, -16f + offsetY, (float)contentW + 16f, 32f);
            dc.PushLayer(new LayerOptions(alpha, BlendMode.SrcOver, rowBounds, GetBlurFilter(blurPx)));
        }

        float effectiveAlpha = useFilter ? 1f : alpha;
        float textX = startX;

        if (done)
        {
            // Draw crisp 15px confirmation check mark (stroke 2.25, Success color)
            Color checkColor = ArcSpecialParts.WithAlpha(tokens.Success, tokens.Success.A * effectiveAlpha);
            float checkCx = startX + (float)(checkSize * 0.5);
            float checkCy = offsetY;
            DrawCheckGlyph(dc, new Point(checkCx, checkCy), (float)checkSize, checkColor);
            textX += (float)(checkSize + spacing);
        }

        float textY = offsetY - layout.Height * 0.5f;
        Color ink = ArcSpecialParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * effectiveAlpha);
        layout.Paint(dc, new Point(textX, textY), new Paint(ink));

        if (useFilter)
        {
            dc.PopLayer();
        }
    }

    private static void DrawCheckGlyph(DrawingContext dc, Point center, float size, Color color)
    {
        // Matches Lucide Check ("M20 6 9 17l-5-5") on a 24×24 grid with 2.25px round-cap stroke.
        float s = size / 24f;
        var stroke = new Stroke((float)OrbitMenuGeometry.PillCheckThickness, StrokeCap.Round, StrokeJoin.Round);
        dc.Save();
        dc.Transform(
            Matrix3x2.CreateTranslation(-12f, -12f)
            * Matrix3x2.CreateScale(s, s)
            * Matrix3x2.CreateTranslation(center.X, center.Y));
        var pb = new PathBuilder();
        pb.MoveTo(20f, 6f);
        pb.LineTo(9f, 17f);
        pb.LineTo(4f, 12f);
        dc.StrokePath(pb.ToPath(), color, stroke);
        dc.Restore();
    }

    private static void EnsurePillLayouts(OrbitPillState pill, TextEngine? engine, Color color)
    {
        if (engine is null)
        {
            return;
        }
        bool engineChanged = !ReferenceEquals(pill.CachedEngine, engine);
        if (engineChanged)
        {
            pill.CachedEngine = engine;
            pill.CachedCurrentText = null;
            pill.CachedPreviousText = null;
            pill.CurrentLayout = null;
            pill.PreviousLayout = null;
        }

        if (!string.Equals(pill.CachedCurrentText, pill.Text, StringComparison.Ordinal))
        {
            pill.CachedCurrentText = pill.Text;
            pill.CurrentLayout = string.IsNullOrEmpty(pill.Text) ? null : CreatePillTextLayout(engine, pill.Text, color);
        }

        if (!string.Equals(pill.CachedPreviousText, pill.PreviousText, StringComparison.Ordinal))
        {
            pill.CachedPreviousText = pill.PreviousText;
            pill.PreviousLayout = string.IsNullOrEmpty(pill.PreviousText) ? null : CreatePillTextLayout(engine, pill.PreviousText, color);
        }
    }

    private static TextLayout CreatePillTextLayout(TextEngine engine, string text, Color color)
    {
        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = 14f, // ArcDesignTokenKind.TypeSM
            FontWeight = FontWeight.Medium,
            Color = color,
        };
        return engine.CreateLayout(
            text,
            new ParagraphStyle
            {
                TextStyle = style,
                MaxLines = 1,
                WhiteSpace = WhiteSpace.NoWrap,
            },
            float.PositiveInfinity);
    }

    public static double MeasurePillWidth(TextLayout? layout, string? text, bool done)
    {
        double textW = layout is not null
            ? layout.Width
            : (string.IsNullOrEmpty(text) ? 0.0 : text.Length * 7.6);
        double extra = done ? OrbitMenuGeometry.PillGlyphSize + OrbitMenuGeometry.PillSpacing : 0.0;
        return Math.Ceiling(textW + extra + OrbitMenuGeometry.PillPaddingX * 2.0 + 2.0);
    }

    private static void DrawStrokedActionGlyph(
        DrawingContext dc,
        SvgDocument glyph,
        Point center,
        double size,
        Color color,
        double opacity)
    {
        if (size <= 0.5 || opacity <= 0.01)
        {
            return;
        }
        SvgDocument doc = GetActionStrokedGlyph(glyph);
        Color effective = opacity >= 0.999
            ? color
            : ArcSpecialParts.WithAlpha(color, color.A * (float)Math.Clamp(opacity, 0.0, 1.0));
        float half = (float)(size * 0.5);
        var dest = new Rect(-half, -half, (float)size, (float)size);
        dc.Save();
        dc.Translate(center.X, center.Y);
        doc.Draw(dc, dest, new SvgRenderOptions { CurrentColor = effective, ClipToViewport = false });
        dc.Restore();
    }

    private static SvgDocument GetActionStrokedGlyph(SvgDocument source)
    {
        if (s_actionGlyphCache.TryGetValue(source, out var cached))
        {
            return cached;
        }
        string? pathData = ArcIcons.GetPathData(source);
        if (string.IsNullOrEmpty(pathData))
        {
            return source;
        }
        // Match TKCode.Arc.OrbitMenuAction.GlyphThickness = 1.75
        var stroked = SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
            "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
            "<path d=\"" + pathData + "\"/></svg>");
        return s_actionGlyphCache.GetOrAdd(source, stroked);
    }

    private static void DrawRaisedShadow(DrawingContext dc, in RoundRect shape, bool isDark, float alpha)
    {
        if (alpha <= 0.01f)
        {
            return;
        }
        if (isDark)
        {
            dc.DrawBoxShadow(shape, ScaleShadow(s_raisedDark1, alpha));
            dc.DrawBoxShadow(shape, ScaleShadow(s_raisedDark2, alpha));
        }
        else
        {
            dc.DrawBoxShadow(shape, ScaleShadow(s_raisedLight1, alpha));
            dc.DrawBoxShadow(shape, ScaleShadow(s_raisedLight2, alpha));
        }
    }

    private static BoxShadow ScaleShadow(in BoxShadow s, float alpha)
        => alpha >= 0.999f
            ? s
            : new BoxShadow(s.OffsetX, s.OffsetY, s.Blur, s.Spread, ArcSpecialParts.WithAlpha(s.Color, s.Color.A * alpha), s.Inset);

    private static Filter GetBlurFilter(float blurPx)
    {
        int key = Math.Clamp((int)MathF.Round(blurPx * 10f), 1, 200);
        return s_blurFilterCache.GetOrAdd(key, static k => new Filter(FilterOperation.Blur(k / 10f)));
    }
}
