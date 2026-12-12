using System;
using System.Globalization;
using AwA.Arc.Motion;

namespace AwA.Arc;

/// <summary>
/// Exact 1:1 physics, rubber-band math, spring/tween channels, velocity tracking, sway follower, and formatting
/// ported directly from TKCode.Arc's <c>ElasticSlider.cs</c>, <c>ElasticSliderRail.cs</c>,
/// <c>ElasticSliderSway.cs</c>, <c>SliderBubble.cs</c>, and <c>SliderMath.cs</c>.
/// </summary>
internal static class ElasticSliderPhysics
{
    /// <summary>Position units across the full track (0..1000 per-mille).</summary>
    public const double TrackSpan = 1000.0;

    /// <summary>Pixels the track may stretch past either end.</summary>
    public const double Stretch = 26.0;

    /// <summary>iOS rubber-band resistance factor (Arc default).</summary>
    public const double RubberFactor = 0.55;

    /// <summary>Pixel reach of a magnetic detent while dragging.</summary>
    public const double DetentPixels = 7.0;

    /// <summary>Speed (px/s) a key press at a limit hits the wall with.</summary>
    public const double BumpSpeed = 260.0;

    /// <summary>Extra pointer hit radius around the thumb disc (Arc's 12 px ::after reach).</summary>
    public const double ThumbReach = 12.0;

    /// <summary>Thumb scale while held/dragged (1.28x).</summary>
    public const double LiftedScale = 1.28;

    /// <summary>Press thickening multiplier on track vertical scale (+45%).</summary>
    public const double PressThickenFactor = 0.45;

    /// <summary>Volume-conserving vertical squash multiplier at full stretch (-32%).</summary>
    public const double StretchThinFactor = 0.32;

    /// <summary>How long the floating value tag lingers after release (ms).</summary>
    public const double LingerMs = 700.0;

    /// <summary>Detent tick pop duration (1 -> 2.1 -> 1 over 0.34 s).</summary>
    public const double PulseDurationSec = 0.34;

    /// <summary>Peak detent tick scale during pop.</summary>
    public const double PulsePeakScale = 2.1;

    /// <summary>Maximum tag sway tilt in degrees.</summary>
    public const double MaxSwayDeg = 11.0;

    /// <summary>Conversion factor from horizontal tag speed (px/s) to tilt angle (degrees).</summary>
    public const double SwayAngleFactor = 0.009;

    /// <summary>Tag scale/sway pivot along Y as a fraction of bubble height (1.3 = near thumb center).</summary>
    public const double TagPivotY = 1.3;

    /// <summary>Tag enter/exit spring &amp; tween geometry.</summary>
    public const double TagEnterScale = 0.7;
    public const double TagExitScale = 0.85;
    public const double TagEnterLiftPx = 6.0;
    public const double TagExitLiftPx = 4.0;
    public const double TagBlurRadiusPx = 2.0;

    /// <summary>Token geometry constants from <c>ElasticSliderToken.cs</c>.</summary>
    public const double DefaultThumbDiameter = 24.0;
    public const double DefaultTrackThickness = 8.0;
    public const double TickDiameter = 4.0;
    public const double TagGap = 10.0;
    public const double CoarsePointerExtraTagGap = 10.0;
    public const double TagMinHeight = 28.0;
    public const double TagPadX = 12.0;
    public const double MarksHeight = 20.0;
    public const double RailMinHeight = 24.0;

    /// <summary>Durations from <c>ArcMotionPresets</c> / <c>ElasticSlider</c>.</summary>
    public const double InstantDurationSec = 0.12;
    public const double FastDurationSec = 0.16;
    public const double ReducedEnterDurationSec = 0.15;

    /// <summary>Clamp per-frame dt to protect spring integration against background pauses.</summary>
    public const double MaxFrameDt = 0.05;

    /// <summary>Thumb, press, lift, lag, and bubble enter spring (Arc Snappy: 0.26 s, bounce 0.12).</summary>
    public static readonly SpringSpec ThumbSpring = ArcMotionPresets.Snappy;

    /// <summary>Rubber-band snap-back and keyboard wall bump spring (0.5 s, bounce 0.42).</summary>
    public static readonly SpringSpec SnapBackSpring = SpringSpec.FromVisual(0.5, 0.42);

    /// <summary>Soft follower spring for the floating value tag (stiffness 420, damping 30, mass 0.7).</summary>
    public static readonly SpringSpec SwaySpring = SpringSpec.FromPhysical(420.0, 30.0, 0.7);

    private static readonly CultureInfo s_culture = global::AwA.Arc.ArcCulture.Get("en-US");

    /// <summary>
    /// iOS-style rubber-band resistance: travel past a limit gives less and less and never exceeds
    /// <paramref name="limit"/> pixels: <c>sign(d) · (1 − 1 / (|d| · 0.55 / limit + 1)) · limit</c>.
    /// </summary>
    public static double Rubber(double distance, double limit = Stretch)
    {
        if (limit <= 0.0 || distance == 0.0 || double.IsNaN(distance))
        {
            return 0.0;
        }
        return Math.Sign(distance) * (1.0 - 1.0 / (Math.Abs(distance) * RubberFactor / limit + 1.0)) * limit;
    }

    /// <summary>Computes the track's horizontal stretch scale (<c>1 + |over| / trackWidth</c>).</summary>
    public static double ComputeScaleX(double over, double trackWidth)
        => trackWidth > 0.0 ? 1.0 + Math.Abs(over) / trackWidth : 1.0;

    /// <summary>
    /// Computes the track's volume-conserving vertical scale:
    /// <c>(1 + press * 0.45) * (1 - |over| / 26 * 0.32)</c>.
    /// </summary>
    public static double ComputeScaleY(double press, double over)
        => Math.Max(0.01, (1.0 + press * PressThickenFactor) * (1.0 - Math.Abs(over) / Stretch * StretchThinFactor));

    /// <summary>Computes the floating tag's velocity-driven sway angle in degrees (clamped to [-11, 11]).</summary>
    public static double ComputeSwayAngle(double swayVelocityPerMille, double trackWidth)
        => Math.Clamp(-swayVelocityPerMille / TrackSpan * trackWidth * SwayAngleFactor, -MaxSwayDeg, MaxSwayDeg);

    /// <summary>Computes the detent tick pop scale (1 -> 2.1 -> 1 over 0.34 s, each half on Enter ease).</summary>
    public static double ComputePulseScale(double progress)
    {
        if (progress <= 0.0 || progress >= 1.0)
        {
            return 1.0;
        }
        return progress < 0.5
            ? 1.0 + (PulsePeakScale - 1.0) * EaseEnter(progress / 0.5)
            : PulsePeakScale - (PulsePeakScale - 1.0) * EaseEnter((progress - 0.5) / 0.5);
    }

    /// <summary>Number of fractional decimals written in <paramref name="value"/> (0.25 -> 2).</summary>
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

    /// <summary>Rounds to the step grid starting at <paramref name="min"/> (halves round up).</summary>
    public static double Snap(double value, double min, double max, double step, int decimals)
    {
        double safeMax = Math.Max(min, max);
        double snapped = min + Math.Floor((value - min) / step + 0.5) * step;
        double rounded = Math.Round(snapped, Math.Clamp(decimals, 0, 15));
        if (rounded == 0.0) rounded = 0.0;
        return Math.Clamp(rounded, min, safeMax);
    }

    /// <summary>Arc's default large step: a tenth of the range on the step grid, never less than one step.</summary>
    public static double DefaultLargeStep(double min, double max, double step, int decimals)
    {
        double raw = min + (max - min) / 10.0;
        double snapped = min + Math.Floor((raw - min) / step + 0.5) * step;
        snapped = Math.Round(snapped, Math.Clamp(decimals, 0, 15));
        return Math.Max(step, snapped - min);
    }

    /// <summary>Formats <paramref name="value"/> using <paramref name="formatter"/> or en-US <c>N{decimals}</c>.</summary>
    public static string FormatValue(double value, int decimals, Func<double, string>? formatter)
    {
        if (formatter is not null)
        {
            return formatter(value);
        }
        return value.ToString("N" + Math.Clamp(decimals, 0, 15).ToString(CultureInfo.InvariantCulture), s_culture);
    }

    /// <summary>Arc Enter cubic-bezier(0.16, 1, 0.3, 1).</summary>
    public static double EaseEnter(double t) => SolveCubicBezier(t, 0.16, 1.0, 0.3, 1.0);

    /// <summary>Arc Standard cubic-bezier(0.22, 1, 0.36, 1).</summary>
    public static double EaseStandard(double t) => SolveCubicBezier(t, 0.22, 1.0, 0.36, 1.0);

    private static double SolveCubicBezier(double t, double x1, double y1, double x2, double y2)
    {
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;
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

    /// <summary>Zero-allocation 6-sample velocity tracker matching TKCode.Arc's <c>SliderVelocityTracker</c>.</summary>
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
            if (_count < Capacity) _count++;
        }

        /// <summary>
        /// Units per second over kept samples; returns 0 if paused >= 60 ms or span &lt;= 8 ms.
        /// </summary>
        public double Velocity(double nowMs)
        {
            if (_count < 2) return 0.0;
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

    /// <summary>Analytical closed-form spring channel (zero heap allocation).</summary>
    internal struct SpringChannel
    {
        private double _value;
        private double _velocity;
        private double _target;
        private double _x0;
        private double _v0;
        private double _elapsed;
        private double _restDelta;
        private double _restSpeed;
        private SpringSpec _spec;
        private bool _running;

        public SpringChannel(double initial, double restDelta, double restSpeed)
        {
            _value = initial;
            _target = initial;
            _restDelta = restDelta;
            _restSpeed = restSpeed;
            _spec = ThumbSpring;
        }

        public readonly double Value => _value;
        public readonly double Velocity => _velocity;
        public readonly double Target => _target;
        public readonly bool IsRunning => _running;

        public void Jump(double value)
        {
            _value = value;
            _target = value;
            _velocity = 0.0;
            _x0 = 0.0;
            _v0 = 0.0;
            _elapsed = 0.0;
            _running = false;
        }

        public void AnimateTo(double target, in SpringSpec spec, double? initialVelocity = null)
        {
            double v0 = initialVelocity ?? _velocity;
            double x0 = _value - target;
            _target = target;
            _spec = spec;
            _x0 = x0;
            _v0 = v0;
            _elapsed = 0.0;
            if (Math.Abs(x0) <= _restDelta && Math.Abs(v0) <= _restSpeed)
            {
                Jump(target);
                return;
            }
            _velocity = v0;
            _running = true;
        }

        public bool Step(double dt)
        {
            if (!_running) return false;
            _elapsed += Math.Max(0.0, dt);
            var (x, v) = SpringSolver.Evaluate(_spec, _x0, _v0, _elapsed);
            if ((Math.Abs(x) <= _restDelta && Math.Abs(v) <= _restSpeed && _elapsed >= 0.04) || _elapsed >= 5.0)
            {
                _value = _target;
                _velocity = 0.0;
                _running = false;
                return false;
            }
            _value = _target + x;
            _velocity = v;
            return true;
        }
    }

    internal enum EaseKind : byte
    {
        Linear,
        Enter,
        Standard,
    }

    /// <summary>Zero-allocation timed tween channel (linear, Enter, or Standard cubic-bezier).</summary>
    internal struct TweenChannel
    {
        private double _value;
        private double _from;
        private double _target;
        private double _elapsed;
        private double _duration;
        private EaseKind _ease;
        private bool _running;

        public TweenChannel(double initial)
        {
            _value = initial;
            _from = initial;
            _target = initial;
        }

        public readonly double Value => _value;
        public readonly bool IsRunning => _running;

        public void Jump(double value)
        {
            _value = value;
            _from = value;
            _target = value;
            _elapsed = 0.0;
            _duration = 0.0;
            _running = false;
        }

        public void AnimateTo(double target, double durationSec, EaseKind ease)
        {
            if (durationSec <= 1e-5 || Math.Abs(_value - target) <= 1e-6)
            {
                Jump(target);
                return;
            }
            _from = _value;
            _target = target;
            _elapsed = 0.0;
            _duration = durationSec;
            _ease = ease;
            _running = true;
        }

        public bool Step(double dt)
        {
            if (!_running) return false;
            _elapsed += Math.Max(0.0, dt);
            if (_elapsed >= _duration)
            {
                _value = _target;
                _running = false;
                return false;
            }
            double t = _elapsed / _duration;
            double eased = _ease switch
            {
                EaseKind.Enter => EaseEnter(t),
                EaseKind.Standard => EaseStandard(t),
                _ => t,
            };
            _value = _from + (_target - _from) * eased;
            return true;
        }
    }

    /// <summary>
    /// Direct 1:1 port of TKCode.Arc's <c>ElasticSliderSway</c>: soft spring follower
    /// (stiffness 420, damping 30, mass 0.7) whose lag and velocity drive the value tag's position and tilt.
    /// </summary>
    internal struct SwayFollower
    {
        private double _position;
        private double _velocity;
        private double _target;
        private bool _running;

        public readonly double Position => _position;
        public readonly double Velocity => _velocity;
        public readonly bool IsRunning => _running;

        public void Jump(double value)
        {
            _position = value;
            _target = value;
            _velocity = 0.0;
            _running = false;
        }

        public void Follow(double target, bool animate)
        {
            _target = target;
            if (!animate)
            {
                Jump(target);
                return;
            }
            if (_running || (Math.Abs(_position - _target) < 0.01 && Math.Abs(_velocity) < 0.1))
            {
                return;
            }
            _running = true;
        }

        public bool Step(double dt)
        {
            if (!_running) return false;
            var (x, v) = SpringSolver.Evaluate(SwaySpring, _position - _target, _velocity, Math.Max(0.0, dt));
            _position = _target + x;
            _velocity = v;
            if (Math.Abs(x) < 0.05 && Math.Abs(v) < 0.5)
            {
                _position = _target;
                _velocity = 0.0;
                _running = false;
                return false;
            }
            return true;
        }
    }
}
