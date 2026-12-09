using System;
using System.Numerics;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>A point or direction in plate space: x right, y down, z towards the viewer, all in plate widths.</summary>
internal readonly record struct ArmingVec(double X, double Y, double Z)
{
    public static ArmingVec operator +(ArmingVec a, ArmingVec b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

    public static ArmingVec operator -(ArmingVec a, ArmingVec b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    public static ArmingVec operator *(ArmingVec a, double s) => new(a.X * s, a.Y * s, a.Z * s);

    /// <summary>Turns about the x axis by <paramref name="degrees"/> as CSS rotateX does (y down, z out of the screen).</summary>
    public ArmingVec RotateX(double degrees)
    {
        double r = degrees * Math.PI / 180.0;
        double c = Math.Cos(r);
        double s = Math.Sin(r);
        return new ArmingVec(X, (Y * c) - (Z * s), (Y * s) + (Z * c));
    }
}

/// <summary>
/// The camera of the plate: the panel's lean (<c>rotateX</c> then <c>rotateY</c> about the plate's centre, as Arc's panel
/// tilts) and a perspective three plate widths deep, seen from a point above the cover's hinge. Maps plate space to stage
/// pixels, and maps any flat 3D face to a row-vector <see cref="Matrix4x4"/> for
/// <see cref="AwAUI.Graphics.DrawingContext.PushPerspectiveLayer"/>.
/// </summary>
internal sealed class ArmingSwitchView
{
    // Arc Arming switch (design reference): perspective 3 W, origin (0.6, 0.1095) W, panel centre (0.5, 0.31) W.
    public const double PlateHeight = 0.62;
    public const double TopRoom = 0.12;
    public const double BottomRoom = 0.025;
    private const double Depth = 3.0;
    private const double OriginX = 0.6;
    private const double OriginY = 0.1095;
    private const double CenterX = 0.5;
    private const double CenterY = 0.31;

    private double _r00 = 1, _r01, _r02, _r10, _r11 = 1, _r12, _r20, _r21, _r22 = 1;

    /// <summary>Pixels per plate width.</summary>
    public double Scale { get; private set; } = 1.0;

    /// <summary>The plate's top-left corner in stage pixels (before the lean).</summary>
    public Point Offset { get; private set; }

    /// <summary>
    /// Plate width for a stage <paramref name="stageWidth"/> wide: keeps 2.5% side room (1% at 310 px and below),
    /// up to <see cref="ArmingSwitchPalette.PlateMaxWidth"/>.
    /// </summary>
    public static double PlateWidthFor(double stageWidth)
    {
        double side = stageWidth >= 460.0 ? 0.025 : 0.01 + (0.015 * Math.Clamp((stageWidth - 310.0) / 150.0, 0.0, 1.0));
        return Math.Max(120.0, Math.Min(stageWidth * (1.0 - (2.0 * side)), ArmingSwitchPalette.PlateMaxWidth));
    }

    public static double StageHeightFor(double plateWidth)
        => plateWidth * (TopRoom + PlateHeight + BottomRoom);

    /// <summary>Sets the plate's size and place and the panel's lean in degrees (positive x brings the bottom closer).</summary>
    public void Update(double scale, Point offset, double rotateX, double rotateY)
    {
        Scale = scale;
        Offset = offset;
        double a = rotateX * Math.PI / 180.0;
        double b = rotateY * Math.PI / 180.0;
        double ca = Math.Cos(a), sa = Math.Sin(a), cb = Math.Cos(b), sb = Math.Sin(b);
        // R = RX(a) · RY(b) (column vectors), as CSS "rotateX(a) rotateY(b)".
        _r00 = cb;
        _r01 = 0.0;
        _r02 = sb;
        _r10 = sa * sb;
        _r11 = ca;
        _r12 = -sa * cb;
        _r20 = -ca * sb;
        _r21 = sa;
        _r22 = ca * cb;
    }

    /// <summary>The leaned position of a plate point (still in plate widths).</summary>
    public ArmingVec Lean(ArmingVec p)
    {
        double x = p.X - CenterX;
        double y = p.Y - CenterY;
        return new ArmingVec(
            CenterX + (_r00 * x) + (_r01 * y) + (_r02 * p.Z),
            CenterY + (_r10 * x) + (_r11 * y) + (_r12 * p.Z),
            (_r20 * x) + (_r21 * y) + (_r22 * p.Z));
    }

    private ArmingVec LeanDirection(ArmingVec d) => new(
        (_r00 * d.X) + (_r01 * d.Y) + (_r02 * d.Z),
        (_r10 * d.X) + (_r11 * d.Y) + (_r12 * d.Z),
        (_r20 * d.X) + (_r21 * d.Y) + (_r22 * d.Z));

    /// <summary>How much nearer than the plate a point is after the lean (larger draws later).</summary>
    public double DepthOf(ArmingVec p) => Lean(p).Z;

    /// <summary>The perspective scale of a point (1 on the plate's plane at rest).</summary>
    public double PerspectiveAt(ArmingVec p) => Depth / (Depth - Lean(p).Z);

    /// <summary>Projects a plate point to stage pixels.</summary>
    public Point Project(ArmingVec p)
    {
        var q = Lean(p);
        double s = Depth / (Depth - q.Z);
        double x = OriginX + ((q.X - OriginX) * s);
        double y = OriginY + ((q.Y - OriginY) * s);
        return new Point((float)(Offset.X + (x * Scale)), (float)(Offset.Y + (y * Scale)));
    }

    /// <summary>
    /// Row-vector <see cref="Matrix4x4"/> for <see cref="AwAUI.Graphics.DrawingContext.PushPerspectiveLayer"/>:
    /// a local 2D point (u, v) lands on <c>origin + (u * unit) * uAxis + (v * unit) * vAxis</c> in plate space,
    /// then is leaned, perspective-projected, and scaled to stage pixels.
    /// Pass <c>unit = 1.0 / Scale</c> to draw the face in crisp stage-pixel coordinates.
    /// </summary>
    public Matrix4x4 FaceMatrix4x4(ArmingVec origin, ArmingVec uAxis, ArmingVec vAxis, double unit)
    {
        var a = Lean(origin);
        var u = LeanDirection(uAxis * unit);
        var v = LeanDirection(vAxis * unit);
        const double k = 1.0 / Depth;
        // Homogeneous: X·w = x - ox·z/d, Y·w = y - oy·z/d, w = 1 - z/d; rows act on [u, v, 0, 1].
        double m11 = u.X - (OriginX * u.Z * k);
        double m12 = u.Y - (OriginY * u.Z * k);
        double m14 = -u.Z * k;

        double m21 = v.X - (OriginX * v.Z * k);
        double m22 = v.Y - (OriginY * v.Z * k);
        double m24 = -v.Z * k;

        double m41 = a.X - (OriginX * a.Z * k);
        double m42 = a.Y - (OriginY * a.Z * k);
        double m44 = 1.0 - (a.Z * k);

        double s = Scale;
        double ox = Offset.X;
        double oy = Offset.Y;

        return new Matrix4x4(
            (float)((m11 * s) + (ox * m14)), (float)((m12 * s) + (oy * m14)), 0f, (float)m14,
            (float)((m21 * s) + (ox * m24)), (float)((m22 * s) + (oy * m24)), 0f, (float)m24,
            0f, 0f, 1f, 0f,
            (float)((m41 * s) + (ox * m44)), (float)((m42 * s) + (oy * m44)), 0f, (float)m44);
    }

    /// <summary>
    /// Row-vector <see cref="Matrix4x4"/> of the plane parallel to the plate at height <paramref name="z"/> (in plate widths),
    /// drawn in stage-pixel coordinates (<c>unit = 1.0 / Scale</c>).
    /// </summary>
    public Matrix4x4 PlaneMatrix4x4(double z = 0.0)
        => FaceMatrix4x4(new ArmingVec(0.0, 0.0, z), new ArmingVec(1.0, 0.0, 0.0), new ArmingVec(0.0, 1.0, 0.0), 1.0 / Scale);

    /// <summary>Projected bounding box of a rectangle on the plate (in plate widths).</summary>
    public Rect ProjectPlateRect(double x, double y, double width, double height, double z = 0.0)
    {
        var a = Project(new ArmingVec(x, y, z));
        var b = Project(new ArmingVec(x + width, y, z));
        var c = Project(new ArmingVec(x, y + height, z));
        var d = Project(new ArmingVec(x + width, y + height, z));
        float left = MathF.Min(MathF.Min(a.X, b.X), MathF.Min(c.X, d.X));
        float top = MathF.Min(MathF.Min(a.Y, b.Y), MathF.Min(c.Y, d.Y));
        float right = MathF.Max(MathF.Max(a.X, b.X), MathF.Max(c.X, d.X));
        float bottom = MathF.Max(MathF.Max(a.Y, b.Y), MathF.Max(c.Y, d.Y));
        return new Rect(left, top, right - left, bottom - top);
    }

    /// <summary>A point of the 3D cover box (x across, y down from hinge edge, z up from plate) at hinge angle <paramref name="coverDegrees"/>.</summary>
    public static ArmingVec CoverPoint(double coverDegrees, double x, double y, double z)
    {
        // Hinge axis runs along x at y -0.006 W and half the box's depth (0.08 W) above the plate.
        var r = new ArmingVec(0.0, y + 0.006, z - 0.08).RotateX(coverDegrees);
        return new ArmingVec(0.19 + x, 0.114 + r.Y, 0.08 + r.Z);
    }

    public static ArmingVec CoverAxis(double coverDegrees, double x, double y, double z)
        => new ArmingVec(x, y, z).RotateX(coverDegrees);

    /// <summary>Cover's projected hit rect at <paramref name="coverDegrees"/>, grown by 0.035 W (Arc: 0.33 × 0.5 W when closed).</summary>
    public Rect ProjectCoverHitRect(double coverDegrees)
    {
        float left = float.MaxValue, top = float.MaxValue, right = float.MinValue, bottom = float.MinValue;
        for (int i = 0; i < 8; i++)
        {
            var corner = CoverPoint(
                coverDegrees,
                (i & 1) == 0 ? 0.0 : 0.26,
                (i & 2) == 0 ? 0.0 : 0.4,
                (i & 4) == 0 ? 0.0 : 0.16);
            var p = Project(corner);
            if (p.X < left) left = p.X;
            if (p.Y < top) top = p.Y;
            if (p.X > right) right = p.X;
            if (p.Y > bottom) bottom = p.Y;
        }
        float grow = (float)(0.035 * Scale);
        return new Rect(
            left - grow,
            top - grow,
            (right - left) + (2f * grow),
            (bottom - top) + (2f * grow) + (float)(0.01 * Scale));
    }
}
