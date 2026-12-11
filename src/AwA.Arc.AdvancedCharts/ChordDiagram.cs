using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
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
/// Official Arc circular Chord Diagram: visualizes bilateral matrix flows around a rounded segmented ring
/// with non-crossing reverse-cyclic quadratic Bézier ribbons, tangential outer arc labels, velocity-preserving
/// dataset morphing, hover/keyboard spotlighting, gliding in-ring tooltip, and synchronized interactive legend —
/// rendered natively on AwAUI's <see cref="DrawingSurface"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class ChordDiagram : Component
{
    private const double MinRing = 140.0;
    private const double TapSlop = 10.0;
    private const double TooltipPointerOffset = 14.0;
    private static readonly CultureInfo s_enUs = global::AwA.Arc.ArcCulture.Get("en-US");

    public readonly record struct ChordHitTarget(int Group, int Ribbon)
    {
        public bool IsNone => Group < 0 && Ribbon < 0;
    }

    // Discrete selection state (only mutates on explicit click/key lock or controlled ActiveGroupId change)
    private readonly State<string?> _activeGroupId = new((string?)null);
    private readonly Ref<Element> _surfaceRef = new();
    private readonly ChordDiagramRenderer _renderer = new();
    private readonly ChordSpringArray _springs = new();
    private readonly List<ChordArcDrawItem> _arcItems = new();
    private readonly List<ChordRibbonDrawItem> _ribbonItems = new();
    private readonly List<ChordTooltipRow> _tooltipRows = new();
    private readonly List<string> _tipLines = new();

    // Zero-DOM-rebuild animation & interaction state
    private ChordScalarSpring _ringReveal = new(1.0);
    private ChordScalarSpring _ribbonReveal = new(1.0);
    private ChordEaseTween _dim = new(0.0);
    private ChordEaseTween _tooltipPresence = new(0.0);
    private ChordPointSpring _tooltipPosition;
    private bool _tooltipOpen;
    private Size _tooltipSize;
    private Rect _tooltipRect;
    private string? _tipSignature;

    private ChordLayoutModel _model = ChordLayoutModel.Build(null, null, null, 0.04);
    private double[] _target = [];
    private ChordDiagramRenderer.RingMetrics _metrics;
    private Rect _surfaceBox = new(0f, 0f, 340f, 340f);
    private TextEngine? _lastTextEngine;

    // Input & focus tracking (plain fields — zero State<T> mutations on hover/key navigation)
    private int _hoverGroup = -1;
    private int _hoverRibbon = -1;
    private int _legendHoverGroup = -1;
    private int _legendFocusGroup = -1;
    private int _keyGroup = -1;
    private int _keyRibbon = -1;
    private bool _isRingFocused;
    private bool _focusVisible;
    private Point? _pointerAt;
    private Point _pressedAt;
    private ChordHitTarget _pressedTarget = new(-1, -1);
    private bool _hasPressed;

    // Lifecycle & prop change detection
    private bool _hasInitialModel;
    private bool _defaultActiveApplied;
    private IReadOnlyList<ChordGroup>? _lastGroupsRef;
    private IReadOnlyList<IReadOnlyList<double>>? _lastMatrixRef;
    private IReadOnlyList<ChordCategory>? _lastCategoriesRef;
    private double _lastPadAngle = double.NaN;
    private int _lastDataFingerprint;
    private string? _lastPropActiveGroupId;
    private int _buildCount;

    // UIClock-driven animation loop
    private IDisposable? _loopTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private Action<Rect, float>? _boxChangedDelegate;

    // ---- public API (backwards-compatible + official TKCode.Arc properties) ------------------------------------

    /// <summary>Optional visible title rendered above the diagram.</summary>
    public string? Title { get; set; }

    /// <summary>Optional subtitle/description rendered below <see cref="Title"/>.</summary>
    public string? Description { get; set; }

    /// <summary>Accessible name for the chart (falls back to <see cref="Title"/> or "Chord diagram").</summary>
    public string? Label { get; set; }

    /// <summary>Groups arranged around the outer ring, in order. Stable ids keep each arc morphing across datasets.</summary>
    public IReadOnlyList<ChordGroup> Groups { get; set; } = Array.Empty<ChordGroup>();

    /// <summary>Square matrix of directed flows: <c>Matrix[i][j]</c> is the flow from <c>Groups[i]</c> to <c>Groups[j]</c>.</summary>
    public IReadOnlyList<IReadOnlyList<double>> Matrix { get; set; } = Array.Empty<IReadOnlyList<double>>();

    /// <summary>Optional category list mapping related groups to shared <c>Series1..4</c> hues and showing a category strip.</summary>
    public IReadOnlyList<ChordCategory>? Categories { get; set; }

    /// <summary>Angular gap between neighbouring outer arcs in radians (default 0.04).</summary>
    public double PadAngle { get; set; } = 0.04;

    /// <summary>Ring diameter in logical pixels (default 340). Overridden by <see cref="RingSize"/> when set.</summary>
    public float Size { get; set; } = 340f;

    /// <summary>Official Arc alias for <see cref="Size"/> (ring diameter in logical pixels).</summary>
    public double? RingSize { get; set; }

    /// <summary>Shows the interactive group legend (default true). Overridden by <see cref="IsLegendVisible"/> when set.</summary>
    public bool ShowLegend { get; set; } = true;

    /// <summary>Official Arc alias for <see cref="ShowLegend"/>.</summary>
    public bool? IsLegendVisible { get; set; }

    /// <summary>Controlled isolated group id (null clears isolation when changed from a non-null bound value).</summary>
    public string? ActiveGroupId { get; set; }

    /// <summary>Initial isolated group id for uncontrolled usage.</summary>
    public string? DefaultActiveGroupId { get; set; }

    /// <summary>Message centered inside an empty ring when all flows are zero (default "No flows yet").</summary>
    public string EmptyLabel { get; set; } = "No flows yet";

    /// <summary>Formats flows and totals in tooltips, legend rows, and accessibility readings.</summary>
    public Func<double, string>? FormatValue { get; set; }

    /// <summary>Official Arc alias for <see cref="FormatValue"/>.</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>Raised when isolation changes (legacy callback signature).</summary>
    public Action<string?, ChordGroup?>? OnActiveGroupChanged { get; set; }

    /// <summary>Official Arc event callback raised with full <see cref="ChordActiveGroupChangedEventArgs"/>.</summary>
    public Action<ChordActiveGroupChangedEventArgs>? ActiveGroupChanged { get; set; }

    /// <summary>Ribbon fill mode: official Arc <see cref="ChordRibbonColorMode.Dominant"/> (default) or <see cref="ChordRibbonColorMode.Gradient"/>.</summary>
    public ChordRibbonColorMode RibbonColorMode { get; set; } = ChordRibbonColorMode.Dominant;

    /// <summary>Radial thickness of each outer group arc in logical pixels (default 14).</summary>
    public double ArcThickness { get; set; } = 14.0;

    /// <summary>Corner radius of each outer group arc in logical pixels (default 3).</summary>
    public double ArcCornerRadius { get; set; } = 3.0;

    /// <summary>Radial gap between the inner edge of the outer ring and the chord ribbons in pixels (default 3).</summary>
    public double RibbonInset { get; set; } = 3.0;

    /// <summary>Radial gap between the outer edge of the ring and tangential arc labels in pixels (default 8).</summary>
    public double LabelGap { get; set; } = 8.0;

    /// <summary>When true, omits the default card border/background/shadow so the diagram embeds seamlessly inside custom layouts.</summary>
    public bool Frameless { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- public inspection & imperative API --------------------------------------------------------------------

    /// <summary>Currently isolated group id, or null when all chords are shown.</summary>
    public string? CurrentActiveGroupId => _activeGroupId.Peek();

    /// <summary>Accessible summary of groups, ribbons, total volume, and inbound/outbound totals.</summary>
    public string Summary
    {
        get
        {
            string title = EffectiveTitle;
            if (_model.IsEmpty)
            {
                return $"{title}. {EmptyLabel}.";
            }
            var sb = new StringBuilder();
            sb.Append(title).Append(". ")
                .Append(_model.Groups.Count).Append(" groups, ")
                .Append(_model.Ribbons.Count).Append(" ribbons, ")
                .Append(Format(_model.Total)).Append(" total. ");
            for (int i = 0; i < _model.Groups.Count; i++)
            {
                if (i > 0) sb.Append("; ");
                var g = _model.Groups[i];
                sb.Append(g.Label).Append(" sends ").Append(Format(g.Sent))
                    .Append(", receives ").Append(Format(g.Received));
            }
            sb.Append('.');
            return sb.ToString();
        }
    }

    /// <summary>Tab-separated flow matrix from each row group to each column group.</summary>
    public string FlowTable => ChordLayoutModel.BuildFlowTable(_model, Format);

    /// <summary>Programmatically isolates a group id (or clears isolation when null).</summary>
    public void SetActiveGroup(string? groupId, ChordActiveGroupChangeSource source = ChordActiveGroupChangeSource.Code)
    {
        string? previous = _activeGroupId.Peek();
        if (string.Equals(previous, groupId, StringComparison.Ordinal))
        {
            return;
        }
        _activeGroupId.Value = groupId;
        ChordGroup? resolved = null;
        if (!string.IsNullOrEmpty(groupId) && _model.GroupById.TryGetValue(groupId, out int idx))
        {
            resolved = _model.Groups[idx].Source;
        }
        SyncDim(instant: !CanAnimate);
        SyncTooltip();
        InvalidateSurfacePaint();
        OnActiveGroupChanged?.Invoke(groupId, resolved);
        ActiveGroupChanged?.Invoke(new ChordActiveGroupChangedEventArgs(groupId, previous, resolved, source));
    }

    /// <summary>Triggers the official two-stage first-reveal choreography (outer ring sweep -> 140 ms -> ribbons pour in).</summary>
    public void PlayReveal(bool animate = true)
    {
        _springs.Jump(_target);
        if (!animate || !CanAnimate || _model.IsEmpty)
        {
            _ringReveal.Jump(1.0);
            _ribbonReveal.Jump(1.0);
            InvalidateSurfacePaint();
            return;
        }
        _ringReveal.Jump(0.0);
        _ribbonReveal.Jump(0.0);
        _ringReveal.AnimateTo(1.0, delaySeconds: 0.0);
        _ribbonReveal.AnimateTo(1.0, delaySeconds: ChordDiagramMotionSpecs.RibbonRevealDelaySeconds);
        EnsureLoop();
        InvalidateSurfacePaint();
    }

    // ---- inspection & telemetry properties ---------------------------------------------------------------------

    public int BuildCount => _buildCount;
    public ChordLayoutModel Model => _model;
    public bool IsMotionRunning => _loopTimer is not null;
    public bool IsMorphing => _springs.IsAnimating || _ringReveal.IsAnimating || _ribbonReveal.IsAnimating;
    public double DimValue => _dim.Value;
    public double RingRevealValue => _ringReveal.Value;
    public double RibbonRevealValue => _ribbonReveal.Value;
    public bool IsTooltipOpen => _tooltipOpen;
    public IReadOnlyList<string> TooltipLines => _tipLines;
    public Rect TooltipRect => _tooltipRect;
    public int HoveredGroup => _hoverGroup;
    public int HoveredRibbon => _hoverRibbon;
    public int KeyGroup => _keyGroup;
    public int KeyRibbon => _keyRibbon;
    internal ChordDiagramRenderer.RingMetrics Metrics => _metrics;

    public int EffectiveLockedGroupIndex
        => !_model.IsEmpty && _activeGroupId.Peek() is { Length: > 0 } id && _model.GroupById.TryGetValue(id, out int idx)
            ? idx
            : -1;

    public int EffectiveHighlightedGroup
    {
        get
        {
            ResolveVisualIsolation(out int isolatedGroup, out _);
            return isolatedGroup;
        }
    }

    public (double Start, double End, double Alpha) ArcValuesOf(int groupIndex)
    {
        var values = _springs.Values;
        int at = groupIndex * ChordLayoutModel.ArcSlots;
        if (groupIndex < 0 || at + 2 >= values.Length)
        {
            return (0.0, 0.0, 0.0);
        }
        return (values[at], values[at + 1], values[at + 2]);
    }

    public (double SA0, double SA1, double TA0, double TA1, double Alpha) RibbonValuesOf(int ribbonIndex)
    {
        var values = _springs.Values;
        int at = _arcItems.Count * ChordLayoutModel.ArcSlots + ribbonIndex * ChordLayoutModel.RibbonSlots;
        if (ribbonIndex < 0 || at + 4 >= values.Length)
        {
            return (0.0, 0.0, 0.0, 0.0, 0.0);
        }
        return (values[at], values[at + 1], values[at + 2], values[at + 3], values[at + 4]);
    }

    public bool IsArcLabelVisible(int groupIndex)
        => groupIndex >= 0 && groupIndex < _arcItems.Count && _arcItems[groupIndex].LabelFits;

    public Point ArcMidpoint(int groupIndex)
    {
        var (start, end, _) = ArcValuesOf(groupIndex);
        return ChordLayoutModel.Polar(_metrics.Center, (_metrics.InnerRadius + _metrics.OuterRadius) * 0.5, (start + end) * 0.5);
    }

    public Point RibbonCenterPoint(int ribbonIndex)
    {
        var (sa0, sa1, ta0, ta1, _) = RibbonValuesOf(ribbonIndex);
        return ChordLayoutModel.RibbonMidpoint(_metrics.Center, _metrics.RibbonRadius, sa0, sa1, ta0, ta1);
    }

    // ---- lifecycle & Build -------------------------------------------------------------------------------------

    private string EffectiveTitle => !string.IsNullOrEmpty(Label) ? Label : (!string.IsNullOrEmpty(Title) ? Title : "Chord diagram");
    private bool EffectiveShowLegend => IsLegendVisible ?? ShowLegend;
    private float EffectiveRingSize => (float)Math.Clamp(RingSize ?? Size, MinRing, 640.0);
    private bool CanAnimate => IsMounted && Root?.Clock is not null && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;

    protected override void OnUnmount()
    {
        StopLoop();
        _hasPressed = false;
        _hoverGroup = -1;
        _hoverRibbon = -1;
        _legendHoverGroup = -1;
        _legendFocusGroup = -1;
        _keyGroup = -1;
        _keyRibbon = -1;
        _isRingFocused = false;
        _focusVisible = false;
        _pointerAt = null;
    }

    protected override Node Build()
    {
        _buildCount++;
        var tokens = ArcThemeManager.Tokens;
        float ringSize = EffectiveRingSize;

        if (!_defaultActiveApplied)
        {
            _defaultActiveApplied = true;
            if (ActiveGroupId is not null)
            {
                _activeGroupId.Value = ActiveGroupId;
                _lastPropActiveGroupId = ActiveGroupId;
            }
            else if (DefaultActiveGroupId is not null)
            {
                _activeGroupId.Value = DefaultActiveGroupId;
            }
        }
        else if (!string.Equals(_lastPropActiveGroupId, ActiveGroupId, StringComparison.Ordinal))
        {
            _lastPropActiveGroupId = ActiveGroupId;
            if (!string.Equals(_activeGroupId.Peek(), ActiveGroupId, StringComparison.Ordinal))
            {
                _activeGroupId.Value = ActiveGroupId;
            }
        }

        // Subscribe to discrete active group changes only
        string? activeId = _activeGroupId.Value;

        if (_surfaceBox.Width <= 1f || MathF.Abs(_surfaceBox.Width - ringSize) > 0.5f)
        {
            _surfaceBox = new Rect(0f, 0f, ringSize, ringSize);
        }
        _metrics = ChordDiagramRenderer.ComputeMetrics(_surfaceBox, tokens.TypeXS, ArcThickness, ArcCornerRadius, RibbonInset, LabelGap);

        SyncModelIfNeeded(tokens);
        SyncDim(instant: !CanAnimate);
        SyncTooltip();

        _paintDelegate ??= PaintSurface;
        _boxChangedDelegate ??= OnSurfaceBoxChanged;

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Width = ringSize,
            Height = ringSize,
            ClipToBounds = false,
            TabIndex = _model.IsEmpty ? null : 0,
            OnContentBoxChanged = _boxChangedDelegate,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", ringSize, ringSize),
            Class = "block shrink-0 select-none outline-none cursor-pointer",
            OnPointerMove = OnSurfacePointerMove,
            OnPointerLeave = OnSurfacePointerLeave,
            OnPointerDown = OnSurfacePointerDown,
            OnPointerUp = OnSurfacePointerUp,
            OnFocus = OnSurfaceFocus,
            OnBlur = OnSurfaceBlur,
            OnKeyDown = OnSurfaceKeyDown,
        };
        surface.Attributes["data-slot"] = "arc-chord-surface";
        surface.Attributes["role"] = "img";
        surface.Attributes["aria-label"] = EffectiveTitle;

        var children = new NodeList(2);
        if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description))
        {
            var header = new Div { Class = "flex flex-col gap-0.5 mb-3" };
            if (!string.IsNullOrEmpty(Title))
            {
                header.Children.Add(new UIText(Title) { Class = "text-sm font-semibold text-foreground" });
            }
            if (!string.IsNullOrEmpty(Description))
            {
                header.Children.Add(new UIText(Description) { Class = "text-xs text-muted" });
            }
            children.Add(header);
        }

        var bodyRow = new Div { Class = "flex flex-wrap items-center justify-center gap-6" };
        bodyRow.Children.Add(surface);

        if (EffectiveShowLegend && !_model.IsEmpty)
        {
            bodyRow.Children.Add(BuildLegend(tokens, activeId));
        }

        children.Add(bodyRow);

        var rootDiv = new Div { Children = children };
        rootDiv.Attributes["data-active-group"] = activeId ?? string.Empty;
        rootDiv.Attributes["data-empty"] = _model.IsEmpty ? "true" : "false";

        string defaultClasses = Frameless
            ? "inline-flex flex-col"
            : "inline-flex flex-col rounded-panel border border-border bg-surface p-5 shadow-resting";

        return AdvChartParts.Style(rootDiv, "arc-chord-diagram", defaultClasses, Class, Rest);
    }

    private Node BuildLegend(ArcDesignTokens tokens, string? activeId)
    {
        var legendChildren = new NodeList(2);

        // Optional category hue strip (matching TKCode.Arc's ChordCategoryStrip)
        if (_model.HasCategories && _model.Categories.Count > 0)
        {
            var strip = new Div
            {
                Class = "flex flex-wrap items-center gap-x-3 gap-y-1 mb-2 px-1",
            };
            strip.Attributes["data-slot"] = "arc-chord-categories";
            for (int i = 0; i < _model.Categories.Count; i++)
            {
                var cat = _model.Categories[i];
                var catColor = ChordDiagramRenderer.CategoryColor(tokens, _model.Categories, i);
                strip.Children.Add(new Div
                {
                    Class = "flex items-center gap-1.5 text-xs text-secondary",
                    Children =
                    [
                        new Div
                        {
                            Class = "size-2 rounded-[2px] shrink-0",
                            Style = "background-color: " + AdvChartParts.CssColor(catColor) + ";",
                        },
                        new UIText(cat.Label) { Class = "whitespace-nowrap" },
                    ],
                });
            }
            legendChildren.Add(strip);
        }

        // Interactive group rows (matching TKCode.Arc's ChordLegendRow: 34px height, 8px radius, swatch + label + tabular outbound total)
        var rowsCol = new Div { Class = "flex flex-col gap-0.5" };
        rowsCol.Attributes["data-slot"] = "arc-chord-legend";

        int lockedIdx = EffectiveLockedGroupIndex;
        for (int i = 0; i < _model.Groups.Count; i++)
        {
            var g = _model.Groups[i];
            int groupIdx = i;
            string gid = g.Id;
            bool isIsolated = string.Equals(gid, activeId, StringComparison.Ordinal);
            bool dimmed = lockedIdx >= 0 && lockedIdx != i;
            var hue = ChordDiagramRenderer.GroupColor(tokens, _model, i);

            string rowStyle = isIsolated
                ? string.Format(
                    CultureInfo.InvariantCulture,
                    "background-color: {0}; border-color: {1};",
                    AdvChartParts.CssColor(Oklch.WithAlpha(hue, 0.12)),
                    AdvChartParts.CssColor(Oklch.WithAlpha(hue, 0.35)))
                : "";

            var btn = new UIButton
            {
                Style = rowStyle,
                Class = AdvChartParts.Cn(
                    "flex h-[34px] w-full items-center justify-between gap-2 rounded-[8px] border px-2 text-[13px] transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isIsolated
                        ? "text-foreground font-medium"
                        : "border-transparent hover:bg-surface-muted/70 text-foreground",
                    dimmed ? "opacity-55" : "opacity-100"),
                OnClick = _ => ToggleFromLegend(groupIdx),
                OnPointerEnter = _ => SetLegendHover(groupIdx, entered: true),
                OnPointerLeave = _ => SetLegendHover(groupIdx, entered: false),
                OnFocus = _ => SetLegendFocus(groupIdx, focused: true),
                OnBlur = _ => SetLegendFocus(groupIdx, focused: false),
                OnKeyDown = e => OnLegendRowKeyDown(e, groupIdx),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 min-w-0",
                        Children =
                        [
                            new Div
                            {
                                Class = "size-2.5 rounded-pill shrink-0",
                                Style = "background-color: " + AdvChartParts.CssColor(hue) + ";",
                            },
                            new UIText(g.Label)
                            {
                                Class = isIsolated ? "truncate font-medium text-foreground" : "truncate text-foreground",
                            },
                        ],
                    },
                    new UIText(Format(g.Sent))
                    {
                        Class = isIsolated
                            ? "shrink-0 font-medium tabular-nums text-foreground"
                            : "shrink-0 tabular-nums text-secondary",
                    },
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-chord-legend-row";
            btn.Attributes["data-group-id"] = gid;
            btn.Attributes["aria-pressed"] = isIsolated ? "true" : "false";
            btn.Attributes["aria-label"] = $"{g.Label}, sends {Format(g.Sent)}, receives {Format(g.Received)}";
            rowsCol.Children.Add(btn);
        }

        legendChildren.Add(rowsCol);
        return new Div
        {
            Class = "flex flex-col min-w-[200px] max-w-[280px] flex-1",
            Children = legendChildren,
        };
    }

    // ---- model rebuild & velocity-preserving spring morphing ---------------------------------------------------

    private void SyncModelIfNeeded(ArcDesignTokens tokens)
    {
        int fingerprint = ComputeDataFingerprint(Groups, Matrix, Categories, PadAngle);
        bool unchanged = _hasInitialModel
            && ReferenceEquals(_lastGroupsRef, Groups)
            && ReferenceEquals(_lastMatrixRef, Matrix)
            && ReferenceEquals(_lastCategoriesRef, Categories)
            && Math.Abs(_lastPadAngle - PadAngle) <= 1e-12
            && _lastDataFingerprint == fingerprint;
        if (unchanged)
        {
            return;
        }

        _lastGroupsRef = Groups;
        _lastMatrixRef = Matrix;
        _lastCategoriesRef = Categories;
        _lastPadAngle = PadAngle;
        _lastDataFingerprint = fingerprint;

        RebuildModel(tokens, animate: _hasInitialModel && CanAnimate);
        _hasInitialModel = true;
    }

    private static int ComputeDataFingerprint(
        IReadOnlyList<ChordGroup>? groups,
        IReadOnlyList<IReadOnlyList<double>>? matrix,
        IReadOnlyList<ChordCategory>? categories,
        double padAngle)
    {
        var hc = new HashCode();
        hc.Add(padAngle);
        if (groups is not null)
        {
            hc.Add(groups.Count);
            for (int i = 0; i < groups.Count; i++)
            {
                var g = groups[i];
                if (g is null) continue;
                hc.Add(g.Id, StringComparer.Ordinal);
                hc.Add(g.Label, StringComparer.Ordinal);
                hc.Add(g.Category, StringComparer.Ordinal);
                hc.Add(g.Color);
            }
        }
        if (categories is not null)
        {
            hc.Add(categories.Count);
            for (int i = 0; i < categories.Count; i++)
            {
                var c = categories[i];
                if (c is null) continue;
                hc.Add(c.Id, StringComparer.Ordinal);
                hc.Add(c.Label, StringComparer.Ordinal);
                hc.Add(c.Color);
            }
        }
        if (matrix is not null)
        {
            hc.Add(matrix.Count);
            for (int i = 0; i < matrix.Count; i++)
            {
                var row = matrix[i];
                if (row is null) continue;
                hc.Add(row.Count);
                for (int j = 0; j < row.Count; j++)
                {
                    hc.Add(row[j]);
                }
            }
        }
        return hc.ToHashCode();
    }

    private void RebuildModel(ArcDesignTokens tokens, bool animate)
    {
        var previousGroups = new Dictionary<string, (double Start, double End, double Alpha, double VStart, double VEnd, double VAlpha, ChordArcDrawItem Item)>(StringComparer.Ordinal);
        var previousRibbons = new Dictionary<string, (double SA0, double SA1, double TA0, double TA1, double Alpha, double VSA0, double VSA1, double VTA0, double VTA1, double VAlpha, ChordRibbonDrawItem Item)>(StringComparer.Ordinal);

        var oldValues = _springs.Values;
        var oldVelocities = _springs.Velocities;
        int oldArcBase = _arcItems.Count * ChordLayoutModel.ArcSlots;

        for (int i = 0; i < _arcItems.Count; i++)
        {
            int at = i * ChordLayoutModel.ArcSlots;
            if (at + 2 < oldValues.Length)
            {
                var item = _arcItems[i];
                if (item.GroupIndex >= 0 || oldValues[at + 2] > 0.01)
                {
                    previousGroups[item.Id] = (
                        oldValues[at], oldValues[at + 1], oldValues[at + 2],
                        oldVelocities[at], oldVelocities[at + 1], oldVelocities[at + 2],
                        item);
                }
            }
        }

        for (int i = 0; i < _ribbonItems.Count; i++)
        {
            int at = oldArcBase + i * ChordLayoutModel.RibbonSlots;
            if (at + 4 < oldValues.Length)
            {
                var item = _ribbonItems[i];
                if (item.RibbonIndex >= 0 || oldValues[at + 4] > 0.01)
                {
                    previousRibbons[item.Key] = (
                        oldValues[at], oldValues[at + 1], oldValues[at + 2], oldValues[at + 3], oldValues[at + 4],
                        oldVelocities[at], oldVelocities[at + 1], oldVelocities[at + 2], oldVelocities[at + 3], oldVelocities[at + 4],
                        item);
                }
            }
        }

        string? keyGroupId = _keyGroup >= 0 && _keyGroup < _model.Groups.Count ? _model.Groups[_keyGroup].Id : null;
        string? keyRibbonKey = _keyRibbon >= 0 && _keyRibbon < _model.Ribbons.Count ? _model.Ribbons[_keyRibbon].Key : null;

        _model = ChordLayoutModel.Build(Groups, Matrix, Categories, PadAngle);

        // Live arcs + leaving ghosts when morphing
        var newArcs = new List<ChordArcDrawItem>(_model.Groups.Count);
        var survivingGroupIds = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < _model.Groups.Count; i++)
        {
            var group = _model.Groups[i];
            survivingGroupIds.Add(group.Id);
            if (previousGroups.TryGetValue(group.Id, out var prev))
            {
                var reused = prev.Item;
                reused.Label = group.Label;
                reused.GroupIndex = i;
                reused.CategoryIndex = group.CategoryIndex;
                reused.ColorSlot = i;
                reused.ExplicitColor = group.Source.Color;
                newArcs.Add(reused);
            }
            else
            {
                newArcs.Add(new ChordArcDrawItem
                {
                    Id = group.Id,
                    Label = group.Label,
                    GroupIndex = i,
                    CategoryIndex = group.CategoryIndex,
                    ColorSlot = i,
                    ExplicitColor = group.Source.Color,
                });
            }
        }

        if (animate)
        {
            foreach (var (id, prev) in previousGroups)
            {
                if (!survivingGroupIds.Contains(id) && prev.Alpha > 0.01)
                {
                    prev.Item.GroupIndex = -1;
                    newArcs.Add(prev.Item);
                }
            }
        }

        // Live ribbons + leaving ghosts when morphing
        var newRibbons = new List<ChordRibbonDrawItem>(_model.Ribbons.Count);
        var survivingRibbonKeys = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < _model.Ribbons.Count; i++)
        {
            var ribbon = _model.Ribbons[i];
            var dominant = _model.Groups[ribbon.DominantGroup];
            var ga = _model.Groups[ribbon.GroupA];
            var gb = _model.Groups[ribbon.GroupB];
            survivingRibbonKeys.Add(ribbon.Key);
            if (previousRibbons.TryGetValue(ribbon.Key, out var prev))
            {
                var reused = prev.Item;
                reused.GroupAId = ribbon.GroupAId;
                reused.GroupBId = ribbon.GroupBId;
                reused.RibbonIndex = i;
                reused.GroupA = ribbon.GroupA;
                reused.GroupB = ribbon.GroupB;
                reused.DominantGroup = ribbon.DominantGroup;
                reused.ColorCategoryIndex = dominant.CategoryIndex;
                reused.ColorSlot = dominant.Index;
                reused.ExplicitColor = dominant.Source.Color;
                reused.GroupACategoryIndex = ga.CategoryIndex;
                reused.GroupBCategoryIndex = gb.CategoryIndex;
                reused.GroupAExplicitColor = ga.Source.Color;
                reused.GroupBExplicitColor = gb.Source.Color;
                newRibbons.Add(reused);
            }
            else
            {
                newRibbons.Add(new ChordRibbonDrawItem
                {
                    Key = ribbon.Key,
                    GroupAId = ribbon.GroupAId,
                    GroupBId = ribbon.GroupBId,
                    RibbonIndex = i,
                    GroupA = ribbon.GroupA,
                    GroupB = ribbon.GroupB,
                    DominantGroup = ribbon.DominantGroup,
                    ColorCategoryIndex = dominant.CategoryIndex,
                    ColorSlot = dominant.Index,
                    ExplicitColor = dominant.Source.Color,
                    GroupACategoryIndex = ga.CategoryIndex,
                    GroupBCategoryIndex = gb.CategoryIndex,
                    GroupAExplicitColor = ga.Source.Color,
                    GroupBExplicitColor = gb.Source.Color,
                });
            }
        }

        if (animate)
        {
            foreach (var (key, prev) in previousRibbons)
            {
                if (!survivingRibbonKeys.Contains(key) && prev.Alpha > 0.01)
                {
                    prev.Item.RibbonIndex = -1;
                    prev.Item.GroupA = -1;
                    prev.Item.GroupB = -1;
                    newRibbons.Add(prev.Item);
                }
            }
        }

        _arcItems.Clear();
        _arcItems.AddRange(newArcs);
        _ribbonItems.Clear();
        _ribbonItems.AddRange(newRibbons);

        int arcCount = _arcItems.Count;
        int ribbonCount = _ribbonItems.Count;
        int newArcBase = arcCount * ChordLayoutModel.ArcSlots;
        int totalSlots = newArcBase + ribbonCount * ChordLayoutModel.RibbonSlots;
        _target = totalSlots == 0 ? [] : new double[totalSlots];

        for (int i = 0; i < arcCount; i++)
        {
            int at = i * ChordLayoutModel.ArcSlots;
            var item = _arcItems[i];
            if (item.GroupIndex >= 0)
            {
                var group = _model.Groups[item.GroupIndex];
                _target[at] = group.StartAngle;
                _target[at + 1] = group.EndAngle;
                _target[at + 2] = group.SweepAngle > 1e-6 ? 1.0 : 0.0;
            }
            else if (previousGroups.TryGetValue(item.Id, out var prev))
            {
                double mid = (prev.Start + prev.End) * 0.5;
                _target[at] = mid;
                _target[at + 1] = mid;
                _target[at + 2] = 0.0;
            }
        }

        for (int i = 0; i < ribbonCount; i++)
        {
            int at = newArcBase + i * ChordLayoutModel.RibbonSlots;
            var item = _ribbonItems[i];
            if (item.RibbonIndex >= 0)
            {
                var ribbon = _model.Ribbons[item.RibbonIndex];
                _target[at] = ribbon.SourceStartAngle;
                _target[at + 1] = ribbon.SourceEndAngle;
                _target[at + 2] = ribbon.TargetStartAngle;
                _target[at + 3] = ribbon.TargetEndAngle;
                _target[at + 4] = 1.0;
            }
            else if (previousRibbons.TryGetValue(item.Key, out var prev))
            {
                double midA = (prev.SA0 + prev.SA1) * 0.5;
                double midB = (prev.TA0 + prev.TA1) * 0.5;
                _target[at] = midA;
                _target[at + 1] = midA;
                _target[at + 2] = midB;
                _target[at + 3] = midB;
                _target[at + 4] = 0.0;
            }
        }

        var target = _target;
        _springs.Reshape(totalSlots, (values, velocities) =>
        {
            for (int i = 0; i < arcCount; i++)
            {
                int at = i * ChordLayoutModel.ArcSlots;
                var item = _arcItems[i];
                if (animate && previousGroups.TryGetValue(item.Id, out var prev))
                {
                    values[at] = prev.Start;
                    values[at + 1] = prev.End;
                    values[at + 2] = prev.Alpha;
                    velocities[at] = prev.VStart;
                    velocities[at + 1] = prev.VEnd;
                    velocities[at + 2] = prev.VAlpha;
                }
                else if (animate)
                {
                    double mid = (target[at] + target[at + 1]) * 0.5;
                    values[at] = mid;
                    values[at + 1] = mid;
                    values[at + 2] = 0.0;
                }
                else
                {
                    values[at] = target[at];
                    values[at + 1] = target[at + 1];
                    values[at + 2] = target[at + 2];
                }
            }

            for (int i = 0; i < ribbonCount; i++)
            {
                int at = newArcBase + i * ChordLayoutModel.RibbonSlots;
                var item = _ribbonItems[i];
                if (animate && previousRibbons.TryGetValue(item.Key, out var prev))
                {
                    bool sameOrder = string.Equals(prev.Item.GroupAId, item.GroupAId, StringComparison.Ordinal);
                    if (sameOrder)
                    {
                        values[at] = prev.SA0;
                        values[at + 1] = prev.SA1;
                        values[at + 2] = prev.TA0;
                        values[at + 3] = prev.TA1;
                        velocities[at] = prev.VSA0;
                        velocities[at + 1] = prev.VSA1;
                        velocities[at + 2] = prev.VTA0;
                        velocities[at + 3] = prev.VTA1;
                    }
                    else
                    {
                        values[at] = prev.TA0;
                        values[at + 1] = prev.TA1;
                        values[at + 2] = prev.SA0;
                        values[at + 3] = prev.SA1;
                        velocities[at] = prev.VTA0;
                        velocities[at + 1] = prev.VTA1;
                        velocities[at + 2] = prev.VSA0;
                        velocities[at + 3] = prev.VSA1;
                    }
                    values[at + 4] = prev.Alpha;
                    velocities[at + 4] = prev.VAlpha;
                }
                else if (animate)
                {
                    double midA = (target[at] + target[at + 1]) * 0.5;
                    double midB = (target[at + 2] + target[at + 3]) * 0.5;
                    values[at] = midA;
                    values[at + 1] = midA;
                    values[at + 2] = midB;
                    values[at + 3] = midB;
                    values[at + 4] = 0.0;
                }
                else
                {
                    values[at] = target[at];
                    values[at + 1] = target[at + 1];
                    values[at + 2] = target[at + 2];
                    values[at + 3] = target[at + 3];
                    values[at + 4] = target[at + 4];
                }
            }
        });

        _hoverGroup = -1;
        _hoverRibbon = -1;
        _legendHoverGroup = -1;
        _legendFocusGroup = -1;
        _keyGroup = keyGroupId is not null && _model.GroupById.TryGetValue(keyGroupId, out int kg) ? kg : -1;
        _keyRibbon = _keyGroup >= 0 && keyRibbonKey is not null && _model.RibbonByKey.TryGetValue(keyRibbonKey, out int kr)
            && _model.Ribbons[kr].Connects(_keyGroup)
            ? kr
            : -1;
        _tipSignature = null;

        _renderer.RefreshLabelFits(_lastTextEngine, tokens, _model, _arcItems, in _metrics);

        if (animate)
        {
            _ringReveal.Jump(1.0);
            _ribbonReveal.Jump(1.0);
            _springs.AnimateTo(_target);
            EnsureLoop();
        }
        else
        {
            _ringReveal.Jump(1.0);
            _ribbonReveal.Jump(1.0);
            _springs.Jump(_target);
            PruneGhosts();
        }
    }

    private void PruneGhosts()
    {
        int liveArcs = _model.Groups.Count;
        int liveRibbons = _model.Ribbons.Count;
        if (_arcItems.Count <= liveArcs && _ribbonItems.Count <= liveRibbons)
        {
            return;
        }
        if (_arcItems.Count > liveArcs)
        {
            _arcItems.RemoveRange(liveArcs, _arcItems.Count - liveArcs);
        }
        if (_ribbonItems.Count > liveRibbons)
        {
            _ribbonItems.RemoveRange(liveRibbons, _ribbonItems.Count - liveRibbons);
        }

        int newArcBase = liveArcs * ChordLayoutModel.ArcSlots;
        var compact = new double[newArcBase + liveRibbons * ChordLayoutModel.RibbonSlots];
        for (int i = 0; i < liveArcs; i++)
        {
            int at = i * ChordLayoutModel.ArcSlots;
            var group = _model.Groups[i];
            compact[at] = group.StartAngle;
            compact[at + 1] = group.EndAngle;
            compact[at + 2] = group.SweepAngle > 1e-6 ? 1.0 : 0.0;
        }
        for (int i = 0; i < liveRibbons; i++)
        {
            int at = newArcBase + i * ChordLayoutModel.RibbonSlots;
            var ribbon = _model.Ribbons[i];
            compact[at] = ribbon.SourceStartAngle;
            compact[at + 1] = ribbon.SourceEndAngle;
            compact[at + 2] = ribbon.TargetStartAngle;
            compact[at + 3] = ribbon.TargetEndAngle;
            compact[at + 4] = 1.0;
        }
        _target = compact;
        _springs.Jump(compact);
    }

    // ---- DrawingSurface painting & zero-DOM-rebuild motion loop ------------------------------------------------

    private void OnSurfaceBoxChanged(Rect box, float scale)
    {
        if (box.Width > 1f && box.Height > 1f)
        {
            _surfaceBox = new Rect(0f, 0f, box.Width, box.Height);
            var tokens = ArcThemeManager.Tokens;
            _metrics = ChordDiagramRenderer.ComputeMetrics(_surfaceBox, tokens.TypeXS, ArcThickness, ArcCornerRadius, RibbonInset, LabelGap);
            _renderer.RefreshLabelFits(_lastTextEngine, tokens, _model, _arcItems, in _metrics);
            SyncTooltip();
            InvalidateSurfacePaint();
        }
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        var box = ctx.ContentBox;
        if (box.Width <= 2f || box.Height <= 2f)
        {
            return;
        }

        _lastTextEngine = ctx.TextEngine;
        var tokens = ArcThemeManager.Tokens;
        _surfaceBox = box;
        _metrics = ChordDiagramRenderer.ComputeMetrics(box, tokens.TypeXS, ArcThickness, ArcCornerRadius, RibbonInset, LabelGap);

        // Re-measure tooltip with actual TextEngine if open
        if (_tooltipOpen && _tooltipRows.Count > 0)
        {
            var measured = _renderer.MeasureTooltip(ctx.TextEngine, _tooltipRows);
            if (MathF.Abs(measured.Width - _tooltipSize.Width) > 0.5f || MathF.Abs(measured.Height - _tooltipSize.Height) > 0.5f)
            {
                _tooltipSize = measured;
                RepositionTooltip(jumpIfClosed: false);
            }
        }

        ResolveVisualIsolation(out int isolatedGroup, out int focusedRibbon);

        // Copy spring span into array view only via ReadOnlyMemory from underlying array — zero allocation
        var valuesCopy = _springs.Values;
        double[] valuesArray = valuesCopy.Length == 0 ? [] : GetSpringBackingBuffer(valuesCopy);

        var paintState = new ChordDiagramRenderer.PaintState
        {
            Tokens = tokens,
            Model = _model,
            ArcItems = _arcItems,
            RibbonItems = _ribbonItems,
            SpringValues = valuesArray,
            Metrics = _metrics,
            RibbonColorMode = RibbonColorMode,
            EmptyLabel = EmptyLabel,
            IsolatedGroup = isolatedGroup,
            FocusedRibbon = focusedRibbon,
            Dim = _dim.Value,
            RingReveal = _ringReveal.Value,
            RibbonReveal = _ribbonReveal.Value,
            ShowFocusRing = _focusVisible && _isRingFocused,
            KeyGroup = _keyGroup,
            KeyRibbon = _keyRibbon,
            TooltipRows = _tooltipRows,
            TooltipOrigin = _tooltipPosition.Value,
            TooltipSize = _tooltipSize,
            TooltipPresence = _tooltipPresence.Value,
        };

        _renderer.Render(ctx.DrawingContext, ctx.TextEngine, in paintState);
    }

    private double[] _paintSpringBuffer = [];

    private double[] GetSpringBackingBuffer(ReadOnlySpan<double> values)
    {
        if (_paintSpringBuffer.Length != values.Length)
        {
            _paintSpringBuffer = new double[values.Length];
        }
        values.CopyTo(_paintSpringBuffer);
        return _paintSpringBuffer;
    }

    private void InvalidateSurfacePaint()
    {
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void EnsureLoop()
    {
        if (_loopTimer is not null || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _loopTimer = clock.Schedule(ChordDiagramMotionSpecs.FrameInterval, OnMotionTick);
    }

    private void StopLoop()
    {
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastTickTime = false;
    }

    private void OnMotionTick()
    {
        _loopTimer = null;
        if (!IsMounted)
        {
            return;
        }
        if (!CanAnimate)
        {
            SnapMotionToTargets();
            InvalidateSurfacePaint();
            return;
        }

        double dt = ChordDiagramMotionSpecs.FrameInterval.TotalSeconds;
        if (Root?.Clock is { } clock)
        {
            var now = clock.Now;
            if (_hasLastTickTime)
            {
                double elapsed = (now - _lastTickTime).TotalSeconds;
                if (elapsed > 1e-6) dt = elapsed;
            }
            _lastTickTime = now;
            _hasLastTickTime = true;
        }

        double clampedDt = Math.Clamp(dt, 0.0, ChordDiagramMotionSpecs.MaxFrameDt);
        double remaining = clampedDt;
        bool wasMorphing = _springs.IsAnimating;
        bool stillMoving = false;

        while (remaining > 1e-6)
        {
            double step = Math.Min(remaining, ChordDiagramMotionSpecs.FixedDt);
            remaining -= step;
            stillMoving = StepAllMotion(step);
        }

        if (wasMorphing && !_springs.IsAnimating)
        {
            PruneGhosts();
            _renderer.RefreshLabelFits(_lastTextEngine, ArcThemeManager.Tokens, _model, _arcItems, in _metrics);
        }

        InvalidateSurfacePaint();

        if (stillMoving && Root?.Clock is { } nextClock)
        {
            _loopTimer = nextClock.Schedule(ChordDiagramMotionSpecs.FrameInterval, OnMotionTick);
        }
        else
        {
            _hasLastTickTime = false;
        }
    }

    private bool StepAllMotion(double dt)
    {
        bool moving = false;
        moving |= _springs.Step(ChordDiagramMotionSpecs.MorphSpring, dt);
        moving |= _ringReveal.Step(ChordDiagramMotionSpecs.RingRevealSpring, dt);
        moving |= _ribbonReveal.Step(ChordDiagramMotionSpecs.RibbonRevealSpring, dt);
        moving |= _dim.Step(dt);
        moving |= _tooltipPresence.Step(dt);
        moving |= _tooltipPosition.Step(ChordDiagramMotionSpecs.TooltipFollowSpring, dt);
        return moving;
    }

    private void SnapMotionToTargets()
    {
        _springs.Jump(_target);
        PruneGhosts();
        _ringReveal.Jump(_ringReveal.Target);
        _ribbonReveal.Jump(_ribbonReveal.Target);
        _dim.Jump(_dim.Target);
        _tooltipPresence.Jump(_tooltipPresence.Target);
        _tooltipPosition.Jump(_tooltipPosition.Target);
    }

    // ---- visual isolation & hit testing ------------------------------------------------------------------------

    internal void ResolveVisualIsolation(out int isolatedGroup, out int focusedRibbon)
    {
        int locked = EffectiveLockedGroupIndex;
        if (_hoverRibbon >= 0 && _hoverRibbon < _model.Ribbons.Count)
        {
            focusedRibbon = _hoverRibbon;
            isolatedGroup = locked >= 0 && _model.Ribbons[_hoverRibbon].Connects(locked) ? locked : -1;
            return;
        }
        if (_hoverGroup >= 0 && _hoverGroup < _model.Groups.Count)
        {
            isolatedGroup = _hoverGroup;
            focusedRibbon = -1;
            return;
        }
        if (_legendHoverGroup >= 0 && _legendHoverGroup < _model.Groups.Count)
        {
            isolatedGroup = _legendHoverGroup;
            focusedRibbon = -1;
            return;
        }
        if (_legendFocusGroup >= 0 && _legendFocusGroup < _model.Groups.Count)
        {
            isolatedGroup = _legendFocusGroup;
            focusedRibbon = -1;
            return;
        }
        if (_keyRibbon >= 0 && _keyRibbon < _model.Ribbons.Count)
        {
            isolatedGroup = _keyGroup >= 0 && _keyGroup < _model.Groups.Count ? _keyGroup : -1;
            focusedRibbon = _keyRibbon;
            return;
        }
        if (_keyGroup >= 0 && _keyGroup < _model.Groups.Count)
        {
            isolatedGroup = _keyGroup;
            focusedRibbon = -1;
            return;
        }
        if (locked >= 0)
        {
            isolatedGroup = locked;
            focusedRibbon = -1;
            return;
        }
        isolatedGroup = -1;
        focusedRibbon = -1;
    }

    private void SyncDim(bool instant)
    {
        ResolveVisualIsolation(out int isolatedGroup, out int focusedRibbon);
        double target = isolatedGroup >= 0 || focusedRibbon >= 0 ? 1.0 : 0.0;
        if (!instant && CanAnimate)
        {
            _dim.AnimateTo(target);
            if (_dim.IsAnimating)
            {
                EnsureLoop();
            }
        }
        else
        {
            _dim.Jump(target);
        }
    }

    /// <summary>Picks the outer arc or chord ribbon under a local surface point (1:1 with TKCode.Arc's <c>Pick</c>).</summary>
    public ChordHitTarget Pick(Point point)
    {
        if (_model.IsEmpty || _metrics.OuterRadius <= 0.0)
        {
            return new ChordHitTarget(-1, -1);
        }
        double dx = point.X - _metrics.Center.X;
        double dy = point.Y - _metrics.Center.Y;
        double distance = Math.Sqrt(dx * dx + dy * dy);
        if (distance > _metrics.OuterRadius + 4.0)
        {
            return new ChordHitTarget(-1, -1);
        }

        double angle = Math.Atan2(dx, -dy);
        if (angle < 0.0)
        {
            angle += ChordLayoutModel.Tau;
        }

        var values = _springs.Values;
        int liveGroups = Math.Min(_arcItems.Count, _model.Groups.Count);
        if (distance >= _metrics.InnerRadius - 2.0 && distance <= _metrics.OuterRadius + 4.0)
        {
            for (int i = 0; i < liveGroups; i++)
            {
                int at = i * ChordLayoutModel.ArcSlots;
                if (at + 2 < values.Length && values[at + 2] > 0.5 && angle >= values[at] && angle <= values[at + 1])
                {
                    return new ChordHitTarget(i, -1);
                }
            }
        }

        if (distance <= _metrics.RibbonRadius + 2.0)
        {
            int arcBase = _arcItems.Count * ChordLayoutModel.ArcSlots;
            int liveRibbons = Math.Min(_ribbonItems.Count, _model.Ribbons.Count);
            int locked = EffectiveLockedGroupIndex;
            int bestRibbon = -1;
            bool bestConnected = false;
            double bestTotal = double.PositiveInfinity;

            for (int i = 0; i < liveRibbons; i++)
            {
                int at = arcBase + i * ChordLayoutModel.RibbonSlots;
                if (at + 4 >= values.Length || values[at + 4] <= 0.5)
                {
                    continue;
                }
                if (!ChordLayoutModel.ContainsRibbonPoint(point, _metrics.Center, _metrics.RibbonRadius, values[at], values[at + 1], values[at + 2], values[at + 3]))
                {
                    continue;
                }
                var ribbon = _model.Ribbons[i];
                bool connected = locked >= 0 && ribbon.Connects(locked);
                if (bestRibbon < 0 || (connected && !bestConnected) || (connected == bestConnected && ribbon.Total < bestTotal))
                {
                    bestRibbon = i;
                    bestConnected = connected;
                    bestTotal = ribbon.Total;
                }
            }
            if (bestRibbon >= 0)
            {
                return new ChordHitTarget(-1, bestRibbon);
            }
        }

        return new ChordHitTarget(-1, -1);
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

    // ---- pointer interaction (ZERO DOM rebuilds on hover) ------------------------------------------------------

    private void OnSurfacePointerMove(PointerEvent e)
    {
        if (_model.IsEmpty || !TryGetLocalPoint(e, out var pt))
        {
            return;
        }
        var hit = Pick(pt);
        _pointerAt = hit.IsNone ? null : pt;
        if (_hoverGroup != hit.Group || _hoverRibbon != hit.Ribbon)
        {
            _hoverGroup = hit.Group;
            _hoverRibbon = hit.Ribbon;
            SyncDim(instant: !CanAnimate);
            SyncTooltip();
            InvalidateSurfacePaint();
        }
        else if (!hit.IsNone)
        {
            SyncTooltip();
            InvalidateSurfacePaint();
        }
    }

    private void OnSurfacePointerLeave(PointerEvent e)
    {
        _pointerAt = null;
        if (_hoverGroup >= 0 || _hoverRibbon >= 0)
        {
            _hoverGroup = -1;
            _hoverRibbon = -1;
            SyncDim(instant: !CanAnimate);
            SyncTooltip();
            InvalidateSurfacePaint();
        }
    }

    private void OnSurfacePointerDown(PointerEvent e)
    {
        if (_model.IsEmpty || !TryGetLocalPoint(e, out var pt))
        {
            return;
        }
        _pressedAt = pt;
        _pressedTarget = Pick(pt);
        _hasPressed = true;
    }

    private void OnSurfacePointerUp(PointerEvent e)
    {
        if (!_hasPressed || _model.IsEmpty)
        {
            _hasPressed = false;
            return;
        }
        _hasPressed = false;
        if (!TryGetLocalPoint(e, out var pt))
        {
            return;
        }
        if (MathF.Abs(pt.X - _pressedAt.X) > TapSlop || MathF.Abs(pt.Y - _pressedAt.Y) > TapSlop)
        {
            return;
        }
        var hit = Pick(pt);
        if (hit != _pressedTarget)
        {
            return;
        }

        if (hit.Group >= 0 && hit.Group < _model.Groups.Count)
        {
            string id = _model.Groups[hit.Group].Id;
            string? next = string.Equals(_activeGroupId.Peek(), id, StringComparison.Ordinal) ? null : id;
            SetActiveGroup(next, ChordActiveGroupChangeSource.Arc);
        }
        else if (hit.Ribbon >= 0 && hit.Ribbon < _model.Ribbons.Count)
        {
            var ribbon = _model.Ribbons[hit.Ribbon];
            string dominantId = _model.Groups[ribbon.DominantGroup].Id;
            string otherId = _model.Groups[ribbon.Other(ribbon.DominantGroup)].Id;
            string? cur = _activeGroupId.Peek();
            string? next = string.Equals(cur, dominantId, StringComparison.Ordinal)
                ? otherId
                : string.Equals(cur, otherId, StringComparison.Ordinal)
                    ? null
                    : dominantId;
            SetActiveGroup(next, ChordActiveGroupChangeSource.Ribbon);
        }
        else if (_surfaceBox.Contains(pt) && _activeGroupId.Peek() is not null)
        {
            SetActiveGroup(null, ChordActiveGroupChangeSource.Arc);
        }
    }

    // ---- legend interaction (hover/focus = ZERO DOM rebuilds) --------------------------------------------------

    private void ToggleFromLegend(int groupIndex)
    {
        if (groupIndex < 0 || groupIndex >= _model.Groups.Count)
        {
            return;
        }
        string id = _model.Groups[groupIndex].Id;
        string? next = string.Equals(_activeGroupId.Peek(), id, StringComparison.Ordinal) ? null : id;
        SetActiveGroup(next, ChordActiveGroupChangeSource.Legend);
    }

    private void SetLegendHover(int groupIndex, bool entered)
    {
        int next = entered ? groupIndex : (_legendHoverGroup == groupIndex ? -1 : _legendHoverGroup);
        if (_legendHoverGroup == next)
        {
            return;
        }
        _legendHoverGroup = next;
        SyncDim(instant: !CanAnimate);
        InvalidateSurfacePaint();
    }

    private void SetLegendFocus(int groupIndex, bool focused)
    {
        int next = focused ? groupIndex : (_legendFocusGroup == groupIndex ? -1 : _legendFocusGroup);
        if (_legendFocusGroup == next)
        {
            return;
        }
        _legendFocusGroup = next;
        SyncDim(instant: !CanAnimate);
        InvalidateSurfacePaint();
    }

    private void OnLegendRowKeyDown(KeyEvent e, int groupIndex)
    {
        if (e.Key == "Escape" && _activeGroupId.Peek() is not null)
        {
            e.PreventDefault();
            SetActiveGroup(null, ChordActiveGroupChangeSource.Keyboard);
        }
        else if (e.Key is "Enter" or " " or "Space")
        {
            e.PreventDefault();
            ToggleFromLegend(groupIndex);
        }
    }

    // ---- keyboard navigation on the ring (1:1 with TKCode.Arc) -------------------------------------------------

    private void OnSurfaceFocus(FocusEvent e)
    {
        if (_model.IsEmpty)
        {
            return;
        }
        _isRingFocused = true;
        _focusVisible = true;
        if (_keyGroup < 0)
        {
            int initial = EffectiveLockedGroupIndex >= 0 ? EffectiveLockedGroupIndex : FirstVisibleGroup();
            SetKeyTarget(initial, -1);
        }
        else
        {
            InvalidateSurfacePaint();
        }
    }

    private void OnSurfaceBlur(FocusEvent e)
    {
        _isRingFocused = false;
        _focusVisible = false;
        SetKeyTarget(-1, -1);
    }

    private void OnSurfaceKeyDown(KeyEvent e)
    {
        if (_model.IsEmpty)
        {
            return;
        }
        int count = _model.Groups.Count;
        if (count == 0)
        {
            return;
        }

        switch (e.Key)
        {
            case "ArrowRight":
            case "ArrowLeft":
            {
                e.PreventDefault();
                _isRingFocused = true;
                _focusVisible = true;
                int step = e.Key == "ArrowRight" ? 1 : -1;
                int next = _keyGroup < 0
                    ? (e.Key == "ArrowRight" ? FirstVisibleGroup() : count - 1)
                    : ((_keyGroup + step) % count + count) % count;
                SetKeyTarget(next, -1);
                break;
            }
            case "Home":
            case "End":
            {
                e.PreventDefault();
                _isRingFocused = true;
                _focusVisible = true;
                SetKeyTarget(e.Key == "Home" ? 0 : count - 1, -1);
                break;
            }
            case "ArrowDown":
            case "ArrowUp":
            {
                e.PreventDefault();
                _isRingFocused = true;
                _focusVisible = true;
                int groupIndex = _keyGroup >= 0
                    ? _keyGroup
                    : (EffectiveLockedGroupIndex >= 0 ? EffectiveLockedGroupIndex : FirstVisibleGroup());
                if (groupIndex < 0 || groupIndex >= count)
                {
                    break;
                }
                var ribbons = _model.Groups[groupIndex].RibbonIndices;
                if (ribbons.Length == 0)
                {
                    SetKeyTarget(groupIndex, -1);
                    break;
                }
                int nextRibbon;
                if (_keyRibbon < 0)
                {
                    nextRibbon = e.Key == "ArrowDown" ? ribbons[0] : ribbons[^1];
                }
                else
                {
                    int pos = Array.IndexOf(ribbons, _keyRibbon);
                    if (pos < 0)
                    {
                        nextRibbon = ribbons[0];
                    }
                    else
                    {
                        int delta = e.Key == "ArrowDown" ? 1 : ribbons.Length - 1;
                        nextRibbon = ribbons[(pos + delta) % ribbons.Length];
                    }
                }
                SetKeyTarget(groupIndex, nextRibbon);
                break;
            }
            case "Enter":
            case " ":
            case "Space":
            {
                e.PreventDefault();
                _isRingFocused = true;
                _focusVisible = true;
                int groupIndex = _keyGroup >= 0 ? _keyGroup : FirstVisibleGroup();
                if (groupIndex >= 0 && groupIndex < count)
                {
                    string id = _model.Groups[groupIndex].Id;
                    string? next = string.Equals(_activeGroupId.Peek(), id, StringComparison.Ordinal) ? null : id;
                    SetActiveGroup(next, ChordActiveGroupChangeSource.Keyboard);
                }
                break;
            }
            case "Escape":
            {
                if (_keyRibbon >= 0)
                {
                    e.PreventDefault();
                    SetKeyTarget(_keyGroup, -1);
                }
                else if (_activeGroupId.Peek() is not null || _keyGroup >= 0 || _hoverGroup >= 0 || _hoverRibbon >= 0)
                {
                    e.PreventDefault();
                    _hoverGroup = -1;
                    _hoverRibbon = -1;
                    _keyGroup = -1;
                    _keyRibbon = -1;
                    SetActiveGroup(null, ChordActiveGroupChangeSource.Keyboard);
                    SyncDim(instant: !CanAnimate);
                    SyncTooltip();
                    InvalidateSurfacePaint();
                }
                break;
            }
        }
    }

    private int FirstVisibleGroup()
    {
        for (int i = 0; i < _model.Groups.Count; i++)
        {
            if (_model.Groups[i].Sent > 0.0 || _model.Groups[i].Received > 0.0)
            {
                return i;
            }
        }
        return _model.Groups.Count > 0 ? 0 : -1;
    }

    private void SetKeyTarget(int groupIndex, int ribbonIndex)
    {
        if (_keyGroup == groupIndex && _keyRibbon == ribbonIndex)
        {
            InvalidateSurfacePaint();
            return;
        }
        _keyGroup = groupIndex;
        _keyRibbon = ribbonIndex;
        SyncDim(instant: !CanAnimate);
        SyncTooltip();
        InvalidateSurfacePaint();
    }

    // ---- gliding in-ring tooltip (1:1 with TKCode.Arc) ---------------------------------------------------------

    private int _tipGroup = -1;
    private int _tipRibbon = -1;
    private Point? _tipPointer;

    private void SyncTooltip()
    {
        if (_model.IsEmpty || _metrics.OuterRadius <= 0.5 || _surfaceBox.Width <= 1f)
        {
            HideTooltip();
            return;
        }

        int tipGroup = -1;
        int tipRibbon = -1;
        int perspective = -1;
        Point? pointer = null;

        if (_hoverRibbon >= 0 && _hoverRibbon < _model.Ribbons.Count)
        {
            tipRibbon = _hoverRibbon;
            perspective = EffectiveLockedGroupIndex;
            pointer = _pointerAt;
        }
        else if (_hoverGroup >= 0 && _hoverGroup < _model.Groups.Count)
        {
            tipGroup = _hoverGroup;
            pointer = _pointerAt;
        }
        else if (_keyRibbon >= 0 && _keyRibbon < _model.Ribbons.Count)
        {
            tipRibbon = _keyRibbon;
            perspective = _keyGroup;
        }
        else if (_keyGroup >= 0 && _keyGroup < _model.Groups.Count)
        {
            tipGroup = _keyGroup;
        }
        else
        {
            HideTooltip();
            return;
        }

        _tipGroup = tipGroup;
        _tipRibbon = tipRibbon;
        _tipPointer = pointer;

        if (tipRibbon >= 0)
        {
            BuildRibbonTooltip(tipRibbon, perspective);
        }
        else
        {
            BuildGroupTooltip(tipGroup);
        }

        _tooltipSize = _renderer.MeasureTooltip(_lastTextEngine, _tooltipRows);
        RepositionTooltip(jumpIfClosed: true);
    }

    private void RepositionTooltip(bool jumpIfClosed)
    {
        var anchor = ComputeTooltipAnchor(_tipGroup, _tipRibbon, _tipPointer, _tooltipSize);
        var placed = ClampTooltipInsideRing(anchor, _tooltipSize);
        _tooltipRect = new Rect(placed.X, placed.Y, _tooltipSize.Width, _tooltipSize.Height);

        bool animate = CanAnimate;
        if ((jumpIfClosed && !_tooltipOpen && _tooltipPresence.Value <= 0.001) || !animate)
        {
            _tooltipPosition.Jump(placed);
        }
        else
        {
            _tooltipPosition.AnimateTo(placed);
            if (_tooltipPosition.IsAnimating)
            {
                EnsureLoop();
            }
        }

        if (!_tooltipOpen)
        {
            _tooltipOpen = true;
            if (animate)
            {
                _tooltipPresence.AnimateTo(1.0);
                if (_tooltipPresence.IsAnimating)
                {
                    EnsureLoop();
                }
            }
            else
            {
                _tooltipPresence.Jump(1.0);
            }
        }
    }

    private void HideTooltip()
    {
        _tipGroup = -1;
        _tipRibbon = -1;
        _tipPointer = null;
        _tipLines.Clear();
        _tooltipRect = default;
        if (!_tooltipOpen)
        {
            return;
        }
        _tooltipOpen = false;
        if (CanAnimate)
        {
            _tooltipPresence.AnimateTo(0.0);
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

    private void BuildGroupTooltip(int groupIndex)
    {
        var tokens = ArcThemeManager.Tokens;
        var group = _model.Groups[groupIndex];
        string sentText = Format(group.Sent);
        string recvText = Format(group.Received);
        string shareText = $"{FormatPercent(group.SentShare, 1)} of all flows";
        string? categoryLabel = group.CategoryIndex >= 0 && group.CategoryIndex < _model.Categories.Count
            ? _model.Categories[group.CategoryIndex].Label
            : null;
        string signature = $"G|{groupIndex}|{group.Label}|{sentText}|{recvText}|{categoryLabel}|{tokens.IsDark}";
        if (signature == _tipSignature)
        {
            return;
        }
        _tipSignature = signature;
        _tipLines.Clear();
        _tipLines.Add(group.Label);
        _tipLines.Add($"Sends: {sentText}");
        _tipLines.Add($"Receives: {recvText}");
        _tipLines.Add(shareText);

        float xs = (float)tokens.TypeXS;
        float sm = (float)tokens.TypeSM;
        _tooltipRows.Clear();
        _tooltipRows.Add(new ChordTooltipRow
        {
            Swatch = ChordDiagramRenderer.GroupColor(tokens, _model, groupIndex),
            RoundSwatch = true,
            MinHeight = sm * 1.35,
            LeftText = group.Label,
            LeftSize = sm,
            LeftWeight = FontWeight.Medium,
            LeftColor = tokens.Foreground,
            RightText = categoryLabel,
            RightSize = xs,
            RightWeight = FontWeight.Normal,
            RightColor = tokens.TextMuted,
        });
        _tooltipRows.Add(new ChordTooltipRow
        {
            MarginTop = 3.0,
            MinHeight = xs * 1.45,
            LeftText = "Sends",
            LeftSize = xs,
            LeftColor = tokens.TextMuted,
            RightText = sentText,
            RightSize = sm,
            RightWeight = FontWeight.Medium,
            RightColor = tokens.Foreground,
            RightTabular = true,
        });
        _tooltipRows.Add(new ChordTooltipRow
        {
            MinHeight = xs * 1.45,
            LeftText = "Receives",
            LeftSize = xs,
            LeftColor = tokens.TextMuted,
            RightText = recvText,
            RightSize = sm,
            RightWeight = FontWeight.Medium,
            RightColor = tokens.Foreground,
            RightTabular = true,
        });
        _tooltipRows.Add(new ChordTooltipRow
        {
            MarginTop = 2.0,
            MinHeight = xs * 1.4,
            LeftText = shareText,
            LeftSize = xs,
            LeftColor = tokens.TextMuted,
        });
    }

    private void BuildRibbonTooltip(int ribbonIndex, int perspectiveGroup)
    {
        var tokens = ArcThemeManager.Tokens;
        var ribbon = _model.Ribbons[ribbonIndex];
        int first = perspectiveGroup == ribbon.GroupA || perspectiveGroup == ribbon.GroupB
            ? perspectiveGroup
            : ribbon.DominantGroup;
        int second = ribbon.Other(first);
        var g1 = _model.Groups[first];
        var g2 = _model.Groups[second];
        string text1 = Format(ribbon.OutboundFrom(first));
        string text2 = Format(ribbon.OutboundFrom(second));
        string combined = Format(ribbon.Total);
        string signature = $"R|{ribbonIndex}|{first}|{text1}|{text2}|{tokens.IsDark}";
        if (signature == _tipSignature)
        {
            return;
        }
        _tipSignature = signature;
        _tipLines.Clear();
        _tipLines.Add($"{g1.Label} ↔ {g2.Label}");
        _tipLines.Add($"{g1.Label} → {g2.Label}: {text1}");
        _tipLines.Add($"{g2.Label} → {g1.Label}: {text2}");
        _tipLines.Add($"Combined {combined}");

        float xs = (float)tokens.TypeXS;
        float sm = (float)tokens.TypeSM;
        _tooltipRows.Clear();
        _tooltipRows.Add(new ChordTooltipRow
        {
            MinHeight = xs * 1.45,
            LeftText = $"{g1.Label} ↔ {g2.Label}",
            LeftSize = xs,
            LeftColor = tokens.TextSecondary,
        });
        _tooltipRows.Add(new ChordTooltipRow
        {
            MarginTop = 3.0,
            MinHeight = sm * 1.35,
            Swatch = ChordDiagramRenderer.GroupColor(tokens, _model, first),
            RoundSwatch = true,
            LeftText = $"{g1.Label} → {g2.Label}",
            LeftSize = xs,
            LeftColor = tokens.Foreground,
            RightText = text1,
            RightSize = sm,
            RightWeight = FontWeight.Medium,
            RightColor = tokens.Foreground,
            RightTabular = true,
        });
        _tooltipRows.Add(new ChordTooltipRow
        {
            MinHeight = sm * 1.35,
            Swatch = ChordDiagramRenderer.GroupColor(tokens, _model, second),
            RoundSwatch = true,
            LeftText = $"{g2.Label} → {g1.Label}",
            LeftSize = xs,
            LeftColor = tokens.Foreground,
            RightText = text2,
            RightSize = sm,
            RightWeight = FontWeight.Medium,
            RightColor = tokens.Foreground,
            RightTabular = true,
        });
        _tooltipRows.Add(new ChordTooltipRow
        {
            MarginTop = 2.0,
            MinHeight = xs * 1.4,
            LeftText = $"Combined {combined}",
            LeftSize = xs,
            LeftColor = tokens.TextMuted,
        });
    }

    private Point ComputeTooltipAnchor(int groupIndex, int ribbonIndex, Point? pointer, Size tipSize)
    {
        if (pointer is { } pt)
        {
            double dx = _metrics.Center.X - pt.X;
            double dy = _metrics.Center.Y - pt.Y;
            double len = Math.Sqrt(dx * dx + dy * dy);
            if (len > 1.0)
            {
                return new Point(
                    (float)(pt.X + dx / len * (TooltipPointerOffset + tipSize.Width * 0.25)),
                    (float)(pt.Y + dy / len * (TooltipPointerOffset + tipSize.Height * 0.25)));
            }
            return _metrics.Center;
        }
        if (ribbonIndex >= 0)
        {
            return RibbonCenterPoint(ribbonIndex);
        }
        if (groupIndex >= 0)
        {
            var (start, end, _) = ArcValuesOf(groupIndex);
            double mid = (start + end) * 0.5;
            return ChordLayoutModel.Polar(_metrics.Center, _metrics.RibbonRadius * 0.34, mid);
        }
        return _metrics.Center;
    }

    private Point ClampTooltipInsideRing(Point targetCenter, Size tipSize)
    {
        double halfW = tipSize.Width * 0.5;
        double halfH = tipSize.Height * 0.5;
        double maxDx = Math.Max(0.0, _metrics.OuterRadius - halfW - 4.0);
        double maxDy = Math.Max(0.0, _metrics.OuterRadius - halfH - 4.0);
        double dx = targetCenter.X - _metrics.Center.X;
        double dy = targetCenter.Y - _metrics.Center.Y;

        if (maxDx <= 0.0) dx = 0.0;
        if (maxDy <= 0.0) dy = 0.0;

        if (maxDx > 0.0 && maxDy > 0.0)
        {
            double nx = dx / maxDx;
            double ny = dy / maxDy;
            double norm = Math.Sqrt(nx * nx + ny * ny);
            if (norm > 1.0)
            {
                dx /= norm;
                dy /= norm;
            }
        }
        else
        {
            dx = Math.Clamp(dx, -maxDx, maxDx);
            dy = Math.Clamp(dy, -maxDy, maxDy);
        }

        double left = _metrics.Center.X + dx - halfW;
        double top = _metrics.Center.Y + dy - halfH;
        double clampedX = Math.Clamp(left, _surfaceBox.Left, Math.Max(_surfaceBox.Left, _surfaceBox.Right - tipSize.Width));
        double clampedY = Math.Clamp(top, _surfaceBox.Top, Math.Max(_surfaceBox.Top, _surfaceBox.Bottom - tipSize.Height));
        return new Point((float)clampedX, (float)clampedY);
    }

    // ---- formatting helpers ------------------------------------------------------------------------------------

    internal string Format(double value)
    {
        if (ValueFormatter is { } vf) return vf(value);
        if (FormatValue is { } fv) return fv(value);
        return value.ToString("#,0.#", s_enUs).Replace("-", "−", StringComparison.Ordinal);
    }

    private static string FormatPercent(double fraction, int maxDigits)
        => (fraction * 100.0).ToString(maxDigits > 0 ? "#,0." + new string('#', maxDigits) : "#,0", s_enUs) + "%";
}
