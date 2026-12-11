using AwAUI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry and fixed glass scrim tokens for <see cref="ImageGeneration"/>, mirroring official
/// <c>TKCode.Arc.ImageGenerationToken</c> 1:1.
/// </summary>
internal readonly record struct ImageGenerationTokens
{
    public const float CardMaxWidth = 640f;
    public const float CardCornerRadius = 20f;
    public const float CardPadding = 16f;
    public const float SectionGap = 12f;
    public const float PromptMinHeight = 85f;

    public const float ChipHeight = 32f;
    public const float ChipPaddingX = 10f;
    public const float ChipGap = 4f;
    public const float ChipMarkSize = 16f;
    public const float ChipFontSize = 13f;
    public const float ChipTextGap = 6f;
    public const float SuggestionPaddingX = 14f;

    public const float ShapeSize = 12f;
    public const float ShapeCornerRadius = 2f;
    public const float ShapeThickness = 1.5f;

    public const float GridGap = 8f;
    public const float GridMaxHeight = 420f;
    public const float TileCornerRadius = 12f;
    public const float TileFocusCornerRadius = 15f;
    public const float TileFocusOutset = 3f;

    public const float SelectionThickness = 2f;
    public const float BadgeSize = 22f;
    public const float BadgeMargin = 8f;

    public const float PillMargin = 8f;
    public const float PillPadLeft = 6f;
    public const float PillPadTop = 3f;
    public const float PillPadRight = 8f;
    public const float PillPadBottom = 3f;
    public const float PillGap = 6f;
    public const float RingSize = 14f;
    public const float RingThickness = 2f;
    public const float PercentFontSize = 11f;

    public const float StatusGlyphSize = 18f;
    public const float StatusFontSize = 12f;

    public const float FooterHeight = 36f;
    public const float FooterFontSize = 13f;
    public const float ActionGap = 8f;

    /// <summary>Fixed dark glass scrim for the tile progress pill (black at 55% alpha, readable on any artwork).</summary>
    public static readonly Color ScrimColor = new(0f, 0f, 0f, 140f / 255f);

    /// <summary>Foreground white text &amp; ring arc inside the progress pill.</summary>
    public static readonly Color ScrimForeground = Color.White;

    /// <summary>Ring track on the dark glass scrim (white at ~27% alpha).</summary>
    public static readonly Color ScrimTrack = new(1f, 1f, 1f, 70f / 255f);
}
