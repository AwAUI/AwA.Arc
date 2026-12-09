using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.AdvancedCharts;

/// <summary>
/// Exact <c>TKCode.Arc</c> physical spring &amp; tween specs for <see cref="SankeyFlow"/>:
/// entrance sweep (<c>Physical(1, 0)</c>), data morph (<c>Physical(0.7, 0.08)</c>),
/// flow pour (<c>Physical(0.6, 0)</c>), fast dim/fade tween (<c>160 ms</c>), and snappy tooltip follow.
/// </summary>
internal static class SankeyFlowMotionSpecs
{
    public const double MaxFrameDt = 0.05;
    public static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);

    /// <summary>TKCode.Arc <c>ChartsBMath.Physical(visualDuration, bounce)</c>: <c>root = 2*pi/(d*1.2)</c>.</summary>
    public static SpringSpec Physical(double visualDuration, double bounce)
    {
        double root = 2.0 * Math.PI / (visualDuration * 1.2);
        return new SpringSpec(root * root, 2.0 * (1.0 - bounce) * root);
    }

    public static readonly SpringSpec EntranceSpring = Physical(1.0, 0.0);
    public static readonly SpringSpec MorphSpring = Physical(0.7, 0.08);
    public static readonly SpringSpec PourSpring = Physical(0.6, 0.0);
    public static readonly SpringSpec TooltipFollowSpring = ArcMotionPresets.Snappy;
    public const double FastTweenSeconds = 0.160;
}

/// <summary>Closed-form damped harmonic scalar spring with zero per-frame allocations.</summary>
internal struct SankeyScalarSpring
{
    public double Value;
    public double Velocity;
    public double Target;
    public bool IsAnimating;

    public SankeyScalarSpring(double initial)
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

/// <summary>Fast standard cubic ease-out tween for dimming and tooltip presence.</summary>
internal struct SankeyEaseTween
{
    public double Value;
    public double From;
    public double Target;
    public double Elapsed;
    public double Duration;
    public bool IsAnimating;

    public SankeyEaseTween(double initial)
    {
        Value = initial;
        From = initial;
        Target = initial;
        Elapsed = 0.0;
        Duration = SankeyFlowMotionSpecs.FastTweenSeconds;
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

    public void AnimateTo(double target, double durationSeconds = SankeyFlowMotionSpecs.FastTweenSeconds)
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
        double eased = 1.0 - Math.Pow(1.0 - t, 3.0);
        Value = From + (Target - From) * eased;
        return true;
    }
}

/// <summary>2D spring for gliding floating tooltip coordinates.</summary>
internal struct SankeyPointSpring
{
    public SankeyScalarSpring X;
    public SankeyScalarSpring Y;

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
