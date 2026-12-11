using System;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, breakpoints, typography, timings, springs, easing, and Light/Dark OKLCH helpers
/// for <see cref="TldrToggle"/> (1:1 port of official <c>TKCode.Arc.TldrToggleToken</c>).
/// </summary>
internal static class TldrToggleToken
{
    // Card geometry & responsive breakpoints
    public const float CardCornerRadius = 20f;
    public const float CardMaxWidth = 680f;
    public const float CardPadding = 24f;
    public const float CompactCardPadding = 16f;
    public const double NarrowWidth = 520.0;
    public const double CompactWidth = 440.0;

    // Header typography & metrics
    public const float HeaderGap = 10f;
    public const float MetaFontSize = 13f;
    public const float MonogramSize = 20f;
    public const float MonogramCornerRadius = 6f;
    public const float MonogramFontSize = 11f;
    public const float SourceMarkSize = 14f;
    public const float TitleFontSize = 20f;
    public const float TitleLineHeight = 28f;
    public const float AuthorGap = 8f;

    // Controls row (gliding mode switcher + length slider)
    public const float ControlsMarginTop = 18f;
    public const float ControlsGap = 12f;
    public const float SliderMaxWidth = 240f;
    public const float ModeTrackPadding = 3f;
    public const float ModePillHeight = 28f;
    public const float ModeFontSize = 13f;

    // Body typography & spacing
    public const float BodyMarginY = 18f;
    public const float BodyFontSize = 15f;
    public const float BodyLineHeight = 24f;
    public const float ParagraphGap = 14f;
    public const float BodyCrossOverflow = 8f;
    public const float ThinkingHeight = 24f;

    // Key point rows
    public const float PointGap = 10f;
    public const float PointGlyphSize = 16f;
    public const float PointGlyphTopOffset = 4f;
    public const float PointTextGap = 10f;
    public const float LinkSize = 28f;
    public const float LinkGlyphSize = 14f;
    public const float LinkFontSize = 12f;

    // Jumped-to paragraph highlight
    public const float HighlightCornerRadius = 4f;
    public const float HighlightOutsetX = 6f;
    public const float HighlightOutsetY = 3f;
    public const double HighlightFadeIn = 0.16;
    public const double HighlightHold = 1.40;
    public const double HighlightFadeOut = 0.60;

    // Error alert
    public const float AlertPaddingX = 14f;
    public const float AlertPaddingY = 12f;
    public const float AlertCornerRadius = 12f;
    public const float AlertGap = 10f;

    // Footer & actions
    public const float FooterHeight = 48f;
    public const float FooterFontSize = 13f;
    public const float StatusGlyphSize = 14f;
    public const float FooterGap = 6f;
    public const float ModelMarkSize = 14f;
    public const float ActionSize = 32f;
    public const float ActionGlyphSize = 16f;
    public const float ActionFontSize = 13f;

    // Length & reading speed constants (exact TKCode.Arc TldrToggle values)
    public const int MinLength = 1;
    public const int MaxLength = 5;
    public const int DefaultLength = 2;
    public const int WordsPerMinute = 230;
    private static readonly int[] s_targetWords = [35, 60, 85, 100, 130];

    // Streaming & autoplay timings
    public const int MinChunkWords = 3;
    public const int MaxChunkWords = 8;
    public const double MinPaceSeconds = 0.030;
    public const double MaxPaceSeconds = 0.040;
    public const double DefaultThinkSeconds = 0.70;
    public const double AutoPlayDelaySeconds = 1.0;

    // Motion & spring constants (bounce-free critically damped settle spring)
    public const double ChunkFadeSeconds = 0.14;
    public const double SwapLeaveSeconds = 0.10;
    public const double SwapEnterSeconds = 0.16;
    public const float SwapRise = 2f;
    public const double StatusSwapSeconds = 0.16;
    public const double ShimmerPeriodSeconds = 1.6;
    public const double SettleVisualDuration = 0.26;
    public const double SettleOmega = 2.0 * Math.PI / SettleVisualDuration;
    public const double HeightVisualDuration = 0.26;
    public const double HeightOmega = 2.0 * Math.PI / HeightVisualDuration;
    public const double CopyHoldSeconds = 1.6;
    public const double CopyMorphOmega = 2.0 * Math.PI / 0.16;

    public static readonly SpringSpec SettleSpring = SpringSpec.FromVisual(SettleVisualDuration, 0.0);
    public static readonly SpringSpec HeightSpring = SpringSpec.FromVisual(HeightVisualDuration, 0.0);

    public static readonly string[] UiFonts =
        ["Geist", "Inter", "SF Pro Text", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];

    /// <summary>The words a summary aims for at <paramref name="length"/> (1 to 5): 35, 60, 85, 100 or 130.</summary>
    public static int TargetWordsFor(int length) =>
        s_targetWords[Math.Clamp(length, MinLength, MaxLength) - 1];

    /// <summary>The key points a list returns at <paramref name="length"/> (1 to 5): 3 to 7.</summary>
    public static int PointCountFor(int length) =>
        Math.Clamp(length, MinLength, MaxLength) + 2;

    /// <summary>Arc standard easing: <c>cubic-bezier(0.2, 0, 0, 1)</c>.</summary>
    public static double StandardEase(double x) => CubicBezier(x, 0.2, 0.0, 0.0, 1.0);

    /// <summary>Arc enter easing: <c>cubic-bezier(0, 0, 0.2, 1)</c>.</summary>
    public static double EnterEase(double x) => CubicBezier(x, 0.0, 0.0, 0.2, 1.0);

    private static double CubicBezier(double x, double x1, double y1, double x2, double y2)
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

    /// <summary>Analytical critically damped 1D spring step (<c>zeta = 1</c>, bounce 0).</summary>
    public static bool StepCriticallyDamped(
        ref double position,
        ref double velocity,
        double target,
        double dt,
        double omega = SettleOmega,
        double posEps = 0.05,
        double velEps = 0.05)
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

    public static bool IsDarkPalette(ArcDesignTokens tokens)
    {
        float lum = 0.2126f * tokens.Surface.R + 0.7152f * tokens.Surface.G + 0.0722f * tokens.Surface.B;
        return lum < 0.45f;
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

    /// <summary>Highlight tint for jumped-to paragraphs (OKLCH-tuned light/dark accent subtle wash).</summary>
    public static Color HighlightTint(ArcDesignTokens tokens)
    {
        bool dark = IsDarkPalette(tokens);
        return ArcSpecialAiParts.WithAlpha(tokens.Accent, dark ? 0.24f : 0.14f);
    }

    /// <summary>Reduction pill surface &amp; text colors (OKLCH-tuned light/dark subtle emerald/accent pill).</summary>
    public static (Color Fill, Color Border, Color Foreground) ReductionPillPalette(ArcDesignTokens tokens)
    {
        bool dark = IsDarkPalette(tokens);
        Color fill = ArcSpecialAiParts.WithAlpha(tokens.Success, dark ? 0.16f : 0.11f);
        Color border = ArcSpecialAiParts.WithAlpha(tokens.Success, dark ? 0.34f : 0.26f);
        Color fg = dark
            ? LerpColor(tokens.Success, new Color(0.92f, 1f, 0.96f, 1f), 0.28f)
            : LerpColor(tokens.Success, new Color(0.05f, 0.28f, 0.16f, 1f), 0.30f);
        return (fill, border, fg);
    }
}
