using System;

namespace AwA.Arc.Special;

/// <summary>
/// 240 Hz sub-stepped spring physics engine for <see cref="PadlockToggle"/>, ported 1:1 from
/// <c>TKCode.Arc.PadlockToggle.Motion.cs</c>:
/// <list type="bullet">
///   <item>Two-phase locking choreography (swivel alignment above body shoulder -> latch catch &amp; floor stop with restitution);</item>
///   <item>Physical lock-impact impulse (body vertical dip, squash/stretch, pitch nod, keyhole ignition overshoot, shockwave ring, metallic glint, label roll);</item>
///   <item>Unlock spring pop against collar stop with bounce and lagging swivel open;</item>
///   <item>Read-only damped rattle oscillation, pointer hover tilt, wandering/pointer-tracking/focus-boosted light streak, and 30 fps idle sway/breath.</item>
/// </list>
/// </summary>
internal sealed class PadlockTogglePhysics
{
    public const double OpenSwivelAngle = 148.0;
    public const double AlignmentAngle = 18.0;
    public const double RestOnBodyTravel = 0.42;

    public const double OpenLeanAngle = -2.6;
    public const double RingDuration = 0.72;
    public const double GlintDuration = 0.65;
    public const double RattleDuration = 0.36;
    public const double LabelRollDuration = 0.28;

    public enum ShackleMode
    {
        Rest,
        Locking,
        Unlocking,
        Dragging,
        SettlingLocked,
    }

    private ShackleMode _shackleMode = ShackleMode.Rest;
    private double _shackleTravel = 1.0;
    private double _shackleTravelVel;
    private double _swivel = OpenSwivelAngle;
    private double _swivelVel;
    private double _dragTargetTravel = 1.0;
    private double _dragTargetSwivel = OpenSwivelAngle;
    private bool _unlockCollarHit = true;

    private bool _snapPending;
    private bool _snapTargetLocked;

    private double _bodyY;
    private double _bodyYVel;
    private double _squash;
    private double _squashVel;
    private double _lean = OpenLeanAngle;
    private double _leanVel;
    private double _tiltX;
    private double _tiltXVel;
    private double _tiltY;
    private double _tiltYVel;
    private double _tiltXGoal;
    private double _tiltYGoal;
    private double _press;
    private double _pressVel;
    private double _pressTarget;

    private double _glow;
    private double _glowVel;
    private double _ringClock = -1;
    private double _glintClock = -1;
    private double _rattleClock = -1;

    private double _labelProgress = 1.0;
    private bool _labelFromLocked;
    private bool _labelToLocked;
    private int _labelRollDirection = 1;

    private bool _hovered;
    private double _streakX = 0.32;
    private double _streakXVel;
    private double _streakGoalX = 0.32;
    private double _streakBoost;
    private double _streakBoostVel;

    private double _ambient;
    private double _ambientSinceDraw;

    public ShackleMode Mode => _shackleMode;
    public double ShackleTravel => _shackleTravel;
    public double SwivelAngle => _swivel;
    public double BodyBounceOffset => _bodyY;
    public double BodySquash => _squash;
    public double TiltX => _tiltX;
    public double TiltY => _tiltY;
    public double Press => _press;
    public double GlowLevel => _glow;
    public double StreakX => _streakX;
    public double StreakBoost => _streakBoost;
    public double LabelRollProgress => _labelProgress;
    public bool LabelFromLocked => _labelFromLocked;
    public bool LabelToLocked => _labelToLocked;
    public int LabelRollDirection => _labelRollDirection;
    public double RingClock => _ringClock;
    public double GlintClock => _glintClock;
    public double RattleClock => _rattleClock;
    public double RingProgress => _ringClock < 0 ? 0.0 : Math.Clamp(_ringClock / RingDuration, 0.0, 1.0);
    public double GlintProgress => _glintClock < 0 ? 0.0 : Math.Clamp(_glintClock / GlintDuration, 0.0, 1.0);
    public bool IsRattling => _rattleClock >= 0;

    public void SnapToState(bool locked, bool isFocusVisible)
    {
        _shackleMode = ShackleMode.Rest;
        _shackleTravel = locked ? 0.0 : 1.0;
        _shackleTravelVel = 0;
        _swivel = locked ? 0.0 : OpenSwivelAngle;
        _swivelVel = 0;
        _dragTargetTravel = _shackleTravel;
        _dragTargetSwivel = _swivel;
        _unlockCollarHit = !locked;
        _snapPending = false;
        _bodyY = 0;
        _bodyYVel = 0;
        _squash = 0;
        _squashVel = 0;
        _lean = locked ? 0.0 : OpenLeanAngle;
        _leanVel = 0;
        _tiltX = _tiltXGoal = 0;
        _tiltY = _tiltYGoal = 0;
        _tiltXVel = _tiltYVel = 0;
        _press = _pressTarget = 0;
        _pressVel = 0;
        _glow = locked ? 1.0 : 0.0;
        _glowVel = 0;
        _ringClock = -1;
        _glintClock = -1;
        _rattleClock = -1;
        _labelProgress = 1.0;
        _labelFromLocked = locked;
        _labelToLocked = locked;
        _streakBoost = isFocusVisible ? 1.0 : 0.0;
        _streakBoostVel = 0;
    }

    public void OnLockedStateChanged(bool locked, bool isFullMotion, bool isFocusVisible, out bool immediateSnap)
    {
        if (!isFullMotion)
        {
            SnapToState(locked, isFocusVisible);
            immediateSnap = true;
            return;
        }

        immediateSnap = false;
        _snapPending = true;
        _snapTargetLocked = locked;
        if (locked)
        {
            _shackleMode = ShackleMode.Locking;
            if (Math.Abs(_swivel) <= AlignmentAngle && _shackleTravelVel > -2.0)
            {
                _shackleTravelVel = Math.Min(_shackleTravelVel, -2.5);
            }
        }
        else
        {
            _shackleMode = ShackleMode.Unlocking;
            _unlockCollarHit = false;
            _shackleTravelVel = Math.Max(_shackleTravelVel, 6.4);
            _bodyYVel += 0.48;
            _squashVel -= 1.45;
            _tiltXVel -= 5.0;
            StartLabelRoll(toLocked: false);
        }
    }

    public void StartLabelRoll(bool toLocked)
    {
        if (_labelToLocked == toLocked && _labelProgress < 1.0)
        {
            return;
        }
        _labelFromLocked = _labelProgress >= 0.5 ? _labelToLocked : _labelFromLocked;
        _labelToLocked = toLocked;
        _labelRollDirection = toLocked ? 1 : -1;
        _labelProgress = 0.0;
    }

    public bool PlayRattle(bool locked, bool isFullMotion)
    {
        if (!isFullMotion)
        {
            return false;
        }
        _rattleClock = 0;
        _shackleTravelVel += locked ? 0.9 : -0.9;
        return true;
    }

    public void BeginDrag()
    {
        _shackleMode = ShackleMode.Dragging;
        _dragTargetTravel = _shackleTravel;
        _dragTargetSwivel = _swivel;
    }

    public void UpdateDrag(double targetTravel, double targetSwivel, bool isFullMotion)
    {
        _dragTargetTravel = targetTravel;
        _dragTargetSwivel = targetSwivel;
        if (!isFullMotion)
        {
            _shackleTravel = targetTravel;
            _swivel = targetSwivel;
        }
    }

    public void SetDragReleaseVelocity(double travelVel)
    {
        _shackleTravelVel = Math.Clamp(travelVel, -14.0, 14.0);
    }

    public void CancelDragToRest(bool locked, bool isFullMotion, bool isFocusVisible)
    {
        if (!isFullMotion)
        {
            SnapToState(locked, isFocusVisible);
            return;
        }

        _snapPending = false;
        if (locked)
        {
            _shackleMode = ShackleMode.SettlingLocked;
        }
        else
        {
            _shackleMode = ShackleMode.Unlocking;
            _unlockCollarHit = true;
        }
    }

    public void SetPressTarget(double target, bool isFullMotion)
    {
        _pressTarget = target;
        if (!isFullMotion)
        {
            _press = target;
            _pressVel = 0;
        }
    }

    public void SetHoverTarget(bool hovered, double nx, double ny, bool entered, bool isFullMotion)
    {
        _hovered = hovered;
        if (hovered)
        {
            _tiltXGoal = 5.0 * (0.5 - ny);
            _tiltYGoal = 6.0 * (nx - 0.5);
            _streakGoalX = nx;
            if (entered && isFullMotion)
            {
                _streakX = nx < 0.5 ? -0.15 : 1.15;
                _streakXVel = 0;
            }
        }
        else
        {
            _tiltXGoal = 0;
            _tiltYGoal = 0;
        }
    }

    public void SyncFocusInstant(bool isFocusVisible)
    {
        _streakBoost = isFocusVisible ? 1.0 : 0.0;
        _streakBoostVel = 0;
    }

    public readonly record struct StepOutcome(bool NeedsPaint, bool KeepRunning, bool? SnappedLocked);

    public StepOutcome StepFrame(double seconds, bool locked, bool isFullMotion, bool isFocusVisible, bool isVisibleAndMounted)
    {
        if (!isFullMotion)
        {
            SnapToState(locked, isFocusVisible);
            return new StepOutcome(NeedsPaint: true, KeepRunning: false, SnappedLocked: null);
        }

        double dt = Math.Min(Math.Max(seconds, 0.0), 0.05);
        bool ambient = isVisibleAndMounted;

        if (IsSettledForIdle(locked, isFocusVisible))
        {
            _ambient += dt;
            bool paint = false;
            if (ambient)
            {
                _ambientSinceDraw += dt;
                if (_ambientSinceDraw >= 1.0 / 30.0)
                {
                    double idleDt = Math.Min(_ambientSinceDraw, 0.05);
                    _ambientSinceDraw = 0;
                    double streakGoal = 0.5 + (0.28 * Math.Sin(_ambient * 0.42));
                    StepSpring(ref _streakX, ref _streakXVel, streakGoal, 18, 8.5, idleDt * 0.5);
                    StepSpring(ref _streakX, ref _streakXVel, streakGoal, 18, 8.5, idleDt * 0.5);
                    paint = true;
                }
            }
            return new StepOutcome(NeedsPaint: paint, KeepRunning: ambient, SnappedLocked: null);
        }

        int steps = Math.Max(1, (int)Math.Ceiling(dt * 240.0));
        double h = dt / steps;
        bool moving = false;
        bool? snapToFire = null;

        for (int i = 0; i < steps; i++)
        {
            moving |= IntegrateSubstep(h, locked, isFocusVisible, ref snapToFire);
        }

        moving |= AdvanceClocks(dt);

        bool needsPaint = false;
        if (moving)
        {
            _ambientSinceDraw = 0;
            needsPaint = true;
        }
        else if (ambient)
        {
            _ambientSinceDraw += dt;
            if (_ambientSinceDraw >= 1.0 / 30.0)
            {
                _ambientSinceDraw = 0;
                needsPaint = true;
            }
        }

        return new StepOutcome(NeedsPaint: needsPaint, KeepRunning: moving || ambient, SnappedLocked: snapToFire);
    }

    public bool IsSettledForIdle(bool locked, bool isFocusVisible)
    {
        if (_shackleMode != ShackleMode.Rest || _hovered || _snapPending)
        {
            return false;
        }
        if (_ringClock >= 0 || _glintClock >= 0 || _rattleClock >= 0 || _labelProgress < 1.0)
        {
            return false;
        }
        double restTravel = locked ? 0.0 : 1.0;
        double restSwivel = locked ? 0.0 : OpenSwivelAngle;
        double leanGoal = locked ? 0.0 : OpenLeanAngle;
        double glowGoal = locked ? 1.0 : 0.0;
        double boostGoal = isFocusVisible ? 1.0 : 0.0;

        return Math.Abs(_shackleTravel - restTravel) <= 0.001 && Math.Abs(_shackleTravelVel) <= 0.04
               && Math.Abs(_swivel - restSwivel) <= 0.05 && Math.Abs(_swivelVel) <= 0.4
               && Math.Abs(_bodyY) <= 0.0004 && Math.Abs(_bodyYVel) <= 0.004
               && Math.Abs(_squash) <= 0.0006 && Math.Abs(_squashVel) <= 0.006
               && Math.Abs(_lean - leanGoal) <= 0.01 && Math.Abs(_leanVel) <= 0.08
               && Math.Abs(_tiltX - _tiltXGoal) <= 0.01 && Math.Abs(_tiltXVel) <= 0.08
               && Math.Abs(_tiltY - _tiltYGoal) <= 0.01 && Math.Abs(_tiltYVel) <= 0.08
               && Math.Abs(_press - _pressTarget) <= 0.001 && Math.Abs(_pressVel) <= 0.01
               && Math.Abs(_glow - glowGoal) <= 0.002 && Math.Abs(_glowVel) <= 0.01
               && Math.Abs(_streakBoost - boostGoal) <= 0.002 && Math.Abs(_streakBoostVel) <= 0.01;
    }

    private static void StepSpring(ref double x, ref double v, double goal, double k, double c, double h)
    {
        double a = (k * (goal - x)) - (c * v);
        v += a * h;
        x += v * h;
    }

    private static void StepStop(ref double x, ref double v, double k, double c, double drive, double stop, double restitution, bool up, double h)
    {
        double a = (k * (drive - x)) - (c * v);
        v += a * h;
        x += v * h;
        if (up && x > stop)
        {
            x = stop;
            v = -Math.Abs(v) * restitution;
        }
        else if (!up && x < stop)
        {
            x = stop;
            v = Math.Abs(v) * restitution;
        }
    }

    private bool IntegrateSubstep(double h, bool locked, bool isFocusVisible, ref bool? snapToFire)
    {
        bool moving = false;

        // 1. Shackle travel and swivel choreography.
        switch (_shackleMode)
        {
            case ShackleMode.Locking:
            {
                if (Math.Abs(_swivel) > AlignmentAngle)
                {
                    StepSpring(ref _swivel, ref _swivelVel, 0.0, 270, 26, h);
                    double hoverGoal = Math.Max(RestOnBodyTravel, 0.86);
                    StepSpring(ref _shackleTravel, ref _shackleTravelVel, hoverGoal, 125, 22, h);
                    if (_shackleTravel < RestOnBodyTravel)
                    {
                        _shackleTravel = RestOnBodyTravel;
                        _shackleTravelVel = Math.Max(0, _shackleTravelVel);
                    }
                }
                else
                {
                    StepSpring(ref _swivel, ref _swivelVel, 0.0, 320, 34, h);
                    bool wasAbove = _shackleTravel > 0.002;
                    double preVel = _shackleTravelVel;
                    StepStop(ref _shackleTravel, ref _shackleTravelVel, 540, 18, -0.09, 0.0, 0.16, up: false, h);
                    if ((wasAbove && _shackleTravel <= 0.001) || (_snapPending && _snapTargetLocked && _shackleTravel <= 0.001))
                    {
                        TriggerLockImpact(preVel, ref snapToFire);
                    }
                    if (_shackleTravel <= 0.001 && Math.Abs(_shackleTravelVel) < 0.06
                        && Math.Abs(_swivel) < 0.08 && Math.Abs(_swivelVel) < 0.6)
                    {
                        if (_snapPending && _snapTargetLocked)
                        {
                            TriggerLockImpact(3.5, ref snapToFire);
                        }
                        _shackleTravel = 0.0;
                        _shackleTravelVel = 0;
                        _swivel = 0.0;
                        _swivelVel = 0;
                        _shackleMode = ShackleMode.Rest;
                    }
                }
                moving = true;
                break;
            }
            case ShackleMode.Unlocking:
            {
                bool wasBelow = _shackleTravel < 0.998;
                StepStop(ref _shackleTravel, ref _shackleTravelVel, 350, 16.5, 1.14, 1.0, 0.28, up: true, h);
                if (wasBelow && _shackleTravel >= 0.999)
                {
                    _unlockCollarHit = true;
                    if (_snapPending && !_snapTargetLocked)
                    {
                        _snapPending = false;
                        snapToFire = false;
                        _bodyYVel -= 0.14;
                    }
                }
                if (_unlockCollarHit || _shackleTravel >= 0.74)
                {
                    StepSpring(ref _swivel, ref _swivelVel, OpenSwivelAngle, 148, 13.5, h);
                }
                else
                {
                    StepSpring(ref _swivel, ref _swivelVel, 0.0, 260, 32, h);
                }
                if (Math.Abs(_shackleTravel - 1.0) < 0.002 && Math.Abs(_shackleTravelVel) < 0.06
                    && Math.Abs(_swivel - OpenSwivelAngle) < 0.1 && Math.Abs(_swivelVel) < 0.6)
                {
                    if (_snapPending && !_snapTargetLocked)
                    {
                        _snapPending = false;
                        snapToFire = false;
                    }
                    _shackleTravel = 1.0;
                    _shackleTravelVel = 0;
                    _swivel = OpenSwivelAngle;
                    _swivelVel = 0;
                    _shackleMode = ShackleMode.Rest;
                }
                moving = true;
                break;
            }
            case ShackleMode.Dragging:
            {
                StepSpring(ref _shackleTravel, ref _shackleTravelVel, _dragTargetTravel, 2400, 98, h);
                StepSpring(ref _swivel, ref _swivelVel, _dragTargetSwivel, 260, 28, h);
                if (!locked && Math.Abs(_swivel) > AlignmentAngle && _shackleTravel < RestOnBodyTravel - 0.06)
                {
                    _shackleTravel = RestOnBodyTravel - 0.06;
                    _shackleTravelVel = Math.Max(0, _shackleTravelVel);
                }
                moving = true;
                break;
            }
            case ShackleMode.SettlingLocked:
            {
                StepStop(ref _shackleTravel, ref _shackleTravelVel, 380, 30, -0.02, 0.0, 0.10, up: false, h);
                StepSpring(ref _swivel, ref _swivelVel, 0.0, 300, 34, h);
                if (_shackleTravel <= 0.001 && Math.Abs(_shackleTravelVel) < 0.04 && Math.Abs(_swivel) < 0.08)
                {
                    _shackleTravel = 0.0;
                    _shackleTravelVel = 0;
                    _swivel = 0.0;
                    _swivelVel = 0;
                    _shackleMode = ShackleMode.Rest;
                }
                moving = true;
                break;
            }
            default:
            {
                double restTravel = locked ? 0.0 : 1.0;
                double restSwivel = locked ? 0.0 : OpenSwivelAngle;
                if (Math.Abs(_shackleTravel - restTravel) > 0.001 || Math.Abs(_shackleTravelVel) > 0.04)
                {
                    StepSpring(ref _shackleTravel, ref _shackleTravelVel, restTravel, 300, 28, h);
                    moving = true;
                }
                else
                {
                    _shackleTravel = restTravel;
                    _shackleTravelVel = 0;
                }
                if (Math.Abs(_swivel - restSwivel) > 0.05 || Math.Abs(_swivelVel) > 0.4)
                {
                    StepSpring(ref _swivel, ref _swivelVel, restSwivel, 220, 24, h);
                    moving = true;
                }
                else
                {
                    _swivel = restSwivel;
                    _swivelVel = 0;
                }
                break;
            }
        }

        // 2. Body vertical bounce and impact squash.
        StepSpring(ref _bodyY, ref _bodyYVel, 0.0, 380, 19.5, h);
        StepSpring(ref _squash, ref _squashVel, 0.0, 460, 21.5, h);
        moving |= Math.Abs(_bodyY) > 0.0004 || Math.Abs(_bodyYVel) > 0.004
                  || Math.Abs(_squash) > 0.0006 || Math.Abs(_squashVel) > 0.006;

        // 3. Whole-lock lean, hover tilt, and press scale.
        double leanGoal = OpenLeanAngle * Math.Clamp(_swivel / OpenSwivelAngle, 0.0, 1.0);
        StepSpring(ref _lean, ref _leanVel, leanGoal, 110, 13.5, h);
        StepSpring(ref _tiltX, ref _tiltXVel, _tiltXGoal, 72, 13.5, h);
        StepSpring(ref _tiltY, ref _tiltYVel, _tiltYGoal, 72, 13.5, h);
        StepSpring(ref _press, ref _pressVel, _pressTarget, 680, 36, h);
        moving |= Math.Abs(_lean - leanGoal) > 0.01 || Math.Abs(_leanVel) > 0.08
                  || Math.Abs(_tiltX - _tiltXGoal) > 0.01 || Math.Abs(_tiltXVel) > 0.08
                  || Math.Abs(_tiltY - _tiltYGoal) > 0.01 || Math.Abs(_tiltYVel) > 0.08
                  || Math.Abs(_press - _pressTarget) > 0.001 || Math.Abs(_pressVel) > 0.01;

        // 4. Keyhole glow (ignites past full on lock impact; stays dark until impact lands).
        bool waitingForLockImpact = locked && _shackleMode == ShackleMode.Locking && _snapPending;
        double glowGoal = locked && !waitingForLockImpact ? 1.0 : 0.0;
        if (glowGoal > 0.5)
        {
            StepSpring(ref _glow, ref _glowVel, glowGoal, 135, 12.5, h);
        }
        else
        {
            StepSpring(ref _glow, ref _glowVel, 0.0, 95, 19.5, h);
        }
        if (_glow < 0)
        {
            _glow = 0;
            if (_glowVel < 0)
            {
                _glowVel = 0;
            }
        }
        moving |= Math.Abs(_glow - glowGoal) > 0.002 || Math.Abs(_glowVel) > 0.01;

        // 5. Light streak position and keyboard focus brightness boost.
        double streakGoal = _hovered ? _streakGoalX : (0.5 + (0.28 * Math.Sin(_ambient * 0.42)));
        StepSpring(ref _streakX, ref _streakXVel, streakGoal, _hovered ? 56 : 18, _hovered ? 12.5 : 8.5, h);
        double boostGoal = isFocusVisible ? 1.0 : 0.0;
        StepSpring(ref _streakBoost, ref _streakBoostVel, boostGoal, 180, 24, h);
        moving |= (_hovered && (Math.Abs(_streakX - streakGoal) > 0.002 || Math.Abs(_streakXVel) > 0.01))
                  || Math.Abs(_streakBoost - boostGoal) > 0.002 || Math.Abs(_streakBoostVel) > 0.01;

        return moving;
    }

    private void TriggerLockImpact(double preImpactVelocity, ref bool? snapToFire)
    {
        if (!_snapPending || !_snapTargetLocked)
        {
            return;
        }
        _snapPending = false;
        snapToFire = true;

        double impact = Math.Max(3.2, Math.Abs(preImpactVelocity));
        _bodyYVel += Math.Clamp(impact * 0.14, 0.40, 1.35);
        _squashVel += Math.Clamp(impact * 0.46, 1.35, 4.10);
        _tiltXVel += Math.Clamp(impact * 2.1, 5.0, 16.0);
        _glow = Math.Max(_glow, 0.30);
        _glowVel += 12.8;
        _ringClock = 0;
        _glintClock = 0;
        StartLabelRoll(toLocked: true);
    }

    private bool AdvanceClocks(double dt)
    {
        bool moving = false;
        _ambient += dt;

        TickClock(ref _ringClock, dt, RingDuration, ref moving);
        TickClock(ref _glintClock, dt, GlintDuration, ref moving);
        TickClock(ref _rattleClock, dt, RattleDuration, ref moving);

        if (_labelProgress < 1.0)
        {
            _labelProgress = Math.Min(1.0, _labelProgress + (dt / LabelRollDuration));
            moving = true;
        }

        return moving;
    }

    private static void TickClock(ref double clock, double dt, double duration, ref bool moving)
    {
        if (clock < 0)
        {
            return;
        }
        clock += dt;
        if (clock >= duration)
        {
            clock = -1;
        }
        else
        {
            moving = true;
        }
    }

    public double EffectiveGlow(bool locked, bool isFullMotion)
    {
        double g = _glow;
        if (g <= 0.002)
        {
            return 0;
        }
        if (isFullMotion && locked && _shackleMode == ShackleMode.Rest && Math.Abs(g - 1.0) < 0.04)
        {
            return g * (0.94 + (0.06 * Math.Sin(_ambient * 2.05)));
        }
        return g;
    }

    public double EffectiveSwivel(bool locked, bool isFullMotion)
    {
        double angle = _swivel;
        if (isFullMotion && !locked && _shackleMode == ShackleMode.Rest)
        {
            angle += 1.65 * Math.Sin(_ambient * 1.15);
        }
        return angle;
    }

    public double EffectiveRoll(bool isFullMotion)
    {
        double roll = _lean + (_tiltY * 0.45);
        if (isFullMotion)
        {
            roll += 0.32 * Math.Sin(_ambient * 0.65);
            if (_rattleClock >= 0)
            {
                roll += 3.4 * Math.Sin(_rattleClock * 46.0) * Math.Exp(-_rattleClock * 8.5);
            }
        }
        return roll;
    }
}
