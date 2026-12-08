using System;
using AwA.Arc.Motion;

namespace AwA.Arc;

/// <summary>
/// Design tokens, indeterminate comet-arc equations, reduced-motion breathing pulse,
/// cubic-bezier easings, and zero-allocation spring/tween tracks for <see cref="ProgressRing"/>.
/// Mirrors <c>TKCode.Arc/Progress/ProgressRing/{ProgressRingToken,ProgressRingTrack,ProgressRingReadout}.cs</c>
/// and <c>TKCode.Arc.Core/Motion/ArcBusyPulse.cs</c> 1:1.
/// </summary>
internal static class ProgressRingMath
{
    /// <summary>One full base rotation in seconds during indeterminate mode (<c>ProgressRingTrack.TurnSeconds</c>).</summary>
    public const double TurnSeconds = 1.1;

    /// <summary>Sweep breathing period in seconds during indeterminate mode (<c>ProgressRingTrack.SweepPeriodSeconds</c>).</summary>
    public const double SweepPeriodSeconds = 1.65;

    /// <summary>Minimum indeterminate arc sweep fraction (22% = 79.2°).</summary>
    public const double MinIndeterminateSweep = 0.22;

    /// <summary>Maximum indeterminate arc sweep fraction (72% = 259.2°).</summary>
    public const double MaxIndeterminateSweep = 0.72;

    /// <summary>Resting indeterminate arc sweep fraction under reduced/off motion (75% = 270°).</summary>
    public const double RestingIndeterminateSweep = 0.75;

    /// <summary>One opacity breath period in seconds under reduced motion (<c>ArcBusyPulse.Period</c>).</summary>
    public const double PulsePeriod = 1.8;

    /// <summary>Minimum opacity at the bottom of a reduced-motion breath (<c>ArcBusyPulse.MinOpacity</c>).</summary>
    public const double PulseMinOpacity = 0.45;

    /// <summary>Delay before completion arc color crossfade and checkmark reveal begin (200 ms).</summary>
    public const double CompleteDelaySeconds = 0.2;

    /// <summary>Duration of Standard tween (240 ms, <c>ArcMotionPresets.Standard</c>).</summary>
    public const double StandardDurationSeconds = 0.24;

    /// <summary>Duration of Fast tween (160 ms, <c>ArcMotionPresets.Fast</c>).</summary>
    public const double FastDurationSeconds = 0.16;

    /// <summary>Duration of Instant tween (120 ms, <c>ArcMotionPresets.Instant</c>).</summary>
    public const double InstantDurationSeconds = 0.12;

    /// <summary>Maximum frame step clamped during animation ticks.</summary>
    public const double MaxFrameDt = 0.05;

    /// <summary>
    /// Computes the whole percentage (0–100) for <paramref name="value"/> in [<paramref name="minimum"/>, <paramref name="maximum"/>],
    /// matching <c>TKCode.Arc.ProgressRing.ComputePercentage</c> 1:1.
    /// </summary>
    public static int ComputePercentage(double value, double minimum, double maximum)
    {
        double min = double.IsNaN(minimum) ? 0.0 : minimum;
        double max = double.IsNaN(maximum) || maximum <= min ? min + 100.0 : maximum;
        double clamped = Math.Clamp(double.IsNaN(value) ? min : value, min, max);
        return (int)Math.Round((clamped - min) / (max - min) * 100.0, MidpointRounding.AwayFromZero);
    }

    /// <summary>Computes the clamped exact percentage (0–100) for smooth fractional arc display.</summary>
    public static double ComputeExactPercentage(double value, double minimum, double maximum)
    {
        double min = double.IsNaN(minimum) ? 0.0 : minimum;
        double max = double.IsNaN(maximum) || maximum <= min ? min + 100.0 : maximum;
        double clamped = Math.Clamp(double.IsNaN(value) ? min : value, min, max);
        return (clamped - min) / (max - min) * 100.0;
    }

    /// <summary>Current base rotation angle in degrees during indeterminate mode (<c>ProgressRingTrack.IndeterminateAngle</c>).</summary>
    public static double EvaluateIndeterminateAngle(double phaseSeconds)
    {
        if (!(phaseSeconds > 0.0) || !double.IsFinite(phaseSeconds))
        {
            return 0.0;
        }
        return (phaseSeconds / TurnSeconds * 360.0) % 360.0;
    }

    /// <summary>Current sweep fraction (0–1) during indeterminate mode (<c>ProgressRingTrack.IndeterminateSweep</c>).</summary>
    public static double EvaluateIndeterminateSweep(double phaseSeconds, bool spinning)
    {
        if (!spinning)
        {
            return RestingIndeterminateSweep;
        }
        double wave = 0.5 - 0.5 * Math.Cos(phaseSeconds / SweepPeriodSeconds * Math.PI * 2.0);
        return MinIndeterminateSweep + (MaxIndeterminateSweep - MinIndeterminateSweep) * wave;
    }

    /// <summary>Advances the reduced-motion breathing pulse phase (<c>ArcBusyPulse.Advance</c>).</summary>
    public static double AdvancePulse(double phaseSeconds, double deltaSeconds)
    {
        double next = (phaseSeconds + Math.Max(0.0, deltaSeconds)) % PulsePeriod;
        return double.IsFinite(next) ? next : 0.0;
    }

    /// <summary>Evaluates reduced-motion pulse opacity at <paramref name="phaseSeconds"/> (<c>ArcBusyPulse.Opacity</c>).</summary>
    public static double EvaluatePulseOpacity(double phaseSeconds)
    {
        if (!(phaseSeconds > 0.0) || !double.IsFinite(phaseSeconds))
        {
            return 1.0;
        }
        double phase = (phaseSeconds % PulsePeriod) / PulsePeriod;
        double half = phase < 0.5 ? phase * 2.0 : (1.0 - phase) * 2.0;
        return 1.0 - (1.0 - PulseMinOpacity) * (1.0 - Math.Cos(Math.PI * half)) * 0.5;
    }

    /// <summary>Evaluates <c>ArcEasings.Standard</c>: <c>cubic-bezier(0.22, 1, 0.36, 1)</c>.</summary>
    public static double EaseStandard(double t) => EvaluateCubicBezier(0.22, 1.0, 0.36, 1.0, t);

    /// <summary>Evaluates <c>ArcEasings.Enter</c>: <c>cubic-bezier(0.16, 1, 0.3, 1)</c>.</summary>
    public static double EaseEnter(double t) => EvaluateCubicBezier(0.16, 1.0, 0.3, 1.0, t);

    /// <summary>Evaluates linear easing clamped to [0, 1].</summary>
    public static double EaseLinear(double t) => Math.Clamp(t, 0.0, 1.0);

    private static double EvaluateCubicBezier(double x1, double y1, double x2, double y2, double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        // Newton-Raphson with bisection fallback to solve B_x(u) = x
        double u = x;
        double lo = 0.0;
        double hi = 1.0;
        for (int i = 0; i < 8; i++)
        {
            double bx = SampleBezier(x1, x2, u) - x;
            if (Math.Abs(bx) < 1e-6)
            {
                break;
            }
            if (bx < 0.0) lo = u;
            else hi = u;

            double dbx = SampleBezierDerivative(x1, x2, u);
            if (Math.Abs(dbx) > 1e-6)
            {
                double next = u - bx / dbx;
                u = next > lo && next < hi ? next : (lo + hi) * 0.5;
            }
            else
            {
                u = (lo + hi) * 0.5;
            }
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

    /// <summary>Resolved geometry and typography metrics matching <c>ProgressRingToken.cs</c> 1:1.</summary>
    public readonly record struct RingMetrics(
        float Diameter,
        float StrokeWidth,
        float ValueFontSize,
        float CheckSize,
        float LabelMarginTop,
        float LabelLineHeight,
        float LabelFontSize);

    /// <summary>
    /// Resolves exact <c>ProgressRingToken</c> metrics for a preset and density, applying optional explicit
    /// pixel diameter and stroke overrides while preserving well-proportioned typography and checkmark size.
    /// </summary>
    public static RingMetrics ResolveMetrics(
        ControlSize sizePreset,
        ArcDensity density,
        float? explicitSize,
        float? explicitStrokeWidth)
    {
        bool compact = density == ArcDensity.Compact;
        float labelMarginTop = compact ? 6f : 8f;
        float labelLineHeight = compact ? 13f * 1.38f : 19.6f;
        float labelFontSize = compact ? 13f : 14f;

        if (!explicitSize.HasValue)
        {
            float diameter;
            float stroke;
            float valueFont;
            float checkSize;
            if (compact)
            {
                (diameter, stroke, valueFont, checkSize) = sizePreset switch
                {
                    ControlSize.Small => (16f, 2f, 8f, 8f),
                    ControlSize.Large => (52f, 3.5f, 12f, 20f),
                    _ => (32f, 2.5f, 10f, 14f),
                };
            }
            else
            {
                (diameter, stroke, valueFont, checkSize) = sizePreset switch
                {
                    ControlSize.Small => (20f, 2f, 9f, 10f),
                    ControlSize.Large => (64f, 4f, 14f, 24f),
                    _ => (40f, 3f, 11f, 16f),
                };
            }

            if (explicitStrokeWidth.HasValue)
            {
                stroke = Math.Clamp(explicitStrokeWidth.Value, 1f, diameter * 0.35f);
            }

            return new RingMetrics(diameter, stroke, valueFont, checkSize, labelMarginTop, labelLineHeight, labelFontSize);
        }

        float customDiameter = MathF.Max(16f, explicitSize.Value);
        float customStroke = explicitStrokeWidth.HasValue
            ? Math.Clamp(explicitStrokeWidth.Value, 1f, customDiameter * 0.35f)
            : customDiameter <= 24f
                ? 2f
                : customDiameter <= 44f
                    ? 3f
                    : Math.Clamp(MathF.Round(customDiameter / 16f * 2f) * 0.5f, 3.5f, 6f);

        float customValueFont = customDiameter <= 24f
            ? 9f
            : customDiameter <= 44f
                ? 11f
                : customDiameter <= 68f
                    ? 14f
                    : MathF.Min(20f, MathF.Round(customDiameter * 0.21f));

        float customCheckSize = customDiameter <= 24f
            ? 10f
            : customDiameter <= 44f
                ? 16f
                : customDiameter <= 68f
                    ? 24f
                    : MathF.Min(36f, MathF.Round(customDiameter * 0.375f));

        return new RingMetrics(customDiameter, customStroke, customValueFont, customCheckSize, labelMarginTop, labelLineHeight, labelFontSize);
    }

    public enum EasingKind : byte
    {
        Linear,
        Standard,
        Enter,
    }

    /// <summary>
    /// Closed-form velocity-preserving spring track (supports optional delay, matching <c>MotionValue&lt;double&gt;</c>
    /// in <c>TKCode.Arc</c>) without allocating or mutating reactive <c>State&lt;T&gt;</c>.
    /// </summary>
    public struct SpringTrack
    {
        public double Value;
        public double Target;
        public double Velocity;
        public bool IsRunning;

        private SpringSpec _spec;
        private double _x0;
        private double _v0;
        private double _delayRemaining;
        private double _elapsed;
        private double _restDelta;
        private double _restSpeed;

        public void Jump(double value)
        {
            Value = value;
            Target = value;
            Velocity = 0.0;
            IsRunning = false;
            _delayRemaining = 0.0;
            _elapsed = 0.0;
        }

        public void AnimateTo(double target, SpringSpec spec, double delaySeconds = 0.0, double restDelta = 0.005, double restSpeed = 0.02)
        {
            if (Math.Abs(Value - target) < restDelta && Math.Abs(Velocity) < restSpeed && delaySeconds <= 0.0)
            {
                Jump(target);
                return;
            }
            Target = target;
            _spec = spec;
            _x0 = Value - target;
            _v0 = Velocity;
            _delayRemaining = Math.Max(0.0, delaySeconds);
            _elapsed = 0.0;
            _restDelta = restDelta;
            _restSpeed = restSpeed;
            IsRunning = true;
        }

        public bool Step(double dt)
        {
            if (!IsRunning)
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

            _elapsed += dt;
            var (dx, v) = SpringSolver.Evaluate(_spec, _x0, _v0, _elapsed);
            Value = Target + dx;
            Velocity = v;

            if ((Math.Abs(dx) < _restDelta && Math.Abs(v) < _restSpeed) || _elapsed > 8.0)
            {
                Value = Target;
                Velocity = 0.0;
                IsRunning = false;
                return false;
            }
            return true;
        }
    }

    /// <summary>
    /// Zero-allocation delayed cubic-bezier tween track (matching <c>MotionSpec.Tween</c> in <c>TKCode.Arc</c>).
    /// </summary>
    public struct TweenTrack
    {
        public double Value;
        public double Target;
        public bool IsRunning;

        private double _from;
        private double _delayRemaining;
        private double _duration;
        private double _elapsed;
        private EasingKind _easing;

        public void Jump(double value)
        {
            Value = value;
            Target = value;
            _from = value;
            _delayRemaining = 0.0;
            _duration = 0.0;
            _elapsed = 0.0;
            IsRunning = false;
        }

        public void AnimateTo(double target, double durationSeconds, EasingKind easing, double delaySeconds = 0.0)
        {
            if (durationSeconds <= 0.0 && delaySeconds <= 0.0)
            {
                Jump(target);
                return;
            }
            if (Math.Abs(Value - target) < 1e-5 && delaySeconds <= 0.0)
            {
                Jump(target);
                return;
            }
            _from = Value;
            Target = target;
            _duration = Math.Max(1e-4, durationSeconds);
            _delayRemaining = Math.Max(0.0, delaySeconds);
            _elapsed = 0.0;
            _easing = easing;
            IsRunning = true;
        }

        public bool Step(double dt)
        {
            if (!IsRunning)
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

            _elapsed += dt;
            double progress = Math.Clamp(_elapsed / _duration, 0.0, 1.0);
            double eased = _easing switch
            {
                EasingKind.Standard => EaseStandard(progress),
                EasingKind.Enter => EaseEnter(progress),
                _ => EaseLinear(progress),
            };
            Value = _from + (Target - _from) * eased;

            if (progress >= 1.0)
            {
                Value = Target;
                IsRunning = false;
                return false;
            }
            return true;
        }
    }
}
