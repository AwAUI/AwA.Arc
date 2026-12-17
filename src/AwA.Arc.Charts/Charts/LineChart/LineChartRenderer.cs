using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// High-craft, zero-DOM-rebuild retained vector &amp; typography renderer for <see cref="LineChart"/>
/// on AwAUI's <see cref="DrawingSurface"/>, reproducing TKCode.Arc's <c>LineChart.cs</c>,
/// <c>ChartValueAxis</c>, <c>ChartCategoryAxis</c>, and <c>ChartTooltip</c> visuals 1:1 with
/// cached <see cref="VectorPath"/> curves, cached vertical gradient area washes, glowing focus-ring
/// crosshair dots, and pre-allocated scratch buffers.
/// </summary>
internal sealed class LineChartRenderer
{
    private const float TooltipRadius = 14.0f;
    private const float TooltipPadX = 12.0f;
    private const float TooltipPadY = 10.0f;
    private const float TooltipLineGap = 4.0f;
    private const float TooltipMinWidth = 140.0f;
    private const float TooltipMaxWidth = 220.0f;

    private static readonly string[] s_fonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly float[] s_lineDashes = [4.0f, 5.0f];

    private static readonly Stroke s_gridStroke = new(1.0f);
    private static readonly Stroke s_baselineStroke = new(1.0f);
    private static readonly Stroke s_crosshairStroke = new(1.0f);
    private static readonly Stroke s_solidStroke = new(LineChartMath.StrokeWidth, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_solidEmphasisStroke = new(LineChartMath.StrokeWidth + 0.45f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_dashedStroke = new(LineChartMath.DashedStrokeWidth, StrokeCap.Round, StrokeJoin.Round, dashes: s_lineDashes, dashOffset: 0f);
    private static readonly Stroke s_dashedEmphasisStroke = new(LineChartMath.DashedStrokeWidth + 0.4f, StrokeCap.Round, StrokeJoin.Round, dashes: s_lineDashes, dashOffset: 0f);
    private static readonly Stroke s_tooltipBorderStroke = new(1.0f);
    private static readonly Stroke s_focusRingStroke = new(2.0f);

    // Floating shadows matching ArcDesignTokens.ShadowFloating
    private static readonly BoxShadow s_tipShadowLight1 = new(0f, 12f, 32f, 0f, Color.FromRgba(0, 0, 0, 22));
    private static readonly BoxShadow s_tipShadowLight2 = new(0f, 2f, 6f, 0f, Color.FromRgba(0, 0, 0, 12));
    private static readonly BoxShadow s_tipShadowDark1 = new(0f, 14f, 36f, 0f, Color.FromRgba(0, 0, 0, 88));
    private static readonly BoxShadow s_tipShadowDark2 = new(0f, 2f, 8f, 0f, Color.FromRgba(0, 0, 0, 48));

    private readonly record struct TextCacheKey(string Text, float Size, bool Medium, int MaxWidthPx, bool Tabular);
    private readonly record struct AreaBrushKey(uint ColorRgba, int AlphaStep, int TopPx, int BottomPx);

    private readonly Dictionary<TextCacheKey, TextLayout> _textCache = new();
    private readonly Dictionary<AreaBrushKey, Paint> _areaPaintCache = new();
    private TextEngine? _lastTextEngine;
    private Paint? _skeletonPaint;
    private Color _skeletonFg;
    private int _skeletonTopPx = -1;
    private int _skeletonBotPx = -1;

    public readonly struct SeriesVisual
    {
        public required string Key { get; init; }
        public required string Name { get; init; }
        public required Color Color { get; init; }
        public required bool IsDashed { get; init; }
        public required bool HasArea { get; init; }
        public required bool IsPrimaryArea { get; init; }
        public required double Presence { get; init; }
        public required VectorPath? LinePath { get; init; }
        public required VectorPath? AreaPath { get; init; }
        public required Point[]? VertexDots { get; init; }
        public required int VertexDotCount { get; init; }
    }

    public readonly struct CrosshairDot
    {
        public required Color Color { get; init; }
        public required Point Position { get; init; }
        public required double Opacity { get; init; }
    }

    public readonly struct TooltipRow
    {
        public required Color Swatch { get; init; }
        public required bool IsDashed { get; init; }
        public required string Name { get; init; }
        public required string Value { get; init; }
        public required double Emphasis { get; init; } // 1 = highlighted, -1 = dimmed, 0 = normal
    }

    public readonly struct PaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required double PlotWidth { get; init; }
        public required double PlotHeight { get; init; }
        public required bool HasData { get; init; }
        public required int VisibleSeriesCount { get; init; }
        public required bool IsLoading { get; init; }
        public required double BreathOpacity { get; init; }
        public required string EmptyMessage { get; init; }
        public required bool ShowGrid { get; init; }
        public required bool ShowYAxis { get; init; }
        public required bool ShowXAxis { get; init; }
        public required bool ShowDots { get; init; }
        public required double RevealProgress { get; init; }
        public required LineChartMath.ValueAxisState Axis { get; init; }
        public required SeriesVisual[] Series { get; init; }
        public required string? HighlightedSeriesKey { get; init; }
        public required double Spotlight { get; init; }
        public required double CrosshairFraction { get; init; }
        public required double ScrubOpacity { get; init; }
        public required CrosshairDot[] CrosshairDots { get; init; }
        public required int CrosshairDotCount { get; init; }
        public required int? ActiveIndex { get; init; }
        public required IReadOnlyList<string>? Labels { get; init; }
        public required List<int> AxisPicks { get; init; }
        public required bool ShowFocusRing { get; init; }
        public required double TooltipOpacity { get; init; }
        public required Point TooltipOrigin { get; init; }
        public required Size TooltipSize { get; init; }
        public required string TooltipTitle { get; init; }
        public required List<TooltipRow> TooltipRows { get; init; }
    }

    public TextLayout GetLayout(TextEngine engine, string text, float size, bool medium = false, float maxWidth = float.PositiveInfinity, bool tabular = false)
    {
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _textCache.Clear();
        }
        if (_textCache.Count > 512)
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
            float widthLimit = maxWKey > 0 ? maxWKey : float.PositiveInfinity;
            layout = engine.CreateLayout(text, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, widthLimit);
            _textCache[key] = layout;
        }
        return layout;
    }

    /// <summary>Builds an open polyline <see cref="VectorPath"/> from <paramref name="points"/>.</summary>
    public static VectorPath? BuildLinePath(ReadOnlySpan<Point> points) =>
        points.Length < 2 ? null : new PathBuilder().AddPolyline(points).ToPath();

    /// <summary>Builds a closed area <see cref="VectorPath"/> beneath <paramref name="points"/> down to <paramref name="baselineY"/>.</summary>
    public static VectorPath? BuildAreaPath(ReadOnlySpan<Point> points, float baselineY)
    {
        if (points.Length < 2)
        {
            return null;
        }
        var pb = new PathBuilder();
        pb.MoveTo(points[0]);
        for (int i = 1; i < points.Length; i++)
        {
            pb.LineTo(points[i]);
        }
        pb.LineTo(points[^1].X, baselineY);
        pb.LineTo(points[0].X, baselineY);
        pb.Close();
        return pb.ToPath();
    }

    /// <summary>Measures the floating tooltip card size matching TKCode.Arc <c>ChartTooltip.Measure</c>.</summary>
    public Size MeasureTooltip(
        TextEngine engine,
        ArcDesignTokens tokens,
        string title,
        List<TooltipRow> rows,
        double availableWidth)
    {
        float sizeXS = (float)(tokens.TypeXS > 0 ? tokens.TypeXS : 12.0);
        float sizeSM = (float)(tokens.TypeSM > 0 ? tokens.TypeSM : 13.0);
        double maxWidth = Math.Max(60.0, Math.Min(TooltipMaxWidth, availableWidth));

        double contentW = 0.0;
        double contentH = 0.0;
        int lineCount = 0;

        if (!string.IsNullOrEmpty(title))
        {
            var titleLayout = GetLayout(engine, title, sizeXS, medium: false, tabular: true);
            contentW = Math.Max(contentW, titleLayout.Width);
            contentH += sizeXS * 1.4 + 2.0;
            lineCount++;
        }

        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var nameLayout = GetLayout(engine, row.Name, sizeSM, medium: false);
            var valLayout = GetLayout(engine, row.Value, sizeSM, medium: true, tabular: true);
            double rowW = 10.0 + 8.0 + nameLayout.Width + 16.0 + valLayout.Width;
            double rowH = sizeSM * 1.4;
            contentW = Math.Max(contentW, rowW);
            contentH += rowH + (lineCount > 0 ? TooltipLineGap : 0.0);
            lineCount++;
        }

        double minW = Math.Min(TooltipMinWidth, maxWidth);
        double finalW = Math.Clamp(contentW + TooltipPadX * 2.0, minW, maxWidth);
        double finalH = contentH + TooltipPadY * 2.0;
        return new Size((float)Math.Ceiling(finalW), (float)Math.Ceiling(finalH));
    }

    public void Render(DrawingContext dc, TextEngine textEngine, Rect bounds, in PaintState state)
    {
        if (bounds.Width <= 2f || bounds.Height <= 2f || state.PlotWidth <= 1.0)
        {
            return;
        }

        var tokens = state.Tokens;
        float ox = bounds.Left;
        float oy = bounds.Top;
        float plotW = (float)state.PlotWidth;
        float plotH = (float)Math.Max(1.0, state.PlotHeight);

        // 1. Value axis gridlines & right-hand gutter Y tick labels
        DrawValueAxis(dc, textEngine, ox, oy, plotW, plotH, in state);

        // 2. Crisp baseline
        float baselineY = oy + plotH - 0.5f;
        dc.DrawLine(new Point(ox, baselineY), new Point(ox + plotW, baselineY), tokens.BorderStrong, s_baselineStroke);

        // 3. Crosshair vertical rule
        if (state.ScrubOpacity > 0.001 && state.HasData)
        {
            float cx = ox + MathF.Round((float)(state.CrosshairFraction * plotW)) + 0.5f;
            Color hairColor = Oklch.WithAlpha(tokens.BorderStrong, 0.72 * state.ScrubOpacity);
            dc.DrawLine(new Point(cx, oy + (float)LineChartMath.TopPad - 4f), new Point(cx, oy + plotH), hairColor, s_crosshairStroke);
        }

        // 4. Series curves, gradient area washes, optional vertex dots, and glowing crosshair dots
        if (state.HasData && state.Series.Length > 0)
        {
            DrawSeries(dc, ox, oy, plotW, plotH, in state);

            // Crosshair glowing focus-ring dots on every visible series
            if (state.ScrubOpacity > 0.001 && state.CrosshairDotCount > 0)
            {
                DrawCrosshairDots(dc, ox, oy, in state);
            }
        }

        // 5. Category / time X axis beneath the plot
        if (state.ShowXAxis && state.HasData && state.Labels is { Count: > 0 } && state.AxisPicks.Count > 0)
        {
            DrawCategoryAxis(dc, textEngine, ox, oy, plotW, plotH, state.Labels, state.AxisPicks, state.ActiveIndex, tokens);
        }

        // 6. Empty / loading / all-hidden states
        if (!state.HasData || state.VisibleSeriesCount == 0)
        {
            if (state.IsLoading && !state.HasData)
            {
                DrawSkeleton(dc, ox, oy, plotW, plotH, tokens, state.BreathOpacity);
            }
            else
            {
                float sizeSM = (float)(tokens.TypeSM > 0 ? tokens.TypeSM : 13.0);
                var msg = GetLayout(textEngine, state.EmptyMessage, sizeSM, medium: false);
                float mx = ox + (plotW - msg.Width) * 0.5f;
                float my = oy + (plotH - msg.Height) * 0.5f;
                msg.Paint(dc, new Point(MathF.Round(mx), MathF.Round(my)), new Paint(tokens.TextMuted));
            }
        }

        // 7. Keyboard focus ring around plot
        if (state.ShowFocusRing)
        {
            var focusRect = new Rect(ox + 1f, oy + 1f, MathF.Max(2f, plotW - 2f), MathF.Max(2f, plotH - 2f));
            dc.StrokeRoundRect(new RoundRect(focusRect, 8f), tokens.FocusRing, s_focusRingStroke);
        }

        // 8. Spring-gliding multi-series floating tooltip card
        if (state.TooltipOpacity > 0.001 && state.TooltipRows.Count > 0)
        {
            DrawTooltip(dc, textEngine, ox, oy, in state);
        }
    }

    private void DrawValueAxis(
        DrawingContext dc,
        TextEngine textEngine,
        float ox,
        float oy,
        float plotW,
        float plotH,
        in PaintState state)
    {
        if (!state.ShowGrid && !state.ShowYAxis)
        {
            return;
        }

        var tokens = state.Tokens;
        var entries = state.Axis.Entries;
        float sizeXS = (float)(tokens.TypeXS > 0 ? tokens.TypeXS : 12.0);
        float labelX = ox + plotW + 10f;
        Span<LineSegment> gridLines = stackalloc LineSegment[32];
        int gridCount = 0;

        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            double opacity = Math.Clamp(entry.Opacity.Value, 0.0, 1.0);
            if (opacity <= 0.001)
            {
                continue;
            }

            float localY = (float)state.Axis.Row(entry.Value, LineChartMath.TopPad, plotH);
            float y = oy + localY;

            if (state.ShowGrid && localY < plotH - 1.0f && localY >= -0.5f)
            {
                if (opacity >= 0.999 && gridCount < gridLines.Length)
                {
                    gridLines[gridCount++] = new LineSegment(new Point(ox, y), new Point(ox + plotW, y));
                }
                else
                {
                    Color gridColor = opacity >= 0.999 ? tokens.Border : Oklch.WithAlpha(tokens.Border, tokens.Border.A * opacity);
                    dc.DrawLine(new Point(ox, y), new Point(ox + plotW, y), gridColor, s_gridStroke);
                }
            }

            if (state.ShowYAxis && localY >= -8.0f && localY <= plotH + 8.0f)
            {
                var layout = GetLayout(textEngine, entry.Label, sizeXS, medium: false, tabular: true);
                Color labelColor = opacity >= 0.999 ? tokens.TextMuted : Oklch.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * opacity);
                layout.Paint(dc, new Point(MathF.Round(labelX), MathF.Round(y - layout.Height * 0.5f)), new Paint(labelColor));
            }
        }

        if (gridCount > 0)
        {
            dc.DrawLines(gridLines[..gridCount], tokens.Border, s_gridStroke);
        }
    }

    private void DrawSeries(
        DrawingContext dc,
        float ox,
        float oy,
        float plotW,
        float plotH,
        in PaintState state)
    {
        var tokens = state.Tokens;
        double reveal = Math.Clamp(state.RevealProgress, 0.0, 1.0);
        double globalOpacity = Math.Clamp(state.BreathOpacity, 0.0, 1.0);
        if (reveal <= 0.0005 || globalOpacity <= 0.001)
        {
            return;
        }

        string? highlighted = state.HighlightedSeriesKey;
        double spotlight = Math.Clamp(state.Spotlight, 0.0, 1.0);

        dc.Save();
        if (ox != 0f || oy != 0f)
        {
            dc.Translate(ox, oy);
        }

        // Pen-stroke reveal clip (matches TKCode.Arc: Rect(-8, -16, reveal * (width + 16), height + 32))
        if (reveal < 0.9995)
        {
            float clipW = MathF.Max(0f, (float)(reveal * (plotW + 16.0)));
            dc.ClipRect(new Rect(-8f, -16f, clipW, plotH + 32f), antiAlias: true);
        }

        bool pushedGlobal = globalOpacity < 0.999;
        if (pushedGlobal)
        {
            dc.PushLayer(new LayerOptions((float)globalOpacity, BlendMode.SrcOver, new Rect(-12f, -16f, plotW + 24f, plotH + 32f)));
        }

        try
        {
            var seriesList = state.Series;
            int emphasizedIndex = -1;

            // Pass 1: non-emphasized series (or all series when no legend spotlight)
            for (int s = 0; s < seriesList.Length; s++)
            {
                var item = seriesList[s];
                if (item.Presence <= 0.001 || item.LinePath is null)
                {
                    continue;
                }
                bool isHighlighted = highlighted is not null && string.Equals(highlighted, item.Key, StringComparison.Ordinal);
                if (isHighlighted)
                {
                    emphasizedIndex = s;
                    continue;
                }

                double dimFactor = highlighted is not null ? (1.0 - 0.68 * spotlight) : 1.0;
                double effectiveAlpha = Math.Clamp(item.Presence * dimFactor, 0.0, 1.0);
                DrawSingleSeries(dc, in item, effectiveAlpha, emphasized: false, state.ShowDots, plotH, tokens);
            }

            // Pass 2: spotlighted series drawn on top so its curve & gradient wash stay completely crisp
            if (emphasizedIndex >= 0)
            {
                var item = seriesList[emphasizedIndex];
                if (item.Presence > 0.001 && item.LinePath is not null)
                {
                    double effectiveAlpha = Math.Clamp(item.Presence, 0.0, 1.0);
                    DrawSingleSeries(dc, in item, effectiveAlpha, emphasized: spotlight > 0.2, state.ShowDots, plotH, tokens);
                }
            }
        }
        finally
        {
            if (pushedGlobal)
            {
                dc.PopLayer();
            }
            dc.Restore();
        }
    }

    private void DrawSingleSeries(
        DrawingContext dc,
        in SeriesVisual item,
        double alpha,
        bool emphasized,
        bool showDots,
        float plotH,
        ArcDesignTokens tokens)
    {
        if (alpha <= 0.001 || item.LinePath is null)
        {
            return;
        }

        // Gradient area wash beneath the line (cached LinearGradientBrush)
        if (item.HasArea && item.AreaPath is { } areaPath)
        {
            double baseTopAlpha = item.IsPrimaryArea
                ? (tokens.IsDark ? 0.22 : 0.16)
                : (tokens.IsDark ? 0.13 : 0.09);
            if (emphasized)
            {
                baseTopAlpha = Math.Min(0.28, baseTopAlpha * 1.25);
            }
            double areaTopAlpha = baseTopAlpha * alpha;
            if (areaTopAlpha > 0.002)
            {
                var areaPaint = GetAreaPaint(item.Color, areaTopAlpha, (float)LineChartMath.TopPad, plotH);
                dc.FillPath(areaPath, areaPaint);
            }
        }

        // Crisp line stroke
        Color strokeColor = alpha >= 0.999
            ? item.Color
            : Oklch.WithAlpha(item.Color, item.Color.A * alpha);
        Stroke stroke = item.IsDashed
            ? (emphasized ? s_dashedEmphasisStroke : s_dashedStroke)
            : (emphasized ? s_solidEmphasisStroke : s_solidStroke);
        dc.StrokePath(item.LinePath, strokeColor, stroke);

        // Optional resting vertex dots
        if (showDots && item.VertexDots is { } dots && item.VertexDotCount > 0)
        {
            Color surfaceRing = alpha >= 0.999 ? tokens.Surface : Oklch.WithAlpha(tokens.Surface, tokens.Surface.A * alpha);
            var span = dots.AsSpan(0, item.VertexDotCount);
            dc.FillCircles(span, 3.8f, surfaceRing);
            dc.FillCircles(span, 2.5f, strokeColor);
        }
    }

    private void DrawCrosshairDots(DrawingContext dc, float ox, float oy, in PaintState state)
    {
        var tokens = state.Tokens;
        double scrub = Math.Clamp(state.ScrubOpacity, 0.0, 1.0);
        if (scrub <= 0.001) return;

        for (int i = 0; i < state.CrosshairDotCount; i++)
        {
            var dot = state.CrosshairDots[i];
            double op = Math.Clamp(dot.Opacity * scrub, 0.0, 1.0);
            if (op <= 0.001) continue;

            var pt = new Point(ox + dot.Position.X, oy + dot.Position.Y);
            // Soft outer focus-ring glow
            Color glow = Oklch.WithAlpha(dot.Color, 0.24 * op);
            dc.FillCircle(pt, 8.5f, glow);
            // Crisp surface separator halo
            Color halo = op >= 0.999 ? tokens.Surface : Oklch.WithAlpha(tokens.Surface, tokens.Surface.A * op);
            dc.FillCircle(pt, 5.5f, halo);
            // Core series dot
            Color core = op >= 0.999 ? dot.Color : Oklch.WithAlpha(dot.Color, dot.Color.A * op);
            dc.FillCircle(pt, 3.8f, core);
        }
    }

    private void DrawCategoryAxis(
        DrawingContext dc,
        TextEngine engine,
        float ox,
        float oy,
        float plotWidth,
        float plotHeight,
        IReadOnlyList<string> labels,
        List<int> picks,
        int? activeIndex,
        ArcDesignTokens tokens)
    {
        float sizeXS = (float)(tokens.TypeXS > 0 ? tokens.TypeXS : 12.0);
        int last = labels.Count - 1;
        float top = oy + plotHeight + 8f;
        var mutedPaint = new Paint(tokens.TextMuted);
        var activePaint = new Paint(tokens.Foreground);

        for (int i = 0; i < picks.Count; i++)
        {
            int index = picks[i];
            if (index < 0 || index >= labels.Count) continue;
            string label = labels[index];
            if (string.IsNullOrEmpty(label)) continue;

            bool isActive = activeIndex == index;
            double share = last > 0 ? (double)index / last : 0.5;
            var text = GetLayout(engine, label, sizeXS, medium: isActive, tabular: true);
            float x = ox + MathF.Round((float)(share * plotWidth - share * text.Width));
            text.Paint(dc, new Point(x, top), isActive ? activePaint : mutedPaint);
        }
    }

    private void DrawSkeleton(DrawingContext dc, float ox, float oy, float plotW, float plotH, ArcDesignTokens tokens, double breathOpacity)
    {
        float top = oy + plotH * 0.30f;
        float height = plotH * 0.45f;
        int topPx = (int)MathF.Round(top);
        int botPx = (int)MathF.Round(top + height);

        if (_skeletonPaint is null || _skeletonFg != tokens.Foreground || _skeletonTopPx != topPx || _skeletonBotPx != botPx)
        {
            _skeletonFg = tokens.Foreground;
            _skeletonTopPx = topPx;
            _skeletonBotPx = botPx;
            var brush = new LinearGradientBrush(
                new Point(0f, top),
                new Point(0f, top + height),
                [
                    new GradientStop(0f, Color.Transparent),
                    new GradientStop(1f, Oklch.WithAlpha(tokens.Foreground, tokens.IsDark ? 0.10 : 0.06)),
                ]);
            _skeletonPaint = new Paint(brush);
        }

        var rect = new Rect(ox, top, plotW, height);
        double op = Math.Clamp(breathOpacity, 0.0, 1.0);
        dc.PushLayer(new LayerOptions((float)op, BlendMode.SrcOver, rect));
        if (_skeletonPaint is { } paint)
        {
            dc.FillRoundRect(new RoundRect(rect, 12f), paint);
        }
        dc.PopLayer();
    }

    private void DrawTooltip(DrawingContext dc, TextEngine engine, float ox, float oy, in PaintState state)
    {
        var tokens = state.Tokens;
        double opacity = Math.Clamp(state.TooltipOpacity, 0.0, 1.0);
        var size = state.TooltipSize;
        float cardX = ox + MathF.Round(state.TooltipOrigin.X);
        float cardY = oy + MathF.Round(state.TooltipOrigin.Y);
        float scale = (float)(0.96 + 0.04 * opacity);
        float centerX = cardX + size.Width * 0.5f;
        float centerY = cardY + size.Height * 0.5f;

        var layerBounds = new Rect(cardX - 40f, cardY - 40f, size.Width + 80f, size.Height + 80f);
        dc.PushLayer(new LayerOptions((float)opacity, BlendMode.SrcOver, layerBounds));
        dc.Save();
        if (MathF.Abs(scale - 1f) > 0.0005f)
        {
            var m = Matrix3x2.CreateTranslation(-centerX, -centerY)
                  * Matrix3x2.CreateScale(scale, scale)
                  * Matrix3x2.CreateTranslation(centerX, centerY);
            dc.Transform(m);
        }

        var cardRect = new Rect(cardX, cardY, size.Width, size.Height);
        float radius = (float)Math.Min(TooltipRadius, tokens.RadiusPanel > 0 ? tokens.RadiusPanel : TooltipRadius);
        var rr = new RoundRect(cardRect, radius);

        if (tokens.IsDark)
        {
            dc.DrawBoxShadow(rr, s_tipShadowDark1);
            dc.DrawBoxShadow(rr, s_tipShadowDark2);
        }
        else
        {
            dc.DrawBoxShadow(rr, s_tipShadowLight1);
            dc.DrawBoxShadow(rr, s_tipShadowLight2);
        }

        dc.FillRoundRect(rr, tokens.SurfaceRaised);
        dc.StrokeRoundRect(rr, tokens.Border, s_tooltipBorderStroke);

        float sizeXS = (float)(tokens.TypeXS > 0 ? tokens.TypeXS : 12.0);
        float sizeSM = (float)(tokens.TypeSM > 0 ? tokens.TypeSM : 13.0);
        float x = cardX + TooltipPadX;
        float y = cardY + TooltipPadY;
        float innerW = MathF.Max(1f, size.Width - TooltipPadX * 2f + 1f);
        bool drewAny = false;

        if (!string.IsNullOrEmpty(state.TooltipTitle))
        {
            float h = sizeXS * 1.4f;
            var titleLayout = GetLayout(engine, state.TooltipTitle, sizeXS, medium: false, maxWidth: innerW, tabular: true);
            titleLayout.Paint(dc, new Point(x, y + (h - titleLayout.Height) * 0.5f), new Paint(tokens.TextSecondary));
            y += h + 2f;
            drewAny = true;
        }

        for (int i = 0; i < state.TooltipRows.Count; i++)
        {
            var row = state.TooltipRows[i];
            if (drewAny)
            {
                y += TooltipLineGap;
            }
            drewAny = true;

            float h = sizeSM * 1.4f;
            float rowAlpha = row.Emphasis < 0 ? 0.5f : 1.0f;
            float my = y + h * 0.5f;

            // Swatch: 10×2.5 rounded bar (or dashed two-bar swatch for IsDashed series, matching TKCode.Arc ChartTooltip)
            Color swatchColor = rowAlpha >= 0.999f ? row.Swatch : Oklch.WithAlpha(row.Swatch, row.Swatch.A * rowAlpha);
            if (row.IsDashed)
            {
                dc.FillRoundRect(new RoundRect(new Rect(x, my - 1.25f, 3f, 2.5f), 1f), swatchColor);
                dc.FillRoundRect(new RoundRect(new Rect(x + 5f, my - 1.25f, 3f, 2.5f), 1f), swatchColor);
            }
            else
            {
                dc.FillRoundRect(new RoundRect(new Rect(x, my - 1.25f, 10f, 2.5f), 1.25f), swatchColor);
            }

            // Right-aligned tabular value
            var valLayout = GetLayout(engine, row.Value, sizeSM, medium: true, tabular: true);
            float valueX = cardX + size.Width - TooltipPadX - valLayout.Width;
            Color valColor = rowAlpha >= 0.999f ? tokens.Foreground : Oklch.WithAlpha(tokens.Foreground, tokens.Foreground.A * rowAlpha);
            valLayout.Paint(dc, new Point(valueX, y + (h - valLayout.Height) * 0.5f), new Paint(valColor));

            // Left-aligned series name
            float nameMaxW = MathF.Max(1f, valueX - 16f - (x + 18f) + 1f);
            Color baseNameColor = row.Emphasis > 0 ? tokens.Foreground : tokens.TextSecondary;
            Color nameColor = rowAlpha >= 0.999f ? baseNameColor : Oklch.WithAlpha(baseNameColor, baseNameColor.A * rowAlpha);
            var nameLayout = GetLayout(engine, row.Name, sizeSM, medium: false, maxWidth: nameMaxW);
            nameLayout.Paint(dc, new Point(x + 18f, y + (h - nameLayout.Height) * 0.5f), new Paint(nameColor));

            y += h;
        }

        dc.Restore();
        dc.PopLayer();
    }

    private Paint GetAreaPaint(Color baseColor, double topAlpha, float topY, float bottomY)
    {
        if (_areaPaintCache.Count > 128)
        {
            _areaPaintCache.Clear();
        }
        // Quantize alpha to 1/64 steps so smooth fades reuse cached gradient brushes without unbounded growth
        int alphaStep = Math.Clamp((int)Math.Round(topAlpha * 64.0), 0, 64);
        int topPx = (int)MathF.Round(topY);
        int botPx = (int)MathF.Round(bottomY);
        uint rgba = PackColor(baseColor);
        var key = new AreaBrushKey(rgba, alphaStep, topPx, botPx);

        if (!_areaPaintCache.TryGetValue(key, out var paint))
        {
            double quantizedAlpha = alphaStep / 64.0;
            Color cTop = Oklch.WithAlpha(baseColor, quantizedAlpha);
            Color cBot = Oklch.WithAlpha(baseColor, 0.0);
            var brush = new LinearGradientBrush(
                new Point(0f, topPx),
                new Point(0f, MathF.Max(topPx + 1f, botPx)),
                [
                    new GradientStop(0.0f, cTop),
                    new GradientStop(0.82f, Oklch.WithAlpha(baseColor, quantizedAlpha * 0.16)),
                    new GradientStop(1.0f, cBot),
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
