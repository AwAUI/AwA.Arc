using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.AdvancedCharts;

/// <summary>Data series plotted on an Arc Pro <see cref="RadarChart"/>.</summary>
public sealed record RadarSeries(
    string Id,
    string Label,
    IReadOnlyList<double> Values,
    Color? Color = null);

/// <summary>
/// Arc Pro multi-series polygonal radar chart: shapes unfold from center on first view,
/// swapping any series morphs its polygon smoothly on a gently bouncing spring, and sweeping across
/// the web picks the nearest axis with gliding vertex markers and a side-by-side comparison tooltip.
/// </summary>
public sealed partial class RadarChart : Component
{
    private const double FrameDtSec = 1.0 / 60.0;
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly Stroke s_gridStroke = new(1f);
    private static readonly Stroke s_spokeActiveStroke = new(1.5f);
    private static readonly Stroke s_seriesStrokeNormal = new(2f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_seriesStrokeHover = new(2.6f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_markerStroke = new(2f);

    private readonly State<string?> _hoveredSeriesId = new((string?)null);
    private readonly State<int> _activeAxis = new(-1);
    private readonly State<HashSet<string>> _hiddenIds = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<int> _animTick = new(0);
    private readonly Ref<Element> _stageRef = new();

    private IDisposable? _rafTimer;
    private TimeSpan _lastTime;
    private bool _hasLastTime;

    // Per-series-slot, per-axis spring values so swapping series[1] morphs smoothly!
    private double[,] _curVals = new double[0, 0];
    private double[,] _velVals = new double[0, 0];
    private double _bloom = 0.0;
    private double _bloomVel = 0.0;
    private double _markerAngle = -Math.PI * 0.5;
    private double _markerAngleVel = 0.0;
    private bool _markerInitialized;

    public string? Title { get; set; }
    public string? Description { get; set; }
    public IReadOnlyList<string> Axes { get; set; } = Array.Empty<string>();
    public IReadOnlyList<RadarSeries> Series { get; set; } = Array.Empty<RadarSeries>();
    public double MaxValue { get; set; } = 100;
    public int Rings { get; set; } = 4;
    public float Size { get; set; } = 310f;
    public Func<double, string>? FormatValue { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
        {
            _bloom = 0.04;
            EnsureLoop();
        }
        else
        {
            _bloom = 1.0;
        }
    }

    protected override void OnUnmount()
    {
        StopLoop();
    }

    private void StopLoop()
    {
        _rafTimer?.Dispose();
        _rafTimer = null;
        _hasLastTime = false;
    }

    private void EnsureLoop()
    {
        if (_rafTimer is not null || !IsMounted || Root?.Clock is not { } clock) return;
        _lastTime = clock.Now;
        _hasLastTime = true;

        void ScheduleNext() => _rafTimer = clock.Schedule(FrameInterval, OnFrame);

        void OnFrame()
        {
            _rafTimer = null;
            if (!IsMounted || Root?.Clock is not { } clk) return;
            double dt = _hasLastTime ? (clk.Now - _lastTime).TotalSeconds : FrameDtSec;
            _lastTime = clk.Now;
            _hasLastTime = true;
            if (dt <= 0.0001 || dt > 0.1) dt = FrameDtSec;

            bool keep = StepSprings(dt);
            _animTick.Value = _animTick.Peek() + 1;
            if (keep) ScheduleNext();
        }

        ScheduleNext();
    }

    private void EnsureValueBuffers(int seriesCount, int axisCount, IReadOnlyList<RadarSeries> series, double maxVal)
    {
        if (_curVals.GetLength(0) == seriesCount && _curVals.GetLength(1) == axisCount) return;
        var nextCur = new double[seriesCount, axisCount];
        var nextVel = new double[seriesCount, axisCount];
        for (int s = 0; s < seriesCount; s++)
        {
            for (int a = 0; a < axisCount; a++)
            {
                if (s < _curVals.GetLength(0) && a < _curVals.GetLength(1))
                {
                    nextCur[s, a] = _curVals[s, a];
                    nextVel[s, a] = _velVals[s, a];
                }
                else
                {
                    double v = a < series[s].Values.Count ? Math.Clamp(series[s].Values[a] / maxVal, 0.0, 1.0) : 0.0;
                    nextCur[s, a] = v;
                }
            }
        }
        _curVals = nextCur;
        _velVals = nextVel;
    }

    private bool StepSprings(double dt)
    {
        var series = Series ?? Array.Empty<RadarSeries>();
        var axes = Axes ?? Array.Empty<string>();
        int sCount = series.Count;
        int aCount = Math.Max(3, axes.Count);
        double maxVal = MaxValue > 0 ? MaxValue : 100.0;
        EnsureValueBuffers(sCount, aCount, series, maxVal);

        bool fullMotion = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        if (!fullMotion)
        {
            _bloom = 1.0;
            _bloomVel = 0;
            for (int s = 0; s < sCount; s++)
            {
                for (int a = 0; a < aCount; a++)
                {
                    _curVals[s, a] = a < series[s].Values.Count ? Math.Clamp(series[s].Values[a] / maxVal, 0.0, 1.0) : 0.0;
                    _velVals[s, a] = 0;
                }
            }
            return false;
        }

        bool moving = false;
        moving |= StepSpring(ref _bloom, ref _bloomVel, 1.0, 160.0, 22.0, dt);

        // Gently bouncing spring for polygon vertex morphs (matches official Arc RadarChart)
        const double kMorph = 195.0;
        const double cMorph = 21.0;
        for (int s = 0; s < sCount; s++)
        {
            for (int a = 0; a < aCount; a++)
            {
                double target = a < series[s].Values.Count ? Math.Clamp(series[s].Values[a] / maxVal, 0.0, 1.0) : 0.0;
                double cur = _curVals[s, a];
                double vel = _velVals[s, a];
                moving |= StepSpring(ref cur, ref vel, target, kMorph, cMorph, dt);
                _curVals[s, a] = cur;
                _velVals[s, a] = vel;
            }
        }

        int activeAxis = _activeAxis.Peek();
        if (activeAxis >= 0 && activeAxis < aCount)
        {
            double targetAng = -Math.PI * 0.5 + (Math.PI * 2.0 * activeAxis / aCount);
            if (!_markerInitialized)
            {
                _markerAngle = targetAng;
                _markerAngleVel = 0;
                _markerInitialized = true;
            }
            else
            {
                // Shortest-arc angular difference
                double diff = targetAng - _markerAngle;
                while (diff > Math.PI) diff -= Math.PI * 2.0;
                while (diff < -Math.PI) diff += Math.PI * 2.0;
                double unwrappedTarget = _markerAngle + diff;
                moving |= StepSpring(ref _markerAngle, ref _markerAngleVel, unwrappedTarget, 280.0, 26.0, dt);
            }
        }

        return moving;
    }

    private static bool StepSpring(ref double x, ref double v, double target, double k, double c, double dt)
    {
        double d = x - target;
        double a = -k * d - c * v;
        v += a * dt;
        x += v * dt;
        if (Math.Abs(x - target) < 0.0008 && Math.Abs(v) < 0.005)
        {
            x = target;
            v = 0;
            return false;
        }
        return true;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var axes = Axes ?? Array.Empty<string>();
        var series = Series ?? Array.Empty<RadarSeries>();
        string? hoveredSeries = _hoveredSeriesId.Value;
        int activeAxis = _activeAxis.Value;
        var hidden = _hiddenIds.Value;
        _ = _animTick.Value;

        int axisCount = Math.Max(3, axes.Count);
        double maxVal = MaxValue > 0 ? MaxValue : 100.0;
        int ringCount = Math.Clamp(Rings, 2, 6);
        EnsureValueBuffers(series.Count, axisCount, series, maxVal);

        UseEffect(() =>
        {
            if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
            {
                EnsureLoop();
            }
            return null;
        }, series, activeAxis);

        bool fullMotion = ArcThemeManager.MotionLevel == ArcMotionLevel.Full;
        double bloom = fullMotion ? Math.Clamp(_bloom, 0.04, 1.0) : 1.0;

        float dim = Math.Max(220f, Size);
        float cx = dim * 0.5f;
        float cy = dim * 0.5f;
        float radius = dim * 0.34f;

        var cosArr = new float[axisCount];
        var sinArr = new float[axisCount];
        for (int a = 0; a < axisCount; a++)
        {
            var (sin, cos) = Math.SinCos(-Math.PI * 0.5 + (Math.PI * 2.0 * a / axisCount));
            cosArr[a] = (float)cos;
            sinArr[a] = (float)sin;
        }

        // Snapshot animated vertex radii
        var valsSnap = new double[series.Count, axisCount];
        for (int s = 0; s < series.Count; s++)
        {
            for (int a = 0; a < axisCount; a++)
            {
                valsSnap[s, a] = fullMotion
                    ? Math.Clamp(_curVals[s, a], 0.0, 1.15)
                    : (a < series[s].Values.Count ? Math.Clamp(series[s].Values[a] / maxVal, 0.0, 1.0) : 0.0);
            }
        }

        var canvas = new PaintSurface((dc, rect) =>
        {
            float sx = rect.Width / dim;
            float sy = rect.Height / dim;
            bool needScale = MathF.Abs(sx - 1f) > 0.005f || MathF.Abs(sy - 1f) > 0.005f;
            if (needScale)
            {
                dc.Save();
                dc.Transform(Matrix3x2.CreateScale(sx, sy));
            }

            var center = new Point(cx, cy);

            // Concentric guide rings
            for (int r = 1; r <= ringCount; r++)
            {
                float rr = radius * r / ringCount;
                var pb = new PathBuilder();
                for (int a = 0; a < axisCount; a++)
                {
                    float x = cx + cosArr[a] * rr;
                    float y = cy + sinArr[a] * rr;
                    if (a == 0) pb.MoveTo(x, y);
                    else pb.LineTo(x, y);
                }
                dc.StrokePath(pb.Close().ToPath(), r == ringCount ? tokens.Border : tokens.BorderSubtle, s_gridStroke);
            }

            // Spokes (highlight active spoke when sweeping!)
            for (int a = 0; a < axisCount; a++)
            {
                bool isActiveSpoke = a == activeAxis;
                var end = new Point(cx + cosArr[a] * radius, cy + sinArr[a] * radius);
                dc.DrawLine(
                    center,
                    end,
                    isActiveSpoke ? tokens.Foreground : tokens.BorderSubtle,
                    isActiveSpoke ? s_spokeActiveStroke : s_gridStroke);
            }

            // Series polygons
            for (int s = 0; s < series.Count; s++)
            {
                var ser = series[s];
                if (hidden.Contains(ser.Id)) continue;

                var c = AdvChartParts.SeriesColor(tokens, s, ser.Color);
                bool isHovered = string.Equals(hoveredSeries, ser.Id, StringComparison.Ordinal);
                bool dimOther = hoveredSeries is not null && !isHovered;

                float fillAlpha = dimOther ? 0.05f : (isHovered ? 0.26f : 0.16f);
                float strokeAlpha = dimOther ? 0.28f : 1f;
                var stroke = isHovered ? s_seriesStrokeHover : s_seriesStrokeNormal;

                var pb = new PathBuilder();
                var pts = new Point[axisCount];
                for (int a = 0; a < axisCount; a++)
                {
                    float rr = (float)(radius * valsSnap[s, a] * bloom);
                    pts[a] = new Point(cx + cosArr[a] * rr, cy + sinArr[a] * rr);
                    if (a == 0) pb.MoveTo(pts[a]);
                    else pb.LineTo(pts[a]);
                }
                var path = pb.Close().ToPath();
                dc.FillPath(path, AdvChartParts.WithAlpha(c, fillAlpha));
                dc.StrokePath(path, AdvChartParts.WithAlpha(c, strokeAlpha), stroke);

                // Standard vertex dots
                var dotCol = AdvChartParts.WithAlpha(c, strokeAlpha);
                for (int a = 0; a < axisCount; a++)
                {
                    bool isAxisFocus = a == activeAxis;
                    if (isAxisFocus)
                    {
                        dc.FillCircle(pts[a], 5.5f, tokens.Surface);
                        dc.StrokeRoundRect(
                            new RoundRect(new Rect(pts[a].X - 5.5f, pts[a].Y - 5.5f, 11f, 11f), 5.5f),
                            dotCol,
                            s_markerStroke);
                        dc.FillCircle(pts[a], 2.5f, dotCol);
                    }
                    else
                    {
                        dc.FillCircle(pts[a], isHovered ? 3.2f : 2.5f, dotCol);
                    }
                }
            }

            if (needScale) dc.Restore();
        })
        {
            Width = dim,
            Height = dim,
        };

        // Perimeter axis labels (highlighted when active!)
        var stageChildren = new NodeList(axes.Count + 2) { canvas };
        float labelR = radius + 28f;
        for (int a = 0; a < axes.Count; a++)
        {
            float lx = cx + cosArr[a] * labelR;
            float ly = cy + sinArr[a] * labelR;
            bool isActive = a == activeAxis;

            var lbl = new Span(axes[a])
            {
                Class = AdvChartParts.Cn(
                    "pointer-events-none absolute -translate-x-1/2 -translate-y-1/2 whitespace-nowrap text-[11px] transition-colors",
                    isActive ? "font-semibold text-foreground" : "font-medium text-secondary"),
                Style = FormattableString.Invariant($"left: {lx:0.#}px; top: {ly:0.#}px;"),
            };
            stageChildren.Add(lbl);
        }

        // Gliding axis comparison tooltip
        if (activeAxis >= 0 && activeAxis < axes.Count)
        {
            float tipX = Math.Clamp(cx + cosArr[activeAxis] * (radius * 0.62f), 84f, dim - 84f);
            float tipY = Math.Clamp(cy + sinArr[activeAxis] * (radius * 0.62f), 44f, dim - 52f);

            var tipRows = new NodeList(series.Count + 1)
            {
                new UIText(axes[activeAxis]) { Class = "text-[11px] font-semibold text-foreground" },
            };
            for (int s = 0; s < series.Count; s++)
            {
                var ser = series[s];
                if (hidden.Contains(ser.Id)) continue;
                var c = AdvChartParts.SeriesColor(tokens, s, ser.Color);
                double val = activeAxis < ser.Values.Count ? ser.Values[activeAxis] : 0;
                string vStr = FormatValue is { } fmt ? fmt(val) : val.ToString("0.#", CultureInfo.InvariantCulture);

                tipRows.Add(new Div
                {
                    Class = "flex items-center justify-between gap-3 text-[11px] tabular-nums",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-1.5",
                            Children =
                            [
                                new Span
                                {
                                    Class = "size-2 rounded-pill shrink-0",
                                    Style = "background-color: " + AdvChartParts.CssColor(c) + ";",
                                },
                                new UIText(ser.Label) { Class = "text-secondary" },
                            ],
                        },
                        new UIText(vStr) { Class = "font-semibold text-foreground" },
                    ],
                });
            }

            stageChildren.Add(new ArcChartTooltip
            {
                Open = true,
                TargetX = tipX,
                TargetY = tipY,
                CenterX = true,
                CenterY = true,
                Class = "px-2.5 py-1.5 min-w-[126px]",
                Content = new Div { Class = "flex flex-col gap-0.5", Children = tipRows },
            });
        }
        else
        {
            stageChildren.Add(new ArcChartTooltip
            {
                Open = false,
                TargetX = cx,
                TargetY = cy,
                CenterX = true,
                CenterY = true,
                Class = "px-2.5 py-1.5 min-w-[126px]",
            });
        }

        var stage = new Div
        {
            Ref = _stageRef,
            TabIndex = 0,
            Class = "relative mx-auto shrink-0 select-none cursor-crosshair outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-panel",
            Style = FormattableString.Invariant($"width: {dim:0}px; height: {dim:0}px;"),
            OnPointerMove = e => UpdateActiveAxisFromPointer(e, cx, cy, axisCount),
            OnPointerLeave = _ => _activeAxis.Value = -1,
            OnKeyDown = e => HandleKeyDown(e, axisCount),
            Children = stageChildren,
        };
        stage.Attributes["data-slot"] = "arc-radar-stage";

        // Interactive legend chips
        var legendNodes = new NodeList(series.Count);
        for (int s = 0; s < series.Count; s++)
        {
            var ser = series[s];
            var c = AdvChartParts.SeriesColor(tokens, s, ser.Color);
            bool isHidden = hidden.Contains(ser.Id);
            bool isHover = string.Equals(hoveredSeries, ser.Id, StringComparison.Ordinal);

            var chip = new UIButton
            {
                Key = ser.Id,
                Class = AdvChartParts.Cn(
                    "inline-flex items-center gap-2 rounded-pill border px-3 py-1 text-xs font-medium arc-press-96 transition-all cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isHidden
                        ? "border-border-subtle bg-surface text-muted opacity-50 line-through"
                        : isHover
                            ? "border-border-strong bg-surface-muted text-foreground"
                            : "border-border bg-surface text-foreground hover:bg-surface-muted"),
                OnPointerEnter = _ => _hoveredSeriesId.Value = ser.Id,
                OnPointerLeave = _ => _hoveredSeriesId.Value = null,
                OnClick = _ => ToggleSeries(ser.Id),
                Children =
                [
                    new Span
                    {
                        Class = "h-[2.5px] w-3.5 rounded-pill shrink-0",
                        Style = "background-color: " + AdvChartParts.CssColor(c) + ";",
                    },
                    new UIText(ser.Label),
                ],
            };
            chip.Attributes["type"] = "button";
            chip.Attributes["aria-pressed"] = isHidden ? "false" : "true";
            chip.Attributes["data-slot"] = "arc-radar-legend-item";
            legendNodes.Add(chip);
        }

        var rootChildren = new NodeList(3);
        if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description))
        {
            rootChildren.Add(new Div
            {
                Class = "flex flex-col gap-0.5",
                Children =
                [
                    new UIText(Title ?? "Capability comparison") { Class = "text-sm font-semibold text-foreground" },
                    new UIText(Description ?? "Sweep across the web to compare values by axis.") { Class = "text-xs text-secondary" },
                ],
            });
        }
        rootChildren.Add(stage);
        rootChildren.Add(new Div { Class = "flex flex-wrap items-center justify-center gap-2", Children = legendNodes });

        return AdvChartParts.Style(
            new Div { Children = rootChildren },
            "arc-radar-chart",
            "flex w-full flex-col gap-3 rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground",
            Class,
            Rest);
    }

    private void UpdateActiveAxisFromPointer(PointerEvent e, float cx, float cy, int axisCount)
    {
        if (axisCount < 3 || _stageRef.Current is not { } el) return;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        float lx = (float)e.Position.X - rect.Left;
        float ly = (float)e.Position.Y - rect.Top;
        float dx = lx - cx;
        float dy = ly - cy;
        if (dx * dx + dy * dy < 36f) return; // avoid jitter right at dead center

        double ang = Math.Atan2(dy, dx) + Math.PI * 0.5;
        if (ang < 0) ang += Math.PI * 2.0;
        int nearest = (int)Math.Round(ang / (Math.PI * 2.0) * axisCount) % axisCount;
        if (_activeAxis.Peek() != nearest)
        {
            _activeAxis.Value = nearest;
        }
    }

    private void HandleKeyDown(KeyEvent e, int axisCount)
    {
        if (e.DefaultPrevented || axisCount < 3) return;
        int cur = _activeAxis.Peek();
        switch (e.Key)
        {
            case "ArrowRight":
            case "ArrowDown":
                e.PreventDefault();
                _activeAxis.Value = cur < 0 ? 0 : (cur + 1) % axisCount;
                break;
            case "ArrowLeft":
            case "ArrowUp":
                e.PreventDefault();
                _activeAxis.Value = cur <= 0 ? axisCount - 1 : cur - 1;
                break;
            case "Home":
                e.PreventDefault();
                _activeAxis.Value = 0;
                break;
            case "End":
                e.PreventDefault();
                _activeAxis.Value = axisCount - 1;
                break;
            case "Escape":
                _activeAxis.Value = -1;
                break;
        }
    }

    private void ToggleSeries(string id)
    {
        var next = new HashSet<string>(_hiddenIds.Peek(), StringComparer.Ordinal);
        if (!next.Remove(id))
        {
            next.Add(id);
        }
        _hiddenIds.Value = next;
    }
}
