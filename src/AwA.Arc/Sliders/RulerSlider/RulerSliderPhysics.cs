using System;
using System.Globalization;
using AwA.Arc.Motion;

namespace AwA.Arc;

/// <summary>
/// Pure math, rubber-band resistance, flick projection, exponential coasting decay, velocity sampling,
/// and number formatting ported 1:1 from TKCode.Arc's <c>RulerSlider.cs</c>, <c>SliderMath.cs</c>,
/// <c>RubberBand.cs</c>, and <c>MomentumProjector.cs</c>.
/// </summary>
internal static class RulerSliderPhysics
{
    /// <summary>Pixels the tape may be pulled past either end.</summary>
    public const double Stretch = 44.0;

    /// <summary>How far a tap may wander before it counts as a drag.</summary>
    public const double TapSlop = 4.0;

    /// <summary>A flick lands where this many seconds of its speed would carry it.</summary>
    public const double Power = 0.42;

    /// <summary>How fast a flick decays toward its landing tick, in seconds.</summary>
    public const double TimeConstant = 0.26;

    /// <summary>Wheel input is quiet for this long before the tape settles on a tick (ms).</summary>
    public const double WheelSettleMs = 120.0;

    /// <summary>Position units per small tick so the 0.5-unit rest threshold is 1/200 of a tick.</summary>
    public const double UnitsPerTick = 100.0;

    /// <summary>Rest delta in position units (1/200 of a tick).</summary>
    public const double RestDelta = 0.5;

    /// <summary>iOS-style rubber-band resistance factor (Arc default).</summary>
    public const double RubberBandFactor = 0.55;

    /// <summary>Duration of each digit wheel roll in seconds (Arc Standard = 240 ms).</summary>
    public const double DigitRollDuration = 0.24;

    /// <summary>Double-click detection window in milliseconds for resetting to the default value.</summary>
    public const double DoubleClickWindowMs = 320.0;

    /// <summary>Maximum horizontal pixel distance between two taps to count as a double-click reset.</summary>
    public const double DoubleClickSlopPx = 8.0;

    /// <summary>Maximum frame dt clamped to avoid giant jumps after background pauses.</summary>
    public const double MaxFrameDt = 0.05;

    /// <summary>Spring used by keys, taps, wheel settle, and external value updates (Arc Snappy: 0.26s, bounce 0.12).</summary>
    public static readonly SpringSpec GlideSpring = ArcMotionPresets.Snappy;

    /// <summary>Spring pulling an over-stretched tape back to the end (0.5s, bounce 0.1).</summary>
    public static readonly SpringSpec BandSpring = SpringSpec.FromVisual(0.5, 0.1);

    /// <summary>Spring expanding/collapsing entering or leaving digit columns (Arc Morph: 0.42s, bounce 0.16).</summary>
    public static readonly SpringSpec MorphSpring = ArcMotionPresets.Morph;

    private static readonly CultureInfo s_culture = global::AwA.Arc.ArcCulture.Get("en-US");

    /// <summary>
    /// iOS-style rubber-band resistance past a bound:
    /// <c>sign(overflow) · (1 − 1 / (|overflow| · factor / dimension + 1)) · dimension</c>.
    /// </summary>
    public static double RubberBandApply(double overflow, double dimension = Stretch, double factor = RubberBandFactor)
    {
        if (dimension <= 0.0 || factor <= 0.0 || overflow == 0.0 || double.IsNaN(overflow))
        {
            return 0.0;
        }
        double x = Math.Abs(overflow);
        double stretch = (1.0 - 1.0 / (x * factor / dimension + 1.0)) * dimension;
        return Math.CopySign(stretch, overflow);
    }

    /// <summary>Clamps <paramref name="value"/> to [<paramref name="min"/>, <paramref name="max"/>] with rubber-band stretch outside.</summary>
    public static double RubberBandClamp(double value, double min, double max, double dimension = Stretch, double factor = RubberBandFactor)
    {
        if (value < min)
        {
            return min + RubberBandApply(value - min, dimension, factor);
        }
        if (value > max)
        {
            return max + RubberBandApply(value - max, dimension, factor);
        }
        return value;
    }

    /// <summary>
    /// Share of the pointer's velocity a stretched tape retains on release: the slope of the rubber-band curve
    /// at the current over-stretch: <c>factor · (1 − s / L)²</c>.
    /// </summary>
    public static double StretchSlope(double releasePosition, double maxPosition, double perPixel, double stretch = Stretch)
    {
        double over = releasePosition < 0.0 ? -releasePosition : releasePosition - maxPosition;
        if (over <= 0.0 || perPixel <= 0.0 || stretch <= 0.0)
        {
            return 1.0;
        }
        double remaining = Math.Max(0.0, 1.0 - over / perPixel / stretch);
        return RubberBandFactor * remaining * remaining;
    }

    /// <summary>Linear flick projection horizon: <c>velocity · Power</c>.</summary>
    public static double ProjectFlick(double velocity, double powerSeconds = Power)
        => velocity * powerSeconds;

    /// <summary>Exponential coast easing curve matching TKCode.Arc's <c>CoastEasing</c>: <c>1 − exp(−progress · rate)</c>.</summary>
    public static double CoastEase(double progress, double rate)
        => progress <= 0.0 ? 0.0 : progress >= 1.0 ? 1.0 : 1.0 - Math.Exp(-progress * rate);

    /// <summary>Arc Standard cubic-bezier(0.22, 1, 0.36, 1) easing used for rolling readout digits.</summary>
    public static double EaseStandard(double t)
    {
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;
        const double x1 = 0.22, y1 = 1.0, x2 = 0.36, y2 = 1.0;
        double u = t;
        for (int i = 0; i < 6; i++)
        {
            double inv = 1.0 - u;
            double bx = 3.0 * inv * inv * u * x1 + 3.0 * inv * u * u * x2 + u * u * u;
            double err = bx - t;
            if (Math.Abs(err) < 1e-6) break;
            double dbx = 3.0 * inv * inv * x1 + 6.0 * inv * u * (x2 - x1) + 3.0 * u * u * (1.0 - x2);
            if (Math.Abs(dbx) < 1e-6) break;
            u = Math.Clamp(u - err / dbx, 0.0, 1.0);
        }
        double invU = 1.0 - u;
        return 3.0 * invU * invU * u * y1 + 3.0 * invU * u * u * y2 + u * u * u;
    }

    /// <summary>Number of fractional decimals written in <paramref name="value"/> (e.g. 0.5 -> 1, 0.25 -> 2).</summary>
    public static int DecimalsOf(double value)
    {
        if (!double.IsFinite(value)) return 0;
        string text = value.ToString("R", CultureInfo.InvariantCulture);
        int exponent = text.IndexOfAny(['E', 'e']);
        if (exponent >= 0)
        {
            int exp = int.Parse(text.AsSpan(exponent + 1), CultureInfo.InvariantCulture);
            int dotBeforeExp = text.IndexOf('.');
            int mantissaDecimals = dotBeforeExp >= 0 && dotBeforeExp < exponent ? exponent - dotBeforeExp - 1 : 0;
            return Math.Max(0, mantissaDecimals - exp);
        }
        int dot = text.IndexOf('.');
        return dot < 0 ? 0 : text.Length - dot - 1;
    }

    /// <summary>Rounds <paramref name="value"/> onto the step grid starting at <paramref name="min"/> (halves round up) and clamps to [<paramref name="min"/>, <paramref name="max"/>].</summary>
    public static double Snap(double value, double min, double max, double step, int decimals)
    {
        double snapped = min + Math.Floor((value - min) / step + 0.5) * step;
        double rounded = Math.Round(snapped, Math.Clamp(decimals, 0, 15));
        if (rounded == 0.0) rounded = 0.0; // normalize -0.0
        return Math.Clamp(rounded, min, max);
    }

    /// <summary>Formats the readout value using <paramref name="formatter"/> or en-US <c>N{decimals}</c>.</summary>
    public static string FormatValue(double value, int decimals, Func<double, string>? formatter)
    {
        if (formatter is not null)
        {
            return formatter(value);
        }
        return value.ToString("N" + Math.Clamp(decimals, 0, 15).ToString(CultureInfo.InvariantCulture), s_culture);
    }

    /// <summary>
    /// Formats a major tick label: without a custom formatter, shows only the decimals needed by the major interval
    /// so a 0.5 kg step with MajorEvery=10 renders 30, 35, 40 instead of 30.0, 35.0, 40.0.
    /// </summary>
    public static string FormatMajorLabel(double value, double step, int majorEvery, int decimals, Func<double, string>? formatter)
    {
        if (formatter is not null)
        {
            return formatter(value);
        }
        int labelDecimals = Math.Min(decimals, DecimalsOf(Math.Round(step * majorEvery, Math.Clamp(decimals, 0, 15))));
        string fmt = labelDecimals == 0 ? "#,##0" : "#,##0." + new string('#', labelDecimals);
        return value.ToString(fmt, s_culture);
    }

    /// <summary>
    /// Splits formatted readout text such as <c>"$1,500"</c> or <c>"-12.5 deg"</c> into static prefix, numeric value,
    /// decimal count, grouping flag, and static suffix (exact port of TKCode.Arc's <c>SliderNumberText.TryParse</c>).
    /// </summary>
    public static bool TryParseNumberText(
        string text,
        out string prefix,
        out double number,
        out int decimals,
        out bool grouping,
        out string suffix)
    {
        prefix = string.Empty;
        suffix = string.Empty;
        number = 0.0;
        decimals = 0;
        grouping = false;
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        int first = -1;
        int last = -1;
        for (int i = 0; i < text.Length; i++)
        {
            if (char.IsAsciiDigit(text[i]))
            {
                if (first < 0) first = i;
                last = i;
            }
        }
        if (first < 0)
        {
            return false;
        }

        bool negative = first > 0 && (text[first - 1] == '-' || text[first - 1] == '\u2212');
        string core = text.Substring(first, last - first + 1);
        for (int i = 0; i < core.Length; i++)
        {
            char c = core[i];
            if (!char.IsAsciiDigit(c) && c != ',' && c != '.')
            {
                return false;
            }
        }

        grouping = core.Contains(',');
        int dot = core.IndexOf('.');
        decimals = dot < 0 ? 0 : core.Length - dot - 1;
        string plain = grouping ? core.Replace(",", string.Empty, StringComparison.Ordinal) : core;
        if (!double.TryParse(plain, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out number))
        {
            return false;
        }

        // Only use the rolling odometer when it formats back to the exact same core string.
        string checkFmt = (grouping ? "N" : "F") + decimals.ToString(CultureInfo.InvariantCulture);
        if (!string.Equals(number.ToString(checkFmt, s_culture), core, StringComparison.Ordinal))
        {
            return false;
        }

        if (negative)
        {
            number = -number;
            first--;
        }
        prefix = text.Substring(0, first);
        suffix = text.Substring(last + 1);
        return true;
    }

    /// <summary>Release velocity tracker over the last 6 pointer samples (zero allocation per sample).</summary>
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

        public void Add(double timeMs, double positionPx)
        {
            _timesMs[_next] = timeMs;
            _positions[_next] = positionPx;
            _next = (_next + 1) % Capacity;
            if (_count < Capacity) _count++;
        }

        /// <summary>
        /// Pixels per second over the kept samples; returns 0 if the pointer paused for &gt;= 60 ms
        /// before release or if sample span is &lt;= 8 ms.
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

    internal enum FlightMode : byte
    {
        Idle,
        Spring,
        Coast,
    }

    /// <summary>
    /// Closed-form analytical motion engine for the ruler tape position (in <see cref="UnitsPerTick"/> units):
    /// supports instant jumps, velocity-preserving damped springs (<see cref="GlideSpring"/> and <see cref="BandSpring"/>),
    /// and exponential flick coasting with zero heap allocations.
    /// </summary>
    internal struct TapeFlight
    {
        private FlightMode _mode;
        private double _value;
        private double _velocity;
        private double _start;
        private double _target;
        private double _elapsed;
        private double _duration;
        private double _rate;
        private SpringSpec _spring;
        private double _springX0;
        private double _springV0;

        public readonly double Value => _value;
        public readonly double Velocity => _velocity;
        public readonly double Target => _target;
        public readonly bool IsRunning => _mode != FlightMode.Idle;
        public readonly FlightMode Mode => _mode;

        public void Jump(double value)
        {
            _mode = FlightMode.Idle;
            _value = value;
            _target = value;
            _start = value;
            _velocity = 0.0;
            _elapsed = 0.0;
        }

        public void Stop()
        {
            _mode = FlightMode.Idle;
            _target = _value;
            _velocity = 0.0;
            _elapsed = 0.0;
        }

        public void StartSpring(double target, in SpringSpec spec, double initialVelocity)
        {
            _target = target;
            _spring = spec;
            _springX0 = _value - target;
            _springV0 = initialVelocity;
            _elapsed = 0.0;
            if (Math.Abs(_springX0) <= RestDelta * 0.5 && Math.Abs(_springV0) <= 1.0)
            {
                Jump(target);
                return;
            }
            _mode = FlightMode.Spring;
            _velocity = initialVelocity;
        }

        public void StartCoast(double target, double durationSeconds, double rate)
        {
            _start = _value;
            _target = target;
            _duration = Math.Max(1e-4, durationSeconds);
            _rate = Math.Max(1e-4, rate);
            _elapsed = 0.0;
            _mode = FlightMode.Coast;
            _velocity = (target - _start) * (_rate / _duration);
        }

        /// <summary>Advances the flight by <paramref name="dt"/> seconds. Returns true if it settled on this step.</summary>
        public bool Step(double dt)
        {
            if (_mode == FlightMode.Idle)
            {
                return false;
            }
            _elapsed += Math.Max(0.0, dt);

            if (_mode == FlightMode.Coast)
            {
                if (_elapsed >= _duration)
                {
                    _value = _target;
                    _velocity = 0.0;
                    _mode = FlightMode.Idle;
                    return true;
                }
                double progress = _elapsed / _duration;
                double decay = Math.Exp(-progress * _rate);
                _value = _start + (_target - _start) * (1.0 - decay);
                _velocity = (_target - _start) * (_rate / _duration) * decay;
                return false;
            }

            // Analytical closed-form damped harmonic oscillator
            var (x, v) = SpringSolver.Evaluate(_spring, _springX0, _springV0, _elapsed);
            if ((Math.Abs(x) <= RestDelta && Math.Abs(v) <= 2.0 && _elapsed >= 0.08) || _elapsed >= 6.0)
            {
                _value = _target;
                _velocity = 0.0;
                _mode = FlightMode.Idle;
                return true;
            }
            _value = _target + x;
            _velocity = v;
            return false;
        }
    }
}
