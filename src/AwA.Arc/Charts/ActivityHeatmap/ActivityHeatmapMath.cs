using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc;

/// <summary>
/// Pure math, OKLab 5-level intensity calibration, Arc easing curves, diagonal wave timing,
/// and zero-allocation spring/tween channels for <see cref="ActivityHeatmap"/>, ported 1:1 from
/// TKCode.Arc (<c>ActivityHeatmap.cs</c>, <c>ActivityHeatmapGrid.cs</c>, <c>ChartsBMath.cs</c>, <c>ArcEasings</c>).
/// </summary>
internal static class ActivityHeatmapMath
{
    public const double DefaultCellGap = 3.0;
    public const double DefaultCellMin = 9.0;
    public const double DefaultCellMax = 15.0;
    public const double DefaultWeekdayColumn = 30.0;
    public const double MonthsHeight = 16.0;
    public const double RowGap = 8.0;
    public const double WaveDuration = 0.42;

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

    /// <summary>Straight sRGB interpolation, matching TKCode.Arc <c>ChartsBMath.Lerp</c> for cell recolor sweeps.</summary>
    public static Color LerpSrgb(Color a, Color b, double t)
    {
        float f = (float)Clamp(t, 0.0, 1.0);
        return new Color(
            a.R + (b.R - a.R) * f,
            a.G + (b.G - a.G) * f,
            a.B + (b.B - a.B) * f,
            a.A + (b.A - a.A) * f);
    }

    /// <summary>
    /// Computes the 5-level intensity ramp matching TKCode.Arc <c>ActivityHeatmap.LevelColor</c>:
    /// level 0 = 6.5% foreground into surface (calibrated for both light and dark themes),
    /// levels 1..3 = 26%, 50%, 76% accent into level 0 in OKLab, level 4 = full accent.
    /// </summary>
    public static Color[] BuildLevelColors(
        ArcDesignTokens tokens,
        Color? accentOverride,
        IReadOnlyList<Color>? customPalette)
    {
        if (customPalette is { Count: >= 5 })
        {
            return
            [
                customPalette[0],
                customPalette[1],
                customPalette[2],
                customPalette[3],
                customPalette[4],
            ];
        }

        Color accent = accentOverride ?? tokens.Accent;
        Color level0 = MixIn(tokens.Foreground, 0.065, tokens.Surface);
        return
        [
            level0,
            MixIn(accent, 0.26, level0),
            MixIn(accent, 0.50, level0),
            MixIn(accent, 0.76, level0),
            accent,
        ];
    }

    /// <summary>
    /// Responsive cell size for a container width (exact TKCode.Arc formula:
    /// <c>clamp(CellMin, (width − weekdayColumn − 53 * gap) / 53, CellMax)</c>).
    /// </summary>
    public static double CellSizeFor(
        double width,
        double weekdayColumn,
        double cellGap,
        double cellMin = DefaultCellMin,
        double cellMax = DefaultCellMax)
        => Clamp((width - weekdayColumn - cellGap * 53.0) / 53.0, cellMin, cellMax);

    /// <summary>Per-diagonal stagger step for reveal wave and range-change recolor sweep.</summary>
    public static double WaveStep(int weeks)
        => Math.Min(0.012, WaveDuration / Math.Max(1, weeks - 1 + 6));

    /// <summary>Diagonal delay in seconds (forward = top-left to bottom-right; back = bottom-right to top-left).</summary>
    public static (double Forward, double Back) WaveDelay(int column, int row, int weeks)
    {
        double step = WaveStep(weeks);
        double diagonal = Math.Max(1, weeks - 1 + 6);
        return ((column + row) * step, (diagonal - column - row) * step);
    }

    /// <summary>Evaluates Arc's <c>--ease-standard</c> cubic-bezier(0.22, 1, 0.36, 1).</summary>
    public static double EaseStandard(double t)
    {
        t = Clamp(t, 0.0, 1.0);
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;
        return CubicBezierY(0.22, 1.0, 0.36, 1.0, t);
    }

    /// <summary>Evaluates Arc's <c>--ease-enter</c> cubic-bezier(0.16, 1, 0.3, 1).</summary>
    public static double EaseEnter(double t)
    {
        t = Clamp(t, 0.0, 1.0);
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;
        return CubicBezierY(0.16, 1.0, 0.3, 1.0, t);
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
        double u = x;
        for (int i = 0; i < 6; i++)
        {
            double cx = SampleBezier(x1, x2, u) - x;
            double dx = SampleBezierDerivative(x1, x2, u);
            if (Math.Abs(cx) < 1e-6 || Math.Abs(dx) < 1e-6) break;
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

    /// <summary>Per-square animation track evaluated against the shared grid clock.</summary>
    public struct CellTrack
    {
        public Color ColorFrom;
        public Color ColorTo;
        public double ColorDelay;
        public double ColorDuration;
        public double ScaleFrom;
        public double ScaleTo;
        public double ScaleDelay;
        public double ScaleDuration;
        public double OpacityFrom;
        public double OpacityTo;
        public double OpacityDelay;
        public double OpacityDuration;

        public static CellTrack Rest(Color color, double scale, double opacity) => new()
        {
            ColorFrom = color,
            ColorTo = color,
            ColorDelay = 0.0,
            ColorDuration = 0.001,
            ScaleFrom = scale,
            ScaleTo = scale,
            ScaleDelay = 0.0,
            ScaleDuration = 0.001,
            OpacityFrom = opacity,
            OpacityTo = opacity,
            OpacityDelay = 0.0,
            OpacityDuration = 0.001,
        };

        public readonly (Color Color, double Scale, double Opacity) Evaluate(double t)
        {
            if (double.IsPositiveInfinity(t))
            {
                return (ColorTo, ScaleTo, OpacityTo);
            }
            double c = EaseStandard(Clamp((t - ColorDelay) / Math.Max(0.001, ColorDuration), 0.0, 1.0));
            double s = EaseCssSpring(Clamp((t - ScaleDelay) / Math.Max(0.001, ScaleDuration), 0.0, 1.0));
            double o = EaseEnter(Clamp((t - OpacityDelay) / Math.Max(0.001, OpacityDuration), 0.0, 1.0));
            return (
                LerpSrgb(ColorFrom, ColorTo, c),
                Mix(ScaleFrom, ScaleTo, s),
                Mix(OpacityFrom, OpacityTo, o));
        }
    }

    public enum EasingKind
    {
        Standard,
        Enter,
        CssSpring,
    }

    /// <summary>Zero-allocation closed-form damped harmonic spring channel.</summary>
    public struct SpringChannel
    {
        public double Value;
        public double Target;
        public double Velocity;
        public SpringSpec Spec;
        public bool Active;

        public SpringChannel(double initial, SpringSpec spec)
        {
            Value = initial;
            Target = initial;
            Velocity = 0.0;
            Spec = spec;
            Active = false;
        }

        public void Jump(double value)
        {
            Value = value;
            Target = value;
            Velocity = 0.0;
            Active = false;
        }

        public void AnimateTo(double target, SpringSpec spec, bool animate)
        {
            Spec = spec;
            Target = target;
            if (!animate || (Math.Abs(Value - target) <= 0.001 && Math.Abs(Velocity) <= 0.01))
            {
                Jump(target);
                return;
            }
            Active = true;
        }

        public bool Step(double dt)
        {
            if (!Active) return false;
            var (x, v) = SpringSolver.Evaluate(Spec, Value - Target, Velocity, dt);
            Value = Target + x;
            Velocity = v;
            if (Math.Abs(x) <= 0.002 && Math.Abs(v) <= 0.02)
            {
                Value = Target;
                Velocity = 0.0;
                Active = false;
                return false;
            }
            return true;
        }
    }

    /// <summary>Zero-allocation eased tween channel supporting Standard, Enter, and CssSpring curves.</summary>
    public struct TweenChannel
    {
        public double From;
        public double Target;
        public double Value;
        public double Elapsed;
        public double Duration;
        public EasingKind Easing;
        public bool Active;

        public TweenChannel(double initial)
        {
            From = initial;
            Target = initial;
            Value = initial;
            Elapsed = 0.0;
            Duration = 0.0;
            Easing = EasingKind.Standard;
            Active = false;
        }

        public void Jump(double value)
        {
            From = value;
            Target = value;
            Value = value;
            Elapsed = 0.0;
            Duration = 0.0;
            Active = false;
        }

        public void AnimateTo(double target, double durationSeconds, EasingKind easing, bool animate)
        {
            if (!animate || durationSeconds <= 0.0 || Math.Abs(Value - target) <= 0.0005)
            {
                Jump(target);
                return;
            }
            From = Value;
            Target = target;
            Elapsed = 0.0;
            Duration = durationSeconds;
            Easing = easing;
            Active = true;
        }

        public bool Step(double dt)
        {
            if (!Active) return false;
            Elapsed += dt;
            if (Elapsed >= Duration)
            {
                Value = Target;
                Active = false;
                return false;
            }
            double p = Clamp(Elapsed / Duration, 0.0, 1.0);
            double eased = Easing switch
            {
                EasingKind.Enter => EaseEnter(p),
                EasingKind.CssSpring => EaseCssSpring(p),
                _ => EaseStandard(p),
            };
            Value = Mix(From, Target, eased);
            return true;
        }
    }
}
