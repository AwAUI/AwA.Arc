using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc;

/// <summary>How a <see cref="LineChart"/> connects data points.</summary>
public enum ChartCurve
{
    /// <summary>Smooth Fritsch–Carlson monotone cubic curve that never overshoots data extrema (Arc default).</summary>
    Smooth,

    /// <summary>Crisp straight polyline segments connecting consecutive points.</summary>
    Linear,

    /// <summary>Horizontal-then-vertical step curve holding each value until the next index.</summary>
    Step,
}

/// <summary>Clean gridline tick set for a numeric value axis.</summary>
public readonly record struct LineTickSet(double Min, double Max, double Step, double[] Ticks)
{
    /// <summary>Fallback 0..100 tick set used before data arrives or when all series are hidden.</summary>
    public static readonly LineTickSet Default = LineChartMath.NiceTicks(0.0, 100.0);
}

/// <summary>
/// Pure algorithmic &amp; spring-physics engine for <see cref="LineChart"/>, porting TKCode.Arc's
/// <c>ChartCurves</c> (Fritsch–Carlson monotone cubic, linear, and step sampling),
/// <c>ChartLineMorph</c> (shared-grid velocity-preserving spring morphing),
/// <c>ChartScales</c>/<c>ChartTicks</c> (nice 1/2/2.5/5 ticks &amp; compact formatting),
/// <c>ChartValueAxis</c> (springing domain + entering/leaving tick fades),
/// <c>ChartCategoryAxis</c> (right-anchored non-overlapping label picking), and
/// <c>ChartTooltip.Beside</c> placement. Zero per-frame allocations.
/// </summary>
public static class LineChartMath
{
    /// <summary>Top plot padding in logical pixels matching TKCode.Arc (<c>LineChart.Top = 12</c>).</summary>
    public const double TopPad = 12.0;

    /// <summary>Tooltip gap from the vertical crosshair in logical pixels (<c>LineChart.TipGap = 14</c>).</summary>
    public const double TipGap = 14.0;

    /// <summary>Width of the right-hand value axis gutter (<c>LineChartToken.GutterWidth = 48</c>).</summary>
    public const double GutterWidth = 48.0;

    /// <summary>Height of the category/date axis row beneath the plot (<c>LineChartToken.AxisRowHeight = 26</c>).</summary>
    public const double AxisRowHeight = 26.0;

    /// <summary>Minimum spacing in logical pixels between category axis labels (<c>76</c>).</summary>
    public const double AxisLabelSpacing = 76.0;

    /// <summary>Stroke width of solid lines in logical pixels (<c>LineChartToken.StrokeWidth = 2</c>).</summary>
    public const float StrokeWidth = 2.0f;

    /// <summary>Stroke width of dashed comparison lines (<c>StrokeWidth - 0.25</c>).</summary>
    public const float DashedStrokeWidth = 1.75f;

    /// <summary>Uniform morph sample count matching TKCode.Arc (<c>241</c>).</summary>
    public const int UniformMorphPoints = 241;

    /// <summary>Default smooth curve sample budget matching TKCode.Arc (<c>192</c>).</summary>
    public const int DefaultSampleBudget = 192;

    /// <summary>Pen-stroke left-to-right reveal duration (<c>ChartBase.PenStroke = 840ms</c>).</summary>
    public const double RevealDurationSec = 0.84;

    /// <summary>Instant fade duration (<c>ArcMotionPresets.Instant = 120ms</c>).</summary>
    public const double FadeInstantSec = 0.12;

    /// <summary>Fast fade duration (<c>ArcMotionPresets.Fast = 160ms</c>).</summary>
    public const double FadeFastSec = 0.16;

    /// <summary>Standard fade duration (<c>ArcMotionPresets.Standard = 240ms</c>).</summary>
    public const double FadeStandardSec = 0.24;

    /// <summary>Half-period of the loading breath oscillation (<c>ChartBreath = 1400ms</c>).</summary>
    public const double BreathHalfPeriodSec = 1.4;

    /// <summary>Shape morph, axis rescale, and series presence spring (<c>visualDuration = 0.4, bounce = 0</c>).</summary>
    public static readonly SpringSpec SettleSpring = SpringSpec.FromVisual(0.4, 0.0);

    /// <summary>Crosshair and floating tooltip follow spring (<c>visualDuration = 0.26, bounce = 0.12</c>).</summary>
    public static readonly SpringSpec GlideSpring = SpringSpec.FromVisual(0.26, 0.12);

    private static readonly double[] s_niceFactors = [1.0, 2.0, 2.5, 5.0, 10.0];
    private static readonly double[] s_neutralSteps = [0.56, 0.42, 0.32];
    private static readonly CultureInfo s_enUs = global::AwA.Arc.ArcCulture.Get("en-US");

    #region Curve Sampling (ChartCurves 1:1)

    /// <summary>
    /// Computes Fritsch–Carlson / d3 <c>monotoneX</c> cubic tangents for evenly spaced values
    /// so interpolated curves preserve monotonicity and never overshoot local extrema.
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
            double t = (Math.Sign(s0) + Math.Sign(s1))
                * Math.Min(Math.Min(Math.Abs(s0), Math.Abs(s1)), Math.Abs(s0 + s1) * 0.25);
            tangents[i] = double.IsNaN(t) ? 0.0 : t;
        }

        tangents[0] = (3.0 * slopes[0] - tangents[1]) * 0.5;
        tangents[last] = (3.0 * slopes[last - 1] - tangents[last - 1]) * 0.5;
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
    /// Samples a series on normalized x in [0, 1] in data units using <see cref="ChartCurve.Smooth"/>
    /// (Fritsch–Carlson monotone cubic clamped to segment bounds), <see cref="ChartCurve.Linear"/>,
    /// or <see cref="ChartCurve.Step"/> (step-after).
    /// </summary>
    public static (double[] Xs, double[] Ys) SampleLine(ReadOnlySpan<double> values, ChartCurve curve, int budget = DefaultSampleBudget)
    {
        if (values.Length == 0)
        {
            return (Array.Empty<double>(), Array.Empty<double>());
        }
        if (values.Length == 1)
        {
            return ([0.0, 1.0], [values[0], values[0]]);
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
                ly[i] = values[i];
            }
            return (lx, ly);
        }

        if (curve == ChartCurve.Step)
        {
            // Step-after: holds values[i] across [x_i, x_{i+1} - eps], then steps to values[i+1] at x_{i+1}
            int count = last * 2 + 1;
            var sx = new double[count];
            var sy = new double[count];
            double eps = Math.Min(1e-5, step * 0.01);
            int idx = 0;
            for (int i = 0; i < last; i++)
            {
                sx[idx] = i * step;
                sy[idx] = values[i];
                idx++;
                sx[idx] = (i + 1) * step - eps;
                sy[idx] = values[i];
                idx++;
            }
            sx[idx] = 1.0;
            sy[idx] = values[last];
            return (sx, sy);
        }

        // Smooth Fritsch–Carlson monotone cubic
        double[] tangents = new double[values.Length];
        MonotoneTangents(values, step, tangents);
        int samples = Math.Max(1, Math.Min(16, (int)Math.Round((double)budget / last)));
        int total = last * samples + 1;
        var xs = new double[total];
        var ys = new double[total];
        int k = 0;
        for (int i = 0; i < last; i++)
        {
            double low = Math.Min(values[i], values[i + 1]);
            double high = Math.Max(values[i], values[i + 1]);
            for (int s = 0; s < samples; s++)
            {
                double t = (double)s / samples;
                xs[k] = (i + t) * step;
                ys[k] = Math.Clamp(Hermite(values[i], values[i + 1], tangents[i], tangents[i + 1], step, t), low, high);
                k++;
            }
        }
        xs[k] = 1.0;
        ys[k] = values[last];
        return (xs, ys);
    }

    /// <summary>Evaluates a sampled line at <paramref name="x"/> (0..1) via binary search + linear interpolation.</summary>
    public static double ValueAt(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys, double x)
    {
        if (xs.Length == 0 || ys.Length == 0)
        {
            return 0.0;
        }
        int low = 0;
        int high = xs.Length - 1;
        if (x <= xs[low])
        {
            return ys[low];
        }
        if (x >= xs[high])
        {
            return ys[high];
        }
        while (high - low > 1)
        {
            int middle = (low + high) >> 1;
            if (xs[middle] < x)
            {
                low = middle;
            }
            else
            {
                high = middle;
            }
        }
        double x0 = xs[low];
        double x1 = xs[high];
        return x1 == x0 ? ys[high] : ys[low] + (ys[high] - ys[low]) * (x - x0) / (x1 - x0);
    }

    /// <summary>Evenly spaced grid from 0 to 1 with <paramref name="count"/> points.</summary>
    public static double[] UniformGrid(int count)
    {
        if (count <= 0) return Array.Empty<double>();
        if (count == 1) return [0.0];
        var grid = new double[count];
        for (int i = 0; i < count; i++)
        {
            grid[i] = (double)i / (count - 1);
        }
        return grid;
    }

    /// <summary>Sorted union of two sorted x arrays dropping duplicates within <c>1e-9</c>.</summary>
    public static double[] Union(ReadOnlySpan<double> a, ReadOnlySpan<double> b)
    {
        var result = new List<double>(a.Length + b.Length);
        int i = 0;
        int j = 0;
        while (i < a.Length || j < b.Length)
        {
            double next;
            if (j >= b.Length || (i < a.Length && a[i] <= b[j]))
            {
                next = a[i++];
            }
            else
            {
                next = b[j++];
            }
            if (result.Count == 0 || next - result[^1] > 1e-9)
            {
                result.Add(next);
            }
        }
        return result.ToArray();
    }

    #endregion

    #region Scales, Nice Ticks & Formatting (ChartScales 1:1)

    /// <summary>
    /// Computes the smallest nice tick step (1, 2, 2.5, 5, 10 × 10ⁿ) covering [<paramref name="low"/>, <paramref name="high"/>]
    /// in <paramref name="maxRows"/> rows or fewer, anchored at zero unless data dips below zero.
    /// </summary>
    public static LineTickSet NiceTicks(double low, double high, int maxRows = 4)
    {
        double lo = Math.Min(0.0, low);
        double hi = Math.Max(high, lo + 1.0);
        double span = hi - lo;
        double magnitude = Math.Pow(10.0, Math.Floor(Math.Log10(span / Math.Max(1, maxRows))));
        foreach (double factor in s_niceFactors)
        {
            double step = factor * magnitude;
            double bottom = Math.Floor(lo / step) * step;
            double top = Math.Ceiling(hi / step) * step;
            if ((top - bottom) / step <= maxRows + 1e-9)
            {
                int count = (int)Math.Round((top - bottom) / step) + 1;
                var ticks = new double[count];
                for (int i = 0; i < count; i++)
                {
                    ticks[i] = CleanNumber(bottom + i * step);
                }
                return new LineTickSet(CleanNumber(bottom), CleanNumber(top), CleanNumber(step), ticks);
            }
        }
        return new LineTickSet(lo, hi, hi - lo, [lo, hi]);
    }

    /// <summary>Applies optional fixed <paramref name="min"/>/<paramref name="max"/> overrides to a computed tick set.</summary>
    public static LineTickSet FixTicks(LineTickSet ticks, double? min, double? max)
    {
        double lo = min ?? ticks.Min;
        double hi = max ?? ticks.Max;
        if (hi <= lo)
        {
            return ticks;
        }
        var list = new List<double>(ticks.Ticks.Length);
        for (int i = 0; i < ticks.Ticks.Length; i++)
        {
            double tick = ticks.Ticks[i];
            if (tick >= lo - 1e-9 && tick <= hi + 1e-9)
            {
                list.Add(tick);
            }
        }
        return new LineTickSet(lo, hi, ticks.Step, list.ToArray());
    }

    /// <summary>Removes IEEE-754 floating noise (e.g. 0.30000000000000004 → 0.3).</summary>
    public static double CleanNumber(double value)
    {
        if (value == 0.0 || double.IsNaN(value) || double.IsInfinity(value))
        {
            return value == 0.0 ? 0.0 : value;
        }
        int digits = (int)Math.Ceiling(Math.Log10(Math.Abs(value)));
        int places = Math.Clamp(12 - digits, 0, 15);
        return Math.Round(value, places);
    }

    /// <summary>Compact tick notation matching TKCode.Arc <c>ArcFormatting.Compact</c>: 1.2K, 3.4M, 5.6B.</summary>
    public static string FormatCompact(double value, CultureInfo? culture = null)
    {
        culture ??= s_enUs;
        double abs = Math.Abs(value);
        return abs switch
        {
            >= 1_000_000_000.0 => (value / 1_000_000_000.0).ToString("0.#", culture) + "B",
            >= 1_000_000.0 => (value / 1_000_000.0).ToString("0.#", culture) + "M",
            >= 1_000.0 => (value / 1_000.0).ToString("0.#", culture) + "K",
            _ => value.ToString("0.#", culture),
        };
    }

    /// <summary>
    /// Picks non-overlapping category axis label indices counted backward from the latest label so the
    /// rightmost period always displays (matching TKCode.Arc <c>ChartCategoryAxis.Picks</c>).
    /// </summary>
    public static void PickCategoryAxisLabels(IReadOnlyList<string> labels, double width, double spacing, List<int> output)
    {
        output.Clear();
        if (width <= 0.0 || labels.Count == 0)
        {
            return;
        }

        int labeled = 0;
        for (int i = 0; i < labels.Count; i++)
        {
            if (!string.IsNullOrEmpty(labels[i]))
            {
                labeled++;
            }
        }
        if (labeled == 0)
        {
            return;
        }

        double room = Math.Max(2.0, Math.Floor(width / Math.Max(1.0, spacing)));
        int stride = Math.Max(1, (int)Math.Ceiling(labeled / room));
        int rank = 0;
        for (int i = labels.Count - 1; i >= 0; i--)
        {
            if (string.IsNullOrEmpty(labels[i]))
            {
                continue;
            }
            if (rank % stride == 0)
            {
                output.Add(i);
            }
            rank++;
        }
        output.Reverse();
    }

    /// <summary>
    /// Resolves Arc's line chart series color: <c>Series1..Series4</c> for indices 0–3,
    /// followed by neutral OKLab steps (56%, 42%, 32% foreground in surface).
    /// </summary>
    public static Color SeriesColor(int order, ArcDesignTokens tokens) => order switch
    {
        0 => tokens.Series1,
        1 => tokens.Series2,
        2 => tokens.Series3,
        3 => tokens.Series4,
        _ => Oklch.MixOklab(tokens.Surface, tokens.Foreground, s_neutralSteps[(order - 4) % s_neutralSteps.Length]),
    };

    /// <summary>Places a floating tooltip card beside an anchor with automatic left/right flip and vertical clamp.</summary>
    public static Point PlaceTooltipBeside(Size cardSize, double anchorX, double anchorY, Rect plotBounds, double gap = TipGap)
    {
        double x = anchorX + gap;
        if (x + cardSize.Width > plotBounds.Right)
        {
            x = anchorX - gap - cardSize.Width;
        }
        x = Math.Clamp(x, plotBounds.Left, Math.Max(plotBounds.Left, plotBounds.Right - cardSize.Width));
        double y = Math.Clamp(anchorY - cardSize.Height * 0.5, plotBounds.Top, Math.Max(plotBounds.Top, plotBounds.Bottom - cardSize.Height));
        return new Point((float)x, (float)y);
    }

    /// <summary>Standard fast-out curve matching <c>ArcEasings.Standard</c>.</summary>
    public static double EaseStandard(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        double inv = 1.0 - t;
        return 1.0 - inv * inv * inv;
    }

    /// <summary>Symmetric cubic in-out curve matching <c>ArcEasings.InOut</c> (used for 840ms pen-stroke reveal &amp; loading breath).</summary>
    public static double EaseInOut(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        return t < 0.5
            ? 4.0 * t * t * t
            : 1.0 - Math.Pow(-2.0 * t + 2.0, 3.0) * 0.5;
    }

    #endregion

    #region Zero-Allocation Motion Primitives

    /// <summary>
    /// Closed-form damped harmonic spring array matching TKCode.Arc's <c>ChartSpringArray</c>:
    /// evaluates the harmonic oscillator basis once per frame and applies to all components with zero allocations.
    /// </summary>
    internal sealed class SpringArray
    {
        private double[] _position = Array.Empty<double>();
        private double[] _velocity = Array.Empty<double>();
        private double[] _target = Array.Empty<double>();
        private double[] _start = Array.Empty<double>();
        private double[] _startVelocity = Array.Empty<double>();
        private SpringSpec _spec = SettleSpring;
        private double _elapsed;
        private double _restDelta = 0.001;
        private bool _animating;

        public int Length { get; private set; }
        public bool IsAnimating => _animating;
        public ReadOnlySpan<double> Values => _position.AsSpan(0, Length);
        public double this[int index] => _position[index];

        public delegate void RemapAction(
            ReadOnlySpan<double> oldValues,
            ReadOnlySpan<double> oldVelocities,
            Span<double> values,
            Span<double> velocities);

        public void Reshape(int length, RemapAction remap)
        {
            var position = new double[length];
            var velocity = new double[length];
            remap(_position.AsSpan(0, Length), _velocity.AsSpan(0, Length), position, velocity);
            _position = position;
            _velocity = velocity;
            _target = new double[length];
            _start = new double[length];
            _startVelocity = new double[length];
            position.CopyTo(_target, 0);
            Length = length;
            _animating = false;
        }

        public void Jump(ReadOnlySpan<double> values)
        {
            EnsureLength(values.Length);
            values.CopyTo(_position);
            values.CopyTo(_target);
            Array.Clear(_velocity, 0, Length);
            _animating = false;
        }

        public bool AnimateTo(ReadOnlySpan<double> target, SpringSpec spec, bool allowMotion)
        {
            EnsureLength(target.Length);
            if (!allowMotion)
            {
                Jump(target);
                return false;
            }

            target.CopyTo(_target);
            _position.AsSpan(0, Length).CopyTo(_start);
            _velocity.AsSpan(0, Length).CopyTo(_startVelocity);

            double largest = 0.0;
            for (int i = 0; i < Length; i++)
            {
                double diff = Math.Abs(_start[i] - _target[i]);
                if (diff > largest) largest = diff;
            }

            if (largest < 1e-12 && !HasVelocity())
            {
                Jump(target);
                return false;
            }

            _restDelta = Math.Max(largest, 1e-9) * 0.0005;
            _spec = spec;
            _elapsed = 0.0;
            _animating = true;
            return true;
        }

        public bool Advance(double dt)
        {
            if (!_animating || Length == 0)
            {
                return false;
            }

            _elapsed += dt;
            var (a1, c1) = SpringSolver.Evaluate(_spec, 1.0, 0.0, _elapsed);
            var (a2, c2) = SpringSolver.Evaluate(_spec, 0.0, 1.0, _elapsed);

            bool atRest = true;
            double speedLimit = _restDelta * 2.0 / 0.016;
            for (int i = 0; i < Length; i++)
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
                _target.AsSpan(0, Length).CopyTo(_position);
                Array.Clear(_velocity, 0, Length);
                _animating = false;
                return false;
            }

            return true;
        }

        private bool HasVelocity()
        {
            for (int i = 0; i < Length; i++)
            {
                if (Math.Abs(_velocity[i]) > 1e-9) return true;
            }
            return false;
        }

        private void EnsureLength(int length)
        {
            if (length == Length) return;
            Reshape(length, static (_, _, values, _) => values.Clear());
        }
    }

    /// <summary>
    /// 1:1 port of TKCode.Arc <c>ChartLineMorph</c>: resamples all series onto a shared x grid (union of a 241-point
    /// uniform grid and target vertices), transfers on-screen values and velocities by series key, and springs every
    /// point smoothly to its target.
    /// </summary>
    internal sealed class LineMorphEngine
    {
        private readonly SpringArray _springs = new();
        private double[] _grid = Array.Empty<double>();
        private string[] _keys = Array.Empty<string>();

        public ReadOnlySpan<double> Grid => _grid;
        public int SeriesCount => _keys.Length;
        public bool IsAnimating => _springs.IsAnimating;
        public bool HasShape => _grid.Length > 0;

        public int IndexOf(string key) => Array.IndexOf(_keys, key);

        public ReadOnlySpan<double> Values(int series) => _springs.Values.Slice(series * _grid.Length, _grid.Length);

        public double ValueAt(int series, double x) => LineChartMath.ValueAt(_grid, Values(series), x);

        public bool SetTargets(string[] keys, double[][] xs, double[][] ys, int uniform, bool animate, SpringSpec spec)
        {
            double[] targetXs = Array.Empty<double>();
            for (int i = 0; i < xs.Length; i++)
            {
                if (xs[i].Length == 0) continue;
                targetXs = targetXs.Length == 0 ? xs[i] : Union(targetXs, xs[i]);
            }

            bool empty = targetXs.Length == 0;
            bool morph = animate && _grid.Length > 0 && !empty;
            double[] grid = morph ? Union(UniformGrid(uniform), targetXs) : targetXs;
            int n = grid.Length;
            var target = new double[n * keys.Length];
            for (int s = 0; s < keys.Length; s++)
            {
                for (int k = 0; k < n; k++)
                {
                    target[s * n + k] = LineChartMath.ValueAt(xs[s], ys[s], grid[k]);
                }
            }

            double[] oldGrid = _grid;
            string[] oldKeys = _keys;
            int oldN = oldGrid.Length;
            _springs.Reshape(n * keys.Length, (oldValues, oldVelocities, values, velocities) =>
            {
                for (int s = 0; s < keys.Length; s++)
                {
                    int from = morph ? Array.IndexOf(oldKeys, keys[s]) : -1;
                    for (int k = 0; k < n; k++)
                    {
                        if (from < 0 || oldN == 0)
                        {
                            values[s * n + k] = target[s * n + k];
                            velocities[s * n + k] = 0.0;
                        }
                        else
                        {
                            values[s * n + k] = LineChartMath.ValueAt(oldGrid, oldValues.Slice(from * oldN, oldN), grid[k]);
                            velocities[s * n + k] = LineChartMath.ValueAt(oldGrid, oldVelocities.Slice(from * oldN, oldN), grid[k]);
                        }
                    }
                }
            });

            _grid = grid;
            _keys = keys;
            if (morph)
            {
                return _springs.AnimateTo(target, spec, allowMotion: true);
            }
            _springs.Jump(target);
            return false;
        }

        public bool Advance(double dt) => _springs.Advance(dt);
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

    /// <summary>Single-scalar eased tween supporting Standard and InOut curves.</summary>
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
    /// 1:1 port of TKCode.Arc <c>ChartValueAxis</c>: springs the Y domain (<see cref="Min"/>..<see cref="Max"/>)
    /// while tick entries fade in on Standard (240ms) and out on Instant (120ms).
    /// </summary>
    internal sealed class ValueAxisState
    {
        internal sealed class TickEntry
        {
            public required double Value { get; init; }
            public required string Label { get; set; }
            public ScalarTween Opacity;
            public bool Leaving;
        }

        private readonly List<TickEntry> _entries = new();
        private ScalarSpring _min = new(0.0);
        private ScalarSpring _max = new(100.0);
        private bool _initialized;

        public IReadOnlyList<TickEntry> Entries => _entries;
        public LineTickSet Ticks { get; private set; } = LineTickSet.Default;
        public double Min => _min.Value;
        public double Max => _max.Value;
        public double TargetMin => _min.Target;
        public double TargetMax => _max.Target;

        public bool IsScaleAnimating => _min.IsAnimating || _max.IsAnimating;

        public bool IsAnimating
        {
            get
            {
                if (_min.IsAnimating || _max.IsAnimating) return true;
                for (int i = 0; i < _entries.Count; i++)
                {
                    if (_entries[i].Opacity.IsAnimating) return true;
                }
                return false;
            }
        }

        public double Map(double value, double top, double bottom)
        {
            double lo = _min.Value;
            double span = _max.Value - lo;
            if (Math.Abs(span) < 1e-12) span = 1.0;
            return top + (1.0 - (value - lo) / span) * (bottom - top);
        }

        public double Row(double value, double top, double bottom) => Math.Round(Map(value, top, bottom)) + 0.5;

        public bool SetTicks(LineTickSet ticks, Func<double, string> format, bool animateDomain, bool allowFade)
        {
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                var e = _entries[i];
                if (e.Leaving && !e.Opacity.IsAnimating && e.Opacity.Value <= 0.001)
                {
                    _entries.RemoveAt(i);
                }
            }

            Ticks = ticks;
            bool moved = false;

            if (!_initialized || !animateDomain)
            {
                _min.Jump(ticks.Min);
                _max.Jump(ticks.Max);
            }
            else
            {
                if (Math.Abs(_min.Target - ticks.Min) > 1e-12)
                {
                    moved |= _min.AnimateTo(ticks.Min, SettleSpring, allowMotion: true);
                }
                if (Math.Abs(_max.Target - ticks.Max) > 1e-12)
                {
                    moved |= _max.AnimateTo(ticks.Max, SettleSpring, allowMotion: true);
                }
            }

            bool fadeIn = allowFade && _initialized && animateDomain;
            bool fadeOut = allowFade && animateDomain;

            for (int i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                bool keep = false;
                for (int t = 0; t < ticks.Ticks.Length; t++)
                {
                    if (Math.Abs(ticks.Ticks[t] - entry.Value) <= 1e-9)
                    {
                        keep = true;
                        break;
                    }
                }
                if (keep)
                {
                    entry.Label = format(entry.Value);
                    if (entry.Leaving)
                    {
                        entry.Leaving = false;
                        moved |= entry.Opacity.AnimateTo(1.0, FadeStandardSec, fadeIn);
                    }
                }
                else if (!entry.Leaving)
                {
                    entry.Leaving = true;
                    moved |= entry.Opacity.AnimateTo(0.0, FadeInstantSec, fadeOut);
                }
            }

            for (int t = 0; t < ticks.Ticks.Length; t++)
            {
                double val = ticks.Ticks[t];
                bool exists = false;
                for (int i = 0; i < _entries.Count; i++)
                {
                    if (Math.Abs(_entries[i].Value - val) <= 1e-9)
                    {
                        exists = true;
                        break;
                    }
                }
                if (exists) continue;

                var entry = new TickEntry
                {
                    Value = val,
                    Label = format(val),
                    Opacity = new ScalarTween(fadeIn ? 0.0 : 1.0),
                    Leaving = false,
                };
                if (fadeIn)
                {
                    moved |= entry.Opacity.AnimateTo(1.0, FadeStandardSec, allowMotion: true);
                }
                _entries.Add(entry);
            }

            _initialized = true;
            return moved;
        }

        public (bool StillMoving, bool ScaleChanged) Advance(double dt)
        {
            bool scaleChanged = false;
            bool still = false;

            if (_min.IsAnimating)
            {
                still |= _min.Advance(dt);
                scaleChanged = true;
            }
            if (_max.IsAnimating)
            {
                still |= _max.Advance(dt);
                scaleChanged = true;
            }

            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                var entry = _entries[i];
                if (entry.Opacity.IsAnimating)
                {
                    still |= entry.Opacity.Advance(dt);
                }
                if (entry.Leaving && !entry.Opacity.IsAnimating && entry.Opacity.Value <= 0.001)
                {
                    _entries.RemoveAt(i);
                }
            }

            return (still, scaleChanged);
        }
    }

    #endregion
}
