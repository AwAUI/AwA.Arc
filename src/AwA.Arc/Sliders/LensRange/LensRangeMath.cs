using System;
using System.Globalization;
using AwA.Arc.Motion;

namespace AwA.Arc;

/// <summary>
/// Pure math, Gaussian dock-magnification fisheye equations, spring stepping, and value snapping
/// ported 1:1 from TKCode.Arc's <c>LensRange.Motion.cs</c> and <c>SliderMath.cs</c>.
/// </summary>
internal static class LensRangeMath
{
    /// <summary>Position units across the whole track (per-mille 0..1000).</summary>
    public const double TrackSpan = 1000.0;

    /// <summary>Quiet resting lens strength around each thumb.</summary>
    public const double LensStrengthRest = 0.28;

    /// <summary>Magnified lens strength when a thumb is hovered or keyboard-focused.</summary>
    public const double LensStrengthHover = 0.68;

    /// <summary>Peak lens strength while a thumb is actively dragged.</summary>
    public const double LensStrengthDrag = 1.0;

    /// <summary>Horizontal Gaussian spread radius (px) for fisheye tick displacement.</summary>
    public const double LensSigmaX = 36.0;

    /// <summary>Narrower Gaussian radius (px) for vertical dock tick swell.</summary>
    public const double LensSigmaY = 22.0;

    /// <summary>Maximum horizontal displacement amplitude (px) at full lens strength.</summary>
    public const double LensDisplaceAmp = 22.0;

    /// <summary>Gap threshold (px) below which the two value bubbles fuse into a single pill.</summary>
    public const double FuseGapPx = 8.0;

    /// <summary>Gap threshold (px) above which a fused bubble splits back into two pills (hysteresis).</summary>
    public const double UnfuseGapPx = 12.0;

    /// <summary>Half-width of each thumb's 44px pointer hit target.</summary>
    public const double ThumbHitHalfWidth = 22.0;

    /// <summary>Fraction of MagnetRadius a held thumb bends visually before breaking free.</summary>
    public const double DetentVisualTravel = 0.35;

    /// <summary>Power curve exponent for magnetic detent linger resistance.</summary>
    public const double DetentPower = 2.8;

    /// <summary>Minimum drag distance before picking which stacked thumb moves.</summary>
    public const double StackedPickDistance = 2.0;

    /// <summary>Impulse velocity injected when stepping against a thumb limit.</summary>
    public const double LimitBumpVelocity = 160.0;

    /// <summary>Fixed 240 Hz sub-step for deterministic spring integration.</summary>
    public const double FixedDt = 1.0 / 240.0;

    /// <summary>Maximum frame delta clamped to prevent instability on stalls.</summary>
    public const double MaxFrameDt = 0.05;

    /// <summary>Duration of the magnetic preset detent pulse animation.</summary>
    public const double PulseDurationSeconds = 0.36;

    // Exact TKCode.Arc LensRange spring specs
    public static readonly SpringSpec ThumbSpring = SpringSpec.FromVisual(0.24, 0.08);
    public static readonly SpringSpec LensStrengthSpring = SpringSpec.FromVisual(0.28, 0.08);
    public static readonly SpringSpec BubbleTrailSpring = SpringSpec.FromPhysical(280, 23);
    public static readonly SpringSpec BubbleWidthSpring = SpringSpec.FromVisual(0.22, 0.06);
    public static readonly SpringSpec FusionSpring = SpringSpec.FromVisual(0.28, 0.05);
    public static readonly SpringSpec PresetGlowSpring = SpringSpec.FromVisual(0.22, 0.06);

    /// <summary>Scalar spring value stepped analytically via <see cref="SpringSolver"/> with zero heap allocations.</summary>
    internal struct LensSpring
    {
        public double Value;
        public double Velocity;
        public double Target;

        public void Jump(double value)
        {
            Value = value;
            Target = value;
            Velocity = 0.0;
        }

        public bool Step(in SpringSpec spec, double dt, double posEps, double velEps)
        {
            double dx = Value - Target;
            if (Math.Abs(dx) <= posEps && Math.Abs(Velocity) <= velEps)
            {
                Value = Target;
                Velocity = 0.0;
                return false;
            }
            var (x, v) = SpringSolver.Evaluate(spec, dx, Velocity, dt);
            if (Math.Abs(x) <= posEps && Math.Abs(v) <= velEps)
            {
                Value = Target;
                Velocity = 0.0;
                return false;
            }
            Value = Target + x;
            Velocity = v;
            return true;
        }

        public readonly bool IsMoving(double posEps, double velEps)
            => Math.Abs(Value - Target) > posEps || Math.Abs(Velocity) > velEps;
    }

    /// <summary>Number of decimals written in <paramref name="value"/> (0.25 -> 2).</summary>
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

    /// <summary>Rounds to the step grid that starts at <paramref name="min"/> (halves round up).</summary>
    public static double Snap(double value, double min, double step, int decimals)
    {
        double snapped = min + Math.Floor((value - min) / step + 0.5) * step;
        return Math.Round(snapped, Math.Clamp(decimals, 0, 15));
    }

    /// <summary>Arc's default large step: a tenth of the range on the step grid, never less than one step.</summary>
    public static double DefaultLargeStep(double min, double max, double step, int decimals)
        => Math.Max(step, Snap(min + (max - min) / 10.0, min, step, decimals) - min);

    /// <summary>Gaussian-weighted horizontal fisheye offset (spreads ticks near a thumb and gathers further out).</summary>
    public static double FisheyeDisplacement(double distancePx, double strength, double ampScale = 1.0)
    {
        if (strength <= 0.0001 || Math.Abs(distancePx) >= LensSigmaX * 5.0)
        {
            return 0.0;
        }
        double u = distancePx / LensSigmaX;
        return LensDisplaceAmp * ampScale * strength * u * Math.Exp(-0.5 * u * u);
    }

    /// <summary>Narrower Gaussian vertical dock swell factor in [0, 1].</summary>
    public static double FisheyeSwell(double distancePx, double strength)
    {
        if (strength <= 0.0001 || Math.Abs(distancePx) >= LensSigmaY * 5.0)
        {
            return 0.0;
        }
        double u = distancePx / LensSigmaY;
        return Math.Clamp(strength * Math.Exp(-0.5 * u * u), 0.0, 1.0);
    }

    /// <summary>
    /// Evaluates one tick's endpoint-pinned displaced screen X, combined dock swell in [0, 1],
    /// and whether its rest position lies inside the active range between <paramref name="thumb0Px"/> and <paramref name="thumb1Px"/>.
    /// </summary>
    public static void EvaluateTickLayout(
        double trackLeft,
        double trackWidth,
        int tickCount,
        double thumb0Px,
        double thumb1Px,
        double strength0,
        double strength1,
        int tickIndex,
        out double tickX,
        out double swell,
        out bool isInRange)
    {
        double frac = tickCount > 1 ? (double)tickIndex / (tickCount - 1) : 0.0;
        double restX = frac * trackWidth;
        double t0 = thumb0Px - trackLeft;
        double t1 = thumb1Px - trackLeft;
        double ampScale = Math.Min(1.0, trackWidth / 80.0);
        double dx0 = FisheyeDisplacement(-t0, strength0, ampScale) + FisheyeDisplacement(-t1, strength1, ampScale);
        double dxW = FisheyeDisplacement(trackWidth - t0, strength0, ampScale) + FisheyeDisplacement(trackWidth - t1, strength1, ampScale);
        double rawDx = FisheyeDisplacement(restX - t0, strength0, ampScale) + FisheyeDisplacement(restX - t1, strength1, ampScale);
        double pinnedDx = rawDx - (dx0 + (dxW - dx0) * frac);
        tickX = trackLeft + restX + pinnedDx;

        double w0 = FisheyeSwell(restX - t0, strength0);
        double w1 = FisheyeSwell(restX - t1, strength1);
        swell = w0 + w1 - w0 * w1;

        double lo = Math.Min(t0, t1);
        double hi = Math.Max(t0, t1);
        isInRange = restX >= lo - 0.5 && restX <= hi + 0.5;
    }

    /// <summary>Hermite smoothstep interpolation in [0, 1].</summary>
    public static double SmoothStep(double edge0, double edge1, double x)
    {
        double t = Math.Clamp((x - edge0) / (edge1 - edge0), 0.0, 1.0);
        return t * t * (3.0 - 2.0 * t);
    }

    /// <summary>Arc Enter easing: cubic-bezier(0.16, 1, 0.3, 1).</summary>
    public static double EaseEnter(double t) => EvalCubicBezier(0.16, 1.0, 0.3, 1.0, t);

    /// <summary>Arc Standard easing: cubic-bezier(0.22, 1, 0.36, 1).</summary>
    public static double EaseStandard(double t) => EvalCubicBezier(0.22, 1.0, 0.36, 1.0, t);

    /// <summary>Evaluates magnetic preset pulse scale (1.0 -> 1.14 -> 1.0 over 0.36s).</summary>
    public static double EvaluatePresetPulseScale(double progress)
    {
        if (progress <= 0.0 || progress >= 1.0)
        {
            return 1.0;
        }
        return progress < 0.4
            ? 1.0 + 0.14 * EaseEnter(progress / 0.4)
            : 1.14 - 0.14 * EaseStandard((progress - 0.4) / 0.6);
    }

    private static double EvalCubicBezier(double x1, double y1, double x2, double y2, double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;
        double u = x;
        for (int i = 0; i < 6; i++)
        {
            double inv = 1.0 - u;
            double bx = 3.0 * inv * inv * u * x1 + 3.0 * inv * u * u * x2 + u * u * u;
            double err = bx - x;
            if (Math.Abs(err) < 1e-6) break;
            double dbx = 3.0 * inv * inv * x1 + 6.0 * inv * u * (x2 - x1) + 3.0 * u * u * (1.0 - x2);
            if (Math.Abs(dbx) < 1e-6) break;
            u = Math.Clamp(u - err / dbx, 0.0, 1.0);
        }
        double invU = 1.0 - u;
        return 3.0 * invU * invU * u * y1 + 3.0 * invU * u * u * y2 + u * u * u;
    }
}
