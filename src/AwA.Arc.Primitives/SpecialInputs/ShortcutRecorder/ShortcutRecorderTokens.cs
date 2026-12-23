using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc;

/// <summary>
/// Resolved Light/Dark OKLCH palette for <see cref="ShortcutRecorder"/> derived from <see cref="ArcDesignTokens"/>,
/// mirroring official <c>TKCode.Arc/SpecialInputs/ShortcutRecorder/ShortcutRecorderToken.cs</c>.
/// </summary>
public sealed record ShortcutRecorderPalette(
    bool IsDark,
    Color Foreground,
    Color TextSecondary,
    Color TextMuted,
    Color Surface,
    Color SurfaceRaised,
    Color SurfaceMuted,
    Color Border,
    Color BorderStrong,
    Color Accent,
    Color AccentSubtle,
    Color AccentStrong,
    Color Warning,
    Color KeyCapEdge,
    Color KeyCapFill,
    Color KeyCapInk,
    Color KeyCapPressedEdge,
    Color KeyCapPressedFill,
    Color KeyCapPressedInk,
    Color KeyCapWarningEdge,
    Color KeyCapWarningFill,
    Color RecordingTint);

/// <summary>
/// Official 1:1 geometry, timing, spring, and OKLCH color tokens for <see cref="ShortcutRecorder"/>
/// (ported from <c>TKCode.Arc/SpecialInputs/ShortcutRecorder/ShortcutRecorderToken.cs</c>).
/// </summary>
public static class ShortcutRecorderTokens
{
    /// <summary>Recorder horizontal padding: <c>padding: 0 6px 0 9px</c>.</summary>
    public const double RecorderPaddingLeft = 9.0;
    public const double RecorderPaddingRight = 6.0;

    /// <summary>Recording tint opacity over surface: <c>color-mix(in oklab, var(--accent) 4%, var(--surface))</c>.</summary>
    public const double RecordingTintOpacity = 0.04;

    /// <summary>Key cap geometry: min 26×26, padding 0 7px 1px, 1px edge with 2px bottom, radius 8.</summary>
    public const double KeyCapHeight = 26.0;
    public const double KeyCapMinWidth = 26.0;
    public const double KeyCapPaddingX = 7.0;
    public const double KeyCapPaddingBottom = 1.0;
    public const double KeyCapRadius = 8.0;
    public const double KeyCapBottomEdge = 2.0;
    public const double KeyCapGap = 4.0;

    /// <summary>Recording dot: 7px diameter, margin 0 6px 0 3px.</summary>
    public const double RecordingDotDiameter = 7.0;
    public const double RecordingDotMarginLeft = 3.0;
    public const double RecordingDotMarginRight = 6.0;

    /// <summary>Placeholder inset: 3px.</summary>
    public const double PlaceholderInset = 3.0;

    /// <summary>Reset and clear action buttons: 32px squares, 13px radius, 16px glyph.</summary>
    public const double ActionButtonSize = 32.0;
    public const double ActionButtonRadius = 13.0;
    public const double ActionGlyphSize = 16.0;
    public const double ActionsSpacing = 2.0;
    public const double ActionsMarginRight = 4.0;

    /// <summary>Message row: 8px top padding, 12px copy on 1.4 line height (16.8px), 6px warning dot.</summary>
    public const double MessagePaddingTop = 8.0;
    public const double MessageLineHeight = 12.0 * 1.4;
    public const double MessageColumnGap = 12.0;
    public const double MessageRowGap = 2.0;
    public const double WarningDotDiameter = 6.0;
    public const double LinkUnderlineOffset = 3.0;

    /// <summary>Post-commit pressed hold duration: 700ms.</summary>
    public const int SettleHoldMs = 700;

    /// <summary>Recording indicator breathing half-cycle: 700ms (1.4s full cycle, opacity 1 → 0.35 → 1).</summary>
    public const double BreathHalfCycleSec = 0.70;
    public const double BreathMinOpacity = 0.35;

    /// <summary>Keycap pop-in stagger per cap when a combination settles (35ms).</summary>
    public const double CapStaggerStepSec = 0.035;

    /// <summary>Keycap opacity fade duration (140ms full, 100ms reduced).</summary>
    public const double CapOpacityDurationSec = 0.14;
    public const double CapReducedFadeSec = 0.10;

    /// <summary>Refusal shake impulse velocity (px/s) for invalid bare key or conflict.</summary>
    public const double RefusalShakeVelocity = 170.0;

    /// <summary>Snappy spring for keycap pop-in (<c>physical(0.26, 0.12)</c>).</summary>
    public static readonly SpringSpec SnappySpring = SpringSpec.FromVisual(0.26, 0.12);

    /// <summary>Refusal shake spring (<c>physical(0.42, 0.3)</c>).</summary>
    public static readonly SpringSpec ShakeSpring = SpringSpec.FromVisual(0.42, 0.3);

    /// <summary>Settle times are found by stepping the spring at 240 Hz, so they are computed once instead of on every frame.</summary>
    public static readonly double SnappySettleSec = SnappySpring.EstimateSettle().TotalSeconds;
    public static readonly double ShakeSettleSec = ShakeSpring.EstimateSettle().TotalSeconds;

    /// <summary>Resolves the OKLCH palette for the given <see cref="ArcDesignTokens"/> (Light or Dark).</summary>
    public static ShortcutRecorderPalette ResolvePalette(ArcDesignTokens tokens)
    {
        Color pressedEdge = Oklch.MixOklab(tokens.BorderStrong, tokens.Accent, 0.55);
        Color warningEdge = Oklch.MixOklab(tokens.BorderStrong, tokens.Warning, 0.55);
        Color warningFill = Oklch.MixOklab(tokens.SurfaceRaised, tokens.Warning, 0.12);
        Color recordingTint = Oklch.MixOklab(tokens.Surface, tokens.Accent, RecordingTintOpacity);

        return new ShortcutRecorderPalette(
            IsDark: tokens.IsDark,
            Foreground: tokens.Foreground,
            TextSecondary: tokens.TextSecondary,
            TextMuted: tokens.TextMuted,
            Surface: tokens.Surface,
            SurfaceRaised: tokens.SurfaceRaised,
            SurfaceMuted: tokens.SurfaceMuted,
            Border: tokens.Border,
            BorderStrong: tokens.BorderStrong,
            Accent: tokens.Accent,
            AccentSubtle: tokens.AccentSubtle,
            AccentStrong: tokens.AccentStrong,
            Warning: tokens.Warning,
            KeyCapEdge: tokens.BorderStrong,
            KeyCapFill: tokens.SurfaceRaised,
            KeyCapInk: tokens.Foreground,
            KeyCapPressedEdge: pressedEdge,
            KeyCapPressedFill: tokens.AccentSubtle,
            KeyCapPressedInk: tokens.AccentStrong,
            KeyCapWarningEdge: warningEdge,
            KeyCapWarningFill: warningFill,
            RecordingTint: recordingTint);
    }

    internal static string ToCssRgba(Color c)
    {
        int r = Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        int g = Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        int b = Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        return c.A >= 0.999f
            ? FormattableString.Invariant($"rgb({r},{g},{b})")
            : FormattableString.Invariant($"rgba({r},{g},{b},{c.A:0.###})");
    }
}
