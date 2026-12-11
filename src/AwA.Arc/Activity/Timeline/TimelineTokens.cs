using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc;

/// <summary>
/// Resolved Light/Dark OKLCH palette for <see cref="Timeline"/>.
/// </summary>
public readonly record struct TimelinePalette(
    bool IsDark,
    Color Surface,
    Color SurfaceMuted,
    Color SurfaceRaised,
    Color Border,
    Color BorderStrong,
    Color Foreground,
    Color Secondary,
    Color Muted,
    Color Accent,
    Color Success,
    Color Warning,
    Color Danger,
    Color MarkerRingColor,
    Color RailSolidColor,
    Color RailDashedColor,
    Color RailPendingColor,
    Color AccentTint,
    Color SuccessTint,
    Color WarningTint,
    Color DangerTint,
    Color CategoryActiveBg,
    Color CategoryActiveFg,
    Color CategoryActiveBorder,
    Color CategoryIdleBg,
    Color CategoryIdleFg);

/// <summary>
/// Exact TKCode.Arc <c>TimelineToken</c> geometry constants, <c>TimelineMotion</c> spring specs,
/// and Light/Dark OKLCH palette resolver.
/// </summary>
public static class TimelineTokens
{
    // ---- Official TKCode.Arc TimelineToken geometry constants ----

    /// <summary>Marker diameter (<c>--marker: 28px</c>).</summary>
    public const double MarkerSize = 28.0;

    /// <summary>Compact density marker diameter (22px).</summary>
    public const double CompactMarkerSize = 22.0;

    /// <summary>Marker offset from row top (<c>--marker-top: 8px</c>).</summary>
    public const double MarkerTop = 8.0;

    /// <summary>Compact density marker offset from row top (6px).</summary>
    public const double CompactMarkerTop = 6.0;

    /// <summary>Icon size inside a system marker (14px).</summary>
    public const double MarkerGlyphSize = 14.0;

    /// <summary>Icon stroke width inside a system marker (2px).</summary>
    public const double MarkerGlyphStroke = 2.0;

    /// <summary>Connecting line X offset (marker center - 0.5 = 13.5px).</summary>
    public const double SegmentOffsetX = 13.5;

    /// <summary>Gap between marker edge and vertical rail segment (4px).</summary>
    public const double SegmentGap = 4.0;

    /// <summary>Content inset from marker column (28 + 8 = 36px).</summary>
    public const double ContentInset = 36.0;

    /// <summary>Trigger padding (12px normal, 8px horizontal when narrow).</summary>
    public const double TriggerPadding = 12.0;
    public const double TriggerPaddingNarrow = 8.0;

    /// <summary>Column gap between text, time, and chevron (12px normal, 8px narrow).</summary>
    public const double TriggerColumnGap = 12.0;
    public const double TriggerColumnGapNarrow = 8.0;

    /// <summary>Day label line height (14 * 1.4 = 19.6px).</summary>
    public const double DayLineHeight = 19.6;

    /// <summary>Meta and detail line height (12 * 1.4 = 16.8px).</summary>
    public const double MetaLineHeight = 16.8;

    /// <summary>Title line height (20px).</summary>
    public const double TitleLineHeight = 20.0;

    /// <summary>Gap between title and meta (2px).</summary>
    public const double TextGap = 2.0;

    /// <summary>Minimum width of the tabular time column (2.75rem = 44px).</summary>
    public const double TimeMinWidth = 44.0;

    /// <summary>Chevron glyph size (16px).</summary>
    public const double ChevronSize = 16.0;

    /// <summary>Space after each day's list (12px default, 8px compact).</summary>
    public const double DayGap = 12.0;
    public const double CompactDayGap = 8.0;

    /// <summary>Tone tint opacity over surface (12%).</summary>
    public const double ToneTintOpacity = 0.12;

    /// <summary>Marker hairline ring opacity (10% foreground).</summary>
    public const double MarkerRingOpacity = 0.10;

    /// <summary>Bottom edge feather height while more updates wait below (36px).</summary>
    public const double FeatherHeight = 36.0;

    /// <summary>Width below which paddings tighten (420px).</summary>
    public const double NarrowWidth = 420.0;

    /// <summary>Stagger step between consecutive revealed rows (90ms, capped at 450ms).</summary>
    public const double RevealStepSeconds = 0.09;
    public const double RevealCapSeconds = 0.45;

    /// <summary>Live beacon pulse period in seconds (1.8s smooth breathing wave).</summary>
    public const double LivePulsePeriodSeconds = 1.8;

    // ---- Official TKCode.Arc TimelineMotion spring specs ----

    /// <summary>Marker pop spring (Arc: morph with visualDuration .36, bounce .32).</summary>
    public static readonly SpringSpec MarkerPop = SpringSpec.FromVisual(0.36, 0.32);

    /// <summary>Line draw spring (Arc: smooth with visualDuration .34, bounce 0).</summary>
    public static readonly SpringSpec LineDraw = SpringSpec.FromVisual(0.34, 0.0);

    /// <summary>Detail close spring (Arc: smooth with visualDuration .28, bounce 0).</summary>
    public static readonly SpringSpec DetailClose = SpringSpec.FromVisual(0.28, 0.0);

    /// <summary>Row exit height spring (Arc: smooth with visualDuration .30, bounce 0).</summary>
    public static readonly SpringSpec RowExit = SpringSpec.FromVisual(0.30, 0.0);

    /// <summary>Reduced motion's short fade duration (150ms).</summary>
    public static readonly TimeSpan ReducedFade = TimeSpan.FromMilliseconds(150);

    /// <summary>Resolves the Light/Dark OKLCH palette from <see cref="ArcDesignTokens"/>.</summary>
    public static TimelinePalette ResolvePalette(ArcDesignTokens tokens)
    {
        bool isDark = tokens.IsDark;
        Color markerRing = Oklch.WithAlpha(tokens.Foreground, MarkerRingOpacity);
        Color railSolid = isDark
            ? Oklch.WithAlpha(tokens.BorderStrong, 0.85)
            : tokens.BorderStrong;
        Color railDashed = isDark
            ? Oklch.WithAlpha(tokens.BorderStrong, 0.72)
            : Oklch.WithAlpha(tokens.BorderStrong, 0.85);
        Color railPending = Oklch.WithAlpha(tokens.TextMuted, isDark ? 0.38 : 0.42);

        Color accentTint = Oklch.WithAlpha(tokens.Accent, isDark ? 0.18 : ToneTintOpacity);
        Color successTint = Oklch.WithAlpha(tokens.Success, isDark ? 0.18 : ToneTintOpacity);
        Color warningTint = Oklch.WithAlpha(tokens.Warning, isDark ? 0.18 : ToneTintOpacity);
        Color dangerTint = Oklch.WithAlpha(tokens.Danger, isDark ? 0.18 : ToneTintOpacity);

        Color catActiveBg = Oklch.WithAlpha(tokens.Accent, isDark ? 0.22 : 0.12);
        Color catActiveFg = isDark
            ? Oklch.MixOklab(tokens.Accent, tokens.Foreground, 0.28)
            : tokens.Accent;
        Color catActiveBorder = Oklch.WithAlpha(tokens.Accent, isDark ? 0.50 : 0.36);
        Color catIdleBg = isDark
            ? Oklch.WithAlpha(tokens.SurfaceMuted, 0.75)
            : tokens.SurfaceMuted;

        return new TimelinePalette(
            IsDark: isDark,
            Surface: tokens.Surface,
            SurfaceMuted: tokens.SurfaceMuted,
            SurfaceRaised: tokens.SurfaceRaised,
            Border: tokens.Border,
            BorderStrong: tokens.BorderStrong,
            Foreground: tokens.Foreground,
            Secondary: tokens.TextSecondary,
            Muted: tokens.TextMuted,
            Accent: tokens.Accent,
            Success: tokens.Success,
            Warning: tokens.Warning,
            Danger: tokens.Danger,
            MarkerRingColor: markerRing,
            RailSolidColor: railSolid,
            RailDashedColor: railDashed,
            RailPendingColor: railPending,
            AccentTint: accentTint,
            SuccessTint: successTint,
            WarningTint: warningTint,
            DangerTint: dangerTint,
            CategoryActiveBg: catActiveBg,
            CategoryActiveFg: catActiveFg,
            CategoryActiveBorder: catActiveBorder,
            CategoryIdleBg: catIdleBg,
            CategoryIdleFg: tokens.TextSecondary);
    }

    /// <summary>Returns the foreground/marker accent color for a given <see cref="TimelineTone"/>.</summary>
    public static Color ToneColor(TimelineTone tone, in TimelinePalette palette) => tone switch
    {
        TimelineTone.Accent => palette.Accent,
        TimelineTone.Success => palette.Success,
        TimelineTone.Warning => palette.Warning,
        TimelineTone.Danger => palette.Danger,
        _ => palette.BorderStrong,
    };

    /// <summary>Returns the 12% tone background tint for a system marker.</summary>
    public static Color ToneTint(TimelineTone tone, in TimelinePalette palette) => tone switch
    {
        TimelineTone.Accent => palette.AccentTint,
        TimelineTone.Success => palette.SuccessTint,
        TimelineTone.Warning => palette.WarningTint,
        TimelineTone.Danger => palette.DangerTint,
        _ => palette.Surface,
    };

    /// <summary>Computes deterministic OKLCH avatar colors from an actor's name.</summary>
    public static (Color Background, Color Foreground) ComputeAvatarColors(string name, bool isDark)
    {
        string seed = string.IsNullOrWhiteSpace(name) ? "Arc" : name;
        uint hash = 2166136261u;
        for (int i = 0; i < seed.Length; i++)
        {
            hash ^= seed[i];
            hash *= 16777619u;
        }
        double hue = hash % 360u;
        Color bg = isDark ? Oklch.ToColor(0.30, 0.075, hue) : Oklch.ToColor(0.92, 0.055, hue);
        Color fg = isDark ? Oklch.ToColor(0.88, 0.08, hue) : Oklch.ToColor(0.35, 0.12, hue);
        return (bg, fg);
    }
}
