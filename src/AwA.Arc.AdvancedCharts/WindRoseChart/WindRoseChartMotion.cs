using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.AdvancedCharts;

/// <summary>
/// Analytical spring &amp; easing specifications for <see cref="WindRoseChart"/>, matching TKCode.Arc's
/// <c>WindRoseChart.cs</c> (<c>s_morphSpring</c>, <c>s_axisSpring</c>, <c>s_revealSpring</c>, <c>ArcMotionPresets.Snappy</c>,
/// and <c>ArcMotionPresets.Fast</c>) with zero per-frame allocations and zero <c>State&lt;T&gt;</c> mutations.
/// </summary>
internal static class WindRoseMotionSpecs
{
    public const double MaxFrameDt = 0.05;
    public static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);

    /// <summary>Data &amp; sector-count morph spring: <c>ChartsBMath.Physical(0.55, 0.1)</c>.</summary>
    public static readonly SpringSpec MorphSpring = Physical(0.55, 0.1);

    /// <summary>Radial maximum axis scale spring: <c>ChartsBMath.Physical(0.55, 0)</c> (critically damped).</summary>
    public static readonly SpringSpec AxisSpring = Physical(0.55, 0.0);

    /// <summary>First-view bloom entrance spring: <c>ChartsBMath.Physical(0.8, 0.06)</c>.</summary>
    public static readonly SpringSpec RevealSpring = Physical(0.8, 0.06);

    /// <summary>Floating tooltip glide spring: <see cref="ArcMotionPresets.Snappy"/>.</summary>
    public static readonly SpringSpec SnappySpring = ArcMotionPresets.Snappy;

    /// <summary>Fast fade duration for sector/bin dimming, tooltip presence, and reduced reveal (160 ms).</summary>
    public const double FastTweenSeconds = 0.160;

    /// <summary>Exact port of TKCode.Arc's <c>ChartsBMath.Physical(visualDuration, bounce)</c>.</summary>
    public static SpringSpec Physical(double visualDuration, double bounce)
    {
        double root = 2.0 * Math.PI / (visualDuration * 1.2);
        return new SpringSpec(root * root, 2.0 * (1.0 - bounce) * root);
    }
}

/// <summary>
/// Analytical closed-form spring array matching TKCode.Arc's <c>ChartSpringArray</c> 1:1.
/// Evaluates the two basis solutions once per frame and linearly combines them across all <c>sectors × bins</c>
/// stacked petal tops with zero per-frame allocations.
/// </summary>
internal sealed class WindRoseSpringArray
{
    public delegate void RemapAction(
        ReadOnlySpan<double> oldValues,
        ReadOnlySpan<double> oldVelocities,
        Span<double> values,
        Span<double> velocities);

    private double[] _position = [];
    private double[] _velocity = [];
    private double[] _target = [];
    private double[] _start = [];
    private double[] _startVelocity = [];
    private SpringSpec _spec = WindRoseMotionSpecs.MorphSpring;
    private double _elapsed;
    private double _restDelta = 0.001;
    private bool _animating;

    public int Length { get; private set; }
    public bool IsAnimating => _animating;
    public ReadOnlySpan<double> Values => _position.AsSpan(0, Length);
    public ReadOnlyMemory<double> ValuesMemory => _position.AsMemory(0, Length);
    public ReadOnlySpan<double> Targets => _target.AsSpan(0, Length);

    public double this[int index] => index >= 0 && index < Length ? _position[index] : 0.0;

    /// <summary>Re-grids the array (e.g. when SectorCount or BinCount changes), preserving positions and velocities.</summary>
    public void Reshape(int length, RemapAction remap)
    {
        var position = new double[length];
        var velocity = new double[length];
        remap(_position.AsSpan(0, Length), _velocity.AsSpan(0, Length), position, velocity);
        _position = position;
        _velocity = velocity;
        _target = new double[length];
        _start = new double[length];
        _startVelocity = new double[length];
        position.CopyTo(_target, 0);
        Length = length;
    }

    public void Jump(ReadOnlySpan<double> values)
    {
        EnsureLength(values.Length);
        values.CopyTo(_position);
        values.CopyTo(_target);
        Array.Clear(_velocity, 0, Length);
        _animating = false;
    }

    public void JumpZero(int length)
    {
        EnsureLength(length);
        Array.Clear(_position, 0, Length);
        Array.Clear(_target, 0, Length);
        Array.Clear(_velocity, 0, Length);
        _animating = false;
    }

    public void SnapToTarget()
    {
        if (Length > 0)
        {
            _target.AsSpan(0, Length).CopyTo(_position);
            Array.Clear(_velocity, 0, Length);
        }
        _animating = false;
    }

    public void AnimateTo(ReadOnlySpan<double> target, in SpringSpec spec, bool animate)
    {
        EnsureLength(target.Length);
        if (!animate)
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

    public bool Step(double dt)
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
            SnapToTarget();
            return false;
        }
        return true;
    }

    private bool HasVelocity()
    {
        for (int i = 0; i < Length; i++)
        {
            if (Math.Abs(_velocity[i]) > 1e-9) return true;
        }
        return false;
    }

    private void EnsureLength(int length)
    {
        if (length == Length) return;
        Reshape(length, static (_, _, values, _) => values.Clear());
    }
}

/// <summary>Analytical closed-form scalar spring.</summary>
internal struct WindRoseScalarSpring
{
    public double Value;
    public double Velocity;
    public double Target;
    public bool IsAnimating;

    public WindRoseScalarSpring(double initial)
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

/// <summary>Standard ease-out tween for sector/bin dim, tooltip presence, and reduced-motion reveal.</summary>
internal struct WindRoseEaseTween
{
    public double Value;
    public double From;
    public double Target;
    public double Elapsed;
    public double Duration;
    public bool IsAnimating;

    public WindRoseEaseTween(double initial)
    {
        Value = initial;
        From = initial;
        Target = initial;
        Elapsed = 0.0;
        Duration = WindRoseMotionSpecs.FastTweenSeconds;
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

    public void AnimateTo(double target, double durationSeconds = WindRoseMotionSpecs.FastTweenSeconds)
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

/// <summary>2D spring for gliding the floating tooltip between sector anchors.</summary>
internal struct WindRosePointSpring
{
    public WindRoseScalarSpring X;
    public WindRoseScalarSpring Y;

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
