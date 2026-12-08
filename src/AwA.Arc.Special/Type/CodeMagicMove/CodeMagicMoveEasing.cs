using System;

namespace AwA.Arc.Special;

/// <summary>
/// Exact easing curves used by <see cref="CodeMagicMove"/>, matching <c>TKCode.Arc.Motion.ArcEasings</c>:
/// <see cref="Standard"/> (cubic-bezier 0.22, 1, 0.36, 1), <see cref="InOut"/> (cubic-bezier 0.65, 0, 0.35, 1),
/// and <see cref="CssSpring"/> (Arc's 37-stop <c>--ease-spring</c> piecewise linear curve).
/// </summary>
internal static class CodeMagicMoveEasing
{
    private static readonly double[] s_cssSpringPoints =
    [
        0, 0.0258, 0.09, 0.1763, 0.2732, 0.3724, 0.4683, 0.5573, 0.6376, 0.7082, 0.7689, 0.8202, 0.8628, 0.8976,
        0.9256, 0.9476, 0.9648, 0.9778, 0.9875, 0.9945, 0.9994, 1.0026, 1.0047, 1.0058, 1.0062, 1.0062, 1.0059,
        1.0055, 1.0049, 1.0043, 1.0036, 1.0031, 1.0025, 1.002, 1.0016, 1.0013, 1
    ];

    /// <summary>Arc's <c>Standard</c> curve: <c>cubic-bezier(0.22, 1, 0.36, 1)</c>.</summary>
    public static double Standard(double progress) => CubicBezier(0.22, 1.0, 0.36, 1.0, progress);

    /// <summary>Arc's <c>InOut</c> curve: <c>cubic-bezier(0.65, 0, 0.35, 1)</c>.</summary>
    public static double InOut(double progress) => CubicBezier(0.65, 0.0, 0.35, 1.0, progress);

    /// <summary>Arc's <c>CssSpring</c> piecewise linear curve (bounce 0.15) for step dot width expansion.</summary>
    public static double CssSpring(double progress)
    {
        if (progress <= 0.0) return s_cssSpringPoints[0];
        if (progress >= 1.0) return s_cssSpringPoints[^1];
        double scaled = progress * (s_cssSpringPoints.Length - 1);
        int i = (int)scaled;
        if (i >= s_cssSpringPoints.Length - 1) return s_cssSpringPoints[^1];
        double frac = scaled - i;
        return s_cssSpringPoints[i] + (s_cssSpringPoints[i + 1] - s_cssSpringPoints[i]) * frac;
    }

    private static double CubicBezier(double x1, double y1, double x2, double y2, double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        // Solve B_x(t) = x via Newton-Raphson with bisection fallback.
        double t = x;
        for (int i = 0; i < 8; i++)
        {
            double bx = SampleCurve(x1, x2, t) - x;
            if (Math.Abs(bx) < 1e-7) break;
            double dx = SampleCurveDerivative(x1, x2, t);
            if (Math.Abs(dx) < 1e-7) break;
            double next = t - bx / dx;
            if (next < 0.0 || next > 1.0) break;
            t = next;
        }

        double err = SampleCurve(x1, x2, t) - x;
        if (Math.Abs(err) >= 1e-6)
        {
            double lo = 0.0;
            double hi = 1.0;
            t = x;
            for (int i = 0; i < 20; i++)
            {
                double mid = 0.5 * (lo + hi);
                double val = SampleCurve(x1, x2, mid);
                if (Math.Abs(val - x) < 1e-7)
                {
                    t = mid;
                    break;
                }
                if (val < x) lo = mid;
                else hi = mid;
                t = mid;
            }
        }

        return SampleCurve(y1, y2, t);
    }

    private static double SampleCurve(double p1, double p2, double t)
    {
        double u = 1.0 - t;
        return 3.0 * u * u * t * p1 + 3.0 * u * t * t * p2 + t * t * t;
    }

    private static double SampleCurveDerivative(double p1, double p2, double t)
    {
        double u = 1.0 - t;
        return 3.0 * u * u * p1 + 6.0 * u * t * (p2 - p1) + 3.0 * t * t * (1.0 - p2);
    }
}
