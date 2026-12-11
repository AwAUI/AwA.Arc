using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc;

/// <summary>Curve interpolation mode for <see cref="BrushChart"/> series.</summary>
public enum BrushCurveMode
{
    /// <summary>Fritsch–Carlson monotone cubic Bezier curves that never overshoot local extrema.</summary>
    Smooth,

    /// <summary>Crisp straight segments between observations.</summary>
    Linear,
}

/// <summary>Quick time-range preset displayed in the <see cref="BrushChart"/> header.</summary>
/// <param name="Label">Short pill label such as "7D", "30D", "90D", or "All".</param>
/// <param name="Span">Duration anchored to the end of the dataset; null selects the full range unless fractions are provided.</param>
/// <param name="StartFraction">Optional explicit normalized start fraction [0..1].</param>
/// <param name="EndFraction">Optional explicit normalized end fraction [0..1].</param>
public sealed record BrushTimePreset(
    string Label,
    TimeSpan? Span = null,
    double? StartFraction = null,
    double? EndFraction = null)
{
    /// <summary>Creates a trailing day-span preset (e.g., <c>Days(30)</c> → "30D").</summary>
    public static BrushTimePreset Days(int days, string? label = null)
        => new(label ?? $"{days}D", TimeSpan.FromDays(Math.Max(1, days)));

    /// <summary>Creates a trailing month-span preset (~30.44 days per month, e.g., <c>Months(6)</c> → "6M").</summary>
    public static BrushTimePreset Months(int months, string? label = null)
        => new(label ?? $"{months}M", TimeSpan.FromDays(Math.Max(1, months) * 30.44));

    /// <summary>Creates a full-domain reset preset.</summary>
    public static BrushTimePreset All(string label = "All")
        => new(label, Span: null, StartFraction: 0.0, EndFraction: 1.0);
}

/// <summary>Clean gridline values for a <see cref="BrushChart"/> value axis.</summary>
public readonly record struct BrushTickSet(double Min, double Max, double Step, double[] Ticks)
{
    public static readonly BrushTickSet Default = BrushChartMath.TopFromZero(100.0);
}

/// <summary>Centred 7-point moving average and double-smoothed low/high envelope (matching TKCode.Arc).</summary>
public readonly record struct BrushSmoothedPoint(double Value, double Low, double High);

/// <summary>
/// Pure algorithmic, decimation, monotone-cubic curve, calendar-axis, nice-tick, and zero-allocation
/// spring-physics helpers for <see cref="BrushChart"/> (1:1 port of TKCode.Arc's BrushChart &amp; _Foundation).
/// </summary>
public static class BrushChartMath
{
    /// <summary>Default focus plot height in logical pixels (matching TKCode.Arc <c>BrushChart.PlotHeight = 240</c>).</summary>
    public const float DefaultPlotHeight = 240f;

    /// <summary>Default overview minimap height in logical pixels (matching TKCode.Arc <c>BrushChart.OverviewHeight = 52</c>).</summary>
    public const float DefaultOverviewHeight = 52f;

    /// <summary>Right-hand value axis gutter width in logical pixels (matching <c>BrushChartToken.GutterWidth = 44</c>).</summary>
    public const double GutterWidth = 44.0;

    /// <summary>Bottom date axis row height in logical pixels (matching <c>BrushChartToken.AxisRowHeight = 28</c>).</summary>
    public const double AxisRowHeight = 28.0;

    /// <summary>Top headroom inside the focus plot reserved for event pins and labels (matching <c>BrushChart.Top = 28</c>).</summary>
    public const double PlotTop = 28.0;

    /// <summary>Vertical gap between the focus date axis and the overview minimap strip (<c>BrushChartToken.OverviewMargin.Top = 8</c>).</summary>
    public const double OverviewGap = 8.0;

    /// <summary>Overview strip and window corner radius in logical pixels (<c>BrushChartOverview.Radius = 10</c>).</summary>
    public const double OverviewCornerRadius = 10.0;

    /// <summary>Hit radius around left/right overview handles in logical pixels (<c>BrushChartOverview.Grip = 14</c>).</summary>
    public const double HandleHitRadius = 14.0;

    /// <summary>Tooltip offset from cursor/point anchor in logical pixels (<c>BrushChart.TipGap = 14</c>).</summary>
    public const double TipGap = 14.0;

    /// <summary>Milliseconds in one UTC day.</summary>
    public const double DayMs = 86_400_000.0;

    /// <summary>Milliseconds in one hour.</summary>
    public const double HourMs = 3_600_000.0;

    /// <summary>Milliseconds in one minute.</summary>
    public const double MinuteMs = 60_000.0;

    /// <summary>Window glide and Y-axis rescaling spring (<c>visualDuration = 0.4, bounce = 0</c>, matching TKCode.Arc <c>Settle</c>).</summary>
    public static readonly SpringSpec SettleSpring = SpringSpec.FromVisual(0.4, 0.0);

    /// <summary>Floating tooltip follow spring (<c>visualDuration = 0.26, bounce = 0.12</c>, matching TKCode.Arc <c>ChartTooltip.Follow</c>).</summary>
    public static readonly SpringSpec FollowSpring = SpringSpec.FromVisual(0.26, 0.12);

    /// <summary>Mount reveal clip spring (<c>visualDuration = 0.85, bounce = 0</c>).</summary>
    public static readonly SpringSpec RevealSpring = SpringSpec.FromVisual(0.85, 0.0);

    private static readonly double[] s_niceFactors = [1.0, 2.0, 2.5, 5.0, 10.0];
    private static readonly double[] s_neutralSteps = [0.34, 0.22, 0.28, 0.16];
    private static readonly CultureInfo s_enUs = global::AwA.Arc.ArcCulture.Get("en-US");

    public static double ToMs(DateTimeOffset time) => time.ToUnixTimeMilliseconds();

    public static DateTimeOffset FromMs(double ms)
    {
        if (!double.IsFinite(ms)) return DateTimeOffset.UnixEpoch;
        long clamped = Math.Clamp((long)Math.Round(ms), DateTimeOffset.MinValue.ToUnixTimeMilliseconds(), DateTimeOffset.MaxValue.ToUnixTimeMilliseconds());
        return DateTimeOffset.FromUnixTimeMilliseconds(clamped);
    }

    /// <summary>Resolves the series color: <c>Series1..Series4</c> then OKLab neutral ramp.</summary>
    public static Color SeriesColor(int index, ArcDesignTokens tokens) => index switch
    {
        0 => tokens.Series1,
        1 => tokens.Series2,
        2 => tokens.Series3,
        3 => tokens.Series4,
        _ => Oklch.MixOklab(tokens.Surface, tokens.Foreground, s_neutralSteps[(index - 4) % s_neutralSteps.Length]),
    };

    /// <summary>Clean gridlines from zero with steps of 1, 2, 2.5, or 5 × 10ⁿ in at most <paramref name="maxRows"/> rows (TKCode.Arc 1:1).</summary>
    public static BrushTickSet TopFromZero(double high, int maxRows = 4)
    {
        double hi = double.IsFinite(high) ? Math.Max(high, 1.0) : 1.0;
        double magnitude = Math.Pow(10.0, Math.Floor(Math.Log10(hi / Math.Max(1, maxRows))));
        for (int f = 0; f < s_niceFactors.Length; f++)
        {
            double step = s_niceFactors[f] * magnitude;
            double top = Math.Ceiling(hi / step) * step;
            if (top / step <= maxRows + 1e-9)
            {
                int count = (int)Math.Round(top / step) + 1;
                var ticks = new double[count];
                for (int i = 0; i < count; i++)
                {
                    ticks[i] = Clean(i * step);
                }
                return new BrushTickSet(0.0, Clean(top), Clean(step), ticks);
            }
        }
        return new BrushTickSet(0.0, hi, hi / Math.Max(1, maxRows), [0.0, hi]);
    }

    /// <summary>Nice gridlines covering [<paramref name="low"/>, <paramref name="high"/>] (from 0 unless data dips negative).</summary>
    public static BrushTickSet NiceTicks(double low, double high, int maxRows = 4)
    {
        if (low >= 0.0)
        {
            return TopFromZero(high, maxRows);
        }
        double lo = double.IsFinite(low) ? Math.Min(0.0, low) : 0.0;
        double hi = double.IsFinite(high) ? Math.Max(high, lo + 1.0) : lo + 1.0;
        double span = hi - lo;
        double magnitude = Math.Pow(10.0, Math.Floor(Math.Log10(span / Math.Max(1, maxRows))));
        for (int f = 0; f < s_niceFactors.Length; f++)
        {
            double step = s_niceFactors[f] * magnitude;
            double bottom = Math.Floor(lo / step) * step;
            double top = Math.Ceiling(hi / step) * step;
            if ((top - bottom) / step <= maxRows + 1e-9)
            {
                int count = (int)Math.Round((top - bottom) / step) + 1;
                var ticks = new double[count];
                for (int i = 0; i < count; i++)
                {
                    ticks[i] = Clean(bottom + i * step);
                }
                return new BrushTickSet(Clean(bottom), Clean(top), Clean(step), ticks);
            }
        }
        return new BrushTickSet(lo, hi, hi - lo, [lo, hi]);
    }

    /// <summary>Rounds away IEEE-754 noise (e.g. 0.30000000000000004 → 0.3).</summary>
    public static double Clean(double value)
    {
        if (value == 0.0 || !double.IsFinite(value))
        {
            return value == 0.0 ? 0.0 : value;
        }
        int digits = (int)Math.Ceiling(Math.Log10(Math.Abs(value)));
        int places = Math.Clamp(12 - digits, 0, 15);
        return Math.Round(value, places);
    }

    /// <summary>Compact value-axis formatter (e.g., 1.2K, 3.5M, 250, 0) matching TKCode.Arc.</summary>
    public static string FormatCompactTick(double value)
    {
        if (!double.IsFinite(value)) return "0";
        double abs = Math.Abs(value);
        if (abs >= 1_000_000_000.0) return (value / 1_000_000_000.0).ToString("0.#", s_enUs) + "B";
        if (abs >= 1_000_000.0) return (value / 1_000_000.0).ToString("0.#", s_enUs) + "M";
        if (abs >= 10_000.0) return (value / 1_000.0).ToString("0", s_enUs) + "K";
        if (abs >= 1_000.0) return (value / 1_000.0).ToString("0.#", s_enUs) + "K";
        if (abs >= 10.0) return value.ToString("0.#", s_enUs);
        return value.ToString("0.##", s_enUs);
    }

    /// <summary>
    /// Computes adaptive calendar X-axis ticks fitting <paramref name="width"/> (at most one label per ~76 px):
    /// minutes/hours for sub-day spans, days/weeks (Monday-aligned), months (printing year on Jan), and years.
    /// </summary>
    public static void ComputeTimeTicks(double startMs, double endMs, double width, List<(double TimeMs, string Label)> output)
    {
        output.Clear();
        if (!double.IsFinite(startMs) || !double.IsFinite(endMs) || endMs <= startMs || width <= 8.0)
        {
            return;
        }

        double room = Math.Max(2.0, Math.Floor(width / 76.0));
        double span = endMs - startMs;

        // Sub-day spans: minutes & hours
        if (span < DayMs * 2.0)
        {
            ReadOnlySpan<double> subSteps =
            [
                MinuteMs, 5 * MinuteMs, 15 * MinuteMs, 30 * MinuteMs,
                HourMs, 2 * HourMs, 3 * HourMs, 6 * HourMs, 12 * HourMs,
            ];
            for (int i = 0; i < subSteps.Length; i++)
            {
                double step = subSteps[i];
                if (span / step > room) continue;
                double t = Math.Ceiling(startMs / step) * step;
                for (; t <= endMs; t += step)
                {
                    var dt = FromMs(t).UtcDateTime;
                    string label = step < HourMs
                        ? dt.ToString("HH:mm", s_enUs)
                        : (dt.Hour == 0 ? dt.ToString("MMM d", s_enUs) : dt.ToString("HH:mm", s_enUs));
                    output.Add((t, label));
                }
                if (output.Count > 0) return;
            }
        }

        // Days and weeks (1, 2, 7, 14 days — weeks land on Monday UTC, matching TKCode.Arc ChartTime.Ticks)
        ReadOnlySpan<int> daySteps = [1, 2, 7, 14];
        for (int i = 0; i < daySteps.Length; i++)
        {
            int days = daySteps[i];
            if (span / (days * DayMs) > room)
            {
                continue;
            }
            double t = Math.Ceiling(startMs / DayMs) * DayMs;
            if (days >= 7)
            {
                while (FromMs(t).UtcDateTime.DayOfWeek != DayOfWeek.Monday)
                {
                    t += DayMs;
                }
            }
            for (; t <= endMs; t += days * DayMs)
            {
                output.Add((t, FromMs(t).UtcDateTime.ToString("MMM d", s_enUs)));
            }
            return;
        }

        // Months, quarters, half-years, years (Jan prints "yyyy", other months print "MMM")
        ReadOnlySpan<int> monthSteps = [1, 2, 3, 6, 12];
        for (int i = 0; i < monthSteps.Length; i++)
        {
            int months = monthSteps[i];
            if (span / (months * 30.44 * DayMs) > room)
            {
                continue;
            }
            var first = FromMs(startMs).UtcDateTime;
            int y = first.Year;
            int m = first.Month - 1 + (first.Day > 1 || first.TimeOfDay > TimeSpan.Zero ? 1 : 0);
            while (true)
            {
                y += m / 12;
                m %= 12;
                if (y > 9999) break;
                double t = ToMs(new DateTimeOffset(y, m + 1, 1, 0, 0, 0, TimeSpan.Zero));
                if (t > endMs) break;
                if (m % months == 0)
                {
                    var dt = FromMs(t).UtcDateTime;
                    output.Add((t, m == 0 ? dt.ToString("yyyy", s_enUs) : dt.ToString("MMM", s_enUs)));
                }
                m += 1;
            }
            return;
        }

        // Multi-year spans
        int startYear = FromMs(startMs).UtcDateTime.Year + 1;
        int endYear = Math.Min(9999, FromMs(endMs).UtcDateTime.Year);
        int yearStep = Math.Max(1, (int)Math.Ceiling((endYear - startYear + 1) / room));
        for (int y = startYear; y <= endYear; y += yearStep)
        {
            double t = ToMs(new DateTimeOffset(y, 1, 1, 0, 0, 0, TimeSpan.Zero));
            if (t <= endMs)
            {
                output.Add((t, y.ToString(s_enUs)));
            }
        }
    }

    /// <summary>
    /// Computes TKCode.Arc's centred 7-point moving average and double-smoothed low-to-high band envelope.
    /// </summary>
    public static BrushSmoothedPoint[] SmoothSeries(ReadOnlySpan<double> values)
    {
        int count = values.Length;
        if (count == 0) return Array.Empty<BrushSmoothedPoint>();

        var raw = new BrushSmoothedPoint[count];
        for (int i = 0; i < count; i++)
        {
            double sum = 0.0;
            double low = double.PositiveInfinity;
            double high = double.NegativeInfinity;
            int n = 0;
            int start = Math.Max(0, i - 3);
            int end = Math.Min(count - 1, i + 3);
            for (int at = start; at <= end; at++)
            {
                double v = values[at];
                if (!double.IsFinite(v)) continue;
                sum += v;
                if (v < low) low = v;
                if (v > high) high = v;
                n++;
            }
            raw[i] = n > 0
                ? new BrushSmoothedPoint(sum / n, low, high)
                : new BrushSmoothedPoint(0.0, 0.0, 0.0);
        }

        var result = new BrushSmoothedPoint[count];
        for (int i = 0; i < count; i++)
        {
            double lowSum = 0.0;
            double highSum = 0.0;
            int n = 0;
            int start = Math.Max(0, i - 3);
            int end = Math.Min(count - 1, i + 3);
            for (int at = start; at <= end; at++)
            {
                lowSum += raw[at].Low;
                highSum += raw[at].High;
                n++;
            }
            result[i] = n > 0
                ? new BrushSmoothedPoint(raw[i].Value, lowSum / n, highSum / n)
                : raw[i];
        }
        return result;
    }

    /// <summary>
    /// Computes TKCode.Arc's density crossfade factor in [0, 1]: 0 below ~2.75 px/point (trend + band),
    /// 1 above ~4.25 px/point (full raw line + area wash).
    /// </summary>
    public static double DetailFactor(
        int pointCount,
        double firstMs,
        double lastMs,
        double viewStartMs,
        double viewEndMs,
        double plotWidth)
    {
        if (pointCount < 2 || plotWidth <= 0.0 || lastMs <= firstMs)
        {
            return 1.0;
        }
        double pxPerPoint = plotWidth * (lastMs - firstMs) / (pointCount - 1) / Math.Max(1.0, viewEndMs - viewStartMs);
        return Math.Clamp((pxPerPoint - 2.75) / 1.5, 0.0, 1.0);
    }

    /// <summary>Binary search returning the first index where <c>sortedTimes[i] >= targetMs</c>.</summary>
    public static int LowerBound(ReadOnlySpan<double> sortedTimes, double targetMs)
    {
        int low = 0;
        int high = sortedTimes.Length;
        while (low < high)
        {
            int mid = (low + high) >> 1;
            if (sortedTimes[mid] < targetMs)
            {
                low = mid + 1;
            }
            else
            {
                high = mid;
            }
        }
        return low;
    }

    /// <summary>Finds the nearest index in <c>[from, to)</c> to <paramref name="targetMs"/> in O(log N) time.</summary>
    public static int NearestIndex(ReadOnlySpan<double> sortedTimes, double targetMs, int from, int to)
    {
        if (sortedTimes.Length == 0 || to <= from)
        {
            return -1;
        }
        int clampedFrom = Math.Clamp(from, 0, sortedTimes.Length - 1);
        int clampedTo = Math.Clamp(to, clampedFrom + 1, sortedTimes.Length);
        if (clampedTo - clampedFrom == 1)
        {
            return clampedFrom;
        }
        int at = Math.Clamp(LowerBound(sortedTimes, targetMs), clampedFrom + 1, clampedTo - 1);
        int nearest = (targetMs - sortedTimes[at - 1]) < (sortedTimes[at] - targetMs) ? at - 1 : at;
        return Math.Clamp(nearest, clampedFrom, clampedTo - 1);
    }

    /// <summary>
    /// Maps visible series points to pixel coordinates into <paramref name="output"/> with zero allocations.
    /// When the visible count exceeds <c>plotWidth * budgetMultiplier</c>, applies single-pass pixel-bucket
    /// min/max decimation so every spike and trough survives while capping vertices to at most <c>2 * plotWidth</c>.
    /// </summary>
    public static int DecimateMinMax(
        ReadOnlySpan<double> times,
        ReadOnlySpan<double> values,
        int from,
        int to,
        double viewStartMs,
        double viewEndMs,
        double plotX,
        double plotWidth,
        double yMin,
        double yMax,
        double plotTop,
        double plotBottom,
        List<Point> output,
        double budgetMultiplier = 2.0)
    {
        output.Clear();
        int count = to - from;
        if (count <= 0 || plotWidth <= 0.0 || times.Length == 0 || values.Length == 0)
        {
            return 0;
        }

        double timeSpan = Math.Max(1.0, viewEndMs - viewStartMs);
        double invTimeSpan = plotWidth / timeSpan;
        double ySpan = Math.Max(1e-9, yMax - yMin);
        double invYSpan = (plotBottom - plotTop) / ySpan;

        float MapX(double t) => (float)(plotX + (t - viewStartMs) * invTimeSpan);
        float MapY(double v) => (float)(plotBottom - (v - yMin) * invYSpan);

        double budget = Math.Max(32.0, plotWidth * budgetMultiplier);
        if (count <= budget)
        {
            if (output.Capacity < count) output.Capacity = count;
            for (int i = from; i < to; i++)
            {
                double v = values[i];
                if (!double.IsFinite(v)) continue;
                output.Add(new Point(MapX(times[i]), MapY(v)));
            }
            return output.Count;
        }

        int estBuckets = Math.Max(64, (int)Math.Ceiling(plotWidth) * 2 + 8);
        if (output.Capacity < estBuckets) output.Capacity = estBuckets;

        int column = int.MinValue;
        int low = -1;
        int high = -1;

        for (int i = from; i < to; i++)
        {
            double v = values[i];
            if (!double.IsFinite(v)) continue;
            int col = (int)Math.Floor((times[i] - viewStartMs) * invTimeSpan);
            if (col != column)
            {
                if (low >= 0)
                {
                    int a = low < high ? low : high;
                    int b = low < high ? high : low;
                    output.Add(new Point(MapX(times[a]), MapY(values[a])));
                    if (b != a)
                    {
                        output.Add(new Point(MapX(times[b]), MapY(values[b])));
                    }
                }
                column = col;
                low = high = i;
                continue;
            }
            if (v < values[low]) low = i;
            if (v > values[high]) high = i;
        }
        if (low >= 0)
        {
            int a = low < high ? low : high;
            int b = low < high ? high : low;
            output.Add(new Point(MapX(times[a]), MapY(values[a])));
            if (b != a)
            {
                output.Add(new Point(MapX(times[b]), MapY(values[b])));
            }
        }
        return output.Count;
    }

    /// <summary>
    /// Computes Fritsch–Carlson monotone cubic tangents (dy/dx) for arbitrarily spaced screen points
    /// so Bezier curves never overshoot local extrema.
    /// </summary>
    public static void ComputeMonotoneTangents(ReadOnlySpan<Point> points, Span<double> slopes, Span<double> tangents)
    {
        int n = points.Length;
        if (n < 2)
        {
            if (n == 1) tangents[0] = 0.0;
            return;
        }
        int last = n - 1;
        for (int i = 0; i < last; i++)
        {
            double dx = points[i + 1].X - points[i].X;
            slopes[i] = Math.Abs(dx) > 1e-6 ? (points[i + 1].Y - points[i].Y) / dx : 0.0;
        }
        if (last == 1)
        {
            tangents[0] = slopes[0];
            tangents[1] = slopes[0];
            return;
        }

        for (int i = 1; i < last; i++)
        {
            double s0 = slopes[i - 1];
            double s1 = slopes[i];
            if (s0 == 0.0 || s1 == 0.0 || (s0 > 0.0) != (s1 > 0.0))
            {
                tangents[i] = 0.0;
            }
            else
            {
                double dx0 = Math.Max(1e-6, points[i].X - points[i - 1].X);
                double dx1 = Math.Max(1e-6, points[i + 1].X - points[i].X);
                double w1 = 2.0 * dx1 + dx0;
                double w2 = dx1 + 2.0 * dx0;
                double m = (w1 + w2) / (w1 / s0 + w2 / s1);
                double limit = 3.0 * Math.Min(Math.Abs(s0), Math.Abs(s1));
                tangents[i] = double.IsFinite(m) ? Math.Clamp(m, -limit, limit) : 0.0;
            }
        }

        tangents[0] = (3.0 * slopes[0] - tangents[1]) * 0.5;
        if ((tangents[0] > 0.0) != (slopes[0] > 0.0)) tangents[0] = 0.0;
        else if (Math.Abs(tangents[0]) > 3.0 * Math.Abs(slopes[0])) tangents[0] = 3.0 * slopes[0];

        tangents[last] = (3.0 * slopes[last - 1] - tangents[last - 1]) * 0.5;
        if ((tangents[last] > 0.0) != (slopes[last - 1] > 0.0)) tangents[last] = 0.0;
        else if (Math.Abs(tangents[last]) > 3.0 * Math.Abs(slopes[last - 1])) tangents[last] = 3.0 * slopes[last - 1];
    }

    /// <summary>
    /// Builds a stroke <see cref="VectorPath"/> using Fritsch–Carlson monotone cubic Beziers (when smooth and sparse)
    /// or crisp line segments (when linear or dense pixel-decimated).
    /// </summary>
    public static VectorPath? BuildLinePath(
        ReadOnlySpan<Point> points,
        BrushCurveMode mode,
        ref double[] slopeScratch,
        ref double[] tangentScratch)
    {
        int n = points.Length;
        if (n < 2) return null;

        var pb = new PathBuilder();
        pb.MoveTo(points[0]);

        bool useCubic = mode == BrushCurveMode.Smooth && n >= 3 && n <= 480;
        if (!useCubic)
        {
            for (int i = 1; i < n; i++)
            {
                pb.LineTo(points[i]);
            }
            return pb.ToPath();
        }

        if (slopeScratch.Length < n) slopeScratch = new double[Math.Max(n, 256)];
        if (tangentScratch.Length < n) tangentScratch = new double[Math.Max(n, 256)];
        ComputeMonotoneTangents(points, slopeScratch.AsSpan(0, n - 1), tangentScratch.AsSpan(0, n));

        for (int i = 0; i < n - 1; i++)
        {
            var p0 = points[i];
            var p1 = points[i + 1];
            double dx = p1.X - p0.X;
            if (dx <= 1e-4)
            {
                pb.LineTo(p1);
                continue;
            }
            double third = dx / 3.0;
            float minY = MathF.Min(p0.Y, p1.Y);
            float maxY = MathF.Max(p0.Y, p1.Y);
            float c1y = Math.Clamp((float)(p0.Y + tangentScratch[i] * third), minY, maxY);
            float c2y = Math.Clamp((float)(p1.Y - tangentScratch[i + 1] * third), minY, maxY);
            pb.CubicTo(
                new Point((float)(p0.X + third), c1y),
                new Point((float)(p1.X - third), c2y),
                p1);
        }
        return pb.ToPath();
    }

    /// <summary>Builds a closed area-under-curve <see cref="VectorPath"/> down to <paramref name="baselineY"/>.</summary>
    public static VectorPath? BuildAreaPath(
        ReadOnlySpan<Point> points,
        float baselineY,
        BrushCurveMode mode,
        ref double[] slopeScratch,
        ref double[] tangentScratch)
    {
        int n = points.Length;
        if (n < 2) return null;

        var pb = new PathBuilder();
        pb.MoveTo(points[0]);

        bool useCubic = mode == BrushCurveMode.Smooth && n >= 3 && n <= 480;
        if (!useCubic)
        {
            for (int i = 1; i < n; i++)
            {
                pb.LineTo(points[i]);
            }
        }
        else
        {
            if (slopeScratch.Length < n) slopeScratch = new double[Math.Max(n, 256)];
            if (tangentScratch.Length < n) tangentScratch = new double[Math.Max(n, 256)];
            ComputeMonotoneTangents(points, slopeScratch.AsSpan(0, n - 1), tangentScratch.AsSpan(0, n));

            for (int i = 0; i < n - 1; i++)
            {
                var p0 = points[i];
                var p1 = points[i + 1];
                double dx = p1.X - p0.X;
                if (dx <= 1e-4)
                {
                    pb.LineTo(p1);
                    continue;
                }
                double third = dx / 3.0;
                float minY = MathF.Min(p0.Y, p1.Y);
                float maxY = MathF.Max(p0.Y, p1.Y);
                float c1y = Math.Clamp((float)(p0.Y + tangentScratch[i] * third), minY, maxY);
                float c2y = Math.Clamp((float)(p1.Y - tangentScratch[i + 1] * third), minY, maxY);
                pb.CubicTo(
                    new Point((float)(p0.X + third), c1y),
                    new Point((float)(p1.X - third), c2y),
                    p1);
            }
        }

        pb.LineTo(points[n - 1].X, baselineY);
        pb.LineTo(points[0].X, baselineY);
        pb.Close();
        return pb.ToPath();
    }

    /// <summary>Builds a closed low-to-high trend band <see cref="VectorPath"/>.</summary>
    public static VectorPath? BuildBandPath(ReadOnlySpan<Point> high, ReadOnlySpan<Point> low)
    {
        if (high.Length < 2 || low.Length < 2) return null;
        var pb = new PathBuilder();
        pb.MoveTo(high[0]);
        for (int i = 1; i < high.Length; i++)
        {
            pb.LineTo(high[i]);
        }
        for (int i = low.Length - 1; i >= 0; i--)
        {
            pb.LineTo(low[i]);
        }
        pb.Close();
        return pb.ToPath();
    }

    /// <summary>Standard fast-out cubic easing matching Arc's standard curve.</summary>
    public static double EaseStandard(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        double inv = 1.0 - t;
        return 1.0 - inv * inv * inv;
    }

    /// <summary>Zero-allocation closed-form scalar spring preserving velocity on retarget.</summary>
    internal struct ScalarSpring
    {
        public double Value;
        public double Velocity;
        public double Target;
        private double _start;
        private double _startVel;
        private double _elapsed;
        private double _restDelta;
        private SpringSpec _spec;
        public bool IsAnimating;

        public ScalarSpring(double initial)
        {
            Value = initial;
            Target = initial;
            Velocity = 0.0;
            _start = initial;
            _startVel = 0.0;
            _elapsed = 0.0;
            _restDelta = 0.0005;
            _spec = SettleSpring;
            IsAnimating = false;
        }

        public void Jump(double value)
        {
            Value = value;
            Target = value;
            Velocity = 0.0;
            IsAnimating = false;
        }

        public bool AnimateTo(double target, SpringSpec spec, bool allowMotion, double minRestDelta = 0.0005)
        {
            if (!allowMotion)
            {
                Jump(target);
                return false;
            }
            double dist = Math.Abs(Value - target);
            if (dist <= minRestDelta && Math.Abs(Velocity) <= minRestDelta * 4.0)
            {
                Jump(target);
                return false;
            }
            Target = target;
            _start = Value;
            _startVel = Velocity;
            _elapsed = 0.0;
            _restDelta = Math.Max(minRestDelta, dist * 0.0005);
            _spec = spec;
            IsAnimating = true;
            return true;
        }

        public bool Advance(double dt)
        {
            if (!IsAnimating) return false;
            _elapsed += dt;
            double x0 = _start - Target;
            var (x, v) = SpringSolver.Evaluate(_spec, x0, _startVel, _elapsed);
            Value = Target + x;
            Velocity = v;
            double speedLimit = _restDelta * 2.0 / 0.016;
            if (Math.Abs(x) <= _restDelta && Math.Abs(v) <= speedLimit)
            {
                Value = Target;
                Velocity = 0.0;
                IsAnimating = false;
                return false;
            }
            return true;
        }
    }

    /// <summary>Zero-allocation closed-form 2-component spring (for brush window Start/End and tooltip X/Y).</summary>
    internal struct SpringPair
    {
        public double X;
        public double Y;
        public double TargetX;
        public double TargetY;
        private double _vx;
        private double _vy;
        private double _startX;
        private double _startY;
        private double _startVx;
        private double _startVy;
        private double _elapsed;
        private double _restDelta;
        private SpringSpec _spec;
        public bool IsAnimating;

        public SpringPair(double x, double y)
        {
            X = x;
            Y = y;
            TargetX = x;
            TargetY = y;
            _vx = 0.0;
            _vy = 0.0;
            _startX = x;
            _startY = y;
            _startVx = 0.0;
            _startVy = 0.0;
            _elapsed = 0.0;
            _restDelta = 0.001;
            _spec = SettleSpring;
            IsAnimating = false;
        }

        public void Jump(double x, double y)
        {
            X = x;
            Y = y;
            TargetX = x;
            TargetY = y;
            _vx = 0.0;
            _vy = 0.0;
            IsAnimating = false;
        }

        public bool AnimateTo(double targetX, double targetY, SpringSpec spec, bool allowMotion, double minRestDelta = 0.001)
        {
            if (!allowMotion)
            {
                Jump(targetX, targetY);
                return false;
            }
            double maxDist = Math.Max(Math.Abs(X - targetX), Math.Abs(Y - targetY));
            double maxVel = Math.Max(Math.Abs(_vx), Math.Abs(_vy));
            if (maxDist <= minRestDelta && maxVel <= minRestDelta * 4.0)
            {
                Jump(targetX, targetY);
                return false;
            }
            TargetX = targetX;
            TargetY = targetY;
            _startX = X;
            _startY = Y;
            _startVx = _vx;
            _startVy = _vy;
            _elapsed = 0.0;
            _restDelta = Math.Max(minRestDelta, maxDist * 0.0005);
            _spec = spec;
            IsAnimating = true;
            return true;
        }

        public bool Advance(double dt)
        {
            if (!IsAnimating) return false;
            _elapsed += dt;
            var (a1, c1) = SpringSolver.Evaluate(_spec, 1.0, 0.0, _elapsed);
            var (a2, c2) = SpringSolver.Evaluate(_spec, 0.0, 1.0, _elapsed);

            double x0 = _startX - TargetX;
            double y0 = _startY - TargetY;
            double dx = a1 * x0 + a2 * _startVx;
            double vx = c1 * x0 + c2 * _startVx;
            double dy = a1 * y0 + a2 * _startVy;
            double vy = c1 * y0 + c2 * _startVy;

            X = TargetX + dx;
            Y = TargetY + dy;
            _vx = vx;
            _vy = vy;

            double speedLimit = _restDelta * 2.0 / 0.016;
            if (Math.Abs(dx) <= _restDelta && Math.Abs(dy) <= _restDelta
                && Math.Abs(vx) <= speedLimit && Math.Abs(vy) <= speedLimit)
            {
                X = TargetX;
                Y = TargetY;
                _vx = 0.0;
                _vy = 0.0;
                IsAnimating = false;
                return false;
            }
            return true;
        }
    }

    /// <summary>Zero-allocation eased tween for fast opacity transitions (120–160 ms).</summary>
    internal struct ScalarTween
    {
        public double Value;
        public double Target;
        private double _start;
        private double _elapsed;
        private double _duration;
        public bool IsAnimating;

        public ScalarTween(double initial)
        {
            Value = initial;
            Target = initial;
            _start = initial;
            _elapsed = 0.0;
            _duration = 0.16;
            IsAnimating = false;
        }

        public void Jump(double value)
        {
            Value = value;
            Target = value;
            IsAnimating = false;
        }

        public bool AnimateTo(double target, double durationSec, bool allowMotion)
        {
            if (!allowMotion || durationSec <= 0.001)
            {
                Jump(target);
                return false;
            }
            if (Math.Abs(Value - target) < 0.0005 && !IsAnimating)
            {
                Jump(target);
                return false;
            }
            if (IsAnimating && Math.Abs(Target - target) < 0.0005)
            {
                return true;
            }
            _start = Value;
            Target = target;
            _elapsed = 0.0;
            _duration = durationSec;
            IsAnimating = true;
            return true;
        }

        public bool Advance(double dt)
        {
            if (!IsAnimating) return false;
            _elapsed += dt;
            double p = Math.Clamp(_elapsed / _duration, 0.0, 1.0);
            Value = _start + (Target - _start) * EaseStandard(p);
            if (p >= 1.0)
            {
                Value = Target;
                IsAnimating = false;
                return false;
            }
            return true;
        }
    }
}
