using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc;

/// <summary>
/// Semantic color tone of a single-series chart such as <see cref="Sparkline"/>,
/// matching TKCode.Arc's <c>ChartTone</c> 1:1.
/// </summary>
public enum ChartTone
{
    /// <summary>Theme accent color (default).</summary>
    Accent,

    /// <summary>Positive / healthy semantic tone (<see cref="ArcDesignTokens.Success"/>).</summary>
    Success,

    /// <summary>Caution / elevated semantic tone (<see cref="ArcDesignTokens.Warning"/>).</summary>
    Warning,

    /// <summary>Alert / negative semantic tone (<see cref="ArcDesignTokens.Danger"/>).</summary>
    Danger,
}

/// <summary>
/// Pure algorithmic, curve-sampling, and spring-physics engine for <see cref="Sparkline"/>,
/// porting TKCode.Arc's <c>ChartCurves</c> (Fritsch–Carlson monotone cubic / linear / step),
/// <c>ChartLineMorph</c> (161-point shared-grid velocity-preserving spring morph),
/// arc-length pen-tip parameterization, and closed-form spring/tween evaluators with zero
/// per-frame heap allocations.
/// </summary>
public static class SparklineMath
{
    /// <summary>Vertical inset kept above highest and below lowest point (<c>Sparkline.Inset = 5</c>).</summary>
    public const double Inset = 5.0;

    /// <summary>Half-cap extension beyond the active crosshair so the lit stroke reaches cleanly under the handle (<c>Sparkline.Cap = 1.25</c>).</summary>
    public const double Cap = 1.25;

    /// <summary>Default line stroke width in logical pixels (<c>SparklineToken.StrokeWidth = 2.5</c>).</summary>
    public const float StrokeWidth = 2.5f;

    /// <summary>Gap between the optional caption header and the plot (<c>SparklineToken.CaptionGap = 12</c>).</summary>
    public const float CaptionGap = 12.0f;

    /// <summary>Caption header row height in logical pixels when Label, Value, or Change is set.</summary>
    public const float CaptionRowHeight = 22.0f;

    /// <summary>Official Arc default aspect drawing width (<c>Sparkline.DrawingWidth = 160</c>).</summary>
    public const float DefaultDrawingWidth = 160.0f;

    /// <summary>Official Arc default aspect drawing height (<c>Sparkline.DrawingHeight = 52</c>).</summary>
    public const float DefaultDrawingHeight = 52.0f;

    /// <summary>Smooth curve sample budget matching TKCode.Arc (<c>ChartCurves.SampleLine(unit, true, 128)</c>).</summary>
    public const int SampleBudget = 128;

    /// <summary>Shared uniform morph grid point count matching TKCode.Arc (<c>161</c>).</summary>
    public const int UniformMorphPoints = 161;

    /// <summary>Pen-stroke mount reveal duration in seconds (<c>ChartBase.PenStroke = 840ms</c>).</summary>
    public const double RevealDurationSec = 0.84;

    /// <summary>Fast state/opacity tween duration in seconds (<c>ArcMotionPresets.Fast = 160ms</c>).</summary>
    public const double FadeFastSec = 0.16;

    /// <summary>Resting end-dot diameter in logical pixels (<c>Sparkline = 7</c>).</summary>
    public const double DotRestDiameter = 7.0;

    /// <summary>Active scrub-handle dot diameter in logical pixels (<c>Sparkline = 10</c>).</summary>
    public const double DotScrubDiameter = 10.0;

    /// <summary>Data morph spring matching TKCode.Arc (<c>visualDuration = 0.4, bounce = 0</c>).</summary>
    public static readonly SpringSpec SmoothSpring = SpringSpec.FromVisual(0.4, 0.0);

    /// <summary>Crosshair &amp; dot spring matching TKCode.Arc (<c>visualDuration = 0.26, bounce = 0.12</c>).</summary>
    public static readonly SpringSpec SnappySpring = SpringSpec.FromVisual(0.26, 0.12);

    private static readonly CultureInfo s_enUs = global::AwA.Arc.ArcCulture.Get("en-US");

    #region Tone & Value Formatting

    /// <summary>Resolves the line &amp; dot color for <paramref name="tone"/> or an explicit <paramref name="strokeOverride"/>.</summary>
    public static Color ResolveToneColor(ArcDesignTokens tokens, ChartTone tone, Color? strokeOverride = null)
    {
        if (strokeOverride.HasValue)
        {
            return strokeOverride.Value;
        }
        return tone switch
        {
            ChartTone.Success => tokens.Success,
            ChartTone.Warning => tokens.Warning,
            ChartTone.Danger => tokens.Danger,
            _ => tokens.Accent,
        };
    }

    /// <summary>Resolves the caption aside &amp; area wash tint color (uses <see cref="ArcDesignTokens.AccentStrong"/> for Accent).</summary>
    public static Color ResolveToneTextColor(ArcDesignTokens tokens, ChartTone tone, Color? strokeOverride = null)
    {
        if (strokeOverride.HasValue)
        {
            return strokeOverride.Value;
        }
        return tone == ChartTone.Accent ? tokens.AccentStrong : ResolveToneColor(tokens, tone);
    }

    /// <summary>Formats a numeric point value using an optional custom formatter or TKCode.Arc's default <c>#,##0.###</c>.</summary>
    public static string FormatPointValue(double value, Func<double, string>? formatter = null)
    {
        if (formatter is not null)
        {
            return formatter(value);
        }
        return value.ToString("#,##0.###", s_enUs);
    }

    #endregion

    #region Domain Normalization

    /// <summary>Normalized unit-space sparkline dataset with extrema metadata.</summary>
    public readonly struct NormalizedSeries
    {
        public required double[] CleanValues { get; init; }
        public required double[] UnitValues { get; init; }
        public required double Min { get; init; }
        public required double Max { get; init; }
        public required int MinIndex { get; init; }
        public required int MaxIndex { get; init; }
        public required double? ReferenceUnitY { get; init; }
        public bool IsEmpty => CleanValues.Length == 0;
    }

    /// <summary>
    /// Cleans non-finite samples, computes domain bounds (honoring optional <paramref name="yMin"/>,
    /// <paramref name="yMax"/>, and <paramref name="referenceValue"/>), and normalizes points into [0, 1].
    /// A single sample produces a centered flat segment <c>[0.5, 0.5]</c>, matching TKCode.Arc.
    /// </summary>
    public static NormalizedSeries Normalize(
        IReadOnlyList<double>? values,
        double? yMin = null,
        double? yMax = null,
        double? referenceValue = null)
    {
        if (values is null || values.Count == 0)
        {
            return new NormalizedSeries
            {
                CleanValues = Array.Empty<double>(),
                UnitValues = Array.Empty<double>(),
                Min = 0.0,
                Max = 0.0,
                MinIndex = -1,
                MaxIndex = -1,
                ReferenceUnitY = null,
            };
        }

        int validCount = 0;
        for (int i = 0; i < values.Count; i++)
        {
            double v = values[i];
            if (!double.IsNaN(v) && !double.IsInfinity(v))
            {
                validCount++;
            }
        }

        if (validCount == 0)
        {
            return new NormalizedSeries
            {
                CleanValues = Array.Empty<double>(),
                UnitValues = Array.Empty<double>(),
                Min = 0.0,
                Max = 0.0,
                MinIndex = -1,
                MaxIndex = -1,
                ReferenceUnitY = null,
            };
        }

        var clean = new double[validCount];
        double dataMin = double.PositiveInfinity;
        double dataMax = double.NegativeInfinity;
        int minIdx = 0;
        int maxIdx = 0;
        int dst = 0;
        for (int i = 0; i < values.Count; i++)
        {
            double v = values[i];
            if (double.IsNaN(v) || double.IsInfinity(v)) continue;
            clean[dst] = v;
            if (v < dataMin)
            {
                dataMin = v;
                minIdx = dst;
            }
            if (v > dataMax)
            {
                dataMax = v;
                maxIdx = dst;
            }
            dst++;
        }

        double lo = yMin.HasValue && double.IsFinite(yMin.Value) ? yMin.Value : dataMin;
        double hi = yMax.HasValue && double.IsFinite(yMax.Value) ? yMax.Value : dataMax;

        bool hasRef = referenceValue.HasValue && double.IsFinite(referenceValue.Value);
        if (hasRef)
        {
            double rv = referenceValue!.Value;
            if (!yMin.HasValue && rv < lo) lo = rv;
            if (!yMax.HasValue && rv > hi) hi = rv;
        }

        if (hi < lo)
        {
            (lo, hi) = (hi, lo);
        }

        double span = hi - lo;
        double[] unit;
        if (clean.Length == 1)
        {
            double u = span > 1e-12 ? Math.Clamp((clean[0] - lo) / span, 0.0, 1.0) : 0.5;
            unit = [u, u];
        }
        else
        {
            unit = new double[clean.Length];
            for (int i = 0; i < clean.Length; i++)
            {
                unit[i] = span > 1e-12 ? Math.Clamp((clean[i] - lo) / span, 0.0, 1.0) : 0.5;
            }
        }

        double? refUnit = hasRef
            ? (span > 1e-12 ? Math.Clamp((referenceValue!.Value - lo) / span, 0.0, 1.0) : 0.5)
            : null;

        return new NormalizedSeries
        {
            CleanValues = clean,
            UnitValues = unit,
            Min = lo,
            Max = hi,
            MinIndex = minIdx,
            MaxIndex = maxIdx,
            ReferenceUnitY = refUnit,
        };
    }

    /// <summary>Maps normalized <paramref name="unitY"/> in [0, 1] to plot-local Y coordinate with vertical <paramref name="inset"/>.</summary>
    public static double ToY(double unitY, double height, double inset = Inset)
    {
        double clampedInset = Math.Min(inset, Math.Max(0.0, height * 0.4));
        return clampedInset + (1.0 - unitY) * Math.Max(0.0, height - clampedInset * 2.0);
    }

    #endregion

    #region Curve Sampling (ChartCurves 1:1)

    /// <summary>
    /// Computes Fritsch–Carlson / d3 <c>monotoneX</c> cubic tangents for evenly spaced values so
    /// interpolated sparklines stay strictly monotone and never overshoot local extrema.
    /// </summary>
    public static void MonotoneTangents(ReadOnlySpan<double> values, double step, Span<double> tangents)
    {
        int last = values.Length - 1;
        if (last < 1)
        {
            if (last == 0)
            {
                tangents[0] = 0.0;
            }
            return;
        }

        Span<double> slopes = last <= 256 ? stackalloc double[last] : new double[last];
        for (int i = 0; i < last; i++)
        {
            slopes[i] = (values[i + 1] - values[i]) / step;
        }

        if (last == 1)
        {
            tangents[0] = slopes[0];
            tangents[1] = slopes[0];
            return;
        }

        tangents[0] = 0.0;
        tangents[last] = 0.0;
        for (int i = 1; i < last; i++)
        {
            double s0 = slopes[i - 1];
            double s1 = slopes[i];
            double t = (Math.Sign(s0) + Math.Sign(s1)) * Math.Min(Math.Min(Math.Abs(s0), Math.Abs(s1)), Math.Abs(s0 + s1) / 4.0);
            tangents[i] = double.IsNaN(t) ? 0.0 : t;
        }

        tangents[0] = (3.0 * slopes[0] - tangents[1]) / 2.0;
        tangents[last] = (3.0 * slopes[last - 1] - tangents[last - 1]) / 2.0;
    }

    /// <summary>Cubic Hermite evaluation between <paramref name="a"/> and <paramref name="b"/> at <paramref name="t"/> in [0, 1].</summary>
    public static double Hermite(double a, double b, double ta, double tb, double step, double t)
    {
        double t2 = t * t;
        double t3 = t2 * t;
        return (2.0 * t3 - 3.0 * t2 + 1.0) * a
             + (t3 - 2.0 * t2 + t) * step * ta
             + (3.0 * t2 - 2.0 * t3) * b
             + (t3 - t2) * step * tb;
    }

    /// <summary>
    /// Samples unit values on x in [0, 1] using <see cref="ChartCurve.Smooth"/> (Fritsch–Carlson monotone cubic),
    /// <see cref="ChartCurve.Linear"/> (exact vertices), or <see cref="ChartCurve.Step"/> (step-after).
    /// </summary>
    public static (double[] Xs, double[] Ys) SampleLine(ReadOnlySpan<double> values, ChartCurve curve = ChartCurve.Smooth, int budget = SampleBudget)
    {
        if (values.Length == 0)
        {
            return (Array.Empty<double>(), Array.Empty<double>());
        }
        if (values.Length == 1)
        {
            double clamped = Math.Clamp(values[0], 0.0, 1.0);
            return ([0.0, 1.0], [clamped, clamped]);
        }

        int last = values.Length - 1;
        double step = 1.0 / last;

        if (curve == ChartCurve.Linear)
        {
            var lx = new double[values.Length];
            var ly = new double[values.Length];
            for (int i = 0; i <= last; i++)
            {
                lx[i] = i * step;
                ly[i] = Math.Clamp(values[i], 0.0, 1.0);
            }
            return (lx, ly);
        }

        if (curve == ChartCurve.Step)
        {
            int stepCount = last * 2 + 1;
            var sx = new double[stepCount];
            var sy = new double[stepCount];
            int idx = 0;
            for (int i = 0; i < last; i++)
            {
                double x0 = i * step;
                double x1 = (i + 1) * step;
                double v = Math.Clamp(values[i], 0.0, 1.0);
                sx[idx] = x0;
                sy[idx] = v;
                idx++;
                sx[idx] = Math.Max(x0, x1 - 1e-6);
                sy[idx] = v;
                idx++;
            }
            sx[idx] = 1.0;
            sy[idx] = Math.Clamp(values[last], 0.0, 1.0);
            return (sx, sy);
        }

        double[] tangents = new double[values.Length];
        MonotoneTangents(values, step, tangents);
        int samples = Math.Max(1, Math.Min(16, (int)Math.Round((double)budget / last)));
        int count = last * samples + 1;
        var xs = new double[count];
        var ys = new double[count];
        int k = 0;
        for (int i = 0; i < last; i++)
        {
            double low = Math.Min(values[i], values[i + 1]);
            double high = Math.Max(values[i], values[i + 1]);
            for (int s = 0; s < samples; s++)
            {
                double t = (double)s / samples;
                xs[k] = (i + t) * step;
                double hVal = Hermite(values[i], values[i + 1], tangents[i], tangents[i + 1], step, t);
                ys[k] = Math.Clamp(Math.Clamp(hVal, low, high), 0.0, 1.0);
                k++;
            }
        }
        xs[k] = 1.0;
        ys[k] = Math.Clamp(values[last], 0.0, 1.0);
        return (xs, ys);
    }

    /// <summary>Evaluates a sampled line at <paramref name="x"/> in [0, 1] with binary search and linear interpolation.</summary>
    public static double ValueAt(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys, double x)
    {
        if (xs.Length == 0) return 0.0;
        int low = 0;
        int high = xs.Length - 1;
        if (x <= xs[low]) return ys[low];
        if (x >= xs[high]) return ys[high];

        while (high - low > 1)
        {
            int middle = (low + high) >> 1;
            if (xs[middle] < x) low = middle;
            else high = middle;
        }

        double x0 = xs[low];
        double x1 = xs[high];
        return x1 == x0 ? ys[high] : ys[low] + (ys[high] - ys[low]) * (x - x0) / (x1 - x0);
    }

    /// <summary>Generates an evenly spaced [0, 1] grid of <paramref name="count"/> points.</summary>
    public static double[] UniformGrid(int count)
    {
        if (count <= 1) return [0.0];
        var grid = new double[count];
        for (int i = 0; i < count; i++)
        {
            grid[i] = (double)i / (count - 1);
        }
        return grid;
    }

    /// <summary>Sorted union of two sorted x arrays with 1e-9 deduplication.</summary>
    public static double[] Union(ReadOnlySpan<double> a, ReadOnlySpan<double> b)
    {
        var result = new List<double>(a.Length + b.Length);
        int i = 0, j = 0;
        while (i < a.Length || j < b.Length)
        {
            double next = (j >= b.Length || (i < a.Length && a[i] <= b[j])) ? a[i++] : b[j++];
            if (result.Count == 0 || next - result[^1] > 1e-9)
            {
                result.Add(next);
            }
        }
        return result.ToArray();
    }

    #endregion

    #region Arc-Length Pen-Tip Parameterization (1:1 TKCode.Arc)

    /// <summary>Computes cumulative Euclidean arc lengths along <paramref name="points"/> into <paramref name="lengths"/>.</summary>
    public static void ComputeCumulativeLengths(ReadOnlySpan<Point> points, Span<double> lengths)
    {
        if (points.Length == 0) return;
        lengths[0] = 0.0;
        for (int i = 1; i < points.Length; i++)
        {
            double dx = points[i].X - points[i - 1].X;
            double dy = points[i].Y - points[i - 1].Y;
            lengths[i] = lengths[i - 1] + Math.Sqrt(dx * dx + dy * dy);
        }
    }

    /// <summary>Returns the exact pen-tip point along <paramref name="points"/> once <paramref name="progress"/> of total arc length is drawn.</summary>
    public static Point TipAt(ReadOnlySpan<Point> points, ReadOnlySpan<double> lengths, double progress)
    {
        if (points.Length == 0) return default;
        if (points.Length == 1 || progress <= 0.0) return points[0];
        if (progress >= 1.0) return points[^1];

        double total = lengths[points.Length - 1];
        if (total <= 1e-9) return points[^1];

        double targetLen = progress * total;
        int low = 0;
        int high = points.Length - 1;
        while (high - low > 1)
        {
            int mid = (low + high) >> 1;
            if (lengths[mid] < targetLen) low = mid;
            else high = mid;
        }

        double seg = lengths[high] - lengths[low];
        double t = seg > 1e-9 ? (targetLen - lengths[low]) / seg : 1.0;
        float x = (float)(points[low].X + (points[high].X - points[low].X) * t);
        float y = (float)(points[low].Y + (points[high].Y - points[low].Y) * t);
        return new Point(x, y);
    }

    #endregion

    #region Easings, Springs & Single-Series Morph Engine

    /// <summary>Arc Standard cubic-bezier(0.22, 1, 0.36, 1) easing.</summary>
    public static double EaseStandard(double t) => CubicBezierY(t, 0.22, 1.0, 0.36, 1.0);

    /// <summary>Arc InOut cubic-bezier(0.65, 0, 0.35, 1) easing used for the 840 ms pen-stroke reveal.</summary>
    public static double EaseInOut(double t) => CubicBezierY(t, 0.65, 0.0, 0.35, 1.0);

    private static double CubicBezierY(double x, double x1, double y1, double x2, double y2)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;
        double u = x;
        for (int i = 0; i < 6; i++)
        {
            double inv = 1.0 - u;
            double bx = 3.0 * inv * inv * u * x1 + 3.0 * inv * u * u * x2 + u * u * u;
            double dx = 3.0 * inv * inv * x1 + 6.0 * inv * u * (x2 - x1) + 3.0 * u * u * (1.0 - x2);
            double err = bx - x;
            if (Math.Abs(err) < 1e-6 || Math.Abs(dx) < 1e-6) break;
            u = Math.Clamp(u - err / dx, 0.0, 1.0);
        }
        double invU = 1.0 - u;
        return 3.0 * invU * invU * u * y1 + 3.0 * invU * u * u * y2 + u * u * u;
    }

    /// <summary>Single-scalar closed-form damped harmonic spring.</summary>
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
            _spec = SmoothSpring;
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
            if (dist < minRestDelta && Math.Abs(Velocity) < minRestDelta * 4.0)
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

    /// <summary>Single-scalar eased tween supporting Arc Standard and InOut curves.</summary>
    internal struct ScalarTween
    {
        public double Value;
        public double Target;
        private double _start;
        private double _elapsed;
        private double _duration;
        private bool _useInOut;
        public bool IsAnimating;

        public ScalarTween(double initial)
        {
            Value = initial;
            Target = initial;
            _start = initial;
            _elapsed = 0.0;
            _duration = FadeFastSec;
            _useInOut = false;
            IsAnimating = false;
        }

        public void Jump(double value)
        {
            Value = value;
            Target = value;
            IsAnimating = false;
        }

        public bool AnimateTo(double target, double durationSec, bool allowMotion, bool useInOut = false)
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
            Target = target;
            _start = Value;
            _elapsed = 0.0;
            _duration = durationSec;
            _useInOut = useInOut;
            IsAnimating = true;
            return true;
        }

        public bool Advance(double dt)
        {
            if (!IsAnimating) return false;
            _elapsed += dt;
            double rawT = _duration > 0.0 ? Math.Clamp(_elapsed / _duration, 0.0, 1.0) : 1.0;
            double eased = _useInOut ? EaseInOut(rawT) : EaseStandard(rawT);
            Value = _start + (Target - _start) * eased;
            if (rawT >= 1.0)
            {
                Value = Target;
                IsAnimating = false;
                return false;
            }
            return true;
        }
    }

    /// <summary>
    /// Specialized single-series 1:1 port of TKCode.Arc <c>ChartLineMorph</c> + <c>ChartSpringArray</c>:
    /// resamples old &amp; new curves onto the union of a 161-point uniform grid and target vertices,
    /// preserves velocities on mid-flight retargeting, and evaluates all points in closed form per frame
    /// with zero per-frame allocations.
    /// </summary>
    internal sealed class SingleLineMorph
    {
        private double[] _grid = Array.Empty<double>();
        private double[] _position = Array.Empty<double>();
        private double[] _velocity = Array.Empty<double>();
        private double[] _start = Array.Empty<double>();
        private double[] _startVelocity = Array.Empty<double>();
        private double[] _target = Array.Empty<double>();
        private SpringSpec _spec = SmoothSpring;
        private double _elapsed;
        private double _restDelta = 0.0005;
        private bool _animating;

        public ReadOnlySpan<double> Grid => _grid;
        public ReadOnlySpan<double> Values => _position;
        public int Length => _grid.Length;
        public bool IsAnimating => _animating;
        public bool HasShape => _grid.Length > 0;

        public double ValueAt(double x) => SparklineMath.ValueAt(_grid, _position, x);

        public void Clear()
        {
            _grid = Array.Empty<double>();
            _position = Array.Empty<double>();
            _velocity = Array.Empty<double>();
            _start = Array.Empty<double>();
            _startVelocity = Array.Empty<double>();
            _target = Array.Empty<double>();
            _animating = false;
        }

        public bool SetTarget(double[] xs, double[] ys, int uniform, bool animate, SpringSpec spec)
        {
            if (xs.Length == 0)
            {
                Clear();
                return false;
            }

            bool morph = animate && _grid.Length > 0;
            double[] grid = morph ? Union(UniformGrid(uniform), xs) : xs;
            int n = grid.Length;

            var newTarget = new double[n];
            for (int k = 0; k < n; k++)
            {
                newTarget[k] = SparklineMath.ValueAt(xs, ys, grid[k]);
            }

            var newPos = new double[n];
            var newVel = new double[n];
            if (morph)
            {
                double maxDelta = 0.0;
                bool hasVel = false;
                for (int k = 0; k < n; k++)
                {
                    double x = grid[k];
                    double cur = SparklineMath.ValueAt(_grid, _position, x);
                    double vel = SparklineMath.ValueAt(_grid, _velocity, x);
                    newPos[k] = cur;
                    newVel[k] = vel;
                    double d = Math.Abs(cur - newTarget[k]);
                    if (d > maxDelta) maxDelta = d;
                    if (Math.Abs(vel) > 1e-6) hasVel = true;
                }

                _grid = grid;
                _position = newPos;
                _velocity = newVel;
                _target = newTarget;

                if (maxDelta < 0.0005 && !hasVel)
                {
                    Array.Copy(_target, _position, n);
                    Array.Clear(_velocity, 0, n);
                    _animating = false;
                    return false;
                }

                _start = new double[n];
                _startVelocity = new double[n];
                Array.Copy(_position, _start, n);
                Array.Copy(_velocity, _startVelocity, n);
                _spec = spec;
                _elapsed = 0.0;
                _restDelta = Math.Max(0.0005, maxDelta * 0.0005);
                _animating = true;
                return true;
            }

            Array.Copy(newTarget, newPos, n);
            _grid = grid;
            _position = newPos;
            _velocity = newVel;
            _target = newTarget;
            _start = Array.Empty<double>();
            _startVelocity = Array.Empty<double>();
            _animating = false;
            return false;
        }

        public bool Advance(double dt)
        {
            if (!_animating || _grid.Length == 0)
            {
                return false;
            }

            _elapsed += dt;
            var (a1, c1) = SpringSolver.Evaluate(_spec, 1.0, 0.0, _elapsed);
            var (a2, c2) = SpringSolver.Evaluate(_spec, 0.0, 1.0, _elapsed);

            int n = _grid.Length;
            bool atRest = true;
            double speedLimit = _restDelta * 2.0 / 0.016;
            for (int i = 0; i < n; i++)
            {
                double x0 = _start[i] - _target[i];
                double v0 = _startVelocity[i];
                double x = a1 * x0 + a2 * v0;
                double v = c1 * x0 + c2 * v0;
                _position[i] = _target[i] + x;
                _velocity[i] = v;
                if (Math.Abs(x) > _restDelta || Math.Abs(v) > speedLimit)
                {
                    atRest = false;
                }
            }

            if (atRest)
            {
                Array.Copy(_target, _position, n);
                Array.Clear(_velocity, 0, n);
                _animating = false;
                return false;
            }

            return true;
        }
    }

    #endregion
}
