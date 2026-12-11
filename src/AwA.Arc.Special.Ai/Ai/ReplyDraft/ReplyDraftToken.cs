using System;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, breakpoints, typography, timing, springs, easing, and palette helpers for <see cref="ReplyDraft"/>
/// (1:1 port of official <c>TKCode.Arc.ReplyDraftToken</c>).
/// </summary>
internal static class ReplyDraftToken
{
    // Card & responsive breakpoints
    public const float CardMaxWidth = 600f;
    public const float CardCornerRadius = 20f;
    public const float CardPadding = 20f;
    public const float CompactCardPadding = 16f;
    public const float CompactWidth = 480f;
    public const float NarrowWidth = 460f;

    // Email header & body
    public const float HeaderGap = 12f;
    public const float MailMarkSize = 16f;
    public const float SubjectFontSize = 16f;
    public const float SubjectLineHeight = 22f;
    public const float MetaFontSize = 12f;
    public const float SenderGap = 12f;
    public const float BodyIndentLeft = 44f;
    public const float BodyFontSize = 14f;
    public const float BodyLineHeight = 22f;
    public const float ParagraphGap = 10f;

    // Reply area
    public const float ReplyMarginTop = 18f;
    public const float ReplyPaddingTop = 16f;
    public const float ReplyGap = 12f;
    public const float ModelMarkSize = 16f;
    public const float ReplyHeadingFontSize = 13f;

    // Status line
    public const float StatusGlyphSize = 14f;
    public const float StatusFontSize = 12f;
    public const float StatusLineHeight = 18f;
    public const float StatusGap = 6f;

    // Quick reply chips
    public const float ChipHeight = 32f;
    public const float ChipHeightCoarse = 36f;
    public const float ChipPaddingX = 12f;
    public const float ChipFontSize = 13f;
    public const float ChipGap = 8f;
    public const float PressScale = 0.97f;

    // Draft box
    public const float DraftCornerRadius = 14f;
    public const float DraftPaddingX = 14f;
    public const float DraftPaddingY = 12f;
    public const float DraftFontSize = 14f;
    public const float DraftLineHeight = 22f;
    public const float DraftMinHeight = 22f;
    public const float DimOpacity = 0.5f;

    // Tone & Length option groups
    public const float OptionHeight = 28f;
    public const float OptionHeightCoarse = 32f;
    public const float OptionPaddingX = 10f;
    public const float OptionFontSize = 12f;
    public const float TrackPadding = 2f;
    public const float GroupLabelGap = 8f;
    public const float ControlsGap = 16f;
    public const float ControlsRowGap = 10f;
    public const float DividerHeight = 20f;

    // Footer actions
    public const float ActionHeight = 32f;
    public const float ActionPaddingX = 12f;
    public const float ActionFontSize = 13f;
    public const float ActionGap = 8f;
    public const float ActionGlyphSize = 14f;
    public const float AlertGap = 8f;

    // Motion timings & springs (1:1 TKCode.Arc AiGlyphMotion.Settle + ReplyDraftStreamText + ReplyDraft.Run/Tour)
    public const double SettleVisualDuration = 0.26;
    public const double SettleOmega = 2.0 * Math.PI / SettleVisualDuration;
    public const double ChunkFadeSeconds = 0.140;
    public const double ChunkIntervalSeconds = 0.034;
    public const double ReadDelaySeconds = 0.480;
    public const double RewriteDelaySeconds = 0.560;
    public const double RewriteOutSeconds = 0.100;
    public const double RewriteInSeconds = 0.160;
    public const float RewriteRisePx = 2f;
    public const double StatusSwapSeconds = 0.160;
    public const double ShimmerPeriodSeconds = 1.600;
    public const double CopyHoldSeconds = 1.600;
    public const double CopyMorphOmega = 2.0 * Math.PI / 0.16;
    public const double TourPauseSeconds = 1.800;
    public const double TourInsertedPauseSeconds = 2.400;

    public static readonly SpringSpec SettleSpring = SpringSpec.FromVisual(SettleVisualDuration, 0.0);

    // Font stacks
    public static readonly string[] UiFonts = ["Geist", "Inter", "SF Pro Text", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];

    /// <summary>Arc standard easing: <c>cubic-bezier(0.2, 0, 0, 1)</c>.</summary>
    public static double StandardEase(double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        double t = x;
        for (int i = 0; i < 6; i++)
        {
            double inv = 1.0 - t;
            double bx = 3.0 * inv * inv * t * 0.2 + t * t * t;
            double dx = 3.0 * inv * inv * 0.2 - 6.0 * inv * t * 0.2 + 3.0 * t * t;
            if (Math.Abs(dx) < 1e-6) break;
            t = Math.Clamp(t - (bx - x) / dx, 0.0, 1.0);
        }
        double u = 1.0 - t;
        return 3.0 * u * t * t + t * t * t;
    }

    /// <summary>Analytical critically damped 1D spring step (<c>zeta = 1</c>, bounce 0).</summary>
    public static bool StepCriticallyDamped(
        ref double position,
        ref double velocity,
        double target,
        double dt,
        double omega = SettleOmega,
        double posEps = 0.05,
        double velEps = 0.05)
    {
        double dx = position - target;
        if (Math.Abs(dx) <= posEps && Math.Abs(velocity) <= velEps)
        {
            bool snapped = position != target || velocity != 0.0;
            position = target;
            velocity = 0.0;
            return snapped;
        }

        double exp = Math.Exp(-omega * dt);
        double c1 = dx;
        double c2 = velocity + omega * dx;
        double nextDx = (c1 + c2 * dt) * exp;
        double nextVel = (c2 - omega * (c1 + c2 * dt)) * exp;

        position = target + nextDx;
        velocity = nextVel;

        if (Math.Abs(position - target) <= posEps && Math.Abs(velocity) <= velEps)
        {
            position = target;
            velocity = 0.0;
        }
        return true;
    }

    public static bool IsDarkPalette(ArcDesignTokens tokens)
    {
        float lum = 0.2126f * tokens.Surface.R + 0.7152f * tokens.Surface.G + 0.0722f * tokens.Surface.B;
        return lum < 0.45f;
    }

    public static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }
}
