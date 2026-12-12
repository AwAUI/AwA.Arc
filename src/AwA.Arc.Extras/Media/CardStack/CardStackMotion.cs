using System;
using AwA.Arc.Motion;
using AwAUI.UI;

namespace AwA.Arc;

internal enum CardTweenEasing : byte
{
    Linear = 0,
    Enter = 1,
    Standard = 2,
}

/// <summary>
/// Allocation-free imperative scalar motion track supporting both closed-form damped harmonic springs
/// (with velocity preservation and optional start delay) and eased tweens.
/// Drives <see cref="CardStack"/> transforms and opacities with zero per-frame DOM rebuilds.
/// </summary>
internal struct CardScalarTrack
{
    private enum Mode : byte
    {
        Idle = 0,
        Spring = 1,
        Tween = 2,
    }

    private Mode _mode;
    private double _value;
    private double _velocity;
    private double _target;
    private double _startValue;
    private double _startTimeSec;
    private double _delaySec;
    private double _durationSec;
    private SpringSpec _spring;
    private CardTweenEasing _easing;
    private double _restDelta;
    private double _restSpeed;

    public CardScalarTrack(double initial)
    {
        _mode = Mode.Idle;
        _value = initial;
        _velocity = 0.0;
        _target = initial;
        _startValue = initial;
        _restDelta = 0.002;
        _restSpeed = 0.01;
    }

    public readonly double Value => _value;
    public readonly double Velocity => _velocity;
    public readonly double Target => _target;
    public readonly bool IsActive => _mode != Mode.Idle;

    public void Jump(double value)
    {
        _mode = Mode.Idle;
        _value = value;
        _target = value;
        _startValue = value;
        _velocity = 0.0;
    }

    public void Stop()
    {
        _mode = Mode.Idle;
        _target = _value;
        _velocity = 0.0;
    }

    public void AnimateSpring(
        double nowSec,
        double target,
        in SpringSpec spring,
        double? initialVelocity = null,
        double delaySec = 0.0,
        double restDelta = 0.005,
        double restSpeed = 0.02)
    {
        double v0 = initialVelocity ?? _velocity;
        if (delaySec <= 0.0 && Math.Abs(_value - target) < restDelta && Math.Abs(v0) < restSpeed)
        {
            Jump(target);
            return;
        }

        _mode = Mode.Spring;
        _startValue = _value;
        _target = target;
        _velocity = v0;
        _spring = spring;
        _startTimeSec = nowSec;
        _delaySec = Math.Max(0.0, delaySec);
        _restDelta = restDelta;
        _restSpeed = restSpeed;
    }

    public void AnimateTween(
        double nowSec,
        double target,
        double durationSec,
        CardTweenEasing easing,
        double delaySec = 0.0)
    {
        if (durationSec <= 0.0 && delaySec <= 0.0)
        {
            Jump(target);
            return;
        }

        _mode = Mode.Tween;
        _startValue = _value;
        _target = target;
        _velocity = 0.0;
        _startTimeSec = nowSec;
        _delaySec = Math.Max(0.0, delaySec);
        _durationSec = Math.Max(1e-4, durationSec);
        _easing = easing;
    }

    /// <summary>
    /// Advances the track to <paramref name="nowSec"/>.
    /// Returns true if the track just completed on this tick.
    /// </summary>
    public bool Step(double nowSec)
    {
        if (_mode == Mode.Idle)
        {
            return false;
        }

        double elapsed = nowSec - _startTimeSec - _delaySec;
        if (elapsed <= 0.0)
        {
            return false;
        }

        if (_mode == Mode.Tween)
        {
            double raw = Math.Clamp(elapsed / _durationSec, 0.0, 1.0);
            double eased = _easing switch
            {
                CardTweenEasing.Enter => CardStackMath.EaseEnter(raw),
                CardTweenEasing.Standard => CardStackMath.EaseStandard(raw),
                _ => raw,
            };
            _value = _startValue + (_target - _startValue) * eased;
            if (raw >= 1.0)
            {
                _value = _target;
                _velocity = 0.0;
                _mode = Mode.Idle;
                return true;
            }
            return false;
        }

        // Closed-form spring evaluation
        double x0 = _startValue - _target;
        var (disp, vel) = SpringSolver.Evaluate(_spring, x0, _velocity, elapsed);
        _value = _target + disp;

        if ((Math.Abs(disp) < _restDelta && Math.Abs(vel) < _restSpeed) || elapsed > 6.0)
        {
            _value = _target;
            _velocity = 0.0;
            _mode = Mode.Idle;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Updates the current spring velocity snapshot before re-targeting mid-flight so velocity is preserved seamlessly.
    /// </summary>
    public void SyncVelocity(double nowSec)
    {
        if (_mode != Mode.Spring)
        {
            return;
        }
        double elapsed = nowSec - _startTimeSec - _delaySec;
        if (elapsed <= 0.0)
        {
            return;
        }
        var (disp, vel) = SpringSolver.Evaluate(_spring, _startValue - _target, _velocity, elapsed);
        _value = _target + disp;
        _velocity = vel;
    }
}

/// <summary>
/// Per-card imperative motion state and DOM element references for one realized card in <see cref="CardStack"/>.
/// Every animation frame writes directly via <see cref="Element.SetStyleOverride"/> without rebuilding the VDOM.
/// </summary>
internal sealed class CardMotionSlot
{
    public int Index { get; set; }
    public string CardId { get; set; } = "";
    public int Slot { get; set; }
    public double Tilt { get; set; } = 1.0;

    public bool IsInteractive { get; set; }
    public bool IsDragging { get; set; }
    public bool IsFlying { get; set; }
    public bool IsHoming { get; set; }
    public bool WasDecided { get; set; }
    public bool IsSettled { get; set; } = true;

    public CardScalarTrack X = new(0.0);
    public CardScalarTrack Y = new(0.0);
    public CardScalarTrack Fade = new(1.0);
    public CardScalarTrack Depth = new(0.0);
    public CardScalarTrack Shadow = new(0.0);

    public Ref<Element> SlotRef { get; } = new();
    public Ref<Element> CardRef { get; } = new();
    public Ref<Element> ShadowRef { get; } = new();
    public Ref<Element> ShadeRef { get; } = new();
    public Ref<Element> KeepStampRef { get; } = new();
    public Ref<Element> PassStampRef { get; } = new();
    public Ref<Element> FocusRingRef { get; } = new();

    public bool HasActiveMotion
        => X.IsActive || Y.IsActive || Fade.IsActive || Depth.IsActive || Shadow.IsActive;

    public void Reset(int index, string cardId, int slot)
    {
        Index = index;
        CardId = cardId;
        Slot = slot;
        Tilt = 1.0;
        IsDragging = false;
        IsFlying = false;
        IsHoming = false;
        WasDecided = false;
        IsSettled = true;
        X.Jump(0.0);
        Y.Jump(0.0);
        Fade.Jump(1.0);
        Depth.Jump(slot);
        Shadow.Jump(0.0);
    }
}
