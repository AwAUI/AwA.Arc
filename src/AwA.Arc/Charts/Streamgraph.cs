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

/// <summary>How a <see cref="Streamgraph"/> stacks its layers.</summary>
public enum StreamOffset
{
    /// <summary>Minimizes layer slopes for a flowing stream (Byron &amp; Wattenberg), leveled so it never tilts.</summary>
    Wiggle,

    /// <summary>Centers the stack symmetrically around the horizontal midpoint.</summary>
    Silhouette,

    /// <summary>Stacks upwards from a flat zero baseline in declaration order.</summary>
    Zero,
}

/// <summary>One named numeric layer in a <see cref="Streamgraph"/>.</summary>
public sealed record StreamSeries(string Key, string Name, IReadOnlyList<double> Values, Color? Color = null);

/// <summary>Pure Byron-Wattenberg wiggle / silhouette / zero stacking solver for <see cref="Streamgraph"/>.</summary>
public sealed class StreamgraphStack
{
    public double[][] Lower { get; }
    public double[][] Upper { get; }
    public double MinY { get; }
    public double MaxY { get; }
    public int LayerCount { get; }
    public int PointCount { get; }

    private StreamgraphStack(double[][] lower, double[][] upper, double minY, double maxY, int layers, int points)
    {
        Lower = lower;
        Upper = upper;
        MinY = minY;
        MaxY = maxY;
        LayerCount = layers;
        PointCount = points;
    }

    /// <summary>
    /// Computes contiguous non-overlapping stacked bands in layer index order using the exact
    /// Byron &amp; Wattenberg Wiggle solver (with least-squares center leveling), Silhouette, or Zero baseline.
    /// </summary>
    public static StreamgraphStack Compute(IReadOnlyList<double[]> layers, StreamOffset offset)
    {
        int m = layers.Count;
        int n = 0;
        for (int i = 0; i < m; i++)
        {
            if (layers[i].Length > n) n = layers[i].Length;
        }
        var lower = new double[m][];
        var upper = new double[m][];
        for (int i = 0; i < m; i++)
        {
            lower[i] = new double[n];
            upper[i] = new double[n];
        }
        if (m == 0 || n == 0)
        {
            return new StreamgraphStack(lower, upper, 0, 1, m, n);
        }

        var scaled = new double[m * n];
        var totals = new double[n];
        var order = new int[m];
        for (int i = 0; i < m; i++)
        {
            order[i] = i;
            var arr = layers[i];
            for (int x = 0; x < n; x++)
            {
                double v = x < arr.Length && double.IsFinite(arr[x]) && arr[x] > 0.0 ? arr[x] : 0.0;
                scaled[i * n + x] = v;
                totals[x] += v;
            }
        }

        var baseline = new double[n];
        StreamgraphMath.ComputeBaseline(offset, order, scaled, totals, baseline, n);

        double minY = double.PositiveInfinity;
        double maxY = double.NegativeInfinity;
        for (int x = 0; x < n; x++)
        {
            double acc = baseline[x];
            for (int i = 0; i < m; i++)
            {
                double v = scaled[i * n + x];
                lower[i][x] = acc;
                acc += v;
                upper[i][x] = acc;
                if (lower[i][x] < minY) minY = lower[i][x];
                if (upper[i][x] > maxY) maxY = upper[i][x];
            }
        }

        if (!double.IsFinite(minY) || !double.IsFinite(maxY) || Math.Abs(maxY - minY) < 1e-9)
        {
            minY = 0;
            maxY = 1;
        }
        return new StreamgraphStack(lower, upper, minY, maxY, m, n);
    }
}

/// <summary>
/// Arc's flowing streamgraph: layers stacked inside-out on a Byron &amp; Wattenberg wiggle, silhouette, or flat zero
/// baseline, resampled onto a shared 161-point monotone cubic grid so ranges of any length morph smoothly on springs,
/// hidden layers thin away while neighbors close over them, and hover/keyboard reading glides a crosshair and floating
/// readout card with layer spotlighting and inline direct labels — all rendered on <see cref="DrawingSurface"/> via
/// <see cref="DrawingSurfaceElement.InvalidatePaint"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class Streamgraph : Component
{
    private static readonly CultureInfo s_culture = global::AwA.Arc.ArcCulture.Get("en-US");
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private const double FadeInstantSec = 0.12; // ArcMotionPresets.Instant
    private const double FadeFastSec = 0.16;    // ArcMotionPresets.Fast

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _plotFocusRef = new();
    private readonly StreamgraphRenderer _renderer = new();

    // Discrete legend toggle revision (only bumped on explicit user legend click; never per-frame)
    private readonly State<int> _legendRevision = new(0);
    private readonly HashSet<string> _internalHidden = new(StringComparer.Ordinal);

    // Data & frame buffers (reused across frames for zero per-frame allocations)
    private string[] _keys = Array.Empty<string>();
    private StreamSeries[] _layers = Array.Empty<StreamSeries>();
    private double[][] _rawValues = Array.Empty<double[]>();
    private string[] _resolvedLabels = Array.Empty<string>();
    private int _pointCount;
    private int[] _stackOrder = Array.Empty<int>();

    private readonly StreamgraphMath.SpringArray _shapes = new();
    private readonly Dictionary<string, StreamgraphMath.ScalarSpring> _presence = new(StringComparer.Ordinal);
    private StreamgraphMath.ScalarSpring _grow = new(1.0);
    private StreamgraphMath.ScalarSpring _offsetMorph = new(1.0);
    private StreamgraphMath.ScalarSpring _crosshair = new(0.0);
    private StreamgraphMath.ScalarTween _shown = new(0.0);
    private StreamgraphMath.ScalarTween _isolate = new(0.0);
    private readonly StreamgraphMath.SpringArray _tooltipPos = new();
    private StreamgraphMath.ScalarTween _tooltipShown = new(0.0);

    private double[] _scaled = Array.Empty<double>();
    private double[] _lower = Array.Empty<double>();
    private double[] _upper = Array.Empty<double>();
    private double[] _currNormLower = Array.Empty<double>();
    private double[] _currNormUpper = Array.Empty<double>();
    private double[] _prevNormLower = Array.Empty<double>();
    private double[] _prevNormUpper = Array.Empty<double>();
    private readonly double[] _baseline = new double[StreamgraphMath.Samples];
    private readonly double[] _totals = new double[StreamgraphMath.Samples];
    private readonly double[] _centers = new double[StreamgraphMath.Samples];
    private readonly Point[] _topBuf = new Point[StreamgraphMath.Samples];
    private readonly Point[] _bottomBuf = new Point[StreamgraphMath.Samples];
    private StreamgraphRenderer.LayerVisual[] _layerVisuals = Array.Empty<StreamgraphRenderer.LayerVisual>();
    private readonly Dictionary<string, int> _labelSpots = new(StringComparer.Ordinal);
    private readonly List<int> _axisPicks = new();
    private readonly List<StreamgraphRenderer.TooltipRow> _tooltipRows = new();

    private double _lo;
    private double _span = 1.0;
    private bool _hasFrame;
    private bool _frameDirty = true;
    private double _surfaceWidth;
    private double _lastPicksWidth = -1.0;
    private string[]? _lastPicksLabels;
    private TextEngine? _lastTextEngine;

    // Reading & focus state (plain fields -> zero DOM rebuilds on hover/scrub/isolate!)
    private int? _activeIndex;
    private string? _hoverKey;
    private double? _hoverY;
    private string? _legendKey;
    private string? _lastActiveSeriesKey;
    private bool _wasActive;
    private bool _plotFocused;
    private bool _plotShowFocusRing;
    private bool _pointerCaptured;
    private long _capturedPointerId = -1;
    private string _announcement = string.Empty;
    private string _tooltipTitle = string.Empty;
    private Size _tooltipSize;
    private readonly double[] _tooltipTarget = new double[2];

    // Prop change tracking
    private bool _initialized;
    private StreamOffset _lastOffset = StreamOffset.Wiggle;
    private bool _lastShowDirectLabels = true;
    private ArcDesignTokens? _lastTokens;
    private int _paintVersion;
    private int _buildCount;

    // UIClock animation driver
    private IDisposable? _loopTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private Action<DrawingSurfacePaintContext>? _drawDelegate;
    private Action<Rect, float>? _boxChangedDelegate;

    public Streamgraph()
    {
        _tooltipPos.Jump(_tooltipTarget);
    }

    /// <summary>Optional heading displayed above the legend and plot.</summary>
    public string? Title { get; set; }

    /// <summary>Optional subtitle displayed under <see cref="Title"/>.</summary>
    public string? Description { get; set; }

    /// <summary>Accessible name for the streamgraph (defaults to <see cref="Title"/> or "Streamgraph").</summary>
    public string? Label { get; set; }

    /// <summary>Optional measurement unit appended to tooltip values and screen-reader announcements (e.g. "tickets").</summary>
    public string? Unit { get; set; }

    /// <summary>Optional category axis name (e.g. "Week").</summary>
    public string? CategoryLabel { get; set; }

    /// <summary>Layered numeric series stacked along the horizontal axis.</summary>
    public IReadOnlyList<StreamSeries> Series { get; set; } = Array.Empty<StreamSeries>();

    /// <summary>Category / time period labels corresponding to each index in <see cref="Series"/>.</summary>
    public IReadOnlyList<string>? Labels { get; set; }

    /// <summary>Baseline stacking algorithm: <see cref="StreamOffset.Wiggle"/>, <see cref="StreamOffset.Silhouette"/>, or <see cref="StreamOffset.Zero"/>.</summary>
    public StreamOffset Offset { get; set; } = StreamOffset.Wiggle;

    /// <summary>Shows interactive layer toggle pills above the plot (default true).</summary>
    public bool ShowLegend { get; set; } = true;

    /// <summary>Names each layer directly on its thickest stretch with a surface halo (default true).</summary>
    public bool ShowDirectLabels { get; set; } = true;

    /// <summary>Shows category / time axis labels beneath the plot when <see cref="Labels"/> are provided (default true).</summary>
    public bool ShowXAxis { get; set; } = true;

    /// <summary>Optional fixed width in logical pixels; leave 0 (default) for responsive full container width.</summary>
    public float Width { get; set; }

    private float _height = 260f;

    /// <summary>Height of the stream plot area in logical pixels (default 260, matching official Arc).</summary>
    public float Height { get => _height; set => _height = value; }

    /// <summary>Alias for <see cref="Height"/> matching official Arc's <c>PlotHeight</c>.</summary>
    public float PlotHeight { get => _height; set => _height = value; }

    /// <summary>Message shown when the chart has no data (default "No data").</summary>
    public string EmptyLabel { get; set; } = "No data";

    /// <summary>
    /// Controls whether the outer panel frame (border + padding + resting shadow) is rendered.
    /// Defaults to null: wraps automatically when <see cref="Title"/> or <see cref="Description"/> is set,
    /// otherwise renders frameless on <c>bg-surface</c> like official Arc.
    /// </summary>
    public bool? ShowFrame { get; set; }

    /// <summary>Optional controlled list of hidden series keys.</summary>
    public IReadOnlyList<string>? HiddenSeries { get; set; }

    /// <summary>When true, swells the stream out of a center hairline on mount using <see cref="StreamgraphMath.SwellSpring"/>.</summary>
    public bool AnimateReveal { get; set; }

    /// <summary>Optional custom numeric formatter for tooltip values and announcements.</summary>
    public Func<double, string>? FormatValue { get; set; }

    /// <summary>Invoked when a legend pill shows or hides a layer.</summary>
    public Action<IReadOnlyList<string>>? OnHiddenSeriesChanged { get; set; }

    /// <summary>Invoked when the active time index or isolated layer key changes.</summary>
    public Action<int?, string?>? OnActiveIndexChanged { get; set; }

    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    /// <summary>Currently active category index (pointer or keyboard), or null.</summary>
    public int? ActiveIndex => _activeIndex;

    /// <summary>Currently isolated series key (pointer, keyboard, or legend hover preview), or null.</summary>
    public string? ActiveSeriesKey => ResolveActiveSeriesKey(_hoverKey ?? _legendKey);

    /// <summary>Live screen-reader summary of the active slice.</summary>
    public string Announcement => _announcement;

    /// <summary>True while any spring or fade animation is actively advancing.</summary>
    public bool IsMotionRunning => _loopTimer is not null;

    internal double GrowValue => _grow.Value;
    internal double IsolateValue => _isolate.Value;
    internal double CrosshairX => _crosshair.Value;
    internal double CrosshairShown => _shown.Value;
    internal double TooltipOpacity => _tooltipShown.Value;
    internal double OffsetMorphProgress => _offsetMorph.Value;
    internal int BuildCount => _buildCount;
    internal double PresenceOf(string key) => _presence.TryGetValue(key, out var p) ? p.Value : 1.0;

    /// <summary>Plays the official 0.9 s hairline-center swell reveal animation.</summary>
    public void PlayReveal()
    {
        if (CanAnimate)
        {
            _grow.Jump(0.0);
            _grow.AnimateTo(1.0, StreamgraphMath.SwellSpring, allowMotion: true);
            _frameDirty = true;
            KickMotion();
            InvalidateSurfacePaint();
        }
        else
        {
            _grow.Jump(1.0);
            _frameDirty = true;
            InvalidateSurfacePaint();
        }
    }

    /// <summary>Toggles visibility of a series layer by key with smooth presence spring animation.</summary>
    public void ToggleSeries(string key)
    {
        if (string.IsNullOrEmpty(key)) return;
        bool wasHidden = IsSeriesHidden(key);
        if (HiddenSeries is null)
        {
            if (wasHidden) _internalHidden.Remove(key);
            else _internalHidden.Add(key);
        }

        var nextHidden = new List<string>();
        for (int i = 0; i < _layers.Length; i++)
        {
            string k = _layers[i].Key;
            bool isH = string.Equals(k, key, StringComparison.Ordinal) ? !wasHidden : IsSeriesHidden(k);
            if (isH) nextHidden.Add(k);
        }

        SyncPresenceTargets(animate: true, toggledKey: key, toggledHidden: !wasHidden);
        if (string.Equals(_hoverKey, key, StringComparison.Ordinal) && !wasHidden)
        {
            _hoverKey = null;
        }
        if (string.Equals(_legendKey, key, StringComparison.Ordinal) && !wasHidden)
        {
            _legendKey = null;
        }

        UpdateIsolation(animate: true);
        RebuildTooltipContent();
        PlaceTooltip(forceJump: false);
        OnHiddenSeriesChanged?.Invoke(nextHidden.AsReadOnly());

        // Single discrete UI state update so legend aria-pressed & strikethrough reflect the click
        _legendRevision.Value = _legendRevision.Peek() + 1;
        KickMotion();
        InvalidateSurfacePaint();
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
            _paintVersion++;
        }

        float plotH = MathF.Max(110f, float.IsFinite(Height) ? Height : 260f);
        bool hasExplicitWidth = float.IsFinite(Width) && Width > 0f;
        float explicitWidth = hasExplicitWidth ? MathF.Max(180f, Width) : 0f;

        SyncDataFromProps(tokens);
        SyncHiddenFromProps();

        if (!_initialized)
        {
            _initialized = true;
            _lastOffset = Offset;
            _lastShowDirectLabels = ShowDirectLabels;
            if (AnimateReveal && CanAnimate)
            {
                _grow.Jump(0.0);
                _grow.AnimateTo(1.0, StreamgraphMath.SwellSpring, allowMotion: true);
                KickMotion();
            }
            else
            {
                _grow.Jump(1.0);
            }
        }
        else
        {
            if (_lastOffset != Offset)
            {
                BeginOffsetMorph(Offset);
                _lastOffset = Offset;
            }
            if (_lastShowDirectLabels != ShowDirectLabels)
            {
                _lastShowDirectLabels = ShowDirectLabels;
                _frameDirty = true;
                _paintVersion++;
            }
        }

        bool showAxis = ShowXAxis && _resolvedLabels.Length > 0;
        float totalSurfaceHeight = plotH + (showAxis ? (float)StreamgraphMath.AxisRowHeight : 0f);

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
        surface.Attributes["data-slot"] = "arc-streamgraph-surface";

        string chartName = !string.IsNullOrEmpty(Label) ? Label! : (!string.IsNullOrEmpty(Title) ? Title! : "Streamgraph");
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
        plotHost.Attributes["aria-label"] = $"{chartName}. Use left and right arrows to move through time, up and down to change layer.";
        plotHost.Attributes["data-slot"] = "arc-streamgraph-plot";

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
        if (ShowLegend && _layers.Length > 0)
        {
            children.Add(BuildLegend(tokens));
        }

        children.Add(plotHost);

        bool useFrame = ShowFrame ?? (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description));
        string baseClasses = useFrame
            ? (hasExplicitWidth
                ? "inline-flex flex-col rounded-panel border border-border bg-surface p-5 shadow-resting"
                : "flex w-full flex-col rounded-panel border border-border bg-surface p-5 shadow-resting")
            : (hasExplicitWidth
                ? "inline-flex flex-col bg-surface"
                : "flex w-full flex-col bg-surface");

        var root = ArcParts.Style(
            new Div { Ref = _rootRef, Children = children },
            "arc-streamgraph",
            baseClasses,
            Class,
            Rest);
        root.Attributes["data-offset"] = Offset.ToString().ToLowerInvariant();
        if (hasExplicitWidth && root.Style.IsEmpty)
        {
            root.Style = FormattableString.Invariant($"width: {explicitWidth + (useFrame ? 40f : 0f):0.##}px;");
        }
        return root;
    }

    private Node BuildLegend(ArcDesignTokens tokens)
    {
        var items = new NodeList(_layers.Length);
        for (int i = 0; i < _layers.Length; i++)
        {
            var s = _layers[i];
            string key = s.Key;
            bool isHidden = IsSeriesHidden(key);
            Color seriesColor = ResolveSeriesColor(s, i, tokens);
            Color swatchColor = isHidden ? Oklch.WithAlpha(seriesColor, 0.35) : seriesColor;
            string swatchTransform = isHidden ? "transform: scale(0.6);" : "transform: scale(1);";

            var swatch = new Div
            {
                Class = "size-2.5 rounded-[3px] shrink-0 transition-transform",
                Style = $"background-color: {Oklch.ToCssHex(swatchColor)}; {swatchTransform}",
            };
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
            pill.Attributes["data-slot"] = "arc-streamgraph-legend-item";
            pill.Attributes["data-series-key"] = key;
            items.Add(pill);
        }

        var legend = new Div
        {
            Class = "flex flex-wrap items-center gap-x-1 gap-y-0.5 mb-4 -mx-2",
            Children = items,
        };
        legend.Attributes["data-slot"] = "arc-streamgraph-legend";
        return legend;
    }

    #region Data & Morphing

    private void SyncDataFromProps(ArcDesignTokens tokens)
    {
        var inputSeries = Series ?? Array.Empty<StreamSeries>();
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

        // Check if values/keys/labels actually changed
        bool changed = count != _layers.Length || maxPoints != _pointCount;
        if (!changed)
        {
            for (int i = 0; i < count; i++)
            {
                var incoming = inputSeries[i];
                var existing = _layers[i];
                if (!string.Equals(incoming.Key, existing.Key, StringComparison.Ordinal)
                    || !string.Equals(incoming.Name, existing.Name, StringComparison.Ordinal)
                    || incoming.Color != existing.Color)
                {
                    changed = true;
                    break;
                }
                var vals = incoming.Values;
                var prevArr = _rawValues[i];
                if ((vals?.Count ?? 0) != prevArr.Length)
                {
                    changed = true;
                    break;
                }
                if (vals is not null)
                {
                    for (int k = 0; k < vals.Count; k++)
                    {
                        double v = double.IsFinite(vals[k]) && vals[k] > 0.0 ? vals[k] : 0.0;
                        if (Math.Abs(v - prevArr[k]) > 1e-12)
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
            return;
        }

        if (_layers.Length > 0)
        {
            ClearReading(animate: false);
        }

        var keys = new string[count];
        var layersCopy = new StreamSeries[count];
        var rawCopy = new double[count][];
        var targets = new double[count * StreamgraphMath.Samples];

        for (int s = 0; s < count; s++)
        {
            var src = inputSeries[s];
            string key = string.IsNullOrEmpty(src.Key) ? $"series{s + 1}" : src.Key;
            keys[s] = key;
            layersCopy[s] = src with { Key = key };

            int len = src.Values?.Count ?? 0;
            var padded = new double[maxPoints];
            for (int k = 0; k < len && k < maxPoints; k++)
            {
                double v = src.Values![k];
                padded[k] = double.IsFinite(v) && v > 0.0 ? v : 0.0;
            }
            rawCopy[s] = padded;

            StreamgraphMath.ResampleInto(padded, targets.AsSpan(s * StreamgraphMath.Samples, StreamgraphMath.Samples));
            if (!_presence.ContainsKey(key))
            {
                _presence[key] = new StreamgraphMath.ScalarSpring(IsSeriesHidden(key) ? 0.0 : 1.0);
            }
        }

        var labelsArr = new string[maxPoints];
        for (int i = 0; i < maxPoints; i++)
        {
            labelsArr[i] = inputLabels is not null && i < inputLabels.Count && !string.IsNullOrEmpty(inputLabels[i])
                ? inputLabels[i]
                : (i + 1).ToString(s_culture);
        }

        var oldKeys = _keys;
        bool animate = CanAnimate && oldKeys.Length > 0;
        _shapes.Reshape(count * StreamgraphMath.Samples, (oldValues, oldVelocities, values, velocities) =>
        {
            for (int s = 0; s < count; s++)
            {
                int from = Array.IndexOf(oldKeys, keys[s]);
                for (int j = 0; j < StreamgraphMath.Samples; j++)
                {
                    int dst = s * StreamgraphMath.Samples + j;
                    if (from >= 0 && animate && (from * StreamgraphMath.Samples + j) < oldValues.Length)
                    {
                        values[dst] = oldValues[from * StreamgraphMath.Samples + j];
                        velocities[dst] = oldVelocities[from * StreamgraphMath.Samples + j];
                    }
                    else
                    {
                        values[dst] = targets[dst];
                        velocities[dst] = 0.0;
                    }
                }
            }
        });

        if (animate)
        {
            _shapes.AnimateTo(targets, StreamgraphMath.SettleSpring, allowMotion: true);
        }
        else
        {
            _shapes.Jump(targets);
        }

        _keys = keys;
        _layers = layersCopy;
        _rawValues = rawCopy;
        _resolvedLabels = labelsArr;
        _pointCount = maxPoints;
        _stackOrder = StreamgraphMath.StackOrder(count, Offset);

        int gridLen = count * StreamgraphMath.Samples;
        _scaled = new double[gridLen];
        _lower = new double[gridLen];
        _upper = new double[gridLen];
        _currNormLower = new double[gridLen];
        _currNormUpper = new double[gridLen];
        _prevNormLower = new double[gridLen];
        _prevNormUpper = new double[gridLen];
        _layerVisuals = new StreamgraphRenderer.LayerVisual[count];
        _hasFrame = false;
        _offsetMorph.Jump(1.0);
        _frameDirty = true;
        _lastPicksLabels = null;
        _paintVersion++;

        RebuildTooltipContent();
        if (animate)
        {
            KickMotion();
        }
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
                    anyMoved |= p.AnimateTo(target, StreamgraphMath.SettleSpring, CanAnimate);
                    _presence[key] = p;
                    _frameDirty = true;
                }
            }
            else
            {
                _presence[key] = new StreamgraphMath.ScalarSpring(target);
            }
        }
        if (anyMoved)
        {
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
                spring = new StreamgraphMath.ScalarSpring(target);
            }
            else
            {
                spring.AnimateTo(target, StreamgraphMath.SettleSpring, animate && CanAnimate);
            }
            _presence[key] = spring;
        }
        _frameDirty = true;
    }

    private void BeginOffsetMorph(StreamOffset nextOffset)
    {
        int count = _keys.Length;
        if (_hasFrame && CanAnimate && count > 0 && _currNormLower.Length == count * StreamgraphMath.Samples)
        {
            Array.Copy(_currNormLower, _prevNormLower, _currNormLower.Length);
            Array.Copy(_currNormUpper, _prevNormUpper, _currNormUpper.Length);
            _offsetMorph.Jump(0.0);
            _offsetMorph.AnimateTo(1.0, StreamgraphMath.SettleSpring, allowMotion: true);
            KickMotion();
        }
        else
        {
            _offsetMorph.Jump(1.0);
        }

        _stackOrder = StreamgraphMath.StackOrder(count, nextOffset);
        _frameDirty = true;
        _paintVersion++;
        RebuildTooltipContent();
        InvalidateSurfacePaint();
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

    private int VisibleLayerCount()
    {
        int count = 0;
        for (int i = 0; i < _keys.Length; i++)
        {
            if (!IsSeriesHidden(_keys[i])) count++;
        }
        return count;
    }

    private Color ResolveSeriesColor(StreamSeries s, int order, ArcDesignTokens tokens)
        => s.Color ?? StreamgraphMath.SeriesColor(order, tokens);

    private string FormatValueWithUnit(double value)
    {
        string formatted = FormatValue is not null
            ? (FormatValue(value) ?? string.Empty)
            : value.ToString("0.##", s_culture);
        return string.IsNullOrEmpty(Unit) ? formatted : $"{formatted} {Unit}";
    }

    #endregion

    #region Frame Computation & Rendering

    private void OnSurfaceBoxChanged(Rect box, float scale)
    {
        if (box.Width > 1f)
        {
            _surfaceWidth = box.Width;
            _frameDirty = true;
            PlaceTooltip(forceJump: !_wasActive);
            InvalidateSurfacePaint();
        }
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.Tokens;
        var box = ctx.ContentBox;
        if (box.Width <= 2f || box.Height <= 2f)
        {
            return;
        }

        _lastTextEngine = ctx.TextEngine;
        double width = box.Width;
        double plotH = Math.Max(110.0, float.IsFinite(Height) ? Height : 260.0);
        bool widthChanged = Math.Abs(_surfaceWidth - width) > 0.5;
        _surfaceWidth = width;

        if (_frameDirty || widthChanged)
        {
            ComputeFrame(width, plotH, tokens, ctx.TextEngine);
        }

        // Update category axis picks when width or labels change
        if (ShowXAxis && _resolvedLabels.Length > 0
            && (!ReferenceEquals(_lastPicksLabels, _resolvedLabels) || Math.Abs(_lastPicksWidth - width) > 0.5))
        {
            StreamgraphMath.PickCategoryAxisLabels(_resolvedLabels, width, StreamgraphMath.AxisLabelSpacing, _axisPicks);
            _lastPicksLabels = _resolvedLabels;
            _lastPicksWidth = width;
        }

        // Ensure tooltip size is measured with the real TextEngine if active
        if (_tooltipShown.Value > 0.001 && _tooltipRows.Count > 0)
        {
            var measured = _renderer.MeasureTooltip(ctx.TextEngine, tokens, _tooltipTitle, _tooltipRows, width);
            if (MathF.Abs(measured.Width - _tooltipSize.Width) > 0.5f || MathF.Abs(measured.Height - _tooltipSize.Height) > 0.5f)
            {
                _tooltipSize = measured;
                PlaceTooltip(forceJump: !_wasActive);
            }
        }

        bool hasData = _pointCount > 0 && _layers.Length > 0;
        int visibleCount = VisibleLayerCount();
        string emptyMsg = !hasData ? EmptyLabel : "Choose a layer to show";

        var paintState = new StreamgraphRenderer.PaintState
        {
            Tokens = tokens,
            PlotHeight = plotH,
            HasData = hasData,
            VisibleLayerCount = visibleCount,
            EmptyMessage = emptyMsg,
            Layers = _layerVisuals,
            ActiveSeriesKey = ActiveSeriesKey,
            Isolate = _isolate.Value,
            CrosshairX = _crosshair.Value,
            CrosshairShown = _shown.Value,
            ShowDirectLabels = ShowDirectLabels,
            ShowXAxis = ShowXAxis,
            Labels = _resolvedLabels,
            AxisPicks = _axisPicks,
            ShowFocusRing = _plotFocused && _plotShowFocusRing,
            TooltipOpacity = _tooltipShown.Value,
            TooltipOrigin = new Point((float)_tooltipPos[0], (float)_tooltipPos[1]),
            TooltipSize = _tooltipSize,
            TooltipTitle = _tooltipTitle,
            TooltipRows = _tooltipRows,
        };

        _renderer.Render(ctx.DrawingContext, ctx.TextEngine, box, in paintState);
    }

    private void ComputeFrame(double width, double plotH, ArcDesignTokens tokens, TextEngine? textEngine)
    {
        _frameDirty = false;
        int count = _keys.Length;
        if (count == 0 || _shapes.Length < count * StreamgraphMath.Samples)
        {
            return;
        }

        var shapes = _shapes.Values;
        for (int s = 0; s < count; s++)
        {
            double p = PresenceOf(_keys[s]);
            int offset = s * StreamgraphMath.Samples;
            for (int j = 0; j < StreamgraphMath.Samples; j++)
            {
                _scaled[offset + j] = Math.Max(0.0, shapes[offset + j]) * p;
            }
        }

        Array.Clear(_totals, 0, _totals.Length);
        for (int j = 0; j < StreamgraphMath.Samples; j++)
        {
            double sum = 0.0;
            for (int s = 0; s < count; s++)
            {
                sum += _scaled[s * StreamgraphMath.Samples + j];
            }
            _totals[j] = sum;
        }

        StreamgraphMath.ComputeBaseline(Offset, _stackOrder, _scaled, _totals, _baseline, StreamgraphMath.Samples);

        double lo = double.PositiveInfinity;
        double hi = double.NegativeInfinity;
        for (int j = 0; j < StreamgraphMath.Samples; j++)
        {
            double running = _baseline[j];
            if (running < lo) lo = running;
            for (int k = 0; k < _stackOrder.Length; k++)
            {
                int s = _stackOrder[k];
                int idx = s * StreamgraphMath.Samples + j;
                _lower[idx] = running;
                running += _scaled[idx];
                _upper[idx] = running;
            }
            if (running > hi) hi = running;
            _centers[j] = (_baseline[j] + running) * 0.5;
        }

        if (!double.IsFinite(lo) || !double.IsFinite(hi) || hi - lo < 1e-9)
        {
            lo = -1.0;
            hi = 1.0;
        }
        _lo = lo;
        _span = hi - lo;

        double grow = Math.Clamp(_grow.Value, 0.0, 1.0);
        double morph = _offsetMorph.Value;
        bool blendingOffset = _hasFrame && Math.Abs(morph - 1.0) > 1e-4 && _prevNormLower.Length == count * StreamgraphMath.Samples;
        double usableH = Math.Max(1.0, plotH - StreamgraphMath.PlotPad * 2.0);
        float sizeXS = (float)(tokens.TypeXS > 0 ? tokens.TypeXS : 12.0);

        for (int s = 0; s < count; s++)
        {
            int row = s * StreamgraphMath.Samples;
            for (int j = 0; j < StreamgraphMath.Samples; j++)
            {
                int idx = row + j;
                double c = _centers[j];
                double upVal = c + (_upper[idx] - c) * grow;
                double loVal = c + (_lower[idx] - c) * grow;
                double normUp = (upVal - _lo) / _span;
                double normLo = (loVal - _lo) / _span;

                if (blendingOffset)
                {
                    normUp = _prevNormUpper[idx] + (normUp - _prevNormUpper[idx]) * morph;
                    normLo = _prevNormLower[idx] + (normLo - _prevNormLower[idx]) * morph;
                }

                _currNormUpper[idx] = normUp;
                _currNormLower[idx] = normLo;

                float x = (float)((double)j / (StreamgraphMath.Samples - 1) * width);
                float yTop = (float)(StreamgraphMath.PlotPad + (1.0 - normUp) * usableH);
                float yBot = (float)(StreamgraphMath.PlotPad + (1.0 - normLo) * usableH);
                _topBuf[j] = new Point(x, yTop);
                _bottomBuf[j] = new Point(x, yBot);
            }

            VectorPath? path = StreamgraphRenderer.BuildBandPath(_topBuf, _bottomBuf);

            // Place inline direct label at thickest interior stretch with 80% hysteresis
            bool hasLabel = false;
            double labelX = 0.0;
            double labelY = 0.0;
            double labelOp = 0.0;
            if (ShowDirectLabels)
            {
                int best = 4;
                double bestThick = NormThickness(s, best);
                for (int j = 5; j < StreamgraphMath.Samples - 4; j++)
                {
                    double th = NormThickness(s, j);
                    if (th > bestThick)
                    {
                        bestThick = th;
                        best = j;
                    }
                }

                string key = _keys[s];
                int j0 = _labelSpots.TryGetValue(key, out int held)
                    && held >= 4 && held < StreamgraphMath.Samples - 4
                    && NormThickness(s, held) >= bestThick * 0.8
                    ? held
                    : best;
                _labelSpots[key] = j0;

                double thickPx = NormThickness(s, j0) * usableH;
                double textWidth = textEngine is not null
                    ? _renderer.GetLayout(textEngine, _layers[s].Name, sizeXS, medium: true).Width
                    : _layers[s].Name.Length * 6.5;

                double margin = textWidth * 0.5 + 6.0;
                labelX = Math.Clamp((double)j0 / (StreamgraphMath.Samples - 1) * width, margin, Math.Max(margin, width - margin));
                double midNorm = (_currNormUpper[row + j0] + _currNormLower[row + j0]) * 0.5;
                labelY = StreamgraphMath.PlotPad + (1.0 - midNorm) * usableH;
                bool fits = thickPx >= StreamgraphMath.MinDirectLabelThickness && (textWidth + 16.0) < width;
                hasLabel = fits;
                labelOp = fits ? 1.0 : 0.0;
            }

            _layerVisuals[s] = new StreamgraphRenderer.LayerVisual
            {
                Key = _keys[s],
                Name = _layers[s].Name,
                BaseColor = ResolveSeriesColor(_layers[s], s, tokens),
                Presence = PresenceOf(_keys[s]),
                Path = path,
                HasDirectLabel = hasLabel,
                LabelX = labelX,
                LabelY = labelY,
                LabelOpacity = labelOp,
            };
        }

        _hasFrame = true;
    }

    private double NormThickness(int s, int j)
    {
        int idx = s * StreamgraphMath.Samples + j;
        return Math.Max(0.0, _currNormUpper[idx] - _currNormLower[idx]);
    }

    #endregion

    #region Reading, Spotlight & Tooltip

    private string? ResolveActiveSeriesKey(string? wanted)
    {
        if (string.IsNullOrEmpty(wanted) || IsSeriesHidden(wanted))
        {
            return null;
        }
        return Array.IndexOf(_keys, wanted) >= 0 ? wanted : null;
    }

    private void OnLegendPreview(string key, bool on)
    {
        _legendKey = on ? key : (string.Equals(_legendKey, key, StringComparison.Ordinal) ? null : _legendKey);
        UpdateIsolation(animate: true);
        InvalidateSurfacePaint();
    }

    private void UpdateIsolation(bool animate)
    {
        string? active = ActiveSeriesKey;
        bool moved = _isolate.AnimateTo(active is null ? 0.0 : 1.0, FadeFastSec, animate && CanAnimate);
        if (!string.Equals(active, _lastActiveSeriesKey, StringComparison.Ordinal))
        {
            _lastActiveSeriesKey = active;
            RebuildTooltipContent();
            UpdateAnnouncement();
            OnActiveIndexChanged?.Invoke(_activeIndex, active);
        }
        if (moved) KickMotion();
        InvalidateSurfacePaint();
    }

    private void SetActiveIndex(int? next)
    {
        if (_activeIndex == next)
        {
            return;
        }
        _activeIndex = next;
        bool animate = CanAnimate;
        if (next is not null)
        {
            _shown.AnimateTo(1.0, FadeInstantSec, animate);
            _tooltipShown.AnimateTo(1.0, FadeFastSec, animate);
        }
        else
        {
            _wasActive = false;
            _shown.AnimateTo(0.0, FadeInstantSec, animate);
            _tooltipShown.AnimateTo(0.0, FadeFastSec, animate);
        }
        RebuildTooltipContent();
        UpdateAnnouncement();
        OnActiveIndexChanged?.Invoke(_activeIndex, ActiveSeriesKey);
        KickMotion();
        InvalidateSurfacePaint();
    }

    private void ClearReading(bool animate = true)
    {
        _hoverKey = null;
        _hoverY = null;
        SetActiveIndex(null);
        UpdateIsolation(animate);
    }

    private void RebuildTooltipContent()
    {
        _tooltipRows.Clear();
        if (_pointCount == 0 || _layers.Length == 0)
        {
            _tooltipTitle = string.Empty;
            return;
        }

        int index = _activeIndex is { } idx && idx >= 0 && idx < _pointCount ? idx : _pointCount - 1;
        _tooltipTitle = index < _resolvedLabels.Length ? _resolvedLabels[index] : (index + 1).ToString(s_culture);

        var tokens = ArcThemeManager.Tokens;
        string? active = ActiveSeriesKey;

        // Top-to-bottom in stack order (matching TKCode.Arc Streamgraph.RebuildTooltip)
        for (int k = _stackOrder.Length - 1; k >= 0; k--)
        {
            int s = _stackOrder[k];
            if (s < 0 || s >= _layers.Length) continue;
            var series = _layers[s];
            if (IsSeriesHidden(series.Key)) continue;

            double val = index < _rawValues[s].Length ? _rawValues[s][index] : 0.0;
            double emphasis = active is null ? 0.0 : (string.Equals(active, series.Key, StringComparison.Ordinal) ? 1.0 : -1.0);
            _tooltipRows.Add(new StreamgraphRenderer.TooltipRow
            {
                Swatch = ResolveSeriesColor(series, s, tokens),
                Name = series.Name,
                Value = FormatValueWithUnit(val),
                Emphasis = emphasis,
            });
        }

        if (_lastTextEngine is not null && _surfaceWidth > 2.0)
        {
            _tooltipSize = _renderer.MeasureTooltip(_lastTextEngine, tokens, _tooltipTitle, _tooltipRows, _surfaceWidth);
        }
        else
        {
            _tooltipSize = new Size(176f, MathF.Max(48f, 20f + 22f + _tooltipRows.Count * 22f));
        }
    }

    private void PlaceTooltip(bool forceJump)
    {
        if (_activeIndex is not { } index || index < 0 || index >= _pointCount || _surfaceWidth <= 2.0)
        {
            return;
        }

        double width = _surfaceWidth;
        double plotH = Math.Max(110.0, float.IsFinite(Height) ? Height : 260.0);
        int last = _pointCount - 1;
        double x = last > 0 ? (double)index / last * width : width * 0.5;
        double? y = _hoverY;

        if (y is null && ActiveSeriesKey is { } key)
        {
            int s = Array.IndexOf(_keys, key);
            if (s >= 0 && _hasFrame)
            {
                int j = Math.Clamp((int)Math.Round((x / width) * (StreamgraphMath.Samples - 1)), 0, StreamgraphMath.Samples - 1);
                int idx = s * StreamgraphMath.Samples + j;
                double midNorm = (_currNormUpper[idx] + _currNormLower[idx]) * 0.5;
                double usableH = Math.Max(1.0, plotH - StreamgraphMath.PlotPad * 2.0);
                y = StreamgraphMath.PlotPad + (1.0 - midNorm) * usableH;
            }
        }

        var target = StreamgraphMath.PlaceTooltipBeside(
            _tooltipSize,
            x,
            y ?? (plotH * 0.5),
            new Rect(0f, 0f, (float)width, (float)plotH),
            StreamgraphMath.TipGap);

        bool instant = forceJump || !_wasActive || !CanAnimate;
        if (instant)
        {
            _crosshair.Jump(x);
            _tooltipTarget[0] = target.X;
            _tooltipTarget[1] = target.Y;
            _tooltipPos.Jump(_tooltipTarget);
        }
        else
        {
            _crosshair.AnimateTo(x, StreamgraphMath.FollowSpring, allowMotion: true, minRestDelta: 0.1);
            if (Math.Abs(_tooltipTarget[0] - target.X) >= 0.05 || Math.Abs(_tooltipTarget[1] - target.Y) >= 0.05)
            {
                _tooltipTarget[0] = target.X;
                _tooltipTarget[1] = target.Y;
                _tooltipPos.AnimateTo(_tooltipTarget, StreamgraphMath.FollowSpring, allowMotion: true);
            }
            KickMotion();
        }
        _wasActive = true;
    }

    private void ReadAtPoint(Point localPoint)
    {
        if (_pointCount == 0 || _layers.Length == 0 || _surfaceWidth <= 2.0)
        {
            return;
        }

        double width = _surfaceWidth;
        double plotH = Math.Max(110.0, float.IsFinite(Height) ? Height : 260.0);
        if (_frameDirty || !_hasFrame)
        {
            ComputeFrame(width, plotH, ArcThemeManager.Tokens, _lastTextEngine);
        }

        double share = Math.Clamp(localPoint.X / width, 0.0, 1.0);
        int last = _pointCount - 1;
        int index = last > 0 ? (int)Math.Round(share * last) : 0;
        int j = Math.Clamp((int)Math.Round(share * (StreamgraphMath.Samples - 1)), 0, StreamgraphMath.Samples - 1);

        double usableH = Math.Max(1.0, plotH - StreamgraphMath.PlotPad * 2.0);
        string? hitKey = null;
        for (int s = 0; s < _keys.Length; s++)
        {
            if (IsSeriesHidden(_keys[s])) continue;
            int idx = s * StreamgraphMath.Samples + j;
            double topY = StreamgraphMath.PlotPad + (1.0 - _currNormUpper[idx]) * usableH;
            double botY = StreamgraphMath.PlotPad + (1.0 - _currNormLower[idx]) * usableH;
            if (localPoint.Y >= topY - 1.0 && localPoint.Y <= botY + 1.0)
            {
                hitKey = _keys[s];
            }
        }

        _hoverKey = hitKey;
        _hoverY = localPoint.Y;
        if (_activeIndex != index)
        {
            SetActiveIndex(index);
        }
        UpdateIsolation(animate: true);
        PlaceTooltip(forceJump: false);
        InvalidateSurfacePaint();
    }

    private void UpdateAnnouncement()
    {
        if (_activeIndex is not { } index || index < 0 || index >= _pointCount)
        {
            _announcement = string.Empty;
            return;
        }
        string label = index < _resolvedLabels.Length ? _resolvedLabels[index] : (index + 1).ToString(s_culture);
        var sb = new StringBuilder(label).Append(". ");
        if (ActiveSeriesKey is { } activeKey)
        {
            int s = Array.IndexOf(_keys, activeKey);
            if (s >= 0 && index < _rawValues[s].Length)
            {
                sb.Append(_layers[s].Name).Append(' ').Append(FormatValueWithUnit(_rawValues[s][index])).Append(", ");
            }
        }
        double total = 0.0;
        int visible = 0;
        for (int s = 0; s < _layers.Length; s++)
        {
            if (IsSeriesHidden(_keys[s])) continue;
            visible++;
            if (index < _rawValues[s].Length) total += _rawValues[s][index];
        }
        sb.Append(visible).Append(" layers, ").Append(FormatValueWithUnit(total)).Append(" in total");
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

    private void OnSurfacePointerMove(PointerEvent e)
    {
        if (!TryGetLocalPoint(e, out var pt)) return;
        double plotH = Math.Max(110.0, float.IsFinite(Height) ? Height : 260.0);
        bool isMouse = e.PointerType == PointerType.Mouse;
        if (isMouse || _pointerCaptured || (e.Buttons & PointerButtons.Left) != 0)
        {
            if (isMouse && !_pointerCaptured && pt.Y > plotH)
            {
                ClearReading();
                return;
            }
            ReadAtPoint(pt);
        }
    }

    private void OnSurfacePointerDown(PointerEvent e)
    {
        if (!TryGetLocalPoint(e, out var pt)) return;
        if (_surfaceRef.Current is { } el)
        {
            el.SetPointerCapture(e.PointerId);
            _pointerCaptured = true;
            _capturedPointerId = e.PointerId;
        }
        ReadAtPoint(pt);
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
                ClearReading();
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
            ClearReading();
        }
    }

    private void OnSurfacePointerLeave(PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse && !_pointerCaptured)
        {
            ClearReading();
        }
    }

    private void OnPlotFocusChanged(bool focused)
    {
        _plotFocused = focused;
        _plotShowFocusRing = focused;
        if (!focused)
        {
            ClearReading();
        }
        else if (_pointCount > 0 && _activeIndex is null)
        {
            _hoverKey = null;
            _hoverY = null;
            SetActiveIndex(_pointCount - 1);
            PlaceTooltip(forceJump: true);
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
                ClearReading();
            }
            return;
        }

        int last = _pointCount - 1;
        var visible = new List<string>(_keys.Length);
        for (int k = 0; k < _stackOrder.Length; k++)
        {
            string key = _keys[_stackOrder[k]];
            if (!IsSeriesHidden(key)) visible.Add(key);
        }

        string? active = ActiveSeriesKey;
        int at = active is null ? -1 : visible.IndexOf(active);
        int from = _activeIndex ?? last;
        int? nextIndex = null;
        string? nextKey = active;
        int pageStep = Math.Max(1, (int)Math.Round(_pointCount / 6.0));

        switch (e.Key)
        {
            case "ArrowLeft":
                nextIndex = Math.Clamp(from - 1, 0, last);
                break;
            case "ArrowRight":
                nextIndex = Math.Clamp(_activeIndex is null ? last : from + 1, 0, last);
                break;
            case "PageDown":
                nextIndex = Math.Clamp(from - pageStep, 0, last);
                break;
            case "PageUp":
                nextIndex = Math.Clamp(from + pageStep, 0, last);
                break;
            case "Home":
                nextIndex = 0;
                break;
            case "End":
                nextIndex = last;
                break;
            case "ArrowUp" when visible.Count > 0:
                nextIndex = from;
                nextKey = visible[at < 0 ? visible.Count - 1 : Math.Min(visible.Count - 1, at + 1)];
                break;
            case "ArrowDown" when visible.Count > 0:
                nextIndex = from;
                nextKey = visible[at < 0 ? 0 : Math.Max(0, at - 1)];
                break;
        }

        if (nextIndex is not { } idx)
        {
            return;
        }

        e.PreventDefault();
        _plotShowFocusRing = true;
        _hoverKey = nextKey;
        _hoverY = null;
        if (_activeIndex != idx)
        {
            SetActiveIndex(idx);
        }
        UpdateIsolation(animate: true);
        PlaceTooltip(forceJump: false);
        InvalidateSurfacePaint();
    }

    #endregion

    #region Animation Loop (Zero DOM Rebuilds)

    private bool CanAnimate => ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;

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

        bool shapeChanged = false;
        bool stillMoving = false;

        if (_shapes.IsAnimating)
        {
            stillMoving |= _shapes.Advance(dt);
            shapeChanged = true;
        }

        if (_grow.IsAnimating)
        {
            stillMoving |= _grow.Advance(dt);
            shapeChanged = true;
        }

        if (_offsetMorph.IsAnimating)
        {
            stillMoving |= _offsetMorph.Advance(dt);
            shapeChanged = true;
        }

        for (int i = 0; i < _keys.Length; i++)
        {
            string key = _keys[i];
            if (_presence.TryGetValue(key, out var p) && p.IsAnimating)
            {
                stillMoving |= p.Advance(dt);
                _presence[key] = p;
                shapeChanged = true;
            }
        }

        if (_crosshair.IsAnimating) stillMoving |= _crosshair.Advance(dt);
        if (_shown.IsAnimating) stillMoving |= _shown.Advance(dt);
        if (_isolate.IsAnimating) stillMoving |= _isolate.Advance(dt);
        if (_tooltipPos.IsAnimating) stillMoving |= _tooltipPos.Advance(dt);
        if (_tooltipShown.IsAnimating) stillMoving |= _tooltipShown.Advance(dt);

        if (shapeChanged)
        {
            _frameDirty = true;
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
        if (_shapes.IsAnimating || _grow.IsAnimating || _offsetMorph.IsAnimating
            || _crosshair.IsAnimating || _shown.IsAnimating || _isolate.IsAnimating
            || _tooltipPos.IsAnimating || _tooltipShown.IsAnimating)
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
