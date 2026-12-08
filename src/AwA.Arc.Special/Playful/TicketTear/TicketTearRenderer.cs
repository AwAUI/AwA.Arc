using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Vector paper &amp; 10-band curved triangle-mesh flap renderer for <see cref="TicketTear"/> (1:1 port of official Arc
/// <c>TicketTearPiece</c> and <c>TicketTearFlap</c>).
/// </summary>
internal sealed class TicketTearRenderer
{
    private const int Bands = 10;
    private const double MaxShade = 0.07;
    private const double CreaseShare = 0.72;
    private const int ShadeLevels = 16;
    private const float ShadowX = 1f;
    private const float ShadowY = 2f;
    private const float ShadowReach = 80f;

    // Light & dark raised shadows matching Arc ShadowRaised
    private static readonly BoxShadow s_raisedLight1 = new(0f, 6f, 18f, 0f, Color.FromRgba(0, 0, 0, 18));
    private static readonly BoxShadow s_raisedLight2 = new(0f, 1f, 3f, 0f, Color.FromRgba(0, 0, 0, 10));
    private static readonly BoxShadow s_raisedDark1 = new(0f, 8f, 22f, 0f, Color.FromRgba(0, 0, 0, 56));
    private static readonly BoxShadow s_raisedDark2 = new(0f, 1f, 3f, 0f, Color.FromRgba(0, 0, 0, 32));

    private static readonly Color[] s_shades = CreateShades();

    // Unit-square split into two slightly overlapping triangles so no hairline seam ever shows between bands.
    private static readonly VectorPath s_printA = BuildTriangle(new Point(-0.02f, -0.02f), new Point(1.04f, -0.02f), new Point(-0.02f, 1.04f));
    private static readonly VectorPath s_printB = BuildTriangle(new Point(1.02f, -0.04f), new Point(1.02f, 1.02f), new Point(-0.04f, 1.02f));

    private readonly TicketTearGeometry.DPoint[] _edge = new TicketTearGeometry.DPoint[Bands + 1];
    private readonly TicketTearGeometry.DPoint[] _across = new TicketTearGeometry.DPoint[Bands + 1];
    private readonly List<TicketTearGeometry.DPoint> _points = [];

    private VectorPath? _bodyFill;
    private VectorPath? _bodyOutline;
    private VectorPath? _stubShape;
    private TicketTearGeometry? _cachedGeometry;
    private double _cachedFront = double.NaN;
    private bool _cachedFull;
    private bool _cachedBodyFibers;
    private bool _bodyBuilt;
    private double _cachedHinge;

    private double _bandHeight;
    private double _hinge;
    private double _angle;
    private double _inset;

    private static Color[] CreateShades()
    {
        var shades = new Color[ShadeLevels + 1];
        for (int i = 0; i <= ShadeLevels; i++)
        {
            shades[i] = new Color(0f, 0f, 0f, (float)(MaxShade * i / ShadeLevels));
        }
        return shades;
    }

    private static VectorPath BuildTriangle(Point a, Point b, Point c)
    {
        var pb = new PathBuilder();
        pb.MoveTo(a).LineTo(b).LineTo(c).Close();
        return pb.ToPath();
    }

    public void InvalidateCache()
    {
        _cachedGeometry = null;
        _cachedFront = double.NaN;
        _bodyBuilt = false;
        _bodyFill = null;
        _bodyOutline = null;
        _stubShape = null;
    }

    private void EnsureShapes(TicketTearGeometry geometry, TicketTearMotion motion)
    {
        bool full = motion.CanMove;
        double front = motion.Front;
        bool geomChanged = !ReferenceEquals(_cachedGeometry, geometry);

        if (geomChanged || !_bodyBuilt || full != _cachedBodyFibers)
        {
            _cachedGeometry = geometry;
            _bodyBuilt = true;
            _cachedBodyFibers = full;
            geometry.BuildBody(_points, fibers: full);
            _bodyFill = TicketTearGeometry.ToPath(_points);
            geometry.BuildBody(_points, fibers: false);
            _bodyOutline = TicketTearGeometry.ToPath(_points);
            _cachedFront = double.NaN;
        }

        if (!geomChanged && front.Equals(_cachedFront) && full == _cachedFull)
        {
            return;
        }

        _cachedFront = front;
        _cachedFull = full;

        bool torn = motion.Progress > 0.0;
        double hinge;
        if (full && torn && front < geometry.Height)
        {
            // Torn top belongs to the flap; attached stub stays below the snapped hinge.
            hinge = geometry.SnapHinge(front);
            geometry.BuildAttachedStub(_points, hinge);
        }
        else
        {
            // Without full motion (or intact), draw the whole stub with torn edge above hinge.
            hinge = torn ? (front >= geometry.Height ? geometry.Height : geometry.SnapHinge(front)) : 0.0;
            geometry.BuildStub(_points, hinge, fibers: false);
        }

        _cachedHinge = hinge;
        _stubShape = geometry.ToPathWithHoles(_points, hinge);
    }

    /// <summary>
    /// Paints Layer 1 (behind live body/stub DOM): raised paper shadows, body paper with jagged right edge,
    /// and attached stub paper with real <see cref="FillRule.EvenOdd"/> punched circular holes (+ attached
    /// snapshot print whenever the flap is active).
    /// </summary>
    public void PaintPaper(
        DrawingContext dc,
        TicketTearGeometry geometry,
        TicketTearMotion motion,
        bool showsFlap,
        Color bodyBg,
        Color stubBg,
        Color? borderColor,
        double borderThickness,
        bool isDark,
        Bitmap? stubSnapshot)
    {
        EnsureShapes(geometry, motion);
        if (_bodyFill is null || _bodyOutline is null) return;

        float bodyW = (float)geometry.BodyWidth;
        float stubW = (float)geometry.StubWidth;
        float totalW = bodyW + stubW;
        float height = (float)geometry.Height;
        float radius = (float)geometry.Corner;

        var phase = motion.Phase;
        bool full = motion.CanMove;
        bool stubShown = phase is not TicketTearPhase.Gone && (phase is not TicketTearPhase.Falling || !full);
        float stubOpacity = (float)(phase is TicketTearPhase.Falling ? motion.FallOpacity : motion.FreshOpacity);

        // 1. Raised shadows under the ticket (keep shadow outside the perforation holes!).
        PaintTicketShadows(dc, bodyW, stubW, totalW, height, radius, stubShown, stubOpacity, _cachedHinge, isDark);

        Stroke? edgeStroke = borderColor is { A: > 0f } && borderThickness > 0.0
            ? new Stroke((float)(borderThickness * 2.0))
            : null;

        // 2. Body paper (reaches BodyWidth + Inset; left half of each hole is cut away).
        dc.Save();
        dc.ClipPath(_bodyFill);
        dc.FillPath(_bodyFill, bodyBg);
        if (edgeStroke is not null && borderColor is { } bc)
        {
            dc.StrokePath(_bodyOutline, bc, edgeStroke);
        }
        dc.Restore();

        // 3. Attached stub paper (in stub-local coordinates translated by BodyWidth).
        if (stubShown && stubOpacity > 0.001f && _stubShape is not null)
        {
            bool useOpacityLayer = stubOpacity < 0.999f;
            if (useOpacityLayer)
            {
                dc.PushLayer(new LayerOptions(stubOpacity, BlendMode.SrcOver));
            }

            dc.Save();
            dc.Translate(bodyW, 0f);
            dc.ClipPath(_stubShape);
            dc.FillPath(_stubShape, stubBg);

            // When the flap is active and we have a transparent snapshot of the stub content, draw the
            // attached slice directly inside the EvenOdd-clipped paper so the seam at hinge is pixel-exact.
            if (showsFlap && stubSnapshot is not null)
            {
                var src = new Rect(0f, 0f, stubSnapshot.Width, stubSnapshot.Height);
                var dst = new Rect(0f, 0f, stubW, height);
                dc.DrawImage(stubSnapshot, src, dst, ImageSampling.Linear);
            }

            if (edgeStroke is not null && borderColor is { } sbc)
            {
                dc.StrokePath(_stubShape, sbc, edgeStroke);
            }
            dc.Restore();

            if (useOpacityLayer)
            {
                dc.PopLayer();
            }
        }
    }

    private static void PaintTicketShadows(
        DrawingContext dc,
        float bodyW,
        float stubW,
        float totalW,
        float height,
        float radius,
        bool stubShown,
        float stubOpacity,
        double hinge,
        bool isDark)
    {
        BoxShadow s1 = isDark ? s_raisedDark1 : s_raisedLight1;
        BoxShadow s2 = isDark ? s_raisedDark2 : s_raisedLight2;

        if (stubShown && hinge <= 0.01 && stubOpacity >= 0.99f)
        {
            // Intact ticket: draw one unified outer shadow around the full ticket so no inner shadow edge
            // darkens the transparent perforation holes.
            var fullRr = new RoundRect(new Rect(0f, 0f, totalW, height), radius);
            dc.DrawBoxShadow(fullRr, s1);
            dc.DrawBoxShadow(fullRr, s2);
            return;
        }

        // Body shadow (clipped to left of perforation line when attached stub exists below).
        var bodyRr = new RoundRect(new Rect(0f, 0f, bodyW, height), radius);
        dc.DrawBoxShadow(bodyRr, s1);
        dc.DrawBoxShadow(bodyRr, s2);

        if (stubShown && stubOpacity > 0.01f && hinge < height)
        {
            bool fade = stubOpacity < 0.999f;
            if (fade) dc.PushLayer(new LayerOptions(stubOpacity, BlendMode.SrcOver));

            dc.Save();
            if (hinge > 0.0)
            {
                dc.ClipRect(new Rect(bodyW - ShadowReach, (float)hinge, stubW + 2f * ShadowReach, height - (float)hinge + ShadowReach));
            }
            var stubRr = new RoundRect(new Rect(bodyW, 0f, stubW, height), radius);
            dc.DrawBoxShadow(stubRr, s1);
            dc.DrawBoxShadow(stubRr, s2);
            dc.Restore();

            if (fade) dc.PopLayer();
        }
    }

    /// <summary>
    /// Paints Layer 2 (above live content): the lifted, curved, or falling stub flap with shadow,
    /// bent fiber outline, 10-band 20-triangle affine-warped print, angle shading, and optional border.
    /// </summary>
    public void PaintFlap(
        DrawingContext dc,
        TicketTearGeometry geometry,
        TicketTearMotion motion,
        bool showsFlap,
        Color stubBg,
        Color? borderColor,
        double borderThickness,
        bool isDark,
        Bitmap? stubSnapshot)
    {
        if (!showsFlap) return;

        double hinge = motion.Front >= geometry.Height ? geometry.Height : geometry.SnapHinge(motion.Front);
        if (hinge <= 0.0) return;

        Bend(geometry, hinge, motion.Angle);

        float bodyW = (float)geometry.BodyWidth;
        float cx = (float)(geometry.StubWidth * 0.5);
        float cy = (float)(geometry.Height * 0.5);
        float fallOpacity = (float)Math.Clamp(motion.FallOpacity, 0.0, 1.0);
        if (fallOpacity <= 0.001f) return;

        var fall = Matrix3x2.CreateTranslation(-cx, -cy)
            * Matrix3x2.CreateRotation((float)motion.FallRotation)
            * Matrix3x2.CreateTranslation(cx + (float)motion.FallOffsetX, cy + (float)motion.FallOffsetY);

        bool useOpacityLayer = fallOpacity < 0.999f;
        if (useOpacityLayer)
        {
            dc.PushLayer(new LayerOptions(fallOpacity, BlendMode.SrcOver));
        }

        dc.Save();
        dc.Translate(bodyW, 0f);
        dc.Transform(in fall);

        geometry.BuildFlap(_points, hinge, fibers: true);
        VectorPath shape = MapToPath();

        // Subtle paper shadow cast by the lifted flap.
        if (motion.Angle > 0.001)
        {
            Color flapShadow = Color.FromRgba(0, 0, 0, isDark ? (byte)0x30 : (byte)0x1C);
            dc.Save();
            dc.Translate(ShadowX, ShadowY);
            dc.FillPath(shape, flapShadow);
            dc.Restore();
        }

        dc.Save();
        dc.ClipPath(shape);
        dc.FillPath(shape, stubBg);

        if (stubSnapshot is not null)
        {
            DrawPrint(dc, stubSnapshot, geometry);
        }

        // Uniform angle-based shading across the bent flap (avoids per-band seam artifacts).
        int level = (int)Math.Round(ShadeLevels * motion.Angle / TicketTearMotion.MaxAngle);
        if (level > 0)
        {
            dc.FillPath(shape, s_shades[Math.Min(level, ShadeLevels)]);
        }

        if (borderColor is { A: > 0f } bc && borderThickness > 0.0)
        {
            geometry.BuildFlap(_points, hinge, fibers: false);
            dc.StrokePath(MapToPath(), bc, new Stroke((float)(borderThickness * 2.0)));
        }

        dc.Restore();
        dc.Restore();

        if (useOpacityLayer)
        {
            dc.PopLayer();
        }
    }

    /// <summary>Computes the 10-band curved spine along the torn edge and across-paper basis vectors.</summary>
    private void Bend(TicketTearGeometry geometry, double hinge, double angle)
    {
        _hinge = hinge;
        _angle = angle;
        _inset = geometry.Inset;
        _bandHeight = hinge / Bands;
        var edge = new TicketTearGeometry.DPoint(_inset, hinge);
        for (int i = 0; i <= Bands; i++)
        {
            (double sin, double cos) = Math.SinCos(TurnAt(i));
            _edge[i] = edge;
            _across[i] = new TicketTearGeometry.DPoint(cos, sin);
            (double midSin, double midCos) = Math.SinCos(TurnAt(i + 0.5));
            edge = new TicketTearGeometry.DPoint(
                edge.X + _bandHeight * midSin,
                edge.Y - _bandHeight * midCos);
        }
    }

    private double TurnAt(double band) => _angle * (CreaseShare + (1.0 - CreaseShare) * band / Bands);

    private Point Map(TicketTearGeometry.DPoint point)
    {
        double at = Math.Clamp((_hinge - point.Y) / _bandHeight, 0.0, Bands);
        int band = Math.Min((int)at, Bands - 1);
        double share = at - band;
        double ex = _edge[band].X + (_edge[band + 1].X - _edge[band].X) * share;
        double ey = _edge[band].Y + (_edge[band + 1].Y - _edge[band].Y) * share;
        (double sin, double cos) = Math.SinCos(TurnAt(at));
        double dx = point.X - _inset;
        return new Point((float)(ex + cos * dx), (float)(ey + sin * dx));
    }

    private VectorPath MapToPath()
    {
        var pb = new PathBuilder();
        if (_points.Count >= 3)
        {
            pb.MoveTo(Map(_points[0]));
            for (int i = 1; i < _points.Count; i++)
            {
                pb.LineTo(Map(_points[i]));
            }
            pb.Close();
        }
        return pb.ToPath();
    }

    private void DrawPrint(DrawingContext dc, Bitmap snapshot, TicketTearGeometry geometry)
    {
        double width = geometry.StubWidth;
        var source = new Rect(0f, 0f, snapshot.Width, snapshot.Height);

        for (int i = 0; i < Bands; i++)
        {
            var topLeft = Sub(_edge[i + 1], Scale(_across[i + 1], _inset));
            var topRight = Add(topLeft, Scale(_across[i + 1], width));
            var bottomLeft = Sub(_edge[i], Scale(_across[i], _inset));
            var bottomRight = Add(bottomLeft, Scale(_across[i], width));

            Matrix3x2 upper = FromUnit(Sub(topRight, topLeft), Sub(bottomLeft, topLeft), topLeft);
            var lowerAcross = Sub(bottomRight, bottomLeft);
            Matrix3x2 lower = FromUnit(lowerAcross, Sub(bottomRight, topRight), Sub(topRight, lowerAcross));

            double top = _hinge - _bandHeight * (i + 1);
            var target = new Rect(0f, (float)(-top / _bandHeight), 1f, (float)(geometry.Height / _bandHeight));

            DrawTriangle(dc, snapshot, source, target, in upper, s_printA);
            DrawTriangle(dc, snapshot, source, target, in lower, s_printB);
        }
    }

    private static Matrix3x2 FromUnit(TicketTearGeometry.DPoint x, TicketTearGeometry.DPoint y, TicketTearGeometry.DPoint origin)
        => new((float)x.X, (float)x.Y, (float)y.X, (float)y.Y, (float)origin.X, (float)origin.Y);

    private static void DrawTriangle(
        DrawingContext dc,
        Bitmap snapshot,
        Rect source,
        Rect target,
        in Matrix3x2 map,
        VectorPath triangle)
    {
        dc.Save();
        dc.Transform(in map);
        dc.ClipPath(triangle);
        dc.DrawImage(snapshot, source, target, ImageSampling.Linear);
        dc.Restore();
    }

    private static TicketTearGeometry.DPoint Add(TicketTearGeometry.DPoint a, TicketTearGeometry.DPoint b)
        => new(a.X + b.X, a.Y + b.Y);

    private static TicketTearGeometry.DPoint Sub(TicketTearGeometry.DPoint a, TicketTearGeometry.DPoint b)
        => new(a.X - b.X, a.Y - b.Y);

    private static TicketTearGeometry.DPoint Scale(TicketTearGeometry.DPoint v, double s)
        => new(v.X * s, v.Y * s);
}
