using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.AdvancedCharts;

/// <summary>
/// Official Arc hierarchical multi-ring radial <see cref="SunburstChart"/>:
/// exact angular partition tree, OKLab parent-to-child tint ramp, parallel-gapped rounded annular sectors,
/// auto-oriented Tangent/Radial labels hidden cleanly when narrow, hover ancestor-trail spotlighting,
/// click-to-drill-down smooth angular+radial spring zoom on a shared <see cref="SunburstSpringArray"/>,
/// interactive breadcrumb trail, center zoom-out ring + rolling digits odometer, floating 3-row tooltip,
/// full keyboard navigation, and Reduced/Off motion compliance — rendered natively on AwAUI's
/// <see cref="DrawingSurface"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class SunburstChart : Component
{
    private const double MinRing = 120.0;
    private const double TapSlop = 10.0;
    private const double TooltipGap = 14.0;

    /// <summary>Result of polar hit testing against the live ring layout.</summary>
    public readonly record struct SunburstHitTarget(string? NodeId, bool IsBranch, bool IsCenter)
    {
        public bool IsNone => NodeId is null && !IsCenter;
    }

    // Discrete zoom focus state (only mutates on actual drill-down / zoom-out or controlled FocusedId change)
    private State<string?> _focusedId = new((string?)null);
    private readonly Ref<Element> _surfaceRef = new();
    private readonly SunburstRenderer _renderer = new();
    private readonly SunburstSpringArray _springs = new();
    private readonly SunburstRollingDigits _rollingDigits = new();
    private readonly List<SunburstEntry> _trail = new();
    private readonly List<SunburstTooltipRow> _tooltipRows = new();
    private readonly List<string> _tooltipLines = new();

    // Zero-DOM-rebuild animation & interaction fields
    private SunburstEaseTween _dim = new(0.0);
    private SunburstEaseTween _labelFade = new(1.0);
    private SunburstEaseTween _revealFade = new(1.0);
    private SunburstEaseTween _tooltipPresence = new(0.0);
    private SunburstPointSpring _tooltipPosition;
    private bool _tooltipOpen;
    private Size _tooltipSize;
    private bool _showTip = true;
    private SunburstEntry? _tipNode;

    private SunburstTree _tree = SunburstTree.Build(new SunburstNode("__root", "All", 0.0));
    private SunburstEntry _center;
    private double[] _target = [];
    private Rect _surfaceBox = new(0f, 0f, 340f, 340f);
    private TextEngine? _lastTextEngine;

    // Hover, keyboard, and press tracking (plain fields — ZERO State<T> mutations on hover/key navigation)
    private SunburstEntry? _active;
    private Point? _pointerAt;
    private string? _reading;
    private bool _centerHover;
    private bool _isStageFocused;
    private bool _keyboardFocus;
    private (SunburstEntry? Node, bool Center)? _pressed;
    private Point _pressedAt;

    // Lifecycle & prop change detection
    private bool _hasInitialTree;
    private bool _defaultFocusApplied;
    private string? _lastPropFocusedId;
    private int _lastDataFingerprint;
    private int _lastThemeFingerprint;
    private int _lastDepth = -1;
    private double _lastHoleRatio = double.NaN;
    private double _lastSegmentGap = double.NaN;
    private double _lastSegmentCorner = double.NaN;
    private int _buildCount;

    // UIClock-driven animation loop
    private IDisposable? _loopTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private Action<Rect, float>? _boxChangedDelegate;

    public SunburstChart()
    {
        _center = _tree.Root;
        _springs.Settled += OnSpringsSettled;
    }

    // ---- public API (100% backwards-compatible + full official TKCode.Arc API) ---------------------------------

    /// <summary>Optional visible title rendered above the chart.</summary>
    public string? Title { get; set; }

    /// <summary>Optional subtitle/description rendered below <see cref="Title"/>.</summary>
    public string? Description { get; set; }

    /// <summary>Optional unit label (retained for backwards compatibility).</summary>
    public string? Unit { get; set; }

    /// <summary>Accessible chart name and default root breadcrumb label when <see cref="Root"/> is not set.</summary>
    public string? Label { get; set; }

    /// <summary>Fallback root breadcrumb label when <see cref="Root"/> and <see cref="Label"/> are not set (default "All teams").</summary>
    public string RootLabel { get; set; } = "All teams";

    /// <summary>The whole hierarchy; its label names the first breadcrumb. Wins over <see cref="Items"/>.</summary>
    public new SunburstNode? Root { get; set; }

    /// <summary>Top-level hierarchy nodes used when <see cref="Root"/> is not set.</summary>
    public IReadOnlyList<SunburstNode> Items { get; set; } = Array.Empty<SunburstNode>();

    /// <summary>How many concentric rings are visible at once (at least 1, default 3).</summary>
    public int Depth { get; set; } = 3;

    /// <summary>Largest ring diameter in logical pixels (default 340).</summary>
    public float Size { get; set; } = 340f;

    /// <summary>Controlled id of the node at the centre (null means root; leaf resolves to parent; unknown resolves to root).</summary>
    public string? FocusedId { get; set; }

    /// <summary>Initial focused node id for uncontrolled usage.</summary>
    public string? DefaultFocusedId { get; set; }

    /// <summary>Whether the synchronized legend of the centre's children is shown (default true). Overridden by <see cref="IsLegendVisible"/>.</summary>
    public bool ShowLegend { get; set; } = true;

    /// <summary>Official Arc alias for <see cref="ShowLegend"/>.</summary>
    public bool? IsLegendVisible { get; set; }

    /// <summary>Shows the floating 3-row tooltip when hovering or focusing segments (default true).</summary>
    public bool ShowTooltip { get; set; } = true;

    /// <summary>Message shown inside an empty ring when the total is zero (default "No data yet").</summary>
    public string EmptyLabel { get; set; } = "No data yet";

    /// <summary>Formats values in the centre, legend, tooltip, and accessible reading (legacy name).</summary>
    public Func<double, string>? FormatValue { get; set; }

    /// <summary>Official Arc alias for <see cref="FormatValue"/>.</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>Size of the centre hole as a fraction of the ring radius (default 0.30).</summary>
    public double HoleRatio { get; set; } = 0.30;

    /// <summary>Pixel gap between neighbouring segments, both radially and along parallel radial walls (default 2).</summary>
    public double SegmentGap { get; set; } = 2.0;

    /// <summary>Corner fillet radius of each segment in pixels (default 3).</summary>
    public double SegmentCorner { get; set; } = 3.0;

    /// <summary>When true, omits the default card border/background/shadow so the chart embeds seamlessly.</summary>
    public bool Frameless { get; set; }

    /// <summary>Raised when a segment or legend item is clicked (legacy callback).</summary>
    public Action<SunburstNode>? OnNodeClick { get; set; }

    /// <summary>Raised when another node moves to the centre (official Arc signature).</summary>
    public Action<SunburstFocusedIdChangedEventArgs>? FocusedIdChanged { get; set; }

    /// <summary>Convenience callback raised when the centre changes: (focusedIdOrNull, centerNode).</summary>
    public Action<string?, SunburstNode>? OnFocusedIdChanged { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- public inspection & imperative API (for tests & programmatic control) ---------------------------------

    /// <summary>Number of times <see cref="Build"/> has executed (verifies zero per-frame DOM rebuilds).</summary>
    public int BuildCount => _buildCount;

    /// <summary>Id of the node currently at the centre, or null when at root.</summary>
    public string? CurrentFocusedId => ReferenceEquals(_center, _tree.Root) ? null : _center.Id;

    /// <summary>Resolved node currently at the centre (root node when at root).</summary>
    public SunburstNode CurrentCenterNode => _center.Node;

    /// <summary>Id of the currently hovered/keyboard-focused segment, or null.</summary>
    public string? ActiveNodeId => _active?.Id;

    /// <summary>Accessible reading of the active segment or current centre.</summary>
    public string Reading => _reading ?? $"{_center.Label}, {FormatAmount(_center.Value)}";

    /// <summary>Whether the floating tooltip is currently open.</summary>
    public bool IsTooltipOpen => _tooltipOpen;

    /// <summary>Current tooltip text lines for inspection.</summary>
    public IReadOnlyList<string> TooltipLines => _tooltipLines;

    /// <summary>Current animated tooltip opacity/presence [0..1].</summary>
    public double TooltipPresence => _tooltipPresence.Value;

    /// <summary>Current sibling dim progress [0..1].</summary>
    public double DimValue => _dim.Value;

    /// <summary>Current arc label fade opacity [0..1].</summary>
    public double LabelFadeValue => _labelFade.Value;

    /// <summary>Whether any spring, tween, or odometer roll is actively animating.</summary>
    public bool IsAnimating => _springs.IsAnimating
        || _dim.IsAnimating
        || _labelFade.IsAnimating
        || _revealFade.IsAnimating
        || _tooltipPresence.IsAnimating
        || _tooltipPosition.IsAnimating
        || _rollingDigits.IsAnimating;

    /// <summary>Centre of the ring in local surface coordinates.</summary>
    public Point CenterPoint => Frame().Center;

    /// <summary>Outer radius of the ring in local surface coordinates.</summary>
    public double RingRadius => Frame().Radius;

    /// <summary>Live 5-slot spring values for node <paramref name="id"/>: (T0, T1, R0, R1, Alpha).</summary>
    public (double T0, double T1, double R0, double R1, double Alpha) ValuesOf(string id)
    {
        if (!_tree.ById.TryGetValue(id, out var node))
        {
            return (0.0, 0.0, 0.0, 0.0, 0.0);
        }
        var v = _springs.Values;
        int at = node.Index * SunburstLayout.Slots;
        if (at + 4 >= v.Length)
        {
            return (0.0, 0.0, 0.0, 0.0, 0.0);
        }
        return (v[at], v[at + 1], v[at + 2], v[at + 3], v[at + 4]);
    }

    /// <summary>Computed label fit (<see cref="SunburstLabelFit"/>) for node <paramref name="id"/>.</summary>
    public SunburstLabelFit FitOf(string id)
        => _tree.ById.TryGetValue(id, out var node) ? node.Fit : SunburstLabelFit.None;

    /// <summary>Resolved OKLab fill color for node <paramref name="id"/>.</summary>
    public Color FillOf(string id)
        => _tree.ById.TryGetValue(id, out var node) ? node.Fill : default;

    /// <summary>Midpoint of node <paramref name="id"/>'s target arc in local surface coordinates.</summary>
    public Point PointOf(string id)
        => _tree.ById.TryGetValue(id, out var node) ? PointOfEntry(node) : CenterPoint;

    /// <summary>Performs polar hit testing at a local surface coordinate.</summary>
    public SunburstHitTarget HitTestLocal(Point localPoint)
    {
        var (node, isCenter) = HitTestEntry(localPoint);
        return new SunburstHitTarget(node?.Id, node?.IsBranch ?? false, isCenter);
    }

    /// <summary>Replays the official Arc first-view opening animation (arcs sweep clockwise from 12 o'clock while digits roll up).</summary>
    public void PlayReveal(bool animate = true)
    {
        if (_tree.Root.Value <= 0.0)
        {
            return;
        }
        var level = EffectiveMotionLevel;
        if (!animate || level == ArcMotionLevel.Off)
        {
            _springs.Jump(_target);
            _revealFade.Jump(1.0);
            _labelFade.Jump(1.0);
            _rollingDigits.JumpToRest();
            RefreshLabelFits();
            InvalidateSurfacePaint();
            return;
        }

        if (level == ArcMotionLevel.Reduced)
        {
            _springs.Jump(_target);
            RefreshLabelFits();
            _revealFade.Jump(0.0);
            _revealFade.AnimateTo(1.0, SunburstMotionSpecs.FastTweenSeconds);
            _labelFade.Jump(1.0);
            _rollingDigits.JumpToRest();
            EnsureLoop();
            InvalidateSurfacePaint();
            return;
        }

        double hole = EffectiveHoleRatio;
        int len = _tree.Nodes.Count * SunburstLayout.Slots;
        _springs.Reshape(len, (_, _, values, _) =>
        {
            for (int i = 0; i < _tree.Nodes.Count; i++)
            {
                int at = i * SunburstLayout.Slots;
                values[at] = 0.0;
                values[at + 1] = 0.0;
                values[at + 2] = hole;
                values[at + 3] = hole;
                values[at + 4] = 0.0;
            }
        });
        _revealFade.Jump(1.0);
        _labelFade.Jump(0.0);
        _rollingDigits.ArmInitialRoll();
        _springs.AnimateTo(_target, SunburstMotionSpecs.RevealSpring);
        EnsureLoop();
        InvalidateSurfacePaint();
    }

    /// <summary>Moves a node to the centre programmatically (or root when <paramref name="id"/> is null).</summary>
    public void ZoomTo(string? id, SunburstFocusChangeSource source = SunburstFocusChangeSource.Code)
    {
        string? normalized = string.IsNullOrEmpty(id) || string.Equals(id, _tree.Root.Id, StringComparison.Ordinal)
            ? null
            : id;
        var previous = _center;
        var next = ResolveCenter(normalized);
        string? resolvedTarget = ReferenceEquals(next, _tree.Root) ? null : next.Id;

        if (ReferenceEquals(previous, next) && string.Equals(_focusedId.Peek(), resolvedTarget, StringComparison.Ordinal))
        {
            return;
        }

        _center = next;
        RebuildTrail();
        SyncCenterValue(animate: EffectiveMotionLevel == ArcMotionLevel.Full);
        Relayout(animate: true);

        if (_active is { } active && !IsVisibleInLayout(active))
        {
            SetActiveEntry(null, null, tooltip: true, allowRepaint: false);
        }
        SyncTooltip();
        InvalidateSurfacePaint();

        if (!string.Equals(_focusedId.Peek(), resolvedTarget, StringComparison.Ordinal))
        {
            _focusedId.Value = resolvedTarget;
        }

        FocusedIdChanged?.Invoke(new SunburstFocusedIdChangedEventArgs(next.Id, previous.Id, next.Node, source));
        OnFocusedIdChanged?.Invoke(resolvedTarget, next.Node);
    }

    // ---- lifecycle & Build -------------------------------------------------------------------------------------

    private bool IsEmpty => _tree.Root.Value <= 0.0;
    private bool EffectiveLegendVisible => IsLegendVisible ?? ShowLegend;
    private float EffectiveSize => (float)Math.Clamp(double.IsFinite(Size) ? Size : 340.0, MinRing, 640.0);
    private int EffectiveDepth => Math.Max(1, Depth);
    private double EffectiveHoleRatio => Math.Clamp(double.IsFinite(HoleRatio) ? HoleRatio : 0.30, 0.12, 0.65);
    private double EffectiveSegmentGap => Math.Clamp(double.IsFinite(SegmentGap) ? SegmentGap : 2.0, 0.0, 12.0);
    private double EffectiveSegmentCorner => Math.Clamp(double.IsFinite(SegmentCorner) ? SegmentCorner : 3.0, 0.0, 16.0);
    private string EffectiveAccessibleName => !string.IsNullOrEmpty(Label) ? Label : (!string.IsNullOrEmpty(Title) ? Title : EffectiveRootLabel);
    private string EffectiveRootLabel => Root is { } r && !string.IsNullOrEmpty(r.Label)
        ? r.Label
        : (!string.IsNullOrEmpty(Label) ? Label : (string.IsNullOrEmpty(RootLabel) ? "All" : RootLabel));

    private ArcMotionLevel EffectiveMotionLevel => ArcThemeManager.Peek().MotionLevel;
    private bool CanAnimate => IsMounted && base.Root?.Clock is not null && EffectiveMotionLevel == ArcMotionLevel.Full;

    protected override void OnUnmount()
    {
        StopLoop();
        _active = null;
        _pointerAt = null;
        _centerHover = false;
        _isStageFocused = false;
        _keyboardFocus = false;
        _pressed = null;
    }

    protected override Node Build()
    {
        _buildCount++;
        var tokens = ArcThemeManager.Tokens;
        float dim = EffectiveSize;

        if (_surfaceBox.Width <= 1f || MathF.Abs(_surfaceBox.Width - dim) > 0.5f)
        {
            _surfaceBox = new Rect(0f, 0f, dim, dim);
        }

        // Apply controlled or default FocusedId before reading state
        if (!_defaultFocusApplied)
        {
            _defaultFocusApplied = true;
            if (FocusedId is not null)
            {
                _lastPropFocusedId = FocusedId;
                _focusedId = new(FocusedId);
            }
            else if (DefaultFocusedId is not null)
            {
                _focusedId = new(DefaultFocusedId);
            }
        }
        else if (!string.Equals(_lastPropFocusedId, FocusedId, StringComparison.Ordinal))
        {
            _lastPropFocusedId = FocusedId;
            string? propNext = string.IsNullOrEmpty(FocusedId) ? null : FocusedId;
            if (!string.Equals(_focusedId.Peek(), propNext, StringComparison.Ordinal))
            {
                var prevCenter = _center;
                _focusedId = new(propNext);
                if (_hasInitialTree)
                {
                    var nextCenter = ResolveCenter(propNext);
                    if (!ReferenceEquals(prevCenter, nextCenter))
                    {
                        _center = nextCenter;
                        RebuildTrail();
                        SyncCenterValue(animate: CanAnimate);
                        Relayout(animate: CanAnimate);
                        if (_active is { } act && !IsVisibleInLayout(act))
                        {
                            SetActiveEntry(null, null, tooltip: true, allowRepaint: false);
                        }
                        SyncTooltip();
                        FocusedIdChanged?.Invoke(new SunburstFocusedIdChangedEventArgs(
                            nextCenter.Id,
                            prevCenter.Id,
                            nextCenter.Node,
                            SunburstFocusChangeSource.Code));
                        OnFocusedIdChanged?.Invoke(
                            ReferenceEquals(nextCenter, _tree.Root) ? null : nextCenter.Id,
                            nextCenter.Node);
                    }
                }
            }
        }

        // Subscribe ONLY to discrete zoom focus changes (NEVER per-frame ticks or hover!)
        string? focusedId = _focusedId.Value;

        SyncTreeAndTheme(tokens, focusedId);

        _paintDelegate ??= PaintSurface;
        _boxChangedDelegate ??= OnSurfaceBoxChanged;

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Width = dim,
            Height = dim,
            ClipToBounds = false,
            TabIndex = IsEmpty ? null : 0,
            OnContentBoxChanged = _boxChangedDelegate,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", dim, dim),
            Class = "relative z-20 block shrink-0 select-none outline-none cursor-pointer",
            OnPointerMove = OnSurfacePointerMove,
            OnPointerLeave = OnSurfacePointerLeave,
            OnPointerDown = OnSurfacePointerDown,
            OnPointerUp = OnSurfacePointerUp,
            OnFocus = OnSurfaceFocus,
            OnBlur = OnSurfaceBlur,
            OnKeyDown = OnSurfaceKeyDown,
        };
        surface.Attributes["data-slot"] = "arc-sunburst-stage";
        surface.Attributes["role"] = "img";
        surface.Attributes["aria-roledescription"] = "sunburst chart";
        surface.Attributes["aria-label"] = EffectiveAccessibleName;

        var topChildren = new NodeList(3);

        if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description))
        {
            var header = new Div { Class = "flex flex-col gap-0.5" };
            if (!string.IsNullOrEmpty(Title))
            {
                header.Children.Add(new UIText(Title) { Class = "text-sm font-semibold text-foreground" });
            }
            if (!string.IsNullOrEmpty(Description))
            {
                header.Children.Add(new UIText(Description) { Class = "text-xs text-secondary" });
            }
            topChildren.Add(header);
        }

        if (!IsEmpty)
        {
            topChildren.Add(BuildBreadcrumb());
        }

        var bodyRow = new Div { Class = "flex flex-wrap items-center justify-center gap-6" };
        bodyRow.Children.Add(surface);

        if (EffectiveLegendVisible && !IsEmpty)
        {
            bodyRow.Children.Add(BuildLegend());
        }

        topChildren.Add(bodyRow);

        var rootDiv = new Div { Children = topChildren };
        rootDiv.Attributes["data-focused-id"] = CurrentFocusedId ?? string.Empty;
        rootDiv.Attributes["data-empty"] = IsEmpty ? "true" : "false";

        string defaultClasses = Frameless
            ? "flex w-full flex-col gap-3 text-foreground"
            : "flex w-full flex-col gap-3 rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground";

        return AdvChartParts.Style(rootDiv, "arc-sunburst-chart", defaultClasses, Class, Rest);
    }

    private Node BuildBreadcrumb()
    {
        var crumbs = new NodeList(_trail.Count * 2);
        for (int i = 0; i < _trail.Count; i++)
        {
            var entry = _trail[i];
            bool isRoot = i == 0;
            bool isCurrent = i == _trail.Count - 1;
            if (i > 0)
            {
                crumbs.Add(new Span("/") { Class = "text-xs text-muted select-none" });
            }

            if (isCurrent)
            {
                var currentSpan = new Span(entry.Label)
                {
                    Key = "crumb-cur-" + entry.Id,
                    Class = "rounded-pill bg-surface-muted px-2 py-0.5 text-xs font-medium text-foreground",
                };
                currentSpan.Attributes["aria-current"] = "location";
                currentSpan.Attributes["data-slot"] = "arc-sunburst-crumb-current";
                crumbs.Add(currentSpan);
            }
            else
            {
                string targetId = entry.Id;
                var btn = new UIButton(entry.Label)
                {
                    Key = "crumb-" + entry.Id,
                    Class = "rounded-pill border-0 bg-transparent px-2 py-0.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    OnClick = _ =>
                    {
                        SetActiveEntry(null, null, tooltip: true, allowRepaint: false);
                        ZoomTo(targetId, SunburstFocusChangeSource.Breadcrumb);
                    },
                };
                btn.Attributes["type"] = "button";
                btn.Attributes["data-slot"] = isRoot ? "arc-sunburst-reset" : "arc-sunburst-crumb";
                crumbs.Add(btn);
            }
        }

        var nav = new Div { Class = "flex flex-wrap items-center gap-1", Children = crumbs };
        nav.Attributes["role"] = "navigation";
        nav.Attributes["aria-label"] = string.IsNullOrEmpty(Label) ? "Path" : $"{Label} path";
        nav.Attributes["data-slot"] = "arc-sunburst-breadcrumb";
        return nav;
    }

    private Node BuildLegend()
    {
        var center = _center;
        var rows = new NodeList(center.Children.Count);

        for (int i = 0; i < center.Children.Count; i++)
        {
            var child = center.Children[i];
            if (child.Value <= 0.0)
            {
                continue;
            }

            var captured = child;
            double share = SunburstLayout.ShareOf(child, center);
            string formattedVal = FormatAmount(child.Value);
            string shareText = SunburstLayout.LegendShare(share);

            var btn = new UIButton
            {
                Key = "legend-" + child.Id,
                Class = AdvChartParts.Cn(
                    "flex h-[36px] w-full items-center justify-between gap-2.5 rounded-[8px] border-0 bg-transparent px-2 text-left transition-colors hover:bg-surface-muted/70 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    child.IsBranch ? "cursor-pointer" : "cursor-default"),
                OnPointerEnter = _ => SetActiveEntry(captured, null, tooltip: false),
                OnPointerLeave = _ =>
                {
                    if (ReferenceEquals(_active, captured))
                    {
                        SetActiveEntry(null, null, tooltip: true);
                    }
                },
                OnFocus = _ => SetActiveEntry(captured, null, tooltip: false),
                OnBlur = _ =>
                {
                    if (ReferenceEquals(_active, captured))
                    {
                        SetActiveEntry(null, null, tooltip: true);
                    }
                },
                OnClick = _ => InvokeLegendRow(captured),
                Children =
                [
                    new Div
                    {
                        Class = "flex min-w-0 items-center gap-2",
                        Children =
                        [
                            new Span
                            {
                                Class = "size-2.5 rounded-pill shrink-0",
                                Style = "background-color: " + AdvChartParts.CssColor(child.Fill) + ";",
                            },
                            new UIText(child.Label)
                            {
                                Class = "truncate text-[13px] text-foreground",
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex shrink-0 items-center gap-2.5 tabular-nums",
                        Children =
                        [
                            new UIText(formattedVal)
                            {
                                Class = "text-[13px] text-secondary",
                            },
                            new UIText(shareText)
                            {
                                Class = "w-[44px] text-right text-xs text-muted",
                            },
                        ],
                    },
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-sunburst-legend-item";
            btn.Attributes["data-node-id"] = child.Id;
            btn.Attributes["aria-label"] = $"{child.Label}, {formattedVal}, {SunburstLayout.Percent(share, 1)}";
            rows.Add(btn);
        }

        var container = new Div
        {
            Class = "flex min-w-[200px] max-w-[300px] flex-1 flex-col gap-0.5",
            Children = rows,
        };
        container.Attributes["data-slot"] = "arc-sunburst-legend";
        return container;
    }

    private void InvokeLegendRow(SunburstEntry entry)
    {
        OnNodeClick?.Invoke(entry.Node);
        if (entry.IsBranch)
        {
            SetActiveEntry(null, null, tooltip: true, allowRepaint: false);
            ZoomTo(entry.Id, SunburstFocusChangeSource.Legend);
        }
        else
        {
            SetActiveEntry(entry, null, tooltip: true);
        }
    }

    // ---- tree & theme synchronization --------------------------------------------------------------------------

    private void SyncTreeAndTheme(ArcDesignTokens tokens, string? focusedId)
    {
        int dataFp = ComputeDataFingerprint();
        int themeFp = HashCode.Combine(
            tokens.IsDark,
            tokens.Surface,
            tokens.Foreground,
            tokens.Series1,
            tokens.Series2,
            tokens.Series3,
            tokens.Series4,
            tokens.TypeXS);

        bool dataChanged = !_hasInitialTree || _lastDataFingerprint != dataFp;
        bool themeChanged = !_hasInitialTree || _lastThemeFingerprint != themeFp;
        int depth = EffectiveDepth;
        double hole = EffectiveHoleRatio;
        double gap = EffectiveSegmentGap;
        double corner = EffectiveSegmentCorner;
        bool depthChanged = _hasInitialTree && _lastDepth != depth;
        bool holeChanged = _hasInitialTree && Math.Abs(_lastHoleRatio - hole) > 1e-6;
        bool shapeChanged = _hasInitialTree && (Math.Abs(_lastSegmentGap - gap) > 1e-6 || Math.Abs(_lastSegmentCorner - corner) > 1e-6);

        if (dataChanged)
        {
            _lastDataFingerprint = dataFp;
            var oldTree = _tree;
            SunburstNode effectiveRoot = Root is { } explicitRoot
                ? explicitRoot
                : new SunburstNode("__root", EffectiveRootLabel, 0.0, null, Items);
            _tree = SunburstTree.Build(effectiveRoot);
            SunburstLayout.ApplyTints(_tree, tokens);
            _lastThemeFingerprint = themeFp;
            _center = ResolveCenter(focusedId);
            RebuildTrail();

            int len = _tree.Nodes.Count * SunburstLayout.Slots;
            _target = new double[len];
            SunburstLayout.Compute(_tree, _center, depth, hole, _target);

            bool morph = _hasInitialTree && CanAnimate;
            if (morph)
            {
                var targetSnap = _target;
                _springs.Reshape(len, (oldValues, oldVelocities, values, velocities) =>
                {
                    for (int i = 0; i < _tree.Nodes.Count; i++)
                    {
                        var node = _tree.Nodes[i];
                        int at = i * SunburstLayout.Slots;
                        if (oldTree.ById.TryGetValue(node.Id, out var was)
                            && (was.Index + 1) * SunburstLayout.Slots <= oldValues.Length)
                        {
                            int from = was.Index * SunburstLayout.Slots;
                            oldValues.Slice(from, SunburstLayout.Slots).CopyTo(values.Slice(at, SunburstLayout.Slots));
                            oldVelocities.Slice(from, SunburstLayout.Slots).CopyTo(velocities.Slice(at, SunburstLayout.Slots));
                        }
                        else
                        {
                            targetSnap.AsSpan(at, SunburstLayout.Slots - 1).CopyTo(values.Slice(at, SunburstLayout.Slots - 1));
                            values[at + 4] = 0.0;
                        }
                    }
                });
            }
            else
            {
                _springs.Jump(_target);
            }

            if (_active is not null)
            {
                _active = _tree.ById.GetValueOrDefault(_active.Id);
            }
            _tipNode = null;
            SyncCenterValue(animate: morph);
            if (morph)
            {
                Relayout(animate: true);
            }
            else
            {
                RefreshLabelFits();
                _labelFade.Jump(1.0);
                _revealFade.Jump(1.0);
            }
            _hasInitialTree = true;
            _lastDepth = depth;
            _lastHoleRatio = hole;
            _lastSegmentGap = gap;
            _lastSegmentCorner = corner;
            SyncTooltip();
            InvalidateSurfacePaint();
            return;
        }

        if (themeChanged)
        {
            _lastThemeFingerprint = themeFp;
            SunburstLayout.ApplyTints(_tree, tokens);
            _tipNode = null;
            RefreshLabelFits();
            SyncTooltip();
            InvalidateSurfacePaint();
        }

        if (depthChanged || holeChanged)
        {
            _lastDepth = depth;
            _lastHoleRatio = hole;
            Relayout(animate: depthChanged && CanAnimate);
        }

        if (shapeChanged)
        {
            _lastSegmentGap = gap;
            _lastSegmentCorner = corner;
            for (int i = 0; i < _tree.Nodes.Count; i++)
            {
                _tree.Nodes[i].PathKey = default;
            }
            InvalidateSurfacePaint();
        }

        // Keep center synchronized if state changed externally
        var expectedCenter = ResolveCenter(focusedId);
        if (!ReferenceEquals(_center, expectedCenter))
        {
            _center = expectedCenter;
            RebuildTrail();
            SyncCenterValue(animate: CanAnimate);
            Relayout(animate: CanAnimate);
            SyncTooltip();
        }
    }

    private int ComputeDataFingerprint()
    {
        var hc = new HashCode();
        hc.Add(Root is not null);
        if (Root is { } explicitRoot)
        {
            HashNode(ref hc, explicitRoot, 0);
        }
        else
        {
            hc.Add(EffectiveRootLabel, StringComparer.Ordinal);
            var items = Items;
            if (items is not null)
            {
                hc.Add(items.Count);
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i] is { } n)
                    {
                        HashNode(ref hc, n, 1);
                    }
                }
            }
        }
        return hc.ToHashCode();
    }

    private static void HashNode(ref HashCode hc, SunburstNode node, int depth)
    {
        hc.Add(node.Id, StringComparer.Ordinal);
        hc.Add(node.Label, StringComparer.Ordinal);
        hc.Add(node.Value);
        hc.Add(node.Color);
        if (depth < SunburstTree.MaxDepth && node.Children is { Count: > 0 } children)
        {
            hc.Add(children.Count);
            for (int i = 0; i < children.Count; i++)
            {
                if (children[i] is { } child)
                {
                    HashNode(ref hc, child, depth + 1);
                }
            }
        }
    }

    private SunburstEntry ResolveCenter(string? focusedId)
    {
        if (string.IsNullOrEmpty(focusedId) || !_tree.ById.TryGetValue(focusedId, out var node))
        {
            return _tree.Root;
        }
        while (!node.IsBranch && node.Parent is { } parent)
        {
            node = parent;
        }
        return node;
    }

    private void RebuildTrail()
    {
        _trail.Clear();
        for (var at = _center; at is not null; at = at.Parent)
        {
            _trail.Insert(0, at);
        }
    }

    private void SyncCenterValue(bool animate)
    {
        string formatted = FormatAmount(_center.Value);
        _rollingDigits.SetText(formatted, animate && EffectiveMotionLevel == ArcMotionLevel.Full);
        if (_rollingDigits.IsAnimating)
        {
            EnsureLoop();
        }
    }

    private void Relayout(bool animate)
    {
        int expected = _tree.Nodes.Count * SunburstLayout.Slots;
        if (_target.Length != expected)
        {
            _target = new double[expected];
        }
        SunburstLayout.Compute(_tree, _center, EffectiveDepth, EffectiveHoleRatio, _target);

        var level = EffectiveMotionLevel;
        if (!animate || level == ArcMotionLevel.Off || !IsMounted || base.Root?.Clock is null)
        {
            _springs.Jump(_target);
            RefreshLabelFits();
            _labelFade.Jump(1.0);
            InvalidateSurfacePaint();
            return;
        }

        if (level == ArcMotionLevel.Reduced)
        {
            _springs.Jump(_target);
            RefreshLabelFits();
            _labelFade.Jump(0.0);
            _labelFade.AnimateTo(1.0, SunburstMotionSpecs.FastTweenSeconds);
            EnsureLoop();
            InvalidateSurfacePaint();
            return;
        }

        // Full motion: fade arc labels out swiftly, then spring every arc together on ZoomSpring (0.62s, bounce 0)
        _labelFade.AnimateTo(0.0, SunburstMotionSpecs.InstantTweenSeconds, exitCurve: true);
        _springs.AnimateTo(_target, SunburstMotionSpecs.ZoomSpring);
        EnsureLoop();
        InvalidateSurfacePaint();
    }

    private void OnSpringsSettled()
    {
        RefreshLabelFits();
        if (EffectiveMotionLevel == ArcMotionLevel.Off)
        {
            _labelFade.Jump(1.0);
        }
        else
        {
            _labelFade.AnimateTo(1.0, SunburstMotionSpecs.FastTweenSeconds);
            if (_labelFade.IsAnimating)
            {
                EnsureLoop();
            }
        }
        InvalidateSurfacePaint();
    }

    private void RefreshLabelFits()
    {
        var (_, radius) = Frame();
        _renderer.RefreshFits(_lastTextEngine, ArcThemeManager.Tokens, _tree, _target, radius);
    }

    private bool IsVisibleInLayout(SunburstEntry node)
    {
        int at = node.Index * SunburstLayout.Slots;
        return at + 4 < _target.Length && _target[at + 4] > 0.5;
    }

    // ---- formatting & descriptions -----------------------------------------------------------------------------

    internal string FormatAmount(double value)
    {
        if (ValueFormatter is { } vf) return vf(value);
        if (FormatValue is { } fv) return fv(value);
        return SunburstLayout.Grouped(value);
    }

    internal string Describe(SunburstEntry node)
    {
        var parent = node.Parent ?? node;
        string path = node.Path.Length > 0 ? string.Join(", ", node.Path) : node.Label;
        return $"{path}, {FormatAmount(node.Value)}, {SunburstLayout.Percent(SunburstLayout.ShareOf(node, parent), 1)} of {parent.Label}";
    }

    // ---- pointer & keyboard interaction (ZERO DOM rebuilds on hover / key navigation) --------------------------

    private (Point Center, double Radius) Frame()
    {
        float w = _surfaceBox.Width > 1f ? _surfaceBox.Width : EffectiveSize;
        float h = _surfaceBox.Height > 1f ? _surfaceBox.Height : EffectiveSize;
        return (new Point(w * 0.5f, h * 0.5f), Math.Min(w, h) * 0.5);
    }

    private Point PointOfEntry(SunburstEntry node)
    {
        var (center, radius) = Frame();
        int at = node.Index * SunburstLayout.Slots;
        if (at + 3 >= _target.Length)
        {
            return center;
        }
        double angle = (_target[at] + _target[at + 1]) * 0.5 * SunburstLayout.Tau - Math.PI * 0.5;
        double r = (_target[at + 2] + _target[at + 3]) * 0.5 * radius;
        return new Point((float)(center.X + r * Math.Cos(angle)), (float)(center.Y + r * Math.Sin(angle)));
    }

    private (SunburstEntry? Node, bool Center) HitTestEntry(Point point)
    {
        var (center, radius) = Frame();
        if (radius <= 0.0 || IsEmpty)
        {
            return (null, false);
        }
        double dx = point.X - center.X;
        double dy = point.Y - center.Y;
        double distance = Math.Sqrt(dx * dx + dy * dy) / radius;
        if (distance < EffectiveHoleRatio)
        {
            return (null, true);
        }
        if (distance > 1.0)
        {
            return (null, false);
        }
        double turn = (Math.Atan2(dy, dx) + Math.PI * 0.5) / SunburstLayout.Tau;
        turn -= Math.Floor(turn);

        var values = _springs.Values;
        var nodes = _tree.Nodes;
        for (int i = 1; i < nodes.Count; i++)
        {
            int at = i * SunburstLayout.Slots;
            if (at + 4 >= values.Length)
            {
                break;
            }
            if (values[at + 4] > 0.6
                && distance >= values[at + 2]
                && distance < values[at + 3]
                && turn >= values[at]
                && turn < values[at + 1])
            {
                return (nodes[i], false);
            }
        }
        return (null, false);
    }

    private bool TryGetLocalPoint(PointerEvent e, out Point localPoint)
    {
        localPoint = default;
        if (_surfaceRef.Current is not { IsAttached: true } el)
        {
            return false;
        }
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 1f)
        {
            rect = el.GetBoundingClientRect();
        }
        if (!rect.IsFinite || rect.Width <= 1f)
        {
            return false;
        }
        localPoint = new Point(e.Position.X - rect.Left, e.Position.Y - rect.Top);
        return true;
    }

    private void SetActiveEntry(SunburstEntry? node, Point? pointer, bool tooltip = true, bool allowRepaint = true)
    {
        bool changed = !ReferenceEquals(node, _active);
        bool repaint = changed || tooltip != _showTip;
        _active = node;
        _pointerAt = pointer;
        _showTip = tooltip;

        if (changed)
        {
            double target = node is null ? 0.0 : 1.0;
            if (CanAnimate)
            {
                _dim.AnimateTo(target, SunburstMotionSpecs.FastTweenSeconds);
                if (_dim.IsAnimating)
                {
                    EnsureLoop();
                }
            }
            else
            {
                _dim.Jump(target);
            }
            _reading = node is null ? null : Describe(node);
        }

        SyncTooltip();
        if (allowRepaint && (repaint || node is not null))
        {
            InvalidateSurfacePaint();
        }
    }

    private void OnSurfacePointerMove(PointerEvent e)
    {
        if (IsEmpty || !TryGetLocalPoint(e, out var pt))
        {
            return;
        }
        var hit = HitTestEntry(pt);
        bool centerHover = hit.Center && _center.Parent is not null;
        if (centerHover != _centerHover)
        {
            _centerHover = centerHover;
            InvalidateSurfacePaint();
        }
        _keyboardFocus = false;
        SetActiveEntry(hit.Node, hit.Node is null ? null : pt, tooltip: true);
    }

    private void OnSurfacePointerLeave(PointerEvent e)
    {
        bool hadHover = _centerHover || _active is not null;
        _centerHover = false;
        if (hadHover)
        {
            SetActiveEntry(null, null, tooltip: true);
        }
    }

    private void OnSurfacePointerDown(PointerEvent e)
    {
        if (IsEmpty || !TryGetLocalPoint(e, out var pt))
        {
            return;
        }
        _pressedAt = pt;
        _pressed = HitTestEntry(pt);
    }

    private void OnSurfacePointerUp(PointerEvent e)
    {
        if (_pressed is not { } pressed || IsEmpty)
        {
            _pressed = null;
            return;
        }
        _pressed = null;

        if (!TryGetLocalPoint(e, out var pt))
        {
            return;
        }
        if (MathF.Abs(pt.X - _pressedAt.X) > TapSlop || MathF.Abs(pt.Y - _pressedAt.Y) > TapSlop)
        {
            return;
        }

        var hit = HitTestEntry(pt);
        if (hit.Center != pressed.Center || !ReferenceEquals(hit.Node, pressed.Node))
        {
            return;
        }

        if (hit.Center)
        {
            if (_center.Parent is { } parent)
            {
                _centerHover = false;
                ZoomOut(parent, activate: null);
            }
        }
        else if (hit.Node is { } node)
        {
            OnNodeClick?.Invoke(node.Node);
            if (node.IsBranch)
            {
                SetActiveEntry(null, null, tooltip: true, allowRepaint: false);
                ZoomTo(node.Id, SunburstFocusChangeSource.Segment);
            }
            else
            {
                SetActiveEntry(node, pt, tooltip: true);
            }
        }
        else
        {
            SetActiveEntry(null, null, tooltip: true);
        }
    }

    private void OnSurfaceFocus(FocusEvent e)
    {
        _isStageFocused = true;
        _keyboardFocus = true;
        if (!IsEmpty && _active is null)
        {
            SetActiveEntry(_center.FirstVisibleChild(), null, tooltip: true);
        }
        else
        {
            InvalidateSurfacePaint();
        }
    }

    private void OnSurfaceBlur(FocusEvent e)
    {
        _isStageFocused = false;
        _keyboardFocus = false;
        if (_active is not null)
        {
            SetActiveEntry(null, null, tooltip: true);
        }
        else
        {
            InvalidateSurfacePaint();
        }
    }

    private void OnSurfaceKeyDown(KeyEvent e)
    {
        if (IsEmpty)
        {
            return;
        }

        var center = _center;
        switch (e.Key)
        {
            case "ArrowLeft" or "ArrowRight":
                e.PreventDefault();
                _keyboardFocus = true;
                SetActiveEntry(
                    _active is { Parent: { } parent } cur
                        ? Sibling(parent, cur, e.Key == "ArrowRight" ? 1 : -1)
                        : center.FirstVisibleChild(),
                    null,
                    tooltip: true);
                break;

            case "Home" or "End":
                e.PreventDefault();
                _keyboardFocus = true;
                SetActiveEntry(EdgeSibling(_active?.Parent ?? center, e.Key == "Home"), null, tooltip: true);
                break;

            case "ArrowDown":
                e.PreventDefault();
                _keyboardFocus = true;
                if (_active is null)
                {
                    SetActiveEntry(center.FirstVisibleChild(), null, tooltip: true);
                }
                else if (_active.FirstVisibleChild() is { } child)
                {
                    RevealForKeyboard(child);
                    SetActiveEntry(child, null, tooltip: true);
                }
                break;

            case "ArrowUp":
                e.PreventDefault();
                _keyboardFocus = true;
                if (_active is { Parent: { } up })
                {
                    if (!ReferenceEquals(up, center))
                    {
                        SetActiveEntry(up, null, tooltip: true);
                    }
                    else if (center.Parent is { } outer)
                    {
                        ZoomOut(outer, center);
                    }
                }
                else
                {
                    SetActiveEntry(center.FirstVisibleChild(), null, tooltip: true);
                }
                break;

            case "Enter" or " " or "Space":
                e.PreventDefault();
                _keyboardFocus = true;
                if (_active is null)
                {
                    SetActiveEntry(center.FirstVisibleChild(), null, tooltip: true);
                }
                else if (_active.IsBranch)
                {
                    var opened = _active;
                    ZoomTo(opened.Id, SunburstFocusChangeSource.Segment);
                    SetActiveEntry(opened.FirstVisibleChild(), null, tooltip: true);
                }
                break;

            case "Escape" or "Backspace":
                _keyboardFocus = true;
                if (center.Parent is { } back)
                {
                    e.PreventDefault();
                    ZoomOut(back, center);
                }
                else if (_active is not null)
                {
                    e.PreventDefault();
                    SetActiveEntry(null, null, tooltip: true);
                }
                break;
        }
    }

    private void ZoomOut(SunburstEntry parent, SunburstEntry? activate)
    {
        ZoomTo(parent.Id, SunburstFocusChangeSource.Center);
        SetActiveEntry(activate, null, tooltip: true);
    }

    private void RevealForKeyboard(SunburstEntry node)
    {
        int extra = node.Depth - _center.Depth - EffectiveDepth;
        if (extra <= 0)
        {
            return;
        }
        int targetDepth = _center.Depth + extra;
        var target = node;
        while (target.Depth > targetDepth && target.Parent is { } parent)
        {
            target = parent;
        }
        ZoomTo(target.Id, SunburstFocusChangeSource.Segment);
    }

    private static SunburstEntry? EdgeSibling(SunburstEntry parent, bool first)
    {
        int count = parent.Children.Count;
        for (int i = 0; i < count; i++)
        {
            var child = parent.Children[first ? i : count - 1 - i];
            if (child.Value > 0.0)
            {
                return child;
            }
        }
        return null;
    }

    private static SunburstEntry Sibling(SunburstEntry parent, SunburstEntry current, int step)
    {
        int count = parent.Children.Count;
        if (count == 0) return current;
        int at = parent.Children.IndexOf(current);
        for (int i = 1; i <= count; i++)
        {
            var next = parent.Children[((at + step * i) % count + count) % count];
            if (next.Value > 0.0)
            {
                return next;
            }
        }
        return current;
    }

    // ---- floating 3-row tooltip (1:1 TKCode.Arc SunburstStage.SyncTooltip + ChartsBTooltip) --------------------

    private void SyncTooltip()
    {
        if (!ShowTooltip || _active is not { } node || !_showTip || _surfaceBox.Width <= 1f || !IsVisibleInLayout(node))
        {
            HideTooltip();
            return;
        }

        var tokens = ArcThemeManager.Tokens;
        if (!ReferenceEquals(_tipNode, node))
        {
            _tipNode = node;
            var parent = node.Parent ?? node;
            string title = node.Path.Length > 1
                ? string.Join(" / ", node.Path[..^1])
                : _tree.Root.Label;
            string formattedVal = FormatAmount(node.Value);
            string shareLine = $"{SunburstLayout.Percent(SunburstLayout.ShareOf(node, parent), 1)} of {parent.Label}";

            float xs = (float)(tokens.TypeXS > 0.0 ? tokens.TypeXS : 12.0);
            float sm = (float)(tokens.TypeSM > 0.0 ? tokens.TypeSM : 13.0);

            _tooltipRows.Clear();
            _tooltipRows.Add(new SunburstTooltipRow
            {
                LeftText = title,
                LeftSize = xs,
                LeftWeight = FontWeight.Normal,
                LeftColor = tokens.TextMuted,
                MinHeight = xs * 1.5,
            });
            _tooltipRows.Add(new SunburstTooltipRow
            {
                Swatch = node.Fill,
                RoundSwatch = true,
                LeftText = node.Label,
                LeftSize = sm,
                LeftWeight = FontWeight.Normal,
                LeftColor = tokens.Foreground,
                RightText = formattedVal,
                RightSize = sm,
                RightWeight = FontWeight.Medium,
                RightColor = tokens.Foreground,
                RightTabular = true,
                MinHeight = sm * 1.35,
            });
            _tooltipRows.Add(new SunburstTooltipRow
            {
                LeftText = shareLine,
                LeftSize = xs,
                LeftWeight = FontWeight.Normal,
                LeftColor = tokens.TextMuted,
                MinHeight = xs * 1.5,
            });

            _tooltipLines.Clear();
            _tooltipLines.Add(title);
            _tooltipLines.Add($"{node.Label} {formattedVal}");
            _tooltipLines.Add(shareLine);

            _tooltipSize = _renderer.MeasureTooltip(_lastTextEngine, _tooltipRows);
        }

        var (ringCenter, ringRadius) = Frame();
        var anchor = _pointerAt ?? PointOfEntry(node);
        double sw = _tooltipSize.Width;
        double sh = _tooltipSize.Height;
        double boundsW = _surfaceBox.Width;
        double boundsH = _surfaceBox.Height;

        // ClipToBounds = false lets the floating tooltip extend cleanly into the chart card margin / legend gutter
        // (matching TKCode.Arc's chart-wide ChartsBOverlay) so the centre rolling total remains unobstructed!
        double minLeft = -16.0;
        double maxRight = boundsW + (EffectiveLegendVisible ? 220.0 : 16.0);
        double minTop = -12.0;
        double maxBottom = boundsH + 12.0;

        bool right = anchor.X >= ringCenter.X;
        double left = right ? anchor.X + TooltipGap : anchor.X - TooltipGap - sw;
        if (right ? left + sw > maxRight : left < minLeft)
        {
            // Only flip across the anchor horizontally if it won't sit right on top of the centre hole;
            // otherwise clamp at the outer edge and let vertical placement clear the hole cleanly.
            double flipped = right ? anchor.X - TooltipGap - sw : anchor.X + TooltipGap;
            double holeR = ringRadius * EffectiveHoleRatio;
            bool overlapsHoleX = flipped < ringCenter.X + holeR && flipped + sw > ringCenter.X - holeR;
            left = overlapsHoleX ? Math.Clamp(left, minLeft, Math.Max(minLeft, maxRight - sw)) : flipped;
        }

        bool down = anchor.Y >= ringCenter.Y;
        double top = down ? anchor.Y + TooltipGap : anchor.Y - TooltipGap - sh;
        if (down ? top + sh > maxBottom : top < minTop)
        {
            top = down ? anchor.Y - TooltipGap - sh : anchor.Y + TooltipGap;
        }

        // If the tooltip still overlaps the centre hole vertically & horizontally, push it vertically outside the hole.
        double holeRad = ringRadius * EffectiveHoleRatio;
        double clampedX = Math.Clamp(left, minLeft, Math.Max(minLeft, maxRight - sw));
        double clampedY = Math.Clamp(top, minTop, Math.Max(minTop, maxBottom - sh));
        bool hitsHoleX = clampedX < ringCenter.X + holeRad && clampedX + sw > ringCenter.X - holeRad;
        bool hitsHoleY = clampedY < ringCenter.Y + holeRad && clampedY + sh > ringCenter.Y - holeRad;
        if (hitsHoleX && hitsHoleY)
        {
            double belowHole = ringCenter.Y + holeRad + 8.0;
            double aboveHole = ringCenter.Y - holeRad - 8.0 - sh;
            if (down && belowHole + sh <= maxBottom)
            {
                clampedY = belowHole;
            }
            else if (aboveHole >= minTop)
            {
                clampedY = aboveHole;
            }
            else if (belowHole + sh <= maxBottom)
            {
                clampedY = belowHole;
            }
        }

        ShowTooltipAt(new Point((float)clampedX, (float)clampedY));
    }

    private void ShowTooltipAt(Point topLeft)
    {
        bool full = CanAnimate;
        if ((!_tooltipOpen && _tooltipPresence.Value <= 0.001) || !full)
        {
            _tooltipPosition.Jump(topLeft);
        }
        else if (_tooltipPosition.Target != topLeft)
        {
            _tooltipPosition.AnimateTo(topLeft);
        }

        if (!_tooltipOpen)
        {
            _tooltipOpen = true;
            if (full)
            {
                _tooltipPresence.AnimateTo(1.0, SunburstMotionSpecs.FastTweenSeconds);
            }
            else
            {
                _tooltipPresence.Jump(1.0);
            }
        }

        if (_tooltipPosition.IsAnimating || _tooltipPresence.IsAnimating)
        {
            EnsureLoop();
        }
    }

    private void HideTooltip()
    {
        if (!_tooltipOpen)
        {
            return;
        }
        _tooltipOpen = false;
        if (CanAnimate)
        {
            _tooltipPresence.AnimateTo(0.0, SunburstMotionSpecs.FastTweenSeconds);
            if (_tooltipPresence.IsAnimating)
            {
                EnsureLoop();
            }
        }
        else
        {
            _tooltipPresence.Jump(0.0);
        }
    }

    // ---- DrawingSurface paint & UIClock animation loop (ZERO DOM rebuilds) -------------------------------------

    private void OnSurfaceBoxChanged(Rect box, float scale)
    {
        if (box.Width <= 1f || box.Height <= 1f)
        {
            return;
        }
        if (MathF.Abs(box.Width - _surfaceBox.Width) > 0.5f || MathF.Abs(box.Height - _surfaceBox.Height) > 0.5f)
        {
            _surfaceBox = new Rect(0f, 0f, box.Width, box.Height);
            RefreshLabelFits();
            SyncTooltip();
            InvalidateSurfacePaint();
        }
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        var textEngine = ctx.TextEngine;
        if (!ReferenceEquals(_lastTextEngine, textEngine))
        {
            _lastTextEngine = textEngine;
            RefreshLabelFits();
            if (_tooltipRows.Count > 0)
            {
                _tooltipSize = _renderer.MeasureTooltip(_lastTextEngine, _tooltipRows);
            }
        }

        var (ringCenter, ringRadius) = Frame();
        var state = new SunburstRenderer.PaintState
        {
            Tokens = ArcThemeManager.Tokens,
            Tree = _tree,
            Center = _center,
            SpringValues = _springs.ValuesMemory,
            RingCenter = ringCenter,
            RingRadius = ringRadius,
            HoleRatio = EffectiveHoleRatio,
            SegmentGap = EffectiveSegmentGap,
            SegmentCorner = EffectiveSegmentCorner,
            IsEmpty = IsEmpty,
            EmptyLabel = EmptyLabel,
            Active = _active,
            CenterHover = _centerHover,
            KeyboardFocus = _keyboardFocus && _isStageFocused,
            Dim = _dim.Value,
            LabelFade = _labelFade.Value,
            RevealFade = _revealFade.Value,
            RollingDigits = _rollingDigits,
            FormattedCenterValue = FormatAmount(_center.Value),
            TooltipRows = _tooltipRows,
            TooltipOrigin = _tooltipPosition.Value,
            TooltipSize = _tooltipSize,
            TooltipPresence = _tooltipPresence.Value,
        };
        _renderer.Paint(ctx.DrawingContext, textEngine, in state);
    }

    private void InvalidateSurfacePaint()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    private void EnsureLoop()
    {
        if (_loopTimer is not null || !IsMounted || base.Root?.Clock is not { } clock)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;

        void Schedule() => _loopTimer = clock.Schedule(SunburstMotionSpecs.FrameInterval, Tick);

        void Tick()
        {
            _loopTimer = null;
            if (!IsMounted || base.Root?.Clock is not { } clk)
            {
                return;
            }
            double dt = _hasLastTickTime ? (clk.Now - _lastTickTime).TotalSeconds : 1.0 / 60.0;
            _lastTickTime = clk.Now;
            _hasLastTickTime = true;
            if (dt <= 1e-5 || dt > SunburstMotionSpecs.MaxFrameDt)
            {
                dt = 1.0 / 60.0;
            }

            bool moving = false;
            moving |= _springs.Step(dt);
            moving |= _dim.Step(dt);
            moving |= _labelFade.Step(dt);
            moving |= _revealFade.Step(dt);
            moving |= _tooltipPresence.Step(dt);
            moving |= _tooltipPosition.Step(SunburstMotionSpecs.TooltipFollowSpring, dt);
            moving |= _rollingDigits.Step(dt);

            InvalidateSurfacePaint();
            if (moving)
            {
                Schedule();
            }
        }

        Schedule();
    }

    private void StopLoop()
    {
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastTickTime = false;
    }
}
