using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry and OKLCH palette tokens of <see cref="ImageReveal"/>, matching official <c>TKCode.Arc.ImageRevealToken</c>
/// 1:1 across Light/Dark themes and Small/Medium/Large control sizes with zero heap allocations.
/// </summary>
internal readonly struct ImageRevealToken
{
    public const float CanvasMaxWidth = 560f;
    public const float CanvasCornerRadiusSM = 12f;
    public const float CanvasCornerRadiusMD = 18f;
    public const float CanvasCornerRadiusLG = 24f;

    public const float DefaultBandRatio = 0.24f;
    public const float DefaultGrainOpacity = 1f;

    public const float PillMarginSM = 8f;
    public const float PillMarginMD = 12f;
    public const float PillMarginLG = 16f;

    public const float PillHeightSM = 24f;
    public const float PillHeightMD = 28f;
    public const float PillHeightLG = 32f;

    public const float PillPadLeftSM = 6f;
    public const float PillPadRightSM = 8f;
    public const float PillPadLeftMD = 8f;
    public const float PillPadRightMD = 10f;
    public const float PillPadLeftLG = 10f;
    public const float PillPadRightLG = 12f;

    public const float PillGap = 6f;

    public const float PillFontSizeSM = 11f;
    public const float PillFontSizeMD = 12f;
    public const float PillFontSizeLG = 13f;

    public const float RingSizeSM = 12f;
    public const float RingSizeMD = 14f;
    public const float RingSizeLG = 16f;
    public const float RingThickness = 2f;

    public const float PillFillOpacity = 0.78f;

    public const float ErrorGlyphSize = 20f;
    public const float ErrorGap = 8f;
    public const float ErrorMaxWidth = 260f;
    public const float ErrorPadding = 16f;

    public float CornerRadius { get; init; }
    public float PillMargin { get; init; }
    public float PillHeight { get; init; }
    public float PillPadLeft { get; init; }
    public float PillPadRight { get; init; }
    public float PillFontSize { get; init; }
    public float RingSize { get; init; }
    public Color SurfaceTone { get; init; }
    public Color ShimmerLight { get; init; }
    public Color PillFill { get; init; }
    public Color PillBorder { get; init; }
    public Color LabelColor { get; init; }
    public Color CountColor { get; init; }
    public Color SpinnerColor { get; init; }
    public Color RingTrackColor { get; init; }
    public Color RingFillColor { get; init; }
    public Color CheckColor { get; init; }
    public Color DangerColor { get; init; }

    public static ImageRevealToken Resolve(ArcDesignTokens tokens, ControlSize size, Color? ringOverride = null)
    {
        bool isDark = tokens.IsDark;
        Color surfaceTone = Oklch.MixOklab(tokens.SurfaceMuted, tokens.Foreground, isDark ? 0.03 : 0.035);
        Color shimmerLight = isDark
            ? Oklch.WithAlpha(Oklch.MixOklab(tokens.SurfaceMuted, tokens.Foreground, 0.12), 0.9)
            : Oklch.WithAlpha(tokens.Surface, 0.85);

        (float corner, float margin, float pillH, float padL, float padR, float fontSz, float ringSz) = size switch
        {
            ControlSize.Small => (CanvasCornerRadiusSM, PillMarginSM, PillHeightSM, PillPadLeftSM, PillPadRightSM, PillFontSizeSM, RingSizeSM),
            ControlSize.Large => (CanvasCornerRadiusLG, PillMarginLG, PillHeightLG, PillPadLeftLG, PillPadRightLG, PillFontSizeLG, RingSizeLG),
            _ => (CanvasCornerRadiusMD, PillMarginMD, PillHeightMD, PillPadLeftMD, PillPadRightMD, PillFontSizeMD, RingSizeMD),
        };

        return new ImageRevealToken
        {
            CornerRadius = corner,
            PillMargin = margin,
            PillHeight = pillH,
            PillPadLeft = padL,
            PillPadRight = padR,
            PillFontSize = fontSz,
            RingSize = ringSz,
            SurfaceTone = surfaceTone,
            ShimmerLight = shimmerLight,
            PillFill = tokens.SurfaceRaised,
            PillBorder = Oklch.WithAlpha(tokens.Border, isDark ? 0.55 : 0.65),
            LabelColor = tokens.Foreground,
            CountColor = tokens.TextSecondary,
            SpinnerColor = tokens.TextMuted,
            RingTrackColor = tokens.Border,
            RingFillColor = ringOverride ?? tokens.Accent,
            CheckColor = tokens.Success,
            DangerColor = tokens.Danger,
        };
    }
}
