using System;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc.Special;

/// <summary>
/// A round dial for picking a time of day or a length of time, matching official <c>TKCode.Arc</c>'s <c>TimeDial</c> 1:1:
/// drag the orbital handle around the face, press anywhere on the track to jump there, scroll the wheel, click the center
/// readout (or press A / P) to switch AM and PM, or step with the arrow, PageUp/PageDown, and Home/End keys.
/// The value snaps to <see cref="Step"/>, the handle and press elevation follow on damped springs, and all frames render
/// directly on <see cref="DrawingSurface"/> via <see cref="DrawingSurfaceElement.InvalidatePaint"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class TimeDial : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private enum Grab
    {
        None,
        Track,
        Readout,
    }

    private readonly Ref<Element> _surfaceRef = new();
    private readonly TimeDialRenderer _renderer = new();

    // Logical value and spring channels (plain fields -> zero DOM rebuilds during interaction/animation)
    private bool _initialized;
    private double _currentMinutes;
    private TimeDialMath.SpringChannel _shownSpring = new(0.0, restDelta: 0.02, restSpeed: 0.05);
    private TimeDialMath.SpringChannel _pressSpring = new(0.0, restDelta: 0.002, restSpeed: 0.01);

    // Controlled / prop change tracking
    private TimeSpan? _lastControlledValue;
    private TimeDialMode _lastMode;
    private TimeSpan _lastMinimum;
    private TimeSpan _lastMaximum;
    private TimeSpan _lastTurnLength;
    private bool _lastIs24Hour;
    private float _lastSize;
    private bool _lastDisabled;
    private ArcDesignTokens? _lastTokens;
    private int _paintVersion;
    private int _buildCount;

    // Pointer, wheel, hover, and focus state
    private Grab _grab;
    private long _pointerId = -1;
    private double _lastAngle;
    private double _dragMinutes;
    private double _wheelAccum;
    private bool _isFocused;
    private bool _focusVisible;
    private bool _pointerFocusing;
    private bool _readoutHovered;

    // Animation loop on UIClock
    private IDisposable? _loopTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private Action? _tickDelegate;

    /// <summary>Controlled time of day (0:00 to 23:59) or duration, depending on <see cref="Mode"/>. Omit for uncontrolled mode.</summary>
    public TimeSpan? Value { get; set; }

    /// <summary>Initial value when uncontrolled (<see cref="Value"/> is null).</summary>
    public TimeSpan? DefaultValue { get; set; }

    /// <summary>Whether the dial picks a time of day or a length of time.</summary>
    public TimeDialMode Mode { get; set; } = TimeDialMode.Time;

    /// <summary>The value snaps to multiples of this while dragging, and arrow keys move by it. Default 5 minutes.</summary>
    public TimeSpan Step { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>What PageUp and PageDown move by. Default 1 hour.</summary>
    public TimeSpan LargeStep { get; set; } = TimeSpan.FromHours(1);

    /// <summary>The shortest duration (duration mode only). Default zero.</summary>
    public TimeSpan Minimum { get; set; } = TimeSpan.Zero;

    /// <summary>The longest duration (duration mode only). Default 2 hours.</summary>
    public TimeSpan Maximum { get; set; } = TimeSpan.FromHours(2);

    /// <summary>How much one full turn of the handle adds (duration mode only). Default 1 hour.</summary>
    public TimeSpan TurnLength { get; set; } = TimeSpan.FromHours(1);

    /// <summary>Shows a time of day as 19:05 instead of 7:05 PM (time mode only).</summary>
    public bool Is24Hour { get; set; }

    /// <summary>Dial diameter in logical pixels. Default 240 px (official <c>TimeDialToken.DialSize</c>).</summary>
    public float Size { get; set; } = (float)TimeDialMetrics.DefaultDialSize;

    /// <summary>Accessible name of the dial, such as "Wake-up time" or "Focus length".</summary>
    public string Label { get; set; } = "Time";

    /// <summary>Text for times before noon (default "AM").</summary>
    public string AmText { get; set; } = "AM";

    /// <summary>Text for times from noon on (default "PM").</summary>
    public string PmText { get; set; } = "PM";

    /// <summary>Unit shown under a duration of an hour or more (default "hr").</summary>
    public string HoursText { get; set; } = "hr";

    /// <summary>Unit shown under a duration of less than an hour (default "min").</summary>
    public string MinutesText { get; set; } = "min";

    /// <summary>When true, dims the dial to 50% opacity and disables all interaction.</summary>
    public bool Disabled { get; set; }

    /// <summary>Invoked continuously as the value changes during dragging, wheel scrolling, stepping, or AM/PM toggling.</summary>
    public Action<TimeSpan>? OnValueChanged { get; set; }

    /// <summary>Invoked when a drag ends, a key/wheel step moves the value, or AM and PM are switched.</summary>
    public Action<TimeSpan>? OnValueCommitted { get; set; }

    /// <summary>Optional callback delivering the mounted component instance for imperative control or testing.</summary>
    public Action<TimeDial>? OnReady { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Current coerced value of the dial.</summary>
    public TimeSpan CurrentValue => TimeSpan.FromMinutes(CoerceMinutes(_currentMinutes));

    /// <summary>The value as words for assistive technology and readouts: "7:30 AM", "19:05", "1 hr 25 min", or "25 min".</summary>
    public string ValueText => TimeDialMath.Spoken(
        CoerceMinutes(_currentMinutes),
        Mode,
        Is24Hour,
        AmText,
        PmText,
        HoursText,
        MinutesText);

    /// <summary>The readout as drawn in the center of the dial: "7:30 AM", "18:45", "25 min", or "1:25 hr".</summary>
    public string ReadoutText
    {
        get
        {
            var (main, unit) = TimeDialMath.Readout(
                CoerceMinutes(_currentMinutes),
                Mode,
                Is24Hour,
                AmText,
                PmText,
                HoursText,
                MinutesText);
            return unit.Length > 0 ? main + " " + unit : main;
        }
    }

    /// <summary>The value the handle is currently drawn at, in minutes (trails <see cref="CurrentValue"/> while its spring runs).</summary>
    public double ShownMinutes => _shownSpring.Value;

    /// <summary>Current handle press spring value (0 at rest, 1 while held).</summary>
    public double PressProgress => _pressSpring.Value;

    /// <summary>Whether the track handle is currently grabbed.</summary>
    public bool IsPressed => _grab == Grab.Track;

    /// <summary>Minutes in one full turn of the handle.</summary>
    public double TurnMinutes => Mode == TimeDialMode.Time
        ? TimeDialMath.MinutesPerHalfDay
        : Math.Max(1.0, TurnLength.TotalMinutes);

    /// <summary>Snap step in minutes (0 disables snapping).</summary>
    public double StepMinutes => Math.Max(0.0, Step.TotalMinutes);

    /// <summary>Minimum allowed value in minutes.</summary>
    public double MinMinutes => Mode == TimeDialMode.Time ? 0.0 : Math.Max(0.0, Minimum.TotalMinutes);

    /// <summary>Maximum allowed value in minutes.</summary>
    public double MaxMinutes => Mode == TimeDialMode.Time
        ? TimeDialMath.MinutesPerDay - Math.Max(1.0, StepMinutes)
        : Math.Max(MinMinutes, Maximum.TotalMinutes);

    /// <summary>Center and track midpoint radius in local surface coordinates for the current rendered size.</summary>
    public (Point Center, double Radius) Track
    {
        get
        {
            var rect = GetLocalBounds();
            float side = MathF.Min(rect.Width, rect.Height);
            var metrics = TimeDialMetrics.Resolve(side, ArcThemeManager.PeekTokens().Density);
            return (new Point(rect.Width * 0.5f, rect.Height * 0.5f), Math.Max(0.0, side * 0.5 - metrics.TrackInset));
        }
    }

    internal int BuildCount => _buildCount;

    /// <summary>Moves the value by whole steps, as the arrow keys do, and commits it.</summary>
    public void StepBy(int steps)
    {
        if (Disabled)
        {
            return;
        }
        double step = StepMinutes > 0.0 ? StepMinutes : 1.0;
        MoveBy(steps * step);
    }

    /// <summary>Switches between AM and PM without moving the handle (time mode only), and commits it.</summary>
    public void SwitchHalfOfDay()
    {
        if (Disabled || Mode != TimeDialMode.Time)
        {
            return;
        }
        SetFromInput(TimeDialMath.WrapDay(_currentMinutes + TimeDialMath.MinutesPerHalfDay), commit: true);
    }

    /// <summary>Updates the dial to <paramref name="value"/> smoothly on its spring (optionally committing).</summary>
    public void SetValue(TimeSpan value, bool commit = false)
    {
        SetFromInput(value.TotalMinutes, commit);
    }

    /// <summary>Forces the keyboard focus-visible state (for testing / visual verification).</summary>
    internal void SetFocusVisibleForTest(bool focused, bool focusVisible)
    {
        _isFocused = focused;
        _focusVisible = focusVisible;
        InvalidateSurface();
    }

    protected override void OnMount()
    {
        OnReady?.Invoke(this);
        SyncAriaAttributes();
    }

    protected override void OnUnmount()
    {
        StopLoop();
    }

    protected override Node Build()
    {
        _buildCount++;
        var tokens = ArcThemeManager.Tokens;
        float side = EffectiveSize();

        SyncFromProperties(tokens, side);

        _paintDelegate ??= PaintSurface;
        _tickDelegate ??= OnAnimationTick;

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Width = side,
            Height = side,
            ClipToBounds = false,
            PaintVersion = _paintVersion,
            Role = Role.Slider,
            TabIndex = Disabled ? -1 : 0,
            AriaLabel = Label,
            Class = ArcSpecialParts.Cn(
                "block select-none touch-none outline-none",
                Disabled ? "cursor-default" : "cursor-pointer"),
            Style = FormattableString.Invariant($"width:{side:0.##}px;height:{side:0.##}px;"),
            OnPointerDown = OnSurfacePointerDown,
            OnPointerMove = OnSurfacePointerMove,
            OnPointerUp = OnSurfacePointerUp,
            OnPointerCancel = OnSurfacePointerCancel,
            OnPointerLeave = OnSurfacePointerLeave,
            OnWheel = OnSurfaceWheel,
            OnKeyDown = OnSurfaceKeyDown,
            OnFocus = OnSurfaceFocus,
            OnBlur = OnSurfaceBlur,
        };
        surface.Attributes["data-slot"] = "arc-time-dial-canvas";
        surface.Attributes["aria-valuemin"] = MinMinutes.ToString("R", CultureInfo.InvariantCulture);
        surface.Attributes["aria-valuemax"] = MaxMinutes.ToString("R", CultureInfo.InvariantCulture);
        surface.Attributes["aria-valuenow"] = CoerceMinutes(_currentMinutes).ToString("R", CultureInfo.InvariantCulture);
        surface.Attributes["aria-valuetext"] = ValueText;
        if (Disabled)
        {
            surface.Attributes["aria-disabled"] = "true";
        }

        // Visually invisible corner accessibility/backwards-compatibility hooks positioned cleanly outside
        // the circular dial face so legacy slot selectors (arc-time-dial-inc/dec/period) continue working
        // with zero visual footprint and zero interference with dial track or readout hit-testing.
        var children = new NodeList(4) { surface };
        children.Add(BuildCompatHook("arc-time-dial-dec", "bottom:0px;left:0px;", () => StepBy(-1)));
        children.Add(BuildCompatHook("arc-time-dial-inc", "bottom:0px;right:0px;", () => StepBy(1)));
        if (Mode == TimeDialMode.Time && !Is24Hour)
        {
            children.Add(BuildCompatHook("arc-time-dial-period", "top:0px;right:0px;", SwitchHalfOfDay));
        }

        var root = new Div
        {
            Style = FormattableString.Invariant($"width:{side:0.##}px;height:{side:0.##}px;"),
            Children = children,
        };
        root.Attributes["data-mode"] = Mode == TimeDialMode.Duration ? "duration" : "time";
        if (Disabled)
        {
            root.Attributes["data-disabled"] = "true";
        }

        return ArcSpecialParts.Style(
            root,
            "arc-time-dial",
            ArcSpecialParts.Cn(
                "relative inline-flex items-center justify-center select-none overflow-visible",
                Disabled ? "opacity-50" : null),
            Class,
            Rest);
    }

    private static UIButton BuildCompatHook(string slot, string posStyle, Action onClick)
    {
        var btn = new UIButton
        {
            TabIndex = -1,
            Class = "absolute m-0 p-0 border-0 bg-transparent opacity-0",
            Style = "width:2px;height:2px;" + posStyle,
            OnClick = _ => onClick(),
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = slot;
        btn.Attributes["aria-hidden"] = "true";
        return btn;
    }

    private void SyncFromProperties(ArcDesignTokens tokens, float side)
    {
        bool structuralChanged =
            !_initialized ||
            _lastMode != Mode ||
            _lastMinimum != Minimum ||
            _lastMaximum != Maximum ||
            _lastTurnLength != TurnLength;

        if (!_initialized)
        {
            double initial = Value.HasValue
                ? Value.Value.TotalMinutes
                : DefaultValue.HasValue
                    ? DefaultValue.Value.TotalMinutes
                    : Mode == TimeDialMode.Time
                        ? new TimeSpan(9, 15, 0).TotalMinutes
                        : MinMinutes;

            _currentMinutes = CoerceMinutes(initial);
            _shownSpring.Jump(_currentMinutes);
            _pressSpring.Jump(0.0);
            _initialized = true;
        }
        else if (structuralChanged)
        {
            double baseMinutes = Value.HasValue ? Value.Value.TotalMinutes : _currentMinutes;
            _currentMinutes = CoerceMinutes(baseMinutes);
            _shownSpring.Jump(_currentMinutes);
        }
        else if (Value.HasValue && Value != _lastControlledValue)
        {
            double next = CoerceMinutes(Value.Value.TotalMinutes);
            if (Math.Abs(next - _currentMinutes) > 1e-9)
            {
                _currentMinutes = next;
                FollowCurrent();
            }
        }

        bool visualChanged =
            structuralChanged ||
            !ReferenceEquals(_lastTokens, tokens) ||
            _lastIs24Hour != Is24Hour ||
            MathF.Abs(_lastSize - side) > 0.01f ||
            _lastDisabled != Disabled ||
            _lastControlledValue != Value;

        if (visualChanged)
        {
            _paintVersion++;
        }

        _lastControlledValue = Value;
        _lastMode = Mode;
        _lastMinimum = Minimum;
        _lastMaximum = Maximum;
        _lastTurnLength = TurnLength;
        _lastIs24Hour = Is24Hour;
        _lastSize = side;
        _lastDisabled = Disabled;
        _lastTokens = tokens;
    }

    private float EffectiveSize() => MathF.Max(100f, Size);

    private double CoerceMinutes(double minutes)
    {
        if (double.IsNaN(minutes) || double.IsInfinity(minutes))
        {
            return MinMinutes;
        }
        return Mode == TimeDialMode.Time
            ? TimeDialMath.WrapDay(minutes)
            : Math.Clamp(minutes, MinMinutes, MaxMinutes);
    }

    private Rect GetLocalBounds()
    {
        var el = _surfaceRef.Current;
        if (el is not null)
        {
            var b = el.BoundingRect;
            if (!b.IsFinite || b.Width <= 0f || b.Height <= 0f)
            {
                b = el.GetBoundingClientRect();
            }
            if (b.IsFinite && b.Width > 0f && b.Height > 0f)
            {
                return new Rect(0f, 0f, b.Width, b.Height);
            }
        }
        float s = EffectiveSize();
        return new Rect(0f, 0f, s, s);
    }

    private Point ToLocalPoint(PointerEvent e)
    {
        var el = _surfaceRef.Current ?? e.CurrentTarget;
        if (el is null)
        {
            return e.Position;
        }
        var b = el.BoundingRect;
        if (!b.IsFinite || b.Width <= 0f || b.Height <= 0f)
        {
            b = el.GetBoundingClientRect();
        }
        return new Point(e.Position.X - b.Left, e.Position.Y - b.Top);
    }

    // --- Value & Springs --------------------------------------------------------------------------

    private void SetFromInput(double rawMinutes, bool commit)
    {
        double coerced = CoerceMinutes(rawMinutes);
        bool changed = Math.Abs(coerced - _currentMinutes) > 1e-9;
        _currentMinutes = coerced;

        FollowCurrent();
        SyncAriaAttributes();
        InvalidateSurface();

        var ts = TimeSpan.FromMinutes(coerced);
        if (changed)
        {
            OnValueChanged?.Invoke(ts);
        }
        if (commit)
        {
            OnValueCommitted?.Invoke(ts);
        }
    }

    private void MoveBy(double deltaMinutes)
    {
        double snappedBase = TimeDialMath.Snap(_currentMinutes, StepMinutes);
        double next = Mode == TimeDialMode.Time
            ? TimeDialMath.WrapDay(snappedBase + deltaMinutes)
            : Math.Clamp(snappedBase + deltaMinutes, MinMinutes, MaxMinutes);
        SetFromInput(next, commit: true);
    }

    private void FollowCurrent()
    {
        double target = TimeDialMath.FollowTarget(_shownSpring.Value, _currentMinutes, Mode);
        bool fullMotion = IsMounted && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        if (!fullMotion)
        {
            _shownSpring.Jump(target);
            InvalidateSurface();
            return;
        }

        SpringSpec spec = _grab == Grab.Track ? ArcMotionPresets.Snappy : ArcMotionPresets.Smooth;
        _shownSpring.AnimateTo(target, in spec);
        EnsureLoopRunning();
    }

    private void SetPressed(bool pressed)
    {
        double target = pressed ? 1.0 : 0.0;
        bool fullMotion = IsMounted && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        if (!fullMotion)
        {
            _pressSpring.Jump(target);
            InvalidateSurface();
            return;
        }

        _pressSpring.AnimateTo(target, in ArcMotionPresets.Snappy);
        EnsureLoopRunning();
    }

    private void EnsureLoopRunning()
    {
        if (!_shownSpring.Active && !_pressSpring.Active)
        {
            StopLoop();
            return;
        }
        if (_loopTimer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _tickDelegate ??= OnAnimationTick;
        _loopTimer = clock.Schedule(s_frameInterval, _tickDelegate);
    }

    private void StopLoop()
    {
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastTickTime = false;
    }

    private void OnAnimationTick()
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
                if (elapsed > 1e-6)
                {
                    dt = elapsed;
                }
            }
            _lastTickTime = now;
            _hasLastTickTime = true;
        }

        bool shownActive = _shownSpring.Step(dt);
        bool pressActive = _pressSpring.Step(dt);

        InvalidateSurface();

        if ((shownActive || pressActive) && Root?.Clock is { } nextClock)
        {
            _tickDelegate ??= OnAnimationTick;
            _loopTimer = nextClock.Schedule(s_frameInterval, _tickDelegate);
        }
        else
        {
            _hasLastTickTime = false;
        }
    }

    private void InvalidateSurface()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    private void SyncAriaAttributes()
    {
        var el = _surfaceRef.Current;
        if (el is null)
        {
            return;
        }
        el.SetAttributeOverride("aria-valuemin", MinMinutes.ToString("R", CultureInfo.InvariantCulture));
        el.SetAttributeOverride("aria-valuemax", MaxMinutes.ToString("R", CultureInfo.InvariantCulture));
        el.SetAttributeOverride("aria-valuenow", CoerceMinutes(_currentMinutes).ToString("R", CultureInfo.InvariantCulture));
        el.SetAttributeOverride("aria-valuetext", ValueText);
    }

    // --- Pointer & Wheel Input --------------------------------------------------------------------

    private void OnSurfacePointerDown(PointerEvent e)
    {
        if (Disabled)
        {
            return;
        }
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left)
        {
            return;
        }

        e.PreventDefault();

        // Focus via pointer without showing the keyboard focus ring
        _pointerFocusing = true;
        _surfaceRef.Current?.Focus();
        _pointerFocusing = false;
        _focusVisible = false;

        Point local = ToLocalPoint(e);
        var (center, radius) = Track;
        var rect = GetLocalBounds();
        var metrics = TimeDialMetrics.Resolve(MathF.Min(rect.Width, rect.Height), ArcThemeManager.PeekTokens().Density);

        double dx = local.X - center.X;
        double dy = local.Y - center.Y;
        double distance = Math.Sqrt(dx * dx + dy * dy);
        double reach = metrics.TrackThickness * 0.5 + Math.Max(metrics.GrabSlack, metrics.HandleRadius);

        if (Math.Abs(distance - radius) <= reach)
        {
            _grab = Grab.Track;
            _pointerId = e.PointerId;
            e.CurrentTarget?.SetPointerCapture(e.PointerId);

            double angle = TimeDialMath.AngleOf(local, center);
            _lastAngle = angle;
            _dragMinutes = TimeDialMath.Nearest(
                angle,
                _currentMinutes,
                TurnMinutes,
                MinMinutes,
                MaxMinutes,
                Mode == TimeDialMode.Time);

            double snapped = TimeDialMath.Snap(_dragMinutes, StepMinutes);
            if (Mode == TimeDialMode.Duration)
            {
                snapped = Math.Clamp(snapped, MinMinutes, MaxMinutes);
            }
            SetFromInput(snapped, commit: false);
            SetPressed(true);
            return;
        }

        if (Mode == TimeDialMode.Time && !Is24Hour && distance < radius * 0.5)
        {
            _grab = Grab.Readout;
            _pointerId = e.PointerId;
            e.CurrentTarget?.SetPointerCapture(e.PointerId);
            InvalidateSurface();
            return;
        }

        _grab = Grab.None;
    }

    private void OnSurfacePointerMove(PointerEvent e)
    {
        if (Disabled)
        {
            return;
        }

        Point local = ToLocalPoint(e);
        var (center, radius) = Track;

        if (_grab == Grab.Track && e.PointerId == _pointerId)
        {
            double angle = TimeDialMath.AngleOf(local, center);
            double turn = TimeDialMath.Turn(_lastAngle, angle);
            _lastAngle = angle;

            _dragMinutes += turn / 360.0 * TurnMinutes;
            _dragMinutes = Mode == TimeDialMode.Time
                ? TimeDialMath.WrapDay(_dragMinutes)
                : Math.Clamp(_dragMinutes, MinMinutes, MaxMinutes);

            double snapped = TimeDialMath.Snap(_dragMinutes, StepMinutes);
            if (Mode == TimeDialMode.Duration)
            {
                snapped = Math.Clamp(snapped, MinMinutes, MaxMinutes);
            }
            SetFromInput(snapped, commit: false);
            return;
        }

        if (_grab == Grab.None && Mode == TimeDialMode.Time && !Is24Hour)
        {
            double dx = local.X - center.X;
            double dy = local.Y - center.Y;
            bool overReadout = Math.Sqrt(dx * dx + dy * dy) < radius * 0.5;
            if (overReadout != _readoutHovered)
            {
                _readoutHovered = overReadout;
                InvalidateSurface();
            }
        }
    }

    private void OnSurfacePointerUp(PointerEvent e)
    {
        if (_grab == Grab.None || e.PointerId != _pointerId)
        {
            return;
        }

        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        Grab ended = _grab;
        _grab = Grab.None;
        _pointerId = -1;

        if (ended == Grab.Readout)
        {
            Point local = ToLocalPoint(e);
            var (center, radius) = Track;
            double dx = local.X - center.X;
            double dy = local.Y - center.Y;
            if (Math.Sqrt(dx * dx + dy * dy) < radius * 0.55)
            {
                SwitchHalfOfDay();
            }
            return;
        }

        if (ended == Grab.Track)
        {
            SetPressed(false);
            OnValueCommitted?.Invoke(CurrentValue);
        }
    }

    private void OnSurfacePointerCancel(PointerEvent e)
    {
        if (_grab == Grab.None || e.PointerId != _pointerId)
        {
            return;
        }

        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        bool wasTrack = _grab == Grab.Track;
        _grab = Grab.None;
        _pointerId = -1;

        if (wasTrack)
        {
            SetPressed(false);
            OnValueCommitted?.Invoke(CurrentValue);
        }
    }

    private void OnSurfacePointerLeave(PointerEvent e)
    {
        if (_readoutHovered)
        {
            _readoutHovered = false;
            InvalidateSurface();
        }
    }

    private void OnSurfaceWheel(WheelEvent e)
    {
        if (Disabled || MathF.Abs(e.DeltaY) < 0.01f)
        {
            return;
        }

        // AwAUI WheelEvent.DeltaY follows DOM convention (+down, -up); invert so wheel-up steps forward like TKCode.Arc
        double delta = e.IsPrecise
            ? -e.DeltaY / 40.0
            : Math.Sign(-e.DeltaY);

        _wheelAccum += delta;
        int steps = (int)Math.Truncate(_wheelAccum);
        if (steps != 0)
        {
            _wheelAccum -= steps;
            StepBy(steps);
        }
        e.PreventDefault();
    }

    // --- Keyboard & Focus -------------------------------------------------------------------------

    private void OnSurfaceFocus(FocusEvent e)
    {
        _isFocused = true;
        _focusVisible = !_pointerFocusing;
        InvalidateSurface();
    }

    private void OnSurfaceBlur(FocusEvent e)
    {
        _isFocused = false;
        _focusVisible = false;
        InvalidateSurface();
    }

    private void OnSurfaceKeyDown(KeyEvent e)
    {
        if (Disabled)
        {
            return;
        }

        double large = Math.Max(StepMinutes, LargeStep.TotalMinutes);
        string key = e.Key;

        switch (key)
        {
            case "ArrowUp":
            case "ArrowRight":
                _focusVisible = _isFocused;
                StepBy(1);
                break;

            case "ArrowDown":
            case "ArrowLeft":
                _focusVisible = _isFocused;
                StepBy(-1);
                break;

            case "PageUp":
                _focusVisible = _isFocused;
                MoveBy(large);
                break;

            case "PageDown":
                _focusVisible = _isFocused;
                MoveBy(-large);
                break;

            case "Home":
                _focusVisible = _isFocused;
                SetFromInput(MinMinutes, commit: true);
                break;

            case "End":
                _focusVisible = _isFocused;
                SetFromInput(MaxMinutes, commit: true);
                break;

            case "a":
            case "A":
                if (Mode != TimeDialMode.Time)
                {
                    return;
                }
                if (_currentMinutes >= TimeDialMath.MinutesPerHalfDay)
                {
                    SwitchHalfOfDay();
                }
                break;

            case "p":
            case "P":
                if (Mode != TimeDialMode.Time)
                {
                    return;
                }
                if (_currentMinutes < TimeDialMath.MinutesPerHalfDay)
                {
                    SwitchHalfOfDay();
                }
                break;

            default:
                return;
        }

        e.PreventDefault();
    }

    // --- Paint ------------------------------------------------------------------------------------

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var (main, unit) = TimeDialMath.Readout(
            CoerceMinutes(_currentMinutes),
            Mode,
            Is24Hour,
            AmText,
            PmText,
            HoursText,
            MinutesText);

        var paintState = new TimeDialRenderer.PaintState
        {
            Tokens = tokens,
            Mode = Mode,
            ShownMinutes = _shownSpring.Value,
            TurnMinutes = TurnMinutes,
            StepMinutes = StepMinutes,
            PressProgress = _pressSpring.Value,
            MainText = main,
            UnitText = unit,
            IsFocusVisible = _isFocused && _focusVisible,
            ReadoutHovered = _readoutHovered,
            ReadoutInteractive = Mode == TimeDialMode.Time && !Is24Hour,
            Disabled = Disabled,
        };

        _renderer.Render(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, in paintState);
    }
}
