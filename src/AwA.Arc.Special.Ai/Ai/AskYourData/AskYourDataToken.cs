using System;
using AwAUI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, motion timing, easing, and OKLCH syntax palette tokens for <see cref="AskYourData"/>,
/// matched 1:1 with official <c>TKCode.Arc.AskYourDataToken</c>.
/// </summary>
internal static class AskYourDataToken
{
    // ---- Layout Geometry ----
    public const float CardCornerRadius = 20f;
    public const float CardPadding = 16f;
    public const float SectionGap = 12f;
    public const float SourceGlyphSize = 15f;
    public const float AskSize = 32f;
    public const float AskGlyphSize = 16f;

    public const float SqlCornerRadius = 14f;
    public const float SqlRowHeight = 40f;
    public const float SqlWellCornerRadius = 10f;
    public const float SqlPaddingX = 14f;
    public const float SqlPaddingY = 10f;
    public const float SqlFontSize = 12.5f;
    public const float SqlLineHeight = 20f;

    public const float StageMinHeight = 340f;
    public const float HeaderMinHeight = 40f;
    public const float TitleFontSize = 15f;
    public const float SubtitleFontSize = 12f;
    public const float ChartHeight = 200f;
    public const float SwatchSize = 8f;
    public const float LegendGap = 14f;
    public const float InsightFontSize = 13f;
    public const float InsightLineHeight = 20f;
    public const float InsightHeight = 40f;
    public const float CountFontSize = 13f;
    public const float ChipHeight = 30f;

    public const float CompactWidth = 520f;
    public const double LabelGap = 46.0;

    // ---- Motion Timing (1:1 with official TKCode.Arc) ----
    public const int TokensPerTick = 4;
    public const double RevealTickSeconds = 0.034;
    public const double ChunkFadeSeconds = 0.140;
    public const double SampleThinkSeconds = 0.420;
    public const double SampleStepSeconds = 0.110;
    public const int SampleSteps = 10;
    public const double InsightDelaySeconds = 0.280;

    public const double BarRiseSeconds = 0.320;
    public const double MaxStaggerSeconds = 0.180;
    public const double LineDrawSeconds = 0.460;
    public const double ViewFadeInSeconds = 0.160;
    public const double ViewFadeOutSeconds = 0.100;
    public const double BreathSeconds = 1.600;
    public const double SqlFoldDurationSeconds = 0.300;
    public const double CopyHoldSeconds = 1.900;
    public const double CopyMorphSeconds = 0.200;

    // ---- Easing Curves ----

    /// <summary>Cubic Bezier(0.22, 1, 0.36, 1) — matches official <c>SplineEasing(0.22, 1, 0.36, 1)</c>.</summary>
    public static double EaseRise(double t)
    {
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;
        return EvalCubicBezierY(t, 0.22, 1.0, 0.36, 1.0);
    }

    /// <summary>Standard ease-out curve Cubic Bezier(0.2, 0, 0, 1) for fades and folds.</summary>
    public static double EaseStandard(double t)
    {
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;
        return EvalCubicBezierY(t, 0.2, 0.0, 0.0, 1.0);
    }

    /// <summary>Critically damped spring response (0 bounce, 300ms visual duration).</summary>
    public static double EaseSqlFold(double t)
    {
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;
        // Critically damped exponential approach normalized so t=1 reaches 1.0
        double omega = 10.0;
        double raw = 1.0 - (1.0 + omega * t) * Math.Exp(-omega * t);
        double norm = 1.0 - (1.0 + omega) * Math.Exp(-omega);
        return Math.Clamp(raw / norm, 0.0, 1.0);
    }

    private static double EvalCubicBezierY(double x, double x1, double y1, double x2, double y2)
    {
        // Newton-Raphson solve for parameter u where BezierX(u) = x
        double u = x;
        for (int iter = 0; iter < 5; iter++)
        {
            double inv = 1.0 - u;
            double bx = 3.0 * inv * inv * u * x1 + 3.0 * inv * u * u * x2 + u * u * u;
            double dx = 3.0 * inv * inv * x1 + 6.0 * inv * u * (x2 - x1) + 3.0 * u * u * (1.0 - x2);
            if (Math.Abs(dx) < 1e-6) break;
            u = Math.Clamp(u - (bx - x) / dx, 0.0, 1.0);
        }
        double invU = 1.0 - u;
        return 3.0 * invU * invU * u * y1 + 3.0 * invU * u * u * y2 + u * u * u;
    }

    // ---- OKLCH Light / Dark SQL Syntax Palette ----
    public readonly record struct SqlPalette(
        Color Plain,
        Color Keyword,
        Color Function,
        Color String,
        Color Number,
        Color Comment,
        Color Operator,
        Color Punctuation,
        uint Stamp);

    public static SqlPalette GetSqlPalette(ArcDesignTokens tokens, bool isDark)
    {
        uint stamp = isDark ? 0xD000_0001u : 0x1000_0001u;
        if (isDark)
        {
            return new SqlPalette(
                Plain: tokens.Foreground,
                Keyword: Color.FromRgb(189, 147, 249),     // OKLCH soft violet
                Function: Color.FromRgb(125, 207, 255),    // OKLCH sky cyan
                String: Color.FromRgb(158, 206, 106),      // OKLCH sage green
                Number: Color.FromRgb(255, 184, 108),      // OKLCH warm amber
                Comment: tokens.TextMuted,
                Operator: Color.FromRgb(137, 221, 255),    // OKLCH crisp cyan
                Punctuation: tokens.TextSecondary,
                Stamp: stamp);
        }
        return new SqlPalette(
            Plain: tokens.Foreground,
            Keyword: Color.FromRgb(116, 62, 204),          // OKLCH deep violet
            Function: Color.FromRgb(14, 116, 184),         // OKLCH cobalt blue
            String: Color.FromRgb(34, 128, 72),            // OKLCH forest green
            Number: Color.FromRgb(186, 92, 16),            // OKLCH burnt amber
            Comment: tokens.TextMuted,
            Operator: Color.FromRgb(14, 116, 144),         // OKLCH teal
            Punctuation: tokens.TextSecondary,
            Stamp: stamp);
    }

    public static bool IsDarkTheme(ArcDesignTokens tokens)
    {
        // Relative luminance of Surface
        double lum = 0.2126 * tokens.Surface.R + 0.7152 * tokens.Surface.G + 0.0722 * tokens.Surface.B;
        return lum < 0.5;
    }
}
