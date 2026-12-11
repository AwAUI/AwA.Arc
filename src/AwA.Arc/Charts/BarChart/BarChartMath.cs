using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc;

/// <summary>Clean gridline tick values for a numeric value axis.</summary>
public readonly record struct BarChartTickSet(double Min, double Max, double Step, double[] Ticks)
{
    public static readonly BarChartTickSet Default = BarChartMath.ComputeNiceTicks(100.0);
}

/// <summary>
/// Pure algorithmic, layout, color-mixing, and zero-allocation spring-physics engine for <see cref="BarChart"/>,
/// porting TKCode.Arc's <c>BarChart</c>, <c>BarChartToken</c>, <c>ChartScales</c>, <c>ChartValueAxis</c>,
/// <c>ChartPalette</c>, and <c>ChartSpringArray</c> 1:1.
/// </summary>
public static class BarChartMath
{
    // Official TKCode.Arc BarChartToken & BarChart geometry constants
    public const double TopPad = 12.0;
    public const double BarFillRatio = 0.58;
    public const double GroupFillRatio = 0.74;
    public const double GroupBarGap = 3.0;
    public const double StackSegmentGap = 1.5;
    public const double DefaultMaxBarWidth = 28.0;
    public const double DefaultCornerRadius = 4.0;
    public const double GutterWidth = 52.0;
    public const double AxisRowHeight = 24.0;
    public const double HorizontalValueAxisHeight = 22.0;
    public const double HorizontalLabelMinWidth = 56.0;
    public const double HorizontalLabelMaxWidth = 112.0;
    public const double TipGap = 14.0;
    public const double StaggerItemSeconds = 0.04;
    public const double StaggerRevealCapSeconds = 0.36;
    public const double StaggerFreshCapSeconds = 0.32;
    public const double FadeInstantSec = 0.12;
    public const double FadeFastSec = 0.16;
    public const double FadeStandardSec = 0.24;

    /// <summary>Smooth spring for data morphing, axis rescaling, and average line (<c>0.4s, bounce 0</c>).</summary>
    public static readonly SpringSpec SettleSpring = SpringSpec.FromVisual(0.40, 0.0);

    /// <summary>Staggered entrance growth spring with subtle organic bounce (<c>0.42s, bounce 0.16</c>).</summary>
    public static readonly SpringSpec GrowSpring = SpringSpec.FromVisual(0.42, 0.16);

    /// <summary>Snappy spring for crosshair and floating tooltip glide (<c>0.26s, bounce 0.12</c>).</summary>
    public static readonly SpringSpec GlideSpring = SpringSpec.FromVisual(0.26, 0.12);

    /// <summary>Fast collapse spring for leaving bars and hidden series (<c>0.24s, bounce 0</c>).</summary>
    public static readonly SpringSpec CollapseSpring = SpringSpec.FromVisual(0.24, 0.0);

    private static readonly double[] s_factors125 = [1.0, 2.0, 5.0, 10.0];
    private static readonly double[] s_neutralSteps = [0.56, 0.42, 0.32];

    /// <summary>
    /// Computes nice-number value axis ticks from zero using the <c>1–2–5</c> ladder in at most
    /// <paramref name="maxRows"/> intervals (default 4).
    /// </summary>
    public static BarChartTickSet ComputeNiceTicks(double max, int maxRows = 4)
    {
        int rowsLimit = Math.Max(1, maxRows);
        double safe = double.IsFinite(max) && max > 0.0 ? max : 1.0;
        double magnitude = Math.Pow(10.0, Math.Floor(Math.Log10(safe / rowsLimit)));
        if (!double.IsFinite(magnitude) || magnitude <= 0.0)
        {
            magnitude = 1.0;
        }

        for (int f = 0; f < s_factors125.Length; f++)
        {
            double step = s_factors125[f] * magnitude;
            int rows = (int)Math.Ceiling(safe / step - 1e-9);
            if (rows < 1) rows = 1;
            if (rows <= rowsLimit)
            {
                var ticks = new double[rows + 1];
                for (int i = 0; i <= rows; i++)
                {
                    ticks[i] = Clean(i * step);
                }
                return new BarChartTickSet(0.0, Clean(rows * step), Clean(step), ticks);
            }
        }

        double fallbackStep = Clean(safe / rowsLimit);
        var fallbackTicks = new double[rowsLimit + 1];
        for (int i = 0; i <= rowsLimit; i++)
        {
            fallbackTicks[i] = Clean(i * fallbackStep);
        }
        return new BarChartTickSet(0.0, Clean(rowsLimit * fallbackStep), fallbackStep, fallbackTicks);
    }

    /// <summary>Rounds away IEEE-754 decimal noise (<c>0.30000000000000004 → 0.3</c>).</summary>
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

    /// <summary>
    /// Resolves official Arc series palette: <c>Series1..Series4</c> followed by OKLab neutral ramp
    /// steps of Foreground mixed into Surface (<c>56%, 42%, 32%</c>).
    /// </summary>
    public static Color SeriesColor(int index, ArcDesignTokens tokens)
    {
        return index switch
        {
            <= 0 => tokens.Series1,
            1 => tokens.Series2,
            2 => tokens.Series3,
            3 => tokens.Series4,
            _ => Oklch.MixOklab(tokens.Surface, tokens.Foreground, s_neutralSteps[(index - 4) % s_neutralSteps.Length]),
        };
    }

    /// <summary>
    /// Resting bar shade matching TKCode.Arc <c>BarChart.cs</c>:
    /// <c>Mix(baseColor, isDark ? 0.76 : 0.62, surface)</c> for single-series Accent, or crisp 0.84/0.78 for multi-series.
    /// </summary>
    public static Color RestingShade(Color baseColor, ArcDesignTokens tokens, bool multiSeries = false)
    {
        double share = multiSeries
            ? (tokens.IsDark ? 0.86 : 0.82)
            : (tokens.IsDark ? 0.76 : 0.62);
        return Oklch.MixOklab(tokens.Surface, baseColor, share);
    }

    /// <summary>Dimmed bar shade when another bar is spotlighted (<c>isDark ? 0.34 : 0.24</c>).</summary>
    public static Color DimmedShade(Color baseColor, ArcDesignTokens tokens)
    {
        double share = tokens.IsDark ? 0.34 : 0.24;
        return Oklch.MixOklab(tokens.Surface, baseColor, share);
    }

    /// <summary>Interpolates two colors linearly in sRGB for smooth spotlight transitions.</summary>
    public static Color LerpColor(Color a, Color b, double t)
    {
        float f = (float)Math.Clamp(t, 0.0, 1.0);
        return new Color(
            a.R + (b.R - a.R) * f,
            a.G + (b.G - a.G) * f,
            a.B + (b.B - a.B) * f,
            a.A + (b.A - a.A) * f);
    }

    /// <summary>Quantizes a 0..1 fade to 24 discrete steps matching TKCode.Arc <c>ChartPalette.Step</c>.</summary>
    public static double QuantizeStep(double t) => Math.Round(Math.Clamp(t, 0.0, 1.0) * 24.0) / 24.0;

    /// <summary>Standard ease-out curve matching <c>ArcEasings.Standard</c>.</summary>
    public static double EaseStandard(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        double inv = 1.0 - t;
        return 1.0 - inv * inv * inv;
    }

    /// <summary>Formats a numeric value cleanly with thousands separators (and compact decimals when fractional).</summary>
    public static string FormatValue(double value, Func<double, string>? customFormatter = null)
    {
        if (customFormatter is not null)
        {
            return customFormatter(value);
        }
        if (!double.IsFinite(value))
        {
            return "0";
        }
        double abs = Math.Abs(value);
        if (Math.Abs(value - Math.Round(value)) < 1e-6)
        {
            return Math.Round(value).ToString("#,##0", CultureInfo.InvariantCulture);
        }
        if (abs >= 100.0)
        {
            return value.ToString("#,##0.#", CultureInfo.InvariantCulture);
        }
        return value.ToString("#,##0.##", CultureInfo.InvariantCulture);
    }

    /// <summary>Formats a value with an optional unit suffix (e.g. <c>"45 min"</c>).</summary>
    public static string FormatWithUnit(double value, string? unit, Func<double, string>? customFormatter = null)
    {
        string formatted = FormatValue(value, customFormatter);
        return string.IsNullOrEmpty(unit) ? formatted : $"{formatted} {unit}";
    }

    /// <summary>
    /// Computes which category labels fit without overlapping, counting backward from the latest bar so the
    /// newest category always appears (exact port of TKCode.Arc <c>BarChart.DrawAxisLabels</c> stride algorithm).
    /// Writes picked indices into <paramref name="pickedIndices"/> and edge-clamp shifts into <paramref name="pickedShifts"/>.
    /// </summary>
    public static void PickBarAxisLabels(
        int count,
        ReadOnlySpan<double> labelWidths,
        double plotWidth,
        double minGap,
        List<int> pickedIndices,
        List<double> pickedShifts)
    {
        pickedIndices.Clear();
        pickedShifts.Clear();
        if (count <= 0 || plotWidth <= 0.0)
        {
            return;
        }

        double slot = plotWidth / count;
        int n = Math.Min(count, labelWidths.Length);

        // Build candidate list in reverse order (latest first), using stackalloc for typical chart sizes
        Span<int> revIdx = n <= 128 ? stackalloc int[n] : new int[n];
        Span<double> revW = n <= 128 ? stackalloc double[n] : new double[n];
        Span<double> revNat = n <= 128 ? stackalloc double[n] : new double[n];
        Span<double> revLeft = n <= 128 ? stackalloc double[n] : new double[n];

        int candCount = 0;
        for (int i = n - 1; i >= 0; i--)
        {
            double w = labelWidths[i];
            if (w <= 0.0) continue;
            double natural = (i + 0.5) * slot - w * 0.5;
            double clamped = Math.Clamp(natural, 0.0, Math.Max(0.0, plotWidth - w));
            revIdx[candCount] = i;
            revW[candCount] = w;
            revNat[candCount] = natural;
            revLeft[candCount] = clamped;
            candCount++;
        }

        if (candCount == 0)
        {
            return;
        }

        for (int stride = 1; stride <= candCount; stride++)
        {
            bool ok = true;
            double prevLeft = double.PositiveInfinity;
            bool hasPrev = false;
            for (int rank = 0; rank < candCount; rank += stride)
            {
                double left = revLeft[rank];
                double w = revW[rank];
                if (hasPrev && left + w + minGap > prevLeft)
                {
                    ok = false;
                    break;
                }
                prevLeft = left;
                hasPrev = true;
            }

            if (ok || stride == candCount)
            {
                for (int rank = 0; rank < candCount; rank += stride)
                {
                    pickedIndices.Add(revIdx[rank]);
                    pickedShifts.Add(revLeft[rank] - revNat[rank]);
                }
                pickedIndices.Reverse();
                pickedShifts.Reverse();
                break;
            }
        }
    }

    /// <summary>
    /// Zero-allocation closed-form spring array supporting both synchronized retargeting (evaluating the
    /// harmonic oscillator basis once per frame across all bars) and per-bar staggered wave entrance
    /// (<see cref="GrowSpring"/> with left-to-right delay).
    /// </summary>
    internal sealed class StaggeredSpringArray
    {
        private double[] _position = Array.Empty<double>();
        private double[] _velocity = Array.Empty<double>();
        private double[] _target = Array.Empty<double>();
        private double[] _start = Array.Empty<double>();
        private double[] _startVelocity = Array.Empty<double>();
        private double[] _delay = Array.Empty<double>();
        private SpringSpec _spec = SettleSpring;
        private double _elapsed;
        private double _maxDelay;
        private double _restDelta = 0.001;
        private bool _hasStagger;
        private bool _animating;

        public int Length { get; private set; }
        public bool IsAnimating => _animating;
        public ReadOnlySpan<double> Values => _position.AsSpan(0, Length);
        public double this[int index] => index >= 0 && index < Length ? _position[index] : 0.0;

        public double TargetAt(int index) => index >= 0 && index < Length ? _target[index] : 0.0;

        public void EnsureCapacity(int length)
        {
            if (length < 0) length = 0;
            if (length > _position.Length)
            {
                int newCap = Math.Max(length, _position.Length == 0 ? 16 : _position.Length * 2);
                Array.Resize(ref _position, newCap);
                Array.Resize(ref _velocity, newCap);
                Array.Resize(ref _target, newCap);
                Array.Resize(ref _start, newCap);
                Array.Resize(ref _startVelocity, newCap);
                Array.Resize(ref _delay, newCap);
            }
            if (length > Length)
            {
                Array.Clear(_position, Length, length - Length);
                Array.Clear(_velocity, Length, length - Length);
                Array.Clear(_target, Length, length - Length);
                Array.Clear(_start, Length, length - Length);
                Array.Clear(_startVelocity, Length, length - Length);
                Array.Clear(_delay, Length, length - Length);
            }
            Length = length;
        }

        public void Jump(ReadOnlySpan<double> values)
        {
            EnsureCapacity(values.Length);
            if (Length > 0)
            {
                values.CopyTo(_position.AsSpan(0, Length));
                values.CopyTo(_target.AsSpan(0, Length));
                Array.Clear(_velocity, 0, Length);
                Array.Clear(_delay, 0, Length);
            }
            _hasStagger = false;
            _maxDelay = 0.0;
            _animating = false;
        }

        public void JumpZero(int length)
        {
            EnsureCapacity(length);
            if (Length > 0)
            {
                Array.Clear(_position, 0, Length);
                Array.Clear(_target, 0, Length);
                Array.Clear(_velocity, 0, Length);
                Array.Clear(_delay, 0, Length);
            }
            _hasStagger = false;
            _maxDelay = 0.0;
            _animating = false;
        }

        /// <summary>Animates all components to <paramref name="target"/> using synchronized or staggered delays.</summary>
        public bool AnimateTo(
            ReadOnlySpan<double> target,
            SpringSpec spec,
            bool allowMotion,
            ReadOnlySpan<double> delays = default)
        {
            EnsureCapacity(target.Length);
            if (!allowMotion || Length == 0)
            {
                Jump(target);
                return false;
            }

            target.CopyTo(_target.AsSpan(0, Length));
            _position.AsSpan(0, Length).CopyTo(_start.AsSpan(0, Length));
            _velocity.AsSpan(0, Length).CopyTo(_startVelocity.AsSpan(0, Length));

            double largest = 0.0;
            bool hasVelocity = false;
            double maxDelay = 0.0;
            bool hasStagger = false;

            for (int i = 0; i < Length; i++)
            {
                double diff = Math.Abs(_start[i] - _target[i]);
                if (diff > largest) largest = diff;
                if (Math.Abs(_startVelocity[i]) > 1e-9) hasVelocity = true;

                double d = i < delays.Length && delays[i] > 0.0 ? delays[i] : 0.0;
                _delay[i] = d;
                if (d > 0.0)
                {
                    hasStagger = true;
                    if (d > maxDelay) maxDelay = d;
                }
            }

            if (largest < 1e-9 && !hasVelocity)
            {
                Jump(target);
                return false;
            }

            _restDelta = Math.Max(largest, 1.0) * 0.0005;
            _spec = spec;
            _elapsed = 0.0;
            _hasStagger = hasStagger;
            _maxDelay = maxDelay;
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
            bool atRest = true;
            double speedLimit = _restDelta * 2.0 / 0.016;

            if (!_hasStagger)
            {
                // Evaluate the two harmonic oscillator basis solutions ONCE for the entire array!
                var (a1, c1) = SpringSolver.Evaluate(_spec, 1.0, 0.0, _elapsed);
                var (a2, c2) = SpringSolver.Evaluate(_spec, 0.0, 1.0, _elapsed);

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
            }
            else
            {
                for (int i = 0; i < Length; i++)
                {
                    double localT = _elapsed - _delay[i];
                    if (localT <= 0.0)
                    {
                        _position[i] = _start[i];
                        _velocity[i] = _startVelocity[i];
                        atRest = false;
                        continue;
                    }

                    double x0 = _start[i] - _target[i];
                    double v0 = _startVelocity[i];
                    var (x, v) = SpringSolver.Evaluate(_spec, x0, v0, localT);
                    _position[i] = _target[i] + x;
                    _velocity[i] = v;
                    if (Math.Abs(x) > _restDelta || Math.Abs(v) > speedLimit)
                    {
                        atRest = false;
                    }
                }
                if (_elapsed < _maxDelay)
                {
                    atRest = false;
                }
            }

            if (atRest)
            {
                _target.AsSpan(0, Length).CopyTo(_position.AsSpan(0, Length));
                Array.Clear(_velocity, 0, Length);
                _animating = false;
                return false;
            }

            return true;
        }
    }

    /// <summary>Zero-allocation single-scalar closed-form spring.</summary>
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
            if (IsAnimating && Math.Abs(Target - target) < minRestDelta * 0.25)
            {
                return true;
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

    /// <summary>Zero-allocation single-scalar eased tween for crisp opacity fades.</summary>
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
            _duration = FadeFastSec;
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

    /// <summary>
    /// Pre-allocated spring-animated value axis matching TKCode.Arc's <c>ChartValueAxis</c>:
    /// smoothly glides min/max domain on <see cref="SettleSpring"/> while fading incoming and leaving ticks
    /// with zero per-frame allocations.
    /// </summary>
    internal sealed class ValueAxisEngine
    {
        public struct TickEntry
        {
            public double Value;
            public string Label;
            public ScalarTween Opacity;
            public bool Leaving;
        }

        private TickEntry[] _entries = new TickEntry[16];
        private int _count;
        private ScalarSpring _min = new(0.0);
        private ScalarSpring _max = new(100.0);
        private bool _initialized;

        public double Min => _min.Value;
        public double Max => _max.Value;
        public double TargetMax => _max.Target;
        public BarChartTickSet Ticks { get; private set; } = BarChartTickSet.Default;
        public ReadOnlySpan<TickEntry> Entries => _entries.AsSpan(0, _count);
        public bool IsAnimating
        {
            get
            {
                if (_min.IsAnimating || _max.IsAnimating) return true;
                for (int i = 0; i < _count; i++)
                {
                    if (_entries[i].Opacity.IsAnimating) return true;
                }
                return false;
            }
        }

        public double MapVertical(double value, double top, double bottom)
        {
            double lo = _min.Value;
            double span = _max.Value - lo;
            if (Math.Abs(span) < 1e-12) span = 1.0;
            return top + (1.0 - (value - lo) / span) * (bottom - top);
        }

        public double MapHorizontal(double value, double left, double right)
        {
            double lo = _min.Value;
            double span = _max.Value - lo;
            if (Math.Abs(span) < 1e-12) span = 1.0;
            return left + ((value - lo) / span) * (right - left);
        }

        public bool SetTicks(BarChartTickSet ticks, Func<double, string> formatter, bool animateScale, bool allowFade)
        {
            // Prune settled leaving entries in-place
            int write = 0;
            for (int i = 0; i < _count; i++)
            {
                ref var e = ref _entries[i];
                if (e.Leaving && !e.Opacity.IsAnimating && e.Opacity.Value <= 0.001)
                {
                    continue;
                }
                if (write != i) _entries[write] = e;
                write++;
            }
            _count = write;

            Ticks = ticks;
            bool moving = false;

            if (!_initialized || !animateScale)
            {
                _min.Jump(ticks.Min);
                _max.Jump(ticks.Max);
            }
            else
            {
                moving |= _min.AnimateTo(ticks.Min, SettleSpring, allowMotion: true);
                moving |= _max.AnimateTo(ticks.Max, SettleSpring, allowMotion: true);
            }

            bool fadeIn = _initialized && allowFade && animateScale;
            bool fadeOut = allowFade && animateScale;

            for (int i = 0; i < _count; i++)
            {
                ref var entry = ref _entries[i];
                bool keep = false;
                for (int t = 0; t < ticks.Ticks.Length; t++)
                {
                    if (Math.Abs(ticks.Ticks[t] - entry.Value) < 1e-9)
                    {
                        keep = true;
                        break;
                    }
                }
                if (keep)
                {
                    entry.Label = formatter(entry.Value);
                    if (entry.Leaving)
                    {
                        entry.Leaving = false;
                        moving |= entry.Opacity.AnimateTo(1.0, FadeStandardSec, fadeIn);
                    }
                }
                else if (!entry.Leaving)
                {
                    entry.Leaving = true;
                    moving |= entry.Opacity.AnimateTo(0.0, FadeInstantSec, fadeOut);
                }
            }

            for (int t = 0; t < ticks.Ticks.Length; t++)
            {
                double val = ticks.Ticks[t];
                bool exists = false;
                for (int i = 0; i < _count; i++)
                {
                    if (Math.Abs(_entries[i].Value - val) < 1e-9)
                    {
                        exists = true;
                        break;
                    }
                }
                if (exists) continue;

                if (_count >= _entries.Length)
                {
                    Array.Resize(ref _entries, _entries.Length * 2);
                }
                var opacity = new ScalarTween(fadeIn ? 0.0 : 1.0);
                if (fadeIn)
                {
                    moving |= opacity.AnimateTo(1.0, FadeStandardSec, allowMotion: true);
                }
                _entries[_count++] = new TickEntry
                {
                    Value = val,
                    Label = formatter(val),
                    Opacity = opacity,
                    Leaving = false,
                };
            }

            _initialized = true;
            return moving;
        }

        public bool Advance(double dt)
        {
            bool moving = false;
            moving |= _min.Advance(dt);
            moving |= _max.Advance(dt);
            for (int i = 0; i < _count; i++)
            {
                moving |= _entries[i].Opacity.Advance(dt);
            }
            return moving;
        }
    }
}
