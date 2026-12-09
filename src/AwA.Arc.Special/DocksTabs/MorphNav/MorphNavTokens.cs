using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>
/// Official geometry constants, spring specs, easing curves, timings, and theme-derived colors for
/// <see cref="MorphNav"/>, mirroring <c>TKCode.Arc.Special/DocksTabs/MorphNav/MorphNavToken.cs</c>,
/// <c>MorphNavStage.cs</c>, and <c>Themes/MorphNavTheme.axaml</c>.
/// </summary>
internal static class MorphNavTokens
{
    // Bar geometry (logical pixels) — exact values from TKCode.Arc MorphNavToken.CalculateTokenValues
    public const double BarHeight = 56.0;
    public const double CompactBarHeight = 46.0;
    public const double BarPaddingLeft = 10.0;
    public const double BarPaddingRight = 8.0;
    public const double BarSpacing = 6.0;

    public const double ItemHeight = 36.0;
    public const double CompactItemHeight = 32.0;
    public const double ItemPaddingX = 14.0;
    public const double CompactItemPaddingX = 11.0;
    public const double ItemSpacing = 4.0;
    public const double ChevronSize = 14.0;

    public const double BrandPaddingLeft = 4.0;
    public const double BrandPaddingRight = 8.0;
    public const double BrandMarkSize = 26.0;
    public const double BrandMarkCompactScale = 0.92;
    public const double BrandNameMarginLeft = 9.0;

    public const double ToolsMarginLeft = 2.0;
    public const double ToolsSpacing = 4.0;
    public const double ToolGlyphSize = 17.0;

    public const double ActionPaddingX = 16.0;
    public const double CompactActionPaddingX = 14.0;
    public const double ActionSpacing = 6.0;
    public const double ActionGlyphSize = 16.0;

    // Face & panel geometry
    public const double FacePadding = 8.0;
    public const double FaceMaxWidth = 700.0;
    public const double FaceGutter = 16.0;
    public const double DividerInset = 20.0;
    public const double BodyTopPadding = 4.0;
    public const double FeatureGap = 8.0;
    public const double FeatureWidth = 216.0;

    // Link geometry
    public const double LinkColumnWidth = 248.0;
    public const double LinkGap = 2.0;
    public const double LinkPaddingX = 12.0;
    public const double LinkPaddingY = 10.0;
    public const double LinkSpacing = 12.0;
    public const double LinkIconSize = 20.0;
    public const double LinkGlyphSize = 17.0;
    public const double LabelLineHeight = 19.6;
    public const double SmallLineHeight = 16.8;
    public const double LinkTextGap = 1.0;

    // Folded menu geometry
    public const double DenseLinkPaddingX = 8.0;
    public const double DenseLinkPaddingY = 7.0;
    public const double TinyLinkPaddingX = 10.0;
    public const double TinyLinkPaddingY = 7.0;
    public const double DenseLinkSpacing = 8.0;
    public const double DenseIconSize = 18.0;
    public const double MenuHeadingPadLeft = 8.0;
    public const double MenuHeadingPadTop = 8.0;
    public const double MenuHeadingPadRight = 8.0;
    public const double MenuHeadingPadBottom = 2.0;
    public const double TinyMenuHeadingPadX = 10.0;
    public const double MenuColumnGap = 4.0;
    public const double MenuTwoColumnWidth = 260.0;

    // Footer geometry
    public const double FooterMarginX = 4.0;
    public const double FooterMarginTop = 6.0;
    public const double FooterPaddingX = 8.0;
    public const double FooterPaddingTop = 10.0;
    public const double FooterPaddingBottom = 2.0;
    public const double FooterLinkSpacing = 6.0;
    public const double FooterGlyphSize = 14.0;

    // Story feature card geometry
    public const double StoryPadding = 6.0;
    public const double StorySpacing = 4.0;
    public const double StoryImageAspect = 1.6;
    public const double StoryImageMarginBottom = 8.0;
    public const double StoryTextMarginX = 6.0;
    public const double StoryImageRadius = 10.0;

    // Search geometry
    public const double SearchWidth = 544.0;
    public const double SearchBarPaddingLeft = 18.0;
    public const double SearchBarPaddingRight = 8.0;
    public const double SearchBarSpacing = 10.0;
    public const double SearchIconSize = 18.0;
    public const double ResultsHeadingPadX = 12.0;
    public const double ResultsHeadingPadTop = 10.0;
    public const double ResultsHeadingPadBottom = 6.0;
    public const double ResultPaddingX = 12.0;
    public const double ResultPaddingY = 9.0;
    public const double ResultSpacing = 12.0;
    public const double EnterGlyphSize = 14.0;

    // Responsive breakpoints & corner radii
    public const double TinyViewportWidth = 420.0;
    public const double DefaultCollapseBelow = 720.0;
    public const double OpenCornerRadius = 22.0;       // RadiusStep22
    public const double LinkCornerRadius = 14.0;       // RadiusStep14
    public const double DenseLinkCornerRadius = 12.0;  // RadiusStep12
    public const double BrandMarkRadius = 8.0;         // RadiusStep8

    // Springs (exact values from MorphNavMotion & MorphNavTheme.axaml)
    public static readonly SpringSpec GrowSpring = SpringSpec.FromVisual(0.44, 0.06);
    public static readonly SpringSpec ShrinkSpring = SpringSpec.FromVisual(0.35, 0.0);
    public static readonly SpringSpec GlideSpring = SpringSpec.FromVisual(0.30, 0.05);
    public static readonly SpringSpec SlideSpring = SpringSpec.FromVisual(0.40, 0.0);
    public static readonly SpringSpec CompactSpring = SpringSpec.FromVisual(0.38, 0.0);
    public static readonly SpringSpec ChevronSpring = SpringSpec.FromVisual(0.28, 0.0);
    public static readonly SpringSpec PressSpring = SpringSpec.FromVisual(0.14, 0.0);

    // Motion offsets, scales, and blur (exact values from MorphNavMotion)
    public const double BlurPx = 4.0;
    public const double SlideInPx = 20.0;
    public const double SlideOutPx = 10.0;
    public const double DropInPx = 4.0;
    public const double LiftOutPx = 2.0;
    public const double BarScale = 0.96;
    public const double SearchScale = 0.97;
    public const double ToolPressScale = 0.94;
    public const double ActionPressScale = 0.97;

    // Durations (seconds)
    public const double EnterFadeSec = 0.160;
    public const double EnterDelaySec = 0.020;
    public const double LayerEnterDelaySec = 0.050;
    public const double ExitFadeSec = 0.060;
    public const double LayerExitFadeSec = 0.090;
    public const double HighlightFadeSec = 0.140;
    public const double ShadowTransitionSec = 0.360;
    public const double ShadowReducedSec = 0.140;
    public const double BrandNameFadeDelaySec = 0.060;
    public const double BrandNameFadeSec = 0.180;

    // Hover intent timers (milliseconds)
    public const double OpenIntentMs = 60.0;
    public const double CloseIntentMs = 180.0;

    /// <summary>Computes theme-derived colors matching <c>MorphNavToken.CalculateTokenValues</c>.</summary>
    public static MorphNavPalette ResolvePalette(ArcDesignTokens tokens, bool reduceTransparency = false)
    {
        return new MorphNavPalette(
            SurfaceColor: reduceTransparency ? tokens.SurfaceRaised : Oklch.WithAlpha(tokens.SurfaceRaised, 0.94),
            OpaqueSurfaceColor: tokens.SurfaceRaised,
            EdgeColor: Oklch.WithAlpha(tokens.Border, 0.80),
            DividerColor: Oklch.WithAlpha(tokens.BorderSubtle, 0.70),
            HighlightColor: Oklch.WithAlpha(tokens.Foreground, 0.045),
            LinkHoverColor: Oklch.WithAlpha(tokens.Foreground, 0.035),
            ActionHoverColor: Oklch.MixOklab(tokens.Foreground, tokens.Background, 0.14));
    }

    /// <summary><c>ArcEasings.Standard</c> (0.22, 1, 0.36, 1).</summary>
    public static double EaseStandard(double t) => CubicBezier(0.22, 1.0, 0.36, 1.0, t);

    /// <summary>Evaluates a 1D cubic Bezier curve <c>(x1, y1, x2, y2)</c> at progress <paramref name="x"/>.</summary>
    public static double CubicBezier(double x1, double y1, double x2, double y2, double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        double u = x;
        for (int i = 0; i < 6; i++)
        {
            double inv = 1.0 - u;
            double bx = 3.0 * inv * inv * u * x1 + 3.0 * inv * u * u * x2 + u * u * u;
            double dbx = 3.0 * inv * inv * x1 + 6.0 * inv * u * (x2 - x1) + 3.0 * u * u * (1.0 - x2);
            double diff = bx - x;
            if (Math.Abs(diff) < 1e-6 || Math.Abs(dbx) < 1e-6)
            {
                break;
            }
            u = Math.Clamp(u - diff / dbx, 0.0, 1.0);
        }

        double invU = 1.0 - u;
        return 3.0 * invU * invU * u * y1 + 3.0 * invU * u * u * y2 + u * u * u;
    }
}

/// <summary>Derived neutral-palette colors for <see cref="MorphNav"/>.</summary>
internal readonly record struct MorphNavPalette(
    Color SurfaceColor,
    Color OpaqueSurfaceColor,
    Color EdgeColor,
    Color DividerColor,
    Color HighlightColor,
    Color LinkHoverColor,
    Color ActionHoverColor);
