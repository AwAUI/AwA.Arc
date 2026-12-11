using System;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, typography, motion, and Light/Dark OKLCH palette tokens of <see cref="SocialProofToast"/>
/// (1:1 port of official <c>TKCode.Arc.SocialProofToastToken</c>).
/// </summary>
internal static class SocialProofToastTokens
{
    // Stack & Card geometry (1:1 TKCode.Arc SocialProofToastToken)
    public const float CardHeight = 64f;
    public const float FanGap = 8f;
    public const float StackStep = 10f;
    public const float StackScaleStep = 0.05f;
    public const float EnterOffset = 16f;
    public const float ExitScale = 0.96f;
    public const float CornerWidth = 360f;
    public const float CornerInset = 24f;
    public const float CompactInset = 16f;
    public const float CompactBreakpoint = 480f;

    // Card interior
    public const float CardRadius = 16f;
    public const float CardPadLeft = 14f;
    public const float CardPadRight = 10f;
    public const float SlotSize = 36f;
    public const float CompanyMonogramRadius = 10f;
    public const float LogoSize = 18f;
    public const float TextMarginLeft = 12f;
    public const float TextMarginRight = 8f;

    // Typography
    public const float TitleFontSize = 14f;
    public const float TitleLineHeight = 20f;
    public const float MetaFontSize = 12f;
    public const float MetaLineHeight = 16f;
    public const float AvatarInitialsFontSize = 13f;

    // Verified badge
    public const float BadgeGlyphSize = 12f;
    public const float BadgeGap = 4f;
    public const float BadgeSpacing = 8f;

    // Dismiss button
    public const float DismissSize = 24f;
    public const float DismissGlyphSize = 14f;

    // Subtle dwell progress hairline along bottom edge of front toast
    public const float DwellHairlineHeight = 2f;

    // Motion timings (1:1 TKCode.Arc SocialProofToast & SocialProofToastTheme)
    /// <summary>Every move (entering, stepping back, fanning out, closing a gap): bounce-free spring, visual duration 0.24s.</summary>
    public static readonly SpringSpec MoveSpring = SpringSpec.FromVisual(0.24, 0.0);

    /// <summary>How long a new toast takes to fade in (ArcMotionPresets.Standard = 220ms).</summary>
    public const double EnterFadeSeconds = 0.220;

    /// <summary>How long a dismissed or pushed-out toast takes to fade (and shrink) away (ArcMotionPresets.Fast = 160ms).</summary>
    public const double ExitFadeSeconds = 0.160;

    /// <summary>How long a covered toast's content takes to fade out so text never overlaps.</summary>
    public const double ContentFadeSeconds = 0.160;

    /// <summary>How long the dismiss button takes to fade in/out on hover or focus.</summary>
    public const double DismissFadeSeconds = 0.100;

    public static readonly string[] UiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];

    public const float CardInsetX = 4f;
    public const float ShadowPadTop = 4f;
    public const float ShadowPadBottom = 8f;

    public static float ReservedHeight(int maxVisible)
    {
        int slots = Math.Max(1, maxVisible);
        return CardHeight + (CardHeight + FanGap) * Math.Max(0, slots - 1) + ShadowPadTop + ShadowPadBottom;
    }

    public static Color MixLinear(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return new Color(
            a.R + (b.R - a.R) * t,
            a.G + (b.G - a.G) * t,
            a.B + (b.B - a.B) * t,
            a.A + (b.A - a.A) * t);
    }

    public static Color WithAlpha(Color c, float alpha) =>
        new(c.R, c.G, c.B, Math.Clamp(c.A * alpha, 0f, 1f));

    /// <summary>
    /// Deterministic OKLCH-balanced person avatar tint (soft subtle surface fill + crisp foreground)
    /// so every person avatar looks distinct and harmonious in both Light and Dark modes.
    /// </summary>
    public static (Color Fill, Color Foreground, Color Border) AvatarPalette(string name, ArcDesignTokens t, Color? customTint)
    {
        if (customTint is { } tint)
        {
            Color fill = MixLinear(t.SurfaceMuted, tint, t.IsDark ? 0.28f : 0.16f);
            Color fg = MixLinear(t.Foreground, tint, t.IsDark ? 0.55f : 0.72f);
            Color border = WithAlpha(tint, t.IsDark ? 0.36f : 0.24f);
            return (fill, fg, border);
        }

        uint h = 2166136261u;
        if (!string.IsNullOrEmpty(name))
        {
            for (int i = 0; i < name.Length; i++)
            {
                h ^= name[i];
                h *= 16777619u;
            }
        }

        Color seed = (h % 6u) switch
        {
            0u => t.Accent,
            1u => t.Success,
            2u => MixLinear(t.Accent, t.Success, 0.5f),
            3u => t.Warning,
            4u => MixLinear(t.Accent, t.Warning, 0.45f),
            _ => MixLinear(t.Accent, t.Danger, 0.35f),
        };

        Color bg = MixLinear(t.SurfaceMuted, seed, t.IsDark ? 0.24f : 0.14f);
        Color text = MixLinear(t.Foreground, seed, t.IsDark ? 0.42f : 0.52f);
        Color edge = MixLinear(t.BorderSubtle, seed, t.IsDark ? 0.26f : 0.18f);
        return (bg, text, edge);
    }

    /// <summary>Arc enter easing (<c>cubic-bezier(0.16, 1, 0.3, 1)</c>).</summary>
    public static double EaseEnter(double t) => CubicBezierY(Math.Clamp(t, 0.0, 1.0), 0.16, 1.0, 0.3, 1.0);

    /// <summary>Arc standard easing (<c>cubic-bezier(0.2, 0, 0, 1)</c>).</summary>
    public static double EaseStandard(double t) => CubicBezierY(Math.Clamp(t, 0.0, 1.0), 0.2, 0.0, 0.0, 1.0);

    private static double CubicBezierY(double x, double x1, double y1, double x2, double y2)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;
        double t = x;
        for (int i = 0; i < 6; i++)
        {
            double inv = 1.0 - t;
            double bx = 3.0 * inv * inv * t * x1 + 3.0 * inv * t * t * x2 + t * t * t;
            double dx = 3.0 * inv * inv * x1 + 6.0 * inv * t * (x2 - x1) + 3.0 * t * t * (1.0 - x2);
            if (Math.Abs(dx) < 1e-6) break;
            t = Math.Clamp(t - (bx - x) / dx, 0.0, 1.0);
        }
        double u = 1.0 - t;
        return 3.0 * u * u * t * y1 + 3.0 * u * t * t * y2 + t * t * t;
    }
}
