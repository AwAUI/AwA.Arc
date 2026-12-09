using System;

namespace AwA.Arc.Special;

/// <summary>
/// First-order exponential follower (exact for any frame length):
/// <c>value += (target - value) * (1 - exp(-dt / tau))</c>.
/// </summary>
internal static class ChargeSessionSmoother
{
    public static double Approach(double value, double target, double dt, double tau)
    {
        if (dt <= 0.0)
        {
            return value;
        }
        if (tau <= 0.0)
        {
            return target;
        }
        return value + ((target - value) * (1.0 - Math.Exp(-dt / tau)));
    }
}

/// <summary>
/// Reduced-motion busy pulse (1:1 port of <c>TKCode.Arc.Motion.ArcBusyPulse</c>):
/// breathes opacity <c>1 -> 0.45 -> 1</c> every <c>1.8 s</c> on a cosine ease.
/// </summary>
internal static class ChargeSessionBusyPulse
{
    public const double Period = 1.8;
    public const double MinOpacity = 0.45;

    public static double Advance(double phase, double seconds)
    {
        double next = (phase + Math.Max(0.0, seconds)) % Period;
        return double.IsFinite(next) ? next : 0.0;
    }

    public static double Opacity(double seconds)
    {
        if (!(seconds > 0.0) || !double.IsFinite(seconds))
        {
            return 1.0;
        }
        double phase = (seconds % Period) / Period;
        double half = phase < 0.5 ? phase * 2.0 : (1.0 - phase) * 2.0;
        return 1.0 - ((1.0 - MinOpacity) * (1.0 - Math.Cos(Math.PI * half)) / 2.0);
    }
}
