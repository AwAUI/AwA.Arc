using System;
using System.Collections.Generic;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Paper geometry for a <see cref="TicketTear"/> at a given layout size (1:1 port of official Arc
/// <c>TicketTearGeometry</c>). The stub lies over the right end of the body, and the perforation runs
/// down <see cref="Inset"/> pixels inside the stub's left edge, from the top notch to the bottom notch,
/// with evenly spread circular holes. The body reaches the torn line so it shows along the left half of
/// each hole and remains with jagged fibers once the stub is torn off. Every torn edge goes strictly
/// downward so any prefix up to <c>hinge</c> can be sliced cleanly.
/// </summary>
internal sealed class TicketTearGeometry
{
    public const double DefaultMinHeight = 148.0;
    public const double DefaultStubWidth = 104.0;
    public const double DefaultCornerRadius = 0.0;
    public const double DefaultNotchRadius = 8.0;
    public const double DefaultHoleRadius = 2.0;
    public const double DefaultHolePitch = 10.0;
    public const double DefaultPerforationInset = 4.5;

    private const double SampleStep = 2.0;
    private const int ArcSegments = 8;
    private const int HoleSegments = 12;
    private const double CoarseWander = 2.0;
    private const double FineWander = 0.9;

    private readonly List<DPoint> _tornBody = [];
    private readonly List<DPoint> _tornStub = [];
    private readonly List<DPoint> _fiberBody = [];
    private readonly List<DPoint> _fiberStub = [];
    private readonly List<DPoint> _stubRight = [];
    private readonly double _notchReach;
    private readonly double _notchAngle;

    internal readonly record struct DPoint(double X, double Y);

    public TicketTearGeometry(
        double bodyWidth,
        double stubWidth,
        double height,
        double corner,
        double notch,
        double inset,
        double holeRadius,
        double holePitch)
    {
        BodyWidth = Math.Max(1.0, bodyWidth);
        StubWidth = Math.Max(1.0, stubWidth);
        Height = Math.Max(1.0, height);
        Notch = Math.Min(Math.Max(0.5, notch), Math.Min(Height / 4.0, StubWidth / 2.0));
        // The notch has to reach past the stub's left edge so both arcs always meet x = 0.
        Inset = Math.Clamp(inset, 0.0, Math.Max(0.0, Notch - 0.25));
        Corner = Math.Clamp(corner, 0.0, Math.Min(Height / 2.0, Math.Max(0.0, StubWidth - Inset - Notch)));

        // Where a notch's arc meets the stub's left edge.
        _notchAngle = Math.Acos(Inset / Notch);
        _notchReach = Notch * Math.Sin(_notchAngle);

        double span = Height - 2.0 * Notch;
        int count = Math.Max(0, (int)Math.Floor(span / Math.Max(1.0, holePitch)) - 1);
        double spacing = span / (count + 1);
        HoleRadius = Math.Min(holeRadius, spacing * 0.35);
        double[] holes = new double[count];
        for (int i = 0; i < count; i++)
        {
            holes[i] = Notch + spacing * (i + 1);
        }
        Holes = holes;

        BuildEdges();
        BuildStubRight();
    }

    public double BodyWidth { get; }

    public double StubWidth { get; }

    public double Height { get; }

    public double Corner { get; }

    public double Notch { get; }

    /// <summary>How far inside the stub's left edge the perforation runs.</summary>
    public double Inset { get; }

    public double HoleRadius { get; }

    /// <summary>Distance from top/bottom edge where the notch arc meets the stub's left edge.</summary>
    public double NotchReach => _notchReach;

    /// <summary>Y-coordinate of each perforation hole's center from the top of the ticket.</summary>
    public IReadOnlyList<double> Holes { get; }

    public bool Matches(
        double bodyWidth,
        double stubWidth,
        double height,
        double corner,
        double notch,
        double inset,
        double holeRadius,
        double holePitch,
        double rawHoleRadius,
        double rawHolePitch,
        double rawCorner,
        double rawNotch,
        double rawInset)
    {
        return Math.Abs(BodyWidth - Math.Max(1.0, bodyWidth)) < 0.25
            && Math.Abs(StubWidth - Math.Max(1.0, stubWidth)) < 0.25
            && Math.Abs(Height - Math.Max(1.0, height)) < 0.25
            && Math.Abs(rawCorner - corner) < 0.01
            && Math.Abs(rawNotch - notch) < 0.01
            && Math.Abs(rawInset - inset) < 0.01
            && Math.Abs(rawHoleRadius - holeRadius) < 0.01
            && Math.Abs(rawHolePitch - holePitch) < 0.01;
    }

    /// <summary>
    /// The height the flap bends at for a tear that has reached <paramref name="front"/>: never cuts through a hole,
    /// so what stays attached to the ticket always contains only whole holes.
    /// </summary>
    public double SnapHinge(double front)
    {
        for (int i = 0; i < Holes.Count; i++)
        {
            double hole = Holes[i];
            if (front > hole - HoleRadius && front < hole + HoleRadius)
            {
                return hole - HoleRadius;
            }
        }
        return front;
    }

    private void BuildEdges()
    {
        double gapStart = Notch;
        for (int i = 0; i <= Holes.Count; i++)
        {
            double gapEnd = i < Holes.Count ? Holes[i] - HoleRadius : Height - Notch;
            AppendGap(i, gapStart, gapEnd);
            if (i < Holes.Count)
            {
                AppendHole(Holes[i]);
                gapStart = Holes[i] + HoleRadius;
            }
        }
    }

    private void AppendGap(int gap, double from, double to)
    {
        double length = to - from;
        int samples = Math.Max(1, (int)Math.Ceiling(length / SampleStep));
        // Short gaps wander less so the line never encroaches on an adjacent hole.
        double scale = Math.Min(1.0, length / 8.0);
        double coarse = Hash(gap * 7 + 1) * CoarseWander * scale;
        int bends = Hash(gap * 11 + 3) > 0.0 ? 1 : 2;

        for (int k = 0; k <= samples; k++)
        {
            double u = (double)k / samples;
            double window = Math.Sin(Math.PI * u);
            double x = window * (coarse * Math.Sin(Math.PI * u * bends) + Hash(gap * 97 + k) * FineWander * scale);
            var point = new DPoint(x, from + length * u);
            _tornBody.Add(point);
            _tornStub.Add(point);
            _fiberBody.Add(point);
            _fiberStub.Add(point);

            // Loose paper fibers stand just past the torn edge on both pieces.
            if (k < samples && length / samples > 1.0)
            {
                AddFiber(_fiberBody, point, 1.0, gap * 131 + k);
                AddFiber(_fiberStub, point, -1.0, gap * 173 + k);
            }
        }
    }

    private static void AddFiber(List<DPoint> edge, DPoint at, double outward, int seed)
    {
        double chance = Hash(seed);
        if (chance < -0.35)
        {
            return;
        }
        double length = 1.2 + (chance + 0.35) * 2.6;
        double drift = Hash(seed + 5) * 0.25;
        edge.Add(new DPoint(at.X + outward * length, at.Y + 0.3 + drift));
        edge.Add(new DPoint(at.X, at.Y + 0.75));
    }

    private void AppendHole(double centre)
    {
        for (int i = 0; i <= ArcSegments; i++)
        {
            double angle = Math.PI * i / ArcSegments - Math.PI / 2.0;
            double dx = HoleRadius * Math.Cos(angle);
            double y = centre + HoleRadius * Math.Sin(angle);
            var body = new DPoint(-dx, y);
            var stub = new DPoint(dx, y);
            _tornBody.Add(body);
            _fiberBody.Add(body);
            _tornStub.Add(stub);
            _fiberStub.Add(stub);
        }
    }

    private void BuildStubRight()
    {
        double x = StubWidth - Corner;
        AppendArc(_stubRight, x, Corner, Corner, -Math.PI / 2.0, 0.0);
        // The straight part is sampled too so the curved flap bends it smoothly.
        double straight = Height - 2.0 * Corner;
        int samples = (int)Math.Ceiling(straight / (SampleStep * 3.0));
        for (int i = 1; i < samples; i++)
        {
            _stubRight.Add(new DPoint(StubWidth, Corner + straight * i / samples));
        }
        AppendArc(_stubRight, x, Height - Corner, Corner, 0.0, Math.PI / 2.0);
    }

    /// <summary>Body paper polygon in ticket-root coordinates (reaches <c>BodyWidth + Inset</c>).</summary>
    public void BuildBody(List<DPoint> into, bool fibers)
    {
        into.Clear();
        double line = BodyWidth + Inset;
        AppendArc(into, Corner, Corner, Corner, Math.PI, Math.PI * 1.5);
        AppendArc(into, line, 0.0, Notch, Math.PI, Math.PI / 2.0);
        List<DPoint> edge = fibers ? _fiberBody : _tornBody;
        for (int i = 0; i < edge.Count; i++)
        {
            into.Add(new DPoint(edge[i].X + line, edge[i].Y));
        }
        AppendArc(into, line, Height, Notch, Math.PI * 1.5, Math.PI);
        AppendArc(into, Corner, Height - Corner, Corner, Math.PI / 2.0, Math.PI);
    }

    /// <summary>Whole stub polygon in stub-local coordinates: torn above <paramref name="front"/>, intact below.</summary>
    public void BuildStub(List<DPoint> into, double front, bool fibers)
    {
        into.Clear();
        into.AddRange(_stubRight);
        if (front >= Height)
        {
            AppendArc(into, Inset, Height, Notch, 0.0, -Math.PI / 2.0);
            AppendTornReversed(into, fibers, double.PositiveInfinity);
        }
        else
        {
            AppendArc(into, Inset, Height, Notch, 0.0, -Math.PI + _notchAngle);
            if (front > Notch)
            {
                into.Add(new DPoint(0.0, front));
                AppendTornReversed(into, fibers, front);
            }
            else
            {
                AppendArc(into, Inset, 0.0, Notch, Math.PI - _notchAngle, 0.0);
                return;
            }
        }
        AppendArc(into, Inset, 0.0, Notch, Math.PI / 2.0, 0.0);
    }

    /// <summary>Attached portion of the stub in stub-local coordinates: everything below a straight hinge.</summary>
    public void BuildAttachedStub(List<DPoint> into, double hinge)
    {
        into.Clear();
        into.Add(new DPoint(0.0, hinge));
        into.Add(new DPoint(StubRightAt(hinge), hinge));
        for (int i = 0; i < _stubRight.Count; i++)
        {
            if (_stubRight[i].Y > hinge)
            {
                into.Add(_stubRight[i]);
            }
        }
        AppendArc(into, Inset, Height, Notch, 0.0, -Math.PI + _notchAngle);
    }

    /// <summary>Torn portion of the stub in stub-local coordinates: everything above <paramref name="hinge"/>, or the whole stub once free.</summary>
    public void BuildFlap(List<DPoint> into, double hinge, bool fibers)
    {
        if (hinge >= Height)
        {
            BuildStub(into, Height, fibers);
            return;
        }
        into.Clear();
        into.Add(new DPoint(StubRightAt(hinge), hinge));
        for (int i = _stubRight.Count - 1; i >= 0; i--)
        {
            if (_stubRight[i].Y < hinge)
            {
                into.Add(_stubRight[i]);
            }
        }
        AppendArc(into, Inset, 0.0, Notch, 0.0, Math.PI / 2.0);
        List<DPoint> edge = fibers ? _fiberStub : _tornStub;
        for (int i = 0; i < edge.Count; i++)
        {
            if (edge[i].Y < hinge)
            {
                into.Add(new DPoint(edge[i].X + Inset, edge[i].Y));
            }
        }
        into.Add(new DPoint(into[^1].X, hinge));
    }

    private void AppendTornReversed(List<DPoint> into, bool fibers, double below)
    {
        List<DPoint> edge = fibers ? _fiberStub : _tornStub;
        for (int i = edge.Count - 1; i >= 0; i--)
        {
            if (edge[i].Y < below)
            {
                into.Add(new DPoint(edge[i].X + Inset, edge[i].Y));
            }
        }
    }

    private double StubRightAt(double y)
    {
        double fromTop = y < Corner ? Corner - y : y > Height - Corner ? y - (Height - Corner) : 0.0;
        return StubWidth - Corner + Math.Sqrt(Math.Max(0.0, Corner * Corner - fromTop * fromTop));
    }

    private static void AppendArc(List<DPoint> into, double cx, double cy, double radius, double from, double to)
    {
        if (radius <= 0.0001)
        {
            into.Add(new DPoint(cx, cy));
            return;
        }
        for (int i = 0; i <= ArcSegments; i++)
        {
            double angle = from + (to - from) * i / ArcSegments;
            into.Add(new DPoint(cx + radius * Math.Cos(angle), cy + radius * Math.Sin(angle)));
        }
    }

    /// <summary>Deterministic pseudo-random value in [-1, 1] so a ticket tears along the same jagged line every time.</summary>
    private static double Hash(int seed)
    {
        double value = Math.Sin(seed * 12.9898 + 4.1414) * 43758.5453;
        return 2.0 * (value - Math.Floor(value)) - 1.0;
    }

    /// <summary>Builds a closed <see cref="VectorPath"/> from polygon vertices.</summary>
    public static VectorPath ToPath(List<DPoint> points)
    {
        var pb = new PathBuilder();
        AppendFigure(pb, points);
        return pb.ToPath();
    }

    /// <summary>Builds a closed <see cref="VectorPath"/> with circular perforation holes below <paramref name="below"/> cut out via <see cref="FillRule.EvenOdd"/>.</summary>
    public VectorPath ToPathWithHoles(List<DPoint> points, double below)
    {
        var pb = new PathBuilder { FillRule = FillRule.EvenOdd };
        AppendFigure(pb, points);
        for (int h = 0; h < Holes.Count; h++)
        {
            double hole = Holes[h];
            if (hole - HoleRadius < below)
            {
                continue;
            }
            pb.MoveTo((float)(Inset + HoleRadius), (float)hole);
            for (int i = 1; i < HoleSegments; i++)
            {
                (double sin, double cos) = Math.SinCos(2.0 * Math.PI * i / HoleSegments);
                pb.LineTo((float)(Inset + HoleRadius * cos), (float)(hole + HoleRadius * sin));
            }
            pb.Close();
        }
        return pb.ToPath();
    }

    private static void AppendFigure(PathBuilder pb, List<DPoint> points)
    {
        if (points.Count < 3) return;
        pb.MoveTo((float)points[0].X, (float)points[0].Y);
        for (int i = 1; i < points.Count; i++)
        {
            pb.LineTo((float)points[i].X, (float)points[i].Y);
        }
        pb.Close();
    }

    /// <summary>Shoelace area of a closed polygon.</summary>
    public static double Area(IReadOnlyList<DPoint> points)
    {
        double sum = 0.0;
        for (int i = 0; i < points.Count; i++)
        {
            DPoint a = points[i];
            DPoint b = points[(i + 1) % points.Count];
            sum += a.X * b.Y - b.X * a.Y;
        }
        return Math.Abs(sum) * 0.5;
    }
}
