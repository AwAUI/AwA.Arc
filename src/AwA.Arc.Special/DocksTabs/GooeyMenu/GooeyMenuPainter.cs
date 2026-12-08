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
/// 5-pass vector, metaball, glyph, focus-ring, and floating label-pill painter for <see cref="GooeyMenu"/>
/// on AwAUI's <see cref="DrawingSurface"/>, matching TKCode.Arc's <c>GooeyMenuToken</c> and <c>GooeyMenu.Render.cs</c> 1:1.
/// </summary>
internal static class GooeyMenuPainter
{
    public const double DefaultTriggerSize = 56.0;
    public const double BubbleScale = 0.8;
    public const double DefaultGap = 14.0;
    public const double TriggerGlyphSize = 22.0;
    public const double ItemGlyphSize = 18.0;
    public const double LabelOffset = 12.0;
    public const double LabelPaddingX = 11.0;
    public const double LabelPaddingY = 5.0;
    public const double LabelHeight = 28.0;
    public const double LabelMaxWidth = 160.0;
    public const double ShortcutGap = 6.0;
    public const double ShortcutMinWidth = 18.0;
    public const double ShortcutHeight = 18.0;
    public const double ShortcutPaddingX = 5.0;
    public const double ShortcutCornerRadius = 4.0;
    public const double FocusRingOffset = 3.0;
    public const double FocusRingThickness = 2.0;
    public const double VerticalLabelSlide = 6.0;
    public const double HorizontalLabelSlide = 4.0;
    public const double MinTouchTargetRadius = 22.0;

    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly Stroke s_labelBorderStroke = new(1f);
    private static readonly Stroke s_focusRingStroke = new((float)FocusRingThickness);
    private static readonly ConcurrentDictionary<SvgDocument, SvgDocument> s_strokedGlyphCache = new();

    // Shadows matching ArcDesignTokens.ShadowRaised (bubbles) and ShadowFloating (label pills)
    private static readonly BoxShadow s_bubbleShadowLight1 = new(0f, 6f, 18f, 0f, Color.FromRgba(0, 0, 0, 18));
    private static readonly BoxShadow s_bubbleShadowLight2 = new(0f, 1f, 3f, 0f, Color.FromRgba(0, 0, 0, 10));
    private static readonly BoxShadow s_bubbleShadowDark = new(0f, 8f, 22f, 0f, Color.FromRgba(0, 0, 0, 56));

    private static readonly BoxShadow s_labelShadowLight1 = new(0f, 20f, 48f, 0f, Color.FromRgba(0, 0, 0, 28));
    private static readonly BoxShadow s_labelShadowLight2 = new(0f, 3f, 10f, 0f, Color.FromRgba(0, 0, 0, 10));
    private static readonly BoxShadow s_labelShadowDark = new(0f, 22f, 55f, 0f, Color.FromRgba(0, 0, 0, 87));

    public static void EnsureSlotLayouts(GooeyBubbleSlot slot, TextEngine engine)
    {
        string label = slot.Item.Label?.Trim() ?? string.Empty;
        string shortcut = slot.Item.Shortcut?.Trim().ToUpperInvariant() ?? string.Empty;
        if (ReferenceEquals(slot.CachedEngine, engine)
            && string.Equals(slot.CachedLabel, label, StringComparison.Ordinal)
            && string.Equals(slot.CachedShortcut, shortcut, StringComparison.Ordinal))
        {
            return;
        }

        slot.CachedEngine = engine;
        slot.CachedLabel = label;
        slot.CachedShortcut = shortcut;

        if (label.Length > 0)
        {
            var labelStyle = new TextStyle
            {
                FontFamilies = s_bodyFonts,
                FontSize = 12f,
                FontWeight = FontWeight.Medium,
                Color = Color.Black,
            };
            slot.LabelLayout = engine.CreateLayout(
                label,
                new ParagraphStyle
                {
                    TextStyle = labelStyle,
                    MaxLines = 1,
                    WhiteSpace = WhiteSpace.NoWrap,
                    Ellipsis = "…",
                },
                (float)LabelMaxWidth);
        }
        else
        {
            slot.LabelLayout = null;
        }

        if (shortcut.Length > 0)
        {
            var shortcutStyle = new TextStyle
            {
                FontFamilies = s_bodyFonts,
                FontSize = 11f,
                FontWeight = FontWeight.Medium,
                Color = Color.Black,
            };
            slot.ShortcutLayout = engine.CreateLayout(
                shortcut,
                new ParagraphStyle { TextStyle = shortcutStyle, MaxLines = 1 },
                float.PositiveInfinity);
        }
        else
        {
            slot.ShortcutLayout = null;
        }

        if (slot.LabelLayout is { } ll)
        {
            double w = ll.Width + LabelPaddingX * 2.0;
            if (slot.ShortcutLayout is { } sl)
            {
                double keyW = Math.Max(ShortcutMinWidth, sl.Width + ShortcutPaddingX * 2.0);
                w += ShortcutGap + keyW;
            }
            double h = Math.Max(LabelHeight, ll.Height + LabelPaddingY * 2.0);
            slot.MeasuredPillWidth = Math.Ceiling(w);
            slot.MeasuredPillHeight = Math.Ceiling(h);
        }
        else
        {
            slot.MeasuredPillWidth = 0.0;
            slot.MeasuredPillHeight = 0.0;
        }
    }

    public static Size EstimateLabelPillSize(GooeyBubbleSlot slot)
    {
        if (slot.MeasuredPillWidth > 0.0 && slot.MeasuredPillHeight > 0.0)
        {
            return new Size((float)slot.MeasuredPillWidth, (float)slot.MeasuredPillHeight);
        }
        string label = slot.Item.Label?.Trim() ?? string.Empty;
        if (label.Length == 0)
        {
            return default;
        }
        // Fallback width estimate prior to first paint so vertical hit targets align tightly on first open.
        double textW = Math.Min(LabelMaxWidth, label.Length * 6.8 + 4.0);
        double w = textW + LabelPaddingX * 2.0;
        string shortcut = slot.Item.Shortcut?.Trim() ?? string.Empty;
        if (shortcut.Length > 0)
        {
            double keyW = Math.Max(ShortcutMinWidth, shortcut.Length * 6.5 + ShortcutPaddingX * 2.0);
            w += ShortcutGap + keyW;
        }
        return new Size((float)Math.Ceiling(w), (float)LabelHeight);
    }

    public static Rect ComputeLabelPillRect(
        GooeyBubbleSlot slot,
        Point bubbleCenter,
        double bubbleRadius,
        bool isVertical,
        bool placeOnLeft,
        bool applySlide,
        bool fullMotion)
    {
        Size pillSize = EstimateLabelPillSize(slot);
        if (pillSize.Width <= 0f || pillSize.Height <= 0f)
        {
            return default;
        }
        bool slideActive = applySlide && fullMotion;
        double alpha = Math.Clamp(slot.LabelOpacity, 0.0, 1.0);

        if (isVertical)
        {
            double slide = slideActive ? (1.0 - alpha) * VerticalLabelSlide : 0.0;
            double y = bubbleCenter.Y - pillSize.Height * 0.5;
            if (placeOnLeft)
            {
                double x = bubbleCenter.X - bubbleRadius - LabelOffset - pillSize.Width + slide;
                return new Rect((float)x, (float)y, pillSize.Width, pillSize.Height);
            }
            else
            {
                double x = bubbleCenter.X + bubbleRadius + LabelOffset - slide;
                return new Rect((float)x, (float)y, pillSize.Width, pillSize.Height);
            }
        }
        else
        {
            double slide = slideActive ? (1.0 - alpha) * HorizontalLabelSlide : 0.0;
            double x = bubbleCenter.X - pillSize.Width * 0.5;
            double y = bubbleCenter.Y - bubbleRadius - LabelOffset - pillSize.Height + slide;
            return new Rect((float)x, (float)y, pillSize.Width, pillSize.Height);
        }
    }

    public static VectorPath BuildLiquidPath(
        PathBuilder pb,
        Point triggerCenter,
        double triggerRadius,
        IReadOnlyList<GooeyBubbleSlot> slots,
        ReadOnlySpan<Point> centers,
        ReadOnlySpan<double> radii,
        double gap,
        out bool hasActiveBridge)
    {
        hasActiveBridge = false;
        pb.Clear();
        pb.FillRule = FillRule.NonZero;

        if (triggerRadius > 0.25)
        {
            pb.AddCircle(triggerCenter, (float)triggerRadius);
        }

        int count = slots.Count;
        // Emit every emerged bubble circle and its metaball bridge to the trigger.
        for (int i = 0; i < count; i++)
        {
            if (slots[i].Travel.Value <= 0.005)
            {
                continue;
            }
            Point ci = centers[i];
            double ri = radii[i];
            if (ri > 0.25)
            {
                pb.AddCircle(ci, (float)ri);
            }

            double triggerReach = GooeyMenuMetaball.BridgeReach(triggerRadius, ri, gap);
            if (GooeyMenuMetaball.TryComputeBridge(triggerCenter, triggerRadius, ci, ri, triggerReach, out var triggerBridge))
            {
                GooeyMenuMetaball.AddTo(pb, in triggerBridge);
                hasActiveBridge = true;
            }
        }

        // Emit organic metaball bridges between neighbouring bubbles (pull-together fusion & hover bulge).
        for (int i = 0; i < count; i++)
        {
            if (slots[i].Travel.Value <= 0.005)
            {
                continue;
            }
            Point ca = centers[i];
            double ra = radii[i];
            for (int j = i + 1; j < count; j++)
            {
                if (slots[j].Travel.Value <= 0.005)
                {
                    continue;
                }
                Point cb = centers[j];
                double rb = radii[j];
                double reach = GooeyMenuMetaball.BridgeReach(ra, rb, gap);
                if (GooeyMenuMetaball.TryComputeBridge(ca, ra, cb, rb, reach, out var pairBridge))
                {
                    GooeyMenuMetaball.AddTo(pb, in pairBridge);
                    hasActiveBridge = true;
                }
            }
        }

        return pb.ToPath();
    }

    public static void DrawBubbleShadow(DrawingContext dc, Point center, float radius, bool isDark, float alpha)
    {
        if (radius <= 0.5f || alpha <= 0.01f)
        {
            return;
        }
        var shape = new RoundRect(new Rect(center.X - radius, center.Y - radius, radius * 2f, radius * 2f), radius);
        if (isDark)
        {
            dc.DrawBoxShadow(shape, ScaleShadowAlpha(s_bubbleShadowDark, alpha));
        }
        else
        {
            dc.DrawBoxShadow(shape, ScaleShadowAlpha(s_bubbleShadowLight1, alpha));
            dc.DrawBoxShadow(shape, ScaleShadowAlpha(s_bubbleShadowLight2, alpha));
        }
    }

    public static void DrawLabelShadow(DrawingContext dc, in RoundRect shape, bool isDark, float alpha)
    {
        if (alpha <= 0.01f)
        {
            return;
        }
        if (isDark)
        {
            dc.DrawBoxShadow(shape, ScaleShadowAlpha(s_labelShadowDark, alpha));
        }
        else
        {
            dc.DrawBoxShadow(shape, ScaleShadowAlpha(s_labelShadowLight1, alpha));
            dc.DrawBoxShadow(shape, ScaleShadowAlpha(s_labelShadowLight2, alpha));
        }
    }

    public static void DrawGlyph(
        DrawingContext dc,
        SvgDocument glyph,
        Point center,
        double size,
        double rotationDegrees,
        Color color,
        double opacity)
    {
        if (size <= 0.5 || opacity <= 0.01)
        {
            return;
        }
        SvgDocument doc = GetStrokedGlyph(glyph);
        Color effectiveColor = opacity >= 0.999
            ? color
            : ArcSpecialParts.WithAlpha(color, color.A * (float)Math.Clamp(opacity, 0.0, 1.0));
        float half = (float)(size * 0.5);
        var dest = new Rect(-half, -half, (float)size, (float)size);

        dc.Save();
        if (Math.Abs(rotationDegrees) > 1e-4)
        {
            float rad = (float)(rotationDegrees * (Math.PI / 180.0));
            dc.Transform(Matrix3x2.CreateRotation(rad) * Matrix3x2.CreateTranslation(center.X, center.Y));
        }
        else
        {
            dc.Translate(center.X, center.Y);
        }
        doc.Draw(dc, dest, new SvgRenderOptions { CurrentColor = effectiveColor, ClipToViewport = false });
        dc.Restore();
    }

    public static void DrawFocusRing(DrawingContext dc, Point center, double bubbleRadius, Color focusRingColor)
    {
        double ringRadius = bubbleRadius + FocusRingOffset + FocusRingThickness * 0.5;
        if (ringRadius <= 0.5)
        {
            return;
        }
        float r = (float)ringRadius;
        dc.StrokePath(
            VectorPath.FromEllipse(new Rect(center.X - r, center.Y - r, r * 2f, r * 2f)),
            focusRingColor,
            s_focusRingStroke);
    }

    public static void DrawLabelPills(
        DrawingContext dc,
        TextEngine engine,
        IReadOnlyList<GooeyBubbleSlot> slots,
        ReadOnlySpan<Point> centers,
        ReadOnlySpan<double> radii,
        bool isVertical,
        bool placeOnLeft,
        bool fullMotion,
        ArcDesignTokens tokens)
    {
        bool isDark = tokens.IsDark;
        Color labelBg = ArcSpecialParts.WithAlpha(tokens.SurfaceRaised, isDark ? 0.92f : 0.96f);
        Color labelBorder = ArcSpecialParts.WithAlpha(tokens.BorderStrong, isDark ? 0.55f : 0.45f);
        Color labelText = tokens.Foreground;
        Color shortcutBg = ArcSpecialParts.WithAlpha(tokens.Foreground, isDark ? 0.12f : 0.07f);
        Color shortcutInk = tokens.TextMuted;
        double maxCorner = tokens.RadiusPill;

        for (int i = 0; i < slots.Count; i++)
        {
            GooeyBubbleSlot slot = slots[i];
            if (slot.LabelOpacity <= 0.01)
            {
                continue;
            }
            EnsureSlotLayouts(slot, engine);
            if (slot.LabelLayout is not { } labelLayout)
            {
                continue;
            }

            Rect pillRect = ComputeLabelPillRect(
                slot,
                centers[i],
                radii[i],
                isVertical,
                placeOnLeft,
                applySlide: true,
                fullMotion: fullMotion);
            if (pillRect.Width <= 0f || pillRect.Height <= 0f)
            {
                continue;
            }

            float radius = (float)Math.Min(maxCorner, pillRect.Height * 0.5);
            float alpha = (float)Math.Clamp(slot.LabelOpacity * (slot.Item.IsEnabled ? 1.0 : 0.55), 0.0, 1.0);
            var pillShape = new RoundRect(pillRect, radius);

            // Shadow first
            DrawLabelShadow(dc, in pillShape, isDark, alpha);

            // Pill surface + 1px hairline border
            Color fill = ArcSpecialParts.WithAlpha(labelBg, labelBg.A * alpha);
            Color border = ArcSpecialParts.WithAlpha(labelBorder, labelBorder.A * alpha);
            dc.FillRoundRect(pillShape, fill);
            var borderRect = pillRect.Inflate(-0.5f);
            if (borderRect.Width > 0.5f && borderRect.Height > 0.5f)
            {
                float br = MathF.Max(0f, radius - 0.5f);
                dc.StrokeRoundRect(new RoundRect(borderRect, br), border, s_labelBorderStroke);
            }

            // Label text
            float textX = (float)(pillRect.X + LabelPaddingX);
            float textY = (float)(pillRect.Y + (pillRect.Height - labelLayout.Height) * 0.5);
            Color textCol = ArcSpecialParts.WithAlpha(labelText, labelText.A * alpha);
            labelLayout.Paint(dc, new Point(textX, textY), new Paint(textCol));

            // Optional shortcut keycap
            if (slot.ShortcutLayout is { } shortcutLayout)
            {
                float keyW = (float)Math.Max(ShortcutMinWidth, shortcutLayout.Width + ShortcutPaddingX * 2.0);
                float keyH = (float)ShortcutHeight;
                float keyX = (float)(textX + labelLayout.Width + ShortcutGap);
                float keyY = (float)(pillRect.Y + (pillRect.Height - keyH) * 0.5);
                var keyRect = new Rect(keyX, keyY, keyW, keyH);
                float keyR = (float)Math.Min(ShortcutCornerRadius, radius);
                dc.FillRoundRect(new RoundRect(keyRect, keyR), ArcSpecialParts.WithAlpha(shortcutBg, shortcutBg.A * alpha));

                float scX = (float)(keyRect.X + (keyRect.Width - shortcutLayout.Width) * 0.5);
                float scY = (float)(keyRect.Y + (keyRect.Height - shortcutLayout.Height) * 0.5);
                Color scCol = ArcSpecialParts.WithAlpha(shortcutInk, shortcutInk.A * alpha);
                shortcutLayout.Paint(dc, new Point(scX, scY), new Paint(scCol));
            }
        }
    }

    private static BoxShadow ScaleShadowAlpha(in BoxShadow shadow, float alpha)
        => alpha >= 0.999f
            ? shadow
            : new BoxShadow(
                shadow.OffsetX,
                shadow.OffsetY,
                shadow.Blur,
                shadow.Spread,
                ArcSpecialParts.WithAlpha(shadow.Color, shadow.Color.A * alpha),
                shadow.Inset);

    /// <summary>
    /// Returns a cached 1.9-stroke SVG variant matching <c>GooeyMenuToken.GlyphStrokeThickness = 1.9</c>
    /// for built-in <see cref="ArcIcons"/> glyphs, falling back to the original document for custom SVGs.
    /// </summary>
    private static SvgDocument GetStrokedGlyph(SvgDocument glyph)
    {
        if (s_strokedGlyphCache.TryGetValue(glyph, out var cached))
        {
            return cached;
        }
        string? pathData = ArcIcons.GetPathData(glyph);
        if (string.IsNullOrEmpty(pathData))
        {
            return glyph;
        }
        var stroked = SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
            "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.9\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
            "<path d=\"" + pathData + "\"/></svg>");
        return s_strokedGlyphCache.GetOrAdd(glyph, stroked);
    }
}
