using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// High-performance, zero-DOM-rebuild vector &amp; typography renderer for <see cref="BrushChart"/>'s
/// Focus and Overview <see cref="DrawingSurface"/> canvases, matching TKCode.Arc's <c>BrushChart</c>,
/// <c>BrushChartOverview</c>, <c>ChartValueAxis</c>, and <c>ChartTooltip</c> visuals 1:1.
/// </summary>
internal sealed class BrushChartRenderer
{
    private const float TooltipRadius = 14.0f;
    private const float TooltipPadX = 12.0f;
    private const float TooltipPadY = 10.0f;
    private const float TooltipMinWidth = 136.0f;
    private const float TooltipMaxWidth = 248.0f;

    private static readonly string[] s_fonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private static readonly Stroke s_gridStroke = new(1.0f);
    private static readonly Stroke s_baselineStroke = new(1.0f);
    private static readonly Stroke s_eventRuleStroke = new(1.0f);
    private static readonly Stroke s_seriesStroke = new(1.75f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_overviewLineStroke = new(1.1f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_crosshairStroke = new(1.0f);
    private static readonly Stroke s_windowRingStroke = new(1.25f);
    private static readonly Stroke s_handleBorderStroke = new(1.0f);
    private static readonly Stroke s_handleGripStroke = new(1.0f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_tooltipBorderStroke = new(1.0f);
    private static readonly Stroke s_focusRingStroke = new(2.0f);

    // Floating tooltip shadows matching ArcDesignTokens.ShadowFloating
    private static readonly BoxShadow s_tipShadowLight1 = new(0f, 12f, 32f, 0f, Color.FromRgba(0, 0, 0, 22));
    private static readonly BoxShadow s_tipShadowLight2 = new(0f, 2f, 6f, 0f, Color.FromRgba(0, 0, 0, 12));
    private static readonly BoxShadow s_tipShadowDark1 = new(0f, 14f, 36f, 0f, Color.FromRgba(0, 0, 0, 88));
    private static readonly BoxShadow s_tipShadowDark2 = new(0f, 2f, 8f, 0f, Color.FromRgba(0, 0, 0, 48));

    // Raised overview grip shadow matching ArcDesignTokens.ShadowResting
    private static readonly BoxShadow s_handleShadowLight = new(0f, 1f, 3f, 0f, Color.FromRgba(0, 0, 0, 30));
    private static readonly BoxShadow s_handleShadowDark = new(0f, 1f, 4f, 0f, Color.FromRgba(0, 0, 0, 96));

    private readonly record struct TextCacheKey(string Text, float Size, bool Medium, int MaxWidthPx, bool Wrap, bool Tabular);

    private readonly Dictionary<TextCacheKey, TextLayout> _textCache = new();
    private readonly Dictionary<double, bool> _labelledEvents = new();
    private TextEngine? _lastTextEngine;

    public enum TooltipLineKind
    {
        Title,
        Value,
        Row,
        Note,
        Event,
    }

    public readonly struct TooltipLine
    {
        public TooltipLineKind Kind { get; init; }
        public string Text { get; init; }
        public string? Value { get; init; }
        public Color Swatch { get; init; }
    }

    public readonly struct FocusSeriesVisual
    {
        public Color Color { get; init; }
        public VectorPath? LinePath { get; init; }
        public VectorPath? AreaPath { get; init; }
        public VectorPath? TrendPath { get; init; }
        public VectorPath? BandPath { get; init; }
        public bool HasActiveDot { get; init; }
        public Point ActiveDot { get; init; }
    }

    public readonly struct OverviewSeriesVisual
    {
        public Color Color { get; init; }
        public VectorPath? LinePath { get; init; }
        public VectorPath? AreaPath { get; init; }
    }

    public readonly struct EventVisual
    {
        public double TimeMs { get; init; }
        public string Label { get; init; }
        public string? Description { get; init; }
    }

    public readonly struct YTickVisual
    {
        public double Value { get; init; }
        public string Label { get; init; }
        public double Opacity { get; init; }
    }

    public readonly struct FocusPaintState
    {
        public ArcDesignTokens Tokens { get; init; }
        public double PlotWidth { get; init; }
        public double PlotHeight { get; init; }
        public double ViewStartMs { get; init; }
        public double ViewEndMs { get; init; }
        public double YMin { get; init; }
        public double YMax { get; init; }
        public bool ShowGrid { get; init; }
        public bool ShowArea { get; init; }
        public bool HasData { get; init; }
        public string EmptyMessage { get; init; }
        public double Detail { get; init; }
        public bool UseDensitySmoothing { get; init; }
        public double RevealProgress { get; init; }
        public FocusSeriesVisual[] Series { get; init; }
        public List<YTickVisual> YTicks { get; init; }
        public List<(double TimeMs, string Label)> TimeTicks { get; init; }
        public EventVisual[] Events { get; init; }
        public int? HoveredEventIndex { get; init; }
        public int? ActiveEventIndex { get; init; }
        public double CrosshairX { get; init; }
        public double CrosshairShown { get; init; }
        public bool ShowFocusRing { get; init; }
        public double TooltipOpacity { get; init; }
        public Point TooltipOrigin { get; init; }
        public Size TooltipSize { get; init; }
        public float TooltipLineGap { get; init; }
        public List<TooltipLine> TooltipLines { get; init; }
    }

    public readonly struct OverviewPaintState
    {
        public ArcDesignTokens Tokens { get; init; }
        public double StripWidth { get; init; }
        public double StripHeight { get; init; }
        public bool HasData { get; init; }
        public double FirstMs { get; init; }
        public double LastMs { get; init; }
        public double ViewStartMs { get; init; }
        public double ViewEndMs { get; init; }
        public OverviewSeriesVisual[] Series { get; init; }
        public List<Point> EventMarks { get; init; }
        public double LeftHandleScale { get; init; }
        public double RightHandleScale { get; init; }
        public bool ShowFocusRing { get; init; }
    }

    public TextLayout GetLayout(
        TextEngine engine,
        string text,
        float size,
        bool medium = false,
        float maxWidth = float.PositiveInfinity,
        bool wrap = false,
        bool tabular = false)
    {
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _textCache.Clear();
        }
        if (_textCache.Count > 768)
        {
            _textCache.Clear();
        }

        int maxWKey = float.IsFinite(maxWidth) ? Math.Max(1, (int)MathF.Floor(maxWidth)) : 0;
        var key = new TextCacheKey(text, size, medium, maxWKey, wrap, tabular);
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
                MaxLines = wrap ? 4 : 1,
            };
            layout = engine.CreateLayout(text, para, widthLimit);
            _textCache[key] = layout;
        }
        return layout;
    }

    public Size MeasureTooltip(
        TextEngine engine,
        ArcDesignTokens tokens,
        List<TooltipLine> lines,
        float lineGap,
        double availableWidth)
    {
        float sizeXS = (float)(tokens.TypeXS > 0 ? tokens.TypeXS : 12.0);
        float sizeSM = (float)(tokens.TypeSM > 0 ? tokens.TypeSM : 13.0);
        float sizeBase = (float)(tokens.TypeBase > 0 ? tokens.TypeBase : 14.0);
        double maxWidth = Math.Max(80.0, Math.Min(TooltipMaxWidth, availableWidth));
        double maxInner = Math.Max(40.0, maxWidth - TooltipPadX * 2.0);

        double contentW = 0.0;
        double contentH = 0.0;
        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            double w;
            double h;
            switch (line.Kind)
            {
                case TooltipLineKind.Title:
                    w = GetLayout(engine, line.Text, sizeXS, medium: false, tabular: true).Width;
                    h = sizeXS * 1.4 + 2.0;
                    break;
                case TooltipLineKind.Value:
                {
                    var natural = GetLayout(engine, line.Text, sizeBase, medium: true, tabular: true);
                    w = Math.Min(natural.Width, maxInner);
                    if (natural.Width > maxInner)
                    {
                        var wrapped = GetLayout(engine, line.Text, sizeBase, medium: true, maxWidth: (float)maxInner, wrap: true, tabular: true);
                        h = Math.Max(sizeBase * 1.4, wrapped.Height);
                    }
                    else
                    {
                        h = sizeBase * 1.4;
                    }
                    break;
                }
                case TooltipLineKind.Row:
                {
                    var name = GetLayout(engine, line.Text, sizeSM, medium: false);
                    var val = GetLayout(engine, line.Value ?? string.Empty, sizeSM, medium: true, tabular: true);
                    w = 10.0 + 8.0 + name.Width + 16.0 + val.Width;
                    h = sizeSM * 1.4;
                    break;
                }
                case TooltipLineKind.Event:
                    w = 13.0 + GetLayout(engine, line.Text, sizeXS, medium: false).Width;
                    h = sizeXS * 1.4 + 4.0;
                    break;
                default: // Note
                {
                    var natural = GetLayout(engine, line.Text, sizeXS, medium: false);
                    w = Math.Min(natural.Width, maxInner);
                    if (natural.Width > maxInner)
                    {
                        var wrapped = GetLayout(engine, line.Text, sizeXS, medium: false, maxWidth: (float)maxInner, wrap: true);
                        h = Math.Max(sizeXS * 1.4, wrapped.Height);
                    }
                    else
                    {
                        h = sizeXS * 1.4;
                    }
                    break;
                }
            }
            if (w > contentW) contentW = w;
            contentH += h + (i > 0 ? lineGap : 0.0);
        }

        double minW = Math.Min(TooltipMinWidth, maxWidth);
        double finalW = Math.Clamp(contentW + TooltipPadX * 2.0, minW, maxWidth);
        double finalH = contentH + TooltipPadY * 2.0;
        return new Size((float)Math.Ceiling(finalW), (float)Math.Ceiling(finalH));
    }

    public void RenderFocus(DrawingContext dc, TextEngine engine, Rect bounds, in FocusPaintState state)
    {
        if (bounds.Width <= 2f || bounds.Height <= 2f || state.PlotWidth <= 1.0)
        {
            return;
        }

        var tokens = state.Tokens;
        float ox = bounds.Left;
        float oy = bounds.Top;
        float plotW = (float)state.PlotWidth;
        float plotH = (float)state.PlotHeight;
        float top = (float)BrushChartMath.PlotTop;
        double ySpan = Math.Max(1e-9, state.YMax - state.YMin);
        float sizeXS = (float)(tokens.TypeXS > 0 ? tokens.TypeXS : 12.0);
        float sizeSM = (float)(tokens.TypeSM > 0 ? tokens.TypeSM : 13.0);

        double yMin = state.YMin;
        double viewStartMs = state.ViewStartMs;
        double viewSpanMs = Math.Max(1.0, state.ViewEndMs - state.ViewStartMs);
        double MapY(double v) => top + (1.0 - (v - yMin) / ySpan) * (plotH - top);
        double MapX(double t) => (t - viewStartMs) / viewSpanMs * plotW;

        // 1. Animated horizontal gridlines & right-hand value gutter labels
        var ticks = state.YTicks;
        for (int i = 0; i < ticks.Count; i++)
        {
            var tick = ticks[i];
            if (tick.Opacity <= 0.002) continue;

            double rawY = MapY(tick.Value);
            float ySnap = oy + MathF.Round((float)rawY) + 0.5f;

            if (state.ShowGrid && rawY < plotH - 1.0 && rawY >= 0.0)
            {
                Color gridColor = tick.Opacity >= 0.999
                    ? tokens.Border
                    : Oklch.WithAlpha(tokens.Border, tokens.Border.A * tick.Opacity);
                dc.DrawLine(new Point(ox, ySnap), new Point(ox + plotW, ySnap), gridColor, s_gridStroke);
            }

            if (rawY >= -8.0 && rawY <= plotH + 8.0)
            {
                var label = GetLayout(engine, tick.Label, sizeXS, medium: false, tabular: true);
                Color textColor = tick.Opacity >= 0.999
                    ? tokens.TextMuted
                    : Oklch.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * tick.Opacity);
                label.Paint(dc, new Point(ox + plotW + 10f, oy + MathF.Round((float)(rawY - label.Height * 0.5))), new Paint(textColor));
            }
        }

        // Crisp baseline
        float baseY = oy + plotH - 0.5f;
        dc.DrawLine(new Point(ox, baseY), new Point(ox + plotW, baseY), tokens.BorderStrong, s_baselineStroke);

        // Empty state
        if (!state.HasData)
        {
            var msg = GetLayout(engine, state.EmptyMessage, sizeSM, medium: false);
            float mx = ox + (plotW - msg.Width) * 0.5f;
            float my = oy + (plotH - msg.Height) * 0.5f;
            msg.Paint(dc, new Point(MathF.Round(mx), MathF.Round(my)), new Paint(tokens.TextMuted));
            if (state.ShowFocusRing)
            {
                DrawFocusRing(dc, ox, oy, plotW, plotH, tokens);
            }
            return;
        }

        Color eventColor = tokens.Series2;
        var events = state.Events;

        // 2. Event vertical hairlines behind the curves
        for (int i = 0; i < events.Length; i++)
        {
            var ev = events[i];
            if (ev.TimeMs < state.ViewStartMs || ev.TimeMs > state.ViewEndMs) continue;
            float ex = ox + MathF.Round((float)MapX(ev.TimeMs)) + 0.5f;
            bool active = state.HoveredEventIndex == i || state.ActiveEventIndex == i;
            Color ruleColor = active ? eventColor : tokens.BorderStrong;
            dc.DrawLine(new Point(ex, oy + top - 10f), new Point(ex, oy + plotH), ruleColor, s_eventRuleStroke);
        }

        // 3. Curves, area washes, and density-crossfaded trend + low/high band
        double reveal = Math.Clamp(state.RevealProgress, 0.0, 1.0);
        double detail = Math.Clamp(state.Detail, 0.0, 1.0);
        dc.Save();
        dc.ClipRect(new Rect(ox, oy - 8f, MathF.Max(0f, plotW * (float)reveal), plotH + 16f));
        if (ox != 0f || oy != 0f)
        {
            dc.Translate(ox, oy);
        }

        for (int si = 0; si < state.Series.Length; si++)
        {
            var s = state.Series[si];
            if (state.UseDensitySmoothing && si == 0 && (s.BandPath is not null || s.TrendPath is not null))
            {
                if (s.BandPath is not null && detail < 0.999)
                {
                    Color bandColor = Oklch.WithAlpha(s.Color, 0.14 * (1.0 - detail));
                    dc.FillPath(s.BandPath, bandColor);
                }
                if (state.ShowArea && s.AreaPath is not null && detail > 0.001)
                {
                    DrawAreaWash(dc, s.AreaPath, s.Color, detail, top, plotH);
                }
                if (s.TrendPath is not null && detail < 0.999)
                {
                    Color trendColor = Oklch.WithAlpha(s.Color, s.Color.A * (1.0 - detail));
                    dc.StrokePath(s.TrendPath, trendColor, s_seriesStroke);
                }
                if (s.LinePath is not null && detail > 0.001)
                {
                    Color lineColor = detail >= 0.999 ? s.Color : Oklch.WithAlpha(s.Color, s.Color.A * detail);
                    dc.StrokePath(s.LinePath, lineColor, s_seriesStroke);
                }
            }
            else
            {
                if (state.ShowArea && s.AreaPath is not null)
                {
                    double alphaScale = state.Series.Length > 1 ? 0.78 : 1.0;
                    DrawAreaWash(dc, s.AreaPath, s.Color, alphaScale, top, plotH);
                }
                if (s.LinePath is not null)
                {
                    dc.StrokePath(s.LinePath, s.Color, s_seriesStroke);
                }
            }
        }
        dc.Restore();

        // 4. Crosshair hairline + active series focus dots
        if (state.CrosshairShown > 0.002)
        {
            double shown = Math.Clamp(state.CrosshairShown, 0.0, 1.0);
            float hx = ox + MathF.Round((float)state.CrosshairX) + 0.5f;
            Color hairColor = Oklch.WithAlpha(tokens.Foreground, 0.45 * shown);
            dc.DrawLine(new Point(hx, oy + top - 10f), new Point(hx, oy + plotH), hairColor, s_crosshairStroke);

            Color haloColor = shown >= 0.999 ? tokens.Surface : Oklch.WithAlpha(tokens.Surface, tokens.Surface.A * shown);
            for (int si = 0; si < state.Series.Length; si++)
            {
                var s = state.Series[si];
                if (!s.HasActiveDot) continue;
                var pt = new Point(ox + s.ActiveDot.X, oy + s.ActiveDot.Y);
                Color dotColor = shown >= 0.999 ? s.Color : Oklch.WithAlpha(s.Color, s.Color.A * shown);
                dc.FillCircle(pt, 6f, haloColor);
                dc.FillCircle(pt, 4f, dotColor);
            }
        }

        // 5. Event annotation dots and collision-free inline labels (1:1 with TKCode.Arc DrawEvents)
        DrawEvents(dc, engine, ox, oy, plotW, state.ViewStartMs, state.ViewEndMs, events, state.HoveredEventIndex, state.ActiveEventIndex, eventColor, tokens);

        // 6. Adaptive calendar X-axis ticks (outermost labels clamped inside plot bounds)
        var mutedPaint = new Paint(tokens.TextMuted);
        var timeTicks = state.TimeTicks;
        for (int i = 0; i < timeTicks.Count; i++)
        {
            var (timeMs, text) = timeTicks[i];
            double tx = MapX(timeMs);
            var layout = GetLayout(engine, text, sizeXS, medium: false, tabular: true);
            float w = layout.Width;
            double shift = tx < 24.0 ? 0.0 : tx > plotW - 24.0 ? w : w * 0.5;
            float drawX = ox + MathF.Round((float)Math.Clamp(tx - shift, 0.0, Math.Max(0.0, plotW - w)));
            layout.Paint(dc, new Point(drawX, oy + plotH + 9f), mutedPaint);
        }

        // 7. Focus ring when keyboard focused
        if (state.ShowFocusRing)
        {
            DrawFocusRing(dc, ox, oy, plotW, plotH, tokens);
        }

        // 8. Floating spring-gliding tooltip card
        if (state.TooltipOpacity > 0.002 && state.TooltipLines.Count > 0)
        {
            DrawTooltip(dc, engine, ox, oy, in state);
        }
    }

    public void RenderOverview(DrawingContext dc, Rect bounds, in OverviewPaintState state)
    {
        if (bounds.Width <= 2f || bounds.Height <= 2f || state.StripWidth <= 1.0)
        {
            return;
        }

        var tokens = state.Tokens;
        float ox = bounds.Left;
        float oy = bounds.Top;
        float stripW = (float)state.StripWidth;
        float stripH = (float)state.StripHeight;
        float rad = (float)BrushChartMath.OverviewCornerRadius;
        var stripRect = new Rect(ox, oy, stripW, stripH);
        var stripRr = new RoundRect(stripRect, rad);

        // Track background matching TKCode.Arc: Foreground @ 2.5% alpha
        dc.FillRoundRect(stripRr, Oklch.WithAlpha(tokens.Foreground, 0.025));

        if (!state.HasData)
        {
            dc.StrokeRoundRect(stripRr, tokens.BorderSubtle, s_gridStroke);
            return;
        }

        double totalSpan = Math.Max(1.0, state.LastMs - state.FirstMs);
        float wx0 = (float)Math.Clamp((state.ViewStartMs - state.FirstMs) / totalSpan * stripW, 0.0, stripW);
        float wx1 = (float)Math.Clamp((state.ViewEndMs - state.FirstMs) / totalSpan * stripW, wx0, stripW);
        float selW = MathF.Max(2f, wx1 - wx0);

        Color primaryColor = state.Series.Length > 0 ? state.Series[0].Color : tokens.Series1;
        Color mutedArea = Oklch.WithAlpha(tokens.Foreground, 0.04);
        Color mutedLine = Oklch.MixOklab(tokens.Surface, tokens.Foreground, 0.28);

        // Clip entire strip contents to rounded track
        dc.Save();
        dc.ClipRoundRect(stripRr);

        // Unselected full-history curves (muted)
        dc.Save();
        if (ox != 0f || oy != 0f) dc.Translate(ox, oy);
        for (int i = 0; i < state.Series.Length; i++)
        {
            var s = state.Series[i];
            if (s.AreaPath is not null) dc.FillPath(s.AreaPath, mutedArea);
            if (s.LinePath is not null) dc.StrokePath(s.LinePath, mutedLine, s_overviewLineStroke);
        }
        dc.Restore();

        // Selected brush window slice (full color)
        dc.Save();
        dc.ClipRect(new Rect(ox + wx0, oy - 2f, selW, stripH + 4f));
        if (ox != 0f || oy != 0f) dc.Translate(ox, oy);
        for (int i = 0; i < state.Series.Length; i++)
        {
            var s = state.Series[i];
            double areaAlpha = state.Series.Length > 1 ? 0.09 : 0.12;
            if (s.AreaPath is not null) dc.FillPath(s.AreaPath, Oklch.WithAlpha(s.Color, areaAlpha));
            if (s.LinePath is not null) dc.StrokePath(s.LinePath, s.Color, s_overviewLineStroke);
        }
        dc.Restore();

        // Event marker dots along the overview curve
        Color eventColor = tokens.Series2;
        for (int i = 0; i < state.EventMarks.Count; i++)
        {
            var pt = new Point(ox + state.EventMarks[i].X, oy + state.EventMarks[i].Y);
            dc.FillCircle(pt, 4f, tokens.Surface);
            dc.FillCircle(pt, 2.5f, eventColor);
        }

        // Dimmed curtains outside the brush window (matching TKCode.Arc Surface @ 45% alpha)
        Color shade = Oklch.WithAlpha(tokens.Surface, 0.46);
        if (wx0 > 0.5f)
        {
            dc.FillRect(new Rect(ox, oy, wx0, stripH), shade);
        }
        if (wx1 < stripW - 0.5f)
        {
            dc.FillRect(new Rect(ox + wx1, oy, stripW - wx1, stripH), shade);
        }

        dc.Restore();

        // Subtle outer track border
        dc.StrokeRoundRect(stripRr, tokens.BorderSubtle, s_gridStroke);

        // Brush window selection ring
        var ringRect = new Rect(ox + wx0 + 0.5f, oy + 0.5f, MathF.Max(1f, selW - 1f), MathF.Max(1f, stripH - 1f));
        var ringRr = new RoundRect(ringRect, MathF.Min(rad, selW * 0.5f));
        Color ringColor = Oklch.WithAlpha(primaryColor, state.ShowFocusRing ? 0.95 : 0.50);
        dc.StrokeRoundRect(ringRr, ringColor, s_windowRingStroke);

        if (state.ShowFocusRing)
        {
            var focusRr = new RoundRect(new Rect(ox + wx0 - 1.5f, oy - 1.5f, selW + 3f, stripH + 3f), MathF.Min(rad + 2f, (selW + 3f) * 0.5f));
            dc.StrokeRoundRect(focusRr, tokens.FocusRing, s_focusRingStroke);
        }

        // Raised left and right resize grip handles with crisp inner grip bar (matching TKCode.Arc BrushChartThumb)
        DrawHandle(dc, ox + wx0, oy + stripH * 0.5f, state.LeftHandleScale, tokens);
        DrawHandle(dc, ox + wx1, oy + stripH * 0.5f, state.RightHandleScale, tokens);
    }

    private static void DrawHandle(DrawingContext dc, float centerX, float centerY, double scale, ArcDesignTokens tokens)
    {
        float h = (float)(22.0 * Math.Clamp(scale, 0.9, 1.25));
        float w = 6.0f;
        var rect = new Rect(centerX - w * 0.5f, centerY - h * 0.5f, w, h);
        var rr = new RoundRect(rect, 3.0f);

        dc.DrawBoxShadow(rr, tokens.IsDark ? s_handleShadowDark : s_handleShadowLight);
        dc.FillRoundRect(rr, tokens.SurfaceRaised);
        dc.StrokeRoundRect(rr, Oklch.WithAlpha(tokens.Foreground, 0.28), s_handleBorderStroke);

        // Subtle vertical grip bar inside handle pill
        float gripHalf = MathF.Max(3f, h * 0.22f);
        float gx = MathF.Round(centerX) + 0.5f;
        dc.DrawLine(
            new Point(gx, centerY - gripHalf),
            new Point(gx, centerY + gripHalf),
            Oklch.WithAlpha(tokens.Foreground, 0.34),
            s_handleGripStroke);
    }

    private static void DrawAreaWash(DrawingContext dc, VectorPath areaPath, Color color, double alphaScale, float top, float bottom)
    {
        Color topColor = Oklch.WithAlpha(color, 0.14 * alphaScale);
        Color botColor = Oklch.WithAlpha(color, 0.015 * alphaScale);
        var brush = new LinearGradientBrush(
            new Point(0f, top),
            new Point(0f, bottom),
            [new GradientStop(0f, topColor), new GradientStop(1f, botColor)]);
        dc.FillPath(areaPath, new Paint(brush));
    }

    private void DrawEvents(
        DrawingContext dc,
        TextEngine engine,
        float ox,
        float oy,
        float plotW,
        double viewStartMs,
        double viewEndMs,
        EventVisual[] events,
        int? hoveredEventIndex,
        int? activeEventIndex,
        Color eventColor,
        ArcDesignTokens tokens)
    {
        if (events.Length == 0) return;

        float sizeXS = (float)(tokens.TypeXS > 0 ? tokens.TypeXS : 12.0);
        double span = Math.Max(1.0, viewEndMs - viewStartMs);
        double MapX(double t) => (t - viewStartMs) / span * plotW;

        _labelledEvents.Clear();
        double edge = double.NegativeInfinity;

        for (int i = 0; i < events.Length; i++)
        {
            var ev = events[i];
            if (ev.TimeMs < viewStartMs || ev.TimeMs > viewEndMs) continue;

            double px = MapX(ev.TimeMs);
            var text = GetLayout(engine, ev.Label, sizeXS, medium: false);
            double w = text.Width + 4.0;

            double next = (i + 1 < events.Length && events[i + 1].TimeMs <= viewEndMs)
                ? MapX(events[i + 1].TimeMs) - 10.0
                : plotW;

            if (px + 14.0 >= edge && px + 14.0 + w <= next)
            {
                _labelledEvents[ev.TimeMs] = false;
                edge = px + 14.0 + w + 8.0;
                continue;
            }

            double prev = (i > 0 && events[i - 1].TimeMs >= viewStartMs)
                ? MapX(events[i - 1].TimeMs)
                : double.NegativeInfinity;

            if (px - 14.0 - w >= Math.Max(0.0, edge) && (double.IsNegativeInfinity(prev) || px - 14.0 - w >= prev + 12.0))
            {
                _labelledEvents[ev.TimeMs] = true;
                edge = px + 12.0;
                continue;
            }

            edge = Math.Max(edge, px + 12.0);
        }

        for (int i = 0; i < events.Length; i++)
        {
            var ev = events[i];
            if (ev.TimeMs < viewStartMs || ev.TimeMs > viewEndMs) continue;

            float px = ox + (float)MapX(ev.TimeMs);
            bool active = hoveredEventIndex == i || activeEventIndex == i;
            var center = new Point(px, oy + 18f);
            float r = active ? 4.55f : 3.5f;

            dc.FillCircle(center, r + 2f, tokens.Surface);
            dc.FillCircle(center, r, eventColor);

            if (_labelledEvents.TryGetValue(ev.TimeMs, out bool flip))
            {
                var label = GetLayout(engine, ev.Label, sizeXS, medium: false);
                float lx = flip ? px - 12f - 6f - label.Width : px + 12f;
                Color labelColor = active ? tokens.Foreground : tokens.TextSecondary;
                label.Paint(dc, new Point(MathF.Round(lx), MathF.Round(center.Y - label.Height * 0.5f)), new Paint(labelColor));
            }
        }
    }

    private static void DrawFocusRing(DrawingContext dc, float ox, float oy, float plotW, float plotH, ArcDesignTokens tokens)
    {
        var rect = new Rect(ox + 1f, oy + 1f, MathF.Max(2f, plotW - 2f), MathF.Max(2f, plotH - 2f));
        dc.StrokeRoundRect(new RoundRect(rect, 8f), tokens.FocusRing, s_focusRingStroke);
    }

    private void DrawTooltip(DrawingContext dc, TextEngine engine, float ox, float oy, in FocusPaintState state)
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
        float sizeBase = (float)(tokens.TypeBase > 0 ? tokens.TypeBase : 14.0);
        float x = cardX + TooltipPadX;
        float y = cardY + TooltipPadY;
        float innerW = MathF.Max(1f, size.Width - TooltipPadX * 2f + 1f);
        float lineGap = state.TooltipLineGap;

        var lines = state.TooltipLines;
        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (i > 0) y += lineGap;

            switch (line.Kind)
            {
                case TooltipLineKind.Title:
                {
                    float h = sizeXS * 1.4f;
                    var layout = GetLayout(engine, line.Text, sizeXS, medium: false, maxWidth: innerW, tabular: true);
                    layout.Paint(dc, new Point(x, y + (h - layout.Height) * 0.5f), new Paint(tokens.TextSecondary));
                    y += h + 2f;
                    break;
                }
                case TooltipLineKind.Value:
                {
                    var layout = GetLayout(engine, line.Text, sizeBase, medium: true, maxWidth: innerW, wrap: true, tabular: true);
                    float h = MathF.Max(sizeBase * 1.4f, layout.Height);
                    layout.Paint(dc, new Point(x, y + (h - layout.Height) * 0.5f), new Paint(tokens.Foreground));
                    y += h;
                    break;
                }
                case TooltipLineKind.Row:
                {
                    float h = sizeSM * 1.4f;
                    float midY = y + h * 0.5f;
                    dc.FillRoundRect(new RoundRect(new Rect(x, midY - 1.25f, 10f, 2.5f), 1.25f), line.Swatch);

                    var valLayout = GetLayout(engine, line.Value ?? string.Empty, sizeSM, medium: true, tabular: true);
                    float valX = cardX + size.Width - TooltipPadX - valLayout.Width;
                    float nameMaxW = MathF.Max(16f, valX - 12f - (x + 18f) + 1f);
                    var nameLayout = GetLayout(engine, line.Text, sizeSM, medium: false, maxWidth: nameMaxW);

                    nameLayout.Paint(dc, new Point(x + 18f, y + (h - nameLayout.Height) * 0.5f), new Paint(tokens.TextSecondary));
                    valLayout.Paint(dc, new Point(valX, y + (h - valLayout.Height) * 0.5f), new Paint(tokens.Foreground));
                    y += h;
                    break;
                }
                case TooltipLineKind.Event:
                {
                    float h = sizeXS * 1.4f;
                    float midY = y + 4f + h * 0.5f;
                    dc.FillCircle(new Point(x + 3.5f, midY), 3.2f, line.Swatch);
                    var layout = GetLayout(engine, line.Text, sizeXS, medium: false, maxWidth: MathF.Max(16f, innerW - 13f));
                    layout.Paint(dc, new Point(x + 13f, y + 4f + (h - layout.Height) * 0.5f), new Paint(tokens.Foreground));
                    y += h + 4f;
                    break;
                }
                default: // Note
                {
                    var layout = GetLayout(engine, line.Text, sizeXS, medium: false, maxWidth: innerW, wrap: true);
                    float h = MathF.Max(sizeXS * 1.4f, layout.Height);
                    layout.Paint(dc, new Point(x, y + (h - layout.Height) * 0.5f), new Paint(tokens.TextMuted));
                    y += h;
                    break;
                }
            }
        }

        dc.Restore();
        dc.PopLayer();
    }
}
