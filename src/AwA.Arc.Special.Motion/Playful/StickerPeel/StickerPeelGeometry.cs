using System;

namespace AwA.Arc.Special;

/// <summary>Double-precision 2D point/vector for exact peel fold geometry and critically-damped spring integration.</summary>
internal readonly struct StickerVec2
{
    public double X { get; }
    public double Y { get; }

    public StickerVec2(double x, double y)
    {
        X = x;
        Y = y;
    }

    public double Length => Math.Sqrt(X * X + Y * Y);

    public static StickerVec2 operator +(StickerVec2 a, StickerVec2 b) => new(a.X + b.X, a.Y + b.Y);
    public static StickerVec2 operator -(StickerVec2 a, StickerVec2 b) => new(a.X - b.X, a.Y - b.Y);
    public static StickerVec2 operator *(StickerVec2 v, double s) => new(v.X * s, v.Y * s);
    public static StickerVec2 operator /(StickerVec2 v, double s) => new(v.X / s, v.Y / s);
}

/// <summary>
/// The plane geometry of a peeling sticker: the die-cut outline, where a peel starts, how far the fold may lean (35°)
/// and the Sutherland-Hodgman half-plane clipping that produces the stuck face and mirrored flap. Pure functions, no UI.
/// Matches official <c>TKCode.Arc.StickerPeelGeometry</c> 1:1.
/// </summary>
internal static class StickerPeelGeometry
{
    public const int CornerSegments = 16;
    public const int MaxOutlinePoints = 4 * (CornerSegments + 1);

    /// <summary>The fold may lean at most 35° from the peel direction, so it is always a short, clean corner.</summary>
    public static readonly double MaxLean = 35.0 * Math.PI / 180.0;

    public static double Dot(StickerVec2 a, StickerVec2 b) => a.X * b.X + a.Y * b.Y;

    public static double Cross(StickerVec2 a, StickerVec2 b) => a.X * b.Y - a.Y * b.X;

    public static StickerVec2 Rotate(StickerVec2 v, double angle)
    {
        var (sin, cos) = Math.SinCos(angle);
        return new StickerVec2(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
    }

    /// <summary>Corner radius of the die cut: half the smaller side for circles and pills, capped at <paramref name="roundedRadius"/> for rounded rectangles.</summary>
    public static double CornerRadius(StickerPeelShape shape, double width, double height, double roundedRadius)
    {
        double half = Math.Min(width, height) / 2.0;
        return shape == StickerPeelShape.Rounded ? Math.Min(roundedRadius, half) : half;
    }

    /// <summary>Writes the clockwise outline of a rounded rectangle into <paramref name="buffer"/> and returns the point count.</summary>
    public static int BuildOutline(Span<StickerVec2> buffer, double left, double top, double right, double bottom, double r)
    {
        int n = 0;
        Corner(buffer, ref n, left + r, top + r, 180.0, r);
        Corner(buffer, ref n, right - r, top + r, 270.0, r);
        Corner(buffer, ref n, right - r, bottom - r, 0.0, r);
        Corner(buffer, ref n, left + r, bottom - r, 90.0, r);
        return n;
    }

    private static void Corner(Span<StickerVec2> buffer, ref int n, double cx, double cy, double startDegrees, double r)
    {
        for (int i = 0; i <= CornerSegments; i++)
        {
            double angle = (startDegrees + 90.0 * i / CornerSegments) * Math.PI / 180.0;
            var (sin, cos) = Math.SinCos(angle);
            buffer[n++] = new StickerVec2(cx + r * cos, cy + r * sin);
        }
    }

    /// <summary>
    /// Where a peel starts for a pointer at <paramref name="local"/> (sticker coordinates) and which way it runs into
    /// the sticker. Circles peel from the rim point nearest the pointer (<paramref name="quantize"/> snaps it to eight
    /// directions for the hover lift); other shapes from the nearest corner, along its 45° diagonal.
    /// </summary>
    public static void Anchor(
        StickerPeelShape shape,
        double width,
        double height,
        double roundedRadius,
        StickerVec2 local,
        bool quantize,
        out StickerVec2 anchor,
        out StickerVec2 inward)
    {
        double r = CornerRadius(shape, width, height, roundedRadius);
        if (shape == StickerPeelShape.Circle)
        {
            double dx = local.X - width / 2.0;
            double dy = local.Y - height / 2.0;
            double angle = dx == 0.0 && dy == 0.0 ? -3.0 * Math.PI / 4.0 : Math.Atan2(dy, dx);
            if (quantize)
            {
                angle = Math.Round(angle / (Math.PI / 4.0)) * (Math.PI / 4.0);
            }
            var (sin, cos) = Math.SinCos(angle);
            anchor = new StickerVec2(width / 2.0 + r * cos, height / 2.0 + r * sin);
            inward = new StickerVec2(-cos, -sin);
            return;
        }

        double sx = local.X < width / 2.0 ? -1.0 : 1.0;
        double sy = local.Y < height / 2.0 ? -1.0 : 1.0;
        double cx = sx < 0.0 ? r : width - r;
        double cy = sy < 0.0 ? r : height - r;
        double d = Math.Sqrt(0.5);
        anchor = new StickerVec2(cx + sx * r * d, cy + sy * r * d);
        inward = new StickerVec2(-sx * d, -sy * d);
    }

    /// <summary>How far the outline reaches from <paramref name="anchor"/> along <paramref name="inward"/>.</summary>
    public static double Extent(ReadOnlySpan<StickerVec2> outline, StickerVec2 anchor, StickerVec2 inward)
    {
        double best = 0.0;
        foreach (var p in outline)
        {
            best = Math.Max(best, Dot(new StickerVec2(p.X - anchor.X, p.Y - anchor.Y), inward));
        }
        return best;
    }

    /// <summary>
    /// The fold vector for a pull: projected onto a direction that leans at most <see cref="MaxLean"/> from
    /// <paramref name="inward"/>. Pulling outward gives no fold.
    /// </summary>
    public static StickerVec2 Constrain(StickerVec2 inward, StickerVec2 pull)
    {
        if (Dot(pull, inward) <= 0.0)
        {
            return default;
        }
        double angle = Math.Atan2(Cross(inward, pull), Dot(inward, pull));
        var dir = Rotate(inward, Math.Clamp(angle, -MaxLean, MaxLean));
        return dir * Math.Max(0.0, Dot(pull, dir));
    }

    /// <summary>
    /// Clips a convex polygon to one side of the line through <paramref name="origin"/> with <paramref name="normal"/>
    /// (Sutherland-Hodgman) and returns the number of points written.
    /// </summary>
    public static int Clip(ReadOnlySpan<StickerVec2> input, Span<StickerVec2> output, StickerVec2 origin, StickerVec2 normal, bool keepPositive)
    {
        if (input.Length == 0)
        {
            return 0;
        }
        double sign = keepPositive ? 1.0 : -1.0;
        int count = 0;
        var prev = input[^1];
        double prevD = sign * Dot(new StickerVec2(prev.X - origin.X, prev.Y - origin.Y), normal);
        foreach (var cur in input)
        {
            double curD = sign * Dot(new StickerVec2(cur.X - origin.X, cur.Y - origin.Y), normal);
            if (curD >= 0.0)
            {
                if (prevD < 0.0)
                {
                    output[count++] = Cut(prev, cur, prevD, curD);
                }
                output[count++] = cur;
            }
            else if (prevD >= 0.0)
            {
                output[count++] = Cut(prev, cur, prevD, curD);
            }
            prev = cur;
            prevD = curD;
        }
        return count;
    }

    private static StickerVec2 Cut(StickerVec2 a, StickerVec2 b, double da, double db)
    {
        double t = da / (da - db);
        return new StickerVec2(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
    }

    /// <summary>Absolute area of a simple polygon.</summary>
    public static double Area(ReadOnlySpan<StickerVec2> polygon)
    {
        double sum = 0.0;
        for (int i = 0; i < polygon.Length; i++)
        {
            var a = polygon[i];
            var b = polygon[(i + 1) % polygon.Length];
            sum += a.X * b.Y - b.X * a.Y;
        }
        return Math.Abs(sum) / 2.0;
    }
}
