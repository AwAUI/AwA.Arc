using System;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>Which interactive part of the plate a hit overlay stands for.</summary>
internal enum ArmingSwitchPart
{
    Cover,
    Switch,
    Lamp,
}

/// <summary>
/// Complete 240 Hz spring-physics and timeline engine for <see cref="ArmingSwitch"/>, ported 1:1 from
/// <c>TKCode.Arc.Special</c> (<c>ArmingSwitchStage.Motion.cs</c> and <c>ArmingSwitchStage.Input.cs</c>).
/// </summary>
internal sealed class ArmingSwitchMotion
{
    public const double CoverOpenAngle = 96.0;
    public const double CoverLiftAngle = 5.0;
    public const double BatThrow = 32.0;
    public const double Halfway = 48.0;
    public const double CatchAngle = 22.0;

    public const double HingeY = 0.114;
    public const double LidLength = 0.4;
    public const double PivotY = 0.34;
    public const double BatLength = 0.135;

    public const double RestTiltX = 6.0;
    public const double RestTiltY = -6.0;

    public enum CoverMode { Rest, Open, Close, Drag }
    public enum BatMode { Rest, Drive, Drag, Held }

    // Cover state
    private double _cov;
    private double _covVel;
    private CoverMode _covMode = CoverMode.Rest;
    private double _covDragTarget;

    // Bat state (+32 safe = down, -32 armed = up)
    private double _bat = BatThrow;
    private double _batVel;
    private BatMode _batMode = BatMode.Rest;
    private double _batGoal = BatThrow;
    private double _batDragTarget;

    // Panel lean & shake
    private double _tiltX = RestTiltX;
    private double _tiltXVel;
    private double _tiltY = RestTiltY;
    private double _tiltYVel;
    private double _tiltXGoal = RestTiltX;
    private double _tiltYGoal = RestTiltY;
    private double _shakeClock = -1.0;

    // Lens press, hold progress, lamp level & color mix
    private double _lens = 1.0;
    private double _lensVel;
    private bool _holding;
    private double _raw;
    private double _hold;
    private double _holdVel;
    private double _level;
    private double _amber = 1.0;
    private double _green;
    private double _red;

    // Timelines (seconds; < 0 means inactive)
    private double _armClock = -1.0;
    private double _runClock = -1.0;
    private double _doneClock = -1.0;
    private double _failClock = -1.0;
    private double _completeClock = -1.0;
    private double _spin;
    private double _spinOpacity;
    private double _fillOpacity;
    private double _burstAccent = -1.0;
    private double _burstGreen = -1.0;
    private double _burstRed = -1.0;
    private double _glint = -1.0;
    private double _ambient;
    private double _shownClock = -1.0;
    private bool _hopDone;

    // Arc's filament: two quick flickers, then up to 0.92 (keyframes of measured lamp opacity, seconds).
    private static readonly double[] s_flickerTimes =
    [
        0, 0.016, 0.033, 0.049, 0.067, 0.083, 0.1, 0.117, 0.133, 0.15, 0.167, 0.183,
        0.2, 0.217, 0.233, 0.25, 0.267, 0.283, 0.3, 0.317, 0.333, 0.35, 0.383, 0.433,
    ];

    private static readonly double[] s_flickerValues =
    [
        0, 0.083, 0.23, 0.384, 0.445, 0.412, 0.441, 0.543, 0.665, 0.776, 0.796, 0.731,
        0.638, 0.605, 0.639, 0.70, 0.763, 0.816, 0.857, 0.884, 0.899, 0.907, 0.915, 0.92,
    ];

    public double CoverAngle => _cov;
    public double CoverVelocity { get => _covVel; set => _covVel = value; }
    public CoverMode CurrentCoverMode { get => _covMode; set => _covMode = value; }
    public double CoverDragTarget { get => _covDragTarget; set => _covDragTarget = value; }

    public double BatAngle => _bat;
    public double BatVelocity { get => _batVel; set => _batVel = value; }
    public BatMode CurrentBatMode { get => _batMode; set => _batMode = value; }
    public double BatGoal { get => _batGoal; set => _batGoal = value; }
    public double BatDragTarget { get => _batDragTarget; set => _batDragTarget = value; }

    public double TiltX => _tiltX;
    public double TiltY => _tiltY;
    public double EffectiveTiltX => _tiltX;
    public double EffectiveTiltY(bool fullMotion) =>
        _shakeClock >= 0 && fullMotion
            ? _tiltY + (1.6 * Math.Sin(_shakeClock * 2.0 * Math.PI / 0.09) * Math.Exp(-_shakeClock / 0.15))
            : _tiltY;

    public double LensScale => _lens;
    public bool IsHolding => _holding;
    public double HoldProgress => _hold;
    public double LampLevel => _level;
    public double SpinDegrees => _spin;
    public double SpinOpacity => _spinOpacity;
    public double FillOpacity => _fillOpacity;
    public double DoneClock => _doneClock;
    public double FailClock => _failClock;
    public double CompleteClock => _completeClock;
    public double BurstAccentClock => _burstAccent;
    public double BurstGreenClock => _burstGreen;
    public double BurstRedClock => _burstRed;
    public double GlintClock => _glint;

    public void OnShown()
    {
        _shownClock = 0.0;
    }

    public void SetLeanGoal(double tiltX, double tiltY)
    {
        _tiltXGoal = tiltX;
        _tiltYGoal = tiltY;
    }

    public void ResetLeanGoal()
    {
        _tiltXGoal = RestTiltX;
        _tiltYGoal = RestTiltY;
    }

    public void LeanTowards(Point stagePoint, Size stageSize)
    {
        double nx = Math.Clamp(stagePoint.X / Math.Max(1.0, stageSize.Width), 0.0, 1.0);
        double ny = Math.Clamp(stagePoint.Y / Math.Max(1.0, stageSize.Height), 0.0, 1.0);
        _tiltXGoal = RestTiltX + (6.0 * (0.5 - ny));
        _tiltYGoal = RestTiltY + (6.0 * (nx - 0.5));
    }

    /// <summary>Solves the cover hinge angle (degrees) for a pointer in plate coordinates, with rubber-banding past 96°.</summary>
    public static double CoverAngleAt(Point plate)
    {
        double rel = Math.Clamp((plate.Y - HingeY) / LidLength, -1.0, 1.0);
        double angle = Math.Acos(rel) * 180.0 / Math.PI;
        if (angle > CoverOpenAngle)
        {
            angle = CoverOpenAngle + ((angle - CoverOpenAngle) * 0.3);
        }
        return angle;
    }

    /// <summary>Solves the bat tilt angle (degrees) for a pointer in plate coordinates.</summary>
    public static double BatAngleAt(Point plate)
    {
        double rel = Math.Clamp((plate.Y - PivotY) / BatLength, -1.0, 1.0);
        return Math.Asin(rel) * 180.0 / Math.PI;
    }

    public void SnapToState(bool isCoverOpen, bool isArmed, ArmingSwitchStatus status)
    {
        _cov = isCoverOpen ? CoverOpenAngle : 0.0;
        _covVel = 0.0;
        _covMode = CoverMode.Rest;
        _bat = isArmed ? -BatThrow : BatThrow;
        _batVel = 0.0;
        _batMode = BatMode.Rest;
        _batGoal = _bat;
        _tiltX = _tiltXGoal = RestTiltX;
        _tiltY = _tiltYGoal = RestTiltY;
        _tiltXVel = _tiltYVel = 0.0;
        _shakeClock = -1.0;
        _lens = 1.0;
        _lensVel = 0.0;
        _holding = false;
        _hold = _raw = _holdVel = 0.0;
        _armClock = _completeClock = _doneClock = _failClock = -1.0;
        _burstAccent = _burstGreen = _burstRed = _glint = -1.0;
        SetColourAt(status, snap: true, anyMotion: true);
        _level = LevelGoal(status, fullMotion: true, anyMotion: true);
        _fillOpacity = 0.0;
        _spinOpacity = status == ArmingSwitchStatus.Running ? 1.0 : 0.0;
        _runClock = status == ArmingSwitchStatus.Running ? 0.0 : -1.0;
    }

    public void SettleNow(bool isCoverOpen, bool isArmed)
    {
        if (_covMode != CoverMode.Drag)
        {
            _cov = isCoverOpen ? CoverOpenAngle : 0.0;
            _covVel = 0.0;
            _covMode = CoverMode.Rest;
        }
        if (_batMode != BatMode.Drag)
        {
            _bat = isArmed ? -BatThrow : BatThrow;
            _batVel = 0.0;
            _batMode = BatMode.Rest;
        }
    }

    public void OnCoverChanged(bool open, bool fromDrag, bool fullMotion, bool anyMotion)
    {
        if (!anyMotion)
        {
            SettleNow(open, isArmed: !open ? false : _bat < 0);
            return;
        }
        if (!fullMotion)
        {
            _covMode = CoverMode.Rest;
            _cov = open ? CoverOpenAngle : 0.0;
            _covVel = 0.0;
        }
        else if (_covMode != CoverMode.Drag || !fromDrag)
        {
            _covMode = open ? CoverMode.Open : CoverMode.Close;
        }
        if (!open && _bat < 0)
        {
            _batMode = fullMotion ? BatMode.Held : BatMode.Drive;
            _batGoal = BatThrow;
            if (!fullMotion)
            {
                _bat = BatThrow;
                _batVel = 0.0;
                _batMode = BatMode.Rest;
            }
        }
    }

    public void OnArmedChanged(bool armed, bool fullMotion)
    {
        _batGoal = armed ? -BatThrow : BatThrow;
        if (armed)
        {
            _armClock = 0.0;
        }
        if (_batMode == BatMode.Held && armed)
        {
            _batMode = BatMode.Drive;
        }
        if (!fullMotion)
        {
            if (_batMode != BatMode.Held)
            {
                _bat = _batGoal;
                _batVel = 0.0;
                _batMode = BatMode.Rest;
            }
        }
        else if (_batMode is BatMode.Rest or BatMode.Drive)
        {
            _batMode = BatMode.Drive;
        }
    }

    public void OnStatusChanged(ArmingSwitchStatus old, ArmingSwitchStatus status, bool anyMotion)
    {
        _runClock = status == ArmingSwitchStatus.Running ? 0.0 : -1.0;
        if (status is ArmingSwitchStatus.Safe or ArmingSwitchStatus.Open)
        {
            _armClock = -1.0;
        }
        if (old == ArmingSwitchStatus.Failed && status == ArmingSwitchStatus.Running)
        {
            _failClock = -1.0;
        }
        SetColourAt(status, snap: false, anyMotion: anyMotion);
    }

    public void StartHold()
    {
        _holding = true;
        _raw = Math.Clamp(_hold, 0.0, 1.0);
    }

    public void EndHold()
    {
        _holding = false;
    }

    public void CancelHold()
    {
        if (_holding)
        {
            _holding = false;
            _raw = 0.0;
        }
    }

    public void OnHoldCompleted(bool fullMotion)
    {
        _holding = false;
        _raw = 0.0;
        _completeClock = 0.0;
        _hold = 1.0;
        _holdVel = 0.0;
        if (fullMotion)
        {
            _burstAccent = 0.0;
            _tiltXVel += 18.0;
        }
    }

    public void OnResult(bool success, bool fullMotion)
    {
        _completeClock = -1.0;
        if (success)
        {
            _doneClock = 0.0;
            _failClock = -1.0;
            if (fullMotion)
            {
                _burstGreen = 0.0;
                _glint = 0.0;
            }
        }
        else
        {
            _failClock = 0.0;
            _doneClock = -1.0;
            _hold = 1.0;
            _holdVel = 0.0;
            if (fullMotion)
            {
                _burstRed = 0.0;
                _shakeClock = 0.0;
            }
        }
    }

    public void Knock(bool fullMotion)
    {
        if (!fullMotion) return;
        _batMode = BatMode.Drive;
        _batGoal = BatThrow;
        _batVel = -900.0;
        _covVel += 70.0;
        if (_covMode == CoverMode.Rest)
        {
            _covMode = CoverMode.Close;
        }
    }

    public void Rattle(bool isCoverOpen, bool fullMotion)
    {
        if (!fullMotion) return;
        _covVel += isCoverOpen ? -120.0 : 140.0;
        if (_covMode == CoverMode.Rest)
        {
            _covMode = isCoverOpen ? CoverMode.Open : CoverMode.Close;
        }
        _shakeClock = 0.0;
    }

    /// <summary>
    /// Integrates physics at 240 Hz substeps and advances all timelines.
    /// Returns true if active motion (not just ambient drift/heartbeat) is still running.
    /// </summary>
    public bool StepFrame(
        double seconds,
        ArmingSwitchStatus status,
        bool isCoverOpen,
        bool isLocked,
        bool coverHotOrFocused,
        double holdSeconds,
        ArcMotionLevel motionLevel,
        Action onHoldComplete)
    {
        double dt = Math.Min(seconds, 0.05);
        bool full = motionLevel == ArcMotionLevel.Full;
        bool anyMotion = motionLevel != ArcMotionLevel.Off;
        int steps = Math.Max(1, (int)Math.Ceiling(dt * 240.0));
        double h = dt / steps;
        bool moving = false;
        for (int i = 0; i < steps; i++)
        {
            moving |= Integrate(h, status, isCoverOpen, isLocked, coverHotOrFocused, holdSeconds, full, onHoldComplete);
        }
        moving |= AdvanceClocks(dt, status, isCoverOpen, full, anyMotion);
        return moving;
    }

    private static void Spring(ref double x, ref double v, double goal, double k, double c, double h)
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

    private bool Integrate(
        double h,
        ArmingSwitchStatus status,
        bool isCoverOpen,
        bool isLocked,
        bool coverHotOrFocused,
        double holdSeconds,
        bool full,
        Action onHoldComplete)
    {
        bool moving = false;

        // Lean towards pointer
        if (full)
        {
            Spring(ref _tiltX, ref _tiltXVel, _tiltXGoal, 62.0, 12.4, h);
            Spring(ref _tiltY, ref _tiltYVel, _tiltYGoal, 62.0, 12.4, h);
        }
        else
        {
            _tiltX = RestTiltX;
            _tiltY = RestTiltY;
            _tiltXVel = _tiltYVel = 0.0;
        }
        moving |= Math.Abs(_tiltX - _tiltXGoal) > 0.005 || Math.Abs(_tiltXVel) > 0.05
                  || Math.Abs(_tiltY - _tiltYGoal) > 0.005 || Math.Abs(_tiltYVel) > 0.05;

        // Cover
        double lift = !isCoverOpen && coverHotOrFocused && !isLocked ? CoverLiftAngle : 0.0;
        switch (_covMode)
        {
            case CoverMode.Open:
                StepStop(ref _cov, ref _covVel, 43.0, 9.2, 218.0, CoverOpenAngle, 0.26, up: true, h);
                if (Math.Abs(_cov - CoverOpenAngle) < 0.02 && Math.Abs(_covVel) < 1.0)
                {
                    _cov = CoverOpenAngle;
                    _covVel = 0.0;
                    _covMode = CoverMode.Rest;
                }
                break;
            case CoverMode.Close:
                bool wasUp = _cov > 0.001;
                StepStop(ref _cov, ref _covVel, 22.3, 5.3, -124.0, 0.0, 0.23, up: false, h);
                if (wasUp && _cov <= 0.0 && Math.Abs(_covVel) > 30.0)
                {
                    _tiltXVel += Math.Min(14.0, Math.Abs(_covVel) / 60.0);
                }
                if (_cov <= 0.02 && Math.Abs(_covVel) < 1.0)
                {
                    _cov = 0.0;
                    _covVel = 0.0;
                    _covMode = CoverMode.Rest;
                }
                break;
            case CoverMode.Drag:
                Spring(ref _cov, ref _covVel, _covDragTarget, 2000.0, 90.0, h);
                break;
            default:
                if (isCoverOpen)
                {
                    _cov = CoverOpenAngle;
                    _covVel = 0.0;
                }
                else if (full)
                {
                    Spring(ref _cov, ref _covVel, lift, 300.0, 35.0, h);
                    if (_cov < 0.0)
                    {
                        _cov = 0.0;
                        _covVel = Math.Abs(_covVel) * 0.2;
                    }
                }
                else
                {
                    _cov = 0.0;
                    _covVel = 0.0;
                }
                break;
        }
        moving |= _covMode != CoverMode.Rest || Math.Abs(_covVel) > 0.5
                  || (_covMode == CoverMode.Rest && !isCoverOpen && Math.Abs(_cov - (full ? lift : 0.0)) > 0.01);

        // Bat
        switch (_batMode)
        {
            case BatMode.Held:
                if (_cov <= CatchAngle || _covMode != CoverMode.Close)
                {
                    _batMode = BatMode.Drive;
                    _batGoal = BatThrow;
                    _batVel += 300.0;
                }
                break;
            case BatMode.Drive:
                double target = _batGoal > 0.0 ? 591.0 : -591.0;
                double before = _bat;
                StepStop(ref _bat, ref _batVel, 246.0, 122.0, target, _batGoal, 0.74, up: _batGoal > 0.0, h);
                if (Math.Abs(before - _batGoal) > 0.5 && Math.Abs(_bat - _batGoal) < 0.001)
                {
                    _tiltXVel += 3.0;
                }
                if (Math.Abs(_bat - _batGoal) < 0.02 && Math.Abs(_batVel) < 1.0)
                {
                    _bat = _batGoal;
                    _batVel = 0.0;
                    _batMode = BatMode.Rest;
                }
                break;
            case BatMode.Drag:
                Spring(ref _bat, ref _batVel, _batDragTarget, 3000.0, 110.0, h);
                break;
        }
        moving |= _batMode != BatMode.Rest;

        // Lens press & hold ring
        double lensTarget = _holding ? 0.945 : 1.0;
        Spring(ref _lens, ref _lensVel, lensTarget, 950.0, 29.6, h);
        moving |= Math.Abs(_lens - lensTarget) > 0.0005 || Math.Abs(_lensVel) > 0.005;

        if (_holding)
        {
            _raw = Math.Min(1.0, _raw + (h / Math.Max(0.3, holdSeconds)));
            if (_raw >= 1.0)
            {
                _holding = false;
                onHoldComplete();
                return true;
            }
            if (full)
            {
                Spring(ref _hold, ref _holdVel, _raw, 600.0, 49.0, h);
            }
            else
            {
                _hold = _raw;
                _holdVel = 0.0;
            }
            moving = true;
        }
        else if (status is ArmingSwitchStatus.Done or ArmingSwitchStatus.Running && _doneClock < 0.0 && _completeClock < 0.0)
        {
            _hold = 0.0;
            _holdVel = 0.0;
            _raw = 0.0;
        }
        else if (_completeClock < 0.0 && _failClock < 0.0 && _doneClock < 0.0)
        {
            if (full)
            {
                Spring(ref _hold, ref _holdVel, 0.0, 115.0, 22.0, h);
            }
            else
            {
                _hold = Math.Max(0.0, _hold - (h * 3.0));
                _holdVel = 0.0;
            }
            if (_hold < 0.0005 && Math.Abs(_holdVel) < 0.005)
            {
                _hold = 0.0;
                _holdVel = 0.0;
            }
            _raw = _hold;
            moving |= _hold > 0.0;
        }
        else if (_failClock >= 0.0 && _failClock > 0.35)
        {
            Spring(ref _hold, ref _holdVel, 0.0, 115.0, 22.0, h);
            if (_hold < 0.0005)
            {
                _hold = 0.0;
                _holdVel = 0.0;
            }
            moving |= _hold > 0.0;
        }
        return moving;
    }

    private bool AdvanceClocks(double dt, ArmingSwitchStatus status, bool isCoverOpen, bool full, bool anyMotion)
    {
        bool moving = false;
        _ambient += dt;
        if (_shownClock >= 0.0)
        {
            _shownClock += dt;
            if (!_hopDone && _shownClock > 0.7)
            {
                _hopDone = true;
                if (full && !isCoverOpen && _covMode == CoverMode.Rest)
                {
                    _covVel += 300.0;
                }
            }
        }
        Tick(ref _armClock, dt, 1.0, ref moving);
        Tick(ref _completeClock, dt, 0.8, ref moving);
        Tick(ref _doneClock, dt, 1.2, ref moving);
        Tick(ref _failClock, dt, 1.2, ref moving);
        Tick(ref _burstAccent, dt, 0.8, ref moving);
        Tick(ref _burstGreen, dt, 0.8, ref moving);
        Tick(ref _burstRed, dt, 0.8, ref moving);
        Tick(ref _glint, dt, 1.0, ref moving);
        Tick(ref _shakeClock, dt, 0.45, ref moving);
        if (_runClock >= 0.0)
        {
            _runClock += dt;
            moving = true;
        }

        // Lamp level & color
        double goal = LevelGoal(status, full, anyMotion);
        double rate = goal > _level ? (_holding ? 0.35 : 4.0) : (_holding ? 0.17 : 6.0);
        if (!anyMotion)
        {
            _level = goal;
        }
        else if (status == ArmingSwitchStatus.Armed && _armClock >= 0.0 && full && !_holding)
        {
            _level = Flicker(_armClock);
        }
        else if (status == ArmingSwitchStatus.Armed && _holding)
        {
            _level = Math.Min(1.0, _level + (dt * 0.35));
        }
        else if (status == ArmingSwitchStatus.Armed && _level > goal && _completeClock < 0.0)
        {
            _level = Math.Max(goal, _level - (dt * 0.17));
        }
        else
        {
            _level = Approach(_level, goal, dt * rate * (full ? 1.0 : 2.5));
        }
        moving |= Math.Abs(_level - goal) > 0.002;

        var (a, g, r) = ColourGoal(status);
        double k = anyMotion ? 1.0 - Math.Exp(-dt / (full ? 0.07 : 0.1)) : 1.0;
        _amber += (a - _amber) * k;
        _green += (g - _green) * k;
        _red += (r - _red) * k;
        moving |= Math.Abs(_amber - a) + Math.Abs(_green - g) + Math.Abs(_red - r) > 0.004;

        // Ring fill & spinner
        if (status == ArmingSwitchStatus.Running)
        {
            _spin = (_spin + (dt * 420.0)) % 360.0;
            double t = Math.Max(0.0, _runClock);
            _fillOpacity = full ? Math.Exp(-t / 0.11) : Math.Max(0.0, 1.0 - (t / 0.2));
            _spinOpacity = 1.0 - _fillOpacity;
        }
        else if (_doneClock >= 0.0)
        {
            double t = _doneClock;
            double rise = full ? 1.0 - Math.Exp(-t / 0.11) : 1.0;
            _fillOpacity = t < 0.53 ? rise : Math.Max(0.0, rise * (1.0 - ((t - 0.53) / 0.6)));
            _spinOpacity = Math.Max(0.0, _spinOpacity - (dt / 0.2));
            _spin = (_spin + (dt * 420.0 * _spinOpacity)) % 360.0;
            _hold = 1.0;
        }
        else if (_failClock >= 0.0)
        {
            _fillOpacity = 1.0;
            _spinOpacity = Math.Max(0.0, _spinOpacity - (dt / 0.2));
            _spin = (_spin + (dt * 420.0 * _spinOpacity)) % 360.0;
        }
        else
        {
            _spinOpacity = Math.Max(0.0, _spinOpacity - (dt / 0.2));
            _fillOpacity = _hold > 0.001 ? 1.0 : 0.0;
        }
        moving |= _spinOpacity > 0.0;
        return moving;
    }

    private static void Tick(ref double clock, double dt, double end, ref bool moving)
    {
        if (clock < 0.0) return;
        clock += dt;
        if (clock > end)
        {
            clock = -1.0;
        }
        else
        {
            moving = true;
        }
    }

    private static double Approach(double x, double goal, double step) =>
        x < goal ? Math.Min(goal, x + step) : Math.Max(goal, x - step);

    private double LevelGoal(ArmingSwitchStatus status, bool fullMotion, bool anyMotion) => status switch
    {
        ArmingSwitchStatus.Armed => _holding ? 1.0 : (fullMotion ? 0.92 : 0.9),
        ArmingSwitchStatus.Running => RunPulse(fullMotion, anyMotion),
        ArmingSwitchStatus.Done => 1.0,
        ArmingSwitchStatus.Failed => FailBlink(fullMotion),
        _ => 0.0,
    };

    private double RunPulse(bool fullMotion, bool anyMotion)
    {
        if (_runClock < 0.0 || !anyMotion) return 1.0;
        double period = fullMotion ? 0.633 : 1.4;
        double t = _runClock - 0.35;
        return t <= 0.0 ? 1.0 : 0.85 + (0.15 * Math.Cos(t * 2.0 * Math.PI / period));
    }

    private double FailBlink(bool fullMotion)
    {
        if (_failClock < 0.0 || !fullMotion) return 0.92;
        if (_failClock > 0.6) return 0.92;
        return ((int)(_failClock / 0.1) % 2) == 0 ? 1.0 : 0.25;
    }

    private static (double Amber, double Green, double Red) ColourGoal(ArmingSwitchStatus status) => status switch
    {
        ArmingSwitchStatus.Done => (0.0, 1.0, 0.0),
        ArmingSwitchStatus.Failed => (0.0, 0.0, 1.0),
        _ => (1.0, 0.0, 0.0),
    };

    private void SetColourAt(ArmingSwitchStatus status, bool snap, bool anyMotion)
    {
        if (snap || !anyMotion)
        {
            (_amber, _green, _red) = ColourGoal(status);
        }
    }

    public static double Flicker(double t)
    {
        if (t <= 0.0) return s_flickerValues[0];
        if (t >= s_flickerTimes[^1]) return s_flickerValues[^1];
        for (int i = 1; i < s_flickerTimes.Length; i++)
        {
            if (t <= s_flickerTimes[i])
            {
                double u = (t - s_flickerTimes[i - 1]) / (s_flickerTimes[i] - s_flickerTimes[i - 1]);
                return s_flickerValues[i - 1] + ((s_flickerValues[i] - s_flickerValues[i - 1]) * u);
            }
        }
        return s_flickerValues[^1];
    }

    public (double A, double G, double R) LightWeights()
    {
        double sum = Math.Max(1.0, _amber + _green + _red);
        return (_amber / sum, _green / sum, _red / sum);
    }

    /// <summary>The breath of a lit lamp: 1 → 0.78 → 1 every 2.2 s (ease in-out), after 0.4 s; 1 without full motion.</summary>
    public double Breath(bool fullMotion)
    {
        if (!fullMotion || _holding) return 1.0;
        double t = _ambient - 0.4;
        if (t < 0.0) return 1.0;
        double u = (t % 2.2) / 2.2;
        double tri = u < 0.5 ? u * 2.0 : (1.0 - u) * 2.0;
        double eased = tri < 0.5 ? 4.0 * tri * tri * tri : 1.0 - (Math.Pow((-2.0 * tri) + 2.0, 3.0) / 2.0);
        return 1.0 - (0.22 * eased);
    }

    /// <summary>The ready light's brightness: Arc's 3.2 s double heartbeat while idle, flicker while running, lit when done.</summary>
    public double Heartbeat(ArmingSwitchStatus status, bool fullMotion)
    {
        if (status == ArmingSwitchStatus.Done) return 1.0;
        if (!fullMotion) return status == ArmingSwitchStatus.Running ? 0.6 : 0.12;
        if (status == ArmingSwitchStatus.Running)
        {
            double f = Math.Sin(_ambient * 37.0) * Math.Sin(_ambient * 23.3);
            return 0.35 + (0.65 * Math.Abs(f));
        }
        double u = (_ambient % 3.2) / 3.2;
        return u switch
        {
            < 0.66 => 0.12,
            < 0.70 => Lerp(0.12, 1.0, (u - 0.66) / 0.04),
            < 0.76 => Lerp(1.0, 0.3, (u - 0.70) / 0.06),
            < 0.80 => Lerp(0.3, 0.92, (u - 0.76) / 0.04),
            < 0.88 => Lerp(0.92, 0.12, (u - 0.80) / 0.08),
            _ => 0.12,
        };
    }

    /// <summary>The brushed streaks' drift: ±0.035 W across and 0.006 W down, 13 s each way (ease in-out).</summary>
    public (double X, double Y) Drift(bool fullMotion)
    {
        if (!fullMotion) return (0.0, 0.0);
        double u = (_ambient % 26.0) / 13.0;
        double t = u <= 1.0 ? u : 2.0 - u;
        double e = t < 0.5 ? 4.0 * t * t * t : 1.0 - (Math.Pow((-2.0 * t) + 2.0, 3.0) / 2.0);
        return (Lerp(-0.035, 0.035, e), Lerp(0.0, 0.006, e));
    }

    private static double Lerp(double a, double b, double t) => a + ((b - a) * t);
}
