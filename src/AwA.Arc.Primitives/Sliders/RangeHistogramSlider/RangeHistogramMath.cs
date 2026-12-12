using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;

namespace AwA.Arc;

/// <summary>
/// Pure math, binning, domain resolution, velocity projection, and closed-form spring/tween channels
/// for <see cref="RangeHistogramSlider"/>, ported 1:1 from TKCode.Arc's <c>RangeHistogramSlider.cs</c>
/// and <c>SliderMath.cs</c>.
/// </summary>
internal static class RangeHistogramMath
{
    /// <summary>Position units across the track (0..1000) so springs settle sub-pixel at any width.</summary>
    public const double TrackSpan = 1000.0;

    /// <summary>Pixels of iOS rubber-band travel past either limit.</summary>
    public const double Stretch = 10.0;

    /// <summary>Pixel reach of a histogram bar edge on release when <c>SnapToBins</c> is enabled.</summary>
    public const double BinSnapPixels = 9.0;

    /// <summary>Velocity (px/s) injected when a keyboard press strains against a thumb limit.</summary>
    public const double BumpSpeed = 150.0;

    /// <summary>Extra circular hit radius around a thumb (Arc's 11px <c>::after</c> -> 44px total target).</summary>
    public const double ThumbReach = 11.0;

    /// <summary>Thumb scale factor while actively held.</summary>
    public const double LiftScale = 1.18;

    /// <summary>Initial height share of the rising hairline guide before expanding to 1.0.</summary>
    public const double GuideRestScale = 0.6;

    /// <summary>Shortest visible non-zero bar as a share of the chart height.</summary>
    public const double MinBarShare = 0.04;

    /// <summary>Pointer travel (px) stacked thumbs wait for before picking lower vs upper.</summary>
    public const double StackedPickDistance = 2.0;

    /// <summary>Epsilon used when stepping to the next bar edge via Shift+Arrow / PageUp / PageDown.</summary>
    public const double EdgeEpsilon = 1e-6;

    /// <summary>Duration (seconds) of the guide opacity fade (ArcMotionPresets.Fast = 160ms).</summary>
    public const double GuideFadeDurationSec = 0.160;

    /// <summary>Duration (seconds) of the guide height rise (ArcMotionPresets.Standard = 240ms).</summary>
    public const double GuideRiseDurationSec = 0.240;

    /// <summary>Spring preset for thumb travel, lag catch-up, and lift scale (ArcMotionPresets.Snappy).</summary>
    public static readonly SpringSpec ThumbSpring = ArcMotionPresets.Snappy;

    /// <summary>Spring preset for limit-bump strain kick (ArcMotionPresets.Morph).</summary>
    public static readonly SpringSpec KickSpring = ArcMotionPresets.Morph;

    private static readonly CultureInfo s_culture = global::AwA.Arc.ArcCulture.Get("en-US");

    /// <summary>
    /// iOS-style rubber-band resistance: travel past a limit yields diminishing displacement and never
    /// exceeds <paramref name="limit"/> pixels: <c>sign(d) * (1 - 1 / (|d| * 0.55 / limit + 1)) * limit</c>.
    /// </summary>
    public static double Rubber(double distance, double limit)
    {
        if (limit <= 0.0 || distance == 0.0)
        {
            return 0.0;
        }
        return Math.Sign(distance) * (1.0 - 1.0 / (Math.Abs(distance) * 0.55 / limit + 1.0)) * limit;
    }

    /// <summary>Scroll-like release projection (rate 0.99): <c>velocity * 0.099</c>.</summary>
    public static double Project(double velocity) => velocity * 0.099;

    /// <summary>Number of decimal places represented in <paramref name="value"/> (e.g. 0.25 -> 2).</summary>
    public static int DecimalsOf(double value)
    {
        if (!double.IsFinite(value))
        {
            return 0;
        }
        string text = value.ToString("R", CultureInfo.InvariantCulture);
        int exponent = text.IndexOfAny(['E', 'e']);
        if (exponent >= 0)
        {
            return Math.Max(0, -int.Parse(text.AsSpan(exponent + 1), CultureInfo.InvariantCulture));
        }
        int dot = text.IndexOf('.');
        return dot < 0 ? 0 : text.Length - dot - 1;
    }

    /// <summary>Snaps <paramref name="value"/> to the grid anchored at <paramref name="min"/> (JS Math.round halves-up).</summary>
    public static double Snap(double value, double min, double step, int decimals)
    {
        double snapped = min + Math.Floor((value - min) / step + 0.5) * step;
        return Math.Round(snapped, Math.Clamp(decimals, 0, 15));
    }

    /// <summary>Default en-US number formatting matching the step/minimum decimals.</summary>
    public static string FormatDefault(double value, int decimals)
        => value.ToString("N" + Math.Clamp(decimals, 0, 15).ToString(CultureInfo.InvariantCulture), s_culture);

    /// <summary>
    /// Resolves the scale domain from explicit bounds and raw observations, matching TKCode.Arc:
    /// <c>min = Min ?? floor(min(0, data))</c> (never above 0) and <c>max = Max ?? ceil(max(data, min + step))</c>.
    /// </summary>
    public static void ComputeDomain(
        IReadOnlyList<double>? data,
        double? minProp,
        double? maxProp,
        double step,
        out double min,
        out double max)
    {
        double low = 0.0;
        double high = double.NegativeInfinity;
        if (data is not null)
        {
            for (int i = 0; i < data.Count; i++)
            {
                double v = data[i];
                if (!double.IsFinite(v))
                {
                    continue;
                }
                if (v < low) low = v;
                if (v > high) high = v;
            }
        }

        min = minProp is { } explicitMin && double.IsFinite(explicitMin)
            ? explicitMin
            : Math.Floor(low);

        max = maxProp is { } explicitMax && double.IsFinite(explicitMax)
            ? explicitMax
            : Math.Ceiling(Math.Max(high, min + step));

        if (max < min)
        {
            max = min;
        }
    }

    /// <summary>Counts observations into equal-width bins across <c>[min, max]</c>; the last bin includes <paramref name="max"/>.</summary>
    public static int[] Histogram(IReadOnlyList<double>? data, double min, double max, int bins, out int tallest)
    {
        int count = Math.Max(1, bins);
        var counts = new int[count];
        tallest = 1;
        if (data is null || data.Count == 0)
        {
            return counts;
        }

        double share = (max - min) / count;
        double width = share > 0.0 ? share : 1.0;
        for (int i = 0; i < data.Count; i++)
        {
            double item = data[i];
            if (double.IsFinite(item) && item >= min && item <= max)
            {
                int bucket = Math.Clamp((int)Math.Floor((item - min) / width), 0, count - 1);
                int next = ++counts[bucket];
                if (next > tallest)
                {
                    tallest = next;
                }
            }
        }

        return counts;
    }

    /// <summary>Counts finite observations inside the inclusive range <c>[low, high]</c>.</summary>
    public static int CountInRange(IReadOnlyList<double>? data, double low, double high)
    {
        if (data is null || data.Count == 0)
        {
            return 0;
        }
        int total = 0;
        for (int i = 0; i < data.Count; i++)
        {
            double v = data[i];
            if (double.IsFinite(v) && v >= low && v <= high)
            {
                total++;
            }
        }
        return total;
    }

    /// <summary>Returns the next histogram bar edge in <paramref name="direction"/> (+1 or -1).</summary>
    public static double EdgeFrom(double now, double min, double binSpan, int direction)
    {
        double at = (now - min) / binSpan;
        double next = direction > 0
            ? Math.Floor(at + EdgeEpsilon) + 1.0
            : Math.Ceiling(at - EdgeEpsilon) - 1.0;
        return min + next * binSpan;
    }

    /// <summary>Evaluates a CSS cubic-bezier easing curve <c>(x1, y1, x2, y2)</c> at progress <paramref name="t"/>.</summary>
    public static double CubicBezier(double x1, double y1, double x2, double y2, double t)
    {
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;

        // Solve x(u) = t via Newton-Raphson with bisection fallback
        double u = t;
        for (int i = 0; i < 6; i++)
        {
            double x = SampleBezier(x1, x2, u) - t;
            if (Math.Abs(x) < 1e-6)
            {
                break;
            }
            double dx = SampleBezierDerivative(x1, x2, u);
            if (Math.Abs(dx) < 1e-6)
            {
                break;
            }
            u = Math.Clamp(u - x / dx, 0.0, 1.0);
        }
        return SampleBezier(y1, y2, u);
    }

    /// <summary>Arc's <c>ArcEasings.Standard</c> = <c>cubic-bezier(0.22, 1, 0.36, 1)</c>.</summary>
    public static double EaseStandard(double t) => CubicBezier(0.22, 1.0, 0.36, 1.0, t);

    /// <summary>Arc's <c>ArcEasings.Enter</c> = <c>cubic-bezier(0.16, 1, 0.3, 1)</c>.</summary>
    public static double EaseEnter(double t) => CubicBezier(0.16, 1.0, 0.3, 1.0, t);

    private static double SampleBezier(double p1, double p2, double u)
    {
        double inv = 1.0 - u;
        return 3.0 * inv * inv * u * p1 + 3.0 * inv * u * u * p2 + u * u * u;
    }

    private static double SampleBezierDerivative(double p1, double p2, double u)
    {
        double inv = 1.0 - u;
        return 3.0 * inv * inv * p1 + 6.0 * inv * u * (p2 - p1) + 3.0 * u * u * (1.0 - p2);
    }

    /// <summary>
    /// Six-sample zero-allocation release velocity tracker matching TKCode.Arc's <c>SliderVelocityTracker</c>.
    /// </summary>
    internal sealed class VelocityTracker
    {
        private const int Capacity = 6;
        private readonly double[] _timesMs = new double[Capacity];
        private readonly double[] _positions = new double[Capacity];
        private int _count;
        private int _next;

        public void Reset()
        {
            _count = 0;
            _next = 0;
        }

        public void Add(double timeMs, double position)
        {
            _timesMs[_next] = timeMs;
            _positions[_next] = position;
            _next = (_next + 1) % Capacity;
            if (_count < Capacity)
            {
                _count++;
            }
        }

        /// <summary>
        /// Units per second across the kept samples; returns 0 if samples span &lt;= 8ms or pointer paused &gt;= 60ms.
        /// </summary>
        public double Velocity(double nowMs)
        {
            if (_count < 2)
            {
                return 0.0;
            }
            int first = (_next - _count + Capacity) % Capacity;
            int last = (_next - 1 + Capacity) % Capacity;
            double elapsedSec = (_timesMs[last] - _timesMs[first]) / 1000.0;
            if (elapsedSec <= 0.008 || (nowMs > _timesMs[last] && nowMs - _timesMs[last] >= 60.0))
            {
                return 0.0;
            }
            return (_positions[last] - _positions[first]) / elapsedSec;
        }
    }

    /// <summary>
    /// Closed-form damped harmonic oscillator channel with velocity preservation and zero heap allocation.
    /// </summary>
    internal struct SpringChannel
    {
        private double _value;
        private double _velocity;
        private double _target;
        private double _x0;
        private double _v0;
        private double _startTimeSec;
        private SpringSpec _spec;
        private bool _active;

        public SpringChannel(double initial)
        {
            _value = initial;
            _target = initial;
        }

        public readonly double Value => _value;
        public readonly double Velocity => _velocity;
        public readonly double Target => _target;
        public readonly bool IsAnimating => _active;

        public void Jump(double value)
        {
            _value = value;
            _target = value;
            _velocity = 0.0;
            _active = false;
        }

        public void AnimateTo(double nowSec, double target, in SpringSpec spec, double? initialVelocity = null)
        {
            double vel = initialVelocity ?? _velocity;
            double dx = _value - target;
            if (Math.Abs(dx) < 1e-4 && Math.Abs(vel) < 1e-3)
            {
                Jump(target);
                return;
            }

            _target = target;
            _x0 = dx;
            _v0 = vel;
            _startTimeSec = nowSec;
            _spec = spec;
            _active = true;
        }

        public bool Step(double nowSec, double restDelta = 0.002, double restSpeed = 0.01)
        {
            if (!_active)
            {
                return false;
            }

            double elapsed = Math.Max(0.0, nowSec - _startTimeSec);
            var (dx, vel) = SpringSolver.Evaluate(_spec, _x0, _v0, elapsed);
            _value = _target + dx;
            _velocity = vel;

            if ((Math.Abs(dx) < restDelta && Math.Abs(vel) < restSpeed) || elapsed > 6.0)
            {
                _value = _target;
                _velocity = 0.0;
                _active = false;
            }

            return true;
        }
    }

    /// <summary>
    /// Zero-allocation cubic-bezier tween channel for the rising hairline guide opacity and scale.
    /// </summary>
    internal struct TweenChannel
    {
        private double _value;
        private double _from;
        private double _target;
        private double _startTimeSec;
        private double _durationSec;
        private bool _useEnterCurve;
        private bool _active;

        public TweenChannel(double initial)
        {
            _value = initial;
            _from = initial;
            _target = initial;
        }

        public readonly double Value => _value;
        public readonly double Target => _target;
        public readonly bool IsAnimating => _active;

        public void Jump(double value)
        {
            _value = value;
            _from = value;
            _target = value;
            _active = false;
        }

        public void AnimateTo(double nowSec, double target, double durationSec, bool useEnterCurve)
        {
            if (durationSec <= 0.0 || Math.Abs(_value - target) < 1e-5)
            {
                Jump(target);
                return;
            }

            _from = _value;
            _target = target;
            _startTimeSec = nowSec;
            _durationSec = durationSec;
            _useEnterCurve = useEnterCurve;
            _active = true;
        }

        public bool Step(double nowSec)
        {
            if (!_active)
            {
                return false;
            }

            double t = Math.Clamp((nowSec - _startTimeSec) / _durationSec, 0.0, 1.0);
            double eased = _useEnterCurve ? EaseEnter(t) : EaseStandard(t);
            _value = _from + (_target - _from) * eased;

            if (t >= 1.0)
            {
                _value = _target;
                _active = false;
            }

            return true;
        }
    }
}
