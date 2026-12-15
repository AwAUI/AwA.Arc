using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>One day of 24 hourly activity buckets rendered by <see cref="ActivityTerrain"/>.</summary>
public sealed record ActivityDaySeries(string Day, IReadOnlyList<double> Hours);

/// <summary>Metric dataset selectable inside <see cref="ActivityTerrain"/>.</summary>
public sealed record ActivityTerrainMetric(string Id, string Label, string Unit, IReadOnlyList<ActivityDaySeries> Days);

/// <summary>
/// 3D weekly hourly activity terrain (1:1 port of official <c>uiarc.dev/components/blocks/activity-terrain</c>):
/// <para>
/// Renders a 7×24 hourly extruded 3D bar terrain on a retained <see cref="DrawingSurface"/> with depth-sorted
/// isometric/perspective faces, smooth 60Hz spring flattening into a top-down 2D heatmap, metric switching with
/// staggered spring bar morphing, drag-to-orbit with inertia, zoom controls, direct 3D bar hover tooltip &amp;
/// click-to-fly focus, and a synced summary panel with weekly total, busiest day, and clickable peak hours.
/// </para>
/// </summary>
public sealed partial class ActivityTerrain : Component
{
    private static readonly SegmentedOption[] ViewOptions =
    [
        new("3d", "3D"),
        new("heatmap", "Heatmap"),
    ];

    private static readonly SegmentedOption[] MetricOptions =
    [
        new("requests", "Requests"),
        new("users", "Users"),
        new("deploys", "Deploys"),
    ];

    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private readonly State<string> _viewMode = new("3d");
    private readonly State<string> _metricId = new("requests");
    private readonly State<double> _orbitDeg = new(-32.0);
    private readonly State<int> _selectedDay = new(3);
    private readonly State<int> _selectedHour = new(14);
    private readonly State<bool> _hasFocusedBar = new(false);
    private readonly State<string> _announcement = new("");

    private readonly Ref<Element> _surfaceRef = new();
    private readonly ShowpieceCanvasText _text = new();

    // Imperative 60Hz spring camera & bar animation state (0 DOM rebuilds during motion!)
    private float _currentYaw = -32f;
    private float _targetYaw = -32f;
    private float _yawVel;

    private float _currentPitch = 34f;
    private float _targetPitch = 34f;
    private float _pitchVel;

    private float _currentZoom = 1f;
    private float _targetZoom = 1f;
    private float _zoomVel;

    private float _currentFlatten; // 0 = 3D terrain, 1 = flat 2D heatmap
    private float _targetFlatten;
    private float _flattenVel;

    private float _panOffsetX;
    private float _targetPanX;
    private float _panOffsetY;
    private float _targetPanY;

    private readonly float[] _barNorm = new float[7 * 24];
    private readonly float[] _barTarget = new float[7 * 24];
    private readonly float[] _barVel = new float[7 * 24];
    private bool _barsInitialized;

    private bool _dragging;
    private bool _dragMoved;
    private Point _pointerDownPos;
    private Point _lastPointer;
    private int _hoveredDay = -1;
    private int _hoveredHour = -1;
    private float _maxValue = 1f;

    // Projected bar top centers & hit quads from latest paint pass (for accurate direct hit-testing)
    private readonly Point[] _hitTopCenter = new Point[7 * 24];
    private readonly float[] _hitRadius = new float[7 * 24];
    private readonly Rect[] _hitFlatRect = new Rect[7 * 24];
    private IReadOnlyList<ActivityDaySeries> _lastDays = DefaultDays;
    private string _lastUnit = "events/hr";

    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private IDisposable? _frameSchedule;
    private Action? _tickAction;
    private int _paintVersion;
    private bool _readyFired;

    // ---- Diagnostics ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;
    internal int HoveredDay => _hoveredDay;
    internal int HoveredHour => _hoveredHour;

    public string Title { get; set; } = "Activity terrain";
    public string Subtitle { get; set; } = "A week of hourly activity in 3D: drag to orbit, click a peak to fly in, or press flat into a heatmap.";
    public IReadOnlyList<ActivityDaySeries>? Days { get; set; }
    public IReadOnlyList<ActivityTerrainMetric> Metrics { get; set; } = DefaultMetrics;
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<ActivityTerrain>? OnReady { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public string ActiveViewMode => _viewMode.Peek();
    public string ActiveMetricId => _metricId.Peek();
    public double ActiveOrbitDeg => _orbitDeg.Peek();
    public int ActiveDayIndex => _selectedDay.Peek();
    public int ActiveHourIndex => _selectedHour.Peek();

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    /// <summary>Smoothly springs the 3D terrain camera to the specified orbit azimuth in degrees.</summary>
    public void SetOrbit(double degrees)
    {
        float clamped = (float)Math.Clamp(degrees, -80.0, 80.0);
        _targetYaw = clamped;
        _orbitDeg.Value = clamped;
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _currentYaw = clamped;
            _yawVel = 0f;
            InvalidateSurface();
        }
        else
        {
            EnsureAnimationLoop();
        }
    }

    /// <summary>Switches between <c>"3d"</c> terrain and flattened <c>"heatmap"</c> mode with smooth spring transition.</summary>
    public void SetViewMode(string mode)
    {
        bool flat = string.Equals(mode, "heatmap", StringComparison.Ordinal);
        _viewMode.Value = flat ? "heatmap" : "3d";
        _targetFlatten = flat ? 1f : 0f;
        _targetPitch = flat ? 86f : 34f;
        if (flat)
        {
            _targetYaw = 0f;
            _targetZoom = 1f;
            _targetPanX = 0f;
            _targetPanY = 0f;
        }
        else
        {
            _targetYaw = (float)Math.Clamp(_orbitDeg.Peek(), -80.0, 80.0);
        }

        _announcement.Value = flat ? "Flattened activity terrain into 2D heatmap." : "Expanded 3D activity terrain.";
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _currentFlatten = _targetFlatten;
            _currentPitch = _targetPitch;
            _currentYaw = _targetYaw;
            _currentZoom = _targetZoom;
            _panOffsetX = _targetPanX;
            _panOffsetY = _targetPanY;
            _flattenVel = _pitchVel = _yawVel = _zoomVel = 0f;
            InvalidateSurface();
        }
        else
        {
            EnsureAnimationLoop();
        }
    }

    /// <summary>Switches the active weekly metric dataset and spring-morphs all 168 bars.</summary>
    public void SetMetric(string metricId)
    {
        if (string.Equals(_metricId.Peek(), metricId, StringComparison.Ordinal)) return;
        _metricId.Value = metricId;
        var active = ResolveActiveMetric(metricId);
        SyncBarTargets(active.Days, animate: EffectiveMotionLevel == ArcMotionLevel.Full);
        _announcement.Value = "Switched activity terrain metric to " + active.Label + ".";
        if (EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            EnsureAnimationLoop();
        }
        else
        {
            InvalidateSurface();
        }
    }

    /// <summary>Selects a day/hour cell and optionally flies the camera into it.</summary>
    public void SelectCell(int dayIndex, int hourIndex, bool flyTo = true)
    {
        var days = ResolveDays(out _);
        if (days.Count == 0) return;

        int d = Math.Clamp(dayIndex, 0, days.Count - 1);
        int h = Math.Clamp(hourIndex, 0, Math.Max(0, days[d].Hours.Count - 1));
        bool sameFocused = _hasFocusedBar.Peek() && _selectedDay.Peek() == d && _selectedHour.Peek() == h;

        _selectedDay.Value = d;
        _selectedHour.Value = h;

        if (flyTo && !sameFocused)
        {
            _hasFocusedBar.Value = true;
            if (!string.Equals(_viewMode.Peek(), "heatmap", StringComparison.Ordinal))
            {
                float hNorm = (h - 11.5f) / 11.5f;
                float dNorm = (d - 3f) / 3f;
                _targetYaw = Math.Clamp(-hNorm * 24f - 18f, -68f, 68f);
                _targetPitch = 30f;
                _targetZoom = 1.24f;
                _targetPanX = -hNorm * 46f;
                _targetPanY = -dNorm * 18f;
                _orbitDeg.Value = Math.Round(_targetYaw);
            }
        }
        else if (flyTo && sameFocused)
        {
            ResetCamera();
            return;
        }

        double val = h < days[d].Hours.Count ? days[d].Hours[h] : 0;
        _announcement.Value = string.Format(
            CultureInfo.InvariantCulture,
            "{0} at {1:00}:00 — {2:N0} {3}.",
            days[d].Day,
            h,
            val,
            _lastUnit);

        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _currentYaw = _targetYaw;
            _currentPitch = _targetPitch;
            _currentZoom = _targetZoom;
            _panOffsetX = _targetPanX;
            _panOffsetY = _targetPanY;
            _yawVel = _pitchVel = _zoomVel = 0f;
            InvalidateSurface();
        }
        else
        {
            EnsureAnimationLoop();
        }
    }

    /// <summary>Zooms camera by <paramref name="delta"/> and triggers smooth spring interpolation.</summary>
    public void AdjustZoom(float delta)
    {
        _targetZoom = Math.Clamp(_targetZoom + delta, 0.72f, 1.65f);
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _currentZoom = _targetZoom;
            _zoomVel = 0f;
            InvalidateSurface();
        }
        else
        {
            EnsureAnimationLoop();
        }
    }

    /// <summary>Resets camera orbit, pitch, pan, and zoom back to the whole-week overview.</summary>
    public void ResetCamera()
    {
        _hasFocusedBar.Value = false;
        bool flat = string.Equals(_viewMode.Peek(), "heatmap", StringComparison.Ordinal);
        _targetYaw = flat ? 0f : -32f;
        _targetPitch = flat ? 86f : 34f;
        _targetZoom = 1f;
        _targetPanX = 0f;
        _targetPanY = 0f;
        _orbitDeg.Value = _targetYaw;
        _announcement.Value = "Reset activity terrain camera to full week.";

        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _currentYaw = _targetYaw;
            _currentPitch = _targetPitch;
            _currentZoom = _targetZoom;
            _panOffsetX = 0f;
            _panOffsetY = 0f;
            _yawVel = _pitchVel = _zoomVel = 0f;
            InvalidateSurface();
        }
        else
        {
            EnsureAnimationLoop();
        }
    }

    protected override void OnUnmount()
    {
        StopAnimationLoop();
    }

    private ActivityTerrainMetric ResolveActiveMetric(string metricId)
    {
        var list = Metrics is { Count: > 0 } ? Metrics : DefaultMetrics;
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].Id, metricId, StringComparison.Ordinal)) return list[i];
        }
        return list[0];
    }

    private IReadOnlyList<ActivityDaySeries> ResolveDays(out string unit)
    {
        if (Days is { Count: > 0 } custom)
        {
            unit = "events/hr";
            return custom;
        }
        var active = ResolveActiveMetric(_metricId.Peek());
        unit = active.Unit;
        return active.Days;
    }

    private void SyncBarTargets(IReadOnlyList<ActivityDaySeries> days, bool animate)
    {
        double maxV = 1.0;
        for (int d = 0; d < days.Count && d < 7; d++)
        {
            var hrs = days[d].Hours;
            for (int h = 0; h < hrs.Count && h < 24; h++)
            {
                if (hrs[h] > maxV) maxV = hrs[h];
            }
        }
        _maxValue = (float)maxV;

        for (int d = 0; d < 7; d++)
        {
            for (int h = 0; h < 24; h++)
            {
                int idx = d * 24 + h;
                float norm = (d < days.Count && h < days[d].Hours.Count)
                    ? (float)Math.Clamp(days[d].Hours[h] / maxV, 0.0, 1.0)
                    : 0f;
                _barTarget[idx] = norm;
                if (!_barsInitialized || !animate)
                {
                    _barNorm[idx] = norm;
                    _barVel[idx] = 0f;
                }
            }
        }
        _barsInitialized = true;
    }

    protected override Node Build()
    {
        BuildCount++;
        string mode = _viewMode.Value;
        string metricId = _metricId.Value;
        var days = ResolveDays(out string unit);
        _lastDays = days;
        _lastUnit = unit;
        SyncBarTargets(days, animate: false);

        if (days.Count == 0)
        {
            return BlockParts.Shell("arc-block-activity-terrain", Class, Rest, [BlockParts.HeaderBar(Title, Subtitle)]);
        }

        int selDay = Math.Clamp(_selectedDay.Value, 0, days.Count - 1);
        int selHour = Math.Clamp(_selectedHour.Value, 0, Math.Max(0, days[selDay].Hours.Count - 1));
        bool focused = _hasFocusedBar.Value;

        // Compute weekly total, busiest day, and top 4 peak hours
        double weekTotal = 0;
        double busiestTotal = -1;
        int busiestDayIdx = 0;
        double[] dayTotals = new double[days.Count];
        var peakCandidates = new List<(int Day, int Hour, double Value)>(days.Count * 24);

        for (int d = 0; d < days.Count; d++)
        {
            double dt = 0;
            var hrs = days[d].Hours;
            for (int h = 0; h < hrs.Count; h++)
            {
                double v = hrs[h];
                dt += v;
                weekTotal += v;
                peakCandidates.Add((d, h, v));
            }
            dayTotals[d] = dt;
            if (dt > busiestTotal)
            {
                busiestTotal = dt;
                busiestDayIdx = d;
            }
        }

        var topPeaks = peakCandidates
            .OrderByDescending(p => p.Value)
            .Take(4)
            .ToArray();

        double selVal = selHour < days[selDay].Hours.Count ? days[selDay].Hours[selHour] : 0;
        double selShare = dayTotals[selDay] > 0 ? (selVal / dayTotals[selDay]) * 100.0 : 0.0;

        UseEffect(() =>
        {
            if (!_readyFired)
            {
                _readyFired = true;
                OnReady?.Invoke(this);
            }
            return StopAnimationLoop;
        });

        var headerControls = new NodeList();
        if (Days is null)
        {
            headerControls.Add(new SegmentedControl
            {
                Options = MetricOptions,
                Value = metricId,
                Size = ControlSize.Small,
                OnValueChange = SetMetric,
            });
        }
        headerControls.Add(new SegmentedControl
        {
            Options = ViewOptions,
            Value = mode,
            Size = ControlSize.Small,
            OnValueChange = SetViewMode,
        });

        var trailing = new Div
        {
            Class = "flex items-center gap-2 flex-wrap",
            Children = headerControls,
        };

        _paintDelegate ??= PaintSurface;
        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Width = 640f,
            Height = 356f,
            PaintVersion = _paintVersion,
            ClipToBounds = true,
            Style = "width: 100%; height: 356px;",
            Class = "block select-none",
        };
        surface.Attributes["data-slot"] = "arc-activity-terrain-surface";

        var stage = new Div
        {
            Class = "relative w-full overflow-hidden rounded-panel border border-border bg-surface-raised cursor-grab active:cursor-grabbing select-none",
            OnPointerDown = OnStagePointerDown,
            OnPointerMove = OnStagePointerMove,
            OnPointerUp = OnStagePointerUp,
            Children =
            [
                surface,
                new Div
                {
                    Class = "flex items-center justify-between gap-2 flex-wrap border-t border-border-subtle bg-surface px-3.5 py-2.5",
                    Children =
                    [
                        new UIText(mode == "heatmap"
                            ? "Flat 7×24 heatmap · Click any hour to inspect"
                            : "Drag to orbit · Click any bar to fly in")
                        {
                            Class = "text-[11px] text-muted",
                        },
                        new Div
                        {
                            Class = "flex items-center gap-1.5",
                            Children =
                            [
                                BlockParts.PillButton("−", false, () => AdjustZoom(-0.18f)),
                                BlockParts.PillButton("+", false, () => AdjustZoom(0.18f)),
                                BlockParts.PillButton(mode == "heatmap" ? "3D view" : "Flatten", mode == "heatmap", () => SetViewMode(mode == "heatmap" ? "3d" : "heatmap")),
                                BlockParts.PillButton("Reset", false, ResetCamera),
                            ],
                        },
                    ],
                },
            ],
        };
        stage.Attributes["data-slot"] = "arc-activity-terrain-stage";

        // Peak hours clickable buttons (fly camera straight to peak hour!)
        var peakRows = new NodeList(topPeaks.Length);
        for (int i = 0; i < topPeaks.Length; i++)
        {
            var pk = topPeaks[i];
            int pDay = pk.Day;
            int pHour = pk.Hour;
            bool isSelected = focused && selDay == pDay && selHour == pHour;
            double pctOfMax = _maxValue > 0 ? pk.Value / _maxValue : 0;

            var btn = new UIButton
            {
                Key = $"pk-{pDay}-{pHour}",
                Class = BlockParts.Cn(
                    "w-full min-w-0 flex flex-col gap-1.5 rounded-control border px-3 py-2 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring transition-colors",
                    isSelected ? "border-accent bg-accent-subtle/40" : "border-border-subtle bg-surface hover:bg-surface-muted"),
                OnClick = _ => SelectCell(pDay, pHour, flyTo: true),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 w-full min-w-0",
                        Children =
                        [
                            new UIText(string.Format(CultureInfo.InvariantCulture, "{0} · {1:00}:00", days[pDay].Day, pHour))
                            {
                                Class = "text-xs font-semibold text-foreground truncate",
                            },
                            new UIText(pk.Value.ToString("N0", CultureInfo.InvariantCulture))
                            {
                                Class = "text-xs font-semibold text-accent tabular-nums shrink-0",
                            },
                        ],
                    },
                    BlockParts.ProgressBar(pctOfMax, isSelected ? "bg-accent" : "bg-foreground/75", "h-1"),
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-pressed"] = isSelected ? "true" : "false";
            peakRows.Add(btn);
        }

        // Mini daily volume bars (click a day to fly to that day's peak)
        var dayBars = new NodeList(days.Count);
        for (int d = 0; d < days.Count; d++)
        {
            int capturedDay = d;
            double frac = busiestTotal > 0 ? dayTotals[d] / busiestTotal : 0;
            bool isBusiest = d == busiestDayIdx;
            int dayPeakHour = 0;
            double dayPeakV = -1;
            for (int h = 0; h < days[d].Hours.Count; h++)
            {
                if (days[d].Hours[h] > dayPeakV)
                {
                    dayPeakV = days[d].Hours[h];
                    dayPeakHour = h;
                }
            }
            int capturedPeakHour = dayPeakHour;

            var row = new Div
            {
                Key = "day-" + d.ToString(CultureInfo.InvariantCulture),
                Class = "flex items-center gap-2 cursor-pointer rounded-sm py-0.5 hover:bg-surface-muted/70 px-1",
                OnClick = _ => SelectCell(capturedDay, capturedPeakHour, flyTo: true),
                Children =
                [
                    new UIText(days[d].Day) { Class = BlockParts.Cn("w-8 text-[11px] shrink-0", isBusiest ? "font-semibold text-foreground" : "text-secondary") },
                    new Div { Class = "flex-1 min-w-0", Children = [BlockParts.ProgressBar(frac, isBusiest ? "bg-accent" : "bg-foreground/55", "h-1.5")] },
                    new UIText(BlockParts.FormatCompact(dayTotals[d])) { Class = "w-10 text-right text-[11px] tabular-nums text-secondary shrink-0" },
                ],
            };
            dayBars.Add(row);
        }

        var sidePanel = new Div
        {
            Class = "flex flex-col gap-3 w-full lg:w-[272px] shrink-0 min-w-0",
            Children =
            [
                BlockParts.KpiTile(
                    "Weekly total",
                    weekTotal.ToString("N0", CultureInfo.InvariantCulture),
                    string.Format(CultureInfo.InvariantCulture, "Avg {0:N0} {1}", weekTotal / 168.0, unit),
                    true),
                new Div
                {
                    Class = "flex flex-col gap-2 rounded-panel border border-border bg-surface-raised p-3.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2",
                            Children =
                            [
                                new UIText("Peak hours") { Class = "text-xs font-semibold text-foreground" },
                                new UIText("Click to fly in") { Class = "text-[11px] text-muted" },
                            ],
                        },
                        new Div { Class = "flex flex-col gap-1.5", Children = peakRows },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-2 rounded-panel border border-border bg-surface-raised p-3.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2",
                            Children =
                            [
                                new UIText("Busiest day") { Class = "text-xs font-semibold text-foreground" },
                                new Badge { Variant = BadgeVariant.Accent, Children = [new UIText(days[busiestDayIdx].Day)] },
                            ],
                        },
                        new Div { Class = "flex flex-col gap-1", Children = dayBars },
                    ],
                },
                new Div
                {
                    Class = "flex items-center justify-between gap-2 rounded-panel border border-border bg-surface-raised px-3.5 py-2.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col min-w-0",
                            Children =
                            [
                                new UIText("Focused hour") { Class = "text-[11px] text-muted" },
                                new UIText(string.Format(CultureInfo.InvariantCulture, "{0} · {1:00}:00", days[selDay].Day, selHour))
                                {
                                    Class = "text-xs font-semibold text-foreground",
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col items-end shrink-0",
                            Children =
                            [
                                new UIText(selVal.ToString("N0", CultureInfo.InvariantCulture)) { Class = "text-sm font-bold text-foreground tabular-nums" },
                                new UIText(string.Format(CultureInfo.InvariantCulture, "{0:0.0}% of day", selShare)) { Class = "text-[11px] text-muted tabular-nums" },
                            ],
                        },
                    ],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-activity-terrain",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, trailing, ArcIcons.ChartBar),
                new Div
                {
                    Class = "flex flex-col lg:flex-row gap-4 p-5",
                    Children =
                    [
                        new Div { Class = "flex w-full lg:flex-1 flex-col min-w-0", Children = [stage] },
                        sidePanel,
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    // ---- Retained 3D Surface Interaction & 60Hz Spring Loop (0 DOM rebuilds!) ----

    private Point ToLocal(PointerEvent e)
    {
        if (_surfaceRef.Current is { } el)
        {
            var r = el.GetBoundingClientRect();
            return new Point(e.Position.X - r.Left, e.Position.Y - r.Top);
        }
        return e.Position;
    }

    private void OnStagePointerDown(PointerEvent e)
    {
        var pt = ToLocal(e);
        _dragging = true;
        _dragMoved = false;
        _pointerDownPos = pt;
        _lastPointer = pt;
    }

    private void OnStagePointerMove(PointerEvent e)
    {
        var pt = ToLocal(e);
        if (_dragging)
        {
            float dx = pt.X - _lastPointer.X;
            float dy = pt.Y - _lastPointer.Y;
            if (!_dragMoved && (MathF.Abs(pt.X - _pointerDownPos.X) > 4f || MathF.Abs(pt.Y - _pointerDownPos.Y) > 4f))
            {
                _dragMoved = true;
            }
            if (_dragMoved && _currentFlatten < 0.85f)
            {
                _targetYaw = Math.Clamp(_targetYaw + dx * 0.42f, -80f, 80f);
                _currentYaw = _targetYaw;
                _yawVel = dx * 12f;
                _targetPitch = Math.Clamp(_targetPitch + dy * 0.28f, 16f, 76f);
                _currentPitch = _targetPitch;
                _pitchVel = dy * 8f;
                InvalidateSurface();
            }
            _lastPointer = pt;
            return;
        }

        if (HitTestCell(pt, out int hd, out int hh))
        {
            if (hd != _hoveredDay || hh != _hoveredHour)
            {
                _hoveredDay = hd;
                _hoveredHour = hh;
                InvalidateSurface();
            }
        }
        else if (_hoveredDay != -1 || _hoveredHour != -1)
        {
            _hoveredDay = -1;
            _hoveredHour = -1;
            InvalidateSurface();
        }
    }

    private void OnStagePointerUp(PointerEvent e)
    {
        if (!_dragging) return;
        _dragging = false;

        if (!_dragMoved)
        {
            var pt = ToLocal(e);
            if (HitTestCell(pt, out int d, out int h))
            {
                SelectCell(d, h, flyTo: true);
            }
        }
        else
        {
            _orbitDeg.Value = Math.Round(_targetYaw);
            if (EffectiveMotionLevel == ArcMotionLevel.Full && (MathF.Abs(_yawVel) > 4f || MathF.Abs(_pitchVel) > 4f))
            {
                EnsureAnimationLoop();
            }
        }
    }

    private bool HitTestCell(Point pt, out int day, out int hour)
    {
        day = -1;
        hour = -1;
        int dayCount = Math.Min(7, _lastDays.Count);

        if (_currentFlatten > 0.72f)
        {
            for (int d = 0; d < dayCount; d++)
            {
                int hrs = Math.Min(24, _lastDays[d].Hours.Count);
                for (int h = 0; h < hrs; h++)
                {
                    if (_hitFlatRect[d * 24 + h].Contains(pt))
                    {
                        day = d;
                        hour = h;
                        return true;
                    }
                }
            }
            return false;
        }

        float bestSq = float.MaxValue;
        for (int d = 0; d < dayCount; d++)
        {
            int hrs = Math.Min(24, _lastDays[d].Hours.Count);
            for (int h = 0; h < hrs; h++)
            {
                int idx = d * 24 + h;
                var c = _hitTopCenter[idx];
                float r = MathF.Max(8f, _hitRadius[idx]);
                float dx = pt.X - c.X;
                float dy = pt.Y - c.Y;
                float dSq = dx * dx + dy * dy;
                if (dSq <= r * r && dSq < bestSq)
                {
                    bestSq = dSq;
                    day = d;
                    hour = h;
                }
            }
        }
        return day >= 0;
    }

    private void EnsureAnimationLoop()
    {
        if (_frameSchedule is not null || !IsMounted) return;
        var clock = Root?.Clock;
        if (clock is null) return;
        _tickAction ??= OnFrameTick;
        _frameSchedule = clock.Schedule(s_frameStep, _tickAction);
    }

    private void StopAnimationLoop()
    {
        _frameSchedule?.Dispose();
        _frameSchedule = null;
    }

    private void OnFrameTick()
    {
        _frameSchedule = null;
        if (!IsMounted) return;

        FrameTickCount++;
        const float dt = 1f / 60f;
        const float omega = 13f;
        const float zeta = 0.86f;
        bool moving = false;

        // Apply drag inertia into target before spring
        if (!_dragging && MathF.Abs(_yawVel) > 0.2f && MathF.Abs(_currentYaw - _targetYaw) < 0.5f)
        {
            _targetYaw = Math.Clamp(_targetYaw + _yawVel * dt * 0.25f, -80f, 80f);
        }

        moving |= StepSpring(ref _currentYaw, _targetYaw, ref _yawVel, omega, zeta, dt, 0.08f, 0.2f);
        moving |= StepSpring(ref _currentPitch, _targetPitch, ref _pitchVel, omega, zeta, dt, 0.08f, 0.2f);
        moving |= StepSpring(ref _currentZoom, _targetZoom, ref _zoomVel, omega, zeta, dt, 0.002f, 0.01f);
        moving |= StepSpring(ref _currentFlatten, _targetFlatten, ref _flattenVel, 11.5f, 0.9f, dt, 0.002f, 0.01f);

        if (MathF.Abs(_panOffsetX - _targetPanX) > 0.2f)
        {
            _panOffsetX += (_targetPanX - _panOffsetX) * MathF.Min(1f, dt * 11f);
            moving = true;
        }
        else _panOffsetX = _targetPanX;

        if (MathF.Abs(_panOffsetY - _targetPanY) > 0.2f)
        {
            _panOffsetY += (_targetPanY - _panOffsetY) * MathF.Min(1f, dt * 11f);
            moving = true;
        }
        else _panOffsetY = _targetPanY;

        // Bar height spring morph (metric switch wave)
        for (int i = 0; i < _barNorm.Length; i++)
        {
            if (MathF.Abs(_barNorm[i] - _barTarget[i]) > 0.003f || MathF.Abs(_barVel[i]) > 0.01f)
            {
                float cellOmega = 12f + (i % 24) * 0.18f;
                StepSpring(ref _barNorm[i], _barTarget[i], ref _barVel[i], cellOmega, 0.85f, dt, 0.003f, 0.01f);
                moving = true;
            }
        }

        InvalidateSurface();
        if (moving)
        {
            EnsureAnimationLoop();
        }
    }

    private static bool StepSpring(ref float val, float target, ref float vel, float omega, float zeta, float dt, float epsVal, float epsVel)
    {
        float diff = val - target;
        if (MathF.Abs(diff) <= epsVal && MathF.Abs(vel) <= epsVel)
        {
            val = target;
            vel = 0f;
            return false;
        }
        float acc = -(omega * omega) * diff - (2f * zeta * omega) * vel;
        vel += acc * dt;
        val += vel * dt;
        if (MathF.Abs(val - target) <= epsVal && MathF.Abs(vel) <= epsVel)
        {
            val = target;
            vel = 0f;
            return false;
        }
        return true;
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        var bounds = ctx.ContentBox;
        if (bounds.Width <= 16f || bounds.Height <= 16f) return;

        var dc = ctx.DrawingContext;
        var te = ctx.TextEngine;
        var tokens = ArcThemeManager.PeekTokens();
        var days = _lastDays;
        int dayCount = Math.Min(7, days.Count);
        if (dayCount == 0) return;

        int selDay = Math.Clamp(_selectedDay.Peek(), 0, dayCount - 1);
        int selHour = Math.Clamp(_selectedHour.Peek(), 0, 23);
        bool hasFocus = _hasFocusedBar.Peek();

        // Subtle atmospheric stage backdrop
        dc.FillRect(bounds, ArcColor.WithOpacity(tokens.SurfaceMuted, 0.42));

        // Pure 2D aligned heatmap when flattened near 1.0
        if (_currentFlatten > 0.92f)
        {
            PaintFlatHeatmap(dc, te, bounds, days, dayCount, selDay, selHour, hasFocus, tokens);
            return;
        }

        float yawRad = _currentYaw * (MathF.PI / 180f);
        float pitchRad = _currentPitch * (MathF.PI / 180f);
        float cosY = MathF.Cos(yawRad);
        float sinY = MathF.Sin(yawRad);
        float sinP = MathF.Sin(pitchRad);
        float cosP = MathF.Cos(pitchRad);

        float cx = bounds.Left + bounds.Width * 0.51f + _panOffsetX;
        float cy = bounds.Top + bounds.Height * 0.62f + _panOffsetY;
        float baseScale = MathF.Min(bounds.Width / 34f, bounds.Height / 17.5f) * _currentZoom;
        float heightScale = (1f - _currentFlatten) * (bounds.Height * 0.34f * _currentZoom);

        Point Project(float wx, float wz, float wy)
        {
            float rx = wx * cosY - wz * sinY;
            float rz = wx * sinY + wz * cosY;
            float sx = cx + rx * baseScale;
            float sy = cy + rz * baseScale * sinP - wy * heightScale * cosP;
            return new Point(sx, sy);
        }

        // Draw subtle base deck shadow & gridlines under terrain
        var deckA = Project(-12.4f, -3.9f, 0f);
        var deckB = Project(12.4f, -3.9f, 0f);
        var deckC = Project(12.4f, 3.9f, 0f);
        var deckD = Project(-12.4f, 3.9f, 0f);
        ShowpieceCanvasText.FillQuad(
            dc, deckA, deckB, deckC, deckD,
            ArcColor.WithOpacity(tokens.Surface, 0.72),
            ArcColor.WithOpacity(tokens.Border, 0.65),
            1f);

        // Subtle floor grid every 4 hours & every day
        var gridCol = ArcColor.WithOpacity(tokens.Border, 0.42);
        var gridStroke = new Stroke(0.75f);
        for (int h = 0; h <= 24; h += 4)
        {
            float wx = h - 12f;
            dc.DrawLine(Project(wx, -3.5f, 0f), Project(wx, 3.5f, 0f), gridCol, gridStroke);
        }
        for (int d = 0; d <= dayCount; d++)
        {
            float wz = d - 3.5f;
            dc.DrawLine(Project(-12f, wz, 0f), Project(12f, wz, 0f), gridCol, gridStroke);
        }

        // Axis labels on base deck (Days along left edge, Hours along front edge); skip labels that would collide
        float lastDayLabelY = float.NegativeInfinity;
        for (int d = 0; d < dayCount; d++)
        {
            var lp = Project(-13.35f, d - 3f, 0f);
            if (MathF.Abs(lp.Y - lastDayLabelY) < 11f) continue;
            lastDayLabelY = lp.Y;
            _text.Draw(dc, te, days[d].Day, lp, tokens.TextMuted, 9.5f, FontWeight.Medium, tabular: false, alignX: 0.5f, alignY: 0.5f);
        }
        for (int h = 0; h < 24; h += 4)
        {
            var hp = Project(h - 11.5f, 4.45f, 0f);
            _text.Draw(dc, te, h.ToString("00", CultureInfo.InvariantCulture) + "h", hp, tokens.TextMuted, 9.5f, FontWeight.Normal, tabular: true, alignX: 0.5f, alignY: 0.5f);
        }

        // Depth-sort traversal order so painter's algorithm never overlaps regardless of yaw sign
        int dStart = cosY >= 0f ? 0 : dayCount - 1;
        int dEnd = cosY >= 0f ? dayCount : -1;
        int dStep = cosY >= 0f ? 1 : -1;

        int hStart = sinY >= 0f ? 0 : 23;
        int hEnd = sinY >= 0f ? 24 : -1;
        int hStep = sinY >= 0f ? 1 : -1;

        float halfW = 0.39f;
        Point? tooltipAnchor = null;
        int tipDay = -1, tipHour = -1;

        for (int d = dStart; d != dEnd; d += dStep)
        {
            var hrs = days[d].Hours;
            for (int h = hStart; h != hEnd; h += hStep)
            {
                if (h >= hrs.Count) continue;
                int idx = d * 24 + h;
                float norm = _barNorm[idx];
                float barH = MathF.Max(0.03f, norm);

                bool isHovered = d == _hoveredDay && h == _hoveredHour;
                bool isSelected = d == selDay && h == selHour;
                bool dimOthers = hasFocus && !isSelected && !isHovered;

                float wx = h - 11.5f;
                float wz = d - 3f;

                var b0 = Project(wx - halfW, wz - halfW, 0f);
                var b1 = Project(wx + halfW, wz - halfW, 0f);
                var b2 = Project(wx + halfW, wz + halfW, 0f);
                var b3 = Project(wx - halfW, wz + halfW, 0f);

                var t0 = Project(wx - halfW, wz - halfW, barH);
                var t1 = Project(wx + halfW, wz - halfW, barH);
                var t2 = Project(wx + halfW, wz + halfW, barH);
                var t3 = Project(wx - halfW, wz + halfW, barH);

                var center = new Point((t0.X + t1.X + t2.X + t3.X) * 0.25f, (t0.Y + t1.Y + t2.Y + t3.Y) * 0.25f);
                _hitTopCenter[idx] = center;
                _hitRadius[idx] = MathF.Max(9f, baseScale * 0.65f);

                Color baseCol = BarColorForIntensity(norm, tokens);
                if (isSelected || isHovered)
                {
                    baseCol = Oklch.MixOklab(baseCol, tokens.Accent, 0.35);
                }
                double alpha = dimOthers ? 0.42 : (0.86 + 0.14 * norm);

                Color topCol = ArcColor.WithOpacity(Oklch.MixOklab(baseCol, Color.White, 0.16), alpha);
                Color frontCol = ArcColor.WithOpacity(Oklch.MixOklab(baseCol, Color.Black, 0.18), alpha);
                Color sideCol = ArcColor.WithOpacity(Oklch.MixOklab(baseCol, Color.Black, 0.32), alpha);

                if (heightScale > 1.5f)
                {
                    // Front face (+z) or back face (-z) depending on yaw
                    if (cosY >= 0f)
                        ShowpieceCanvasText.FillQuad(dc, b3, b2, t2, t3, frontCol);
                    else
                        ShowpieceCanvasText.FillQuad(dc, b0, b1, t1, t0, frontCol);

                    // Visible side face (+x or -x)
                    if (sinY >= 0f)
                        ShowpieceCanvasText.FillQuad(dc, b1, b2, t2, t1, sideCol);
                    else
                        ShowpieceCanvasText.FillQuad(dc, b0, b3, t3, t0, sideCol);
                }

                // Top cap with crisp highlight outline on hovered/selected bar
                Color? stroke = isSelected
                    ? tokens.Foreground
                    : (isHovered ? tokens.Accent : ArcColor.WithOpacity(tokens.Surface, 0.35));
                float strokeW = isSelected ? 1.7f : (isHovered ? 1.4f : 0.55f);
                ShowpieceCanvasText.FillQuad(dc, t0, t1, t2, t3, topCol, stroke, strokeW);

                if (isHovered || (isSelected && _hoveredDay < 0))
                {
                    tooltipAnchor = center;
                    tipDay = d;
                    tipHour = h;
                }
            }
        }

        // Draw floating tooltip for hovered (or focused) bar
        if (tooltipAnchor is { } anchor && tipDay >= 0 && tipHour >= 0 && tipHour < days[tipDay].Hours.Count)
        {
            double val = days[tipDay].Hours[tipHour];
            double pct = _maxValue > 0 ? (val / _maxValue) * 100.0 : 0;
            _text.DrawTooltipCard(
                dc,
                te,
                bounds,
                anchor,
                string.Format(CultureInfo.InvariantCulture, "{0} · {1:00}:00", days[tipDay].Day, tipHour),
                string.Format(CultureInfo.InvariantCulture, "{0:N0} {1} · {2:0}% of peak", val, _lastUnit, pct),
                tokens.Accent,
                tokens,
                _hoveredDay >= 0 ? "Hover" : "Focus");
        }

        // Compact legend ramp in top-right of stage
        DrawIntensityLegend(dc, te, bounds, tokens);
    }

    private void PaintFlatHeatmap(
        DrawingContext dc,
        TextEngine? te,
        Rect bounds,
        IReadOnlyList<ActivityDaySeries> days,
        int dayCount,
        int selDay,
        int selHour,
        bool hasFocus,
        ArcDesignTokens tokens)
    {
        float padL = 44f;
        float padR = 18f;
        float padT = 36f;
        float padB = 34f;
        float gridW = MathF.Max(40f, bounds.Width - padL - padR);
        float gridH = MathF.Max(40f, bounds.Height - padT - padB);
        float cellW = gridW / 24f;
        float cellH = gridH / Math.Max(1, dayCount);

        Point? tipAnchor = null;
        int tipD = -1, tipH = -1;

        for (int d = 0; d < dayCount; d++)
        {
            float ry = bounds.Top + padT + d * cellH;
            _text.Draw(dc, te, days[d].Day, new Point(bounds.Left + padL - 8f, ry + cellH * 0.5f), tokens.TextSecondary, 10.5f, FontWeight.Medium, alignX: 1f, alignY: 0.5f);

            var hrs = days[d].Hours;
            for (int h = 0; h < 24 && h < hrs.Count; h++)
            {
                int idx = d * 24 + h;
                float rx = bounds.Left + padL + h * cellW;
                var cellRect = new Rect(rx + 1.5f, ry + 1.5f, MathF.Max(4f, cellW - 3f), MathF.Max(4f, cellH - 3f));
                _hitFlatRect[idx] = cellRect;

                bool isHov = d == _hoveredDay && h == _hoveredHour;
                bool isSel = d == selDay && h == selHour;
                bool dim = hasFocus && !isSel && !isHov;

                float norm = _barNorm[idx];
                Color fill = ArcColor.WithOpacity(BarColorForIntensity(norm, tokens), dim ? 0.35 : (0.18 + norm * 0.82));
                dc.FillRoundRect(new RoundRect(cellRect, 4f), fill);

                if (isSel || isHov)
                {
                    dc.StrokeRoundRect(new RoundRect(cellRect, 4f), isSel ? tokens.Foreground : tokens.Accent, new Stroke(isSel ? 1.8f : 1.4f));
                    tipAnchor = new Point(cellRect.Left + cellRect.Width * 0.5f, cellRect.Top);
                    tipD = d;
                    tipH = h;
                }
            }
        }

        for (int h = 0; h < 24; h += 3)
        {
            float hx = bounds.Left + padL + (h + 0.5f) * cellW;
            _text.Draw(dc, te, h.ToString("00", CultureInfo.InvariantCulture) + ":00", new Point(hx, bounds.Bottom - 16f), tokens.TextMuted, 9.5f, FontWeight.Normal, tabular: true, alignX: 0.5f, alignY: 0.5f);
        }

        DrawIntensityLegend(dc, te, bounds, tokens);

        if (tipAnchor is { } anchor && tipD >= 0 && tipH >= 0 && tipH < days[tipD].Hours.Count)
        {
            double val = days[tipD].Hours[tipH];
            double pct = _maxValue > 0 ? (val / _maxValue) * 100.0 : 0;
            _text.DrawTooltipCard(
                dc, te, bounds, anchor,
                string.Format(CultureInfo.InvariantCulture, "{0} · {1:00}:00", days[tipD].Day, tipH),
                string.Format(CultureInfo.InvariantCulture, "{0:N0} {1} · {2:0}% of peak", val, _lastUnit, pct),
                tokens.Accent, tokens);
        }
    }

    private void DrawIntensityLegend(DrawingContext dc, TextEngine? te, Rect bounds, ArcDesignTokens tokens)
    {
        float x = bounds.Right - 146f;
        float y = bounds.Top + 12f;
        _text.Draw(dc, te, "Low", new Point(x, y + 5f), tokens.TextMuted, 9.5f, FontWeight.Normal, alignY: 0.5f);
        for (int i = 0; i < 6; i++)
        {
            float t = i / 5f;
            var sw = new Rect(x + 24f + i * 13f, y + 1f, 10f, 8f);
            dc.FillRoundRect(new RoundRect(sw, 2f), BarColorForIntensity(t, tokens));
        }
        _text.Draw(dc, te, "Peak", new Point(x + 106f, y + 5f), tokens.TextMuted, 9.5f, FontWeight.Normal, alignY: 0.5f);
    }

    private static Color BarColorForIntensity(float norm, ArcDesignTokens tokens)
    {
        float t = Math.Clamp(norm, 0f, 1f);
        // Cool-to-warm ramp built only from series hues (the mono theme's accent is near-black)
        Color low = Oklch.MixOklab(tokens.SurfaceMuted, tokens.Series1, 0.30);
        Color deep = Oklch.MixOklab(tokens.Series1, tokens.Series2, 0.45);
        if (t < 0.55f)
        {
            return Oklch.MixOklab(low, tokens.Series1, t / 0.55f);
        }
        if (t < 0.80f)
        {
            return Oklch.MixOklab(tokens.Series1, deep, (t - 0.55f) / 0.25f);
        }
        return Oklch.MixOklab(deep, tokens.Series3, (t - 0.80f) / 0.20f);
    }

    private void InvalidateSurface()
    {
        _paintVersion++;
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private static readonly ActivityDaySeries[] DefaultDays =
    [
        new("Mon", [18, 14, 12, 11, 14, 24, 42, 68, 92, 108, 118, 112, 98, 116, 124, 114, 96, 74, 54, 42, 34, 28, 22, 18]),
        new("Tue", [16, 12, 10, 10, 16, 28, 48, 76, 104, 122, 134, 128, 110, 132, 140, 126, 104, 82, 60, 46, 36, 30, 24, 18]),
        new("Wed", [20, 14, 12, 12, 18, 30, 52, 82, 110, 130, 138, 132, 118, 138, 144, 130, 108, 86, 62, 48, 38, 30, 24, 20]),
        new("Thu", [22, 16, 14, 14, 18, 32, 56, 86, 116, 136, 142, 136, 122, 142, 148, 134, 112, 88, 66, 52, 40, 32, 26, 20]),
        new("Fri", [18, 14, 12, 10, 14, 26, 46, 72, 98, 116, 124, 118, 102, 112, 118, 102, 84, 62, 44, 34, 28, 22, 18, 16]),
        new("Sat", [14, 10, 8, 8, 8, 12, 18, 28, 42, 56, 66, 72, 68, 64, 60, 56, 50, 44, 38, 32, 28, 24, 20, 16]),
        new("Sun", [12, 10, 8, 6, 8, 10, 16, 24, 36, 48, 58, 64, 62, 58, 56, 52, 46, 42, 38, 34, 28, 24, 18, 14]),
    ];

    private static readonly ActivityDaySeries[] ActiveUsersDays =
    [
        new("Mon", [210, 165, 130, 118, 142, 260, 480, 790, 1120, 1340, 1410, 1290, 1180, 1360, 1440, 1310, 1080, 820, 610, 490, 390, 310, 250, 220]),
        new("Tue", [195, 150, 120, 110, 155, 290, 520, 860, 1240, 1490, 1580, 1460, 1290, 1520, 1610, 1430, 1190, 910, 680, 540, 430, 340, 270, 210]),
        new("Wed", [215, 160, 130, 122, 168, 310, 560, 920, 1310, 1540, 1640, 1520, 1360, 1590, 1690, 1490, 1240, 960, 710, 560, 450, 355, 285, 225]),
        new("Thu", [230, 175, 140, 128, 174, 325, 590, 940, 1340, 1560, 1620, 1510, 1380, 1580, 1640, 1460, 1210, 930, 700, 550, 440, 345, 280, 220]),
        new("Fri", [205, 155, 125, 114, 148, 270, 490, 810, 1150, 1340, 1390, 1280, 1120, 1220, 1260, 1080, 860, 640, 490, 390, 330, 275, 230, 195]),
        new("Sat", [165, 130, 105, 92, 96, 135, 210, 340, 520, 690, 810, 860, 830, 790, 760, 710, 650, 590, 520, 460, 410, 355, 290, 220]),
        new("Sun", [150, 118, 96, 84, 88, 120, 190, 310, 460, 620, 740, 790, 770, 740, 720, 680, 620, 560, 510, 465, 415, 350, 275, 200]),
    ];

    private static readonly ActivityDaySeries[] DeploysDays =
    [
        new("Mon", [2, 1, 1, 0, 1, 3, 8, 16, 28, 42, 48, 36, 24, 44, 52, 46, 34, 18, 9, 6, 4, 3, 2, 1]),
        new("Tue", [2, 1, 0, 1, 2, 4, 10, 22, 38, 56, 64, 48, 30, 54, 66, 58, 40, 22, 11, 7, 5, 3, 2, 1]),
        new("Wed", [3, 2, 1, 1, 2, 5, 12, 24, 42, 62, 72, 54, 34, 60, 74, 64, 44, 24, 12, 8, 5, 4, 2, 2]),
        new("Thu", [2, 1, 1, 1, 2, 4, 11, 22, 39, 58, 66, 50, 32, 56, 68, 56, 38, 20, 10, 6, 4, 3, 2, 1]),
        new("Fri", [2, 1, 1, 0, 1, 3, 7, 14, 24, 34, 38, 28, 18, 22, 20, 14, 8, 4, 2, 1, 1, 1, 1, 0]),
        new("Sat", [1, 0, 0, 0, 0, 1, 2, 3, 5, 7, 8, 6, 5, 6, 5, 4, 3, 2, 2, 1, 1, 1, 0, 0]),
        new("Sun", [0, 0, 0, 0, 0, 1, 1, 2, 4, 5, 6, 6, 5, 4, 5, 4, 4, 3, 3, 2, 2, 1, 1, 0]),
    ];

    private static readonly ActivityTerrainMetric[] DefaultMetrics =
    [
        new("requests", "API requests", "k req/hr", DefaultDays),
        new("users", "Active users", "sessions/hr", ActiveUsersDays),
        new("deploys", "Deployments", "deploys/hr", DeploysDays),
    ];
}
