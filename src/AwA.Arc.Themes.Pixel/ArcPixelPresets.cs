using System;
using System.Collections.Generic;
using AwA.Arc.Themes.Corners;
using AwAUI;

namespace AwA.Arc.Themes.Pixel;

/// <summary>
/// Semantic color &amp; shadow palette for the Arc Pixel theme (Sweetie-16 inspired).
/// </summary>
public sealed record ArcPixelPalette
{
    public required bool IsDark { get; init; }
    public required Color Background { get; init; }
    public required Color Surface { get; init; }
    public required Color SurfaceRaised { get; init; }
    public required Color SurfaceMuted { get; init; }
    public required Color Scrim { get; init; }
    public required Color Foreground { get; init; }
    public required Color TextSecondary { get; init; }
    public required Color TextMuted { get; init; }
    public required Color Border { get; init; }
    public required Color BorderSubtle { get; init; }
    public required Color BorderStrong { get; init; }
    public required Color Accent { get; init; }
    public required Color AccentStrong { get; init; }
    public required Color AccentSubtle { get; init; }
    public required Color AccentForeground { get; init; }
    public required Color ControlOn { get; init; }
    public required Color ControlOnSubtle { get; init; }
    public required Color ControlGlyph { get; init; }
    public required Color ControlTrack { get; init; }
    public required Color ControlTrackHover { get; init; }
    public required Color ControlThumb { get; init; }
    public required Color ControlThumbOn { get; init; }
    public required Color ControlFill { get; init; }
    public required Color Success { get; init; }
    public required Color Warning { get; init; }
    public required Color Danger { get; init; }
    public required Color SuccessSubtle { get; init; }
    public required Color WarningSubtle { get; init; }
    public required Color DangerSubtle { get; init; }
    public required Color Series1 { get; init; }
    public required Color Series2 { get; init; }
    public required Color Series3 { get; init; }
    public required Color Series4 { get; init; }
    public required Color FocusRing { get; init; }
    public required string ShadowResting { get; init; }
    public required string ShadowRaised { get; init; }
    public required string ShadowFloating { get; init; }
    public required string ControlThumbShadow { get; init; }

    /// <summary>Exports this palette as <c>--arc-*</c> CSS custom property overrides.</summary>
    public IReadOnlyDictionary<string, string> ToCssVariables()
    {
        static string Hex(Color c) => Oklch.ToCssHex(c);

        return new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["--arc-background"] = Hex(Background),
            ["--arc-surface"] = Hex(Surface),
            ["--arc-surface-raised"] = Hex(SurfaceRaised),
            ["--arc-surface-muted"] = Hex(SurfaceMuted),
            ["--arc-scrim"] = Hex(Scrim),
            ["--arc-foreground"] = Hex(Foreground),
            ["--arc-text-secondary"] = Hex(TextSecondary),
            ["--arc-text-muted"] = Hex(TextMuted),
            ["--arc-border"] = Hex(Border),
            ["--arc-border-subtle"] = Hex(BorderSubtle),
            ["--arc-border-strong"] = Hex(BorderStrong),
            ["--arc-accent"] = Hex(Accent),
            ["--arc-accent-strong"] = Hex(AccentStrong),
            ["--arc-accent-subtle"] = Hex(AccentSubtle),
            ["--arc-accent-foreground"] = Hex(AccentForeground),
            ["--arc-control-on"] = Hex(ControlOn),
            ["--arc-control-on-subtle"] = Hex(ControlOnSubtle),
            ["--arc-control-glyph"] = Hex(ControlGlyph),
            ["--arc-control-track"] = Hex(ControlTrack),
            ["--arc-control-track-hover"] = Hex(ControlTrackHover),
            ["--arc-control-thumb"] = Hex(ControlThumb),
            ["--arc-control-thumb-on"] = Hex(ControlThumbOn),
            ["--arc-control-fill"] = Hex(ControlFill),
            ["--arc-success"] = Hex(Success),
            ["--arc-warning"] = Hex(Warning),
            ["--arc-danger"] = Hex(Danger),
            ["--arc-success-subtle"] = Hex(SuccessSubtle),
            ["--arc-warning-subtle"] = Hex(WarningSubtle),
            ["--arc-danger-subtle"] = Hex(DangerSubtle),
            ["--arc-series-1"] = Hex(Series1),
            ["--arc-series-2"] = Hex(Series2),
            ["--arc-series-3"] = Hex(Series3),
            ["--arc-series-4"] = Hex(Series4),
            ["--arc-focus-ring"] = Hex(FocusRing),
            ["--arc-shadow-resting"] = ShadowResting,
            ["--arc-shadow-raised"] = ShadowRaised,
            ["--arc-shadow-floating"] = ShadowFloating,
            ["--arc-shadow-thumb"] = ControlThumbShadow,
            ["--arc-radius-control"] = "0px",
            ["--arc-radius-panel"] = "0px",
            ["--arc-radius-surface"] = "0px",
            ["--arc-radius-pill"] = "0px",
            ["--arc-font-body"] = ArcPixelPresets.PixelFontStack,
            ["--arc-font-display"] = ArcPixelPresets.PixelDisplayFontStack,
            ["--arc-font-mono"] = ArcPixelPresets.PixelFontStack,
            ["--arc-edge-width"] = "2px",
            ["--arc-blur-subtle"] = "0px",
            ["--arc-blur-soft"] = "0px",
        };
    }
}

/// <summary>
/// The Arc pixel style theme preset: square corners, hard zero-blur offset shadows, Sweetie-16 inspired light &amp;
/// dark 16-color palettes, pixel font stacks, and 2px crisp edges. Token overrides only; motion is left untouched.
/// </summary>
public static class ArcPixelPresets
{
    public const string Name = "ArcPixel";
    public const string Slot = "ArcStyle";

    public const string PixelFontStack = "\"VT323\", Menlo, \"Cascadia Mono\", Consolas, \"DejaVu Sans Mono\", \"Courier New\", monospace";
    public const string PixelDisplayFontStack = "\"Silkscreen\", " + PixelFontStack;

    public static ArcPixelPalette Light { get; } = new()
    {
        IsDark = false,
        Background = Color.Parse("#F4F4F4"),
        Surface = Color.Parse("#FFFFFF"),
        SurfaceRaised = Color.Parse("#FFFFFF"),
        SurfaceMuted = Color.Parse("#DCE3E8"),
        Scrim = new Color(26f / 255f, 28f / 255f, 44f / 255f, 0.6f),
        Foreground = Color.Parse("#1A1C2C"),
        TextSecondary = Color.Parse("#333C57"),
        TextMuted = Color.Parse("#566C86"),
        Border = Color.Parse("#1A1C2C"),
        BorderSubtle = Color.Parse("#94B0C2"),
        BorderStrong = Color.Parse("#1A1C2C"),
        Accent = Color.Parse("#3B5DC9"),
        AccentStrong = Color.Parse("#29366F"),
        AccentSubtle = Color.Parse("#D3DEF8"),
        AccentForeground = Color.Parse("#F4F4F4"),
        ControlOn = Color.Parse("#3B5DC9"),
        ControlOnSubtle = new Color(59f / 255f, 93f / 255f, 201f / 255f, 0.12f),
        ControlGlyph = Color.Parse("#F4F4F4"),
        ControlTrack = Color.Parse("#94B0C2"),
        ControlTrackHover = Color.Parse("#566C86"),
        ControlThumb = Color.Parse("#F4F4F4"),
        ControlThumbOn = Color.Parse("#F4F4F4"),
        ControlFill = Color.Parse("#3B5DC9"),
        Success = Color.Parse("#257179"),
        Warning = Color.Parse("#B8601F"),
        Danger = Color.Parse("#B13E53"),
        SuccessSubtle = Color.Parse("#CDEBDC"),
        WarningSubtle = Color.Parse("#FFE6B8"),
        DangerSubtle = Color.Parse("#F3CFD6"),
        Series1 = Color.Parse("#3B5DC9"),
        Series2 = Color.Parse("#38B764"),
        Series3 = Color.Parse("#EF7D57"),
        Series4 = Color.Parse("#B13E53"),
        FocusRing = Color.Parse("#EF7D57"),
        ControlThumbShadow = "0 0 0 1px #1A1C2C",
        ShadowResting = "2px 2px 0 0 #1A1C2C",
        ShadowRaised = "4px 4px 0 0 #1A1C2C",
        ShadowFloating = "6px 6px 0 0 #1A1C2C",
    };

    public static ArcPixelPalette Dark { get; } = new()
    {
        IsDark = true,
        Background = Color.Parse("#1A1C2C"),
        Surface = Color.Parse("#262B44"),
        SurfaceRaised = Color.Parse("#333C57"),
        SurfaceMuted = Color.Parse("#29315A"),
        Scrim = new Color(0f, 0f, 0f, 0.8f),
        Foreground = Color.Parse("#F4F4F4"),
        TextSecondary = Color.Parse("#C5D3DD"),
        TextMuted = Color.Parse("#94B0C2"),
        Border = Color.Parse("#94B0C2"),
        BorderSubtle = Color.Parse("#566C86"),
        BorderStrong = Color.Parse("#F4F4F4"),
        Accent = Color.Parse("#73EFF7"),
        AccentStrong = Color.Parse("#41A6F6"),
        AccentSubtle = Color.Parse("#1F4A6B"),
        AccentForeground = Color.Parse("#1A1C2C"),
        ControlOn = Color.Parse("#73EFF7"),
        ControlOnSubtle = new Color(115f / 255f, 239f / 255f, 247f / 255f, 0.15f),
        ControlGlyph = Color.Parse("#1A1C2C"),
        ControlTrack = Color.Parse("#566C86"),
        ControlTrackHover = Color.Parse("#94B0C2"),
        ControlThumb = Color.Parse("#F4F4F4"),
        ControlThumbOn = Color.Parse("#1A1C2C"),
        ControlFill = Color.Parse("#73EFF7"),
        Success = Color.Parse("#A7F070"),
        Warning = Color.Parse("#FFCD75"),
        Danger = Color.Parse("#EF7D57"),
        SuccessSubtle = Color.Parse("#27503A"),
        WarningSubtle = Color.Parse("#5A4A2A"),
        DangerSubtle = Color.Parse("#5A2E3A"),
        Series1 = Color.Parse("#41A6F6"),
        Series2 = Color.Parse("#A7F070"),
        Series3 = Color.Parse("#FFCD75"),
        Series4 = Color.Parse("#EF7D57"),
        FocusRing = Color.Parse("#FFCD75"),
        ControlThumbShadow = "0 0 0 1px #000000",
        ShadowResting = "2px 2px 0 0 #000000",
        ShadowRaised = "4px 4px 0 0 #000000",
        ShadowFloating = "6px 6px 0 0 #000000",
    };

    public static ArcPixelPalette ForAppearance(ArcAppearance appearance)
        => appearance == ArcAppearance.Dark ? Dark : Light;

    public static IReadOnlyDictionary<string, string> GetCssVariables(ArcAppearance appearance)
        => ForAppearance(appearance).ToCssVariables();
}

/// <summary>Fluent <see cref="ArcThemeBuilder"/> extensions for applying and clearing the Pixel style preset.</summary>
public static class ArcPixelBuilderExtensions
{
    /// <summary>
    /// Applies the Pixel style (square corners, hard zero-blur offset shadows, Sweetie-16 palette, pixel fonts).
    /// </summary>
    public static ArcThemeBuilder Pixel(this ArcThemeBuilder builder, ArcAppearance? appearance = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        if (appearance.HasValue)
        {
            builder.Appearance(appearance.Value);
        }
        var current = builder.Build();
        var palette = ArcPixelPresets.ForAppearance(current.Appearance);
        builder.SquareCorners();
        foreach (var kv in palette.ToCssVariables())
        {
            builder.CssVariable(kv.Key, kv.Value);
        }
        return builder;
    }

    /// <summary>Removes pixel theme overrides and restores default corners.</summary>
    public static ArcThemeBuilder ClearPixel(this ArcThemeBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.Corners(ArcCornerStyle.Default).ClearCssVariables();
    }
}
