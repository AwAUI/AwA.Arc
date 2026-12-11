using System;
using AwAUI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, timing, spring, easing, and OKLCH/OKLab palette tokens for <see cref="LlmCostCalculator"/>
/// (1:1 port of official <c>TKCode.Arc.LlmCostCalculatorToken</c>).
/// </summary>
internal static class LlmCostCalculatorTokens
{
    // Responsive breakpoints (1:1 TKCode.Arc)
    public const float PanelMaxWidth = 720f;
    public const float NarrowWidth = 600f;
    public const float CompactWidth = 520f;

    // Typography & spacing
    public const float PanelPadding = 20f;
    public const float SectionGap = 18f;
    public const float TitleFontSize = 16f;
    public const float DescriptionFontSize = 13f;
    public const float TotalFontSize = 28f;
    public const float TotalUnitFontSize = 14f;
    public const float SliderGap = 16f;

    // Ranked model row geometry
    public const float RowHeight = 44f;
    public const float CompactRowHeight = 58f;
    public const float RowPadX = 12f;
    public const float RowCornerRadius = 10f;
    public const float RowGap = 10f;
    public const float AccentBarWidth = 3f;
    public const float AccentBarInsetY = 10f;
    public const float MarkSize = 16f;
    public const float MonogramRadius = 4f;
    public const float MonogramFontSize = 10f;
    public const float NameFontSize = 13f;
    public const float ProviderFontSize = 12f;
    public const float BarHeight = 6f;
    public const float CostWidth = 84f;
    public const float CostFontSize = 13f;

    // Breakdown & fine print
    public const float FigureLabelFontSize = 12f;
    public const float FigureFontSize = 15f;
    public const float FigureGap = 12f;
    public const float FinePrintFontSize = 12f;
    public const float FinePrintLineHeight = 17f;

    // Slider geometry
    public const float SliderSurfaceHeight = 46f;
    public const float SliderTrackHeight = 6f;
    public const float SliderThumbRadius = 7f;
    public const float SliderLabelFontSize = 12f;
    public const float SliderValueFontSize = 12.5f;

    // Skeleton pulse
    public const int PlaceholderRows = 8;
    public const double PulseLowOpacity = 0.45;
    public const double PulsePeriodSeconds = 1.4;

    // Motion durations (1:1 TKCode.Arc)
    public const double RankSpringVisualDuration = 0.24;
    public const double RankSpringOmega = 2.0 * Math.PI / RankSpringVisualDuration;
    public const double PriceRollSeconds = 0.24;
    public const double HoverFadeSeconds = 0.14;
    public const double SwapOutSeconds = 0.10;
    public const double SwapInSeconds = 0.16;
    public const double AnnounceDelaySeconds = 0.45;

    public static readonly string[] UiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    public static readonly string[] DisplayFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];

    /// <summary>CSS ease-out (<c>cubic-bezier(0.2, 0, 0, 1)</c> — matches <c>AiHeightBox.EaseOut</c> / Arc standard).</summary>
    public static double EaseOut(double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        double t = x;
        for (int i = 0; i < 6; i++)
        {
            double inv = 1.0 - t;
            double bx = 3.0 * inv * inv * t * 0.2 + t * t * t;
            double dx = 3.0 * inv * inv * 0.2 - 6.0 * inv * t * 0.2 + 3.0 * t * t;
            if (Math.Abs(dx) < 1e-6) break;
            t = Math.Clamp(t - (bx - x) / dx, 0.0, 1.0);
        }
        double u = 1.0 - t;
        return 3.0 * u * u * t * 0.0 + 3.0 * u * t * t * 1.0 + t * t * t;
    }

    /// <summary>Analytical critically damped 1D spring step (<c>zeta = 1</c>, bounce 0).</summary>
    public static bool StepCriticallyDamped(
        ref double position,
        ref double velocity,
        double target,
        double dt,
        double omega = RankSpringOmega,
        double posEps = 0.0005,
        double velEps = 0.005)
    {
        double disp = position - target;
        if (Math.Abs(disp) < posEps && Math.Abs(velocity) < velEps)
        {
            position = target;
            velocity = 0.0;
            return false;
        }

        double a = disp;
        double b = velocity + omega * disp;
        double exp = Math.Exp(-omega * dt);
        position = target + (a + b * dt) * exp;
        velocity = (b - omega * (a + b * dt)) * exp;

        if (Math.Abs(position - target) < posEps && Math.Abs(velocity) < velEps)
        {
            position = target;
            velocity = 0.0;
            return false;
        }
        return true;
    }

    /// <summary>Smooth linear approach for fast opacity transitions.</summary>
    public static bool StepTowards(ref double current, double target, double dt, double durationSeconds)
    {
        if (Math.Abs(current - target) < 0.001)
        {
            current = target;
            return false;
        }
        double step = dt / Math.Max(0.01, durationSeconds);
        if (current < target)
        {
            current = Math.Min(target, current + step);
        }
        else
        {
            current = Math.Max(target, current - step);
        }
        return Math.Abs(current - target) >= 0.001;
    }

    /// <summary>Linearly interpolates two colors in premultiplied sRGB (fast, zero-alloc).</summary>
    public static Color LerpColor(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return new Color(
            a.R + (b.R - a.R) * t,
            a.G + (b.G - a.G) * t,
            a.B + (b.B - a.B) * t,
            a.A + (b.A - a.A) * t);
    }

    /// <summary>Computes skeleton cosine breathing opacity in [PulseLowOpacity..1.0].</summary>
    public static float SkeletonPulseOpacity(double phaseSeconds)
    {
        double t = (phaseSeconds % PulsePeriodSeconds) / PulsePeriodSeconds;
        double wave = 0.5 + 0.5 * Math.Cos(t * Math.PI * 2.0);
        return (float)(PulseLowOpacity + (1.0 - PulseLowOpacity) * wave);
    }

    /// <summary>Cache savings ghost segment tint (subtle green/success translucent bar behind saved portion).</summary>
    public static Color ResolveSavingsGhostFill(ArcDesignTokens tokens, bool isSelected)
        => ArcSpecialAiParts.WithAlpha(tokens.Success, isSelected ? 0.28f : 0.16f);

    /// <summary>Subtle row hover fill (60% of SurfaceMuted, 1:1 with TKCode.Arc).</summary>
    public static Color ResolveRowHoverFill(ArcDesignTokens tokens, float alpha)
        => ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, tokens.SurfaceMuted.A * 0.60f * Math.Clamp(alpha, 0f, 1f));
}
