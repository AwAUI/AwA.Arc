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

/// <summary>Customer account node rendered inside <see cref="CustomerGalaxy"/>.</summary>
public sealed record GalaxyCustomer(string Id, string Name, string Tier, string HealthBand, double ArrUsd, int Seats, double AngleRad, double Radius);

/// <summary>
/// Customer portfolio galaxy visualizer (1:1 port of official <c>uiarc.dev/components/blocks/customer-galaxy</c>):
/// <para>
/// Renders hundreds of accounts as a luminous 3-arm spiral galaxy sized by ARR and colored by health band on a
/// retained <see cref="DrawingSurface"/>. Smoothly spirals into labeled clusters by Health, Plan (Tier), or Region
/// with 60Hz spring physics, interactive pan &amp; zoom, cluster fly-in from the synced totals panel, direct hover
/// tooltips &amp; dot selection, and zero per-frame DOM rebuilds or idle timers.
/// </para>
/// </summary>
public sealed partial class CustomerGalaxy : Component
{
    private static readonly SegmentedOption[] GroupOptions =
    [
        new("galaxy", "Galaxy"),
        new("tier", "By Plan"),
        new("region", "By Region"),
        new("health", "By Health"),
    ];

    private static readonly string[] FocusFilters = ["All", "Healthy", "Watch", "At Risk"];
    private static readonly string[] RegionNames = ["Americas", "EMEA", "APAC"];
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private struct DotSpring
    {
        public float X, Y;
        public float Vx, Vy;
        public float TargetX, TargetY;
        public float Radius;
        public float Alpha;
        public float TargetAlpha;
        public int RegionIndex;
        public bool Initialized;
    }

    private readonly State<string> _groupMode = new("galaxy");
    private readonly State<string> _focusBand = new("All");
    private readonly State<string?> _focusedCluster = new((string?)null);
    private readonly State<double> _zoom = new(1.0);
    private readonly State<string> _selectedId = new("c1");
    private readonly State<string> _announcement = new("");

    private readonly Ref<Element> _surfaceRef = new();
    private readonly ShowpieceCanvasText _text = new();
    private DotSpring[] _dots = Array.Empty<DotSpring>();
    private IReadOnlyList<GalaxyCustomer> _lastCustomers = Array.Empty<GalaxyCustomer>();
    private double _lastMaxArr = 1.0;

    // Imperative camera / spring motion state (0 DOM rebuilds during drag/zoom/morph!)
    private float _currentZoom = 1f;
    private float _targetZoom = 1f;
    private float _zoomVel;
    private float _panX;
    private float _panY;
    private float _targetPanX;
    private float _targetPanY;
    private bool _dragging;
    private bool _dragMoved;
    private Point _pointerDownPos;
    private Point _lastPointer;
    private Rect _lastBounds = new(0, 0, 560, 344);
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
    public string Subtitle { get; set; } = "Every customer plotted by ARR and health, spiraling into clusters by plan, region, or health.";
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

    /// <summary>Switches clustering mode (<c>"galaxy"</c>, <c>"tier"</c>, <c>"region"</c>, <c>"health"</c>) with smooth 60Hz spring spiral morph.</summary>
    public void SetGroupMode(string mode)
    {
        _groupMode.Value = mode;
        _focusedCluster.Value = null;
        _targetPanX = 0f;
        _targetPanY = 0f;
        _targetZoom = 1f;
        _zoom.Value = 1.0;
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

    /// <summary>Flies and zooms the galaxy camera into a named cluster (or resets if already focused).</summary>
    public void FlyToCluster(string clusterName, int clusterIndex)
    {
        if (string.Equals(_focusedCluster.Peek(), clusterName, StringComparison.Ordinal))
        {
            ResetView();
            return;
        }

        _focusedCluster.Value = clusterName;
        var bounds = _lastBounds;
        _targetZoom = 1.48f;
        _zoom.Value = 1.48;
        _targetPanX = -ClusterOffsetX(bounds, clusterIndex) * _targetZoom;
        _targetPanY = 0f;
        _announcement.Value = "Zoomed into " + clusterName + " cluster.";

        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _currentZoom = _targetZoom;
            _panX = _targetPanX;
            _panY = _targetPanY;
            _zoomVel = 0f;
            RecomputeTargets(animate: false);
        }
        else
        {
            RecomputeTargets(animate: true);
        }
    }

    /// <summary>Resets zoom and pan offset to 1.0x centered.</summary>
    public void ResetView()
    {
        _focusedCluster.Value = null;
        _targetPanX = 0f;
        _targetPanY = 0f;
        _targetZoom = 1f;
        _zoom.Value = 1.0;
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _panX = 0f;
            _panY = 0f;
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
        string? focusedCluster = _focusedCluster.Value;
        double zoom = Math.Clamp(_zoom.Value, 0.7, 2.0);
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
            ? customers
            : customers.Where(c => string.Equals(c.HealthBand, focus, StringComparison.Ordinal)).ToArray();

        var selected = filtered.FirstOrDefault(c => string.Equals(c.Id, _selectedId.Value, StringComparison.Ordinal))
            ?? (filtered.Count > 0 ? filtered[0] : (customers.Count > 0 ? customers[0] : null));

        double totalArr = 0;
        int totalSeats = 0;
        int atRiskCount = 0;
        for (int i = 0; i < filtered.Count; i++)
        {
            totalArr += filtered[i].ArrUsd;
            totalSeats += filtered[i].Seats;
            if (string.Equals(filtered[i].HealthBand, "At Risk", StringComparison.Ordinal)) atRiskCount++;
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
            }, count.ToString("N0", CultureInfo.InvariantCulture)));
        }

        _paintDelegate ??= PaintSurface;
        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Width = 560f,
            Height = 400f,
            PaintVersion = _paintVersion,
            ClipToBounds = true,
            OnContentBoxChanged = OnSurfaceBoxChanged,
            Style = "width: 100%; height: 400px;",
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

        // Cluster summary rows (active grouping or health breakdown in Galaxy mode)
        string summaryMode = mode == "galaxy" ? "health" : mode;
        string[] clusterLabels = GetClusterLabels(summaryMode);
        double grandArr = Math.Max(1.0, customers.Sum(c => c.ArrUsd));
        var clusterRows = new NodeList(3);
        for (int ci = 0; ci < 3; ci++)
        {
            int capturedIdx = ci;
            string label = clusterLabels[ci];
            double cArr = 0;
            int cCount = 0;
            int cRisk = 0;
            for (int i = 0; i < customers.Count; i++)
            {
                if (GetClusterBucket(customers[i], i, summaryMode) != ci) continue;
                cArr += customers[i].ArrUsd;
                cCount++;
                if (string.Equals(customers[i].HealthBand, "At Risk", StringComparison.Ordinal)) cRisk++;
            }
            bool isFocused = string.Equals(focusedCluster, label, StringComparison.Ordinal);
            Color dotCol = summaryMode == "health"
                ? (ci == 0 ? ArcThemeManager.Tokens.Success : (ci == 1 ? ArcThemeManager.Tokens.Warning : ArcThemeManager.Tokens.Danger))
                : BlockParts.SeriesColor(ci);

            var rowBtn = new UIButton
            {
                Key = "cl-" + summaryMode + "-" + label,
                Class = BlockParts.Cn(
                    "w-full min-w-0 flex flex-col gap-1.5 rounded-control border px-3 py-2 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring transition-colors",
                    isFocused ? "border-accent bg-accent-subtle/40" : "border-border-subtle bg-surface hover:bg-surface-muted"),
                OnClick = _ =>
                {
                    if (mode == "galaxy") SetGroupMode(summaryMode);
                    FlyToCluster(label, capturedIdx);
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 w-full min-w-0",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2 min-w-0",
                                Children =
                                [
                                    new Div { Class = "size-2 rounded-pill shrink-0", Style = "background-color: " + Oklch.ToCssHex(dotCol) + ";" },
                                    new UIText(label) { Class = "text-xs font-semibold text-foreground truncate" },
                                ],
                            },
                            new UIText(BlockParts.FormatCompact(cArr)) { Class = "text-xs font-semibold text-foreground tabular-nums shrink-0" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 text-[11px] text-muted tabular-nums w-full",
                        Children =
                        [
                            new UIText(string.Format(CultureInfo.InvariantCulture, "{0:N0} accts", cCount)),
                            new UIText(string.Format(CultureInfo.InvariantCulture, "{0:0}% ARR · {1} risk", (cArr / grandArr) * 100.0, cRisk)),
                        ],
                    },
                    BlockParts.ProgressBar(cArr / grandArr, isFocused ? "bg-accent" : "bg-foreground/70", "h-1"),
                ],
            };
            rowBtn.Attributes["type"] = "button";
            rowBtn.Attributes["aria-pressed"] = isFocused ? "true" : "false";
            clusterRows.Add(rowBtn);
        }

        // Top accounts list in current focus
        var topList = filtered.OrderByDescending(c => c.ArrUsd).Take(5).ToArray();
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
                    "arc-analytics-surface flex items-center justify-between gap-2 rounded-control border px-3 py-1.5 cursor-pointer min-w-0",
                    active ? "border-accent bg-accent-subtle/35" : "border-border-subtle bg-surface hover:bg-surface-muted"),
                OnClick = _ => SelectCustomer(cid),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 min-w-0",
                        Children =
                        [
                            new Div { Class = BlockParts.Cn("size-2 shrink-0 rounded-pill", BlockParts.ToneDotClass(tone)) },
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Children =
                                [
                                    new UIText(c.Name) { Class = "text-xs font-semibold text-foreground truncate" },
                                    new UIText(string.Format(CultureInfo.InvariantCulture, "{0} · {1} seats", c.Tier, c.Seats)) { Class = "text-[10px] text-muted truncate" },
                                ],
                            },
                        ],
                    },
                    new UIText(BlockParts.FormatCurrency(c.ArrUsd)) { Class = "text-xs font-semibold text-foreground tabular-nums shrink-0" },
                ],
            });
        }

        var canvasCol = new NodeList
        {
            stage,
            new Div
            {
                Class = "flex items-center gap-2.5 pt-2.5 flex-wrap",
                Children =
                [
                    new UIText(string.Format(CultureInfo.InvariantCulture, "Zoom {0:0.0}×", zoom)) { Class = "text-xs font-medium text-secondary w-18 shrink-0 tabular-nums" },
                    new Div
                    {
                        Class = "flex-1 min-w-[120px]",
                        Children = [new Slider { Min = 70, Max = 200, Step = 5, Value = Math.Round(zoom * 100), ValueChanged = v => _zoom.Value = v / 100.0 }],
                    },
                    BlockParts.PillButton("Fit all", false, ResetView),
                ],
            },
        };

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
                                BlockParts.KpiTile("In-view ARR", BlockParts.FormatCompact(totalArr), string.Format(CultureInfo.InvariantCulture, "{0:N0} accounts", filtered.Count), true),
                                BlockParts.KpiTile("Active seats", totalSeats.ToString("N0", CultureInfo.InvariantCulture), string.Format(CultureInfo.InvariantCulture, "{0:N0} at-risk accts", atRiskCount), atRiskCount == 0 ? true : null),
                                BlockParts.KpiTile("Selected account", selected?.Name ?? "None", selected is not null ? BlockParts.FormatCurrency(selected.ArrUsd) + " · " + selected.HealthBand : "—", selected?.HealthBand == "Healthy"),
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col lg:flex-row lg:items-start gap-4",
                            Children =
                            [
                                new Div { Class = "flex w-full lg:flex-1 flex-col rounded-panel border border-border bg-surface-raised p-4 min-w-0", Children = canvasCol },
                                new Div
                                {
                                    Class = "flex flex-col gap-3 w-full lg:w-[292px] shrink-0 min-w-0",
                                    Children =
                                    [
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
                                                        new UIText(summaryMode == "tier" ? "Plan clusters" : (summaryMode == "region" ? "Region clusters" : "Health clusters"))
                                                        {
                                                            Class = "text-xs font-semibold text-foreground",
                                                        },
                                                        new UIText("Click to fly in") { Class = "text-[11px] text-muted" },
                                                    ],
                                                },
                                                new Div { Class = "flex flex-col gap-1.5", Children = clusterRows },
                                            ],
                                        },
                                        new Div
                                        {
                                            Class = "flex flex-col gap-2 rounded-panel border border-border bg-surface-raised p-3.5",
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
            float hitR = MathF.Max(6f, _dots[i].Radius + 4f);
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
            if (!_dragMoved && (MathF.Abs(pt.X - _pointerDownPos.X) > 3f || MathF.Abs(pt.Y - _pointerDownPos.Y) > 3f))
            {
                _dragMoved = true;
            }
            if (_dragMoved)
            {
                _panX = Math.Clamp(_panX + (pt.X - _lastPointer.X), -220f, 220f);
                _panY = Math.Clamp(_panY + (pt.Y - _lastPointer.Y), -140f, 140f);
                _targetPanX = _panX;
                _targetPanY = _panY;
                InvalidateSurface();
            }
            _lastPointer = pt;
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
        if (!_dragging) return;
        _dragging = false;
        if (!_dragMoved && HitTestDot(ToLocal(e)) is { } hitId)
        {
            SelectCustomer(hitId);
        }
    }

    private void RecomputeTargets(bool animate, bool triggerLoop = true)
    {
        var bounds = _lastBounds;
        if (bounds.Width <= 4f || bounds.Height <= 4f) return;

        float cx = bounds.Left + bounds.Width * 0.5f;
        float cy = bounds.Top + bounds.Height * 0.5f;
        float baseR = MathF.Min(bounds.Width, bounds.Height) * 0.43f * _currentZoom;
        string mode = _groupMode.Peek();
        string focus = _focusBand.Peek();
        string selId = _selectedId.Peek();
        double maxArr = Math.Max(1.0, _lastMaxArr);
        bool dense = _lastCustomers.Count > 60;

        for (int i = 0; i < _dots.Length && i < _lastCustomers.Count; i++)
        {
            var c = _lastCustomers[i];
            var target = ComputeDotPosition(c, i, mode, bounds, cx, cy, baseR, dense);
            bool inFocus = focus == "All" || string.Equals(c.HealthBand, focus, StringComparison.Ordinal);
            bool isSel = string.Equals(c.Id, selId, StringComparison.Ordinal);

            ref var d = ref _dots[i];
            d.TargetX = target.X;
            d.TargetY = target.Y;
            float norm = (float)Math.Sqrt(Math.Clamp(c.ArrUsd / maxArr, 0.0, 1.0));
            d.Radius = dense ? (1.7f + norm * 7.8f) : (4.5f + norm * 11.5f);
            d.TargetAlpha = inFocus ? (isSel ? 1.0f : (dense ? (0.48f + norm * 0.48f) : 0.85f)) : 0.10f;
            d.RegionIndex = RegionIndexFor(c, i);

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
        if (MathF.Abs(_targetPanX - _panX) > 0.3f || MathF.Abs(_targetPanY - _panY) > 0.3f) return true;
        for (int i = 0; i < _dots.Length; i++)
        {
            ref var d = ref _dots[i];
            if (MathF.Abs(d.TargetX - d.X) > 0.3f || MathF.Abs(d.TargetY - d.Y) > 0.3f
                || MathF.Abs(d.Vx) > 0.5f || MathF.Abs(d.Vy) > 0.5f
                || MathF.Abs(d.TargetAlpha - d.Alpha) > 0.012f)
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
        const float omega = 15.0f;
        const float zeta = 0.90f;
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
            else moving = true;
            RecomputeTargets(animate: true, triggerLoop: false);
        }

        if (MathF.Abs(_targetPanX - _panX) > 0.3f)
        {
            _panX += (_targetPanX - _panX) * MathF.Min(1f, dt * 12f);
            moving = true;
        }
        else _panX = _targetPanX;

        if (MathF.Abs(_targetPanY - _panY) > 0.3f)
        {
            _panY += (_targetPanY - _panY) * MathF.Min(1f, dt * 12f);
            moving = true;
        }
        else _panY = _targetPanY;

        for (int i = 0; i < _dots.Length; i++)
        {
            ref var d = ref _dots[i];
            float dx = d.X - d.TargetX;
            float dy = d.Y - d.TargetY;
            if (MathF.Abs(dx) > 0.25f || MathF.Abs(dy) > 0.25f || MathF.Abs(d.Vx) > 0.45f || MathF.Abs(d.Vy) > 0.45f)
            {
                float dotOmega = omega + (i % 7) * 0.45f;
                float ax = -(dotOmega * dotOmega) * dx - (2f * zeta * dotOmega) * d.Vx;
                float ay = -(dotOmega * dotOmega) * dy - (2f * zeta * dotOmega) * d.Vy;
                d.Vx += ax * dt;
                d.Vy += ay * dt;
                d.X += d.Vx * dt;
                d.Y += d.Vy * dt;
                if (MathF.Abs(d.X - d.TargetX) <= 0.25f && MathF.Abs(d.Y - d.TargetY) <= 0.25f
                    && MathF.Abs(d.Vx) <= 0.45f && MathF.Abs(d.Vy) <= 0.45f)
                {
                    d.X = d.TargetX;
                    d.Y = d.TargetY;
                    d.Vx = 0f;
                    d.Vy = 0f;
                }
                else moving = true;
            }

            float da = d.TargetAlpha - d.Alpha;
            if (MathF.Abs(da) > 0.01f)
            {
                d.Alpha += da * MathF.Min(1f, dt * 13f);
                moving = true;
            }
            else d.Alpha = d.TargetAlpha;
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
        var te = ctx.TextEngine;
        var tokens = ArcThemeManager.PeekTokens();
        string mode = _groupMode.Peek();
        string selId = _selectedId.Peek();

        // Deep subtle nebula stage background
        dc.FillRoundRect(new RoundRect(bounds, 12f), ArcColor.WithOpacity(tokens.SurfaceMuted, 0.58));
        float cx = bounds.Left + bounds.Width * 0.5f + _panX;
        float cy = bounds.Top + bounds.Height * 0.5f + _panY;
        float baseR = MathF.Min(bounds.Width, bounds.Height) * 0.43f * _currentZoom;

        if (mode == "galaxy")
        {
            // Soft galactic core glow + 3 crisp concentric orbit guide rings (independent VectorPaths!)
            dc.FillCircle(new Point(cx, cy), baseR * 0.55f, ArcColor.WithOpacity(tokens.Accent, 0.055));
            dc.FillCircle(new Point(cx, cy), baseR * 0.22f, ArcColor.WithOpacity(tokens.Success, 0.06));
            for (int r = 1; r <= 3; r++)
            {
                float rad = baseR * (r / 3f);
                // Orbit rings share the galaxy's 0.84 vertical flattening so stars sit on them
                var ringBuilder = new PathBuilder();
                ringBuilder.AddEllipse(new Rect(cx - rad, cy - rad * 0.84f, rad * 2f, rad * 1.68f));
                dc.StrokePath(ringBuilder.ToPath(), ArcColor.WithOpacity(tokens.BorderStrong, 0.45), new Stroke(1f));
            }

            // Subtle axis crosshairs + tier ring labels
            dc.DrawLine(new Point(cx - baseR * 1.06f, cy), new Point(cx + baseR * 1.06f, cy), ArcColor.WithOpacity(tokens.Border, 0.32), new Stroke(0.75f));
            dc.DrawLine(new Point(cx, cy - baseR * 0.92f), new Point(cx, cy + baseR * 0.92f), ArcColor.WithOpacity(tokens.Border, 0.32), new Stroke(0.75f));
            // Orbit label chips are painted after the stars (see below) so they never get buried.
        }
        else
        {
            string[] names = GetClusterLabels(mode);
            double[] arrTotals = new double[3];
            int[] counts = new int[3];
            for (int i = 0; i < _lastCustomers.Count; i++)
            {
                int b = GetClusterBucket(_lastCustomers[i], i, mode);
                arrTotals[b] += _lastCustomers[i].ArrUsd;
                counts[b]++;
            }

            for (int c = 0; c < 3; c++)
            {
                float clusterX = bounds.Left + bounds.Width * 0.5f + ClusterOffsetX(bounds, c) * _currentZoom + _panX;
                float haloR = MathF.Min(bounds.Width * 0.145f, bounds.Height * 0.34f) * _currentZoom;
                Color ringTint = mode == "health"
                    ? (c == 0 ? tokens.Success : (c == 1 ? tokens.Warning : tokens.Danger))
                    : BlockParts.SeriesColor(c);

                dc.FillCircle(new Point(clusterX, cy), haloR, ArcColor.WithOpacity(ringTint, 0.08));
                ShowpieceCanvasText.StrokeCircle(dc, new Point(clusterX, cy), haloR, ArcColor.WithOpacity(ringTint, 0.42), 1.15f);

                _text.Draw(dc, te, names[c], new Point(clusterX, cy - haloR - 14f), tokens.Foreground, 11f, FontWeight.SemiBold, alignX: 0.5f, alignY: 0.5f);
                _text.Draw(
                    dc, te,
                    string.Format(CultureInfo.InvariantCulture, "{0} · {1:N0} accts", BlockParts.FormatCompact(arrTotals[c]), counts[c]),
                    new Point(clusterX, cy + haloR + 13f),
                    tokens.TextSecondary, 9.5f, FontWeight.Normal, tabular: true, alignX: 0.5f, alignY: 0.5f);
            }
        }

        // Draw all accounts (smaller stars first, flagship & hovered/selected last so they stay crisp on top)
        Point? tipAnchor = null;
        GalaxyCustomer? tipCustomer = null;
        Color tipColor = tokens.Accent;

        int selIndex = -1;
        int hovIndex = -1;

        for (int i = 0; i < _dots.Length && i < _lastCustomers.Count; i++)
        {
            var c = _lastCustomers[i];
            if (string.Equals(c.Id, selId, StringComparison.Ordinal)) { selIndex = i; continue; }
            if (string.Equals(c.Id, _hoveredId, StringComparison.Ordinal)) { hovIndex = i; continue; }

            ref var d = ref _dots[i];
            var pos = new Point(d.X + _panX, d.Y + _panY);
            Color dotCol = DotColor(c, tokens);
            dc.FillCircle(pos, d.Radius, ArcColor.WithOpacity(dotCol, d.Alpha));
        }

        // Paint selected & hovered stars on top with crisp halo & independent selection ring
        if (selIndex >= 0 && selIndex != hovIndex)
        {
            DrawHighlightedDot(dc, selIndex, isSelected: true, tokens, out var p, out var col);
            if (hovIndex < 0) { tipAnchor = p; tipCustomer = _lastCustomers[selIndex]; tipColor = col; }
        }
        if (hovIndex >= 0)
        {
            DrawHighlightedDot(dc, hovIndex, isSelected: hovIndex == selIndex, tokens, out var p, out var col);
            tipAnchor = p;
            tipCustomer = _lastCustomers[hovIndex];
            tipColor = col;
        }

        if (mode == "galaxy")
        {
            DrawLabelChip(dc, te, "Enterprise core", new Point(cx, cy - baseR * 0.34f * 0.84f), tokens);
            DrawLabelChip(dc, te, "Mid-Market orbit", new Point(cx, cy - baseR * 0.67f * 0.84f), tokens);
            DrawLabelChip(dc, te, "Growth frontier", new Point(cx, cy - baseR * 0.84f - 4f), tokens);
        }

        if (tipAnchor is { } anchor && tipCustomer is not null)
        {
            _text.DrawTooltipCard(
                dc,
                te,
                bounds,
                anchor,
                tipCustomer.Name,
                string.Format(CultureInfo.InvariantCulture, "{0} ARR · {1} · {2} seats", BlockParts.FormatCurrency(tipCustomer.ArrUsd), tipCustomer.Tier, tipCustomer.Seats),
                tipColor,
                tokens,
                tipCustomer.HealthBand);
        }

        // Bottom-left account count caption
        _text.DrawHintPill(
            dc, te, bounds,
            string.Format(CultureInfo.InvariantCulture, "{0:N0} accounts · Drag to pan · Click any star", _lastCustomers.Count),
            tokens);
    }

    private void DrawHighlightedDot(DrawingContext dc, int idx, bool isSelected, ArcDesignTokens tokens, out Point pos, out Color dotCol)
    {
        var c = _lastCustomers[idx];
        ref var d = ref _dots[idx];
        pos = new Point(d.X + _panX, d.Y + _panY);
        dotCol = DotColor(c, tokens);
        dc.FillCircle(pos, d.Radius + 7f, ArcColor.WithOpacity(dotCol, isSelected ? 0.28 : 0.20));
        dc.FillCircle(pos, MathF.Max(4f, d.Radius), ArcColor.WithOpacity(dotCol, 1.0));
        ShowpieceCanvasText.StrokeCircle(dc, pos, MathF.Max(4f, d.Radius) + 2.5f, isSelected ? tokens.Foreground : dotCol, isSelected ? 1.8f : 1.4f);
    }

    private static Color DotColor(GalaxyCustomer c, ArcDesignTokens tokens) => c.HealthBand switch
    {
        "Healthy" => tokens.Success,
        "Watch" => tokens.Warning,
        _ => tokens.Danger,
    };

    private void InvalidateSurface()
    {
        _paintVersion++;
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private static string[] GetClusterLabels(string mode) => mode switch
    {
        "health" => ["Healthy", "Watch", "At Risk"],
        "region" => RegionNames,
        _ => ["Enterprise", "Mid-Market", "Growth"],
    };

    private static int RegionIndexFor(GalaxyCustomer c, int idx)
    {
        int hash = Math.Abs(StringComparer.Ordinal.GetHashCode(c.Id)) + idx;
        return hash % 3;
    }

    private static int GetClusterBucket(GalaxyCustomer c, int idx, string mode) => mode switch
    {
        "health" => c.HealthBand == "Healthy" ? 0 : (c.HealthBand == "Watch" ? 1 : 2),
        "region" => RegionIndexFor(c, idx),
        _ => c.Tier == "Enterprise" ? 0 : (c.Tier == "Mid-Market" ? 1 : 2),
    };

    /// <summary>Horizontal offset of cluster <paramref name="bucket"/> from the stage center at 1× zoom.</summary>
    private static float ClusterOffsetX(Rect bounds, int bucket) => bounds.Width * (0.19f + bucket * 0.31f) - bounds.Width * 0.5f;

    /// <summary>Small orbit label on a surface chip so it stays readable above dense star fields.</summary>
    private void DrawLabelChip(DrawingContext dc, TextEngine? te, string text, Point center, ArcDesignTokens tokens)
    {
        var layout = _text.Get(te, text, 9.5f, FontWeight.Medium);
        if (layout is null) return;
        var chip = new Rect(center.X - layout.Width * 0.5f - 7f, center.Y - layout.Height * 0.5f - 3f, layout.Width + 14f, layout.Height + 6f);
        dc.FillRoundRect(new RoundRect(chip, chip.Height * 0.5f), ArcColor.WithOpacity(tokens.Surface, 0.92));
        dc.StrokeRoundRect(new RoundRect(chip, chip.Height * 0.5f), ArcColor.WithOpacity(tokens.Border, 0.75), new Stroke(1f));
        layout.Paint(dc, new Point(chip.Left + 7f, chip.Top + 3f), new Paint(tokens.TextSecondary));
    }

    private static Point ComputeDotPosition(GalaxyCustomer c, int idx, string mode, Rect bounds, float cx, float cy, float baseR, bool dense)
    {
        if (mode == "galaxy")
        {
            // 3-arm logarithmic spiral twist for dense galaxy book
            float r = (float)(c.Radius * baseR);
            float spiralTwist = dense ? (float)c.Radius * 1.15f : 0f;
            float a = (float)c.AngleRad + spiralTwist;
            return new Point(cx + MathF.Cos(a) * r, cy + MathF.Sin(a) * r * 0.84f);
        }

        // Clusters spread apart and grow with camera zoom so flying in never overlaps neighbours
        float zoom = baseR / MathF.Max(1f, MathF.Min(bounds.Width, bounds.Height) * 0.43f);
        int bucket = GetClusterBucket(c, idx, mode);
        float clusterX = cx + ClusterOffsetX(bounds, bucket) * zoom;
        float maxClusterR = MathF.Min(bounds.Width * 0.125f, bounds.Height * 0.30f) * zoom;

        // Golden-angle Vogel spiral packing inside each cluster (high-ARR flagship accounts near center!)
        float angle = idx * 2.3999632f;
        float rankFrac = dense ? MathF.Sqrt(((idx * 37) % 311) / 311f) : (0.28f + (idx % 5) * 0.16f);
        float dist = MathF.Max(5f, rankFrac * maxClusterR);
        return new Point(clusterX + MathF.Cos(angle) * dist, cy + MathF.Sin(angle) * dist);
    }

    private static GalaxyCustomer[] BuildDefaultGalaxyBook()
    {
        var list = new List<GalaxyCustomer>(480)
        {
            // 15 flagship named accounts
            new("c1", "Helios Robotics", "Enterprise", "Healthy", 310_000, 420, 0.28, 0.24),
            new("c2", "Meridian Health", "Enterprise", "Healthy", 268_000, 360, 1.38, 0.30),
            new("c3", "Northwind Logistics", "Enterprise", "Watch", 184_000, 200, 2.48, 0.44),
            new("c4", "Vanguard Retail", "Enterprise", "Healthy", 242_000, 310, 3.55, 0.28),
            new("c5", "Cobalt Systems", "Enterprise", "At Risk", 156_000, 180, 4.75, 0.68),
            new("c6", "Apex Cloud", "Enterprise", "Healthy", 218_000, 275, 5.65, 0.35),
            new("c7", "Kestrel Bio", "Mid-Market", "Healthy", 112_000, 140, 0.92, 0.52),
            new("c8", "Solstice Media", "Mid-Market", "Watch", 94_000, 118, 2.04, 0.59),
            new("c9", "Cinder Studio", "Mid-Market", "Healthy", 86_000, 102, 3.12, 0.48),
            new("c10", "Harbor Freight Co", "Mid-Market", "At Risk", 78_000, 92, 4.22, 0.78),
            new("c11", "Bluebird Labs", "Growth", "Healthy", 52_000, 68, 5.15, 0.66),
            new("c12", "Quarry AI", "Growth", "Watch", 46_000, 54, 1.15, 0.80),
            new("c13", "Driftwood Digital", "Growth", "At Risk", 38_000, 42, 2.82, 0.87),
            new("c14", "Lumen Analytics", "Growth", "Healthy", 64_000, 82, 3.94, 0.62),
            new("c15", "Redwood Finance", "Mid-Market", "Healthy", 128_000, 158, 5.92, 0.42),
        };

        string[] prefixes = ["Nova", "Stratos", "Aether", "Vertex", "Pulse", "Orbit", "Lumina", "Kinetix", "Boreal", "Calypso", "Sierra", "Vector", "Prism", "Halcyon", "Cobalt", "Nimbus", "Alder", "Summit"];
        string[] suffixes = ["Labs", "Systems", "Cloud", "Health", "Data", "Pay", "AI", "Works", "Commerce", "Grid", "Studio", "Bio"];

        // Deterministic PRNG for 465 additional realistic starfield accounts (480 total — lush galaxy, ultra-fast 60fps!)
        uint seed = 0x5EED_4A1C;
        double NextUnit()
        {
            seed = seed * 1664525u + 1013904223u;
            return (seed >> 8) / (double)(1 << 24);
        }

        for (int i = 16; i <= 480; i++)
        {
            int arm = i % 3;
            double u = NextUnit();
            double tierRoll = NextUnit();
            string tier = tierRoll < 0.14 ? "Enterprise" : (tierRoll < 0.46 ? "Mid-Market" : "Growth");

            double baseArr = tier switch
            {
                "Enterprise" => 95_000 + Math.Pow(NextUnit(), 2.2) * 160_000,
                "Mid-Market" => 28_000 + Math.Pow(NextUnit(), 1.8) * 72_000,
                _ => 4_800 + Math.Pow(NextUnit(), 1.6) * 28_000,
            };
            double arr = Math.Round(baseArr / 200.0) * 200.0;
            int seats = Math.Max(4, (int)Math.Round(arr / (tier == "Enterprise" ? 760.0 : 620.0)));

            double healthRoll = NextUnit();
            string health = healthRoll < 0.68 ? "Healthy" : (healthRoll < 0.87 ? "Watch" : "At Risk");

            double radiusBase = tier switch
            {
                "Enterprise" => 0.14 + u * 0.34,
                "Mid-Market" => 0.34 + u * 0.36,
                _ => 0.52 + u * 0.45,
            };
            if (health == "At Risk") radiusBase = Math.Min(0.96, radiusBase + 0.12);

            double armAngle = arm * (Math.Tau / 3.0) + radiusBase * 2.2 + (NextUnit() - 0.5) * 0.34;
            string name = prefixes[(i * 7 + arm) % prefixes.Length] + " " + suffixes[(i * 11) % suffixes.Length] + " " + (i % 9 + 1).ToString(CultureInfo.InvariantCulture);

            list.Add(new GalaxyCustomer("c" + i.ToString(CultureInfo.InvariantCulture), name, tier, health, arr, seats, armAngle, radiusBase));
        }

        return list.ToArray();
    }

    private static readonly GalaxyCustomer[] DefaultCustomers = BuildDefaultGalaxyBook();
}
