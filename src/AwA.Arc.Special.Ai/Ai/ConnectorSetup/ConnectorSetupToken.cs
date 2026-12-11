using AwA.Arc.Motion;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry and motion constants for <see cref="ConnectorSetup"/> and <see cref="ConnectorMark"/>,
/// matching official <c>TKCode.Arc.ConnectorSetupToken</c> and <c>ConnectorMarkToken</c> 1:1.
/// </summary>
internal static class ConnectorSetupTokens
{
    // Card
    public const float CardCornerRadius = 20f;
    public const float CardMaxWidth = 520f;
    public const float CardPadTop = 20f;
    public const float CardPadHorizontal = 20f;
    public const float CardPadBottom = 16f;

    // Header
    public const float TitleFontSize = 16f;
    public const float TitleLineHeight = 24f;
    public const float DescriptionFontSize = 14f;
    public const float DescriptionLineHeight = 20f;

    // Row
    public const float RowHeight = 60f;
    public const float RowGap = 12f;
    public const float NameFontSize = 14f;
    public const float NameLineHeight = 20f;
    public const float StatusFontSize = 12f;
    public const float StatusLineHeight = 16f;
    public const float StatusGlyphSize = 13f;

    // Actions
    public const float ActionHeight = 32f;
    public const float ActionPadHorizontal = 12f;
    public const float ActionFontSize = 13f;
    public const float ActionGlyphSize = 14f;

    // Progress hairline
    public const float HairlineHeight = 2f;

    // Details & Scopes
    public const float DetailsIndent = 48f; // 36px mark tile + 12px gap
    public const float DetailsPadBottom = 14f;
    public const float ScopeFontSize = 13f;
    public const float ScopeLineHeight = 20f;
    public const float ScopeGap = 2f;
    public const float ScopeGlyphSize = 14f;

    // Footer
    public const float FooterFontSize = 12f;
    public const float FooterLineHeight = 16f;
    public const float FooterGlyphSize = 14f;

    // Mark tile (20px glyph + 7px padding * 2 + 1px border * 2 = 36px tile)
    public const float MarkDefaultGlyphSize = 20f;
    public const float MarkTilePadding = 7f;
    public const float MarkTileBorder = 1f;
    public const float MarkTileRadius = 10f;
    public const float MarkGlyphStrokeWidth = 1.75f;

    // Motion durations (seconds)
    public const double SwapOutSeconds = 0.10;
    public const double SwapInSeconds = 0.16;
    public const float SwapRisePx = 2f;
    public const double HairlineStepSeconds = 0.24;
    public const double HairlineTrackSeconds = 0.12;
    public const double HairlineCompleteFillSeconds = 0.14;
    public const double HairlineFadeInSeconds = 0.08;
    public const double HairlineFadeOutSeconds = 0.18;
    public const double CheckDrawInSeconds = 0.33;
    public const double CheckDrawDelaySeconds = 0.05;
    public const double SpinnerDegreesPerSecond = 450.0;

    // Springs matching TKCode.Arc AiHeightBox.PanelSpring & ArcMotionPresets.Smooth
    public static readonly SpringSpec PanelSpring = new(Stiffness: 280.0, Damping: 28.0);
    public static readonly SpringSpec ChevronSpring = new(Stiffness: 320.0, Damping: 26.0);
}
