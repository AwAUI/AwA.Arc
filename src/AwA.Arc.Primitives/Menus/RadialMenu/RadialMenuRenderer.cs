using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// High-fidelity vector &amp; typography renderer for <see cref="RadialMenu"/> on AwAUI's
/// <see cref="DrawingSurface"/>, reproducing TKCode.Arc's <c>RadialMenuPlate</c>, <c>RadialMenuItem</c>,
/// <c>RadialMenuTheme</c>, and <c>RadialMenuItemTheme</c> 1:1 with zero per-frame DOM rebuilds.
/// </summary>
internal sealed class RadialMenuRenderer
{
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "sans-serif"];
    private static readonly Stroke s_borderStroke = new(1.0f);
    private static readonly Stroke s_swatchRingStroke = new(1.5f);
    private static readonly Stroke s_swatchCheckStroke = new(2.0f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_trailStroke = new(3.0f, StrokeCap.Round, StrokeJoin.Round);

    // ShadowFloating tokens matching ArcDesignTokens.Compute (light & dark)
    private static readonly BoxShadow s_floatingShadowLight1 = new(0f, 20f, 48f, 0f, Color.FromRgba(0, 0, 0, 28));
    private static readonly BoxShadow s_floatingShadowLight2 = new(0f, 3f, 10f, 0f, Color.FromRgba(0, 0, 0, 10));
    private static readonly BoxShadow s_floatingShadowDark = new(0f, 22f, 55f, 0f, Color.FromRgba(0, 0, 0, 87));

    // DropShadow filters for non-circular sector plate (matching RadialMenuPlate.UpdateEffect: stdDeviation = blur / 2)
    private static readonly Filter s_sectorShadowLight = new(FilterOperation.DropShadow(0f, 12f, 16f, Color.FromRgba(0, 0, 0, 28)));
    private static readonly Filter s_sectorShadowDark = new(FilterOperation.DropShadow(0f, 14f, 18f, Color.FromRgba(0, 0, 0, 87)));

    // Geometry cache
    private (double Inner, double Outer, double Start, double Sweep, double Gap, double Padding, int Count, float Cx, float Cy) _geoKey;
    private bool _geoValid;
    private VectorPath? _sectorPlateBand;
    private VectorPath[] _sectorPaths = [];
    private RadialMenuSlot[] _slots = [];
    private Point[] _labelPoints = [];
    private Size[] _contentBoxes = [];

    // Text layout cache
    private TextEngine? _lastTextEngine;
    private readonly Dictionary<(string Text, float MaxWidth, float FontSize, FontWeight Weight, int MaxLines), TextLayout> _textCache = new();

    public readonly struct ItemVisualState
    {
        public required RadialMenuItem Item { get; init; }
        public required double HighlightT { get; init; }
        public required double PressT { get; init; }
        public required double Scale { get; init; }
        public required bool IsSelected { get; init; }
    }

    public readonly struct PaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required Point Center { get; init; }
        public required double InnerRadius { get; init; }
        public required double OuterRadius { get; init; }
        public required double StartAngle { get; init; }
        public required double SweepAngle { get; init; }
        public required double SectorGap { get; init; }
        public required double PlatePadding { get; init; }
        public required double CenterLabelPadding { get; init; }
        public required bool IsItemLabelVisible { get; init; }
        public required bool IsCenterLabelVisible { get; init; }
        public required bool ShowCollapsedHub { get; init; }
        public required double RingOpacity { get; init; }
        public required double RingScale { get; init; }
        public required double CollapsedHubOpacity { get; init; }
        public required string CenterFallbackText { get; init; }
        public required string? HighlightedText { get; init; }
        public required double CenterLabelSwapT { get; init; }
        public required string? PreviousCenterText { get; init; }
        public required bool PreviousCenterWasHighlight { get; init; }
        public required int HighlightedIndex { get; init; }
        public required int PressedIndex { get; init; }
        public required ReadOnlyMemory<ItemVisualState> Items { get; init; }
        public required IReadOnlyList<Point>? GestureTrail { get; init; }
    }

    public void EnsureGeometry(
        Point center,
        double inner,
        double outer,
        double startAngle,
        double sweepAngle,
        double sectorGap,
        double platePadding,
        int visibleCount)
    {
        double sweep = RadialMenuLayout.ClampSweep(sweepAngle);
        var key = (inner, outer, startAngle, sweep, sectorGap, platePadding, visibleCount, center.X, center.Y);
        if (_geoValid && key == _geoKey)
        {
            return;
        }

        _geoValid = true;
        _geoKey = key;

        bool fullCircle = RadialMenuLayout.IsFullCircle(sweep);
        if (!fullCircle)
        {
            double bandInner = Math.Max(0.0, inner - platePadding);
            _sectorPlateBand = RadialMenuLayout.BuildSectorPath(
                center,
                bandInner,
                outer + platePadding,
                new RadialMenuSlot(startAngle, sweep),
                -platePadding,
                RadialMenuLayout.DefaultPlateCornerRadius,
                wholeRing: false);
        }
        else
        {
            _sectorPlateBand = null;
        }

        if (_sectorPaths.Length != visibleCount)
        {
            _sectorPaths = visibleCount == 0 ? [] : new VectorPath[visibleCount];
            _slots = visibleCount == 0 ? [] : new RadialMenuSlot[visibleCount];
            _labelPoints = visibleCount == 0 ? [] : new Point[visibleCount];
            _contentBoxes = visibleCount == 0 ? [] : new Size[visibleCount];
        }

        bool wholeRing = visibleCount == 1 && fullCircle;
        for (int i = 0; i < visibleCount; i++)
        {
            var slot = RadialMenuLayout.Slot(i, visibleCount, startAngle, sweep);
            _slots[i] = slot;
            _sectorPaths[i] = RadialMenuLayout.BuildSectorPath(
                center,
                inner,
                outer,
                slot,
                sectorGap * 0.5,
                RadialMenuLayout.DefaultSectorCornerRadius,
                wholeRing);
            _labelPoints[i] = RadialMenuLayout.LabelPoint(center, slot, inner, outer);
            _contentBoxes[i] = RadialMenuLayout.ContentBox(
                slot,
                inner,
                outer,
                sectorGap,
                RadialMenuLayout.DefaultContentPadding,
                wholeRing);
        }
    }

    public void Render(DrawingContext dc, TextEngine textEngine, in PaintState state)
    {
        if (!ReferenceEquals(_lastTextEngine, textEngine))
        {
            _lastTextEngine = textEngine;
            _textCache.Clear();
        }

        var itemsSpan = state.Items.Span;
        EnsureGeometry(
            state.Center,
            state.InnerRadius,
            state.OuterRadius,
            state.StartAngle,
            state.SweepAngle,
            state.SectorGap,
            state.PlatePadding,
            itemsSpan.Length);

        // 1. Optional collapsed hub disc when closed in inline toggle mode
        if (state.ShowCollapsedHub && state.CollapsedHubOpacity > 0.01)
        {
            DrawCollapsedHub(dc, textEngine, state);
        }

        // 2. Main radial ring (plate + sectors + center label) with enter/exit spring scale & opacity
        if (state.RingOpacity > 0.01 && itemsSpan.Length > 0)
        {
            bool useOpacityLayer = state.RingOpacity < 0.995;
            if (useOpacityLayer)
            {
                dc.PushLayer(new LayerOptions((float)Math.Clamp(state.RingOpacity, 0.0, 1.0)));
            }

            bool useScale = Math.Abs(state.RingScale - 1.0) > 0.0005;
            if (useScale)
            {
                dc.Save();
                dc.Transform(Matrix3x2.CreateScale((float)state.RingScale, (float)state.RingScale, new Vector2(state.Center.X, state.Center.Y)));
            }

            DrawPlate(dc, state);
            DrawSectors(dc, textEngine, state, itemsSpan);
            DrawCenter(dc, textEngine, state);

            if (useScale)
            {
                dc.Restore();
            }

            if (useOpacityLayer)
            {
                dc.PopLayer();
            }
        }

        // 3. Optional marking gesture trail drawn on top
        if (state.GestureTrail is { Count: >= 2 } trail)
        {
            DrawGestureTrail(dc, trail, state.Tokens.Accent);
        }
    }

    private void DrawPlate(DrawingContext dc, in PaintState state)
    {
        var tokens = state.Tokens;
        var center = state.Center;
        double outer = state.OuterRadius;
        double inner = state.InnerRadius;
        double padding = state.PlatePadding;

        if (RadialMenuLayout.IsFullCircle(state.SweepAngle))
        {
            float radius = (float)(outer + padding);
            var rect = new Rect(center.X - radius, center.Y - radius, radius * 2f, radius * 2f);
            var disc = new RoundRect(rect, radius);

            if (tokens.IsDark)
            {
                dc.DrawBoxShadow(disc, s_floatingShadowDark);
            }
            else
            {
                dc.DrawBoxShadow(disc, s_floatingShadowLight1);
                dc.DrawBoxShadow(disc, s_floatingShadowLight2);
            }

            dc.FillRoundRect(disc, tokens.SurfaceRaised);
            dc.StrokeRoundRect(disc, tokens.Border, s_borderStroke);
            return;
        }

        // Sector mode: rounded annular band + small centre disc inside a DropShadow layer
        var shadowFilter = tokens.IsDark ? s_sectorShadowDark : s_sectorShadowLight;
        float padR = (float)(outer + padding + 4.0);
        var layerBounds = new Rect(center.X - padR, center.Y - padR, padR * 2f, padR * 2f);
        dc.PushLayer(new LayerOptions(1f, BlendMode.SrcOver, layerBounds, shadowFilter));

        if (_sectorPlateBand is not null)
        {
            dc.FillPath(_sectorPlateBand, tokens.SurfaceRaised);
            dc.StrokePath(_sectorPlateBand, tokens.Border, s_borderStroke);
        }

        double discRadius = Math.Max(0.0, inner - padding - Math.Max(0.0, state.SectorGap));
        if (discRadius > 1.0)
        {
            float r = (float)discRadius;
            var discRect = new Rect(center.X - r, center.Y - r, r * 2f, r * 2f);
            var rr = new RoundRect(discRect, r);
            dc.FillRoundRect(rr, tokens.SurfaceRaised);
            dc.StrokeRoundRect(rr, tokens.Border, s_borderStroke);
        }

        dc.PopLayer();
    }

    private void DrawSectors(DrawingContext dc, TextEngine textEngine, in PaintState state, ReadOnlySpan<ItemVisualState> items)
    {
        var tokens = state.Tokens;
        Color restFill = Oklch.WithAlpha(tokens.Foreground, tokens.IsDark ? 0.06 : 0.05);

        // Two-pass order: resting sectors first, then any elevated/highlighted/pressed sector on top
        // so the scale(1.04) stepped-out sector sits cleanly over neighbours.
        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < items.Length; i++)
            {
                ref readonly var itemState = ref items[i];
                bool elevated = i == state.HighlightedIndex || i == state.PressedIndex || itemState.Scale > 1.003 || itemState.HighlightT > 0.05;
                if ((pass == 0 && elevated) || (pass == 1 && !elevated))
                {
                    continue;
                }

                DrawSingleSector(dc, textEngine, state, i, itemState, restFill);
            }
        }
    }

    private void DrawSingleSector(
        DrawingContext dc,
        TextEngine textEngine,
        in PaintState state,
        int index,
        in ItemVisualState itemState,
        Color restFill)
    {
        if (index < 0 || index >= _sectorPaths.Length)
        {
            return;
        }

        var tokens = state.Tokens;
        var item = itemState.Item;
        double hT = Math.Clamp(itemState.HighlightT, 0.0, 1.0);
        double pT = Math.Clamp(itemState.PressT, 0.0, 1.0);

        // Compute fill color: Rest -> Highlighted (AccentSubtle / DangerSubtle) -> Pressed (Accent / Danger)
        Color highlightFill = item.Danger ? tokens.DangerSubtle : tokens.AccentSubtle;
        Color pressedFill = item.Danger ? tokens.Danger : tokens.Accent;
        Color fill = BlendColor(restFill, highlightFill, hT);
        if (pT > 0.001)
        {
            fill = BlendColor(fill, pressedFill, pT);
        }

        // Compute foreground color: Rest (TextSecondary / Danger) -> Highlighted (AccentStrong / Danger) -> Pressed (AccentForeground)
        Color restFg = item.Danger ? tokens.Danger : tokens.TextSecondary;
        Color highlightFg = item.Danger ? tokens.Danger : tokens.AccentStrong;
        Color pressedFg = tokens.AccentForeground;
        Color fg = BlendColor(restFg, highlightFg, hT);
        if (pT > 0.001)
        {
            fg = BlendColor(fg, pressedFg, pT);
        }

        bool useScale = Math.Abs(itemState.Scale - 1.0) > 0.0005;
        if (useScale)
        {
            dc.Save();
            dc.Transform(Matrix3x2.CreateScale((float)itemState.Scale, (float)itemState.Scale, new Vector2(state.Center.X, state.Center.Y)));
        }

        dc.FillPath(_sectorPaths[index], fill);

        // Subtle crisp border on highlighted/pressed sector for extra definition in both themes
        if (hT > 0.05 || pT > 0.05)
        {
            Color rimColor = item.Danger
                ? Oklch.WithAlpha(tokens.Danger, 0.28 * Math.Max(hT, pT))
                : Oklch.WithAlpha(tokens.Accent, (tokens.IsDark ? 0.34 : 0.22) * Math.Max(hT, pT));
            dc.StrokePath(_sectorPaths[index], rimColor, s_borderStroke);
        }

        // Draw content centered at LabelPoint(center, slot, inner, outer)
        Point lp = _labelPoints[index];
        Size contentBox = _contentBoxes[index];
        float contentOpacity = item.Disabled ? (float)RadialMenuLayout.DefaultDisabledOpacity : 1f;

        if (item.SwatchColor is { } swatchColor)
        {
            DrawSwatchContent(dc, lp, swatchColor, tokens, itemState.IsSelected || hT > 0.5, contentOpacity);
        }
        else
        {
            DrawIconAndLabelContent(dc, textEngine, lp, contentBox, item, state.IsItemLabelVisible, fg, contentOpacity, tokens);
        }

        if (useScale)
        {
            dc.Restore();
        }
    }

    private static void DrawSwatchContent(
        DrawingContext dc,
        Point lp,
        Color swatchColor,
        ArcDesignTokens tokens,
        bool emphasized,
        float opacity)
    {
        float radius = (float)(RadialMenuLayout.DefaultSwatchDiameter * 0.5);
        Color effectiveFill = opacity >= 0.999f ? swatchColor : Oklch.WithAlpha(swatchColor, swatchColor.A * opacity);
        dc.FillCircle(lp, radius, effectiveFill);

        // Crisp subtle rim around swatch for contrast on both light and dark surfaces
        Color rim = emphasized
            ? Oklch.WithAlpha(tokens.Foreground, tokens.IsDark ? 0.45 : 0.28)
            : Oklch.WithAlpha(tokens.Foreground, tokens.IsDark ? 0.20 : 0.12);
        var rr = new RoundRect(new Rect(lp.X - radius, lp.Y - radius, radius * 2f, radius * 2f), radius);
        dc.StrokeRoundRect(rr, rim, emphasized ? s_swatchRingStroke : s_borderStroke);

        if (emphasized)
        {
            // Small crisp checkmark inside selected swatch
            double luma = 0.2126 * swatchColor.R + 0.7152 * swatchColor.G + 0.0722 * swatchColor.B;
            Color checkColor = luma > 0.55
                ? Color.FromRgba(20, 20, 24, 230)
                : Color.FromRgba(255, 255, 255, 240);
            var pb = new PathBuilder();
            pb.MoveTo(lp.X - 4.2f, lp.Y + 0.2f);
            pb.LineTo(lp.X - 1.2f, lp.Y + 3.2f);
            pb.LineTo(lp.X + 4.5f, lp.Y - 2.8f);
            dc.StrokePath(pb.ToPath(), checkColor, s_swatchCheckStroke);
        }
    }

    private void DrawIconAndLabelContent(
        DrawingContext dc,
        TextEngine textEngine,
        Point lp,
        Size contentBox,
        RadialMenuItem item,
        bool showLabel,
        Color fg,
        float opacity,
        ArcDesignTokens tokens)
    {
        bool hasIcon = item.Icon is not null;
        bool hasLabel = showLabel && !string.IsNullOrEmpty(item.Label);

        float iconSize = (float)RadialMenuLayout.DefaultIconSize;
        float spacing = hasIcon && hasLabel ? (float)RadialMenuLayout.DefaultContentSpacing : 0f;
        float labelFontSize = (float)Math.Clamp(tokens.TypeXS, 11.0, 12.5);
        float maxLabelWidth = Math.Max(18f, contentBox.Width);

        TextLayout? labelLayout = null;
        if (hasLabel)
        {
            labelLayout = GetCachedTextLayout(textEngine, item.Label, maxLabelWidth, labelFontSize, FontWeight.Medium, maxLines: 1);
        }

        float labelH = labelLayout?.Height ?? 0f;
        float totalH = (hasIcon ? iconSize : 0f) + spacing + labelH;
        float topY = lp.Y - totalH * 0.5f;

        if (hasIcon && item.Icon is { } icon)
        {
            var iconRect = new Rect(lp.X - iconSize * 0.5f, topY, iconSize, iconSize);
            icon.Draw(dc, iconRect, new SvgRenderOptions
            {
                CurrentColor = fg,
                Opacity = opacity,
                ClipToViewport = false,
            });
            topY += iconSize + spacing;
        }

        if (labelLayout is not null)
        {
            Color textColor = opacity >= 0.999f ? fg : Oklch.WithAlpha(fg, fg.A * opacity);
            // Center the single-line layout around lp.X (account for centered alignment inside maxLabelWidth)
            float textX = lp.X - maxLabelWidth * 0.5f;
            labelLayout.Paint(dc, new Point(textX, topY), new Paint(textColor));
        }
    }

    private void DrawCenter(DrawingContext dc, TextEngine textEngine, in PaintState state)
    {
        var tokens = state.Tokens;
        var center = state.Center;
        float maxWidth = (float)Math.Max(20.0, 2.0 * (state.InnerRadius - state.CenterLabelPadding));
        float fontSize = (float)Math.Clamp(tokens.TypeSM, 12.0, 14.0);

        bool hasHighlight = state.IsCenterLabelVisible && !string.IsNullOrEmpty(state.HighlightedText);
        string currentText = hasHighlight ? state.HighlightedText! : state.CenterFallbackText;
        Color currentColor = hasHighlight ? tokens.Foreground : tokens.TextMuted;

        double swapT = Math.Clamp(state.CenterLabelSwapT, 0.0, 1.0);

        // Outgoing cross-fade label (matches ArcContentSwap Mode="Label")
        if (swapT < 0.99 && !string.IsNullOrEmpty(state.PreviousCenterText)
            && !string.Equals(state.PreviousCenterText, currentText, StringComparison.Ordinal))
        {
            double outAlpha = Math.Clamp(1.0 - swapT * 1.4, 0.0, 1.0);
            if (outAlpha > 0.01)
            {
                Color prevColor = state.PreviousCenterWasHighlight ? tokens.Foreground : tokens.TextMuted;
                DrawCenteredWrappedLabel(
                    dc,
                    textEngine,
                    state.PreviousCenterText!,
                    center,
                    maxWidth,
                    fontSize,
                    Oklch.WithAlpha(prevColor, prevColor.A * outAlpha),
                    yOffset: (float)(-2.5 * swapT));
            }
        }

        if (!string.IsNullOrEmpty(currentText))
        {
            double inAlpha = swapT >= 0.99 ? 1.0 : Math.Clamp(swapT, 0.0, 1.0);
            float yOffset = swapT >= 0.99 ? 0f : (float)((1.0 - swapT) * 2.5);
            DrawCenteredWrappedLabel(
                dc,
                textEngine,
                currentText,
                center,
                maxWidth,
                fontSize,
                Oklch.WithAlpha(currentColor, currentColor.A * inAlpha),
                yOffset);
        }
    }

    private void DrawCenteredWrappedLabel(
        DrawingContext dc,
        TextEngine textEngine,
        string text,
        Point center,
        float maxWidth,
        float fontSize,
        Color color,
        float yOffset)
    {
        var layout = GetCachedTextLayout(textEngine, text, maxWidth, fontSize, FontWeight.Medium, maxLines: 2);
        float x = center.X - maxWidth * 0.5f;
        float y = center.Y - layout.Height * 0.5f + yOffset;
        layout.Paint(dc, new Point(x, y), new Paint(color));
    }

    private void DrawCollapsedHub(DrawingContext dc, TextEngine textEngine, in PaintState state)
    {
        var tokens = state.Tokens;
        var center = state.Center;
        float r = (float)Math.Clamp(state.InnerRadius * 0.95, 28.0, 48.0);
        float opacity = (float)Math.Clamp(state.CollapsedHubOpacity, 0.0, 1.0);

        bool useLayer = opacity < 0.995f;
        if (useLayer)
        {
            dc.PushLayer(new LayerOptions(opacity));
        }

        var rect = new Rect(center.X - r, center.Y - r, r * 2f, r * 2f);
        var rr = new RoundRect(rect, r);
        if (tokens.IsDark)
        {
            dc.DrawBoxShadow(rr, s_floatingShadowDark);
        }
        else
        {
            dc.DrawBoxShadow(rr, s_floatingShadowLight2);
        }

        dc.FillRoundRect(rr, tokens.SurfaceRaised);
        dc.StrokeRoundRect(rr, tokens.Border, s_borderStroke);

        float iconSize = 18f;
        bool hasLabel = !string.IsNullOrEmpty(state.CenterFallbackText);
        float maxW = Math.Max(20f, r * 1.65f);
        TextLayout? labelLayout = hasLabel
            ? GetCachedTextLayout(textEngine, state.CenterFallbackText, maxW, 11f, FontWeight.Medium, maxLines: 1)
            : null;
        float totalH = iconSize + (labelLayout is not null ? 2f + labelLayout.Height : 0f);
        float topY = center.Y - totalH * 0.5f;

        ArcIcons.Menu.Draw(dc, new Rect(center.X - iconSize * 0.5f, topY, iconSize, iconSize), new SvgRenderOptions
        {
            CurrentColor = tokens.TextSecondary,
            ClipToViewport = false,
        });

        if (labelLayout is not null)
        {
            labelLayout.Paint(dc, new Point(center.X - maxW * 0.5f, topY + iconSize + 2f), new Paint(tokens.Foreground));
        }

        if (useLayer)
        {
            dc.PopLayer();
        }
    }

    private static void DrawGestureTrail(DrawingContext dc, IReadOnlyList<Point> trail, Color accent)
    {
        var pb = new PathBuilder();
        pb.MoveTo(trail[0]);
        for (int i = 1; i < trail.Count; i++)
        {
            pb.LineTo(trail[i]);
        }
        dc.StrokePath(pb.ToPath(), Oklch.WithAlpha(accent, 0.85), s_trailStroke);
        dc.FillCircle(trail[0], 3.5f, accent);
    }

    private TextLayout GetCachedTextLayout(
        TextEngine engine,
        string text,
        float maxWidth,
        float fontSize,
        FontWeight weight,
        int maxLines)
    {
        // Quantize width to 0.5px buckets so cache stays bounded and hits 100% during animations
        float quantizedW = MathF.Round(maxWidth * 2f) * 0.5f;
        var key = (text, quantizedW, fontSize, weight, maxLines);
        if (_textCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        if (_textCache.Count > 128)
        {
            _textCache.Clear();
        }

        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = Color.Black,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            TextAlign = TextAlign.Center,
            MaxLines = maxLines,
            Ellipsis = ParagraphStyle.HorizontalEllipsis,
        };
        var layout = engine.CreateLayout(text, para, quantizedW);
        _textCache[key] = layout;
        return layout;
    }

    private static Color BlendColor(Color a, Color b, double t)
    {
        if (t <= 0.001) return a;
        if (t >= 0.999) return b;
        float k = (float)t;
        return new Color(
            a.R + (b.R - a.R) * k,
            a.G + (b.G - a.G) * k,
            a.B + (b.B - a.B) * k,
            a.A + (b.A - a.A) * k);
    }
}
