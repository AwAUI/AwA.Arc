using System;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, typography, motion timing, and Light/Dark OKLCH semantic tokens of <see cref="AiCommandPalette"/>
/// matching official <c>TKCode.Arc.AiCommandPaletteToken</c> 1:1.
/// </summary>
internal static class AiCommandPaletteTokens
{
    // Geometry (1:1 with TKCode.Arc AiCommandPaletteToken.cs)
    public const float PaletteMaxWidth = 680f;
    public const float NarrowWidth = 540f;
    public const float DefaultResultsHeight = 392f;

    public const float InputRowHeight = 56f;
    public const float InputRowPadLeft = 18f;
    public const float InputRowPadRight = 12f;
    public const float InputGlyphSize = 18f;
    public const float InputGlyphGap = 12f;

    public const float ModeTrackPad = 2f;
    public const float ModeButtonHeight = 26f;
    public const float ModeButtonPadX = 9f;
    public const float ModeGlyphSize = 13f;

    public const float ResultsPadX = 8f;
    public const float ResultsPadTop = 6f;
    public const float ResultsPadBottom = 8f;

    public const float RowHeight = 40f;
    public const float RowPadX = 10f;
    public const float RowIconSize = 16f;
    public const float RowIconGap = 10f;
    public const float RowMetaGap = 8f;
    public const float RowRadius = 10f;

    public const float GroupHeadingHeight = 30f;
    public const float GroupHeadingPadTop = 10f;
    public const float GroupHeadingPadBottom = 4f;
    public const float GroupHeadingPadX = 10f;

    public const float KeycapHeight = 20f;
    public const float KeycapMinWidth = 20f;
    public const float KeycapPadX = 5f;
    public const float KeycapFontSize = 11f;
    public const float KeycapRadius = 5f;
    public const float KeycapGap = 3f;

    public const float FooterHeight = 40f;
    public const float FooterPadLeft = 16f;
    public const float FooterPadRight = 12f;
    public const float FooterHintGap = 14f;
    public const float HintGap = 6f;
    public const float FooterMarkSize = 14f;

    public const float AnswerPadX = 18f;
    public const float AnswerPadTop = 16f;
    public const float AnswerPadBottom = 8f;
    public const float QuestionFontSize = 15f;
    public const float QuestionLineHeight = 22f;
    public const float AnswerFontSize = 14f;
    public const float AnswerLineHeight = 22f;
    public const float AnswerWordGap = 4f;
    public const float AnswerParagraphGap = 10f;
    public const float SectionGap = 14f;

    public const float ChipHeight = 26f;
    public const float ChipPadLeft = 4f;
    public const float ChipPadRight = 10f;
    public const float ChipGap = 6f;
    public const float ChipMarkSize = 13f;
    public const float ChipFontSize = 12f;
    public const float ChipNumberSize = 18f;

    public const float CitationHeight = 17f;
    public const float CitationMinWidth = 17f;
    public const float CitationPadX = 4f;
    public const float CitationFontSize = 11f;
    public const float CitationMarginLeft = 2f;

    public const float EmptyPadX = 10f;
    public const float EmptyPadTop = 14f;
    public const float EmptyPadBottom = 6f;

    // Motion durations in seconds (1:1 with TKCode.Arc AiCommandPalette)
    public const double HighlightGlideSec = 0.130;
    public const double HighlightFadeSec = 0.080;
    public const double ModePillGlideSec = 0.160;
    public const double ViewOutSec = 0.100;
    public const double ViewInSec = 0.160;
    public const double ViewReducedSec = 0.120;
    public const float ViewRisePx = 2f;

    public const double RevealIntervalSec = 0.034;
    public const double ReducedRevealIntervalSec = 0.240;
    public const int ReducedRevealWords = 24;
    public const double ChunkFadeSec = 0.140;
    public const double ChipsFadeSec = 0.160;
    public const double ActionsFadeSec = 0.160;
    public const double ActionCopyOutSec = 0.100;
    public const double ActionCopyInSec = 0.160;
    public const double CheckDrawSec = 0.220;
    public const double ShimmerPeriodSec = 1.400;
    public const double SpinnerPeriodSec = 0.800;
    public const double HintsOutSec = 0.100;
    public const double HintsInSec = 0.160;
    public const double CopyHoldSec = 1.900;
    public const double NoticeHoldSec = 2.600;

    // Simulation pacing (1:1 with TKCode.Arc AiCommandPaletteSimulation.cs)
    public const double SimSearchDelaySec = 0.700;
    public const double SimSourcesHoldSec = 0.250;
    public const double SimChunkIntervalSec = 0.045;
    public const double SimActionRunSec = 1.100;

    public static double EaseStandard(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        double inv = 1.0 - t;
        return 1.0 - inv * inv * inv;
    }

    public static double EaseEnter(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        double inv = 1.0 - t;
        return 1.0 - inv * inv * inv * inv;
    }

    public static float Lerp(float a, float b, float t) => a + (b - a) * t;

    public static Color LerpColor(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return new Color(
            a.R + (b.R - a.R) * t,
            a.G + (b.G - a.G) * t,
            a.B + (b.B - a.B) * t,
            a.A + (b.A - a.A) * t);
    }

    /// <summary>Computes OKLCH-aligned accent tint for match highlights, partner citations, and Ask AI accents.</summary>
    public static Color AccentHighlightFill(ArcDesignTokens tokens, bool isDark)
        => ArcSpecialAiParts.WithAlpha(tokens.Accent, isDark ? 0.22f : 0.13f);

    public static Color PartnerFill(ArcDesignTokens tokens, bool isDark)
        => ArcSpecialAiParts.WithAlpha(tokens.Accent, isDark ? 0.28f : 0.16f);

    public static Color PartnerBorder(ArcDesignTokens tokens, bool isDark)
        => ArcSpecialAiParts.WithAlpha(tokens.Accent, isDark ? 0.65f : 0.48f);

    public static Color RowHighlightFill(ArcDesignTokens tokens, bool isDark)
        => isDark
            ? ArcSpecialAiParts.WithAlpha(tokens.Foreground, 0.075f)
            : ArcSpecialAiParts.WithAlpha(tokens.Foreground, 0.055f);

    public static Color KeycapFill(ArcDesignTokens tokens, bool isDark)
        => isDark
            ? ArcSpecialAiParts.WithAlpha(tokens.Foreground, 0.07f)
            : tokens.SurfaceMuted;

    public static Color KeycapBorder(ArcDesignTokens tokens, bool isDark)
        => isDark
            ? ArcSpecialAiParts.WithAlpha(tokens.Foreground, 0.14f)
            : tokens.Border;

    public static Color ShimmerBase(ArcDesignTokens tokens, bool isDark)
        => ArcSpecialAiParts.WithAlpha(tokens.TextMuted, isDark ? 0.65f : 0.72f);

    public static Color ShimmerHighlight(ArcDesignTokens tokens, bool isDark)
        => isDark
            ? tokens.Foreground
            : ArcSpecialAiParts.WithAlpha(tokens.Foreground, 0.92f);
}
