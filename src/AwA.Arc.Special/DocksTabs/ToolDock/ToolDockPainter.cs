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
/// Cached 0–9 tabular digit <see cref="TextLayout"/>s for <see cref="ToolDock"/> badges,
/// built once per <see cref="TextEngine"/> and painted with any color without per-frame allocation.
/// </summary>
internal sealed class ToolDockBadgeDigits
{
    private readonly TextLayout?[] _layouts = new TextLayout?[10];
    private TextEngine? _engine;

    public double DigitWidth { get; private set; } = 6.5;

    public void Ensure(TextEngine engine)
    {
        if (ReferenceEquals(_engine, engine) && _layouts[0] is not null)
        {
            return;
        }
        _engine = engine;
        double widest = 0.0;
        for (int d = 0; d < 10; d++)
        {
            var layout = ToolDockPainter.CreateBadgeDigitLayout(engine, (char)('0' + d));
            _layouts[d] = layout;
            widest = Math.Max(widest, layout.Width);
        }
        DigitWidth = Math.Max(5.0, Math.Ceiling(widest));
    }

    public TextLayout? Get(int digit) => (uint)digit < 10u ? _layouts[digit] : null;
}

/// <summary>
/// Complete high-craft vector &amp; typography painter for <see cref="ToolDock"/>:
/// single unified filleted bar + tray surface with raised shadow and 0.5px hairline,
/// spring-gliding selection tint, hover/press/lift slots with dual-layer blur-morph Lucide glyphs,
/// 5×5px L-shaped group corner marks, rolling odometer danger badges with 2px cutout rings,
/// staggered tray member buttons, keyboard focus rings, and gliding inverted floating labels with shortcut keycaps.
/// </summary>
internal static class ToolDockPainter
{
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly Stroke s_outlineStroke = new((float)ToolDockMetrics.OutlineThickness);
    private static readonly Stroke s_markStroke = new(1f);
    private static readonly Stroke s_focusRingStroke = new(2f);
    private static readonly ConcurrentDictionary<int, Filter> s_blurFilterCache = new();

    public static TextLayout CreateLabelTextLayout(TextEngine engine, string text)
    {
        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = ToolDockMetrics.LabelFontSize,
            FontWeight = FontWeight.Medium,
            LetterSpacing = ToolDockMetrics.LabelLetterSpacing,
            Color = Color.Black,
        };
        return engine.CreateLayout(text, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
    }

    public static TextLayout CreateShortcutTextLayout(TextEngine engine, string text)
    {
        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = ToolDockMetrics.ShortcutFontSize,
            FontWeight = FontWeight.Medium,
            Color = Color.Black,
        };
        return engine.CreateLayout(text, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
    }

    public static TextLayout CreateBadgeDigitLayout(TextEngine engine, char digit)
    {
        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = ToolDockMetrics.BadgeFontSize,
            FontWeight = FontWeight.Medium,
            Color = Color.Black,
            Features = s_tabularFeatures,
        };
        return engine.CreateLayout(digit.ToString(), new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
    }

    public static void Paint(
        DrawingContext dc,
        TextEngine textEngine,
        float originX,
        float originY,
        Size barSize,
        ToolDockOrientation orientation,
        IReadOnlyList<ToolDockSlotState> slots,
        int selectedSlotIndex,
        double tintAlong,
        bool hasSelection,
        double tabPos,
        double tabSpan,
        double tabDepth,
        bool hasTrayVisual,
        Rect trayPlacement,
        IReadOnlyList<ToolDockTrayMemberState> trayMembers,
        double trayContentOpacity,
        int focusedSlotIndex,
        int focusedMemberIndex,
        bool showFocusRing,
        ToolDockLabelState label,
        ToolDockBadgeDigits badgeDigits,
        ArcMotionLevel motion,
        ArcDesignTokens tokens,
        double cornerFactor)
    {
        if (barSize.Width <= 0f || barSize.Height <= 0f)
        {
            return;
        }

        badgeDigits.Ensure(textEngine);
        if (label.Presence.Value > 0.005 || label.IsShown)
        {
            label.ReconcileWidth(textEngine, motion);
        }

        bool dark = tokens.IsDark;
        Color outlineColor = dark
            ? new Color(1f, 1f, 1f, 0.12f)
            : ArcSpecialParts.WithAlpha(tokens.Foreground, 0.13f);
        Color hoverFill = ArcSpecialParts.WithAlpha(tokens.Foreground, 0.06f);
        Color shortcutFill = ArcSpecialParts.WithAlpha(tokens.Background, 0.18f);

        float barRadius = MathF.Min(
            (float)ToolDockMetrics.ScaleCorner(ToolDockMetrics.BarCornerRadius, cornerFactor),
            MathF.Min(barSize.Width, barSize.Height) * 0.5f);
        float trayRadius = (float)ToolDockMetrics.ScaleCorner(ToolDockMetrics.TrayCornerRadius, cornerFactor);
        float slotRadius = (float)ToolDockMetrics.ScaleCorner(ToolDockMetrics.SlotCornerRadius, cornerFactor);
        float memberRadius = (float)ToolDockMetrics.ScaleCorner(ToolDockMetrics.MemberCornerRadius, cornerFactor);
        float labelRadius = (float)ToolDockMetrics.ScaleCorner(ToolDockMetrics.LabelCornerRadius, cornerFactor);
        float shortcutRadius = (float)ToolDockMetrics.ScaleCorner(ToolDockMetrics.ShortcutCornerRadius, cornerFactor);
        float slotFocusRadius = (float)ToolDockMetrics.ScaleCorner(ToolDockMetrics.SlotFocusRingRadius, cornerFactor);
        float memberFocusRadius = (float)ToolDockMetrics.ScaleCorner(ToolDockMetrics.MemberFocusRingRadius, cornerFactor);

        dc.Save();
        dc.Translate(originX, originY);

        // 1. Unified Bar + Tray Surface (shadow + fill + single seamless 0.5px outline)
        PaintUnifiedSurface(
            dc,
            barSize,
            barRadius,
            trayRadius,
            tabPos,
            tabSpan,
            tabDepth,
            orientation,
            tokens.SurfaceRaised,
            outlineColor,
            dark);

        // 2. Selection Tint Pill (glides smoothly across slots on TintSpring)
        if (hasSelection && selectedSlotIndex >= 0 && selectedSlotIndex < slots.Count)
        {
            var tintSlot = slots[selectedSlotIndex];
            float along = (float)(tintAlong + tintSlot.Offset.Value);
            Rect tintRect = orientation == ToolDockOrientation.Horizontal
                ? new Rect(along, (float)ToolDockMetrics.BarPadding, (float)ToolDockMetrics.SlotSize, (float)ToolDockMetrics.SlotSize)
                : new Rect((float)ToolDockMetrics.BarPadding, along, (float)ToolDockMetrics.SlotSize, (float)ToolDockMetrics.SlotSize);

            if (Math.Abs(tintSlot.Lift.Value - 1.0) > 0.001)
            {
                dc.Save();
                ApplyCenterScale(dc, tintRect.Center, (float)tintSlot.Lift.Value);
                dc.FillRoundRect(new RoundRect(tintRect, slotRadius), tokens.AccentSubtle);
                dc.Restore();
            }
            else
            {
                dc.FillRoundRect(new RoundRect(tintRect, slotRadius), tokens.AccentSubtle);
            }
        }

        // 3. Bar Slots (non-dragged first, dragged slot painted last so it lifts cleanly above neighbors)
        int draggedIndex = -1;
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i].IsDragged)
            {
                draggedIndex = i;
                continue;
            }
            PaintSlot(
                dc,
                slots[i],
                i,
                orientation,
                slotRadius,
                slotFocusRadius,
                focusedSlotIndex == i && showFocusRing,
                hoverFill,
                badgeDigits,
                tokens);
        }
        if (draggedIndex >= 0)
        {
            PaintSlot(
                dc,
                slots[draggedIndex],
                draggedIndex,
                orientation,
                slotRadius,
                slotFocusRadius,
                focusedSlotIndex == draggedIndex && showFocusRing,
                hoverFill,
                badgeDigits,
                tokens);
        }

        // 4. Open / Closing Tray Members
        if (hasTrayVisual && trayContentOpacity > 0.004 && trayMembers.Count > 0)
        {
            PaintTrayMembers(
                dc,
                trayPlacement,
                trayMembers,
                orientation,
                trayContentOpacity,
                memberRadius,
                memberFocusRadius,
                focusedMemberIndex,
                showFocusRing,
                hoverFill,
                tokens);
        }

        // 5. Floating Label Pill (above bar or tray, inverted high-contrast surface)
        if (label.Presence.Value > 0.004)
        {
            PaintFloatingLabel(
                dc,
                label,
                orientation,
                labelRadius,
                shortcutRadius,
                shortcutFill,
                motion == ArcMotionLevel.Full,
                tokens);
        }

        dc.Restore();
    }

    private static void PaintUnifiedSurface(
        DrawingContext dc,
        Size barSize,
        float barRadius,
        float trayRadius,
        double tabPos,
        double tabSpan,
        double tabDepth,
        ToolDockOrientation orientation,
        Color fill,
        Color outline,
        bool dark)
    {
        var barRect = new Rect(0f, 0f, barSize.Width, barSize.Height);
        var barShape = new RoundRect(barRect, barRadius);

        bool hasTab = ToolDockGeometry.TryPlaceTab(
            barSize,
            barRadius,
            trayRadius,
            tabPos,
            tabSpan,
            tabDepth,
            orientation,
            out var tab,
            out double cornerD,
            out double filletD);

        // Raised outer shadow for bar (and tray if present)
        DrawRaisedShadow(dc, barShape, dark);

        if (!hasTab)
        {
            dc.FillRoundRect(barShape, fill);
            dc.StrokeRoundRect(barShape, outline, s_outlineStroke);
            return;
        }

        float corner = (float)cornerD;
        float fillet = (float)filletD;

        RoundRect tabShadowShape = orientation == ToolDockOrientation.Horizontal
            ? new RoundRect(tab, corner, corner, 0f, 0f)
            : new RoundRect(tab, 0f, corner, corner, 0f);
        DrawRaisedShadow(dc, tabShadowShape, dark);

        VectorPath outlinePath = ToolDockGeometry.BuildUnifiedOutline(barSize, barRadius, tab, corner, fillet, orientation);
        dc.FillPath(outlinePath, fill);
        dc.StrokePath(outlinePath, outline, s_outlineStroke);
    }

    private static void PaintSlot(
        DrawingContext dc,
        ToolDockSlotState slot,
        int index,
        ToolDockOrientation orientation,
        float slotRadius,
        float focusRadius,
        bool isKeyboardFocused,
        Color hoverFill,
        ToolDockBadgeDigits badgeDigits,
        ArcDesignTokens tokens)
    {
        Rect baseRect = ToolDockGeometry.SlotRect(index, orientation);
        double offset = slot.Offset.Value;
        double lift = slot.Lift.Value;
        double press = slot.Press.Value;

        dc.Save();
        if (Math.Abs(offset) > 0.01)
        {
            if (orientation == ToolDockOrientation.Horizontal)
            {
                dc.Translate((float)offset, 0f);
            }
            else
            {
                dc.Translate(0f, (float)offset);
            }
        }
        if (Math.Abs(lift - 1.0) > 0.001)
        {
            ApplyCenterScale(dc, baseRect.Center, (float)lift);
        }

        // Keyboard focus ring (+3px centerline with 2px stroke => 2px gap outside slot)
        if (isKeyboardFocused)
        {
            var ringRect = baseRect.Inflate(3f);
            dc.StrokeRoundRect(new RoundRect(ringRect, focusRadius), tokens.FocusRing, s_focusRingStroke);
        }

        // Foreground color interpolation: TextSecondary -> Foreground (hover) -> Accent (selected), or TextMuted if disabled
        Color fg;
        if (slot.Item.Disabled)
        {
            fg = tokens.TextMuted;
        }
        else
        {
            float hoverT = (float)Math.Clamp(slot.Hover.Value, 0.0, 1.0);
            float selT = (float)Math.Clamp(slot.SelectedMix.Value, 0.0, 1.0);
            Color baseFg = ArcSpecialParts.LerpColor(tokens.TextSecondary, tokens.Foreground, hoverT);
            fg = ArcSpecialParts.LerpColor(baseFg, tokens.Accent, selT);
        }

        // Press dip transform on slot face (glyph + hover fill + mark + badge)
        dc.Save();
        if (Math.Abs(press - 1.0) > 0.0005)
        {
            ApplyCenterScale(dc, baseRect.Center, (float)press);
        }

        // Hover fill (only when not selected, matching ToolDockTheme.axaml :selected background transparent)
        float hoverOpacity = (float)(Math.Clamp(slot.Hover.Value, 0.0, 1.0) * (1.0 - Math.Clamp(slot.SelectedMix.Value, 0.0, 1.0)));
        if (hoverOpacity > 0.005f && !slot.Item.Disabled)
        {
            dc.FillRoundRect(
                new RoundRect(baseRect, slotRadius),
                ArcSpecialParts.WithAlpha(hoverFill, hoverFill.A * hoverOpacity));
        }

        // Dual-layer Lucide glyph with blur-morph crossfade
        float gx = baseRect.Left + (baseRect.Width - (float)ToolDockMetrics.GlyphSize) * 0.5f;
        float gy = baseRect.Top + (baseRect.Height - (float)ToolDockMetrics.GlyphSize) * 0.5f;
        var glyphRect = new Rect(gx, gy, (float)ToolDockMetrics.GlyphSize, (float)ToolDockMetrics.GlyphSize);

        if (slot.Glyph.BackGlyph is { } backGlyph && slot.Glyph.BackOpacity.Value > 0.004)
        {
            PaintMorphGlyph(dc, backGlyph, glyphRect, fg, slot.Glyph.BackOpacity.Value, slot.Glyph.BackMorph.Value);
        }
        if (slot.Glyph.FrontGlyph is { } frontGlyph && slot.Glyph.FrontOpacity.Value > 0.004)
        {
            PaintMorphGlyph(dc, frontGlyph, glyphRect, fg, slot.Glyph.FrontOpacity.Value, slot.Glyph.FrontMorph.Value);
        }

        // 5×5px L-shaped corner mark for groups at (28, 28) with 1px right & bottom border at 0.55 opacity
        if (slot.Item.IsGroup)
        {
            float mx = baseRect.Left + (float)ToolDockMetrics.MarkMarginX;
            float my = baseRect.Top + (float)ToolDockMetrics.MarkMarginY;
            float ms = (float)ToolDockMetrics.MarkSize;
            Color markColor = ArcSpecialParts.WithAlpha(fg, fg.A * (float)ToolDockMetrics.MarkOpacity);
            var pb = new PathBuilder();
            pb.MoveTo(mx, my + ms - 0.5f);
            pb.LineTo(mx + ms - 0.5f, my + ms - 0.5f);
            pb.LineTo(mx + ms - 0.5f, my);
            dc.StrokePath(pb.ToPath(), markColor, s_markStroke);
        }

        // Rolling odometer danger badge with 2px SurfaceRaised cutout ring
        if (slot.Badge.IsVisible && slot.Badge.Opacity > 0.004 && slot.Badge.DigitCount > 0)
        {
            PaintBadge(dc, baseRect, slot.Badge, badgeDigits, tokens);
        }

        dc.Restore();
        dc.Restore();
    }

    private static void PaintMorphGlyph(
        DrawingContext dc,
        SvgDocument glyph,
        Rect glyphRect,
        Color color,
        double opacity,
        double morph)
    {
        float alpha = (float)Math.Clamp(opacity, 0.0, 1.0);
        float m = (float)Math.Clamp(morph, 0.0, 1.0);
        float scale = 1f - (1f - (float)ToolDockMetrics.GlyphSwapScale) * m;
        float blurRadius = (float)(ToolDockMetrics.SwapBlur * m);

        bool needLayer = blurRadius > 0.05f || alpha < 0.999f;
        if (needLayer)
        {
            Filter? filter = blurRadius > 0.05f ? GetBlurFilter(blurRadius) : null;
            var bounds = glyphRect.Inflate(blurRadius * 2f + 4f);
            dc.PushLayer(new LayerOptions(alpha, BlendMode.SrcOver, bounds, filter));
        }
        else
        {
            dc.Save();
        }

        if (MathF.Abs(scale - 1f) > 0.0005f)
        {
            ApplyCenterScale(dc, glyphRect.Center, scale);
        }

        glyph.Draw(dc, glyphRect, new SvgRenderOptions { CurrentColor = color, ClipToViewport = false });

        if (needLayer)
        {
            dc.PopLayer();
        }
        else
        {
            dc.Restore();
        }
    }

    private static void PaintBadge(
        DrawingContext dc,
        Rect slotRect,
        ToolDockBadgeState badge,
        ToolDockBadgeDigits digits,
        ArcDesignTokens tokens)
    {
        double h = ToolDockMetrics.BadgeHeight;
        double w = Math.Max(h, Math.Ceiling(badge.DigitCount * digits.DigitWidth) + 2.0 * ToolDockMetrics.BadgePaddingX);
        float bx = slotRect.Left + (float)ToolDockMetrics.BadgeMarginX;
        float by = slotRect.Top + (float)ToolDockMetrics.BadgeMarginY;
        var pill = new Rect(bx, by, (float)w, (float)h);

        float alpha = (float)Math.Clamp(badge.Opacity, 0.0, 1.0);
        float scale = (float)Math.Max(0.05, badge.PopScale);
        float ring = (float)ToolDockMetrics.BadgeRingThickness;

        bool useLayer = alpha < 0.999f;
        if (useLayer)
        {
            dc.PushLayer(new LayerOptions(alpha, BlendMode.SrcOver, pill.Inflate(ring + 3f)));
        }
        else
        {
            dc.Save();
        }

        if (MathF.Abs(scale - 1f) > 0.0005f)
        {
            ApplyCenterScale(dc, pill.Center, scale);
        }

        var outer = pill.Inflate(ring);
        dc.FillRoundRect(new RoundRect(outer, outer.Height * 0.5f), tokens.SurfaceRaised);
        dc.FillRoundRect(new RoundRect(pill, pill.Height * 0.5f), tokens.Danger);

        double lineHeight = pill.Height;
        double startX = pill.Left + (pill.Width - badge.DigitCount * digits.DigitWidth) * 0.5;
        var whitePaint = new Paint(new Color(1f, 1f, 1f, 1f));

        dc.Save();
        dc.ClipRect(pill);
        for (int i = 0; i < badge.DigitCount; i++)
        {
            double pos = badge.DigitPosition(i);
            int lower = (int)Math.Floor(pos);
            double frac = pos - lower;
            DrawBadgeDigit(dc, digits, lower, startX + i * digits.DigitWidth, pill.Top - frac * lineHeight, lineHeight, whitePaint);
            if (frac > 0.001)
            {
                DrawBadgeDigit(dc, digits, lower + 1, startX + i * digits.DigitWidth, pill.Top + (1.0 - frac) * lineHeight, lineHeight, whitePaint);
            }
        }
        dc.Restore();

        if (useLayer)
        {
            dc.PopLayer();
        }
        else
        {
            dc.Restore();
        }
    }

    private static void DrawBadgeDigit(
        DrawingContext dc,
        ToolDockBadgeDigits digits,
        int digit,
        double x,
        double top,
        double lineHeight,
        Paint paint)
    {
        if (digit < 0 || digit > 9 || digits.Get(digit) is not { } layout)
        {
            return;
        }
        float dx = (float)(x + (digits.DigitWidth - layout.Width) * 0.5);
        float dy = (float)(top + (lineHeight - layout.Height) * 0.5);
        layout.Paint(dc, new Point(dx, dy), paint);
    }

    private static void PaintTrayMembers(
        DrawingContext dc,
        Rect trayPlacement,
        IReadOnlyList<ToolDockTrayMemberState> members,
        ToolDockOrientation orientation,
        double trayOpacity,
        float memberRadius,
        float focusRadius,
        int focusedMemberIndex,
        bool showFocusRing,
        Color hoverFill,
        ArcDesignTokens tokens)
    {
        float groupAlpha = (float)Math.Clamp(trayOpacity, 0.0, 1.0);
        bool useGroupLayer = groupAlpha < 0.999f;
        if (useGroupLayer)
        {
            dc.PushLayer(new LayerOptions(groupAlpha, BlendMode.SrcOver, trayPlacement.Inflate(16f)));
        }

        for (int i = 0; i < members.Count; i++)
        {
            var m = members[i];
            float entryAlpha = (float)Math.Clamp(m.EntryOpacity.Value, 0.0, 1.0);
            if (entryAlpha <= 0.004f) continue;

            Rect rect = ToolDockGeometry.MemberRect(trayPlacement, i, orientation);
            float entryScale = (float)m.EntryScale.Value;
            float rise = (float)m.EntryRise.Value;
            float pressScale = (float)m.Press.Value;

            bool useMemberLayer = entryAlpha < 0.999f;
            if (useMemberLayer)
            {
                dc.PushLayer(new LayerOptions(entryAlpha, BlendMode.SrcOver, rect.Inflate(12f)));
            }
            else
            {
                dc.Save();
            }

            if (MathF.Abs(rise) > 0.01f)
            {
                if (orientation == ToolDockOrientation.Horizontal)
                {
                    dc.Translate(0f, rise);
                }
                else
                {
                    dc.Translate(-rise, 0f);
                }
            }
            if (MathF.Abs(entryScale - 1f) > 0.0005f)
            {
                ApplyCenterScale(dc, rect.Center, entryScale);
            }

            if (focusedMemberIndex == i && showFocusRing)
            {
                dc.StrokeRoundRect(new RoundRect(rect.Inflate(3f), focusRadius), tokens.FocusRing, s_focusRingStroke);
            }

            dc.Save();
            if (MathF.Abs(pressScale - 1f) > 0.0005f)
            {
                ApplyCenterScale(dc, rect.Center, pressScale);
            }

            Color fg;
            if (m.Member.Disabled)
            {
                fg = tokens.TextMuted;
            }
            else if (m.IsSelected)
            {
                dc.FillRoundRect(new RoundRect(rect, memberRadius), tokens.AccentSubtle);
                fg = tokens.Accent;
            }
            else
            {
                float hoverT = (float)Math.Clamp(m.Hover.Value, 0.0, 1.0);
                if (hoverT > 0.005f)
                {
                    dc.FillRoundRect(new RoundRect(rect, memberRadius), ArcSpecialParts.WithAlpha(hoverFill, hoverFill.A * hoverT));
                }
                fg = ArcSpecialParts.LerpColor(tokens.TextSecondary, tokens.Foreground, hoverT);
            }

            var glyph = m.Member.Glyph ?? ArcIcons.Sparkles;
            float gx = rect.Left + (rect.Width - (float)ToolDockMetrics.GlyphSize) * 0.5f;
            float gy = rect.Top + (rect.Height - (float)ToolDockMetrics.GlyphSize) * 0.5f;
            glyph.Draw(
                dc,
                new Rect(gx, gy, (float)ToolDockMetrics.GlyphSize, (float)ToolDockMetrics.GlyphSize),
                new SvgRenderOptions { CurrentColor = fg, ClipToViewport = false });

            dc.Restore();

            if (useMemberLayer)
            {
                dc.PopLayer();
            }
            else
            {
                dc.Restore();
            }
        }

        if (useGroupLayer)
        {
            dc.PopLayer();
        }
    }

    private static void PaintFloatingLabel(
        DrawingContext dc,
        ToolDockLabelState label,
        ToolDockOrientation orientation,
        float labelRadius,
        float shortcutRadius,
        Color shortcutFill,
        bool fullMotion,
        ArcDesignTokens tokens)
    {
        Rect pill = label.PillRect(orientation);
        if (pill.Width <= 1f || pill.Height <= 1f) return;

        float presence = (float)Math.Clamp(label.Presence.Value, 0.0, 1.0);
        float scale = fullMotion ? (float)(ToolDockMetrics.LabelHiddenScale + (1.0 - ToolDockMetrics.LabelHiddenScale) * presence) : 1f;
        float drop = fullMotion ? (float)(ToolDockMetrics.LabelHiddenDrop * (1.0 - presence)) : 0f;

        bool useLayer = presence < 0.999f;
        if (useLayer)
        {
            dc.PushLayer(new LayerOptions(presence, BlendMode.SrcOver, pill.Inflate(28f)));
        }
        else
        {
            dc.Save();
        }

        if (MathF.Abs(drop) > 0.01f)
        {
            if (orientation == ToolDockOrientation.Horizontal)
            {
                dc.Translate(0f, drop);
            }
            else
            {
                dc.Translate(-drop, 0f);
            }
        }
        if (MathF.Abs(scale - 1f) > 0.0005f)
        {
            ApplyCenterScale(dc, pill.Center, scale);
        }

        float r = MathF.Min(labelRadius, pill.Height * 0.5f);
        var pillShape = new RoundRect(pill, r);

        DrawRaisedShadow(dc, pillShape, tokens.IsDark);
        dc.FillRoundRect(pillShape, tokens.Foreground);

        // Two crossfading text layers (blurred swap under Full motion)
        PaintLabelLayer(dc, label.Back, pill, shortcutRadius, shortcutFill, tokens.Background);
        PaintLabelLayer(dc, label.Front, pill, shortcutRadius, shortcutFill, tokens.Background);

        if (useLayer)
        {
            dc.PopLayer();
        }
        else
        {
            dc.Restore();
        }
    }

    private static void PaintLabelLayer(
        DrawingContext dc,
        ToolDockLabelLayer layer,
        Rect pill,
        float shortcutRadius,
        Color shortcutFill,
        Color textColor)
    {
        float opacity = (float)Math.Clamp(layer.Opacity.Value, 0.0, 1.0);
        if (opacity <= 0.004f || layer.TextLayout is null) return;

        float blur = layer.UseBlur ? (float)(ToolDockMetrics.SwapBlur * (1.0 - opacity)) : 0f;
        float ox = pill.Left + (pill.Width - (float)layer.ContentWidth) * 0.5f;
        float oy = pill.Top + (pill.Height - (float)layer.ContentHeight) * 0.5f;

        bool useLayer = blur > 0.05f || opacity < 0.999f;
        if (useLayer)
        {
            Filter? filter = blur > 0.05f ? GetBlurFilter(blur) : null;
            dc.PushLayer(new LayerOptions(opacity, BlendMode.SrcOver, pill.Inflate(blur * 2f + 4f), filter));
        }

        float ty = oy + ((float)layer.ContentHeight - layer.TextLayout.Height) * 0.5f;
        layer.TextLayout.Paint(dc, new Point(ox, ty), new Paint(textColor));

        if (layer.ShortcutLayout is { } sc)
        {
            float keyX = ox + MathF.Ceiling(layer.TextLayout.Width) + (float)ToolDockMetrics.ShortcutSpacing;
            float keyH = (float)ToolDockMetrics.ShortcutSize;
            float keyW = (float)layer.ShortcutWidth;
            float keyY = oy + ((float)layer.ContentHeight - keyH) * 0.5f;
            var keyRect = new Rect(keyX, keyY, keyW, keyH);
            float kr = MathF.Min(shortcutRadius, keyH * 0.5f);

            float scOp = (float)ToolDockMetrics.ShortcutOpacity;
            dc.FillRoundRect(new RoundRect(keyRect, kr), ArcSpecialParts.WithAlpha(shortcutFill, shortcutFill.A * scOp));
            float sx = keyRect.Left + (keyRect.Width - sc.Width) * 0.5f;
            float sy = keyRect.Top + (keyRect.Height - sc.Height) * 0.5f;
            sc.Paint(dc, new Point(sx, sy), new Paint(ArcSpecialParts.WithAlpha(textColor, textColor.A * scOp)));
        }

        if (useLayer)
        {
            dc.PopLayer();
        }
    }

    private static void DrawRaisedShadow(DrawingContext dc, in RoundRect shape, bool dark)
    {
        if (dark)
        {
            dc.DrawBoxShadow(shape, new BoxShadow(0f, 8f, 22f, 0f, new Color(0f, 0f, 0f, 0.22f)));
        }
        else
        {
            dc.DrawBoxShadow(shape, new BoxShadow(0f, 6f, 18f, 0f, new Color(0f, 0f, 0f, 0.07f)));
            dc.DrawBoxShadow(shape, new BoxShadow(0f, 1f, 3f, 0f, new Color(0f, 0f, 0f, 0.04f)));
        }
    }

    private static void ApplyCenterScale(DrawingContext dc, Point center, float scale)
    {
        var m = Matrix3x2.CreateTranslation(-center.X, -center.Y)
              * Matrix3x2.CreateScale(scale, scale)
              * Matrix3x2.CreateTranslation(center.X, center.Y);
        dc.Transform(m);
    }

    private static Filter GetBlurFilter(float radiusPx)
    {
        int key = Math.Clamp((int)MathF.Round(radiusPx * 20f), 1, 200);
        return s_blurFilterCache.GetOrAdd(key, static k =>
        {
            float r = k / 20f;
            return new Filter(FilterOperation.Blur(r * 0.5f));
        });
    }
}
