using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>
/// Official geometry constants, spring specs, easing curves, and theme-derived colors for <see cref="ActionMorph"/>,
/// mirroring <c>TKCode.Arc.Special/DocksTabs/ActionMorph/ActionMorphToken.cs</c> and <c>ActionMorphSurface.cs</c>.
/// </summary>
internal static class ActionMorphTokens
{
    // Geometry (logical pixels) — exact values from TKCode.Arc ActionMorphToken.CalculateTokenValues
    public const double ButtonSize = 56.0;
    public const double ButtonGlyphSize = 22.0;
    public const double ButtonGlyphStroke = 2.0;
    public const double ButtonRadius = 28.0; // RadiusStep28
    public const double PanelRadius = 24.0;  // RadiusStep24
    public const double KeyRadius = 7.0;     // RadiusStep7

    public const double MenuWidth = 256.0;
    public const double ComposerWidth = 320.0;
    public const double ViewportMargin = 16.0;
    public const double PanelPadding = 6.0;
    public const double HeaderHeight = 36.0;
    public const double MenuTitlePaddingLeft = 10.0;
    public const double RowGap = 2.0;
    public const double RowPaddingX = 10.0;
    public const double RowPaddingY = 9.0;
    public const double RowSpacing = 12.0;
    public const double RowGlyphBox = 20.0;
    public const double RowGlyphSize = 18.0;
    public const double RowTextGap = 1.0;
    public const double LabelLineHeight = 19.6;
    public const double SmallLineHeight = 16.8;
    public const double KeySize = 22.0;
    public const double KeyPaddingX = 6.0;

    public const double IconButtonSize = 32.0;
    public const double IconButtonGlyphSize = 16.0;
    public const double ComposerTitleGap = 4.0;
    public const double ComposerTitlePaddingLeft = 2.0;
    public const double ComposerSpacing = 12.0;
    public const double FieldPaddingX = 12.0;
    public const double FieldPaddingY = 10.0;
    public const double FieldLineHeight = 22.4;
    public const double MultilineHeight = 88.0;
    public const double ChoicesInsetX = 2.0;
    public const double ChoicesLabelGap = 6.0;
    public const double ChoicesHeight = 36.0;
    public const double ChoicesPadding = 3.0;
    public const double ChoicePaddingX = 6.0;
    public const double FooterHeight = 36.0;
    public const double FooterPaddingLeft = 4.0;
    public const double SubmitPaddingX = 14.0;
    public const double SmallGlyphSize = 14.0;
    public const double SmallGlyphGap = 6.0;

    // Surface & Face springs (exact values from ActionMorphSurface, ActionMorphMenu, ActionMorphComposer, ActionMorphButtons)
    public static readonly SpringSpec GrowSpring = SpringSpec.FromVisual(0.46, 0.0);
    public static readonly SpringSpec FoldSpring = SpringSpec.FromVisual(0.38, 0.0);
    public static readonly SpringSpec FaceScaleSpring = SpringSpec.FromVisual(0.46, 0.0);
    public static readonly SpringSpec SlideSpring = SpringSpec.FromVisual(0.40, 0.0);
    public static readonly SpringSpec TriggerPressSpring = SpringSpec.FromVisual(0.22, 0.05);
    public static readonly SpringSpec CheckSpring = SpringSpec.FromVisual(0.20, 0.0);
    public static readonly SpringSpec PlusSpring = SpringSpec.FromVisual(0.36, 0.0);
    public static readonly SpringSpec RowSpring = SpringSpec.FromVisual(0.38, 0.05);
    public static readonly SpringSpec HighlightSpring = SpringSpec.FromVisual(0.28, 0.0);
    public static readonly SpringSpec GlideSpring = SpringSpec.FromVisual(0.28, 0.0);
    public static readonly SpringSpec MessageSpring = SpringSpec.FromVisual(0.28, 0.0);
    public static readonly SpringSpec ShakeSpring = SpringSpec.FromPhysical(900.0, 57.0);
    public static readonly SpringSpec SubmitPressSpring = SpringSpec.FromVisual(0.12, 0.10);

    // Motion constants
    public const double EnterScale = 0.90;
    public const double ExitScale = 0.92;
    public const double EnterOffset = 28.0;
    public const double ExitOffset = 20.0;
    public const double FaceBlur = 4.0;
    public const double SubmitBusyBlur = 2.0;
    public const double SubmitBusyDrop = 4.0;
    public const double RowRevealRise = 8.0;
    public const double MessageRise = 4.0;
    public const double ShakeVelocity = -260.0;
    public const double TriggerPressScale = 0.94;
    public const double SubmitPressScale = 0.97;

    // Durations (seconds)
    public const double EnterDelaySec = 0.050;
    public const double EnterFadeSec = 0.220;
    public const double EnterBlurSec = 0.240;
    public const double ExitFadeSec = 0.120;
    public const double ReducedExitSec = 0.100;
    public const double ReducedEnterSec = 0.160;
    public const double SurfaceFillSec = 0.240;
    public const double SurfaceFillReducedSec = 0.120;
    public const double SurfaceShadowSec = 0.480;
    public const double HeaderDelaySec = 0.060;
    public const double HeaderFadeSec = 0.200;
    public const double RowBaseDelaySec = 0.095;
    public const double RowStaggerSec = 0.035;
    public const double RowFadeSec = 0.200;
    public const double CheckExitSec = 0.120;
    public const double CheckDrawDelaySec = 0.130;
    public const double CheckDrawDurationSec = 0.340;
    public const double MessageExitSec = 0.100;
    public const double SubmitSwapOpacitySec = 0.160;
    public const double SubmitSwapDropSec = 0.580;

    /// <summary>Computes theme-derived colors matching <c>ActionMorphToken.CalculateTokenValues</c>.</summary>
    public static ActionMorphPalette ResolvePalette(ArcDesignTokens tokens)
    {
        return new ActionMorphPalette(
            HighlightFill: Oklch.WithAlpha(tokens.Foreground, 0.065),
            IconButtonHoverFill: Oklch.WithAlpha(tokens.Foreground, 0.07),
            ChoicesTrackFill: Oklch.WithAlpha(tokens.Foreground, 0.05),
            FieldFill: Oklch.WithAlpha(tokens.SurfaceMuted, 0.80),
            FieldInvalidStroke: Oklch.WithAlpha(tokens.Danger, 0.60),
            SuccessGlyph: tokens.Background);
    }

    /// <summary>Spline easing matching <c>ActionMorphSurface.EaseOut</c> (0, 0, 0.58, 1).</summary>
    public static double EaseOut(double t) => CubicBezier(0.0, 0.0, 0.58, 1.0, t);

    /// <summary><c>ArcEasings.Enter</c> (0.16, 1, 0.3, 1).</summary>
    public static double EaseEnter(double t) => CubicBezier(0.16, 1.0, 0.30, 1.0, t);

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

/// <summary>Derived neutral-palette colors for <see cref="ActionMorph"/>.</summary>
internal readonly record struct ActionMorphPalette(
    Color HighlightFill,
    Color IconButtonHoverFill,
    Color ChoicesTrackFill,
    Color FieldFill,
    Color FieldInvalidStroke,
    Color SuccessGlyph);
