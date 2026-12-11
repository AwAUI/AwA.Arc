using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry and OKLCH palette tokens of <see cref="SketchToImage"/> matching official <c>TKCode.Arc.SketchToImageToken</c> 1:1.
/// </summary>
internal static class SketchToImageToken
{
    public const float CardCornerRadius = 20f;
    public const float CardPaddingTop = 12f;
    public const float CardPaddingSides = 12f;
    public const float CardPaddingBottom = 14f;
    public const float CardPaddingTopSM = 10f;
    public const float CardPaddingSidesSM = 10f;
    public const float CardPaddingBottomSM = 12f;

    public const float MaxWidthSM = 340f;
    public const float MaxWidthMD = 520f;
    public const float MaxWidthLG = 720f;

    public const float CanvasCornerRadius = 12f;

    public const float PencilWidthSM = 1.25f;
    public const float PencilWidthMD = 1.5f;
    public const float PencilWidthLG = 1.75f;

    public const float TipSize = 7f;

    public const float ProgressHeight = 2f;
    public const float ProgressMarginTop = 12f;
    public const float ProgressMarginBottom = 10f;

    public const float CaptionGap = 10f;
    public const float CaptionLineGap = 2f;

    public const float StageGlyphSize = 16f;
    public const float StageGap = 6f;
    public const float StageLineHeight = 20f;

    public const float PromptFontSize = 12f;
    public const float PromptLineHeight = 16f;

    public const float PercentWidth = 40f;

    public const float ReplayHeight = 28f;
    public const float ReplayPaddingX = 10f;
    public const float ReplayIconPaddingX = 7f;
    public const float ReplayGlyphSize = 14f;

    /// <summary>Below this card width the Replay button drops to its icon.</summary>
    public const float CompactWidth = 400f;

    /// <summary>The blur standard deviation of the first, softest pass of the photo (px).</summary>
    public const float SoftBlur = 10f;

    /// <summary>The blur standard deviation of the second, more detailed pass (px).</summary>
    public const float DetailBlur = 4f;

    public static float MaxWidthFor(ControlSize size) => size switch
    {
        ControlSize.Small => MaxWidthSM,
        ControlSize.Large => MaxWidthLG,
        _ => MaxWidthMD,
    };

    public static float PencilWidthFor(ControlSize size) => size switch
    {
        ControlSize.Small => PencilWidthSM,
        ControlSize.Large => PencilWidthLG,
        _ => PencilWidthMD,
    };

    public static float HorizontalChromeFor(ControlSize size) => size == ControlSize.Small
        ? CardPaddingSidesSM * 2f + 2f
        : CardPaddingSides * 2f + 2f;

    public static Color ResolveInkColor(ArcDesignTokens tokens, SketchToImageTone tone)
        => tone == SketchToImageTone.Neutral ? tokens.Foreground : tokens.Accent;

    /// <summary>Resolves the OKLCH paper background tint adapted cleanly to Light and Dark themes.</summary>
    public static Color ResolvePaperColor(ArcDesignTokens tokens) => tokens.SurfaceMuted;

    /// <summary>Resolves the subtle paper draft dot color using OKLab mixing toward the foreground.</summary>
    public static Color ResolvePaperDotColor(ArcDesignTokens tokens)
        => Oklch.WithAlpha(Oklch.MixOklab(tokens.SurfaceMuted, tokens.Foreground, tokens.IsDark ? 0.22 : 0.16), 0.55);

    /// <summary>Resolves the luminous diffusion scan ribbon color using OKLab light mixing from ink.</summary>
    public static Color ResolveScanColor(ArcDesignTokens tokens, SketchToImageTone tone)
    {
        Color ink = ResolveInkColor(tokens, tone);
        Color warm = Color.FromRgb(255, 224, 174);
        return Oklch.MixOklab(ink, warm, tokens.IsDark ? 0.52 : 0.64);
    }

    /// <summary>Resolves the shimmer highlight peak over muted stage text (Light/Dark OKLab tuned).</summary>
    public static Color ResolveShimmerHighlight(ArcDesignTokens tokens)
        => tokens.IsDark
            ? Oklch.MixOklab(tokens.Foreground, Color.White, 0.35)
            : Oklch.MixOklab(tokens.Foreground, tokens.Accent, 0.18);
}
