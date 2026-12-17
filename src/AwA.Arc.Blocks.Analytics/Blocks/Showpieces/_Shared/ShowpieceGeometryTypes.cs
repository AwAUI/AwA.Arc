using System;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.Arc.Blocks;

internal static class ShowpieceHelpers
{
    public static double Hypot(double x, double y) => Math.Sqrt(x * x + y * y);

    public static void ApplyRest(ElementNode node, AttributeDictionary? rest)
    {
        if (rest is null) return;
        foreach (var kv in rest)
        {
            if (kv.Value is not null)
                node.Attributes[kv.Key] = kv.Value.ToString() ?? string.Empty;
        }
    }
}

/// <summary>Double-precision 2D point for Showpiece cameras, projections, and hit tests.</summary>
internal readonly record struct ShowpiecePoint(double X, double Y)
{
    public static ShowpiecePoint operator +(ShowpiecePoint p, ShowpieceVector v) => new(p.X + v.X, p.Y + v.Y);
    public static ShowpiecePoint operator -(ShowpiecePoint p, ShowpieceVector v) => new(p.X - v.X, p.Y - v.Y);
    public static ShowpieceVector operator -(ShowpiecePoint a, ShowpiecePoint b) => new(a.X - b.X, a.Y - b.Y);

    public Point ToPoint() => new((float)X, (float)Y);
    public static ShowpiecePoint FromPoint(Point p) => new(p.X, p.Y);
}

/// <summary>Double-precision 2D vector.</summary>
internal readonly record struct ShowpieceVector(double X, double Y)
{
    public double Length => Math.Sqrt(X * X + Y * Y);

    public static ShowpieceVector operator +(ShowpieceVector a, ShowpieceVector b) => new(a.X + b.X, a.Y + b.Y);
    public static ShowpieceVector operator -(ShowpieceVector a, ShowpieceVector b) => new(a.X - b.X, a.Y - b.Y);
    public static ShowpieceVector operator -(ShowpieceVector v) => new(-v.X, -v.Y);
    public static ShowpieceVector operator *(ShowpieceVector v, double s) => new(v.X * s, v.Y * s);
    public static ShowpieceVector operator *(double s, ShowpieceVector v) => new(v.X * s, v.Y * s);
}

/// <summary>Double-precision 2D size.</summary>
internal readonly record struct ShowpieceSize(double Width, double Height)
{
    public static ShowpieceSize FromRect(Rect r) => new(r.Width, r.Height);
}

/// <summary>Double-precision 2D insets.</summary>
internal readonly record struct ShowpieceInsets(double Left, double Top, double Right, double Bottom);

/// <summary>Double-precision 2D rectangle.</summary>
internal readonly record struct ShowpieceRect(double X, double Y, double Width, double Height)
{
    public ShowpieceRect(ShowpiecePoint a, ShowpiecePoint b)
        : this(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y))
    {
    }

    public double Left => X;
    public double Top => Y;
    public double Right => X + Width;
    public double Bottom => Y + Height;
    public ShowpiecePoint Center => new(X + Width * 0.5, Y + Height * 0.5);
    public bool Contains(ShowpiecePoint p) => p.X >= Left && p.X <= Right && p.Y >= Top && p.Y <= Bottom;
    public Rect ToRect() => new((float)X, (float)Y, (float)Width, (float)Height);
}

/// <summary>Double-precision 3×3 projective matrix (row-vector convention: [x y 1]·M = (X, Y, W)).</summary>
internal readonly record struct ShowpieceMatrix3x3(
    double M11, double M12, double M13,
    double M21, double M22, double M23,
    double M31, double M32, double M33)
{
    public static readonly ShowpieceMatrix3x3 Identity = new(1, 0, 0, 0, 1, 0, 0, 0, 1);

    /// <summary>
    /// Converts this 2D projective homography (row-vector convention) to a <see cref="Matrix4x4"/> suitable for
    /// <see cref="DrawingContext.PushPerspectiveLayer"/> (which also uses row-vector multiplication
    /// <c>[x, y, 0, 1] · M4</c> with homogeneous divide by <c>w</c>).
    /// </summary>
    public Matrix4x4 ToPerspectiveMatrix4x4() => new(
        (float)M11, (float)M12, 0f, (float)M13,
        (float)M21, (float)M22, 0f, (float)M23,
        0f,         0f,         1f, 0f,
        (float)M31, (float)M32, 0f, (float)M33);
}

/// <summary>Exact cubic-bezier easings matching official Arc CSS easing tokens.</summary>
internal static class ShowpieceEasings
{
    /// <summary><c>cubic-bezier(0.65, 0, 0.35, 1)</c> (used by SemanticZoom van Wijk flights).</summary>
    public static double EaseInOut(double t) => CubicBezier(0.65, 0.0, 0.35, 1.0, t);

    /// <summary><c>cubic-bezier(0.2, 0, 0, 1)</c> (standard easing).</summary>
    public static double EaseStandard(double t) => CubicBezier(0.2, 0.0, 0.0, 1.0, t);

    /// <summary><c>cubic-bezier(0.16, 1, 0.3, 1)</c> (enter easing).</summary>
    public static double EaseEnter(double t) => CubicBezier(0.16, 1.0, 0.3, 1.0, t);

    public static double CubicBezier(double x1, double y1, double x2, double y2, double x)
    {
        if (x <= 0) return 0;
        if (x >= 1) return 1;

        double t = x;
        for (int i = 0; i < 8; i++)
        {
            double cx = SampleBezier(x1, x2, t) - x;
            if (Math.Abs(cx) < 1e-7) break;
            double dx = SampleBezierDerivative(x1, x2, t);
            if (Math.Abs(dx) < 1e-7) break;
            t = Math.Clamp(t - cx / dx, 0.0, 1.0);
        }

        return SampleBezier(y1, y2, t);
    }

    private static double SampleBezier(double p1, double p2, double t)
    {
        double u = 1.0 - t;
        return 3.0 * u * u * t * p1 + 3.0 * u * t * t * p2 + t * t * t;
    }

    private static double SampleBezierDerivative(double p1, double p2, double t)
    {
        double u = 1.0 - t;
        return 3.0 * u * u * p1 + 6.0 * u * t * (p2 - p1) + 3.0 * t * t * (1.0 - p2);
    }
}
