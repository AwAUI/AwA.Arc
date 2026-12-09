using System;

namespace AwA.Arc.Special;

/// <summary>
/// Energy packet pool for <see cref="ChargeSession"/> (1:1 port of <c>TKCode.Arc.ChargeSessionFlow</c>).
/// Allocation-free pool of 18 packets cruising along the cable into the pack and flashing the fill front on landing.
/// </summary>
internal sealed class ChargeSessionFlow
{
    public const int PoolSize = 18;
    public const double Cruise = 300.0;
    public const double Interval = 0.2167;
    public const double FlashPerLanding = 0.15;
    public const double FlashTau = 0.20;
    public const double LandAt = 8.0;
    public const double InitialEmitter = 0.37;

    private readonly double[] _distance = new double[PoolSize];
    private readonly bool[] _alive = new bool[PoolSize];
    private double _emitter = InitialEmitter;
    private bool _static;

    public double Flash { get; private set; }
    public int Count { get; private set; }
    public int Landed { get; private set; }
    public bool IsStatic => _static;
    public double StaticOpacity { get; set; } = 1.0;
    public bool IsIdle => Count == 0 && Flash <= 0.0;

    public bool IsAlive(int index) => _alive[index];
    public double DistanceOf(int index) => _distance[index];

    public static double StartFactor(double distance) => 0.45 + (0.55 * ChargeSessionCurve.Smoothstep(0.0, 65.0, distance));
    public static double EndFactor(double remaining) => 0.7 + (0.3 * ChargeSessionCurve.Smoothstep(0.0, 90.0, remaining));

    public static double SpeedAt(double distance, double remaining, double availability)
        => Cruise * StartFactor(distance) * EndFactor(remaining) * (0.4 + (0.6 * Math.Clamp(availability, 0.0, 1.0)));

    public static double OpacityAt(double distance, double remaining)
        => ChargeSessionCurve.Smoothstep(0.0, 28.0, distance) * ChargeSessionCurve.Smoothstep(LandAt, 30.0, remaining);

    public double OpacityOf(int index, double end)
    {
        if (!_alive[index])
        {
            return 0.0;
        }
        if (_static)
        {
            return StaticOpacity;
        }
        return OpacityAt(_distance[index], end - _distance[index]);
    }

    public void Step(double dt, double availability, double end)
    {
        if (dt <= 0.0)
        {
            return;
        }
        if (_static)
        {
            Clear();
        }
        for (int i = 0; i < PoolSize; i++)
        {
            if (!_alive[i])
            {
                continue;
            }
            double s = _distance[i];
            s += SpeedAt(s, end - s, availability) * dt;
            _distance[i] = s;
            if (end - s <= LandAt)
            {
                _alive[i] = false;
                Count--;
                Landed++;
                Flash += FlashPerLanding;
            }
        }
        Flash = ChargeSessionSmoother.Approach(Flash, 0.0, dt, FlashTau);
        if (Flash < 1e-3)
        {
            Flash = 0.0;
        }
        double rate = Math.Clamp(availability, 0.0, 1.0) / Interval;
        _emitter += rate * dt;
        while (_emitter >= 1.0)
        {
            _emitter -= 1.0;
            double overdue = rate > 0.0 ? Math.Min(dt, _emitter / rate) : 0.0;
            Emit(SpeedAt(0.0, end, availability) * overdue);
        }
    }

    public void LayOut(double end, bool visible)
    {
        Clear();
        _static = true;
        if (!visible)
        {
            return;
        }
        for (int k = 0; k < PoolSize; k++)
        {
            double s = end - 30.0 - (64.0 * k);
            if (s < 28.0)
            {
                break;
            }
            _alive[k] = true;
            _distance[k] = s;
            Count++;
        }
    }

    public void Clear()
    {
        Array.Clear(_alive);
        Count = 0;
        Flash = 0.0;
        _static = false;
        StaticOpacity = 1.0;
    }

    public void ResetEmitter()
    {
        _emitter = InitialEmitter;
    }

    private void Emit(double distance)
    {
        for (int i = 0; i < PoolSize; i++)
        {
            if (!_alive[i])
            {
                _alive[i] = true;
                _distance[i] = distance;
                Count++;
                return;
            }
        }
    }
}
