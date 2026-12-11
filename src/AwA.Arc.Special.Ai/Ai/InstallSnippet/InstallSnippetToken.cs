using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, breakpoints, typography, timing, springs, easing, and Light/Dark OKLCH syntax palette tokens
/// for <see cref="InstallSnippet"/> (1:1 port of official <c>TKCode.Arc.InstallSnippetToken</c>).
/// </summary>
internal static class InstallSnippetToken
{
    // Card & responsive breakpoints
    public const float CardCornerRadius = 20f;
    public const float CardPadding = 24f;
    public const float CardPaddingNarrow = 16f;
    public const float CardMaxWidth = 640f;
    public const float NarrowBreakpoint = 460f;
    public const float CompactBreakpoint = 380f;

    // Header
    public const float TitleFontSize = 16f;
    public const float TitleLineHeight = 24f;
    public const float DescriptionFontSize = 13f;
    public const float DescriptionLineHeight = 20f;
    public const float VersionFontSize = 12f;

    // Tab lists (framework + package manager)
    public const float TrackPadding = 3f;
    public const float TrackCornerRadius = 10f;
    public const float HighlightCornerRadius = 7f;
    public const float TabHeight = 30f;
    public const float TabPaddingX = 12f;
    public const float TabFontSize = 13f;
    public const float TabMarkSize = 14f;
    public const float TabGap = 6f;

    public const float SmallTrackPadding = 2f;
    public const float SmallTrackCornerRadius = 8f;
    public const float SmallHighlightCornerRadius = 6f;
    public const float SmallTabHeight = 24f;
    public const float SmallTabPaddingX = 8f;
    public const float SmallTabFontSize = 12f;
    public const float MonogramSize = 14f;
    public const float MonogramFontSize = 9f;
    public const float MonogramCornerRadius = 4f;

    // Numbered step markers & rail
    public const float MarkerSize = 24f;
    public const float MarkerFontSize = 12f;
    public const float MarkerGlyphSize = 14f;
    public const float MarkerTopOffset = 2f;
    public const float RailWidth = 1f;
    public const float RailTopGap = 6f;
    public const float RailBottomGap = 4f;

    // Step body & code block
    public const float StepBodyGapX = 14f;
    public const float StepGapY = 20f;
    public const float TitleRowHeight = 28f;
    public const float StepTitleFontSize = 14f;
    public const float StepDescriptionFontSize = 13f;
    public const float CodeCornerRadius = 12f;
    public const float CodeHeaderHeight = 36f;
    public const float FileFontSize = 12f;
    public const float CodeFontSize = 13f;
    public const float CodeLineHeight = 20f;
    public const float CodePaddingX = 14f;
    public const float CodePaddingY = 12f;

    // Key status & Generate action
    public const float StatusFontSize = 12f;
    public const float StatusLineHeight = 18f;
    public const float StatusGlyphSize = 14f;
    public const float StatusGap = 6f;
    public const float ActionHeight = 28f;

    // Motion timings & springs (exact TKCode.Arc InstallSnippetTabs + InstallSnippetCodeView)
    public const double GlideVisualDuration = 0.24;
    public const double GlideOmega = 2.0 * Math.PI / GlideVisualDuration;
    public const double WipeDurationSeconds = 0.340;
    public const double TintFadeSeconds = 0.240;
    public const double ContentSwapSeconds = 0.160;
    public const double MarkerTransitionSeconds = 0.220;
    public const double CopyHoldSeconds = 1.600;
    public const double CopyMorphOmega = 2.0 * Math.PI / 0.16;

    public static readonly SpringSpec GlideSpring = SpringSpec.FromVisual(GlideVisualDuration, 0.0);
    public static readonly SpringSpec QuickSpring = ArcMotionPresets.Quick;

    // Font stacks
    public static readonly string[] UiFonts = ["Geist", "Inter", "SF Pro Text", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    public static readonly string[] MonoFonts = ["Geist Mono", "JetBrains Mono", "SF Mono", "Menlo", "Consolas", "ui-monospace", "monospace"];

    /// <summary>Arc standard easing: <c>cubic-bezier(0.2, 0, 0, 1)</c>.</summary>
    public static double StandardEase(double x)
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
        return 3.0 * u * t * t + t * t * t;
    }

    /// <summary>Analytical critically damped 1D spring step (<c>zeta = 1</c>, bounce 0).</summary>
    public static bool StepCriticallyDamped(
        ref double position,
        ref double velocity,
        double target,
        double dt,
        double omega = GlideOmega,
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

    public static Color LerpColor(Color a, Color b, float t)
    {
        float u = Math.Clamp(t, 0f, 1f);
        return new Color(
            a.R + (b.R - a.R) * u,
            a.G + (b.G - a.G) * u,
            a.B + (b.B - a.B) * u,
            a.A + (b.A - a.A) * u);
    }

    public static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }

    /// <summary>Whether the active theme surface is dark (OKLCH lightness &lt; 0.5).</summary>
    public static bool IsDarkPalette(ArcDesignTokens tokens)
    {
        float lum = 0.2126f * tokens.SurfaceMuted.R + 0.7152f * tokens.SurfaceMuted.G + 0.0722f * tokens.SurfaceMuted.B;
        return lum < 0.45f;
    }
}
