using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.AdvancedCharts;

/// <summary>
/// Official <c>TKCode.Arc</c> <c>FunnelChart</c> spring presets and zero-allocation closed-form spring drivers.
/// </summary>
internal static class FunnelMotionSpecs
{
    public const double MaxFrameDt = 0.05;
    public static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);

    /// <summary>View/data morph spring: <c>ChartsBMath.Physical(0.7, 0.08)</c>.</summary>
    public static readonly SpringSpec MorphSpring = SpringSpec.FromVisual(0.7, 0.08);

    /// <summary>First reveal swell from center line: <c>ChartsBMath.Physical(0.9, 0)</c>.</summary>
    public static readonly SpringSpec RevealSpring = SpringSpec.FromVisual(0.9, 0.0);

    /// <summary>Rolling count / rate / drop-off spring: <c>ChartsBMath.Physical(0.5, 0)</c>.</summary>
    public static readonly SpringSpec RollSpring = SpringSpec.FromVisual(0.5, 0.0);

    /// <summary>Gliding column highlight &amp; tooltip follow spring: <see cref="ArcMotionPresets.Snappy"/>.</summary>
    public static readonly SpringSpec SnappySpring = ArcMotionPresets.Snappy;

    /// <summary>Fast fade duration for highlight opacity and tooltip presence (160 ms).</summary>
    public const double FastTweenSeconds = 0.160;

    /// <summary>Reveal fade duration (300 ms matching <c>ChartsBReveal(this, 0.3, ...)</c>).</summary>
    public const double RevealFadeSeconds = 0.300;
}

/// <summary>
/// Closed-form coupled spring array matching official <c>TKCode.Arc</c> <c>ChartSpringArray</c>:
/// evaluates the two linear oscillator basis solutions once per frame and applies them to every edge slot
/// with zero per-frame allocations while preserving mid-flight velocity across retargeting and reshapes.
/// </summary>
internal sealed class FunnelSpringArray
{
    private double[] _position = [];
    private double[] _velocity = [];
    private double[] _target = [];
    private double[] _start = [];
    private double[] _startVelocity = [];
    private SpringSpec _spec = FunnelMotionSpecs.MorphSpring;
    private double _elapsed;
    private double _restDelta = 0.0005;
    private bool _animating;

    public delegate void RemapAction(
        ReadOnlySpan<double> oldValues,
        ReadOnlySpan<double> oldVelocities,
        Span<double> values,
        Span<double> velocities);

    public int Length { get; private set; }

    public bool IsAnimating => _animating;

    public ReadOnlySpan<double> Values => _position.AsSpan(0, Length);

    public ReadOnlySpan<double> Velocities => _velocity.AsSpan(0, Length);

    public double this[int index] => _position[index];

    public void Reshape(int length, RemapAction remap)
    {
        var position = length == 0 ? [] : new double[length];
        var velocity = length == 0 ? [] : new double[length];
        remap(_position.AsSpan(0, Length), _velocity.AsSpan(0, Length), position, velocity);
        _position = position;
        _velocity = velocity;
        _target = length == 0 ? [] : new double[length];
        _start = length == 0 ? [] : new double[length];
        _startVelocity = length == 0 ? [] : new double[length];
        if (length > 0)
        {
            position.CopyTo(_target, 0);
        }
        Length = length;
        _animating = false;
    }

    public void Jump(ReadOnlySpan<double> values)
    {
        EnsureLength(values.Length);
        values.CopyTo(_position);
        values.CopyTo(_target);
        Array.Clear(_velocity);
        _animating = false;
    }

    public void AnimateTo(ReadOnlySpan<double> target, in SpringSpec spec, bool allowMotion)
    {
        EnsureLength(target.Length);
        if (!allowMotion)
        {
            Jump(target);
            return;
        }
        target.CopyTo(_target);
        _position.AsSpan(0, Length).CopyTo(_start);
        _velocity.AsSpan(0, Length).CopyTo(_startVelocity);
        double largest = 0.0;
        for (int i = 0; i < Length; i++)
        {
            largest = Math.Max(largest, Math.Abs(_start[i] - _target[i]));
        }
        if (largest < 1e-12 && !HasVelocity())
        {
            Jump(target);
            return;
        }
        _restDelta = Math.Max(largest, 1e-9) * 0.0005;
        _spec = spec;
        _elapsed = 0.0;
        _animating = true;
    }

    public void Snap()
    {
        if (Length > 0)
        {
            _target.AsSpan(0, Length).CopyTo(_position);
            Array.Clear(_velocity);
        }
        _animating = false;
    }

    public bool Advance(double dt)
    {
        if (!_animating)
        {
            return false;
        }
        _elapsed += dt;
        var (a1, c1) = SpringSolver.Evaluate(_spec, 1.0, 0.0, _elapsed);
        var (a2, c2) = SpringSolver.Evaluate(_spec, 0.0, 1.0, _elapsed);
        bool atRest = true;
        double speedLimit = _restDelta * 2.0 / 0.016;
        for (int i = 0; i < Length; i++)
        {
            double x0 = _start[i] - _target[i];
            double v0 = _startVelocity[i];
            double x = a1 * x0 + a2 * v0;
            double v = c1 * x0 + c2 * v0;
            _position[i] = _target[i] + x;
            _velocity[i] = v;
            if (Math.Abs(x) > _restDelta || Math.Abs(v) > speedLimit)
            {
                atRest = false;
            }
        }
        if (atRest)
        {
            _target.AsSpan(0, Length).CopyTo(_position);
            Array.Clear(_velocity);
            _animating = false;
            return false;
        }
        return true;
    }

    private bool HasVelocity()
    {
        for (int i = 0; i < Length; i++)
        {
            if (Math.Abs(_velocity[i]) > 1e-9)
            {
                return true;
            }
        }
        return false;
    }

    private void EnsureLength(int length)
    {
        if (length == Length)
        {
            return;
        }
        Reshape(length, static (_, _, values, _) => values.Clear());
    }
}

/// <summary>Velocity-preserving analytical scalar spring.</summary>
internal struct FunnelScalarSpring
{
    public double Value;
    public double Velocity;
    public double Target;
    public double Start;
    public double StartVelocity;
    public double Elapsed;
    public bool IsAnimating;

    public FunnelScalarSpring(double initial)
    {
        Value = initial;
        Target = initial;
        Start = initial;
        Velocity = 0.0;
        StartVelocity = 0.0;
        Elapsed = 0.0;
        IsAnimating = false;
    }

    public void Jump(double value)
    {
        Value = value;
        Target = value;
        Start = value;
        Velocity = 0.0;
        StartVelocity = 0.0;
        Elapsed = 0.0;
        IsAnimating = false;
    }

    public void AnimateTo(double target, bool allowMotion)
    {
        if (!allowMotion)
        {
            Jump(target);
            return;
        }
        if (Math.Abs(Target - target) < 1e-9 && (IsAnimating || Math.Abs(Value - target) < 1e-6))
        {
            return;
        }
        Start = Value;
        StartVelocity = Velocity;
        Target = target;
        Elapsed = 0.0;
        IsAnimating = Math.Abs(Value - Target) > 1e-4 || Math.Abs(Velocity) > 1e-3;
        if (!IsAnimating)
        {
            Value = Target;
            Velocity = 0.0;
        }
    }

    public bool Advance(in SpringSpec spec, double dt, double posEps = 0.0005, double velEps = 0.002)
    {
        if (!IsAnimating)
        {
            return false;
        }
        Elapsed += dt;
        var (x, v) = SpringSolver.Evaluate(spec, Start - Target, StartVelocity, Elapsed);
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

/// <summary>Standard ease-out tween for opacity fades.</summary>
internal struct FunnelEaseTween
{
    public double Value;
    public double From;
    public double Target;
    public double Elapsed;
    public double Duration;
    public bool IsAnimating;

    public FunnelEaseTween(double initial)
    {
        Value = initial;
        From = initial;
        Target = initial;
        Elapsed = 0.0;
        Duration = FunnelMotionSpecs.FastTweenSeconds;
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

    public void AnimateTo(double target, double durationSeconds, bool allowMotion)
    {
        if (!allowMotion)
        {
            Jump(target);
            return;
        }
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

    public bool Advance(double dt)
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

/// <summary>2D spring for gliding the floating tooltip bubble.</summary>
internal struct FunnelPointSpring
{
    public FunnelScalarSpring X;
    public FunnelScalarSpring Y;

    public Point Value => new((float)X.Value, (float)Y.Value);
    public Point Target => new((float)X.Target, (float)Y.Target);
    public bool IsAnimating => X.IsAnimating || Y.IsAnimating;

    public void Jump(Point pt)
    {
        X.Jump(pt.X);
        Y.Jump(pt.Y);
    }

    public void AnimateTo(Point pt, bool allowMotion)
    {
        X.AnimateTo(pt.X, allowMotion);
        Y.AnimateTo(pt.Y, allowMotion);
    }

    public bool Advance(in SpringSpec spec, double dt)
    {
        bool mx = X.Advance(spec, dt, posEps: 0.15, velEps: 0.5);
        bool my = Y.Advance(spec, dt, posEps: 0.15, velEps: 0.5);
        return mx || my;
    }
}
