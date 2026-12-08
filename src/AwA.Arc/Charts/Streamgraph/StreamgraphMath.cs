using System;
using System.Collections.Generic;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc;

/// <summary>
/// Pure algorithmic &amp; spring-physics engine for <see cref="Streamgraph"/>, porting TKCode.Arc's
/// 161-point monotone cubic resampling, inside-out layer stacking, Byron &amp; Wattenberg wiggle baseline
/// with least-squares leveling, category axis label picking, stream neutral ramp, and zero-allocation
/// closed-form spring arrays.
/// </summary>
public static class StreamgraphMath
{
    /// <summary>Shared horizontal sample grid resolution matching TKCode.Arc (<c>Samples = 161</c>).</summary>
    public const int Samples = 161;

    /// <summary>Vertical plot padding in logical pixels matching TKCode.Arc (<c>Pad = 10</c>).</summary>
    public const double PlotPad = 10.0;

    /// <summary>Tooltip gap from the vertical crosshair in logical pixels (<c>TipGap = 14</c>).</summary>
    public const double TipGap = 14.0;

    /// <summary>Time axis row height beneath the stream plot (<c>StreamgraphToken.AxisRowHeight = 26</c>).</summary>
    public const double AxisRowHeight = 26.0;

    /// <summary>Minimum spacing in logical pixels between category axis labels (<c>72</c>).</summary>
    public const double AxisLabelSpacing = 72.0;

    /// <summary>Minimum layer thickness in logical pixels to display an inline direct label (<c>19</c>).</summary>
    public const double MinDirectLabelThickness = 19.0;

    /// <summary>Resting layer fill tint share mixed into Surface (<c>0.82</c>).</summary>
    public const double RestingTintShare = 0.82;

    /// <summary>Shape morph &amp; presence hide/show spring (<c>visualDuration = 0.4, bounce = 0</c>).</summary>
    public static readonly SpringSpec SettleSpring = SpringSpec.FromVisual(0.4, 0.0);

    /// <summary>Initial reveal swell spring (<c>visualDuration = 0.9, bounce = 0</c>).</summary>
    public static readonly SpringSpec SwellSpring = SpringSpec.FromVisual(0.9, 0.0);

    /// <summary>Crosshair &amp; floating tooltip follow spring (<c>visualDuration = 0.26, bounce = 0.12</c>).</summary>
    public static readonly SpringSpec FollowSpring = SpringSpec.FromVisual(0.26, 0.12);

    /// <summary>Neutral foreground-in-surface shares after Series1–4 (<c>ChartNeutralRamp.Stream</c>).</summary>
    private static readonly double[] s_streamNeutralSteps = [0.30, 0.18, 0.24, 0.14];

    /// <summary>
    /// Computes Fritsch–Carlson / d3 <c>monotoneX</c> cubic tangents for evenly spaced values so interpolated
    /// streams never overshoot local extrema.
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

    /// <summary>Evaluates a cubic Hermite segment between <paramref name="a"/> and <paramref name="b"/> at <paramref name="t"/> in [0, 1].</summary>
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
    /// Resamples raw non-negative series values onto <paramref name="count"/> evenly spaced samples (default 161)
    /// using monotone cubic Hermite interpolation — never past segment bounds, never below zero.
    /// </summary>
    public static double[] Resample(ReadOnlySpan<double> raw, int count = Samples)
    {
        var output = new double[count];
        ResampleInto(raw, output);
        return output;
    }

    /// <summary>Zero-allocation variant of <see cref="Resample"/> writing into <paramref name="output"/>.</summary>
    public static void ResampleInto(ReadOnlySpan<double> raw, Span<double> output)
    {
        int count = output.Length;
        if (count == 0)
        {
            return;
        }
        if (raw.Length == 0)
        {
            output.Clear();
            return;
        }

        double[] values = new double[raw.Length];
        for (int i = 0; i < raw.Length; i++)
        {
            double v = raw[i];
            values[i] = double.IsFinite(v) && v > 0.0 ? v : 0.0;
        }

        if (values.Length == 1)
        {
            output.Fill(values[0]);
            return;
        }

        int last = values.Length - 1;
        double[] tangents = new double[values.Length];
        MonotoneTangents(values, 1.0, tangents);

        for (int k = 0; k < count; k++)
        {
            double at = count > 1 ? (double)k / (count - 1) * last : 0.0;
            int seg = Math.Min(last - 1, (int)Math.Floor(at));
            double t = at - seg;
            double a = values[seg];
            double b = values[seg + 1];
            double h = Hermite(a, b, tangents[seg], tangents[seg + 1], 1.0, t);
            output[k] = Math.Clamp(h, Math.Min(a, b), Math.Max(a, b));
        }
    }

    /// <summary>
    /// Computes the inside-out layer stack order matching TKCode.Arc:
    /// the first layer sits in the middle of the stream and subsequent layers alternate above and below it;
    /// <see cref="StreamOffset.Zero"/> stacks layers bottom-to-top in declaration order.
    /// </summary>
    public static int[] StackOrder(int count, StreamOffset mode)
    {
        if (count <= 0)
        {
            return Array.Empty<int>();
        }
        var order = new List<int>(count);
        for (int i = 0; i < count; i++)
        {
            if (mode == StreamOffset.Zero || i == 0 || (i & 1) == 1)
            {
                order.Add(i);
            }
            else
            {
                order.Insert(0, i);
            }
        }
        return order.ToArray();
    }

    /// <summary>
    /// Computes the baseline under the stacked layers across <paramref name="samples"/> grid points:
    /// <list type="bullet">
    /// <item><see cref="StreamOffset.Zero"/>: flat 0 baseline.</item>
    /// <item><see cref="StreamOffset.Silhouette"/>: centered <c>-total[j] / 2</c>.</item>
    /// <item><see cref="StreamOffset.Wiggle"/>: Byron &amp; Wattenberg slope-variance minimizer with least-squares center leveling so the stream never tilts off the plot.</item>
    /// </list>
    /// </summary>
    public static void ComputeBaseline(
        StreamOffset mode,
        ReadOnlySpan<int> stackOrder,
        ReadOnlySpan<double> scaled,
        ReadOnlySpan<double> totals,
        Span<double> baseline,
        int samples = Samples)
    {
        baseline.Clear();
        int count = stackOrder.Length;
        if (mode == StreamOffset.Zero || count == 0 || samples <= 0)
        {
            return;
        }

        if (mode == StreamOffset.Silhouette)
        {
            for (int j = 0; j < samples; j++)
            {
                baseline[j] = -totals[j] * 0.5;
            }
            return;
        }

        // Byron & Wattenberg wiggle baseline
        for (int j = 1; j < samples; j++)
        {
            double s1 = 0.0;
            double s2 = 0.0;
            double below = 0.0;
            for (int k = 0; k < count; k++)
            {
                int s = stackOrder[k];
                int idx = s * samples + j;
                double value = scaled[idx];
                double change = value - scaled[idx - 1];
                s1 += value;
                s2 += (below + change * 0.5) * value;
                below += change;
            }
            baseline[j] = baseline[j - 1] - (s1 != 0.0 ? s2 / s1 : 0.0);
        }

        // Least-squares linear regression through the vertical center of the stream so it stays level
        double mx = (samples - 1) * 0.5;
        double my = 0.0;
        for (int j = 0; j < samples; j++)
        {
            my += baseline[j] + totals[j] * 0.5;
        }
        my /= samples;

        double num = 0.0;
        double den = 0.0;
        for (int j = 0; j < samples; j++)
        {
            double dx = j - mx;
            double center = baseline[j] + totals[j] * 0.5;
            num += dx * (center - my);
            den += dx * dx;
        }
        double slope = den != 0.0 ? num / den : 0.0;
        for (int j = 0; j < samples; j++)
        {
            baseline[j] -= my + slope * (j - mx);
        }
    }

    /// <summary>
    /// Picks non-overlapping category axis label indices counted backward from the newest label so the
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
    /// Resolves the official Arc streamgraph series color: <c>Series1..Series4</c> for indices 0–3,
    /// followed by <c>ChartNeutralRamp.Stream</c> (30%, 18%, 24%, 14% foreground mixed into surface in OKLab).
    /// </summary>
    public static Color SeriesColor(int order, ArcDesignTokens tokens)
    {
        return order switch
        {
            0 => tokens.Series1,
            1 => tokens.Series2,
            2 => tokens.Series3,
            3 => tokens.Series4,
            _ => Oklch.MixOklab(tokens.Surface, tokens.Foreground, s_streamNeutralSteps[(order - 4) % s_streamNeutralSteps.Length]),
        };
    }

    /// <summary>
    /// Resting stream layer tint: 82% series color mixed into <see cref="ArcDesignTokens.Surface"/> in OKLab
    /// (matching TKCode.Arc <c>ChartPalette.Mix(color, 0.82, palette.Surface)</c>).
    /// </summary>
    public static Color RestingTint(Color seriesColor, ArcDesignTokens tokens)
        => Oklch.MixOklab(tokens.Surface, seriesColor, RestingTintShare);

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

    /// <summary>Standard CSS ease-out-ish cubic bezier <c>(0.2, 0, 0, 1)</c> approximation for fast fades.</summary>
    public static double EaseStandard(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        // Smooth fast-out standard curve matching ArcEasings.Standard
        double inv = 1.0 - t;
        return 1.0 - inv * inv * inv;
    }

    /// <summary>
    /// Zero-allocation closed-form spring array matching TKCode.Arc's <c>ChartSpringArray</c>:
    /// evaluates the harmonic oscillator basis once per frame and updates every element preserving velocity on retarget.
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

    /// <summary>Single-scalar standard eased tween for fast opacity fades (120–160 ms).</summary>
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
