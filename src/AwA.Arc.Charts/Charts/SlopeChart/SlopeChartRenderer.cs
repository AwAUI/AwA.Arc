using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// Zero-DOM-rebuild retained <see cref="DrawingSurface"/> vector &amp; typography renderer for
/// <see cref="SlopeChart"/>, matching TKCode.Arc (<c>SlopeChart.cs</c> + <c>ChartsBTooltip.cs</c>) 1:1.
/// </summary>
internal sealed class SlopeChartRenderer
{
    private static readonly string[] s_fonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private static readonly Stroke s_axisStroke = new(1.0f);
    private static readonly Stroke s_leaderStroke = new(1.0f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_rankArrowStroke = new(1.3f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_pillBorderStroke = new(1.0f);
    private static readonly Stroke s_tipBorderStroke = new(1.0f);

    // Floating tooltip shadows matching ArcDesignTokens.ShadowFloating
    private static readonly BoxShadow s_tipShadowLight1 = new(0f, 10f, 28f, -4f, Color.FromRgba(0, 0, 0, 26));
    private static readonly BoxShadow s_tipShadowLight2 = new(0f, 2f, 6f, 0f, Color.FromRgba(0, 0, 0, 12));
    private static readonly BoxShadow s_tipShadowDark1 = new(0f, 14f, 32f, -4f, Color.FromRgba(0, 0, 0, 96));
    private static readonly BoxShadow s_tipShadowDark2 = new(0f, 2f, 8f, 0f, Color.FromRgba(0, 0, 0, 52));

    // Floating tooltip constants matching TKCode.Arc SlopeChart + ChartsBTooltip
    public const double TipPadX = 12.0;
    public const double TipPadY = 10.0;
    public const double TipMinWidth = 168.0;
    public const double TipMaxWidth = 248.0;
    public const double TipRadius = 14.0;
    public const double TipRowGap = 3.0;
    public const double TipColumnGap = 12.0;

    // Text caches (invalidated only on theme / width / data / formatter changes)
    private TextEngine? _lastTextEngine;
    private int _lastTextKey = -1;
    private double _lastTextWidth = -1.0;
    private TextLayout? _startHead;
    private TextLayout? _endHead;
    private TextLayout? _emptyLayout;
    private readonly Dictionary<string, RowTextCache> _rowTexts = new(StringComparer.Ordinal);

    // Tooltip text cache
    private string? _tipKey;
    private int _tipStamp = -1;
    private int _tipThemeKey = -1;
    private readonly List<TipRow> _tipRows = new(4);
    public Size TooltipSize { get; private set; }

    private sealed class RowTextCache
    {
        public int Stamp = -1;
        public TextLayout? Name;
        public TextLayout? StartValue;
        public TextLayout? StartValueBold;
        public TextLayout? EndValue;
        public TextLayout? EndValueBold;
        public TextLayout? Rank;
        public TextLayout? RankOld;
        public TextLayout? DeltaPill;
        public string? RankText;
        public string? RankPrevious;
    }

    private readonly struct TipRow
    {
        public TextLayout? Left { get; init; }
        public Color LeftColor { get; init; }
        public TextLayout? Right { get; init; }
        public Color RightColor { get; init; }
        public Color? Swatch { get; init; }
        public double MarginTop { get; init; }
        public double MinHeight { get; init; }
    }

    public readonly struct PaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required IReadOnlyList<SlopeChartMath.RowState> DrawOrder { get; init; }
        public required int ItemCount { get; init; }
        public required string StartLabel { get; init; }
        public required string EndLabel { get; init; }
        public required string EmptyLabel { get; init; }
        public required string? HighlightKey { get; init; }
        public required string? ActiveKey { get; init; }
        public required bool IsRankVisible { get; init; }
        public required bool ShowDeltaPill { get; init; }
        public required SlopeColorMode ColorMode { get; init; }
        public required double NarrowBreakpoint { get; init; }
        public required double PlotHeight { get; init; }
        public required double RevealFade { get; init; }
        public required double TooltipX { get; init; }
        public required double TooltipY { get; init; }
        public required double TooltipPresence { get; init; }
        public required Func<double, string>? ValueFormatter { get; init; }
        public required Func<double, SlopeItem, string>? ChangeFormatter { get; init; }
        public required int TextStamp { get; init; }
    }

    public void InvalidateText()
    {
        _lastTextKey = -1;
        _tipThemeKey = -1;
        _rowTexts.Clear();
    }

    public Size MeasureTooltip(
        TextEngine? engine,
        ArcDesignTokens tokens,
        SlopeChartMath.RowState? row,
        string startLabel,
        string endLabel,
        string? highlightKey,
        SlopeColorMode colorMode,
        Func<double, string>? valueFormatter,
        Func<double, SlopeItem, string>? changeFormatter,
        int textStamp)
    {
        if (engine is null || row is null)
        {
            return TooltipSize;
        }

        int themeKey = HashCode.Combine(
            tokens.IsDark,
            tokens.TypeXS,
            tokens.TypeSM,
            tokens.Foreground,
            tokens.TextSecondary,
            tokens.TextMuted,
            tokens.Series1,
            tokens.Success);

        bool dirty = !ReferenceEquals(_lastTextEngine, engine)
            || themeKey != _tipThemeKey
            || textStamp != _tipStamp
            || !string.Equals(_tipKey, row.Item.Key, StringComparison.Ordinal);

        if (!dirty)
        {
            return TooltipSize;
        }

        _lastTextEngine = engine;
        _tipThemeKey = themeKey;
        _tipStamp = textStamp;
        _tipKey = row.Item.Key;
        _tipRows.Clear();

        float xs = (float)tokens.TypeXS;
        float sm = (float)tokens.TypeSM;
        float maxInner = (float)(TipMaxWidth - TipPadX * 2.0);

        Color swatchColor = ResolveInk(row.Item, 1.0, tokens, highlightKey, colorMode);

        string startText = SlopeChartMath.FormatValue(row.Item.Start, valueFormatter);
        string endText = SlopeChartMath.FormatValue(row.Item.End, valueFormatter);
        string changeText = SlopeChartMath.FormatChange(row.Item, changeFormatter, valueFormatter);
        string rankDesc = SlopeChartMath.FormatRankDescription(row.Rank0, row.Rank1);

        var rightStart = CreateSingleLine(engine, startText, sm, FontWeight.Medium, tokens.Foreground, float.PositiveInfinity, ellipsis: false, tabular: true);
        var rightEnd = CreateSingleLine(engine, endText, sm, FontWeight.Medium, tokens.Foreground, float.PositiveInfinity, ellipsis: false, tabular: true);

        _tipRows.Add(new TipRow
        {
            Swatch = swatchColor,
            Left = CreateSingleLine(engine, row.Item.Label, sm, FontWeight.Medium, tokens.Foreground, MathF.Max(24f, maxInner - 18f), ellipsis: true),
            LeftColor = tokens.Foreground,
            MinHeight = sm * 1.5,
        });
        _tipRows.Add(new TipRow
        {
            MarginTop = 2.0,
            MinHeight = sm * 1.3,
            Left = CreateSingleLine(engine, startLabel, sm, FontWeight.Normal, tokens.TextSecondary, MathF.Max(24f, maxInner - rightStart.Width - (float)TipColumnGap), ellipsis: true),
            LeftColor = tokens.TextSecondary,
            Right = rightStart,
            RightColor = tokens.Foreground,
        });
        _tipRows.Add(new TipRow
        {
            MinHeight = sm * 1.3,
            Left = CreateSingleLine(engine, endLabel, sm, FontWeight.Normal, tokens.TextSecondary, MathF.Max(24f, maxInner - rightEnd.Width - (float)TipColumnGap), ellipsis: true),
            LeftColor = tokens.TextSecondary,
            Right = rightEnd,
            RightColor = tokens.Foreground,
        });
        _tipRows.Add(new TipRow
        {
            MarginTop = 2.0,
            MinHeight = xs * 1.5,
            Left = CreateSingleLine(engine, $"{changeText}, {rankDesc}", xs, FontWeight.Normal, tokens.TextMuted, maxInner, ellipsis: true, tabular: true),
            LeftColor = tokens.TextMuted,
        });

        double innerWidth = 0.0;
        double totalHeight = 0.0;
        for (int i = 0; i < _tipRows.Count; i++)
        {
            var r = _tipRows[i];
            double lead = r.Swatch.HasValue ? 16.0 : 0.0;
            double lw = r.Left?.Width ?? 0.0;
            double rw = r.Right?.Width ?? 0.0;
            double rowW = lead + lw + (r.Right is null ? 0.0 : TipColumnGap + rw);
            if (rowW > innerWidth) innerWidth = rowW;
            totalHeight += (i > 0 ? TipRowGap : 0.0) + r.MarginTop + TipRowHeight(r);
        }

        TooltipSize = new Size(
            (float)Math.Clamp(innerWidth + TipPadX * 2.0, TipMinWidth, TipMaxWidth),
            (float)(totalHeight + TipPadY * 2.0));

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
        EnsureSharedText(textEngine, width, in state);

        dc.Save();
        dc.Translate(bounds.Left, bounds.Top);
        try
        {
            if (state.ItemCount == 0)
            {
                if (_emptyLayout is not null)
                {
                    float ex = (float)((width - _emptyLayout.Width) * 0.5);
                    float ey = (float)((height - _emptyLayout.Height) * 0.5);
                    _emptyLayout.Paint(dc, new Point(ex, ey), new Paint(tokens.TextMuted));
                }
                return;
            }

            bool pushedFade = state.RevealFade < 0.999;
            if (pushedFade)
            {
                dc.PushLayer(new LayerOptions((float)SlopeChartMath.Clamp(state.RevealFade, 0.0, 1.0)));
            }
            try
            {
                var (x0, x1) = SlopeChartMath.Columns(width, state.NarrowBreakpoint, state.IsRankVisible);
                double plot = state.PlotHeight;
                double head = SlopeChartMath.Head;
                bool narrow = width < state.NarrowBreakpoint;

                // 1. Period headings centered over each vertical rail
                if (_startHead is not null)
                {
                    float sx = (float)Math.Clamp(x0 - _startHead.Width * 0.5, 0.0, Math.Max(0.0, width - _startHead.Width));
                    float sy = (float)((20.0 - _startHead.Height) * 0.5);
                    _startHead.Paint(dc, new Point(sx, sy), new Paint(tokens.TextMuted));
                }
                if (_endHead is not null)
                {
                    float ex = (float)Math.Clamp(x1 - _endHead.Width * 0.5, 0.0, Math.Max(0.0, width - _endHead.Width));
                    float ey = (float)((20.0 - _endHead.Height) * 0.5);
                    _endHead.Paint(dc, new Point(ex, ey), new Paint(tokens.TextMuted));
                }

                // 2. Pixel-snapped vertical period rails
                float railX0 = (float)(Math.Round(x0) + 0.5);
                float railX1 = (float)(Math.Round(x1) + 0.5);
                if (plot > 0 && !tokens.Border.IsTransparent && float.IsFinite(railX0) && float.IsFinite(railX1))
                {
                    Span<LineSegment> rails =
                    [
                        new LineSegment(new Point(railX0, (float)head), new Point(railX0, (float)(head + plot))),
                        new LineSegment(new Point(railX1, (float)head), new Point(railX1, (float)(head + plot))),
                    ];
                    dc.DrawLines(rails, tokens.Border, s_axisStroke);
                }

                // 3. Slope lines, leaders, endpoint dots, delta pill, and side labels (active drawn last!)
                var drawOrder = state.DrawOrder;
                for (int i = 0; i < drawOrder.Count; i++)
                {
                    var row = drawOrder[i];
                    var g = row.CurrentGeometry;
                    double emphasis = row.Emphasis.Value;
                    double dim = row.Dim.Value;
                    bool accent = string.Equals(row.Item.Key, state.HighlightKey, StringComparison.Ordinal);
                    Color ink = ResolveInk(row.Item, emphasis, tokens, state.HighlightKey, state.ColorMode);

                    var cache = EnsureRowText(textEngine, row, x0, narrow, accent, in state);

                    double lineOpacity = 1.0 - 0.86 * dim;
                    bool pushedLineLayer = lineOpacity < 0.999;
                    if (pushedLineLayer)
                    {
                        dc.PushLayer(new LayerOptions((float)SlopeChartMath.Clamp(lineOpacity, 0.0, 1.0)));
                    }
                    try
                    {
                        // Crisp elbow / leader connectors linking displaced labels back to their dots
                        Color leaderColor = emphasis > 0.01
                            ? SlopeChartMath.Lerp(tokens.BorderStrong, ink, 0.55 * emphasis)
                            : tokens.BorderStrong;

                        DrawLeader(dc, x0, head + g.Y0, head + g.L0, isLeft: true, leaderColor);
                        DrawLeader(dc, x1, head + g.Y1, head + g.L1, isLeft: false, leaderColor);

                        // Slope line (drawn from start rail toward end rail during mount reveal)
                        double draw = row.Draw.Value;
                        var pStart = new Point((float)x0, (float)(head + g.Y0));
                        var pEnd = new Point((float)x1, (float)(head + g.Y1));
                        if (draw > 0.001)
                        {
                            float strokeWidth = (float)(2.0 + 0.85 * emphasis);
                            var endPt = draw >= 0.999 ? pEnd : SlopeChartMath.Mix(pStart, pEnd, draw);
                            dc.DrawLine(pStart, endPt, ink, new Stroke(strokeWidth, StrokeCap.Round, StrokeJoin.Round));
                        }

                        // Endpoint dots with 2px surface ring halos
                        double startDot = row.StartDot.Value;
                        if (startDot > 0.01)
                        {
                            float r = (float)((4.0 + 1.0 * emphasis) * startDot);
                            dc.FillCircle(pStart, r + 2.0f, tokens.Surface);
                            dc.FillCircle(pStart, r, ink);
                        }

                        double endDot = row.EndDot.Value;
                        if (endDot > 0.01)
                        {
                            float r = (float)((4.0 + 1.0 * emphasis) * endDot);
                            dc.FillCircle(pEnd, r + 2.0f, tokens.Surface);
                            dc.FillCircle(pEnd, r, ink);
                        }

                        // Inline midpoint delta pill when spotlighted
                        if (state.ShowDeltaPill && emphasis > 0.02 && draw > 0.5 && cache.DeltaPill is { } pillLayout)
                        {
                            DrawDeltaPill(dc, (x0 + x1) * 0.5, head + (g.Y0 + g.Y1) * 0.5, pillLayout, ink, emphasis, tokens);
                        }
                    }
                    finally
                    {
                        if (pushedLineLayer)
                        {
                            dc.PopLayer();
                        }
                    }

                    // Collision-relaxed side labels + rank movement indicator
                    DrawLabels(dc, row, cache, x0, x1, g, accent, emphasis, dim, narrow, in state);
                }

                // 4. Spring-gliding floating readout tooltip
                DrawTooltip(dc, tokens, in state);
            }
            finally
            {
                if (pushedFade)
                {
                    dc.PopLayer();
                }
            }
        }
        finally
        {
            dc.Restore();
        }
    }

    private static Color ResolveInk(
        SlopeItem item,
        double emphasis,
        ArcDesignTokens tokens,
        string? highlightKey,
        SlopeColorMode colorMode)
    {
        if (item.Color is { } explicitColor)
        {
            return explicitColor;
        }
        if (!string.IsNullOrEmpty(highlightKey) && string.Equals(item.Key, highlightKey, StringComparison.Ordinal))
        {
            return tokens.Series1;
        }

        bool useNeutral = colorMode == SlopeColorMode.Neutral
            || (colorMode == SlopeColorMode.Auto && !string.IsNullOrEmpty(highlightKey));
        if (useNeutral)
        {
            Color neutral = SlopeChartMath.MixIn(tokens.Foreground, 0.36, tokens.Surface);
            return SlopeChartMath.Lerp(neutral, tokens.Foreground, emphasis);
        }

        double delta = item.End - item.Start;
        if (delta > 1e-9)
        {
            return SlopeChartMath.MixIn(tokens.Success, 0.86 + 0.14 * emphasis, tokens.Surface);
        }
        if (delta < -1e-9)
        {
            return SlopeChartMath.MixIn(tokens.Danger, 0.86 + 0.14 * emphasis, tokens.Surface);
        }

        Color flat = SlopeChartMath.MixIn(tokens.Foreground, 0.42, tokens.Surface);
        return SlopeChartMath.Lerp(flat, tokens.Foreground, emphasis);
    }

    private static void DrawLeader(DrawingContext dc, double railX, double dotY, double labelY, bool isLeft, Color color)
    {
        double dy = Math.Abs(labelY - dotY);
        float dir = isLeft ? -1f : 1f;
        if (dy > 1.5)
        {
            // Crisp 3-segment elbow connector when label is collision-displaced
            Span<Point> elbow =
            [
                new Point((float)(railX + dir * 1.0), (float)dotY),
                new Point((float)(railX + dir * 2.5), (float)dotY),
                new Point((float)(railX + dir * 6.0), (float)labelY),
                new Point((float)(railX + dir * 8.0), (float)labelY),
            ];
            dc.DrawPolyline(elbow, color, s_leaderStroke);
        }
        else
        {
            dc.DrawLine(
                new Point((float)(railX + dir * 6.0), (float)labelY),
                new Point((float)(railX + dir * 1.0), (float)dotY),
                color,
                s_leaderStroke);
        }
    }

    private static void DrawDeltaPill(
        DrawingContext dc,
        double cx,
        double cy,
        TextLayout pillLayout,
        Color ink,
        double emphasis,
        ArcDesignTokens tokens)
    {
        double padX = 7.0;
        double padY = 3.0;
        double pw = pillLayout.Width + padX * 2.0;
        double ph = Math.Max(18.0, pillLayout.Height + padY * 2.0);
        float scale = (float)(0.90 + 0.10 * emphasis);
        float fcx = (float)cx;
        float fcy = (float)cy;

        dc.Save();
        if (scale < 0.999f)
        {
            var m = Matrix3x2.CreateTranslation(-fcx, -fcy)
                * Matrix3x2.CreateScale(scale, scale)
                * Matrix3x2.CreateTranslation(fcx, fcy);
            dc.Transform(in m);
        }
        bool pushedLayer = emphasis < 0.999;
        if (pushedLayer)
        {
            dc.PushLayer(new LayerOptions((float)SlopeChartMath.Clamp(emphasis, 0.0, 1.0)));
        }
        try
        {
            var rect = new Rect((float)(cx - pw * 0.5), (float)(cy - ph * 0.5), (float)pw, (float)ph);
            var rr = new RoundRect(rect, (float)(ph * 0.5));
            Color bg = SlopeChartMath.MixIn(ink, tokens.IsDark ? 0.18 : 0.10, tokens.SurfaceRaised);
            Color border = SlopeChartMath.MixIn(ink, 0.45, tokens.Border);
            dc.FillRoundRect(rr, bg);
            dc.StrokeRoundRect(rr, border, s_pillBorderStroke);
            pillLayout.Paint(
                dc,
                new Point((float)(cx - pillLayout.Width * 0.5), (float)(cy - pillLayout.Height * 0.5)),
                new Paint(ink));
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

    private void DrawLabels(
        DrawingContext dc,
        SlopeChartMath.RowState row,
        RowTextCache cache,
        double x0,
        double x1,
        SlopeGeometry g,
        bool accent,
        double emphasis,
        double dim,
        bool narrow,
        in PaintState state)
    {
        var tokens = state.Tokens;
        double head = SlopeChartMath.Head;
        double gap = narrow ? 6.0 : 8.0;
        double labelOpacity = 1.0 - 0.70 * dim;
        bool boldVal = accent || emphasis > 0.5;
        Color nameColor = accent ? tokens.Foreground : SlopeChartMath.Lerp(tokens.TextSecondary, tokens.Foreground, emphasis);

        double startAlpha = row.StartLabel.Value * labelOpacity;
        if (startAlpha > 0.002 && cache.StartValue is not null && cache.Name is not null)
        {
            bool pushed = startAlpha < 0.999;
            if (pushed) dc.PushLayer(new LayerOptions((float)SlopeChartMath.Clamp(startAlpha, 0.0, 1.0)));
            try
            {
                var valLayout = boldVal && cache.StartValueBold is not null ? cache.StartValueBold : cache.StartValue;
                double right = x0 - 10.0;
                double valueX = right - valLayout.Width;
                valLayout.Paint(dc, new Point((float)valueX, (float)(head + g.L0 - valLayout.Height * 0.5)), new Paint(tokens.Foreground));
                cache.Name.Paint(
                    dc,
                    new Point((float)(valueX - gap - cache.Name.Width), (float)(head + g.L0 - cache.Name.Height * 0.5)),
                    new Paint(nameColor));
            }
            finally
            {
                if (pushed) dc.PopLayer();
            }
        }

        double endAlpha = row.EndLabel.Value * labelOpacity;
        if (endAlpha > 0.002 && cache.EndValue is not null)
        {
            bool pushed = endAlpha < 0.999;
            if (pushed) dc.PushLayer(new LayerOptions((float)SlopeChartMath.Clamp(endAlpha, 0.0, 1.0)));
            try
            {
                var valLayout = boldVal && cache.EndValueBold is not null ? cache.EndValueBold : cache.EndValue;
                double x = x1 + 10.0;
                valLayout.Paint(dc, new Point((float)x, (float)(head + g.L1 - valLayout.Height * 0.5)), new Paint(tokens.Foreground));
                if (state.IsRankVisible && cache.Rank is not null)
                {
                    DrawRank(dc, row, cache, x + valLayout.Width + gap, head + g.L1, tokens);
                }
            }
            finally
            {
                if (pushed) dc.PopLayer();
            }
        }
    }

    /// <summary>Rank movement: crisp up/down chevron arrow + rolling rank count, ported 1:1 from TKCode.Arc.</summary>
    private static void DrawRank(
        DrawingContext dc,
        SlopeChartMath.RowState row,
        RowTextCache cache,
        double x,
        double centerY,
        ArcDesignTokens tokens)
    {
        int move = row.Rank0 - row.Rank1;
        Color color = move > 0 ? tokens.TextSecondary : tokens.TextMuted;
        if (move != 0)
        {
            double top = centerY - 4.0;
            if (move > 0)
            {
                dc.DrawLine(new Point((float)(x + 4.0), (float)(top + 7.0)), new Point((float)(x + 4.0), (float)(top + 1.0)), color, s_rankArrowStroke);
                dc.DrawLine(new Point((float)(x + 1.5), (float)(top + 3.5)), new Point((float)(x + 4.0), (float)(top + 1.0)), color, s_rankArrowStroke);
                dc.DrawLine(new Point((float)(x + 4.0), (float)(top + 1.0)), new Point((float)(x + 6.5), (float)(top + 3.5)), color, s_rankArrowStroke);
            }
            else
            {
                dc.DrawLine(new Point((float)(x + 4.0), (float)(top + 1.0)), new Point((float)(x + 4.0), (float)(top + 7.0)), color, s_rankArrowStroke);
                dc.DrawLine(new Point((float)(x + 1.5), (float)(top + 4.5)), new Point((float)(x + 4.0), (float)(top + 7.0)), color, s_rankArrowStroke);
                dc.DrawLine(new Point((float)(x + 4.0), (float)(top + 7.0)), new Point((float)(x + 6.5), (float)(top + 4.5)), color, s_rankArrowStroke);
            }
            x += 10.0;
        }

        var rank = cache.Rank!;
        double roll = row.RankRoll.Value;
        double shift = 6.0 * row.RankDirection;
        double clipW = Math.Max(rank.Width, cache.RankOld?.Width ?? 0.0) + 2.0;

        dc.Save();
        dc.ClipRect(new Rect((float)(x - 1.0), (float)(centerY - rank.Height * 0.5 - 1.0), (float)clipW, (float)(rank.Height + 2.0)));
        try
        {
            if (roll < 0.999 && cache.RankOld is { } old)
            {
                double oldAlpha = SlopeChartMath.Clamp(1.0 - roll, 0.0, 1.0);
                if (oldAlpha > 0.002)
                {
                    dc.PushLayer(new LayerOptions((float)oldAlpha));
                    try
                    {
                        old.Paint(dc, new Point((float)x, (float)(centerY - old.Height * 0.5 - shift * roll)), new Paint(color));
                    }
                    finally
                    {
                        dc.PopLayer();
                    }
                }
            }

            double curAlpha = SlopeChartMath.Clamp(roll, 0.0, 1.0);
            if (curAlpha > 0.002)
            {
                bool pushed = curAlpha < 0.999;
                if (pushed) dc.PushLayer(new LayerOptions((float)curAlpha));
                try
                {
                    rank.Paint(dc, new Point((float)x, (float)(centerY - rank.Height * 0.5 + shift * (1.0 - roll))), new Paint(color));
                }
                finally
                {
                    if (pushed) dc.PopLayer();
                }
            }
        }
        finally
        {
            dc.Restore();
        }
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
            dc.PushLayer(new LayerOptions((float)SlopeChartMath.Clamp(presence, 0.0, 1.0)));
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
                double x = leftX;

                if (row.Swatch is { } swatch)
                {
                    dc.FillCircle(new Point((float)(x + 4.5), (float)(y + rh * 0.5)), 4.0f, swatch);
                    x += 16.0;
                }
                if (row.Left is { } left)
                {
                    left.Paint(dc, new Point((float)x, (float)(y + (rh - left.Height) * 0.5)), new Paint(row.LeftColor));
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

    private void EnsureSharedText(TextEngine engine, double width, in PaintState state)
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
            state.IsRankVisible);

        if (ReferenceEquals(_lastTextEngine, engine) && _lastTextKey == key && Math.Abs(width - _lastTextWidth) <= 0.5)
        {
            return;
        }

        _lastTextEngine = engine;
        _lastTextKey = key;
        _lastTextWidth = width;
        _rowTexts.Clear();

        float sm = (float)tokens.TypeSM;
        _startHead = CreateSingleLine(engine, state.StartLabel, sm, FontWeight.Normal, tokens.TextMuted, float.PositiveInfinity, ellipsis: false);
        _endHead = CreateSingleLine(engine, state.EndLabel, sm, FontWeight.Normal, tokens.TextMuted, float.PositiveInfinity, ellipsis: false);
        _emptyLayout = CreateSingleLine(engine, state.EmptyLabel, sm, FontWeight.Normal, tokens.TextMuted, float.PositiveInfinity, ellipsis: false);
    }

    private RowTextCache EnsureRowText(
        TextEngine engine,
        SlopeChartMath.RowState row,
        double x0,
        bool narrow,
        bool accent,
        in PaintState state)
    {
        if (!_rowTexts.TryGetValue(row.Item.Key, out var cache))
        {
            cache = new RowTextCache();
            _rowTexts[row.Item.Key] = cache;
        }

        bool rankChanged = !string.Equals(cache.RankText, row.RankText, StringComparison.Ordinal)
            || !string.Equals(cache.RankPrevious, row.RankPrevious, StringComparison.Ordinal);

        if (cache.Stamp == state.TextStamp && cache.Name is not null && !rankChanged)
        {
            return cache;
        }

        var tokens = state.Tokens;
        float size = (float)(narrow ? tokens.TypeXS : tokens.TypeSM);
        float xs = (float)tokens.TypeXS;
        double gap = narrow ? 6.0 : 8.0;

        string startStr = SlopeChartMath.FormatValue(row.Item.Start, state.ValueFormatter);
        string endStr = SlopeChartMath.FormatValue(row.Item.End, state.ValueFormatter);
        string changeStr = SlopeChartMath.FormatChange(row.Item, state.ChangeFormatter, state.ValueFormatter);

        cache.StartValue = CreateSingleLine(engine, startStr, size, accent ? FontWeight.Medium : FontWeight.Normal, tokens.Foreground, float.PositiveInfinity, ellipsis: false, tabular: true);
        cache.StartValueBold = CreateSingleLine(engine, startStr, size, FontWeight.Medium, tokens.Foreground, float.PositiveInfinity, ellipsis: false, tabular: true);
        cache.EndValue = CreateSingleLine(engine, endStr, size, accent ? FontWeight.Medium : FontWeight.Normal, tokens.Foreground, float.PositiveInfinity, ellipsis: false, tabular: true);
        cache.EndValueBold = CreateSingleLine(engine, endStr, size, FontWeight.Medium, tokens.Foreground, float.PositiveInfinity, ellipsis: false, tabular: true);

        float nameRoom = (float)Math.Max(12.0, x0 - 10.0 - cache.StartValueBold.Width - gap);
        cache.Name = CreateSingleLine(engine, row.Item.Label, size, FontWeight.Normal, tokens.TextSecondary, nameRoom, ellipsis: true);
        cache.Rank = CreateSingleLine(engine, row.RankText, xs, FontWeight.Normal, tokens.TextMuted, float.PositiveInfinity, ellipsis: false, tabular: true);
        cache.RankOld = row.RankPrevious is null
            ? null
            : CreateSingleLine(engine, row.RankPrevious, xs, FontWeight.Normal, tokens.TextMuted, float.PositiveInfinity, ellipsis: false, tabular: true);
        cache.DeltaPill = CreateSingleLine(engine, changeStr, xs, FontWeight.Medium, tokens.Foreground, float.PositiveInfinity, ellipsis: false, tabular: true);
        cache.RankText = row.RankText;
        cache.RankPrevious = row.RankPrevious;
        cache.Stamp = state.TextStamp;
        return cache;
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
