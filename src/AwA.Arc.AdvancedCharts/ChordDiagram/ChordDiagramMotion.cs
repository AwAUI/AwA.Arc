using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.AdvancedCharts;

/// <summary>
/// Closed-form damped harmonic spring primitives and array morpher for <see cref="ChordDiagram"/>,
/// matching TKCode.Arc's <c>ChartSpringArray</c> and <c>ChartsBMath.Physical</c> specs with zero per-frame allocations
/// and zero <c>State&lt;T&gt;</c> mutations.
/// </summary>
internal static class ChordDiagramMotionSpecs
{
    public const double FixedDt = 1.0 / 240.0;
    public const double MaxFrameDt = 0.05;
    public static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);

    /// <summary>Outer ring reveal spring: 0.65 s, bounce 0.</summary>
    public static readonly SpringSpec RingRevealSpring = SpringSpec.FromVisual(0.65, 0.0);

    /// <summary>Chord ribbon reveal spring: 0.75 s, bounce 0 (delayed 140 ms after ring reveal).</summary>
    public static readonly SpringSpec RibbonRevealSpring = SpringSpec.FromVisual(0.75, 0.0);

    public const double RibbonRevealDelaySeconds = 0.140;

    /// <summary>Shared dataset morph spring: 0.68 s, bounce 0.06.</summary>
    public static readonly SpringSpec MorphSpring = SpringSpec.FromVisual(0.68, 0.06);

    /// <summary>In-ring tooltip glide spring matching <see cref="ArcMotionPresets.Snappy"/> (0.26 s, bounce 0.12).</summary>
    public static readonly SpringSpec TooltipFollowSpring = ArcMotionPresets.Snappy;

    /// <summary>Fast isolation dim / tooltip fade duration (160 ms, matching <see cref="ArcMotionPresets.Fast"/>).</summary>
    public const double FastTweenSeconds = 0.160;
}

/// <summary>Velocity-preserving analytical scalar spring (with optional start delay).</summary>
internal struct ChordScalarSpring
{
    public double Value;
    public double Velocity;
    public double Target;
    public double DelayRemaining;
    public bool IsAnimating;

    public ChordScalarSpring(double initial)
    {
        Value = initial;
        Velocity = 0.0;
        Target = initial;
        DelayRemaining = 0.0;
        IsAnimating = false;
    }

    public void Jump(double value)
    {
        Value = value;
        Target = value;
        Velocity = 0.0;
        DelayRemaining = 0.0;
        IsAnimating = false;
    }

    public void AnimateTo(double target, double delaySeconds = 0.0)
    {
        Target = target;
        DelayRemaining = Math.Max(0.0, delaySeconds);
        IsAnimating = Math.Abs(Value - Target) > 1e-4 || Math.Abs(Velocity) > 1e-3 || DelayRemaining > 0.0;
    }

    public bool Step(in SpringSpec spec, double dt, double posEps = 0.0005, double velEps = 0.002)
    {
        if (!IsAnimating)
        {
            return false;
        }
        if (DelayRemaining > 0.0)
        {
            DelayRemaining -= dt;
            if (DelayRemaining > 0.0)
            {
                return true;
            }
            dt = -DelayRemaining;
            DelayRemaining = 0.0;
            if (dt <= 1e-9)
            {
                return true;
            }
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

/// <summary>Standard cubic-bezier ease-out tween for isolation dimming and tooltip presence.</summary>
internal struct ChordEaseTween
{
    public double Value;
    public double From;
    public double Target;
    public double Elapsed;
    public double Duration;
    public bool IsAnimating;

    public ChordEaseTween(double initial)
    {
        Value = initial;
        From = initial;
        Target = initial;
        Elapsed = 0.0;
        Duration = ChordDiagramMotionSpecs.FastTweenSeconds;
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

    public void AnimateTo(double target, double durationSeconds = ChordDiagramMotionSpecs.FastTweenSeconds)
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
        // Smooth standard easing curve approximation (cubic-bezier(0.2, 0, 0, 1))
        double eased = 1.0 - Math.Pow(1.0 - t, 3.0);
        Value = From + (Target - From) * eased;
        return true;
    }
}

/// <summary>2D spring for gliding in-ring tooltip position.</summary>
internal struct ChordPointSpring
{
    public ChordScalarSpring X;
    public ChordScalarSpring Y;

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

/// <summary>
/// Array of coupled slot springs matching TKCode.Arc's <c>ChartSpringArray</c>: morphs every outer arc
/// (3 slots: Start, End, Alpha) and every bilateral ribbon (5 slots: SA0, SA1, TA0, TA1, Alpha) on one shared
/// velocity-preserving spring.
/// </summary>
internal sealed class ChordSpringArray
{
    private double[] _values = [];
    private double[] _velocities = [];
    private double[] _targets = [];
    private bool _isAnimating;

    public ReadOnlySpan<double> Values => _values;
    public ReadOnlySpan<double> Velocities => _velocities;
    public bool IsAnimating => _isAnimating;

    public delegate void ReshapeInitializer(double[] values, double[] velocities);

    public void Reshape(int count, ReshapeInitializer initialize)
    {
        var nextValues = count == 0 ? [] : new double[count];
        var nextVelocities = count == 0 ? [] : new double[count];
        var nextTargets = count == 0 ? [] : new double[count];
        initialize(nextValues, nextVelocities);
        Array.Copy(nextValues, nextTargets, count);
        _values = nextValues;
        _velocities = nextVelocities;
        _targets = nextTargets;
        _isAnimating = false;
    }

    public void Jump(ReadOnlySpan<double> target)
    {
        if (_values.Length != target.Length)
        {
            _values = target.ToArray();
            _velocities = new double[target.Length];
            _targets = target.ToArray();
        }
        else
        {
            target.CopyTo(_values);
            target.CopyTo(_targets);
            Array.Clear(_velocities);
        }
        _isAnimating = false;
    }

    public void AnimateTo(ReadOnlySpan<double> target)
    {
        if (_targets.Length != target.Length)
        {
            Jump(target);
            return;
        }
        target.CopyTo(_targets);
        bool moving = false;
        for (int i = 0; i < _values.Length; i++)
        {
            if (Math.Abs(_values[i] - _targets[i]) > 1e-4 || Math.Abs(_velocities[i]) > 1e-3)
            {
                moving = true;
                break;
            }
        }
        _isAnimating = moving;
    }

    public bool Step(in SpringSpec spec, double dt)
    {
        if (!_isAnimating || _values.Length == 0)
        {
            return false;
        }

        bool anyMoving = false;
        for (int i = 0; i < _values.Length; i++)
        {
            double x0 = _values[i] - _targets[i];
            double v0 = _velocities[i];
            if (Math.Abs(x0) <= 0.00025 && Math.Abs(v0) <= 0.001)
            {
                _values[i] = _targets[i];
                _velocities[i] = 0.0;
                continue;
            }

            var (x, v) = SpringSolver.Evaluate(spec, x0, v0, dt);
            if (Math.Abs(x) <= 0.00025 && Math.Abs(v) <= 0.001)
            {
                _values[i] = _targets[i];
                _velocities[i] = 0.0;
            }
            else
            {
                _values[i] = _targets[i] + x;
                _velocities[i] = v;
                anyMoving = true;
            }
        }

        _isAnimating = anyMoving;
        return anyMoving;
    }
}
