using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>
/// The motion constants fitted frame by frame from official Arc Voice recorder (design reference notes 6.1–6.6),
/// plus zero-allocation spring/tween drivers for presence pop-ins, blur fades, and layout rect morphs.
/// </summary>
internal static class VoiceRecorderMotion
{
    /// <summary>
    /// The layout morph (mic to bar, bar to mic, bar to bubble): ω 12.4 rad/s, ζ 1.00 (k ≈ 153.8, c ≈ 24.8),
    /// 99% at about 530ms, at rest by about 950ms.
    /// </summary>
    public static readonly SpringSpec Layout = SpringSpec.FromPhysical(12.4 * 12.4, 2.0 * 12.4);

    /// <summary>The trash, stop and send buttons popping in: ω 20.1, ζ 1.00 (Arc's 500ms linear() curve).</summary>
    public static readonly SpringSpec PopIn = SpringSpec.FromPhysical(20.1 * 20.1, 2.0 * 20.1);

    /// <summary>The mic coming back after a send: ω 12.5, ζ 1.00 (Arc's 700ms linear() curve).</summary>
    public static readonly SpringSpec MicReturn = SpringSpec.FromPhysical(12.5 * 12.5, 2.0 * 12.5);

    /// <summary>Under reduced motion the pop-ins keep their opacity over about the same time.</summary>
    public const double ReducedPopInSeconds = 0.500;

    public const double ReducedMicReturnSeconds = 0.700;

    /// <summary>Presence exit duration: 120ms cubic ease-out.</summary>
    public const double PresenceOutSeconds = 0.120;

    /// <summary>BlurFade timings: out 120ms, in 240ms after 50ms delay (no delay under Reduced), 2px blur.</summary>
    public const double BlurFadeOutSeconds = 0.120;
    public const double BlurFadeInSeconds = 0.240;
    public const double BlurFadeInDelaySeconds = 0.050;
    public const double BlurRadius = 2.0;

    /// <summary>The scale the trash, stop and send buttons pop in from (and leave to).</summary>
    public const double SideFromScale = 0.7;

    /// <summary>The scale the mic pops back in from after a send.</summary>
    public const double MicFromScale = 0.8;

    /// <summary>The list's glide to the bottom after a send (134ms, in-out).</summary>
    public static readonly TimeSpan Scroll = TimeSpan.FromMilliseconds(134);

    /// <summary>The record dot breathes 1 → 0.35 → 1 every 1.2 seconds, each half ease-in-out.</summary>
    public const double DotPeriod = 1.2;

    public const double DotLow = 0.35;

    /// <summary>The record dot's opacity <paramref name="seconds"/> into the take.</summary>
    public static double DotOpacity(double seconds)
    {
        double phase = (seconds % DotPeriod) / DotPeriod;
        if (phase < 0)
        {
            phase += 1.0;
        }
        double half = phase < 0.5 ? phase * 2.0 : (1.0 - phase) * 2.0;
        double eased = half < 0.5 ? 2.0 * half * half : 1.0 - Math.Pow(-2.0 * half + 2.0, 2.0) / 2.0;
        return 1.0 - (1.0 - DotLow) * eased;
    }

    /// <summary>Cubic ease-out: 1 - (1 - t)^3.</summary>
    public static double EaseOutCubic(double t)
    {
        double u = 1.0 - Math.Clamp(t, 0.0, 1.0);
        return 1.0 - u * u * u;
    }

    /// <summary>Arc enter / standard deceleration curve (approximates cubic-bezier(0.2, 0, 0, 1)).</summary>
    public static double EaseStandard(double t)
    {
        double x = Math.Clamp(t, 0.0, 1.0);
        // Smooth fast-out deceleration matching Arc Standard/Enter feel.
        return 1.0 - Math.Pow(1.0 - x, 3.0);
    }

    /// <summary>Arc exit acceleration curve (approximates cubic-bezier(0.4, 0, 1, 1)).</summary>
    public static double EaseExit(double t)
    {
        double x = Math.Clamp(t, 0.0, 1.0);
        return x * x;
    }
}

/// <summary>
/// Presence channel matching <c>VoiceRecorderPresence</c>:
/// spring enter in Full motion (scale from <see cref="FromScale"/> + opacity on one curve),
/// tween enter in Reduced motion (opacity only), 120ms ease-out exit, instant under Off.
/// </summary>
internal sealed class VoiceRecorderPresenceChannel
{
    private readonly SpringSpec _enterSpring;
    private readonly double _reducedEnterSeconds;
    private double _value;
    private double _velocity;
    private bool _animating;
    private bool _usingTween;
    private double _tweenStart;
    private double _tweenTarget;
    private double _tweenElapsed;
    private double _tweenDuration;

    public VoiceRecorderPresenceChannel(double fromScale, SpringSpec enterSpring, double reducedEnterSeconds, bool initialShown)
    {
        FromScale = fromScale;
        _enterSpring = enterSpring;
        _reducedEnterSeconds = reducedEnterSeconds;
        IsShown = initialShown;
        _value = initialShown ? 1.0 : 0.0;
    }

    public double FromScale { get; }

    public bool IsShown { get; private set; }

    public double Value => _value;

    public bool IsVisible => IsShown || _value > 0.002;

    public bool IsAnimating => _animating;

    public void Set(bool shown)
    {
        IsShown = shown;
        _value = shown ? 1.0 : 0.0;
        _velocity = 0.0;
        _animating = false;
        _usingTween = false;
    }

    public void Show(ArcMotionLevel level)
    {
        if (IsShown)
        {
            return;
        }
        IsShown = true;
        if (level == ArcMotionLevel.Off)
        {
            Set(true);
            return;
        }
        if (!_animating && _value <= 0.001)
        {
            _value = 0.0;
            _velocity = 0.0;
        }
        _animating = true;
        if (level == ArcMotionLevel.Full)
        {
            _usingTween = false;
        }
        else
        {
            _usingTween = true;
            _tweenStart = _value;
            _tweenTarget = 1.0;
            _tweenElapsed = 0.0;
            _tweenDuration = _reducedEnterSeconds;
        }
    }

    public void Hide(ArcMotionLevel level)
    {
        if (!IsShown)
        {
            return;
        }
        IsShown = false;
        if (level == ArcMotionLevel.Off)
        {
            Set(false);
            return;
        }
        _animating = true;
        _usingTween = true;
        _velocity = 0.0;
        _tweenStart = _value;
        _tweenTarget = 0.0;
        _tweenElapsed = 0.0;
        _tweenDuration = VoiceRecorderMotion.PresenceOutSeconds;
    }

    public bool Step(double dt)
    {
        if (!_animating)
        {
            return false;
        }
        if (_usingTween)
        {
            _tweenElapsed += dt;
            double t = _tweenDuration <= 0 ? 1.0 : Math.Clamp(_tweenElapsed / _tweenDuration, 0.0, 1.0);
            double eased = _tweenTarget > _tweenStart
                ? VoiceRecorderMotion.EaseStandard(t)
                : VoiceRecorderMotion.EaseOutCubic(t);
            _value = _tweenStart + (_tweenTarget - _tweenStart) * eased;
            if (t >= 1.0)
            {
                _value = _tweenTarget;
                _animating = false;
                return false;
            }
            return true;
        }

        double target = IsShown ? 1.0 : 0.0;
        bool moving = ArcSpecialParts.StepSpring(ref _value, ref _velocity, target, dt, in _enterSpring);
        if (!moving)
        {
            _value = target;
            _velocity = 0.0;
            _animating = false;
        }
        return moving;
    }

    public double ScaleFor(ArcMotionLevel level) =>
        level == ArcMotionLevel.Full ? FromScale + (1.0 - FromScale) * _value : 1.0;
}

/// <summary>
/// Blur-fade channel matching <c>VoiceRecorderBlurFade</c>:
/// out over 120ms (exit curve), in over 240ms (standard curve) after 50ms delay (no delay under Reduced), 2px blur.
/// </summary>
internal sealed class VoiceRecorderBlurFadeChannel
{
    private double _value;
    private bool _animating;
    private double _start;
    private double _target;
    private double _elapsed;
    private double _delay;
    private double _duration;

    public VoiceRecorderBlurFadeChannel(bool initialShown)
    {
        IsShown = initialShown;
        _value = initialShown ? 1.0 : 0.0;
    }

    public bool IsShown { get; private set; }

    public double Value => _value;

    public bool IsAnimating => _animating;

    public void Set(bool shown)
    {
        IsShown = shown;
        _value = shown ? 1.0 : 0.0;
        _animating = false;
    }

    public void Show(ArcMotionLevel level)
    {
        if (IsShown)
        {
            return;
        }
        IsShown = true;
        if (level == ArcMotionLevel.Off)
        {
            Set(true);
            return;
        }
        _animating = true;
        _start = _value;
        _target = 1.0;
        _elapsed = 0.0;
        _delay = level == ArcMotionLevel.Full ? VoiceRecorderMotion.BlurFadeInDelaySeconds : 0.0;
        _duration = VoiceRecorderMotion.BlurFadeInSeconds;
    }

    public void Hide(ArcMotionLevel level)
    {
        if (!IsShown)
        {
            return;
        }
        IsShown = false;
        if (level == ArcMotionLevel.Off)
        {
            Set(false);
            return;
        }
        _animating = true;
        _start = _value;
        _target = 0.0;
        _elapsed = 0.0;
        _delay = 0.0;
        _duration = VoiceRecorderMotion.BlurFadeOutSeconds;
    }

    public bool Step(double dt)
    {
        if (!_animating)
        {
            return false;
        }
        _elapsed += dt;
        if (_elapsed < _delay)
        {
            return true;
        }
        double active = _elapsed - _delay;
        double t = _duration <= 0 ? 1.0 : Math.Clamp(active / _duration, 0.0, 1.0);
        double eased = _target > _start
            ? VoiceRecorderMotion.EaseStandard(t)
            : VoiceRecorderMotion.EaseExit(t);
        _value = _start + (_target - _start) * eased;
        if (t >= 1.0)
        {
            _value = _target;
            _animating = false;
            return false;
        }
        return true;
    }
}

/// <summary>
/// 4-channel critically damped spring (<see cref="VoiceRecorderMotion.Layout"/>) for rect morphs
/// (mic→capsule, capsule→mic, capsule→bubble) that preserves velocity when retargeted mid-flight.
/// </summary>
internal sealed class VoiceRecorderRectSpring
{
    private double _x, _y, _w, _h;
    private double _vx, _vy, _vw, _vh;
    private double _tx, _ty, _tw, _th;
    private bool _active;

    public bool IsActive => _active;

    public Rect Current => new((float)_x, (float)_y, MathF.Max(0f, (float)_w), MathF.Max(0f, (float)_h));

    public void Start(Rect from, Rect to)
    {
        if (!_active)
        {
            _x = from.X;
            _y = from.Y;
            _w = from.Width;
            _h = from.Height;
            _vx = _vy = _vw = _vh = 0.0;
        }
        _tx = to.X;
        _ty = to.Y;
        _tw = to.Width;
        _th = to.Height;
        _active = true;
    }

    public void Retarget(Rect to)
    {
        if (!_active)
        {
            return;
        }
        _tx = to.X;
        _ty = to.Y;
        _tw = to.Width;
        _th = to.Height;
    }

    public void Stop()
    {
        _active = false;
        _vx = _vy = _vw = _vh = 0.0;
    }

    public bool Step(double dt)
    {
        if (!_active)
        {
            return false;
        }
        var spec = VoiceRecorderMotion.Layout;
        bool mx = StepChannel(ref _x, ref _vx, _tx, dt, in spec);
        bool my = StepChannel(ref _y, ref _vy, _ty, dt, in spec);
        bool mw = StepChannel(ref _w, ref _vw, _tw, dt, in spec);
        bool mh = StepChannel(ref _h, ref _vh, _th, dt, in spec);
        if (!mx && !my && !mw && !mh)
        {
            _x = _tx;
            _y = _ty;
            _w = _tw;
            _h = _th;
            _vx = _vy = _vw = _vh = 0.0;
            _active = false;
            return false;
        }
        return true;
    }

    private static bool StepChannel(ref double value, ref double velocity, double target, double dt, in SpringSpec spec)
    {
        double dx = value - target;
        if (Math.Abs(dx) < 0.05 && Math.Abs(velocity) < 0.25)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        var (nextDx, nextV) = SpringSolver.Evaluate(spec, dx, velocity, dt);
        value = target + nextDx;
        velocity = nextV;
        return Math.Abs(nextDx) >= 0.05 || Math.Abs(nextV) >= 0.25;
    }
}
