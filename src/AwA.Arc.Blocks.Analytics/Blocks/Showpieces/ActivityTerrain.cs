using System;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// 7×24 hourly activity terrain visualizer with 3D isometric extrusion on a retained <see cref="DrawingSurface"/>
/// (reusable <see cref="PathBuilder"/>, pre-allocated depth sort buffer, interactive drag-to-orbit &amp; tilt with
/// 0 DOM rebuilds, 60Hz spring camera interpolation, 0 idle timers) and flat interactive heatmap mode.
/// </summary>
public sealed partial class ActivityTerrain : Component
{
    private static readonly string[] DayNames = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];

    private static readonly SegmentedOption[] ViewOptions =
    [
        new("iso", "3D Terrain"),
        new("flat", "Flat Heatmap"),
    ];

    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private readonly State<string> _viewMode = new("iso");
    private readonly State<double> _orbitDeg = new(36.0);
    private readonly State<double> _elevationDeg = new(34.0);
    private readonly State<int> _selectedDay = new(2);
    private readonly State<int> _selectedHour = new(14);
    private readonly State<string> _announcement = new("");

    // Retained DrawingSurface & zero-allocation 3D terrain buffers
    private readonly Ref<Element> _surfaceRef = new();
    private readonly PathBuilder _quadPath = new();
    private readonly (int D, int H, double Depth)[] _depthOrder = new (int, int, double)[7 * 24];

    private double _currentOrbit = 36.0;
    private double _targetOrbit = 36.0;
    private double _orbitVel;
    private double _currentElev = 34.0;
    private double _targetElev = 34.0;
    private double _elevVel;
    private bool _dragging;
    private Point _lastPointer;
    private int _lastMaxCell = 1;
    private int _lastSelDay = 2;
    private int _lastSelHour = 14;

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
    internal double CurrentOrbitDeg => _currentOrbit;
    internal double CurrentElevationDeg => _currentElev;

    public string Title { get; set; } = "Hourly activity terrain";
    public string Subtitle { get; set; } = "7×24 workspace event density rendered as an interactive 3D terrain or flattened heatmap.";
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<ActivityTerrain>? OnReady { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    public void SetOrbit(double deg)
    {
        double clamped = Math.Clamp(deg, -60, 60);
        _orbitDeg.Value = clamped;
        _targetOrbit = clamped;
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _currentOrbit = clamped;
            _orbitVel = 0;
            InvalidateSurface();
        }
        else
        {
            EnsureAnimationLoop();
        }
    }

    public void SetElevation(double deg)
    {
        double clamped = Math.Clamp(deg, 18, 64);
        _elevationDeg.Value = clamped;
        _targetElev = clamped;
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _currentElev = clamped;
            _elevVel = 0;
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

    protected override Node Build()
    {
        BuildCount++;
        var tokens = ArcThemeManager.Tokens;
        string mode = _viewMode.Value;
        double orbitDeg = _orbitDeg.Value;
        double elevDeg = _elevationDeg.Value;
        int selDay = Math.Clamp(_selectedDay.Value, 0, 6);
        int selHour = Math.Clamp(_selectedHour.Value, 0, 23);

        _targetOrbit = orbitDeg;
        _targetElev = elevDeg;
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _currentOrbit = orbitDeg;
            _currentElev = elevDeg;
            _orbitVel = 0;
            _elevVel = 0;
        }

        var grid = ActivityGrid;
        int totalEvents = 0;
        int maxCell = 1;
        int peakDay = 0, peakHour = 0;
        int[] dayTotals = new int[7];

        for (int d = 0; d < 7; d++)
        {
            for (int h = 0; h < 24; h++)
            {
                int v = grid[d, h];
                totalEvents += v;
                dayTotals[d] += v;
                if (v > maxCell)
                {
                    maxCell = v;
                    peakDay = d;
                    peakHour = h;
                }
            }
        }

        _lastMaxCell = maxCell;
        _lastSelDay = selDay;
        _lastSelHour = selHour;

        int busiestDay = 0;
        for (int d = 1; d < 7; d++)
        {
            if (dayTotals[d] > dayTotals[busiestDay]) busiestDay = d;
        }

        UseEffect(() =>
        {
            if (!_readyFired)
            {
                _readyFired = true;
                OnReady?.Invoke(this);
            }
            if (NeedsAnimation())
            {
                EnsureAnimationLoop();
            }
            return StopAnimationLoop;
        });

        var trailing = new SegmentedControl
        {
            Options = ViewOptions,
            Value = mode,
            Size = ControlSize.Small,
            OnValueChange = v =>
            {
                _viewMode.Value = v;
                _announcement.Value = v == "iso" ? "Switched to 3D isometric terrain." : "Flattened terrain into 2D heatmap.";
            },
        };

        Node stage;
        if (mode == "flat")
        {
            var rows = new NodeList(7);
            for (int d = 0; d < 7; d++)
            {
                var cells = new NodeList(25)
                {
                    new Div { Class = "w-9 shrink-0 text-[11px] font-semibold text-secondary", Children = [new UIText(DayNames[d])] },
                };
                for (int h = 0; h < 24; h++)
                {
                    int val = grid[d, h];
                    double t = (double)val / maxCell;
                    Color cellCol = ArcColor.LerpOklab(tokens.SurfaceMuted, tokens.Series1, 0.12 + t * 0.86);
                    bool active = d == selDay && h == selHour;
                    int dd = d, hh = h;

                    var btn = new UIButton
                    {
                        Key = $"cell-{d}-{h}",
                        Class = BlockParts.Cn(
                            "arc-analytics-cell flex-1 h-7 rounded-[3px] cursor-pointer outline-none",
                            active ? "ring-2 ring-foreground" : null),
                        Style = "background-color: " + Oklch.ToCssHex(cellCol) + ";",
                        OnClick = _ =>
                        {
                            _selectedDay.Value = dd;
                            _selectedHour.Value = hh;
                            _announcement.Value = string.Format(CultureInfo.InvariantCulture, "{0} {1:00}:00 — {2:N0} events.", DayNames[dd], hh, val);
                        },
                    };
                    btn.Attributes["type"] = "button";
                    btn.Attributes["aria-label"] = string.Format(CultureInfo.InvariantCulture, "{0} {1:00}:00 {2} events", DayNames[dd], hh, val);
                    cells.Add(btn);
                }
                rows.Add(new Div { Key = "row-" + d.ToString(CultureInfo.InvariantCulture), Class = "flex items-center gap-1", Children = cells });
            }

            stage = new Div
            {
                Class = "flex flex-col gap-1.5 rounded-panel border border-border bg-surface-raised p-4 overflow-x-auto",
                Children =
                [
                    new Div { Class = "flex flex-col gap-1 min-w-[540px]", Children = rows },
                    new Div
                    {
                        Class = "flex items-center justify-between pl-10 pt-1 text-[10px] text-muted tabular-nums min-w-[540px]",
                        Children = [new UIText("00:00"), new UIText("06:00"), new UIText("12:00"), new UIText("18:00"), new UIText("23:00")],
                    },
                ],
            };
        }
        else
        {
            // Retained DrawingSurface for 3D isometric terrain (0 per-frame DOM rebuilds!)
            _paintDelegate ??= PaintSurface;
            var surface = new DrawingSurface(_paintDelegate)
            {
                Ref = _surfaceRef,
                Width = 640f,
                Height = 290f,
                PaintVersion = _paintVersion,
                ClipToBounds = true,
                Style = "width: 100%; height: 290px;",
                Class = "block select-none",
            };
            surface.Attributes["data-slot"] = "arc-activity-terrain-surface";

            var interactiveCanvas = new Div
            {
                Class = "relative w-full overflow-hidden rounded-control cursor-grab active:cursor-grabbing select-none",
                OnPointerDown = OnCanvasPointerDown,
                OnPointerMove = OnCanvasPointerMove,
                OnPointerUp = OnCanvasPointerUp,
                Children = [surface],
            };
            interactiveCanvas.Attributes["data-slot"] = "arc-activity-terrain-stage";

            stage = new Div
            {
                Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4",
                Children =
                [
                    interactiveCanvas,
                    new Div
                    {
                        Class = "grid grid-cols-1 sm:grid-cols-2 gap-3 pt-1",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2.5",
                                Children =
                                [
                                    new UIText(string.Format(CultureInfo.InvariantCulture, "Orbit {0:0}°", orbitDeg)) { Class = "text-xs font-medium text-secondary w-20 shrink-0 tabular-nums" },
                                    new Div
                                    {
                                        Class = "flex-1",
                                        Children = [new Slider { Min = -60, Max = 60, Step = 2, Value = orbitDeg, ValueChanged = SetOrbit }],
                                    },
                                ],
                            },
                            new Div
                            {
                                Class = "flex items-center gap-2.5",
                                Children =
                                [
                                    new UIText(string.Format(CultureInfo.InvariantCulture, "Tilt {0:0}°", elevDeg)) { Class = "text-xs font-medium text-secondary w-20 shrink-0 tabular-nums" },
                                    new Div
                                    {
                                        Class = "flex-1",
                                        Children = [new Slider { Min = 18, Max = 64, Step = 2, Value = elevDeg, ValueChanged = SetElevation }],
                                    },
                                ],
                            },
                        ],
                    },
                ],
            };
        }

        int selVal = grid[selDay, selHour];
        var dayPills = new NodeList(7);
        for (int d = 0; d < 7; d++)
        {
            int dd = d;
            dayPills.Add(BlockParts.PillButton(DayNames[d], d == selDay, () => _selectedDay.Value = dd));
        }

        var selectorBar = new Div
        {
            Class = "flex flex-col md:flex-row md:items-center justify-between gap-3 rounded-panel border border-border bg-surface-raised px-4 py-3",
            Children =
            [
                new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = dayPills },
                new Div
                {
                    Class = "flex items-center gap-3 flex-1 max-w-[300px]",
                    Children =
                    [
                        new UIText(string.Format(CultureInfo.InvariantCulture, "{0:00}:00", selHour)) { Class = "text-xs font-semibold text-foreground tabular-nums w-11 shrink-0" },
                        new Div
                        {
                            Class = "flex-1",
                            Children = [new Slider { Min = 0, Max = 23, Step = 1, Value = selHour, ValueChanged = v => _selectedHour.Value = Math.Clamp((int)Math.Round(v), 0, 23) }],
                        },
                        new Badge
                        {
                            Variant = BadgeVariant.Secondary,
                            Children = [new UIText(selVal.ToString("N0", CultureInfo.InvariantCulture) + " evt")],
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
                BlockParts.HeaderBar(Title, Subtitle, trailing, ArcIcons.Layers3),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        new Div
                        {
                            Class = "grid grid-cols-1 sm:grid-cols-3 gap-3",
                            Children =
                            [
                                BlockParts.KpiTile("Weekly total", BlockParts.FormatCompact(totalEvents), "Across 168 hourly buckets", true),
                                BlockParts.KpiTile("Peak hour", string.Format(CultureInfo.InvariantCulture, "{0} {1:00}:00", DayNames[peakDay], peakHour), maxCell.ToString("N0", CultureInfo.InvariantCulture) + " events", true),
                                BlockParts.KpiTile("Busiest day", DayNames[busiestDay], dayTotals[busiestDay].ToString("N0", CultureInfo.InvariantCulture) + " total events", null),
                            ],
                        },
                        stage,
                        selectorBar,
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    // ---- Drag-to-Orbit & 60Hz Spring Loop (Zero DOM Rebuilds, Zero Idle Timers!) ----

    private void OnCanvasPointerDown(PointerEvent e)
    {
        _dragging = true;
        _lastPointer = e.Position;
    }

    private void OnCanvasPointerMove(PointerEvent e)
    {
        if (!_dragging) return;
        float dx = e.Position.X - _lastPointer.X;
        float dy = e.Position.Y - _lastPointer.Y;
        _lastPointer = e.Position;

        _currentOrbit = Math.Clamp(_currentOrbit + dx * 0.35, -60, 60);
        _currentElev = Math.Clamp(_currentElev + dy * 0.25, 18, 64);
        _targetOrbit = _currentOrbit;
        _targetElev = _currentElev;
        _orbitVel = 0;
        _elevVel = 0;
        InvalidateSurface();
    }

    private void OnCanvasPointerUp(PointerEvent e)
    {
        _dragging = false;
    }

    private bool NeedsAnimation() =>
        Math.Abs(_targetOrbit - _currentOrbit) > 0.08
        || Math.Abs(_orbitVel) > 0.2
        || Math.Abs(_targetElev - _currentElev) > 0.08
        || Math.Abs(_elevVel) > 0.2;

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
        const double dt = 1.0 / 60.0;
        const double omega = 13.0;
        const double zeta = 0.90;
        bool moving = false;

        if (Math.Abs(_targetOrbit - _currentOrbit) > 0.08 || Math.Abs(_orbitVel) > 0.2)
        {
            double acc = -(omega * omega) * (_currentOrbit - _targetOrbit) - (2.0 * zeta * omega) * _orbitVel;
            _orbitVel += acc * dt;
            _currentOrbit += _orbitVel * dt;
            if (Math.Abs(_targetOrbit - _currentOrbit) <= 0.08 && Math.Abs(_orbitVel) <= 0.2)
            {
                _currentOrbit = _targetOrbit;
                _orbitVel = 0;
            }
            else moving = true;
        }

        if (Math.Abs(_targetElev - _currentElev) > 0.08 || Math.Abs(_elevVel) > 0.2)
        {
            double acc = -(omega * omega) * (_currentElev - _targetElev) - (2.0 * zeta * omega) * _elevVel;
            _elevVel += acc * dt;
            _currentElev += _elevVel * dt;
            if (Math.Abs(_targetElev - _currentElev) <= 0.08 && Math.Abs(_elevVel) <= 0.2)
            {
                _currentElev = _targetElev;
                _elevVel = 0;
            }
            else moving = true;
        }

        InvalidateSurface();
        if (moving)
        {
            EnsureAnimationLoop();
        }
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        var bounds = ctx.ContentBox;
        if (bounds.Width <= 4f || bounds.Height <= 4f) return;

        var dc = ctx.DrawingContext;
        var tokens = ArcThemeManager.PeekTokens();
        dc.FillRoundRect(new RoundRect(bounds, 12f), ArcColor.WithOpacity(tokens.SurfaceMuted, 0.45));

        float cx = bounds.Left + bounds.Width * 0.5f;
        float cy = bounds.Top + bounds.Height * 0.62f;
        double yaw = _currentOrbit * (Math.PI / 180.0);
        double pitch = _currentElev * (Math.PI / 180.0);
        double cosY = Math.Cos(yaw), sinY = Math.Sin(yaw);
        double sinP = Math.Sin(pitch);
        float scaleX = bounds.Width * 0.029f;
        float scaleY = bounds.Height * 0.044f;
        float maxBarH = bounds.Height * 0.42f;

        Point Project(double gx, double gz, double gy)
        {
            double rx = gx * cosY - gz * sinY;
            double rz = gx * sinY + gz * cosY;
            return new Point(cx + (float)(rx * scaleX), cy + (float)(rz * sinP * scaleY - gy));
        }

        int k = 0;
        for (int d = 0; d < 7; d++)
        {
            for (int h = 0; h < 24; h++)
            {
                double gx = h - 11.5;
                double gz = d - 3.0;
                _depthOrder[k++] = (d, h, gx * sinY + gz * cosY);
            }
        }
        Array.Sort(_depthOrder, static (a, b) => a.Depth.CompareTo(b.Depth));

        var grid = ActivityGrid;
        int maxCell = Math.Max(1, _lastMaxCell);
        float halfW = 0.42f;

        for (int i = 0; i < _depthOrder.Length; i++)
        {
            var (d, h, _) = _depthOrder[i];
            double norm = (double)grid[d, h] / maxCell;
            double barH = Math.Max(3.0, norm * maxBarH);
            double gx = h - 11.5;
            double gz = d - 3.0;
            bool isSel = d == _lastSelDay && h == _lastSelHour;

            Color topCol = isSel ? tokens.Accent : ArcColor.LerpOklab(tokens.SurfaceMuted, tokens.Series1, 0.16 + norm * 0.84);
            Color sideCol = ArcColor.WithOpacity(topCol, 0.72);
            Color sideCol2 = ArcColor.WithOpacity(topCol, 0.52);

            Point b1 = Project(gx + halfW, gz - halfW, 0);
            Point b2 = Project(gx + halfW, gz + halfW, 0);
            Point b3 = Project(gx - halfW, gz + halfW, 0);

            Point t0 = Project(gx - halfW, gz - halfW, barH);
            Point t1 = Project(gx + halfW, gz - halfW, barH);
            Point t2 = Project(gx + halfW, gz + halfW, barH);
            Point t3 = Project(gx - halfW, gz + halfW, barH);

            FillQuad(dc, t3, t2, b2, b3, sideCol);
            FillQuad(dc, t2, t1, b1, b2, sideCol2);

            var topPath = BuildQuadShared(t0, t1, t2, t3);
            dc.FillPath(topPath, topCol);
            dc.StrokePath(topPath, isSel ? tokens.Foreground : ArcColor.WithOpacity(tokens.Surface, 0.45), new Stroke(isSel ? 1.8f : 0.7f));
        }
    }

    private VectorPath BuildQuadShared(Point p0, Point p1, Point p2, Point p3)
    {
        _quadPath.Clear();
        _quadPath.MoveTo(p0);
        _quadPath.LineTo(p1);
        _quadPath.LineTo(p2);
        _quadPath.LineTo(p3);
        _quadPath.Close();
        return _quadPath.ToPathShared();
    }

    private void FillQuad(DrawingContext dc, Point p0, Point p1, Point p2, Point p3, Color color)
        => dc.FillPath(BuildQuadShared(p0, p1, p2, p3), color);

    private void InvalidateSurface()
    {
        _paintVersion++;
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private static readonly int[,] ActivityGrid = BuildSampleGrid();

    private static int[,] BuildSampleGrid()
    {
        var g = new int[7, 24];
        for (int d = 0; d < 7; d++)
        {
            double dayFactor = d switch { 0 => 0.92, 1 => 1.04, 2 => 1.12, 3 => 1.06, 4 => 0.88, 5 => 0.42, _ => 0.36 };
            for (int h = 0; h < 24; h++)
            {
                double morning = Math.Exp(-Math.Pow((h - 10.5) / 3.2, 2));
                double afternoon = Math.Exp(-Math.Pow((h - 15.0) / 3.6, 2)) * 1.18;
                double baseline = 0.08 + 0.04 * Math.Sin((d + 1) * (h + 2) * 0.7);
                g[d, h] = (int)Math.Round((baseline + (morning + afternoon) * 0.85) * dayFactor * 420);
            }
        }
        return g;
    }
}
