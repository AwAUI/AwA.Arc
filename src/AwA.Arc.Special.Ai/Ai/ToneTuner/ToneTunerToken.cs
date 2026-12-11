using System;
using AwAUI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, breakpoints, typography, timings, springs, easing, and color helpers for <see cref="ToneTuner"/>
/// (1:1 port of official <c>TKCode.Arc.ToneTunerToken</c>).
/// </summary>
internal static class ToneTunerToken
{
    // Card geometry & breakpoints (exact TKCode.Arc ToneTunerToken values)
    public const float CardCornerRadius = 20f;
    public const float CardPaddingX = 20f;
    public const float CardPaddingTop = 18f;
    public const float CardPaddingBottom = 16f;
    public const float SectionGap = 16f;
    public const float MaxCardWidth = 640f;
    public const double StackWidth = 520.0;
    public const double CompactWidth = 400.0;

    // Header
    public const float HeaderGap = 10f;
    public const float AvatarSize = 32f;
    public const float NameFontSize = 14f;
    public const float NameLineHeight = 20f;
    public const float SubjectFontSize = 13f;
    public const float CountFontSize = 12f;
    public const float CountHeight = 24f;
    public const float CountPaddingX = 9f;

    // Voice chips
    public const float ChipHeight = 32f;
    public const float ChipPaddingX = 12f;
    public const float ChipGap = 8f;
    public const float ChipIconSize = 14f;
    public const float ChipIconGap = 6f;

    // Sliders
    public const float SliderColumnGap = 24f;
    public const float SliderRowGap = 12f;
    public const float SliderHeight = 46f;
    public const float SliderTrackHeight = 4f;
    public const float SliderThumbRadius = 7.5f;
    public const float SliderMarkRadius = 2.5f;
    public const float SliderPadX = 9f;

    // Message box & highlights
    public const float MessageCornerRadius = 14f;
    public const float MessagePaddingX = 16f;
    public const float MessagePaddingY = 14f;
    public const float MessageFontSize = 14f;
    public const float MessageLineHeight = 22f;
    public const float ParagraphGap = 10f;
    public const float HighlightCornerRadius = 4f;
    public const float HighlightOutsetX = 2f;
    public const float HighlightOutsetY = 1f;

    // Footer & status
    public const float FooterHeight = 32f;
    public const float StatusGlyphSize = 14f;
    public const float StatusFontSize = 13f;
    public const float StatusGap = 6f;
    public const float FooterGap = 12f;
    public const float ActionHeight = 28f;
    public const float ActionPaddingX = 10f;
    public const float SwitchTrackWidth = 30f;
    public const float SwitchTrackHeight = 18f;
    public const float SwitchThumbRadius = 6.5f;

    // Timings (exact TKCode.Arc ToneTuner / ToneTunerMessage constants)
    public const double DefaultDebounceSeconds = 0.22;
    public const double DefaultSimulatedLatencySeconds = 0.65;
    public const double FadeOutSeconds = 0.10;
    public const double FadeInSeconds = 0.16;
    public const double ChangesFadeSeconds = 0.16;
    public const double TourFirstStepSeconds = 1.4;
    public const double TourIntervalSeconds = 3.2;
    public const double CopyHoldSeconds = 1.6;
    public const double ShimmerPeriodSeconds = 1.8;

    // Critically damped springs (bounce = 0)
    public const double HeightSpringVisualDuration = 0.26;
    public const double HeightSpringOmega = 2.0 * Math.PI / HeightSpringVisualDuration;
    public const double SliderSpringVisualDuration = 0.18;
    public const double SliderSpringOmega = 2.0 * Math.PI / SliderSpringVisualDuration;
    public const double SwitchSpringOmega = 2.0 * Math.PI / 0.16;
    public const double CopyMorphOmega = 2.0 * Math.PI / 0.16;
    public const double StatusFadeSeconds = 0.16;

    public static readonly string[] UiFonts =
        ["Geist", "Inter", "SF Pro Text", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];

    /// <summary>Arc standard easing: <c>cubic-bezier(0.2, 0, 0, 1)</c>.</summary>
    public static double StandardEase(double x) => CubicBezier(x, 0.2, 0.0, 0.0, 1.0);

    private static double CubicBezier(double x, double x1, double y1, double x2, double y2)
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

    /// <summary>Analytical critically damped 1D spring step (<c>zeta = 1</c>, bounce 0).</summary>
    public static bool StepCriticallyDamped(
        ref double position,
        ref double velocity,
        double target,
        double dt,
        double omega,
        double posEps = 0.02,
        double velEps = 0.02)
    {
        double disp = position - target;
        if (Math.Abs(disp) < posEps && Math.Abs(velocity) < velEps)
        {
            position = target;
            velocity = 0.0;
            return false;
        }

        double a = disp;
        double b = velocity + omega * disp;
        double exp = Math.Exp(-omega * dt);
        position = target + (a + b * dt) * exp;
        velocity = (b - omega * (a + b * dt)) * exp;

        if (Math.Abs(position - target) < posEps && Math.Abs(velocity) < velEps)
        {
            position = target;
            velocity = 0.0;
            return false;
        }
        return true;
    }

    public static Color LerpColor(Color a, Color b, float t)
    {
        float u = Math.Clamp(t, 0f, 1f);
        return new Color(
            a.R + (b.R - a.R) * u,
            a.G + (b.G - a.G) * u,
            a.B + (b.B - a.B) * u,
            a.A + (b.A - a.A) * u);
    }

    public static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }

    public static string Initials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "?";
        ReadOnlySpan<char> span = name.AsSpan().Trim();
        char first = char.ToUpperInvariant(span[0]);
        int space = span.IndexOf(' ');
        if (space >= 0 && space + 1 < span.Length)
        {
            int next = space + 1;
            while (next < span.Length && span[next] == ' ') next++;
            if (next < span.Length)
            {
                return string.Create(2, (first, char.ToUpperInvariant(span[next])), static (dst, state) =>
                {
                    dst[0] = state.Item1;
                    dst[1] = state.Item2;
                });
            }
        }
        return first.ToString();
    }
}
