using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.Text;

namespace AwA.Arc.Motion;

/// <summary>
/// Physical spring parameters (damped harmonic oscillator). Directly reused from TKCode.Arc.Core/Motion/Springs.cs.
/// </summary>
public readonly record struct SpringSpec(double Stiffness, double Damping, double Mass = 1.0)
{
    /// <summary>root = 2π / (1.2 · visualDuration); k = root²; ζ = clamp(1 − bounce, 0.05, 1); c = 2ζ√k.</summary>
    public static SpringSpec FromVisual(double visualDuration, double bounce)
    {
        if (visualDuration <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(visualDuration));
        }
        var root = 2 * Math.PI / (1.2 * visualDuration);
        var stiffness = root * root;
        var zeta = Math.Clamp(1 - bounce, 0.05, 1);
        return new SpringSpec(stiffness, 2 * zeta * Math.Sqrt(stiffness));
    }

    public static SpringSpec FromPhysical(double stiffness, double damping, double mass = 1.0)
    {
        if (stiffness <= 0 || damping <= 0 || mass <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(stiffness), "Spring parameters must be positive.");
        }
        return new SpringSpec(stiffness, damping, mass);
    }

    public double NaturalFrequency => Math.Sqrt(Stiffness / Mass);

    public double DampingRatio => Damping / (2 * Math.Sqrt(Stiffness * Mass));

    /// <summary>Estimates how long the spring needs to settle from a unit displacement at rest.</summary>
    public TimeSpan EstimateSettle(double restDelta = 0.005, double restSpeed = 0.01)
    {
        const double dt = 1.0 / 240.0;
        double t = 0;
        double lastOutside = 0;
        while (t < 10)
        {
            var (x, v) = SpringSolver.Evaluate(this, -1, 0, t);
            if (Math.Abs(x) > restDelta || Math.Abs(v) > restSpeed)
            {
                lastOutside = t;
            }
            else if (t - lastOutside > 0.25)
            {
                break;
            }
            t += dt;
        }
        return TimeSpan.FromSeconds(Math.Max(lastOutside, dt));
    }

    /// <summary>Bakes this spring into a CSS <c>linear(...)</c> easing string over its settle duration.</summary>
    public string ToCssLinear(int samples = 36)
    {
        if (samples < 2) samples = 2;
        double settle = EstimateSettle().TotalSeconds;
        var sb = new StringBuilder("linear(");
        for (int i = 0; i <= samples; i++)
        {
            if (i > 0) sb.Append(", ");
            double progress = (double)i / samples;
            double value = i == 0 ? 0.0 : i == samples ? 1.0 : 1.0 + SpringSolver.Evaluate(this, -1, 0, progress * settle).Displacement;
            sb.Append(value.ToString("0.####", CultureInfo.InvariantCulture));
        }
        sb.Append(')');
        return sb.ToString();
    }
}

/// <summary>Closed-form solution of the damped harmonic oscillator.</summary>
public static class SpringSolver
{
    public static (double Displacement, double Velocity) Evaluate(in SpringSpec spec, double x0, double v0, double t)
    {
        var w0 = spec.NaturalFrequency;
        var zeta = spec.DampingRatio;
        if (Math.Abs(zeta - 1) < 1e-6)
        {
            var e = Math.Exp(-w0 * t);
            var bCoef = v0 + w0 * x0;
            var x = e * (x0 + bCoef * t);
            var v = e * (bCoef - w0 * (x0 + bCoef * t));
            return (x, v);
        }
        if (zeta < 1)
        {
            var wd = w0 * Math.Sqrt(1 - zeta * zeta);
            var e = Math.Exp(-zeta * w0 * t);
            var bCoef = (v0 + zeta * w0 * x0) / wd;
            var cos = Math.Cos(wd * t);
            var sin = Math.Sin(wd * t);
            var x = e * (x0 * cos + bCoef * sin);
            var v = e * ((bCoef * wd - zeta * w0 * x0) * cos - (x0 * wd + zeta * w0 * bCoef) * sin);
            return (x, v);
        }
        {
            var wh = w0 * Math.Sqrt(zeta * zeta - 1);
            var e = Math.Exp(-zeta * w0 * t);
            var bCoef = (v0 + zeta * w0 * x0) / wh;
            var cosh = Math.Cosh(wh * t);
            var sinh = Math.Sinh(wh * t);
            var x = e * (x0 * cosh + bCoef * sinh);
            var v = e * ((bCoef * wh - zeta * w0 * x0) * cosh + (x0 * wh - zeta * w0 * bCoef) * sinh);
            return (x, v);
        }
    }
}

/// <summary>Arc spring presets.</summary>
public enum ArcSpring
{
    Smooth,
    Snappy,
    Morph,
    Responsive,
    Gentle,
    Quick,
    Settle
}

/// <summary>Arc motion presets (values from Arc's motion-tokens.ts).</summary>
public static class ArcMotionPresets
{
    public static readonly SpringSpec Smooth = SpringSpec.FromVisual(0.4, 0);
    public static readonly SpringSpec Snappy = SpringSpec.FromVisual(0.26, 0.12);
    public static readonly SpringSpec Morph = SpringSpec.FromVisual(0.42, 0.16);
    public static readonly SpringSpec Responsive = SpringSpec.FromPhysical(520, 38);
    public static readonly SpringSpec Gentle = SpringSpec.FromPhysical(340, 34);
    public static readonly SpringSpec Quick = SpringSpec.FromVisual(0.25, 0);
    public static readonly SpringSpec Settle = SpringSpec.FromVisual(0.33, 0);

    public static readonly TimeSpan Instant = TimeSpan.FromMilliseconds(120);
    public static readonly TimeSpan Fast = TimeSpan.FromMilliseconds(160);
    public static readonly TimeSpan Exit = TimeSpan.FromMilliseconds(180);
    public static readonly TimeSpan Standard = TimeSpan.FromMilliseconds(240);
    public static readonly TimeSpan Considered = TimeSpan.FromMilliseconds(480);
    public static readonly TimeSpan CssSpring = TimeSpan.FromMilliseconds(580);

    public static readonly TimeSpan StaggerChar = TimeSpan.FromMilliseconds(16);
    public static readonly TimeSpan StaggerWord = TimeSpan.FromMilliseconds(40);
    public static readonly TimeSpan StaggerLine = TimeSpan.FromMilliseconds(80);
    public static readonly TimeSpan StaggerItem = TimeSpan.FromMilliseconds(35);

    public static SpringSpec Get(ArcSpring spring) => spring switch
    {
        ArcSpring.Smooth => Smooth,
        ArcSpring.Snappy => Snappy,
        ArcSpring.Morph => Morph,
        ArcSpring.Responsive => Responsive,
        ArcSpring.Gentle => Gentle,
        ArcSpring.Quick => Quick,
        ArcSpring.Settle => Settle,
        _ => Smooth
    };
}

/// <summary>Evaluates a spring over its settle duration (0..1 -> 0..1 with optional bounce overshoot).</summary>
public sealed class ArcSpringCurve
{
    private readonly SpringSpec _spec;
    private readonly double _settleSeconds;
    private static readonly ConcurrentDictionary<ArcSpring, ArcSpringCurve> s_cache = new();

    public ArcSpringCurve(SpringSpec spec)
    {
        _spec = spec;
        _settleSeconds = spec.EstimateSettle().TotalSeconds;
    }

    public SpringSpec Spec => _spec;
    public TimeSpan SettleDuration => TimeSpan.FromSeconds(_settleSeconds);

    public double Evaluate(double progress)
    {
        if (progress <= 0) return 0;
        if (progress >= 1) return 1;
        var (x, _) = SpringSolver.Evaluate(_spec, -1, 0, progress * _settleSeconds);
        return 1 + x;
    }

    public static ArcSpringCurve For(ArcSpring spring)
        => s_cache.GetOrAdd(spring, static s => new ArcSpringCurve(ArcMotionPresets.Get(s)));
}
