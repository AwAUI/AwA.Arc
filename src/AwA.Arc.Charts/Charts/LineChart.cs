using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Single named numeric series for <see cref="LineChart"/>.</summary>
public sealed record LineSeries(string Name, IReadOnlyList<double> Values, Color? Color = null)
{
    /// <summary>Stable identity across range and data updates (defaults to <see cref="Name"/>).</summary>
    public string? Key { get; init; }

    /// <summary>Draws the series with Arc's dashed comparison style (4 5 dash, 1.75 px stroke) and omits the default area wash.</summary>
    public bool IsDashed { get; init; }

    /// <summary>Overrides whether a vertical gradient area wash renders under this series; null follows <see cref="LineChart.ShowArea"/>.</summary>
    public bool? HasArea { get; init; }
}

/// <summary>
/// Arc's multi-series line &amp; area chart: Fritsch–Carlson monotone cubic, linear, or step curves with
/// vertical gradient area washes, nice-tick springing Y value axis &amp; right-anchored X category axis,
/// 840 ms pen-stroke mount reveal, 241-point shared-grid spring morphing across ranges, interactive legend
/// toggling &amp; hover spotlighting, gliding crosshair with glowing focus-ring dots, spring-gliding floating
/// multi-series tooltip card, full keyboard scrubbing, and loading breath — rendered on a retained
/// <see cref="DrawingSurface"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class LineChart : Component
{
    private static readonly CultureInfo s_culture = global::AwA.Arc.ArcCulture.Get("en-US");
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _plotFocusRef = new();
    private readonly LineChartRenderer _renderer = new();

    // Discrete legend toggle revision (only bumped on explicit user legend click; never per-frame)
    private readonly State<int> _legendRevision = new(0);
    private readonly HashSet<string> _internalHidden = new(StringComparer.Ordinal);

    // Data state (reused/updated only on prop change)
    private string[] _keys = Array.Empty<string>();
    private LineSeries[] _series = Array.Empty<LineSeries>();
    private double[][] _rawValues = Array.Empty<double[]>();
    private string[] _resolvedLabels = Array.Empty<string>();
    private int _pointCount;

    // Motion state (all plain fields -> ZERO DOM rebuilds per animation or hover frame!)
    private readonly LineChartMath.LineMorphEngine _morph = new();
    private readonly LineChartMath.ValueAxisState _axis = new();
    private readonly Dictionary<string, LineChartMath.ScalarSpring> _presence = new(StringComparer.Ordinal);
    private LineChartMath.ScalarTween _reveal = new(1.0);
    private LineChartMath.ScalarSpring _crosshair = new(1.0);
    private LineChartMath.ScalarTween _scrub = new(0.0);
    private LineChartMath.ScalarTween _spotlight = new(0.0);
    private readonly LineChartMath.SpringArray _tooltipPos = new();
    private LineChartMath.ScalarTween _tooltipShown = new(0.0);
    private LineChartMath.ScalarTween _breathFade = new(1.0);
    private double _breathPhase;
    private bool _breathActive;

    // Cached geometry & pre-allocated scratch buffers
    private Point[] _pointScratch = Array.Empty<Point>();
    private Point[][] _vertexDotBuffers = Array.Empty<Point[]>();
    private LineChartRenderer.SeriesVisual[] _seriesVisuals = Array.Empty<LineChartRenderer.SeriesVisual>();
    private LineChartRenderer.CrosshairDot[] _crosshairDots = Array.Empty<LineChartRenderer.CrosshairDot>();
    private readonly List<int> _axisPicks = new();
    private readonly List<LineChartRenderer.TooltipRow> _tooltipRows = new();
    private readonly double[] _tooltipTarget = new double[2];

    private bool _geometryDirty = true;
    private bool _scaleInitialized;
    private double _surfaceWidth;
    private double _lastGeoPlotWidth = -1.0;
    private double _lastGeoPlotHeight = -1.0;
    private double _lastPicksWidth = -1.0;
    private string[]? _lastPicksLabels;
    private TextEngine? _lastTextEngine;

    // Reading, spotlight & focus state (plain fields -> ZERO DOM rebuilds!)
    private int? _activeIndex;
    private string? _legendHoverKey;
    private bool _wasScrubbing;
    private bool _plotFocused;
    private bool _plotShowFocusRing;
    private bool _pointerCaptured;
    private long _capturedPointerId = -1;
    private string _announcement = string.Empty;
    private string _tooltipTitle = string.Empty;
    private Size _tooltipSize;

    // Prop change tracking
    private bool _initialized;
    private ChartCurve _lastCurve = ChartCurve.Smooth;
    private double? _lastYMin;
    private double? _lastYMax;
    private bool _lastShowArea = true;
    private bool _lastShowDots;
    private bool _lastIsLoading;
    private Func<double, string>? _lastTickFormatter;
    private Func<double, string>? _lastFormatValue;
    private string? _lastUnit;
    private ArcDesignTokens? _lastTokens;
    private int _paintVersion;

    // Diagnostics / perf counters
    private int _buildCount;
    private int _geometryRebuildCount;
    private int _paintCount;

    // UIClock animation driver
    private IDisposable? _loopTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private Action<DrawingSurfacePaintContext>? _drawDelegate;
    private Action<Rect, float>? _boxChangedDelegate;

    public LineChart()
    {
        _tooltipPos.Jump(_tooltipTarget);
    }

    #region Public API

    /// <summary>Optional heading displayed above the legend and plot.</summary>
    public string? Title { get; set; }

    /// <summary>Optional subtitle displayed under <see cref="Title"/>.</summary>
    public string? Description { get; set; }

    /// <summary>Accessible chart name (defaults to <see cref="Title"/> or "Line chart").</summary>
    public string? Label { get; set; }

    /// <summary>Optional measurement unit appended to tooltip values and screen-reader announcements (e.g. "users", "ms").</summary>
    public string? Unit { get; set; }

    /// <summary>Optional category axis name (default "Date").</summary>
    public string CategoryLabel { get; set; } = "Date";

    /// <summary>Named numeric series plotted along the horizontal axis.</summary>
    public IReadOnlyList<LineSeries> Series { get; set; } = Array.Empty<LineSeries>();

    /// <summary>Category / time labels corresponding to each point index in <see cref="Series"/>.</summary>
    public IReadOnlyList<string>? Labels { get; set; }

    /// <summary>Optional fixed width in logical pixels; leave 0 (default) for responsive full container width.</summary>
    public float Width { get; set; }

    private float _height = 220f;

    /// <summary>Plot height in logical pixels (default 220, matching official Arc).</summary>
    public float Height { get => _height; set => _height = value; }

    /// <summary>Alias for <see cref="Height"/> matching official Arc's <c>PlotHeight</c>.</summary>
    public float PlotHeight { get => _height; set => _height = value; }

    /// <summary>Curve interpolation mode: <see cref="ChartCurve.Smooth"/> (monotone cubic), <see cref="ChartCurve.Linear"/>, or <see cref="ChartCurve.Step"/>.</summary>
    public ChartCurve Curve { get; set; } = ChartCurve.Smooth;

    /// <summary>Draws a vertical gradient area wash beneath solid series (default true).</summary>
    public bool ShowArea { get; set; } = true;

    /// <summary>Draws subtle resting dots on data vertices in addition to the glowing crosshair hover dots (default false).</summary>
    public bool ShowDots { get; set; }

    /// <summary>Shows interactive legend toggle pills above the plot (default true).</summary>
    public bool ShowLegend { get; set; } = true;

    /// <summary>Shows the spring-gliding floating multi-series tooltip card on hover or focus (default true).</summary>
    public bool ShowTooltip { get; set; } = true;

    /// <summary>Draws crisp horizontal gridlines at the value ticks (default true).</summary>
    public bool ShowGrid { get; set; } = true;

    /// <summary>Shows right-anchored category labels under the plot (default true).</summary>
    public bool ShowXAxis { get; set; } = true;

    /// <summary>Shows compact numeric tick labels in the right-hand 48 px gutter (default true).</summary>
    public bool ShowYAxis { get; set; } = true;

    /// <summary>Fixes the bottom of the Y value axis (default: zero, or data minimum when negative).</summary>
    public double? YMinimum { get; set; }

    /// <summary>Fixes the top of the Y value axis (default: next nice tick above data).</summary>
    public double? YMaximum { get; set; }

    /// <summary>Optional custom formatter for Y value axis ticks (defaults to compact notation like 1.2K).</summary>
    public Func<double, string>? TickFormatter { get; set; }

    /// <summary>Optional custom formatter for tooltip values and announcements.</summary>
    public Func<double, string>? FormatValue { get; set; }

    /// <summary>Optional controlled list of hidden series keys.</summary>
    public IReadOnlyList<string>? HiddenSeries { get; set; }

    /// <summary>Keeps current shapes dimmed and breathing (or shows a breathing skeleton when empty) while data loads.</summary>
    public bool IsLoading { get; set; }

    /// <summary>Message shown when the chart has no data (default "No data for this range").</summary>
    public string EmptyLabel { get; set; } = "No data for this range";

    /// <summary>
    /// Controls whether the outer panel frame (border + padding + resting shadow) is rendered.
    /// Defaults to null: wraps automatically when <see cref="Title"/> or <see cref="Description"/> is set,
    /// otherwise renders clean and frameless on <c>bg-surface</c> like official Arc.
    /// </summary>
    public bool? ShowFrame { get; set; }

    /// <summary>Plays the 840 ms pen-stroke left-to-right reveal on mount when <see cref="ArcMotionLevel.Full"/> is active (default true).</summary>
    public bool AnimateReveal { get; set; } = true;

    /// <summary>Invoked when the active scrubbed point index changes (null when released).</summary>
    public Action<int?>? OnActiveIndexChanged { get; set; }

    /// <summary>Invoked when legend toggles change the set of hidden series keys.</summary>
    public Action<IReadOnlyList<string>>? OnHiddenSeriesChanged { get; set; }

    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    /// <summary>Currently active scrubbed X index (pointer or keyboard), or null.</summary>
    public int? ActiveIndex => _activeIndex;

    /// <summary>Currently spotlighted series key from legend hover/focus, or null.</summary>
    public string? HighlightedSeriesKey => ResolveHighlightedSeriesKey();

    /// <summary>Live screen-reader summary of the active point or loading state.</summary>
    public string Announcement => _announcement;

    /// <summary>True while any spring, tween, or loading breath animation is actively advancing.</summary>
    public bool IsMotionRunning => _loopTimer is not null;

    internal int BuildCount => _buildCount;
    internal int GeometryRebuildCount => _geometryRebuildCount;
    internal int PaintCount => _paintCount;
    internal double RevealProgress => _reveal.Value;
    internal double ScrubOpacity => _scrub.Value;
    internal double CrosshairFraction => _crosshair.Value;
    internal double TooltipOpacity => _tooltipShown.Value;
    internal Point TooltipPosition => new((float)_tooltipPos[0], (float)_tooltipPos[1]);
    internal double SpotlightValue => _spotlight.Value;
    internal double AxisMin => _axis.Min;
    internal double AxisMax => _axis.Max;
    internal double BreathOpacity => CurrentBreathOpacity();
    internal double PresenceOf(string key) => _presence.TryGetValue(key, out var p) ? p.Value : 1.0;

    /// <summary>Replays the 840 ms pen-stroke left-to-right reveal animation with zero DOM rebuilds.</summary>
    public void PlayReveal()
    {
        if (IsFullMotion)
        {
            _reveal.Jump(0.0);
            _reveal.AnimateTo(1.0, LineChartMath.RevealDurationSec, allowMotion: true, useInOut: true);
            KickMotion();
            InvalidateSurfacePaint();
        }
        else
        {
            _reveal.Jump(1.0);
            InvalidateSurfacePaint();
        }
    }

    /// <summary>Toggles visibility of a series by zero-based index.</summary>
    public void ToggleSeries(int index)
    {
        if (index >= 0 && index < _keys.Length)
        {
            ToggleSeries(_keys[index]);
        }
    }

    /// <summary>Toggles visibility of a series by key, flattening it into the baseline while rescaling the Y axis.</summary>
    public void ToggleSeries(string key)
    {
        if (string.IsNullOrEmpty(key)) return;
        bool wasHidden = IsSeriesHidden(key);
        if (HiddenSeries is null)
        {
            if (wasHidden) _internalHidden.Remove(key);
            else _internalHidden.Add(key);
        }

        var nextHidden = new List<string>(_keys.Length);
        for (int i = 0; i < _keys.Length; i++)
        {
            string k = _keys[i];
            bool isH = string.Equals(k, key, StringComparison.Ordinal) ? !wasHidden : IsSeriesHidden(k);
            if (isH) nextHidden.Add(k);
        }

        SyncPresenceTargets(animate: true, toggledKey: key, toggledHidden: !wasHidden);
        if (!wasHidden && string.Equals(_legendHoverKey, key, StringComparison.Ordinal))
        {
            _legendHoverKey = null;
            UpdateSpotlight(animate: true);
        }

        UpdateScale(animate: true, nextHiddenOverride: nextHidden);
        RebuildTooltipContent(nextHiddenOverride: nextHidden);
        UpdateTooltipTarget(forceJump: false);
        UpdateAnnouncement();
        OnHiddenSeriesChanged?.Invoke(nextHidden.AsReadOnly());

        // Single discrete UI update so legend aria-pressed & strikethrough reflect the click
        _legendRevision.Value = _legendRevision.Peek() + 1;
        KickMotion();
        InvalidateSurfacePaint();
    }

    /// <summary>
    /// Isolates a single series (hiding all others), or restores all series if <paramref name="key"/> is already the only visible series.
    /// </summary>
    public void IsolateSeries(string key)
    {
        if (string.IsNullOrEmpty(key) || _keys.Length <= 1) return;

        bool alreadyIsolated = !IsSeriesHidden(key) && VisibleSeriesCount() == 1;
        var nextHidden = new List<string>(_keys.Length);
        if (!alreadyIsolated)
        {
            for (int i = 0; i < _keys.Length; i++)
            {
                if (!string.Equals(_keys[i], key, StringComparison.Ordinal))
                {
                    nextHidden.Add(_keys[i]);
                }
            }
        }

        if (HiddenSeries is null)
        {
            _internalHidden.Clear();
            for (int i = 0; i < nextHidden.Count; i++)
            {
                _internalHidden.Add(nextHidden[i]);
            }
        }

        for (int i = 0; i < _keys.Length; i++)
        {
            string k = _keys[i];
            double target = nextHidden.Contains(k) ? 0.0 : 1.0;
            if (!_presence.TryGetValue(k, out var spring))
            {
                spring = new LineChartMath.ScalarSpring(target);
            }
            else
            {
                spring.AnimateTo(target, LineChartMath.SettleSpring, IsFullMotion);
            }
            _presence[k] = spring;
        }
        _geometryDirty = true;

        UpdateScale(animate: true, nextHiddenOverride: nextHidden);
        RebuildTooltipContent(nextHiddenOverride: nextHidden);
        UpdateTooltipTarget(forceJump: false);
        UpdateAnnouncement();
        OnHiddenSeriesChanged?.Invoke(nextHidden.AsReadOnly());

        _legendRevision.Value = _legendRevision.Peek() + 1;
        KickMotion();
        InvalidateSurfacePaint();
    }

    #endregion

    #region Lifecycle & Build

    protected override void OnMount()
    {
        if (HasActiveMotion())
        {
            KickMotion();
        }
    }

    protected override void OnUnmount()
    {
        StopLoop();
    }

    protected override Node Build()
    {
        _buildCount++;
        _ = _legendRevision.Value;

        var tokens = ArcThemeManager.Tokens;
        bool themeChanged = !ReferenceEquals(_lastTokens, tokens);
        if (themeChanged)
        {
            _lastTokens = tokens;
            _geometryDirty = true;
            _paintVersion++;
        }

        float plotH = MathF.Max(100f, float.IsFinite(Height) ? Height : 220f);
        bool hasExplicitWidth = float.IsFinite(Width) && Width > 0f;
        float explicitWidth = hasExplicitWidth ? MathF.Max(140f, Width) : 0f;

        bool dataChanged = SyncDataFromProps();
        SyncHiddenFromProps();

        if (!_initialized)
        {
            _initialized = true;
            _lastCurve = Curve;
            _lastYMin = YMinimum;
            _lastYMax = YMaximum;
            _lastShowArea = ShowArea;
            _lastShowDots = ShowDots;
            _lastIsLoading = IsLoading;
            _lastTickFormatter = TickFormatter;
            _lastFormatValue = FormatValue;
            _lastUnit = Unit;

            if (AnimateReveal && IsFullMotion && _pointCount > 0)
            {
                _reveal.Jump(0.0);
                _reveal.AnimateTo(1.0, LineChartMath.RevealDurationSec, allowMotion: true, useInOut: true);
            }
            else
            {
                _reveal.Jump(1.0);
            }

            ApplyLoadingState(IsLoading, isInitial: true);
            if (HasActiveMotion())
            {
                KickMotion();
            }
        }
        else
        {
            bool curveOrScaleChanged = _lastCurve != Curve || _lastYMin != YMinimum || _lastYMax != YMaximum;
            bool styleChanged = _lastShowArea != ShowArea || _lastShowDots != ShowDots;
            bool formatChanged = !ReferenceEquals(_lastTickFormatter, TickFormatter)
                || !ReferenceEquals(_lastFormatValue, FormatValue)
                || !string.Equals(_lastUnit, Unit, StringComparison.Ordinal);

            if (curveOrScaleChanged && !dataChanged)
            {
                _lastCurve = Curve;
                _lastYMin = YMinimum;
                _lastYMax = YMaximum;
                ResampleAndMorphCurrent(animate: IsFullMotion);
                UpdateScale(animate: IsFullMotion);
                _geometryDirty = true;
                _paintVersion++;
            }
            else
            {
                _lastCurve = Curve;
                _lastYMin = YMinimum;
                _lastYMax = YMaximum;
            }

            if (styleChanged)
            {
                _lastShowArea = ShowArea;
                _lastShowDots = ShowDots;
                _geometryDirty = true;
                _paintVersion++;
            }

            if (formatChanged)
            {
                _lastTickFormatter = TickFormatter;
                _lastFormatValue = FormatValue;
                _lastUnit = Unit;
                UpdateScale(animate: false);
                RebuildTooltipContent();
                _paintVersion++;
            }

            if (_lastIsLoading != IsLoading)
            {
                _lastIsLoading = IsLoading;
                ApplyLoadingState(IsLoading, isInitial: false);
                _paintVersion++;
            }

            if (HasActiveMotion())
            {
                KickMotion();
            }
        }

        bool showAxis = ShowXAxis && _resolvedLabels.Length > 0;
        float totalSurfaceHeight = plotH + (showAxis ? (float)LineChartMath.AxisRowHeight : 0f);

        _drawDelegate ??= PaintSurface;
        _boxChangedDelegate ??= OnSurfaceBoxChanged;

        var surface = new DrawingSurface(_drawDelegate)
        {
            Ref = _surfaceRef,
            Height = totalSurfaceHeight,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            OnContentBoxChanged = _boxChangedDelegate,
            Class = "block w-full select-none touch-none cursor-crosshair",
            OnPointerMove = OnSurfacePointerMove,
            OnPointerDown = OnSurfacePointerDown,
            OnPointerUp = OnSurfacePointerUp,
            OnPointerCancel = OnSurfacePointerCancel,
            OnPointerLeave = OnSurfacePointerLeave,
        };
        if (hasExplicitWidth)
        {
            surface.Width = explicitWidth;
            surface.Style = FormattableString.Invariant($"width: {explicitWidth:0.##}px; height: {totalSurfaceHeight:0.##}px;");
        }
        else
        {
            surface.Style = FormattableString.Invariant($"height: {totalSurfaceHeight:0.##}px;");
        }
        surface.Attributes["data-slot"] = "arc-line-chart-surface";

        string chartName = !string.IsNullOrEmpty(Label) ? Label! : (!string.IsNullOrEmpty(Title) ? Title! : "Line chart");
        var plotHost = new Div
        {
            Ref = _plotFocusRef,
            TabIndex = 0,
            Role = Role.Group,
            Class = "relative w-full outline-none",
            OnKeyDown = OnPlotKeyDown,
            OnFocus = _ => OnPlotFocusChanged(true),
            OnBlur = _ => OnPlotFocusChanged(false),
            Children = [surface],
        };
        if (hasExplicitWidth)
        {
            plotHost.Style = FormattableString.Invariant($"width: {explicitWidth:0.##}px;");
        }
        plotHost.Attributes["aria-label"] = $"{chartName}. Use left and right arrows to move through {CategoryLabel.ToLowerInvariant()}, Home and End to jump to edges, Escape to clear.";
        plotHost.Attributes["data-slot"] = "arc-line-chart-plot";

        var children = new NodeList(4);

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

        // Official Arc anatomy: legend sits 16px above the plot with -8px horizontal margin so pills align with plot edges
        if (ShowLegend && _series.Length > 0)
        {
            children.Add(BuildLegend(tokens));
        }

        children.Add(plotHost);

        bool useFrame = ShowFrame ?? (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description));
        string baseClasses = useFrame
            ? (hasExplicitWidth
                ? "inline-flex flex-col rounded-panel border border-border bg-surface p-5 shadow-resting"
                : "flex w-full min-w-[240px] flex-col rounded-panel border border-border bg-surface p-5 shadow-resting")
            : (hasExplicitWidth
                ? "inline-flex flex-col bg-surface"
                : "flex w-full min-w-[240px] flex-col bg-surface");

        var root = ArcParts.Style(
            new Div { Ref = _rootRef, Children = children },
            "arc-line-chart",
            baseClasses,
            Class,
            Rest);
        root.Attributes["data-curve"] = Curve.ToString().ToLowerInvariant();
        if (hasExplicitWidth && root.Style.IsEmpty)
        {
            root.Style = FormattableString.Invariant($"width: {explicitWidth + (useFrame ? 40f : 0f):0.##}px;");
        }
        return root;
    }

    private Node BuildLegend(ArcDesignTokens tokens)
    {
        var items = new NodeList(_series.Length);
        for (int i = 0; i < _series.Length; i++)
        {
            var s = _series[i];
            string key = _keys[i];
            bool isHidden = IsSeriesHidden(key);
            Color seriesColor = ResolveSeriesColor(s, i, tokens);
            Color swatchColor = isHidden ? Oklch.WithAlpha(seriesColor, 0.45) : seriesColor;
            string swatchCss = Oklch.ToCssHex(swatchColor);

            Div swatch;
            if (s.IsDashed)
            {
                string widthStyle = isHidden ? "width: 5px; overflow: hidden;" : "width: 14px;";
                swatch = new Div
                {
                    Class = "flex items-center gap-[3px] shrink-0 transition-all",
                    Style = widthStyle + " height: 10px;",
                    Children =
                    [
                        new Div { Class = "h-[2.5px] w-[4px] rounded-[1px] shrink-0", Style = "background-color: " + swatchCss + ";" },
                        new Div { Class = "h-[2.5px] w-[4px] rounded-[1px] shrink-0", Style = "background-color: " + swatchCss + ";" },
                    ],
                };
            }
            else
            {
                string barWidth = isHidden ? "5px" : "14px";
                swatch = new Div
                {
                    Class = "flex items-center shrink-0",
                    Style = "width: 14px; height: 10px;",
                    Children =
                    [
                        new Div
                        {
                            Class = "h-[2.5px] rounded-pill transition-all",
                            Style = $"width: {barWidth}; background-color: {swatchCss};",
                        },
                    ],
                };
            }
            swatch.Attributes["aria-hidden"] = "true";

            var nameNode = new UIText(s.Name)
            {
                Class = ArcParts.Cn(
                    "text-[13px] leading-none truncate",
                    isHidden ? "text-muted line-through opacity-72" : "text-secondary group-hover:text-foreground"),
            };

            var pill = new UIButton
            {
                Class = ArcParts.Cn(
                    "group inline-flex h-8 items-center gap-2 rounded-pill border-0 bg-transparent px-2.5 py-1 text-[13px] font-normal cursor-pointer outline-none transition-colors hover:bg-foreground/5 focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isHidden ? "opacity-75" : null),
                OnClick = _ => ToggleSeries(key),
                OnPointerEnter = _ => OnLegendPreview(key, true),
                OnPointerLeave = _ => OnLegendPreview(key, false),
                OnFocus = _ => OnLegendPreview(key, true),
                OnBlur = _ => OnLegendPreview(key, false),
                Children = [swatch, nameNode],
            };
            pill.Attributes["type"] = "button";
            pill.Attributes["aria-pressed"] = isHidden ? "false" : "true";
            pill.Attributes["data-slot"] = "arc-line-chart-legend-item";
            pill.Attributes["data-series-key"] = key;
            items.Add(pill);
        }

        var legend = new Div
        {
            Class = "flex flex-wrap items-center gap-x-1 gap-y-0.5 mb-4 -mx-2",
            Children = items,
        };
        legend.Attributes["data-slot"] = "arc-line-chart-legend";
        return legend;
    }

    #endregion

    #region Data, Scale & Morphing

    private static string ResolveKey(LineSeries s, int index)
        => !string.IsNullOrEmpty(s.Key) ? s.Key! : (!string.IsNullOrEmpty(s.Name) ? s.Name : $"series{index + 1}");

    private bool SyncDataFromProps()
    {
        var inputSeries = Series ?? Array.Empty<LineSeries>();
        var inputLabels = Labels;
        int count = inputSeries.Count;

        int maxPoints = inputLabels?.Count ?? 0;
        for (int i = 0; i < count; i++)
        {
            if (inputSeries[i].Values is { Count: > 0 } vals && vals.Count > maxPoints)
            {
                maxPoints = vals.Count;
            }
        }

        bool changed = count != _series.Length || maxPoints != _pointCount;
        if (!changed)
        {
            for (int i = 0; i < count; i++)
            {
                var incoming = inputSeries[i];
                var existing = _series[i];
                string incomingKey = ResolveKey(incoming, i);
                if (!string.Equals(incomingKey, _keys[i], StringComparison.Ordinal)
                    || !string.Equals(incoming.Name, existing.Name, StringComparison.Ordinal)
                    || incoming.Color != existing.Color
                    || incoming.IsDashed != existing.IsDashed
                    || incoming.HasArea != existing.HasArea)
                {
                    changed = true;
                    break;
                }
                var vals = incoming.Values;
                var prevArr = _rawValues[i];
                int incomingLen = vals?.Count ?? 0;
                if (incomingLen != prevArr.Length)
                {
                    changed = true;
                    break;
                }
                if (vals is not null)
                {
                    for (int k = 0; k < vals.Count; k++)
                    {
                        double v = double.IsFinite(vals[k]) ? vals[k] : double.NaN;
                        double pv = prevArr[k];
                        if ((double.IsNaN(v) != double.IsNaN(pv)) || (!double.IsNaN(v) && Math.Abs(v - pv) > 1e-12))
                        {
                            changed = true;
                            break;
                        }
                    }
                    if (changed) break;
                }
            }
        }

        if (!changed && inputLabels is not null)
        {
            if (inputLabels.Count != _resolvedLabels.Length)
            {
                changed = true;
            }
            else
            {
                for (int i = 0; i < inputLabels.Count; i++)
                {
                    if (!string.Equals(inputLabels[i], _resolvedLabels[i], StringComparison.Ordinal))
                    {
                        changed = true;
                        break;
                    }
                }
            }
        }
        else if (!changed && inputLabels is null && _resolvedLabels.Length != maxPoints)
        {
            changed = true;
        }

        if (!changed)
        {
            return false;
        }

        bool hadPreviousData = _series.Length > 0 && _pointCount > 0;
        if (hadPreviousData)
        {
            // A new range releases the crosshair (matches TKCode.Arc LineChart.OnDataChanged)
            SetActiveIndex(null);
        }

        var keys = new string[count];
        var seriesCopy = new LineSeries[count];
        var rawCopy = new double[count][];
        var xs = new double[count][];
        var ys = new double[count][];

        for (int s = 0; s < count; s++)
        {
            var src = inputSeries[s];
            string key = ResolveKey(src, s);
            keys[s] = key;
            seriesCopy[s] = src with { Key = key };

            int len = src.Values?.Count ?? 0;
            var arr = new double[len];
            for (int k = 0; k < len; k++)
            {
                double v = src.Values![k];
                arr[k] = double.IsFinite(v) ? v : 0.0;
            }
            rawCopy[s] = arr;

            (xs[s], ys[s]) = LineChartMath.SampleLine(arr, Curve);

            if (!_presence.ContainsKey(key))
            {
                _presence[key] = new LineChartMath.ScalarSpring(IsSeriesHidden(key) ? 0.0 : 1.0);
            }
        }

        var labelsArr = new string[maxPoints];
        for (int i = 0; i < maxPoints; i++)
        {
            labelsArr[i] = inputLabels is not null && i < inputLabels.Count && !string.IsNullOrEmpty(inputLabels[i])
                ? inputLabels[i]
                : (i + 1).ToString(s_culture);
        }

        bool morphAnimate = hadPreviousData && IsFullMotion;
        _morph.SetTargets(keys, xs, ys, LineChartMath.UniformMorphPoints, morphAnimate, LineChartMath.SettleSpring);

        _keys = keys;
        _series = seriesCopy;
        _rawValues = rawCopy;
        _resolvedLabels = labelsArr;
        _pointCount = maxPoints;

        if (_seriesVisuals.Length != count)
        {
            _seriesVisuals = new LineChartRenderer.SeriesVisual[count];
        }
        if (_crosshairDots.Length < count)
        {
            _crosshairDots = new LineChartRenderer.CrosshairDot[count];
        }
        if (_vertexDotBuffers.Length != count)
        {
            _vertexDotBuffers = new Point[count][];
        }

        _geometryDirty = true;
        _lastPicksLabels = null;
        _paintVersion++;

        UpdateScale(animate: hadPreviousData);
        RebuildTooltipContent();

        if (hadPreviousData && HasActiveMotion())
        {
            KickMotion();
        }
        return true;
    }

    private void ResampleAndMorphCurrent(bool animate)
    {
        int count = _series.Length;
        if (count == 0) return;

        var xs = new double[count][];
        var ys = new double[count][];
        for (int s = 0; s < count; s++)
        {
            (xs[s], ys[s]) = LineChartMath.SampleLine(_rawValues[s], Curve);
        }
        _morph.SetTargets(_keys, xs, ys, LineChartMath.UniformMorphPoints, animate, LineChartMath.SettleSpring);
    }

    private void SyncHiddenFromProps()
    {
        if (HiddenSeries is null) return;
        bool anyMoved = false;
        for (int i = 0; i < _keys.Length; i++)
        {
            string key = _keys[i];
            double target = IsSeriesHidden(key) ? 0.0 : 1.0;
            if (_presence.TryGetValue(key, out var p))
            {
                if (Math.Abs(p.Target - target) > 1e-6)
                {
                    anyMoved |= p.AnimateTo(target, LineChartMath.SettleSpring, IsFullMotion);
                    _presence[key] = p;
                    _geometryDirty = true;
                }
            }
            else
            {
                _presence[key] = new LineChartMath.ScalarSpring(target);
            }
        }
        if (anyMoved)
        {
            UpdateScale(animate: true);
            RebuildTooltipContent();
            KickMotion();
            InvalidateSurfacePaint();
        }
    }

    private void SyncPresenceTargets(bool animate, string? toggledKey = null, bool toggledHidden = false)
    {
        for (int i = 0; i < _keys.Length; i++)
        {
            string key = _keys[i];
            bool hidden = toggledKey is not null && string.Equals(key, toggledKey, StringComparison.Ordinal)
                ? toggledHidden
                : IsSeriesHidden(key);
            double target = hidden ? 0.0 : 1.0;
            if (!_presence.TryGetValue(key, out var spring))
            {
                spring = new LineChartMath.ScalarSpring(target);
            }
            else
            {
                spring.AnimateTo(target, LineChartMath.SettleSpring, animate && IsFullMotion);
            }
            _presence[key] = spring;
        }
        _geometryDirty = true;
    }

    private void UpdateScale(bool animate, List<string>? nextHiddenOverride = null)
    {
        double low = double.PositiveInfinity;
        double high = double.NegativeInfinity;

        for (int s = 0; s < _series.Length; s++)
        {
            string key = _keys[s];
            bool hidden = nextHiddenOverride is not null ? nextHiddenOverride.Contains(key) : IsSeriesHidden(key);
            if (hidden) continue;

            var vals = _rawValues[s];
            for (int i = 0; i < vals.Length; i++)
            {
                double v = vals[i];
                if (!double.IsFinite(v)) continue;
                if (v < low) low = v;
                if (v > high) high = v;
            }
        }

        if (double.IsInfinity(low))
        {
            if (!_scaleInitialized)
            {
                _scaleInitialized = true;
                _axis.SetTicks(LineTickSet.Default, FormatAxisTick, animateDomain: false, allowFade: false);
            }
            return;
        }

        _scaleInitialized = true;
        var ticks = LineChartMath.NiceTicks(YMinimum ?? low, YMaximum ?? high);
        if (YMinimum.HasValue || YMaximum.HasValue)
        {
            ticks = LineChartMath.FixTicks(ticks, YMinimum, YMaximum);
        }

        bool animateDomain = animate && IsFullMotion;
        bool allowFade = animate && AllowOpacityFades;
        if (_axis.SetTicks(ticks, FormatAxisTick, animateDomain, allowFade))
        {
            _geometryDirty = true;
        }
    }

    private void ApplyLoadingState(bool loading, bool isInitial)
    {
        _announcement = loading ? "Loading" : string.Empty;
        if (!loading)
        {
            _breathActive = false;
            _breathFade.AnimateTo(1.0, LineChartMath.FadeStandardSec, !isInitial && AllowOpacityFades);
            return;
        }

        if (IsFullMotion)
        {
            _breathActive = true;
            _breathPhase = 0.0;
            _breathFade.Jump(0.32);
        }
        else
        {
            _breathActive = false;
            _breathFade.AnimateTo(0.32, LineChartMath.FadeStandardSec, !isInitial && AllowOpacityFades);
        }
    }

    private double CurrentBreathOpacity()
    {
        if (_breathActive && IsFullMotion)
        {
            // Smooth 1.4s half-period in-out oscillation between 0.22 and 0.45 matching TKCode.Arc ChartBreath
            double half = LineChartMath.BreathHalfPeriodSec;
            double cycle = _breathPhase % (half * 2.0);
            double t = cycle <= half ? cycle / half : 2.0 - cycle / half;
            double eased = LineChartMath.EaseInOut(t);
            return 0.22 + (0.45 - 0.22) * eased;
        }
        return _breathFade.Value;
    }

    private bool IsSeriesHidden(string key)
    {
        if (HiddenSeries is { } controlled)
        {
            for (int i = 0; i < controlled.Count; i++)
            {
                if (string.Equals(controlled[i], key, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }
        return _internalHidden.Contains(key);
    }

    private int VisibleSeriesCount()
    {
        int count = 0;
        for (int i = 0; i < _keys.Length; i++)
        {
            if (!IsSeriesHidden(_keys[i])) count++;
        }
        return count;
    }

    private Color ResolveSeriesColor(LineSeries s, int order, ArcDesignTokens tokens)
        => s.Color ?? LineChartMath.SeriesColor(order, tokens);

    private string FormatAxisTick(double value)
        => TickFormatter is not null ? (TickFormatter(value) ?? string.Empty) : LineChartMath.FormatCompact(value, s_culture);

    private string FormatValueWithUnit(double value)
    {
        string formatted = FormatValue is not null
            ? (FormatValue(value) ?? string.Empty)
            : value.ToString("#,##0.#", s_culture);
        return string.IsNullOrEmpty(Unit) ? formatted : $"{formatted} {Unit}";
    }

    private double PlotWidthFor(double totalWidth)
        => Math.Max(0.0, totalWidth - (ShowYAxis ? LineChartMath.GutterWidth : 0.0));

    private double ValueY(double value, double presence, double plotH)
    {
        double lo = _axis.Min;
        return _axis.Map(lo + (value - lo) * presence, LineChartMath.TopPad, plotH);
    }

    #endregion

    #region Retained Rendering & Geometry Cache

    private void OnSurfaceBoxChanged(Rect box, float scale)
    {
        if (box.Width > 1f)
        {
            _surfaceWidth = box.Width;
            _geometryDirty = true;
            UpdateTooltipTarget(forceJump: !_wasScrubbing);
            InvalidateSurfacePaint();
        }
    }

    private void RebuildGeometry(double plotW, double plotH, ArcDesignTokens tokens)
    {
        _geometryDirty = false;
        _lastGeoPlotWidth = plotW;
        _lastGeoPlotHeight = plotH;
        _geometryRebuildCount++;

        var grid = _morph.Grid;
        int gridLen = grid.Length;
        if (_pointScratch.Length < gridLen)
        {
            _pointScratch = new Point[gridLen];
        }

        bool foundFirstArea = false;
        float baselineY = (float)plotH;

        for (int s = 0; s < _series.Length; s++)
        {
            var item = _series[s];
            string key = _keys[s];
            int morphIdx = _morph.IndexOf(key);
            double presence = PresenceOf(key);
            Color color = ResolveSeriesColor(item, s, tokens);

            bool hasArea = item.HasArea ?? (ShowArea && !item.IsDashed);
            bool isPrimaryArea = false;
            if (hasArea && !foundFirstArea)
            {
                isPrimaryArea = true;
                foundFirstArea = true;
            }

            VectorPath? linePath = null;
            VectorPath? areaPath = null;
            Point[]? vertexDots = null;
            int vertexDotCount = 0;

            if (morphIdx >= 0 && gridLen >= 2)
            {
                var values = _morph.Values(morphIdx);
                for (int k = 0; k < gridLen; k++)
                {
                    float px = (float)(grid[k] * plotW);
                    float py = (float)ValueY(values[k], presence, plotH);
                    _pointScratch[k] = new Point(px, py);
                }

                var span = _pointScratch.AsSpan(0, gridLen);
                linePath = LineChartRenderer.BuildLinePath(span);
                areaPath = hasArea ? LineChartRenderer.BuildAreaPath(span, baselineY) : null;

                if (ShowDots && _rawValues[s].Length > 0 && _rawValues[s].Length <= 48)
                {
                    int n = _rawValues[s].Length;
                    if (_vertexDotBuffers[s] is null || _vertexDotBuffers[s].Length < n)
                    {
                        _vertexDotBuffers[s] = new Point[n];
                    }
                    var buf = _vertexDotBuffers[s];
                    int last = n - 1;
                    for (int i = 0; i < n; i++)
                    {
                        double xFrac = last > 0 ? (double)i / last : 0.5;
                        double val = _morph.ValueAt(morphIdx, xFrac);
                        buf[i] = new Point((float)(xFrac * plotW), (float)ValueY(val, presence, plotH));
                    }
                    vertexDots = buf;
                    vertexDotCount = n;
                }
            }

            _seriesVisuals[s] = new LineChartRenderer.SeriesVisual
            {
                Key = key,
                Name = item.Name,
                Color = color,
                IsDashed = item.IsDashed,
                HasArea = hasArea,
                IsPrimaryArea = isPrimaryArea,
                Presence = presence,
                LinePath = linePath,
                AreaPath = areaPath,
                VertexDots = vertexDots,
                VertexDotCount = vertexDotCount,
            };
        }
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        _paintCount++;
        var tokens = ArcThemeManager.Tokens;
        var box = ctx.ContentBox;
        if (box.Width <= 2f || box.Height <= 2f)
        {
            return;
        }

        _lastTextEngine = ctx.TextEngine;
        double totalWidth = box.Width;
        double plotW = PlotWidthFor(totalWidth);
        double plotH = Math.Max(100.0, float.IsFinite(Height) ? Height : 220.0);
        if (plotW <= 1.0)
        {
            return;
        }

        bool sizeChanged = Math.Abs(_lastGeoPlotWidth - plotW) > 0.5 || Math.Abs(_lastGeoPlotHeight - plotH) > 0.5;
        _surfaceWidth = totalWidth;

        bool hasData = _pointCount > 0 && _series.Length > 0;
        if (hasData && (_geometryDirty || sizeChanged))
        {
            RebuildGeometry(plotW, plotH, tokens);
        }

        // Update category axis picks only when width or labels change
        if (ShowXAxis && _resolvedLabels.Length > 0
            && (!ReferenceEquals(_lastPicksLabels, _resolvedLabels) || Math.Abs(_lastPicksWidth - plotW) > 0.5))
        {
            LineChartMath.PickCategoryAxisLabels(_resolvedLabels, plotW, LineChartMath.AxisLabelSpacing, _axisPicks);
            _lastPicksLabels = _resolvedLabels;
            _lastPicksWidth = plotW;
        }

        // Populate pre-allocated crosshair focus dots buffer (zero allocations!)
        int dotCount = 0;
        double scrub = _scrub.Value;
        double at = _crosshair.Value;
        string? highlighted = ResolveHighlightedSeriesKey();
        double spotlight = _spotlight.Value;

        if (scrub > 0.001 && hasData && _morph.HasShape)
        {
            float cx = (float)(at * plotW);
            for (int s = 0; s < _series.Length; s++)
            {
                string key = _keys[s];
                if (IsSeriesHidden(key)) continue;
                int morphIdx = _morph.IndexOf(key);
                if (morphIdx < 0) continue;

                double presence = PresenceOf(key);
                if (presence <= 0.01) continue;

                double dim = highlighted is not null && !string.Equals(highlighted, key, StringComparison.Ordinal)
                    ? (1.0 - 0.68 * spotlight)
                    : 1.0;

                float cy = (float)ValueY(_morph.ValueAt(morphIdx, at), presence, plotH);
                _crosshairDots[dotCount++] = new LineChartRenderer.CrosshairDot
                {
                    Color = ResolveSeriesColor(_series[s], s, tokens),
                    Position = new Point(cx, cy),
                    Opacity = presence * dim,
                };
            }
        }

        // Measure floating tooltip with real TextEngine when active
        if (ShowTooltip && _tooltipShown.Value > 0.001 && _tooltipRows.Count > 0)
        {
            var measured = _renderer.MeasureTooltip(ctx.TextEngine, tokens, _tooltipTitle, _tooltipRows, plotW);
            if (MathF.Abs(measured.Width - _tooltipSize.Width) > 0.5f || MathF.Abs(measured.Height - _tooltipSize.Height) > 0.5f)
            {
                _tooltipSize = measured;
                UpdateTooltipTarget(forceJump: !_wasScrubbing);
            }
        }

        int visibleCount = VisibleSeriesCount();
        string emptyMsg = !hasData ? EmptyLabel : "Choose a series to show";

        var paintState = new LineChartRenderer.PaintState
        {
            Tokens = tokens,
            PlotWidth = plotW,
            PlotHeight = plotH,
            HasData = hasData,
            VisibleSeriesCount = visibleCount,
            IsLoading = IsLoading,
            BreathOpacity = CurrentBreathOpacity(),
            EmptyMessage = emptyMsg,
            ShowGrid = ShowGrid,
            ShowYAxis = ShowYAxis,
            ShowXAxis = ShowXAxis,
            ShowDots = ShowDots,
            RevealProgress = _reveal.Value,
            Axis = _axis,
            Series = _seriesVisuals,
            HighlightedSeriesKey = highlighted,
            Spotlight = spotlight,
            CrosshairFraction = at,
            ScrubOpacity = scrub,
            CrosshairDots = _crosshairDots,
            CrosshairDotCount = dotCount,
            ActiveIndex = _activeIndex,
            Labels = _resolvedLabels,
            AxisPicks = _axisPicks,
            ShowFocusRing = _plotFocused && _plotShowFocusRing,
            TooltipOpacity = ShowTooltip ? _tooltipShown.Value : 0.0,
            TooltipOrigin = new Point((float)_tooltipPos[0], (float)_tooltipPos[1]),
            TooltipSize = _tooltipSize,
            TooltipTitle = _tooltipTitle,
            TooltipRows = _tooltipRows,
        };

        _renderer.Render(ctx.DrawingContext, ctx.TextEngine, box, in paintState);
    }

    #endregion

    #region Readout, Spotlight & Tooltip

    private string? ResolveHighlightedSeriesKey()
    {
        if (string.IsNullOrEmpty(_legendHoverKey) || IsSeriesHidden(_legendHoverKey))
        {
            return null;
        }
        return Array.IndexOf(_keys, _legendHoverKey) >= 0 ? _legendHoverKey : null;
    }

    private void OnLegendPreview(string key, bool on)
    {
        _legendHoverKey = on ? key : (string.Equals(_legendHoverKey, key, StringComparison.Ordinal) ? null : _legendHoverKey);
        UpdateSpotlight(animate: true);
        RebuildTooltipContent();
        InvalidateSurfacePaint();
    }

    private void UpdateSpotlight(bool animate)
    {
        string? highlighted = ResolveHighlightedSeriesKey();
        bool moved = _spotlight.AnimateTo(highlighted is null ? 0.0 : 1.0, LineChartMath.FadeFastSec, animate && AllowOpacityFades);
        if (moved) KickMotion();
    }

    private void SetActiveIndex(int? next)
    {
        if (_activeIndex == next)
        {
            return;
        }
        _activeIndex = next;

        if (next is { } index && index >= 0 && index < _pointCount)
        {
            int last = _pointCount - 1;
            double to = last > 0 ? (double)index / last : 0.5;
            RebuildTooltipContent();

            if (!_wasScrubbing || !IsFullMotion)
            {
                _crosshair.Jump(to);
                UpdateTooltipTarget(forceJump: true);
            }
            else
            {
                _crosshair.AnimateTo(to, LineChartMath.GlideSpring, allowMotion: true);
                UpdateTooltipTarget(forceJump: false);
            }

            _wasScrubbing = true;
            _scrub.AnimateTo(1.0, LineChartMath.FadeInstantSec, AllowOpacityFades);
            if (ShowTooltip)
            {
                _tooltipShown.AnimateTo(1.0, LineChartMath.FadeFastSec, AllowOpacityFades);
            }
            else
            {
                _tooltipShown.Jump(0.0);
            }
        }
        else
        {
            _wasScrubbing = false;
            _scrub.AnimateTo(0.0, LineChartMath.FadeInstantSec, AllowOpacityFades);
            _tooltipShown.AnimateTo(0.0, LineChartMath.FadeFastSec, AllowOpacityFades);
        }

        UpdateAnnouncement();
        OnActiveIndexChanged?.Invoke(_activeIndex);
        KickMotion();
        InvalidateSurfacePaint();
    }

    private void RebuildTooltipContent(List<string>? nextHiddenOverride = null)
    {
        _tooltipRows.Clear();
        if (_pointCount == 0 || _series.Length == 0)
        {
            _tooltipTitle = string.Empty;
            return;
        }

        int index = _activeIndex is { } idx && idx >= 0 && idx < _pointCount ? idx : _pointCount - 1;
        _tooltipTitle = index < _resolvedLabels.Length ? _resolvedLabels[index] : (index + 1).ToString(s_culture);

        var tokens = ArcThemeManager.Tokens;
        string? highlighted = ResolveHighlightedSeriesKey();

        for (int s = 0; s < _series.Length; s++)
        {
            string key = _keys[s];
            bool hidden = nextHiddenOverride is not null ? nextHiddenOverride.Contains(key) : IsSeriesHidden(key);
            if (hidden) continue;

            var series = _series[s];
            var vals = _rawValues[s];
            if (index >= vals.Length) continue;

            double emphasis = highlighted is null ? 0.0 : (string.Equals(highlighted, key, StringComparison.Ordinal) ? 1.0 : -1.0);
            _tooltipRows.Add(new LineChartRenderer.TooltipRow
            {
                Swatch = ResolveSeriesColor(series, s, tokens),
                IsDashed = series.IsDashed,
                Name = series.Name,
                Value = FormatValueWithUnit(vals[index]),
                Emphasis = emphasis,
            });
        }

        double plotW = PlotWidthFor(_surfaceWidth > 2.0 ? _surfaceWidth : 480.0);
        if (_lastTextEngine is not null && plotW > 2.0)
        {
            _tooltipSize = _renderer.MeasureTooltip(_lastTextEngine, tokens, _tooltipTitle, _tooltipRows, plotW);
        }
        else
        {
            _tooltipSize = new Size(164f, MathF.Max(48f, 20f + 22f + _tooltipRows.Count * 22f));
        }
    }

    private void UpdateTooltipTarget(bool forceJump)
    {
        if (_surfaceWidth <= 2.0 || !_morph.HasShape)
        {
            return;
        }
        double plotW = PlotWidthFor(_surfaceWidth);
        double plotH = Math.Max(100.0, float.IsFinite(Height) ? Height : 220.0);
        if (plotW <= 1.0) return;

        double at = _crosshair.Value;
        double cx = Math.Round(at * plotW) + 0.5;
        double sum = 0.0;
        int count = 0;

        for (int s = 0; s < _series.Length; s++)
        {
            string key = _keys[s];
            int morphIdx = _morph.IndexOf(key);
            double presence = PresenceOf(key);
            if (morphIdx < 0 || presence <= 0.5) continue;

            sum += ValueY(_morph.ValueAt(morphIdx, at), presence, plotH);
            count++;
        }

        double middle = count > 0 ? sum / count : plotH * 0.5;
        var target = LineChartMath.PlaceTooltipBeside(
            _tooltipSize,
            cx,
            middle,
            new Rect(0f, 0f, (float)plotW, (float)plotH),
            LineChartMath.TipGap);

        bool jump = forceJump || !_wasScrubbing || !IsFullMotion;
        if (jump)
        {
            _tooltipTarget[0] = target.X;
            _tooltipTarget[1] = target.Y;
            _tooltipPos.Jump(_tooltipTarget);
            return;
        }

        if (Math.Abs(_tooltipTarget[0] - target.X) >= 0.05 || Math.Abs(_tooltipTarget[1] - target.Y) >= 0.05)
        {
            _tooltipTarget[0] = target.X;
            _tooltipTarget[1] = target.Y;
            _tooltipPos.AnimateTo(_tooltipTarget, LineChartMath.GlideSpring, allowMotion: true);
            KickMotion();
        }
    }

    private void UpdateAnnouncement()
    {
        if (IsLoading)
        {
            _announcement = "Loading";
            return;
        }
        if (_activeIndex is not { } index || index < 0 || index >= _pointCount)
        {
            _announcement = string.Empty;
            return;
        }

        string label = index < _resolvedLabels.Length ? _resolvedLabels[index] : (index + 1).ToString(s_culture);
        var sb = new StringBuilder(label).Append(": ");
        bool first = true;
        for (int s = 0; s < _series.Length; s++)
        {
            if (IsSeriesHidden(_keys[s])) continue;
            if (index >= _rawValues[s].Length) continue;
            if (!first) sb.Append(", ");
            first = false;
            sb.Append(_series[s].Name).Append(' ').Append(FormatValueWithUnit(_rawValues[s][index]));
        }
        _announcement = sb.ToString();
    }

    #endregion

    #region Pointer & Keyboard Input

    private bool TryGetLocalPoint(PointerEvent e, out Point localPoint)
    {
        localPoint = default;
        if (_surfaceRef.Current is not { IsAttached: true } el)
        {
            return false;
        }
        var rect = el.GetBoundingClientRect();
        if (!rect.IsFinite || rect.Width <= 1f) rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 1f)
        {
            return false;
        }
        _surfaceWidth = rect.Width;
        localPoint = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
        return true;
    }

    private int PointAt(double localX)
    {
        int last = _pointCount - 1;
        double plotW = PlotWidthFor(_surfaceWidth);
        if (plotW <= 0.0 || last < 1)
        {
            return Math.Max(0, last);
        }
        return Math.Clamp((int)Math.Round(localX / plotW * last), 0, last);
    }

    private void OnSurfacePointerMove(PointerEvent e)
    {
        if (_pointCount <= 0 || !TryGetLocalPoint(e, out var pt)) return;

        double plotW = PlotWidthFor(_surfaceWidth);
        double plotH = Math.Max(100.0, float.IsFinite(Height) ? Height : 220.0);
        bool isMouse = e.PointerType == PointerType.Mouse;

        if (isMouse && !_pointerCaptured && (pt.X < -4f || pt.X > plotW || pt.Y < -4f || pt.Y > plotH))
        {
            // Right-hand value gutter and bottom date axis are outside the scrubbable plot
            SetActiveIndex(null);
            return;
        }

        if (isMouse || _pointerCaptured || (e.Buttons & PointerButtons.Left) != 0)
        {
            SetActiveIndex(PointAt(pt.X));
        }
    }

    private void OnSurfacePointerDown(PointerEvent e)
    {
        if (_pointCount <= 0 || !TryGetLocalPoint(e, out var pt)) return;

        if (e.PointerType != PointerType.Mouse && _surfaceRef.Current is { } el)
        {
            el.SetPointerCapture(e.PointerId);
            _pointerCaptured = true;
            _capturedPointerId = e.PointerId;
        }

        double plotW = PlotWidthFor(_surfaceWidth);
        if (pt.X <= plotW + 4.0)
        {
            SetActiveIndex(PointAt(pt.X));
        }
    }

    private void OnSurfacePointerUp(PointerEvent e)
    {
        if (_pointerCaptured && _capturedPointerId == e.PointerId)
        {
            _surfaceRef.Current?.ReleasePointerCapture(e.PointerId);
            _pointerCaptured = false;
            _capturedPointerId = -1;
            if (e.PointerType != PointerType.Mouse)
            {
                SetActiveIndex(null);
            }
        }
    }

    private void OnSurfacePointerCancel(PointerEvent e)
    {
        if (_pointerCaptured && _capturedPointerId == e.PointerId)
        {
            _surfaceRef.Current?.ReleasePointerCapture(e.PointerId);
            _pointerCaptured = false;
            _capturedPointerId = -1;
            SetActiveIndex(null);
        }
    }

    private void OnSurfacePointerLeave(PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse && !_pointerCaptured)
        {
            SetActiveIndex(null);
        }
    }

    private void OnPlotFocusChanged(bool focused)
    {
        _plotFocused = focused;
        _plotShowFocusRing = focused;
        if (!focused)
        {
            SetActiveIndex(null);
        }
        else if (_pointCount > 0 && _activeIndex is null)
        {
            SetActiveIndex(_pointCount - 1);
        }
        InvalidateSurfacePaint();
    }

    private void OnPlotKeyDown(KeyEvent e)
    {
        if (_pointCount <= 0) return;

        if (e.Key == "Escape" || e.PhysicalKey == PhysicalKey.Escape)
        {
            if (_activeIndex is not null)
            {
                e.PreventDefault();
                SetActiveIndex(null);
            }
            return;
        }

        int last = _pointCount - 1;
        int page = Math.Max(1, (int)Math.Round(_pointCount / 6.0));
        int from = _activeIndex ?? last + 1;
        int? target = e.Key switch
        {
            "ArrowLeft" or "ArrowDown" => from - 1,
            "ArrowRight" or "ArrowUp" => _activeIndex is null ? last : from + 1,
            "PageDown" => from - page,
            "PageUp" => _activeIndex is null ? last : from + page,
            "Home" => 0,
            "End" => last,
            _ => null,
        };

        if (target is not { } value)
        {
            return;
        }

        e.PreventDefault();
        _plotShowFocusRing = true;
        SetActiveIndex(Math.Clamp(value, 0, last));
    }

    #endregion

    #region Animation Loop (Zero DOM Rebuilds)

    private static ArcMotionLevel CurrentMotionLevel => ArcThemeManager.Peek().MotionLevel;
    private static bool IsFullMotion => CurrentMotionLevel == ArcMotionLevel.Full;
    private static bool AllowOpacityFades => CurrentMotionLevel != ArcMotionLevel.Off;

    private void InvalidateSurfacePaint()
    {
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void KickMotion()
    {
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        if (_loopTimer is not null)
        {
            return;
        }
        if (!HasActiveMotion())
        {
            return;
        }

        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        ScheduleNextTick(clock);
    }

    private void ScheduleNextTick(UIClock clock)
    {
        _loopTimer = clock.Schedule(s_frameInterval, OnAnimationFrame);
    }

    private void OnAnimationFrame()
    {
        _loopTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        double dt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 0.016;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        if (dt <= 0.0005 || dt > 0.08) dt = 0.016;

        bool geometryChanged = false;
        bool cursorOrShapeMoved = false;
        bool stillMoving = false;

        if (_reveal.IsAnimating)
        {
            stillMoving |= _reveal.Advance(dt);
        }

        if (_morph.IsAnimating)
        {
            stillMoving |= _morph.Advance(dt);
            geometryChanged = true;
            cursorOrShapeMoved = true;
        }

        if (_axis.IsAnimating)
        {
            var (axisMoving, scaleChanged) = _axis.Advance(dt);
            stillMoving |= axisMoving;
            if (scaleChanged)
            {
                geometryChanged = true;
                cursorOrShapeMoved = true;
            }
        }

        for (int i = 0; i < _keys.Length; i++)
        {
            string key = _keys[i];
            if (_presence.TryGetValue(key, out var p) && p.IsAnimating)
            {
                stillMoving |= p.Advance(dt);
                _presence[key] = p;
                geometryChanged = true;
                cursorOrShapeMoved = true;
            }
        }

        if (_crosshair.IsAnimating)
        {
            stillMoving |= _crosshair.Advance(dt);
            cursorOrShapeMoved = true;
        }

        if (_scrub.IsAnimating) stillMoving |= _scrub.Advance(dt);
        if (_spotlight.IsAnimating) stillMoving |= _spotlight.Advance(dt);
        if (_tooltipPos.IsAnimating) stillMoving |= _tooltipPos.Advance(dt);
        if (_tooltipShown.IsAnimating) stillMoving |= _tooltipShown.Advance(dt);
        if (_breathFade.IsAnimating) stillMoving |= _breathFade.Advance(dt);

        if (_breathActive)
        {
            if (IsFullMotion)
            {
                _breathPhase += dt;
                stillMoving = true;
            }
            else
            {
                _breathActive = false;
                _breathFade.Jump(0.32);
            }
        }

        if (geometryChanged)
        {
            _geometryDirty = true;
        }

        if (cursorOrShapeMoved && _activeIndex is not null)
        {
            UpdateTooltipTarget(forceJump: false);
        }

        InvalidateSurfacePaint();

        if (stillMoving || HasActiveMotion())
        {
            ScheduleNextTick(clock);
        }
        else
        {
            _hasLastTickTime = false;
        }
    }

    private bool HasActiveMotion()
    {
        if (_reveal.IsAnimating || _morph.IsAnimating || _axis.IsAnimating
            || _crosshair.IsAnimating || _scrub.IsAnimating || _spotlight.IsAnimating
            || _tooltipPos.IsAnimating || _tooltipShown.IsAnimating
            || _breathFade.IsAnimating || (_breathActive && IsFullMotion))
        {
            return true;
        }

        for (int i = 0; i < _keys.Length; i++)
        {
            if (_presence.TryGetValue(_keys[i], out var p) && p.IsAnimating)
            {
                return true;
            }
        }
        return false;
    }

    private void StopLoop()
    {
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastTickTime = false;
    }

    #endregion
}
