using System;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.AdvancedCharts;

/// <summary>
/// Exact 1:1 math, axis domain, time-step, easing, formatting, and monotone cubic spline primitives
/// ported from TKCode.Arc's <c>RealtimeStream</c>, <c>RealtimeStreamPlot</c>, and <c>ChartsBMath</c>.
/// </summary>
public static class RealtimeStreamMath
{
    public static readonly CultureInfo EnUs = global::AwA.Arc.ArcCulture.Get("en-US");

    public static readonly double[] TimeSteps =
    [
        0.1, 0.2, 0.5, 1, 2, 5, 10, 15, 30, 60, 120, 300, 600, 900, 1800, 3600, 7200, 14400, 21600, 43200, 86400,
    ];

    public const double FastTweenSeconds = 0.160;
    public static readonly SpringSpec SnappySpring = ArcMotionPresets.Snappy;
    public static readonly SpringSpec DigitSpring = ArcMotionPresets.Smooth;

    public static double Clamp(double value, double low, double high) => Math.Min(high, Math.Max(low, value));

    public static double Mix(double a, double b, double t) => a + (b - a) * t;

    /// <summary>"Nice" step for about <paramref name="count"/> ticks: 1, 2 or 5 × 10ⁿ.</summary>
    public static double NiceStep(double span, int count)
    {
        double raw = span / Math.Max(1, count);
        if (!(raw > 0) || double.IsInfinity(raw))
        {
            raw = 1;
        }
        double power = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        double unit = raw / power;
        return (unit >= 5 ? 5 : unit >= 2 ? 2 : 1) * power;
    }

    /// <summary>The value axis for the readings in view: fixed ends stay, free ends get a little room and a round number.</summary>
    public static (double Low, double High) AxisFor(double low, double high, double? minimum, double? maximum)
    {
        if (minimum is { } fixedLow && maximum is { } fixedHigh)
        {
            return fixedHigh > fixedLow ? (fixedLow, fixedHigh) : (fixedLow, fixedLow + 1);
        }
        double bottom = minimum ?? low;
        double top = maximum ?? high;
        if (!(top > bottom))
        {
            double pad = Math.Max(1, Math.Abs(bottom) * 0.1);
            if (minimum is null)
            {
                bottom -= pad;
            }
            if (maximum is null)
            {
                top += pad;
            }
        }
        double room = (top - bottom) * 0.1;
        double step = NiceStep(top - bottom + 2 * room, 4);
        double niceLow = minimum ?? Math.Floor((bottom - room) / step) * step;
        double niceHigh = maximum ?? Math.Ceiling((top + room) / step) * step;
        // Readings that never go below zero do not get an axis that does.
        if (minimum is null && low >= 0 && niceLow < 0)
        {
            niceLow = 0;
        }
        return niceHigh > niceLow ? (niceLow, niceHigh) : (niceLow, niceLow + step);
    }

    /// <summary>Picks the shortest round step whose labels keep their distance at this width.</summary>
    public static double ChooseTimeStep(double windowSeconds, double plotWidth, double labelWidth, double gap)
    {
        double perSecond = plotWidth / Math.Max(0.001, windowSeconds);
        foreach (double step in TimeSteps)
        {
            if (step * perSecond >= labelWidth + gap)
            {
                return step;
            }
        }
        return TimeSteps[^1];
    }

    /// <summary>Grows to full size past it once and settles: a single overshoot (exact TKCode.Arc cubic back-out).</summary>
    public static double PopScale(double t)
    {
        t = Clamp(t, 0, 1);
        const double back = 1.70158;
        double u = t - 1;
        return 1 + (back + 1) * u * u * u + back * u * u;
    }

    /// <summary>Arc's default number format: en-US grouping, at most one fraction digit, true minus sign.</summary>
    public static string Grouped(double value)
    {
        string text = value.ToString("#,0.#", EnUs);
        return value < 0 ? text.Replace("-", "−") : text;
    }

    /// <summary>
    /// Computes Fritsch-Carlson monotone cubic Hermite slopes (dy/dx) so the resulting spline passes
    /// through every point smoothly with strictly zero overshoot on spikes and flat segments.
    /// </summary>
    public static void ComputeMonotoneTangents(
        ReadOnlySpan<float> xs,
        ReadOnlySpan<float> ys,
        Span<float> tangents)
    {
        int n = xs.Length;
        if (n == 0) return;
        if (n == 1)
        {
            tangents[0] = 0f;
            return;
        }
        if (n == 2)
        {
            float dx = xs[1] - xs[0];
            float m = dx > 1e-4f ? (ys[1] - ys[0]) / dx : 0f;
            tangents[0] = m;
            tangents[1] = m;
            return;
        }

        // Compute secant slopes
        float prevDx = MathF.Max(1e-4f, xs[1] - xs[0]);
        float prevSlope = (ys[1] - ys[0]) / prevDx;
        tangents[0] = prevSlope;

        for (int i = 1; i < n - 1; i++)
        {
            float nextDx = MathF.Max(1e-4f, xs[i + 1] - xs[i]);
            float nextSlope = (ys[i + 1] - ys[i]) / nextDx;
            if (prevSlope * nextSlope <= 0f || !float.IsFinite(prevSlope) || !float.IsFinite(nextSlope))
            {
                tangents[i] = 0f;
            }
            else
            {
                // Weighted harmonic mean preserves monotonicity
                float w1 = 2f * nextDx + prevDx;
                float w2 = nextDx + 2f * prevDx;
                tangents[i] = (w1 + w2) / (w1 / prevSlope + w2 / nextSlope);
            }
            prevDx = nextDx;
            prevSlope = nextSlope;
        }

        tangents[n - 1] = prevSlope;

        // Clamp endpoint slopes so they don't overshoot
        float s0 = (ys[1] - ys[0]) / MathF.Max(1e-4f, xs[1] - xs[0]);
        if (MathF.Abs(s0) < 1e-6f)
        {
            tangents[0] = 0f;
        }
        else if (tangents[0] * s0 < 0f)
        {
            tangents[0] = 0f;
        }
        else if (MathF.Abs(tangents[0]) > 3f * MathF.Abs(s0))
        {
            tangents[0] = 3f * s0;
        }

        float sn = (ys[n - 1] - ys[n - 2]) / MathF.Max(1e-4f, xs[n - 1] - xs[n - 2]);
        if (MathF.Abs(sn) < 1e-6f)
        {
            tangents[n - 1] = 0f;
        }
        else if (tangents[n - 1] * sn < 0f)
        {
            tangents[n - 1] = 0f;
        }
        else if (MathF.Abs(tangents[n - 1]) > 3f * MathF.Abs(sn))
        {
            tangents[n - 1] = 3f * sn;
        }
    }
}

/// <summary>Analytical scalar spring with zero heap allocations.</summary>
internal struct StreamScalarSpring
{
    public double Value;
    public double Velocity;
    public double Target;
    public bool IsAnimating;

    public StreamScalarSpring(double initial)
    {
        Value = initial;
        Target = initial;
        Velocity = 0.0;
        IsAnimating = false;
    }

    public void Jump(double value)
    {
        Value = value;
        Target = value;
        Velocity = 0.0;
        IsAnimating = false;
    }

    public void AnimateTo(double target)
    {
        Target = target;
        IsAnimating = Math.Abs(Value - Target) > 1e-4 || Math.Abs(Velocity) > 1e-3;
        if (!IsAnimating)
        {
            Value = Target;
            Velocity = 0.0;
        }
    }

    public bool Step(in SpringSpec spec, double dt, double posEps = 0.001, double velEps = 0.004)
    {
        if (!IsAnimating) return false;
        var (x, v) = SpringSolver.Evaluate(spec, Value - Target, Velocity, dt);
        Value = Target + x;
        Velocity = v;
        if (Math.Abs(x) <= posEps && Math.Abs(v) <= velEps)
        {
            Value = Target;
            Velocity = 0.0;
            IsAnimating = false;
            return false;
        }
        return true;
    }
}

/// <summary>2D analytical spring for tooltip position glide.</summary>
internal struct StreamPointSpring
{
    private StreamScalarSpring _x;
    private StreamScalarSpring _y;

    public Point Value => new((float)_x.Value, (float)_y.Value);
    public Point Target => new((float)_x.Target, (float)_y.Target);
    public bool IsAnimating => _x.IsAnimating || _y.IsAnimating;

    public void Jump(Point p)
    {
        _x.Jump(p.X);
        _y.Jump(p.Y);
    }

    public void AnimateTo(Point p)
    {
        _x.AnimateTo(p.X);
        _y.AnimateTo(p.Y);
    }

    public bool Step(in SpringSpec spec, double dt)
    {
        bool ax = _x.Step(spec, dt, posEps: 0.08, velEps: 0.2);
        bool ay = _y.Step(spec, dt, posEps: 0.08, velEps: 0.2);
        return ax || ay;
    }
}

/// <summary>Fast ease-out tween for tooltip opacity &amp; presence.</summary>
internal struct StreamEaseTween
{
    public double Value;
    public double From;
    public double Target;
    public double Elapsed;
    public double Duration;
    public bool IsAnimating;

    public StreamEaseTween(double initial)
    {
        Value = initial;
        From = initial;
        Target = initial;
        Elapsed = 0.0;
        Duration = RealtimeStreamMath.FastTweenSeconds;
        IsAnimating = false;
    }

    public void Jump(double value)
    {
        Value = value;
        From = value;
        Target = value;
        Elapsed = Duration;
        IsAnimating = false;
    }

    public void AnimateTo(double target, double durationSeconds = RealtimeStreamMath.FastTweenSeconds)
    {
        if (Math.Abs(Target - target) <= 1e-6 && (IsAnimating || Math.Abs(Value - target) <= 1e-6))
        {
            return;
        }
        From = Value;
        Target = target;
        Elapsed = 0.0;
        Duration = Math.Max(0.001, durationSeconds);
        IsAnimating = Math.Abs(Value - Target) > 1e-5;
        if (!IsAnimating)
        {
            Value = Target;
        }
    }

    public bool Step(double dt)
    {
        if (!IsAnimating) return false;
        Elapsed += dt;
        if (Elapsed >= Duration)
        {
            Value = Target;
            IsAnimating = false;
            return false;
        }
        double t = Math.Clamp(Elapsed / Duration, 0.0, 1.0);
        double eased = 1.0 - Math.Pow(1.0 - t, 3.0);
        Value = From + (Target - From) * eased;
        return true;
    }
}
