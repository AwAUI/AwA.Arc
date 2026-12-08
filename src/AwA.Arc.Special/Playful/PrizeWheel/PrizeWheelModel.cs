using System;

namespace AwA.Arc.Special;

/// <summary>
/// 1:1 port of official Arc <c>PrizeWheelModel</c>: segment layout, weighted draw, momentum throw/plan
/// kinematics, cubic deceleration, idle drift, weak-flick coasting, and substepped tapered-capsule
/// peg-pointer deflection spring. Angles are degrees, clockwise, with 0 at the top pointer; wheel
/// coordinates live in a 400-unit box centered at (200, 200). Pure and allocation-free per frame.
/// </summary>
internal sealed class PrizeWheelModel
{
    // --- Spin constants --------------------------------------------------------------------------------------

    /// <summary>Spins thrown from the hub, keyboard, or "Spin again" build speed over this long (seconds).</summary>
    public const double RampSeconds = 0.1;

    /// <summary>A flick slower than this (degrees per second) coasts instead of starting a spin.</summary>
    public const double WeakThrow = 260.0;

    /// <summary>Fastest throw the wheel accepts (degrees per second).</summary>
    public const double MaxThrow = 1620.0;

    /// <summary>Speed of a spin started without a measured drag (assistive activation, "Spin again").</summary>
    public const double MediumThrow = 970.0;

    /// <summary>Idle drift before the first spin, degrees per second at speed 1 (one full turn in 84 s).</summary>
    public const double DriftRate = 4.297;

    /// <summary>How far a full hub charge winds the wheel back before release (0.24 rad).</summary>
    public const double WindBack = 13.75;

    /// <summary>How long holding the hub takes to reach full charge (seconds).</summary>
    public const double ChargeSeconds = 1.1;

    /// <summary>Decay time constant (seconds) for a gentle flick coasting back into drift.</summary>
    private const double CoastTau = 0.46;

    // --- Pointer & peg geometry (400-unit drawing box) -------------------------------------------------------

    /// <summary>Maximum pointer bend in either direction (degrees).</summary>
    public const double MaxFlap = 33.4;

    /// <summary>Pointer spring stiffness (s^-2).</summary>
    private const double FlapStiffness = 1025.0;

    /// <summary>Pointer spring damping (s^-1): a crisp, lively settle wobble.</summary>
    private const double FlapDamping = 15.5;

    internal const double PivotX = 200.0;
    internal const double PivotY = 7.0;
    internal const double HeadRadius = 6.5;
    internal const double TipRadius = 1.5;
    internal const double TipLength = 21.0;

    internal const double CentreX = 200.0;
    internal const double CentreY = 200.0;
    internal const double PegDistance = 170.0;
    internal const double PegRadius = 3.6;

    private static readonly double s_taper = (HeadRadius - TipRadius) / TipLength;
    private static readonly double s_side = Math.Sqrt(1.0 - s_taper * s_taper);

    private double[] _starts = [];
    private double[] _sweeps = [];
    private double[] _odds = [];
    private Motion _motion = Motion.Free;
    private double _from;
    private double _to;
    private double _duration;
    private double _elapsed;
    private bool _ramp;
    private double _coast;
    private double _pointerWheel;
    private double _flap;
    private double _flapVelocity;
    private bool _pressed;

    private enum Motion
    {
        Free,
        Spinning,
        Coasting,
    }

    public int Count => _starts.Length;

    /// <summary>Wheel rotation in degrees, clockwise (0 places slice 0's start edge at the top pointer).</summary>
    public double Rotation { get; private set; }

    /// <summary>Pointer bend in degrees (negative pushes tip right when the wheel turns clockwise).</summary>
    public double Flap => _flap;

    /// <summary>Idle drift speed in degrees per second while free (0 holds still).</summary>
    public double Drift { get; set; }

    /// <summary>Whether the pointer bends against passing pegs (false under reduced/off motion).</summary>
    public bool IsPointerLive { get; set; } = true;

    public bool IsSpinning => _motion == Motion.Spinning;

    public bool IsCoasting => _motion == Motion.Coasting;

    /// <summary>Target segment index for the active or last spin; -1 before any.</summary>
    public int Target { get; private set; } = -1;

    /// <summary>Total peg crossings past the top pointer since load.</summary>
    public int Ticks { get; private set; }

    /// <summary>Total duration of the running spin in seconds (including the initial ramp).</summary>
    public double SpinSeconds => _duration + (_ramp ? RampSeconds / 2.0 : 0.0);

    /// <summary>Total signed travel of the running spin in degrees.</summary>
    public double SpinDistance => _to - _from;

    public double Start(int i) => _starts[i];

    public double Sweep(int i) => _sweeps[i];

    public double Chance(int i)
    {
        double total = 0.0;
        for (int k = 0; k < _odds.Length; k++)
        {
            total += _odds[k];
        }
        return total > 0.0 ? _odds[i] / total : 0.0;
    }

    /// <summary>
    /// Lays out segments clockwise from 12 o'clock. When <paramref name="sizeByWeight"/> is true, slice
    /// widths are proportional to weights; otherwise all slices have equal sweep.
    /// </summary>
    public void Load(double[] weights, bool sizeByWeight)
    {
        int count = weights.Length;
        _starts = new double[count];
        _sweeps = new double[count];
        _odds = new double[count];
        double total = 0.0;
        for (int i = 0; i < count; i++)
        {
            _odds[i] = double.IsFinite(weights[i]) ? Math.Max(0.0, weights[i]) : 0.0;
            total += _odds[i];
        }
        double start = 0.0;
        for (int i = 0; i < count; i++)
        {
            double share = sizeByWeight && total > 0.0 ? _odds[i] / total : (count > 0 ? 1.0 / count : 0.0);
            _starts[i] = start;
            _sweeps[i] = share * 360.0;
            start += _sweeps[i];
        }
        if (Target >= count)
        {
            Target = -1;
        }
    }

    /// <summary>Draws a segment index according to segment weights for <paramref name="random"/> in [0, 1).</summary>
    public int Pick(double random)
    {
        int count = _odds.Length;
        if (count == 0)
        {
            return -1;
        }
        double total = 0.0;
        for (int i = 0; i < count; i++)
        {
            total += _odds[i];
        }
        if (total <= 0.0)
        {
            return Math.Clamp((int)(random * count), 0, count - 1);
        }
        double point = Math.Clamp(random, 0.0, 0.999999999) * total;
        for (int i = 0; i < count; i++)
        {
            if (_odds[i] <= 0.0)
            {
                continue;
            }
            point -= _odds[i];
            if (point < 0.0)
            {
                return i;
            }
        }
        for (int i = count - 1; i >= 0; i--)
        {
            if (_odds[i] > 0.0)
            {
                return i;
            }
        }
        return count - 1;
    }

    /// <summary>Segment index currently under the top pointer.</summary>
    public int AtPointer() => SegmentAt(Wrap(-Rotation));

    /// <summary>Segment index covering <paramref name="angle"/> on the wheel (degrees clockwise from start).</summary>
    public int SegmentAt(double angle)
    {
        if (_starts.Length == 0)
        {
            return -1;
        }
        angle = Wrap(angle);
        for (int i = 0; i < _starts.Length; i++)
        {
            if (angle >= _starts[i] && angle < _starts[i] + _sweeps[i])
            {
                return i;
            }
        }
        return _starts.Length - 1;
    }

    /// <summary>Natural distance (degrees) a throw at <paramref name="speed"/> deg/s carries the wheel before stopping.</summary>
    public static double NaturalDistance(double speed)
    {
        speed = Math.Abs(speed);
        return Math.Max(900.0, speed * (3.6 + 2.2 * speed / 1000.0) / 3.0);
    }

    /// <summary>
    /// Starts a momentum spin thrown at <paramref name="velocity"/> deg/s (negative = counter-clockwise)
    /// landing on segment <paramref name="index"/> at <paramref name="spot"/> across its inner 75%.
    /// </summary>
    public void Throw(int index, double spot, double velocity, bool ramp)
    {
        double speed = Math.Clamp(Math.Abs(velocity), 1.0, MaxThrow);
        int direction = velocity < 0.0 ? -1 : 1;
        Target = index;
        _from = Rotation;
        double aim = Aim(index, spot);
        double natural = NaturalDistance(speed);
        double end = -aim + Math.Round((_from + direction * natural + aim) / 360.0) * 360.0;
        if ((end - _from) * direction < 360.0)
        {
            end += 360.0 * direction;
        }
        _to = end;
        _duration = 3.0 * Math.Abs(end - _from) / speed;
        _ramp = ramp;
        _elapsed = 0.0;
        _motion = Motion.Spinning;
    }

    /// <summary>
    /// Starts a programmatic spin landing on segment <paramref name="index"/> after at least
    /// <paramref name="turns"/> full rotations over <paramref name="seconds"/>.
    /// </summary>
    public void Plan(int index, double spot, int turns, double seconds)
    {
        Target = index;
        _from = Rotation;
        double end = -Aim(index, spot);
        double least = _from + Math.Max(0, turns) * 360.0;
        end += Math.Ceiling((least - end) / 360.0) * 360.0;
        _to = end;
        _duration = Math.Max(0.01, seconds - RampSeconds / 2.0);
        _ramp = true;
        _elapsed = 0.0;
        _motion = Motion.Spinning;
    }

    /// <summary>Jumps immediately to segment <paramref name="index"/> (reduced/off motion).</summary>
    public void Jump(int index, double spot)
    {
        Target = index;
        _from = Rotation;
        double end = -Aim(index, spot);
        end += Math.Round((_from - end) / 360.0) * 360.0;
        _to = end;
        Rotation = end;
        _pointerWheel = end;
        _motion = Motion.Free;
        _flap = 0.0;
        _flapVelocity = 0.0;
    }

    /// <summary>Lets a gentle flick coast at <paramref name="velocity"/> deg/s before resuming idle drift.</summary>
    public void Coast(double velocity)
    {
        _coast = velocity;
        _motion = Math.Abs(velocity) > 1.0 ? Motion.Coasting : Motion.Free;
    }

    /// <summary>Stops any running spin or coast in place (pointer grab or hub hold).</summary>
    public void Hold() => _motion = Motion.Free;

    /// <summary>Directly sets wheel rotation (dragging or charging wind-back).</summary>
    public void TurnTo(double rotation) => Rotation = rotation;

    /// <summary>Advances the wheel and pointer spring by <paramref name="dt"/> seconds. Returns peg crossings.</summary>
    public int Step(double dt)
    {
        if (dt <= 0.0)
        {
            return 0;
        }
        switch (_motion)
        {
            case Motion.Spinning:
            {
                _elapsed += dt;
                double u = Math.Min(1.0, Clock(_elapsed, _ramp) / _duration);
                Rotation = _from + (_to - _from) * Ease(u);
                if (u >= 1.0)
                {
                    Rotation = _to;
                    _motion = Motion.Free;
                }
                break;
            }
            case Motion.Coasting:
            {
                _coast *= Math.Exp(-dt / CoastTau);
                Rotation += (_coast + Drift) * dt;
                if (Math.Abs(_coast) < 1.0)
                {
                    _motion = Motion.Free;
                }
                break;
            }
            default:
                Rotation += Drift * dt;
                break;
        }

        double before = _pointerWheel;
        double after = Rotation;
        _pointerWheel = after;
        int ticks = PegsBetween(before, after);
        Ticks += ticks;
        if (IsPointerLive)
        {
            StepPointer(dt, before, after);
        }
        else
        {
            _flap = 0.0;
            _flapVelocity = 0.0;
        }
        return ticks;
    }

    /// <summary>Whether the pointer is still swinging back to rest.</summary>
    public bool IsFlapMoving => Math.Abs(_flapVelocity) > 0.5 || (Math.Abs(_flap) > 0.05 && !_pressed);

    /// <summary>Cubic deceleration curve: 1 - (1 - t)^3.</summary>
    public static double Ease(double t)
    {
        double inverse = 1.0 - t;
        return 1.0 - inverse * inverse * inverse;
    }

    /// <summary>Evaluates Arc's standard ease-out curve cubic-bezier(0.2, 0, 0, 1).</summary>
    public static double StandardEase(double t)
    {
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;
        // Solve x(u) = 3*(1-u)^2*u*0.2 + 3*(1-u)*u^2*0 + u^3 = t via Newton-Raphson
        double u = t;
        for (int i = 0; i < 6; i++)
        {
            double inv = 1.0 - u;
            double x = 0.6 * inv * inv * u + u * u * u;
            double dx = 0.6 * (inv * inv - 2.0 * inv * u) + 3.0 * u * u;
            if (Math.Abs(dx) < 1e-6) break;
            u = Math.Clamp(u - (x - t) / dx, 0.0, 1.0);
        }
        double invU = 1.0 - u;
        return 3.0 * invU * u * u + u * u * u;
    }

    private static double Clock(double t, bool ramp)
    {
        if (!ramp)
        {
            return t;
        }
        return t < RampSeconds ? t * t / (2.0 * RampSeconds) : t - RampSeconds / 2.0;
    }

    private double Aim(int index, double spot)
        => _starts[index] + _sweeps[index] * (0.125 + 0.75 * Math.Clamp(spot, 0.0, 1.0));

    /// <summary>Maximum overlap depth between any rim peg and the pointer at (<paramref name="flap"/>, <paramref name="wheel"/>).</summary>
    internal double ContactAt(double flap, double wheel)
    {
        double deepest = 0.0;
        for (int i = 0; i < _starts.Length; i++)
        {
            double angle = Signed(_starts[i] + wheel);
            if (Math.Abs(angle) > 14.0)
            {
                continue;
            }
            deepest = Math.Max(deepest, -Clearance(flap, angle));
        }
        return deepest;
    }

    /// <summary>Quasi-static resting pointer bend against a peg at screen angle <paramref name="peg"/> (degrees).</summary>
    internal static double RestingBend(double peg)
    {
        double clear = -70.0;
        for (double flap = -70.0; flap <= 0.0; flap += 0.5)
        {
            if (Clearance(flap, peg) < 0.0)
            {
                double touching = flap;
                for (int i = 0; i < 18; i++)
                {
                    double middle = (clear + touching) * 0.5;
                    if (Clearance(middle, peg) >= 0.0)
                    {
                        clear = middle;
                    }
                    else
                    {
                        touching = middle;
                    }
                }
                return clear;
            }
            clear = flap;
        }
        return 0.0;
    }

    private void StepPointer(double dt, double before, double after)
    {
        int steps = Math.Clamp((int)Math.Ceiling(Math.Abs(after - before) / 1.5), 4, 48);
        double h = dt / steps;
        _pressed = false;
        for (int s = 1; s <= steps; s++)
        {
            double wheel = before + (after - before) * s / steps;
            double start = _flap;
            double accel = -FlapStiffness * _flap - FlapDamping * _flapVelocity;
            _flapVelocity += accel * h;
            _flap += _flapVelocity * h;
            for (int i = 0; i < _starts.Length; i++)
            {
                double peg = Signed(_starts[i] + wheel);
                if (Math.Abs(peg) > 14.0 || Clearance(_flap, peg) >= 0.0)
                {
                    continue;
                }
                _flap = Resolve(_flap, peg, PegLocalX(_flap, peg) < 0.0 ? -1 : 1);
                _flapVelocity = (_flap - start) / h;
                _pressed = s == steps;
            }
            if (_flap > MaxFlap)
            {
                _flap = MaxFlap;
                _flapVelocity = Math.Min(0.0, _flapVelocity);
            }
            else if (_flap < -MaxFlap)
            {
                _flap = -MaxFlap;
                _flapVelocity = Math.Max(0.0, _flapVelocity);
            }
        }
        if (Math.Abs(_flap) < 0.01 && Math.Abs(_flapVelocity) < 0.3)
        {
            _flap = 0.0;
            _flapVelocity = 0.0;
        }
    }

    private static double Resolve(double flap, double peg, int direction)
    {
        double touching = flap;
        double clear = flap + direction * 80.0;
        for (int i = 0; i < 18; i++)
        {
            double middle = (touching + clear) * 0.5;
            if (Clearance(middle, peg) >= 0.0)
            {
                clear = middle;
            }
            else
            {
                touching = middle;
            }
        }
        return clear;
    }

    private static double Clearance(double flap, double peg)
    {
        var (x, y) = Local(flap, peg);
        x = Math.Abs(x);
        double k = -s_taper * x + s_side * y;
        double distance;
        if (k < 0.0)
        {
            distance = Math.Sqrt(x * x + y * y) - HeadRadius;
        }
        else if (k > s_side * TipLength)
        {
            double dy = y - TipLength;
            distance = Math.Sqrt(x * x + dy * dy) - TipRadius;
        }
        else
        {
            distance = s_side * x + s_taper * y - HeadRadius;
        }
        return distance - PegRadius;
    }

    private static double PegLocalX(double flap, double peg) => Local(flap, peg).X;

    private static (double X, double Y) Local(double flap, double peg)
    {
        double a = peg * Math.PI / 180.0;
        double dx = CentreX + PegDistance * Math.Sin(a) - PivotX;
        double dy = CentreY - PegDistance * Math.Cos(a) - PivotY;
        double t = flap * Math.PI / 180.0;
        double cos = Math.Cos(t);
        double sin = Math.Sin(t);
        return (dx * cos + dy * sin, -dx * sin + dy * cos);
    }

    private int PegsBetween(double from, double to)
    {
        if (to == from || _starts.Length == 0)
        {
            return 0;
        }
        double low = Math.Min(from, to);
        double high = Math.Max(from, to);
        int count = 0;
        for (int i = 0; i < _starts.Length; i++)
        {
            double first = -_starts[i];
            first += Math.Ceiling((low - first) / 360.0) * 360.0;
            if (first <= low)
            {
                first += 360.0;
            }
            if (first <= high)
            {
                count += 1 + (int)Math.Floor((high - first) / 360.0);
            }
        }
        return count;
    }

    private static double Wrap(double angle)
    {
        angle %= 360.0;
        return angle < 0.0 ? angle + 360.0 : angle;
    }

    private static double Signed(double angle)
    {
        angle = Wrap(angle);
        return angle > 180.0 ? angle - 360.0 : angle;
    }
}
