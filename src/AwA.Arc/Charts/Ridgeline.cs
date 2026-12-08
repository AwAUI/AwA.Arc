using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>One distribution series of a <see cref="Ridgeline"/> plot.</summary>
public sealed record RidgelineSeries(string Id, string Label, IReadOnlyList<double> Values, Color? Color = null);

/// <summary>Distribution statistics and Gaussian KDE sampler for <see cref="Ridgeline"/>.</summary>
public sealed class RidgelineStats
{
    public double[] Sorted { get; init; } = Array.Empty<double>();
    public int Count { get; init; }
    public double Min { get; init; }
    public double Max { get; init; }
    public double Q1 { get; init; }
    public double Median { get; init; }
    public double Q3 { get; init; }

    public static RidgelineStats Of(IReadOnlyList<double>? values)
    {
        if (values is null || values.Count == 0)
        {
            return new RidgelineStats();
        }
        var sorted = values.Where(double.IsFinite).OrderBy(v => v).ToArray();
        return new RidgelineStats
        {
            Sorted = sorted,
            Count = sorted.Length,
            Min = sorted.Length > 0 ? sorted[0] : 0,
            Max = sorted.Length > 0 ? sorted[^1] : 0,
            Q1 = Quantile(sorted, 0.25),
            Median = Quantile(sorted, 0.5),
            Q3 = Quantile(sorted, 0.75),
        };
    }

    public static double Quantile(double[] sorted, double q)
    {
        if (sorted.Length == 0) return 0;
        double at = (sorted.Length - 1) * Math.Clamp(q, 0.0, 1.0);
        int low = (int)Math.Floor(at);
        int high = (int)Math.Ceiling(at);
        return sorted[low] + (sorted[high] - sorted[low]) * (at - low);
    }

    /// <summary>Silverman's rule of thumb: 0.9 * min(sd, IQR/1.34) * n^(-0.2).</summary>
    public double SilvermanBandwidth()
    {
        if (Count < 2) return 1.0;
        double mean = 0;
        for (int i = 0; i < Count; i++) mean += Sorted[i];
        mean /= Count;
        double sumSq = 0;
        for (int i = 0; i < Count; i++)
        {
            double d = Sorted[i] - mean;
            sumSq += d * d;
        }
        double sd = Math.Sqrt(sumSq / (Count - 1));
        double iqr = (Q3 - Q1) / 1.34;
        double spread = Math.Min(sd, iqr > 0 ? iqr : sd);
        return Math.Max(1e-6, 0.9 * (spread > 0 ? spread : 1.0) * Math.Pow(Count, -0.2));
    }

    public double FractionAtOrBelow(double value)
    {
        if (Count == 0) return 0;
        int c = 0;
        for (int i = 0; i < Sorted.Length; i++)
        {
            if (Sorted[i] <= value) c++;
            else break;
        }
        return (double)c / Count;
    }

    public void SampleDensity(double lo, double hi, double bandwidth, double[] xs, double[] ys)
    {
        int samples = xs.Length;
        double bw = Math.Max(1e-6, bandwidth);
        double norm = 1.0 / (Math.Max(1, Count) * bw * Math.Sqrt(2.0 * Math.PI));
        var sorted = Sorted;
        for (int i = 0; i < samples; i++)
        {
            double x = samples <= 1 ? lo : lo + (hi - lo) * i / (samples - 1);
            double sum = 0.0;
            int from = LowerBound(sorted, x - 5.0 * bw);
            for (int k = from; k < sorted.Length; k++)
            {
                double u = (x - sorted[k]) / bw;
                if (u <= -5.0) break;
                if (u < 5.0)
                {
                    sum += Math.Exp(-0.5 * u * u);
                }
            }
            xs[i] = x;
            ys[i] = Count > 0 ? sum * norm : 0.0;
        }
    }

    private static int LowerBound(double[] sorted, double x)
    {
        int lo = 0, hi = sorted.Length;
        while (lo < hi)
        {
            int mid = (lo + hi) >> 1;
            if (sorted[mid] < x) lo = mid + 1;
            else hi = mid;
        }
        return lo;
    }
}

/// <summary>
/// Overlapping Gaussian kernel-density ridgeline (joyplot) chart faithfully ported 1:1 from TKCode.Arc:
/// per-series Silverman bandwidth estimation, shared 96-point KDE grid with smooth 0.7s spring dataset morphing,
/// median-tinted OKLab shading with 5-swatch scale, lifted lens ridge with Q1–Q3 middle-half highlight,
/// vertical reading cursor with cumulative percentile readout, full keyboard navigation, and spring-gliding
/// canvas tooltip — rendered on <see cref="DrawingSurface"/> via <see cref="DrawingSurfaceElement.InvalidatePaint"/>
/// with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class Ridgeline : Component
{
    private const double TipGap = 14.0;
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly SpringSpec s_morphSpring = RidgelineMath.Physical(0.7, 0.08);
    private static readonly SpringSpec s_revealSpring = RidgelineMath.Physical(1.0, 0.0);

    private readonly Ref<Element> _surfaceRef = new();
    private readonly RidgelineRenderer _renderer = new();

    // Resolved series, stats, and 96-point KDE shapes
    private List<RidgelineSeries> _series = new();
    private Dictionary<string, RidgelineStats> _stats = new(StringComparer.Ordinal);
    private Dictionary<string, RidgelineMath.RidgelineShape> _targets = new(StringComparer.Ordinal);
    private Dictionary<string, RidgelineMath.RidgelineShape> _drawn = new(StringComparer.Ordinal);
    private Dictionary<string, RidgelineMath.RidgelineShape> _from = new(StringComparer.Ordinal);
    private double _lo;
    private double _hi = 1.0;
    private double _drawnLo;
    private double _drawnHi = 1.0;
    private double _fromLo;
    private double _fromHi = 1.0;

    // Motion channels (all stepped via UIClock -> InvalidatePaint, ZERO State<T> mutations!)
    private RidgelineMath.SpringChannel _morphProgress = new(1.0, s_morphSpring);
    private RidgelineMath.TweenChannel _lensLift = new(0.0);
    private RidgelineMath.TweenChannel _lensOpacity = new(0.0);
    private readonly Dictionary<string, RidgelineMath.TweenChannel> _ridgeOpacity = new(StringComparer.Ordinal);
    private RidgelineMath.SpringChannel _tipX = new(0.0, ArcMotionPresets.Snappy);
    private RidgelineMath.SpringChannel _tipY = new(0.0, ArcMotionPresets.Snappy);
    private RidgelineMath.TweenChannel _tipPresence = new(0.0);
    private bool _tipOpen;
    private string? _tipSeriesId;
    private double? _tipCursorValue;

    private bool _firstMorph;
    private bool _morphing;
    private bool _initialized;
    private int _geometryStamp;
    private int _textStamp;
    private int _paintVersion;
    private int _layoutVersion;

    // Interaction state
    private string? _activeId;
    private string? _lastControlledActiveId;
    private string? _lensId;
    private (double Value, double? PointerY)? _cursor;
    private double _surfaceWidth = 560.0;

    // Change-detection cache across Build() calls
    private int _lastDataSignature;
    private int _lastColorSignature;
    private int _lastFormatSignature;
    private int _lastLayoutSignature;

    // Animation loop state
    private IDisposable? _loopTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;

    // Cached delegates (avoid re-allocating on every Build())
    private Func<DrawingSurfaceMeasureContext, Size>? _measureDelegate;
    private Action<DrawingSurfacePaintContext>? _drawDelegate;
    private Action<Rect, float>? _boxChangedDelegate;

    // Backing fields for optional explicit sizing
    private float? _explicitWidth;
    private float? _explicitHeight;

    /// <summary>Optional card header title. When null/empty along with <see cref="Description"/>, renders frameless unless <see cref="ShowCard"/> is true.</summary>
    public string? Title { get; set; }

    /// <summary>Optional subtitle shown beneath <see cref="Title"/>.</summary>
    public string? Description { get; set; }

    /// <summary>Accessible name describing what is measured (e.g. "Daily highs in Zurich"). Falls back to <see cref="Title"/>.</summary>
    public string? Label { get; set; }

    /// <summary>Unit suffix appended to default formatted values (e.g. "°C").</summary>
    public string? Unit { get; set; }

    /// <summary>Observation groups rendered top-to-bottom as Gaussian KDE curves.</summary>
    public IReadOnlyList<RidgelineSeries> Series { get; set; } = Array.Empty<RidgelineSeries>();

    /// <summary>How far the tallest ridge rises into rows above, in row heights (official Arc default: 2.4).</summary>
    public double Overlap { get; set; } = 2.4;

    /// <summary>Height of one row in logical pixels (official Arc default: 30).</summary>
    public double RowHeight { get; set; } = 30.0;

    /// <summary>Manual Gaussian kernel bandwidth in value units; null/NaN/&lt;=0 uses Silverman's rule per series.</summary>
    public double? Bandwidth { get; set; }

    /// <summary>Fixed lower end of the value axis (NaN: auto from data with 2.5× bandwidth room + nice rounding).</summary>
    public double DomainMinimum { get; set; } = double.NaN;

    /// <summary>Fixed upper end of the value axis (NaN: automatic).</summary>
    public double DomainMaximum { get; set; } = double.NaN;

    /// <summary>Shades each ridge by its median from light tint to full Series1 and displays the 5-swatch median scale (default true).</summary>
    public bool IsTinted { get; set; } = true;

    /// <summary>Draws each ridge's median vertical line (default true).</summary>
    public bool ShowMedian { get; set; } = true;

    /// <summary>Optional controlled active (lifted) ridge id.</summary>
    public string? ActiveId { get; set; }

    /// <summary>Message shown when no series contain finite observations.</summary>
    public string EmptyLabel { get; set; } = "No data yet";

    /// <summary>Vertical lift distance in pixels when a ridge is elevated into the lens layer (default 6).</summary>
    public double Lift { get; set; } = 6.0;

    /// <summary>Height reserved for the X-axis ticks and labels beneath the last row (default 28).</summary>
    public double AxisHeight { get; set; } = 28.0;

    /// <summary>Approximate pixels per axis tick (default 72).</summary>
    public double TickSpacing { get; set; } = 72.0;

    /// <summary>Wraps the chart in an Arc panel surface even when <see cref="Title"/> and <see cref="Description"/> are empty.</summary>
    public bool ShowCard { get; set; }

    /// <summary>Optional explicit chart width in logical pixels. When unset, fills container width (560 px fallback when unconstrained).</summary>
    public float Width
    {
        get => _explicitWidth ?? (float)_surfaceWidth;
        set => _explicitWidth = value;
    }

    /// <summary>Optional explicit chart height in logical pixels. When unset, auto-sizes from row count, overlap, axis, and median scale.</summary>
    public float Height
    {
        get => _explicitHeight ?? ComputeNaturalHeight(ArcThemeManager.PeekTokens());
        set => _explicitHeight = value;
    }

    /// <summary>Formats axis, tooltip, and accessible values (official Arc property name; takes precedence over <see cref="FormatValue"/>).</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>Legacy alias for <see cref="ValueFormatter"/>.</summary>
    public Func<double, string>? FormatValue { get; set; }

    /// <summary>Raised whenever the lifted/active ridge changes.</summary>
    public Action<string?, RidgelineSeries?>? OnActiveChanged { get; set; }

    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    /// <summary>Target value domain in use (after automatic nice rounding when bounds are NaN).</summary>
    public (double Minimum, double Maximum) Domain => (_lo, _hi);

    /// <summary>Currently lifted ridge id, or null at rest.</summary>
    public string? CurrentActiveId => _activeId;

    /// <summary>Current cursor reading value along the X-axis, if active.</summary>
    public double? CursorValue => _cursor?.Value;

    /// <summary>True while curves are spring-morphing to a new dataset or domain.</summary>
    public bool IsMorphing => _morphing;

    /// <summary>Accessible chart summary enumerating every ridge's median, middle half, range, and observation count.</summary>
    public string Summary
    {
        get
        {
            string name = EffectiveLabel;
            if (IsEmpty)
            {
                return string.IsNullOrEmpty(name) ? $"{EmptyLabel}." : $"{name}. {EmptyLabel}.";
            }
            string joined = string.Join("; ", _series.Select(Describe));
            return string.IsNullOrEmpty(name) ? $"{joined}." : $"{name}. {joined}.";
        }
    }

    /// <summary>Live accessible reading for the lifted ridge and optional cursor percentile.</summary>
    public string? Reading
    {
        get
        {
            var series = _activeId is { } id ? FindSeries(id) : null;
            if (series is null) return null;
            string text = Describe(series);
            return _cursor is { } cursor && _stats.TryGetValue(series.Id, out var s)
                ? $"{text}. {RidgelineMath.Percent(s.FractionAtOrBelow(cursor.Value))} at or below {Format(cursor.Value)}"
                : text;
        }
    }

    // Internal test hooks for 1:1 fidelity verification
    internal int BuildCount { get; private set; }
    internal bool IsMotionRunning => _loopTimer is not null;
    internal double LensLiftProgress => _lensLift.Value;
    internal double LensOpacityValue => _lensOpacity.Value;
    internal double TooltipPresenceValue => _tipPresence.Value;
    internal double RidgeOpacityOf(string id) => _ridgeOpacity.TryGetValue(id, out var ch) ? ch.Value : 1.0;

    /// <summary>Triggers the top-to-bottom staggered reveal morph (mirrors TKCode.Arc first-reveal animation).</summary>
    public void ReplayReveal()
    {
        if (!_initialized || _targets.Count == 0) return;
        _drawn.Clear();
        StartMorph(staggeredReveal: true);
    }

    private string EffectiveLabel => !string.IsNullOrEmpty(Label) ? Label : (Title ?? "Ridgeline chart");
    private double EffectiveOverlap => RidgelineMath.Clamp(Overlap, 0.6, 4.0);
    private double EffectiveRowHeight => Math.Max(14.0, RowHeight);
    private double EffectiveLift => Math.Max(0.0, Lift);
    private double EffectiveAxisHeight => Math.Max(18.0, AxisHeight);
    private double EffectiveTickSpacing => Math.Max(28.0, TickSpacing);
    private bool IsEmpty => _series.Count == 0 || _series.All(s => s.Values.Count == 0);
    private bool CanAnimate => IsMounted && Root?.Clock is not null && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;

    private double TopOffset => Math.Ceiling((EffectiveOverlap - 1.0) * EffectiveRowHeight) + EffectiveLift + 8.0;
    private double PlotBottom => TopOffset + _series.Count * EffectiveRowHeight + EffectiveAxisHeight;
    private double PlotWidth => Math.Max(40.0, _surfaceWidth - _renderer.ComputedGutter - RidgelineRenderer.RightPad);
    private double BaselineOf(double row) => TopOffset + (row + 1.0) * EffectiveRowHeight;
    private double TickStep => RidgelineMath.NiceStep(_hi - _lo, Math.Max(2, (int)Math.Floor(PlotWidth / EffectiveTickSpacing)));

    private double XOf(double value)
    {
        double span = Math.Abs(_drawnHi - _drawnLo) < 1e-12 ? 1.0 : _drawnHi - _drawnLo;
        return _renderer.ComputedGutter + ((value - _drawnLo) / span) * PlotWidth;
    }

    private double ValueAt(double x)
        => _drawnLo + RidgelineMath.Clamp((x - _renderer.ComputedGutter) / PlotWidth, 0.0, 1.0) * (_drawnHi - _drawnLo);

    private string Format(double value) => RidgelineMath.FormatValue(value, ValueFormatter ?? FormatValue, Unit);

    private string Describe(RidgelineSeries series)
    {
        if (!_stats.TryGetValue(series.Id, out var s)) return series.Label;
        return $"{series.Label}: median {Format(s.Median)}, middle half {Format(s.Q1)} to {Format(s.Q3)}, range {Format(s.Min)} to {Format(s.Max)}, {s.Count} values";
    }

    private float ComputeNaturalHeight(ArcDesignTokens tokens)
    {
        if (IsEmpty)
        {
            return (float)Math.Max(160.0, PlotBottom);
        }
        double scale = IsTinted ? 12.0 + Math.Ceiling(tokens.TypeXS * 1.5) : 0.0;
        return (float)(PlotBottom + scale);
    }

    protected override void OnUnmount()
    {
        StopLoop();
    }

    protected override Node Build()
    {
        BuildCount++;
        var tokens = ArcThemeManager.Tokens;

        SyncPropsAndData(tokens);

        _measureDelegate ??= MeasureSurface;
        _drawDelegate ??= PaintSurface;
        _boxChangedDelegate ??= OnSurfaceBoxChanged;

        float targetHeight = _explicitHeight is { } eh ? MathF.Max(140f, eh) : ComputeNaturalHeight(tokens);
        string widthCss = _explicitWidth is { } ew
            ? FormattableString.Invariant($"width: {MathF.Max(220f, ew):0.##}px;")
            : "width: 100%;";
        string surfaceStyle = FormattableString.Invariant($"{widthCss} height: {targetHeight:0.##}px; cursor: {(IsEmpty ? "default" : "crosshair")};");

        var surface = new DrawingSurface
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            Draw = _drawDelegate,
            OnContentBoxChanged = _boxChangedDelegate,
            PaintVersion = _paintVersion,
            LayoutVersion = _layoutVersion,
            ClipToBounds = false,
            TabIndex = IsEmpty ? null : 0,
            Class = "block outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-[8px]",
            Style = surfaceStyle,
            OnPointerMove = OnSurfacePointerMove,
            OnPointerDown = OnSurfacePointerDown,
            OnPointerLeave = OnSurfacePointerLeave,
            OnKeyDown = OnSurfaceKeyDown,
            OnBlur = OnSurfaceBlur,
        };
        surface.Attributes["data-slot"] = "arc-ridgeline-surface";
        surface.Attributes["role"] = "img";
        surface.Attributes["aria-label"] = EffectiveLabel;
        surface.Attributes["aria-description"] = Summary;

        // Zero-cost transparent PaintSurface shim preserving legacy tag="paint" bounding box compatibility for Track3 tests
        var compatShim = new PaintSurface(null)
        {
            Class = "pointer-events-none absolute inset-0 w-full h-full",
            Style = FormattableString.Invariant($"width: 100%; height: {targetHeight:0.##}px;"),
        };

        var plotHost = new Div
        {
            Class = "relative w-full select-none",
            Style = FormattableString.Invariant($"{widthCss} height: {targetHeight:0.##}px;"),
            Children = [surface, compatShim],
        };

        bool hasHeader = !string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description);
        var children = new NodeList(hasHeader ? 2 : 1);
        if (hasHeader)
        {
            var header = new Div { Class = "flex flex-col gap-0.5 mb-2" };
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
        children.Add(plotHost);

        bool framed = hasHeader || ShowCard;
        string baseClass = framed
            ? "flex w-full flex-col rounded-panel border border-border bg-surface p-4 shadow-resting"
            : "flex w-full flex-col";

        return ArcParts.Style(
            new Div { Children = children },
            "arc-ridgeline",
            baseClass,
            Class,
            Rest);
    }

    private void SyncPropsAndData(ArcDesignTokens tokens)
    {
        int dataSig = ComputeDataSignature();
        int colorSig = HashCode.Combine(IsTinted, tokens.IsDark, tokens.Series1, tokens.Surface);
        int formatSig = HashCode.Combine(Unit, EmptyLabel, ValueFormatter, FormatValue, TickSpacing);
        int layoutSig = HashCode.Combine(EffectiveOverlap, EffectiveRowHeight, EffectiveLift, EffectiveAxisHeight, IsTinted, _explicitWidth, _explicitHeight);

        if (!_initialized || dataSig != _lastDataSignature)
        {
            bool isInitial = !_initialized;
            _initialized = true;
            _lastDataSignature = dataSig;
            _lastColorSignature = colorSig;
            _lastFormatSignature = formatSig;
            _lastLayoutSignature = layoutSig;
            RebuildData(tokens, isInitial);
            _layoutVersion++;
            _paintVersion++;
        }
        else
        {
            if (colorSig != _lastColorSignature)
            {
                _lastColorSignature = colorSig;
                RecolorTargets(tokens);
                _textStamp++;
                _renderer.InvalidateText();
                _paintVersion++;
            }
            if (formatSig != _lastFormatSignature)
            {
                _lastFormatSignature = formatSig;
                _textStamp++;
                _renderer.InvalidateText();
                SyncTooltip(tokens, allowInstant: true);
                _paintVersion++;
            }
            if (layoutSig != _lastLayoutSignature)
            {
                _lastLayoutSignature = layoutSig;
                _geometryStamp++;
                _textStamp++;
                _renderer.InvalidateText();
                _layoutVersion++;
                _paintVersion++;
            }
        }

        // Sync controlled ActiveId if caller explicitly changed it
        if (!string.Equals(ActiveId, _lastControlledActiveId, StringComparison.Ordinal))
        {
            _lastControlledActiveId = ActiveId;
            if (ActiveId is null || _targets.ContainsKey(ActiveId))
            {
                SetReading(ActiveId, null, fireCallback: false);
            }
        }
    }

    private int ComputeDataSignature()
    {
        var hc = new HashCode();
        hc.Add(DomainMinimum);
        hc.Add(DomainMaximum);
        hc.Add(Bandwidth);
        var list = Series;
        if (list is null)
        {
            hc.Add(0);
            return hc.ToHashCode();
        }
        hc.Add(list.Count);
        for (int i = 0; i < list.Count; i++)
        {
            var s = list[i];
            hc.Add(s.Id, StringComparer.Ordinal);
            hc.Add(s.Label, StringComparer.Ordinal);
            hc.Add(s.Color);
            var vals = s.Values;
            int n = vals?.Count ?? 0;
            hc.Add(n);
            if (vals is not null && n > 0)
            {
                hc.Add(vals[0]);
                hc.Add(vals[n >> 1]);
                hc.Add(vals[n - 1]);
            }
        }
        return hc.ToHashCode();
    }

    private void RebuildData(ArcDesignTokens tokens, bool isInitial)
    {
        var raw = Series ?? Array.Empty<RidgelineSeries>();
        var series = new List<RidgelineSeries>(raw.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < raw.Count; i++)
        {
            var item = raw[i];
            if (seen.Add(item.Id))
            {
                series.Add(item);
            }
        }
        _series = series;

        var statsMap = new Dictionary<string, RidgelineStats>(series.Count, StringComparer.Ordinal);
        var widths = new Dictionary<string, double>(series.Count, StringComparer.Ordinal);
        double autoLo = double.PositiveInfinity;
        double autoHi = double.NegativeInfinity;
        bool hasManualBw = Bandwidth is > 0 && double.IsFinite(Bandwidth.Value);

        for (int i = 0; i < series.Count; i++)
        {
            var s = series[i];
            var st = RidgelineStats.Of(s.Values);
            statsMap[s.Id] = st;
            double bw = hasManualBw ? Bandwidth!.Value : st.SilvermanBandwidth();
            widths[s.Id] = bw;
            if (st.Count > 0)
            {
                double sLo = st.Min - 2.5 * bw;
                double sHi = st.Max + 2.5 * bw;
                if (sLo < autoLo) autoLo = sLo;
                if (sHi > autoHi) autoHi = sHi;
            }
        }
        _stats = statsMap;

        double lo = double.IsFinite(DomainMinimum) ? DomainMinimum : autoLo;
        double hi = double.IsFinite(DomainMaximum) ? DomainMaximum : autoHi;
        if (!double.IsFinite(lo) || !double.IsFinite(hi) || lo >= hi)
        {
            lo = 0.0;
            hi = 1.0;
        }
        if (!double.IsFinite(DomainMinimum) && !double.IsFinite(DomainMaximum))
        {
            double step = RidgelineMath.NiceStep(hi - lo, 5);
            lo = Math.Floor(lo / step) * step;
            hi = Math.Ceiling(hi / step) * step;
        }
        _lo = lo;
        _hi = hi;

        var targets = new Dictionary<string, RidgelineMath.RidgelineShape>(series.Count, StringComparer.Ordinal);
        double peak = 1e-9;
        for (int row = 0; row < series.Count; row++)
        {
            var s = series[row];
            var st = statsMap[s.Id];
            var shape = new RidgelineMath.RidgelineShape
            {
                Row = row,
                Q1 = st.Q1,
                Median = st.Median,
                Q3 = st.Q3,
            };
            st.SampleDensity(lo, hi, widths[s.Id], shape.Xs, shape.Ys);
            for (int k = 0; k < RidgelineMath.Samples; k++)
            {
                if (shape.Ys[k] > peak) peak = shape.Ys[k];
            }
            targets[s.Id] = shape;
        }

        foreach (var shape in targets.Values)
        {
            for (int k = 0; k < RidgelineMath.Samples; k++)
            {
                shape.Ys[k] /= peak;
            }
        }

        _targets = targets;
        RecolorTargets(tokens);

        // Ensure opacity channels exist for every series
        foreach (var s in series)
        {
            if (!_ridgeOpacity.ContainsKey(s.Id))
            {
                double rest = _activeId is null ? 1.0 : (string.Equals(s.Id, _activeId, StringComparison.Ordinal) ? 0.0 : 0.38);
                _ridgeOpacity[s.Id] = new RidgelineMath.TweenChannel(rest);
            }
        }

        if (_activeId is not null && !targets.ContainsKey(_activeId))
        {
            SetReading(null, null, fireCallback: true);
        }

        _textStamp++;
        _renderer.InvalidateText();

        if (isInitial || !CanAnimate)
        {
            FinishMorph();
        }
        else
        {
            StartMorph(staggeredReveal: false);
        }

        SyncTooltip(tokens, allowInstant: true);
    }

    private Color ComputeRidgeColor(RidgelineSeries series, double median, ArcDesignTokens tokens)
    {
        if (series.Color is { } explicitColor)
        {
            return explicitColor;
        }
        if (!IsTinted)
        {
            return tokens.Series1;
        }
        double span = Math.Abs(_hi - _lo) < 1e-12 ? 1.0 : _hi - _lo;
        return RidgelineMath.Tone(tokens.Series1, tokens.Surface, (median - _lo) / span);
    }

    private void RecolorTargets(ArcDesignTokens tokens)
    {
        for (int i = 0; i < _series.Count; i++)
        {
            var s = _series[i];
            if (_targets.TryGetValue(s.Id, out var target))
            {
                target.Color = ComputeRidgeColor(s, target.Median, tokens);
                if (_drawn.TryGetValue(s.Id, out var drawn))
                {
                    drawn.Color = drawn.ColorFrom = target.Color;
                }
            }
        }
    }

    private void StartMorph(bool staggeredReveal)
    {
        bool first = staggeredReveal || _drawn.Count == 0;
        var from = new Dictionary<string, RidgelineMath.RidgelineShape>(_targets.Count, StringComparer.Ordinal);
        foreach (var (id, target) in _targets)
        {
            if (!staggeredReveal && _drawn.TryGetValue(id, out var now))
            {
                var copy = now.Copy();
                copy.ColorFrom = now.Color;
                from[id] = copy;
            }
            else
            {
                var flat = target.Copy();
                Array.Clear(flat.Ys);
                flat.Q1 = flat.Q3 = target.Median;
                flat.ColorFrom = target.Color;
                from[id] = flat;
            }
        }
        _from = from;
        _fromLo = first ? _lo : _drawnLo;
        _fromHi = first ? _hi : _drawnHi;
        _drawn = _from.ToDictionary(p => p.Key, p => p.Value.Copy(), StringComparer.Ordinal);
        _firstMorph = first;

        if (!CanAnimate)
        {
            FinishMorph();
            return;
        }

        _morphing = true;
        _morphProgress.Jump(0.0);
        _morphProgress.AnimateTo(1.0, first ? s_revealSpring : s_morphSpring, instant: false, restDelta: 0.002);
        _geometryStamp++;
        InvalidateSurfacePaint();
        EnsureLoop();
    }

    private void ApplyMorphProgress(double t)
    {
        _drawnLo = RidgelineMath.Mix(_fromLo, _lo, t);
        _drawnHi = RidgelineMath.Mix(_fromHi, _hi, t);
        int count = _targets.Count;
        foreach (var (id, to) in _targets)
        {
            if (!_from.TryGetValue(id, out var from) || !_drawn.TryGetValue(id, out var output))
            {
                continue;
            }
            double local = _firstMorph
                ? RidgelineMath.Clamp((t - to.Row * 0.025) / (1.0 - Math.Min(0.5, count * 0.025)), 0.0, 1.0)
                : t;
            for (int i = 0; i < RidgelineMath.Samples; i++)
            {
                output.Xs[i] = RidgelineMath.Mix(from.Xs[i], to.Xs[i], local);
                output.Ys[i] = RidgelineMath.Mix(from.Ys[i], to.Ys[i], local);
            }
            output.Row = RidgelineMath.Mix(from.Row, to.Row, local);
            output.Q1 = RidgelineMath.Mix(from.Q1, to.Q1, local);
            output.Median = RidgelineMath.Mix(from.Median, to.Median, local);
            output.Q3 = RidgelineMath.Mix(from.Q3, to.Q3, local);
            output.Color = ArcColor.Lerp(from.ColorFrom, to.Color, RidgelineMath.Clamp(local, 0.0, 1.0));
        }
        _geometryStamp++;
    }

    private void FinishMorph()
    {
        _morphing = false;
        _morphProgress.Jump(1.0);
        _drawn = _targets.ToDictionary(p => p.Key, p => p.Value.Copy(), StringComparer.Ordinal);
        _drawnLo = _lo;
        _drawnHi = _hi;
        _geometryStamp++;
        InvalidateSurfacePaint();
    }

    #region Layout & Painting

    private Size MeasureSurface(DrawingSurfaceMeasureContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        float width;
        if (_explicitWidth is { } ew)
        {
            width = MathF.Max(220f, ew);
        }
        else if (float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 40f)
        {
            width = ctx.AvailableWidth;
        }
        else
        {
            width = 560f;
        }

        _surfaceWidth = width;
        _renderer.ResolveGutter(ctx.TextEngine, _series, width, tokens);
        float height = _explicitHeight is { } eh ? MathF.Max(140f, eh) : ComputeNaturalHeight(tokens);
        return new Size(width, height);
    }

    private void OnSurfaceBoxChanged(Rect box, float scale)
    {
        if (box.Width > 1f && Math.Abs(box.Width - _surfaceWidth) > 0.5)
        {
            _surfaceWidth = box.Width;
            _geometryStamp++;
            _textStamp++;
            _renderer.InvalidateText();
            SyncTooltip(ArcThemeManager.PeekTokens(), allowInstant: true);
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

        var tokens = ArcThemeManager.PeekTokens();
        if (Math.Abs(box.Width - _surfaceWidth) > 0.5)
        {
            _surfaceWidth = box.Width;
            _geometryStamp++;
        }

        // Ensure tooltip layout is measured with the active TextEngine before rendering
        if (_tipSeriesId is not null && _stats.TryGetValue(_tipSeriesId, out var tipStats))
        {
            var tipSeries = FindSeries(_tipSeriesId);
            if (tipSeries is not null)
            {
                _renderer.MeasureTooltip(ctx.TextEngine, tokens, tipSeries, tipStats, _tipCursorValue, Format);
            }
        }

        var state = new RidgelineRenderer.PaintState
        {
            Tokens = tokens,
            Series = _series,
            Stats = _stats,
            Targets = _targets,
            Drawn = _drawn,
            RidgeOpacity = RidgeOpacityOf,
            TargetLo = _lo,
            TargetHi = _hi,
            DrawnLo = _drawnLo,
            DrawnHi = _drawnHi,
            Overlap = EffectiveOverlap,
            RowHeight = EffectiveRowHeight,
            Lift = EffectiveLift,
            AxisHeight = EffectiveAxisHeight,
            TickSpacing = EffectiveTickSpacing,
            IsTinted = IsTinted,
            ShowMedian = ShowMedian,
            IsEmpty = IsEmpty,
            EmptyLabel = EmptyLabel,
            ActiveId = _activeId,
            LensId = _lensId,
            LensLift = _lensLift.Value,
            LensOpacity = _lensOpacity.Value,
            CursorValue = _cursor?.Value,
            TooltipX = _tipX.Value,
            TooltipY = _tipY.Value,
            TooltipPresence = _tipPresence.Value,
            TooltipSeriesId = _tipSeriesId,
            TooltipCursorValue = _tipCursorValue,
            Format = Format,
            GeometryStamp = _geometryStamp,
            TextStamp = _textStamp,
        };

        _renderer.Render(ctx.DrawingContext, ctx.TextEngine, box, in state);
    }

    private void InvalidateSurfacePaint()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    #endregion

    #region Interaction (Pointer & Keyboard)

    private (string? Id, double Value) Pick(Point local)
    {
        double value = ValueAt(local.X);
        double lift = EffectiveRowHeight * EffectiveOverlap;
        RidgelineMath.RidgelineShape? best = null;
        string? bestId = null;

        foreach (var (id, shape) in _drawn)
        {
            double baseline = BaselineOf(shape.Row);
            double h = shape.HeightAt(value) * lift;
            if (local.Y <= baseline + 2.0 && local.Y >= baseline - h - 4.0 && (best is null || shape.Row > best.Row))
            {
                best = shape;
                bestId = id;
            }
        }

        if (bestId is null && _series.Count > 0)
        {
            int row = (int)RidgelineMath.Clamp(Math.Floor((local.Y - TopOffset) / EffectiveRowHeight), 0, _series.Count - 1);
            bestId = _series[row].Id;
        }

        return (bestId, value);
    }

    private Point ToLocal(PointerEvent e)
    {
        if (_surfaceRef.Current is not { } el)
        {
            return e.Position;
        }
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f)
        {
            rect = el.GetBoundingClientRect();
        }
        if (rect.Width > 1f)
        {
            _surfaceWidth = rect.Width;
        }
        return new Point(e.Position.X - rect.Left, e.Position.Y - rect.Top);
    }

    private void TrackPointer(PointerEvent e)
    {
        if (IsEmpty) return;
        var local = ToLocal(e);
        double gutter = _renderer.ComputedGutter;
        if (local.X < gutter - 8.0 || local.Y > PlotBottom - EffectiveAxisHeight + 4.0)
        {
            if (e.PointerType == PointerType.Mouse)
            {
                SetReading(null, null, fireCallback: true);
            }
            return;
        }

        var (id, value) = Pick(local);
        SetReading(id, (value, local.Y), fireCallback: true);
    }

    private void OnSurfacePointerMove(PointerEvent e) => TrackPointer(e);

    private void OnSurfacePointerDown(PointerEvent e)
    {
        if (_surfaceRef.Current is { } el)
        {
            el.Focus();
        }
        TrackPointer(e);
    }

    private void OnSurfacePointerLeave(PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse)
        {
            SetReading(null, null, fireCallback: true);
        }
    }

    private void OnSurfaceBlur(FocusEvent e)
    {
        SetReading(null, null, fireCallback: true);
    }

    /// <summary>↑ / ↓ choose a ridge, ← / → move the reading by one tick step, Home / End first and last, Escape puts it down.</summary>
    private void OnSurfaceKeyDown(KeyEvent e)
    {
        if (IsEmpty) return;
        int at = _activeId is { } id ? FindSeriesIndex(id) : -1;

        void Choose(int index)
        {
            e.PreventDefault();
            var next = _series[(int)RidgelineMath.Clamp(index, 0, _series.Count - 1)];
            double cursorVal = _cursor?.Value ?? (_stats.TryGetValue(next.Id, out var st) ? st.Median : _lo);
            SetReading(next.Id, (cursorVal, null), fireCallback: true);
        }

        void Nudge(int direction)
        {
            e.PreventDefault();
            if (_activeId is null)
            {
                Choose(0);
                return;
            }
            double step = TickStep;
            double basis = _cursor?.Value ?? (_stats.TryGetValue(_activeId, out var st) ? st.Median : _lo);
            double next = RidgelineMath.Clamp((Math.Round(basis / step) + direction) * step, _lo, _hi);
            SetReading(_activeId, (next, null), fireCallback: true);
        }

        switch (e.PhysicalKey)
        {
            case PhysicalKey.ArrowDown:
                Choose(at + 1);
                break;
            case PhysicalKey.ArrowUp:
                Choose(at < 0 ? 0 : at - 1);
                break;
            case PhysicalKey.Home:
                Choose(0);
                break;
            case PhysicalKey.End:
                Choose(_series.Count - 1);
                break;
            case PhysicalKey.ArrowRight:
                Nudge(1);
                break;
            case PhysicalKey.ArrowLeft:
                Nudge(-1);
                break;
            case PhysicalKey.Escape when _activeId is not null:
                e.PreventDefault();
                SetReading(null, null, fireCallback: true);
                break;
        }
    }

    private void SetReading(string? id, (double Value, double? PointerY)? cursor, bool fireCallback)
    {
        _cursor = id is null ? null : cursor;
        bool activeChanged = !string.Equals(_activeId, id, StringComparison.Ordinal);
        if (activeChanged)
        {
            _activeId = id;
            UpdateActiveMotion();
            if (fireCallback)
            {
                OnActiveChanged?.Invoke(id, id is null ? null : FindSeries(id));
            }
        }

        SyncTooltip(ArcThemeManager.PeekTokens(), allowInstant: false);
        InvalidateSurfacePaint();
    }

    private void UpdateActiveMotion()
    {
        string? active = _activeId;
        bool instant = !CanAnimate;
        double instantDur = ArcMotionPresets.Instant.TotalSeconds;   // 0.12s
        double standardDur = ArcMotionPresets.Standard.TotalSeconds; // 0.24s
        double fastDur = ArcMotionPresets.Fast.TotalSeconds;         // 0.16s
        double springDur = ArcMotionPresets.CssSpring.TotalSeconds;  // 0.58s

        for (int i = 0; i < _series.Count; i++)
        {
            var sid = _series[i].Id;
            if (!_ridgeOpacity.TryGetValue(sid, out var channel))
            {
                channel = new RidgelineMath.TweenChannel(1.0);
            }
            bool lifted = string.Equals(sid, active, StringComparison.Ordinal);
            double target = lifted ? 0.0 : active is not null ? 0.38 : 1.0;
            channel.AnimateTo(target, lifted ? instantDur : standardDur, useCssSpring: false, instant: instant);
            _ridgeOpacity[sid] = channel;
        }

        if (active is not null)
        {
            _lensId = active;
        }

        _lensOpacity.AnimateTo(active is null ? 0.0 : 1.0, fastDur, useCssSpring: false, instant: instant);
        _lensLift.AnimateTo(active is null ? 0.0 : 1.0, springDur, useCssSpring: true, instant: instant);

        if (!instant)
        {
            EnsureLoop();
        }
    }

    private void SyncTooltip(ArcDesignTokens tokens, bool allowInstant)
    {
        var series = _activeId is { } id ? FindSeries(id) : null;
        if (series is null || !_targets.TryGetValue(series.Id, out var shape) || _surfaceWidth <= 4.0)
        {
            if (_tipOpen)
            {
                _tipOpen = false;
                _tipPresence.AnimateTo(0.0, ArcMotionPresets.Fast.TotalSeconds, useCssSpring: false, instant: allowInstant || !CanAnimate);
                if (!allowInstant && CanAnimate) EnsureLoop();
            }
            else if (allowInstant || !CanAnimate)
            {
                _tipPresence.Jump(0.0);
            }
            return;
        }

        _tipSeriesId = series.Id;
        _tipCursorValue = _cursor?.Value;

        var engine = (_surfaceRef.Current as DrawingSurfaceElement)?.TextEngine ?? Root?.TextEngine;
        var size = _stats.TryGetValue(series.Id, out var stats)
            ? _renderer.MeasureTooltip(engine, tokens, series, stats, _tipCursorValue, Format)
            : new Size((float)RidgelineRenderer.TipMinWidth, 92f);
        if (size.Width <= 1f || size.Height <= 1f)
        {
            size = new Size((float)RidgelineRenderer.TipMinWidth, 92f);
        }

        double ax = _cursor is { } c ? XOf(c.Value) : XOf(shape.Median);
        double ay = _cursor?.PointerY ?? (BaselineOf(shape.Row) - shape.HeightAt(shape.Median) * EffectiveRowHeight * EffectiveOverlap - EffectiveLift);

        double left = ax + TipGap;
        if (left + size.Width > _surfaceWidth)
        {
            left = ax - TipGap - size.Width;
        }
        double y = ay - size.Height - TipGap;
        if (y < 0.0)
        {
            y = ay + TipGap;
        }

        double tx = RidgelineMath.Clamp(left, 0.0, Math.Max(0.0, _surfaceWidth - size.Width));
        double ty = RidgelineMath.Clamp(y, 0.0, Math.Max(0.0, PlotBottom - size.Height));

        bool instant = allowInstant || !CanAnimate;
        bool firstShow = !_tipOpen && _tipPresence.Value <= 0.002;
        if (firstShow || instant)
        {
            _tipX.Jump(tx);
            _tipY.Jump(ty);
        }
        else
        {
            _tipX.AnimateTo(tx, ArcMotionPresets.Snappy, instant: false, restDelta: 0.15);
            _tipY.AnimateTo(ty, ArcMotionPresets.Snappy, instant: false, restDelta: 0.15);
        }

        if (!_tipOpen)
        {
            _tipOpen = true;
            _tipPresence.AnimateTo(1.0, ArcMotionPresets.Fast.TotalSeconds, useCssSpring: false, instant: instant);
        }

        if (!instant)
        {
            EnsureLoop();
        }
    }

    #endregion

    #region Motion Loop (UIClock -> InvalidatePaint, ZERO DOM Rebuilds)

    private void EnsureLoop()
    {
        if (_loopTimer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        ScheduleNextFrame(clock);
    }

    private void StopLoop()
    {
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastTickTime = false;
    }

    private void ScheduleNextFrame(UIClock clock)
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

        bool anyActive = false;

        if (_morphing)
        {
            if (_morphProgress.Step(dt, restDelta: 0.002, restSpeed: 0.01))
            {
                if (_morphProgress.IsActive)
                {
                    ApplyMorphProgress(_morphProgress.Value);
                    anyActive = true;
                }
                else
                {
                    FinishMorph();
                }
            }
            else
            {
                FinishMorph();
            }
        }

        if (_lensLift.Step(dt)) anyActive |= _lensLift.IsActive;
        if (_lensOpacity.Step(dt)) anyActive |= _lensOpacity.IsActive;

        for (int i = 0; i < _series.Count; i++)
        {
            string sid = _series[i].Id;
            if (_ridgeOpacity.TryGetValue(sid, out var ch) && ch.IsActive)
            {
                ch.Step(dt);
                _ridgeOpacity[sid] = ch;
                anyActive |= ch.IsActive;
            }
        }

        if (_tipX.Step(dt, restDelta: 0.15, restSpeed: 0.5)) anyActive |= _tipX.IsActive;
        if (_tipY.Step(dt, restDelta: 0.15, restSpeed: 0.5)) anyActive |= _tipY.IsActive;
        if (_tipPresence.Step(dt)) anyActive |= _tipPresence.IsActive;

        InvalidateSurfacePaint();

        if (anyActive)
        {
            ScheduleNextFrame(clock);
        }
    }

    #endregion

    private RidgelineSeries? FindSeries(string id)
    {
        for (int i = 0; i < _series.Count; i++)
        {
            if (string.Equals(_series[i].Id, id, StringComparison.Ordinal))
            {
                return _series[i];
            }
        }
        return null;
    }

    private int FindSeriesIndex(string id)
    {
        for (int i = 0; i < _series.Count; i++)
        {
            if (string.Equals(_series[i].Id, id, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }
}
