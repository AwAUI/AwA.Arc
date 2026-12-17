using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Blocks;

/// <summary>Tone palette for an <see cref="ActivityTerrainMetric"/>.</summary>
public enum ActivityTerrainTone
{
    Accent,
    Neutral,
    Success,
    Warning,
    Danger,
}

/// <summary>Camera view mode for <see cref="ActivityTerrain"/>.</summary>
public enum ActivityTerrainViewMode
{
    Perspective,
    Top,
}

/// <summary>One cell (Day 0..6 Mon..Sun, Hour 0..23) in an <see cref="ActivityTerrain"/>.</summary>
public readonly record struct ActivityTerrainCell(int Day, int Hour)
{
    public bool IsValid => Day >= 0 && Day < ActivityTerrainMath.Days && Hour >= 0 && Hour < ActivityTerrainMath.Hours;
    public int Index => Day * ActivityTerrainMath.Hours + Hour;
    public static ActivityTerrainCell FromIndex(int index) => new(index / ActivityTerrainMath.Hours, index % ActivityTerrainMath.Hours);
}

internal readonly record struct ActivityTerrainFit(double Scale, ShowpieceVector Offset);

internal readonly record struct ActivityTerrainOklab(double L, double A, double B, double Alpha = 1)
{
    public static ActivityTerrainOklab FromColor(Color color)
    {
        var r = Decode(color.R);
        var g = Decode(color.G);
        var b = Decode(color.B);
        var l = Math.Cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b);
        var m = Math.Cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b);
        var s = Math.Cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);
        return new ActivityTerrainOklab(
            0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s,
            1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
            0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s,
            color.A);
    }

    private static readonly byte[] s_encodeLut = BuildEncodeLut();

    private static byte[] BuildEncodeLut()
    {
        var lut = new byte[4096];
        for (int i = 0; i < 4096; i++)
        {
            double x = i / 4095.0;
            double srgb = x <= 0.0031308 ? 12.92 * x : 1.055 * Math.Pow(x, 1.0 / 2.4) - 0.055;
            lut[i] = (byte)Math.Round(Math.Clamp(srgb, 0.0, 1.0) * 255.0);
        }
        return lut;
    }

    public Color ToColor()
    {
        var l_ = L + 0.3963377774 * A + 0.2158037573 * B;
        var m_ = L - 0.1055613458 * A - 0.0638541728 * B;
        var s_ = L - 0.0894841775 * A - 1.2914855480 * B;
        var ll = l_ * l_ * l_;
        var mm = m_ * m_ * m_;
        var ss = s_ * s_ * s_;
        var r = 4.0767416621 * ll - 3.3077115913 * mm + 0.2309699292 * ss;
        var g = -1.2684380046 * ll + 2.6097574011 * mm - 0.3413193965 * ss;
        var b = -0.0041960863 * ll - 0.7034186147 * mm + 1.7076147010 * ss;
        return Color.FromRgba(EncodeByte(r), EncodeByte(g), EncodeByte(b), ToByte(Alpha));
    }

    public ActivityTerrainOklab Mix(in ActivityTerrainOklab other, double t) => new(
        L + (other.L - L) * t, A + (other.A - A) * t, B + (other.B - B) * t, Alpha + (other.Alpha - Alpha) * t);

    public ActivityTerrainOklab Scale(double factor) => new(L * factor, A * factor, B * factor, Alpha);

    private static double Decode(double x) => x <= 0.04045 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4);

    private static byte EncodeByte(double x)
    {
        if (x <= 0.0) return 0;
        if (x >= 1.0) return 255;
        return s_encodeLut[(int)(x * 4095.0 + 0.5)];
    }

    private static byte ToByte(double unit) => (byte)Math.Round(Math.Clamp(unit, 0, 1) * 255.0);
}

internal static class ActivityTerrainMath
{
    public const int Days = 7;
    public const int Hours = 24;
    public const int Cells = Days * Hours;

    public const double BarSize = 0.8;
    public const double MaxBarHeight = 5.384;
    public const double Lift = 0.42;
    public const double FlatHeight = 0.0025;

    public const double FloorHalfX = 12.3;
    public const double FloorHalfZ = 3.8;
    public const double BandOuterX = -12.55;
    public const double BandOuterZ = 4.05;
    public const double DayLabelX = -13.25;
    public const double HourLabelZ = 4.55;

    public const double Distance = 42;
    public const double TopDistance = 160;
    public const double TargetHeight = 0.864;

    public const double RestYawDegrees = 32;
    public const double NarrowRestYawDegrees = 50;
    public const double RestPitchDegrees = 30;
    public const double PitchMinDegrees = 10;
    public const double PitchMaxDegrees = 84;
    public const double ZoomMin = 0.7;
    public const double ZoomMax = 2.8;
    public const double FlyZoom = 1.5;

    public const double KeyYawStepDegrees = 15;
    public const double KeyPitchStepDegrees = 8;
    public const double KeyZoomFactor = 1.25;
    public const double PinchSensitivity = 0.01;

    public const double IntroYawOffsetDegrees = -26;
    public const double IntroPitchDegrees = 76;
    public const double IntroZoom = 0.53;

    public const double NarrowWidth = 560;
    public const double WideWidth = 880;
    public const double PlotHeightRatio = 0.44;
    public const double PlotMinHeight = 280;
    public const double PlotMaxHeight = 460;

    public const double DayLabelSpacing = 30;
    public const double TopDayLabelSpacing = 18;
    public const double LongHourLabelSpacing = 58;

    public const double MetricDelayPerDay = 0.0122;
    public const double MetricDelayPerHour = 0.0107;
    public const double IntroDelayBase = 0.110;
    public const double IntroDelayPerDay = 0.0216;
    public const double IntroDelayPerHour = 0.026;

    public static readonly SpringSpec BarSpring = SpringSpec.FromPhysical(162, 26);
    public static readonly SpringSpec IntroBarSpring = SpringSpec.FromPhysical(60, 16);
    public static readonly SpringSpec IntroCameraSpring = SpringSpec.FromPhysical(7.6, 5.4);
    public static readonly SpringSpec LiftSpring = SpringSpec.FromPhysical(254, 33);
    public static readonly SpringSpec DimSpring = SpringSpec.FromPhysical(594, 52.5);
    public static readonly SpringSpec FitSpring = ShowpieceSprings.Critical(14);

    public const double DimAmount = 0.3;
    public const double LeftShade = 0.905;
    public const double RightShade = 0.890;

    private static readonly double[] s_pitchKnots = [10, 30, 39.5, 48.9, 58.4, 62.2, 65.7, 69.4, 84, 90];
    private static readonly double[] s_focalRatio = [869.0 / 801, 1, 768.0 / 801, 697.0 / 801, 621.0 / 801, 587.0 / 801, 559.0 / 801, 527.0 / 801, 499.0 / 801, 0.62];
    private static readonly double[] s_offsetX = [20.4 / 869, 16.3 / 801, 15.1 / 768, 12.3 / 697, 9.2 / 621, 7.8 / 587, 6.4 / 559, 4.4 / 527, 1.2 / 499, 0];
    private static readonly double[] s_offsetY = [10.5 / 869, -24.8 / 801, -27.0 / 768, -31.3 / 697, -28.5 / 621, -25.3 / 587, -21.7 / 559, -15.9 / 527, -4.5 / 499, 0];
    private static readonly double[] s_focalSlopes = PchipSlopes(s_pitchKnots, s_focalRatio);
    private static readonly double[] s_offsetXSlopes = PchipSlopes(s_pitchKnots, s_offsetX);
    private static readonly double[] s_offsetYSlopes = PchipSlopes(s_pitchKnots, s_offsetY);
    private static readonly int[] s_dayLabelSteps = [1, 2, 3, 6];

    public static double CellX(int hour) => hour - 11.5;
    public static double CellZ(int day) => day - 3;
    public static double Radians(double degrees) => degrees * Math.PI / 180;
    public static double RestYaw(bool narrow) => Radians(narrow ? NarrowRestYawDegrees : RestYawDegrees);
    public static ShowpieceVec3 RestTarget => new(0, TargetHeight, 0);

    public static ShowpieceOrbitPose RestPose(ActivityTerrainViewMode mode, bool narrow) => mode == ActivityTerrainViewMode.Top
        ? new ShowpieceOrbitPose { Yaw = 0, Pitch = Math.PI / 2, Zoom = 1, Distance = TopDistance, Target = RestTarget }
        : new ShowpieceOrbitPose { Yaw = RestYaw(narrow), Pitch = Radians(RestPitchDegrees), Zoom = 1, Distance = Distance, Target = RestTarget };

    public static double RestFocal(ShowpieceSize canvas, bool narrow)
    {
        var f = narrow
            ? Math.Min(1.709 * (canvas.Width - 36), 2.712 * (canvas.Height - 36))
            : Math.Min(1.535 * (canvas.Width - 52), 3.133 * (canvas.Height - 36));
        return Math.Max(1, f);
    }

    public static ShowpieceVector RestAnchorRatio(bool narrow) => narrow ? new ShowpieceVector(0.0428, -0.0529) : new ShowpieceVector(0.02036, -0.0310);

    public static ActivityTerrainFit PerspectiveFit(ShowpieceSize canvas, double pitch, bool narrow)
    {
        var degrees = pitch * 180 / Math.PI;
        var focal = RestFocal(canvas, narrow) * Pchip(s_pitchKnots, s_focalRatio, s_focalSlopes, degrees);
        var rest = RestAnchorRatio(narrow);
        var ox = Pchip(s_pitchKnots, s_offsetX, s_offsetXSlopes, degrees) * (rest.X / s_offsetX[1]);
        var oy = Pchip(s_pitchKnots, s_offsetY, s_offsetYSlopes, degrees) * (rest.Y / s_offsetY[1]);
        return new ActivityTerrainFit(focal / Distance, new ShowpieceVector(ox * focal, oy * focal));
    }

    public static ActivityTerrainFit TopFit(ShowpieceSize canvas)
    {
        var byWidth = (canvas.Width - 95) / (2 * FloorHalfX);
        var byHeight = (canvas.Height - 128.6) / (2 * FloorHalfZ);
        return new ActivityTerrainFit(Math.Max(1, Math.Min(byWidth, byHeight)), default);
    }

    public static ActivityTerrainFit Fit(ShowpieceSize canvas, double pitch, bool narrow, ActivityTerrainViewMode mode) =>
        mode == ActivityTerrainViewMode.Top ? TopFit(canvas) : PerspectiveFit(canvas, pitch, narrow);

    public static int DayLabelStep(double pxPerDay, bool top)
    {
        var minimum = top ? TopDayLabelSpacing : DayLabelSpacing;
        foreach (var step in s_dayLabelSteps)
        {
            if (pxPerDay * step >= minimum) return step;
        }
        return 6;
    }

    public static bool UsesLongHourLabels(double pxPerThreeHours) => pxPerThreeHours >= LongHourLabelSpacing;
    public static double MetricDelay(int day, int hour) => MetricDelayPerDay * day + MetricDelayPerHour * hour;
    public static double IntroDelay(int day, int hour) => IntroDelayBase + IntroDelayPerDay * day + IntroDelayPerHour * hour;
    public static double BarHeight(double value, double max) => max > 0 ? Math.Max(0, value) / max * MaxBarHeight : 0;

    public static ShowpieceVec3 CameraPosition(double yaw, double pitch, double distance, ShowpieceVec3 target)
    {
        var ground = Math.Cos(pitch) * distance;
        return new ShowpieceVec3(target.X - ground * Math.Sin(yaw), target.Y + Math.Sin(pitch) * distance, target.Z + ground * Math.Cos(yaw));
    }

    private static double[] PchipSlopes(double[] x, double[] y)
    {
        var n = x.Length;
        var d = new double[n];
        var delta = new double[n - 1];
        for (var i = 0; i < n - 1; i++) delta[i] = (y[i + 1] - y[i]) / (x[i + 1] - x[i]);
        d[0] = delta[0];
        d[n - 1] = delta[n - 2];
        for (var i = 1; i < n - 1; i++)
        {
            if (delta[i - 1] * delta[i] <= 0) d[i] = 0;
            else
            {
                var h0 = x[i] - x[i - 1];
                var h1 = x[i + 1] - x[i];
                var w1 = 2 * h1 + h0;
                var w2 = h1 + 2 * h0;
                d[i] = (w1 + w2) / (w1 / delta[i - 1] + w2 / delta[i]);
            }
        }
        return d;
    }

    internal static double Pchip(double[] x, double[] y, double[] d, double at)
    {
        if (double.IsNaN(at) || at <= x[0]) return y[0];
        var last = x.Length - 1;
        if (at >= x[last]) return y[last];
        var i = 0;
        while (at > x[i + 1]) i++;
        var h = x[i + 1] - x[i];
        var t = (at - x[i]) / h;
        var t2 = t * t;
        var t3 = t2 * t;
        return (2 * t3 - 3 * t2 + 1) * y[i] + (t3 - 2 * t2 + t) * h * d[i] + (-2 * t3 + 3 * t2) * y[i + 1] + (t3 - t2) * h * d[i + 1];
    }

    public static ActivityTerrainOklab LowColor(ArcDesignTokens tokens) =>
        ActivityTerrainOklab.FromColor(tokens.SurfaceMuted)
            .Mix(ActivityTerrainOklab.FromColor(tokens.BorderStrong), 0.5);

    public static Color ToneColor(ArcDesignTokens tokens, ActivityTerrainTone tone) => tone switch
    {
        ActivityTerrainTone.Neutral => ActivityTerrainOklab.FromColor(tokens.Foreground)
            .Mix(ActivityTerrainOklab.FromColor(tokens.Background), 0.15).ToColor(),
        ActivityTerrainTone.Success => tokens.Success,
        ActivityTerrainTone.Warning => tokens.Warning,
        ActivityTerrainTone.Danger => tokens.Danger,
        _ => tokens.Accent,
    };

    /// <summary>Builds the official seeded weekly dataset (Visits, Builds, Incidents — seed 20260302).</summary>
    public static IReadOnlyList<ActivityTerrainMetric> CreateSeededMetrics(uint seed = 20260302)
    {
        ReadOnlySpan<double> dayWeight = [1.00, 1.07, 1.10, 1.03, 0.89, 0.31, 0.26];
        ReadOnlySpan<double> buildDayWeight = [1.0, 1.03, 1.05, 1.0, 0.82, 0.08, 0.05];
        var random = new ShowpieceSeed(seed);

        var visits = new double[Cells];
        var builds = new double[Cells];
        var incidents = new double[Cells];

        for (int d = 0; d < Days; d++)
        {
            for (int h = 0; h < Hours; h++)
            {
                int i = d * Hours + h;
                double shape = Shape(h);
                double v = 4600 * dayWeight[d] * shape * Math.Exp(0.045 * random.NextGaussian());
                if (d >= 5) v *= 0.8 + 0.4 * shape;
                visits[i] = Math.Round(v);

                double buildShape = Math.Exp(-Math.Pow((h - 14.8) / 3.2, 2));
                builds[i] = Math.Round(33 * buildDayWeight[d] * buildShape * Math.Exp(0.18 * random.NextGaussian()));

                incidents[i] = Math.Round(2.2 * dayWeight[d] * shape * Math.Exp(0.35 * random.NextGaussian()));
            }
        }

        // Wednesday afternoon incident spike (14:00–16:00)
        incidents[2 * Hours + 14] += 620;
        incidents[2 * Hours + 15] += 280;
        incidents[2 * Hours + 16] += 110;

        var prevVisits = MakePrevious(visits, random, 0.06, 0.07);
        var prevBuilds = MakePrevious(builds, random, 0.06, 0.07);
        var prevIncidents = MakePrevious(incidents, random, 0.15, 0.2);

        return
        [
            new ActivityTerrainMetric("visits", "Visits", "visits", ToDaySeries(visits), ActivityTerrainTone.Accent, true, prevVisits),
            new ActivityTerrainMetric("builds", "Builds", "builds", ToDaySeries(builds), ActivityTerrainTone.Accent, true, prevBuilds),
            new ActivityTerrainMetric("incidents", "Incidents", "incidents", ToDaySeries(incidents), ActivityTerrainTone.Danger, false, prevIncidents),
        ];
    }

    public static IReadOnlyList<ActivityDaySeries> ToDaySeries(double[] values)
    {
        string[] abbr = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];
        var list = new ActivityDaySeries[Days];
        for (int d = 0; d < Days; d++)
        {
            var row = new double[Hours];
            Array.Copy(values, d * Hours, row, 0, Hours);
            list[d] = new ActivityDaySeries(abbr[d], row);
        }
        return list;
    }

    private static double Shape(int h) =>
        0.035 + 0.88 * Math.Exp(-Math.Pow((h - 10.4) / 2.1, 2))
              + 0.82 * Math.Exp(-Math.Pow((h - 15.2) / 2.5, 2))
              + 0.20 * Math.Exp(-Math.Pow((h - 20.8) / 1.9, 2));

    private static double[] MakePrevious(double[] values, ShowpieceSeed random, double mean, double deviation)
    {
        var previous = new double[values.Length];
        for (int i = 0; i < values.Length; i++)
        {
            double growth = mean + deviation * random.NextGaussian();
            previous[i] = Math.Round(values[i] / Math.Max(0.2, 1 + growth));
        }
        return previous;
    }
}

internal sealed class ActivityTerrainSummaryData
{
    public double[] Values { get; } = new double[ActivityTerrainMath.Cells];
    public double[]? PreviousValues { get; private set; }
    public double[] DayTotals { get; } = new double[ActivityTerrainMath.Days];
    public double Total { get; private set; }
    public double? PreviousTotal { get; private set; }
    public double? DeltaFraction { get; private set; }
    public double Max { get; private set; }
    public int BusiestDay { get; private set; }
    public double WorkingHoursShare { get; private set; }
    public (int Day, int Hour, double Value)[] Peaks { get; private set; } = [];

    public void Compute(IReadOnlyList<ActivityDaySeries> days, double[]? previousValues, int peakCount = 3)
    {
        Array.Clear(Values);
        Array.Clear(DayTotals);
        Total = 0;
        Max = 0;
        double workingTotal = 0;

        for (int d = 0; d < Math.Min(ActivityTerrainMath.Days, days.Count); d++)
        {
            var hours = days[d].Hours;
            double daySum = 0;
            for (int h = 0; h < Math.Min(ActivityTerrainMath.Hours, hours.Count); h++)
            {
                double v = Math.Max(0, hours[h]);
                Values[d * ActivityTerrainMath.Hours + h] = v;
                daySum += v;
                if (v > Max) Max = v;
                if (d <= 4 && h >= 9 && h < 17) workingTotal += v;
            }
            DayTotals[d] = daySum;
            Total += daySum;
        }

        BusiestDay = 0;
        for (int d = 1; d < ActivityTerrainMath.Days; d++)
        {
            if (DayTotals[d] > DayTotals[BusiestDay]) BusiestDay = d;
        }

        WorkingHoursShare = Total > 0 ? workingTotal / Total : 0;

        PreviousValues = previousValues is { Length: >= ActivityTerrainMath.Cells } ? previousValues : null;
        if (PreviousValues is not null)
        {
            double prev = 0;
            for (int i = 0; i < ActivityTerrainMath.Cells; i++) prev += Math.Max(0, PreviousValues[i]);
            PreviousTotal = prev;
            DeltaFraction = prev > 0 ? (Total - prev) / prev : null;
        }
        else
        {
            PreviousTotal = null;
            DeltaFraction = null;
        }

        var cells = new List<(int Day, int Hour, double Value)>(ActivityTerrainMath.Cells);
        for (int i = 0; i < ActivityTerrainMath.Cells; i++)
        {
            var c = ActivityTerrainCell.FromIndex(i);
            cells.Add((c.Day, c.Hour, Values[i]));
        }
        cells.Sort(static (a, b) => b.Value.CompareTo(a.Value));
        Peaks = cells.Take(Math.Max(1, peakCount)).ToArray();
    }
}
