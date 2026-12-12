using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>
/// One frame of a card's continuous chip-to-card unfurl in stage coordinates:
/// the visible plate rectangle and corner radius, inner clip inset keeping the favicon locked onto the chip's favicon,
/// the card's translation offset from its resting slot, opacity, flight lift shadow strength, body opacity,
/// media settle zoom, and slot height factor.
/// </summary>
internal readonly record struct LinkUnfurlMorphFrame(
    Rect Visible,
    double Radius,
    double ClipLeft,
    double ClipTop,
    double OffsetX,
    double OffsetY,
    double Opacity,
    double Lift,
    double BodyOpacity,
    double ImageScale,
    double SlotFactor);

/// <summary>
/// Continuous chip-to-card unfurl mathematics matching official <c>TKCode.Arc.LinkUnfurlMorph</c>:
/// one spring progress <c>p</c> (0 = inline link pill, 1 = resting card) drives width/x (<c>1 - (1 - p)^1.6</c>),
/// height/y (<c>p^1.35</c>), corner radius (<c>13 -> 18</c>), favicon-locked clip inset (<c>10 * (1 - pw/ph)</c>),
/// flight lift shadow (<c>sin(pi * p)</c>), card opacity (<c>min(1, 10p)</c>), body fade (<c>p: 0.27..0.77</c>),
/// and media settle zoom (<c>1 + 0.08 * (1 - p)^0.8</c>).
/// </summary>
internal static class LinkUnfurlMorph
{
    public const double LinkRadius = 13.0;
    public const double CardRadius = 18.0;
    public const double LinkHeight = 26.0;
    public const double FaviconOffset = 10.0;

    /// <summary>Opening spring: k = 110, c = 23 (zeta ~ 1.10, settles smoothly in ~1s).</summary>
    public static readonly SpringSpec Open = SpringSpec.FromPhysical(110.0, 23.0);

    /// <summary>Folding spring: k = 224, c = 34 (zeta ~ 1.14, crisp return into the inline chip).</summary>
    public static readonly SpringSpec Fold = SpringSpec.FromPhysical(224.0, 34.0);

    /// <summary>Time-scales <paramref name="spec"/> by <paramref name="speed"/> (<c>k * s^2</c>, <c>c * s</c>).</summary>
    public static SpringSpec Scaled(SpringSpec spec, double speed)
    {
        double s = Math.Clamp(speed, 0.05, 20.0);
        return Math.Abs(s - 1.0) < 1e-9
            ? spec
            : SpringSpec.FromPhysical(spec.Stiffness * s * s, spec.Damping * s, spec.Mass);
    }

    public static double Wide(double p) => 1.0 - Math.Pow(1.0 - Math.Clamp(p, 0.0, 1.0), 1.6);

    public static double Deep(double p) => Math.Pow(Math.Clamp(p, 0.0, 1.0), 1.35);

    public static LinkUnfurlMorphFrame Compute(Rect link, Rect slot, double p)
    {
        p = Math.Clamp(p, 0.0, 1.0);
        double pw = Wide(p);
        double ph = Deep(p);
        double x = Lerp(link.X, slot.X, pw);
        double w = Lerp(link.Width, slot.Width, pw);
        double y = Lerp(link.Y, slot.Y, ph);
        double h = Lerp(LinkHeight, slot.Height, ph);
        double radius = Lerp(LinkRadius, CardRadius, p);
        double left = FaviconOffset * (1.0 - pw);
        double top = FaviconOffset * (1.0 - ph);
        double offsetX = x - left - slot.X;
        double offsetY = y - top - slot.Y;
        double opacity = Math.Min(1.0, 10.0 * p);
        double lift = Math.Sin(Math.PI * p);
        double body = Math.Clamp((p - 0.27) / 0.5, 0.0, 1.0);
        double scale = 1.0 + 0.08 * Math.Pow(1.0 - p, 0.8);
        return new LinkUnfurlMorphFrame(
            new Rect((float)x, (float)y, (float)Math.Max(0.0, w), (float)Math.Max(0.0, h)),
            radius,
            left,
            top,
            offsetX,
            offsetY,
            opacity,
            lift,
            body,
            scale,
            ph);
    }

    private static double Lerp(double a, double b, double t) => a + (b - a) * t;
}

/// <summary>
/// Vertical upward drag-to-fold physics matching official <c>TKCode.Arc.LinkUnfurlDragFold</c>:
/// dragging up 80% of the card height folds it completely; dragging down holds it at 1;
/// releasing past 40% folded or with an upward flick faster than 400 px/s folds the card.
/// </summary>
internal static class LinkUnfurlDragFold
{
    public const double TravelShare = 0.8;
    public const double FoldThreshold = 0.4;
    public const double FlickSpeed = 400.0;

    public static double Progress(double start, double dy, double cardHeight) =>
        Math.Clamp(start + dy / Travel(cardHeight), 0.0, 1.0);

    public static double ProgressVelocity(double velocityY, double cardHeight) =>
        velocityY / Travel(cardHeight);

    public static bool ShouldFold(double progress, double velocityY)
    {
        if (velocityY <= -FlickSpeed)
        {
            return true;
        }
        if (velocityY >= FlickSpeed)
        {
            return false;
        }
        return 1.0 - progress >= FoldThreshold;
    }

    private static double Travel(double cardHeight) => Math.Max(40.0, TravelShare * cardHeight);
}

/// <summary>Exact Arc cubic-bezier curves matching <c>TKCode.Arc.Motion.ArcEasings</c>.</summary>
internal static class LinkUnfurlEasings
{
    public static double Enter(double t) => CubicBezier(0.16, 1.0, 0.3, 1.0, t);

    public static double Exit(double t) => CubicBezier(0.7, 0.0, 0.84, 0.0, t);

    public static double Standard(double t) => CubicBezier(0.22, 1.0, 0.36, 1.0, t);

    public static double InOut(double t) => CubicBezier(0.65, 0.0, 0.35, 1.0, t);

    private static double CubicBezier(double x1, double y1, double x2, double y2, double t)
    {
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;
        double u = t;
        for (int i = 0; i < 6; i++)
        {
            double x = Coord(x1, x2, u) - t;
            if (Math.Abs(x) < 1e-6) break;
            double dx = Deriv(x1, x2, u);
            if (Math.Abs(dx) < 1e-6) break;
            u = Math.Clamp(u - x / dx, 0.0, 1.0);
        }
        return Coord(y1, y2, u);
    }

    private static double Coord(double p1, double p2, double u)
    {
        double inv = 1.0 - u;
        return 3.0 * inv * inv * u * p1 + 3.0 * inv * u * u * p2 + u * u * u;
    }

    private static double Deriv(double p1, double p2, double u)
    {
        double inv = 1.0 - u;
        return 3.0 * inv * inv * p1 + 6.0 * inv * u * (p2 - p1) + 3.0 * u * u * (1.0 - p2);
    }
}
