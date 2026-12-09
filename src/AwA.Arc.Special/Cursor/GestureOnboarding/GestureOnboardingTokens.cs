using System;
using AwA.Arc;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Geometry, typography, timing, and accent-independent surface tokens for <see cref="GestureOnboarding"/>,
/// matching official Arc <c>GestureOnboardingToken</c> 1:1.
/// </summary>
internal static class GestureOnboardingTokens
{
    public const float CardPadding = 16f;
    public const float CardPaddingCompact = 12f;
    public const float ContentGap = 24f;
    public const float ContentGapCompact = 16f;
    public const float CompactWidth = 600f;
    public const double StageAspect = 10.0 / 9.0;

    public const double DesignWidth = 400.0;
    public const double DesignHeight = 360.0;

    public const float EyebrowFontSize = 12f;
    public const float TitleFontSize = 22f;
    public const float TitleFontSizeCompact = 18f;
    public const float TitleLetterSpacing = -0.45f;
    public const float DescriptionFontSize = 14f;
    public const float PromptFontSize = 13f;
    public const float StepLabelFontSize = 13f;
    public const float StepBadgeSize = 22f;
    public const float DotSize = 8f;
    public const float ActiveDotWidth = 22f;
    public const float ActionButtonHeight = 36f;
    public const float IconSize = 16f;
    public const float IconStroke = 1.75f;

    public static readonly TimeSpan AutoAdvanceDelay = TimeSpan.FromMilliseconds(1300);
    public static readonly TimeSpan DefaultCoachDelay = TimeSpan.FromMilliseconds(2400);

    public static Color StageBackground(ArcDesignTokens tokens) =>
        tokens.IsDark
            ? Oklch.MixOklab(tokens.Surface, tokens.Background, 0.32)
            : Oklch.MixOklab(tokens.Surface, tokens.SurfaceMuted, 0.65);

    public static Color StageHighlightColor(ArcDesignTokens tokens) =>
        tokens.IsDark
            ? Oklch.WithAlpha(tokens.Foreground, 0.05)
            : Oklch.WithAlpha(Color.White, 0.78);

    public static Color StageCardBackground(ArcDesignTokens tokens) =>
        tokens.IsDark ? tokens.SurfaceRaised : tokens.Surface;

    public static Color CoachSurface(ArcDesignTokens tokens) =>
        tokens.IsDark
            ? Oklch.WithAlpha(tokens.Foreground, 0.22)
            : Oklch.WithAlpha(Color.White, 0.84);

    public static Color CoachBorder(ArcDesignTokens tokens) =>
        tokens.IsDark
            ? Oklch.WithAlpha(tokens.Foreground, 0.56)
            : Oklch.WithAlpha(tokens.Foreground, 0.28);

    public static Color StepHoverBackground(ArcDesignTokens tokens) =>
        Oklch.WithAlpha(tokens.Foreground, 0.05);

    public static Color StepActiveBackground(ArcDesignTokens tokens) =>
        Oklch.WithAlpha(tokens.Foreground, tokens.IsDark ? 0.09 : 0.06);

    public static Color DonePillBackground(ArcDesignTokens tokens) =>
        tokens.IsDark
            ? Oklch.WithAlpha(tokens.SurfaceRaised, 0.88)
            : Oklch.WithAlpha(tokens.Surface, 0.92);

    public static Color ResolveAccent(ArcDesignTokens tokens, Color? accentOverride) =>
        accentOverride ?? tokens.Accent;

    public static Color ResolveOnAccent(ArcDesignTokens tokens, Color? accentOverride)
    {
        if (accentOverride is { } custom)
        {
            return Oklch.Contrast(Color.White, custom) >= 4.5
                ? Color.White
                : Color.FromRgb(0x14, 0x14, 0x14);
        }
        return tokens.AccentForeground;
    }
}
