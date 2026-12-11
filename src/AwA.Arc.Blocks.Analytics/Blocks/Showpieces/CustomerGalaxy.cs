using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Customer dot node rendered inside <see cref="CustomerGalaxy"/>.</summary>
public sealed record GalaxyCustomer(string Id, string Name, string Tier, string HealthBand, double ArrUsd, int Seats, double AngleRad, double Radius);

/// <summary>
/// Customer portfolio galaxy visualizer (1:1 port of official <c>TKCode.Arc/Blocks/Showpieces/CustomerGalaxy</c>):
/// <para>
/// Sized by ARR and colored by health band on a retained <see cref="DrawingSurface"/> with 60Hz spring-morphed
/// cluster transitions (Galaxy, By Health, By Tier), direct canvas dot hover &amp; click selection, drag-to-pan,
/// smooth spring zoom, focus cohort filtering, live cluster totals, and zero per-frame DOM rebuilds or idle timers.
/// </para>
/// </summary>
public sealed partial class CustomerGalaxy : Component
{
    private static readonly SegmentedOption[] GroupOptions =
    [
        new("galaxy", "Galaxy"),
        new("health", "By Health"),
        new("tier", "By Tier"),
    ];

    private static readonly string[] FocusFilters = ["All", "Healthy", "Watch", "At Risk"];
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private struct DotSpring
    {
        public float X, Y;
        public float Vx, Vy;
        public float TargetX, TargetY;
        public float Radius;
        public float Alpha;
        public float TargetAlpha;
        public bool Initialized;
    }

    private readonly State<string> _groupMode = new("galaxy");
    private readonly State<string> _focusBand = new("All");
    private readonly State<double> _zoom = new(1.0);
    private readonly State<string> _selectedId = new("c1");
    private readonly State<string> _announcement = new("");

    private readonly Ref<Element> _surfaceRef = new();
    private readonly PathBuilder _ringPath = new();
    private DotSpring[] _dots = Array.Empty<DotSpring>();
    private IReadOnlyList<GalaxyCustomer> _lastCustomers = Array.Empty<GalaxyCustomer>();
    private double _lastMaxArr = 1.0;

    // Imperative camera / motion state (0 DOM rebuilds during drag/zoom/morph!)
    private float _currentZoom = 1f;
    private float _targetZoom = 1f;
    private float _zoomVel;
    private float _panX;
    private float _panY;
    private bool _dragging;
    private Point _lastPointer;
    private Rect _lastBounds = new(0, 0, 560, 290);
    private string? _hoveredId;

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
    internal string? HoveredCustomerId => _hoveredId;

    public string Title { get; set; } = "Customer ARR galaxy";
    public string Subtitle { get; set; } = "Every customer plotted by ARR size and health band. Group into clusters or zoom into risk cohorts.";
    public IReadOnlyList<GalaxyCustomer> Customers { get; set; } = DefaultCustomers;
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<CustomerGalaxy>? OnReady { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public string ActiveGroupMode => _groupMode.Peek();
    public string ActiveFocusBand => _focusBand.Peek();
    public string ActiveSelectedId => _selectedId.Peek();
    public double ActiveZoom => _zoom.Peek();

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    /// <summary>Switches clustering mode with smooth 60Hz spring morph on the retained canvas.</summary>
    public void SetGroupMode(string mode)
    {
        _groupMode.Value = mode;
        _announcement.Value = "Grouped customer galaxy by " + mode;
        RecomputeTargets(animate: EffectiveMotionLevel == ArcMotionLevel.Full);
    }

    /// <summary>Selects a customer account by ID.</summary>
    public void SelectCustomer(string id)
    {
        _selectedId.Value = id;
        var customers = Customers ?? Array.Empty<GalaxyCustomer>();
        for (int i = 0; i < customers.Count; i++)
        {
            if (string.Equals(customers[i].Id, id, StringComparison.Ordinal))
            {
                _announcement.Value = string.Format(
                    CultureInfo.InvariantCulture,
                    "Selected {0} ({1} ARR, {2}).",
                    customers[i].Name,
                    BlockParts.FormatCurrency(customers[i].ArrUsd),
                    customers[i].HealthBand);
                break;
            }
        }
        InvalidateSurface();
    }

    /// <summary>Resets zoom and pan offset to 1.0x centered.</summary>
    public void ResetView()
    {
        _panX = 0f;
        _panY = 0f;
        _targetZoom = 1f;
        _zoom.Value = 1.0;
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _currentZoom = 1f;
            _zoomVel = 0f;
        }
        RecomputeTargets(animate: EffectiveMotionLevel == ArcMotionLevel.Full);
    }

    protected override void OnUnmount()
    {
        StopAnimationLoop();
    }

    protected override Node Build()
    {
        BuildCount++;
        var customers = Customers ?? Array.Empty<GalaxyCustomer>();
        string mode = _groupMode.Value;
        string focus = _focusBand.Value;
        double zoom = Math.Clamp(_zoom.Value, 0.7, 1.8);
        _targetZoom = (float)zoom;
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _currentZoom = _targetZoom;
            _zoomVel = 0f;
        }

        _lastCustomers = customers;
        _lastMaxArr = customers.Count > 0 ? customers.Max(c => c.ArrUsd) : 1.0;
        if (_dots.Length != customers.Count)
        {
            _dots = new DotSpring[customers.Count];
        }
        RecomputeTargets(animate: EffectiveMotionLevel == ArcMotionLevel.Full && IsMounted, triggerLoop: false);

        var filtered = focus == "All"
            ? customers.ToArray()
            : customers.Where(c => string.Equals(c.HealthBand, focus, StringComparison.Ordinal)).ToArray();

        var selected = filtered.FirstOrDefault(c => string.Equals(c.Id, _selectedId.Value, StringComparison.Ordinal))
            ?? (filtered.Length > 0 ? filtered[0] : (customers.Count > 0 ? customers[0] : null));

        double totalArr = filtered.Sum(c => c.ArrUsd);
        int totalSeats = filtered.Sum(c => c.Seats);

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
            Options = GroupOptions,
            Value = mode,
            Size = ControlSize.Small,
            OnValueChange = SetGroupMode,
        };

        var filterPills = new NodeList(FocusFilters.Length);
        for (int i = 0; i < FocusFilters.Length; i++)
        {
            string band = FocusFilters[i];
            int count = band == "All" ? customers.Count : customers.Count(c => string.Equals(c.HealthBand, band, StringComparison.Ordinal));
            filterPills.Add(BlockParts.PillButton(band, string.Equals(focus, band, StringComparison.Ordinal), () =>
            {
                _focusBand.Value = band;
                _announcement.Value = "Focused " + band + " accounts (" + count.ToString(CultureInfo.InvariantCulture) + ").";
            }, count.ToString(CultureInfo.InvariantCulture)));
        }

        _paintDelegate ??= PaintSurface;
        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Width = 560f,
            Height = 290f,
            PaintVersion = _paintVersion,
            ClipToBounds = true,
            OnContentBoxChanged = OnSurfaceBoxChanged,
            Style = "width: 100%; height: 290px;",
            Class = "block select-none",
        };
        surface.Attributes["data-slot"] = "arc-customer-galaxy-surface";

        var stage = new Div
        {
            Class = "relative w-full overflow-hidden rounded-control cursor-grab active:cursor-grabbing select-none",
            OnPointerDown = OnStagePointerDown,
            OnPointerMove = OnStagePointerMove,
            OnPointerUp = OnStagePointerUp,
            Children = [surface],
        };
        stage.Attributes["data-slot"] = "arc-customer-galaxy-stage";

        // Top accounts list in current focus
        var topList = filtered.OrderByDescending(c => c.ArrUsd).Take(6).ToArray();
        var accountRows = new NodeList(topList.Length);
        for (int i = 0; i < topList.Length; i++)
        {
            var c = topList[i];
            string cid = c.Id;
            bool active = selected is not null && string.Equals(c.Id, selected.Id, StringComparison.Ordinal);
            BlockStatusTone tone = c.HealthBand == "Healthy" ? BlockStatusTone.Success : (c.HealthBand == "Watch" ? BlockStatusTone.Warning : BlockStatusTone.Danger);
            accountRows.Add(new Div
            {
                Key = cid,
                Class = BlockParts.Cn(
                    "arc-analytics-surface flex items-center justify-between gap-2 rounded-control border px-3 py-2 cursor-pointer",
                    active ? "border-accent bg-accent-subtle/35" : "border-border bg-surface hover:bg-surface-muted"),
                OnClick = _ => SelectCustomer(cid),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 min-w-0",
                        Children =
                        [
                            new Div { Class = BlockParts.Cn("size-2.5 shrink-0 rounded-pill", BlockParts.ToneDotClass(tone)) },
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Children =
                                [
                                    new UIText(c.Name) { Class = "text-xs font-semibold text-foreground truncate" },
                                    new UIText(string.Format(CultureInfo.InvariantCulture, "{0} · {1} seats", c.Tier, c.Seats)) { Class = "text-[11px] text-muted" },
                                ],
                            },
                        ],
                    },
                    new UIText(BlockParts.FormatCurrency(c.ArrUsd)) { Class = "text-xs font-semibold text-foreground tabular-nums shrink-0" },
                ],
            });
        }

        Node? clusterCaptions = null;
        if (mode != "galaxy")
        {
            string[] names = mode == "health" ? ["Healthy", "Watch", "At Risk"] : ["Enterprise", "Mid-Market", "Growth"];
            clusterCaptions = new Div
            {
                Class = "grid grid-cols-3 text-center text-xs font-semibold text-secondary pt-1",
                Children = [new UIText(names[0]), new UIText(names[1]), new UIText(names[2])],
            };
        }

        var canvasCol = new NodeList { stage };
        if (clusterCaptions is not null) canvasCol.Add(clusterCaptions);
        canvasCol.Add(new Div
        {
            Class = "flex items-center gap-3 pt-2",
            Children =
            [
                new UIText(string.Format(CultureInfo.InvariantCulture, "Zoom {0:0.0}×", zoom)) { Class = "text-xs font-medium text-secondary w-20 shrink-0 tabular-nums" },
                new Div
                {
                    Class = "flex-1",
                    Children = [new Slider { Min = 70, Max = 180, Step = 5, Value = Math.Round(zoom * 100), ValueChanged = v => _zoom.Value = v / 100.0 }],
                },
                BlockParts.PillButton("Reset", false, ResetView),
            ],
        });

        return BlockParts.Shell(
            "arc-block-customer-galaxy",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, trailing, ArcIcons.Sparkles),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        new Div { Class = "flex items-center gap-2 flex-wrap", Children = filterPills },
                        new Div
                        {
                            Class = "grid grid-cols-1 sm:grid-cols-3 gap-3",
                            Children =
                            [
                                BlockParts.KpiTile("In-view ARR", BlockParts.FormatCurrency(totalArr), filtered.Length.ToString(CultureInfo.InvariantCulture) + " accounts", true),
                                BlockParts.KpiTile("Active seats", totalSeats.ToString("N0", CultureInfo.InvariantCulture), "Avg " + (filtered.Length > 0 ? (totalSeats / filtered.Length).ToString(CultureInfo.InvariantCulture) : "0") + " / acct", null),
                                BlockParts.KpiTile("Selected account", selected?.Name ?? "None", selected is not null ? BlockParts.FormatCurrency(selected.ArrUsd) + " · " + selected.HealthBand : "—", selected?.HealthBand == "Healthy"),
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col lg:flex-row gap-4",
                            Children =
                            [
                                new Div { Class = "flex flex-1 flex-col rounded-panel border border-border bg-surface-raised p-4 min-w-0", Children = canvasCol },
                                new Div
                                {
                                    Class = "flex flex-col gap-2 w-full lg:w-[276px] shrink-0 rounded-panel border border-border bg-surface-raised p-4",
                                    Children =
                                    [
                                        new UIText("Largest accounts in view") { Class = "text-xs font-semibold text-foreground pb-1 border-b border-border-subtle" },
                                        new Div { Class = "flex flex-col gap-1.5", Children = accountRows },
                                    ],
                                },
                            ],
                        },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    // ---- Retained Surface Layout, Hit-Testing & 60Hz Spring Morph (0 DOM rebuilds!) ----

    private void OnSurfaceBoxChanged(Rect box, float scale)
    {
        if (box.Width <= 4f || box.Height <= 4f) return;
        _lastBounds = box;
        RecomputeTargets(animate: false, triggerLoop: false);
        InvalidateSurface();
    }

    private Point ToLocal(PointerEvent e)
    {
        if (_surfaceRef.Current is { } el)
        {
            var r = el.GetBoundingClientRect();
            return new Point(e.Position.X - r.Left, e.Position.Y - r.Top);
        }
        return e.Position;
    }

    private string? HitTestDot(Point pt)
    {
        float bestSq = float.MaxValue;
        string? best = null;
        for (int i = 0; i < _dots.Length && i < _lastCustomers.Count; i++)
        {
            float dx = pt.X - (_dots[i].X + _panX);
            float dy = pt.Y - (_dots[i].Y + _panY);
            float dSq = dx * dx + dy * dy;
            float hitR = _dots[i].Radius + 6f;
            if (dSq <= hitR * hitR && dSq < bestSq)
            {
                bestSq = dSq;
                best = _lastCustomers[i].Id;
            }
        }
        return best;
    }

    private void OnStagePointerDown(PointerEvent e)
    {
        var pt = ToLocal(e);
        if (HitTestDot(pt) is { } hitId)
        {
            SelectCustomer(hitId);
            return;
        }
        _dragging = true;
        _lastPointer = pt;
    }

    private void OnStagePointerMove(PointerEvent e)
    {
        var pt = ToLocal(e);
        if (_dragging)
        {
            _panX = Math.Clamp(_panX + (pt.X - _lastPointer.X), -160f, 160f);
            _panY = Math.Clamp(_panY + (pt.Y - _lastPointer.Y), -100f, 100f);
            _lastPointer = pt;
            InvalidateSurface();
            return;
        }

        string? hit = HitTestDot(pt);
        if (!string.Equals(hit, _hoveredId, StringComparison.Ordinal))
        {
            _hoveredId = hit;
            InvalidateSurface();
        }
    }

    private void OnStagePointerUp(PointerEvent e)
    {
        _dragging = false;
    }

    private void RecomputeTargets(bool animate, bool triggerLoop = true)
    {
        var bounds = _lastBounds;
        if (bounds.Width <= 4f || bounds.Height <= 4f) return;

        float cx = bounds.Left + bounds.Width * 0.5f;
        float cy = bounds.Top + bounds.Height * 0.5f;
        float baseR = MathF.Min(bounds.Width, bounds.Height) * 0.40f * _currentZoom;
        string mode = _groupMode.Peek();
        string focus = _focusBand.Peek();
        string selId = _selectedId.Peek();
        double maxArr = Math.Max(1.0, _lastMaxArr);

        for (int i = 0; i < _dots.Length && i < _lastCustomers.Count; i++)
        {
            var c = _lastCustomers[i];
            var target = ComputeDotPosition(c, i, mode, bounds, cx, cy, baseR);
            bool inFocus = focus == "All" || string.Equals(c.HealthBand, focus, StringComparison.Ordinal);
            bool isSel = string.Equals(c.Id, selId, StringComparison.Ordinal);

            ref var d = ref _dots[i];
            d.TargetX = target.X;
            d.TargetY = target.Y;
            d.Radius = 5f + (float)Math.Sqrt(c.ArrUsd / maxArr) * 15f;
            d.TargetAlpha = inFocus ? (isSel ? 1.0f : 0.84f) : 0.16f;

            if (!d.Initialized || !animate)
            {
                d.X = target.X;
                d.Y = target.Y;
                d.Vx = 0f;
                d.Vy = 0f;
                d.Alpha = d.TargetAlpha;
                d.Initialized = true;
            }
        }

        if (triggerLoop && animate && NeedsAnimation())
        {
            EnsureAnimationLoop();
        }
        else if (!animate)
        {
            InvalidateSurface();
        }
    }

    private bool NeedsAnimation()
    {
        if (MathF.Abs(_targetZoom - _currentZoom) > 0.002f || MathF.Abs(_zoomVel) > 0.01f) return true;
        for (int i = 0; i < _dots.Length; i++)
        {
            ref var d = ref _dots[i];
            if (MathF.Abs(d.TargetX - d.X) > 0.25f || MathF.Abs(d.TargetY - d.Y) > 0.25f
                || MathF.Abs(d.Vx) > 0.5f || MathF.Abs(d.Vy) > 0.5f
                || MathF.Abs(d.TargetAlpha - d.Alpha) > 0.01f)
            {
                return true;
            }
        }
        return false;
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
        const float omega = 13.5f;
        const float zeta = 0.88f;
        bool moving = false;

        if (MathF.Abs(_targetZoom - _currentZoom) > 0.002f || MathF.Abs(_zoomVel) > 0.01f)
        {
            float acc = -(omega * omega) * (_currentZoom - _targetZoom) - (2f * zeta * omega) * _zoomVel;
            _zoomVel += acc * dt;
            _currentZoom += _zoomVel * dt;
            if (MathF.Abs(_targetZoom - _currentZoom) <= 0.002f && MathF.Abs(_zoomVel) <= 0.01f)
            {
                _currentZoom = _targetZoom;
                _zoomVel = 0f;
            }
            else
            {
                moving = true;
            }
            RecomputeTargets(animate: true, triggerLoop: false);
        }

        for (int i = 0; i < _dots.Length; i++)
        {
            ref var d = ref _dots[i];
            float dx = d.X - d.TargetX;
            float dy = d.Y - d.TargetY;
            if (MathF.Abs(dx) > 0.2f || MathF.Abs(dy) > 0.2f || MathF.Abs(d.Vx) > 0.4f || MathF.Abs(d.Vy) > 0.4f)
            {
                float ax = -(omega * omega) * dx - (2f * zeta * omega) * d.Vx;
                float ay = -(omega * omega) * dy - (2f * zeta * omega) * d.Vy;
                d.Vx += ax * dt;
                d.Vy += ay * dt;
                d.X += d.Vx * dt;
                d.Y += d.Vy * dt;
                if (MathF.Abs(d.X - d.TargetX) <= 0.2f && MathF.Abs(d.Y - d.TargetY) <= 0.2f
                    && MathF.Abs(d.Vx) <= 0.4f && MathF.Abs(d.Vy) <= 0.4f)
                {
                    d.X = d.TargetX;
                    d.Y = d.TargetY;
                    d.Vx = 0f;
                    d.Vy = 0f;
                }
                else
                {
                    moving = true;
                }
            }

            float da = d.TargetAlpha - d.Alpha;
            if (MathF.Abs(da) > 0.008f)
            {
                d.Alpha += da * MathF.Min(1f, dt * 12f);
                moving = true;
            }
            else
            {
                d.Alpha = d.TargetAlpha;
            }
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
        _lastBounds = bounds;

        var dc = ctx.DrawingContext;
        var tokens = ArcThemeManager.PeekTokens();
        string mode = _groupMode.Peek();
        string selId = _selectedId.Peek();

        dc.FillRoundRect(new RoundRect(bounds, 12f), ArcColor.WithOpacity(tokens.SurfaceMuted, 0.55));
        float cx = bounds.Left + bounds.Width * 0.5f + _panX;
        float cy = bounds.Top + bounds.Height * 0.5f + _panY;
        float baseR = MathF.Min(bounds.Width, bounds.Height) * 0.40f * _currentZoom;

        if (mode == "galaxy")
        {
            for (int r = 1; r <= 3; r++)
            {
                float rad = baseR * (r / 3f);
                _ringPath.Clear();
                _ringPath.AddCircle(new Point(cx, cy), rad);
                dc.StrokePath(_ringPath.ToPathShared(), ArcColor.WithOpacity(tokens.Border, 0.55), new Stroke(1f));
            }
        }
        else
        {
            for (int c = 0; c < 3; c++)
            {
                float clusterX = bounds.Left + bounds.Width * (0.20f + c * 0.30f) + _panX;
                float haloR = MathF.Min(bounds.Width * 0.14f, bounds.Height * 0.36f) * MathF.Min(1.25f, _currentZoom);
                dc.FillCircle(new Point(clusterX, cy), haloR, ArcColor.WithOpacity(tokens.Border, 0.18));
                _ringPath.Clear();
                _ringPath.AddCircle(new Point(clusterX, cy), haloR);
                dc.StrokePath(_ringPath.ToPathShared(), ArcColor.WithOpacity(tokens.Border, 0.6), new Stroke(1f));
            }
        }

        for (int i = 0; i < _dots.Length && i < _lastCustomers.Count; i++)
        {
            var c = _lastCustomers[i];
            ref var d = ref _dots[i];
            bool isSel = string.Equals(c.Id, selId, StringComparison.Ordinal);
            bool isHov = string.Equals(c.Id, _hoveredId, StringComparison.Ordinal);

            var pos = new Point(d.X + _panX, d.Y + _panY);
            Color dotCol = c.HealthBand switch
            {
                "Healthy" => tokens.Success,
                "Watch" => tokens.Warning,
                _ => tokens.Danger,
            };

            if (isSel || isHov)
            {
                dc.FillCircle(pos, d.Radius + 6f, ArcColor.WithOpacity(dotCol, isSel ? 0.26 : 0.18));
            }
            dc.FillCircle(pos, d.Radius, ArcColor.WithOpacity(dotCol, d.Alpha));
            if (isSel || isHov)
            {
                _ringPath.Clear();
                _ringPath.AddCircle(pos, d.Radius + 2.2f);
                dc.StrokePath(_ringPath.ToPathShared(), isSel ? tokens.Foreground : dotCol, new Stroke(isSel ? 1.8f : 1.3f));
            }
        }
    }

    private void InvalidateSurface()
    {
        _paintVersion++;
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private static Point ComputeDotPosition(GalaxyCustomer c, int idx, string mode, Rect bounds, float cx, float cy, float baseR)
    {
        if (mode == "galaxy")
        {
            float r = (float)(c.Radius * baseR);
            return new Point(cx + MathF.Cos((float)c.AngleRad) * r, cy + MathF.Sin((float)c.AngleRad) * r * 0.78f);
        }

        int bucket = mode == "health"
            ? (c.HealthBand == "Healthy" ? 0 : (c.HealthBand == "Watch" ? 1 : 2))
            : (c.Tier == "Enterprise" ? 0 : (c.Tier == "Mid-Market" ? 1 : 2));

        float clusterX = bounds.Left + bounds.Width * (0.20f + bucket * 0.30f);
        float angle = idx * 2.39996f;
        float dist = 16f + (idx % 5) * 14f;
        return new Point(clusterX + MathF.Cos(angle) * dist, cy + MathF.Sin(angle) * dist);
    }

    private static readonly GalaxyCustomer[] DefaultCustomers =
    [
        new("c1", "Helios Robotics", "Enterprise", "Healthy", 310_000, 420, 0.3, 0.34),
        new("c2", "Meridian Health", "Enterprise", "Healthy", 268_000, 360, 1.4, 0.42),
        new("c3", "Northwind Logistics", "Enterprise", "Watch", 184_000, 200, 2.5, 0.56),
        new("c4", "Vanguard Retail", "Enterprise", "Healthy", 242_000, 310, 3.6, 0.38),
        new("c5", "Cobalt Systems", "Enterprise", "At Risk", 156_000, 180, 4.8, 0.78),
        new("c6", "Apex Cloud", "Enterprise", "Healthy", 218_000, 275, 5.7, 0.46),
        new("c7", "Kestrel Bio", "Mid-Market", "Healthy", 112_000, 140, 0.9, 0.62),
        new("c8", "Solstice Media", "Mid-Market", "Watch", 94_000, 118, 2.0, 0.68),
        new("c9", "Cinder Studio", "Mid-Market", "Healthy", 86_000, 102, 3.1, 0.54),
        new("c10", "Harbor Freight Co", "Mid-Market", "At Risk", 78_000, 92, 4.2, 0.84),
        new("c11", "Bluebird Labs", "Growth", "Healthy", 52_000, 68, 5.1, 0.72),
        new("c12", "Quarry AI", "Growth", "Watch", 46_000, 54, 1.1, 0.86),
        new("c13", "Driftwood Digital", "Growth", "At Risk", 38_000, 42, 2.8, 0.91),
        new("c14", "Lumen Analytics", "Growth", "Healthy", 64_000, 82, 3.9, 0.66),
        new("c15", "Redwood Finance", "Mid-Market", "Healthy", 128_000, 158, 5.9, 0.50),
    ];
}
