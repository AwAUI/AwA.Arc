using System;
using AwAUI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, timing, spring, and OKLab/OKLCH palette tokens of <see cref="GenerationStats"/>
/// (1:1 port of official <c>TKCode.Arc.GenerationStatsToken</c>).
/// </summary>
internal static class GenerationStatsTokens
{
    // Responsive breakpoints
    public const float WideWidth = 600f;
    public const float CompactWidth = 440f;

    // Card frame & head row
    public const float CardCornerRadius = 16f;
    public const float HeadHeight = 48f;
    public const float HeadPadLeft = 14f;
    public const float HeadPadRight = 8f;
    public const float HeadGap = 10f;
    public const float MarkSize = 20f;
    public const float InlineMarkSize = 16f;
    public const float ModelFontSize = 14f;
    public const float StatusFontSize = 13f;
    public const float StatusGlyphSize = 14f;
    public const float StatusGap = 6f;

    // Four metric cells & sparkline
    public const float CellPadX = 14f;
    public const float CellPadY = 12f;
    public const float CellLabelFontSize = 12f;
    public const float CellValueFontSize = 18f;
    public const float CellValueHeight = 26f;
    public const float CellGap = 4f;
    public const float SparklineWidth = 56f;
    public const float SparklineHeight = 20f;
    public const float CellLineInset = 12f;

    // Error row & breakdown
    public const float ErrorPadLeft = 14f;
    public const float ErrorPadRight = 8f;
    public const float ErrorPadY = 8f;
    public const float BreakdownPadX = 14f;
    public const float BreakdownPadTop = 12f;
    public const float BreakdownPadBottom = 10f;
    public const float BreakdownFontSize = 13f;
    public const float BreakdownHeadingFontSize = 12f;
    public const float SectionGap = 14f;
    public const float LatencyBarHeight = 8f;
    public const float TableRowHeight = 30f;
    public const float TableTokensWidth = 72f;
    public const float TableRateWidth = 92f;
    public const float TableCostWidth = 76f;

    // Actions (Details, Retry)
    public const float ActionHeight = 28f;
    public const float ActionPadX = 10f;
    public const float HoverOpacity = 0.6f;

    // Inline strip
    public const float InlineFontSize = 13f;
    public const float InlineGap = 8f;
    public const float InlinePanelCornerRadius = 14f;
    public const float InlinePanelMarginTop = 8f;

    // Motion timings (1:1 TKCode.Arc)
    public const double SpinnerTurnSeconds = 0.8;
    public const double CheckDrawSeconds = 0.33;
    public const double CheckDelaySeconds = 0.05;
    public const double SwapOutSeconds = 0.10;
    public const double SwapInSeconds = 0.16;
    public const float SwapRisePx = 2f;
    public const double NumberGlideSeconds = 0.10;
    public const double BusyPulsePeriodSeconds = 1.4;
    public const double SettleVisualDuration = 0.26;
    public const double CopiedFeedbackSeconds = 1.6;

    // Critically damped settle spring (VisualDuration = 0.26s, Bounce = 0, omega = 2*pi/0.26 ≈ 24.166 rad/s;
    // official AiGlyphMotion.Settle uses stiffness/damping from SpringSpec.FromVisual(0.26, 0))
    public const double SettleOmega = 2.0 * Math.PI / SettleVisualDuration;

    public static readonly string[] UiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];

    /// <summary>Arc standard easing (<c>cubic-bezier(0.2, 0, 0, 1)</c>).</summary>
    public static double StandardEase(double x) => EvalCubicBezier(x, 0.2, 0.0, 0.0, 1.0);

    /// <summary>Busy breathing opacity for reduced-motion spinner (smooth cosine wave between 0.35 and 1.0).</summary>
    public static float BusyPulseOpacity(double phaseSeconds)
    {
        double t = (phaseSeconds % BusyPulsePeriodSeconds) / BusyPulsePeriodSeconds;
        double wave = 0.5 + 0.5 * Math.Cos(t * Math.PI * 2.0);
        return (float)(0.35 + 0.65 * wave);
    }

    /// <summary>Subtle hover tint for Details / icon buttons in OKLab space.</summary>
    public static Color ResolveActionHoverFill(ArcDesignTokens tokens)
        => ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, tokens.SurfaceMuted.A * HoverOpacity);

    /// <summary>Subtle sparkline area fill (12% opacity of stroke color, 1:1 with TKCode.Arc).</summary>
    public static Color ResolveSparklineFill(Color strokeColor)
        => ArcSpecialAiParts.WithAlpha(strokeColor, strokeColor.A * 0.12f);

    /// <summary>Spinner track color (20% opacity of muted color, 1:1 with TKCode.Arc).</summary>
    public static Color ResolveSpinnerTrack(Color mutedColor)
        => ArcSpecialAiParts.WithAlpha(mutedColor, mutedColor.A * 0.20f);

    /// <summary>Steps a critically damped 1D spring (<c>zeta = 1</c>, bounce 0) toward <paramref name="target"/>.</summary>
    public static bool StepCriticallyDamped(ref double position, ref double velocity, double target, double dt, double omega = SettleOmega)
    {
        double disp = position - target;
        if (Math.Abs(disp) < 0.0005 && Math.Abs(velocity) < 0.005)
        {
            position = target;
            velocity = 0.0;
            return false;
        }

        // Exact analytical critically damped step: x(t) = (A + B*t) * e^(-w*t) + target
        double a = disp;
        double b = velocity + omega * disp;
        double exp = Math.Exp(-omega * dt);
        position = target + (a + b * dt) * exp;
        velocity = (b - omega * (a + b * dt)) * exp;

        if (Math.Abs(position - target) < 0.0005 && Math.Abs(velocity) < 0.005)
        {
            position = target;
            velocity = 0.0;
            return false;
        }
        return true;
    }

    private static double EvalCubicBezier(double x, double x1, double y1, double x2, double y2)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        double t = x;
        for (int i = 0; i < 6; i++)
        {
            double inv = 1.0 - t;
            double bx = 3.0 * inv * inv * t * x1 + 3.0 * inv * t * t * x2 + t * t * t;
            double dx = 3.0 * inv * inv * x1 + 6.0 * inv * t * (x2 - x1) + 3.0 * t * t * (1.0 - x2);
            if (Math.Abs(dx) < 1e-6) break;
            t = Math.Clamp(t - (bx - x) / dx, 0.0, 1.0);
        }

        double u = 1.0 - t;
        return 3.0 * u * u * t * y1 + 3.0 * u * t * t * y2 + t * t * t;
    }
}
