using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// Zero-DOM-rebuild vector &amp; typography renderer for <see cref="Ridgeline"/> on AwAUI's
/// <see cref="DrawingSurface"/>, matching TKCode.Arc (<c>Ridgeline.cs</c> + <c>ChartsBTooltip.cs</c>) 1:1.
/// </summary>
internal sealed class RidgelineRenderer
{
    private static readonly string[] s_fonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private static readonly Stroke s_gridStroke = new(1.0f);
    private static readonly Stroke s_medianRestStroke = new(1.0f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_ridgeRestStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_lensMedianStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_lensRidgeStroke = new(2.25f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_cursorStroke = new(1.0f);
    private static readonly Stroke s_tipBorderStroke = new(1.0f);

    // Floating tooltip shadows matching ArcDesignTokens.ShadowFloating
    private static readonly BoxShadow s_tipShadowLight1 = new(0f, 10f, 28f, -4f, Color.FromRgba(0, 0, 0, 26));
    private static readonly BoxShadow s_tipShadowLight2 = new(0f, 2f, 6f, 0f, Color.FromRgba(0, 0, 0, 12));
    private static readonly BoxShadow s_tipShadowDark1 = new(0f, 14f, 32f, -4f, Color.FromRgba(0, 0, 0, 96));
    private static readonly BoxShadow s_tipShadowDark2 = new(0f, 2f, 8f, 0f, Color.FromRgba(0, 0, 0, 52));

    // Layout & tooltip constants matching TKCode.Arc ChartsBTooltip
    public const double RightPad = 16.0;
    public const double TipPadX = 12.0;
    public const double TipPadY = 10.0;
    public const double TipMinWidth = 170.0;
    public const double TipMaxWidth = 240.0;
    public const double TipRadius = 14.0;
    public const double TipRowGap = 2.0;
    public const double TipColumnGap = 12.0;

    // Geometry caches (invalidated by geometryStamp)
    private readonly Dictionary<string, (int Stamp, VectorPath Fill, VectorPath Line)> _ridgeGeom = new(StringComparer.Ordinal);
    private (int Stamp, string Id, VectorPath Fill, VectorPath Half, VectorPath Line)? _lensGeom;

    // Text caches (invalidated by theme/width/data signature)
    private TextEngine? _lastTextEngine;
    private int _lastTextKey = -1;
    private double _lastTextWidth = -1;
    private readonly List<(double Value, TextLayout Layout)> _ticks = new();
    private readonly Dictionary<string, (TextLayout Off, TextLayout On)> _rowLabels = new(StringComparer.Ordinal);
    private TextLayout? _emptyLayout;
    private TextLayout? _scaleLabel;
    private TextLayout? _scaleLo;
    private TextLayout? _scaleHi;
    private double _computedGutter = 52.0;

    // Tooltip text cache (first 4 rows only rebuild on series change; row 5 rebuilds on cursor move)
    private string? _tipSeriesKey;
    private string? _tipCursorKey;
    private int _tipThemeKey = -1;
    private readonly List<TipRow> _tipRows = new(5);
    public Size TooltipSize { get; private set; }

    private readonly struct TipRow
    {
        public TextLayout? Left { get; init; }
        public Color LeftColor { get; init; }
        public TextLayout? Right { get; init; }
        public Color RightColor { get; init; }
        public double MarginTop { get; init; }
        public double MinHeight { get; init; }
    }

    public readonly struct PaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required IReadOnlyList<RidgelineSeries> Series { get; init; }
        public required IReadOnlyDictionary<string, RidgelineStats> Stats { get; init; }
        public required IReadOnlyDictionary<string, RidgelineMath.RidgelineShape> Targets { get; init; }
        public required IReadOnlyDictionary<string, RidgelineMath.RidgelineShape> Drawn { get; init; }
        public required Func<string, double> RidgeOpacity { get; init; }
        public required double TargetLo { get; init; }
        public required double TargetHi { get; init; }
        public required double DrawnLo { get; init; }
        public required double DrawnHi { get; init; }
        public required double Overlap { get; init; }
        public required double RowHeight { get; init; }
        public required double Lift { get; init; }
        public required double AxisHeight { get; init; }
        public required double TickSpacing { get; init; }
        public required bool IsTinted { get; init; }
        public required bool ShowMedian { get; init; }
        public required bool IsEmpty { get; init; }
        public required string EmptyLabel { get; init; }
        public required string? ActiveId { get; init; }
        public required string? LensId { get; init; }
        public required double LensLift { get; init; }
        public required double LensOpacity { get; init; }
        public required double? CursorValue { get; init; }
        public required double TooltipX { get; init; }
        public required double TooltipY { get; init; }
        public required double TooltipPresence { get; init; }
        public required string? TooltipSeriesId { get; init; }
        public required double? TooltipCursorValue { get; init; }
        public required Func<double, string> Format { get; init; }
        public required int GeometryStamp { get; init; }
        public required int TextStamp { get; init; }
    }

    public double ComputedGutter => _computedGutter;

    public void InvalidateText()
    {
        _lastTextKey = -1;
        _tipThemeKey = -1;
    }

    public void InvalidateGeometry()
    {
        _ridgeGeom.Clear();
        _lensGeom = null;
    }

    public double ResolveGutter(TextEngine? engine, IReadOnlyList<RidgelineSeries> series, double width, ArcDesignTokens tokens)
    {
        bool narrow = width > 0 && width < 420.0;
        double baseGutter = narrow ? 36.0 : 52.0;
        if (engine is null || series.Count == 0)
        {
            _computedGutter = baseGutter;
            return baseGutter;
        }

        float fontSize = (float)tokens.TypeXS;
        double maxW = 0.0;
        for (int i = 0; i < series.Count; i++)
        {
            var layout = CreateSingleLine(engine, series[i].Label, fontSize, FontWeight.Medium, tokens.Foreground, float.PositiveInfinity, ellipsis: false);
            if (layout.Width > maxW)
            {
                maxW = layout.Width;
            }
        }

        // Preserve exact 52px / 36px gutter for short labels (e.g. Jan..Dec), expand gently for longer region labels
        double maxAllowed = narrow ? 68.0 : 92.0;
        _computedGutter = Math.Clamp(Math.Max(baseGutter, Math.Ceiling(maxW) + 12.0), baseGutter, maxAllowed);
        return _computedGutter;
    }

    public Size MeasureTooltip(
        TextEngine? engine,
        ArcDesignTokens tokens,
        RidgelineSeries? series,
        RidgelineStats? stats,
        double? cursorValue,
        Func<double, string> format)
    {
        if (engine is null || series is null || stats is null)
        {
            return TooltipSize;
        }

        int themeKey = HashCode.Combine(tokens.IsDark, tokens.TypeXS, tokens.TypeSM, tokens.Foreground, tokens.TextSecondary, tokens.TextMuted);
        bool themeChanged = themeKey != _tipThemeKey || !ReferenceEquals(_lastTextEngine, engine);
        bool seriesChanged = themeChanged || !string.Equals(_tipSeriesKey, series.Id, StringComparison.Ordinal);

        float xs = (float)tokens.TypeXS;
        float sm = (float)tokens.TypeSM;

        if (seriesChanged)
        {
            _lastTextEngine = engine;
            _tipThemeKey = themeKey;
            _tipSeriesKey = series.Id;
            _tipCursorKey = null;
            _tipRows.Clear();

            _tipRows.Add(new TipRow
            {
                Left = CreateSingleLine(engine, series.Label, xs, FontWeight.Normal, tokens.TextSecondary, (float)(TipMaxWidth - TipPadX * 2), ellipsis: true),
                LeftColor = tokens.TextSecondary,
                MinHeight = xs * 1.5,
            });
            _tipRows.Add(new TipRow
            {
                MarginTop = 2.0,
                MinHeight = sm * 1.4,
                Left = CreateSingleLine(engine, "Median", xs, FontWeight.Normal, tokens.TextMuted, float.PositiveInfinity, ellipsis: false),
                LeftColor = tokens.TextMuted,
                Right = CreateSingleLine(engine, format(stats.Median), sm, FontWeight.Medium, tokens.Foreground, float.PositiveInfinity, ellipsis: false, tabular: true),
                RightColor = tokens.Foreground,
            });
            _tipRows.Add(new TipRow
            {
                MinHeight = xs * 1.5,
                Left = CreateSingleLine(engine, "Middle half", xs, FontWeight.Normal, tokens.TextMuted, float.PositiveInfinity, ellipsis: false),
                LeftColor = tokens.TextMuted,
                Right = CreateSingleLine(engine, $"{format(stats.Q1)} to {format(stats.Q3)}", xs, FontWeight.Normal, tokens.Foreground, float.PositiveInfinity, ellipsis: false, tabular: true),
                RightColor = tokens.Foreground,
            });
            _tipRows.Add(new TipRow
            {
                MinHeight = xs * 1.5,
                Left = CreateSingleLine(engine, "Range", xs, FontWeight.Normal, tokens.TextMuted, float.PositiveInfinity, ellipsis: false),
                LeftColor = tokens.TextMuted,
                Right = CreateSingleLine(engine, $"{format(stats.Min)} to {format(stats.Max)}", xs, FontWeight.Normal, tokens.Foreground, float.PositiveInfinity, ellipsis: false, tabular: true),
                RightColor = tokens.Foreground,
            });
        }

        string? cursorText = cursorValue is { } cv
            ? $"{RidgelineMath.Percent(stats.FractionAtOrBelow(cv))} at or below {format(cv)}"
            : null;

        if (seriesChanged || !string.Equals(_tipCursorKey, cursorText, StringComparison.Ordinal))
        {
            _tipCursorKey = cursorText;
            if (_tipRows.Count > 4)
            {
                _tipRows.RemoveAt(4);
            }
            if (cursorText is not null)
            {
                _tipRows.Add(new TipRow
                {
                    MarginTop = 4.0,
                    MinHeight = xs * 1.5,
                    Left = CreateSingleLine(engine, cursorText, xs, FontWeight.Normal, tokens.TextMuted, (float)(TipMaxWidth - TipPadX * 2), ellipsis: true, tabular: true),
                    LeftColor = tokens.TextMuted,
                });
            }

            double innerWidth = 0.0;
            double totalHeight = 0.0;
            for (int i = 0; i < _tipRows.Count; i++)
            {
                var row = _tipRows[i];
                double lw = row.Left?.Width ?? 0.0;
                double rw = row.Right?.Width ?? 0.0;
                double rowW = lw + (row.Right is null ? 0.0 : TipColumnGap + rw);
                if (rowW > innerWidth) innerWidth = rowW;
                totalHeight += (i > 0 ? TipRowGap : 0.0) + row.MarginTop + TipRowHeight(row);
            }

            TooltipSize = new Size(
                (float)Math.Clamp(innerWidth + TipPadX * 2.0, TipMinWidth, TipMaxWidth),
                (float)(totalHeight + TipPadY * 2.0));
        }

        return TooltipSize;
    }

    public void Render(DrawingContext dc, TextEngine textEngine, Rect bounds, in PaintState state)
    {
        double width = bounds.Width;
        double height = bounds.Height;
        if (width <= 4.0 || height <= 4.0)
        {
            return;
        }

        var tokens = state.Tokens;
        EnsureText(textEngine, width, in state);

        dc.Save();
        dc.Translate(bounds.Left, bounds.Top);
        try
        {
            if (state.IsEmpty)
            {
                if (_emptyLayout is not null)
                {
                    float ex = (float)((width - _emptyLayout.Width) * 0.5);
                    float ey = (float)((height - _emptyLayout.Height) * 0.5);
                    _emptyLayout.Paint(dc, new Point(ex, ey), new Paint(tokens.TextMuted));
                }
                return;
            }

            double gutter = _computedGutter;
            double plotWidth = Math.Max(40.0, width - gutter - RightPad);
            double top = Math.Ceiling((state.Overlap - 1.0) * state.RowHeight) + state.Lift + 8.0;
            double plotBottom = top + state.Series.Count * state.RowHeight + state.AxisHeight;
            double axisLabelBottom = plotBottom - state.AxisHeight + 22.0;
            double liftHeight = state.RowHeight * state.Overlap;

            double drawnLo = state.DrawnLo;
            double rowHeight = state.RowHeight;
            double drawnSpan = Math.Abs(state.DrawnHi - drawnLo) < 1e-12 ? 1.0 : state.DrawnHi - drawnLo;
            double XOf(double v) => gutter + ((v - drawnLo) / drawnSpan) * plotWidth;
            double Baseline(double row) => top + (row + 1.0) * rowHeight;

            // 1. Vertical gridlines and X-axis tick labels
            double lastTickLabelRight = double.NegativeInfinity;
            for (int i = 0; i < _ticks.Count; i++)
            {
                var (val, layout) = _ticks[i];
                double x = Math.Round(XOf(val)) + 0.5;
                if (x < gutter - 1.0 || x > width)
                {
                    continue;
                }
                float tickTop = (float)(top - state.RowHeight * 0.5);
                float tickBottom = (float)(axisLabelBottom - layout.Height - 2.0);
                dc.DrawLine(new Point((float)x, tickTop), new Point((float)x, tickBottom), tokens.BorderSubtle, s_gridStroke);

                double lx = Math.Clamp(x - layout.Width * 0.5, 0.0, Math.Max(0.0, width - layout.Width));
                if (lx >= lastTickLabelRight + 6.0)
                {
                    float ly = (float)(axisLabelBottom - layout.Height);
                    layout.Paint(dc, new Point((float)lx, ly), new Paint(tokens.TextMuted));
                    lastTickLabelRight = lx + layout.Width;
                }
            }

            // 2. Resting ridges drawn top-to-bottom so lower rows cleanly occlude upper rows
            for (int i = 0; i < state.Series.Count; i++)
            {
                var s = state.Series[i];
                if (!state.Drawn.TryGetValue(s.Id, out var shape))
                {
                    continue;
                }
                double opacity = state.RidgeOpacity(s.Id);
                if (opacity <= 0.002)
                {
                    continue;
                }

                double baseline = Baseline(shape.Row);
                if (!_ridgeGeom.TryGetValue(s.Id, out var cached) || cached.Stamp != state.GeometryStamp)
                {
                    var fill = RidgelineMath.BuildCurve(shape, state.DrawnLo, state.DrawnHi, gutter, plotWidth, baseline, liftHeight, closed: true);
                    var line = RidgelineMath.BuildCurve(shape, state.DrawnLo, state.DrawnHi, gutter, plotWidth, baseline, liftHeight, closed: false);
                    cached = (state.GeometryStamp, fill, line);
                    _ridgeGeom[s.Id] = cached;
                }

                bool pushedLayer = opacity < 0.999;
                if (pushedLayer)
                {
                    dc.PushLayer(new LayerOptions((float)opacity));
                }
                try
                {
                    Color ridge = shape.Color;
                    // Opaque occlusion fill with subtle vertical depth gradient (100% opaque top & bottom for clean occlusion!)
                    Color fillTop = RidgelineMath.MixIn(ridge, 0.40, tokens.Surface);
                    Color fillBottom = RidgelineMath.MixIn(ridge, 0.28, tokens.Surface);
                    float gradTopY = (float)(baseline - liftHeight);
                    float gradBotY = (float)baseline;
                    var fillBrush = new LinearGradientBrush(
                        new Point(0f, gradTopY),
                        new Point(0f, gradBotY),
                        [new GradientStop(0f, fillTop), new GradientStop(1f, fillBottom)]);
                    dc.FillPath(cached.Fill, new Paint(fillBrush));

                    if (state.ShowMedian)
                    {
                        float mx = (float)XOf(shape.Median);
                        float my = (float)(baseline - shape.HeightAt(shape.Median) * liftHeight);
                        dc.DrawLine(new Point(mx, (float)baseline), new Point(mx, my), RidgelineMath.MixIn(ridge, 0.55, tokens.Surface), s_medianRestStroke);
                    }

                    dc.StrokePath(cached.Line, ridge, s_ridgeRestStroke);
                }
                finally
                {
                    if (pushedLayer)
                    {
                        dc.PopLayer();
                    }
                }
            }

            // 3. Elevated lens copy of the active ridge (with Q1–Q3 middle-half highlight & bold median)
            DrawLens(dc, gutter, plotWidth, liftHeight, Baseline, XOf, in state);

            // 4. Vertical reading cursor hairline when active
            if (state.CursorValue is { } cursorVal && state.ActiveId is not null)
            {
                float cx = (float)(Math.Round(XOf(cursorVal)) + 0.5);
                dc.DrawLine(
                    new Point(cx, (float)(top - state.RowHeight * 0.5)),
                    new Point(cx, (float)(plotBottom - state.AxisHeight)),
                    ArcColor.WithOpacity(tokens.Foreground, 0.35),
                    s_cursorStroke);
            }

            // 5. Left-gutter row labels
            for (int i = 0; i < state.Series.Count; i++)
            {
                var s = state.Series[i];
                if (!_rowLabels.TryGetValue(s.Id, out var labels) || !state.Targets.TryGetValue(s.Id, out var target))
                {
                    continue;
                }
                bool isActive = string.Equals(s.Id, state.ActiveId, StringComparison.Ordinal);
                var layout = isActive ? labels.On : labels.Off;
                Color labelColor = isActive ? tokens.Foreground : tokens.TextSecondary;
                float ly = (float)(Baseline(target.Row) - 18.0 + (18.0 - layout.Height) * 0.5);
                layout.Paint(dc, new Point(0f, ly), new Paint(labelColor));
            }

            // 6. Right-aligned 5-swatch Median color scale (when IsTinted is true)
            if (state.IsTinted)
            {
                DrawScale(dc, width, plotBottom + 12.0, tokens);
            }

            // 7. Spring-gliding floating readout tooltip
            DrawTooltip(dc, tokens, in state);
        }
        finally
        {
            dc.Restore();
        }
    }

    private void DrawLens(
        DrawingContext dc,
        double gutter,
        double plotWidth,
        double liftHeight,
        Func<double, double> baselineOf,
        Func<double, double> xOf,
        in PaintState state)
    {
        if (state.LensOpacity <= 0.002 || state.LensId is null || !state.Drawn.TryGetValue(state.LensId, out var shape))
        {
            return;
        }

        var tokens = state.Tokens;
        double baseline = baselineOf(shape.Row);

        if (_lensGeom is not { } lens || lens.Stamp != state.GeometryStamp || !string.Equals(lens.Id, state.LensId, StringComparison.Ordinal))
        {
            var fill = RidgelineMath.BuildCurve(shape, state.DrawnLo, state.DrawnHi, gutter, plotWidth, baseline, liftHeight, closed: true);
            var half = RidgelineMath.BuildCurve(shape, state.DrawnLo, state.DrawnHi, gutter, plotWidth, baseline, liftHeight, closed: true, shape.Q1, shape.Q3);
            var line = RidgelineMath.BuildCurve(shape, state.DrawnLo, state.DrawnHi, gutter, plotWidth, baseline, liftHeight, closed: false);
            lens = (state.GeometryStamp, state.LensId, fill, half, line);
            _lensGeom = lens;
        }

        Color ridge = shape.Color;
        dc.Save();
        dc.Translate(0f, (float)(-state.Lift * state.LensLift));
        bool pushedLayer = state.LensOpacity < 0.999;
        if (pushedLayer)
        {
            dc.PushLayer(new LayerOptions((float)state.LensOpacity));
        }
        try
        {
            // Lighter opaque base silhouette so the Q1–Q3 middle-half band reads unmistakably
            dc.FillPath(lens.Fill, RidgelineMath.MixIn(ridge, 0.18, tokens.Surface));
            // Middle half (Q1..Q3 interquartile range) shaded richly
            dc.FillPath(lens.Half, RidgelineMath.MixIn(ridge, 0.48, tokens.Surface));

            if (state.ShowMedian)
            {
                float mx = (float)xOf(shape.Median);
                float my = (float)(baseline - shape.HeightAt(shape.Median) * liftHeight);
                dc.DrawLine(new Point(mx, (float)baseline), new Point(mx, my), tokens.Foreground, s_lensMedianStroke);
            }

            dc.StrokePath(lens.Line, ridge, s_lensRidgeStroke);
        }
        finally
        {
            if (pushedLayer)
            {
                dc.PopLayer();
            }
            dc.Restore();
        }
    }

    private void DrawScale(DrawingContext dc, double width, double y, ArcDesignTokens tokens)
    {
        if (_scaleLabel is null || _scaleLo is null || _scaleHi is null)
        {
            return;
        }

        double rowH = Math.Ceiling(tokens.TypeXS * 1.5);
        double labelW = _scaleLabel.Width + 4.0;
        double loW = _scaleLo.Width;
        double swatchesW = 5.0 * 18.0 + 4.0 * 2.0; // 98px
        double hiW = _scaleHi.Width;
        double x = Math.Max(0.0, width - (labelW + loW + swatchesW + hiW) - 3.0 * 8.0);

        _scaleLabel.Paint(dc, new Point((float)x, (float)(y + (rowH - _scaleLabel.Height) * 0.5)), new Paint(tokens.TextSecondary));
        x += labelW + 8.0;

        _scaleLo.Paint(dc, new Point((float)x, (float)(y + (rowH - _scaleLo.Height) * 0.5)), new Paint(tokens.TextMuted));
        x += loW + 8.0;

        float sy = (float)(y + (rowH - 10.0) * 0.5);
        for (int i = 0; i < 5; i++)
        {
            Color swatch = RidgelineMath.Tone(tokens.Series1, tokens.Surface, i * 0.25);
            dc.FillRoundRect(new RoundRect(new Rect((float)(x + i * 20.0), sy, 18f, 10f), 3f), swatch);
        }
        x += swatchesW + 8.0;

        _scaleHi.Paint(dc, new Point((float)x, (float)(y + (rowH - _scaleHi.Height) * 0.5)), new Paint(tokens.TextMuted));
    }

    private void DrawTooltip(DrawingContext dc, ArcDesignTokens tokens, in PaintState state)
    {
        double presence = state.TooltipPresence;
        if (presence <= 0.002 || _tipRows.Count == 0 || TooltipSize.Width <= 1f || TooltipSize.Height <= 1f)
        {
            return;
        }

        var rect = new Rect((float)state.TooltipX, (float)state.TooltipY, TooltipSize.Width, TooltipSize.Height);
        float scale = (float)(0.96 + 0.04 * presence);
        float cx = rect.Left + rect.Width * 0.5f;
        float cy = rect.Top + rect.Height * 0.5f;

        dc.Save();
        if (scale < 0.999f)
        {
            var m = Matrix3x2.CreateTranslation(-cx, -cy)
                * Matrix3x2.CreateScale(scale, scale)
                * Matrix3x2.CreateTranslation(cx, cy);
            dc.Transform(in m);
        }
        bool pushedLayer = presence < 0.999;
        if (pushedLayer)
        {
            dc.PushLayer(new LayerOptions((float)presence));
        }
        try
        {
            var cardRect = new Rect(rect.Left + 0.5f, rect.Top + 0.5f, MathF.Max(1f, rect.Width - 1f), MathF.Max(1f, rect.Height - 1f));
            var rr = new RoundRect(cardRect, (float)TipRadius);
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
            dc.StrokeRoundRect(rr, tokens.Border, s_tipBorderStroke);

            double y = rect.Top + TipPadY;
            double leftX = rect.Left + TipPadX;
            double rightX = rect.Right - TipPadX;

            for (int i = 0; i < _tipRows.Count; i++)
            {
                var row = _tipRows[i];
                y += (i > 0 ? TipRowGap : 0.0) + row.MarginTop;
                double rh = TipRowHeight(row);

                if (row.Left is { } left)
                {
                    left.Paint(dc, new Point((float)leftX, (float)(y + (rh - left.Height) * 0.5)), new Paint(row.LeftColor));
                }
                if (row.Right is { } right)
                {
                    right.Paint(dc, new Point((float)(rightX - right.Width), (float)(y + (rh - right.Height) * 0.5)), new Paint(row.RightColor));
                }
                y += rh;
            }
        }
        finally
        {
            if (pushedLayer)
            {
                dc.PopLayer();
            }
            dc.Restore();
        }
    }

    private void EnsureText(TextEngine engine, double width, in PaintState state)
    {
        var tokens = state.Tokens;
        int key = HashCode.Combine(
            state.TextStamp,
            tokens.IsDark,
            tokens.TypeXS,
            tokens.TypeSM,
            tokens.Foreground,
            tokens.TextSecondary,
            tokens.TextMuted,
            state.TickSpacing);

        if (ReferenceEquals(_lastTextEngine, engine) && _lastTextKey == key && Math.Abs(width - _lastTextWidth) <= 0.5)
        {
            return;
        }

        _lastTextEngine = engine;
        _lastTextKey = key;
        _lastTextWidth = width;

        double gutter = ResolveGutter(engine, state.Series, width, tokens);
        double plotWidth = Math.Max(40.0, width - gutter - RightPad);
        float xs = (float)tokens.TypeXS;
        float sm = (float)tokens.TypeSM;

        _ticks.Clear();
        double span = state.TargetHi - state.TargetLo;
        double step = RidgelineMath.NiceStep(span, Math.Max(2, (int)Math.Floor(plotWidth / Math.Max(24.0, state.TickSpacing))));
        double start = Math.Ceiling(state.TargetLo / step) * step;
        for (double val = start; val <= state.TargetHi + 1e-9; val += step)
        {
            double rounded = Math.Round(val * 1e6) / 1e6;
            if (Math.Abs(rounded) < 1e-9) rounded = 0.0;
            var layout = CreateSingleLine(engine, state.Format(rounded), xs, FontWeight.Normal, tokens.TextMuted, float.PositiveInfinity, ellipsis: false, tabular: true);
            _ticks.Add((rounded, layout));
        }

        _rowLabels.Clear();
        float maxLabelW = (float)Math.Max(16.0, gutter - 10.0);
        for (int i = 0; i < state.Series.Count; i++)
        {
            var s = state.Series[i];
            var off = CreateSingleLine(engine, s.Label, xs, FontWeight.Normal, tokens.TextSecondary, maxLabelW, ellipsis: true);
            var on = CreateSingleLine(engine, s.Label, xs, FontWeight.Medium, tokens.Foreground, maxLabelW, ellipsis: true);
            _rowLabels[s.Id] = (off, on);
        }

        _emptyLayout = CreateSingleLine(engine, state.EmptyLabel, sm, FontWeight.Normal, tokens.TextMuted, float.PositiveInfinity, ellipsis: false);
        _scaleLabel = CreateSingleLine(engine, "Median", xs, FontWeight.Normal, tokens.TextSecondary, float.PositiveInfinity, ellipsis: false);
        _scaleLo = CreateSingleLine(engine, state.Format(state.TargetLo), xs, FontWeight.Normal, tokens.TextMuted, float.PositiveInfinity, ellipsis: false, tabular: true);
        _scaleHi = CreateSingleLine(engine, state.Format(state.TargetHi), xs, FontWeight.Normal, tokens.TextMuted, float.PositiveInfinity, ellipsis: false, tabular: true);
    }

    private static TextLayout CreateSingleLine(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        Color color,
        float maxWidth,
        bool ellipsis,
        bool tabular = false)
    {
        var style = new TextStyle
        {
            FontFamilies = s_fonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = color,
            Features = tabular ? s_tabularFeatures : null,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
            Ellipsis = ellipsis && !float.IsInfinity(maxWidth) ? ParagraphStyle.HorizontalEllipsis : null,
        };
        return engine.CreateLayout(text ?? string.Empty, para, maxWidth);
    }

    private static double TipRowHeight(in TipRow row)
        => Math.Max(row.MinHeight, Math.Max(row.Left?.Height ?? 0.0, row.Right?.Height ?? 0.0));
}
