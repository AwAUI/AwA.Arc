using System;
using System.Collections.Generic;
using System.Linq;

namespace AwA.Arc.Special;

/// <summary>A clean shape found in a rough stroke: its kind and the geometry it snaps to.</summary>
internal readonly record struct CursorTrailDrawCleanShape(
    CursorTrailDrawShape Shape,
    IReadOnlyList<BoardPoint> Corners,
    BoardPoint Center,
    double RadiusX,
    double RadiusY,
    double Angle,
    bool Clockwise)
{
    public bool IsClosed => Shape is not CursorTrailDrawShape.Line;

    public bool IsOval => Shape is CursorTrailDrawShape.Circle or CursorTrailDrawShape.Ellipse;

    /// <summary>The centerline as a polyline: two ends, the corners, or <paramref name="ovalSteps"/> points round an oval.</summary>
    public BoardPoint[] Centerline(int ovalSteps = 64)
    {
        if (!IsOval)
        {
            var result = new BoardPoint[Corners.Count];
            for (int i = 0; i < Corners.Count; i++)
            {
                result[i] = Corners[i];
            }
            return result;
        }
        var points = new BoardPoint[ovalSteps];
        double cos = Math.Cos(Angle);
        double sin = Math.Sin(Angle);
        for (int i = 0; i < ovalSteps; i++)
        {
            double t = i * Math.PI * 2.0 / ovalSteps;
            double u = Math.Cos(t) * RadiusX;
            double v = Math.Sin(t) * RadiusY;
            points[i] = new BoardPoint(Center.X + u * cos - v * sin, Center.Y + u * sin + v * cos);
        }
        return points;
    }

    /// <summary>
    /// <paramref name="n"/> points evenly spaced along the clean centerline, matched to a stroke: closed shapes start at
    /// the point nearest <paramref name="start"/>, go round the way the stroke went and end where they started.
    /// </summary>
    public BoardPoint[] Sample(int n, BoardPoint start)
    {
        if (!IsClosed)
        {
            return CursorTrailDrawInkGeometry.Resample(Corners, n);
        }
        var ring = new List<BoardPoint>(Centerline(256));
        bool clockwise = CursorTrailDrawRecognizer.SignedArea(ring) > 0.0;
        if (clockwise != Clockwise)
        {
            ring.Reverse();
        }
        // Densify polygons so the start can sit anywhere along an edge.
        var dense = new List<BoardPoint>(512);
        for (int i = 0; i < ring.Count; i++)
        {
            BoardPoint a = ring[i];
            BoardPoint b = ring[(i + 1) % ring.Count];
            int steps = IsOval ? 1 : 64;
            for (int k = 0; k < steps; k++)
            {
                double t = (double)k / steps;
                dense.Add(new BoardPoint(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t));
            }
        }
        int nearest = 0;
        double best = double.MaxValue;
        for (int i = 0; i < dense.Count; i++)
        {
            double d = CursorTrailDrawInkGeometry.Distance(dense[i], start);
            if (d < best)
            {
                best = d;
                nearest = i;
            }
        }
        var loop = new List<BoardPoint>(dense.Count + 1);
        for (int i = 0; i <= dense.Count; i++)
        {
            loop.Add(dense[(nearest + i) % dense.Count]);
        }
        return CursorTrailDrawInkGeometry.Resample(loop, n);
    }
}

/// <summary>
/// Recognizes rough shapes in a stroke (1:1 port of <c>TKCode.Arc.CursorTrailDrawRecognizer</c>):
/// straight lines (snapped to 0, 45 and 90 degrees within <see cref="LineSnapDegrees"/>), circles and ellipses,
/// rectangles and squares (leveled within <see cref="LevelDegrees"/>), triangles and other four-sided shapes.
/// Anything else stays freehand. Pure geometry, independent of the board's scale.
/// </summary>
internal static class CursorTrailDrawRecognizer
{
    /// <summary>Lines within this many degrees of 0, 45 or 90 snap to it.</summary>
    public const double LineSnapDegrees = 7.0;

    /// <summary>Rectangles and triangle edges within this many degrees of level are leveled.</summary>
    public const double LevelDegrees = 10.5;

    /// <summary>Ovals up to this aspect are circles.</summary>
    public const double CircleAspect = 1.22;

    /// <summary>Rectangles up to this aspect are squares.</summary>
    public const double SquareAspect = 1.125;

    /// <summary>A stroke is closed when its end comes back within this share of its length to its start.</summary>
    public const double CloseShare = 0.17;

    /// <summary>A line's ends are at least this share of its length apart.</summary>
    public const double LineStraightness = 0.92;

    /// <summary>A line strays from its chord by at most this share of its length.</summary>
    public const double LineDeviation = 0.06;

    private const int Samples = 64;
    private const double CornerDegrees = 50.0;

    /// <summary>The clean shape a stroke snaps to, or null when it stays freehand.</summary>
    public static CursorTrailDrawCleanShape? Recognize(IReadOnlyList<BoardPoint> points, double minimumLength = 0.0)
    {
        if (points.Count < 2)
        {
            return null;
        }
        double length = CursorTrailDrawInkGeometry.TotalLength(points, points.Count);
        if (length <= 0.0 || length < minimumLength)
        {
            return null;
        }
        BoardPoint[] path = CursorTrailDrawInkGeometry.Resample(points, Samples);
        int closing = ClosingIndex(path, length);
        if (closing < 0)
        {
            return RecognizeLine(path, length);
        }
        var closedSlice = new BoardPoint[closing + 1];
        Array.Copy(path, 0, closedSlice, 0, closing + 1);
        BoardPoint[] loop = CursorTrailDrawInkGeometry.Resample(closedSlice, Samples);
        bool clockwise = SignedArea(loop) > 0.0;
        List<int> corners = Corners(loop);
        if (corners.Count is 3 or 4)
        {
            var polygon = new List<BoardPoint>(corners.Count);
            for (int i = 0; i < corners.Count; i++)
            {
                polygon.Add(loop[corners[i]]);
            }
            if (FitsPolygon(loop, polygon))
            {
                return corners.Count == 3
                    ? Triangle(polygon, clockwise)
                    : Quadrilateral(polygon, loop, clockwise);
            }
        }
        if (corners.Count <= 2)
        {
            return Oval(loop, clockwise);
        }
        return null;
    }

    /// <summary>A clean shape rebuilt from saved points: ovals are fitted (center, radii, rotation), others use the points.</summary>
    public static CursorTrailDrawCleanShape FromPoints(CursorTrailDrawShape shape, IReadOnlyList<BoardPoint> points)
    {
        bool clockwise = SignedArea(points) > 0.0;
        if (shape is not (CursorTrailDrawShape.Circle or CursorTrailDrawShape.Ellipse) || points.Count < 3)
        {
            return new CursorTrailDrawCleanShape(shape, points.ToArray(), default, 0.0, 0.0, 0.0, clockwise);
        }
        var loop = new BoardPoint[points.Count + 1];
        for (int i = 0; i < points.Count; i++)
        {
            loop[i] = points[i];
        }
        loop[points.Count] = points[0];
        var fit = FitOval(loop, level: false);
        return new CursorTrailDrawCleanShape(shape, Array.Empty<BoardPoint>(), fit.Center, fit.RadiusX, fit.RadiusY, fit.Angle, clockwise);
    }

    /// <summary>Snaps an angle (radians) to the nearest multiple of 45 degrees when it is close enough.</summary>
    public static double SnapLineAngle(double angle)
    {
        const double step = Math.PI / 4.0;
        double nearest = Math.Round(angle / step) * step;
        return Math.Abs(angle - nearest) < LineSnapDegrees * Math.PI / 180.0 ? nearest : angle;
    }

    /// <summary>Twice the signed area of a polygon; positive when it goes round clockwise on screen (y down).</summary>
    public static double SignedArea(IReadOnlyList<BoardPoint> polygon)
    {
        double sum = 0.0;
        for (int i = 0; i < polygon.Count; i++)
        {
            BoardPoint a = polygon[i];
            BoardPoint b = polygon[(i + 1) % polygon.Count];
            sum += a.X * b.Y - b.X * a.Y;
        }
        return sum;
    }

    private static int ClosingIndex(BoardPoint[] path, double length)
    {
        BoardPoint start = path[0];
        int best = -1;
        double bestDistance = double.MaxValue;
        for (int i = Samples / 2; i < Samples; i++)
        {
            double d = CursorTrailDrawInkGeometry.Distance(path[i], start);
            if (d < bestDistance)
            {
                bestDistance = d;
                best = i;
            }
        }
        if (bestDistance >= CloseShare * length)
        {
            return -1;
        }
        double spread = 0.0;
        for (int i = 1; i < best; i++)
        {
            spread = Math.Max(spread, CursorTrailDrawInkGeometry.Distance(path[i], start));
        }
        return spread > bestDistance * 3.0 ? best : -1;
    }

    private static CursorTrailDrawCleanShape? RecognizeLine(BoardPoint[] path, double length)
    {
        BoardPoint start = path[0];
        BoardPoint end = path[^1];
        double chord = CursorTrailDrawInkGeometry.Distance(start, end);
        if (chord < LineStraightness * length)
        {
            return null;
        }
        double dx = (end.X - start.X) / chord;
        double dy = (end.Y - start.Y) / chord;
        double deviation = 0.0;
        for (int i = 0; i < path.Length; i++)
        {
            BoardPoint p = path[i];
            deviation = Math.Max(deviation, Math.Abs((p.X - start.X) * dy - (p.Y - start.Y) * dx));
        }
        if (deviation > LineDeviation * length)
        {
            return null;
        }
        double angle = SnapLineAngle(Math.Atan2(end.Y - start.Y, end.X - start.X));
        var cleanEnd = new BoardPoint(start.X + Math.Cos(angle) * chord, start.Y + Math.Sin(angle) * chord);
        return new CursorTrailDrawCleanShape(CursorTrailDrawShape.Line, [start, cleanEnd], default, 0.0, 0.0, angle, false);
    }

    private static List<int> Corners(BoardPoint[] loop)
    {
        int n = loop.Length - 1;
        var turn = new double[n];
        for (int i = 0; i < n; i++)
        {
            BoardPoint prev = loop[(i - 1 + n) % n];
            BoardPoint here = loop[i];
            BoardPoint next = loop[(i + 1) % n];
            double a = Math.Atan2(here.Y - prev.Y, here.X - prev.X);
            double b = Math.Atan2(next.Y - here.Y, next.X - here.X);
            turn[i] = Wrap(b - a);
        }
        var window = new double[n];
        for (int i = 0; i < n; i++)
        {
            window[i] = Math.Abs(turn[(i - 1 + n) % n] + turn[i] + turn[(i + 1) % n]) * 180.0 / Math.PI;
        }
        var corners = new List<int>();
        for (int i = 0; i < n; i++)
        {
            if (window[i] < CornerDegrees)
            {
                continue;
            }
            bool isPeak = true;
            for (int k = -3; k <= 3 && isPeak; k++)
            {
                if (k == 0)
                {
                    continue;
                }
                int j = (i + k + n) % n;
                if (window[j] > window[i] || (window[j] == window[i] && k < 0))
                {
                    isPeak = false;
                }
            }
            if (isPeak)
            {
                corners.Add(i);
            }
        }
        return corners;
    }

    private static bool FitsPolygon(BoardPoint[] loop, List<BoardPoint> polygon)
    {
        double perimeter = 0.0;
        for (int i = 0; i < polygon.Count; i++)
        {
            perimeter += CursorTrailDrawInkGeometry.Distance(polygon[i], polygon[(i + 1) % polygon.Count]);
        }
        if (perimeter <= 0.0)
        {
            return false;
        }
        for (int k = 0; k < loop.Length; k++)
        {
            BoardPoint p = loop[k];
            double nearest = double.MaxValue;
            for (int i = 0; i < polygon.Count; i++)
            {
                nearest = Math.Min(nearest, SegmentDistance(p, polygon[i], polygon[(i + 1) % polygon.Count]));
            }
            if (nearest > perimeter * 0.06)
            {
                return false;
            }
        }
        return true;
    }

    private static CursorTrailDrawCleanShape Triangle(List<BoardPoint> corners, bool clockwise)
    {
        double level = LevelDegrees * Math.PI / 180.0;
        for (int i = 0; i < 3; i++)
        {
            BoardPoint a = corners[i];
            BoardPoint b = corners[(i + 1) % 3];
            double angle = Math.Atan2(b.Y - a.Y, b.X - a.X);
            double fromLevel = Math.Abs(Wrap(angle * 2.0) / 2.0);
            if (fromLevel < level)
            {
                double y = (a.Y + b.Y) / 2.0;
                corners[i] = new BoardPoint(a.X, y);
                corners[(i + 1) % 3] = new BoardPoint(b.X, y);
            }
            else if (Math.Abs(fromLevel - Math.PI / 2.0) < level)
            {
                double x = (a.X + b.X) / 2.0;
                corners[i] = new BoardPoint(x, a.Y);
                corners[(i + 1) % 3] = new BoardPoint(x, b.Y);
            }
        }
        return new CursorTrailDrawCleanShape(CursorTrailDrawShape.Triangle, corners, default, 0.0, 0.0, 0.0, clockwise);
    }

    private static CursorTrailDrawCleanShape Quadrilateral(List<BoardPoint> corners, BoardPoint[] loop, bool clockwise)
    {
        bool square = true;
        for (int i = 0; i < 4 && square; i++)
        {
            BoardPoint prev = corners[(i + 3) % 4];
            BoardPoint here = corners[i];
            BoardPoint next = corners[(i + 1) % 4];
            double a = Math.Atan2(prev.Y - here.Y, prev.X - here.X);
            double b = Math.Atan2(next.Y - here.Y, next.X - here.X);
            double interior = Math.Abs(Wrap(b - a)) * 180.0 / Math.PI;
            square = Math.Abs(interior - 90.0) < 20.0;
        }
        if (!square)
        {
            return new CursorTrailDrawCleanShape(CursorTrailDrawShape.Quad, corners, default, 0.0, 0.0, 0.0, clockwise);
        }
        double theta = MinimumBoxAngle(loop);
        if (Math.Abs(theta) < LevelDegrees * Math.PI / 180.0)
        {
            theta = 0.0;
        }
        double cos = Math.Cos(theta);
        double sin = Math.Sin(theta);
        double minU = double.MaxValue, maxU = double.MinValue, minV = double.MaxValue, maxV = double.MinValue;
        for (int i = 0; i < loop.Length - 1; i++)
        {
            BoardPoint p = loop[i];
            double u = p.X * cos + p.Y * sin;
            double v = -p.X * sin + p.Y * cos;
            minU = Math.Min(minU, u);
            maxU = Math.Max(maxU, u);
            minV = Math.Min(minV, v);
            maxV = Math.Max(maxV, v);
        }
        double mu = (minU + maxU) / 2.0;
        double mv = (minV + maxV) / 2.0;
        double cx = mu * cos - mv * sin;
        double cy = mu * sin + mv * cos;
        double halfW = (maxU - minU) / 2.0;
        double halfH = (maxV - minV) / 2.0;
        var shape = CursorTrailDrawShape.Rectangle;
        if (Math.Max(halfW, halfH) / Math.Max(1e-9, Math.Min(halfW, halfH)) <= SquareAspect)
        {
            halfW = halfH = (halfW + halfH) / 2.0;
            shape = CursorTrailDrawShape.Square;
        }
        var clean = new List<BoardPoint>(4);
        for (int i = 0; i < corners.Count; i++)
        {
            BoardPoint p = corners[i];
            double u = (p.X - cx) * cos + (p.Y - cy) * sin >= 0.0 ? halfW : -halfW;
            double v = -(p.X - cx) * sin + (p.Y - cy) * cos >= 0.0 ? halfH : -halfH;
            clean.Add(new BoardPoint(cx + u * cos - v * sin, cy + u * sin + v * cos));
        }
        return new CursorTrailDrawCleanShape(shape, clean, new BoardPoint(cx, cy), halfW, halfH, theta, clockwise);
    }

    private static double MinimumBoxAngle(BoardPoint[] loop)
    {
        double best = 0.0;
        double bestArea = double.MaxValue;
        for (int step = -180; step < 180; step++)
        {
            double a = step * Math.PI / 720.0;
            double cos = Math.Cos(a);
            double sin = Math.Sin(a);
            double minU = double.MaxValue, maxU = double.MinValue, minV = double.MaxValue, maxV = double.MinValue;
            for (int i = 0; i < loop.Length - 1; i++)
            {
                double u = loop[i].X * cos + loop[i].Y * sin;
                double v = -loop[i].X * sin + loop[i].Y * cos;
                minU = Math.Min(minU, u);
                maxU = Math.Max(maxU, u);
                minV = Math.Min(minV, v);
                maxV = Math.Max(maxV, v);
            }
            double area = (maxU - minU) * (maxV - minV);
            if (area < bestArea - 1e-9)
            {
                bestArea = area;
                best = a;
            }
        }
        return best;
    }

    private static CursorTrailDrawCleanShape? Oval(BoardPoint[] loop, bool clockwise)
    {
        var (center, rx, ry, angle) = FitOval(loop, level: true);
        if (rx <= 0.0 || ry <= 0.0)
        {
            return null;
        }
        int n = loop.Length - 1;
        double cos = Math.Cos(angle);
        double sin = Math.Sin(angle);
        double error = 0.0;
        for (int i = 0; i < n; i++)
        {
            double dx = loop[i].X - center.X;
            double dy = loop[i].Y - center.Y;
            double u = (dx * cos + dy * sin) / rx;
            double v = (-dx * sin + dy * cos) / ry;
            double r = Math.Sqrt(u * u + v * v) - 1.0;
            error += r * r;
        }
        if (Math.Sqrt(error / n) > 0.14)
        {
            return null;
        }
        if (Math.Max(rx, ry) / Math.Min(rx, ry) <= CircleAspect)
        {
            double r = (rx + ry) / 2.0;
            return new CursorTrailDrawCleanShape(CursorTrailDrawShape.Circle, Array.Empty<BoardPoint>(), center, r, r, 0.0, clockwise);
        }
        return new CursorTrailDrawCleanShape(CursorTrailDrawShape.Ellipse, Array.Empty<BoardPoint>(), center, rx, ry, angle, clockwise);
    }

    private static (BoardPoint Center, double RadiusX, double RadiusY, double Angle) FitOval(BoardPoint[] loop, bool level)
    {
        int n = loop.Length - 1;
        double cx = 0.0, cy = 0.0;
        for (int i = 0; i < n; i++)
        {
            cx += loop[i].X;
            cy += loop[i].Y;
        }
        cx /= n;
        cy /= n;
        double xx = 0.0, yy = 0.0, xy = 0.0;
        for (int i = 0; i < n; i++)
        {
            double dx = loop[i].X - cx;
            double dy = loop[i].Y - cy;
            xx += dx * dx;
            yy += dy * dy;
            xy += dx * dy;
        }
        double angle = 0.5 * Math.Atan2(2.0 * xy, xx - yy);
        double levelAngle = LevelDegrees * Math.PI / 180.0;
        if (level && (Math.Abs(Wrap(angle * 2.0) / 2.0) < levelAngle || Math.Abs(Math.Abs(Wrap(angle * 2.0) / 2.0) - Math.PI / 2.0) < levelAngle))
        {
            angle = 0.0;
        }
        double cos = Math.Cos(angle);
        double sin = Math.Sin(angle);
        double minU = double.MaxValue, maxU = double.MinValue, minV = double.MaxValue, maxV = double.MinValue;
        for (int i = 0; i < n; i++)
        {
            double dx = loop[i].X - cx;
            double dy = loop[i].Y - cy;
            double u = dx * cos + dy * sin;
            double v = -dx * sin + dy * cos;
            minU = Math.Min(minU, u);
            maxU = Math.Max(maxU, u);
            minV = Math.Min(minV, v);
            maxV = Math.Max(maxV, v);
        }
        double rx = (maxU - minU) / 2.0;
        double ry = (maxV - minV) / 2.0;
        var center = new BoardPoint(
            cx + (minU + maxU) / 2.0 * cos - (minV + maxV) / 2.0 * sin,
            cy + (minU + maxU) / 2.0 * sin + (minV + maxV) / 2.0 * cos);
        return (center, rx, ry, angle);
    }

    private static double SegmentDistance(BoardPoint p, BoardPoint a, BoardPoint b)
    {
        double abx = b.X - a.X;
        double aby = b.Y - a.Y;
        double lengthSquared = abx * abx + aby * aby;
        double t = lengthSquared <= 0.0 ? 0.0 : Math.Clamp(((p.X - a.X) * abx + (p.Y - a.Y) * aby) / lengthSquared, 0.0, 1.0);
        double x = a.X + abx * t - p.X;
        double y = a.Y + aby * t - p.Y;
        return Math.Sqrt(x * x + y * y);
    }

    private static double Wrap(double angle)
    {
        while (angle > Math.PI)
        {
            angle -= Math.PI * 2.0;
        }
        while (angle < -Math.PI)
        {
            angle += Math.PI * 2.0;
        }
        return angle;
    }
}
