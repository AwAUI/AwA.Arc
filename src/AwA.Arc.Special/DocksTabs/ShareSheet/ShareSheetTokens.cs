using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>
/// Official geometry constants, spring specs, easing curves, and theme-derived colors for <see cref="ShareSheet"/>,
/// mirroring <c>TKCode.Arc.Special/DocksTabs/ShareSheet/ShareSheetToken.cs</c> and <c>ShareSheetParts.cs</c> (<c>ShareSheetMotion</c>).
/// </summary>
internal static class ShareSheetTokens
{
    // Trigger button geometry
    public const double TriggerHeight = 36.0;
    public const double TriggerPaddingLeft = 14.0;
    public const double TriggerPaddingRight = 16.0;
    public const double TriggerRadius = 18.0; // TriggerHeight / 2
    public const double GlyphGap = 8.0;
    public const double GlyphSize = 16.0;

    // Panel & Sent confirmation geometry
    public const double PanelWidth = 384.0;
    public const double SentWidth = 304.0;
    public const double ViewportHorizontalMargin = 16.0; // never wider than viewport - 32 px
    public const double LayerClampMargin = 8.0;
    public const double PanelPadding = 8.0;
    public const double SheetPanelPaddingX = 10.0;
    public const double SheetPanelPaddingBottom = 10.0;
    public const double SentPaddingX = 16.0;
    public const double SentPaddingTop = 20.0;
    public const double SentPaddingBottom = 14.0;
    public const double PanelRadius = 28.0;
    public const double SentRadius = 26.0;
    public const double CardRadius = 20.0;
    public const double OptionRadius = 14.0;
    public const double PersonRadius = 18.0;
    public const double SectionGap = 12.0;

    // Header
    public const double HeaderHeight = 36.0;
    public const double TextIndentLeft = 8.0;
    public const double CloseSize = 32.0;
    public const double SheetCloseSize = 36.0;

    // Link & Access card
    public const double LinkRowHeight = 48.0;
    public const double LinkRowPaddingLeft = 14.0;
    public const double LinkRowPaddingRight = 6.0;
    public const double RowGap = 10.0;
    public const double CopyHeight = 34.0;
    public const double CopyPaddingX = 12.0;
    public const double CopyGap = 6.0;
    public const double CopyGlyphSize = 14.0;
    public const double AccessRowHeight = 52.0;
    public const double AccessRowPaddingX = 14.0;
    public const double AccessRowPaddingY = 6.0;
    public const double AccessListPaddingX = 6.0;
    public const double AccessListPaddingBottom = 6.0;
    public const double OptionGap = 2.0;
    public const double OptionPadding = 8.0;
    public const double LineGap = 1.0;

    // Channels & Divider
    public const double ChannelHeight = 40.0;
    public const double ChannelPaddingX = 8.0;
    public const double ChannelGap = 6.0;
    public const double DividerMarginX = 6.0;
    public const double DividerMarginY = 2.0;

    // Recipients & Chips
    public const double SendToGap = 6.0;
    public const double ChipsRowHeight = 36.0;
    public const double ChipsPaddingX = 4.0;
    public const double ChipHeight = 32.0;
    public const double ChipPaddingX = 4.0;
    public const double ChipGap = 6.0;
    public const double ChipAvatarSize = 24.0;
    public const double RemoveSize = 24.0;
    public const double RemoveGlyphSize = 14.0;

    // People row
    public const double PeopleGap = 4.0;
    public const double PersonPaddingX = 2.0;
    public const double PersonPaddingTop = 8.0;
    public const double PersonPaddingBottom = 6.0;
    public const double PersonGap = 6.0;
    public const double PersonAvatarSize = 40.0;
    public const double PickedRingGap = 2.0;
    public const double PickedRingThickness = 2.0;
    public const double BadgeOuterSize = 20.0;
    public const double BadgePadding = 2.0;
    public const double BadgeOffset = 5.0;
    public const double BadgeGlyphSize = 10.0;

    // Send & Error
    public const double SendHeight = 44.0;
    public const double ErrorGlyphSize = 14.0;
    public const double ErrorGap = 6.0;
    public const double DigitRoll = 14.0;

    // Sent confirmation
    public const double SentAvatarSize = 44.0;
    public const double SentAvatarOverlap = 12.0;
    public const double SentRing = 3.0;
    public const double SentBadgeOuterSize = 28.0;
    public const double SentBadgePadding = 3.0;
    public const double SentBadgeOffsetX = 9.0;
    public const double SentBadgeOffsetY = 7.0;
    public const double SentBadgeGlyphSize = 14.0;
    public const double SentLineGap = 4.0;
    public const double SentTitleMarginTop = 10.0;
    public const double SentActionsMarginTop = 14.0;
    public const double SentButtonGap = 8.0;
    public const double SentButtonHeight = 40.0;

    // Bottom sheet (narrow viewports)
    public const double SheetBreakpoint = 520.0;
    public const double SheetMargin = 8.0;
    public const double GrabberRowHeight = 22.0;
    public const double GrabberWidth = 36.0;
    public const double GrabberHeight = 4.0;
    public const double SheetDismissDistance = 120.0;
    public const double SheetDismissVelocity = 600.0;

    // Springs (exact values from TKCode.Arc ShareSheetMotion)
    public static readonly SpringSpec GrowSpring = SpringSpec.FromVisual(0.48, 0.0);
    public static readonly SpringSpec FoldSpring = SpringSpec.FromVisual(0.38, 0.0);
    public static readonly SpringSpec FaceScaleSpring = SpringSpec.FromVisual(0.48, 0.0);
    public static readonly SpringSpec FaceSlideSpring = SpringSpec.FromVisual(0.42, 0.0);
    public static readonly SpringSpec RollSpring = SpringSpec.FromVisual(0.28, 0.0);
    public static readonly SpringSpec FlightSpring = SpringSpec.FromVisual(0.50, 0.0);
    public static readonly SpringSpec ReflowSpring = SpringSpec.FromVisual(0.38, 0.0);
    public static readonly SpringSpec ShakeSpring = SpringSpec.FromPhysical(961.0, 62.0);
    public static readonly SpringSpec SheetSettleSpring = SpringSpec.FromPhysical(180.0, 36.0);
    public static readonly SpringSpec SheetLeaveSpring = SpringSpec.FromPhysical(300.0, 36.0);
    public static readonly SpringSpec AccessExpandSpring = SpringSpec.FromVisual(0.36, 0.0); // Smooth
    public static readonly SpringSpec ChevronSpring = SpringSpec.FromVisual(0.26, 0.0);      // Snappy
    public static readonly SpringSpec BadgeSpring = SpringSpec.FromVisual(0.26, 0.0);        // Snappy
    public static readonly SpringSpec CopyWidthSpring = SpringSpec.FromVisual(0.22, 0.0);    // Quick

    // Motion constants
    public const double ShakeVelocity = -280.0;
    public const double FaceBlur = 4.0;
    public const double FaceEnterScale = 0.94;
    public const double FaceExitScaleTo = 0.96;
    public const double FaceSlideDistance = 32.0;

    // Durations (seconds)
    public const double FaceExitSec = 0.100;
    public const double FaceEnterSec = 0.160;
    public const double FaceEnterDelaySec = 0.030;
    public const double FaceExitScaleSec = 0.130;
    public const double SurfaceFillSec = 0.240;
    public const double ChipFillDelaySec = 0.180;
    public const double ChipFillDurationSec = 0.200;
    public const double HintShowSec = 0.160;
    public const double HintHideSec = 0.080;
    public const double SheetScrimEnterSec = 0.200;
    public const double SheetScrimExitSec = 0.140;
    public const double FastFadeSec = 0.140;
    public const double InstantFadeSec = 0.090;
    public const double ChannelResultMs = 2000.0;
    public const double CopyResultMs = 1800.0;

    /// <summary>Computes theme-derived colors matching <c>ShareSheetToken.CalculateTokenValues</c>.</summary>
    public static ShareSheetPalette ResolvePalette(ArcDesignTokens tokens)
    {
        return new ShareSheetPalette(
            ButtonHoverColor: Oklch.MixOklab(tokens.Foreground, tokens.Background, 0.14),
            CardColor: Oklch.WithAlpha(tokens.SurfaceMuted, 0.70),
            OptionSelectedColor: Oklch.WithAlpha(tokens.Foreground, 0.04),
            HoverColor: Oklch.WithAlpha(tokens.Foreground, 0.05),
            ChipColor: Oklch.WithAlpha(tokens.Foreground, 0.07),
            SendEmptyColor: Oklch.WithAlpha(tokens.Foreground, 0.08));
    }

    /// <summary>Incoming face fade curve: <c>CubicBezier(0.2, 0, 0, 1)</c> from <c>ShareSheetMotion.FaceEnterEasing</c>.</summary>
    public static double EaseFaceEnter(double t) => CubicBezier(0.20, 0.0, 0.0, 1.0, t);

    /// <summary>Chip fill fade curve: <c>CubicBezier(0.4, 0, 0.6, 1)</c> from <c>ShareSheetPanelFace.s_chipFillEasing</c>.</summary>
    public static double EaseChipFill(double t) => CubicBezier(0.40, 0.0, 0.60, 1.0, t);

    /// <summary><c>ArcEasings.Enter</c>: <c>CubicBezier(0.16, 1, 0.3, 1)</c>.</summary>
    public static double EaseEnter(double t) => CubicBezier(0.16, 1.0, 0.30, 1.0, t);

    /// <summary><c>ArcEasings.Standard</c>: <c>CubicBezier(0.22, 1, 0.36, 1)</c>.</summary>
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

/// <summary>Derived neutral-palette colors for <see cref="ShareSheet"/>.</summary>
internal readonly record struct ShareSheetPalette(
    Color ButtonHoverColor,
    Color CardColor,
    Color OptionSelectedColor,
    Color HoverColor,
    Color ChipColor,
    Color SendEmptyColor);
