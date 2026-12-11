using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Text;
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
/// Interactive time-series focus + overview brush chart (1:1 fidelity with TKCode.Arc <c>BrushChart</c>):
/// drag the overview brush window to pan, drag raised left/right handles to resize, drag empty track to draw
/// a new window, click empty track to recenter, scroll to zoom anchored at the cursor, double-click or click
/// Reset to restore full range, scrub the focus plot for exact multi-series readouts and event callouts,
/// and navigate by keyboard — all rendered on retained <see cref="DrawingSurface"/> canvases with pixel-bucket
/// min/max decimation and zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class BrushChart : Component
{
    private static readonly CultureInfo s_enUs = global::AwA.Arc.ArcCulture.Get("en-US");
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private const double FadeInstantSec = 0.12;
    private const double FadeFastSec = 0.16;
    private const double FadeStandardSec = 0.22;
    private const double DoubleClickWindowMs = 360.0;
    private const double DragThresholdPx = 3.0;

    private enum DragMode { None, Move, ResizeLeft, ResizeRight, NewBrush }

    private sealed class PreparedSeries
    {
        public required string Name { get; init; }
        public required Color? ExplicitColor { get; init; }
        public required double[] Times { get; init; }
        public required double[] Values { get; init; }
        public BrushSmoothedPoint[] Smoothed { get; init; } = Array.Empty<BrushSmoothedPoint>();
        public double[] TrendValues { get; init; } = Array.Empty<double>();
        public double[] HighValues { get; init; } = Array.Empty<double>();
        public double[] LowValues { get; init; } = Array.Empty<double>();
    }

    private sealed class YTickEntry
    {
        public double Value;
        public string Label = string.Empty;
        public BrushChartMath.ScalarTween Opacity;
        public bool Leaving;
    }

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _focusPlotRef = new();
    private readonly Ref<Element> _focusSurfaceRef = new();
    private readonly Ref<Element> _overviewHostRef = new();
    private readonly Ref<Element> _overviewSurfaceRef = new();
    private readonly BrushChartRenderer _renderer = new();

    // Prepared data & event arrays (rebuilt only when props change)
    private PreparedSeries[] _series = Array.Empty<PreparedSeries>();
    private BrushChartRenderer.EventVisual[] _events = Array.Empty<BrushChartRenderer.EventVisual>();
    private IReadOnlyList<BrushSeries>? _lastSeriesRef;
    private IReadOnlyList<ChartAnnotation>? _lastAnnotationsRef;
    private int _lastSeriesSig;
    private int _lastAnnotationSig;
    private double _firstMs;
    private double _lastMs = 1.0;
    private DateTimeOffset _minDate = DateTimeOffset.UnixEpoch;
    private DateTimeOffset _maxDate = DateTimeOffset.UnixEpoch;
    private bool _hasData;
    private int _dataVersion;

    // Animated springs & tweens (plain fields -> ZERO DOM rebuilds per frame!)
    private BrushChartMath.SpringPair _windowSpring = new(0.0, 1.0);
    private BrushChartMath.ScalarSpring _yMinSpring = new(0.0);
    private BrushChartMath.ScalarSpring _yMaxSpring = new(100.0);
    private BrushChartMath.ScalarSpring _revealSpring = new(1.0);
    private BrushChartMath.ScalarTween _crosshairShown = new(0.0);
    private BrushChartMath.ScalarTween _tooltipShown = new(0.0);
    private BrushChartMath.SpringPair _tooltipPos = new(0.0, 0.0);
    private BrushChartMath.ScalarTween _leftHandleGrow = new(1.0);
    private BrushChartMath.ScalarTween _rightHandleGrow = new(1.0);

    private readonly List<YTickEntry> _yTickEntries = new();
    private readonly List<BrushChartRenderer.YTickVisual> _yTickVisuals = new();
    private BrushTickSet _currentTicks = BrushTickSet.Default;
    private bool _yScaleInitialized;

    // Cached geometry & reusable scratch buffers (zero per-frame heap churn!)
    private BrushChartRenderer.FocusSeriesVisual[] _focusVisuals = Array.Empty<BrushChartRenderer.FocusSeriesVisual>();
    private BrushChartRenderer.OverviewSeriesVisual[] _overviewVisuals = Array.Empty<BrushChartRenderer.OverviewSeriesVisual>();
    private readonly List<Point> _overviewEventMarks = new();
    private readonly List<(double TimeMs, string Label)> _timeTicks = new();
    private readonly List<BrushChartRenderer.TooltipLine> _tooltipLines = new();
    private readonly List<Point> _pointScratch = new(512);
    private readonly List<Point> _pointScratch2 = new(512);
    private double[] _slopeScratch = new double[256];
    private double[] _tangentScratch = new double[256];

    private (double Start, double End, double Width, double Height, double YMin, double YMax, int DataVer, BrushCurveMode Mode, bool ShowArea, bool Density) _focusPathKey;
    private (double Start, double End, double Width) _timeTicksKey;
    private double _overviewBuiltWidth = -1.0;
    private double _overviewBuiltHeight = -1.0;
    private int _overviewBuiltVersion = -1;
    private int _overviewBuildCount;
    private int _lastFocusRenderedPoints;

    // Layout dimensions tracked from DrawingSurface callbacks
    private double _focusSurfaceWidth;
    private double _overviewSurfaceWidth;
    private TextEngine? _lastTextEngine;
    private Size _tooltipSize;
    private float _tooltipLineGap = 2f;

    // Interaction state (plain fields -> ZERO DOM rebuilds!)
    private DragMode _dragMode;
    private bool _dragMoved;
    private double _dragDownX;
    private double _dragAnchorMs;
    private double _dragOrigStartMs;
    private double _dragOrigEndMs;
    private long _overviewCapturedPointerId = -1;
    private long _focusCapturedPointerId = -1;

    private int? _activeIndex;
    private double _activeTimeMs;
    private double _crosshairX;
    private int? _hoverEvent;
    private bool _wasTooltipOn;
    private bool _focusPlotFocused;
    private bool _overviewFocused;
    private string _announcement = string.Empty;

    // Double-click tracking
    private double _lastFocusClickMs = -10_000.0;
    private Point _lastFocusClickPos;
    private double _lastOverviewClickMs = -10_000.0;
    private Point _lastOverviewClickPos;

    // Prop tracking & paint versioning
    private bool _rangeInitialized;
    private ChartTimeRange? _lastBoundRange;
    private ArcDesignTokens? _lastTokens;
    private int _focusPaintVersion;
    private int _overviewPaintVersion;
    private int _buildCount;

    // UIClock loop
    private IDisposable? _loopTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private Action<DrawingSurfacePaintContext>? _paintFocusDelegate;
    private Action<DrawingSurfacePaintContext>? _paintOverviewDelegate;
    private Action<Rect, float>? _focusBoxChangedDelegate;
    private Action<Rect, float>? _overviewBoxChangedDelegate;

    #region Public Properties

    public string? Title { get; set; }
    public string? Description { get; set; }

    /// <summary>Accessible chart label announced to assistive technology (defaults to <see cref="Title"/> or "Brush chart").</summary>
    public string? Label { get; set; }

    /// <summary>Optional measurement unit appended to tooltip values and screen-reader announcements (e.g. "users", "ms").</summary>
    public string? Unit { get; set; }

    public IReadOnlyList<BrushSeries> Series { get; set; } = Array.Empty<BrushSeries>();
    public IReadOnlyList<ChartAnnotation>? Annotations { get; set; }

    /// <summary>Optional controlled visible range; changing this glides the brush window smoothly to the new range.</summary>
    public ChartTimeRange? Range { get; set; }

    /// <summary>Minimum allowed visible span (defaults to 7 days on multi-week series, or 4% on shorter series).</summary>
    public TimeSpan? MinSpan { get; set; }

    public double InitialStartFraction { get; set; } = 0.0;
    public double InitialEndFraction { get; set; } = 1.0;

    /// <summary>Optional fixed width in logical pixels; leave 0 (default) to fill container width responsively.</summary>
    public float Width { get; set; }

    private float _height = BrushChartMath.DefaultPlotHeight;

    /// <summary>Focus plot height in logical pixels (default 240, matching official TKCode.Arc).</summary>
    public float Height { get => _height; set => _height = value; }

    /// <summary>Alias for <see cref="Height"/> matching official TKCode.Arc's <c>PlotHeight</c>.</summary>
    public float PlotHeight { get => _height; set => _height = value; }

    /// <summary>Overview minimap strip height in logical pixels (default 52, matching official TKCode.Arc).</summary>
    public float OverviewHeight { get; set; } = BrushChartMath.DefaultOverviewHeight;

    /// <summary>Draws translucent gradient area washes beneath series curves (default true).</summary>
    public bool ShowArea { get; set; } = true;

    /// <summary>Curve interpolation mode: <see cref="BrushCurveMode.Smooth"/> (monotone cubic) or <see cref="BrushCurveMode.Linear"/>.</summary>
    public BrushCurveMode CurveMode { get; set; } = BrushCurveMode.Smooth;

    /// <summary>Draws horizontal Y-axis gridlines behind the plot (default true).</summary>
    public bool ShowGrid { get; set; } = true;

    /// <summary>Displays the interactive overview minimap brush strip below the date axis (default true).</summary>
    public bool ShowOverview { get; set; } = true;

    /// <summary>Displays the Reset zoom button in the chart header (default true).</summary>
    public bool ShowResetButton { get; set; } = true;

    /// <summary>Displays a compact series color legend above the focus plot (defaults to true when multiple series exist).</summary>
    public bool? ShowLegend { get; set; }

    /// <summary>
    /// Enables TKCode.Arc's 7-point centred average &amp; low-to-high band density crossfade for dense single-series data (default true).
    /// </summary>
    public bool EnableDensitySmoothing { get; set; } = true;

    /// <summary>Enables mouse-wheel zoom anchored at the cursor on both Focus and Overview surfaces (default true).</summary>
    public bool EnableWheelZoom { get; set; } = true;

    /// <summary>Plays a left-to-right clip reveal on mount when motion is <see cref="ArcMotionLevel.Full"/> (default false).</summary>
    public bool AnimateReveal { get; set; }

    /// <summary>
    /// Controls whether the outer panel frame (border + padding + resting shadow) is rendered.
    /// Defaults to true so existing framed layouts match seamlessly; set false for frameless embedding.
    /// </summary>
    public bool? ShowFrame { get; set; }

    /// <summary>Empty state message shown when fewer than 2 points exist (default "No data yet", matching TKCode.Arc).</summary>
    public string EmptyLabel { get; set; } = "No data yet";

    /// <summary>Optional quick time-range presets rendered in the header toolbar (e.g., 7D, 30D, 90D, All).</summary>
    public IReadOnlyList<BrushTimePreset>? Presets { get; set; }

    /// <summary>Optional formatter for tooltip and announcement dates (defaults to "ddd, MMM d, yyyy").</summary>
    public Func<DateTimeOffset, string>? DateFormatter { get; set; }

    /// <summary>Optional formatter for Y-axis value ticks (defaults to compact numbers like 1.2K).</summary>
    public Func<double, string>? TickFormatter { get; set; }

    /// <summary>Optional formatter for tooltip numeric values.</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    public Action<ChartTimeRange>? OnRangeChanged { get; set; }
    public Action<int?>? OnActiveIndexChanged { get; set; }

    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    #endregion

    #region Public Read-Only Inspection & Imperative API

    /// <summary>Current target visible time range.</summary>
    public ChartTimeRange CurrentRange => _hasData
        ? new ChartTimeRange(BrushChartMath.FromMs(_windowSpring.TargetX), BrushChartMath.FromMs(_windowSpring.TargetY))
        : new ChartTimeRange(DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch);

    /// <summary>Current animated on-screen visible time range.</summary>
    public ChartTimeRange VisibleRange => _hasData
        ? new ChartTimeRange(BrushChartMath.FromMs(_windowSpring.X), BrushChartMath.FromMs(_windowSpring.Y))
        : new ChartTimeRange(DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch);

    /// <summary>Currently hovered or keyboard-focused point index on the primary series, or null.</summary>
    public int? ActiveIndex => _activeIndex;

    /// <summary>True when the current target window is narrower than the full data domain.</summary>
    public bool IsZoomed => _hasData && (_windowSpring.TargetX > _firstMs + 1.0 || _windowSpring.TargetY < _lastMs - 1.0);

    /// <summary>True while any spring or opacity fade animation loop is actively running.</summary>
    public bool IsMotionRunning => _loopTimer is not null;

    /// <summary>True when the series has fewer than 2 valid timestamped points.</summary>
    public bool IsEmptySeries => !_hasData;

    /// <summary>Formatted range summary (e.g. "Jan 1, 2026 to Apr 10, 2026"), matching TKCode.Arc <c>WindowText</c>.</summary>
    public string WindowText => _hasData
        ? $"{FormatShortDate(_windowSpring.TargetX)} to {FormatShortDate(_windowSpring.TargetY)}"
        : string.Empty;

    /// <summary>Accessible summary sentence matching TKCode.Arc <c>BuildSummary()</c>.</summary>
    public string Summary
    {
        get
        {
            string name = EffectiveLabel;
            return !_hasData
                ? $"{name}. {EmptyLabel}."
                : $"{name}, {FormatShortDate(_firstMs)} to {FormatShortDate(_lastMs)}. Showing {WindowText}.";
        }
    }

    /// <summary>Live screen-reader readout of the active point or event.</summary>
    public string Announcement => _announcement;

    internal int BuildCount => _buildCount;
    internal double WindowStartMs => _windowSpring.X;
    internal double WindowEndMs => _windowSpring.Y;
    internal double TargetWindowStartMs => _windowSpring.TargetX;
    internal double TargetWindowEndMs => _windowSpring.TargetY;
    internal double AnimatedYMin => _yMinSpring.Value;
    internal double AnimatedYMax => _yMaxSpring.Value;
    internal double TargetYMax => _yMaxSpring.Target;
    internal double CrosshairShown => _crosshairShown.Value;
    internal double TooltipOpacity => _tooltipShown.Value;
    internal int? HoveredEventIndex => _hoverEvent;
    internal int OverviewBuildCount => _overviewBuildCount;
    internal int LastFocusRenderedPoints => _lastFocusRenderedPoints;

    /// <summary>Resets the brush window to the full time domain.</summary>
    public void Reset(bool smooth = true)
    {
        if (!_hasData) return;
        CommitWindow(_firstMs, _lastMs, smooth);
    }

    /// <summary>Moves the visible brush window to <paramref name="range"/>.</summary>
    public void SetRange(ChartTimeRange range, bool smooth = true)
    {
        if (!_hasData) return;
        CommitWindow(BrushChartMath.ToMs(range.Start), BrushChartMath.ToMs(range.End), smooth);
    }

    /// <summary>Moves the visible brush window using normalized fractions in <c>[0, 1]</c>.</summary>
    public void SetFractionWindow(double startFraction, double endFraction, bool smooth = true)
    {
        if (!_hasData) return;
        double span = Math.Max(1.0, _lastMs - _firstMs);
        var (s, e) = BrushWindowMath.ClampWindow(startFraction, endFraction, 0.01);
        CommitWindow(_firstMs + span * s, _firstMs + span * e, smooth);
    }

    /// <summary>Applies a <see cref="BrushTimePreset"/> anchored to the end of the dataset.</summary>
    public void ApplyPreset(BrushTimePreset preset, bool smooth = true)
    {
        ArgumentNullException.ThrowIfNull(preset);
        if (!_hasData) return;

        if (preset.StartFraction is { } sf && preset.EndFraction is { } ef)
        {
            SetFractionWindow(sf, ef, smooth);
            return;
        }
        if (preset.Span is { } span && span > TimeSpan.Zero)
        {
            CommitWindow(_lastMs - span.TotalMilliseconds, _lastMs, smooth);
            return;
        }
        Reset(smooth);
    }

    /// <summary>Zooms the visible window by <paramref name="factor"/> (&lt; 1 zooms in, &gt; 1 zooms out) anchored at <paramref name="anchorFraction"/>.</summary>
    public void ZoomBy(double factor, double anchorFraction = 0.5, bool smooth = false)
    {
        if (!_hasData || !double.IsFinite(factor) || factor <= 0.0) return;

        double curStart = _windowSpring.TargetX;
        double curEnd = _windowSpring.TargetY;
        double curSpan = Math.Max(1.0, curEnd - curStart);
        double totalSpan = Math.Max(1.0, _lastMs - _firstMs);
        double minSpan = EffectiveMinSpanMs();

        double anchor = Math.Clamp(anchorFraction, 0.0, 1.0);
        double anchorTime = curStart + anchor * curSpan;
        double nextSpan = Math.Clamp(curSpan * factor, minSpan, totalSpan);
        double nextStart = anchorTime - anchor * nextSpan;
        double nextEnd = nextStart + nextSpan;
        CommitWindow(nextStart, nextEnd, smooth);
    }

    #endregion

    #region Lifecycle & Build

    protected override void OnUnmount()
    {
        StopLoop();
    }

    protected override Node Build()
    {
        _buildCount++;

        var tokens = ArcThemeManager.Tokens;
        if (!ReferenceEquals(_lastTokens, tokens))
        {
            _lastTokens = tokens;
            _focusPaintVersion++;
            _overviewPaintVersion++;
        }

        SyncDataFromProps();
        SyncRangeFromProps();

        float plotH = MathF.Max(110f, float.IsFinite(Height) ? Height : BrushChartMath.DefaultPlotHeight);
        float overviewH = MathF.Max(36f, float.IsFinite(OverviewHeight) ? OverviewHeight : BrushChartMath.DefaultOverviewHeight);
        float focusSurfaceH = plotH + (float)BrushChartMath.AxisRowHeight;
        bool hasExplicitWidth = float.IsFinite(Width) && Width > 0f;
        float explicitWidth = hasExplicitWidth ? MathF.Max(220f, Width) : 0f;

        _paintFocusDelegate ??= PaintFocusSurface;
        _paintOverviewDelegate ??= PaintOverviewSurface;
        _focusBoxChangedDelegate ??= OnFocusBoxChanged;
        _overviewBoxChangedDelegate ??= OnOverviewBoxChanged;

        // 1. Focus Plot retained DrawingSurface (zero DOM rebuilds on drag/zoom/scrub/spring!)
        var focusSurface = new DrawingSurface(_paintFocusDelegate)
        {
            Ref = _focusSurfaceRef,
            Height = focusSurfaceH,
            PaintVersion = _focusPaintVersion,
            ClipToBounds = false,
            OnContentBoxChanged = _focusBoxChangedDelegate,
            Class = "block w-full select-none touch-none cursor-crosshair",
            OnPointerMove = OnFocusPointerMove,
            OnPointerDown = OnFocusPointerDown,
            OnPointerUp = OnFocusPointerUp,
            OnPointerCancel = OnFocusPointerCancel,
            OnPointerLeave = OnFocusPointerLeave,
            OnWheel = OnFocusWheel,
        };
        if (hasExplicitWidth)
        {
            focusSurface.Width = explicitWidth;
            focusSurface.Style = FormattableString.Invariant($"width: {explicitWidth:0.##}px; height: {focusSurfaceH:0.##}px;");
        }
        else
        {
            focusSurface.Style = FormattableString.Invariant($"height: {focusSurfaceH:0.##}px;");
        }
        focusSurface.Attributes["data-slot"] = "arc-brush-chart-focus";

        var focusHost = new Div
        {
            Ref = _focusPlotRef,
            TabIndex = 0,
            Role = Role.Group,
            Class = "relative w-full outline-none",
            OnKeyDown = OnFocusKeyDown,
            OnFocus = _ => OnFocusPlotFocusChanged(true),
            OnBlur = _ => OnFocusPlotFocusChanged(false),
            Children = [focusSurface],
        };
        if (hasExplicitWidth)
        {
            focusHost.Style = FormattableString.Invariant($"width: {explicitWidth:0.##}px;");
        }
        focusHost.Attributes["data-slot"] = "arc-brush-chart-plot";
        focusHost.Attributes["aria-label"] = $"{EffectiveLabel}, {WindowText}. Use left and right arrows to inspect points.";

        var children = new NodeList(4);

        // 2. Header row (Title, Description, optional Presets, Reset button)
        bool hasTitle = !string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description);
        bool hasPresets = Presets is { Count: > 0 };
        bool showHeader = hasTitle || hasPresets || ShowResetButton;
        if (showHeader)
        {
            var header = new Div { Class = "flex flex-wrap items-center justify-between gap-2 mb-2.5" };
            var leftHeader = new Div { Class = "flex flex-col gap-0.5 min-w-0" };
            if (!string.IsNullOrEmpty(Title))
            {
                leftHeader.Children.Add(new UIText(Title) { Class = "text-sm font-semibold text-foreground" });
            }
            if (!string.IsNullOrEmpty(Description))
            {
                leftHeader.Children.Add(new UIText(Description) { Class = "text-xs text-muted" });
            }
            header.Children.Add(leftHeader);

            var controls = new Div { Class = "flex flex-wrap items-center gap-1.5" };
            if (hasPresets && Presets is { } presetList)
            {
                var presetBar = new Div { Class = "inline-flex items-center gap-0.5 rounded-control border border-border-subtle bg-surface-muted/45 p-0.5" };
                presetBar.Attributes["data-slot"] = "arc-brush-chart-presets";
                for (int i = 0; i < presetList.Count; i++)
                {
                    var preset = presetList[i];
                    var presetBtn = new UIButton
                    {
                        Class = "rounded-[6px] border-0 bg-transparent px-2 py-0.5 text-[11px] font-medium text-secondary hover:bg-surface hover:text-foreground cursor-pointer transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        OnClick = _ => ApplyPreset(preset, smooth: true),
                        Children = [new UIText(preset.Label)],
                    };
                    presetBtn.Attributes["type"] = "button";
                    presetBtn.Attributes["data-slot"] = "arc-brush-chart-preset";
                    presetBar.Children.Add(presetBtn);
                }
                controls.Children.Add(presetBar);
            }

            if (ShowResetButton)
            {
                var resetBtn = new UIButton
                {
                    Class = "rounded-control border border-border bg-surface-muted/65 px-2.5 py-0.5 text-[11px] font-medium text-foreground hover:bg-surface-muted cursor-pointer transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    OnClick = _ => Reset(smooth: true),
                    Children = [new UIText("Reset")],
                };
                resetBtn.Attributes["type"] = "button";
                resetBtn.Attributes["data-slot"] = "arc-brush-chart-reset";
                controls.Children.Add(resetBtn);
            }

            header.Children.Add(controls);
            children.Add(header);
        }

        // 3. Optional multi-series legend
        bool showLegend = ShowLegend ?? (_series.Length > 1);
        if (showLegend && _series.Length > 0)
        {
            var legendItems = new NodeList(_series.Length);
            for (int i = 0; i < _series.Length; i++)
            {
                var s = _series[i];
                Color c = s.ExplicitColor ?? BrushChartMath.SeriesColor(i, tokens);
                var swatch = new Div
                {
                    Class = "h-[3px] w-2.5 rounded-pill shrink-0",
                    Style = $"background-color: {Oklch.ToCssHex(c)};",
                };
                swatch.Attributes["aria-hidden"] = "true";
                legendItems.Add(new Div
                {
                    Class = "inline-flex items-center gap-1.5 text-xs text-secondary",
                    Children = [swatch, new UIText(s.Name) { Class = "leading-none" }],
                });
            }
            var legend = new Div { Class = "flex flex-wrap items-center gap-x-3.5 gap-y-1 mb-1.5", Children = legendItems };
            legend.Attributes["data-slot"] = "arc-brush-chart-legend";
            children.Add(legend);
        }

        children.Add(focusHost);

        // 4. Overview brush minimap retained DrawingSurface (aligned pixel-for-pixel with Focus plot, stopping at 44px gutter!)
        if (ShowOverview)
        {
            float gutterPx = (float)BrushChartMath.GutterWidth;
            var overviewSurface = new DrawingSurface(_paintOverviewDelegate)
            {
                Ref = _overviewSurfaceRef,
                Height = overviewH,
                PaintVersion = _overviewPaintVersion,
                ClipToBounds = false,
                OnContentBoxChanged = _overviewBoxChangedDelegate,
                Class = "block w-full select-none touch-none cursor-ew-resize",
                OnPointerDown = OnOverviewPointerDown,
                OnPointerMove = OnOverviewPointerMove,
                OnPointerUp = OnOverviewPointerUp,
                OnPointerCancel = OnOverviewPointerCancel,
                OnPointerLeave = OnOverviewPointerLeave,
                OnWheel = OnOverviewWheel,
            };

            if (hasExplicitWidth)
            {
                float stripW = MathF.Max(80f, explicitWidth - gutterPx);
                overviewSurface.Width = stripW;
                overviewSurface.Style = FormattableString.Invariant($"width: {stripW:0.##}px; height: {overviewH:0.##}px;");
            }
            else
            {
                overviewSurface.Style = FormattableString.Invariant($"height: {overviewH:0.##}px;");
            }
            overviewSurface.Attributes["data-slot"] = "arc-brush-chart-overview";

            var overviewHost = new Div
            {
                Ref = _overviewHostRef,
                TabIndex = 0,
                Role = Role.Slider,
                Class = "relative outline-none",
                Style = hasExplicitWidth
                    ? FormattableString.Invariant($"margin-top: {BrushChartMath.OverviewGap:0.##}px; width: {MathF.Max(80f, explicitWidth - gutterPx):0.##}px;")
                    : FormattableString.Invariant($"margin-top: {BrushChartMath.OverviewGap:0.##}px; margin-right: {gutterPx:0.##}px;"),
                OnKeyDown = OnOverviewKeyDown,
                OnFocus = _ => OnOverviewFocusChanged(true),
                OnBlur = _ => OnOverviewFocusChanged(false),
                Children = [overviewSurface],
            };
            overviewHost.Attributes["data-slot"] = "arc-brush-chart-overview-host";
            overviewHost.Attributes["aria-label"] = $"{EffectiveLabel} time range brush. Use Left and Right arrows to pan, Shift+Left and Shift+Right to narrow or widen, Escape or 0 to reset.";
            children.Add(overviewHost);
        }

        bool useFrame = ShowFrame ?? true;
        string baseClasses = useFrame
            ? (hasExplicitWidth
                ? "inline-flex flex-col rounded-panel border border-border bg-surface p-4 shadow-resting"
                : "flex w-full flex-col rounded-panel border border-border bg-surface p-4 shadow-resting")
            : (hasExplicitWidth
                ? "inline-flex flex-col bg-surface"
                : "flex w-full flex-col bg-surface");

        var root = ArcParts.Style(
            new Div { Ref = _rootRef, Children = children },
            "arc-brush-chart",
            baseClasses,
            Class,
            Rest);
        root.Attributes["data-curve"] = CurveMode.ToString().ToLowerInvariant();
        if (hasExplicitWidth && root.Style.IsEmpty)
        {
            root.Style = FormattableString.Invariant($"width: {explicitWidth + (useFrame ? 32f : 0f):0.##}px;");
        }
        return root;
    }

    #endregion

    #region Data & Range Synchronization

    private string EffectiveLabel => !string.IsNullOrEmpty(Label) ? Label! : (!string.IsNullOrEmpty(Title) ? Title! : "Brush chart");

    private void SyncDataFromProps()
    {
        var inputSeries = Series ?? Array.Empty<BrushSeries>();
        var inputAnnotations = Annotations ?? Array.Empty<ChartAnnotation>();

        int seriesSig = ComputeSeriesSignature(inputSeries);
        int annSig = ComputeAnnotationSignature(inputAnnotations);

        bool seriesChanged = !ReferenceEquals(_lastSeriesRef, inputSeries) || seriesSig != _lastSeriesSig;
        bool annChanged = !ReferenceEquals(_lastAnnotationsRef, inputAnnotations) || annSig != _lastAnnotationSig;

        if (!seriesChanged && !annChanged)
        {
            return;
        }

        if (seriesChanged)
        {
            _lastSeriesRef = inputSeries;
            _lastSeriesSig = seriesSig;
            RebuildPreparedSeries(inputSeries);
        }

        if (annChanged)
        {
            _lastAnnotationsRef = inputAnnotations;
            _lastAnnotationSig = annSig;
            RebuildEvents(inputAnnotations);
        }

        _dataVersion++;
        _focusPathKey = default;
        _timeTicksKey = default;
        _overviewBuiltVersion = -1;
        _focusPaintVersion++;
        _overviewPaintVersion++;
    }

    private static int ComputeSeriesSignature(IReadOnlyList<BrushSeries> list)
    {
        var hc = new HashCode();
        hc.Add(list.Count);
        for (int i = 0; i < list.Count; i++)
        {
            var s = list[i];
            hc.Add(s.Name);
            hc.Add(s.Color);
            var pts = s.Points;
            int n = pts?.Count ?? 0;
            hc.Add(n);
            if (pts is not null && n > 0)
            {
                hc.Add(pts[0].Date.Ticks);
                hc.Add(pts[0].Value);
                hc.Add(pts[n >> 1].Date.Ticks);
                hc.Add(pts[n >> 1].Value);
                hc.Add(pts[n - 1].Date.Ticks);
                hc.Add(pts[n - 1].Value);
            }
        }
        return hc.ToHashCode();
    }

    private static int ComputeAnnotationSignature(IReadOnlyList<ChartAnnotation> list)
    {
        var hc = new HashCode();
        hc.Add(list.Count);
        for (int i = 0; i < list.Count; i++)
        {
            hc.Add(list[i].Date.Ticks);
            hc.Add(list[i].Label);
            hc.Add(list[i].Description);
        }
        return hc.ToHashCode();
    }

    private void RebuildPreparedSeries(IReadOnlyList<BrushSeries> inputSeries)
    {
        int count = inputSeries.Count;
        var prepared = new List<PreparedSeries>(count);

        double minMs = double.PositiveInfinity;
        double maxMs = double.NegativeInfinity;
        DateTimeOffset minDate = DateTimeOffset.MaxValue;
        DateTimeOffset maxDate = DateTimeOffset.MinValue;
        bool hasAnySeries = false;

        for (int si = 0; si < count; si++)
        {
            var src = inputSeries[si];
            var pts = src.Points;
            if (pts is null || pts.Count == 0) continue;

            int n = pts.Count;
            var times = new double[n];
            var vals = new double[n];
            bool sorted = true;
            double prevT = double.NegativeInfinity;
            int valid = 0;

            for (int i = 0; i < n; i++)
            {
                var p = pts[i];
                if (!double.IsFinite(p.Value)) continue;
                double t = BrushChartMath.ToMs(p.Date);
                if (t < prevT) sorted = false;
                prevT = t;
                times[valid] = t;
                vals[valid] = p.Value;
                valid++;

                if (t < minMs) { minMs = t; minDate = p.Date; }
                if (t > maxMs) { maxMs = t; maxDate = p.Date; }
            }

            if (valid == 0) continue;
            if (valid < n)
            {
                Array.Resize(ref times, valid);
                Array.Resize(ref vals, valid);
            }
            if (!sorted)
            {
                Array.Sort(times, vals);
            }

            BrushSmoothedPoint[] smoothed = Array.Empty<BrushSmoothedPoint>();
            double[] trendVals = Array.Empty<double>();
            double[] highVals = Array.Empty<double>();
            double[] lowVals = Array.Empty<double>();

            if (count == 1 && valid >= 2)
            {
                smoothed = BrushChartMath.SmoothSeries(vals);
                trendVals = new double[smoothed.Length];
                highVals = new double[smoothed.Length];
                lowVals = new double[smoothed.Length];
                for (int i = 0; i < smoothed.Length; i++)
                {
                    trendVals[i] = smoothed[i].Value;
                    highVals[i] = smoothed[i].High;
                    lowVals[i] = smoothed[i].Low;
                }
            }

            if (valid >= 2) hasAnySeries = true;

            prepared.Add(new PreparedSeries
            {
                Name = string.IsNullOrEmpty(src.Name) ? $"Series {si + 1}" : src.Name,
                ExplicitColor = src.Color,
                Times = times,
                Values = vals,
                Smoothed = smoothed,
                TrendValues = trendVals,
                HighValues = highVals,
                LowValues = lowVals,
            });
        }

        _series = prepared.ToArray();
        _focusVisuals = new BrushChartRenderer.FocusSeriesVisual[_series.Length];
        _overviewVisuals = new BrushChartRenderer.OverviewSeriesVisual[_series.Length];

        if (!hasAnySeries || !double.IsFinite(minMs) || !double.IsFinite(maxMs))
        {
            _hasData = false;
            _firstMs = 0.0;
            _lastMs = 1.0;
            _minDate = DateTimeOffset.UnixEpoch;
            _maxDate = DateTimeOffset.UnixEpoch;
            _activeIndex = null;
            _hoverEvent = null;
            return;
        }

        if (maxMs <= minMs)
        {
            maxMs = minMs + BrushChartMath.DayMs;
            maxDate = minDate.AddDays(1);
        }

        _hasData = true;
        _firstMs = minMs;
        _lastMs = maxMs;
        _minDate = minDate;
        _maxDate = maxDate;

        // Initialize or refit window
        if (!_rangeInitialized)
        {
            _rangeInitialized = true;
            double initS;
            double initE;
            if (Range is { } bound)
            {
                (initS, initE) = FitWindow(BrushChartMath.ToMs(bound.Start), BrushChartMath.ToMs(bound.End));
                _lastBoundRange = bound;
            }
            else
            {
                var (sf, ef) = BrushWindowMath.ClampWindow(InitialStartFraction, InitialEndFraction, 0.01);
                double span = _lastMs - _firstMs;
                (initS, initE) = FitWindow(_firstMs + span * sf, _firstMs + span * ef);
            }
            _windowSpring.Jump(initS, initE);
            UpdateYScale(animate: false);

            if (AnimateReveal && IsMotionFull)
            {
                _revealSpring.Jump(0.0);
                _revealSpring.AnimateTo(1.0, BrushChartMath.RevealSpring, allowMotion: true);
                KickMotion();
            }
            else
            {
                _revealSpring.Jump(1.0);
            }
        }
        else
        {
            var (fs, fe) = FitWindow(_windowSpring.TargetX, _windowSpring.TargetY);
            _windowSpring.Jump(fs, fe);
            UpdateYScale(animate: false);
        }

        _activeIndex = null;
        _hoverEvent = null;
        _crosshairShown.Jump(0.0);
        _tooltipShown.Jump(0.0);
        _wasTooltipOn = false;
    }

    private void RebuildEvents(IReadOnlyList<ChartAnnotation> annotations)
    {
        if (annotations.Count == 0)
        {
            _events = Array.Empty<BrushChartRenderer.EventVisual>();
            _hoverEvent = null;
            return;
        }

        var list = new BrushChartRenderer.EventVisual[annotations.Count];
        for (int i = 0; i < annotations.Count; i++)
        {
            var a = annotations[i];
            list[i] = new BrushChartRenderer.EventVisual
            {
                TimeMs = BrushChartMath.ToMs(a.Date),
                Label = a.Label,
                Description = a.Description,
            };
        }
        Array.Sort(list, static (a, b) => a.TimeMs.CompareTo(b.TimeMs));
        _events = list;
        _hoverEvent = null;
    }

    private void SyncRangeFromProps()
    {
        if (!_hasData || Range is not { } bound)
        {
            return;
        }
        if (_lastBoundRange.HasValue && _lastBoundRange.Value == bound)
        {
            return;
        }
        _lastBoundRange = bound;
        var (s, e) = FitWindow(BrushChartMath.ToMs(bound.Start), BrushChartMath.ToMs(bound.End));
        if (Math.Abs(s - _windowSpring.TargetX) + Math.Abs(e - _windowSpring.TargetY) > 500.0)
        {
            bool moved = _windowSpring.AnimateTo(s, e, BrushChartMath.SettleSpring, IsMotionFull && IsMounted, minRestDelta: (_lastMs - _firstMs) * 0.0002);
            UpdateYScale(animate: true);
            if (moved) KickMotion();
            InvalidateBothSurfaces();
        }
    }

    private double EffectiveMinSpanMs()
    {
        double whole = Math.Max(1.0, _lastMs - _firstMs);
        if (MinSpan is { } explicitMin && explicitMin > TimeSpan.Zero)
        {
            return Math.Min(explicitMin.TotalMilliseconds, whole);
        }
        // Match TKCode.Arc's 7-day default when series spans >= 14 days; gracefully adapt to 4% for shorter datasets
        double autoMin = whole >= BrushChartMath.DayMs * 14.0
            ? BrushChartMath.DayMs * 7.0
            : whole * 0.04;
        return Math.Min(Math.Max(1.0, autoMin), whole);
    }

    private (double StartMs, double EndMs) FitWindow(double startMs, double endMs)
    {
        double whole = Math.Max(1.0, _lastMs - _firstMs);
        double least = EffectiveMinSpanMs();
        if (startMs > endMs) (startMs, endMs) = (endMs, startMs);
        double span = Math.Clamp(endMs - startMs, least, whole);
        double s = Math.Clamp(startMs, _firstMs, Math.Max(_firstMs, _lastMs - span));
        return (s, s + span);
    }

    private void CommitWindow(double startMs, double endMs, bool smooth)
    {
        if (!_hasData) return;

        var (s, e) = FitWindow(startMs, endMs);
        bool unchanged = Math.Abs(s - _windowSpring.TargetX) < 1.0 && Math.Abs(e - _windowSpring.TargetY) < 1.0;

        if (smooth && IsMotionFull)
        {
            double restDelta = Math.Max(1.0, (_lastMs - _firstMs) * 0.00025);
            _windowSpring.AnimateTo(s, e, BrushChartMath.SettleSpring, allowMotion: true, minRestDelta: restDelta);
            KickMotion();
        }
        else
        {
            _windowSpring.Jump(s, e);
        }

        OnWindowStateChanged(animateScale: true);

        if (!unchanged || !smooth)
        {
            var range = new ChartTimeRange(BrushChartMath.FromMs(s), BrushChartMath.FromMs(e));
            _lastBoundRange = range;
            OnRangeChanged?.Invoke(range);
        }
    }

    private void OnWindowStateChanged(bool animateScale)
    {
        UpdateYScale(animate: animateScale);

        if (_activeIndex is { } idx && _series.Length > 0)
        {
            var primary = _series[0];
            if (idx < 0 || idx >= primary.Times.Length || primary.Times[idx] < _windowSpring.X - 1.0 || primary.Times[idx] > _windowSpring.Y + 1.0)
            {
                SetActiveIndex(null);
            }
            else
            {
                UpdateCrosshairGeometry();
                PlaceTooltip(forceJump: false);
            }
        }

        InvalidateBothSurfaces();
    }

    private void UpdateYScale(bool animate)
    {
        if (!_hasData || _series.Length == 0) return;

        double viewStart = _windowSpring.X;
        double viewEnd = _windowSpring.Y;
        double minVal = double.PositiveInfinity;
        double maxVal = double.NegativeInfinity;
        bool any = false;

        for (int si = 0; si < _series.Length; si++)
        {
            var s = _series[si];
            var (from, to) = VisibleIndexRange(s.Times, viewStart, viewEnd);
            for (int i = from; i < to; i++)
            {
                double v = s.Values[i];
                if (!double.IsFinite(v)) continue;
                any = true;
                if (v < minVal) minVal = v;
                if (v > maxVal) maxVal = v;
            }
        }

        if (!any)
        {
            for (int si = 0; si < _series.Length; si++)
            {
                var s = _series[si];
                for (int i = 0; i < s.Values.Length; i++)
                {
                    double v = s.Values[i];
                    if (!double.IsFinite(v)) continue;
                    any = true;
                    if (v < minVal) minVal = v;
                    if (v > maxVal) maxVal = v;
                }
            }
        }

        if (!any) return;

        double paddedMax = maxVal > 0 ? maxVal * 1.04 : maxVal;
        var ticks = minVal < 0.0
            ? BrushChartMath.NiceTicks(minVal * 1.04, paddedMax, maxRows: 4)
            : BrushChartMath.TopFromZero(paddedMax, maxRows: 4);

        if (_yScaleInitialized && animate
            && Math.Abs(ticks.Min - _currentTicks.Min) < 1e-9
            && Math.Abs(ticks.Max - _currentTicks.Max) < 1e-9)
        {
            return;
        }

        _currentTicks = ticks;
        bool canSpring = animate && IsMotionFull && _yScaleInitialized;
        bool canFade = animate && IsMotionFadeAllowed && _yScaleInitialized;

        if (canSpring)
        {
            bool moved = false;
            double restDelta = Math.Max(0.01, (ticks.Max - ticks.Min) * 0.0005);
            if (Math.Abs(_yMinSpring.Target - ticks.Min) > 1e-9)
            {
                moved |= _yMinSpring.AnimateTo(ticks.Min, BrushChartMath.SettleSpring, allowMotion: true, minRestDelta: restDelta);
            }
            if (Math.Abs(_yMaxSpring.Target - ticks.Max) > 1e-9)
            {
                moved |= _yMaxSpring.AnimateTo(ticks.Max, BrushChartMath.SettleSpring, allowMotion: true, minRestDelta: restDelta);
            }
            if (moved) KickMotion();
        }
        else
        {
            _yMinSpring.Jump(ticks.Min);
            _yMaxSpring.Jump(ticks.Max);
        }

        SyncYTickEntries(ticks, canFade);
        _yScaleInitialized = true;
    }

    private void SyncYTickEntries(BrushTickSet ticks, bool allowFade)
    {
        for (int i = _yTickEntries.Count - 1; i >= 0; i--)
        {
            var e = _yTickEntries[i];
            if (e.Leaving && !e.Opacity.IsAnimating && e.Opacity.Value <= 0.002)
            {
                _yTickEntries.RemoveAt(i);
            }
        }

        bool anyFade = false;
        for (int i = 0; i < _yTickEntries.Count; i++)
        {
            var entry = _yTickEntries[i];
            bool keep = false;
            for (int k = 0; k < ticks.Ticks.Length; k++)
            {
                if (Math.Abs(ticks.Ticks[k] - entry.Value) < 1e-9)
                {
                    keep = true;
                    break;
                }
            }
            if (keep)
            {
                entry.Label = FormatTickLabel(entry.Value);
                if (entry.Leaving)
                {
                    entry.Leaving = false;
                    anyFade |= entry.Opacity.AnimateTo(1.0, FadeStandardSec, allowFade);
                }
            }
            else if (!entry.Leaving)
            {
                entry.Leaving = true;
                anyFade |= entry.Opacity.AnimateTo(0.0, FadeInstantSec, allowFade);
            }
        }

        for (int k = 0; k < ticks.Ticks.Length; k++)
        {
            double val = ticks.Ticks[k];
            bool exists = false;
            for (int i = 0; i < _yTickEntries.Count; i++)
            {
                if (Math.Abs(_yTickEntries[i].Value - val) < 1e-9)
                {
                    exists = true;
                    break;
                }
            }
            if (exists) continue;

            var entry = new YTickEntry
            {
                Value = val,
                Label = FormatTickLabel(val),
                Opacity = new BrushChartMath.ScalarTween(allowFade ? 0.0 : 1.0),
                Leaving = false,
            };
            if (allowFade)
            {
                anyFade |= entry.Opacity.AnimateTo(1.0, FadeStandardSec, allowMotion: true);
            }
            _yTickEntries.Add(entry);
        }

        if (anyFade) KickMotion();
    }

    private static (int From, int To) VisibleIndexRange(double[] sortedTimes, double startMs, double endMs)
    {
        if (sortedTimes.Length == 0) return (0, 0);
        int from = Math.Max(0, BrushChartMath.LowerBound(sortedTimes, startMs) - 1);
        int to = Math.Min(sortedTimes.Length, BrushChartMath.LowerBound(sortedTimes, endMs) + 1);
        return (from, to);
    }

    #endregion

    #region Formatting

    private string FormatDate(double ms) => DateFormatter is { } fmt
        ? (fmt(BrushChartMath.FromMs(ms)) ?? string.Empty)
        : BrushChartMath.FromMs(ms).UtcDateTime.ToString("ddd, MMM d, yyyy", s_enUs);

    private static string FormatShortDate(double ms)
        => BrushChartMath.FromMs(ms).UtcDateTime.ToString("MMM d, yyyy", s_enUs);

    private string FormatTickLabel(double value) => TickFormatter is { } fmt
        ? (fmt(value) ?? string.Empty)
        : BrushChartMath.FormatCompactTick(value);

    private string FormatNumericValue(double value) => ValueFormatter is { } fmt
        ? (fmt(value) ?? string.Empty)
        : (Math.Abs(value) >= 100.0 ? value.ToString("N0", s_enUs) : value.ToString("0.##", s_enUs));

    private string FormatValueWithUnit(double value)
    {
        string num = FormatNumericValue(value);
        return string.IsNullOrEmpty(Unit) ? num : $"{num} {Unit}";
    }

    private int? FindEventNear(double timeMs)
    {
        if (_events.Length == 0) return null;
        double tol = Math.Max(BrushChartMath.DayMs * 0.5, (_windowSpring.Y - _windowSpring.X) * 0.012);
        int best = -1;
        double bestDist = tol;
        for (int i = 0; i < _events.Length; i++)
        {
            double dist = Math.Abs(_events[i].TimeMs - timeMs);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = i;
            }
        }
        return best >= 0 ? best : null;
    }

    #endregion

    #region Rendering (Retained DrawingSurface — Zero DOM Rebuilds)

    private void OnFocusBoxChanged(Rect box, float scale)
    {
        if (box.Width > 1f)
        {
            _focusSurfaceWidth = box.Width;
            _focusPathKey = default;
            _timeTicksKey = default;
            UpdateCrosshairGeometry();
            PlaceTooltip(forceJump: !_wasTooltipOn);
            InvalidateFocusPaint();
        }
    }

    private void OnOverviewBoxChanged(Rect box, float scale)
    {
        if (box.Width > 1f)
        {
            _overviewSurfaceWidth = box.Width;
            InvalidateOverviewPaint();
        }
    }

    private void PaintFocusSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.Tokens;
        var box = ctx.ContentBox;
        if (box.Width <= 2f || box.Height <= 2f) return;

        _lastTextEngine = ctx.TextEngine;
        _focusSurfaceWidth = box.Width;
        double plotW = Math.Max(1.0, box.Width - BrushChartMath.GutterWidth);
        double plotH = Math.Max(110.0, float.IsFinite(Height) ? Height : BrushChartMath.DefaultPlotHeight);

        double viewStart = _windowSpring.X;
        double viewEnd = _windowSpring.Y;
        double yMin = _yMinSpring.Value;
        double yMax = _yMaxSpring.Value;
        bool useDensity = EnableDensitySmoothing && _series.Length == 1 && _series[0].Smoothed.Length >= 2;
        double detail = useDensity
            ? BrushChartMath.DetailFactor(_series[0].Times.Length, _firstMs, _lastMs, viewStart, viewEnd, plotW)
            : 1.0;

        if (_hasData)
        {
            EnsureFocusPaths(plotW, plotH, viewStart, viewEnd, yMin, yMax, useDensity, tokens);
            UpdateFocusActiveDots(plotW, plotH, viewStart, viewEnd, yMin, yMax, useDensity, detail);

            var ttKey = (viewStart, viewEnd, plotW);
            if (ttKey != _timeTicksKey)
            {
                _timeTicksKey = ttKey;
                BrushChartMath.ComputeTimeTicks(viewStart, viewEnd, plotW, _timeTicks);
            }
        }

        // Populate live Y tick visuals (zero allocation)
        _yTickVisuals.Clear();
        for (int i = 0; i < _yTickEntries.Count; i++)
        {
            var e = _yTickEntries[i];
            if (e.Opacity.Value <= 0.002) continue;
            _yTickVisuals.Add(new BrushChartRenderer.YTickVisual
            {
                Value = e.Value,
                Label = e.Label,
                Opacity = e.Opacity.Value,
            });
        }

        // Ensure tooltip measured with real TextEngine
        if (_tooltipShown.Value > 0.002 && _tooltipLines.Count > 0)
        {
            var measured = _renderer.MeasureTooltip(ctx.TextEngine, tokens, _tooltipLines, _tooltipLineGap, plotW);
            if (MathF.Abs(measured.Width - _tooltipSize.Width) > 0.5f || MathF.Abs(measured.Height - _tooltipSize.Height) > 0.5f)
            {
                _tooltipSize = measured;
                PlaceTooltip(forceJump: !_wasTooltipOn);
            }
        }

        int? activeEvent = _activeIndex is { } && _hasData ? FindEventNear(_activeTimeMs) : null;

        var paintState = new BrushChartRenderer.FocusPaintState
        {
            Tokens = tokens,
            PlotWidth = plotW,
            PlotHeight = plotH,
            ViewStartMs = viewStart,
            ViewEndMs = viewEnd,
            YMin = yMin,
            YMax = yMax,
            ShowGrid = ShowGrid,
            ShowArea = ShowArea,
            HasData = _hasData,
            EmptyMessage = EmptyLabel,
            Detail = detail,
            UseDensitySmoothing = useDensity,
            RevealProgress = _revealSpring.Value,
            Series = _focusVisuals,
            YTicks = _yTickVisuals,
            TimeTicks = _timeTicks,
            Events = _events,
            HoveredEventIndex = _hoverEvent,
            ActiveEventIndex = activeEvent,
            CrosshairX = _crosshairX,
            CrosshairShown = _crosshairShown.Value,
            ShowFocusRing = _focusPlotFocused,
            TooltipOpacity = _tooltipShown.Value,
            TooltipOrigin = new Point((float)_tooltipPos.X, (float)_tooltipPos.Y),
            TooltipSize = _tooltipSize,
            TooltipLineGap = _tooltipLineGap,
            TooltipLines = _tooltipLines,
        };

        _renderer.RenderFocus(ctx.DrawingContext, ctx.TextEngine, box, in paintState);
    }

    private void EnsureFocusPaths(
        double plotW,
        double plotH,
        double viewStart,
        double viewEnd,
        double yMin,
        double yMax,
        bool useDensity,
        ArcDesignTokens tokens)
    {
        var key = (viewStart, viewEnd, plotW, plotH, yMin, yMax, _dataVersion, CurveMode, ShowArea, useDensity);
        if (key == _focusPathKey && _focusVisuals.Length == _series.Length && (_series.Length == 0 || _focusVisuals[0].LinePath is not null))
        {
            // Keep colors synced on theme switch even if geometry didn't change
            for (int si = 0; si < _series.Length; si++)
            {
                var cur = _focusVisuals[si];
                _focusVisuals[si] = new BrushChartRenderer.FocusSeriesVisual
                {
                    Color = _series[si].ExplicitColor ?? BrushChartMath.SeriesColor(si, tokens),
                    LinePath = cur.LinePath,
                    AreaPath = cur.AreaPath,
                    TrendPath = cur.TrendPath,
                    BandPath = cur.BandPath,
                    HasActiveDot = cur.HasActiveDot,
                    ActiveDot = cur.ActiveDot,
                };
            }
            return;
        }

        _focusPathKey = key;
        if (_focusVisuals.Length != _series.Length)
        {
            _focusVisuals = new BrushChartRenderer.FocusSeriesVisual[_series.Length];
        }

        double top = BrushChartMath.PlotTop;
        float baselineY = (float)plotH;
        int totalRendered = 0;

        for (int si = 0; si < _series.Length; si++)
        {
            var s = _series[si];
            Color color = s.ExplicitColor ?? BrushChartMath.SeriesColor(si, tokens);
            var (from, to) = VisibleIndexRange(s.Times, viewStart, viewEnd);

            int rendered = BrushChartMath.DecimateMinMax(
                s.Times, s.Values, from, to,
                viewStart, viewEnd,
                plotX: 0.0, plotWidth: plotW,
                yMin: yMin, yMax: yMax,
                plotTop: top, plotBottom: plotH,
                _pointScratch,
                budgetMultiplier: 2.0);
            totalRendered += rendered;

            var span = CollectionsMarshal.AsSpan(_pointScratch);
            var linePath = BrushChartMath.BuildLinePath(span, CurveMode, ref _slopeScratch, ref _tangentScratch);
            var areaPath = ShowArea
                ? BrushChartMath.BuildAreaPath(span, baselineY, CurveMode, ref _slopeScratch, ref _tangentScratch)
                : null;

            VectorPath? trendPath = null;
            VectorPath? bandPath = null;
            if (useDensity && si == 0 && s.TrendValues.Length == s.Times.Length)
            {
                BrushChartMath.DecimateMinMax(
                    s.Times, s.TrendValues, from, to,
                    viewStart, viewEnd, 0.0, plotW, yMin, yMax, top, plotH, _pointScratch, budgetMultiplier: 4.0);
                trendPath = BrushChartMath.BuildLinePath(CollectionsMarshal.AsSpan(_pointScratch), BrushCurveMode.Linear, ref _slopeScratch, ref _tangentScratch);

                BrushChartMath.DecimateMinMax(
                    s.Times, s.HighValues, from, to,
                    viewStart, viewEnd, 0.0, plotW, yMin, yMax, top, plotH, _pointScratch, budgetMultiplier: 4.0);
                BrushChartMath.DecimateMinMax(
                    s.Times, s.LowValues, from, to,
                    viewStart, viewEnd, 0.0, plotW, yMin, yMax, top, plotH, _pointScratch2, budgetMultiplier: 4.0);
                bandPath = BrushChartMath.BuildBandPath(CollectionsMarshal.AsSpan(_pointScratch), CollectionsMarshal.AsSpan(_pointScratch2));
            }

            _focusVisuals[si] = new BrushChartRenderer.FocusSeriesVisual
            {
                Color = color,
                LinePath = linePath,
                AreaPath = areaPath,
                TrendPath = trendPath,
                BandPath = bandPath,
            };
        }

        _lastFocusRenderedPoints = totalRendered;
    }

    private void UpdateFocusActiveDots(
        double plotW,
        double plotH,
        double viewStart,
        double viewEnd,
        double yMin,
        double yMax,
        bool useDensity,
        double detail)
    {
        bool showDots = _activeIndex is not null && _crosshairShown.Value > 0.002 && _series.Length > 0;
        double timeSpan = Math.Max(1.0, viewEnd - viewStart);
        double ySpan = Math.Max(1e-9, yMax - yMin);
        double top = BrushChartMath.PlotTop;

        for (int si = 0; si < _series.Length; si++)
        {
            var cur = _focusVisuals[si];
            if (!showDots)
            {
                _focusVisuals[si] = new BrushChartRenderer.FocusSeriesVisual
                {
                    Color = cur.Color,
                    LinePath = cur.LinePath,
                    AreaPath = cur.AreaPath,
                    TrendPath = cur.TrendPath,
                    BandPath = cur.BandPath,
                    HasActiveDot = false,
                };
                continue;
            }

            var s = _series[si];
            int idx = si == 0 && _activeIndex is { } a && a < s.Times.Length
                ? a
                : BrushChartMath.NearestIndex(s.Times, _activeTimeMs, 0, s.Times.Length);

            if (idx < 0 || idx >= s.Values.Length)
            {
                continue;
            }

            double val = (useDensity && si == 0 && idx < s.Smoothed.Length)
                ? s.Smoothed[idx].Value + (s.Values[idx] - s.Smoothed[idx].Value) * detail
                : s.Values[idx];

            float px = (float)((s.Times[idx] - viewStart) / timeSpan * plotW);
            float py = (float)(top + (1.0 - (val - yMin) / ySpan) * (plotH - top));
            _focusVisuals[si] = new BrushChartRenderer.FocusSeriesVisual
            {
                Color = cur.Color,
                LinePath = cur.LinePath,
                AreaPath = cur.AreaPath,
                TrendPath = cur.TrendPath,
                BandPath = cur.BandPath,
                HasActiveDot = true,
                ActiveDot = new Point(px, py),
            };
        }
    }

    private void PaintOverviewSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.Tokens;
        var box = ctx.ContentBox;
        if (box.Width <= 2f || box.Height <= 2f) return;

        _overviewSurfaceWidth = box.Width;
        double stripW = box.Width;
        double stripH = box.Height;

        if (_hasData)
        {
            EnsureOverviewPaths(stripW, stripH, tokens);
        }

        var paintState = new BrushChartRenderer.OverviewPaintState
        {
            Tokens = tokens,
            StripWidth = stripW,
            StripHeight = stripH,
            HasData = _hasData,
            FirstMs = _firstMs,
            LastMs = _lastMs,
            ViewStartMs = _windowSpring.X,
            ViewEndMs = _windowSpring.Y,
            Series = _overviewVisuals,
            EventMarks = _overviewEventMarks,
            LeftHandleScale = _leftHandleGrow.Value,
            RightHandleScale = _rightHandleGrow.Value,
            ShowFocusRing = _overviewFocused,
        };

        _renderer.RenderOverview(ctx.DrawingContext, box, in paintState);
    }

    /// <summary>Builds cached overview minimap paths ONCE per data change or width resize — never during drag/zoom!</summary>
    private void EnsureOverviewPaths(double width, double height, ArcDesignTokens tokens)
    {
        bool needsRebuild = _overviewBuiltVersion != _dataVersion
            || Math.Abs(_overviewBuiltWidth - width) > 0.5
            || Math.Abs(_overviewBuiltHeight - height) > 0.5
            || _overviewVisuals.Length != _series.Length;

        if (!needsRebuild)
        {
            // Keep colors synced on theme switch without rebuilding paths!
            for (int si = 0; si < _series.Length; si++)
            {
                var cur = _overviewVisuals[si];
                _overviewVisuals[si] = new BrushChartRenderer.OverviewSeriesVisual
                {
                    Color = _series[si].ExplicitColor ?? BrushChartMath.SeriesColor(si, tokens),
                    LinePath = cur.LinePath,
                    AreaPath = cur.AreaPath,
                };
            }
            return;
        }

        _overviewBuiltVersion = _dataVersion;
        _overviewBuiltWidth = width;
        _overviewBuiltHeight = height;
        _overviewBuildCount++;

        if (_overviewVisuals.Length != _series.Length)
        {
            _overviewVisuals = new BrushChartRenderer.OverviewSeriesVisual[_series.Length];
        }
        _overviewEventMarks.Clear();

        double minVal = double.PositiveInfinity;
        double maxVal = double.NegativeInfinity;
        for (int si = 0; si < _series.Length; si++)
        {
            var s = _series[si];
            var vals = (s.TrendValues.Length == s.Times.Length && _series.Length == 1) ? s.TrendValues : s.Values;
            for (int i = 0; i < vals.Length; i++)
            {
                double v = vals[i];
                if (!double.IsFinite(v)) continue;
                if (v < minVal) minVal = v;
                if (v > maxVal) maxVal = v;
            }
        }
        if (!double.IsFinite(minVal) || !double.IsFinite(maxVal)) return;

        var ticks = minVal < 0.0
            ? BrushChartMath.NiceTicks(minVal, maxVal, maxRows: 4)
            : BrushChartMath.TopFromZero(maxVal, maxRows: 4);

        double yMin = ticks.Min;
        double yMax = Math.Max(ticks.Max, yMin + 1e-6);
        double padTop = 4.0;
        double padBottom = height;

        for (int si = 0; si < _series.Length; si++)
        {
            var s = _series[si];
            Color color = s.ExplicitColor ?? BrushChartMath.SeriesColor(si, tokens);
            var vals = (s.TrendValues.Length == s.Times.Length && _series.Length == 1) ? s.TrendValues : s.Values;

            BrushChartMath.DecimateMinMax(
                s.Times, vals, 0, s.Times.Length,
                _firstMs, _lastMs,
                plotX: 0.0, plotWidth: width,
                yMin: yMin, yMax: yMax,
                plotTop: padTop, plotBottom: padBottom,
                _pointScratch,
                budgetMultiplier: 2.0);

            var span = CollectionsMarshal.AsSpan(_pointScratch);
            var line = BrushChartMath.BuildLinePath(span, BrushCurveMode.Linear, ref _slopeScratch, ref _tangentScratch);
            var area = BrushChartMath.BuildAreaPath(span, (float)height, BrushCurveMode.Linear, ref _slopeScratch, ref _tangentScratch);

            _overviewVisuals[si] = new BrushChartRenderer.OverviewSeriesVisual
            {
                Color = color,
                LinePath = line,
                AreaPath = area,
            };
        }

        // Precompute overview event dot positions along primary series
        if (_events.Length > 0 && _series.Length > 0)
        {
            var primary = _series[0];
            var vals = (primary.TrendValues.Length == primary.Times.Length && _series.Length == 1) ? primary.TrendValues : primary.Values;
            double totalSpan = Math.Max(1.0, _lastMs - _firstMs);
            double ySpan = Math.Max(1e-9, yMax - yMin);
            for (int i = 0; i < _events.Length; i++)
            {
                double t = _events[i].TimeMs;
                if (t < _firstMs || t > _lastMs) continue;
                int idx = Math.Clamp(BrushChartMath.LowerBound(primary.Times, t), 0, vals.Length - 1);
                float ex = (float)((t - _firstMs) / totalSpan * width);
                float ey = (float)(padBottom - (vals[idx] - yMin) / ySpan * (padBottom - padTop));
                _overviewEventMarks.Add(new Point(ex, Math.Clamp(ey, 4f, (float)height - 4f)));
            }
        }
    }

    #endregion

    #region Readout & Tooltip

    private void SetActiveIndex(int? next)
    {
        if (_activeIndex == next) return;
        _activeIndex = next;
        bool on = next is not null || _hoverEvent is not null;

        bool canFade = IsMotionFadeAllowed;
        _crosshairShown.AnimateTo(next is not null ? 1.0 : 0.0, FadeInstantSec, canFade);
        _tooltipShown.AnimateTo(on ? 1.0 : 0.0, FadeFastSec, canFade);
        if (!on)
        {
            _wasTooltipOn = false;
        }

        if (next is { } idx && _series.Length > 0 && idx < _series[0].Times.Length)
        {
            _activeTimeMs = _series[0].Times[idx];
            UpdateCrosshairGeometry();
            var evIdx = FindEventNear(_activeTimeMs);
            string evPart = evIdx is { } ei ? $". {_events[ei].Label}" : string.Empty;
            _announcement = $"{FormatDate(_activeTimeMs)}, {FormatValueWithUnit(_series[0].Values[idx])}{evPart}";
        }
        else if (_hoverEvent is { } hi && hi < _events.Length)
        {
            _announcement = $"{FormatDate(_events[hi].TimeMs)}, {_events[hi].Label}";
        }
        else
        {
            _announcement = string.Empty;
        }

        RebuildTooltipLines();
        PlaceTooltip(forceJump: !_wasTooltipOn);
        OnActiveIndexChanged?.Invoke(_activeIndex);
        KickMotion();
        InvalidateFocusPaint();
    }

    private void UpdateCrosshairGeometry()
    {
        if (_activeIndex is not { } idx || _series.Length == 0 || idx >= _series[0].Times.Length) return;
        double plotW = Math.Max(1.0, _focusSurfaceWidth - BrushChartMath.GutterWidth);
        double span = Math.Max(1.0, _windowSpring.Y - _windowSpring.X);
        _crosshairX = (_series[0].Times[idx] - _windowSpring.X) / span * plotW;
    }

    private void RebuildTooltipLines()
    {
        _tooltipLines.Clear();
        var tokens = ArcThemeManager.Tokens;

        if (_hoverEvent is { } h && h < _events.Length)
        {
            var ev = _events[h];
            _tooltipLineGap = 2f;
            _tooltipLines.Add(new BrushChartRenderer.TooltipLine { Kind = BrushChartRenderer.TooltipLineKind.Title, Text = FormatDate(ev.TimeMs) });
            _tooltipLines.Add(new BrushChartRenderer.TooltipLine { Kind = BrushChartRenderer.TooltipLineKind.Value, Text = ev.Label });
            if (!string.IsNullOrEmpty(ev.Description))
            {
                _tooltipLines.Add(new BrushChartRenderer.TooltipLine { Kind = BrushChartRenderer.TooltipLineKind.Note, Text = ev.Description! });
            }
        }
        else if (_activeIndex is { } idx && _series.Length > 0 && idx < _series[0].Times.Length)
        {
            double timeMs = _series[0].Times[idx];
            _tooltipLines.Add(new BrushChartRenderer.TooltipLine { Kind = BrushChartRenderer.TooltipLineKind.Title, Text = FormatDate(timeMs) });

            if (_series.Length == 1)
            {
                _tooltipLineGap = 2f;
                var s = _series[0];
                _tooltipLines.Add(new BrushChartRenderer.TooltipLine { Kind = BrushChartRenderer.TooltipLineKind.Value, Text = FormatValueWithUnit(s.Values[idx]) });

                double plotW = Math.Max(1.0, _focusSurfaceWidth - BrushChartMath.GutterWidth);
                if (EnableDensitySmoothing && s.Smoothed.Length == s.Values.Length
                    && BrushChartMath.DetailFactor(s.Times.Length, _firstMs, _lastMs, _windowSpring.X, _windowSpring.Y, plotW) < 1.0)
                {
                    _tooltipLines.Add(new BrushChartRenderer.TooltipLine
                    {
                        Kind = BrushChartRenderer.TooltipLineKind.Note,
                        Text = $"{FormatNumericValue(Math.Round(s.Smoothed[idx].Value))} seven day average",
                    });
                }

                if (idx >= 7 && Math.Abs(s.Values[idx - 7]) > 1e-9)
                {
                    double change = (s.Values[idx] - s.Values[idx - 7]) / s.Values[idx - 7];
                    string sign = change >= 0.0 ? "+" : "−";
                    _tooltipLines.Add(new BrushChartRenderer.TooltipLine
                    {
                        Kind = BrushChartRenderer.TooltipLineKind.Note,
                        Text = $"{sign}{Math.Abs(change * 100.0).ToString("0.0", s_enUs)}% vs a week earlier",
                    });
                }
            }
            else
            {
                _tooltipLineGap = 4f;
                for (int si = 0; si < _series.Length; si++)
                {
                    var s = _series[si];
                    int sIdx = si == 0 ? idx : BrushChartMath.NearestIndex(s.Times, timeMs, 0, s.Times.Length);
                    if (sIdx < 0 || sIdx >= s.Values.Length) continue;
                    Color c = s.ExplicitColor ?? BrushChartMath.SeriesColor(si, tokens);
                    _tooltipLines.Add(new BrushChartRenderer.TooltipLine
                    {
                        Kind = BrushChartRenderer.TooltipLineKind.Row,
                        Swatch = c,
                        Text = s.Name,
                        Value = FormatValueWithUnit(s.Values[sIdx]),
                    });
                }
            }

            if (FindEventNear(timeMs) is { } evIdx)
            {
                _tooltipLines.Add(new BrushChartRenderer.TooltipLine
                {
                    Kind = BrushChartRenderer.TooltipLineKind.Event,
                    Swatch = tokens.Series2,
                    Text = _events[evIdx].Label,
                });
            }
        }

        double availW = Math.Max(120.0, _focusSurfaceWidth - BrushChartMath.GutterWidth);
        if (_lastTextEngine is not null && _tooltipLines.Count > 0)
        {
            _tooltipSize = _renderer.MeasureTooltip(_lastTextEngine, tokens, _tooltipLines, _tooltipLineGap, availW);
        }
        else
        {
            _tooltipSize = new Size(164f, MathF.Max(48f, 20f + _tooltipLines.Count * 20f));
        }
    }

    private void PlaceTooltip(bool forceJump)
    {
        double plotW = Math.Max(1.0, _focusSurfaceWidth - BrushChartMath.GutterWidth);
        double plotH = Math.Max(110.0, float.IsFinite(Height) ? Height : BrushChartMath.DefaultPlotHeight);
        if (plotW <= 4.0) return;

        double span = Math.Max(1.0, _windowSpring.Y - _windowSpring.X);
        double yMin = _yMinSpring.Value;
        double ySpan = Math.Max(1e-9, _yMaxSpring.Value - yMin);
        double top = BrushChartMath.PlotTop;

        double ax;
        double ay;
        if (_hoverEvent is { } h && h < _events.Length)
        {
            ax = (_events[h].TimeMs - _windowSpring.X) / span * plotW;
            ay = top;
        }
        else if (_activeIndex is { } idx && _series.Length > 0 && idx < _series[0].Times.Length)
        {
            var primary = _series[0];
            ax = (primary.Times[idx] - _windowSpring.X) / span * plotW;
            bool useDensity = EnableDensitySmoothing && _series.Length == 1 && primary.Smoothed.Length == primary.Values.Length;
            double detail = useDensity
                ? BrushChartMath.DetailFactor(primary.Times.Length, _firstMs, _lastMs, _windowSpring.X, _windowSpring.Y, plotW)
                : 1.0;
            double v = useDensity
                ? primary.Smoothed[idx].Value + (primary.Values[idx] - primary.Smoothed[idx].Value) * detail
                : primary.Values[idx];
            ay = top + (1.0 - (v - yMin) / ySpan) * (plotH - top);
        }
        else
        {
            return;
        }

        double left = ax + BrushChartMath.TipGap;
        if (left + _tooltipSize.Width > plotW)
        {
            left = ax - BrushChartMath.TipGap - _tooltipSize.Width;
        }
        double cardTop = ay - _tooltipSize.Height - BrushChartMath.TipGap;
        if (cardTop < 0.0)
        {
            cardTop = ay + BrushChartMath.TipGap;
        }
        double tx = Math.Clamp(left, 0.0, Math.Max(0.0, plotW - _tooltipSize.Width));
        double ty = Math.Clamp(cardTop, 0.0, Math.Max(0.0, plotH - _tooltipSize.Height));

        if (forceJump || !_wasTooltipOn || !IsMotionFull)
        {
            _tooltipPos.Jump(tx, ty);
        }
        else
        {
            _tooltipPos.AnimateTo(tx, ty, BrushChartMath.FollowSpring, allowMotion: true, minRestDelta: 0.12);
            KickMotion();
        }
        _wasTooltipOn = true;
    }

    private int? HitTestEventPin(Point localPt, double plotW)
    {
        if (_events.Length == 0 || plotW <= 1.0) return null;
        double span = Math.Max(1.0, _windowSpring.Y - _windowSpring.X);
        for (int i = 0; i < _events.Length; i++)
        {
            var ev = _events[i];
            if (ev.TimeMs < _windowSpring.X || ev.TimeMs > _windowSpring.Y) continue;
            double ex = (ev.TimeMs - _windowSpring.X) / span * plotW;
            if (Math.Abs(localPt.X - ex) <= 12.0 && localPt.Y >= 4.0 && localPt.Y <= 32.0)
            {
                return i;
            }
        }
        return null;
    }

    private int? NearestPrimaryIndexAt(double localX, double plotW)
    {
        if (!_hasData || _series.Length == 0 || plotW <= 1.0) return null;
        var primary = _series[0];
        var (from, to) = VisibleIndexRange(primary.Times, _windowSpring.X, _windowSpring.Y);
        double frac = Math.Clamp(localX / plotW, 0.0, 1.0);
        double targetMs = _windowSpring.X + frac * (_windowSpring.Y - _windowSpring.X);
        int idx = BrushChartMath.NearestIndex(primary.Times, targetMs, from, to);
        return idx >= 0 ? idx : null;
    }

    #endregion

    #region Focus Plot Input (Hover, Touch Scrub, Double-Click Reset, Wheel Zoom, Keyboard)

    private bool TryGetLocalPoint(Ref<Element> surfaceRef, PointerEvent e, out Point localPt, out Rect rect)
    {
        localPt = default;
        rect = Rect.Empty;
        if (surfaceRef.Current is not { IsAttached: true } el) return false;
        rect = el.GetBoundingClientRect();
        if (!rect.IsFinite || rect.Width <= 1f) rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 1f) return false;
        localPt = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
        return true;
    }

    private bool TryGetLocalWheelPoint(Ref<Element> surfaceRef, WheelEvent e, out Point localPt, out Rect rect)
    {
        localPt = default;
        rect = Rect.Empty;
        if (surfaceRef.Current is not { IsAttached: true } el) return false;
        rect = el.GetBoundingClientRect();
        if (!rect.IsFinite || rect.Width <= 1f) rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 1f) return false;
        localPt = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
        return true;
    }

    private double NowMs() => Root?.Clock is { } clock ? clock.Now.TotalMilliseconds : Environment.TickCount64;

    private void OnFocusPointerMove(PointerEvent e)
    {
        if (!_hasData || !TryGetLocalPoint(_focusSurfaceRef, e, out var pt, out var rect)) return;
        _focusSurfaceWidth = rect.Width;
        double plotW = Math.Max(1.0, rect.Width - BrushChartMath.GutterWidth);
        double plotH = Math.Max(110.0, float.IsFinite(Height) ? Height : BrushChartMath.DefaultPlotHeight);
        bool isMouse = e.PointerType == PointerType.Mouse;

        int? evHover = isMouse ? HitTestEventPin(pt, plotW) : null;
        if (evHover != _hoverEvent)
        {
            _hoverEvent = evHover;
            bool on = evHover is not null || _activeIndex is not null;
            _tooltipShown.AnimateTo(on ? 1.0 : 0.0, FadeFastSec, IsMotionFadeAllowed);
            if (!on) _wasTooltipOn = false;
            RebuildTooltipLines();
            PlaceTooltip(forceJump: !_wasTooltipOn);
            KickMotion();
            InvalidateFocusPaint();
        }

        if (isMouse && _focusCapturedPointerId < 0 && (pt.X < 0 || pt.X > plotW || pt.Y < 0 || pt.Y > plotH))
        {
            if (_hoverEvent is null) SetActiveIndex(null);
            return;
        }

        if (isMouse || _focusCapturedPointerId == e.PointerId || (e.Buttons & PointerButtons.Left) != 0)
        {
            SetActiveIndex(NearestPrimaryIndexAt(pt.X, plotW));
        }
    }

    private void OnFocusPointerDown(PointerEvent e)
    {
        if (!_hasData || !TryGetLocalPoint(_focusSurfaceRef, e, out var pt, out var rect)) return;
        _focusSurfaceWidth = rect.Width;

        double now = NowMs();
        bool isDoubleClick = (now - _lastFocusClickMs) <= DoubleClickWindowMs
            && Math.Abs(pt.X - _lastFocusClickPos.X) <= 8f
            && Math.Abs(pt.Y - _lastFocusClickPos.Y) <= 8f;
        _lastFocusClickMs = isDoubleClick ? -10_000.0 : now;
        _lastFocusClickPos = pt;

        if (isDoubleClick)
        {
            Reset(smooth: true);
            return;
        }

        if (e.PointerType != PointerType.Mouse)
        {
            _focusSurfaceRef.Current?.SetPointerCapture(e.PointerId);
            _focusCapturedPointerId = e.PointerId;
            double plotW = Math.Max(1.0, rect.Width - BrushChartMath.GutterWidth);
            SetActiveIndex(NearestPrimaryIndexAt(pt.X, plotW));
        }
    }

    private void OnFocusPointerUp(PointerEvent e)
    {
        if (_focusCapturedPointerId == e.PointerId)
        {
            _focusSurfaceRef.Current?.ReleasePointerCapture(e.PointerId);
            _focusCapturedPointerId = -1;
            if (e.PointerType != PointerType.Mouse)
            {
                SetActiveIndex(null);
            }
        }
    }

    private void OnFocusPointerCancel(PointerEvent e)
    {
        if (_focusCapturedPointerId == e.PointerId)
        {
            _focusSurfaceRef.Current?.ReleasePointerCapture(e.PointerId);
            _focusCapturedPointerId = -1;
            SetActiveIndex(null);
        }
    }

    private void OnFocusPointerLeave(PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse && _focusCapturedPointerId < 0)
        {
            _hoverEvent = null;
            SetActiveIndex(null);
            _tooltipShown.AnimateTo(0.0, FadeFastSec, IsMotionFadeAllowed);
            KickMotion();
            InvalidateFocusPaint();
        }
    }

    private void OnFocusWheel(WheelEvent e)
    {
        if (!_hasData || !EnableWheelZoom || !TryGetLocalWheelPoint(_focusSurfaceRef, e, out var pt, out var rect))
        {
            return;
        }
        double plotW = Math.Max(1.0, rect.Width - BrushChartMath.GutterWidth);
        if (pt.X < 0 || pt.X > plotW) return;

        e.PreventDefault();
        e.StopPropagation();
        HandleWheelZoomOrPan(e, Math.Clamp(pt.X / plotW, 0.0, 1.0));
    }

    private void HandleWheelZoomOrPan(WheelEvent e, double anchorFraction)
    {
        bool panHorizontal = (e.Modifiers & KeyModifiers.Shift) != 0 || Math.Abs(e.DeltaX) > Math.Abs(e.DeltaY) * 1.5;
        if (panHorizontal)
        {
            double delta = Math.Abs(e.DeltaX) > Math.Abs(e.DeltaY) ? e.DeltaX : e.DeltaY;
            double curSpan = Math.Max(1.0, _windowSpring.TargetY - _windowSpring.TargetX);
            double shift = Math.Clamp(delta / 400.0, -0.5, 0.5) * curSpan;
            CommitWindow(_windowSpring.TargetX + shift, _windowSpring.TargetY + shift, smooth: false);
            return;
        }

        if (Math.Abs(e.DeltaY) < 0.01) return;
        double factor = Math.Exp(Math.Clamp(e.DeltaY, -240.0, 240.0) * 0.0022);
        ZoomBy(factor, anchorFraction, smooth: false);
    }

    private void OnFocusPlotFocusChanged(bool focused)
    {
        _focusPlotFocused = focused;
        if (!focused)
        {
            _hoverEvent = null;
            SetActiveIndex(null);
        }
        else if (_hasData && _series.Length > 0 && _activeIndex is null)
        {
            var (_, to) = VisibleIndexRange(_series[0].Times, _windowSpring.X, _windowSpring.Y);
            if (to > 0) SetActiveIndex(to - 1);
        }
        InvalidateFocusPaint();
    }

    private void OnFocusKeyDown(KeyEvent e)
    {
        if (!_hasData || _series.Length == 0) return;

        if (e.Key == "Escape" || e.PhysicalKey == PhysicalKey.Escape)
        {
            if (_activeIndex is not null || _hoverEvent is not null)
            {
                e.PreventDefault();
                _hoverEvent = null;
                SetActiveIndex(null);
            }
            return;
        }
        if (e.Key == "0")
        {
            e.PreventDefault();
            Reset(smooth: true);
            return;
        }

        var primary = _series[0];
        var (from, to) = VisibleIndexRange(primary.Times, _windowSpring.X, _windowSpring.Y);
        if (to <= from) return;

        int page = Math.Max(1, (int)Math.Round((to - from) / 8.0));
        int current = _activeIndex ?? (to - 1);
        int? next = e.Key switch
        {
            "ArrowLeft" => current - 1,
            "ArrowRight" => _activeIndex is null ? to - 1 : current + 1,
            "PageDown" => current - page,
            "PageUp" => current + page,
            "Home" => from,
            "End" => to - 1,
            _ => null,
        };
        if (next is not { } idx) return;

        e.PreventDefault();
        SetActiveIndex(Math.Clamp(idx, Math.Max(0, from), to - 1));
    }

    #endregion

    #region Overview Brush Input (Drag Pan, Handle Resize, New Brush, Click Recenter, Double-Click Reset, Wheel, Keyboard)

    private double OverviewTimeAt(double localX, double width)
    {
        double frac = Math.Clamp(localX / Math.Max(1.0, width), 0.0, 1.0);
        return _firstMs + frac * (_lastMs - _firstMs);
    }

    private double OverviewXOf(double timeMs, double width)
        => (timeMs - _firstMs) / Math.Max(1.0, _lastMs - _firstMs) * width;

    private DragMode HitTestOverview(double localX, double width)
    {
        double wx0 = OverviewXOf(_windowSpring.X, width);
        double wx1 = OverviewXOf(_windowSpring.Y, width);
        double grip = BrushChartMath.HandleHitRadius;

        if (Math.Abs(localX - wx0) <= grip && localX <= (wx0 + wx1) * 0.5)
        {
            return DragMode.ResizeLeft;
        }
        if (Math.Abs(localX - wx1) <= grip)
        {
            return DragMode.ResizeRight;
        }
        return localX > wx0 && localX < wx1 ? DragMode.Move : DragMode.NewBrush;
    }

    private void UpdateHandleHoverScale(double localX, double width, bool inside)
    {
        if (!_hasData || width <= 1.0) return;
        double wx0 = OverviewXOf(_windowSpring.X, width);
        double wx1 = OverviewXOf(_windowSpring.Y, width);
        double grip = BrushChartMath.HandleHitRadius;

        bool leftHot = _dragMode == DragMode.ResizeLeft
            || (inside && _dragMode == DragMode.None && Math.Abs(localX - wx0) <= grip && localX <= (wx0 + wx1) * 0.5);
        bool rightHot = _dragMode == DragMode.ResizeRight
            || (inside && _dragMode == DragMode.None && !leftHot && Math.Abs(localX - wx1) <= grip);

        bool canFade = IsMotionFadeAllowed;
        bool moved = false;
        moved |= _leftHandleGrow.AnimateTo(leftHot ? 1.14 : 1.0, FadeInstantSec, canFade);
        moved |= _rightHandleGrow.AnimateTo(rightHot ? 1.14 : 1.0, FadeInstantSec, canFade);
        if (moved)
        {
            KickMotion();
            InvalidateOverviewPaint();
        }
    }

    private void OnOverviewPointerDown(PointerEvent e)
    {
        if (!_hasData || !TryGetLocalPoint(_overviewSurfaceRef, e, out var pt, out var rect)) return;
        _overviewSurfaceWidth = rect.Width;

        double now = NowMs();
        bool isDoubleClick = (now - _lastOverviewClickMs) <= DoubleClickWindowMs
            && Math.Abs(pt.X - _lastOverviewClickPos.X) <= 8f
            && Math.Abs(pt.Y - _lastOverviewClickPos.Y) <= 8f;
        _lastOverviewClickMs = isDoubleClick ? -10_000.0 : now;
        _lastOverviewClickPos = pt;

        if (isDoubleClick)
        {
            _dragMode = DragMode.None;
            Reset(smooth: true);
            return;
        }

        _dragMode = HitTestOverview(pt.X, rect.Width);
        _dragMoved = false;
        _dragDownX = pt.X;
        _dragOrigStartMs = _windowSpring.X;
        _dragOrigEndMs = _windowSpring.Y;
        _dragAnchorMs = OverviewTimeAt(pt.X, rect.Width);

        // Snap any in-flight window spring to current visual position for 1:1 drag feel
        _windowSpring.Jump(_dragOrigStartMs, _dragOrigEndMs);

        _overviewSurfaceRef.Current?.SetPointerCapture(e.PointerId);
        _overviewCapturedPointerId = e.PointerId;
        UpdateHandleHoverScale(pt.X, rect.Width, inside: true);
    }

    private void OnOverviewPointerMove(PointerEvent e)
    {
        if (!_hasData || !TryGetLocalPoint(_overviewSurfaceRef, e, out var pt, out var rect)) return;
        _overviewSurfaceWidth = rect.Width;

        if (_dragMode == DragMode.None)
        {
            UpdateHandleHoverScale(pt.X, rect.Width, inside: true);
            return;
        }

        if (!_dragMoved && Math.Abs(pt.X - _dragDownX) >= DragThresholdPx)
        {
            _dragMoved = true;
        }
        if (!_dragMoved) return;

        double t = OverviewTimeAt(pt.X, rect.Width);
        double shift = t - _dragAnchorMs;
        double least = EffectiveMinSpanMs();

        double nextStart;
        double nextEnd;
        switch (_dragMode)
        {
            case DragMode.Move:
            {
                double span = _dragOrigEndMs - _dragOrigStartMs;
                nextStart = Math.Clamp(_dragOrigStartMs + shift, _firstMs, Math.Max(_firstMs, _lastMs - span));
                nextEnd = nextStart + span;
                break;
            }
            case DragMode.ResizeLeft:
                nextStart = Math.Clamp(t, _firstMs, _dragOrigEndMs - least);
                nextEnd = _dragOrigEndMs;
                break;
            case DragMode.ResizeRight:
                nextStart = _dragOrigStartMs;
                nextEnd = Math.Clamp(t, _dragOrigStartMs + least, _lastMs);
                break;
            default: // NewBrush
                nextStart = Math.Min(_dragAnchorMs, t);
                nextEnd = Math.Max(_dragAnchorMs, t);
                if (nextEnd - nextStart < least)
                {
                    if (t >= _dragAnchorMs) nextEnd = nextStart + least;
                    else nextStart = nextEnd - least;
                }
                break;
        }

        CommitWindow(nextStart, nextEnd, smooth: false);
    }

    private void OnOverviewPointerUp(PointerEvent e)
    {
        if (_overviewCapturedPointerId == e.PointerId)
        {
            _overviewSurfaceRef.Current?.ReleasePointerCapture(e.PointerId);
            _overviewCapturedPointerId = -1;
        }

        if (_dragMode == DragMode.None) return;

        bool wasMoved = _dragMoved;
        var mode = _dragMode;
        _dragMode = DragMode.None;
        _dragMoved = false;

        // Click outside without dragging -> smoothly recenter window at clicked timestamp (1:1 TKCode.Arc!)
        if (!wasMoved && mode == DragMode.NewBrush && _hasData)
        {
            double half = (_windowSpring.TargetY - _windowSpring.TargetX) * 0.5;
            CommitWindow(_dragAnchorMs - half, _dragAnchorMs + half, smooth: true);
        }

        if (TryGetLocalPoint(_overviewSurfaceRef, e, out var pt, out var rect))
        {
            UpdateHandleHoverScale(pt.X, rect.Width, inside: true);
        }
        else
        {
            UpdateHandleHoverScale(-100.0, 1.0, inside: false);
        }
    }

    private void OnOverviewPointerCancel(PointerEvent e)
    {
        if (_overviewCapturedPointerId == e.PointerId)
        {
            _overviewSurfaceRef.Current?.ReleasePointerCapture(e.PointerId);
            _overviewCapturedPointerId = -1;
        }
        _dragMode = DragMode.None;
        _dragMoved = false;
        UpdateHandleHoverScale(-100.0, 1.0, inside: false);
    }

    private void OnOverviewPointerLeave(PointerEvent e)
    {
        if (_dragMode == DragMode.None)
        {
            UpdateHandleHoverScale(-100.0, 1.0, inside: false);
        }
    }

    private void OnOverviewWheel(WheelEvent e)
    {
        if (!_hasData || !EnableWheelZoom || !TryGetLocalWheelPoint(_overviewSurfaceRef, e, out var pt, out var rect))
        {
            return;
        }
        e.PreventDefault();
        e.StopPropagation();
        HandleWheelZoomOrPan(e, Math.Clamp(pt.X / Math.Max(1.0, rect.Width), 0.0, 1.0));
    }

    private void OnOverviewFocusChanged(bool focused)
    {
        _overviewFocused = focused;
        InvalidateOverviewPaint();
    }

    private void OnOverviewKeyDown(KeyEvent e)
    {
        if (!_hasData) return;

        double s = _windowSpring.TargetX;
        double en = _windowSpring.TargetY;
        double win = Math.Max(1.0, en - s);
        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;

        if (e.Key == "Escape" || e.PhysicalKey == PhysicalKey.Escape || e.Key == "0")
        {
            e.PreventDefault();
            Reset(smooth: true);
            return;
        }

        if (e.Key is "+" or "=" or "Add")
        {
            e.PreventDefault();
            CommitWindow(s + win * 0.25, en - win * 0.25, smooth: false);
            return;
        }
        if (e.Key is "-" or "_" or "Subtract")
        {
            e.PreventDefault();
            CommitWindow(s - win * 0.5, en + win * 0.5, smooth: false);
            return;
        }
        if (e.Key == "Home")
        {
            e.PreventDefault();
            CommitWindow(_firstMs, _firstMs + win, smooth: false);
            return;
        }
        if (e.Key == "End")
        {
            e.PreventDefault();
            CommitWindow(_lastMs - win, _lastMs, smooth: false);
            return;
        }

        // Shift+Arrow narrows / widens selection symmetrically around window center
        if (shift && (e.Key == "ArrowLeft" || e.Key == "ArrowDown"))
        {
            e.PreventDefault();
            double shrink = win * 0.125;
            CommitWindow(s + shrink, en - shrink, smooth: false);
            return;
        }
        if (shift && (e.Key == "ArrowRight" || e.Key == "ArrowUp"))
        {
            e.PreventDefault();
            double grow = win * 0.15;
            CommitWindow(s - grow, en + grow, smooth: false);
            return;
        }

        // ArrowLeft/Right pans by 10% of window; PageDown/PageUp pans by 50%
        int dir = e.Key switch
        {
            "ArrowLeft" or "ArrowDown" or "PageDown" => -1,
            "ArrowRight" or "ArrowUp" or "PageUp" => 1,
            _ => 0,
        };
        if (dir == 0) return;

        e.PreventDefault();
        bool big = e.Key is "PageUp" or "PageDown";
        double move = dir * win * (big ? 0.5 : 0.1);
        double nextS = Math.Clamp(s + move, _firstMs, Math.Max(_firstMs, _lastMs - win));
        CommitWindow(nextS, nextS + win, smooth: false);
    }

    #endregion

    #region Animation Loop (Zero DOM Rebuilds, Immediate Stop on Settle)

    private bool IsMotionFull => ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
    private bool IsMotionFadeAllowed => ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Off;

    private void InvalidateFocusPaint()
    {
        (_focusSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void InvalidateOverviewPaint()
    {
        (_overviewSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void InvalidateBothSurfaces()
    {
        InvalidateFocusPaint();
        InvalidateOverviewPaint();
    }

    private void KickMotion()
    {
        if (!IsMounted || Root?.Clock is not { } clock || _loopTimer is not null || !HasActiveMotion())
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

        bool focusDirty = false;
        bool overviewDirty = false;
        bool stillMoving = false;

        if (_windowSpring.IsAnimating)
        {
            stillMoving |= _windowSpring.Advance(dt);
            UpdateYScale(animate: true);
            UpdateCrosshairGeometry();
            PlaceTooltip(forceJump: false);
            focusDirty = true;
            overviewDirty = true;
        }

        if (_yMinSpring.IsAnimating)
        {
            stillMoving |= _yMinSpring.Advance(dt);
            focusDirty = true;
        }
        if (_yMaxSpring.IsAnimating)
        {
            stillMoving |= _yMaxSpring.Advance(dt);
            focusDirty = true;
        }
        if (_revealSpring.IsAnimating)
        {
            stillMoving |= _revealSpring.Advance(dt);
            focusDirty = true;
        }
        if (_crosshairShown.IsAnimating)
        {
            stillMoving |= _crosshairShown.Advance(dt);
            focusDirty = true;
        }
        if (_tooltipShown.IsAnimating)
        {
            stillMoving |= _tooltipShown.Advance(dt);
            focusDirty = true;
        }
        if (_tooltipPos.IsAnimating)
        {
            stillMoving |= _tooltipPos.Advance(dt);
            focusDirty = true;
        }

        for (int i = _yTickEntries.Count - 1; i >= 0; i--)
        {
            var e = _yTickEntries[i];
            if (e.Opacity.IsAnimating)
            {
                stillMoving |= e.Opacity.Advance(dt);
                focusDirty = true;
            }
            if (e.Leaving && !e.Opacity.IsAnimating && e.Opacity.Value <= 0.002)
            {
                _yTickEntries.RemoveAt(i);
            }
        }

        if (_leftHandleGrow.IsAnimating)
        {
            stillMoving |= _leftHandleGrow.Advance(dt);
            overviewDirty = true;
        }
        if (_rightHandleGrow.IsAnimating)
        {
            stillMoving |= _rightHandleGrow.Advance(dt);
            overviewDirty = true;
        }

        if (focusDirty) InvalidateFocusPaint();
        if (overviewDirty) InvalidateOverviewPaint();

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
        if (_windowSpring.IsAnimating || _yMinSpring.IsAnimating || _yMaxSpring.IsAnimating
            || _revealSpring.IsAnimating || _crosshairShown.IsAnimating || _tooltipShown.IsAnimating
            || _tooltipPos.IsAnimating || _leftHandleGrow.IsAnimating || _rightHandleGrow.IsAnimating)
        {
            return true;
        }
        for (int i = 0; i < _yTickEntries.Count; i++)
        {
            if (_yTickEntries[i].Opacity.IsAnimating) return true;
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
