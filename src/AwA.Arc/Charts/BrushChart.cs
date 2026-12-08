using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>An event marked on a time chart (<see cref="BrushChart"/>).</summary>
public sealed record ChartAnnotation(DateTimeOffset Date, string Label, string? Description = null);

/// <summary>A window of time representing the visible range of a <see cref="BrushChart"/>.</summary>
public readonly record struct ChartTimeRange(DateTimeOffset Start, DateTimeOffset End)
{
    /// <summary>The length of the window.</summary>
    public TimeSpan Span => End - Start;
}

/// <summary>Single timestamped numeric observation for <see cref="BrushChart"/>.</summary>
public sealed record BrushPoint(DateTimeOffset Date, double Value);

/// <summary>Named time series for <see cref="BrushChart"/>.</summary>
public sealed record BrushSeries(string Name, IReadOnlyList<BrushPoint> Points, Color? Color = null);

/// <summary>Pure helper calculating normalized brush windows and slice ranges.</summary>
public static class BrushWindowMath
{
    public static (double StartT, double EndT) ClampWindow(double startT, double endT, double minSpan = 0.04)
    {
        double s = double.IsFinite(startT) ? Math.Clamp(startT, 0.0, 1.0) : 0.0;
        double e = double.IsFinite(endT) ? Math.Clamp(endT, 0.0, 1.0) : 1.0;
        if (s > e) (s, e) = (e, s);
        double min = Math.Clamp(minSpan, 0.01, 1.0);
        if (e - s < min)
        {
            double mid = (s + e) * 0.5;
            s = Math.Clamp(mid - min * 0.5, 0.0, 1.0 - min);
            e = s + min;
        }
        return (s, e);
    }

    public static ChartTimeRange ResolveRange(DateTimeOffset minDate, DateTimeOffset maxDate, double startT, double endT)
    {
        var (s, e) = ClampWindow(startT, endT, 0.0);
        long spanTicks = Math.Max(0L, maxDate.Ticks - minDate.Ticks);
        var start = new DateTimeOffset(minDate.Ticks + (long)Math.Round(spanTicks * s), minDate.Offset);
        var end = new DateTimeOffset(minDate.Ticks + (long)Math.Round(spanTicks * e), minDate.Offset);
        return new ChartTimeRange(start, end);
    }
}

/// <summary>
/// Interactive time-series focus + overview brush chart: drag handles or the shaded brush window on the overview
/// strip to zoom the main plot, hover for exact multi-series readouts, inspect event annotations, and reset zoom.
/// </summary>
public sealed partial class BrushChart : Component
{
    private const float PadLeft = 14f;
    private const float PadRight = 14f;
    private const float PadTop = 14f;
    private const float PadBottom = 10f;
    private const double MinBrushSpan = 0.06;

    private enum DragMode { None, Move, ResizeLeft, ResizeRight, NewBrush }

    private readonly State<double> _startT = new(0.0);
    private readonly State<double> _endT = new(1.0);
    private readonly State<double> _hoverT = new(-1.0);
    private readonly Ref<Element> _mainRef = new();
    private readonly Ref<Element> _overviewRef = new();

    private DragMode _dragMode;
    private double _dragAnchorT;
    private double _dragOrigStart;
    private double _dragOrigEnd;
    private bool _rangeInitialized;

    public string? Title { get; set; }
    public string? Description { get; set; }
    public IReadOnlyList<BrushSeries> Series { get; set; } = Array.Empty<BrushSeries>();
    public IReadOnlyList<ChartAnnotation>? Annotations { get; set; }
    public double InitialStartFraction { get; set; } = 0.0;
    public double InitialEndFraction { get; set; } = 1.0;
    public float Width { get; set; } = 520f;
    public float Height { get; set; } = 210f;
    public float OverviewHeight { get; set; } = 52f;
    public bool ShowArea { get; set; } = true;
    public Action<ChartTimeRange>? OnRangeChanged { get; set; }
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        if (!_rangeInitialized)
        {
            var (initS, initE) = BrushWindowMath.ClampWindow(InitialStartFraction, InitialEndFraction, MinBrushSpan);
            _startT.Value = initS;
            _endT.Value = initE;
            _rangeInitialized = true;
        }

        var tokens = ArcThemeManager.Tokens;
        var seriesList = Series ?? Array.Empty<BrushSeries>();
        var annotations = Annotations ?? Array.Empty<ChartAnnotation>();
        float width = MathF.Max(180f, Width);
        float height = MathF.Max(110f, Height);
        float overviewH = MathF.Max(36f, OverviewHeight);

        var (minDate, maxDate, hasDates) = ComputeDomain(seriesList);
        double startT = _startT.Value;
        double endT = _endT.Value;
        double hoverT = _hoverT.Value;

        var visibleRange = hasDates
            ? BrushWindowMath.ResolveRange(minDate, maxDate, startT, endT)
            : new ChartTimeRange(DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch);

        Color[] palette = [tokens.Series1, tokens.Series2, tokens.Series3, tokens.Series4];
        bool showArea = ShowArea;

        var mainSurface = new PaintSurface((dc, bounds) => DrawMainPlot(
            dc, bounds, seriesList, annotations, palette, tokens,
            minDate, maxDate, hasDates, startT, endT, hoverT, showArea))
        {
            Ref = _mainRef,
            Width = width,
            Height = height,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
            Class = "block cursor-crosshair",
            OnPointerMove = e => UpdateMainHover(e),
            OnPointerLeave = _ => _hoverT.Value = -1.0,
        };

        var overviewSurface = new PaintSurface((dc, bounds) => DrawOverview(
            dc, bounds, seriesList, palette, tokens,
            minDate, maxDate, hasDates, startT, endT))
        {
            Ref = _overviewRef,
            Width = width,
            Height = overviewH,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, overviewH),
            Class = "block cursor-ew-resize",
            OnPointerDown = e => OnOverviewPointerDown(e, minDate, maxDate, hasDates),
            OnPointerMove = e => OnOverviewPointerMove(e, minDate, maxDate, hasDates),
            OnPointerUp = _ => _dragMode = DragMode.None,
            OnPointerLeave = _ => _dragMode = DragMode.None,
        };

        double tipX = width * 0.5;
        double tipY = 10.0;
        Node? tipContent = null;
        if (hoverT >= 0.0 && hoverT <= 1.0 && hasDates && seriesList.Count > 0)
        {
            double fullT = startT + hoverT * (endT - startT);
            long ticks = minDate.Ticks + (long)Math.Round((maxDate.Ticks - minDate.Ticks) * fullT);
            var hoveredDate = new DateTimeOffset(ticks, minDate.Offset);
            double plotW = Math.Max(1.0, width - PadLeft - PadRight);
            double px = PadLeft + hoverT * plotW;
            tipX = px + 170.0 <= width - 8.0 ? px + 12.0 : Math.Max(8.0, px - 160.0);

            var lines = new NodeList
            {
                new UIText(hoveredDate.ToString("MMM d, yyyy", CultureInfo.CurrentCulture))
                {
                    Class = "text-[11px] font-medium text-secondary mb-0.5",
                },
            };
            for (int si = 0; si < seriesList.Count; si++)
            {
                var s = seriesList[si];
                if (!TrySampleAt(s.Points, hoveredDate, out double val)) continue;
                var c = s.Color ?? palette[si % palette.Length];
                lines.Add(new Div
                {
                    Class = "flex items-center justify-between gap-3 text-xs",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-1.5",
                            Children =
                            [
                                new Div { Class = "size-2 rounded-pill shrink-0", Style = "background-color: " + Oklch.ToCssHex(c) + ";" },
                                new UIText(s.Name) { Class = "text-muted" },
                            ],
                        },
                        new UIText(val.ToString("0.##", CultureInfo.CurrentCulture)) { Class = "font-semibold tabular-nums text-foreground" },
                    ],
                });
            }
            tipContent = new Div { Class = "flex flex-col gap-0.5 min-w-[136px]", Children = lines };
        }

        var children = new NodeList(4);

        var header = new Div { Class = "flex items-center justify-between gap-3 mb-2" };
        var leftHeader = new Div { Class = "flex flex-col gap-0.5" };
        if (!string.IsNullOrEmpty(Title))
        {
            leftHeader.Children.Add(new UIText(Title) { Class = "text-sm font-semibold text-foreground" });
        }
        if (!string.IsNullOrEmpty(Description))
        {
            leftHeader.Children.Add(new UIText(Description) { Class = "text-xs text-muted" });
        }
        header.Children.Add(leftHeader);

        var rangeControls = new Div { Class = "flex items-center gap-2" };
        if (hasDates)
        {
            string rangeLabel = string.Format(
                CultureInfo.CurrentCulture,
                "{0:MMM d} – {1:MMM d, yyyy}",
                visibleRange.Start,
                visibleRange.End);
            rangeControls.Children.Add(new UIText(rangeLabel) { Class = "text-xs text-secondary tabular-nums" });
        }
        bool isZoomed = startT > 0.005 || endT < 0.995;
        if (isZoomed)
        {
            var resetBtn = new UIButton
            {
                Class = "rounded-control border border-border bg-surface-muted/70 px-2 py-0.5 text-[11px] font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ => SetWindow(0.0, 1.0, minDate, maxDate, hasDates),
                Children = [new UIText("Reset")],
            };
            resetBtn.Attributes["type"] = "button";
            rangeControls.Children.Add(resetBtn);
        }
        header.Children.Add(rangeControls);
        children.Add(header);

        children.Add(new Div
        {
            Class = "relative",
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
            Children =
            [
                mainSurface,
                new ArcChartTooltip
                {
                    Open = tipContent is not null,
                    TargetX = tipX,
                    TargetY = tipY,
                    CenterX = false,
                    CenterY = false,
                    Content = tipContent,
                },
            ],
        });

        children.Add(new Div
        {
            Class = "mt-2 rounded-control border border-border-subtle bg-surface-muted/35 overflow-hidden",
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, overviewH),
            Children = [overviewSurface],
        });

        return ArcParts.Style(
            new Div { Children = children },
            "arc-brush-chart",
            "inline-flex flex-col rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private void SetWindow(double s, double e, DateTimeOffset minDate, DateTimeOffset maxDate, bool hasDates)
    {
        var (cs, ce) = BrushWindowMath.ClampWindow(s, e, MinBrushSpan);
        _startT.Value = cs;
        _endT.Value = ce;
        if (hasDates)
        {
            OnRangeChanged?.Invoke(BrushWindowMath.ResolveRange(minDate, maxDate, cs, ce));
        }
    }

    private void UpdateMainHover(PointerEvent e)
    {
        if (_mainRef.Current is not { } el) { _hoverT.Value = -1.0; return; }
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        float plotW = rect.Width - PadLeft - PadRight;
        if (plotW <= 0) { _hoverT.Value = -1.0; return; }
        float lx = e.Position.X - rect.Left - PadLeft;
        if (lx < 0 || lx > plotW) { _hoverT.Value = -1.0; return; }
        _hoverT.Value = Math.Clamp(lx / plotW, 0.0, 1.0);
    }

    private double OverviewFraction(PointerEvent e)
    {
        if (_overviewRef.Current is not { } el) return -1.0;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        float plotW = rect.Width - PadLeft - PadRight;
        if (plotW <= 0) return -1.0;
        return Math.Clamp((e.Position.X - rect.Left - PadLeft) / plotW, 0.0, 1.0);
    }

    private void OnOverviewPointerDown(PointerEvent e, DateTimeOffset minDate, DateTimeOffset maxDate, bool hasDates)
    {
        double t = OverviewFraction(e);
        if (t < 0) return;
        double s = _startT.Peek();
        double end = _endT.Peek();
        const double handleTol = 0.03;

        _dragAnchorT = t;
        _dragOrigStart = s;
        _dragOrigEnd = end;

        if (Math.Abs(t - s) <= handleTol)
        {
            _dragMode = DragMode.ResizeLeft;
        }
        else if (Math.Abs(t - end) <= handleTol)
        {
            _dragMode = DragMode.ResizeRight;
        }
        else if (t > s && t < end)
        {
            _dragMode = DragMode.Move;
        }
        else
        {
            _dragMode = DragMode.NewBrush;
            double half = Math.Max(MinBrushSpan * 0.5, (end - s) * 0.5);
            double ns = Math.Clamp(t - half, 0.0, 1.0 - half * 2.0);
            SetWindow(ns, ns + half * 2.0, minDate, maxDate, hasDates);
        }
    }

    private void OnOverviewPointerMove(PointerEvent e, DateTimeOffset minDate, DateTimeOffset maxDate, bool hasDates)
    {
        if (_dragMode == DragMode.None) return;
        double t = OverviewFraction(e);
        if (t < 0) return;

        switch (_dragMode)
        {
            case DragMode.Move:
            {
                double delta = t - _dragAnchorT;
                double span = _dragOrigEnd - _dragOrigStart;
                double ns = Math.Clamp(_dragOrigStart + delta, 0.0, 1.0 - span);
                SetWindow(ns, ns + span, minDate, maxDate, hasDates);
                break;
            }
            case DragMode.ResizeLeft:
                SetWindow(Math.Min(t, _dragOrigEnd - MinBrushSpan), _dragOrigEnd, minDate, maxDate, hasDates);
                break;
            case DragMode.ResizeRight:
                SetWindow(_dragOrigStart, Math.Max(t, _dragOrigStart + MinBrushSpan), minDate, maxDate, hasDates);
                break;
            case DragMode.NewBrush:
                SetWindow(_dragAnchorT, t, minDate, maxDate, hasDates);
                break;
        }
    }

    private static (DateTimeOffset Min, DateTimeOffset Max, bool HasDates) ComputeDomain(IReadOnlyList<BrushSeries> seriesList)
    {
        DateTimeOffset min = DateTimeOffset.MaxValue;
        DateTimeOffset max = DateTimeOffset.MinValue;
        bool any = false;
        for (int si = 0; si < seriesList.Count; si++)
        {
            var pts = seriesList[si].Points;
            if (pts is null) continue;
            for (int i = 0; i < pts.Count; i++)
            {
                var d = pts[i].Date;
                if (!any) { min = d; max = d; any = true; }
                else
                {
                    if (d < min) min = d;
                    if (d > max) max = d;
                }
            }
        }
        if (!any) return (DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, false);
        if (max <= min) max = min.AddDays(1);
        return (min, max, true);
    }

    private static bool TrySampleAt(IReadOnlyList<BrushPoint>? pts, DateTimeOffset target, out double value)
    {
        value = 0;
        if (pts is null || pts.Count == 0) return false;
        long targetTicks = target.Ticks;
        int best = 0;
        long bestDiff = long.MaxValue;
        for (int i = 0; i < pts.Count; i++)
        {
            long diff = Math.Abs(pts[i].Date.Ticks - targetTicks);
            if (diff < bestDiff)
            {
                bestDiff = diff;
                best = i;
            }
        }
        value = pts[best].Value;
        return double.IsFinite(value);
    }

    private static void DrawMainPlot(
        DrawingContext dc,
        Rect bounds,
        IReadOnlyList<BrushSeries> seriesList,
        IReadOnlyList<ChartAnnotation> annotations,
        Color[] palette,
        ArcDesignTokens tokens,
        DateTimeOffset minDate,
        DateTimeOffset maxDate,
        bool hasDates,
        double startT,
        double endT,
        double hoverT,
        bool showArea)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0) return;

        float left = bounds.Left + PadLeft;
        float right = bounds.Right - PadRight;
        float top = bounds.Top + PadTop;
        float bottom = bounds.Bottom - PadBottom;
        float plotW = MathF.Max(1f, right - left);
        float plotH = MathF.Max(1f, bottom - top);

        var gridStroke = new Stroke(1f);
        for (int g = 0; g < 4; g++)
        {
            float y = top + plotH * (g / 4f);
            dc.DrawLine(new Point(left, y), new Point(right, y), tokens.BorderSubtle, gridStroke);
        }
        dc.DrawLine(new Point(left, bottom), new Point(right, bottom), tokens.Border, gridStroke);

        if (!hasDates || seriesList.Count == 0) return;

        long totalTicks = Math.Max(1L, maxDate.Ticks - minDate.Ticks);
        long winStart = minDate.Ticks + (long)(totalTicks * startT);
        long winEnd = minDate.Ticks + (long)(totalTicks * endT);
        long winTicks = Math.Max(1L, winEnd - winStart);

        double minVal = double.PositiveInfinity;
        double maxVal = double.NegativeInfinity;
        bool hasAny = false;
        for (int si = 0; si < seriesList.Count; si++)
        {
            var pts = seriesList[si].Points;
            if (pts is null) continue;
            for (int i = 0; i < pts.Count; i++)
            {
                long t = pts[i].Date.Ticks;
                if (t < winStart || t > winEnd) continue;
                double v = pts[i].Value;
                if (!double.IsFinite(v)) continue;
                hasAny = true;
                if (v < minVal) minVal = v;
                if (v > maxVal) maxVal = v;
            }
        }
        if (!hasAny)
        {
            // Fall back to full range
            for (int si = 0; si < seriesList.Count; si++)
            {
                var pts = seriesList[si].Points;
                if (pts is null) continue;
                for (int i = 0; i < pts.Count; i++)
                {
                    double v = pts[i].Value;
                    if (!double.IsFinite(v)) continue;
                    hasAny = true;
                    if (v < minVal) minVal = v;
                    if (v > maxVal) maxVal = v;
                }
            }
        }
        if (!hasAny) return;
        if (minVal > 0) minVal = 0;
        if (Math.Abs(maxVal - minVal) < 1e-9) maxVal = minVal + 1.0;

        dc.Save();
        dc.ClipRect(new Rect(left, top - 2f, plotW, plotH + 4f));

        // Annotations
        for (int ai = 0; ai < annotations.Count; ai++)
        {
            long at = annotations[ai].Date.Ticks;
            if (at < winStart || at > winEnd) continue;
            float ax = left + (float)((at - winStart) / (double)winTicks) * plotW;
            dc.DrawLine(new Point(ax, top), new Point(ax, bottom), ArcColor.WithOpacity(tokens.Series2, 0.55), new Stroke(1.25f));
            dc.FillCircle(new Point(ax, top + 4f), 3.2f, tokens.Series2);
        }

        // Series lines + areas
        for (int si = 0; si < seriesList.Count; si++)
        {
            var s = seriesList[si];
            if (s.Points is null || s.Points.Count < 2) continue;
            Color color = s.Color ?? palette[si % palette.Length];
            var mapped = new List<Point>(s.Points.Count);
            for (int i = 0; i < s.Points.Count; i++)
            {
                double v = s.Points[i].Value;
                if (!double.IsFinite(v)) continue;
                float nx = (float)((s.Points[i].Date.Ticks - winStart) / (double)winTicks);
                float ny = (float)((v - minVal) / (maxVal - minVal));
                mapped.Add(new Point(left + nx * plotW, bottom - ny * plotH));
            }
            if (mapped.Count < 2) continue;

            if (showArea)
            {
                var area = new PathBuilder();
                area.MoveTo(mapped[0]);
                for (int i = 1; i < mapped.Count; i++) area.LineTo(mapped[i]);
                area.LineTo(mapped[^1].X, bottom);
                area.LineTo(mapped[0].X, bottom);
                area.Close();
                dc.FillPath(area.ToPath(), ArcColor.WithOpacity(color, 0.14));
            }

            var line = new PathBuilder();
            line.MoveTo(mapped[0]);
            for (int i = 1; i < mapped.Count; i++) line.LineTo(mapped[i]);
            dc.StrokePath(line.ToPath(), color, new Stroke(2f, StrokeCap.Round, StrokeJoin.Round));
        }

        if (hoverT >= 0.0 && hoverT <= 1.0)
        {
            float hx = left + (float)hoverT * plotW;
            dc.DrawLine(new Point(hx, top), new Point(hx, bottom), ArcColor.WithOpacity(tokens.BorderStrong, 0.6), new Stroke(1f));
        }

        dc.Restore();
    }

    private static void DrawOverview(
        DrawingContext dc,
        Rect bounds,
        IReadOnlyList<BrushSeries> seriesList,
        Color[] palette,
        ArcDesignTokens tokens,
        DateTimeOffset minDate,
        DateTimeOffset maxDate,
        bool hasDates,
        double startT,
        double endT)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0 || !hasDates) return;

        float left = bounds.Left + PadLeft;
        float right = bounds.Right - PadRight;
        float top = bounds.Top + 6f;
        float bottom = bounds.Bottom - 6f;
        float plotW = MathF.Max(1f, right - left);
        float plotH = MathF.Max(1f, bottom - top);
        long totalTicks = Math.Max(1L, maxDate.Ticks - minDate.Ticks);

        double minVal = double.PositiveInfinity;
        double maxVal = double.NegativeInfinity;
        for (int si = 0; si < seriesList.Count; si++)
        {
            var pts = seriesList[si].Points;
            if (pts is null) continue;
            for (int i = 0; i < pts.Count; i++)
            {
                double v = pts[i].Value;
                if (!double.IsFinite(v)) continue;
                if (v < minVal) minVal = v;
                if (v > maxVal) maxVal = v;
            }
        }
        if (double.IsFinite(minVal) && double.IsFinite(maxVal))
        {
            if (minVal > 0) minVal = 0;
            if (Math.Abs(maxVal - minVal) < 1e-9) maxVal = minVal + 1.0;

            for (int si = 0; si < seriesList.Count; si++)
            {
                var pts = seriesList[si].Points;
                if (pts is null || pts.Count < 2) continue;
                Color c = ArcColor.WithOpacity(seriesList[si].Color ?? palette[si % palette.Length], 0.65);
                var pb = new PathBuilder();
                bool started = false;
                for (int i = 0; i < pts.Count; i++)
                {
                    double v = pts[i].Value;
                    if (!double.IsFinite(v)) continue;
                    float x = left + (float)((pts[i].Date.Ticks - minDate.Ticks) / (double)totalTicks) * plotW;
                    float y = bottom - (float)((v - minVal) / (maxVal - minVal)) * plotH;
                    if (!started) { pb.MoveTo(x, y); started = true; }
                    else pb.LineTo(x, y);
                }
                if (started)
                {
                    dc.StrokePath(pb.ToPath(), c, new Stroke(1.25f));
                }
            }
        }

        float selL = left + (float)startT * plotW;
        float selR = left + (float)endT * plotW;
        Color shade = ArcColor.WithOpacity(tokens.Background, 0.55);
        if (selL > left)
        {
            dc.FillRect(new Rect(left, bounds.Top, selL - left, bounds.Height), shade);
        }
        if (selR < right)
        {
            dc.FillRect(new Rect(selR, bounds.Top, right - selR, bounds.Height), shade);
        }

        var winRect = new Rect(selL, bounds.Top + 1f, MathF.Max(2f, selR - selL), bounds.Height - 2f);
        dc.FillRect(winRect, ArcColor.WithOpacity(tokens.Accent, 0.12));
        dc.StrokeRect(winRect, tokens.Accent, new Stroke(1.5f));

        // Left & right grab handles
        float handleH = MathF.Min(20f, bounds.Height * 0.45f);
        float handleY = bounds.Top + (bounds.Height - handleH) * 0.5f;
        dc.FillRoundRect(new RoundRect(new Rect(selL - 3f, handleY, 6f, handleH), 3f), tokens.Accent);
        dc.FillRoundRect(new RoundRect(new Rect(selR - 3f, handleY, 6f, handleH), 3f), tokens.Accent);
    }
}
