using System;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Pro;

/// <summary>
/// Theme-resolved color palette for <see cref="PresenceStack"/> (Light and Dark modes).
/// </summary>
public readonly record struct PresenceStackPalette(
    bool IsDark,
    Color Surface,
    Color SurfaceRaised,
    Color SurfaceMuted,
    Color Foreground,
    Color TextSecondary,
    Color TextMuted,
    Color Border,
    Color BorderStrong,
    Color FocusRing,
    Color Success,
    Color Accent,
    Color Series1,
    Color Series2,
    Color Series3,
    Color Series4,
    Color IdleRing,
    Color LabelBg,
    Color LabelFg,
    Color TypingPillBg,
    Color TypingDotFg)
{
    /// <summary>Returns the series ring color for deterministic index 0..3.</summary>
    public Color GetSeriesColor(int seriesIndex) => (seriesIndex & 3) switch
    {
        0 => Series1,
        1 => Series2,
        2 => Series3,
        _ => Series4,
    };

    /// <summary>Resolves the 2 px identity ring color for a collaborator (idle turns muted border).</summary>
    public Color ResolveRingColor(PresenceUser user)
    {
        ArgumentNullException.ThrowIfNull(user);
        if (user.Activity == PresenceActivity.Idle)
        {
            return IdleRing;
        }
        if (user.RingColor is { } explicitColor)
        {
            return explicitColor;
        }
        return GetSeriesColor(PresenceStackMath.SeriesIndexOf(user.Name));
    }
}

/// <summary>
/// Geometry tokens, springs, durations, and Light/Dark palette resolution for <see cref="PresenceStack"/>,
/// matching official <c>TKCode.Arc</c> <c>PresenceStackToken</c> and <c>PresenceStackPanel</c> 1:1.
/// </summary>
public static class PresenceStackTokens
{
    /// <summary>How far each avatar overlaps its neighbour in pixels (10 px, 1:1 with <c>PresenceStackToken.Overlap</c>).</summary>
    public const double Overlap = 10.0;

    /// <summary>Horizontal space between the overlapping avatar stack and the count readout (8 px, 1:1 with <c>PresenceStackToken.CountGap</c>).</summary>
    public const double CountGap = 8.0;

    /// <summary>Opacity of an idle collaborator's avatar face (0.45, 1:1 with <c>PresenceStackToken.IdleOpacity</c>).</summary>
    public const double IdleOpacity = 0.45;

    /// <summary>Font size of the "+N" overflow chip counter (11 px, 1:1 with <c>PresenceStackToken.ChipFontSize</c>).</summary>
    public const double ChipFontSize = 11.0;

    /// <summary>Width of the colored identity ring around each avatar (2 px, 1:1 with <c>PresenceStackSlot.RingWidth</c>).</summary>
    public const double RingWidth = 2.0;

    /// <summary>Width of the outer surface separation edge around each ring (1 px, 1:1 with <c>PresenceStackSlot.EdgeWidth</c>).</summary>
    public const double EdgeWidth = 1.0;

    /// <summary>Inner-visual upward lift on hover/focus without shifting the outer button hit-box (-2 px).</summary>
    public const double HoverLiftPx = -2.0;

    /// <summary>Subtle inner-visual scale on hover/focus (1.03x) — never pushes neighbours.</summary>
    public const double HoverScale = 1.03;

    /// <summary>Minimum allowed <see cref="PresenceStack.MaxVisible"/> (1, 1:1 with <c>TKCode.Arc</c>).</summary>
    public const int MaxVisibleMin = 1;

    /// <summary>Maximum allowed <see cref="PresenceStack.MaxVisible"/> (12, 1:1 with <c>TKCode.Arc</c>).</summary>
    public const int MaxVisibleMax = 12;

    /// <summary>Default <see cref="PresenceStack.MaxVisible"/> (4, 1:1 with <c>TKCode.Arc</c>).</summary>
    public const int DefaultMaxVisible = 4;

    /// <summary>Roster popover minimum width (272 px).</summary>
    public const double RosterMinWidth = 272.0;

    /// <summary>Roster popover default width (296 px).</summary>
    public const double RosterWidth = 296.0;

    /// <summary>Roster popover maximum scrollable height (320 px, 1:1 with <c>TKCode.Arc</c>).</summary>
    public const double RosterMaxHeight = 320.0;

    /// <summary>Smooth spring for horizontal avatar reorder slides (1:1 with <c>ArcSpring.Smooth</c>).</summary>
    public static readonly SpringSpec SlideSpring = ArcMotionPresets.Smooth;

    /// <summary>Snappy spring for newcomer entrance pop and avatar hover lift/scale (1:1 with <c>ArcSpring.Snappy</c>).</summary>
    public static readonly SpringSpec EnterSpring = ArcMotionPresets.Snappy;

    /// <summary>Snappy spring for inner-visual hover lift (-2 px) and subtle scale.</summary>
    public static readonly SpringSpec HoverSpring = ArcMotionPresets.Snappy;

    /// <summary>Critically smooth spring for the single gliding name + activity pill's X and width morph.</summary>
    public static readonly SpringSpec LabelGlideSpring = SpringSpec.FromVisual(0.32, 0.04);

    /// <summary>Duration of exit fade / reduced-motion entrance (180 ms, 1:1 with <c>PresenceStackPanel.s_exit</c>).</summary>
    public static readonly TimeSpan ExitDuration = TimeSpan.FromMilliseconds(180);

    /// <summary>Duration of the gliding name pill fade-in and fade-out (150 ms).</summary>
    public static readonly TimeSpan LabelFadeDuration = TimeSpan.FromMilliseconds(150);

    /// <summary>Duration of the reduced-motion label crossfade (120 ms, <c>ArcMotionPresets.Instant</c>).</summary>
    public static readonly TimeSpan ReducedFadeDuration = ArcMotionPresets.Instant;

    /// <summary>Duration of the newcomer join pulse ring travel (720 ms, 1:1 with <c>PresenceStackPanel.s_pulse</c>).</summary>
    public static readonly TimeSpan PulseDuration = TimeSpan.FromMilliseconds(720);

    /// <summary>Delay before the newcomer join pulse ring begins expanding (80 ms, 1:1 with <c>PresenceStackPanel</c>).</summary>
    public static readonly TimeSpan PulseDelay = TimeSpan.FromMilliseconds(80);

    /// <summary>Full wave cycle of the 3-dot animated typing indicator (1.1 s).</summary>
    public const double TypingCycleSeconds = 1.1;

    /// <summary>Phase stagger between consecutive typing indicator dots (0.16 s).</summary>
    public const double TypingDotStaggerSeconds = 0.16;

    /// <summary>Returns the inner avatar diameter in logical pixels (Small 32, Medium 40, Large 48).</summary>
    public static double AvatarDiameter(ControlSize size) => size switch
    {
        ControlSize.Small => 32.0,
        ControlSize.Large => 48.0,
        _ => 40.0,
    };

    /// <summary>Returns the horizontal step between consecutive overlapping avatar centers.</summary>
    public static double StepPx(ControlSize size) => Math.Max(1.0, AvatarDiameter(size) + 2.0 * RingWidth - Overlap);

    /// <summary>Resolves Light/Dark theme colors from <see cref="ArcDesignTokens"/>.</summary>
    public static PresenceStackPalette ResolvePalette(ArcDesignTokens tokens)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        return new PresenceStackPalette(
            IsDark: tokens.IsDark,
            Surface: tokens.Surface,
            SurfaceRaised: tokens.SurfaceRaised,
            SurfaceMuted: tokens.SurfaceMuted,
            Foreground: tokens.Foreground,
            TextSecondary: tokens.TextSecondary,
            TextMuted: tokens.TextMuted,
            Border: tokens.Border,
            BorderStrong: tokens.BorderStrong,
            FocusRing: tokens.FocusRing,
            Success: tokens.Success,
            Accent: tokens.Accent,
            Series1: tokens.Series1,
            Series2: tokens.Series2,
            Series3: tokens.Series3,
            Series4: tokens.Series4,
            IdleRing: tokens.BorderStrong,
            LabelBg: tokens.Foreground,
            LabelFg: tokens.Background,
            TypingPillBg: tokens.Foreground,
            TypingDotFg: tokens.Background);
    }

    internal static Color WithAlpha(Color color, float alpha)
        => new(color.R, color.G, color.B, Math.Clamp(alpha, 0f, 1f));

    internal static string ToCssRgba(Color color)
    {
        int r = Math.Clamp((int)MathF.Round(color.R * 255f), 0, 255);
        int g = Math.Clamp((int)MathF.Round(color.G * 255f), 0, 255);
        int b = Math.Clamp((int)MathF.Round(color.B * 255f), 0, 255);
        float a = Math.Clamp(color.A, 0f, 1f);
        return FormattableString.Invariant($"rgba({r}, {g}, {b}, {a:0.###})");
    }
}
