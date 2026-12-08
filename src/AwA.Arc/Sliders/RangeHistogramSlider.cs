using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc;

/// <summary>
/// Dual-thumb range slider integrated directly beneath a binned distribution histogram:
/// bars inside the active range light up with exact sub-pixel clipping at each thumb on the same frame,
/// thumbs track the pointer 1:1, never cross, rubber-band up to 10 px past limits, lift to 1.18x while held
/// with a rising 1 px hairline guide through the chart, project release velocity up to one bar, and settle
/// onto nearby bar edges when <see cref="SnapToBins"/> is enabled — all rendered via <see cref="DrawingSurface"/>
/// and <see cref="DrawingSurfaceElement.InvalidatePaint"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class RangeHistogramSlider : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private struct ThumbMotion
    {
        public RangeHistogramMath.SpringChannel Position;
        public RangeHistogramMath.SpringChannel Lag;
        public RangeHistogramMath.SpringChannel Lift;
        public RangeHistogramMath.TweenChannel GuideOpacity;
        public RangeHistogramMath.TweenChannel GuideScale;
        public double Goal;

        public ThumbMotion()
        {
            Position = new RangeHistogramMath.SpringChannel(0.0);
            Lag = new RangeHistogramMath.SpringChannel(0.0);
            Lift = new RangeHistogramMath.SpringChannel(1.0);
            GuideOpacity = new RangeHistogramMath.TweenChannel(0.0);
            GuideScale = new RangeHistogramMath.TweenChannel(RangeHistogramMath.GuideRestScale);
            Goal = double.NaN;
        }

        public readonly double Shown => Position.Value + Lag.Value;

        public readonly bool IsAnimating
            => Position.IsAnimating
            || Lag.IsAnimating
            || Lift.IsAnimating
            || GuideOpacity.IsAnimating
            || GuideScale.IsAnimating;
    }

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _headerRef = new();
    private readonly Ref<Element> _railRef = new();
    private readonly Ref<Element> _lowerThumbRef = new();
    private readonly Ref<Element> _upperThumbRef = new();

    private readonly RangeHistogramRailRenderer _railRenderer = new();
    private readonly RangeHistogramHeaderRenderer _headerRenderer = new();
    private readonly RangeHistogramMath.VelocityTracker _velocityTracker = new();

    private readonly ThumbMotion[] _thumbs = [new ThumbMotion(), new ThumbMotion()];
    private readonly double[] _values = new double[2];
    private readonly bool[] _focused = new bool[2];
    private readonly bool[] _showRing = new bool[2];

    // Cached histogram & domain state
    private int[] _counts = [];
    private int _tallest = 1;
    private int _countsVersion;
    private int _selectedCount;
    private double _min;
    private double _max = 1.0;
    private int _decimals;

    // Lifecycle & prop change detection
    private bool _initialized;
    private int _buildCount;
    private int _paintVersion;
    private int _railPaintCount;
    private ArcDesignTokens? _lastTokens;
    private IReadOnlyList<double>? _lastData;
    private int _lastDataCount = -1;
    private double? _lastPropMin;
    private double? _lastPropMax;
    private double _lastPropStep = double.NaN;
    private int _lastPropBins = int.MinValue;
    private int _lastPropMinSteps = int.MinValue;
    private double? _lastControlledLow;
    private double? _lastControlledHigh;
    private Func<double, string>? _lastPropFormatter;
    private string? _lastPropLabel;
    private bool _lastPropShowMatchCount;
    private float _lastPropChartH = float.NaN;
    private double _lastPropThumbD = double.NaN;
    private double _lastPropTrackT = double.NaN;
    private double _lastPropBarGap = double.NaN;

    // Pointer drag & band-drag state (plain fields -> zero DOM rebuilds)
    private long _dragPointerId = -1;
    private bool _dragActive;
    private bool _bandDragging;
    private int _dragIndex = -1;
    private int _lastActive = 1;
    private double _dragGrab;
    private double _dragStartX;
    private double _dragRaw;
    private double _bandStartPos0;
    private double _bandStartPos1;
    private double _bandAnchorAt;
    private double _bandRawDelta;
    private double _railWidth = 460.0;
    private double _railHeight = 112.0;
    private bool _pointerFocusing;

    // Motion loop timer on UIClock
    private IDisposable? _loopTimer;
    private Action<DrawingSurfacePaintContext>? _paintRailDelegate;
    private Action<DrawingSurfacePaintContext>? _paintHeaderDelegate;
    private Action<Rect, float>? _railBoxChangedDelegate;
    private Action? _tickDelegate;

    // Backing fields for aliased Min/Minimum and Max/Maximum
    private double? _minProp;
    private double? _maxProp;

    /// <summary>Raw numeric observations binned into the histogram. Assign a new list when data changes.</summary>
    public IReadOnlyList<double> Data { get; set; } = Array.Empty<double>();

    /// <summary>Visible label above the histogram; also used to name the thumbs unless overridden.</summary>
    public string? Label { get; set; }

    /// <summary>Explicit lower domain bound. Derived from <see cref="Data"/> (floored, never above 0) when null.</summary>
    public double? Min { get => _minProp; set => _minProp = value; }

    /// <summary>Alias for <see cref="Min"/> matching official Arc's <c>Minimum</c> property.</summary>
    public double? Minimum { get => _minProp; set => _minProp = value; }

    /// <summary>Explicit upper domain bound. Derived from <see cref="Data"/> (ceiled) when null.</summary>
    public double? Max { get => _maxProp; set => _maxProp = value; }

    /// <summary>Alias for <see cref="Max"/> matching official Arc's <c>Maximum</c> property.</summary>
    public double? Maximum { get => _maxProp; set => _maxProp = value; }

    /// <summary>Step increment values snap to and arrow keys advance by (default 1).</summary>
    public double Step { get; set; } = 1.0;

    /// <summary>Number of histogram bars drawn across the scale (default 32).</summary>
    public int Bins { get; set; } = 32;

    /// <summary>When true (default), a released thumb within 9 px of a bar edge settles onto that bar edge.</summary>
    public bool SnapToBins { get; set; } = true;

    /// <summary>Minimum separation between thumbs expressed in <see cref="Step"/> increments (default 1).</summary>
    public int MinStepsBetweenThumbs { get; set; } = 1;

    /// <summary>Lower bound of the selected range (null defaults to the lower end of the scale).</summary>
    public double? LowerValue { get; set; }

    /// <summary>Upper bound of the selected range (null defaults to the upper end of the scale).</summary>
    public double? UpperValue { get; set; }

    /// <summary>Initial uncontrolled lower bound.</summary>
    public double? DefaultLowerValue { get; set; }

    /// <summary>Initial uncontrolled upper bound.</summary>
    public double? DefaultUpperValue { get; set; }

    /// <summary>Invoked on every change of the selected range during drag, keyboard stepping, or programmatic updates.</summary>
    public Action<double, double>? RangeChanged { get; set; }

    /// <summary>Invoked once when a drag releases or a keyboard press commits a range change.</summary>
    public Action<double, double>? ValueCommitted { get; set; }

    /// <summary>Optional value formatter for header readouts and accessible valuetext.</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>Accessible name of the lower thumb (defaults to <c>"{Label}, minimum"</c>).</summary>
    public string? LowerThumbName { get; set; }

    /// <summary>Accessible name of the upper thumb (defaults to <c>"{Label}, maximum"</c>).</summary>
    public string? UpperThumbName { get; set; }

    /// <summary>Height of the histogram chart area in logical pixels (default 76).</summary>
    public float HistogramHeight { get; set; } = RangeHistogramRailRenderer.DefaultChartHeight;

    /// <summary>Diameter of the circular thumbs in logical pixels (default 22).</summary>
    public double ThumbDiameter { get; set; } = 22.0;

    /// <summary>Thickness of the slider track in logical pixels (default 4).</summary>
    public double TrackThickness { get; set; } = 4.0;

    /// <summary>Horizontal gap between adjacent histogram bars in logical pixels (default 2).</summary>
    public double BarGap { get; set; } = 2.0;

    /// <summary>
    /// When true, dragging inside the active lit band shifts both thumbs together while preserving the range width.
    /// Even when false (official Arc default), holding <c>Shift</c> while dragging the active band shifts the band.
    /// </summary>
    public bool AllowBandDrag { get; set; }

    /// <summary>When true, displays the live matching observation count alongside the header range readout.</summary>
    public bool ShowMatchCount { get; set; }

    /// <summary>Disables pointer and keyboard interaction and renders at 50% opacity.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Programmatically updates both bounds with optional spring animation.</summary>
    public void SetRange(double lower, double upper, bool animate = true)
    {
        if (!double.IsFinite(lower)) lower = _values[0];
        if (!double.IsFinite(upper)) upper = _values[1];
        if (lower > upper) (lower, upper) = (upper, lower);
        double nextLo = Math.Clamp(lower, _min, _max);
        double nextHi = Math.Clamp(upper, _min, _max);
        if (nextHi - nextLo < Gap)
        {
            nextHi = Math.Min(_max, nextLo + Gap);
            nextLo = Math.Max(_min, nextHi - Gap);
        }
        bool changed = nextLo != _values[0] || nextHi != _values[1];
        _values[0] = nextLo;
        _values[1] = nextHi;
        _selectedCount = RangeHistogramMath.CountInRange(Data, _values[0], _values[1]);
        SyncThumbs(animate: animate);
        SyncLiveAttributes();
        InvalidateSurfaces();
        if (changed)
        {
            RangeChanged?.Invoke(_values[0], _values[1]);
        }
    }

    protected override void OnUnmount()
    {
        StopLoop();
        _dragPointerId = -1;
        _dragActive = false;
        _bandDragging = false;
        _dragIndex = -1;
    }

    protected override Node Build()
    {
        _buildCount++;
        var tokens = ArcThemeManager.Tokens;
        var data = Data ?? Array.Empty<double>();
        double step = EffectiveStep;
        int binCount = EffectiveBins;
        int minSteps = Math.Max(0, MinStepsBetweenThumbs);

        bool dataOrScaleChanged = !_initialized
            || !ReferenceEquals(_lastData, data)
            || _lastDataCount != data.Count
            || _lastPropMin != _minProp
            || _lastPropMax != _maxProp
            || _lastPropStep != step
            || _lastPropBins != binCount
            || _lastPropMinSteps != minSteps;

        if (dataOrScaleChanged)
        {
            _lastData = data;
            _lastDataCount = data.Count;
            _lastPropMin = _minProp;
            _lastPropMax = _maxProp;
            _lastPropStep = step;
            _lastPropBins = binCount;
            _lastPropMinSteps = minSteps;

            Recalculate(data, step, binCount);

            if (!_initialized)
            {
                _initialized = true;
                InitValues(data);
                _lastControlledLow = LowerValue;
                _lastControlledHigh = UpperValue;
                ResetThumbGoals();
                SyncThumbs(animate: false);
            }
            else
            {
                ReadValuesFromPropsOrExisting(data, useExistingFallback: true);
                _lastControlledLow = LowerValue;
                _lastControlledHigh = UpperValue;
                ResetThumbGoals();
                SyncThumbs(animate: false);
                _railRenderer.InvalidateBars();
            }
            _paintVersion++;
        }
        else if (LowerValue != _lastControlledLow || UpperValue != _lastControlledHigh)
        {
            _lastControlledLow = LowerValue;
            _lastControlledHigh = UpperValue;
            ReadValuesFromPropsOrExisting(data, useExistingFallback: true);
            SyncThumbs(animate: true);
            _paintVersion++;
        }

        if (Disabled && _dragActive)
        {
            CancelActiveDrag();
        }

        float chartH = MathF.Max(24f, float.IsFinite(HistogramHeight) ? HistogramHeight : RangeHistogramRailRenderer.DefaultChartHeight);
        float rowH = (float)tokens.ControlSizeSM;
        float totalRailH = chartH + rowH;
        _railHeight = totalRailH;

        bool visualChanged = !ReferenceEquals(_lastTokens, tokens)
            || !ReferenceEquals(_lastPropFormatter, ValueFormatter)
            || !string.Equals(_lastPropLabel, Label, StringComparison.Ordinal)
            || _lastPropShowMatchCount != ShowMatchCount
            || _lastPropChartH != chartH
            || _lastPropThumbD != EffectiveThumbDiameter
            || _lastPropTrackT != EffectiveTrackThickness
            || _lastPropBarGap != EffectiveBarGap;

        if (visualChanged)
        {
            _lastTokens = tokens;
            _lastPropFormatter = ValueFormatter;
            _lastPropLabel = Label;
            _lastPropShowMatchCount = ShowMatchCount;
            _lastPropChartH = chartH;
            _lastPropThumbD = EffectiveThumbDiameter;
            _lastPropTrackT = EffectiveTrackThickness;
            _lastPropBarGap = EffectiveBarGap;
            _paintVersion++;
        }

        _paintRailDelegate ??= PaintRailSurface;
        _paintHeaderDelegate ??= PaintHeaderSurface;
        _railBoxChangedDelegate ??= OnRailBoxChanged;

        var headerSurface = new DrawingSurface(_paintHeaderDelegate)
        {
            Ref = _headerRef,
            Height = RangeHistogramHeaderRenderer.HeaderHeight,
            PaintVersion = _paintVersion,
            Class = "block w-full pointer-events-none select-none",
            Style = FormattableString.Invariant($"height: {RangeHistogramHeaderRenderer.HeaderHeight:0.##}px;"),
        };
        headerSurface.Attributes["data-slot"] = "arc-range-histogram-header";
        headerSurface.Attributes["aria-hidden"] = "true";

        var railSurface = new DrawingSurface(_paintRailDelegate)
        {
            Ref = _railRef,
            Height = totalRailH,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            OnContentBoxChanged = _railBoxChangedDelegate,
            Class = ArcParts.Cn("block w-full select-none touch-none", Disabled ? "cursor-not-allowed" : "cursor-pointer"),
            Style = FormattableString.Invariant($"height: {totalRailH:0.##}px;"),
            OnPointerDown = OnRailPointerDown,
            OnPointerMove = OnRailPointerMove,
            OnPointerUp = OnRailPointerUp,
            OnPointerCancel = OnRailPointerCancel,
        };
        railSurface.Attributes["data-slot"] = "arc-range-histogram-surface";

        double pct0 = ToPosition(_values[0]) / RangeHistogramMath.TrackSpan * 100.0;
        double pct1 = ToPosition(_values[1]) / RangeHistogramMath.TrackSpan * 100.0;
        float trackCenterY = chartH + rowH * 0.5f;
        string loName = LowerThumbName ?? (string.IsNullOrEmpty(Label) ? "Minimum filter value" : $"{Label}, minimum");
        string hiName = UpperThumbName ?? (string.IsNullOrEmpty(Label) ? "Maximum filter value" : $"{Label}, maximum");

        var loThumb = new UIButton
        {
            Ref = _lowerThumbRef,
            Role = Role.Slider,
            Disabled = Disabled,
            Class = "pointer-events-none absolute size-6 -translate-x-1/2 -translate-y-1/2 rounded-pill border-0 bg-transparent p-0 outline-none",
            Style = FormattableString.Invariant($"left: {pct0:0.##}%; top: {trackCenterY:0.##}px;"),
            OnKeyDown = e => HandleThumbKey(e, 0),
            OnFocus = _ => OnThumbFocusChanged(0, true),
            OnBlur = _ => OnThumbFocusChanged(0, false),
        };
        loThumb.Attributes["type"] = "button";
        loThumb.Attributes["aria-label"] = loName;
        loThumb.Attributes["aria-valuemin"] = LowOf(0).ToString("R", CultureInfo.InvariantCulture);
        loThumb.Attributes["aria-valuemax"] = HighOf(0).ToString("R", CultureInfo.InvariantCulture);
        loThumb.Attributes["aria-valuenow"] = _values[0].ToString("R", CultureInfo.InvariantCulture);
        loThumb.Attributes["aria-valuetext"] = FormatValue(_values[0]);
        loThumb.Attributes["data-slot"] = "arc-range-histogram-lower";

        var hiThumb = new UIButton
        {
            Ref = _upperThumbRef,
            Role = Role.Slider,
            Disabled = Disabled,
            Class = "pointer-events-none absolute size-6 -translate-x-1/2 -translate-y-1/2 rounded-pill border-0 bg-transparent p-0 outline-none",
            Style = FormattableString.Invariant($"left: {pct1:0.##}%; top: {trackCenterY:0.##}px;"),
            OnKeyDown = e => HandleThumbKey(e, 1),
            OnFocus = _ => OnThumbFocusChanged(1, true),
            OnBlur = _ => OnThumbFocusChanged(1, false),
        };
        hiThumb.Attributes["type"] = "button";
        hiThumb.Attributes["aria-label"] = hiName;
        hiThumb.Attributes["aria-valuemin"] = LowOf(1).ToString("R", CultureInfo.InvariantCulture);
        hiThumb.Attributes["aria-valuemax"] = HighOf(1).ToString("R", CultureInfo.InvariantCulture);
        hiThumb.Attributes["aria-valuenow"] = _values[1].ToString("R", CultureInfo.InvariantCulture);
        hiThumb.Attributes["aria-valuetext"] = FormatValue(_values[1]);
        hiThumb.Attributes["data-slot"] = "arc-range-histogram-upper";

        var railWrap = new Div
        {
            Class = "relative w-full",
            Children = [railSurface, loThumb, hiThumb],
        };

        var root = ArcParts.Style(
            new Div
            {
                Ref = _rootRef,
                Role = Role.Group,
                Children = [headerSurface, railWrap],
            },
            "arc-range-histogram-slider",
            ArcParts.Cn("flex w-full flex-col gap-3", Disabled ? "opacity-50" : null),
            Class,
            Rest);

        if (!string.IsNullOrEmpty(Label))
        {
            root.Attributes["aria-label"] = Label;
        }
        root.Attributes["data-selected-count"] = _selectedCount.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-dragging"] = _dragActive ? "true" : "false";
        root.Attributes["data-lower-value"] = _values[0].ToString("R", CultureInfo.InvariantCulture);
        root.Attributes["data-upper-value"] = _values[1].ToString("R", CultureInfo.InvariantCulture);
        return root;
    }

    #region Scale, Domain & Value Helpers

    private double EffectiveStep => double.IsFinite(Step) && Step > 0.0 ? Step : 1.0;

    private int EffectiveBins => Math.Max(1, Bins);

    private double EffectiveThumbDiameter => double.IsFinite(ThumbDiameter) && ThumbDiameter > 0.0 ? ThumbDiameter : 22.0;

    private double EffectiveTrackThickness => double.IsFinite(TrackThickness) && TrackThickness > 0.0 ? TrackThickness : 4.0;

    private double EffectiveBarGap => double.IsFinite(BarGap) && BarGap >= 0.0 ? BarGap : 2.0;

    private double Span => _max - _min is var s && s > 0.0 ? s : 1.0;

    private double BinSpan => Span / EffectiveBins;

    private double Gap => Math.Max(0, MinStepsBetweenThumbs) * EffectiveStep;

    private double TrackLeft => EffectiveThumbDiameter * 0.5;

    private double TrackWidth => Math.Max(1.0, _railWidth - EffectiveThumbDiameter);

    private double TrackCenterY
    {
        get
        {
            double rowH = ArcThemeManager.Tokens.ControlSizeSM;
            double chartArea = Math.Max(0.0, _railHeight - rowH);
            return chartArea + (_railHeight - chartArea) * 0.5;
        }
    }

    private double ToPosition(double value) => (value - _min) / Span * RangeHistogramMath.TrackSpan;

    private double ValueAt(double position) => _min + position / RangeHistogramMath.TrackSpan * Span;

    private double ToPixel(double position) => TrackLeft + position / RangeHistogramMath.TrackSpan * TrackWidth;

    private double PixelToPosition(double x) => (x - TrackLeft) / TrackWidth * RangeHistogramMath.TrackSpan;

    private double LowOf(int index) => index == 1 ? _values[0] + Gap : _min;

    private double HighOf(int index) => index == 0 ? _values[1] - Gap : _max;

    private double Settle(int index, double input)
    {
        double snapped = RangeHistogramMath.Snap(Math.Clamp(input, _min, _max), _min, EffectiveStep, _decimals);
        double low = LowOf(index);
        double high = HighOf(index);
        return high < low ? low : Math.Clamp(snapped, low, high);
    }

    private string FormatValue(double value)
        => ValueFormatter is not null ? ValueFormatter(value) : RangeHistogramMath.FormatDefault(value, _decimals);

    private bool CanAnimate => IsMounted && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;

    private double NowSeconds => (Root?.Clock?.Now ?? TimeSpan.Zero).TotalSeconds;

    private void Recalculate(IReadOnlyList<double> data, double step, int binCount)
    {
        RangeHistogramMath.ComputeDomain(data, _minProp, _maxProp, step, out _min, out _max);
        _decimals = Math.Clamp(Math.Max(RangeHistogramMath.DecimalsOf(step), RangeHistogramMath.DecimalsOf(_min)), 0, 15);
        _counts = RangeHistogramMath.Histogram(data, _min, _max, binCount, out _tallest);
        _countsVersion++;
    }

    private void InitValues(IReadOnlyList<double> data)
    {
        double hi = Math.Max(_min, _max);
        double rawLow = LowerValue ?? DefaultLowerValue ?? _min;
        double rawHigh = UpperValue ?? DefaultUpperValue ?? hi;
        double low = Math.Clamp(double.IsFinite(rawLow) ? rawLow : _min, _min, hi);
        double high = Math.Clamp(double.IsFinite(rawHigh) ? rawHigh : hi, _min, hi);
        _values[0] = Math.Min(low, high);
        _values[1] = Math.Max(low, high);
        _selectedCount = RangeHistogramMath.CountInRange(data, _values[0], _values[1]);
    }

    private void ReadValuesFromPropsOrExisting(IReadOnlyList<double> data, bool useExistingFallback)
    {
        double hi = Math.Max(_min, _max);
        double fallbackLo = useExistingFallback ? _values[0] : (DefaultLowerValue ?? _min);
        double fallbackHi = useExistingFallback ? _values[1] : (DefaultUpperValue ?? hi);
        double low = Math.Clamp(LowerValue ?? fallbackLo, _min, hi);
        double high = Math.Clamp(UpperValue ?? fallbackHi, _min, hi);
        _values[0] = Math.Min(low, high);
        _values[1] = Math.Max(low, high);
        _selectedCount = RangeHistogramMath.CountInRange(data, _values[0], _values[1]);
    }

    private void ResetThumbGoals()
    {
        _thumbs[0].Goal = double.NaN;
        _thumbs[1].Goal = double.NaN;
    }

    private void SyncThumbs(bool animate)
    {
        double now = NowSeconds;
        bool anyStarted = false;
        for (int i = 0; i < 2; i++)
        {
            double target = ToPosition(_values[i]);
            if ((_dragActive && (_bandDragging || _dragIndex == i)) || _thumbs[i].Goal == target)
            {
                continue;
            }
            bool wasPlaced = !double.IsNaN(_thumbs[i].Goal);
            _thumbs[i].Goal = target;
            double from = _thumbs[i].Shown;
            _thumbs[i].Lag.Jump(0.0);
            if (!animate || !wasPlaced || !CanAnimate)
            {
                _thumbs[i].Position.Jump(target);
            }
            else
            {
                _thumbs[i].Position.Jump(from);
                _thumbs[i].Position.AnimateTo(now, target, RangeHistogramMath.ThumbSpring);
                anyStarted = true;
            }
        }
        if (anyStarted)
        {
            EnsureLoopRunning();
        }
    }

    private bool Commit(int index, double next)
    {
        if (_values[index] == next)
        {
            return false;
        }
        _values[index] = next;
        _selectedCount = RangeHistogramMath.CountInRange(Data, _values[0], _values[1]);
        SyncLiveAttributes();
        InvalidateHeaderPaint();
        RangeChanged?.Invoke(_values[0], _values[1]);
        return true;
    }

    private bool CommitPair(double nextLo, double nextHi)
    {
        if (_values[0] == nextLo && _values[1] == nextHi)
        {
            return false;
        }
        _values[0] = nextLo;
        _values[1] = nextHi;
        _selectedCount = RangeHistogramMath.CountInRange(Data, _values[0], _values[1]);
        SyncLiveAttributes();
        InvalidateHeaderPaint();
        RangeChanged?.Invoke(_values[0], _values[1]);
        return true;
    }

    private void RaiseCommitted()
        => ValueCommitted?.Invoke(_values[0], _values[1]);

    #endregion

    #region Painting & DOM Attribute Sync

    private void OnRailBoxChanged(Rect box, float scale)
    {
        if (box.Width > 1f)
        {
            _railWidth = box.Width;
        }
        if (box.Height > 1f)
        {
            _railHeight = box.Height;
        }
        InvalidateRailPaint();
    }

    private void PaintHeaderSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.Tokens;
        var box = ctx.ContentBox;
        string? matchText = null;
        if (ShowMatchCount && Data is { Count: > 0 } data)
        {
            matchText = string.Create(CultureInfo.InvariantCulture, $"({_selectedCount}/{data.Count})");
        }

        var state = new RangeHistogramHeaderRenderer.HeaderPaintState
        {
            Tokens = tokens,
            Label = Label,
            LowText = FormatValue(_values[0]),
            HighText = FormatValue(_values[1]),
            MatchCountText = matchText,
        };
        _headerRenderer.Render(ctx.DrawingContext, ctx.TextEngine, box, in state);
    }

    private void PaintRailSurface(DrawingSurfacePaintContext ctx)
    {
        _railPaintCount++;
        var tokens = ArcThemeManager.Tokens;
        var box = ctx.ContentBox;
        if (box.Width > 1f)
        {
            _railWidth = box.Width;
        }
        if (box.Height > 1f)
        {
            _railHeight = box.Height;
        }

        var state = new RangeHistogramRailRenderer.PaintState
        {
            Tokens = tokens,
            Counts = _counts,
            Tallest = _tallest,
            CountsVersion = _countsVersion,
            RowHeight = (float)tokens.ControlSizeSM,
            ThumbDiameter = (float)EffectiveThumbDiameter,
            TrackThickness = (float)EffectiveTrackThickness,
            BarGap = (float)EffectiveBarGap,
            Shown0 = _thumbs[0].Shown,
            Shown1 = _thumbs[1].Shown,
            Lift0 = _thumbs[0].Lift.Value,
            Lift1 = _thumbs[1].Lift.Value,
            GuideOpacity0 = _thumbs[0].GuideOpacity.Value,
            GuideScale0 = _thumbs[0].GuideScale.Value,
            GuideOpacity1 = _thumbs[1].GuideOpacity.Value,
            GuideScale1 = _thumbs[1].GuideScale.Value,
            LastActive = _lastActive,
            ShowRing0 = _focused[0] && _showRing[0],
            ShowRing1 = _focused[1] && _showRing[1],
        };

        _railRenderer.Render(ctx.DrawingContext, box, in state);
    }

    private void InvalidateRailPaint()
        => (_railRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidateHeaderPaint()
        => (_headerRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidateSurfaces()
    {
        InvalidateRailPaint();
        InvalidateHeaderPaint();
    }

    private void SyncLiveAttributes()
    {
        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("data-selected-count", _selectedCount.ToString(CultureInfo.InvariantCulture));
            rootEl.SetAttributeOverride("data-dragging", _dragActive ? "true" : "false");
            rootEl.SetAttributeOverride("data-lower-value", _values[0].ToString("R", CultureInfo.InvariantCulture));
            rootEl.SetAttributeOverride("data-upper-value", _values[1].ToString("R", CultureInfo.InvariantCulture));
        }

        if (_lowerThumbRef.Current is { } loEl)
        {
            loEl.SetAttributeOverride("aria-valuemin", LowOf(0).ToString("R", CultureInfo.InvariantCulture));
            loEl.SetAttributeOverride("aria-valuemax", HighOf(0).ToString("R", CultureInfo.InvariantCulture));
            loEl.SetAttributeOverride("aria-valuenow", _values[0].ToString("R", CultureInfo.InvariantCulture));
            loEl.SetAttributeOverride("aria-valuetext", FormatValue(_values[0]));
        }

        if (_upperThumbRef.Current is { } hiEl)
        {
            hiEl.SetAttributeOverride("aria-valuemin", LowOf(1).ToString("R", CultureInfo.InvariantCulture));
            hiEl.SetAttributeOverride("aria-valuemax", HighOf(1).ToString("R", CultureInfo.InvariantCulture));
            hiEl.SetAttributeOverride("aria-valuenow", _values[1].ToString("R", CultureInfo.InvariantCulture));
            hiEl.SetAttributeOverride("aria-valuetext", FormatValue(_values[1]));
        }
    }

    #endregion

    #region Motion & Lift / Guide Control

    private void SetLifted(int index, bool both = false)
    {
        double now = NowSeconds;
        bool full = CanAnimate;
        bool anyAnimating = false;

        for (int i = 0; i < 2; i++)
        {
            bool on = both || i == index;
            double liftTarget = on ? RangeHistogramMath.LiftScale : 1.0;
            if (full)
            {
                if (_thumbs[i].Lift.Target != liftTarget)
                {
                    _thumbs[i].Lift.AnimateTo(now, liftTarget, RangeHistogramMath.ThumbSpring);
                    anyAnimating = true;
                }
            }
            else
            {
                _thumbs[i].Lift.Jump(liftTarget);
            }

            double guideOpacityTarget = on ? 1.0 : 0.0;
            double guideScaleTarget = on ? 1.0 : RangeHistogramMath.GuideRestScale;
            if (!full)
            {
                _thumbs[i].GuideOpacity.Jump(guideOpacityTarget);
                _thumbs[i].GuideScale.Jump(1.0);
            }
            else if (_thumbs[i].GuideOpacity.Target != guideOpacityTarget)
            {
                _thumbs[i].GuideOpacity.AnimateTo(now, guideOpacityTarget, RangeHistogramMath.GuideFadeDurationSec, useEnterCurve: false);
                _thumbs[i].GuideScale.AnimateTo(now, guideScaleTarget, RangeHistogramMath.GuideRiseDurationSec, useEnterCurve: true);
                anyAnimating = true;
            }
        }

        if (anyAnimating)
        {
            EnsureLoopRunning();
        }
        InvalidateRailPaint();
    }

    private void EnsureLoopRunning()
    {
        if (_loopTimer is not null || !IsMounted)
        {
            return;
        }
        if (Root?.Clock is { } clock)
        {
            _tickDelegate ??= OnMotionTick;
            _loopTimer = clock.Schedule(s_frameInterval, _tickDelegate);
        }
    }

    private void StopLoop()
    {
        _loopTimer?.Dispose();
        _loopTimer = null;
    }

    private void OnMotionTick()
    {
        _loopTimer = null;
        if (!IsMounted)
        {
            return;
        }

        double now = NowSeconds;
        bool stillRunning = false;
        for (int i = 0; i < 2; i++)
        {
            _thumbs[i].Position.Step(now, restDelta: 0.05, restSpeed: 0.25);
            _thumbs[i].Lag.Step(now, restDelta: 0.05, restSpeed: 0.25);
            _thumbs[i].Lift.Step(now, restDelta: 0.001, restSpeed: 0.005);
            _thumbs[i].GuideOpacity.Step(now);
            _thumbs[i].GuideScale.Step(now);
            if (_thumbs[i].IsAnimating)
            {
                stillRunning = true;
            }
        }

        InvalidateRailPaint();

        if (stillRunning)
        {
            EnsureLoopRunning();
        }
    }

    #endregion

    #region Pointer Interaction (Thumb Drag, Click-to-Jump, Stacked Pick, Band Drag)

    private bool TryLocalPoint(PointerEvent e, out Point local)
    {
        if (_railRef.Current is { IsAttached: true } el)
        {
            var rect = el.GetBoundingClientRect();
            if (rect.Width > 1f) _railWidth = rect.Width;
            if (rect.Height > 1f) _railHeight = rect.Height;
            local = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
            return true;
        }
        local = default;
        return false;
    }

    private double EventTimeMs(PointerEvent e)
        => e.Timestamp > TimeSpan.Zero ? e.Timestamp.TotalMilliseconds : (Root?.Clock?.Now ?? TimeSpan.Zero).TotalMilliseconds;

    private int Nearest(double position)
    {
        double pos0 = ToPosition(_values[0]);
        double low = Math.Abs(position - pos0);
        double high = Math.Abs(position - ToPosition(_values[1]));
        if (low == high)
        {
            return position < pos0 ? 0 : 1;
        }
        return low < high ? 0 : 1;
    }

    private bool IsOverThumb(int index, Point local)
    {
        double reach = EffectiveThumbDiameter * 0.5 + RangeHistogramMath.ThumbReach;
        double dx = local.X - ToPixel(_thumbs[index].Shown);
        double dy = local.Y - TrackCenterY;
        return dx * dx + dy * dy <= reach * reach;
    }

    private int GrabbedThumb(Point local)
    {
        int other = 1 - _lastActive;
        return IsOverThumb(_lastActive, local)
            ? _lastActive
            : IsOverThumb(other, local) ? other : -1;
    }

    private void FocusThumb(int index, bool showRing)
    {
        _pointerFocusing = !showRing;
        try
        {
            var el = index == 0 ? _lowerThumbRef.Current : _upperThumbRef.Current;
            el?.Focus();
        }
        finally
        {
            _pointerFocusing = false;
        }
        _showRing[index] = showRing;
        InvalidateRailPaint();
    }

    private void OnThumbFocusChanged(int index, bool focused)
    {
        _focused[index] = focused;
        if (!focused)
        {
            _showRing[index] = false;
        }
        else if (!_pointerFocusing)
        {
            // Keyboard / Tab focus reveals the focus ring; pointer focus remains quiet until a key press.
            _showRing[index] = true;
        }
        InvalidateRailPaint();
    }

    private void OnRailPointerDown(PointerEvent e)
    {
        if (Disabled)
        {
            return;
        }
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left)
        {
            return;
        }
        if (!TryLocalPoint(e, out Point local))
        {
            return;
        }

        double at = PixelToPosition(local.X);
        int grabbed = GrabbedThumb(local);
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
        e.PreventDefault();

        _dragPointerId = e.PointerId;
        _dragActive = true;
        _bandDragging = false;
        _dragIndex = -1;
        _dragGrab = 0.0;
        _dragStartX = local.X;
        _dragRaw = at;
        _velocityTracker.Reset();

        double timeMs = EventTimeMs(e);

        // Band drag when Shift is held or AllowBandDrag is enabled and press is strictly inside the active range away from thumbs
        double pos0 = _thumbs[0].Shown;
        double pos1 = _thumbs[1].Shown;
        if (grabbed < 0 && (AllowBandDrag || e.Modifiers.HasFlag(KeyModifiers.Shift)) && at > pos0 && at < pos1)
        {
            BeginBandDrag(at, timeMs);
            return;
        }

        // Stacked thumbs wait for 2px of movement to know which direction the pointer intends
        if (grabbed >= 0 && _values[1] - _values[0] <= Gap)
        {
            FocusThumb(grabbed, showRing: false);
            SyncLiveAttributes();
            return;
        }

        int index = grabbed >= 0 ? grabbed : Nearest(at);
        BeginThumbDrag(index, at, press: grabbed < 0, timeMs);
        _velocityTracker.Add(timeMs, _thumbs[index].Position.Value);
    }

    private void BeginThumbDrag(int index, double at, bool press, double timeMs)
    {
        double from = _thumbs[index].Shown;
        _dragIndex = index;
        _dragGrab = press ? 0.0 : at - from;
        _thumbs[index].Lag.Jump(0.0);
        _thumbs[index].Position.Jump(from);
        _lastActive = index;
        FocusThumb(index, showRing: false);
        SetLifted(index);
        SyncLiveAttributes();
        if (press)
        {
            FollowThumb(at, timeMs, press: true);
        }
    }

    private void BeginBandDrag(double at, double timeMs)
    {
        _bandDragging = true;
        _bandAnchorAt = at;
        _bandStartPos0 = _thumbs[0].Shown;
        _bandStartPos1 = _thumbs[1].Shown;
        _bandRawDelta = 0.0;
        for (int i = 0; i < 2; i++)
        {
            double shown = _thumbs[i].Shown;
            _thumbs[i].Lag.Jump(0.0);
            _thumbs[i].Position.Jump(shown);
        }
        SetLifted(-1, both: true);
        SyncLiveAttributes();
        _velocityTracker.Add(timeMs, 0.0);
    }

    private void FollowThumb(double at, double timeMs, bool press = false)
    {
        int index = _dragIndex;
        if (index < 0)
        {
            return;
        }

        double width = TrackWidth;
        bool full = CanAnimate;
        double raw = at - _dragGrab;
        double low = ToPosition(LowOf(index));
        double high = ToPosition(HighOf(index));
        double edge = Math.Clamp(raw, Math.Min(low, high), Math.Max(low, high));
        double placed = full
            ? edge + RangeHistogramMath.Rubber((raw - edge) / RangeHistogramMath.TrackSpan * width, RangeHistogramMath.Stretch) / width * RangeHistogramMath.TrackSpan
            : edge;

        if (press && full)
        {
            double from = _thumbs[index].Position.Value;
            _thumbs[index].Position.Jump(placed);
            _thumbs[index].Lag.Jump(from - placed);
            _thumbs[index].Lag.AnimateTo(NowSeconds, 0.0, RangeHistogramMath.ThumbSpring);
            EnsureLoopRunning();
        }
        else
        {
            _thumbs[index].Position.Jump(placed);
        }

        _dragRaw = raw;
        _velocityTracker.Add(timeMs, placed);
        Commit(index, Settle(index, ValueAt(raw)));
        InvalidateRailPaint();
    }

    private void FollowBand(double at, double timeMs)
    {
        double width = TrackWidth;
        bool full = CanAnimate;
        double rawDelta = at - _bandAnchorAt;
        double minDelta = -_bandStartPos0;
        double maxDelta = RangeHistogramMath.TrackSpan - _bandStartPos1;
        double clampedDelta = Math.Clamp(rawDelta, minDelta, maxDelta);
        double placedDelta = full
            ? clampedDelta + RangeHistogramMath.Rubber((rawDelta - clampedDelta) / RangeHistogramMath.TrackSpan * width, RangeHistogramMath.Stretch) / width * RangeHistogramMath.TrackSpan
            : clampedDelta;

        _thumbs[0].Position.Jump(_bandStartPos0 + placedDelta);
        _thumbs[1].Position.Jump(_bandStartPos1 + placedDelta);
        _bandRawDelta = rawDelta;
        _velocityTracker.Add(timeMs, placedDelta);

        double rangeSpan = _values[1] - _values[0];
        double wantedLo = ValueAt(_bandStartPos0 + clampedDelta);
        double snappedLo = RangeHistogramMath.Snap(Math.Clamp(wantedLo, _min, Math.Max(_min, _max - rangeSpan)), _min, EffectiveStep, _decimals);
        double snappedHi = Math.Round(Math.Clamp(snappedLo + rangeSpan, _min, _max), _decimals);
        snappedLo = Math.Round(Math.Max(_min, snappedHi - rangeSpan), _decimals);
        CommitPair(snappedLo, snappedHi);
        InvalidateRailPaint();
    }

    private void OnRailPointerMove(PointerEvent e)
    {
        if (Disabled || !_dragActive || e.PointerId != _dragPointerId)
        {
            return;
        }
        if (!TryLocalPoint(e, out Point local))
        {
            return;
        }

        double at = PixelToPosition(local.X);
        double timeMs = EventTimeMs(e);

        if (_bandDragging)
        {
            FollowBand(at, timeMs);
            return;
        }

        if (_dragIndex < 0)
        {
            double dx = local.X - _dragStartX;
            if (Math.Abs(dx) < RangeHistogramMath.StackedPickDistance)
            {
                return;
            }
            BeginThumbDrag(dx < 0.0 ? 0 : 1, at - dx / TrackWidth * RangeHistogramMath.TrackSpan, press: false, timeMs);
        }

        FollowThumb(at, timeMs);
    }

    private void OnRailPointerUp(PointerEvent e)
    {
        if (!_dragActive || e.PointerId != _dragPointerId)
        {
            return;
        }
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        EndDrag(EventTimeMs(e), release: true);
    }

    private void OnRailPointerCancel(PointerEvent e)
    {
        if (!_dragActive || e.PointerId != _dragPointerId)
        {
            return;
        }
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        EndDrag(0.0, release: false);
    }

    private void CancelActiveDrag()
    {
        EndDrag(0.0, release: false);
    }

    private void EndDrag(double timeMs, bool release)
    {
        bool wasBand = _bandDragging;
        int index = _dragIndex;
        _dragActive = false;
        _bandDragging = false;
        _dragPointerId = -1;
        _dragIndex = -1;

        if (wasBand)
        {
            EndBandDrag(timeMs, release);
            return;
        }

        if (index < 0)
        {
            SyncLiveAttributes();
            return;
        }

        double pointerVelocity = release ? _velocityTracker.Velocity(timeMs) : 0.0;
        double springVelocity = pointerVelocity + _thumbs[index].Lag.Velocity;
        double binPosition = RangeHistogramMath.TrackSpan / EffectiveBins;
        double carry = release && CanAnimate
            ? Math.Clamp(RangeHistogramMath.Project(pointerVelocity), -binPosition, binPosition)
            : 0.0;
        double landing = Math.Clamp(_dragRaw + carry, 0.0, RangeHistogramMath.TrackSpan);
        double wanted = ValueAt(landing);

        if (SnapToBins)
        {
            double edge = _min + Math.Floor((wanted - _min) / BinSpan + 0.5) * BinSpan;
            if (Math.Abs(ToPosition(edge) - landing) / RangeHistogramMath.TrackSpan * TrackWidth <= RangeHistogramMath.BinSnapPixels)
            {
                wanted = edge;
            }
        }

        double next = Settle(index, wanted);
        double from = _thumbs[index].Shown;
        double target = ToPosition(next);
        _thumbs[index].Lag.Jump(0.0);
        _thumbs[index].Position.Jump(from);
        _thumbs[index].Goal = target;

        if (CanAnimate)
        {
            _thumbs[index].Position.AnimateTo(NowSeconds, target, RangeHistogramMath.ThumbSpring, springVelocity);
            EnsureLoopRunning();
        }
        else
        {
            _thumbs[index].Position.Jump(target);
        }

        Commit(index, next);
        SetLifted(-1);
        SyncLiveAttributes();
        InvalidateRailPaint();
        RaiseCommitted();
    }

    private void EndBandDrag(double timeMs, bool release)
    {
        double velocity = release ? _velocityTracker.Velocity(timeMs) : 0.0;
        double binPosition = RangeHistogramMath.TrackSpan / EffectiveBins;
        double carry = release && CanAnimate
            ? Math.Clamp(RangeHistogramMath.Project(velocity), -binPosition, binPosition)
            : 0.0;

        double minDelta = -_bandStartPos0;
        double maxDelta = RangeHistogramMath.TrackSpan - _bandStartPos1;
        double landingDelta = Math.Clamp(_bandRawDelta + carry, minDelta, maxDelta);

        double rangeSpan = _values[1] - _values[0];
        double wantedLo = ValueAt(_bandStartPos0 + landingDelta);
        if (SnapToBins)
        {
            double edge = _min + Math.Floor((wantedLo - _min) / BinSpan + 0.5) * BinSpan;
            double edgePos = ToPosition(edge);
            if (Math.Abs(edgePos - (_bandStartPos0 + landingDelta)) / RangeHistogramMath.TrackSpan * TrackWidth <= RangeHistogramMath.BinSnapPixels)
            {
                wantedLo = edge;
            }
        }

        double nextLo = RangeHistogramMath.Snap(Math.Clamp(wantedLo, _min, Math.Max(_min, _max - rangeSpan)), _min, EffectiveStep, _decimals);
        double nextHi = Math.Round(Math.Clamp(nextLo + rangeSpan, _min, _max), _decimals);
        nextLo = Math.Round(Math.Max(_min, nextHi - rangeSpan), _decimals);

        double now = NowSeconds;
        double[] targets = [ToPosition(nextLo), ToPosition(nextHi)];
        for (int i = 0; i < 2; i++)
        {
            double from = _thumbs[i].Shown;
            _thumbs[i].Lag.Jump(0.0);
            _thumbs[i].Position.Jump(from);
            _thumbs[i].Goal = targets[i];
            if (CanAnimate)
            {
                _thumbs[i].Position.AnimateTo(now, targets[i], RangeHistogramMath.ThumbSpring, velocity);
            }
            else
            {
                _thumbs[i].Position.Jump(targets[i]);
            }
        }

        if (CanAnimate)
        {
            EnsureLoopRunning();
        }

        CommitPair(nextLo, nextHi);
        SetLifted(-1);
        SyncLiveAttributes();
        InvalidateRailPaint();
        RaiseCommitted();
    }

    #endregion

    #region Keyboard Interaction

    private void HandleThumbKey(KeyEvent e, int index)
    {
        if (Disabled)
        {
            return;
        }

        double nowVal = _values[index];
        bool large = e.Modifiers.HasFlag(KeyModifiers.Shift);
        double wanted;
        switch (e.Key)
        {
            case "ArrowRight" or "ArrowUp":
                wanted = large ? RangeHistogramMath.EdgeFrom(nowVal, _min, BinSpan, 1) : nowVal + EffectiveStep;
                break;
            case "ArrowLeft" or "ArrowDown":
                wanted = large ? RangeHistogramMath.EdgeFrom(nowVal, _min, BinSpan, -1) : nowVal - EffectiveStep;
                break;
            case "PageUp":
                wanted = RangeHistogramMath.EdgeFrom(nowVal, _min, BinSpan, 1);
                break;
            case "PageDown":
                wanted = RangeHistogramMath.EdgeFrom(nowVal, _min, BinSpan, -1);
                break;
            case "Home":
                wanted = LowOf(index);
                break;
            case "End":
                wanted = HighOf(index);
                break;
            default:
                return;
        }

        e.PreventDefault();
        _lastActive = index;
        _focused[index] = true;
        _showRing[index] = true;

        double next = Settle(index, wanted);
        if (next == nowVal)
        {
            // At a limit, strain toward the pressed direction and spring home on Morph.
            int toward = Math.Sign(wanted - nowVal);
            if (toward != 0 && CanAnimate && !double.IsNaN(_thumbs[index].Goal))
            {
                double kickVel = toward * RangeHistogramMath.BumpSpeed / TrackWidth * RangeHistogramMath.TrackSpan;
                _thumbs[index].Position.AnimateTo(NowSeconds, _thumbs[index].Goal, RangeHistogramMath.KickSpring, kickVel);
                EnsureLoopRunning();
            }
            InvalidateRailPaint();
            return;
        }

        Commit(index, next);
        SyncThumbs(animate: true);
        InvalidateSurfaces();
        RaiseCommitted();
    }

    #endregion

    #region Internal Diagnostics (for Fidelity Tests)

    internal int BuildCount => _buildCount;
    internal int RailPaintCount => _railPaintCount;
    internal double CurrentLower => _values[0];
    internal double CurrentUpper => _values[1];
    internal int SelectedCount => _selectedCount;
    internal double ScaleMinimum => _min;
    internal double ScaleMaximum => _max;
    internal IReadOnlyList<int> Counts => _counts;
    internal int Tallest => _tallest;
    internal double ShownPosition(int index) => _thumbs[index].Shown;
    internal double LiftOf(int index) => _thumbs[index].Lift.Value;
    internal (double Position, double Opacity, double Scale) GuideOf(int index)
        => (_thumbs[index].Shown, _thumbs[index].GuideOpacity.Value, _thumbs[index].GuideScale.Value);
    internal bool IsMotionRunning => _loopTimer is not null || _thumbs[0].IsAnimating || _thumbs[1].IsAnimating;
    internal VectorPath? BarsPath => _railRenderer.BarsPath;

    #endregion
}
