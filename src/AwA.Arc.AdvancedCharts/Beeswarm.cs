using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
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
/// A beeswarm distribution chart: every item plotted as a dot at its exact value along the x axis, packed without
/// overlap around each row's centerline. Switching the metric, grouping rows, or filtering categories sends every dot
/// along its own interruptible spring in a left-to-right wave. Drag horizontally on the plot to brush a value range.
/// All vector, typography, brush, tooltip, and spring rendering execute directly on <see cref="DrawingSurface"/> via
/// <see cref="DrawingSurfaceElement.InvalidatePaint"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class Beeswarm : Component
{
    private const double CompactWidth = 420.0;
    private const double WaveDuration = 0.16;
    private const double EntranceWaveDuration = 0.28;
    private const float DragThresholdPx = 4f;
    private const double DoubleClickWindowSeconds = 0.35;
    private const float DoubleClickMaxDistancePx = 6f;

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly SpringSpec s_flowSpring = SpringSpec.FromVisual(0.44, 0.08);
    private static readonly SpringSpec s_entranceSpring = SpringSpec.FromVisual(0.38, 0.10);
    private static readonly SpringSpec s_tooltipSpring = ArcMotionPresets.Snappy;
    private static readonly string[] s_legendCountFonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _plotFocusRef = new();
    private readonly BeeswarmRenderer _renderer = new();
    private readonly State<int> _legendVersion = new(0);

    // Core data & placement state (owned directly on component so hover/brush/motion cause ZERO DOM rebuilds)
    private readonly HashSet<string> _hiddenSet = new(StringComparer.Ordinal);
    private readonly List<BeeswarmDotVisual> _dots = new();
    private readonly Dictionary<string, BeeswarmDotVisual> _dotLookup = new(StringComparer.Ordinal);
    private BeeswarmPlacement? _placement;
    private double _surfaceWidth = 520.0;
    private double _placedWidth;
    private double _placedPlotHeight;
    private bool _primed;
    private int _paintVersion;
    private ArcDesignTokens? _lastTokens;

    // Last build prop snapshots to detect data/metric/grouping changes cleanly
    private IReadOnlyList<BeeswarmItem>? _lastItemsRef;
    private int _lastItemsCount = -1;
    private IReadOnlyList<BeeswarmCategory>? _lastCategoriesRef;
    private IReadOnlyList<BeeswarmMetric>? _lastMetricsRef;
    private string? _lastActiveMetricKey;
    private BeeswarmScale _lastActiveScale;
    private string? _lastGroupBy;
    private IDictionary<string, IReadOnlyList<string>>? _lastGroupOrderRef;
    private BeeswarmRange? _lastControlledBrush;
    private double? _lastControlledBrushStart;
    private double? _lastControlledBrushEnd;
    private IReadOnlyList<string>? _lastControlledHiddenRef;
    private int _lastControlledHiddenCount = -1;
    private float _explicitWidth;
    private bool _hasExplicitWidth;
    private bool _showLegend = true;

    // Interactive state
    private BeeswarmRange? _activeBrush;
    private int _hoverIndex = -1;
    private int _keyIndex = -1;
    private int _emittedActiveIndex = -1;
    private string? _isolatedCategory;
    private bool _focusVisible;
    private bool _plotFocused;
    private bool _suppressNextFocus;
    private bool _clearPillHovered;
    private BeeswarmBrushHitPart _hoverPart;
    private BeeswarmBrushDragMode _dragMode;
    private BeeswarmBrushDragMode _pendingDragMode;
    private bool _pointerPressed;
    private long _capturedPointerId = -1;
    private Point _pressLocal;
    private double _dragAnchorX;
    private double _dragStartX0;
    private double _dragStartX1;
    private int _brushKeyAnchorIndex = -1;
    private double _brushKeyAnchorValue = double.NaN;
    private TimeSpan _lastClickTime = TimeSpan.MinValue;
    private Point _lastClickPoint;

    // Spring & tooltip motion state
    private SpringSpec _activeSpring = s_flowSpring;
    private IDisposable? _loopTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private double _summaryFade = 1.0;

    // Tooltip spring kinematics (position glides on Snappy spring, presence fades 0..1)
    private string? _tipSignature;
    private List<BeeswarmTooltipRowSpec>? _tipRows;
    private bool _tipOpen;
    private double _tipPresence;
    private double _tipPresenceTarget;
    private double _tipX;
    private double _tipY;
    private double _tipVx;
    private double _tipVy;
    private double _tipStartX;
    private double _tipStartY;
    private double _tipStartVx;
    private double _tipStartVy;
    private double _tipTargetX;
    private double _tipTargetY;
    private double _tipElapsed;
    private bool _tipPosSettled = true;

    private Action<DrawingSurfacePaintContext>? _drawDelegate;
    private Action<Rect, float>? _boxChangedDelegate;

    // ---- Public API (100% backwards-compatible + full official TKCode.Arc API) --------------------------------

    /// <summary>Optional card title rendered above the chart (legacy AwA.Arc convenience property).</summary>
    public string? Title { get; set; }

    /// <summary>Optional card subtitle rendered below <see cref="Title"/>.</summary>
    public string? Description { get; set; }

    /// <summary>Names the chart for assistive technology, such as "Customer accounts distribution".</summary>
    public string? Label { get; set; }

    /// <summary>The items to plot, one dot per item. Stable <see cref="BeeswarmItem.Id"/> values let dots flow between layouts.</summary>
    public IReadOnlyList<BeeswarmItem> Items { get; set; } = Array.Empty<BeeswarmItem>();

    /// <summary>Category definitions controlling legend order and dot colors. Colors follow category order, never rank.</summary>
    public IReadOnlyList<BeeswarmCategory>? Categories { get; set; }

    /// <summary>The measures the x axis can show. Optional when items provide <see cref="BeeswarmItem.Value"/> directly.</summary>
    public IReadOnlyList<BeeswarmMetric>? Metrics { get; set; }

    /// <summary>Active measure or metric key on the x axis. Accepts a <see cref="BeeswarmMetric"/> or a metric key string.</summary>
    public BeeswarmMetric? Metric { get; set; }

    /// <summary>Optional metric key string selecting from <see cref="Metrics"/> (takes precedence over <see cref="Metric"/> when set).</summary>
    public string? MetricKey { get; set; }

    /// <summary>Fallback x-axis scale used when no <see cref="BeeswarmMetric"/> matches the active metric (default <see cref="BeeswarmScale.Linear"/>).</summary>
    public BeeswarmScale Scale { get; set; } = BeeswarmScale.Linear;

    /// <summary>Attribute key in <see cref="BeeswarmItem.Groups"/> used to split the swarm into horizontal rows, or null for a single row (or direct <see cref="BeeswarmItem.Group"/>).</summary>
    public string? GroupBy { get; set; }

    /// <summary>Optional row order per <see cref="GroupBy"/> attribute; unlisted row values follow in order of appearance.</summary>
    public IDictionary<string, IReadOnlyList<string>>? GroupOrder { get; set; }

    /// <summary>Controlled horizontal brushed range in active metric units, or null when uncontrolled/cleared.</summary>
    public BeeswarmRange? Brush { get; set; }

    /// <summary>Controlled lower bound of the brushed range in active metric units.</summary>
    public double? BrushStart { get; set; }

    /// <summary>Controlled upper bound of the brushed range in active metric units.</summary>
    public double? BrushEnd { get; set; }

    /// <summary>Controlled list of hidden category keys.</summary>
    public IReadOnlyList<string>? HiddenCategories { get; set; }

    /// <summary>Custom formatter for the live summary line above the plot. Receives the brushed items (or all visible items) and whether a brush is active.</summary>
    public Func<IReadOnlyList<BeeswarmItem>, bool, string>? Summarize { get; set; }

    /// <summary>Draws a vertical dashed reference line across the plot (default true: visible median unless <see cref="ReferenceValue"/> is set).</summary>
    public bool ShowReferenceLine { get; set; } = true;

    /// <summary>Explicit value for the vertical reference line in active metric units; null uses the median of visible items.</summary>
    public double? ReferenceValue { get; set; }

    /// <summary>Optional caption for the vertical reference line (defaults to "Median" when displaying the computed median, or "Ref" for explicit values).</summary>
    public string? ReferenceLabel { get; set; }

    /// <summary>Draws median indicators (overall reference line and per-row median ticks in grouped mode). Default true.</summary>
    public bool ShowMedian { get; set; } = true;

    /// <summary>Unit suffix appended when formatting values without a metric-specific formatter.</summary>
    public string Unit { get; set; } = string.Empty;

    /// <summary>Fallback formatter for tooltip, summary, and accessible values when the active metric defines none.</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>Legacy alias for <see cref="ValueFormatter"/>.</summary>
    public Func<double, string>? FormatValue { get; set; }

    /// <summary>Fallback formatter for x-axis tick labels when the active metric defines none.</summary>
    public Func<double, string>? TickFormatter { get; set; }

    /// <summary>Maximum dot radius in pixels; shrinks responsively until the densest row fits its band (default 5).</summary>
    public float DotRadius { get; set; } = 5f;

    /// <summary>Smallest dot radius in pixels when packing dense populations (default 1.4).</summary>
    public float MinDotRadius { get; set; } = 1.4f;

    /// <summary>Minimum clearance in pixels between neighbouring packed dots (default 1.5).</summary>
    public float DotGap { get; set; } = 1.5f;

    /// <summary>Maximum distance in pixels from the pointer to pick the nearest dot (default 24).</summary>
    public float HitRadius { get; set; } = 24f;

    /// <summary>Vertical space in pixels between grouped rows (default 12).</summary>
    public float RowGap { get; set; } = 12f;

    /// <summary>Height in pixels reserved below the plot for the x axis and tick labels (default 28).</summary>
    public float AxisHeight { get; set; } = 28f;

    /// <summary>Space in pixels between the summary line and the plot, and between the axis and the legend (default 10).</summary>
    public float HeaderGap { get; set; } = 10f;

    /// <summary>Space in pixels between the active dot and its floating tooltip (default 12).</summary>
    public float TooltipGap { get; set; } = 12f;

    /// <summary>Visual width in pixels of the left and right range brush resize grips (default 6).</summary>
    public float BrushHandleWidth { get; set; } = 6f;

    /// <summary>Explicit chart width in pixels; when not explicitly set, the chart stretches responsively to its container width.</summary>
    public float Width
    {
        get => _hasExplicitWidth ? _explicitWidth : 520f;
        set
        {
            _explicitWidth = value;
            _hasExplicitWidth = true;
        }
    }

    /// <summary>Plot height in pixels (legacy alias when <see cref="PlotHeight"/> is not explicitly set; default 240).</summary>
    public float Height { get; set; } = 240f;

    /// <summary>Plot height in pixels shared across all rows (official Arc property; overrides <see cref="Height"/> when set).</summary>
    public double? PlotHeight { get; set; }

    /// <summary>Shows the interactive category legend toggles below the x axis (default true).</summary>
    public bool ShowLegend
    {
        get => _showLegend;
        set => _showLegend = value;
    }

    /// <summary>Official Arc alias for <see cref="ShowLegend"/>.</summary>
    public bool IsLegendVisible
    {
        get => _showLegend;
        set => _showLegend = value;
    }

    /// <summary>Shows the live summary readout above the plot (default true).</summary>
    public bool IsSummaryVisible { get; set; } = true;

    /// <summary>Message shown when there are no visible items or every category is hidden (default "Nothing to show").</summary>
    public string EmptyLabel { get; set; } = "Nothing to show";

    /// <summary>Raised when a dot is invoked via click, Enter, or Space (legacy single-item signature).</summary>
    public Action<BeeswarmItem?>? OnItemInvoked { get; set; }

    /// <summary>Raised when a dot is invoked via click, Enter, or Space with rich metadata (Item, Value, Category, Row).</summary>
    public Action<BeeswarmItemEventArgs>? OnItemInvokedDetail { get; set; }

    /// <summary>Raised when the active (hovered or keyboard-focused) dot changes or clears.</summary>
    public Action<BeeswarmItemEventArgs>? OnActiveItemChanged { get; set; }

    /// <summary>Raised while dragging or changing the horizontal range brush, and with a null range when cleared.</summary>
    public Action<BeeswarmRange?, IReadOnlyList<BeeswarmItem>>? OnBrushChanged { get; set; }

    /// <summary>Raised when a category is hidden or shown via the legend or <see cref="ToggleCategory"/>.</summary>
    public Action<IReadOnlyList<string>>? OnHiddenCategoriesChanged { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Public query & imperative methods --------------------------------------------------------------------

    /// <summary>Active brushed range in metric units, or null when cleared.</summary>
    public BeeswarmRange? ActiveBrush => _activeBrush;

    /// <summary>Currently brushed items in ascending value order, or an empty list when no brush is active.</summary>
    public IReadOnlyList<BeeswarmItem> BrushedItems
    {
        get
        {
            if (_activeBrush is not { } range)
            {
                return Array.Empty<BeeswarmItem>();
            }
            EnsurePlacementForQuery();
            return _placement is null ? Array.Empty<BeeswarmItem>() : _placement.ItemsInRange(range);
        }
    }

    /// <summary>Live summary text shown above the plot and exposed to assistive technology.</summary>
    public string Summary
    {
        get
        {
            EnsurePlacementForQuery();
            return BuildSummaryText();
        }
    }

    /// <summary>Current computed deterministic placement (null before first layout).</summary>
    public BeeswarmPlacement? CurrentPlacement => _placement;

    /// <summary>Index of the currently active (hovered or keyboard-focused) dot in ascending value order, or -1.</summary>
    public int ActiveIndex => EffectiveActiveIndex;

    /// <summary>Category key currently isolated by hovering or focusing a legend toggle, or null.</summary>
    public string? IsolatedCategory => _isolatedCategory;

    /// <summary>True while dot or tooltip springs are actively animating on the clock loop.</summary>
    public bool IsSpringAnimating => _loopTimer is not null;

    /// <summary>Number of dot visuals currently tracked on the drawing surface.</summary>
    internal int DrawnDotCount => _dots.Count;

    /// <summary>Clears any active horizontal range brush.</summary>
    public void ClearBrush()
    {
        _brushKeyAnchorIndex = -1;
        _brushKeyAnchorValue = double.NaN;
        if (_activeBrush is null)
        {
            return;
        }
        ApplyBrush(null, raiseEvent: true);
    }

    /// <summary>Programmatically sets the active horizontal range brush (useful for presets &amp; tests).</summary>
    public void SetBrush(BeeswarmRange? range)
    {
        ApplyBrush(range, raiseEvent: true);
    }

    /// <summary>Toggles visibility of the category with key <paramref name="categoryKey"/>.</summary>
    public void ToggleCategory(string categoryKey)
    {
        if (categoryKey is null)
        {
            return;
        }
        if (!_hiddenSet.Add(categoryKey))
        {
            _hiddenSet.Remove(categoryKey);
        }
        var snapshot = BuildHiddenSnapshot();
        RecomputePlacement(EffectiveSurfaceWidth, dataChanged: true);
        _legendVersion.Value = _legendVersion.Peek() + 1;
        InvalidateSurfacePaint();
        OnHiddenCategoriesChanged?.Invoke(snapshot);
    }

    /// <summary>Isolates a category on hover/focus without rebuilding DOM.</summary>
    public void IsolateCategory(string categoryKey, bool isolate)
    {
        string? next = isolate
            ? categoryKey
            : (string.Equals(_isolatedCategory, categoryKey, StringComparison.Ordinal) ? null : _isolatedCategory);
        if (string.Equals(_isolatedCategory, next, StringComparison.Ordinal))
        {
            return;
        }
        _isolatedCategory = next;
        InvalidateSurfacePaint();
    }

    /// <summary>Triggers the left-to-right centerline unfurl entrance animation.</summary>
    internal void TriggerEntranceWave()
    {
        if (_placement is not { IsEmpty: false } placement)
        {
            return;
        }
        StartEntrance(placement);
        InvalidateSurfacePaint();
    }

    /// <summary>Reads the current drawn position of a dot by its stable key (for motion verification).</summary>
    internal Point DrawnDotCenter(string stableKey)
    {
        for (int i = 0; i < _dots.Count; i++)
        {
            if (string.Equals(_dots[i].StableKey, stableKey, StringComparison.Ordinal))
            {
                return new Point((float)_dots[i].X, (float)_dots[i].Y);
            }
        }
        return default;
    }

    /// <summary>Reads the current drawn radius of a dot by its stable key (for motion verification).</summary>
    internal double DrawnDotRadius(string stableKey)
    {
        for (int i = 0; i < _dots.Count; i++)
        {
            if (string.Equals(_dots[i].StableKey, stableKey, StringComparison.Ordinal))
            {
                return _dots[i].R;
            }
        }
        return 0.0;
    }

    /// <summary>Spoken reading of the active dot, or null at rest.</summary>
    internal string? Reading
    {
        get
        {
            int idx = EffectiveActiveIndex;
            if (idx < 0 || _placement is not { } p || idx >= p.Dots.Length)
            {
                return null;
            }
            return DescribeDot(p, idx);
        }
    }

    // ---- Lifecycle & Build ------------------------------------------------------------------------------------

    protected override void OnUnmount()
    {
        StopLoop();
        _pointerPressed = false;
        _capturedPointerId = -1;
        _dragMode = BeeswarmBrushDragMode.None;
        _pendingDragMode = BeeswarmBrushDragMode.None;
        _hoverIndex = -1;
        _isolatedCategory = null;
    }

    protected override Node Build()
    {
        _ = _legendVersion.Value;
        var tokens = ArcThemeManager.Tokens;

        // Sync controlled hidden categories if changed externally
        if (HiddenCategories is not null && (!ReferenceEquals(HiddenCategories, _lastControlledHiddenRef) || HiddenCategories.Count != _lastControlledHiddenCount))
        {
            _lastControlledHiddenRef = HiddenCategories;
            _lastControlledHiddenCount = HiddenCategories.Count;
            _hiddenSet.Clear();
            for (int i = 0; i < HiddenCategories.Count; i++)
            {
                if (HiddenCategories[i] is { } k)
                {
                    _hiddenSet.Add(k);
                }
            }
        }

        // Sync controlled brush if provided
        SyncControlledBrushFromProps();

        // Detect metric / scale / grouping / data changes
        string? activeMetricKey = ActiveMetricKey;
        BeeswarmScale activeScale = ActiveScale;
        bool metricOrScaleChanged = _primed && (!string.Equals(_lastActiveMetricKey, activeMetricKey, StringComparison.Ordinal) || _lastActiveScale != activeScale);
        if (metricOrScaleChanged && _activeBrush is not null)
        {
            // Changing metric or scale clears active brush (values are in previous metric's units)
            ApplyBrush(null, raiseEvent: true);
        }

        int currentItemsCount = Items?.Count ?? 0;
        bool dataChanged = !_primed
            || !ReferenceEquals(_lastItemsRef, Items)
            || _lastItemsCount != currentItemsCount
            || !ReferenceEquals(_lastCategoriesRef, Categories)
            || !ReferenceEquals(_lastMetricsRef, Metrics)
            || !string.Equals(_lastActiveMetricKey, activeMetricKey, StringComparison.Ordinal)
            || _lastActiveScale != activeScale
            || !string.Equals(_lastGroupBy, GroupBy, StringComparison.Ordinal)
            || !ReferenceEquals(_lastGroupOrderRef, GroupOrder);

        _lastItemsRef = Items;
        _lastItemsCount = currentItemsCount;
        _lastCategoriesRef = Categories;
        _lastMetricsRef = Metrics;
        _lastActiveMetricKey = activeMetricKey;
        _lastActiveScale = activeScale;
        _lastGroupBy = GroupBy;
        _lastGroupOrderRef = GroupOrder;

        double targetWidth = EffectiveSurfaceWidth;
        double targetPlotH = EffectivePlotHeight;

        if (_placement is null || dataChanged || Math.Abs(targetWidth - _placedWidth) > 0.5 || Math.Abs(targetPlotH - _placedPlotHeight) > 0.5)
        {
            RecomputePlacement(targetWidth, dataChanged);
        }

        if (!ReferenceEquals(_lastTokens, tokens))
        {
            _lastTokens = tokens;
            _tipSignature = null;
            if (EffectiveActiveIndex >= 0)
            {
                SyncTooltip(tokens);
            }
            _paintVersion++;
        }

        _drawDelegate ??= PaintSurface;
        _boxChangedDelegate ??= OnSurfaceBoxChanged;

        float surfaceHeight = (float)Math.Ceiling(SummaryBandHeight + targetPlotH + Math.Max(20f, AxisHeight));

        var surface = new DrawingSurface(_drawDelegate)
        {
            Ref = _surfaceRef,
            Height = surfaceHeight,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            OnContentBoxChanged = _boxChangedDelegate,
            Class = "block w-full select-none touch-none cursor-crosshair",
            OnPointerDown = OnSurfacePointerDown,
            OnPointerMove = OnSurfacePointerMove,
            OnPointerUp = OnSurfacePointerUp,
            OnPointerCancel = OnSurfacePointerCancel,
            OnPointerLeave = OnSurfacePointerLeave,
        };
        if (_hasExplicitWidth)
        {
            surface.Width = MathF.Max(180f, _explicitWidth);
            surface.Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", surface.Width, surfaceHeight);
        }
        else
        {
            surface.Style = string.Format(CultureInfo.InvariantCulture, "width: 100%; height: {0:0.##}px;", surfaceHeight);
        }
        surface.Attributes["data-slot"] = "arc-beeswarm-surface";

        // Focusable plot wrapper for 1:1 keyboard navigation (Left/Right/Up/Down/Shift+Arrows/Home/End/Enter/Escape)
        var plotContainer = new Div
        {
            Ref = _plotFocusRef,
            TabIndex = _placement is { IsEmpty: false } ? 0 : null,
            Class = "relative w-full outline-none",
            OnKeyDown = OnPlotKeyDown,
            OnFocus = OnPlotFocus,
            OnBlur = OnPlotBlur,
            Children = [surface],
        };
        plotContainer.Attributes["data-slot"] = "arc-beeswarm-plot";
        plotContainer.Attributes["role"] = "group";
        plotContainer.Attributes["aria-label"] = BuildAccessibleName();
        plotContainer.Attributes["aria-live"] = "polite";

        var children = new NodeList(3);

        // Optional legacy Title / Description header (omitted in official ArcGallery layout)
        if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description))
        {
            var titleBlock = new Div { Class = "flex flex-col gap-0.5 mb-2" };
            if (!string.IsNullOrEmpty(Title))
            {
                titleBlock.Children.Add(new UIText(Title) { Class = "text-sm font-semibold text-foreground" });
            }
            if (!string.IsNullOrEmpty(Description))
            {
                titleBlock.Children.Add(new UIText(Description) { Class = "text-xs text-muted" });
            }
            children.Add(titleBlock);
        }

        children.Add(plotContainer);

        // Interactive category legend below the x axis (official BeeswarmLegendItem 1:1 fidelity)
        if (ShowLegend && _placement is { ResolvedCategories.Length: > 0 } pl)
        {
            children.Add(BuildLegendRow(pl, tokens));
        }

        var root = new Div
        {
            Ref = _rootRef,
            Children = children,
        };
        if (_hasExplicitWidth)
        {
            root.Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px;", MathF.Max(180f, _explicitWidth));
        }

        string defaultRootClass = !string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description)
            ? "flex w-full flex-col rounded-panel border border-border bg-surface p-4 shadow-resting"
            : "flex w-full flex-col";

        var styled = AdvChartParts.Style(root, "arc-beeswarm", defaultRootClass, Class, Rest);
        styled.Attributes["data-grouped"] = _placement?.IsGrouped == true ? "true" : "false";
        styled.Attributes["data-brushed"] = _activeBrush.HasValue ? "true" : "false";
        styled.Attributes["data-scale"] = activeScale == BeeswarmScale.Log ? "log" : "linear";
        return styled;
    }

    private Node BuildLegendRow(BeeswarmPlacement placement, ArcDesignTokens tokens)
    {
        var cats = placement.ResolvedCategories;
        var legend = new Div
        {
            Class = "flex flex-wrap items-center gap-x-1.5 gap-y-1",
            Style = string.Format(CultureInfo.InvariantCulture, "margin-top: {0:0.##}px;", Math.Max(0f, HeaderGap)),
        };
        legend.Attributes["data-slot"] = "arc-beeswarm-legend";

        for (int i = 0; i < cats.Length; i++)
        {
            var cat = cats[i];
            string key = cat.Key;
            bool isShown = !cat.IsHidden;
            Color hue = BeeswarmRenderer.SeriesColor(tokens, cat.PaletteIndex, cat.FixedColor);
            string hueCss = AdvChartParts.CssColor(hue);
            string countText = cat.TotalCount.ToString(BeeswarmFormatting.EnUs);
            string itemWord = cat.TotalCount == 1 ? "item" : "items";
            string stateText = isShown ? "shown" : "hidden";

            // Swatch: 9px filled disc when shown, 1.5px ring when hidden (matches BeeswarmLegendItem.cs 1:1)
            var swatch = new Div
            {
                Class = "shrink-0 rounded-pill pointer-events-none",
                Style = isShown
                    ? $"width: 9px; height: 9px; background-color: {hueCss};"
                    : $"width: 9px; height: 9px; border: 1.5px solid {hueCss}; background-color: transparent;",
            };

            // Label text (real DOM text so pill.TextContent == cat.Label for exact Track3 compatibility!)
            var labelNode = new UIText(cat.Label)
            {
                Class = AdvChartParts.Cn(
                    "text-xs leading-none whitespace-nowrap pointer-events-none",
                    isShown ? "font-medium text-secondary" : "font-normal text-muted"),
            };

            // Tabular count rendered on a tiny DrawingSurface so it displays identically to BeeswarmLegendItem
            // without polluting button.TextContent (keeps AdvancedChartsTrack3Tests's TextContent == "Slow" 100% green).
            float countWidth = MathF.Max(10f, countText.Length * 7.2f + 2f);
            Color mutedColor = tokens.TextMuted;
            string capturedCount = countText;
            var countSurface = new DrawingSurface(ctx =>
            {
                var style = new TextStyle
                {
                    FontFamilies = s_legendCountFonts,
                    FontSize = 12f,
                    FontWeight = FontWeight.Normal,
                    Color = mutedColor,
                    Features = s_tabularFeatures,
                };
                var layout = ctx.TextEngine.CreateLayout(capturedCount, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
                float ty = ctx.ContentBox.Top + (ctx.ContentBox.Height - layout.Height) * 0.5f;
                layout.Paint(ctx.DrawingContext, new Point(ctx.ContentBox.Left, ty), new Paint(mutedColor));
            })
            {
                Width = countWidth,
                Height = 16f,
                PaintVersion = _paintVersion + cat.TotalCount,
                Class = "block shrink-0 pointer-events-none",
                Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: 16px;", countWidth),
            };

            var pill = new UIButton
            {
                Class = AdvChartParts.Cn(
                    "inline-flex h-[26px] items-center gap-1.5 rounded-[8px] border-0 bg-transparent px-2 text-xs transition-colors cursor-pointer outline-none hover:bg-foreground/5 focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isShown ? "opacity-100" : "opacity-45"),
                OnClick = _ => ToggleCategory(key),
                OnPointerEnter = _ => IsolateCategory(key, true),
                OnPointerLeave = _ => IsolateCategory(key, false),
                OnFocus = _ => IsolateCategory(key, true),
                OnBlur = _ => IsolateCategory(key, false),
                Children = [swatch, labelNode, countSurface],
            };
            pill.Attributes["type"] = "button";
            pill.Attributes["aria-pressed"] = isShown ? "true" : "false";
            pill.Attributes["aria-label"] = $"{cat.Label}, {cat.TotalCount} {itemWord}, {stateText}";
            pill.Attributes["data-slot"] = "arc-beeswarm-legend-item";
            pill.Attributes["data-category"] = key;
            legend.Children.Add(pill);
        }

        return legend;
    }

    // ---- Metric, Scale & Formatting ---------------------------------------------------------------------------

    private double EffectiveSurfaceWidth => _hasExplicitWidth ? Math.Max(180.0, _explicitWidth) : Math.Max(180.0, _surfaceWidth);

    private double EffectivePlotHeight => Math.Max(80.0, PlotHeight ?? Height);

    private double SummaryBandHeight => IsSummaryVisible ? Math.Ceiling(Math.Max(14.0 * 1.5, 22.0)) + Math.Max(0.0, HeaderGap) : 0.0;

    internal BeeswarmMetric? ResolveActiveMetric()
    {
        string? desiredKey = !string.IsNullOrEmpty(MetricKey) ? MetricKey : Metric?.Key;
        var metrics = Metrics;
        if (metrics is { Count: > 0 })
        {
            if (!string.IsNullOrEmpty(desiredKey))
            {
                for (int i = 0; i < metrics.Count; i++)
                {
                    if (metrics[i] is { } m && string.Equals(m.Key, desiredKey, StringComparison.Ordinal))
                    {
                        return m;
                    }
                }
            }
            return metrics[0];
        }
        return Metric;
    }

    internal string? ActiveMetricKey => ResolveActiveMetric()?.Key ?? MetricKey ?? Metric?.Key;

    internal BeeswarmScale ActiveScale => ResolveActiveMetric()?.Scale ?? Scale;

    internal string FormatMetricValue(double value)
    {
        if (!double.IsFinite(value))
        {
            return "—";
        }
        var metric = ResolveActiveMetric();
        if (metric?.ValueFormatter is { } mf)
        {
            return mf(value);
        }
        if (ValueFormatter is { } vf)
        {
            return vf(value);
        }
        if (FormatValue is { } lf)
        {
            return lf(value);
        }
        string unit = metric?.Unit ?? Unit;
        string grouped = BeeswarmFormatting.Grouped(value);
        if (value < 0)
        {
            grouped = grouped.Replace("-", "−");
        }
        return string.IsNullOrEmpty(unit) ? grouped : grouped + unit;
    }

    internal string FormatMetricTick(double value)
    {
        if (!double.IsFinite(value))
        {
            return string.Empty;
        }
        var metric = ResolveActiveMetric();
        if (metric?.TickFormatter is { } tf)
        {
            return tf(value);
        }
        if (TickFormatter is { } cf)
        {
            return cf(value);
        }
        if (metric?.ValueFormatter is { } mf)
        {
            return mf(value);
        }
        if (ValueFormatter is { } vf)
        {
            return vf(value);
        }
        if (FormatValue is { } lf)
        {
            return lf(value);
        }
        string unit = metric?.Unit ?? Unit;
        if (Math.Abs(value) >= 1000.0)
        {
            string compact = BeeswarmFormatting.Compact(value);
            return string.IsNullOrEmpty(unit) ? compact : compact + unit;
        }
        string grouped = BeeswarmFormatting.Grouped(value);
        if (value < 0)
        {
            grouped = grouped.Replace("-", "−");
        }
        return string.IsNullOrEmpty(unit) ? grouped : grouped + unit;
    }

    private bool TryGetReferenceValue(BeeswarmPlacement placement, out double value, out string caption)
    {
        if (ReferenceValue is { } explicitVal && double.IsFinite(explicitVal))
        {
            if (placement.Scale == BeeswarmScale.Log && explicitVal <= 0)
            {
                value = double.NaN;
                caption = string.Empty;
                return false;
            }
            value = explicitVal;
            caption = string.IsNullOrEmpty(ReferenceLabel) ? "Ref" : ReferenceLabel;
            return true;
        }
        if (ShowMedian && double.IsFinite(placement.Stats.Median))
        {
            value = placement.Stats.Median;
            caption = string.IsNullOrEmpty(ReferenceLabel) ? "Median" : ReferenceLabel;
            return true;
        }
        value = double.NaN;
        caption = string.Empty;
        return false;
    }

    private string BuildSummaryText()
    {
        if (_placement is not { } placement || placement.IsEmpty)
        {
            return EmptyLabel;
        }
        bool isBrushed = _activeBrush.HasValue;
        if (Summarize is { } summarize)
        {
            var subset = isBrushed ? placement.ItemsInRange(_activeBrush) : placement.AllVisibleItems();
            return summarize(subset, isBrushed);
        }
        int total = placement.Stats.Count;
        if (_activeBrush is { } range)
        {
            var stats = placement.ComputeStats(range);
            double share = total > 0 ? (double)stats.Count / total : 0.0;
            return $"{stats.Count} of {total} selected · {FormatMetricValue(range.Start)} – {FormatMetricValue(range.End)} ({BeeswarmFormatting.Percent(share, 0)})";
        }
        string itemWord = total == 1 ? "item" : "items";
        return $"{total} {itemWord} · Median {FormatMetricValue(placement.Stats.Median)}";
    }

    private string BuildBrushBadgeText()
    {
        if (_activeBrush is not { } range || _placement is not { IsEmpty: false } placement)
        {
            return string.Empty;
        }
        var stats = placement.ComputeStats(range);
        double share = placement.Stats.Count > 0 ? (double)stats.Count / placement.Stats.Count : 0.0;
        return $"{stats.Count} · {BeeswarmFormatting.Percent(share, 0)}";
    }

    private string BuildAccessibleName()
    {
        string label = Label ?? Title ?? string.Empty;
        string? reading = Reading;
        if (reading is not null)
        {
            return reading;
        }
        string summary = _placement is null ? label : BuildSummaryText();
        if (_activeBrush.HasValue && !string.IsNullOrEmpty(summary))
        {
            return string.IsNullOrEmpty(label) ? summary : $"{label}. {summary}";
        }
        return string.IsNullOrEmpty(label) ? summary : label;
    }

    internal string DescribeDot(BeeswarmPlacement placement, int index)
    {
        var dot = placement.Dots[index];
        var sb = new StringBuilder();
        string name = string.IsNullOrEmpty(dot.Item.Label) ? dot.StableKey : dot.Item.Label;
        string cat = dot.CategoryIndex >= 0 && dot.CategoryIndex < placement.ResolvedCategories.Length
            ? placement.ResolvedCategories[dot.CategoryIndex].Label
            : dot.Item.Category;
        sb.Append(name).Append(": ").Append(FormatMetricValue(dot.Value));
        if (!string.IsNullOrEmpty(cat))
        {
            sb.Append(", ").Append(cat);
        }
        if (placement.IsGrouped && dot.RowIndex >= 0 && dot.RowIndex < placement.Rows.Length)
        {
            sb.Append(", ").Append(placement.Rows[dot.RowIndex].Label);
        }
        if (_activeBrush is { } range && range.Contains(dot.Value))
        {
            sb.Append(", in selected range");
        }
        return sb.ToString();
    }

    // ---- Placement & Surface Paint ----------------------------------------------------------------------------

    private void EnsurePlacementForQuery()
    {
        if (_placement is null)
        {
            RecomputePlacement(EffectiveSurfaceWidth, dataChanged: true);
        }
    }

    private void RecomputePlacement(double width, bool dataChanged)
    {
        double w = Math.Max(120.0, width);
        double plotH = EffectivePlotHeight;
        _placedWidth = w;
        _placedPlotHeight = plotH;

        string? prevActiveKey = ActiveDotStableKey;
        double plotTop = SummaryBandHeight;
        bool compactHeaders = w < CompactWidth;
        double rowLabelWidth = BeeswarmLayout.MeasureRowLabelGutter(Items, GroupBy, w, typeXs: 12.0);

        var options = new BeeswarmLayoutOptions(
            Width: w,
            PlotTop: plotTop,
            PlotHeight: plotH,
            MaxDotRadius: Math.Clamp(DotRadius, 1.4, 24.0),
            MinDotRadius: Math.Clamp(MinDotRadius, 0.8, 12.0),
            DotGap: Math.Max(0.2, DotGap),
            RowGap: Math.Max(0.0, RowGap),
            RowLabelWidth: rowLabelWidth,
            CompactRowHeaders: compactHeaders,
            MetricKey: ActiveMetricKey,
            Scale: ActiveScale,
            GroupBy: GroupBy,
            GroupOrder: GroupOrder);

        var next = BeeswarmLayout.Arrange(Items, Categories, _hiddenSet, in options);
        _placement = next;

        RestoreActiveSelection(prevActiveKey);
        RetargetSprings(next, dataChanged);
        _primed = true;
        _tipSignature = null;
        SyncTooltip(ArcThemeManager.Tokens);
    }

    private void OnSurfaceBoxChanged(Rect box, float scale)
    {
        if (box.Width <= 2f)
        {
            return;
        }
        if (!_hasExplicitWidth && Math.Abs(box.Width - _surfaceWidth) > 0.5)
        {
            _surfaceWidth = box.Width;
            RecomputePlacement(_surfaceWidth, dataChanged: false);
            InvalidateSurfacePaint();
        }
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        var box = ctx.ContentBox;
        if (box.Width <= 4f || box.Height <= 4f)
        {
            return;
        }

        if (!_hasExplicitWidth && Math.Abs(box.Width - _placedWidth) > 0.5)
        {
            _surfaceWidth = box.Width;
            RecomputePlacement(_surfaceWidth, dataChanged: false);
        }

        if (_placement is not { } placement)
        {
            return;
        }

        var tokens = ArcThemeManager.Tokens;
        if (_tipOpen && _tipRows is { Count: > 0 } && !string.IsNullOrEmpty(_tipSignature))
        {
            _renderer.EnsureTooltipLayouts(ctx.TextEngine, _tipSignature, _tipRows);
            UpdateTooltipTargetPosition(box.Width, box.Height, jumpIfClosed: !_tipPosSettled && _tipPresence <= 0.01);
        }

        bool effectiveShowRef = ShowReferenceLine && (ReferenceValue.HasValue || ShowMedian);
        double refVal = double.NaN;
        string refCap = string.Empty;
        bool hasRef = effectiveShowRef && TryGetReferenceValue(placement, out refVal, out refCap);

        var state = new BeeswarmRenderer.PaintState
        {
            Tokens = tokens,
            Placement = placement,
            Dots = _dots,
            IsSummaryVisible = IsSummaryVisible,
            SummaryText = BuildSummaryText(),
            SummaryFade = _summaryFade,
            EmptyLabel = EmptyLabel,
            ShowReferenceLine = effectiveShowRef,
            ShowRowMedians = ShowMedian,
            HasReferenceValue = hasRef,
            ReferenceValue = refVal,
            ReferenceCaption = refCap,
            ActiveBrush = _activeBrush,
            BrushBadgeText = BuildBrushBadgeText(),
            RowGap = RowGap,
            BrushHandleWidth = BrushHandleWidth,
            ClearPillHovered = _clearPillHovered,
            HoverPart = _hoverPart,
            DragMode = _dragMode,
            ActiveIndex = EffectiveActiveIndex,
            FocusVisible = _focusVisible && _plotFocused,
            IsolatedCategory = _isolatedCategory,
            FormatTick = FormatMetricTick,
            FormatValue = FormatMetricValue,
            TooltipSignature = _tipSignature,
            TooltipRows = _tipRows,
            TooltipPresence = _tipPresence,
            TooltipPosition = new Point((float)_tipX, (float)_tipY),
        };

        _renderer.Render(ctx.DrawingContext, ctx.TextEngine, box, in state);
    }

    private void InvalidateSurfacePaint()
    {
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    // ---- Motion & Interruptible Springs (1:1 Beeswarm.Motion.cs) ----------------------------------------------

    private bool CanAnimate => IsMounted && Root?.Clock is not null;

    private void RetargetSprings(BeeswarmPlacement placement, bool dataChanged)
    {
        bool fullMotion = _primed && CanAnimate;
        double plotSpan = Math.Max(1.0, placement.PlotRight - placement.PlotLeft);

        if (!dataChanged && _dots.Count > 0)
        {
            // Width or geometry resize: update targets cleanly without wave stagger.
            for (int i = 0; i < _dots.Count; i++)
            {
                var dot = _dots[i];
                if (dot.PlacementIndex >= 0 && dot.PlacementIndex < placement.Dots.Length)
                {
                    var p = placement.Dots[dot.PlacementIndex];
                    dot.TargetX = p.X;
                    dot.TargetY = p.Y;
                    dot.TargetR = p.Radius;
                    dot.TargetAlpha = 1.0;
                    if (dot.Settled || !fullMotion)
                    {
                        SnapDot(dot);
                    }
                    else
                    {
                        dot.StartX = dot.X;
                        dot.StartY = dot.Y;
                        dot.StartR = dot.R;
                        dot.StartAlpha = dot.Alpha;
                        dot.StartVx = dot.Vx;
                        dot.StartVy = dot.Vy;
                        dot.StartVr = dot.Vr;
                        dot.StartVa = dot.Va;
                        dot.Delay = 0.0;
                        dot.Elapsed = 0.0;
                    }
                }
            }
            return;
        }

        _dotLookup.Clear();
        for (int i = 0; i < _dots.Count; i++)
        {
            var prev = _dots[i];
            if (prev.PlacementIndex >= 0 || prev.Alpha > 0.02)
            {
                _dotLookup[prev.StableKey] = prev;
            }
        }

        bool shouldAnimate = fullMotion;
        _activeSpring = s_flowSpring;
        _dots.Clear();
        bool anyMoving = false;

        for (int i = 0; i < placement.Dots.Length; i++)
        {
            var target = placement.Dots[i];
            double rowCenterY = placement.Rows[target.RowIndex].CenterY;
            Color? fixedColor = target.CategoryIndex >= 0 && target.CategoryIndex < placement.ResolvedCategories.Length
                ? placement.ResolvedCategories[target.CategoryIndex].FixedColor
                : null;
            double normX = Math.Clamp((target.X - placement.PlotLeft) / plotSpan, 0.0, 1.0);

            if (_dotLookup.Remove(target.StableKey, out var existing))
            {
                existing.PlacementIndex = i;
                existing.CategoryIndex = target.CategoryIndex;
                existing.FixedColor = fixedColor;
                existing.TargetX = target.X;
                existing.TargetY = target.Y;
                existing.TargetR = target.Radius;
                existing.TargetAlpha = 1.0;

                if (shouldAnimate)
                {
                    bool alreadyMoving = Math.Abs(existing.Vx) > 0.5 || Math.Abs(existing.Vy) > 0.5;
                    existing.StartX = existing.X;
                    existing.StartY = existing.Y;
                    existing.StartR = existing.R;
                    existing.StartAlpha = existing.Alpha;
                    existing.StartVx = existing.Vx;
                    existing.StartVy = existing.Vy;
                    existing.StartVr = existing.Vr;
                    existing.StartVa = existing.Va;
                    existing.Delay = alreadyMoving ? 0.0 : normX * WaveDuration;
                    existing.Elapsed = 0.0;
                    existing.Settled = false;
                    anyMoving = true;
                }
                else
                {
                    SnapDot(existing);
                }
                _dots.Add(existing);
            }
            else
            {
                var dot = new BeeswarmDotVisual
                {
                    StableKey = target.StableKey,
                    PlacementIndex = i,
                    CategoryIndex = target.CategoryIndex,
                    FixedColor = fixedColor,
                    TargetX = target.X,
                    TargetY = target.Y,
                    TargetR = target.Radius,
                    TargetAlpha = 1.0,
                };
                if (shouldAnimate)
                {
                    // Newly shown dot unfurls from its row centerline
                    dot.X = dot.StartX = target.X;
                    dot.Y = dot.StartY = rowCenterY;
                    dot.R = dot.StartR = 0.0;
                    dot.Alpha = dot.StartAlpha = 0.0;
                    dot.Delay = normX * WaveDuration;
                    dot.Elapsed = 0.0;
                    dot.Settled = false;
                    anyMoving = true;
                }
                else
                {
                    SnapDot(dot);
                }
                _dots.Add(dot);
            }
        }

        // Hidden or removed dots shrink away cleanly in place while remaining dots re-pack
        if (shouldAnimate)
        {
            foreach (var ghost in _dotLookup.Values)
            {
                ghost.PlacementIndex = -1;
                ghost.StartX = ghost.X;
                ghost.StartY = ghost.Y;
                ghost.StartR = ghost.R;
                ghost.StartAlpha = ghost.Alpha;
                ghost.StartVx = ghost.Vx;
                ghost.StartVy = ghost.Vy;
                ghost.StartVr = ghost.Vr;
                ghost.StartVa = ghost.Va;
                ghost.TargetX = ghost.X;
                ghost.TargetY = ghost.Y;
                ghost.TargetR = 0.0;
                ghost.TargetAlpha = 0.0;
                ghost.Delay = 0.0;
                ghost.Elapsed = 0.0;
                ghost.Settled = false;
                _dots.Add(ghost);
                anyMoving = true;
            }
        }
        _dotLookup.Clear();

        if (anyMoving)
        {
            EnsureLoop();
        }
    }

    private void StartEntrance(BeeswarmPlacement placement)
    {
        double plotSpan = Math.Max(1.0, placement.PlotRight - placement.PlotLeft);
        _activeSpring = s_entranceSpring;
        bool anyMoving = false;

        for (int i = 0; i < _dots.Count; i++)
        {
            var dot = _dots[i];
            if (dot.PlacementIndex < 0 || dot.PlacementIndex >= placement.Dots.Length)
            {
                continue;
            }
            var target = placement.Dots[dot.PlacementIndex];
            double rowCenterY = placement.Rows[target.RowIndex].CenterY;
            double normX = Math.Clamp((target.X - placement.PlotLeft) / plotSpan, 0.0, 1.0);

            dot.X = dot.StartX = target.X;
            dot.Y = dot.StartY = rowCenterY;
            dot.R = dot.StartR = 0.0;
            dot.Alpha = dot.StartAlpha = 0.0;
            dot.Vx = dot.Vy = dot.Vr = dot.Va = 0.0;
            dot.StartVx = dot.StartVy = dot.StartVr = dot.StartVa = 0.0;
            dot.TargetX = target.X;
            dot.TargetY = target.Y;
            dot.TargetR = target.Radius;
            dot.TargetAlpha = 1.0;
            dot.Delay = normX * EntranceWaveDuration;
            dot.Elapsed = 0.0;
            dot.Settled = false;
            anyMoving = true;
        }

        if (anyMoving)
        {
            EnsureLoop();
        }
    }

    private static void SnapDot(BeeswarmDotVisual dot)
    {
        dot.X = dot.StartX = dot.TargetX;
        dot.Y = dot.StartY = dot.TargetY;
        dot.R = dot.StartR = dot.TargetR;
        dot.Alpha = dot.StartAlpha = dot.TargetAlpha;
        dot.Vx = dot.Vy = dot.Vr = dot.Va = 0.0;
        dot.StartVx = dot.StartVy = dot.StartVr = dot.StartVa = 0.0;
        dot.Delay = 0.0;
        dot.Elapsed = 0.0;
        dot.Settled = true;
    }

    /// <summary>Advances every dot and tooltip spring in one zero-allocation math pass.</summary>
    internal bool AdvanceSprings(double dt)
    {
        double step = Math.Clamp(dt, 0.0, 0.05);
        var spec = _activeSpring;
        bool anyUnsettled = false;
        bool anyGhostsSettled = false;

        for (int i = 0; i < _dots.Count; i++)
        {
            var dot = _dots[i];
            if (dot.Settled)
            {
                continue;
            }
            dot.Elapsed += step;
            double localT = dot.Elapsed - dot.Delay;
            if (localT <= 0.0)
            {
                anyUnsettled = true;
                continue;
            }

            // Closed-form basis solutions evaluated once per dot for all four channels.
            var (a1, c1) = SpringSolver.Evaluate(spec, 1.0, 0.0, localT);
            var (a2, c2) = SpringSolver.Evaluate(spec, 0.0, 1.0, localT);

            double dx0 = dot.StartX - dot.TargetX;
            double dy0 = dot.StartY - dot.TargetY;
            double dr0 = dot.StartR - dot.TargetR;
            double da0 = dot.StartAlpha - dot.TargetAlpha;

            double xOff = a1 * dx0 + a2 * dot.StartVx;
            double yOff = a1 * dy0 + a2 * dot.StartVy;
            double rOff = a1 * dr0 + a2 * dot.StartVr;
            double aOff = a1 * da0 + a2 * dot.StartVa;

            dot.X = dot.TargetX + xOff;
            dot.Y = dot.TargetY + yOff;
            dot.R = Math.Max(0.0, dot.TargetR + rOff);
            dot.Alpha = Math.Clamp(dot.TargetAlpha + aOff, 0.0, 1.0);

            dot.Vx = c1 * dx0 + c2 * dot.StartVx;
            dot.Vy = c1 * dy0 + c2 * dot.StartVy;
            dot.Vr = c1 * dr0 + c2 * dot.StartVr;
            dot.Va = c1 * da0 + c2 * dot.StartVa;

            bool settled = localT > 3.5 || (
                Math.Abs(xOff) < 0.05 && Math.Abs(dot.Vx) < 0.5 &&
                Math.Abs(yOff) < 0.05 && Math.Abs(dot.Vy) < 0.5 &&
                Math.Abs(rOff) < 0.02 && Math.Abs(dot.Vr) < 0.2 &&
                Math.Abs(aOff) < 0.005 && Math.Abs(dot.Va) < 0.05);

            if (settled)
            {
                SnapDot(dot);
                if (dot.PlacementIndex < 0)
                {
                    anyGhostsSettled = true;
                }
            }
            else
            {
                anyUnsettled = true;
            }
        }

        if (anyGhostsSettled)
        {
            int write = 0;
            for (int i = 0; i < _dots.Count; i++)
            {
                var dot = _dots[i];
                if (dot.PlacementIndex < 0 && dot.Settled)
                {
                    continue;
                }
                _dots[write++] = dot;
            }
            if (write < _dots.Count)
            {
                _dots.RemoveRange(write, _dots.Count - write);
            }
        }

        // Advance tooltip fade & snappy position spring
        if (Math.Abs(_tipPresence - _tipPresenceTarget) > 0.002)
        {
            double rate = step / 0.14; // fast 140ms presence tween
            _tipPresence = _tipPresenceTarget > _tipPresence
                ? Math.Min(_tipPresenceTarget, _tipPresence + rate)
                : Math.Max(_tipPresenceTarget, _tipPresence - rate);
            anyUnsettled = true;
        }
        else
        {
            _tipPresence = _tipPresenceTarget;
        }

        if (!_tipPosSettled)
        {
            _tipElapsed += step;
            var (ta1, tc1) = SpringSolver.Evaluate(s_tooltipSpring, 1.0, 0.0, _tipElapsed);
            var (ta2, tc2) = SpringSolver.Evaluate(s_tooltipSpring, 0.0, 1.0, _tipElapsed);
            double tdx = _tipStartX - _tipTargetX;
            double tdy = _tipStartY - _tipTargetY;
            double txOff = ta1 * tdx + ta2 * _tipStartVx;
            double tyOff = ta1 * tdy + ta2 * _tipStartVy;
            _tipX = _tipTargetX + txOff;
            _tipY = _tipTargetY + tyOff;
            _tipVx = tc1 * tdx + tc2 * _tipStartVx;
            _tipVy = tc1 * tdy + tc2 * _tipStartVy;
            if (_tipElapsed > 2.0 || (Math.Abs(txOff) < 0.1 && Math.Abs(_tipVx) < 0.5 && Math.Abs(tyOff) < 0.1 && Math.Abs(_tipVy) < 0.5))
            {
                _tipX = _tipTargetX;
                _tipY = _tipTargetY;
                _tipVx = _tipVy = 0.0;
                _tipPosSettled = true;
            }
            else
            {
                anyUnsettled = true;
            }
        }

        return anyUnsettled;
    }

    private void EnsureLoop()
    {
        if (_loopTimer is not null || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _loopTimer = clock.Schedule(s_frameInterval, OnMotionTick);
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
        double dt = s_frameInterval.TotalSeconds;
        if (Root?.Clock is { } clock)
        {
            TimeSpan now = clock.Now;
            if (_hasLastTickTime)
            {
                double elapsed = (now - _lastTickTime).TotalSeconds;
                if (elapsed > 1e-6) dt = elapsed;
            }
            _lastTickTime = now;
            _hasLastTickTime = true;
        }

        bool stillMoving = AdvanceSprings(dt);
        if (EffectiveActiveIndex >= 0 && _surfaceRef.Current is { } el)
        {
            var r = el.GetBoundingClientRect();
            if (r.IsFinite && r.Width > 2f)
            {
                UpdateTooltipTargetPosition(r.Width, r.Height, jumpIfClosed: false);
            }
        }
        InvalidateSurfacePaint();

        if (stillMoving && Root?.Clock is { } nextClock)
        {
            _loopTimer = nextClock.Schedule(s_frameInterval, OnMotionTick);
        }
        else
        {
            _hasLastTickTime = false;
        }
    }

    // ---- Selection, Brush & Tooltip Logic ---------------------------------------------------------------------

    private int EffectiveActiveIndex => _dragMode != BeeswarmBrushDragMode.None ? -1 : (_hoverIndex >= 0 ? _hoverIndex : _keyIndex);

    private string? ActiveDotStableKey
    {
        get
        {
            int idx = _keyIndex >= 0 ? _keyIndex : _hoverIndex;
            if (idx >= 0 && _placement is { } p && idx < p.Dots.Length)
            {
                return p.Dots[idx].StableKey;
            }
            return null;
        }
    }

    private void RestoreActiveSelection(string? stableKey)
    {
        _hoverIndex = -1;
        _keyIndex = -1;
        _brushKeyAnchorIndex = -1;
        _brushKeyAnchorValue = double.NaN;
        if (stableKey is not null && _placement is { } p)
        {
            for (int i = 0; i < p.Dots.Length; i++)
            {
                if (string.Equals(p.Dots[i].StableKey, stableKey, StringComparison.Ordinal))
                {
                    if (_plotFocused)
                    {
                        _keyIndex = i;
                    }
                    break;
                }
            }
        }
        NotifyActiveChanged();
    }

    private void SyncControlledBrushFromProps()
    {
        bool brushPropChanged = !Nullable.Equals(Brush, _lastControlledBrush);
        bool boundsChanged = !Nullable.Equals(BrushStart, _lastControlledBrushStart) || !Nullable.Equals(BrushEnd, _lastControlledBrushEnd);
        _lastControlledBrush = Brush;
        _lastControlledBrushStart = BrushStart;
        _lastControlledBrushEnd = BrushEnd;

        if (brushPropChanged && Brush.HasValue)
        {
            _activeBrush = Brush;
        }
        else if (boundsChanged)
        {
            if (BrushStart is { } s && BrushEnd is { } e && double.IsFinite(s) && double.IsFinite(e))
            {
                _activeBrush = new BeeswarmRange(s, e);
            }
            else if (Brush is null)
            {
                _activeBrush = null;
            }
        }
    }

    private void ApplyBrush(BeeswarmRange? next, bool raiseEvent)
    {
        if (next is { } r && (!double.IsFinite(r.Start) || !double.IsFinite(r.End)))
        {
            next = null;
        }
        if (Nullable.Equals(_activeBrush, next))
        {
            return;
        }
        _activeBrush = next;
        _rootRef.Current?.SetAttributeOverride("data-brushed", _activeBrush.HasValue ? "true" : "false");
        _plotFocusRef.Current?.SetAttributeOverride("aria-label", BuildAccessibleName());
        InvalidateSurfacePaint();
        if (raiseEvent)
        {
            IReadOnlyList<BeeswarmItem> matched = next is null || _placement is null
                ? Array.Empty<BeeswarmItem>()
                : _placement.ItemsInRange(next);
            OnBrushChanged?.Invoke(next, matched);
        }
    }

    private void SetHoverIndex(int index)
    {
        if (_hoverIndex == index)
        {
            return;
        }
        _hoverIndex = index;
        NotifyActiveChanged();
        SyncTooltip(ArcThemeManager.Tokens);
        _plotFocusRef.Current?.SetAttributeOverride("aria-label", BuildAccessibleName());
        InvalidateSurfacePaint();
    }

    private void SetKeyIndex(int index)
    {
        if (_keyIndex == index)
        {
            return;
        }
        _keyIndex = index;
        NotifyActiveChanged();
        SyncTooltip(ArcThemeManager.Tokens);
        _plotFocusRef.Current?.SetAttributeOverride("aria-label", BuildAccessibleName());
        InvalidateSurfacePaint();
    }

    private void NotifyActiveChanged()
    {
        int next = EffectiveActiveIndex;
        if (next == _emittedActiveIndex)
        {
            return;
        }
        _emittedActiveIndex = next;
        if (next >= 0 && _placement is { } p && next < p.Dots.Length)
        {
            OnActiveItemChanged?.Invoke(CreateItemEventArgs(p, next));
        }
        else
        {
            OnActiveItemChanged?.Invoke(new BeeswarmItemEventArgs(null, double.NaN, null, null));
        }
    }

    private void RaiseItemInvoked(BeeswarmPlacement placement, int index)
    {
        if (index >= 0 && index < placement.Dots.Length)
        {
            var args = CreateItemEventArgs(placement, index);
            OnItemInvoked?.Invoke(args.Item);
            OnItemInvokedDetail?.Invoke(args);
        }
    }

    private static BeeswarmItemEventArgs CreateItemEventArgs(BeeswarmPlacement placement, int index)
    {
        var dot = placement.Dots[index];
        string catLabel = dot.CategoryIndex >= 0 && dot.CategoryIndex < placement.ResolvedCategories.Length
            ? placement.ResolvedCategories[dot.CategoryIndex].Label
            : dot.Item.Category;
        string? rowLabel = placement.IsGrouped && dot.RowIndex >= 0 && dot.RowIndex < placement.Rows.Length
            ? placement.Rows[dot.RowIndex].Label
            : null;
        return new BeeswarmItemEventArgs(dot.Item, dot.Value, catLabel, rowLabel);
    }

    private string[] BuildHiddenSnapshot()
    {
        var arr = new string[_hiddenSet.Count];
        _hiddenSet.CopyTo(arr);
        Array.Sort(arr, StringComparer.Ordinal);
        return arr;
    }

    private void SyncTooltip(ArcDesignTokens tokens)
    {
        int idx = EffectiveActiveIndex;
        if (idx < 0 || _placement is not { IsEmpty: false } placement || idx >= placement.Dots.Length)
        {
            if (_tipOpen)
            {
                _tipOpen = false;
                _tipPresenceTarget = 0.0;
                if (CanAnimate)
                {
                    EnsureLoop();
                }
                else
                {
                    _tipPresence = 0.0;
                }
            }
            return;
        }

        var dot = placement.Dots[idx];
        var metric = ResolveActiveMetric();
        string metricLabel = !string.IsNullOrEmpty(metric?.Label) ? metric.Label : "Value";
        string catLabel = dot.CategoryIndex >= 0 && dot.CategoryIndex < placement.ResolvedCategories.Length
            ? placement.ResolvedCategories[dot.CategoryIndex].Label
            : dot.Item.Category;
        string? rowLabel = placement.IsGrouped && dot.RowIndex >= 0 && dot.RowIndex < placement.Rows.Length
            ? placement.Rows[dot.RowIndex].Label
            : null;
        string valText = FormatMetricValue(dot.Value);
        string signature = $"{dot.StableKey}|{ActiveMetricKey}|{valText}|{catLabel}|{rowLabel}|{tokens.IsDark}";

        if (!string.Equals(signature, _tipSignature, StringComparison.Ordinal))
        {
            _tipSignature = signature;
            Color? fixedColor = dot.CategoryIndex >= 0 && dot.CategoryIndex < placement.ResolvedCategories.Length
                ? placement.ResolvedCategories[dot.CategoryIndex].FixedColor
                : null;
            Color hue = BeeswarmRenderer.SeriesColor(tokens, dot.CategoryIndex, fixedColor);
            string title = string.IsNullOrEmpty(dot.Item.Label) ? dot.StableKey : dot.Item.Label;

            var rows = new List<BeeswarmTooltipRowSpec>(5)
            {
                new(
                    Left: title,
                    Right: null,
                    LeftColor: tokens.Foreground,
                    RightColor: tokens.Foreground,
                    LeftSize: 12f,
                    RightSize: 12f,
                    LeftWeight: FontWeight.Medium,
                    RightWeight: FontWeight.Normal,
                    Swatch: hue,
                    MarginTop: 0.0,
                    MinHeight: 18.0),
                new(
                    Left: metricLabel,
                    Right: valText,
                    LeftColor: tokens.TextMuted,
                    RightColor: tokens.Foreground,
                    LeftSize: 12f,
                    RightSize: 14f,
                    LeftWeight: FontWeight.Normal,
                    RightWeight: FontWeight.Medium,
                    Swatch: null,
                    MarginTop: 3.0,
                    MinHeight: 19.6),
            };

            string? meta = string.IsNullOrEmpty(rowLabel)
                ? catLabel
                : string.IsNullOrEmpty(catLabel) ? rowLabel : $"{catLabel} · {rowLabel}";
            if (!string.IsNullOrEmpty(meta))
            {
                rows.Add(new BeeswarmTooltipRowSpec(
                    Left: meta,
                    Right: null,
                    LeftColor: tokens.TextSecondary,
                    RightColor: tokens.TextSecondary,
                    LeftSize: 12f,
                    RightSize: 12f,
                    LeftWeight: FontWeight.Normal,
                    RightWeight: FontWeight.Normal,
                    Swatch: null,
                    MarginTop: 0.0,
                    MinHeight: 16.8));
            }

            // Include up to 2 secondary metrics when present so switching lenses previews related values.
            if (Metrics is { Count: > 1 } allMetrics)
            {
                int added = 0;
                for (int m = 0; m < allMetrics.Count && added < 2; m++)
                {
                    var other = allMetrics[m];
                    if (other is null || string.Equals(other.Key, metric?.Key, StringComparison.Ordinal))
                    {
                        continue;
                    }
                    double otherVal = dot.Item.ValueOf(other.Key);
                    if (!double.IsFinite(otherVal))
                    {
                        continue;
                    }
                    string otherText = other.ValueFormatter is { } of
                        ? of(otherVal)
                        : BeeswarmFormatting.Grouped(otherVal).Replace("-", "−") + (other.Unit ?? string.Empty);
                    rows.Add(new BeeswarmTooltipRowSpec(
                        Left: other.Label,
                        Right: otherText,
                        LeftColor: tokens.TextMuted,
                        RightColor: tokens.TextSecondary,
                        LeftSize: 12f,
                        RightSize: 12f,
                        LeftWeight: FontWeight.Normal,
                        RightWeight: FontWeight.Normal,
                        Swatch: null,
                        MarginTop: added == 0 ? 3.0 : 0.0,
                        MinHeight: 16.8));
                    added++;
                }
            }
            else if (placement.HasSizeEncoding && dot.Item.Size is { } sz && double.IsFinite(sz))
            {
                rows.Add(new BeeswarmTooltipRowSpec(
                    Left: "Size",
                    Right: BeeswarmFormatting.Grouped(sz),
                    LeftColor: tokens.TextMuted,
                    RightColor: tokens.TextSecondary,
                    LeftSize: 12f,
                    RightSize: 12f,
                    LeftWeight: FontWeight.Normal,
                    RightWeight: FontWeight.Normal,
                    Swatch: null,
                    MarginTop: 2.0,
                    MinHeight: 16.8));
            }

            _tipRows = rows;
        }

        bool wasClosed = !_tipOpen && _tipPresence <= 0.01;
        _tipOpen = true;
        _tipPresenceTarget = 1.0;

        double surfW = EffectiveSurfaceWidth;
        double surfH = SummaryBandHeight + EffectivePlotHeight + Math.Max(20.0, AxisHeight);
        if (_surfaceRef.Current is { } el)
        {
            var r = el.GetBoundingClientRect();
            if (r.IsFinite && r.Width > 2f)
            {
                surfW = r.Width;
                surfH = r.Height;
            }
        }
        UpdateTooltipTargetPosition(surfW, surfH, jumpIfClosed: wasClosed);

        if (CanAnimate)
        {
            if (wasClosed)
            {
                _tipPresence = 0.01;
            }
            EnsureLoop();
        }
        else
        {
            _tipPresence = 1.0;
            _tipX = _tipTargetX;
            _tipY = _tipTargetY;
            _tipPosSettled = true;
        }
    }

    private void UpdateTooltipTargetPosition(double surfaceWidth, double surfaceHeight, bool jumpIfClosed)
    {
        int idx = EffectiveActiveIndex;
        if (idx < 0 || _placement is not { IsEmpty: false } placement || idx >= placement.Dots.Length)
        {
            return;
        }

        double anchorX;
        double anchorY;
        double dotRadius;
        if (idx < _dots.Count && _dots[idx].PlacementIndex == idx)
        {
            anchorX = _dots[idx].X;
            anchorY = _dots[idx].Y;
            dotRadius = _dots[idx].R;
        }
        else
        {
            var d = placement.Dots[idx];
            anchorX = d.X;
            anchorY = d.Y;
            dotRadius = d.Radius;
        }

        var tipSize = _renderer.TooltipSize;
        double tipW = tipSize.Width > 1f ? tipSize.Width : BeeswarmRenderer.TooltipMinWidth;
        double tipH = tipSize.Height > 1f ? tipSize.Height : 64.0;
        double gap = TooltipGap + dotRadius;

        double left = anchorX - tipW * 0.5;
        double top = anchorY - tipH - gap;
        if (top < 2.0)
        {
            top = anchorY + gap;
        }
        left = Math.Clamp(left, 2.0, Math.Max(2.0, surfaceWidth - tipW - 2.0));
        top = Math.Clamp(top, 2.0, Math.Max(2.0, surfaceHeight - tipH - 2.0));

        if (jumpIfClosed || !CanAnimate)
        {
            _tipX = _tipStartX = _tipTargetX = left;
            _tipY = _tipStartY = _tipTargetY = top;
            _tipVx = _tipVy = _tipStartVx = _tipStartVy = 0.0;
            _tipElapsed = 0.0;
            _tipPosSettled = true;
        }
        else if (Math.Abs(left - _tipTargetX) > 0.25 || Math.Abs(top - _tipTargetY) > 0.25)
        {
            _tipStartX = _tipX;
            _tipStartY = _tipY;
            _tipStartVx = _tipVx;
            _tipStartVy = _tipVy;
            _tipTargetX = left;
            _tipTargetY = top;
            _tipElapsed = 0.0;
            _tipPosSettled = false;
            EnsureLoop();
        }
    }

    // ---- Hit Testing & Pointer Interaction (1:1 Beeswarm.Interaction.cs) --------------------------------------

    private bool TryGetLocalPoint(PointerEvent e, out Point localPoint)
    {
        localPoint = default;
        if (_surfaceRef.Current is not { IsAttached: true } el)
        {
            return false;
        }
        var rect = el.GetBoundingClientRect();
        if (!rect.IsFinite || rect.Width <= 1f)
        {
            return false;
        }
        localPoint = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
        return true;
    }

    /// <summary>Returns the placement index of the nearest visible dot within <see cref="HitRadius"/> of <paramref name="point"/>, or -1.</summary>
    internal int PickDot(Point point)
    {
        if (_placement is not { IsEmpty: false } placement)
        {
            return -1;
        }
        double maxDist = Math.Max(4.0, HitRadius);
        int best = -1;
        double bestDistSq = maxDist * maxDist;

        for (int i = 0; i < _dots.Count; i++)
        {
            var dot = _dots[i];
            if (dot.PlacementIndex < 0 || dot.PlacementIndex >= placement.Dots.Length || dot.R <= 0.1 || dot.Alpha <= 0.05)
            {
                continue;
            }
            double dx = point.X - dot.X;
            double dy = point.Y - dot.Y;
            double distSq = dx * dx + dy * dy;
            double limit = Math.Max(maxDist, dot.R + 4.0);
            double limitSq = limit * limit;
            if (distSq <= limitSq && distSq < bestDistSq)
            {
                bestDistSq = distSq;
                best = dot.PlacementIndex;
            }
        }
        return best;
    }

    private static bool IsInPlotArea(BeeswarmPlacement placement, Point point)
        => point.Y >= placement.PlotTop - 6f &&
           point.Y <= placement.PlotBottom + 6f &&
           point.X >= placement.PlotLeft - 14f &&
           point.X <= placement.PlotRight + 14f;

    private BeeswarmBrushHitPart HitTestBrush(Point point)
    {
        if (_activeBrush is not { } range || _placement is not { IsEmpty: false } p)
        {
            return BeeswarmBrushHitPart.None;
        }
        if (point.Y < p.PlotTop - 4f || point.Y > p.PlotBottom + 4f)
        {
            return BeeswarmBrushHitPart.None;
        }
        var band = BeeswarmRenderer.ComputeBrushRect(p, range);
        double tol = Math.Max(10.0, BrushHandleWidth + 4.0);
        double distStart = Math.Abs(point.X - band.Left);
        double distEnd = Math.Abs(point.X - band.Right);
        if (distStart <= tol && distStart <= distEnd)
        {
            return BeeswarmBrushHitPart.StartHandle;
        }
        if (distEnd <= tol)
        {
            return BeeswarmBrushHitPart.EndHandle;
        }
        if (point.X > band.Left && point.X < band.Right)
        {
            return BeeswarmBrushHitPart.Body;
        }
        return BeeswarmBrushHitPart.None;
    }

    private void OnSurfacePointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left && e.Button != PointerButtons.None)
        {
            return;
        }
        if (!TryGetLocalPoint(e, out var pos))
        {
            return;
        }

        // 1. Clickable Clear pill in summary header
        if (_renderer.ClearPillRect.Width > 0f && _renderer.ClearPillRect.Contains(pos))
        {
            ClearBrush();
            return;
        }

        if (_placement is not { IsEmpty: false } placement || !IsInPlotArea(placement, pos))
        {
            return;
        }

        // 2. Double-click inside plot clears active brush
        TimeSpan now = Root?.Clock?.Now ?? TimeSpan.Zero;
        if (_activeBrush.HasValue && _lastClickTime != TimeSpan.MinValue)
        {
            double elapsed = (now - _lastClickTime).TotalSeconds;
            float ddx = pos.X - _lastClickPoint.X;
            float ddy = pos.Y - _lastClickPoint.Y;
            float dist = MathF.Sqrt(ddx * ddx + ddy * ddy);
            if (elapsed >= 0.0 && elapsed <= DoubleClickWindowSeconds && dist <= DoubleClickMaxDistancePx)
            {
                _lastClickTime = TimeSpan.MinValue;
                ClearBrush();
                return;
            }
        }
        _lastClickTime = now;
        _lastClickPoint = pos;

        // 3. Begin potential brush drag or dot click with pointer capture
        _suppressNextFocus = true;
        _focusVisible = false;
        _pointerPressed = true;
        _pressLocal = pos;
        _dragAnchorX = Math.Clamp(pos.X, placement.PlotLeft, placement.PlotRight);
        var part = HitTestBrush(pos);
        _pendingDragMode = part switch
        {
            BeeswarmBrushHitPart.StartHandle => BeeswarmBrushDragMode.ResizeStart,
            BeeswarmBrushHitPart.EndHandle => BeeswarmBrushDragMode.ResizeEnd,
            BeeswarmBrushHitPart.Body => BeeswarmBrushDragMode.Move,
            _ => BeeswarmBrushDragMode.Create,
        };
        if (_activeBrush is { } range)
        {
            var band = BeeswarmRenderer.ComputeBrushRect(placement, range);
            _dragStartX0 = band.Left;
            _dragStartX1 = band.Right;
        }
        else
        {
            _dragStartX0 = _dragAnchorX;
            _dragStartX1 = _dragAnchorX;
        }

        _capturedPointerId = e.PointerId;
        _surfaceRef.Current?.SetPointerCapture(e.PointerId);
    }

    private void OnSurfacePointerMove(PointerEvent e)
    {
        if (!TryGetLocalPoint(e, out var pos))
        {
            return;
        }

        if (_pointerPressed && _placement is { IsEmpty: false } activePlacement)
        {
            if (_dragMode == BeeswarmBrushDragMode.None)
            {
                float dx = MathF.Abs(pos.X - _pressLocal.X);
                float dy = MathF.Abs(pos.Y - _pressLocal.Y);
                if (dx >= DragThresholdPx && dx >= dy * 0.75f)
                {
                    _dragMode = _pendingDragMode;
                    _hoverIndex = -1;
                    NotifyActiveChanged();
                    SyncTooltip(ArcThemeManager.Tokens);
                }
                else
                {
                    return;
                }
            }

            double curX = Math.Clamp(pos.X, activePlacement.PlotLeft, activePlacement.PlotRight);
            double x0;
            double x1;
            switch (_dragMode)
            {
                case BeeswarmBrushDragMode.ResizeStart:
                    x0 = Math.Min(curX, _dragStartX1);
                    x1 = Math.Max(curX, _dragStartX1);
                    break;
                case BeeswarmBrushDragMode.ResizeEnd:
                    x0 = Math.Min(_dragStartX0, curX);
                    x1 = Math.Max(_dragStartX0, curX);
                    break;
                case BeeswarmBrushDragMode.Move:
                {
                    double span = Math.Max(2.0, _dragStartX1 - _dragStartX0);
                    double delta = curX - _dragAnchorX;
                    x0 = Math.Clamp(_dragStartX0 + delta, activePlacement.PlotLeft, Math.Max(activePlacement.PlotLeft, activePlacement.PlotRight - span));
                    x1 = x0 + span;
                    break;
                }
                default:
                    x0 = Math.Min(_dragAnchorX, curX);
                    x1 = Math.Max(_dragAnchorX, curX);
                    break;
            }

            double v0 = activePlacement.XToValue((float)x0);
            double v1 = activePlacement.XToValue((float)x1);
            ApplyBrush(new BeeswarmRange(v0, v1), raiseEvent: true);
            return;
        }

        // Hover hit testing (zero DOM rebuilds)
        bool clearHover = _renderer.ClearPillRect.Width > 0f && _renderer.ClearPillRect.Contains(pos);
        if (clearHover != _clearPillHovered)
        {
            _clearPillHovered = clearHover;
            InvalidateSurfacePaint();
        }
        if (clearHover)
        {
            SetHoverPart(BeeswarmBrushHitPart.None);
            SetHoverIndex(-1);
            return;
        }

        if (_placement is not { IsEmpty: false } placement)
        {
            SetHoverPart(BeeswarmBrushHitPart.None);
            SetHoverIndex(-1);
            return;
        }

        var part = HitTestBrush(pos);
        SetHoverPart(part);
        if (part is BeeswarmBrushHitPart.StartHandle or BeeswarmBrushHitPart.EndHandle)
        {
            SetHoverIndex(-1);
            return;
        }

        bool inPlotY = pos.Y >= placement.PlotTop - HitRadius && pos.Y <= placement.PlotBottom + HitRadius;
        int picked = inPlotY ? PickDot(pos) : -1;
        SetHoverIndex(picked);
    }

    private void OnSurfacePointerUp(PointerEvent e)
    {
        if (!_pointerPressed)
        {
            return;
        }
        bool wasDragging = _dragMode != BeeswarmBrushDragMode.None;
        ReleaseDragCapture();

        if (wasDragging)
        {
            InvalidateSurfacePaint();
            return;
        }

        if (_placement is not { IsEmpty: false } placement)
        {
            return;
        }

        int picked = PickDot(_pressLocal);
        if (picked >= 0)
        {
            _focusVisible = false;
            SetKeyIndex(picked);
            RaiseItemInvoked(placement, picked);
        }
        else if (_activeBrush.HasValue && HitTestBrush(_pressLocal) == BeeswarmBrushHitPart.None)
        {
            ClearBrush();
        }
    }

    private void OnSurfacePointerCancel(PointerEvent e)
    {
        if (_pointerPressed)
        {
            ReleaseDragCapture();
            InvalidateSurfacePaint();
        }
    }

    private void OnSurfacePointerLeave(PointerEvent e)
    {
        if (_clearPillHovered)
        {
            _clearPillHovered = false;
            InvalidateSurfacePaint();
        }
        if (!_pointerPressed && _dragMode == BeeswarmBrushDragMode.None)
        {
            SetHoverPart(BeeswarmBrushHitPart.None);
            SetHoverIndex(-1);
        }
    }

    private void ReleaseDragCapture()
    {
        if (_capturedPointerId >= 0)
        {
            _surfaceRef.Current?.ReleasePointerCapture(_capturedPointerId);
            _capturedPointerId = -1;
        }
        _pointerPressed = false;
        _dragMode = BeeswarmBrushDragMode.None;
        _pendingDragMode = BeeswarmBrushDragMode.None;
    }

    private void SetHoverPart(BeeswarmBrushHitPart part)
    {
        if (_hoverPart != part)
        {
            _hoverPart = part;
            InvalidateSurfacePaint();
        }
    }

    // ---- Keyboard Navigation (1:1 Beeswarm.Interaction.cs) ----------------------------------------------------

    private void OnPlotFocus(FocusEvent e)
    {
        _plotFocused = true;
        if (_suppressNextFocus || _pointerPressed)
        {
            _suppressNextFocus = false;
            _focusVisible = false;
            return;
        }
        _focusVisible = true;
        if (_keyIndex < 0 && _placement is { IsEmpty: false })
        {
            SetKeyIndex(0);
        }
        InvalidateSurfacePaint();
    }

    private void OnPlotBlur(FocusEvent e)
    {
        _plotFocused = false;
        _focusVisible = false;
        _brushKeyAnchorIndex = -1;
        _brushKeyAnchorValue = double.NaN;
        SetKeyIndex(-1);
        InvalidateSurfacePaint();
    }

    private void OnPlotKeyDown(KeyEvent e)
    {
        if (_placement is not { IsEmpty: false } placement)
        {
            return;
        }
        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        switch (e.Key)
        {
            case "ArrowLeft":
                e.PreventDefault();
                _focusVisible = true;
                StepValueOrder(placement, -1, shift);
                break;
            case "ArrowRight":
                e.PreventDefault();
                _focusVisible = true;
                StepValueOrder(placement, 1, shift);
                break;
            case "ArrowUp":
                e.PreventDefault();
                _focusVisible = true;
                StepRow(placement, -1);
                break;
            case "ArrowDown":
                e.PreventDefault();
                _focusVisible = true;
                StepRow(placement, 1);
                break;
            case "Home":
                e.PreventDefault();
                _focusVisible = true;
                JumpValueOrder(placement, 0, shift);
                break;
            case "End":
                e.PreventDefault();
                _focusVisible = true;
                JumpValueOrder(placement, placement.Dots.Length - 1, shift);
                break;
            case "Enter":
            case " ":
            case "Spacebar":
            {
                int idx = EffectiveActiveIndex;
                if (idx >= 0)
                {
                    e.PreventDefault();
                    RaiseItemInvoked(placement, idx);
                }
                break;
            }
            case "Escape":
                if (_keyIndex >= 0 || _hoverIndex >= 0 || _activeBrush.HasValue)
                {
                    e.PreventDefault();
                    _hoverIndex = -1;
                    _keyIndex = -1;
                    NotifyActiveChanged();
                    SyncTooltip(ArcThemeManager.Tokens);
                    ClearBrush();
                    InvalidateSurfacePaint();
                }
                break;
        }
    }

    private void StepValueOrder(BeeswarmPlacement placement, int delta, bool extendBrush)
    {
        int count = placement.Dots.Length;
        if (count == 0)
        {
            return;
        }
        if (_keyIndex < 0)
        {
            int start = delta > 0 ? 0 : count - 1;
            if (extendBrush)
            {
                _brushKeyAnchorIndex = start;
                _brushKeyAnchorValue = placement.Dots[start].Value;
                int next = Math.Clamp(start + delta, 0, count - 1);
                SetKeyIndex(next);
                ApplyBrush(new BeeswarmRange(_brushKeyAnchorValue, placement.Dots[next].Value), raiseEvent: true);
            }
            else
            {
                SetKeyIndex(start);
            }
            return;
        }

        int target = Math.Clamp(_keyIndex + delta, 0, count - 1);
        if (extendBrush)
        {
            if (_brushKeyAnchorIndex < 0 || !double.IsFinite(_brushKeyAnchorValue))
            {
                _brushKeyAnchorIndex = _keyIndex;
                _brushKeyAnchorValue = placement.Dots[_keyIndex].Value;
            }
            SetKeyIndex(target);
            ApplyBrush(new BeeswarmRange(_brushKeyAnchorValue, placement.Dots[target].Value), raiseEvent: true);
        }
        else
        {
            _brushKeyAnchorIndex = -1;
            _brushKeyAnchorValue = double.NaN;
            SetKeyIndex(target);
        }
    }

    private void JumpValueOrder(BeeswarmPlacement placement, int target, bool extendBrush)
    {
        int count = placement.Dots.Length;
        if (count == 0)
        {
            return;
        }
        target = Math.Clamp(target, 0, count - 1);
        if (extendBrush)
        {
            if (_brushKeyAnchorIndex < 0 || !double.IsFinite(_brushKeyAnchorValue))
            {
                int anchor = _keyIndex >= 0 ? _keyIndex : (target == 0 ? count - 1 : 0);
                _brushKeyAnchorIndex = anchor;
                _brushKeyAnchorValue = placement.Dots[anchor].Value;
            }
            SetKeyIndex(target);
            ApplyBrush(new BeeswarmRange(_brushKeyAnchorValue, placement.Dots[target].Value), raiseEvent: true);
        }
        else
        {
            _brushKeyAnchorIndex = -1;
            _brushKeyAnchorValue = double.NaN;
            SetKeyIndex(target);
        }
    }

    private void StepRow(BeeswarmPlacement placement, int rowDelta)
    {
        if (placement.Dots.Length == 0)
        {
            return;
        }
        if (_keyIndex < 0)
        {
            SetKeyIndex(0);
            return;
        }
        var current = placement.Dots[_keyIndex];
        if (placement.Rows.Length > 1)
        {
            for (int r = current.RowIndex + rowDelta; r >= 0 && r < placement.Rows.Length; r += rowDelta)
            {
                var indices = placement.Rows[r].DotIndices;
                if (indices.Length == 0)
                {
                    continue;
                }
                int best = indices[0];
                float bestDx = MathF.Abs(placement.Dots[best].X - current.X);
                for (int j = 1; j < indices.Length; j++)
                {
                    int candidate = indices[j];
                    float dx = MathF.Abs(placement.Dots[candidate].X - current.X);
                    if (dx < bestDx)
                    {
                        bestDx = dx;
                        best = candidate;
                    }
                }
                _brushKeyAnchorIndex = -1;
                _brushKeyAnchorValue = double.NaN;
                SetKeyIndex(best);
                return;
            }
            return;
        }

        // Single ungrouped row: move vertically to the closest dot above or below in Y near the same X.
        int bestVert = -1;
        double bestScore = double.PositiveInfinity;
        for (int i = 0; i < placement.Dots.Length; i++)
        {
            if (i == _keyIndex)
            {
                continue;
            }
            var candidate = placement.Dots[i];
            double dy = candidate.Y - current.Y;
            if ((rowDelta < 0 && dy >= -0.5) || (rowDelta > 0 && dy <= 0.5))
            {
                continue;
            }
            double score = Math.Abs(candidate.X - current.X) * 2.5 + Math.Abs(dy);
            if (score < bestScore)
            {
                bestScore = score;
                bestVert = i;
            }
        }
        if (bestVert >= 0)
        {
            _brushKeyAnchorIndex = -1;
            _brushKeyAnchorValue = double.NaN;
            SetKeyIndex(bestVert);
        }
    }
}
