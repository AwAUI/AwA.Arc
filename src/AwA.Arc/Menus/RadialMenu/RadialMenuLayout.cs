using System;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc;

/// <summary>
/// One item's angular share of the ring: from <see cref="Start"/> clockwise by <see cref="Sweep"/>
/// (degrees clockwise from 12 o'clock).
/// </summary>
internal readonly record struct RadialMenuSlot(double Start, double Sweep)
{
    public double End => Start + Sweep;

    public double Mid => Start + Sweep * 0.5;
}

/// <summary>
/// Pure geometry engine for <see cref="RadialMenu"/> (1:1 port of TKCode.Arc <c>RadialMenuLayout.cs</c>):
/// equal sweep division, polar hit-testing with forgiving sector end-tolerance, rounded annular wedges with
/// constant-width parallel gaps, content box sizing, and edge-avoidance viewport shift.
/// Angles are measured in degrees clockwise from 12 o'clock; screen y grows downward.
/// </summary>
internal static class RadialMenuLayout
{
    private const double Epsilon = 1e-6;
    private const double DegToRad = Math.PI / 180.0;
    private const double RadToDeg = 180.0 / Math.PI;

    /// <summary>Default design tokens matching TKCode.Arc <c>RadialMenuToken</c> &amp; <c>RadialMenuItemToken</c>.</summary>
    public const double DefaultInnerRadius = 44.0;
    public const double DefaultOuterRadius = 124.0;
    public const double DefaultSectorGap = 4.0;
    public const double DefaultPlatePadding = 6.0;
    public const double DefaultViewportMargin = 8.0;
    public const double DefaultCenterLabelPadding = 10.0;
    public const double DefaultSectorCornerRadius = 10.0;
    public const double DefaultPlateCornerRadius = 16.0;
    public const double DefaultIconSize = 20.0;
    public const double DefaultContentSpacing = 3.0;
    public const double DefaultContentPadding = 6.0;
    public const double DefaultDisabledOpacity = 0.4;
    public const double DefaultSwatchDiameter = 26.0;

    /// <summary>Enter/exit motion constants matching TKCode.Arc <c>RadialMenu.Popup.cs</c> and <c>RadialMenuItemTheme.axaml</c>.</summary>
    public const double EnterScale = 0.86;
    public const double ExitScale = 0.94;
    public const double HighlightScale = 1.04;
    public const double GestureSlop = 8.0;
    public const double HoldSlop = 8.0;
    public const double HoldDelayMs = 400.0;

    /// <summary>The sweep, limited to [1, 360] (NaN -> 360).</summary>
    public static double ClampSweep(double sweep) => double.IsNaN(sweep) ? 360.0 : Math.Clamp(sweep, 1.0, 360.0);

    public static bool IsFullCircle(double sweep) => ClampSweep(sweep) >= 360.0 - Epsilon;

    /// <summary>
    /// Where the first slot begins. In a full circle the first item is centred on <paramref name="startAngle"/>;
    /// in a sector its leading edge sits on <paramref name="startAngle"/>.
    /// </summary>
    public static double FirstEdge(int count, double startAngle, double sweep)
    {
        sweep = ClampSweep(sweep);
        if (count <= 0)
        {
            return startAngle;
        }
        return IsFullCircle(sweep) ? startAngle - sweep / count * 0.5 : startAngle;
    }

    /// <summary>The slot of item <paramref name="index"/> among <paramref name="count"/> visible items.</summary>
    public static RadialMenuSlot Slot(int index, int count, double startAngle, double sweep)
    {
        sweep = ClampSweep(sweep);
        double step = sweep / Math.Max(count, 1);
        return new RadialMenuSlot(FirstEdge(count, startAngle, sweep) + index * step, step);
    }

    /// <summary>Normalizes an angle in degrees to [0, 360).</summary>
    public static double Normalize(double degrees)
    {
        double value = degrees % 360.0;
        return value < 0.0 ? value + 360.0 : value;
    }

    /// <summary>Direction of <paramref name="point"/> seen from <paramref name="center"/>, in degrees clockwise from 12 o'clock.</summary>
    public static double AngleOf(Point center, Point point)
    {
        double dx = point.X - center.X;
        double dy = point.Y - center.Y;
        return Normalize(Math.Atan2(dx, -dy) * RadToDeg);
    }

    public static double Distance(Point a, Point b)
    {
        double dx = b.X - a.X;
        double dy = b.Y - a.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    /// <summary>The unit vector pointing at <paramref name="degrees"/> clockwise from 12 o'clock (y downward).</summary>
    public static (double X, double Y) Direction(double degrees)
    {
        double radians = degrees * DegToRad;
        return (Math.Sin(radians), -Math.Cos(radians));
    }

    /// <summary>
    /// The visible item an angle points at, or -1. Inside the sweep every angle belongs to a slot
    /// (the gaps are split between neighbours). Outside a sector's sweep, <paramref name="tolerance"/>
    /// degrees past either end still count for the end item; anything further returns -1.
    /// </summary>
    public static int IndexAt(double angle, int count, double startAngle, double sweep, double tolerance = 0.0)
    {
        if (count <= 0)
        {
            return -1;
        }
        sweep = ClampSweep(sweep);
        double first = FirstEdge(count, startAngle, sweep);
        double relative = Normalize(angle - first);
        double step = sweep / count;
        if (IsFullCircle(sweep))
        {
            return Math.Min(count - 1, (int)(relative / step));
        }
        if (relative < sweep)
        {
            return Math.Min(count - 1, (int)(relative / step));
        }
        double pastEnd = relative - sweep;
        double beforeStart = 360.0 - relative;
        if (pastEnd <= beforeStart)
        {
            return pastEnd <= tolerance ? count - 1 : -1;
        }
        return beforeStart <= tolerance ? 0 : -1;
    }

    /// <summary>Whether <paramref name="angle"/> lies in the sweep (widened by <paramref name="margin"/> degrees on both ends).</summary>
    public static bool InSweep(double angle, double startAngle, double sweep, double margin)
    {
        sweep = ClampSweep(sweep);
        if (IsFullCircle(sweep))
        {
            return true;
        }
        double relative = Normalize(angle - startAngle + margin);
        return relative <= sweep + 2.0 * margin;
    }

    /// <summary>The point at the middle of a slot's band, where its content is centred.</summary>
    public static Point LabelPoint(Point center, RadialMenuSlot slot, double inner, double outer)
    {
        var (dx, dy) = Direction(slot.Mid);
        double midR = (inner + outer) * 0.5;
        return new Point((float)(center.X + dx * midR), (float)(center.Y + dy * midR));
    }

    /// <summary>
    /// The box the content of a slot can use (1:1 port of TKCode.Arc <c>RadialMenuLayout.ContentBox</c>).
    /// Across top/bottom sectors uses mid-radius chord; across left/right sectors uses band depth;
    /// intermediate sectors blend weighted by sin²(mid).
    /// </summary>
    public static Size ContentBox(RadialMenuSlot slot, double inner, double outer, double gap, double padding, bool wholeRing = false)
    {
        double mid = (inner + outer) * 0.5;
        double depth = Math.Max(0.0, outer - inner - 2.0 * padding);
        if (wholeRing || slot.Sweep >= 360.0 - Epsilon)
        {
            return new Size((float)Math.Max(0.0, 2.0 * inner - 2.0 * padding), (float)depth);
        }
        double half = Math.Min(slot.Sweep, 180.0) * 0.5 * DegToRad;
        double chord = slot.Sweep >= 180.0 ? 2.0 * mid : 2.0 * mid * Math.Sin(half);
        chord = Math.Max(0.0, chord - gap - 2.0 * padding);
        double across = Math.Sin(slot.Mid * DegToRad);
        double weight = across * across;
        double width = chord + (Math.Max(depth, chord) - chord) * weight;
        return new Size((float)width, (float)depth);
    }

    /// <summary>
    /// Builds the exact rounded annular wedge <see cref="VectorPath"/> for one sector (or the sector plate band
    /// when <paramref name="sideOffset"/> is negative) around <paramref name="center"/>.
    /// Exact 1:1 port of TKCode.Arc <c>RadialMenuLayout.Sector</c>.
    /// </summary>
    public static VectorPath BuildSectorPath(
        Point center,
        double inner,
        double outer,
        RadialMenuSlot slot,
        double sideOffset,
        double corner,
        bool wholeRing = false)
    {
        var pb = new PathBuilder();
        inner = Math.Max(0.0, inner);
        outer = Math.Max(inner + 1.0, outer);

        if (wholeRing || slot.Sweep >= 360.0 - Epsilon)
        {
            pb.FillRule = FillRule.EvenOdd;
            pb.AddCircle(center, (float)outer);
            if (inner > 0.0)
            {
                pb.AddCircle(center, (float)inner);
            }
            return pb.ToPath();
        }

        double d = sideOffset;
        double t1 = slot.Start * DegToRad;
        double t2 = slot.End * DegToRad;
        var u1 = new Vec2(Math.Sin(t1), -Math.Cos(t1));
        var n1 = new Vec2(Math.Cos(t1), Math.Sin(t1));
        var u2 = new Vec2(Math.Sin(t2), -Math.Cos(t2));
        var n2 = new Vec2(Math.Cos(t2), Math.Sin(t2));

        // Sides only reach the band when outer radius clears the offset.
        if (outer <= Math.Abs(d) + 0.5)
        {
            return pb.ToPath();
        }

        double outerCorner = OuterCorner(outer, d, slot.Sweep, Math.Max(0.0, corner));
        double innerSpan = inner > Math.Abs(d) ? slot.Sweep * DegToRad - 2.0 * Math.Asin(d / inner) : -1.0;
        double innerCorner = innerSpan > 0.0 ? InnerCorner(inner, outer, d, slot.Sweep, Math.Max(0.0, corner), outerCorner) : 0.0;

        var o1 = CornerPoints(u1, n1, d, outer, outerCorner, isOuter: true, side: 1);
        var o2 = CornerPoints(u2, n2, d, outer, outerCorner, isOuter: true, side: 2);

        pb.MoveTo(At(center, o1.Line));
        if (outerCorner > 0.0)
        {
            AddFilletArc(pb, At(center, o1.Center), outerCorner, o1.Line - o1.Center, o1.Circle - o1.Center);
        }

        double outerSpanRad = SpanDegrees(o1.Circle, o2.Circle) * DegToRad;
        double oStartAngle = Math.Atan2(o1.Circle.Y, o1.Circle.X);
        pb.AddArc(center, (float)outer, (float)outer, (float)oStartAngle, (float)outerSpanRad, connect: true);

        if (outerCorner > 0.0)
        {
            AddFilletArc(pb, At(center, o2.Center), outerCorner, o2.Circle - o2.Center, o2.Line - o2.Center);
        }

        if (innerSpan > 0.0)
        {
            var i2 = CornerPoints(u2, n2, d, inner, innerCorner, isOuter: false, side: 2);
            var i1 = CornerPoints(u1, n1, d, inner, innerCorner, isOuter: false, side: 1);

            pb.LineTo(At(center, i2.Line));
            if (innerCorner > 0.0)
            {
                AddFilletArc(pb, At(center, i2.Center), innerCorner, i2.Line - i2.Center, i2.Circle - i2.Center);
            }

            double innerSpanRad = SpanDegrees(i1.Circle, i2.Circle) * DegToRad;
            double iStartAngle = Math.Atan2(i2.Circle.Y, i2.Circle.X);
            pb.AddArc(center, (float)inner, (float)inner, (float)iStartAngle, (float)(-innerSpanRad), connect: true);

            if (innerCorner > 0.0)
            {
                AddFilletArc(pb, At(center, i1.Center), innerCorner, i1.Circle - i1.Center, i1.Line - i1.Center);
            }
        }
        else
        {
            // Slot is too narrow for the gap at the inner radius: sides meet in a point on the bisector.
            double half = slot.Sweep * 0.5 * DegToRad;
            var (dx, dy) = Direction(slot.Mid);
            double apexDist = d / Math.Max(Math.Sin(half), Epsilon);
            pb.LineTo(new Point((float)(center.X + dx * apexDist), (float)(center.Y + dy * apexDist)));
        }

        pb.Close();
        return pb.ToPath();
    }

    /// <summary>
    /// The extent of the ring around its centre, for edge avoidance: the plate of a full circle,
    /// or the plate of a sector's band plus the centre disc.
    /// </summary>
    public static Rect Extent(double inner, double outer, double plate, double startAngle, double sweep)
    {
        double radius = outer + plate;
        if (IsFullCircle(sweep))
        {
            return new Rect((float)(-radius), (float)(-radius), (float)(2.0 * radius), (float)(2.0 * radius));
        }

        sweep = ClampSweep(sweep);
        double disc = Math.Max(0.0, inner);
        double left = -disc;
        double top = -disc;
        double right = disc;
        double bottom = disc;

        void Include(double x, double y)
        {
            if (x < left) left = x;
            if (y < top) top = y;
            if (x > right) right = x;
            if (y > bottom) bottom = y;
        }

        double bandInner = Math.Max(0.0, inner - plate);
        double end = startAngle + sweep;
        double startRad = startAngle * DegToRad;
        double endRad = end * DegToRad;
        double snx = Math.Cos(startRad), sny = Math.Sin(startRad);
        double enx = Math.Cos(endRad), eny = Math.Sin(endRad);
        var (sdx, sdy) = Direction(startAngle);
        var (edx, edy) = Direction(end);

        Include(sdx * radius - snx * plate, sdy * radius - sny * plate);
        Include(sdx * bandInner - snx * plate, sdy * bandInner - sny * plate);
        Include(edx * radius + enx * plate, edy * radius + eny * plate);
        Include(edx * bandInner + enx * plate, edy * bandInner + eny * plate);

        for (int cardinal = 0; cardinal < 360; cardinal += 90)
        {
            if (Normalize(cardinal - startAngle) <= sweep)
            {
                var (cdx, cdy) = Direction(cardinal);
                Include(cdx * radius, cdy * radius);
            }
        }

        return new Rect((float)left, (float)top, (float)(right - left), (float)(bottom - top));
    }

    /// <summary>
    /// The offset that moves <paramref name="extent"/> (centred on <paramref name="center"/>) inside
    /// <paramref name="bounds"/>; when it cannot fit on an axis, it centres on that axis.
    /// </summary>
    public static Vector2 Shift(Point center, Rect extent, Rect bounds)
    {
        double boxLeft = extent.Left + center.X;
        double boxRight = extent.Right + center.X;
        double boxTop = extent.Top + center.Y;
        double boxBottom = extent.Bottom + center.Y;
        return new Vector2(
            (float)ShiftAxis(boxLeft, boxRight, bounds.Left, bounds.Right),
            (float)ShiftAxis(boxTop, boxBottom, bounds.Top, bounds.Bottom));
    }

    private static double ShiftAxis(double start, double end, double min, double max)
    {
        if (end - start > max - min)
        {
            return (min + max) * 0.5 - (start + end) * 0.5;
        }
        if (start < min)
        {
            return min - start;
        }
        if (end > max)
        {
            return max - end;
        }
        return 0.0;
    }

    private readonly record struct Vec2(double X, double Y)
    {
        public double Length => Math.Sqrt(X * X + Y * Y);
        public static Vec2 operator +(Vec2 a, Vec2 b) => new(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator -(Vec2 a) => new(-a.X, -a.Y);
        public static Vec2 operator *(Vec2 a, double s) => new(a.X * s, a.Y * s);
    }

    private readonly record struct CornerResult(Vec2 Line, Vec2 Circle, Vec2 Center);

    private static Point At(Point origin, Vec2 offset)
        => new((float)(origin.X + offset.X), (float)(origin.Y + offset.Y));

    private static void AddFilletArc(PathBuilder pb, Point filletCenter, double radius, Vec2 fromRel, Vec2 toRel)
    {
        double a0 = Math.Atan2(fromRel.Y, fromRel.X);
        double a1 = Math.Atan2(toRel.Y, toRel.X);
        double sweep = a1 - a0;
        while (sweep <= 0.0) sweep += Math.PI * 2.0;
        if (sweep > Math.PI * 2.0 - 1e-5)
        {
            return;
        }
        pb.AddArc(filletCenter, (float)radius, (float)radius, (float)a0, (float)sweep, connect: true);
    }

    private static CornerResult CornerPoints(Vec2 u, Vec2 n, double d, double radius, double rc, bool isOuter, int side)
    {
        var normal = side == 1 ? n : -n;
        if (rc <= 0.0)
        {
            double along = Math.Sqrt(Math.Max(0.0, radius * radius - d * d));
            var point = u * along + normal * d;
            return new CornerResult(point, point, point);
        }
        double centerRadius = isOuter ? radius - rc : radius + rc;
        double a = Math.Sqrt(Math.Max(0.0, centerRadius * centerRadius - (d + rc) * (d + rc)));
        var filletCenter = u * a + normal * (d + rc);
        var line = u * a + normal * d;
        var circle = filletCenter * (radius / centerRadius);
        return new CornerResult(line, circle, filletCenter);
    }

    private static double SpanDegrees(Vec2 from, Vec2 to)
    {
        double a = Math.Atan2(from.X, -from.Y) * RadToDeg;
        double b = Math.Atan2(to.X, -to.Y) * RadToDeg;
        return Normalize(b - a);
    }

    private static double OuterCorner(double outer, double d, double sweep, double corner)
    {
        for (double rc = corner; rc > 0.25; rc *= 0.7)
        {
            if (outer - rc <= d + rc)
            {
                continue;
            }
            var c1 = CornerPointsFor(1, outer, d, rc, true).Circle;
            var c2 = CornerPointsFor(2, outer, d, rc, true, sweep).Circle;
            if (FrameAngle(c1) < FrameAngle(c2) && FrameAngle(c2) <= sweep)
            {
                return rc;
            }
        }
        return 0.0;
    }

    private static double InnerCorner(double inner, double outer, double d, double sweep, double corner, double outerCorner)
    {
        double maxByBand = (outer - inner) * 0.5 - 0.5;
        for (double rc = Math.Min(corner, maxByBand); rc > 0.25; rc *= 0.7)
        {
            if (inner + rc <= d + rc)
            {
                continue;
            }
            var r1 = CornerPointsFor(1, inner, d, rc, false);
            var r2 = CornerPointsFor(2, inner, d, rc, false, sweep);
            if (FrameAngle(r1.Circle) >= FrameAngle(r2.Circle) || FrameAngle(r2.Circle) > sweep)
            {
                continue;
            }
            var o1 = CornerPointsFor(1, outer, d, outerCorner, true);
            if (r1.Line.Length > o1.Line.Length)
            {
                continue;
            }
            return rc;
        }
        return 0.0;
    }

    private static double FrameAngle(Vec2 v) => Normalize(Math.Atan2(v.X, -v.Y) * RadToDeg);

    private static CornerResult CornerPointsFor(int side, double radius, double d, double rc, bool isOuter, double sweep = 0.0)
    {
        double t = side == 1 ? 0.0 : sweep * DegToRad;
        var u = new Vec2(Math.Sin(t), -Math.Cos(t));
        var n = new Vec2(Math.Cos(t), Math.Sin(t));
        return CornerPoints(u, n, d, radius, rc, isOuter, side);
    }
}
