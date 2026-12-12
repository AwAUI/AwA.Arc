using System;
using System.Numerics;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>
/// A 2D double-precision point used internally by <see cref="PageCurlGeometry"/> to preserve exact
/// perpendicular-bisector reflection accuracy across repeated fold transforms.
/// </summary>
internal readonly record struct CurlPoint(double X, double Y)
{
    public Point ToPoint() => new((float)X, (float)Y);
    public static CurlPoint From(Point p) => new(p.X, p.Y);
}

/// <summary>A 2D double-precision vector used by <see cref="PageCurlGeometry"/> and <see cref="PageCurlVelocityTracker"/>.</summary>
internal readonly record struct CurlVector(double X, double Y);

/// <summary>
/// The fold of a page being turned (<see cref="PageCurl"/>), in book coordinates: x runs from 0 to 2 page widths with
/// the spine at one page width, y from 0 to the page height. The fold is the perpendicular bisector between the
/// grabbed corner and the pointer, so the corner lands on the pointer when the flap is mirrored across it.
/// </summary>
internal readonly struct PageCurlFold
{
    public PageCurlFold(CurlPoint corner, CurlPoint pointer, CurlPoint mid, CurlVector normal)
    {
        Corner = corner;
        Pointer = pointer;
        Mid = mid;
        Normal = normal;
    }

    /// <summary>The grabbed corner of the sheet while it is flat.</summary>
    public CurlPoint Corner { get; }

    /// <summary>Where the corner is now (the pointer, held within a page width of the spine).</summary>
    public CurlPoint Pointer { get; }

    /// <summary>The middle of the corner and the pointer, a point on the fold line.</summary>
    public CurlPoint Mid { get; }

    /// <summary>Unit vector from the corner toward the pointer, perpendicular to the fold line.</summary>
    public CurlVector Normal { get; }

    /// <summary>False while the corner has not moved: there is no fold yet.</summary>
    public bool IsValid => Normal.X != 0.0 || Normal.Y != 0.0;

    /// <summary>Signed distance of <paramref name="p"/> from the fold line; negative on the corner's side, the flap.</summary>
    public double Side(CurlPoint p) => (p.X - Mid.X) * Normal.X + (p.Y - Mid.Y) * Normal.Y;
}

/// <summary>
/// Pure geometry of a page curl matching official Arc <c>PageCurlGeometry</c> 1:1: fold line, reflection,
/// polygon clipping, flap affine transform, and spread layout.
/// </summary>
internal static class PageCurlGeometry
{
    /// <summary>A rectangle clipped by one line has at most this many vertices.</summary>
    public const int MaxVertices = 8;

    /// <summary>Pointer movement below this many px makes no fold.</summary>
    public const double MinFold = 0.5;

    /// <summary>Number of spreads of a book of <paramref name="pageCount"/> pages: the closed cover, then one per two pages.</summary>
    public static int SpreadCount(int pageCount) => Math.Max(0, pageCount) / 2 + 1;

    /// <summary>Page number (one-based) on the left of <paramref name="spread"/>, or 0 when that side is empty.</summary>
    public static int LeftPage(int spread, int pageCount)
    {
        int page = 2 * spread;
        return page >= 1 && page <= pageCount ? page : 0;
    }

    /// <summary>Page number (one-based) on the right of <paramref name="spread"/>, or 0 when that side is empty.</summary>
    public static int RightPage(int spread, int pageCount)
    {
        int page = 2 * spread + 1;
        return page >= 1 && page <= pageCount ? page : 0;
    }

    /// <summary>
    /// Horizontal shift of the book for <paramref name="spread"/>: a lone cover is centred (half a page left), a lone
    /// back cover too (half a page right), two pages need none.
    /// </summary>
    public static double BookOffset(int spread, int pageCount, double pageWidth)
    {
        bool left = LeftPage(spread, pageCount) != 0;
        bool right = RightPage(spread, pageCount) != 0;
        if (left == right)
        {
            return 0.0;
        }
        return right ? -pageWidth / 2.0 : pageWidth / 2.0;
    }

    /// <summary>The corner a turn in <paramref name="direction"/> (+1 forward, -1 back) grabs.</summary>
    public static CurlPoint CornerOf(int direction, bool bottom, double pageWidth, double pageHeight)
        => new(direction > 0 ? 2.0 * pageWidth : 0.0, bottom ? pageHeight : 0.0);

    /// <summary>Where the corner rests once the page has turned: across the spine.</summary>
    public static CurlPoint FarCorner(CurlPoint corner, double pageWidth)
        => new(2.0 * pageWidth - corner.X, corner.Y);

    /// <summary>The corner is paper bound on one side: it stays within a page width of the spine.</summary>
    public static CurlPoint ClampPointer(CurlPoint corner, CurlPoint pointer, double pageWidth)
    {
        double dx = pointer.X - pageWidth;
        double dy = pointer.Y - corner.Y;
        double length = Math.Sqrt(dx * dx + dy * dy);
        return length > pageWidth && length > 0.0
            ? new CurlPoint(pageWidth + dx * (pageWidth / length), corner.Y + dy * (pageWidth / length))
            : pointer;
    }

    /// <summary>The fold for a corner pulled to <paramref name="pointer"/> (clamped here).</summary>
    public static PageCurlFold Fold(CurlPoint corner, CurlPoint pointer, double pageWidth)
    {
        var p = ClampPointer(corner, pointer, pageWidth);
        double dx = p.X - corner.X;
        double dy = p.Y - corner.Y;
        double length = Math.Sqrt(dx * dx + dy * dy);
        if (length < MinFold)
        {
            return new PageCurlFold(corner, corner, corner, default);
        }
        return new PageCurlFold(
            corner,
            p,
            new CurlPoint((corner.X + p.X) / 2.0, (corner.Y + p.Y) / 2.0),
            new CurlVector(dx / length, dy / length));
    }

    /// <summary>Mirrors <paramref name="p"/> across the fold line.</summary>
    public static CurlPoint Reflect(in PageCurlFold fold, CurlPoint p)
    {
        double s = fold.Side(p) * 2.0;
        return new CurlPoint(p.X - s * fold.Normal.X, p.Y - s * fold.Normal.Y);
    }

    /// <summary>Mirrors <paramref name="p"/> across the spine.</summary>
    public static CurlPoint MirrorSpine(CurlPoint p, double pageWidth)
        => new(2.0 * pageWidth - p.X, p.Y);

    /// <summary>How far the page has turned, 0 flat to 1 across the spine, for a turn in <paramref name="direction"/>.</summary>
    public static double Progress(int direction, CurlPoint corner, CurlPoint pointer, double pageWidth)
    {
        if (pageWidth <= 0.0) return 0.0;
        double travelled = direction > 0 ? corner.X - pointer.X : pointer.X - corner.X;
        return Math.Clamp(travelled / (2.0 * pageWidth), 0.0, 1.0);
    }

    /// <summary>
    /// Pulls the corner a small way toward the page: <paramref name="amount"/> is a fraction of the page width along the
    /// diagonal that leans toward the page's middle.
    /// </summary>
    public static CurlPoint PeekPoint(CurlPoint corner, int direction, bool bottom, double amount, double pageWidth)
    {
        double distance = amount * pageWidth;
        double x = -direction * 0.82 * distance;
        double y = (bottom ? -1.0 : 1.0) * 0.57 * distance;
        return new CurlPoint(corner.X + x, corner.Y + y);
    }

    /// <summary>
    /// The corner's path for a tap, key or button: straight across the book while lifted on a sine arc, so the page
    /// rises, passes over the spine and lays down.
    /// </summary>
    public static CurlPoint ArcPoint(CurlPoint corner, bool bottom, double t, double pageWidth, double pageHeight)
    {
        var end = FarCorner(corner, pageWidth);
        double u = Math.Clamp(t, 0.0, 1.0);
        double lift = Math.Sin(Math.PI * u) * 0.2 * pageHeight * (bottom ? -1.0 : 1.0);
        return new CurlPoint(corner.X + (end.X - corner.X) * t, corner.Y + (end.Y - corner.Y) * t + lift);
    }

    /// <summary>
    /// Clips rectangle <c>(rectX, rectY, rectW, rectH)</c> to the flap side (<paramref name="flap"/>, the corner's side
    /// of the fold) or the staying side. Writes the polygon to <paramref name="output"/> (at least <see cref="MaxVertices"/> long)
    /// and returns its vertex count (0 when empty).
    /// </summary>
    public static int ClipToSide(
        double rectX,
        double rectY,
        double rectW,
        double rectH,
        in PageCurlFold fold,
        bool flap,
        Span<CurlPoint> output)
    {
        Span<CurlPoint> corners =
        [
            new(rectX, rectY),
            new(rectX + rectW, rectY),
            new(rectX + rectW, rectY + rectH),
            new(rectX, rectY + rectH),
        ];
        double sign = flap ? -1.0 : 1.0;
        int count = 0;
        for (int i = 0; i < corners.Length; i++)
        {
            var a = corners[i];
            var b = corners[(i + 1) % corners.Length];
            double sa = sign * fold.Side(a);
            double sb = sign * fold.Side(b);
            if (sa >= 0.0)
            {
                output[count++] = a;
            }
            if ((sa > 0.0 && sb < 0.0) || (sa < 0.0 && sb > 0.0))
            {
                double t = sa / (sa - sb);
                output[count++] = new CurlPoint(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
            }
        }
        return count < 3 ? 0 : count;
    }

    /// <summary>
    /// The 2D affine map from the back page's own coordinates (0 to page size) to book coordinates while it is the flap:
    /// the page is first laid where its back faces the sheet (across the spine from its resting place), then mirrored
    /// over the fold. Two reflections compose into a pure rotation + translation (determinant +1), keeping text unmirrored.
    /// </summary>
    public static Matrix3x2 FlapMatrix(in PageCurlFold fold, double pageWidth, CurlPoint restOrigin)
    {
        var o = Flap(fold, pageWidth, restOrigin, new CurlPoint(0.0, 0.0));
        var x = Flap(fold, pageWidth, restOrigin, new CurlPoint(1.0, 0.0));
        var y = Flap(fold, pageWidth, restOrigin, new CurlPoint(0.0, 1.0));
        return new Matrix3x2(
            (float)(x.X - o.X),
            (float)(x.Y - o.Y),
            (float)(y.X - o.X),
            (float)(y.Y - o.Y),
            (float)o.X,
            (float)o.Y);
    }

    /// <summary>A point of the back page, in its own coordinates, as it is drawn on the flap.</summary>
    public static CurlPoint Flap(in PageCurlFold fold, double pageWidth, CurlPoint restOrigin, CurlPoint local)
        => Reflect(fold, MirrorSpine(new CurlPoint(local.X + restOrigin.X, local.Y + restOrigin.Y), pageWidth));

    /// <summary>The inverse of the spine mirror and rest origin: a sheet point's place in the back page's own coordinates.</summary>
    public static CurlPoint BackLocal(CurlPoint sheetPoint, double pageWidth, CurlPoint restOrigin)
    {
        var m = MirrorSpine(sheetPoint, pageWidth);
        return new CurlPoint(m.X - restOrigin.X, m.Y - restOrigin.Y);
    }

    /// <summary>Euclidean distance between two points.</summary>
    public static double Distance(CurlPoint a, CurlPoint b)
    {
        double dx = a.X - b.X;
        double dy = a.Y - b.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }
}
