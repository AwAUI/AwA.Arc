using System;

namespace AwA.Arc.Special;

/// <summary>
/// The charge curve of <see cref="ChargeSession"/> (Arc Charge session, design reference):
/// rises from 62% at empty to full peak at 10% (smoothstep), stays flat to <c>taperAt</c>,
/// then falls off as <c>0.06 + 0.94 * exp(-3.2 * u^1.4)</c>.
/// </summary>
internal static class ChargeSessionCurve
{
    /// <summary>Steps of the time-to-limit midpoint integral.</summary>
    public const int TimeSteps = 48;

    /// <summary>Simulated seconds per second on screen at speed 1 (1s shows 40s of charging).</summary>
    public const double TimeScale = 40.0;

    /// <summary>Hermite smoothstep of <paramref name="x"/> between <paramref name="edge0"/> and <paramref name="edge1"/>.</summary>
    public static double Smoothstep(double edge0, double edge1, double x)
    {
        double t = Math.Clamp((x - edge0) / (edge1 - edge0), 0.0, 1.0);
        return t * t * (3.0 - (2.0 * t));
    }

    /// <summary>Default power share (0..1) at state of charge <paramref name="soc"/> (0..1) for <paramref name="taperAt"/> (0..1).</summary>
    public static double Default(double soc, double taperAt)
    {
        if (soc < 0.10)
        {
            return 0.62 + (0.38 * Smoothstep(0.0, 0.10, soc));
        }
        if (soc < taperAt || taperAt >= 1.0)
        {
            return 1.0;
        }
        double u = Math.Clamp((soc - taperAt) / (1.0 - taperAt), 0.0, 1.0);
        return 0.06 + (0.94 * Math.Exp(-3.2 * Math.Pow(u, 1.4)));
    }

    /// <summary>Minutes of charging from <paramref name="charge"/> to <paramref name="limit"/> (in percent) at full availability.</summary>
    public static double MinutesToLimit(double charge, double limit, double capacity, double maxPower, Func<double, double> curve)
    {
        if (limit <= charge || capacity <= 0.0 || maxPower <= 0.0)
        {
            return 0.0;
        }
        double ds = (limit - charge) / 100.0 / TimeSteps;
        double hours = 0.0;
        for (int i = 0; i < TimeSteps; i++)
        {
            double s = (charge / 100.0) + ((i + 0.5) * ds);
            double share = Math.Max(curve(s), 1e-4);
            hours += capacity * ds / (maxPower * share);
        }
        return hours * 60.0;
    }

    /// <summary>How fast the charge climbs in percent per second on screen.</summary>
    public static double PercentPerSecond(double power, double capacity, double speed)
        => capacity <= 0.0 ? 0.0 : power * speed * (TimeScale / 3600.0) * 100.0 / capacity;
}
