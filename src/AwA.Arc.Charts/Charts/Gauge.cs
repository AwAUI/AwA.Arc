using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// High-performance 1:1 port of official <c>TKCode.Arc/Charts/Gauge</c> built on a retained
/// <see cref="DrawingSurface"/> with zero per-frame DOM rebuilds.
/// Supports configurable radial sweep angles (270° Arc default, 220° classic, 180° semi-circle),
/// rounded-cap track &amp; leading-cap fade-in, named <see cref="GaugeThreshold"/> bands with
/// optional color bands and radial scale ticks, target benchmark marker, needle indicator,
/// spring-animated value sweep &amp; rolling-digit counter, perceptually uniform OKLab color
/// transitions triggered exactly when the moving count crosses a threshold boundary, BlurSwap
/// status/caption lines, interactive pointer hover inspection, Light/Dark OKLCH tokens, and
/// Full/Reduced/Off motion compliance.
/// </summary>
public sealed partial class Gauge : Component
{
    private readonly GaugeEngine _engine = new();
    private readonly GaugeRenderer _renderer = new();
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();

    private double _min;
    private double _max = 100.0;
    private float _size = (float)GaugeMath.DefaultDialMaxWidth;
    private float? _explicitStrokeWidth;
    private IList<GaugeThreshold> _thresholds = new List<GaugeThreshold>();

    // Cached delegates & loop timer (zero per-frame allocations)
    private IDisposable? _loopTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private Action<Rect, float>? _boxChangedDelegate;
    private Action? _tickDelegate;

    private GaugeMath.DialGeometry _geometry;
    private Rect _surfaceBox;
    private bool _isFocused;
    private bool _focusVisible;
    private int _paintVersion;

    // Plain-field prop change snapshots (zero State<T> writes inside Build!)
    private bool _initialized;
    private double _lastPropValue;
    private bool _hasLiveValueOverride;
    private ArcDesignTokens? _lastTokens;
    private ArcMotionLevel _lastMotionLevel = ArcMotionLevel.Full;
    private int _lastThresholdsHash;
    private int _lastThresholdsCount = -1;
    private int _lastVisualConfigHash;

    // ---- Public API (100% Backward Compatible + Full Official TKCode.Arc API) ----------------

    /// <summary>Current reading between <see cref="Min"/> and <see cref="Max"/>.</summary>
    public double Value { get; set; }

    /// <summary>Lower bound of the scale (default 0).</summary>
    public double Min { get => _min; set => _min = value; }

    /// <summary>Alias for <see cref="Min"/> matching official <c>TKCode.Arc.Gauge.Minimum</c>.</summary>
    public double Minimum { get => _min; set => _min = value; }

    /// <summary>Upper bound of the scale (default 100).</summary>
    public double Max { get => _max; set => _max = value; }

    /// <summary>Alias for <see cref="Max"/> matching official <c>TKCode.Arc.Gauge.Maximum</c>.</summary>
    public double Maximum { get => _max; set => _max = value; }

    /// <summary>What is measured (e.g. "Disk usage", "CPU"); shown under the ring and used as the accessible name.</summary>
    public string? Label { get; set; }

    /// <summary>Optional secondary caption line below <see cref="Label"/> (e.g. "360 of 500 GB").</summary>
    public string? Detail { get; set; }

    /// <summary>
    /// Optional unit suffix displayed baseline-aligned beside the value (e.g. "%", "ms", " GB").
    /// When omitted or "%", the gauge displays whole percentages (1:1 with TKCode.Arc); when set to another
    /// unit (or empty string with <see cref="ShowAsPercent"/> unset), displays the raw reading.
    /// </summary>
    public string? Unit { get; set; }

    /// <summary>Dial width in logical pixels (default 176, matching TKCode.Arc <c>DialMaxWidth</c>).</summary>
    public float Size
    {
        get => _size;
        set => _size = value;
    }

    /// <summary>Alias for <see cref="Size"/> matching official <c>TKCode.Arc</c> <c>DialMaxWidth</c>.</summary>
    public double DialMaxWidth
    {
        get => _size;
        set => _size = (float)value;
    }

    /// <summary>
    /// Ring stroke thickness in logical pixels. When unset, scales proportionally from
    /// <see cref="RingThickness"/> (default 9 in the 100-wide viewBox => 15.84 px at 176 px).
    /// </summary>
    public float StrokeWidth
    {
        get => _explicitStrokeWidth ?? (float)(RingThickness * (MathF.Max(64f, _size) / (float)GaugeMath.ViewBoxWidth));
        set => _explicitStrokeWidth = value;
    }

    /// <summary>Alias for <see cref="StrokeWidth"/>.</summary>
    public float Thickness
    {
        get => StrokeWidth;
        set => _explicitStrokeWidth = value;
    }

    /// <summary>Ring stroke width in the 100-wide viewBox when <see cref="StrokeWidth"/> is not explicitly set (default 9).</summary>
    public double RingThickness { get; set; } = GaugeMath.DefaultRingThickness;

    /// <summary>Semantic tone when no threshold band applies (default <see cref="GaugeTone.Accent"/>).</summary>
    public GaugeTone Tone { get; set; } = GaugeTone.Accent;

    /// <summary>
    /// Named threshold bands; the highest band reached by the live value sets the ring's OKLab color
    /// and status subtitle. Supports both collection-initializer and list-assignment syntax.
    /// </summary>
    public IList<GaugeThreshold> Thresholds
    {
        get => _thresholds;
        set => _thresholds = value ?? new List<GaugeThreshold>();
    }

    /// <summary>Optional explicit progress arc color override (overrides <see cref="Tone"/> and threshold colors).</summary>
    public Color? FillColor { get; set; }

    /// <summary>Optional background track color override (defaults to TKCode.Arc's 13% opacity ring color).</summary>
    public Color? TrackColor { get; set; }

    /// <summary>Total radial arc sweep in degrees (default 270°, supports 180° semi-circle, 220° radial, up to 360°).</summary>
    public double SweepAngle { get; set; } = GaugeMath.DefaultSweepAngle;

    /// <summary>Optional start angle in degrees clockwise from 12 o'clock (null centers the arc symmetrically over the top).</summary>
    public double? StartAngle { get; set; }

    /// <summary>Draws subtle colored threshold zone bands and boundary ticks along the track when <see cref="Thresholds"/> are defined.</summary>
    public bool ShowThresholdBands { get; set; }

    /// <summary>Draws delicate radial scale ticks along the inner edge of the arc (including major ticks at threshold boundaries).</summary>
    public bool ShowTicks { get; set; }

    /// <summary>Number of scale tick divisions drawn when <see cref="ShowTicks"/> is true (default 10).</summary>
    public int TickCount { get; set; } = 10;

    /// <summary>Optional target / benchmark value in [<see cref="Min"/>, <see cref="Max"/>] rendered as a crisp notch across the ring.</summary>
    public double? Target { get; set; }

    /// <summary>Draws a precision needle / pointer indicator riding the animated sweep angle.</summary>
    public bool ShowNeedle { get; set; }

    /// <summary>
    /// Explicitly chooses percentage readout (0..100%) vs raw value readout. When null (default),
    /// shows percentages when <see cref="Unit"/> is null or "%", and raw values for custom units.
    /// </summary>
    public bool? ShowAsPercent { get; set; }

    /// <summary>Optional custom formatter for the centered numeric readout.</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>Vertical space between the bottom of the dial and the caption (default 10 px).</summary>
    public double CaptionGap { get; set; } = GaugeMath.DefaultCaptionGap;

    /// <summary>Plays the slower critically-damped first-view reveal sweep on mount under Full motion (default true).</summary>
    public bool AnimateOnMount { get; set; } = true;

    /// <summary>Enables interactive pointer hover inspection along the radial arc (default true, zero DOM rebuilds).</summary>
    public bool AllowHoverInspect { get; set; } = true;

    /// <summary>Shows the interactive hover inspection tooltip along the radial arc (default true).</summary>
    public bool ShowTooltip { get; set; } = true;

    /// <summary>Shows a compact threshold band legend beneath the dial when thresholds are configured (default false).</summary>
    public bool ShowLegend { get; set; }

    /// <summary>Raised when pointer hover inspection enters, moves along, or leaves the arc.</summary>
    public Action<GaugeInspectInfo?>? OnInspectChanged { get; set; }

    /// <summary>Additional Tailwind CSS classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Diagnostic & Programmatic Inspection Surface ----------------------------------------

    /// <summary>Number of times <see cref="Build"/> executed (strictly constant across animation frames and hover).</summary>
    public int BuildCount { get; private set; }

    /// <summary>Number of times the retained <see cref="DrawingSurface"/> painted.</summary>
    public int PaintCount { get; private set; }

    /// <summary>Whole percentage of the range once settled (0–100, matching TKCode.Arc <c>Percent</c>).</summary>
    public int Percent => _initialized
        ? _engine.Percent
        : ComputeSettledPercent();

    /// <summary>The threshold band the current <see cref="Value"/> falls in (null if none apply).</summary>
    public GaugeThreshold? CurrentThreshold => _engine.CurrentThreshold;

    /// <summary>Accessible value summary (e.g. "72%, Filling up" or "72%").</summary>
    public string ValueText => _engine.ValueText;

    /// <summary>Current animated ring sweep fraction (0..1).</summary>
    public double DrawnSweep => _engine.DrawnSweep;

    /// <summary>Current animated display value in gauge units.</summary>
    public double DisplayValue => _engine.LiveDisplayValue;

    /// <summary>Current digits text shown on screen.</summary>
    public string DigitsText => _engine.DigitsText;

    /// <summary>Current threshold status label shown on screen (empty until first fill lands).</summary>
    public string StatusText => _engine.StatusText;

    /// <summary>Live OKLab-interpolated ring stroke color.</summary>
    public Color CurrentRingColor => _engine.CurrentRingColor;

    /// <summary>Live OKLab-interpolated status text color.</summary>
    public Color CurrentTextColor => _engine.CurrentTextColor;

    /// <summary>Center of the dial in local surface coordinates.</summary>
    public Point DialCenter => _renderer.LastDialCenter != default
        ? _renderer.LastDialCenter
        : new Point(_geometry.CenterX, _geometry.CenterY);

    /// <summary>Last painted ink bounding box of the numeric readout and unit.</summary>
    public Rect ReadoutInk => _renderer.LastReadoutInk;

    /// <summary>Current pointer hover inspection reading, or null when not hovering the arc.</summary>
    public GaugeInspectInfo? HoveredInfo => _engine.HoveredInfo;

    /// <summary>True while the animation clock is scheduled or any spring/tween is in motion.</summary>
    public bool IsAnimating => _loopTimer is not null || _engine.IsMoving;

    /// <summary>Replays the official first-view fill reveal animation with zero DOM rebuilds.</summary>
    public void PlayReveal()
    {
        var tokens = ArcThemeManager.PeekTokens();
        var motion = EffectiveMotionLevel;
        _engine.PlayReveal(tokens, motion);
        SyncLiveAttributes();
        InvalidateSurface();
        if (_engine.IsMoving)
        {
            EnsureLoop();
        }
        else
        {
            StopLoop();
        }
    }

    /// <summary>Updates the displayed value directly on the retained surface with ZERO DOM rebuilds.</summary>
    public void SetValue(double nextValue)
    {
        _hasLiveValueOverride = true;
        var tokens = ArcThemeManager.PeekTokens();
        var motion = EffectiveMotionLevel;
        _engine.SetValueLive(nextValue, tokens, motion);
        SyncLiveAttributes();
        InvalidateSurface();
        if (_engine.IsMoving)
        {
            EnsureLoop();
        }
        else
        {
            StopLoop();
        }
    }

    /// <summary>Performs a polar arc hit test at <paramref name="localPoint"/> in surface coordinates.</summary>
    public bool HitTestLocal(Point localPoint, out double fraction, out Point ringPoint)
        => GaugeMath.TryPolarHitTest(localPoint, in _geometry, out fraction, out ringPoint);

    // ---- Lifecycle ---------------------------------------------------------------------------

    protected override void OnUnmount()
    {
        StopLoop();
        _isFocused = false;
        _focusVisible = false;
        _engine.ClearHover(ArcMotionLevel.Off);
    }

    protected override Node Build()
    {
        BuildCount++;

        var tokens = ArcThemeManager.Tokens;
        var motion = ArcThemeManager.MotionLevel;
        bool themeChanged = _initialized && !ReferenceEquals(_lastTokens, tokens);
        bool motionChanged = _initialized && motion != _lastMotionLevel;
        _lastTokens = tokens;
        _lastMotionLevel = motion;

        int thresholdsHash = ComputeThresholdsHash(_thresholds);
        bool thresholdsChanged = !_initialized
            || _lastThresholdsCount != _thresholds.Count
            || _lastThresholdsHash != thresholdsHash;
        if (thresholdsChanged)
        {
            _lastThresholdsCount = _thresholds.Count;
            _lastThresholdsHash = thresholdsHash;
            _engine.SyncThresholds(_thresholds);
        }

        bool propValueChanged = !_initialized || !Value.Equals(_lastPropValue);
        if (propValueChanged)
        {
            _lastPropValue = Value;
            _hasLiveValueOverride = false;
        }
        double effectiveValue = _hasLiveValueOverride ? _engine.Value : Value;

        _engine.Sync(
            value: effectiveValue,
            min: _min,
            max: _max,
            tone: Tone,
            fillColor: FillColor,
            label: Label,
            detail: Detail,
            unit: Unit,
            showAsPercent: ShowAsPercent,
            valueFormatter: ValueFormatter,
            tokens: tokens,
            motion: motion,
            animateOnMount: AnimateOnMount,
            isMounted: IsMounted,
            thresholdsChanged: thresholdsChanged,
            themeChanged: themeChanged);

        if (motionChanged && motion != ArcMotionLevel.Full)
        {
            _engine.SettleAll(tokens, motion);
            StopLoop();
        }

        bool hasLabel = !string.IsNullOrEmpty(Label);
        bool hasDetail = !string.IsNullOrEmpty(Detail);
        _geometry = GaugeMath.ComputeGeometry(
            dialWidth: _size,
            explicitStrokePx: _explicitStrokeWidth,
            ringThicknessViewBox: RingThickness,
            sweepAngleDeg: SweepAngle,
            explicitStartAngle: StartAngle,
            captionGap: CaptionGap,
            hasLabel: hasLabel,
            hasDetail: hasDetail,
            tokens: tokens);

        int visualHash = ComputeVisualConfigHash(in _geometry);
        if (!_initialized || themeChanged || motionChanged || thresholdsChanged || visualHash != _lastVisualConfigHash)
        {
            _lastVisualConfigHash = visualHash;
            _paintVersion++;
        }
        else
        {
            // Value / tone / color / label update in Build should always repaint surface
            _paintVersion++;
        }

        _initialized = true;

        if (IsMounted && _engine.IsMoving)
        {
            EnsureLoop();
        }
        else if (!_engine.IsMoving)
        {
            StopLoop();
        }

        UseEffect(() =>
        {
            if (_engine.IsMoving)
            {
                EnsureLoop();
            }
            return null;
        });

        _paintDelegate ??= PaintSurface;
        _boxChangedDelegate ??= OnBoxChanged;

        string surfaceStyle = string.Format(
            CultureInfo.InvariantCulture,
            "width: {0:0.##}px; height: {1:0.##}px;",
            _geometry.SurfaceWidth,
            _geometry.SurfaceHeight);

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Width = _geometry.SurfaceWidth,
            Height = _geometry.SurfaceHeight,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            OnContentBoxChanged = _boxChangedDelegate,
            Style = surfaceStyle,
            Class = "block shrink-0 select-none outline-none cursor-default",
            OnPointerMove = OnSurfacePointerMove,
            OnPointerLeave = OnSurfacePointerLeave,
            OnFocus = OnSurfaceFocus,
            OnBlur = OnSurfaceBlur,
        };
        surface.Attributes["data-slot"] = "arc-gauge-surface";

        if ((!AllowHoverInspect || !ShowTooltip) && _engine.HoveredInfo is not null)
        {
            _engine.ClearHover(ArcMotionLevel.Off);
        }

        var rootChildren = new NodeList(ShowLegend ? 2 : 1) { surface };
        if (ShowLegend && _engine.SortedBands.Count > 0)
        {
            var legItems = new NodeList(_engine.SortedBands.Count);
            for (int i = 0; i < _engine.SortedBands.Count; i++)
            {
                var band = _engine.SortedBands[i];
                Color bc = _engine.ResolveBandColor(band, tokens);
                string bandLabel = !string.IsNullOrEmpty(band.Label)
                    ? band.Label!
                    : $">= {band.From.ToString("0.#", CultureInfo.InvariantCulture)}";
                var dot = new Div
                {
                    Class = "size-2 rounded-pill shrink-0",
                    Style = $"background-color: {ArcChartExporter.ToHex(bc)};",
                };
                dot.Attributes["aria-hidden"] = "true";
                legItems.Add(new Div
                {
                    Class = "inline-flex items-center gap-1.5 text-[11px] text-secondary",
                    Children = [dot, new AwAUI.UI.Text(bandLabel)],
                });
            }
            var legend = new Div
            {
                Class = "mt-2 flex flex-wrap items-center justify-center gap-x-3 gap-y-1",
                Children = legItems,
            };
            legend.Attributes["data-slot"] = "arc-gauge-legend";
            rootChildren.Add(legend);
        }

        var root = new Div
        {
            Ref = _rootRef,
            Class = "inline-flex flex-col items-center justify-center",
            Children = rootChildren,
        };
        root.Attributes["role"] = "meter";
        root.Attributes["aria-valuemin"] = _engine.Min.ToString("0.##", CultureInfo.InvariantCulture);
        root.Attributes["aria-valuemax"] = _engine.SafeMax.ToString("0.##", CultureInfo.InvariantCulture);
        root.Attributes["aria-valuenow"] = Math.Clamp(_engine.Value, _engine.Min, _engine.SafeMax).ToString("0.##", CultureInfo.InvariantCulture);
        root.Attributes["aria-valuetext"] = _engine.ValueText;
        root.Attributes["aria-label"] = !string.IsNullOrEmpty(Label) ? Label : "Gauge";
        root.Attributes["data-percent"] = _engine.Percent.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-status"] = _engine.StatusText;
        root.Attributes["data-tone"] = (_engine.CurrentThreshold?.Tone ?? Tone).ToString().ToLowerInvariant();

        return ArcParts.Style(
            root,
            "arc-gauge",
            "inline-flex flex-col items-center justify-center text-foreground",
            Class,
            Rest);
    }

    // ---- Surface Paint & Pointer Interaction (ZERO DOM Rebuilds!) ----------------------------

    private void OnBoxChanged(Rect box, float scale)
    {
        if (box.Width > 1f && box.Height > 1f)
        {
            _surfaceBox = box;
        }
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        if (ctx.ContentBox.Width > 1f && ctx.ContentBox.Height > 1f)
        {
            _surfaceBox = ctx.ContentBox;
        }

        var tokens = ArcThemeManager.PeekTokens();
        var options = new GaugeRenderer.PaintOptions
        {
            ShowThresholdBands = ShowThresholdBands,
            ShowTicks = ShowTicks,
            TickCount = TickCount,
            Target = Target,
            ShowNeedle = ShowNeedle,
            TrackColorOverride = TrackColor,
            IsFocused = _isFocused && _focusVisible,
        };

        _renderer.Paint(
            ctx.DrawingContext,
            ctx.TextEngine,
            ctx.ContentBox,
            in _geometry,
            _engine,
            tokens,
            in options);
    }

    private Point ToSurfaceLocal(PointerEvent e)
    {
        if (_surfaceRef.Current is { } el)
        {
            var box = el.GetBoundingClientRect();
            if (box.Width > 0f)
            {
                return new Point(e.Position.X - box.X, e.Position.Y - box.Y);
            }
        }
        return e.Position;
    }

    private void OnSurfacePointerMove(PointerEvent e)
    {
        if (!AllowHoverInspect || !ShowTooltip || e.PointerType == PointerType.Touch)
        {
            return;
        }

        var local = ToSurfaceLocal(e);
        var motion = EffectiveMotionLevel;
        if (GaugeMath.TryPolarHitTest(local, in _geometry, out double fraction, out var ringPoint))
        {
            bool changed = _engine.UpdateHover(fraction, ringPoint, motion);
            if (changed)
            {
                InvalidateSurface();
                OnInspectChanged?.Invoke(_engine.HoveredInfo);
            }
            if (_engine.IsMoving)
            {
                EnsureLoop();
            }
        }
        else if (_engine.ClearHover(motion))
        {
            InvalidateSurface();
            OnInspectChanged?.Invoke(null);
            if (_engine.IsMoving)
            {
                EnsureLoop();
            }
        }
    }

    private void OnSurfacePointerLeave(PointerEvent e)
    {
        if (!AllowHoverInspect || !ShowTooltip)
        {
            return;
        }
        if (_engine.ClearHover(EffectiveMotionLevel))
        {
            InvalidateSurface();
            OnInspectChanged?.Invoke(null);
            if (_engine.IsMoving)
            {
                EnsureLoop();
            }
        }
    }

    private void OnSurfaceFocus(FocusEvent e)
    {
        _isFocused = true;
        _focusVisible = true;
        InvalidateSurface();
    }

    private void OnSurfaceBlur(FocusEvent e)
    {
        _isFocused = false;
        _focusVisible = false;
        InvalidateSurface();
    }

    // ---- UIClock Loop (Stops Immediately on Rest & Unmount!) ---------------------------------

    private ArcMotionLevel EffectiveMotionLevel => ArcThemeManager.Peek().MotionLevel;

    private void EnsureLoop()
    {
        if (_loopTimer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        _tickDelegate ??= OnTick;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _loopTimer = clock.Schedule(GaugeMath.FrameInterval, _tickDelegate);
    }

    private void StopLoop()
    {
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastTickTime = false;
    }

    private void OnTick()
    {
        _loopTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        double dt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 1.0 / 60.0;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        if (dt <= 0.0001) dt = 1.0 / 60.0;
        else if (dt > GaugeMath.MaxFrameDt) dt = GaugeMath.MaxFrameDt;

        var tokens = ArcThemeManager.PeekTokens();
        bool moving = _engine.Step(dt, tokens, out bool stateChanged);

        if (stateChanged)
        {
            SyncLiveAttributes();
        }
        InvalidateSurface();

        if (moving && Root?.Clock is { } nextClock)
        {
            _tickDelegate ??= OnTick;
            _loopTimer = nextClock.Schedule(GaugeMath.FrameInterval, _tickDelegate);
        }
    }

    private void InvalidateSurface()
    {
        _paintVersion++;
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    private void SyncLiveAttributes()
    {
        if (_rootRef.Current is not { } rootEl)
        {
            return;
        }
        rootEl.SetAttributeOverride("aria-valuenow", Math.Clamp(_engine.Value, _engine.Min, _engine.SafeMax).ToString("0.##", CultureInfo.InvariantCulture));
        rootEl.SetAttributeOverride("aria-valuetext", _engine.ValueText);
        rootEl.SetAttributeOverride("data-percent", _engine.Percent.ToString(CultureInfo.InvariantCulture));
        rootEl.SetAttributeOverride("data-status", _engine.StatusText);
        rootEl.SetAttributeOverride("data-tone", (_engine.LiveThreshold?.Tone ?? _engine.CurrentThreshold?.Tone ?? Tone).ToString().ToLowerInvariant());
    }

    // ---- Internal Helpers --------------------------------------------------------------------

    private int ComputeSettledPercent()
    {
        double cleanMin = double.IsFinite(_min) ? _min : 0.0;
        double cleanMax = double.IsFinite(_max) ? _max : cleanMin + 100.0;
        double safeMax = cleanMax > cleanMin ? cleanMax : cleanMin + 1.0;
        double cleanVal = double.IsFinite(Value) ? Value : cleanMin;
        double frac = Math.Clamp((cleanVal - cleanMin) / (safeMax - cleanMin), 0.0, 1.0);
        return (int)Math.Round(frac * 100.0, MidpointRounding.AwayFromZero);
    }

    private static int ComputeThresholdsHash(IList<GaugeThreshold> list)
    {
        var hc = new HashCode();
        hc.Add(list.Count);
        for (int i = 0; i < list.Count; i++)
        {
            var t = list[i];
            if (t is null) continue;
            hc.Add(t.From);
            hc.Add(t.Tone);
            hc.Add(t.Label, StringComparer.Ordinal);
            hc.Add(t.Color);
        }
        return hc.ToHashCode();
    }

    private int ComputeVisualConfigHash(in GaugeMath.DialGeometry g)
    {
        var hc = new HashCode();
        hc.Add(g.SurfaceWidth);
        hc.Add(g.SurfaceHeight);
        hc.Add(g.Thickness);
        hc.Add(g.StartAngleDeg);
        hc.Add(g.SweepAngleDeg);
        hc.Add(ShowThresholdBands);
        hc.Add(ShowTicks);
        hc.Add(TickCount);
        hc.Add(Target);
        hc.Add(ShowNeedle);
        hc.Add(TrackColor);
        hc.Add(FillColor);
        hc.Add(Tone);
        return hc.ToHashCode();
    }
}
