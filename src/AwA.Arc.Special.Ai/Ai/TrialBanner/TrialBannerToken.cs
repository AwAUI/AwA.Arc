using System;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, typography, timing, and spring physics tokens for <see cref="TrialBanner"/>
/// (1:1 port of official <c>TKCode.Arc.TrialBannerToken</c>, <c>TrialBannerStage</c>, and <c>TrialBanner.View</c>).
/// </summary>
internal static class TrialBannerToken
{
    // ---- Banner row geometry ----
    public const double BannerPaddingLeft = 12.0;
    public const double BannerPaddingTop = 10.0;
    public const double BannerPaddingRight = 10.0;
    public const double BannerPaddingBottom = 10.0;
    public const double BannerMinHeight = 56.0;
    public const double BannerRadius = 14.0;
    public const double CompactBelow = 600.0;
    public const double BannerGap = 12.0;
    public const double BannerRowGap = 10.0;
    public const double BannerRingSize = 32.0;
    public const double BannerRingThickness = 3.0;
    public const double BannerDaysFontSize = 12.0;
    public const double BannerGlyphSize = 14.0;

    // ---- Typography ----
    public const double TitleFontSize = 14.0;
    public const double TitleLineHeight = 20.0;
    public const double DetailFontSize = 13.0;
    public const double DetailLineHeight = 18.0;
    public const double DetailCompactHeight = 2.0 * DetailLineHeight;

    // ---- Actions & tools ----
    public const double ActionHeight = 30.0;
    public const double ActionPaddingX = 12.0;
    public const double ActionGap = 8.0;
    public const double ActionFontSize = 13.0;
    public const double ToolSize = 28.0;
    public const double ToolGlyphSize = 16.0;

    // ---- Card geometry ----
    public const double CardPadding = 16.0;
    public const double CardMaxWidth = 340.0;
    public const double CardGap = 14.0;
    public const double CardRadius = 18.0;
    public const double CardRingSize = 44.0;
    public const double CardRingThickness = 4.0;
    public const double CardDaysFontSize = 15.0;
    public const double CardGlyphSize = 18.0;
    public const double CardHeadTextMarginLeft = 12.0;
    public const double CardHeadTextMarginRight = 4.0;

    // ---- Feature rows ----
    public const double FeatureFontSize = 13.0;
    public const double FeatureLineHeight = 18.0;
    public const double FeatureIconSize = 14.0;
    public const double FeatureGap = 8.0;
    public const double FeatureIconGap = 8.0;

    // ---- Note line ----
    public const double NoteFontSize = 12.0;
    public const double NoteLineHeight = 16.0;

    // ---- Pill geometry ----
    public const double PillHeight = 30.0;
    public const double PillPaddingLeft = 6.0;
    public const double PillPaddingRight = 12.0;
    public const double PillRingSize = 18.0;
    public const double PillRingThickness = 2.5;
    public const double PillGlyphSize = 10.0;
    public const double PillGap = 7.0;
    public const double PillFontSize = 12.0;
    public const double PillRadius = 999.0;
    public const double HoverOpacity = 0.6;

    // ---- Popover ----
    public const double PopoverCardWidth = 300.0;
    public const double PopoverOffset = 8.0;

    // ---- Motion & timings (1:1 TKCode.Arc) ----
    /// <summary>Ring arc spring: 0.24 s visual duration, critically damped (no bounce).</summary>
    public const double RingSpringOmega = 2.0 * Math.PI / 0.24;

    /// <summary>Stage surface morph spring: 0.33 s visual duration (ArcSpring.Settle), critically damped (no bounce).</summary>
    public const double StageMorphOmega = 2.0 * Math.PI / 0.33;

    /// <summary>Old face / old copy fade-out duration (100 ms).</summary>
    public const double FadeOutSeconds = 0.100;

    /// <summary>New face / new copy fade-in duration (160 ms, rising 2 px for copy).</summary>
    public const double FadeInSeconds = 0.160;

    /// <summary>Rise distance in pixels for incoming label swaps.</summary>
    public const double CopySwapRisePx = 2.0;

    /// <summary>Fast color/opacity transition duration (150 ms).</summary>
    public const double FastTweenSeconds = 0.150;

    /// <summary>Default simulated billing checkout duration (900 ms).</summary>
    public const double SimulatedBillingMs = 900.0;

    /// <summary>How long a simulated note stays in place of the copy (2400 ms).</summary>
    public const double NoteDurationMs = 2400.0;

    /// <summary>Busy spinner angular speed (rad/s, ~1.25 rev/s).</summary>
    public const double SpinnerSpeedRadPerSec = 2.0 * Math.PI * 1.25;

    /// <summary>Returns true when the banner row width is below the 600 px compact breakpoint.</summary>
    public static bool IsCompact(double width) => width > 0.0 && width < CompactBelow;

    /// <summary>Exact analytical step for a critically damped spring (ζ = 1, zero overshoot).</summary>
    public static bool StepCriticallyDamped(
        ref double position,
        ref double velocity,
        double target,
        double dt,
        double omega,
        double epsilonPos = 0.0008,
        double epsilonVel = 0.004)
    {
        double diff = position - target;
        if (Math.Abs(diff) <= epsilonPos && Math.Abs(velocity) <= epsilonVel)
        {
            position = target;
            velocity = 0.0;
            return false;
        }

        double exp = Math.Exp(-omega * dt);
        double c1 = diff;
        double c2 = velocity + omega * diff;
        position = target + (c1 + c2 * dt) * exp;
        velocity = (velocity - omega * c2 * dt) * exp;

        if (Math.Abs(position - target) <= epsilonPos && Math.Abs(velocity) <= epsilonVel)
        {
            position = target;
            velocity = 0.0;
        }
        return true;
    }

    /// <summary>Smooth standard cubic-bezier-like ease (0 → 1).</summary>
    public static double StandardEase(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        // Fast-out, slow-in curve matching ArcEasings.Standard
        double inv = 1.0 - t;
        return 1.0 - inv * inv * inv;
    }

    /// <summary>Linearly interpolates two RGBA colors.</summary>
    public static Color LerpColor(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return new Color(
            a.R + (b.R - a.R) * t,
            a.G + (b.G - a.G) * t,
            a.B + (b.B - a.B) * t,
            a.A + (b.A - a.A) * t);
    }

    /// <summary>Packs an RGBA color into a 32-bit key for DisplayList caching.</summary>
    public static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }

    /// <summary>Returns the target ring foreground color for a <see cref="TrialStatus"/>.</summary>
    public static Color RingColorFor(TrialStatus status, ArcDesignTokens tokens) => status switch
    {
        TrialStatus.Warning => tokens.Warning,
        TrialStatus.Expired => tokens.TextMuted,
        TrialStatus.Upgraded => tokens.Success,
        _ => tokens.Accent,
    };

    /// <summary>Returns the target surface background color for a <see cref="TrialStatus"/>.</summary>
    public static Color SurfaceColorFor(TrialStatus status, ArcDesignTokens tokens) => status switch
    {
        TrialStatus.Warning => tokens.WarningSubtle,
        _ => tokens.Surface,
    };
}
