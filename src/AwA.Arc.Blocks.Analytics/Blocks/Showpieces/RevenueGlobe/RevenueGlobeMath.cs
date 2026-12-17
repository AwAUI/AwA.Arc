using System;
using System.Collections.Generic;

namespace AwA.Arc.Blocks;

internal readonly record struct GlobeVec3(double X, double Y, double Z)
{
    public static readonly GlobeVec3 Zero = new(0, 0, 0);

    public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);
    public double Dot(GlobeVec3 o) => X * o.X + Y * o.Y + Z * o.Z;
    public GlobeVec3 Cross(GlobeVec3 o) => new(Y * o.Z - Z * o.Y, Z * o.X - X * o.Z, X * o.Y - Y * o.X);
    public GlobeVec3 Normalized() { double l = Length; return l > 1e-12 ? new(X / l, Y / l, Z / l) : Zero; }

    public static GlobeVec3 operator +(GlobeVec3 a, GlobeVec3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static GlobeVec3 operator -(GlobeVec3 a, GlobeVec3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    public static GlobeVec3 operator *(GlobeVec3 a, double s) => new(a.X * s, a.Y * s, a.Z * s);

    public static GlobeVec3 FromLatLonDeg(double latDeg, double lonDeg)
    {
        double phi = latDeg * Math.PI / 180.0;
        double lam = lonDeg * Math.PI / 180.0;
        double c = Math.Cos(phi);
        return new(c * Math.Cos(lam), c * Math.Sin(lam), Math.Sin(phi));
    }

    public ShowpieceVec3 ToShowpieceVec3() => new(X, Y, Z);
    public static GlobeVec3 FromShowpieceVec3(ShowpieceVec3 v) => new(v.X, v.Y, v.Z);
}

internal sealed class RevenueGlobeFlightPath : IShowpieceOrbitPath
{
    private readonly ShowpieceVec3 _from;
    private readonly ShowpieceVec3 _to;
    private readonly double _theta;
    private readonly double _fromZoom;
    private readonly double _toZoom;
    private readonly double _fromYaw;

    public RevenueGlobeFlightPath(double fromYaw, double fromPitch, double fromZoom, double toYaw, double toPitch, double toZoom)
    {
        _from = ShowpieceProjection.LatLonToUnit(ShowpieceProjection.Degrees(fromPitch), ShowpieceProjection.Degrees(fromYaw));
        _to = ShowpieceProjection.LatLonToUnit(ShowpieceProjection.Degrees(toPitch), ShowpieceProjection.Degrees(toYaw));
        _theta = RevenueGlobeMath.Angle(_from.ToGlobeVec3(), _to.ToGlobeVec3());
        _fromZoom = fromZoom;
        _toZoom = toZoom;
        _fromYaw = fromYaw;
    }

    public ShowpieceOrbitPose Evaluate(double progress)
    {
        var p = RevenueGlobeMath.Slerp(_from.ToGlobeVec3(), _to.ToGlobeVec3(), _theta, progress);
        var (lat, lon) = RevenueGlobeMath.ToLatLon(p);
        double yaw = _fromYaw + ShowpieceProjection.WrapAngle(lon - _fromYaw);
        double zoom = _fromZoom + (_toZoom - _fromZoom) * progress;
        return new ShowpieceOrbitPose { Yaw = yaw, Pitch = lat, Zoom = zoom };
    }
}

internal static class GlobeVec3Extensions
{
    public static GlobeVec3 ToGlobeVec3(this ShowpieceVec3 v) => new(v.X, v.Y, v.Z);
}

internal static class RevenueGlobeMath
{
    public const double RadiusFactor = 0.41;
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
    public static double EaseInOut(double t) => ShowpieceEasings.EaseInOut(t);

    public static void ArcSpan(double age, double duration, out double tail, out double head, out double fade, out bool flying)
    {
        const double last = ArcPoints - 1;
        flying = age < duration;
        if (flying)
        {
            tail = 0;
            head = last * EaseInOut(Math.Max(0, age) / duration);
            fade = 1;
            return;
        }
        head = last;
        double chase = (age - duration - ArcHold) / ArcTail;
        if (chase <= 0)
        {
            tail = 0;
            fade = 1;
            return;
        }
        double share = EaseInOut(Math.Min(1, chase));
        tail = last * share;
        fade = 0.4 + 0.6 * (1 - share);
    }

    public static double Angle(GlobeVec3 a, GlobeVec3 b) => Math.Atan2(a.Cross(b).Length, a.Dot(b));

    public static GlobeVec3 Slerp(GlobeVec3 a, GlobeVec3 b, double theta, double s)
    {
        if (theta < 1e-6) return (a * (1 - s) + b * s).Normalized();
        double sin = Math.Sin(theta);
        return a * (Math.Sin((1 - s) * theta) / sin) + b * (Math.Sin(s * theta) / sin);
    }

    public static (double LatRad, double LonRad) ToLatLon(GlobeVec3 u)
        => (Math.Asin(Math.Clamp(u.Z, -1, 1)), Math.Atan2(u.Y, u.X));

    public static void BuildArc(GlobeVec3 from, GlobeVec3 to, float[] lifted, float[] ground, out double theta)
    {
        theta = Angle(from, to);
        double lift = ArcLift(theta);
        for (int i = 0; i < ArcPoints; i++)
        {
            double s = i / (double)(ArcPoints - 1);
            var g = Slerp(from, to, theta, s);
            double h = 1.0 + lift * Math.Sin(Math.PI * s);
            ground[i * 3] = (float)g.X;
            ground[i * 3 + 1] = (float)g.Y;
            ground[i * 3 + 2] = (float)g.Z;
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

    /// <summary>Creates the official 40-city global SaaS sample day dataset (HQ Denver, seed 20261022).</summary>
    public static IReadOnlyList<RevenueCityFlow> CreateSampleDayCities()
    {
        (string Name, string Region, double Lat, double Lon, double Weight)[] raw =
        [
            ("Denver", "Americas", 39.74, -104.99, 4.8),
            ("Boston", "Americas", 42.36, -71.06, 8.0),
            ("Atlanta", "Americas", 33.75, -84.39, 5.5),
            ("Houston", "Americas", 29.76, -95.37, 4.2),
            ("Phoenix", "Americas", 33.45, -112.07, 2.4),
            ("Minneapolis", "Americas", 44.98, -93.27, 2.6),
            ("Vancouver", "Americas", 49.28, -123.12, 3.0),
            ("Montreal", "Americas", 45.50, -73.57, 3.2),
            ("Guadalajara", "Americas", 20.67, -103.35, 2.0),
            ("Panama City", "Americas", 8.98, -79.52, 1.0),
            ("Medellín", "Americas", 6.24, -75.58, 1.2),
            ("Quito", "Americas", -0.18, -78.47, 0.7),
            ("Rio de Janeiro", "Americas", -22.91, -43.17, 3.6),
            ("Montevideo", "Americas", -34.90, -56.16, 0.8),
            ("Lisbon", "EMEA", 38.72, -9.14, 2.2),
            ("Copenhagen", "EMEA", 55.68, 12.57, 3.6),
            ("Warsaw", "EMEA", 52.23, 21.01, 2.4),
            ("Vienna", "EMEA", 48.21, 16.37, 3.0),
            ("Zurich", "EMEA", 47.38, 8.54, 4.4),
            ("Athens", "EMEA", 37.98, 23.73, 1.6),
            ("Helsinki", "EMEA", 60.17, 24.94, 2.0),
            ("Brussels", "EMEA", 50.85, 4.35, 3.0),
            ("Cairo", "EMEA", 30.04, 31.24, 2.2),
            ("Riyadh", "EMEA", 24.71, 46.68, 2.8),
            ("Casablanca", "EMEA", 33.57, -7.59, 1.0),
            ("Accra", "EMEA", 5.60, -0.19, 0.9),
            ("Johannesburg", "EMEA", -26.20, 28.05, 2.6),
            ("Doha", "EMEA", 25.29, 51.53, 1.8),
            ("Tokyo", "APAC", 35.68, 139.69, 4.6),
            ("Osaka", "APAC", 34.69, 135.50, 4.0),
            ("Busan", "APAC", 35.18, 129.08, 3.0),
            ("Taipei", "APAC", 25.03, 121.57, 2.6),
            ("Bangkok", "APAC", 13.76, 100.50, 2.4),
            ("Hanoi", "APAC", 21.03, 105.85, 1.6),
            ("Kuala Lumpur", "APAC", 3.14, 101.69, 2.0),
            ("Delhi", "APAC", 28.61, 77.21, 4.6),
            ("Chennai", "APAC", 13.08, 80.27, 2.2),
            ("Colombo", "APAC", 6.93, 79.86, 0.9),
            ("Perth", "APAC", -31.95, 115.86, 2.4),
            ("Brisbane", "APAC", -27.47, 153.03, 2.2),
            ("Wellington", "APAC", -41.29, 174.78, 1.4),
        ];

        var rng = new ShowpieceSeed(20261022);
        double totalWeight = 0;
        var scaled = new double[raw.Length];
        for (int i = 0; i < raw.Length; i++)
        {
            scaled[i] = raw[i].Weight * (0.85 + 0.30 * rng.NextDouble());
            totalWeight += scaled[i];
        }

        const double totalDayUsd = 4_280_000.0;
        var list = new RevenueCityFlow[raw.Length];
        for (int i = 0; i < raw.Length; i++)
        {
            double share = scaled[i] / totalWeight;
            double dayUsd = Math.Round(totalDayUsd * share / 100.0) * 100.0;
            list[i] = new RevenueCityFlow(raw[i].Name, raw[i].Region, raw[i].Lat, raw[i].Lon, dayUsd, Math.Round(share * 1000.0) / 10.0);
        }
        return list;
    }
}
