using AwAUI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry constants and OKLCH-derived Light/Dark palette tokens for <see cref="SpeechPlayer"/>,
/// mirroring official <c>TKCode.Arc.SpeechPlayerToken</c> 1:1.
/// </summary>
internal readonly record struct SpeechPlayerTokens(
    Color HighlightFill,
    Color WordHoverFill,
    Color WaveUnplayed,
    Color WaveHoverGhost,
    Color TooltipBackground,
    Color TooltipForeground,
    Color TooltipBorder,
    Color ShimmerMuted,
    Color ShimmerBright,
    Color PlayDiscHover,
    Color PlayDiscPressed)
{
    // Card & author geometry (SpeechPlayerToken)
    public const float MaxCardWidth = 640f;
    public const float CardCornerRadius = 16f;
    public const float CardPadLeft = 18f;
    public const float CardPadTop = 16f;
    public const float CardPadRight = 14f;
    public const float CardPadBottom = 10f;

    public const float AuthorHeight = 20f;
    public const float AuthorMarkSize = 16f;
    public const float AuthorFontSize = 13f;
    public const float AuthorMarginBottom = 8f;

    // Reply typography & word highlight geometry
    public const float ReplyFontSize = 15f;
    public const float ReplyLineHeight = 24f;
    public const float ParagraphGap = 12f;
    public const double UpcomingOpacity = 0.58;
    public const float HighlightCornerRadius = 5f;
    public const float HighlightOutsetX = 3f;
    public const float HighlightOutsetY = 1f;
    public const double HighlightGlideSeconds = 0.150;
    public const double ReadingFadeSeconds = 0.160;

    // Dock geometry (32px desktop, 36px touch)
    public const float DockMarginLeft = -6f;
    public const float DockMarginTop = 10f;
    public const float DockHeight = 32f;
    public const float DockTouchHeight = 36f;
    public const float IconButtonSize = 28f;
    public const float IconButtonTouchSize = 36f;
    public const float IconSize = 16f;
    public const float DockFontSize = 13f;
    public const float DockGap = 4f;

    // Timeline / scrubber geometry
    public const float TimeFontSize = 12f;
    public const float TimeMinWidth = 34f;
    public const float TrackThickness = 3f;
    public const float TrackActiveThickness = 5f;
    public const float ThumbSize = 12f;
    public const float ScrubberHeight = 28f;
    public const double NarrowWidth = 440.0;

    /// <summary>Computes OKLCH-calibrated Light and Dark palette colors from <paramref name="tokens"/>.</summary>
    public static SpeechPlayerTokens Compute(ArcDesignTokens tokens)
    {
        bool dark = tokens.IsDark;
        Color highlightFill = tokens.AccentSubtle;
        Color wordHoverFill = Oklch.WithAlpha(tokens.Foreground, dark ? 0.08 : 0.055);
        Color waveUnplayed = Oklch.MixOklab(tokens.ControlTrack, tokens.BorderStrong, dark ? 0.35 : 0.25);
        Color waveHoverGhost = Oklch.MixOklab(waveUnplayed, tokens.Accent, dark ? 0.50 : 0.45);
        Color tooltipBg = dark
            ? Oklch.MixOklab(tokens.SurfaceRaised, tokens.Foreground, 0.08)
            : tokens.Foreground;
        Color tooltipFg = dark ? tokens.Foreground : tokens.Surface;
        Color tooltipBorder = dark ? tokens.BorderStrong : Oklch.WithAlpha(tokens.Surface, 0.12);
        Color shimmerMuted = tokens.TextMuted;
        Color shimmerBright = Oklch.MixOklab(tokens.TextSecondary, tokens.Foreground, dark ? 0.80 : 0.70);
        Color playDiscHover = Oklch.WithAlpha(tokens.Foreground, 0.86);
        Color playDiscPressed = Oklch.WithAlpha(tokens.Foreground, 0.76);

        return new SpeechPlayerTokens(
            HighlightFill: highlightFill,
            WordHoverFill: wordHoverFill,
            WaveUnplayed: waveUnplayed,
            WaveHoverGhost: waveHoverGhost,
            TooltipBackground: tooltipBg,
            TooltipForeground: tooltipFg,
            TooltipBorder: tooltipBorder,
            ShimmerMuted: shimmerMuted,
            ShimmerBright: shimmerBright,
            PlayDiscHover: playDiscHover,
            PlayDiscPressed: playDiscPressed);
    }
}
