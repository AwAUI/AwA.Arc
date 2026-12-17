using System;
using System.Runtime.CompilerServices;
using AwA.Arc.Motion;

namespace AwA.Arc.Blocks;

/// <summary>
/// Spring presets measured on the official Showpieces. Every preset is a <see cref="SpringSpec"/> built with
/// <see cref="SpringSpec.FromPhysical"/> and evaluated with closed-form damped harmonic oscillators.
/// </summary>
internal static class ShowpieceSprings
{
    public static SpringSpec Critical(double omega)
    {
        if (!(omega > 0))
        {
            throw new ArgumentOutOfRangeException(nameof(omega));
        }
        return SpringSpec.FromPhysical(omega * omega, 2 * omega);
    }

    // Shared cameras
    public static readonly SpringSpec CameraFollow = Critical(25);
    public static readonly SpringSpec ScrollFollow = SpringSpec.FromPhysical(330, 60);
    public static readonly SpringSpec ZoomFollow = Critical(10.3);
    public static readonly SpringSpec FlyFollow = Critical(5.7);
    public static readonly SpringSpec Recenter = Critical(5);

    // Orbit cameras (ActivityTerrain)
    public static readonly SpringSpec OrbitFlyIn = SpringSpec.FromPhysical(21.7, 9.24);
    public static readonly SpringSpec OrbitExit = SpringSpec.FromPhysical(34.8, 11.9);
    public static readonly SpringSpec OrbitReset = SpringSpec.FromPhysical(31.2, 11.3);
    public static readonly SpringSpec OrbitTopView = SpringSpec.FromPhysical(28.3, 10.8);
    public static readonly SpringSpec OrbitStep = SpringSpec.FromPhysical(30, 11);
    public static readonly SpringSpec OrbitZoom = SpringSpec.FromPhysical(223, 30.7);
    public static readonly SpringSpec PitchReturn = SpringSpec.FromPhysical(121.5, 23.5);
    public static readonly SpringSpec CardFollow = SpringSpec.FromPhysical(138, 20.6);

    // Sphere camera (RevenueGlobe)
    public static readonly SpringSpec GlobeFly = SpringSpec.FromPhysical(38.4, 12.4);
    public static readonly SpringSpec PitchHome = Critical(3);
    public static readonly SpringSpec ZoomClear = Critical(8);

    // Layout morph
    public static readonly SpringSpec MorphProgress = SpringSpec.FromPhysical(100, 20);
    public static readonly SpringSpec MorphOpen = SpringSpec.FromPhysical(130, 26);
    public static readonly SpringSpec MorphLift = SpringSpec.FromPhysical(500, 49);
    public static readonly SpringSpec MorphSnap = SpringSpec.FromPhysical(110, 19.5);
    public static readonly SpringSpec MorphCaptionOut = Critical(25);
    public static readonly SpringSpec MorphCaptionIn = Critical(10);
}

/// <summary>
/// One closed-form spring-driven scalar advanced by explicit time steps (velocity preserved on retarget).
/// Caches precomputed physical constants (<c>w0</c>, <c>zeta*w0</c>, damped frequency / real roots) on
/// <see cref="SpringTo"/> so <see cref="Step"/> executes zero <c>Math.Sqrt</c> calls and uses <c>Math.SinCos</c>.
/// </summary>
internal struct ShowpieceSpringChannel
{
    private const byte RegimeCritical = 0;
    private const byte RegimeUnderdamped = 1;
    private const byte RegimeOverdamped = 2;

    public ShowpieceSpringChannel(double value, double restDelta, double restSpeed)
    {
        Value = value;
        Target = value;
        Velocity = 0;
        Spec = ShowpieceSprings.CameraFollow;
        RestDelta = restDelta;
        RestSpeed = restSpeed;
        IsMoving = false;
        _cachedStiffness = 0;
        _cachedDamping = 0;
        _cachedMass = 0;
        _p0 = 0;
        _p1 = 0;
        _p2 = 0;
        _regime = RegimeCritical;
    }

    public double Value;
    public double Velocity;
    public double Target;
    public SpringSpec Spec;
    public double RestDelta;
    public double RestSpeed;
    public bool IsMoving;

    // Precomputed closed-form constants matching Spec (zero Sqrt during Step!)
    private double _cachedStiffness;
    private double _cachedDamping;
    private double _cachedMass;
    private double _p0; // w0 (critical) | zeta*w0 (underdamped) | r1 (overdamped)
    private double _p1; // 0  (critical) | wd      (underdamped) | r2 (overdamped)
    private double _p2; // 0  (critical) | 1/wd    (underdamped) | 1/(r1-r2) (overdamped)
    private byte _regime;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void EnsurePhysics()
    {
        double k = Spec.Stiffness;
        double c = Spec.Damping;
        double m = Spec.Mass;
        if (k == _cachedStiffness && c == _cachedDamping && m == _cachedMass) return;

        _cachedStiffness = k;
        _cachedDamping = c;
        _cachedMass = m;

        double w0 = Math.Sqrt(k / m);
        double zeta = c / (2.0 * Math.Sqrt(k * m));

        if (Math.Abs(zeta - 1.0) < 1e-4)
        {
            _regime = RegimeCritical;
            _p0 = w0;
            _p1 = 0;
            _p2 = 0;
        }
        else if (zeta < 1.0)
        {
            _regime = RegimeUnderdamped;
            double zw = zeta * w0;
            double wd = w0 * Math.Sqrt(1.0 - zeta * zeta);
            _p0 = zw;
            _p1 = wd;
            _p2 = 1.0 / wd;
        }
        else
        {
            _regime = RegimeOverdamped;
            double disc = Math.Sqrt(zeta * zeta - 1.0);
            double r1 = -w0 * (zeta - disc);
            double r2 = -w0 * (zeta + disc);
            _p0 = r1;
            _p1 = r2;
            _p2 = 1.0 / (r1 - r2);
        }
    }

    public void Jump(double value)
    {
        Value = value;
        Target = value;
        Velocity = 0;
        IsMoving = false;
    }

    public void Stop()
    {
        Target = Value;
        Velocity = 0;
        IsMoving = false;
    }

    public void SpringTo(double target, in SpringSpec spec)
    {
        Target = target;
        Spec = spec;
        IsMoving = Math.Abs(Value - target) > RestDelta || Math.Abs(Velocity) > RestSpeed;
        if (!IsMoving)
        {
            Value = target;
            Velocity = 0;
        }
        else
        {
            EnsurePhysics();
        }
    }

    public void SpringTo(double target, in SpringSpec spec, double velocity)
    {
        Velocity = velocity;
        SpringTo(target, spec);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Step(double dt)
    {
        if (!IsMoving) return false;
        if (dt <= 0) return true;

        EnsurePhysics();
        double x0 = Value - Target;
        double v0 = Velocity;
        double x, v;

        if (_regime == RegimeCritical)
        {
            double w0 = _p0;
            double e = Math.Exp(-w0 * dt);
            double b = v0 + w0 * x0;
            double aPlusBt = x0 + b * dt;
            x = e * aPlusBt;
            v = e * (b - w0 * aPlusBt);
        }
        else if (_regime == RegimeUnderdamped)
        {
            double zw = _p0;
            double wd = _p1;
            double invWd = _p2;
            double e = Math.Exp(-zw * dt);
            var (sin, cos) = Math.SinCos(wd * dt);
            double b = (v0 + zw * x0) * invWd;
            x = e * (x0 * cos + b * sin);
            v = e * ((b * wd - zw * x0) * cos - (x0 * wd + zw * b) * sin);
        }
        else
        {
            double r1 = _p0;
            double r2 = _p1;
            double c1 = (v0 - r2 * x0) * _p2;
            double c2 = x0 - c1;
            double e1 = c1 * Math.Exp(r1 * dt);
            double e2 = c2 * Math.Exp(r2 * dt);
            x = e1 + e2;
            v = r1 * e1 + r2 * e2;
        }

        Value = Target + x;
        Velocity = v;
        if (Math.Abs(x) <= RestDelta && Math.Abs(v) <= RestSpeed)
        {
            Value = Target;
            Velocity = 0;
            IsMoving = false;
        }
        return IsMoving;
    }
}
