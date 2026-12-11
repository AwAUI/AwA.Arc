using System;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, timing, spring, and OKLCH palette tokens for <see cref="PiiRedaction"/>
/// (1:1 port of official <c>TKCode.Arc.PiiRedactionToken</c> &amp; <c>PiiRedaction.Flow</c>).
/// </summary>
internal static class PiiRedactionToken
{
    // Breakpoints (container-width driven)
    public const double NarrowWidth = 520.0;
    public const double CompactWidth = 400.0;

    // Geometry
    public const float CardMaxWidth = 640f;
    public const float CardRadius = 20f;
    public const float BoxRadius = 14f;
    public const float TextFontSize = 13.5f;
    public const float TextLineHeight = 22f;
    public const float MessageMinHeight = 3f * TextLineHeight;
    public const float MarkCornerRadius = 5f;
    public const float MarkOutsetX = 2.5f;
    public const float MarkOutsetY = 1.5f;
    public const float CellHeight = 52f;
    public const float CellRadius = 12f;
    public const float CellDotSize = 6f;
    public const float CellFontSize = 12f;
    public const float FlowHeight = 32f;
    public const float FlowGlyphSize = 15f;
    public const float FlowLineWidth = 1.25f;
    public const float FlowDotSize = 6f;
    public const float StatusGlyphSize = 15f;
    public const float StatusFontSize = 12.5f;
    public const float ActionGlyphSize = 13f;
    public const float ActionFontSize = 12f;

    // Timings (seconds) — exact 1:1 with TKCode.Arc PiiRedaction.Flow & PiiRedaction.View
    public const double MarkStaggerSeconds = 0.120;
    public const double LayerOutSeconds = 0.100;
    public const double LayerInSeconds = 0.160;
    public const double HopDurationSeconds = 0.460;
    public const double GuardHoldSeconds = 0.120;
    public const double SimulatedThinkingSeconds = 0.900;
    public const double ChunkIntervalSeconds = 0.034;
    public const double ChunkFadeSeconds = 0.160;
    public const double RestoreHoldSeconds = 0.360;
    public const double AutoPlayLeadSeconds = 1.200;
    public const double AutoPlayBeatSeconds = 1.100;
    public const double AutoPlayRestSeconds = 3.400;
    public const double PeekDurationSeconds = 2.400;
    public const double CopyHoldSeconds = 1.600;
    public const double WipeDurationSeconds = 0.240;

    // Spring constants (critically damped)
    public const double SwitchOmega = 24.0;
    public const double BadgeOmega = 20.0;
    public const double CopyMorphOmega = 22.0;

    public static readonly string[] UiFonts =
        ["Inter", "SF Pro Text", "Segoe UI", "Helvetica Neue", "Arial", "sans-serif"];

    public static readonly string[] MonoFonts =
        ["JetBrains Mono", "SF Mono", "Menlo", "Consolas", "monospace"];

    public static bool IsDarkPalette(ArcDesignTokens tokens)
    {
        float lum = 0.2126f * tokens.Surface.R + 0.7152f * tokens.Surface.G + 0.0722f * tokens.Surface.B;
        return lum < 0.45f;
    }

    public static float MarkTintOpacity(ArcDesignTokens tokens)
        => IsDarkPalette(tokens) ? 0.28f : 0.18f;

    public static float CellTintOpacity(ArcDesignTokens tokens)
        => IsDarkPalette(tokens) ? 0.16f : 0.10f;

    public static Color TypeColor(
        PiiType type,
        ArcDesignTokens tokens,
        Color? nameColor,
        Color? emailColor,
        Color? phoneColor,
        Color? cardColor,
        Color? ssnColor,
        Color? apiKeyColor,
        Color? ipColor)
    {
        return type switch
        {
            PiiType.Name => nameColor ?? tokens.Series1,
            PiiType.Email => emailColor ?? tokens.Series2,
            PiiType.Phone => phoneColor ?? tokens.Series3,
            PiiType.Card => cardColor ?? tokens.Series4,
            PiiType.Ssn => ssnColor ?? tokens.Danger,
            PiiType.ApiKey => apiKeyColor ?? tokens.Warning,
            _ => ipColor ?? tokens.Accent,
        };
    }

    public static double EaseInOut(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        return t < 0.5 ? 2.0 * t * t : 1.0 - Math.Pow(-2.0 * t + 2.0, 2.0) / 2.0;
    }

    public static double EaseOutCubic(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        double inv = 1.0 - t;
        return 1.0 - inv * inv * inv;
    }

    public static bool StepCriticallyDamped(
        ref double value,
        ref double velocity,
        double target,
        double dt,
        double omega,
        double epsilonPos,
        double epsilonVel)
    {
        double diff = value - target;
        if (Math.Abs(diff) <= epsilonPos && Math.Abs(velocity) <= epsilonVel)
        {
            bool snapped = value != target || velocity != 0.0;
            value = target;
            velocity = 0.0;
            return snapped;
        }

        double stepDt = Math.Clamp(dt, 0.001, 0.05);
        double exp = Math.Exp(-omega * stepDt);
        double c1 = diff;
        double c2 = velocity + omega * diff;
        value = target + (c1 + c2 * stepDt) * exp;
        velocity = (c2 - omega * (c1 + c2 * stepDt)) * exp;

        if (Math.Abs(value - target) <= epsilonPos && Math.Abs(velocity) <= epsilonVel)
        {
            value = target;
            velocity = 0.0;
        }
        return true;
    }

    public static Color LerpColor(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return new Color(
            a.R + (b.R - a.R) * t,
            a.G + (b.G - a.G) * t,
            a.B + (b.B - a.B) * t,
            a.A + (b.A - a.A) * t);
    }
}
