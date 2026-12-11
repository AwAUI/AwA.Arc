using System;

namespace AwA.Arc.Blocks;

internal readonly record struct GlobeVec3(double X, double Y, double Z)
{
    public static readonly GlobeVec3 Zero = new(0, 0, 0);

    public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);
    public double Dot(GlobeVec3 o) => X * o.X + Y * o.Y + Z * o.Z;
    public GlobeVec3 Cross(GlobeVec3 o) => new(Y * o.Z - Z * o.Y, Z * o.X - X * o.Z, X * o.Y - Y * o.X);
    public GlobeVec3 Normalized()
    {
        double len = Length;
        return len > 1e-12 ? new(X / len, Y / len, Z / len) : Zero;
    }

    public static GlobeVec3 operator +(GlobeVec3 a, GlobeVec3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static GlobeVec3 operator *(GlobeVec3 a, double s) => new(a.X * s, a.Y * s, a.Z * s);

    /// <summary>Converts geographic latitude/longitude in degrees to a unit sphere vector (z = north, x = lon 0°).</summary>
    public static GlobeVec3 FromLatLonDeg(double latDeg, double lonDeg)
    {
        double lat = latDeg * (Math.PI / 180.0);
        double lon = lonDeg * (Math.PI / 180.0);
        double cosLat = Math.Cos(lat);
        return new GlobeVec3(cosLat * Math.Cos(lon), cosLat * Math.Sin(lon), Math.Sin(lat));
    }
}

/// <summary>
/// Exact measured curves of Arc's Revenue Globe (1:1 port of
/// <c>TKCode.Arc/Blocks/Showpieces/RevenueGlobe/RevenueGlobeMath.cs</c>).
/// </summary>
internal static class RevenueGlobeMath
{
    public const double RadiusFactor = 0.42;
    public const double ReferenceRadius = 179.36;
    public const int ArcPoints = 57;
    public const int Buckets = 8;

    public const double ArcHold = 0.35;
    public const double ArcTail = 0.435;
    public const double LaunchRingDuration = 0.8;
    public const double LaunchRingRadius = 1.3 * Math.PI / 180.0;
    public const double ArrivalRingDuration = 1.0;
    public const double ReplayArrivalRingDuration = 0.6;
    public const double ArrivalRingRadius = 3.1 * Math.PI / 180.0;

    public const double CityRingRadius = 7.5;
    public const double HitSlop = 11.0;
    public const double ArcAlpha = 0.92;
    public const double StillArcAlpha = 0.70;
    public const double StillArcWidth = 2.0;
    public const double OceanSquareSize = 1.28;

    private static readonly double[] s_landAlpha = [0.04, 0.11, 0.19, 0.26, 0.34, 0.41, 0.49, 0.56];
    private static readonly double[] s_oceanAlpha = [0.01, 0.04, 0.07, 0.10, 0.12, 0.15, 0.18, 0.21];

    public static double LandDotRadius(int bucket) => 0.76 + 0.04 * bucket;
    public static double LandDotAlpha(int bucket) => s_landAlpha[Math.Clamp(bucket, 0, Buckets - 1)];
    public static double OceanDotAlpha(int bucket) => s_oceanAlpha[Math.Clamp(bucket, 0, Buckets - 1)];
    public static int Bucket(double depth) => Math.Clamp((int)(depth * 8.4), 0, Buckets - 1);

    public static double CityDotRadius(double revenue, double maxRevenue)
        => 1.8 + 1.6 * Math.Sqrt(maxRevenue > 0 ? Math.Clamp(revenue / maxRevenue, 0, 1) : 0);

    public static double CityDotAlpha(double depth) => 0.18 + 0.54 * Math.Clamp(depth, 0, 1);
    public static double CityRingAlpha(double depth) => 0.25 + 0.72 * Math.Clamp(depth, 0, 1);
    public static double HqAlpha(double depth) => 0.36 + 0.64 * Math.Clamp(depth, 0, 1);

    public static double ArcLift(double theta) => 0.04 + 0.077 * theta;
    public static double FlightDuration(double theta) => 0.970 + 0.0059 * (theta * 180.0 / Math.PI);
    public static double ArcWeight(double amount) => Math.Clamp(Math.Sqrt(Math.Max(0, amount) / 400.0), 0.09, 1.0);
    public static int ArcTier(double depth) => depth >= 0 ? 4 : depth >= -0.1 ? 3 : depth >= -0.2 ? 2 : 1;

    public static double EaseOutExpo(double t) => t >= 1 ? 1 : t <= 0 ? 0 : 1 - Math.Pow(2, -10 * t);
    public static double RingFade(double t) => t >= 1 ? 0 : Math.Pow(1 - Math.Max(0, t), 1.5);
    public static double EaseInOut(double t) => CubicBezier(0.65, 0, 0.35, 1, t);

    public static double CubicBezier(double x1, double y1, double x2, double y2, double t)
    {
        if (t <= 0) return 0;
        if (t >= 1) return 1;
        double u = t;
        for (int i = 0; i < 8; i++)
        {
            double x = Bezier(x1, x2, u) - t;
            if (Math.Abs(x) < 1e-7) return Bezier(y1, y2, u);
            double d = BezierSlope(x1, x2, u);
            if (Math.Abs(d) < 1e-6) break;
            u -= x / d;
        }
        double lo = 0, hi = 1;
        u = t;
        for (int i = 0; i < 28; i++)
        {
            double x = Bezier(x1, x2, u);
            if (Math.Abs(x - t) < 1e-7) break;
            if (x < t) lo = u; else hi = u;
            u = (lo + hi) * 0.5;
        }
        return Bezier(y1, y2, u);
    }

    private static double Bezier(double p1, double p2, double u)
    {
        double v = 1 - u;
        return 3 * v * v * u * p1 + 3 * v * u * u * p2 + u * u * u;
    }

    private static double BezierSlope(double p1, double p2, double u)
    {
        double v = 1 - u;
        return 3 * v * v * p1 + 6 * v * u * (p2 - p1) + 3 * u * u * (1 - p2);
    }

    public static double Angle(GlobeVec3 a, GlobeVec3 b) => Math.Atan2(a.Cross(b).Length, a.Dot(b));

    public static GlobeVec3 Slerp(GlobeVec3 a, GlobeVec3 b, double theta, double s)
    {
        if (theta < 1e-6) return (a * (1 - s) + b * s).Normalized();
        double sin = Math.Sin(theta);
        return a * (Math.Sin((1 - s) * theta) / sin) + b * (Math.Sin(s * theta) / sin);
    }

    public static (double LatitudeRad, double LongitudeRad) ToLatLon(GlobeVec3 u)
        => (Math.Asin(Math.Clamp(u.Z, -1, 1)), Math.Atan2(u.Y, u.X));

    public static void BuildArc(GlobeVec3 from, GlobeVec3 to, float[] lifted, out double theta)
    {
        theta = Angle(from, to);
        double lift = ArcLift(theta);
        for (int i = 0; i < ArcPoints; i++)
        {
            double s = i / (double)(ArcPoints - 1);
            var g = Slerp(from, to, theta, s);
            double h = 1.0 + lift * Math.Sin(Math.PI * s);
            lifted[i * 3] = (float)(g.X * h);
            lifted[i * 3 + 1] = (float)(g.Y * h);
            lifted[i * 3 + 2] = (float)(g.Z * h);
        }
    }

    public static (GlobeVec3 U, GlobeVec3 V) Tangents(GlobeVec3 center)
    {
        var helper = Math.Abs(center.Z) < 0.9 ? new GlobeVec3(0, 0, 1) : new GlobeVec3(1, 0, 0);
        var u = helper.Cross(center).Normalized();
        var v = center.Cross(u).Normalized();
        return (u, v);
    }

    public static GlobeVec3? Centroid(ReadOnlySpan<GlobeVec3> points, ReadOnlySpan<double> weights)
    {
        if (points.Length == 0) return null;
        var sum = GlobeVec3.Zero;
        double total = 0;
        for (int i = 0; i < points.Length; i++)
        {
            double w = i < weights.Length ? Math.Max(0, weights[i]) : 0;
            sum += points[i] * w;
            total += w;
        }
        if (total <= 0 || sum.Length < 1e-9)
        {
            sum = GlobeVec3.Zero;
            foreach (var p in points) sum += p;
        }
        return sum.Length < 1e-9 ? points[0] : sum.Normalized();
    }
}
