using System;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc;

/// <summary>4-component morphing geometry of one slope line: start/end dot Ys and spread label Ys (in plot coordinates).</summary>
internal readonly record struct SlopeGeometry(double Y0, double Y1, double L0, double L1);

/// <summary>
/// Pure math, cluster-centering label collision relaxation, OKLab color-mixing, formatting,
/// and zero-allocation delayed spring/tween channels for <see cref="SlopeChart"/>,
/// ported 1:1 from TKCode.Arc (<c>SlopeChart.cs</c> + <c>ChartsBMath.cs</c>).
/// </summary>
internal static class SlopeChartMath
{
    public const double Head = 28.0;
    public const double Pad = 14.0;
    public const double HitRadius = 22.0;

    public static readonly CultureInfo EnUs = global::AwA.Arc.ArcCulture.Get("en-US");

    /// <summary>Official TKCode.Arc tooltip follow spring (<c>SpringSpec.FromPhysical(480, 42)</c>).</summary>
    public static readonly SpringSpec TooltipFollowSpring = SpringSpec.FromPhysical(480.0, 42.0);

    public static double Clamp(double value, double low, double high)
        => value < low ? low : value > high ? high : value;

    public static double Mix(double a, double b, double t) => a + (b - a) * t;

    public static Point Mix(Point a, Point b, double t)
        => new((float)(a.X + (b.X - a.X) * t), (float)(a.Y + (b.Y - a.Y) * t));

    /// <summary>CSS <c>color-mix(in oklab, color percent%, other)</c>.</summary>
    public static Color MixIn(Color color, double percent, Color other)
        => Oklch.MixOklab(other, color, Clamp(percent, 0.0, 1.0));

    /// <summary>Straight sRGB interpolation matching TKCode.Arc <c>ChartsBMath.Lerp</c>.</summary>
    public static Color Lerp(Color a, Color b, double t)
    {
        t = Clamp(t, 0.0, 1.0);
        return Color.FromRgba(
            (byte)Math.Round(a.R * 255.0 + (b.R - a.R) * 255.0 * t),
            (byte)Math.Round(a.G * 255.0 + (b.G - a.G) * 255.0 * t),
            (byte)Math.Round(a.B * 255.0 + (b.B - a.B) * 255.0 * t),
            (byte)Math.Round(a.A * 255.0 + (b.A - a.A) * 255.0 * t));
    }

    /// <summary>
    /// Computes the left and right vertical rail X positions matching TKCode.Arc <c>SlopeChart.Columns</c>.
    /// </summary>
    public static (double X0, double X1) Columns(double width, double narrowBreakpoint, bool isRankVisible)
    {
        bool narrow = width < narrowBreakpoint;
        double leftRoom = narrow ? (width < 300.0 ? 116.0 : 132.0) : 168.0;
        double rightRoom = isRankVisible
            ? (narrow ? 76.0 : 96.0)
            : (narrow ? 52.0 : 64.0);
        double x0 = leftRoom;
        double x1 = Math.Max(x0 + 40.0, width - rightRoom);
        return (x0, x1);
    }

    /// <summary>Arc's default number format: en-US grouping, at most one fraction digit.</summary>
    public static string Grouped(double value)
    {
        if (Math.Abs(value) < 1e-12)
        {
            value = 0.0;
        }
        return value.ToString("#,0.#", EnUs);
    }

    /// <summary>Formats a numeric value with optional custom formatter and true Unicode minus sign (−).</summary>
    public static string FormatValue(double value, Func<double, string>? formatter)
    {
        if (formatter is not null)
        {
            return formatter(value);
        }
        return Grouped(value).Replace("-", "−", StringComparison.Ordinal);
    }

    /// <summary>Formats a before→after change using optional custom formatter or signed difference.</summary>
    public static string FormatChange(SlopeItem item, Func<double, SlopeItem, string>? changeFormatter, Func<double, string>? valueFormatter)
    {
        double delta = item.End - item.Start;
        if (changeFormatter is not null)
        {
            return changeFormatter(delta, item);
        }
        string sign = delta >= 0.0 ? "+" : "−";
        return sign + FormatValue(Math.Abs(delta), valueFormatter);
    }

    /// <summary>Accessible rank movement description matching TKCode.Arc <c>SlopeChart.RankText</c>.</summary>
    public static string FormatRankDescription(int rank0, int rank1)
    {
        if (rank0 == rank1)
        {
            return "same rank";
        }
        return rank1 < rank0
            ? $"up {rank0 - rank1} to rank {rank1}"
            : $"down {rank1 - rank0} to rank {rank1}";
    }

    /// <summary>Evaluates Arc's <c>--ease-standard</c> cubic-bezier(0.22, 1, 0.36, 1).</summary>
    public static double EaseStandard(double t)
    {
        t = Clamp(t, 0.0, 1.0);
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;
        return CubicBezierY(0.22, 1.0, 0.36, 1.0, t);
    }

    /// <summary>Evaluates Arc's <c>--ease-in-out</c> cubic-bezier(0.45, 0, 0.55, 1) used for slope line draw-in.</summary>
    public static double EaseInOut(double t)
    {
        t = Clamp(t, 0.0, 1.0);
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;
        return CubicBezierY(0.45, 0.0, 0.55, 1.0, t);
    }

    private static double CubicBezierY(double x1, double y1, double x2, double y2, double x)
    {
        double u = x;
        for (int i = 0; i < 6; i++)
        {
            double cx = SampleBezier(x1, x2, u) - x;
            double dx = SampleBezierDerivative(x1, x2, u);
            if (Math.Abs(cx) < 1e-6 || Math.Abs(dx) < 1e-6)
            {
                break;
            }
            u = Clamp(u - cx / dx, 0.0, 1.0);
        }
        return SampleBezier(y1, y2, u);
    }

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

    /// <summary>Reusable zero-allocation scratch buffers for <see cref="Spread"/>.</summary>
    internal sealed class SpreadScratch
    {
        public int[] Order = Array.Empty<int>();
        public double[] Keys = Array.Empty<double>();
        public int[] GroupStart = Array.Empty<int>();
        public int[] GroupCount = Array.Empty<int>();
        public double[] GroupTop = Array.Empty<double>();

        public void EnsureCapacity(int n)
        {
            if (Order.Length >= n)
            {
                return;
            }
            int cap = Math.Max(n, Math.Max(8, Order.Length * 2));
            Order = new int[cap];
            Keys = new double[cap];
            GroupStart = new int[cap];
            GroupCount = new int[cap];
            GroupTop = new double[cap];
        }
    }

    /// <summary>
    /// Zero-allocation cluster-centering label collision relaxation ported 1:1 from TKCode.Arc <c>SlopeChart.Spread</c>:
    /// touching labels merge into a group centered on where its members want to be, clamped to [<paramref name="low"/>, <paramref name="high"/>].
    /// </summary>
    public static void Spread(
        ReadOnlySpan<double> wanted,
        Span<double> output,
        double gap,
        double low,
        double high,
        SpreadScratch? scratch = null)
    {
        int n = wanted.Length;
        if (n == 0)
        {
            return;
        }
        if (output.Length < n)
        {
            throw new ArgumentException("Output span must be at least as long as wanted span.", nameof(output));
        }

        if (low > high)
        {
            (low, high) = (high, low);
        }

        if (n == 1)
        {
            output[0] = Clamp(wanted[0], low, high);
            return;
        }

        // If the total required height exceeds the available span, proportionally compress the effective gap
        // so every label remains strictly inside [low, high] while preserving ordering.
        double effectiveGap = Math.Max(0.0, gap);
        double available = high - low;
        if ((n - 1) * effectiveGap > available)
        {
            effectiveGap = available / (n - 1);
        }

        scratch ??= new SpreadScratch();
        scratch.EnsureCapacity(n);

        int[] order = scratch.Order;
        double[] keys = scratch.Keys;
        int[] gStart = scratch.GroupStart;
        int[] gCount = scratch.GroupCount;
        double[] gTop = scratch.GroupTop;

        for (int i = 0; i < n; i++)
        {
            order[i] = i;
            keys[i] = wanted[i];
        }
        Array.Sort(keys, order, 0, n);

        // Initialize one group per sorted item
        int groupLen = n;
        for (int i = 0; i < n; i++)
        {
            gStart[i] = i;
            gCount[i] = 1;
            gTop[i] = keys[i];
        }

        // Iteratively merge overlapping adjacent groups and clamp each group inside [low, high]
        for (int iter = 0; iter < n * 2 + 4; iter++)
        {
            bool changed = false;
            int write = 0;
            for (int i = 0; i < groupLen; i++)
            {
                int start = gStart[i];
                int count = gCount[i];
                double top = gTop[i];

                if (write > 0 && gTop[write - 1] + gCount[write - 1] * effectiveGap > top + 1e-9)
                {
                    // Merge into previous group and center around its members' wanted Y positions
                    int prevIdx = write - 1;
                    int mergedStart = gStart[prevIdx];
                    int mergedCount = gCount[prevIdx] + count;
                    double sum = 0.0;
                    for (int k = 0; k < mergedCount; k++)
                    {
                        sum += keys[mergedStart + k] - k * effectiveGap;
                    }
                    gCount[prevIdx] = mergedCount;
                    gTop[prevIdx] = sum / mergedCount;
                    changed = true;
                }
                else
                {
                    gStart[write] = start;
                    gCount[write] = count;
                    gTop[write] = top;
                    write++;
                }
            }
            groupLen = write;

            for (int i = 0; i < groupLen; i++)
            {
                double maxTop = Math.Max(low, high - (gCount[i] - 1) * effectiveGap);
                double clamped = Clamp(gTop[i], low, maxTop);
                if (Math.Abs(clamped - gTop[i]) > 1e-9)
                {
                    gTop[i] = clamped;
                    changed = true;
                }
            }

            if (!changed)
            {
                break;
            }
        }

        for (int i = 0; i < groupLen; i++)
        {
            int start = gStart[i];
            int count = gCount[i];
            double top = gTop[i];
            for (int k = 0; k < count; k++)
            {
                output[order[start + k]] = Clamp(top + k * effectiveGap, low, high);
            }
        }
    }

    /// <summary>Convenience allocating overload of <see cref="Spread"/> matching TKCode.Arc's signature for tests.</summary>
    public static double[] Spread(ReadOnlySpan<double> wanted, double gap, double low, double high)
    {
        var output = new double[wanted.Length];
        Spread(wanted, output, gap, low, high);
        return output;
    }

    /// <summary>Zero-allocation delayed time-based tween channel supporting Standard and InOut Arc easings.</summary>
    internal struct TweenChannel
    {
        private double _from;
        private double _target;
        private double _value;
        private double _elapsed;
        private double _delay;
        private double _duration;
        private bool _useInOut;
        private bool _active;

        public TweenChannel(double initial)
        {
            _from = initial;
            _target = initial;
            _value = initial;
            _elapsed = 0.0;
            _delay = 0.0;
            _duration = 0.0;
            _useInOut = false;
            _active = false;
        }

        public readonly double Value => _value;
        public readonly double Target => _target;
        public readonly bool IsActive => _active;

        public void Jump(double value)
        {
            _from = value;
            _target = value;
            _value = value;
            _elapsed = 0.0;
            _delay = 0.0;
            _duration = 0.0;
            _active = false;
        }

        public void AnimateTo(double target, double durationSeconds, bool useInOut, bool instant, double delaySeconds = 0.0)
        {
            if (instant || durationSeconds <= 1e-4)
            {
                Jump(target);
                return;
            }
            if (Math.Abs(_target - target) < 1e-6 && (_active || Math.Abs(_value - target) < 1e-6))
            {
                return;
            }
            _from = _value;
            _target = target;
            _elapsed = 0.0;
            _delay = Math.Max(0.0, delaySeconds);
            _duration = durationSeconds;
            _useInOut = useInOut;
            _active = true;
        }

        public bool Step(double dt)
        {
            if (!_active)
            {
                return false;
            }
            _elapsed += dt;
            if (_elapsed <= _delay)
            {
                return true;
            }
            double activeElapsed = _elapsed - _delay;
            if (activeElapsed >= _duration)
            {
                _value = _target;
                _active = false;
                return true;
            }
            double p = activeElapsed / _duration;
            double eased = _useInOut ? EaseInOut(p) : EaseStandard(p);
            _value = Mix(_from, _target, eased);
            return true;
        }
    }

    /// <summary>Zero-allocation delayed closed-form damped harmonic oscillator channel.</summary>
    internal struct SpringChannel
    {
        private double _value;
        private double _velocity;
        private double _target;
        private double _delayRemaining;
        private SpringSpec _spec;
        private bool _active;

        public SpringChannel(double initial, SpringSpec spec)
        {
            _value = initial;
            _velocity = 0.0;
            _target = initial;
            _delayRemaining = 0.0;
            _spec = spec;
            _active = false;
        }

        public readonly double Value => _value;
        public readonly double Target => _target;
        public readonly bool IsActive => _active;

        public void Jump(double value)
        {
            _value = value;
            _velocity = 0.0;
            _target = value;
            _delayRemaining = 0.0;
            _active = false;
        }

        public void AnimateTo(double target, SpringSpec spec, bool instant, double delaySeconds = 0.0, double restDelta = 0.001)
        {
            _spec = spec;
            _target = target;
            if (instant)
            {
                Jump(target);
                return;
            }
            if (delaySeconds <= 0.0 && Math.Abs(_value - target) < restDelta && Math.Abs(_velocity) < restDelta * 10.0)
            {
                Jump(target);
                return;
            }
            _delayRemaining = Math.Max(0.0, delaySeconds);
            _active = true;
        }

        public bool Step(double dt, double restDelta = 0.001, double restSpeed = 0.01)
        {
            if (!_active)
            {
                return false;
            }
            if (_delayRemaining > 0.0)
            {
                if (dt <= _delayRemaining)
                {
                    _delayRemaining -= dt;
                    return true;
                }
                dt -= _delayRemaining;
                _delayRemaining = 0.0;
            }
            var (disp, vel) = SpringSolver.Evaluate(_spec, _value - _target, _velocity, dt);
            _value = _target + disp;
            _velocity = vel;
            if (Math.Abs(disp) <= restDelta && Math.Abs(vel) <= restSpeed)
            {
                _value = _target;
                _velocity = 0.0;
                _active = false;
            }
            return true;
        }
    }

    /// <summary>Per-row retained state for a single slope line (pre-allocated and reused across dataset updates).</summary>
    internal sealed class RowState
    {
        public required SlopeItem Item;
        public SlopeGeometry Target;

        // 4D morphing geometry springs (Y0, Y1, L0, L1)
        public SpringChannel Y0 = new(0.0, ArcMotionPresets.Morph);
        public SpringChannel Y1 = new(0.0, ArcMotionPresets.Morph);
        public SpringChannel L0 = new(0.0, ArcMotionPresets.Morph);
        public SpringChannel L1 = new(0.0, ArcMotionPresets.Morph);

        // Entrance reveal channels
        public TweenChannel Draw = new(0.0);
        public SpringChannel StartDot = new(0.0, ArcMotionPresets.Snappy);
        public SpringChannel EndDot = new(0.0, ArcMotionPresets.Snappy);
        public TweenChannel StartLabel = new(0.0);
        public TweenChannel EndLabel = new(0.0);

        // Spotlight isolation & rolling rank channels
        public TweenChannel Emphasis = new(0.0);
        public TweenChannel Dim = new(0.0);
        public SpringChannel RankRoll = new(1.0, ArcMotionPresets.Snappy);

        public int Index;
        public int Rank0;
        public int Rank1;
        public int Order;
        public string RankText = "=";
        public string? RankPrevious;
        public int RankDirection = 1;
        public bool Revealed;
        public bool HasTarget;

        public SlopeGeometry CurrentGeometry => new(Y0.Value, Y1.Value, L0.Value, L1.Value);

        public void JumpGeometry(SlopeGeometry g)
        {
            Y0.Jump(g.Y0);
            Y1.Jump(g.Y1);
            L0.Jump(g.L0);
            L1.Jump(g.L1);
        }

        public void AnimateGeometry(SlopeGeometry g, bool instant)
        {
            Y0.AnimateTo(g.Y0, ArcMotionPresets.Morph, instant, restDelta: 0.05);
            Y1.AnimateTo(g.Y1, ArcMotionPresets.Morph, instant, restDelta: 0.05);
            L0.AnimateTo(g.L0, ArcMotionPresets.Morph, instant, restDelta: 0.05);
            L1.AnimateTo(g.L1, ArcMotionPresets.Morph, instant, restDelta: 0.05);
        }

        public bool Step(double dt)
        {
            bool active = false;
            if (Y0.Step(dt, restDelta: 0.05, restSpeed: 0.25)) active |= Y0.IsActive;
            if (Y1.Step(dt, restDelta: 0.05, restSpeed: 0.25)) active |= Y1.IsActive;
            if (L0.Step(dt, restDelta: 0.05, restSpeed: 0.25)) active |= L0.IsActive;
            if (L1.Step(dt, restDelta: 0.05, restSpeed: 0.25)) active |= L1.IsActive;

            if (Draw.Step(dt)) active |= Draw.IsActive;
            if (StartDot.Step(dt, restDelta: 0.002, restSpeed: 0.01)) active |= StartDot.IsActive;
            if (EndDot.Step(dt, restDelta: 0.002, restSpeed: 0.01)) active |= EndDot.IsActive;
            if (StartLabel.Step(dt)) active |= StartLabel.IsActive;
            if (EndLabel.Step(dt)) active |= EndLabel.IsActive;

            if (Emphasis.Step(dt)) active |= Emphasis.IsActive;
            if (Dim.Step(dt)) active |= Dim.IsActive;
            if (RankRoll.Step(dt, restDelta: 0.002, restSpeed: 0.01)) active |= RankRoll.IsActive;
            return active;
        }

        public bool IsAnimating =>
            Y0.IsActive || Y1.IsActive || L0.IsActive || L1.IsActive ||
            Draw.IsActive || StartDot.IsActive || EndDot.IsActive ||
            StartLabel.IsActive || EndLabel.IsActive ||
            Emphasis.IsActive || Dim.IsActive || RankRoll.IsActive;
    }
}
