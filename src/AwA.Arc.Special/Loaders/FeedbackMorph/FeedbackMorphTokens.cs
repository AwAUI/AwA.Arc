using System;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Exact geometry, timing, spring, and color tokens for <see cref="FeedbackMorph"/>, matching
/// <c>TKCode.Arc.Special/Loaders/FeedbackMorph/FeedbackMorphToken.cs</c>, <c>FeedbackMorphSurface.cs</c>,
/// <c>FeedbackMorphPanel.cs</c>, and <c>FeedbackMorphParts.cs</c> 1:1.
/// </summary>
internal static class FeedbackMorphTokens
{
    // Geometry (exact values from FeedbackMorphToken.CalculateTokenValues)
    public const double PillHeight = 40.0;
    public const double PillPaddingLeft = 16.0;
    public const double PillPaddingRight = 18.0;
    public const double SentPaddingLeft = 12.0;
    public const double SentPaddingRight = 18.0;
    public const double PillGap = 8.0;
    public const double PillGlyphSize = 16.0;
    public const double SentGlyphSize = 22.0;
    public const double WordGap = 3.6;

    public const double LabelFontSize = 13.0;
    public const double LabelLineHeight = 18.0;
    public const double TitleFontSize = 15.0;
    public const double TitleLineHeight = 21.0;
    public const double SmallFontSize = 12.0;
    public const double SmallLineHeight = 18.0;

    public const double PanelWidth = 352.0;
    public const double ViewportMargin = 16.0;
    public const double PanelPadding = 12.0;
    public const double RowGap = 12.0;
    public const double HeaderHeight = 28.0;
    public const double TitlePaddingLeft = 4.0;
    public const double CloseSize = 28.0;
    public const double CloseGlyphSize = 16.0;

    public const double MoodRowHeight = 52.0;
    public const double MoodButtonSize = 44.0;
    public const double MoodGlyphSize = 24.0;
    public const double MoodHighlightSize = 48.0;
    public const double MoodSelectedScale = 1.14;
    public const double MoodRestScale = 0.92;
    public const double CaptionGap = 4.0;

    public const double FieldHeight = 80.0;
    public const double FieldPaddingX = 12.0;
    public const double FieldPaddingY = 10.0;
    public const double FieldLineHeight = 20.0;
    public const double FieldRadius = 8.0;

    public const double ActionsHeight = 32.0;
    public const double SendPaddingX = 16.0;
    public const double SendGlyphGap = 6.0;
    public const double SmallGlyphSize = 16.0;
    public const double EmptySendOpacity = 0.45;
    public const double BusyMoodsOpacity = 0.50;
    public const double StatusPaddingLeft = 4.0;

    public const double SurfaceCornerRadius = 20.0;

    // Estimated panel height: 12 + 28 + 12 + (52 + 4 + 18) + 12 + 80 + 12 + 32 + 12 = 274px
    public const double EstimatedPanelHeight =
        PanelPadding * 2.0 + HeaderHeight + RowGap + MoodRowHeight + CaptionGap + SmallLineHeight + RowGap + FieldHeight + RowGap + ActionsHeight;

    // Springs (exact values from FeedbackMorphSurface / FeedbackMorphPanel / FeedbackMorphTheme)
    public static readonly SpringSpec ShapeSpring = SpringSpec.FromVisual(0.36, 0.0);
    public static readonly SpringSpec PressSpring = SpringSpec.FromVisual(0.20, 0.0);
    public static readonly SpringSpec NudgeSpring = SpringSpec.FromVisual(0.20, 0.0);
    public const double NudgeVelocity = -300.0;
    public const double TriggerPressScale = 0.98;

    // Face transition durations & delays (seconds)
    public const double OpenExitSec = 0.100;
    public const double OpenDelaySec = 0.060;
    public const double CloseExitSec = 0.100;
    public const double CloseDelaySec = 0.070;
    public const double SentExitSec = 0.080;
    public const double SentDelaySec = 0.060;
    public const double FoldExitSec = 0.070;
    public const double FoldDelaySec = 0.060;

    public const double FadeSec = 0.170;
    public const double QuickFadeSec = 0.100;
    public const double ReducedFadeSec = 0.150;
    public const double ShadowFullSec = 0.360;
    public const double ShadowReducedSec = 0.150;

    public const double FaceBlurPx = 4.0;
    public const double FaceScale = 0.92;

    // Panel entrance stagger (seconds / px)
    public const double RowDelaySec = 0.080;
    public const double RowStaggerSec = 0.050;
    public const double MoodDelaySec = 0.180;
    public const double MoodStaggerSec = 0.035;
    public const double RowOffsetPx = 10.0;
    public const double MoodEnterScale = 0.70;
    public const double RowBlurPx = 2.0;

    // Send busy swap
    public const double SendSwapFadeSec = 0.150;
    public const double SendSwapOffsetPx = 6.0;
    public const double SendSwapBlurPx = 2.0;
    public const double SpinnerRevPerSec = 1.0 / 0.78;

    // Sent pill check & words choreography
    public const double RingDelaySec = 0.130;
    public const double RingDurationSec = 0.280;
    public const double CheckDelaySec = 0.350;
    public const double CheckDurationSec = 0.190;
    public const double WordsDelaySec = 0.315;
    public const double WordStaggerSec = 0.040;
    public const double WordRisePx = 7.0;
    public const double WordBlurPx = 2.0;

    // ContentSwap blur-swap (caption, prompt, status)
    public const double SwapEnterSec = 0.180;
    public const double SwapExitSec = 0.120;
    public const double SwapOffsetPx = 4.0;
    public const double SwapBlurPx = 2.0;

    // Mood color hover/pick transition
    public const double ColorFadeSec = 0.160;

    /// <summary>
    /// Evaluates Arc's standard ease-out curve <c>cubic-bezier(0.22, 1, 0.36, 1)</c> accurately via Newton-Raphson.
    /// </summary>
    public static double EaseStandard(double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        // X(t) = 3*(1-t)^2*t*x1 + 3*(1-t)*t^2*x2 + t^3, with x1 = 0.22, x2 = 0.36
        const double x1 = 0.22;
        const double x2 = 0.36;
        const double y1 = 1.0;
        const double y2 = 1.0;

        double t = x;
        for (int i = 0; i < 6; i++)
        {
            double mt = 1.0 - t;
            double cx = 3.0 * mt * mt * t * x1 + 3.0 * mt * t * t * x2 + t * t * t - x;
            if (Math.Abs(cx) < 1e-6) break;
            double dx = 3.0 * mt * mt * x1 + 6.0 * mt * t * (x2 - x1) + 3.0 * t * t * (1.0 - x2);
            if (Math.Abs(dx) < 1e-6) break;
            t = Math.Clamp(t - cx / dx, 0.0, 1.0);
        }

        double u = 1.0 - t;
        return 3.0 * u * u * t * y1 + 3.0 * u * t * t * y2 + t * t * t;
    }

    /// <summary>Anchored placement rectangle matching <c>FeedbackMorphSurface.Place</c> 1:1.</summary>
    public static Rect PlaceSurface(Size surfaceSize, Size anchorSize, FeedbackMorphSide side, FeedbackMorphAlign align)
    {
        float x = align switch
        {
            FeedbackMorphAlign.Start => 0f,
            FeedbackMorphAlign.End => anchorSize.Width - surfaceSize.Width,
            _ => (anchorSize.Width - surfaceSize.Width) * 0.5f,
        };
        float y = side == FeedbackMorphSide.Top ? anchorSize.Height - surfaceSize.Height : 0f;
        return new Rect(x, y, surfaceSize.Width, surfaceSize.Height);
    }

    public static FeedbackMorphPalette ResolvePalette(ArcDesignTokens tokens) => new(tokens);
}

/// <summary>Two-layer interpolated box shadow tuple matching official Arc Pill/Panel/Sent shadows.</summary>
internal readonly record struct FeedbackShadowPair(BoxShadow Primary, BoxShadow Secondary)
{
    public static FeedbackShadowPair Lerp(in FeedbackShadowPair a, in FeedbackShadowPair b, double t)
    {
        float u = (float)Math.Clamp(t, 0.0, 1.0);
        return new FeedbackShadowPair(LerpShadow(a.Primary, b.Primary, u), LerpShadow(a.Secondary, b.Secondary, u));
    }

    private static BoxShadow LerpShadow(in BoxShadow a, in BoxShadow b, float u)
    {
        return new BoxShadow(
            a.OffsetX + (b.OffsetX - a.OffsetX) * u,
            a.OffsetY + (b.OffsetY - a.OffsetY) * u,
            a.Blur + (b.Blur - a.Blur) * u,
            a.Spread + (b.Spread - a.Spread) * u,
            new Color(
                a.Color.R + (b.Color.R - a.Color.R) * u,
                a.Color.G + (b.Color.G - a.Color.G) * u,
                a.Color.B + (b.Color.B - a.Color.B) * u,
                a.Color.A + (b.Color.A - a.Color.A) * u));
    }
}

/// <summary>Theme-resolved colors and shadows for <see cref="FeedbackMorph"/>.</summary>
internal readonly struct FeedbackMorphPalette
{
    public FeedbackMorphPalette(ArcDesignTokens tokens)
    {
        IsDark = tokens.IsDark;
        SurfaceFill = tokens.SurfaceRaised;
        Border = tokens.Border;
        BorderSubtle = tokens.BorderSubtle;
        BorderStrong = tokens.BorderStrong;
        FieldFill = Oklch.WithAlpha(tokens.SurfaceMuted, 0.72);
        HighlightFill = Oklch.WithAlpha(tokens.Foreground, 0.08);
        SuccessDisc = Oklch.WithAlpha(tokens.Success, 0.14);
        Foreground = tokens.Foreground;
        TextSecondary = tokens.TextSecondary;
        TextMuted = tokens.TextMuted;
        Accent = tokens.Accent;
        AccentStrong = tokens.AccentStrong;
        AccentForeground = tokens.AccentForeground;
        Success = tokens.Success;
        Danger = tokens.Danger;
        FocusRing = tokens.FocusRing;

        if (tokens.IsDark)
        {
            PillShadow = new FeedbackShadowPair(
                new BoxShadow(0f, 1f, 2f, 0f, Color.FromRgba(0, 0, 0, 0x2E)),
                new BoxShadow(0f, 0f, 0f, 0f, Color.Transparent));
            PanelShadow = new FeedbackShadowPair(
                new BoxShadow(0f, 22f, 55f, 0f, Color.FromRgba(0, 0, 0, 0x57)),
                new BoxShadow(0f, 0f, 0f, 0f, Color.Transparent));
            SentShadow = new FeedbackShadowPair(
                new BoxShadow(0f, 8f, 22f, 0f, Color.FromRgba(0, 0, 0, 0x38)),
                new BoxShadow(0f, 0f, 0f, 0f, Color.Transparent));
        }
        else
        {
            PillShadow = new FeedbackShadowPair(
                new BoxShadow(0f, 1f, 2f, 0f, Color.FromRgba(0, 0, 0, 0x09)),
                new BoxShadow(0f, 0f, 0f, 0f, Color.Transparent));
            PanelShadow = new FeedbackShadowPair(
                new BoxShadow(0f, 20f, 48f, 0f, Color.FromRgba(0, 0, 0, 0x1B)),
                new BoxShadow(0f, 3f, 10f, 0f, Color.FromRgba(0, 0, 0, 0x0B)));
            SentShadow = new FeedbackShadowPair(
                new BoxShadow(0f, 6f, 18f, 0f, Color.FromRgba(0, 0, 0, 0x11)),
                new BoxShadow(0f, 1f, 3f, 0f, Color.FromRgba(0, 0, 0, 0x09)));
        }
    }

    public bool IsDark { get; }
    public Color SurfaceFill { get; }
    public Color Border { get; }
    public Color BorderSubtle { get; }
    public Color BorderStrong { get; }
    public Color FieldFill { get; }
    public Color HighlightFill { get; }
    public Color SuccessDisc { get; }
    public Color Foreground { get; }
    public Color TextSecondary { get; }
    public Color TextMuted { get; }
    public Color Accent { get; }
    public Color AccentStrong { get; }
    public Color AccentForeground { get; }
    public Color Success { get; }
    public Color Danger { get; }
    public Color FocusRing { get; }

    public FeedbackShadowPair PillShadow { get; }
    public FeedbackShadowPair PanelShadow { get; }
    public FeedbackShadowPair SentShadow { get; }

    public FeedbackShadowPair ShadowFor(FeedbackMorphState state) => state switch
    {
        FeedbackMorphState.Open or FeedbackMorphState.Sending => PanelShadow,
        FeedbackMorphState.Sent => SentShadow,
        _ => PillShadow,
    };
}
