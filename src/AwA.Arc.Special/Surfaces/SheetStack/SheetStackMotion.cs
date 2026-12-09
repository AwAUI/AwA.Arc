using System;
using AwA.Arc.Motion;

namespace AwA.Arc.Special;

/// <summary>Easing curve kinds used by <see cref="SheetStackTween"/>.</summary>
internal enum SheetStackEaseKind
{
    Linear,
    CssEase,
    Enter,
    Standard,
}

/// <summary>
/// The springs and tweens of <see cref="SheetStack"/>, fitted from frame data of Arc Sheet stack (design reference):
/// a new level rises on ω 12 ζ 0.945, levels behind move on ω 12.3 ζ 0.99, heights change on <see cref="ArcMotionPresets.Smooth"/>,
/// closing levels fall on ω 15.3 ζ 1, the scrim fades in over 300 ms (.16,1,.3,1) and out over 240 ms (.22,1,.36,1);
/// dialogs fade in over 195 ms (.22,1,.36,1) and out over 110 ms (ease), scaling from 0.97 and settling from 18 px lower.
/// Reduced motion fades a level in over 210 ms and out over 140 ms (ease).
/// </summary>
internal static class SheetStackMotion
{
    public static readonly SpringSpec Rise = Physical(12.0, 0.945);
    public static readonly SpringSpec Depth = Physical(12.3, 0.99);
    public static readonly SpringSpec Height = ArcMotionPresets.Smooth;
    public static readonly SpringSpec Exit = Physical(15.3, 1.0);

    public static readonly TimeSpan ScrimIn = TimeSpan.FromMilliseconds(300);
    public static readonly TimeSpan ScrimOut = ArcMotionPresets.Standard;
    public static readonly TimeSpan DialogFadeIn = TimeSpan.FromMilliseconds(195);
    public static readonly TimeSpan DialogFadeOut = TimeSpan.FromMilliseconds(110);
    public static readonly TimeSpan DialogDragFadeOut = TimeSpan.FromMilliseconds(120);
    public static readonly TimeSpan ReducedFadeIn = TimeSpan.FromMilliseconds(210);
    public static readonly TimeSpan ReducedFadeOut = TimeSpan.FromMilliseconds(140);

    public const double DialogEnterOffset = 18.0;
    public const double DialogEnterScale = 0.97;

    private static SpringSpec Physical(double omega, double zeta)
        => SpringSpec.FromPhysical(omega * omega, 2.0 * zeta * omega);

    public static double EvaluateEase(SheetStackEaseKind kind, double p)
    {
        if (p <= 0.0) return 0.0;
        if (p >= 1.0) return 1.0;
        return kind switch
        {
            SheetStackEaseKind.CssEase => CubicBezier(0.25, 0.1, 0.25, 1.0, p),
            SheetStackEaseKind.Enter => CubicBezier(0.16, 1.0, 0.3, 1.0, p),
            SheetStackEaseKind.Standard => CubicBezier(0.22, 1.0, 0.36, 1.0, p),
            _ => p,
        };
    }

    /// <summary>Evaluates CSS <c>cubic-bezier(x1, y1, x2, y2)</c> at progress <paramref name="x"/> in [0, 1].</summary>
    internal static double CubicBezier(double x1, double y1, double x2, double y2, double x)
    {
        // Solve B_x(t) = x via Newton-Raphson with bisection fallback.
        double t = x;
        for (int i = 0; i < 8; i++)
        {
            double bx = SampleCurve(x1, x2, t) - x;
            if (Math.Abs(bx) < 1e-6) break;
            double dx = SampleCurveDerivative(x1, x2, t);
            if (Math.Abs(dx) < 1e-6) break;
            t -= bx / dx;
            if (t < 0.0 || t > 1.0) break;
        }
        if (t < 0.0 || t > 1.0 || Math.Abs(SampleCurve(x1, x2, t) - x) > 1e-5)
        {
            double lo = 0.0;
            double hi = 1.0;
            t = x;
            for (int i = 0; i < 20; i++)
            {
                double bx = SampleCurve(x1, x2, t);
                if (Math.Abs(bx - x) < 1e-6) break;
                if (bx < x) lo = t;
                else hi = t;
                t = 0.5 * (lo + hi);
            }
        }
        return SampleCurve(y1, y2, Math.Clamp(t, 0.0, 1.0));
    }

    private static double SampleCurve(double p1, double p2, double t)
    {
        double c = 3.0 * p1;
        double b = 3.0 * (p2 - p1) - c;
        double a = 1.0 - c - b;
        return ((a * t + b) * t + c) * t;
    }

    private static double SampleCurveDerivative(double p1, double p2, double t)
    {
        double c = 3.0 * p1;
        double b = 3.0 * (p2 - p1) - c;
        double a = 1.0 - c - b;
        return (3.0 * a * t + 2.0 * b) * t + c;
    }
}

/// <summary>
/// A spring stepped by its owner's frame loop. Each step solves the spring in closed form from the current position
/// and velocity, so a new target keeps velocity and turns around smoothly instead of restarting.
/// </summary>
internal struct SheetStackSpring
{
    public double Value;
    public double Velocity;
    public double Target;
    public SpringSpec Spec;
    public double RestDelta;
    public double RestSpeed;

    public SheetStackSpring(double value, double restDelta, double restSpeed)
    {
        Value = value;
        Target = value;
        Velocity = 0.0;
        Spec = SheetStackMotion.Depth;
        RestDelta = restDelta;
        RestSpeed = restSpeed;
    }

    public readonly bool IsMoving => Value != Target || Velocity != 0.0;

    public void Jump(double value)
    {
        Value = value;
        Target = value;
        Velocity = 0.0;
    }

    public void To(double target, SpringSpec spec)
    {
        Target = target;
        Spec = spec;
    }

    /// <summary>Advances by <paramref name="dt"/> seconds; returns true while still moving.</summary>
    public bool Step(double dt)
    {
        if (!IsMoving)
        {
            return false;
        }
        var (x, v) = SpringSolver.Evaluate(Spec, Value - Target, Velocity, dt);
        if (Math.Abs(x) < RestDelta && Math.Abs(v) < RestSpeed)
        {
            Value = Target;
            Velocity = 0.0;
            return false;
        }
        Value = Target + x;
        Velocity = v;
        return true;
    }
}

/// <summary>A tween stepped by its owner's frame loop (scrim and fades).</summary>
internal struct SheetStackTween
{
    public double Value;
    private double _from;
    private double _to;
    private double _elapsed;
    private double _duration;
    private SheetStackEaseKind? _easing;

    public SheetStackTween(double value)
    {
        Value = value;
        _from = value;
        _to = value;
        _elapsed = 0.0;
        _duration = 0.0;
        _easing = null;
    }

    public readonly double Target => _to;

    public readonly bool IsMoving => _easing.HasValue;

    public void Jump(double value)
    {
        Value = value;
        _from = value;
        _to = value;
        _easing = null;
    }

    public void To(double target, TimeSpan duration, SheetStackEaseKind easing)
    {
        if (target == _to && (_easing.HasValue || Value == target))
        {
            return;
        }
        _from = Value;
        _to = target;
        _elapsed = 0.0;
        _duration = Math.Max(duration.TotalSeconds, 1e-6);
        _easing = easing;
        if (_from == _to)
        {
            _easing = null;
        }
    }

    public bool Step(double dt)
    {
        if (!_easing.HasValue)
        {
            return false;
        }
        _elapsed += dt;
        double p = Math.Min(1.0, _elapsed / _duration);
        Value = _from + (_to - _from) * SheetStackMotion.EvaluateEase(_easing.Value, p);
        if (p >= 1.0)
        {
            Value = _to;
            _easing = null;
            return false;
        }
        return true;
    }
}
