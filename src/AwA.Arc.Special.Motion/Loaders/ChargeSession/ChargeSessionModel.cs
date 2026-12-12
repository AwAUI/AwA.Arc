using System;

namespace AwA.Arc.Special;

/// <summary>What a call or a step of <see cref="ChargeSessionModel"/> changed.</summary>
internal enum ChargeSessionTransition
{
    None,
    Stopped,
    Resumed,
    Completed,
    NewSession,
}

/// <summary>
/// Pure simulation state for <see cref="ChargeSession"/> (1:1 port of <c>TKCode.Arc.ChargeSessionModel</c>).
/// </summary>
internal sealed class ChargeSessionModel
{
    /// <summary>Time constant of availability ramping up after start, resume, or new session.</summary>
    public const double RampTau = 0.384;

    /// <summary>Time constant of availability draining after stop or completion.</summary>
    public const double DrainTau = 0.237;

    /// <summary>Availability below this counts as drained.</summary>
    public const double DrainedBelow = 0.004;

    private double _limit = 80.0;
    private readonly Func<double, double> _shareOfFraction;

    public ChargeSessionModel()
    {
        _shareOfFraction = s => Share(s * 100.0);
    }

    public double Capacity { get; set; } = 82.0;
    public double MaxPower { get; set; } = 180.0;
    public double StartCharge { get; set; } = 28.0;
    public double MinLimit { get; set; } = 50.0;
    public double TaperAt { get; set; } = 55.0;
    public Func<double, double>? Curve { get; set; }

    public ChargeSessionState State { get; private set; } = ChargeSessionState.Charging;
    public double Charge { get; private set; } = 28.0;
    public double Availability { get; private set; }
    public double Limit => _limit;

    public double Share(double charge)
    {
        double s = Math.Clamp(charge / 100.0, 0.0, 1.0);
        double value = Curve is { } curve ? curve(s) : ChargeSessionCurve.Default(s, Math.Clamp(TaperAt / 100.0, 0.0, 1.0));
        return double.IsFinite(value) ? Math.Clamp(value, 0.0, 1.0) : 0.0;
    }

    public double Power => MaxPower * Share(Charge) * Availability;
    public double CurvePower => MaxPower * Share(Charge);
    public double EnergyAdded => Math.Max(0.0, Charge - StartCharge) / 100.0 * Capacity;
    public double MinutesToLimit => ChargeSessionCurve.MinutesToLimit(Charge, _limit, Capacity, MaxPower, _shareOfFraction);
    public bool IsMoving => State == ChargeSessionState.Charging || Availability > 0.0;

    public double Coerce(double limit)
    {
        double min = Math.Clamp(Math.Round(MinLimit), 0.0, 100.0);
        return double.IsFinite(limit) ? Math.Clamp(Math.Round(limit), min, 100.0) : min;
    }

    public void Reset(double charge, double limit, bool instant)
    {
        Charge = Math.Clamp(charge, 0.0, 100.0);
        _limit = Coerce(limit);
        State = ChargeSessionState.Charging;
        Availability = instant ? 1.0 : 0.0;
        if (_limit <= Charge)
        {
            State = ChargeSessionState.Complete;
            Availability = 0.0;
        }
    }

    public ChargeSessionTransition Stop(bool instant)
    {
        if (State != ChargeSessionState.Charging)
        {
            return ChargeSessionTransition.None;
        }
        State = ChargeSessionState.Stopped;
        if (instant)
        {
            Availability = 0.0;
        }
        return ChargeSessionTransition.Stopped;
    }

    public ChargeSessionTransition Resume(bool instant)
    {
        if (State != ChargeSessionState.Stopped)
        {
            return ChargeSessionTransition.None;
        }
        if (_limit <= Charge)
        {
            Charge = Math.Min(Charge, 100.0);
            State = ChargeSessionState.Complete;
            return ChargeSessionTransition.Completed;
        }
        State = ChargeSessionState.Charging;
        if (instant)
        {
            Availability = 1.0;
        }
        return ChargeSessionTransition.Resumed;
    }

    public ChargeSessionTransition StartNew(bool instant)
    {
        Charge = Math.Clamp(StartCharge, 0.0, 100.0);
        if (_limit <= Charge)
        {
            State = ChargeSessionState.Complete;
            Availability = 0.0;
            return ChargeSessionTransition.NewSession;
        }
        State = ChargeSessionState.Charging;
        Availability = instant ? 1.0 : 0.0;
        return ChargeSessionTransition.NewSession;
    }

    public ChargeSessionTransition SetLimit(double limit, bool instant)
    {
        _limit = Coerce(limit);
        if (State == ChargeSessionState.Charging && _limit <= Charge)
        {
            State = ChargeSessionState.Complete;
            if (instant)
            {
                Availability = 0.0;
            }
            return ChargeSessionTransition.Completed;
        }
        if (State == ChargeSessionState.Complete && _limit > Charge)
        {
            State = ChargeSessionState.Charging;
            if (instant)
            {
                Availability = 1.0;
            }
            return ChargeSessionTransition.Resumed;
        }
        return ChargeSessionTransition.None;
    }

    public void Settle() => Availability = State == ChargeSessionState.Charging ? 1.0 : 0.0;

    public ChargeSessionTransition Step(double dt, double speed)
    {
        if (dt <= 0.0)
        {
            return ChargeSessionTransition.None;
        }
        double target = State == ChargeSessionState.Charging ? 1.0 : 0.0;
        double a = ChargeSessionSmoother.Approach(Availability, target, dt, target > Availability ? RampTau : DrainTau);
        if (target == 0.0 && a < DrainedBelow)
        {
            a = 0.0;
        }
        Availability = Math.Clamp(a, 0.0, 1.0);
        if (State == ChargeSessionState.Complete || speed <= 0.0 || Availability <= 0.0)
        {
            return ChargeSessionTransition.None;
        }
        double rate = ChargeSessionCurve.PercentPerSecond(Power, Capacity, speed);
        double next = Math.Min(100.0, Charge + (rate * dt));
        if (State == ChargeSessionState.Charging && next >= _limit)
        {
            Charge = _limit;
            State = ChargeSessionState.Complete;
            return ChargeSessionTransition.Completed;
        }
        Charge = State == ChargeSessionState.Stopped ? Math.Max(Charge, Math.Min(next, _limit)) : next;
        return ChargeSessionTransition.None;
    }
}
