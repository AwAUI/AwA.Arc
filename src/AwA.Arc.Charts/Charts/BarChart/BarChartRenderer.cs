using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// High-craft, zero-allocation retained <see cref="DrawingSurface"/> vector &amp; typography renderer
/// for <see cref="BarChart"/>, supporting vertical &amp; horizontal orientations, single-series,
/// multi-series grouped &amp; stacked bars, 1–2–5 nice-number value axes, dashed/solid gridlines,
/// average reference line, spring hover spotlight &amp; crosshair, smart category axis skipping,
/// optional value labels, and cached <see cref="TextLayout"/>s.
/// </summary>
internal sealed class BarChartRenderer
{
    private static readonly string[] s_fonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    // Pre-allocated immutable strokes (zero allocations per frame)
    private static readonly Stroke s_gridSolidStroke = new(1.0f);
    private static readonly Stroke s_gridDashedStroke = new(1.0f, dashes: [3.0f, 3.0f]);
    private static readonly Stroke s_baselineStroke = new(1.0f);
    private static readonly Stroke s_averageDashStroke = new(1.0f, dashes: [3.0f, 3.0f]);
    private static readonly Stroke s_crosshairStroke = new(1.0f);
    private static readonly Stroke s_focusRingStroke = new(2.0f);

    private readonly record struct TextCacheKey(string Text, float Size, bool Medium, int MaxWidthPx, bool Tabular);
    private readonly record struct ShadeKey(uint PackedColor, bool MultiSeries);
    private readonly record struct ShadePair(Color Resting, Color Dimmed);

    private readonly Dictionary<TextCacheKey, TextLayout> _textCache = new();
    private TextEngine? _lastTextEngine;

    private readonly Dictionary<ShadeKey, ShadePair> _shadeCache = new();
    private Color _cachedSurface;
    private bool _cachedIsDark;
    private bool _shadeCacheValid;

    // Reusable scratch buffers for category axis label fitting (zero per-frame allocations!)
    private double[] _labelWidthScratch = Array.Empty<double>();
    private readonly List<int> _pickedIndices = new(32);
    private readonly List<double> _pickedShifts = new(32);
    private double _lastFitPlotWidth = -1.0;
    private int _lastFitVersion = -1;

    /// <summary>Pre-computed geometry bounds shared between paint and pointer hit-testing.</summary>
    public readonly struct PlotLayout
    {
        public readonly float Left;
        public readonly float Top;
        public readonly float Right;
        public readonly float Bottom;
        public readonly float Width;
        public readonly float Height;
        public readonly float GutterX;

        public PlotLayout(float left, float top, float right, float bottom, float gutterX)
        {
            Left = left;
            Top = top;
            Right = right;
            Bottom = bottom;
            Width = MathF.Max(1f, right - left);
            Height = MathF.Max(1f, bottom - top);
            GutterX = gutterX;
        }
    }

    public readonly struct PaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required BarChartOrientation Orientation { get; init; }
        public required BarChartMode Mode { get; init; }
        public required bool IsMultiSeries { get; init; }
        public required int CategoryCount { get; init; }
        public required int SeriesCount { get; init; }
        public required string[] CategoryLabels { get; init; }
        public required Color[] SeriesColors { get; init; }
        public required Color?[] DatumColors { get; init; }
        public required bool ColorByCategory { get; init; }
        public required double[] SeriesPresence { get; init; }
        public required double[] BarValues { get; init; }          // flat [series * categoryCount + cat]
        public required string[] FormattedBarValues { get; init; } // flat [series * categoryCount + cat]
        public required string[] FormattedStackTotals { get; init; }
        public required double[] CategoryHighlights { get; init; } // [categoryCount] 0..1
        public required BarChartMath.ValueAxisEngine Axis { get; init; }
        public required bool ShowGrid { get; init; }
        public required bool DashedGrid { get; init; }
        public required bool ShowXAxis { get; init; }
        public required bool ShowYAxis { get; init; }
        public required bool ShowAverage { get; init; }
        public required double AverageValue { get; init; }
        public required double AverageOpacity { get; init; }
        public required string AverageLabelText { get; init; }
        public required bool ShowValueLabels { get; init; }
        public required float CornerRadius { get; init; }
        public required float MaxBarWidth { get; init; }
        public required int ActiveCategory { get; init; }
        public required int ActiveSeries { get; init; }
        public required double CrosshairCoord { get; init; } // 0..(categoryCount-1) smooth spring index
        public required double ScrubOpacity { get; init; }
        public required double IsolateOpacity { get; init; }
        public required bool ShowFocusRing { get; init; }
        public required string EmptyMessage { get; init; }
        public required int LabelsVersion { get; init; }
    }

    public TextLayout GetLayout(
        TextEngine engine,
        string text,
        float size,
        bool medium = false,
        float maxWidth = float.PositiveInfinity,
        bool tabular = false)
    {
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _textCache.Clear();
            _lastFitVersion = -1;
        }
        if (_textCache.Count > 512)
        {
            _textCache.Clear();
            _lastFitVersion = -1;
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
            var para = new ParagraphStyle
            {
                TextStyle = style,
                MaxLines = 1,
                Ellipsis = maxWKey > 0 ? "…" : null,
            };
            layout = engine.CreateLayout(text, para, widthLimit);
            _textCache[key] = layout;
        }
        return layout;
    }

    /// <summary>Computes exact plot area rectangle for both vertical and horizontal layouts.</summary>
    public PlotLayout ComputeLayout(
        Rect bounds,
        BarChartOrientation orientation,
        bool showXAxis,
        bool showYAxis,
        bool showValueLabels,
        string[] categoryLabels,
        TextEngine? textEngine,
        ArcDesignTokens tokens)
    {
        float ox = bounds.Left;
        float oy = bounds.Top;
        float w = bounds.Width;
        float h = bounds.Height;

        if (orientation == BarChartOrientation.Vertical)
        {
            float leftPad = 8f;
            float rightGutter = showYAxis ? (float)BarChartMath.GutterWidth : 8f;
            float topPad = showValueLabels ? 20f : (float)BarChartMath.TopPad;
            float bottomPad = showXAxis ? (float)BarChartMath.AxisRowHeight : 6f;

            float plotLeft = ox + leftPad;
            float plotRight = MathF.Max(plotLeft + 24f, ox + w - rightGutter);
            float plotTop = oy + topPad;
            float plotBottom = MathF.Max(plotTop + 24f, oy + h - bottomPad);
            return new PlotLayout(plotLeft, plotTop, plotRight, plotBottom, plotRight + 10f);
        }
        else
        {
            float leftGutter = 8f;
            if (showXAxis && categoryLabels.Length > 0)
            {
                float maxLabelW = (float)BarChartMath.HorizontalLabelMinWidth;
                float sizeXS = (float)(tokens.TypeXS > 0 ? tokens.TypeXS : 12.0);
                if (textEngine is not null)
                {
                    for (int i = 0; i < categoryLabels.Length; i++)
                    {
                        string lbl = categoryLabels[i];
                        if (string.IsNullOrEmpty(lbl)) continue;
                        var tl = GetLayout(textEngine, lbl, sizeXS, medium: false);
                        if (tl.Width + 12f > maxLabelW) maxLabelW = tl.Width + 12f;
                    }
                }
                else
                {
                    maxLabelW = 76f;
                }
                leftGutter = Math.Clamp(maxLabelW, (float)BarChartMath.HorizontalLabelMinWidth, (float)BarChartMath.HorizontalLabelMaxWidth);
            }

            float rightPad = showValueLabels ? 44f : 14f;
            float topPad = 8f;
            float bottomPad = showYAxis ? (float)BarChartMath.HorizontalValueAxisHeight : 8f;

            float plotLeft = ox + leftGutter;
            float plotRight = MathF.Max(plotLeft + 32f, ox + w - rightPad);
            float plotTop = oy + topPad;
            float plotBottom = MathF.Max(plotTop + 24f, oy + h - bottomPad);
            return new PlotLayout(plotLeft, plotTop, plotRight, plotBottom, ox + leftGutter - 10f);
        }
    }

    public void Render(DrawingContext dc, TextEngine textEngine, Rect bounds, in PaintState state)
    {
        if (bounds.Width <= 2f || bounds.Height <= 2f)
        {
            return;
        }

        var tokens = state.Tokens;
        EnsureShadeCache(tokens);

        var layout = ComputeLayout(
            bounds,
            state.Orientation,
            state.ShowXAxis,
            state.ShowYAxis,
            state.ShowValueLabels,
            state.CategoryLabels,
            textEngine,
            tokens);

        bool hasVisibleSeries = HasAnyVisibleSeries(state.SeriesPresence, state.SeriesCount);
        bool hasData = state.CategoryCount > 0 && state.SeriesCount > 0 && hasVisibleSeries;

        if (state.Orientation == BarChartOrientation.Vertical)
        {
            RenderVertical(dc, textEngine, bounds, layout, hasData, in state);
        }
        else
        {
            RenderHorizontal(dc, textEngine, bounds, layout, hasData, in state);
        }

        if (!hasData)
        {
            float sizeSM = (float)(tokens.TypeSM > 0 ? tokens.TypeSM : 13.0);
            var msg = GetLayout(textEngine, state.EmptyMessage, sizeSM, medium: false);
            float mx = layout.Left + (layout.Width - msg.Width) * 0.5f;
            float my = layout.Top + (layout.Height - msg.Height) * 0.5f;
            msg.Paint(dc, new Point(MathF.Round(mx), MathF.Round(my)), new Paint(tokens.TextMuted));
        }

        if (state.ShowFocusRing)
        {
            var focusRect = new Rect(bounds.Left + 1f, bounds.Top + 1f, MathF.Max(2f, bounds.Width - 2f), MathF.Max(2f, bounds.Height - 2f));
            dc.StrokeRoundRect(new RoundRect(focusRect, 8f), tokens.FocusRing, s_focusRingStroke);
        }
    }

    private void RenderVertical(
        DrawingContext dc,
        TextEngine textEngine,
        Rect bounds,
        PlotLayout layout,
        bool hasData,
        in PaintState state)
    {
        var tokens = state.Tokens;
        float sizeXS = (float)(tokens.TypeXS > 0 ? tokens.TypeXS : 12.0);
        var axis = state.Axis;

        bool showMean = state.ShowAverage && hasData && state.AverageOpacity > 0.001;
        float meanY = showMean
            ? MathF.Round((float)axis.MapVertical(state.AverageValue, layout.Top, layout.Bottom)) + 0.5f
            : float.NaN;

        // 1. Horizontal gridlines + right-gutter Y value ticks (with avoidY overlap suppression near Avg label)
        var ticks = axis.Entries;
        var gridStroke = state.DashedGrid ? s_gridDashedStroke : s_gridSolidStroke;
        Color gridBase = state.DashedGrid ? tokens.Border : tokens.BorderSubtle;
        Span<LineSegment> gridLines = stackalloc LineSegment[32];
        int gridCount = 0;

        for (int i = 0; i < ticks.Length; i++)
        {
            ref readonly var entry = ref ticks[i];
            double opacity = entry.Opacity.Value;
            if (opacity <= 0.001) continue;

            float y = MathF.Round((float)axis.MapVertical(entry.Value, layout.Top, layout.Bottom)) + 0.5f;
            if (state.ShowGrid && y < layout.Bottom - 1f && y >= layout.Top - 1f)
            {
                if (opacity >= 0.999 && gridCount < gridLines.Length)
                {
                    gridLines[gridCount++] = new LineSegment(new Point(layout.Left, y), new Point(layout.Right, y));
                }
                else
                {
                    Color lineCol = opacity >= 0.999 ? gridBase : Oklch.WithAlpha(gridBase, gridBase.A * opacity);
                    dc.DrawLine(new Point(layout.Left, y), new Point(layout.Right, y), lineCol, gridStroke);
                }
            }

            if (state.ShowYAxis && y >= layout.Top - 8f && y <= layout.Bottom + 8f)
            {
                var tickText = GetLayout(textEngine, entry.Label, sizeXS, medium: false, tabular: true);
                double avoid = !showMean || state.AverageOpacity <= 0.5 || float.IsNaN(meanY)
                    ? 1.0
                    : Math.Clamp((Math.Abs(y - meanY) - tickText.Height) / 4.0, 0.0, 1.0);
                double effAlpha = opacity * avoid;
                if (effAlpha > 0.01)
                {
                    Color tc = effAlpha >= 0.999 ? tokens.TextMuted : Oklch.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * effAlpha);
                    tickText.Paint(dc, new Point(layout.GutterX, MathF.Round(y - tickText.Height * 0.5f)), new Paint(tc));
                }
            }
        }

        if (gridCount > 0)
        {
            dc.DrawLines(gridLines[..gridCount], gridBase, gridStroke);
        }

        if (hasData)
        {
            int catCount = state.CategoryCount;
            float slotW = layout.Width / catCount;
            double scrub = Math.Clamp(state.ScrubOpacity, 0.0, 1.0);

            // 2. Smooth vertical hover spotlight band & spring-gliding crosshair
            if (scrub > 0.001)
            {
                float cx = layout.Left + (float)((state.CrosshairCoord + 0.5) * slotW);
                float bandW = MathF.Max(4f, slotW - 4f);
                float bandX = Math.Clamp(cx - bandW * 0.5f, layout.Left, Math.Max(layout.Left, layout.Right - bandW));
                Color bandCol = Oklch.WithAlpha(tokens.Accent, (tokens.IsDark ? 0.08 : 0.055) * scrub);
                dc.FillRoundRect(new RoundRect(new Rect(bandX, layout.Top, bandW, layout.Height), 6f), bandCol);

                float hairX = MathF.Round(Math.Clamp(cx, layout.Left, layout.Right)) + 0.5f;
                Color hairCol = Oklch.WithAlpha(tokens.BorderStrong, 0.72 * scrub);
                dc.DrawLine(new Point(hairX, layout.Top), new Point(hairX, layout.Bottom), hairCol, s_crosshairStroke);
            }

            // 3. Draw vertical bars (clipped softly to plot area)
            dc.Save();
            dc.ClipRect(new Rect(layout.Left - 1f, layout.Top - 2f, layout.Width + 2f, layout.Height + 2f));
            DrawVerticalBars(dc, textEngine, layout, slotW, in state);
            dc.Restore();

            // 3b. Optional value labels above bars (outside clip so topmost value labels never clip)
            if (state.ShowValueLabels)
            {
                DrawVerticalValueLabels(dc, textEngine, layout, slotW, in state);
            }
        }

        // 4. Crisp 1px baseline
        float baseY = MathF.Round(layout.Bottom) - 0.5f;
        dc.DrawLine(new Point(layout.Left, baseY), new Point(layout.Right, baseY), tokens.BorderStrong, s_baselineStroke);

        // 5. Dashed average reference line + gutter "Avg ..." readout (TKCode.Arc 1:1)
        if (showMean && !float.IsNaN(meanY) && meanY >= layout.Top - 2f && meanY <= layout.Bottom + 2f)
        {
            double alpha = Math.Clamp(state.AverageOpacity, 0.0, 1.0);
            Color dashCol = alpha >= 0.999 ? tokens.TextSecondary : Oklch.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * alpha);
            dc.DrawLine(new Point(layout.Left, meanY), new Point(layout.Right, meanY), dashCol, s_averageDashStroke);

            if (state.ShowYAxis && !string.IsNullOrEmpty(state.AverageLabelText))
            {
                var avgText = GetLayout(textEngine, state.AverageLabelText, sizeXS, medium: true, tabular: true);
                Color avgCol = alpha >= 0.999 ? tokens.Foreground : Oklch.WithAlpha(tokens.Foreground, tokens.Foreground.A * alpha);
                avgText.Paint(dc, new Point(layout.GutterX, MathF.Round(meanY - avgText.Height * 0.5f)), new Paint(avgCol));
            }
        }

        // 6. Smart X-axis category labels (counting back from latest so newest always displays)
        if (state.ShowXAxis && state.CategoryCount > 0)
        {
            DrawVerticalCategoryAxis(dc, textEngine, layout, in state);
        }
    }

    private void DrawVerticalBars(
        DrawingContext dc,
        TextEngine textEngine,
        PlotLayout layout,
        float slotW,
        in PaintState state)
    {
        var tokens = state.Tokens;
        int catCount = state.CategoryCount;
        int seriesCount = state.SeriesCount;
        double topVal = Math.Max(1e-9, state.Axis.Max);
        double scrub = BarChartMath.QuantizeStep(state.ScrubOpacity);
        double isolate = BarChartMath.QuantizeStep(state.IsolateOpacity);
        float maxRadius = MathF.Max(0f, state.CornerRadius);
        float maxBarW = MathF.Max(4f, state.MaxBarWidth);

        if (!state.IsMultiSeries)
        {
            float barW = MathF.Max(2f, MathF.Min(slotW * (float)BarChartMath.BarFillRatio, maxBarW));
            for (int c = 0; c < catCount; c++)
            {
                double val = state.BarValues[c];
                if (val <= 0.0001) continue;

                float barH = (float)(val / topVal * layout.Height);
                if (barH <= 0.05f) continue;

                float centerX = layout.Left + (c + 0.5f) * slotW;
                float x = MathF.Round(centerX - barW * 0.5f);
                float y = layout.Bottom - barH;

                Color baseCol = ResolveSingleSeriesColor(c, in state);
                double hl = BarChartMath.QuantizeStep(state.CategoryHighlights[c]);
                Color fill = ResolveBarFillColor(baseCol, tokens, multiSeries: false, scrub, hl, seriesDim: 0.0, seriesBoost: 0.0);

                float r = MathF.Min(maxRadius, MathF.Min(barW * 0.5f, barH));
                dc.FillRoundRect(new RoundRect(new Rect(x, y, barW, barH), r, r, 0f, 0f), fill);
            }
        }
        else if (state.Mode == BarChartMode.Grouped)
        {
            double visibleWeight = 0.0;
            int visibleCount = 0;
            for (int s = 0; s < seriesCount; s++)
            {
                double p = Math.Clamp(state.SeriesPresence[s], 0.0, 1.0);
                if (p > 0.002)
                {
                    visibleWeight += p;
                    visibleCount++;
                }
            }
            if (visibleWeight <= 0.002) return;

            float gap = (float)BarChartMath.GroupBarGap;
            float maxGroupW = MathF.Min(slotW * (float)BarChartMath.GroupFillRatio, maxBarW * visibleCount + gap * Math.Max(0, visibleCount - 1));
            float usableW = MathF.Max(2f, maxGroupW - gap * Math.Max(0, visibleCount - 1));
            float unitW = (float)(usableW / visibleWeight);

            for (int c = 0; c < catCount; c++)
            {
                float groupLeft = layout.Left + (c + 0.5f) * slotW - maxGroupW * 0.5f;
                float cursorX = groupLeft;
                double catHl = BarChartMath.QuantizeStep(state.CategoryHighlights[c]);

                for (int s = 0; s < seriesCount; s++)
                {
                    double presence = Math.Clamp(state.SeriesPresence[s], 0.0, 1.0);
                    if (presence <= 0.002) continue;

                    float bw = MathF.Max(1.5f, (float)(unitW * presence));
                    double val = state.BarValues[s * catCount + c] * presence;
                    if (val > 0.0001)
                    {
                        float barH = (float)(val / topVal * layout.Height);
                        if (barH > 0.05f)
                        {
                            Color baseCol = state.SeriesColors[s];
                            bool isIsolatedSeries = state.ActiveSeries >= 0 && state.ActiveSeries == s;
                            bool isOtherSeries = state.ActiveSeries >= 0 && state.ActiveSeries != s;
                            double sDim = isOtherSeries ? isolate : 0.0;
                            double sBoost = isIsolatedSeries ? Math.Max(isolate, catHl) : catHl;
                            Color fill = ResolveBarFillColor(baseCol, tokens, multiSeries: true, scrub, catHl, sDim, sBoost);

                            float r = MathF.Min(maxRadius, MathF.Min(bw * 0.5f, barH));
                            dc.FillRoundRect(new RoundRect(new Rect(cursorX, layout.Bottom - barH, bw, barH), r, r, 0f, 0f), fill);
                        }
                    }

                    cursorX += bw + gap * (float)presence;
                }
            }
        }
        else
        {
            // Stacked vertical bars
            float barW = MathF.Max(2f, MathF.Min(slotW * (float)BarChartMath.BarFillRatio, maxBarW * 1.25f));
            float segGap = (float)BarChartMath.StackSegmentGap;

            for (int c = 0; c < catCount; c++)
            {
                float centerX = layout.Left + (c + 0.5f) * slotW;
                float x = MathF.Round(centerX - barW * 0.5f);
                double catHl = BarChartMath.QuantizeStep(state.CategoryHighlights[c]);

                // Find topmost visible non-zero series in this category so only it receives rounded top corners
                int topSeries = -1;
                for (int s = seriesCount - 1; s >= 0; s--)
                {
                    double p = Math.Clamp(state.SeriesPresence[s], 0.0, 1.0);
                    if (p > 0.002 && state.BarValues[s * catCount + c] * p > 0.0001)
                    {
                        topSeries = s;
                        break;
                    }
                }

                double accVal = 0.0;
                bool drewBelow = false;
                for (int s = 0; s < seriesCount; s++)
                {
                    double p = Math.Clamp(state.SeriesPresence[s], 0.0, 1.0);
                    if (p <= 0.002) continue;

                    double val = state.BarValues[s * catCount + c] * p;
                    if (val <= 0.0001) continue;

                    float segBottom = layout.Bottom - (float)(accVal / topVal * layout.Height);
                    accVal += val;
                    float segTop = layout.Bottom - (float)(accVal / topVal * layout.Height);
                    if (drewBelow)
                    {
                        segBottom -= segGap;
                    }
                    float segH = segBottom - segTop;
                    if (segH <= 0.1f)
                    {
                        drewBelow = true;
                        continue;
                    }

                    Color baseCol = state.SeriesColors[s];
                    bool isIsolatedSeries = state.ActiveSeries >= 0 && state.ActiveSeries == s;
                    bool isOtherSeries = state.ActiveSeries >= 0 && state.ActiveSeries != s;
                    double sDim = isOtherSeries ? isolate : 0.0;
                    double sBoost = isIsolatedSeries ? Math.Max(isolate, catHl) : catHl;
                    Color fill = ResolveBarFillColor(baseCol, tokens, multiSeries: true, scrub, catHl, sDim, sBoost);

                    float r = s == topSeries ? MathF.Min(maxRadius, MathF.Min(barW * 0.5f, segH)) : 0f;
                    dc.FillRoundRect(new RoundRect(new Rect(x, segTop, barW, segH), r, r, 0f, 0f), fill);
                    drewBelow = true;
                }
            }
        }
    }

    private void DrawVerticalValueLabels(
        DrawingContext dc,
        TextEngine textEngine,
        PlotLayout layout,
        float slotW,
        in PaintState state)
    {
        var tokens = state.Tokens;
        int catCount = state.CategoryCount;
        int seriesCount = state.SeriesCount;
        double topVal = Math.Max(1e-9, state.Axis.Max);
        float sizeXS = MathF.Max(10f, (float)(tokens.TypeXS > 0 ? tokens.TypeXS : 12.0) - 1f);

        if (!state.IsMultiSeries)
        {
            for (int c = 0; c < catCount; c++)
            {
                double val = state.BarValues[c];
                if (val <= 0.0001) continue;
                string txt = state.FormattedBarValues[c];
                if (string.IsNullOrEmpty(txt)) continue;

                float barH = (float)(val / topVal * layout.Height);
                float cx = layout.Left + (c + 0.5f) * slotW;
                bool active = c == state.ActiveCategory;
                var tl = GetLayout(textEngine, txt, sizeXS, medium: active, tabular: true);
                if (tl.Width > slotW + 8f && !active) continue;

                float tx = MathF.Round(cx - tl.Width * 0.5f);
                float ty = MathF.Round(layout.Bottom - barH - tl.Height - 4f);
                tl.Paint(dc, new Point(tx, ty), new Paint(active ? tokens.Foreground : tokens.TextSecondary));
            }
        }
        else if (state.Mode == BarChartMode.Stacked)
        {
            for (int c = 0; c < catCount; c++)
            {
                double sum = 0.0;
                for (int s = 0; s < seriesCount; s++)
                {
                    double p = Math.Clamp(state.SeriesPresence[s], 0.0, 1.0);
                    if (p > 0.002) sum += state.BarValues[s * catCount + c] * p;
                }
                if (sum <= 0.0001) continue;
                string txt = c < state.FormattedStackTotals.Length ? state.FormattedStackTotals[c] : string.Empty;
                if (string.IsNullOrEmpty(txt)) continue;

                float barH = (float)(sum / topVal * layout.Height);
                float cx = layout.Left + (c + 0.5f) * slotW;
                bool active = c == state.ActiveCategory;
                var tl = GetLayout(textEngine, txt, sizeXS, medium: active, tabular: true);
                if (tl.Width > slotW + 8f && !active) continue;

                float tx = MathF.Round(cx - tl.Width * 0.5f);
                float ty = MathF.Round(layout.Bottom - barH - tl.Height - 4f);
                tl.Paint(dc, new Point(tx, ty), new Paint(active ? tokens.Foreground : tokens.TextSecondary));
            }
        }
        else
        {
            // Grouped: show label above the tallest visible bar in each slot when space allows
            for (int c = 0; c < catCount; c++)
            {
                double best = 0.0;
                int bestS = -1;
                for (int s = 0; s < seriesCount; s++)
                {
                    double p = Math.Clamp(state.SeriesPresence[s], 0.0, 1.0);
                    double v = p > 0.002 ? state.BarValues[s * catCount + c] * p : 0.0;
                    if (v > best) { best = v; bestS = s; }
                }
                if (bestS < 0 || best <= 0.0001) continue;
                string txt = state.FormattedBarValues[bestS * catCount + c];
                if (string.IsNullOrEmpty(txt)) continue;

                float barH = (float)(best / topVal * layout.Height);
                float cx = layout.Left + (c + 0.5f) * slotW;
                bool active = c == state.ActiveCategory;
                var tl = GetLayout(textEngine, txt, sizeXS, medium: active, tabular: true);
                if (tl.Width > slotW + 6f && !active) continue;

                float tx = MathF.Round(cx - tl.Width * 0.5f);
                float ty = MathF.Round(layout.Bottom - barH - tl.Height - 4f);
                tl.Paint(dc, new Point(tx, ty), new Paint(active ? tokens.Foreground : tokens.TextSecondary));
            }
        }
    }

    private void DrawVerticalCategoryAxis(
        DrawingContext dc,
        TextEngine textEngine,
        PlotLayout layout,
        in PaintState state)
    {
        var tokens = state.Tokens;
        int count = state.CategoryCount;
        float sizeXS = (float)(tokens.TypeXS > 0 ? tokens.TypeXS : 12.0);
        float slotW = layout.Width / count;

        if (_lastFitVersion != state.LabelsVersion || Math.Abs(_lastFitPlotWidth - layout.Width) > 0.5)
        {
            _lastFitVersion = state.LabelsVersion;
            _lastFitPlotWidth = layout.Width;
            if (_labelWidthScratch.Length < count)
            {
                _labelWidthScratch = new double[Math.Max(count, 16)];
            }

            float maxSingleW = MathF.Max(28f, MathF.Min(layout.Width * 0.45f, slotW * 2.2f));
            for (int i = 0; i < count; i++)
            {
                string lbl = state.CategoryLabels[i];
                if (string.IsNullOrEmpty(lbl))
                {
                    _labelWidthScratch[i] = 0.0;
                    continue;
                }
                var tl = GetLayout(textEngine, lbl, sizeXS, medium: false, maxWidth: maxSingleW);
                _labelWidthScratch[i] = tl.Width;
            }

            BarChartMath.PickBarAxisLabels(count, _labelWidthScratch.AsSpan(0, count), layout.Width, 10.0, _pickedIndices, _pickedShifts);
        }

        float labelY = MathF.Round(layout.Bottom + 6f);
        float maxLabelW = MathF.Max(28f, MathF.Min(layout.Width * 0.45f, slotW * 2.2f));

        for (int i = 0; i < _pickedIndices.Count; i++)
        {
            int idx = _pickedIndices[i];
            if (idx < 0 || idx >= count) continue;
            string lbl = state.CategoryLabels[idx];
            if (string.IsNullOrEmpty(lbl)) continue;

            bool active = idx == state.ActiveCategory;
            var tl = GetLayout(textEngine, lbl, sizeXS, medium: active, maxWidth: maxLabelW);
            float centerX = layout.Left + (idx + 0.5f) * slotW;
            float x = MathF.Round(centerX - tl.Width * 0.5f + (float)_pickedShifts[i]);
            x = Math.Clamp(x, layout.Left, Math.Max(layout.Left, layout.Right - tl.Width));
            tl.Paint(dc, new Point(x, labelY), new Paint(active ? tokens.Foreground : tokens.TextMuted));
        }
    }

    private void RenderHorizontal(
        DrawingContext dc,
        TextEngine textEngine,
        Rect bounds,
        PlotLayout layout,
        bool hasData,
        in PaintState state)
    {
        var tokens = state.Tokens;
        float sizeXS = (float)(tokens.TypeXS > 0 ? tokens.TypeXS : 12.0);
        var axis = state.Axis;

        bool showMean = state.ShowAverage && hasData && state.AverageOpacity > 0.001;
        float meanX = showMean
            ? MathF.Round((float)axis.MapHorizontal(state.AverageValue, layout.Left, layout.Right)) + 0.5f
            : float.NaN;

        // 1. Vertical gridlines + bottom value axis ticks
        var ticks = axis.Entries;
        var gridStroke = state.DashedGrid ? s_gridDashedStroke : s_gridSolidStroke;
        Color gridBase = state.DashedGrid ? tokens.Border : tokens.BorderSubtle;
        Span<LineSegment> gridLines = stackalloc LineSegment[32];
        int gridCount = 0;

        for (int i = 0; i < ticks.Length; i++)
        {
            ref readonly var entry = ref ticks[i];
            double opacity = entry.Opacity.Value;
            if (opacity <= 0.001) continue;

            float x = MathF.Round((float)axis.MapHorizontal(entry.Value, layout.Left, layout.Right)) + 0.5f;
            if (state.ShowGrid && x > layout.Left + 1f && x <= layout.Right + 1f)
            {
                if (opacity >= 0.999 && gridCount < gridLines.Length)
                {
                    gridLines[gridCount++] = new LineSegment(new Point(x, layout.Top), new Point(x, layout.Bottom));
                }
                else
                {
                    Color lineCol = opacity >= 0.999 ? gridBase : Oklch.WithAlpha(gridBase, gridBase.A * opacity);
                    dc.DrawLine(new Point(x, layout.Top), new Point(x, layout.Bottom), lineCol, gridStroke);
                }
            }

            if (state.ShowYAxis && x >= layout.Left - 4f && x <= layout.Right + 4f)
            {
                var tickText = GetLayout(textEngine, entry.Label, sizeXS, medium: false, tabular: true);
                float tx = Math.Clamp(x - tickText.Width * 0.5f, layout.Left, Math.Max(layout.Left, layout.Right - tickText.Width));
                Color tc = opacity >= 0.999 ? tokens.TextMuted : Oklch.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * opacity);
                tickText.Paint(dc, new Point(MathF.Round(tx), MathF.Round(layout.Bottom + 5f)), new Paint(tc));
            }
        }

        if (gridCount > 0)
        {
            dc.DrawLines(gridLines[..gridCount], gridBase, gridStroke);
        }

        if (hasData)
        {
            int catCount = state.CategoryCount;
            float slotH = layout.Height / catCount;
            double scrub = Math.Clamp(state.ScrubOpacity, 0.0, 1.0);

            // 2. Smooth horizontal hover band & crosshair
            if (scrub > 0.001)
            {
                float cy = layout.Top + (float)((state.CrosshairCoord + 0.5) * slotH);
                float bandH = MathF.Max(4f, slotH - 4f);
                float bandY = Math.Clamp(cy - bandH * 0.5f, layout.Top, Math.Max(layout.Top, layout.Bottom - bandH));
                Color bandCol = Oklch.WithAlpha(tokens.Accent, (tokens.IsDark ? 0.08 : 0.055) * scrub);
                dc.FillRoundRect(new RoundRect(new Rect(layout.Left, bandY, layout.Width, bandH), 6f), bandCol);

                float hairY = MathF.Round(Math.Clamp(cy, layout.Top, layout.Bottom)) + 0.5f;
                Color hairCol = Oklch.WithAlpha(tokens.BorderStrong, 0.72 * scrub);
                dc.DrawLine(new Point(layout.Left, hairY), new Point(layout.Right, hairY), hairCol, s_crosshairStroke);
            }

            // 3. Horizontal bars
            DrawHorizontalBars(dc, textEngine, layout, slotH, in state);

            // 4. Left category labels (right-aligned in left gutter, truncated cleanly to gutter width)
            if (state.ShowXAxis)
            {
                float maxLabelW = MathF.Max(24f, layout.Left - bounds.Left - 12f);
                for (int c = 0; c < catCount; c++)
                {
                    string lbl = state.CategoryLabels[c];
                    if (string.IsNullOrEmpty(lbl)) continue;

                    bool active = c == state.ActiveCategory;
                    var tl = GetLayout(textEngine, lbl, sizeXS, medium: active, maxWidth: maxLabelW);
                    float cy = layout.Top + (c + 0.5f) * slotH;
                    float tx = MathF.Round(layout.GutterX - tl.Width);
                    float ty = MathF.Round(cy - tl.Height * 0.5f);
                    tl.Paint(dc, new Point(tx, ty), new Paint(active ? tokens.Foreground : tokens.TextMuted));
                }
            }
        }

        // 5. Crisp 1px vertical left baseline
        float baseX = MathF.Round(layout.Left) + 0.5f;
        dc.DrawLine(new Point(baseX, layout.Top), new Point(baseX, layout.Bottom), tokens.BorderStrong, s_baselineStroke);

        // 6. Optional vertical dashed average reference line
        if (showMean && !float.IsNaN(meanX) && meanX >= layout.Left && meanX <= layout.Right)
        {
            double alpha = Math.Clamp(state.AverageOpacity, 0.0, 1.0);
            Color dashCol = alpha >= 0.999 ? tokens.TextSecondary : Oklch.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * alpha);
            dc.DrawLine(new Point(meanX, layout.Top), new Point(meanX, layout.Bottom), dashCol, s_averageDashStroke);
        }
    }

    private void DrawHorizontalBars(
        DrawingContext dc,
        TextEngine textEngine,
        PlotLayout layout,
        float slotH,
        in PaintState state)
    {
        var tokens = state.Tokens;
        int catCount = state.CategoryCount;
        int seriesCount = state.SeriesCount;
        double topVal = Math.Max(1e-9, state.Axis.Max);
        double scrub = BarChartMath.QuantizeStep(state.ScrubOpacity);
        double isolate = BarChartMath.QuantizeStep(state.IsolateOpacity);
        float maxRadius = MathF.Max(0f, state.CornerRadius);
        float maxBarH = MathF.Max(4f, state.MaxBarWidth);
        float sizeXS = MathF.Max(10f, (float)(tokens.TypeXS > 0 ? tokens.TypeXS : 12.0) - 1f);

        if (!state.IsMultiSeries)
        {
            float barH = MathF.Max(3f, MathF.Min(slotH * (float)BarChartMath.BarFillRatio, maxBarH));
            for (int c = 0; c < catCount; c++)
            {
                double val = state.BarValues[c];
                if (val <= 0.0001) continue;

                float barW = (float)(val / topVal * layout.Width);
                if (barW <= 0.05f) continue;

                float cy = layout.Top + (c + 0.5f) * slotH;
                float y = MathF.Round(cy - barH * 0.5f);
                Color baseCol = ResolveSingleSeriesColor(c, in state);
                double hl = BarChartMath.QuantizeStep(state.CategoryHighlights[c]);
                Color fill = ResolveBarFillColor(baseCol, tokens, multiSeries: false, scrub, hl, 0.0, 0.0);

                float r = MathF.Min(maxRadius, MathF.Min(barH * 0.5f, barW));
                dc.FillRoundRect(new RoundRect(new Rect(layout.Left, y, barW, barH), 0f, r, r, 0f), fill);

                if (state.ShowValueLabels)
                {
                    string txt = state.FormattedBarValues[c];
                    if (!string.IsNullOrEmpty(txt))
                    {
                        bool active = c == state.ActiveCategory;
                        var tl = GetLayout(textEngine, txt, sizeXS, medium: active, tabular: true);
                        tl.Paint(dc, new Point(MathF.Round(layout.Left + barW + 6f), MathF.Round(cy - tl.Height * 0.5f)),
                            new Paint(active ? tokens.Foreground : tokens.TextSecondary));
                    }
                }
            }
        }
        else if (state.Mode == BarChartMode.Grouped)
        {
            double visibleWeight = 0.0;
            int visibleCount = 0;
            for (int s = 0; s < seriesCount; s++)
            {
                double p = Math.Clamp(state.SeriesPresence[s], 0.0, 1.0);
                if (p > 0.002) { visibleWeight += p; visibleCount++; }
            }
            if (visibleWeight <= 0.002) return;

            float gap = (float)BarChartMath.GroupBarGap;
            float maxGroupH = MathF.Min(slotH * (float)BarChartMath.GroupFillRatio, maxBarH * visibleCount + gap * Math.Max(0, visibleCount - 1));
            float usableH = MathF.Max(2f, maxGroupH - gap * Math.Max(0, visibleCount - 1));
            float unitH = (float)(usableH / visibleWeight);

            for (int c = 0; c < catCount; c++)
            {
                float cursorY = layout.Top + (c + 0.5f) * slotH - maxGroupH * 0.5f;
                double catHl = BarChartMath.QuantizeStep(state.CategoryHighlights[c]);
                for (int s = 0; s < seriesCount; s++)
                {
                    double p = Math.Clamp(state.SeriesPresence[s], 0.0, 1.0);
                    if (p <= 0.002) continue;

                    float bh = MathF.Max(1.5f, (float)(unitH * p));
                    double val = state.BarValues[s * catCount + c] * p;
                    if (val > 0.0001)
                    {
                        float barW = (float)(val / topVal * layout.Width);
                        if (barW > 0.05f)
                        {
                            Color baseCol = state.SeriesColors[s];
                            bool isIso = state.ActiveSeries >= 0 && state.ActiveSeries == s;
                            bool isOther = state.ActiveSeries >= 0 && state.ActiveSeries != s;
                            Color fill = ResolveBarFillColor(baseCol, tokens, multiSeries: true, scrub, catHl, isOther ? isolate : 0.0, isIso ? Math.Max(isolate, catHl) : catHl);
                            float r = MathF.Min(maxRadius, MathF.Min(bh * 0.5f, barW));
                            dc.FillRoundRect(new RoundRect(new Rect(layout.Left, cursorY, barW, bh), 0f, r, r, 0f), fill);
                        }
                    }
                    cursorY += bh + gap * (float)p;
                }
            }
        }
        else
        {
            // Stacked horizontal bars
            float barH = MathF.Max(3f, MathF.Min(slotH * (float)BarChartMath.BarFillRatio, maxBarH * 1.25f));
            float segGap = (float)BarChartMath.StackSegmentGap;

            for (int c = 0; c < catCount; c++)
            {
                float cy = layout.Top + (c + 0.5f) * slotH;
                float y = MathF.Round(cy - barH * 0.5f);
                double catHl = BarChartMath.QuantizeStep(state.CategoryHighlights[c]);

                int rightSeries = -1;
                for (int s = seriesCount - 1; s >= 0; s--)
                {
                    double p = Math.Clamp(state.SeriesPresence[s], 0.0, 1.0);
                    if (p > 0.002 && state.BarValues[s * catCount + c] * p > 0.0001)
                    {
                        rightSeries = s;
                        break;
                    }
                }

                double accVal = 0.0;
                bool drewLeft = false;
                for (int s = 0; s < seriesCount; s++)
                {
                    double p = Math.Clamp(state.SeriesPresence[s], 0.0, 1.0);
                    if (p <= 0.002) continue;

                    double val = state.BarValues[s * catCount + c] * p;
                    if (val <= 0.0001) continue;

                    float segLeft = layout.Left + (float)(accVal / topVal * layout.Width);
                    accVal += val;
                    float segRight = layout.Left + (float)(accVal / topVal * layout.Width);
                    if (drewLeft) segLeft += segGap;
                    float segW = segRight - segLeft;
                    if (segW <= 0.1f)
                    {
                        drewLeft = true;
                        continue;
                    }

                    Color baseCol = state.SeriesColors[s];
                    bool isIso = state.ActiveSeries >= 0 && state.ActiveSeries == s;
                    bool isOther = state.ActiveSeries >= 0 && state.ActiveSeries != s;
                    Color fill = ResolveBarFillColor(baseCol, tokens, multiSeries: true, scrub, catHl, isOther ? isolate : 0.0, isIso ? Math.Max(isolate, catHl) : catHl);

                    float r = s == rightSeries ? MathF.Min(maxRadius, MathF.Min(barH * 0.5f, segW)) : 0f;
                    dc.FillRoundRect(new RoundRect(new Rect(segLeft, y, segW, barH), 0f, r, r, 0f), fill);
                    drewLeft = true;
                }

                if (state.ShowValueLabels && accVal > 0.0001 && c < state.FormattedStackTotals.Length)
                {
                    string txt = state.FormattedStackTotals[c];
                    if (!string.IsNullOrEmpty(txt))
                    {
                        bool active = c == state.ActiveCategory;
                        float totalW = (float)(accVal / topVal * layout.Width);
                        var tl = GetLayout(textEngine, txt, sizeXS, medium: active, tabular: true);
                        tl.Paint(dc, new Point(MathF.Round(layout.Left + totalW + 6f), MathF.Round(cy - tl.Height * 0.5f)),
                            new Paint(active ? tokens.Foreground : tokens.TextSecondary));
                    }
                }
            }
        }
    }

    private Color ResolveSingleSeriesColor(int categoryIndex, in PaintState state)
    {
        if (categoryIndex < state.DatumColors.Length && state.DatumColors[categoryIndex] is { } explicitColor)
        {
            return explicitColor;
        }
        if (state.ColorByCategory)
        {
            return BarChartMath.SeriesColor(categoryIndex % 4, state.Tokens);
        }
        return state.SeriesColors.Length > 0 ? state.SeriesColors[0] : state.Tokens.Accent;
    }

    private Color ResolveBarFillColor(
        Color baseColor,
        ArcDesignTokens tokens,
        bool multiSeries,
        double scrub,
        double catHighlight,
        double seriesDim,
        double seriesBoost)
    {
        var shades = GetShades(baseColor, tokens, multiSeries);
        double dimAmount = Math.Max(scrub, seriesDim);
        Color baseFill = BarChartMath.LerpColor(shades.Resting, shades.Dimmed, dimAmount);
        double boost = multiSeries ? (seriesDim > 0.01 ? 0.0 : Math.Max(catHighlight, seriesBoost)) : catHighlight;
        return BarChartMath.LerpColor(baseFill, baseColor, boost);
    }

    private void EnsureShadeCache(ArcDesignTokens tokens)
    {
        if (_shadeCacheValid && _cachedSurface == tokens.Surface && _cachedIsDark == tokens.IsDark)
        {
            return;
        }
        _shadeCacheValid = true;
        _cachedSurface = tokens.Surface;
        _cachedIsDark = tokens.IsDark;
        _shadeCache.Clear();
    }

    private ShadePair GetShades(Color baseColor, ArcDesignTokens tokens, bool multiSeries)
    {
        var key = new ShadeKey(PackColor(baseColor), multiSeries);
        if (!_shadeCache.TryGetValue(key, out var pair))
        {
            if (_shadeCache.Count > 256) _shadeCache.Clear();
            pair = new ShadePair(
                BarChartMath.RestingShade(baseColor, tokens, multiSeries),
                BarChartMath.DimmedShade(baseColor, tokens));
            _shadeCache[key] = pair;
        }
        return pair;
    }

    private static bool HasAnyVisibleSeries(double[] presence, int seriesCount)
    {
        for (int i = 0; i < seriesCount && i < presence.Length; i++)
        {
            if (presence[i] > 0.002) return true;
        }
        return false;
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
