using System;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Precision ruler-tape value input shaped like a tape measure: a ruler of minor, half, and labelled major ticks
/// slides under a fixed center accent needle with 1:1 pointer drag, 44 px iOS rubber-band overscroll, flick
/// inertia coasting onto ticks, tap-to-glide, double-click reset, horizontal wheel scrub, keyboard stepping,
/// and a rolling-digit odometer readout — all rendered via <see cref="DrawingSurface"/> +
/// <see cref="DrawingSurfaceElement.InvalidatePaint"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class RulerSlider : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly TimeSpan s_wheelSettleInterval = TimeSpan.FromMilliseconds(RulerSliderPhysics.WheelSettleMs);

    private Ref<Element> _rootRef => field ??= new();
    private Ref<Element> _controlRef => field ??= new();
    private Ref<Element> _tapeRef => field ??= new();
    private Ref<Element> _readoutRef => field ??= new();
    private RulerTapeRenderer _tapeRenderer => field ??= new();
    private RulerReadoutRenderer _readoutRenderer => field ??= new();
    private RulerSliderPhysics.VelocityTracker _velocityTracker => field ??= new();

    private RulerSliderPhysics.TapeFlight _flight;
    private bool _initialized;
    private double _latest;
    private double _resetValue;
    private int _decimals;
    private int _paintVersion;
    private int _buildCount;

    // Backing fields for aliased range properties
    private double _min;
    private double _max = 100.0;
    private double _step = 1.0;
    private double? _largeChange;

    // Scale/controlled change detection
    private ArcDesignTokens? _lastTokens;
    private double _lastPropMin = double.NaN;
    private double _lastPropMax = double.NaN;
    private double _lastPropStep = double.NaN;
    private int _lastPropMajorEvery = int.MinValue;
    private float _lastPropSpacing = float.NaN;
    private Func<double, string>? _lastPropFormatter;
    private string? _lastPropUnit;
    private double? _lastControlledValue;

    // Pointer drag / tap / double-click state (plain fields -> zero DOM rebuilds)
    private long _pointerId = -1;
    private Point _pressPos;
    private double _dragFromPos;
    private bool _dragActive;
    private bool _coasting;
    private bool _hasLastTap;
    private double _lastTapTimeMs;
    private double _lastTapX;

    // Animation & wheel settle timers on UIClock
    private IDisposable? _loopTimer;
    private Action? _frameTick;
    private IDisposable? _wheelTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;

    // Cached paint/format delegates (zero allocation per frame)
    private Action<DrawingSurfacePaintContext>? _paintTapeDelegate;
    private Action<DrawingSurfacePaintContext>? _paintReadoutDelegate;
    private Func<int, string>? _formatMajorDelegate;

    /// <summary>Controlled numeric value (omit for uncontrolled mode).</summary>
    public double? Value { get; set; }

    /// <summary>Initial uncontrolled numeric value (also used as the double-click reset target).</summary>
    public double? DefaultValue { get; set; }

    /// <summary>Invoked for every tick that passes under the needle during drag, coasting, wheel, tap, or keyboard input.</summary>
    public Action<double>? ValueChanged { get; set; }

    /// <summary>Invoked once the tape comes to rest after a drag/flick, and immediately for a tap, wheel settle, or key.</summary>
    public Action<double>? ValueCommitted { get; set; }

    /// <summary>Minimum bound (default 0).</summary>
    public double Min { get => _min; set => _min = value; }

    /// <summary>Alias for <see cref="Min"/> matching official Arc's <c>Minimum</c> property.</summary>
    public double Minimum { get => _min; set => _min = value; }

    /// <summary>Maximum bound (default 100).</summary>
    public double Max { get => _max; set => _max = value; }

    /// <summary>Alias for <see cref="Max"/> matching official Arc's <c>Maximum</c> property.</summary>
    public double Maximum { get => _max; set => _max = value; }

    /// <summary>Value increment of one small tick (default 1).</summary>
    public double Step { get => _step; set => _step = value; }

    /// <summary>Alias for <see cref="Step"/> matching official Arc's <c>SmallChange</c> property.</summary>
    public double SmallChange { get => _step; set => _step = value; }

    /// <summary>Step used by Shift+Arrow and PageUp/PageDown (defaults to <c>Step * MajorEvery</c>, one labelled interval).</summary>
    public double? LargeChange { get => _largeChange; set => _largeChange = value; }

    /// <summary>Alias for <see cref="LargeChange"/>.</summary>
    public double? LargeStep { get => _largeChange; set => _largeChange = value; }

    /// <summary>Small ticks between labelled major ticks (default 10; even values add a half-height midpoint tick).</summary>
    public int MajorEvery { get; set; } = 10;

    /// <summary>Logical pixels between adjacent small ticks (default 10; wider spacing gives finer control).</summary>
    public float TickSpacing { get; set; } = 10f;

    /// <summary>Optional centered header label (also serves as the accessible slider name).</summary>
    public string? Label { get; set; }

    /// <summary>Optional unit shown after the readout and spoken with the value (e.g. "cm", "kg", "°").</summary>
    public string? Unit { get; set; }

    /// <summary>Optional custom formatter applied to readout, major tick labels, and accessible value text.</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>Disables pointer scrubbing, wheel input, and keyboard stepping (renders at 50% opacity).</summary>
    public bool Disabled { get; set; }

    /// <summary>When true, displays subtle minus/plus stepper buttons flanking the readout; defaults to false (official Arc look).</summary>
    public bool ShowStepButtons { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopLoop();
        CancelWheelTimer();
        _pointerId = -1;
        _dragActive = false;
        _coasting = false;
    }

    protected override Node Build()
    {
        _buildCount++;
        var tokens = ArcThemeManager.Tokens;

        double min = EffectiveMin;
        double max = EffectiveMax;
        double step = EffectiveStep;
        int majorEvery = EffectiveMajorEvery;
        float spacing = EffectiveSpacing;

        _decimals = Math.Clamp(Math.Max(RulerSliderPhysics.DecimalsOf(step), RulerSliderPhysics.DecimalsOf(min)), 0, 15);

        bool scaleChanged = _lastPropMin != min
            || _lastPropMax != max
            || _lastPropStep != step
            || _lastPropMajorEvery != majorEvery
            || _lastPropSpacing != spacing
            || !ReferenceEquals(_lastPropFormatter, ValueFormatter);

        _lastPropMin = min;
        _lastPropMax = max;
        _lastPropStep = step;
        _lastPropMajorEvery = majorEvery;
        _lastPropSpacing = spacing;
        _lastPropFormatter = ValueFormatter;

        if (!_initialized)
        {
            _initialized = true;
            double fallback = min + (max - min) * 0.5;
            double initial = Snap(Value ?? DefaultValue ?? fallback);
            _latest = initial;
            _resetValue = Snap(DefaultValue ?? initial);
            _lastControlledValue = Value;
            _flight.Jump(ToPosition(initial));
            _readoutRenderer.SetText(FormatValue(initial), animate: false);
        }
        else if (scaleChanged)
        {
            StopFlight();
            double baseVal = Value ?? _latest;
            _latest = Snap(baseVal);
            if (DefaultValue.HasValue)
            {
                _resetValue = Snap(DefaultValue.Value);
            }
            _lastControlledValue = Value;
            _flight.Jump(ToPosition(_latest));
            _tapeRenderer.InvalidateScale();
            _readoutRenderer.SetText(FormatValue(_latest), animate: false);
            _paintVersion++;
        }
        else if (Value.HasValue)
        {
            bool controlledChanged = _lastControlledValue != Value;
            _lastControlledValue = Value;
            if (controlledChanged)
            {
                double external = Snap(Value.Value);
                if (external != _latest)
                {
                    _latest = external;
                    StopFlight();
                    if (CanAnimate)
                    {
                        _flight.StartSpring(ToPosition(external), RulerSliderPhysics.GlideSpring, initialVelocity: 0.0);
                        _readoutRenderer.SetText(FormatValue(external), animate: true);
                        EnsureLoopRunning();
                    }
                    else
                    {
                        _flight.Jump(ToPosition(external));
                        _readoutRenderer.SetText(FormatValue(external), animate: false);
                    }
                    _paintVersion++;
                }
            }
        }
        else
        {
            _lastControlledValue = null;
        }

        if (Disabled && (_dragActive || _pointerId >= 0))
        {
            _dragActive = false;
            _pointerId = -1;
            StopFlight();
            CancelWheelTimer();
            _flight.Jump(ToPosition(_latest));
        }

        if (!ReferenceEquals(_lastTokens, tokens) || !string.Equals(_lastPropUnit, Unit, StringComparison.Ordinal))
        {
            _lastTokens = tokens;
            _lastPropUnit = Unit;
            _paintVersion++;
        }

        _paintTapeDelegate ??= PaintTapeSurface;
        _paintReadoutDelegate ??= PaintReadoutSurface;
        _formatMajorDelegate ??= FormatMajorAtIndex;

        string formatted = FormatValue(_latest);
        string spoken = string.IsNullOrEmpty(Unit) ? formatted : $"{formatted} {Unit}";

        var tapeSurface = new DrawingSurface(_paintTapeDelegate)
        {
            Ref = _tapeRef,
            Height = RulerTapeRenderer.ViewportHeight - 2f,
            PaintVersion = _paintVersion,
            Class = ArcParts.Cn(
                "block w-full h-full select-none touch-none",
                Disabled ? "cursor-not-allowed" : "cursor-grab"),
            OnPointerDown = OnTapePointerDown,
            OnPointerMove = OnTapePointerMove,
            OnPointerUp = OnTapePointerUp,
            OnPointerCancel = OnTapePointerCancel,
            OnWheel = OnTapeWheel,
        };
        tapeSurface.Attributes["data-slot"] = "arc-ruler-tape";

        var viewport = new Div
        {
            Ref = _controlRef,
            Role = Role.Slider,
            TabIndex = Disabled ? -1 : 0,
            Class = "relative w-full h-[72px] overflow-hidden rounded-control border border-border bg-surface outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2",
            OnKeyDown = OnControlKeyDown,
            Children = [tapeSurface],
        };
        viewport.Attributes["aria-label"] = string.IsNullOrEmpty(Label) ? "Ruler slider" : Label;
        viewport.Attributes["aria-orientation"] = "horizontal";
        viewport.Attributes["aria-valuemin"] = min.ToString("R", CultureInfo.InvariantCulture);
        viewport.Attributes["aria-valuemax"] = max.ToString("R", CultureInfo.InvariantCulture);
        viewport.Attributes["aria-valuenow"] = _latest.ToString("R", CultureInfo.InvariantCulture);
        viewport.Attributes["aria-valuetext"] = spoken;
        viewport.Attributes["data-slot"] = "arc-ruler-control";

        var readoutSurface = new DrawingSurface(_paintReadoutDelegate)
        {
            Ref = _readoutRef,
            Height = RulerReadoutRenderer.ReadoutHeight,
            PaintVersion = _paintVersion,
            Class = "block w-full h-[32px] pointer-events-none select-none",
        };
        readoutSurface.Attributes["data-slot"] = "arc-ruler-readout";
        readoutSurface.Attributes["aria-hidden"] = "true";

        // Stepper buttons: visually transparent (zero footprint) by default to preserve 1:1 official Arc look
        // while keeping `arc-ruler-dec` / `arc-ruler-inc` hit-testable for backwards compatibility (or visible when ShowStepButtons=true).
        string stepBtnClass = ShowStepButtons
            ? "inline-flex size-7 items-center justify-center rounded-control border border-border bg-surface text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer disabled:opacity-40"
            : "absolute top-1/2 -translate-y-1/2 size-7 border-0 bg-transparent p-0 opacity-0 cursor-pointer";

        var decBtn = new UIButton("\u2212")
        {
            Disabled = Disabled,
            TabIndex = ShowStepButtons && !Disabled ? 0 : -1,
            Class = ShowStepButtons ? stepBtnClass : stepBtnClass + " left-0",
            OnClick = _ => StepBy(-EffectiveStep),
        };
        decBtn.Attributes["type"] = "button";
        decBtn.Attributes["aria-label"] = "Decrement";
        decBtn.Attributes["data-slot"] = "arc-ruler-dec";
        if (!ShowStepButtons) decBtn.Attributes["aria-hidden"] = "true";

        var incBtn = new UIButton("+")
        {
            Disabled = Disabled,
            TabIndex = ShowStepButtons && !Disabled ? 0 : -1,
            Class = ShowStepButtons ? stepBtnClass : stepBtnClass + " right-0",
            OnClick = _ => StepBy(EffectiveStep),
        };
        incBtn.Attributes["type"] = "button";
        incBtn.Attributes["aria-label"] = "Increment";
        incBtn.Attributes["data-slot"] = "arc-ruler-inc";
        if (!ShowStepButtons) incBtn.Attributes["aria-hidden"] = "true";

        var readoutRow = new Div
        {
            Class = ShowStepButtons
                ? "relative mb-3 flex w-full items-center justify-center gap-3"
                : "relative mb-3 flex w-full items-center justify-center",
            Children = [decBtn, readoutSurface, incBtn],
        };
        readoutRow.Attributes["data-slot"] = "arc-ruler-readout-row";

        var children = new NodeList(3);
        if (!string.IsNullOrEmpty(Label))
        {
            var labelText = new UIText(Label)
            {
                Class = "w-full text-center text-[13px] leading-[1.4] text-secondary truncate",
            };
            labelText.Attributes["data-slot"] = "arc-ruler-label";
            children.Add(labelText);
        }
        children.Add(readoutRow);
        children.Add(viewport);

        var root = ArcParts.Style(
            new Div { Ref = _rootRef, Children = children },
            "arc-ruler-slider",
            ArcParts.Cn("flex w-full flex-col items-stretch gap-1", Disabled ? "opacity-50" : null),
            Class,
            Rest);
        root.Attributes["data-dragging"] = _dragActive ? "true" : "false";
        root.Attributes["data-coasting"] = _coasting ? "true" : "false";
        return root;
    }

    #region Scale & Coordinate Math

    internal double EffectiveMin => double.IsFinite(_min) ? _min : 0.0;

    internal double EffectiveMax
    {
        get
        {
            double min = EffectiveMin;
            double max = double.IsFinite(_max) ? _max : min;
            return Math.Max(min, max);
        }
    }

    internal double EffectiveStep => double.IsFinite(_step) && _step > 0.0 ? _step : 1.0;

    internal int EffectiveMajorEvery => Math.Max(1, MajorEvery);

    internal float EffectiveSpacing => double.IsFinite(TickSpacing) ? Math.Clamp(TickSpacing, 1f, 64f) : 10f;

    internal double EffectiveLargeChange
        => _largeChange is { } lc && double.IsFinite(lc) && lc > 0.0
            ? lc
            : EffectiveStep * EffectiveMajorEvery;

    internal double PerPixel => RulerSliderPhysics.UnitsPerTick / EffectiveSpacing;

    internal double MaxPosition => ToPosition(EffectiveMax);

    internal double TapeOffset => _flight.Value / PerPixel;

    internal double TapeLength => MaxPosition / PerPixel;

    internal int TotalTicks => (int)Math.Floor((EffectiveMax - EffectiveMin) / EffectiveStep + 1e-9);

    internal int MajorCount => (int)Math.Floor((EffectiveMax - EffectiveMin) / (EffectiveStep * EffectiveMajorEvery) + 1e-9) + 1;

    internal double MajorValue(int index)
        => Math.Round(EffectiveMin + index * EffectiveStep * EffectiveMajorEvery, _decimals);

    private double ToPosition(double value)
        => (value - EffectiveMin) / EffectiveStep * RulerSliderPhysics.UnitsPerTick;

    private double ToValue(double position)
        => EffectiveMin + position / RulerSliderPhysics.UnitsPerTick * EffectiveStep;

    private double Snap(double input)
        => RulerSliderPhysics.Snap(input, EffectiveMin, EffectiveMax, EffectiveStep, _decimals);

    private bool CanAnimate => IsMounted && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;

    internal string FormatValue(double value)
        => RulerSliderPhysics.FormatValue(value, _decimals, ValueFormatter);

    internal string FormatLabel(double value)
        => RulerSliderPhysics.FormatMajorLabel(value, EffectiveStep, EffectiveMajorEvery, _decimals, ValueFormatter);

    private string FormatMajorAtIndex(int majorIndex) => FormatLabel(MajorValue(majorIndex));

    #endregion

    #region Painting

    private void PaintTapeSurface(DrawingSurfacePaintContext ctx)
    {
        var paintState = new RulerTapeRenderer.TapePaintState
        {
            Tokens = ArcThemeManager.Tokens,
            TapeOffset = TapeOffset,
            TapeLength = TapeLength,
            Spacing = EffectiveSpacing,
            MajorEvery = EffectiveMajorEvery,
            TotalTicks = TotalTicks,
            MajorCount = MajorCount,
            FormatMajor = _formatMajorDelegate ?? FormatMajorAtIndex,
        };
        _tapeRenderer.Render(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, in paintState);
    }

    private void PaintReadoutSurface(DrawingSurfacePaintContext ctx)
    {
        _readoutRenderer.Render(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, ArcThemeManager.Tokens, Unit);
    }

    private void InvalidateSurfaces()
    {
        (_tapeRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_readoutRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    #endregion

    #region Value Emission & Motion

    private void Emit(double next)
    {
        if (next == _latest)
        {
            return;
        }
        _latest = next;
        bool animateDigits = CanAnimate;
        bool digitsMoving = _readoutRenderer.SetText(FormatValue(next), animateDigits);
        SyncLiveAttributes();
        InvalidateSurfaces();
        if (digitsMoving)
        {
            EnsureLoopRunning();
        }
        ValueChanged?.Invoke(next);
    }

    private void RaiseCommitted()
    {
        ValueCommitted?.Invoke(_latest);
    }

    private void StopFlight()
    {
        _flight.Stop();
        _coasting = false;
        SyncLiveAttributes();
    }

    private void GlideTo(double next)
    {
        double inheritedVelocity = _flight.Velocity;
        StopFlight();
        Emit(next);
        double targetPos = ToPosition(next);
        if (CanAnimate)
        {
            _flight.StartSpring(targetPos, RulerSliderPhysics.GlideSpring, inheritedVelocity);
            EnsureLoopRunning();
        }
        else
        {
            _flight.Jump(targetPos);
            InvalidateSurfaces();
        }
        RaiseCommitted();
    }

    private void StepBy(double delta)
    {
        if (Disabled) return;
        double next = Snap(_latest + delta);
        if (next != _latest)
        {
            GlideTo(next);
        }
    }

    /// <summary>
    /// Releases the tape with <paramref name="velocityUnitsPerSec"/> (in <see cref="RulerSliderPhysics.UnitsPerTick"/>/s):
    /// rubber-bands home on <see cref="RulerSliderPhysics.BandSpring"/> if over-stretched, otherwise coasts exponentially
    /// onto the projected landing tick.
    /// </summary>
    internal void Release(double velocityUnitsPerSec)
    {
        double release = _flight.Value;
        if (!CanAnimate)
        {
            double snapped = Snap(ToValue(release));
            _flight.Jump(ToPosition(snapped));
            Emit(snapped);
            RaiseCommitted();
            InvalidateSurfaces();
            return;
        }

        _coasting = true;
        double max = MaxPosition;
        double velocity = velocityUnitsPerSec * RulerSliderPhysics.StretchSlope(release, max, PerPixel);

        if (release < 0.0 || release > max)
        {
            _flight.StartSpring(Math.Clamp(release, 0.0, max), RulerSliderPhysics.BandSpring, velocity);
            SyncLiveAttributes();
            EnsureLoopRunning();
            return;
        }

        double projected = release + RulerSliderPhysics.ProjectFlick(velocity);
        double target = ToPosition(Snap(ToValue(projected)));
        double distance = Math.Abs(target - release);
        if (distance <= RulerSliderPhysics.RestDelta)
        {
            _flight.Jump(target);
            Land();
            return;
        }

        double rate = Math.Log(distance / RulerSliderPhysics.RestDelta);
        double duration = RulerSliderPhysics.TimeConstant * rate;
        _flight.StartCoast(target, duration, rate);
        SyncLiveAttributes();
        EnsureLoopRunning();
    }

    private void Land()
    {
        _coasting = false;
        Emit(Snap(ToValue(_flight.Value)));
        SyncLiveAttributes();
        InvalidateSurfaces();
        RaiseCommitted();
    }

    private void EnsureLoopRunning()
    {
        if (_loopTimer is not null)
        {
            return;
        }
        if (Root?.Clock is { } clock)
        {
            _lastTickTime = clock.Now;
            _hasLastTickTime = true;
            _loopTimer = clock.ScheduleFrame(_frameTick ??= OnMotionTick);
        }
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

        double clampedDt = Math.Clamp(dt, 0.0, RulerSliderPhysics.MaxFrameDt);
        bool landed = _flight.Step(clampedDt);
        if (_coasting)
        {
            Emit(Snap(ToValue(_flight.Value)));
            if (landed)
            {
                Land();
            }
        }

        bool digitsMoving = _readoutRenderer.Step(clampedDt);
        InvalidateSurfaces();

        bool stillMoving = _flight.IsRunning || digitsMoving || _readoutRenderer.IsAnimating;
        if (stillMoving && Root?.Clock is { } nextClock)
        {
            _loopTimer = nextClock.ScheduleFrame(_frameTick ??= OnMotionTick);
        }
        else
        {
            _hasLastTickTime = false;
        }
    }

    private void CancelWheelTimer()
    {
        _wheelTimer?.Dispose();
        _wheelTimer = null;
    }

    private void ScheduleWheelSettle()
    {
        CancelWheelTimer();
        if (Root?.Clock is { } clock)
        {
            _wheelTimer = clock.Schedule(s_wheelSettleInterval, () =>
            {
                _wheelTimer = null;
                if (!IsMounted || Disabled) return;
                GlideTo(Snap(ToValue(_flight.Value)));
            });
        }
    }

    private void SyncLiveAttributes()
    {
        if (_rootRef.Current is { IsAttached: true } rootEl)
        {
            rootEl.SetAttributeOverride("data-dragging", _dragActive ? "true" : "false");
            rootEl.SetAttributeOverride("data-coasting", _coasting ? "true" : "false");
        }
        if (_controlRef.Current is { IsAttached: true } ctrlEl)
        {
            string formatted = FormatValue(_latest);
            string spoken = string.IsNullOrEmpty(Unit) ? formatted : $"{formatted} {Unit}";
            ctrlEl.SetAttributeOverride("aria-valuenow", _latest.ToString("R", CultureInfo.InvariantCulture));
            ctrlEl.SetAttributeOverride("aria-valuetext", spoken);
        }
    }

    #endregion

    #region Pointer, Wheel & Keyboard Input

    private double GetTimeMs(Event e)
    {
        if (e.Timestamp > TimeSpan.Zero)
        {
            return e.Timestamp.TotalMilliseconds;
        }
        return Root?.Clock?.Now.TotalMilliseconds ?? 0.0;
    }

    private void OnTapePointerDown(PointerEvent e)
    {
        if (Disabled || !e.IsPrimary) return;
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left) return;

        _controlRef.Current?.Focus();
        CancelWheelTimer();
        StopFlight();

        e.CurrentTarget?.SetPointerCapture(e.PointerId);
        _pointerId = e.PointerId;
        _pressPos = e.Position;
        _dragFromPos = _flight.Value;
        _dragActive = false;

        _velocityTracker.Reset();
        _velocityTracker.Add(GetTimeMs(e), e.Position.X);
    }

    private void OnTapePointerMove(PointerEvent e)
    {
        if (Disabled || _pointerId != e.PointerId) return;

        _velocityTracker.Add(GetTimeMs(e), e.Position.X);
        double dx = e.Position.X - _pressPos.X;
        double dy = e.Position.Y - _pressPos.Y;

        if (!_dragActive)
        {
            if (dx * dx + dy * dy < RulerSliderPhysics.TapSlop * RulerSliderPhysics.TapSlop)
            {
                return;
            }
            _dragActive = true;
            _hasLastTap = false;
            SyncLiveAttributes();
        }

        double perPixel = PerPixel;
        double rawPixels = _dragFromPos / perPixel - dx;
        double lengthPixels = TapeLength;
        double edge = Math.Clamp(rawPixels, 0.0, lengthPixels);
        double placed = CanAnimate
            ? RulerSliderPhysics.RubberBandClamp(rawPixels, 0.0, lengthPixels, RulerSliderPhysics.Stretch)
            : edge;

        _flight.Jump(placed * perPixel);
        Emit(Snap(ToValue(edge * perPixel)));
        InvalidateSurfaces();
    }

    private void OnTapePointerUp(PointerEvent e) => EndPointer(e, cancelled: false);

    private void OnTapePointerCancel(PointerEvent e) => EndPointer(e, cancelled: true);

    private void EndPointer(PointerEvent e, bool cancelled)
    {
        if (_pointerId != e.PointerId) return;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        _pointerId = -1;

        if (_dragActive)
        {
            _dragActive = false;
            SyncLiveAttributes();
            if (cancelled)
            {
                Release(0.0);
            }
            else
            {
                double vxPx = _velocityTracker.Velocity(GetTimeMs(e));
                Release(-vxPx * PerPixel);
            }
            return;
        }

        if (cancelled || Disabled)
        {
            return;
        }

        // A press that stayed inside TapSlop: check double-click reset first, otherwise tap-to-glide.
        double dx = e.Position.X - _pressPos.X;
        double dy = e.Position.Y - _pressPos.Y;
        if (dx * dx + dy * dy >= RulerSliderPhysics.TapSlop * RulerSliderPhysics.TapSlop)
        {
            return;
        }

        double nowMs = GetTimeMs(e);
        if (_hasLastTap
            && (nowMs - _lastTapTimeMs) <= RulerSliderPhysics.DoubleClickWindowMs
            && Math.Abs(e.Position.X - _lastTapX) <= RulerSliderPhysics.DoubleClickSlopPx)
        {
            _hasLastTap = false;
            GlideTo(Snap(_resetValue));
            return;
        }

        _hasLastTap = true;
        _lastTapTimeMs = nowMs;
        _lastTapX = e.Position.X;

        if (_tapeRef.Current is { IsAttached: true } tapeEl)
        {
            var rect = tapeEl.GetBoundingClientRect();
            if (rect.IsFinite && rect.Width > 1f)
            {
                double localX = e.Position.X - rect.X;
                double target = Snap(ToValue(_flight.Value + (localX - rect.Width * 0.5) * PerPixel));
                GlideTo(target);
            }
        }
    }

    private void OnTapeWheel(WheelEvent e)
    {
        if (Disabled || Math.Abs(e.DeltaX) <= Math.Abs(e.DeltaY))
        {
            return;
        }
        e.PreventDefault();
        StopFlight();
        double nextPos = Math.Clamp(_flight.Value + e.DeltaX * PerPixel, 0.0, MaxPosition);
        _flight.Jump(nextPos);
        Emit(Snap(ToValue(nextPos)));
        InvalidateSurfaces();
        ScheduleWheelSettle();
    }

    private void OnControlKeyDown(KeyEvent e)
    {
        if (Disabled || e.DefaultPrevented) return;
        double now = _latest;
        bool shift = e.Modifiers.HasFlag(KeyModifiers.Shift);
        double step = EffectiveStep;
        double large = EffectiveLargeChange;

        double? wanted = e.Key switch
        {
            "ArrowRight" or "ArrowUp" => now + (shift ? large : step),
            "ArrowLeft" or "ArrowDown" => now - (shift ? large : step),
            "PageUp" => now + large,
            "PageDown" => now - large,
            "Home" => EffectiveMin,
            "End" => EffectiveMax,
            _ => null,
        };
        if (wanted is null) return;

        e.PreventDefault();
        double next = Snap(wanted.Value);
        if (next != now)
        {
            GlideTo(next);
        }
    }

    #endregion

    #region Internal Inspection (Tests)

    internal double CurrentValue => _latest;
    internal double ShownValue => ToValue(_flight.Value);
    internal bool IsDragging => _dragActive;
    internal bool IsCoasting => _coasting;
    internal bool IsAnimating => _loopTimer is not null || _flight.IsRunning || _readoutRenderer.IsAnimating;
    internal int CachedLabelCount => _tapeRenderer.CachedLabelCount;
    internal bool HasCachedLabel(int majorIndex) => _tapeRenderer.HasCachedLabel(majorIndex);
    internal int BuildCount => _buildCount;

    #endregion
}
