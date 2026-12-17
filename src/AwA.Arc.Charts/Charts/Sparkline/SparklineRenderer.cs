using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// Zero-DOM-rebuild retained vector &amp; typography renderer for <see cref="Sparkline"/> on
/// AwAUI's <see cref="DrawingSurface"/>. Renders TKCode.Arc's <c>Sparkline</c> plot and optional
/// caption header with cached plot-local <see cref="VectorPath"/> curves/areas, cached vertical
/// gradient area washes, arc-length pen-stroke reveal, dimmed future scrub trail, crisp end-dot
/// halo / scrub handle, optional dashed reference line, optional min/max highlights, optional
/// floating scrub tooltip pill, and keyboard focus ring.
/// </summary>
internal sealed class SparklineRenderer
{
    private static readonly string[] s_fonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly float[] s_refDashes = [3.0f, 3.0f];

    private static readonly Stroke s_baselineStroke = new(1.0f);
    private static readonly Stroke s_crosshairStroke = new(1.0f);
    private static readonly Stroke s_referenceStroke = new(1.0f, StrokeCap.Butt, StrokeJoin.Miter, dashes: s_refDashes, dashOffset: 0f);
    private static readonly Stroke s_tooltipBorderStroke = new(1.0f);
    private static readonly Stroke s_focusRingStroke = new(2.0f);

    private static readonly BoxShadow s_tipShadowLight = new(0f, 6f, 16f, 0f, Color.FromRgba(0, 0, 0, 22));
    private static readonly BoxShadow s_tipShadowDark = new(0f, 8f, 20f, 0f, Color.FromRgba(0, 0, 0, 82));

    private readonly record struct TextCacheKey(string Text, float Size, bool Medium, int MaxWidthPx, bool Tabular);
    private readonly record struct AreaBrushKey(uint ColorRgba, int AlphaStep, int TopPx, int BottomPx);

    private Dictionary<TextCacheKey, TextLayout>? _textCache;
    private Dictionary<AreaBrushKey, Paint>? _areaPaintCache;
    private TextEngine? _lastTextEngine;

    private float _cachedStrokeWidth = -1f;
    private Stroke _cachedLineStroke = new(SparklineMath.StrokeWidth, StrokeCap.Round, StrokeJoin.Round);

    public readonly struct PaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required float PlotTop { get; init; }
        public required float PlotWidth { get; init; }
        public required float PlotHeight { get; init; }
        public required bool HasData { get; init; }
        public required Color ToneColor { get; init; }
        public required Color ToneTextColor { get; init; }
        public required float StrokeWidth { get; init; }
        public required bool ShowArea { get; init; }
        public required bool ShowBaseline { get; init; }
        public required bool ShowMinMax { get; init; }
        public required bool ShowTooltip { get; init; }
        public required bool ShowFocusRing { get; init; }
        public required VectorPath? LinePath { get; init; }
        public ReadOnlyMemory<Point> LinePoints { get; init; }
        public required VectorPath? AreaPath { get; init; }
        public required Point TipPoint { get; init; }
        public required double RevealProgress { get; init; }
        public required double RevealFade { get; init; }
        public required double CrosshairFraction { get; init; }
        public required float CrosshairY { get; init; }
        public required double ScrubOpacity { get; init; }
        public required double TrailOpacity { get; init; }
        public required double DotDiameter { get; init; }
        public required double DotOpacity { get; init; }
        public required double? ReferenceUnitY { get; init; }
        public required string? ReferenceLabel { get; init; }
        public required Color? ReferenceColor { get; init; }
        public required bool HasMinMaxPoints { get; init; }
        public required Point MinPoint { get; init; }
        public required Point MaxPoint { get; init; }
        public required bool HasCaption { get; init; }
        public required bool IsScrubbing { get; init; }
        public required string? CaptionLabel { get; init; }
        public required string? CaptionHeadline { get; init; }
        public required string? CaptionAside { get; init; }
        public required double CaptionRoll { get; init; }
        public required int CaptionDirection { get; init; }
        public required string? TooltipValue { get; init; }
        public required string? TooltipLabel { get; init; }
    }

    /// <summary>Builds a plot-local open polyline <see cref="VectorPath"/> from <paramref name="points"/>.</summary>
    public static VectorPath? BuildLinePath(ReadOnlySpan<Point> points) =>
        points.Length < 2 ? null : new PathBuilder().AddPolyline(points).ToPath();

    /// <summary>Builds a plot-local closed area <see cref="VectorPath"/> from <paramref name="points"/> down to <paramref name="plotHeight"/>.</summary>
    public static VectorPath? BuildAreaPath(ReadOnlySpan<Point> points, float plotHeight)
    {
        if (points.Length < 2) return null;
        var pb = new PathBuilder();
        pb.MoveTo(points[0]);
        for (int i = 1; i < points.Length; i++)
        {
            pb.LineTo(points[i]);
        }
        pb.LineTo(points[^1].X, plotHeight);
        pb.LineTo(points[0].X, plotHeight);
        pb.Close();
        return pb.ToPath();
    }

    public void Render(DrawingContext dc, TextEngine textEngine, Rect bounds, in PaintState state)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f || state.PlotWidth <= 1f || state.PlotHeight <= 1f)
        {
            return;
        }

        var tokens = state.Tokens;
        float ox = bounds.Left;
        float oy = bounds.Top;

        // 1. Optional TKCode.Arc caption header (Label | Headline | Aside) — zero DOM rebuilds while scrubbing
        if (state.HasCaption)
        {
            DrawCaption(dc, textEngine, ox, oy, state.PlotWidth, in state);
        }

        // 2. Plot region translated to (ox, oy + PlotTop) so cached plot-local VectorPaths never rebuild on layout shifts
        float plotOy = oy + state.PlotTop;
        float w = state.PlotWidth;
        float h = state.PlotHeight;

        dc.Save();
        dc.Translate(ox, plotOy);

        bool pushedFade = state.RevealFade < 0.999;
        if (pushedFade)
        {
            dc.PushLayer(new LayerOptions((float)Math.Clamp(state.RevealFade, 0.0, 1.0), BlendMode.SrcOver, new Rect(-16f, -16f, w + 32f, h + 32f)));
        }

        try
        {
            double progress = Math.Clamp(state.RevealProgress, 0.0, 1.0);
            float cx = (float)(state.CrosshairFraction * w);
            float cy = state.CrosshairY;

            // 2a. Translucent vertical gradient area wash following the pen tip
            if (state.HasData && state.ShowArea && state.AreaPath is { } areaPath && progress > 0.001)
            {
                float revealClipW = progress >= 0.9995
                    ? w + 32f
                    : MathF.Max(0f, state.TipPoint.X + 16f);

                dc.Save();
                dc.ClipRect(new Rect(-16f, -16f, revealClipW, h + 32f), antiAlias: true);
                double topAlpha = tokens.IsDark ? 0.20 : 0.15;
                var areaPaint = GetAreaPaint(state.ToneTextColor, topAlpha, (float)SparklineMath.Inset, h);
                dc.FillPath(areaPath, areaPaint);
                dc.Restore();
            }

            // 2b. Optional bottom hairline baseline (1:1 TKCode.Arc)
            if (state.ShowBaseline)
            {
                float baseY = h - 0.5f;
                dc.DrawLine(new Point(0f, baseY), new Point(w, baseY), tokens.Border, s_baselineStroke);
            }

            // 2c. Optional horizontal dashed reference / target line
            if (state.HasData && state.ReferenceUnitY.HasValue)
            {
                float refY = MathF.Round((float)SparklineMath.ToY(state.ReferenceUnitY.Value, h)) + 0.5f;
                Color refColor = state.ReferenceColor ?? Oklch.WithAlpha(tokens.BorderStrong, tokens.IsDark ? 0.85 : 0.78);
                dc.DrawLine(new Point(0f, refY), new Point(w, refY), refColor, s_referenceStroke);

                if (!string.IsNullOrEmpty(state.ReferenceLabel))
                {
                    var labelLayout = GetLayout(textEngine, state.ReferenceLabel!, 10f, medium: true, tabular: true);
                    float lx = MathF.Max(0f, w - labelLayout.Width - 2f);
                    float ly = refY - labelLayout.Height - 2f;
                    if (ly < 0f) ly = refY + 2f;
                    labelLayout.Paint(dc, new Point(MathF.Round(lx), MathF.Round(ly)), new Paint(tokens.TextMuted));
                }
            }

            // 2d. Curve stroke: dimmed future trail + active lit stroke up to cursor/pen tip
            if (state.HasData && (state.LinePath is not null || state.LinePoints.Length >= 2))
            {
                Stroke lineStroke = GetLineStroke(state.StrokeWidth);
                double trail = Math.Clamp(state.TrailOpacity, 0.0, 1.0);
                var polySpan = state.LinePoints.Span;
                bool usePolyline = polySpan.Length >= 2;
                if (trail > 0.001)
                {
                    float trailLeft = cx + (float)SparklineMath.Cap;
                    dc.Save();
                    dc.ClipRect(new Rect(trailLeft, -16f, MathF.Max(0f, w + 32f - trailLeft), h + 32f), antiAlias: true);
                    Color trailColor = trail >= 0.999 ? tokens.BorderStrong : Oklch.WithAlpha(tokens.BorderStrong, tokens.BorderStrong.A * trail);
                    if (usePolyline) dc.DrawPolyline(polySpan, trailColor, lineStroke);
                    else dc.StrokePath(state.LinePath!, trailColor, lineStroke);
                    dc.Restore();
                }

                if (progress > 0.001)
                {
                    float right = progress >= 0.9995
                        ? cx + (float)SparklineMath.Cap
                        : MathF.Min(cx + (float)SparklineMath.Cap, state.TipPoint.X);

                    dc.Save();
                    dc.ClipRect(new Rect(-16f, -16f, MathF.Max(0f, right + 16f), h + 32f), antiAlias: true);
                    if (usePolyline) dc.DrawPolyline(polySpan, state.ToneColor, lineStroke);
                    else dc.StrokePath(state.LinePath!, state.ToneColor, lineStroke);
                    dc.Restore();

                    // Round pen-tip cap while drawing so the clip edge reads as a drawn pen stroke (1:1 TKCode.Arc)
                    if (progress < 0.9995)
                    {
                        dc.FillCircle(state.TipPoint, state.StrokeWidth * 0.5f, state.ToneColor);
                    }
                }
            }

            // 2e. Optional Min/Max extremum highlights
            if (state.HasData && state.ShowMinMax && state.HasMinMaxPoints && progress > 0.85)
            {
                double mmAlpha = progress >= 0.999 ? 1.0 : Math.Clamp((progress - 0.85) / 0.15, 0.0, 1.0);
                Color surfaceRing = mmAlpha >= 0.999 ? tokens.Surface : Oklch.WithAlpha(tokens.Surface, mmAlpha);
                Color minColor = mmAlpha >= 0.999 ? tokens.Danger : Oklch.WithAlpha(tokens.Danger, mmAlpha);
                Color maxColor = mmAlpha >= 0.999 ? tokens.Success : Oklch.WithAlpha(tokens.Success, mmAlpha);

                dc.FillCircle(state.MinPoint, 3.6f, surfaceRing);
                dc.FillCircle(state.MinPoint, 2.3f, minColor);
                dc.FillCircle(state.MaxPoint, 3.6f, surfaceRing);
                dc.FillCircle(state.MaxPoint, 2.3f, maxColor);
            }

            // 2f. Vertical scrub crosshair hairline (1:1 TKCode.Arc)
            double scrub = Math.Clamp(state.ScrubOpacity, 0.0, 1.0);
            if (state.HasData && scrub > 0.001)
            {
                float hx = MathF.Round(cx) + 0.5f;
                Color hairColor = scrub >= 0.999 ? tokens.BorderStrong : Oklch.WithAlpha(tokens.BorderStrong, tokens.BorderStrong.A * scrub);
                dc.DrawLine(new Point(hx, 0f), new Point(hx, h), hairColor, s_crosshairStroke);
            }

            // 2g. End dot with halo / active scrub handle (7px at rest, 10px while scrubbing)
            double dotOp = Math.Clamp(state.DotOpacity, 0.0, 1.0);
            if (state.HasData && state.DotDiameter > 0.01 && dotOp > 0.001)
            {
                var dotCenter = new Point(cx, cy);
                float radius = (float)(state.DotDiameter * 0.5);
                Color halo = Oklch.WithAlpha(state.ToneColor, (tokens.IsDark ? 0.28 : 0.22) * dotOp);
                Color sep = dotOp >= 0.999 ? tokens.Surface : Oklch.WithAlpha(tokens.Surface, dotOp);
                Color core = dotOp >= 0.999 ? state.ToneColor : Oklch.WithAlpha(state.ToneColor, dotOp);

                dc.FillCircle(dotCenter, radius + 3.0f, halo);
                dc.FillCircle(dotCenter, radius + 1.25f, sep);
                dc.FillCircle(dotCenter, radius, core);
            }

            // 2h. Optional compact floating scrub tooltip pill (ClipToBounds=false on DrawingSurface)
            if (state.HasData && state.ShowTooltip && scrub > 0.001 && !string.IsNullOrEmpty(state.TooltipValue))
            {
                DrawTooltipPill(dc, textEngine, w, h, cx, cy, scrub, in state);
            }

            // 2i. Keyboard focus ring (1:1 TKCode.Arc)
            if (state.ShowFocusRing)
            {
                var focusRect = new Rect(-4f, -4f, w + 8f, h + 8f);
                dc.StrokeRoundRect(new RoundRect(focusRect, 8f), tokens.FocusRing, s_focusRingStroke);
            }
        }
        finally
        {
            if (pushedFade)
            {
                dc.PopLayer();
            }
            dc.Restore();
        }
    }

    private void DrawCaption(DrawingContext dc, TextEngine engine, float ox, float oy, float width, in PaintState state)
    {
        var tokens = state.Tokens;
        float sizeXS = (float)(tokens.TypeXS > 0 ? tokens.TypeXS : 12.0);
        float sizeSM = (float)(tokens.TypeSM > 0 ? tokens.TypeSM : 14.0);
        float sizeLG = (float)(tokens.TypeLG > 0 ? tokens.TypeLG : 18.0);
        float rowBottom = oy + SparklineMath.CaptionRowHeight;

        // Subtle vertical roll animation on caption swap (0 DOM rebuilds)
        double roll = Math.Clamp(state.CaptionRoll, 0.0, 1.0);
        float rollOffset = (float)((1.0 - roll) * 4.0 * state.CaptionDirection);
        double rollAlpha = 0.35 + 0.65 * roll;

        float rightEdge = ox + width;

        // Column 2 (rightmost): Aside (Change at rest in ToneTextColor, scrubbed label/index in TextSecondary)
        if (!string.IsNullOrEmpty(state.CaptionAside))
        {
            var asideLayout = GetLayout(engine, state.CaptionAside!, sizeXS, medium: true, tabular: true);
            float ax = rightEdge - asideLayout.Width;
            float ay = rowBottom - asideLayout.Height - 2f + rollOffset;
            Color baseAsideColor = state.IsScrubbing ? tokens.TextSecondary : state.ToneTextColor;
            Color asideColor = rollAlpha >= 0.999 ? baseAsideColor : Oklch.WithAlpha(baseAsideColor, baseAsideColor.A * rollAlpha);
            asideLayout.Paint(dc, new Point(MathF.Round(ax), MathF.Round(ay)), new Paint(asideColor));
            rightEdge = ax - 8f;
        }

        // Column 1: Headline (Value at rest, formatted scrubbed point while scrubbing)
        if (!string.IsNullOrEmpty(state.CaptionHeadline))
        {
            var headLayout = GetLayout(engine, state.CaptionHeadline!, sizeLG, medium: true, tabular: true);
            float hx = rightEdge - headLayout.Width;
            float hy = rowBottom - headLayout.Height + rollOffset;
            Color headColor = rollAlpha >= 0.999 ? tokens.Foreground : Oklch.WithAlpha(tokens.Foreground, tokens.Foreground.A * rollAlpha);
            headLayout.Paint(dc, new Point(MathF.Round(hx), MathF.Round(hy)), new Paint(headColor));
            rightEdge = hx - 8f;
        }

        // Column 0 (leftmost): Label in TextSecondary
        if (!string.IsNullOrEmpty(state.CaptionLabel))
        {
            float maxLabelW = MathF.Max(16f, rightEdge - ox);
            var labelLayout = GetLayout(engine, state.CaptionLabel!, sizeSM, medium: false, maxWidth: maxLabelW);
            float ly = rowBottom - labelLayout.Height - 1f;
            labelLayout.Paint(dc, new Point(MathF.Round(ox), MathF.Round(ly)), new Paint(tokens.TextSecondary));
        }
    }

    private void DrawTooltipPill(
        DrawingContext dc,
        TextEngine engine,
        float plotW,
        float plotH,
        float cx,
        float cy,
        double scrubOpacity,
        in PaintState state)
    {
        var tokens = state.Tokens;
        float sizeXS = (float)(tokens.TypeXS > 0 ? tokens.TypeXS : 11.5);
        var valLayout = GetLayout(engine, state.TooltipValue!, sizeXS, medium: true, tabular: true);
        TextLayout? lblLayout = !string.IsNullOrEmpty(state.TooltipLabel)
            ? GetLayout(engine, state.TooltipLabel!, sizeXS - 1f, medium: false, tabular: true)
            : null;

        const float padX = 8f;
        const float padY = 4f;
        const float gap = 6f;

        float contentW = valLayout.Width + (lblLayout is not null ? gap + lblLayout.Width : 0f);
        float contentH = MathF.Max(valLayout.Height, lblLayout?.Height ?? 0f);
        float pillW = MathF.Ceiling(contentW + padX * 2f);
        float pillH = MathF.Ceiling(contentH + padY * 2f);

        float px = Math.Clamp(cx - pillW * 0.5f, 0f, MathF.Max(0f, plotW - pillW));
        float py = cy - pillH - 12f;
        if (py < -pillH - 4f)
        {
            py = MathF.Min(plotH + 6f, cy + 12f);
        }

        var rect = new Rect(MathF.Round(px), MathF.Round(py), pillW, pillH);
        var rr = new RoundRect(rect, 8f);

        bool pushed = scrubOpacity < 0.999;
        if (pushed)
        {
            dc.PushLayer(new LayerOptions((float)scrubOpacity, BlendMode.SrcOver, new Rect(rect.Left - 24f, rect.Top - 24f, rect.Width + 48f, rect.Height + 48f)));
        }

        try
        {
            dc.DrawBoxShadow(rr, tokens.IsDark ? s_tipShadowDark : s_tipShadowLight);
            dc.FillRoundRect(rr, tokens.SurfaceRaised);
            dc.StrokeRoundRect(rr, tokens.Border, s_tooltipBorderStroke);

            float textX = rect.Left + padX;
            valLayout.Paint(dc, new Point(textX, rect.Top + (pillH - valLayout.Height) * 0.5f), new Paint(tokens.Foreground));
            if (lblLayout is not null)
            {
                lblLayout.Paint(dc, new Point(textX + valLayout.Width + gap, rect.Top + (pillH - lblLayout.Height) * 0.5f), new Paint(tokens.TextMuted));
            }
        }
        finally
        {
            if (pushed)
            {
                dc.PopLayer();
            }
        }
    }

    private Stroke GetLineStroke(float width)
    {
        float clamped = MathF.Max(0.75f, float.IsFinite(width) ? width : SparklineMath.StrokeWidth);
        if (MathF.Abs(_cachedStrokeWidth - clamped) > 0.001f)
        {
            _cachedStrokeWidth = clamped;
            _cachedLineStroke = new Stroke(clamped, StrokeCap.Round, StrokeJoin.Round);
        }
        return _cachedLineStroke;
    }

    private TextLayout GetLayout(TextEngine engine, string text, float size, bool medium = false, float maxWidth = float.PositiveInfinity, bool tabular = false)
    {
        _textCache ??= new Dictionary<TextCacheKey, TextLayout>(16);
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _textCache.Clear();
        }
        if (_textCache.Count > 128)
        {
            _textCache.Clear();
        }

        int maxWKey = float.IsFinite(maxWidth) ? Math.Max(1, (int)MathF.Floor(maxWidth)) : 0;
        var key = new TextCacheKey(text, size, medium, maxWKey, tabular);
        if (!_textCache.TryGetValue(key, out var layout))
        {
            var style = new TextStyle
            {
                FontFamilies = s_fonts,
                FontSize = size,
                FontWeight = medium ? FontWeight.Medium : FontWeight.Normal,
                Color = Color.Black,
                Features = tabular ? s_tabularFeatures : Array.Empty<FontFeature>(),
            };
            layout = engine.CreateLayout(text, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, maxWKey > 0 ? maxWKey : float.PositiveInfinity);
            _textCache[key] = layout;
        }
        return layout;
    }

    private Paint GetAreaPaint(Color baseColor, double topAlpha, float topY, float bottomY)
    {
        _areaPaintCache ??= new Dictionary<AreaBrushKey, Paint>(8);
        if (_areaPaintCache.Count > 32)
        {
            _areaPaintCache.Clear();
        }
        int alphaStep = Math.Clamp((int)Math.Round(topAlpha * 64.0), 0, 64);
        int topPx = (int)MathF.Round(topY);
        int botPx = (int)MathF.Round(bottomY);
        uint rgba = PackColor(baseColor);
        var key = new AreaBrushKey(rgba, alphaStep, topPx, botPx);

        if (!_areaPaintCache.TryGetValue(key, out var paint))
        {
            double qa = alphaStep / 64.0;
            var brush = new LinearGradientBrush(
                new Point(0f, topPx),
                new Point(0f, MathF.Max(topPx + 1f, botPx)),
                [
                    new GradientStop(0.0f, Oklch.WithAlpha(baseColor, qa)),
                    new GradientStop(0.80f, Oklch.WithAlpha(baseColor, qa * 0.16)),
                    new GradientStop(1.0f, Oklch.WithAlpha(baseColor, 0.0)),
                ]);
            paint = new Paint(brush);
            _areaPaintCache[key] = paint;
        }
        return paint;
    }

    private static uint PackColor(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (a << 24) | (r << 16) | (g << 8) | b;
    }
}
