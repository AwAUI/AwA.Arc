using System;
using System.Runtime.CompilerServices;
using AwAUI;

namespace AwA.Arc.Blocks;

internal readonly record struct ShowpieceVec3(double X, double Y, double Z)
{
    public static readonly ShowpieceVec3 Zero = new(0, 0, 0);

    public static ShowpieceVec3 operator +(ShowpieceVec3 a, ShowpieceVec3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static ShowpieceVec3 operator -(ShowpieceVec3 a, ShowpieceVec3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    public static ShowpieceVec3 operator -(ShowpieceVec3 a) => new(-a.X, -a.Y, -a.Z);
    public static ShowpieceVec3 operator *(ShowpieceVec3 a, double s) => new(a.X * s, a.Y * s, a.Z * s);
    public static ShowpieceVec3 operator *(double s, ShowpieceVec3 a) => new(a.X * s, a.Y * s, a.Z * s);

    public double Dot(ShowpieceVec3 other) => X * other.X + Y * other.Y + Z * other.Z;

    public ShowpieceVec3 Cross(ShowpieceVec3 other) =>
        new(Y * other.Z - Z * other.Y, Z * other.X - X * other.Z, X * other.Y - Y * other.X);

    public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);

    public ShowpieceVec3 Normalized()
    {
        var length = Length;
        return length > 1e-12 ? this * (1 / length) : Zero;
    }
}

internal readonly struct ShowpieceTransform3D
{
    public readonly double M11, M12, M13, M21, M22, M23, M31, M32, M33;
    public readonly double Tx, Ty, Tz;

    public ShowpieceTransform3D(double m11, double m12, double m13, double m21, double m22, double m23,
                                double m31, double m32, double m33, double tx, double ty, double tz)
    {
        M11 = m11; M12 = m12; M13 = m13;
        M21 = m21; M22 = m22; M23 = m23;
        M31 = m31; M32 = m32; M33 = m33;
        Tx = tx; Ty = ty; Tz = tz;
    }

    public static readonly ShowpieceTransform3D Identity = new(1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0);

    public static ShowpieceTransform3D Translation(double x, double y, double z) => new(1, 0, 0, 0, 1, 0, 0, 0, 1, x, y, z);
    public static ShowpieceTransform3D Translation(ShowpieceVec3 t) => Translation(t.X, t.Y, t.Z);
    public static ShowpieceTransform3D Scale(double s) => new(s, 0, 0, 0, s, 0, 0, 0, s, 0, 0, 0);
    public static ShowpieceTransform3D Scale(double x, double y, double z) => new(x, 0, 0, 0, y, 0, 0, 0, z, 0, 0, 0);

    public static ShowpieceTransform3D RotationX(double radians)
    {
        var c = Math.Cos(radians);
        var s = Math.Sin(radians);
        return new ShowpieceTransform3D(1, 0, 0, 0, c, -s, 0, s, c, 0, 0, 0);
    }

    public static ShowpieceTransform3D RotationY(double radians)
    {
        var c = Math.Cos(radians);
        var s = Math.Sin(radians);
        return new ShowpieceTransform3D(c, 0, s, 0, 1, 0, -s, 0, c, 0, 0, 0);
    }

    public static ShowpieceTransform3D RotationZ(double radians)
    {
        var c = Math.Cos(radians);
        var s = Math.Sin(radians);
        return new ShowpieceTransform3D(c, -s, 0, s, c, 0, 0, 0, 1, 0, 0, 0);
    }

    public ShowpieceTransform3D Then(in ShowpieceTransform3D next) => new(
        next.M11 * M11 + next.M12 * M21 + next.M13 * M31,
        next.M11 * M12 + next.M12 * M22 + next.M13 * M32,
        next.M11 * M13 + next.M12 * M23 + next.M13 * M33,
        next.M21 * M11 + next.M22 * M21 + next.M23 * M31,
        next.M21 * M12 + next.M22 * M22 + next.M23 * M32,
        next.M21 * M13 + next.M22 * M23 + next.M23 * M33,
        next.M31 * M11 + next.M32 * M21 + next.M33 * M31,
        next.M31 * M12 + next.M32 * M22 + next.M33 * M32,
        next.M31 * M13 + next.M32 * M23 + next.M33 * M33,
        next.M11 * Tx + next.M12 * Ty + next.M13 * Tz + next.Tx,
        next.M21 * Tx + next.M22 * Ty + next.M23 * Tz + next.Ty,
        next.M31 * Tx + next.M32 * Ty + next.M33 * Tz + next.Tz);

    public ShowpieceVec3 Transform(ShowpieceVec3 p) => new(
        M11 * p.X + M12 * p.Y + M13 * p.Z + Tx,
        M21 * p.X + M22 * p.Y + M23 * p.Z + Ty,
        M31 * p.X + M32 * p.Y + M33 * p.Z + Tz);

    public ShowpieceVec3 Transform(double x, double y, double z) => Transform(new ShowpieceVec3(x, y, z));
}

internal readonly record struct ShowpieceFit(double Scale, ShowpieceVector Offset)
{
    public ShowpiecePoint Apply(ShowpiecePoint content) => new(content.X * Scale + Offset.X, content.Y * Scale + Offset.Y);
}

internal static class ShowpieceProjection
{
    public static double Radians(double degrees) => degrees * Math.PI / 180;
    public static double Degrees(double radians) => radians * 180 / Math.PI;

    public static double WrapAngle(double radians)
    {
        var wrapped = Math.IEEERemainder(radians, 2 * Math.PI);
        return wrapped <= -Math.PI ? wrapped + 2 * Math.PI : wrapped;
    }

    public static ShowpieceVec3 RotateX(ShowpieceVec3 p, double radians)
    {
        var c = Math.Cos(radians);
        var s = Math.Sin(radians);
        return new ShowpieceVec3(p.X, p.Y * c - p.Z * s, p.Y * s + p.Z * c);
    }

    public static ShowpieceVec3 RotateY(ShowpieceVec3 p, double radians)
    {
        var c = Math.Cos(radians);
        var s = Math.Sin(radians);
        return new ShowpieceVec3(p.X * c + p.Z * s, p.Y, -p.X * s + p.Z * c);
    }

    public static ShowpieceVec3 RotateZ(ShowpieceVec3 p, double radians)
    {
        var c = Math.Cos(radians);
        var s = Math.Sin(radians);
        return new ShowpieceVec3(p.X * c - p.Y * s, p.X * s + p.Y * c, p.Z);
    }

    public static ShowpiecePoint Perspective(ShowpieceVec3 p, double distance, ShowpiecePoint origin = default)
    {
        var f = PerspectiveScale(p.Z, distance);
        return new ShowpiecePoint(origin.X + (p.X - origin.X) * f, origin.Y + (p.Y - origin.Y) * f);
    }

    public static double PerspectiveScale(double z, double distance)
        => double.IsPositiveInfinity(distance) ? 1 : distance / (distance - z);

    public static ShowpieceMatrix3x3 PlaneMatrix(in ShowpieceTransform3D planeToScene, double perspective, ShowpiecePoint origin = default)
    {
        double ax = planeToScene.M11, ay = planeToScene.M21, az = planeToScene.M31;
        double bx = planeToScene.M12, by = planeToScene.M22, bz = planeToScene.M32;
        double tx = planeToScene.Tx, ty = planeToScene.Ty, tz = planeToScene.Tz;
        if (double.IsPositiveInfinity(perspective))
        {
            return new ShowpieceMatrix3x3(ax, ay, 0, bx, by, 0, tx, ty, 1);
        }
        var d = perspective;
        double ox = origin.X, oy = origin.Y;
        var m33 = d - tz;
        var scale = Math.Abs(m33) > 1e-12 ? 1 / m33 : 1;
        return new ShowpieceMatrix3x3(
            (d * ax - ox * az) * scale, (d * ay - oy * az) * scale, -az * scale,
            (d * bx - ox * bz) * scale, (d * by - oy * bz) * scale, -bz * scale,
            (d * tx - ox * tz) * scale, (d * ty - oy * tz) * scale, m33 * scale);
    }

    public static ShowpieceMatrix3x3 ScaleThenTranslate(double scale, ShowpieceVector translation) =>
        new(scale, 0, 0, 0, scale, 0, translation.X, translation.Y, 1);

    public static ShowpieceMatrix3x3 Multiply(in ShowpieceMatrix3x3 first, in ShowpieceMatrix3x3 then) => new(
        first.M11 * then.M11 + first.M12 * then.M21 + first.M13 * then.M31,
        first.M11 * then.M12 + first.M12 * then.M22 + first.M13 * then.M32,
        first.M11 * then.M13 + first.M12 * then.M23 + first.M13 * then.M33,
        first.M21 * then.M11 + first.M22 * then.M21 + first.M23 * then.M31,
        first.M21 * then.M12 + first.M22 * then.M22 + first.M23 * then.M32,
        first.M21 * then.M13 + first.M22 * then.M23 + first.M23 * then.M33,
        first.M31 * then.M11 + first.M32 * then.M21 + first.M33 * then.M31,
        first.M31 * then.M12 + first.M32 * then.M22 + first.M33 * then.M32,
        first.M31 * then.M13 + first.M32 * then.M23 + first.M33 * then.M33);

    public static ShowpiecePoint Apply(in ShowpieceMatrix3x3 m, ShowpiecePoint p)
    {
        var x = p.X * m.M11 + p.Y * m.M21 + m.M31;
        var y = p.X * m.M12 + p.Y * m.M22 + m.M32;
        var w = p.X * m.M13 + p.Y * m.M23 + m.M33;
        if (Math.Abs(w) < 1e-12) w = 1e-12;
        return new ShowpiecePoint(x / w, y / w);
    }

    public static bool TryInvert(in ShowpieceMatrix3x3 m, out ShowpieceMatrix3x3 inverse)
    {
        var c11 = m.M22 * m.M33 - m.M23 * m.M32;
        var c12 = m.M13 * m.M32 - m.M12 * m.M33;
        var c13 = m.M12 * m.M23 - m.M13 * m.M22;
        var det = m.M11 * c11 + m.M21 * c12 + m.M31 * c13;
        if (Math.Abs(det) < 1e-15)
        {
            inverse = ShowpieceMatrix3x3.Identity;
            return false;
        }
        var invDet = 1 / det;
        inverse = new ShowpieceMatrix3x3(
            c11 * invDet,
            c12 * invDet,
            c13 * invDet,
            (m.M23 * m.M31 - m.M21 * m.M33) * invDet,
            (m.M11 * m.M33 - m.M13 * m.M31) * invDet,
            (m.M13 * m.M21 - m.M11 * m.M23) * invDet,
            (m.M21 * m.M32 - m.M22 * m.M31) * invDet,
            (m.M12 * m.M31 - m.M11 * m.M32) * invDet,
            (m.M11 * m.M22 - m.M12 * m.M21) * invDet);
        return true;
    }

    public static bool TryUnproject(in ShowpieceMatrix3x3 homography, ShowpiecePoint screen, out ShowpiecePoint plane)
    {
        if (!TryInvert(homography, out var inverse))
        {
            plane = default;
            return false;
        }
        var w = screen.X * inverse.M13 + screen.Y * inverse.M23 + inverse.M33;
        if (Math.Abs(w) < 1e-12)
        {
            plane = default;
            return false;
        }
        plane = new ShowpiecePoint(
            (screen.X * inverse.M11 + screen.Y * inverse.M21 + inverse.M31) / w,
            (screen.X * inverse.M12 + screen.Y * inverse.M22 + inverse.M32) / w);
        return true;
    }

    public static ShowpieceRect Bounds(ReadOnlySpan<ShowpiecePoint> points)
    {
        if (points.IsEmpty) return default;
        double minX = double.PositiveInfinity, minY = double.PositiveInfinity;
        double maxX = double.NegativeInfinity, maxY = double.NegativeInfinity;
        foreach (var p in points)
        {
            minX = Math.Min(minX, p.X);
            minY = Math.Min(minY, p.Y);
            maxX = Math.Max(maxX, p.X);
            maxY = Math.Max(maxY, p.Y);
        }
        return new ShowpieceRect(minX, minY, maxX - minX, maxY - minY);
    }

    public static ShowpieceFit Fit(ShowpieceRect content, ShowpieceRect frame, double fill = 1)
    {
        if (content.Width <= 0 && content.Height <= 0)
        {
            return new ShowpieceFit(1, frame.Center - content.Center);
        }
        var sx = content.Width > 0 ? frame.Width / content.Width : double.PositiveInfinity;
        var sy = content.Height > 0 ? frame.Height / content.Height : double.PositiveInfinity;
        var scale = Math.Min(sx, sy) * fill;
        var center = content.Center;
        return new ShowpieceFit(scale, new ShowpieceVector(frame.Center.X - center.X * scale, frame.Center.Y - center.Y * scale));
    }

    public static ShowpieceVec3 LatLonToUnit(double latitudeDegrees, double longitudeDegrees)
    {
        var phi = Radians(latitudeDegrees);
        var lambda = Radians(longitudeDegrees);
        var c = Math.Cos(phi);
        return new ShowpieceVec3(c * Math.Cos(lambda), c * Math.Sin(lambda), Math.Sin(phi));
    }
}

internal readonly struct ShowpieceOrbitView
{
    private readonly double _cosYaw, _sinYaw, _cosA, _sinA;

    public ShowpieceOrbitView(double yaw, double pitch, double distance, ShowpieceVec3 target, double focal, ShowpiecePoint center)
    {
        Yaw = yaw;
        Pitch = pitch;
        Distance = distance;
        Target = target;
        Focal = focal;
        Center = center;
        _cosYaw = Math.Cos(yaw);
        _sinYaw = Math.Sin(yaw);
        _cosA = Math.Cos(-pitch);
        _sinA = Math.Sin(-pitch);
    }

    public double Yaw { get; }
    public double Pitch { get; }
    public double Distance { get; }
    public ShowpieceVec3 Target { get; }
    public double Focal { get; }
    public ShowpiecePoint Center { get; }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Project(ShowpieceVec3 world, out ShowpiecePoint screen, out double depth)
    {
        double px = world.X - Target.X, py = world.Y - Target.Y, pz = world.Z - Target.Z;
        var xc = px * _cosYaw + pz * _sinYaw;
        var zc = -px * _sinYaw + pz * _cosYaw;
        var y2 = py * _cosA + zc * _sinA;
        var z2 = -py * _sinA + zc * _cosA;
        depth = Distance - z2;
        if (depth <= 1e-9)
        {
            screen = default;
            return false;
        }
        var f = Focal / depth;
        screen = new ShowpiecePoint(Center.X + xc * f, Center.Y - y2 * f);
        return true;
    }

    public double DepthOf(ShowpieceVec3 world)
    {
        double px = world.X - Target.X, py = world.Y - Target.Y, pz = world.Z - Target.Z;
        var zc = -px * _sinYaw + pz * _cosYaw;
        return Distance - (-py * _sinA + zc * _cosA);
    }

    public bool TryUnprojectToPlane(ShowpiecePoint screen, double planeY, out ShowpieceVec3 world)
    {
        var dx = (screen.X - Center.X) / Focal;
        var dy = -(screen.Y - Center.Y) / Focal;
        var eye = ToWorld(0, 0, Distance);
        var along = ToWorld(dx, dy, -1) - ToWorld(0, 0, 0);
        if (Math.Abs(along.Y) < 1e-12)
        {
            world = default;
            return false;
        }
        var depth = (planeY - eye.Y) / along.Y;
        if (depth <= 0)
        {
            world = default;
            return false;
        }
        world = eye + along * depth;
        return true;
    }

    private ShowpieceVec3 ToWorld(double xc, double y2, double z2)
    {
        var py = y2 * _cosA - z2 * _sinA;
        var zc = y2 * _sinA + z2 * _cosA;
        var px = xc * _cosYaw - zc * _sinYaw;
        var pz = xc * _sinYaw + zc * _cosYaw;
        return new ShowpieceVec3(px + Target.X, py + Target.Y, pz + Target.Z);
    }
}

internal readonly struct ShowpieceSphereView
{
    private readonly double _cosLon, _sinLon, _cosLat, _sinLat;

    public ShowpieceSphereView(double centerLongitude, double centerLatitude, double radius, ShowpiecePoint center)
    {
        CenterLongitude = centerLongitude;
        CenterLatitude = centerLatitude;
        Radius = radius;
        Center = center;
        _cosLon = Math.Cos(centerLongitude);
        _sinLon = Math.Sin(centerLongitude);
        _cosLat = Math.Cos(centerLatitude);
        _sinLat = Math.Sin(centerLatitude);
    }

    public double CenterLongitude { get; }
    public double CenterLatitude { get; }
    public double Radius { get; }
    public ShowpiecePoint Center { get; }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double Project(ShowpieceVec3 unit, out ShowpiecePoint screen)
    {
        var a = unit.X * _cosLon + unit.Y * _sinLon;
        var b = -unit.X * _sinLon + unit.Y * _cosLon;
        var up = unit.Z * _cosLat - a * _sinLat;
        screen = new ShowpiecePoint(Center.X + Radius * b, Center.Y - Radius * up);
        return unit.Z * _sinLat + a * _cosLat;
    }

    /// <summary>Fast front-hemisphere projection that early-outs before computing screen coordinates when <c>depth &lt;= 0</c>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double ProjectFrontPoint(double ux, double uy, double uz, out Point screen)
    {
        var a = ux * _cosLon + uy * _sinLon;
        var depth = uz * _sinLat + a * _cosLat;
        if (depth <= 0)
        {
            screen = default;
            return depth;
        }
        var b = -ux * _sinLon + uy * _cosLon;
        var up = uz * _cosLat - a * _sinLat;
        screen = new Point((float)(Center.X + Radius * b), (float)(Center.Y - Radius * up));
        return depth;
    }

    public double Project(double latitudeDegrees, double longitudeDegrees, out ShowpiecePoint screen)
        => Project(ShowpieceProjection.LatLonToUnit(latitudeDegrees, longitudeDegrees), out screen);

    public bool TryUnproject(ShowpiecePoint screen, out ShowpieceVec3 unit)
    {
        if (Radius <= 0)
        {
            unit = default;
            return false;
        }
        var b = (screen.X - Center.X) / Radius;
        var up = -(screen.Y - Center.Y) / Radius;
        var rest = 1 - b * b - up * up;
        if (rest < 0)
        {
            unit = default;
            return false;
        }
        var depth = Math.Sqrt(rest);
        var z = up * _cosLat + depth * _sinLat;
        var a = -up * _sinLat + depth * _cosLat;
        unit = new ShowpieceVec3(a * _cosLon - b * _sinLon, a * _sinLon + b * _cosLon, z);
        return true;
    }
}
