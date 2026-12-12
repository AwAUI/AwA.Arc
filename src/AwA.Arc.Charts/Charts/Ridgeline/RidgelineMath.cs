using System;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc;

/// <summary>
/// Pure math, color-mixing, curve-sampling, spring, and tween helpers for <see cref="Ridgeline"/>,
/// ported 1:1 from TKCode.Arc (<c>ChartsBMath</c> + <c>Ridgeline.cs</c> + <c>ArcEasings</c>).
/// </summary>
internal static class RidgelineMath
{
    public const int Samples = 96;

    public static readonly CultureInfo EnUs = global::AwA.Arc.ArcCulture.Get("en-US");

    // Exact TKCode.Arc ArcEasings.CssSpring (37-point --ease-spring, bounce 0.15, paired with 580ms)
    private static readonly double[] s_cssSpringPoints =
    [
        0, 0.0258, 0.09, 0.1763, 0.2732, 0.3724, 0.4683, 0.5573, 0.6376, 0.7082, 0.7689, 0.8202, 0.8628, 0.8976,
        0.9256, 0.9476, 0.9648, 0.9778, 0.9875, 0.9945, 0.9994, 1.0026, 1.0047, 1.0058, 1.0062, 1.0062, 1.0059,
        1.0055, 1.0049, 1.0043, 1.0036, 1.0031, 1.0025, 1.002, 1.0016, 1.0013, 1,
    ];

    public static double Clamp(double value, double low, double high)
        => value < low ? low : value > high ? high : value;

    public static double Mix(double a, double b, double t) => a + (b - a) * t;

    /// <summary>CSS <c>color-mix(in oklab, color percent%, other)</c>.</summary>
    public static Color MixIn(Color color, double percent, Color other)
        => Oklch.MixOklab(other, color, Clamp(percent, 0.0, 1.0));

    /// <summary>Ridge tone: one hue from a light tint (38% at low median) to full Series1 (100% at high median).</summary>
    public static Color Tone(Color series1, Color surface, double t)
        => MixIn(series1, (38.0 + Clamp(t, 0.0, 1.0) * 62.0) / 100.0, surface);

    /// <summary>Motion's <c>physical({ visualDuration, bounce })</c> as used in Arc's chart sources.</summary>
    public static SpringSpec Physical(double visualDuration, double bounce)
    {
        double root = 2.0 * Math.PI / (visualDuration * 1.2);
        return new SpringSpec(root * root, 2.0 * (1.0 - bounce) * root);
    }

    /// <summary>"Nice" step for about <paramref name="count"/> ticks: 1, 2 or 5 × 10ⁿ.</summary>
    public static double NiceStep(double span, int count)
    {
        double raw = span / Math.Max(1, count);
        if (!(raw > 0.0) || double.IsInfinity(raw) || double.IsNaN(raw))
        {
            raw = 1.0;
        }
        double power = Math.Pow(10.0, Math.Floor(Math.Log10(raw)));
        double unit = raw / power;
        return (unit >= 5.0 ? 5.0 : unit >= 2.0 ? 2.0 : 1.0) * power;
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

    /// <summary>Arc's default formatted value: grouped, true minus sign (−), plus optional unit.</summary>
    public static string FormatValue(double value, Func<double, string>? formatter, string? unit)
    {
        if (formatter is not null)
        {
            return formatter(value);
        }
        return Grouped(value).Replace("-", "−", StringComparison.Ordinal) + unit;
    }

    /// <summary>A percentage with at most <paramref name="maxDigits"/> fraction digits.</summary>
    public static string Percent(double fraction, int maxDigits = 0)
        => (fraction * 100.0).ToString(maxDigits > 0 ? "#,0." + new string('#', maxDigits) : "#,0", EnUs) + "%";

    /// <summary>Evaluates Arc's <c>--ease-standard</c> cubic-bezier(0.22, 1, 0.36, 1).</summary>
    public static double EaseStandard(double t)
    {
        t = Clamp(t, 0.0, 1.0);
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;
        return CubicBezierY(0.22, 1.0, 0.36, 1.0, t);
    }

    /// <summary>Evaluates Arc's <c>--ease-spring</c> piecewise-linear spring curve (bounce 0.15).</summary>
    public static double EaseCssSpring(double t)
    {
        if (t <= 0.0) return s_cssSpringPoints[0];
        if (t >= 1.0) return s_cssSpringPoints[^1];
        double scaled = t * (s_cssSpringPoints.Length - 1);
        int lo = (int)Math.Floor(scaled);
        int hi = Math.Min(lo + 1, s_cssSpringPoints.Length - 1);
        return Mix(s_cssSpringPoints[lo], s_cssSpringPoints[hi], scaled - lo);
    }

    private static double CubicBezierY(double x1, double y1, double x2, double y2, double x)
    {
        // Newton-Raphson with bisection fallback for x(u) = x
        double u = x;
        for (int i = 0; i < 6; i++)
        {
            double cx = SampleBezier(x1, x2, u) - x;
            double dx = SampleBezierDerivative(x1, x2, u);
            if (Math.Abs(cx) < 1e-6) break;
            if (Math.Abs(dx) < 1e-6) break;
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

    /// <summary>
    /// Builds a closed filled density area or open top ridge outline, optionally clipped to [<paramref name="from"/>, <paramref name="to"/>]
    /// (used for the elevated lens's Q1–Q3 middle-half highlight).
    /// </summary>
    public static VectorPath BuildCurve(
        RidgelineShape shape,
        double lo,
        double hi,
        double gutter,
        double plotWidth,
        double baseline,
        double lift,
        bool closed,
        double from = double.NegativeInfinity,
        double to = double.PositiveInfinity)
    {
        double span = Math.Abs(hi - lo) < 1e-12 ? 1.0 : hi - lo;
        var pb = new PathBuilder();
        bool started = false;

        void Push(double xVal, double yNorm)
        {
            float px = (float)(gutter + ((xVal - lo) / span) * plotWidth);
            float py = (float)(baseline - yNorm * lift);
            if (!started)
            {
                if (closed)
                {
                    pb.MoveTo(px, (float)baseline);
                    pb.LineTo(px, py);
                }
                else
                {
                    pb.MoveTo(px, py);
                }
                started = true;
            }
            else
            {
                pb.LineTo(px, py);
            }
        }

        if (double.IsFinite(from))
        {
            Push(from, shape.HeightAt(from));
        }

        for (int i = 0; i < Samples; i++)
        {
            double sx = shape.Xs[i];
            if (sx > from && sx < to)
            {
                Push(sx, shape.Ys[i]);
            }
        }

        if (double.IsFinite(to))
        {
            Push(to, shape.HeightAt(to));
        }

        if (started && closed)
        {
            double lastX = double.IsFinite(to) ? to : shape.Xs[Samples - 1];
            float endPx = (float)(gutter + ((lastX - lo) / span) * plotWidth);
            pb.LineTo(endPx, (float)baseline);
            pb.Close();
        }

        return pb.ToPath();
    }

    /// <summary>A sampled 96-point KDE curve plus its quartiles, row index, and animated color.</summary>
    internal sealed class RidgelineShape
    {
        public readonly double[] Xs = new double[Samples];
        public readonly double[] Ys = new double[Samples];
        public double Row;
        public double Q1;
        public double Median;
        public double Q3;
        public Color ColorFrom;
        public Color Color;

        public RidgelineShape Copy()
        {
            var copy = new RidgelineShape
            {
                Row = Row,
                Q1 = Q1,
                Median = Median,
                Q3 = Q3,
                ColorFrom = Color,
                Color = Color,
            };
            Array.Copy(Xs, copy.Xs, Samples);
            Array.Copy(Ys, copy.Ys, Samples);
            return copy;
        }

        public double HeightAt(double x)
        {
            if (x <= Xs[0] || x >= Xs[Samples - 1])
            {
                return 0.0;
            }
            int i = 1;
            while (i < Samples - 1 && Xs[i] < x)
            {
                i++;
            }
            double span = Xs[i] - Xs[i - 1];
            double t = span == 0.0 ? 0.0 : (x - Xs[i - 1]) / span;
            return Mix(Ys[i - 1], Ys[i], t);
        }
    }

    /// <summary>Time-based tween channel (used for ridge opacity, lens opacity, lens lift, tooltip presence).</summary>
    internal struct TweenChannel
    {
        private double _from;
        private double _target;
        private double _value;
        private double _elapsed;
        private double _duration;
        private bool _useCssSpring;
        private bool _active;

        public TweenChannel(double initial)
        {
            _from = initial;
            _target = initial;
            _value = initial;
            _elapsed = 0.0;
            _duration = 0.0;
            _useCssSpring = false;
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
            _duration = 0.0;
            _active = false;
        }

        public void AnimateTo(double target, double durationSeconds, bool useCssSpring, bool instant)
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
            _duration = durationSeconds;
            _useCssSpring = useCssSpring;
            _active = true;
        }

        public bool Step(double dt)
        {
            if (!_active)
            {
                return false;
            }
            _elapsed += dt;
            if (_elapsed >= _duration)
            {
                _value = _target;
                _active = false;
                return true;
            }
            double p = _elapsed / _duration;
            double eased = _useCssSpring ? EaseCssSpring(p) : EaseStandard(p);
            _value = Mix(_from, _target, eased);
            return true;
        }
    }

    /// <summary>Closed-form damped harmonic oscillator channel (for dataset morphing and tooltip follow glide).</summary>
    internal struct SpringChannel
    {
        private double _value;
        private double _velocity;
        private double _target;
        private SpringSpec _spec;
        private bool _active;

        public SpringChannel(double initial, SpringSpec spec)
        {
            _value = initial;
            _velocity = 0.0;
            _target = initial;
            _spec = spec;
            _active = false;
        }

        public readonly double Value => _value;
        public readonly double Target => _target;
        public readonly double Velocity => _velocity;
        public readonly bool IsActive => _active;

        public void Jump(double value)
        {
            _value = value;
            _velocity = 0.0;
            _target = value;
            _active = false;
        }

        public void AnimateTo(double target, SpringSpec spec, bool instant, double restDelta = 0.001)
        {
            _spec = spec;
            _target = target;
            if (instant)
            {
                Jump(target);
                return;
            }
            if (Math.Abs(_value - target) < restDelta && Math.Abs(_velocity) < restDelta * 10.0)
            {
                Jump(target);
                return;
            }
            _active = true;
        }

        public bool Step(double dt, double restDelta = 0.001, double restSpeed = 0.01)
        {
            if (!_active)
            {
                return false;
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
}
