using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.AdvancedCharts;

/// <summary>
/// Exact analytical spring &amp; easing primitives for <see cref="RadarChart"/>, matching TKCode.Arc's
/// <c>ChartsBMath.Physical</c>, <c>ArcMotionPresets.Snappy</c>, and <c>ArcMotionPresets.Fast</c> with
/// zero per-frame allocations and zero <c>State&lt;T&gt;</c> mutations.
/// </summary>
internal static class RadarChartMotionSpecs
{
    public const double MaxFrameDt = 0.05;
    public static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);

    /// <summary>First-view unfold spring: <c>ChartsBMath.Physical(0.8, 0.06)</c>.</summary>
    public static readonly SpringSpec UnfoldSpring = Physical(0.8, 0.06);

    /// <summary>Profile morph spring: gently bouncing <c>ChartsBMath.Physical(0.62, 0.24)</c>.</summary>
    public static readonly SpringSpec MorphSpring = Physical(0.62, 0.24);

    /// <summary>Active axis marker &amp; tooltip follow spring: <see cref="ArcMotionPresets.Snappy"/>.</summary>
    public static readonly SpringSpec SnappySpring = ArcMotionPresets.Snappy;

    /// <summary>Fast fade duration for markers, dim, tooltip, and reduced-motion reveal (160 ms).</summary>
    public const double FastTweenSeconds = 0.160;

    /// <summary>Exact port of TKCode.Arc's <c>ChartsBMath.Physical(visualDuration, bounce)</c>.</summary>
    public static SpringSpec Physical(double visualDuration, double bounce)
    {
        double root = 2.0 * Math.PI / (visualDuration * 1.2);
        return new SpringSpec(root * root, 2.0 * (1.0 - bounce) * root);
    }
}

/// <summary>Analytical closed-form scalar spring matching <see cref="SpringSolver"/>.</summary>
internal struct RadarScalarSpring
{
    public double Value;
    public double Velocity;
    public double Target;
    public bool IsAnimating;

    public RadarScalarSpring(double initial)
    {
        Value = initial;
        Velocity = 0.0;
        Target = initial;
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

    public bool Step(in SpringSpec spec, double dt, double posEps = 0.0005, double velEps = 0.002)
    {
        if (!IsAnimating)
        {
            return false;
        }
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

/// <summary>Standard ease-out tween for marker fade, legend dim, tooltip presence, and reduced reveal.</summary>
internal struct RadarEaseTween
{
    public double Value;
    public double From;
    public double Target;
    public double Elapsed;
    public double Duration;
    public bool IsAnimating;

    public RadarEaseTween(double initial)
    {
        Value = initial;
        From = initial;
        Target = initial;
        Elapsed = 0.0;
        Duration = RadarChartMotionSpecs.FastTweenSeconds;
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

    public void AnimateTo(double target, double durationSeconds = RadarChartMotionSpecs.FastTweenSeconds)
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
        if (!IsAnimating)
        {
            return false;
        }
        Elapsed += dt;
        if (Elapsed >= Duration)
        {
            Value = Target;
            IsAnimating = false;
            return false;
        }
        double t = Math.Clamp(Elapsed / Duration, 0.0, 1.0);
        // Smooth standard deceleration curve (cubic ease-out)
        double eased = 1.0 - Math.Pow(1.0 - t, 3.0);
        Value = From + (Target - From) * eased;
        return true;
    }
}

/// <summary>2D spring for gliding the comparative floating tooltip between axis anchors.</summary>
internal struct RadarPointSpring
{
    public RadarScalarSpring X;
    public RadarScalarSpring Y;

    public Point Value => new((float)X.Value, (float)Y.Value);
    public Point Target => new((float)X.Target, (float)Y.Target);
    public bool IsAnimating => X.IsAnimating || Y.IsAnimating;

    public void Jump(Point pt)
    {
        X.Jump(pt.X);
        Y.Jump(pt.Y);
    }

    public void AnimateTo(Point pt)
    {
        X.AnimateTo(pt.X);
        Y.AnimateTo(pt.Y);
    }

    public bool Step(in SpringSpec spec, double dt)
    {
        bool mx = X.Step(spec, dt, posEps: 0.15, velEps: 0.5);
        bool my = Y.Step(spec, dt, posEps: 0.15, velEps: 0.5);
        return mx || my;
    }
}
