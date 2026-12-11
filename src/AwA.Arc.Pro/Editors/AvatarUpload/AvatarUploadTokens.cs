using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Pro;

/// <summary>
/// Geometry tokens, springs, curated presets, and Light/Dark palette resolver for <see cref="AvatarUpload"/>,
/// matching official <c>TKCode.Arc/Editors/AvatarUpload/AvatarUploadToken.cs</c> 1:1.
/// </summary>
public static class AvatarUploadTokens
{
    /// <summary>Default circular avatar display diameter (96 px).</summary>
    public const double DefaultSize = 96.0;

    /// <summary>Default saved square output side in pixels (512 px).</summary>
    public const int DefaultOutputSize = 512;

    /// <summary>Square crop framing stage side (256 px).</summary>
    public const double CropSize = 256.0;

    /// <summary>Space between the crop stage edge and the circular aperture (20 px -> 216 px circle).</summary>
    public const double CropInset = 20.0;

    /// <summary>Space between the framing stage, zoom row, and footer buttons (12 px).</summary>
    public const double EditorSpacing = 12.0;

    /// <summary>Zoom button Lucide glyph size (16 px).</summary>
    public const double ZoomGlyphSize = 16.0;

    /// <summary>Horizontal spacing between the circular stage and header text column (20 px).</summary>
    public const double TextMarginLeft = 20.0;

    /// <summary>Vertical spacing between title and status line (2 px).</summary>
    public const double TextSpacing = 2.0;

    /// <summary>Top margin above the action button row (10 px).</summary>
    public const double ActionsMarginTop = 10.0;

    /// <summary>Horizontal spacing between action buttons (8 px).</summary>
    public const double ActionsSpacing = 8.0;

    /// <summary>Outset of the radial progress ring outside the avatar circle (5 px).</summary>
    public const double RingMargin = 5.0;

    /// <summary>Stroke thickness of the radial progress ring (2.25 px crisp stroke).</summary>
    public const double RingThickness = 2.25;

    /// <summary>Avatar photo inset ratio while uploading or in error state (90%).</summary>
    public const double UploadInsetScale = 0.90;

    /// <summary>Default maximum zoom relative to covering zoom (4x).</summary>
    public const double DefaultMaxZoom = 4.0;

    /// <summary>Default initial zoom for built-in sample portraits (1.15x so immediate panning works).</summary>
    public const double DefaultPresetZoom = 1.15;

    /// <summary>Zoom step applied by +/- buttons and keyboard shortcuts (0.25x).</summary>
    public const double ZoomStep = 0.25;

    /// <summary>Pan nudge in pixels for arrow keys (8 px; 4x = 32 px with Shift).</summary>
    public const double KeyPanStep = 8.0;

    /// <summary>Default maximum accepted file size (10 MB).</summary>
    public const long DefaultMaxFileSize = 10L * 1024L * 1024L;

    /// <summary>Simulated upload progress duration when no external <see cref="AvatarUpload.UploadHandler"/> is supplied (ms).</summary>
    public const double SimulatedUploadDurationMs = 520.0;

    /// <summary>Simulated failure interruption time when simulating upload error (ms).</summary>
    public const double SimulatedFailDurationMs = 420.0;

    /// <summary>Hover scrim fade duration under Full motion (160 ms, Arc DurationFast).</summary>
    public const double ScrimFadeSeconds = 0.16;

    /// <summary>Hover scrim fade duration under Reduced motion (120 ms, Arc DurationInstant).</summary>
    public const double ScrimReducedSeconds = 0.12;

    /// <summary>Rule-of-thirds drag grid fade duration (140 ms).</summary>
    public const double GridFadeSeconds = 0.14;

    /// <summary>Settle pulse ring expansion duration on upload completion (460 ms).</summary>
    public const double SettlePulseDurationSeconds = 0.46;

    /// <summary>Snappy spring for rubber-band overdrag snap-back and zoom button steps.</summary>
    public static readonly SpringSpec SnapSpring = ArcMotionPresets.Snappy;

    /// <summary>Smooth critically damped spring for upload progress ring chase and inset scale.</summary>
    public static readonly SpringSpec ProgressSpring = ArcMotionPresets.Smooth;

    /// <summary>Curated sample portrait presets for interactive cropping and gallery demos.</summary>
    public static readonly AvatarUploadPreset[] DefaultPresets =
    [
        new("JB", "Jasmine Brooks", new Color(0.24f, 0.45f, 0.92f, 1f), new Color(0.55f, 0.72f, 0.99f, 1f), new Color(0.84f, 0.91f, 1.00f, 1f)),
        new("NC", "Nathan Cole", new Color(0.49f, 0.30f, 0.87f, 1f), new Color(0.76f, 0.62f, 0.98f, 1f), new Color(0.92f, 0.86f, 1.00f, 1f)),
        new("CN", "Chloe Nguyen", new Color(0.11f, 0.64f, 0.49f, 1f), new Color(0.44f, 0.87f, 0.73f, 1f), new Color(0.82f, 0.97f, 0.92f, 1f)),
        new("DK", "Daniel Kim", new Color(0.87f, 0.36f, 0.28f, 1f), new Color(0.98f, 0.66f, 0.56f, 1f), new Color(1.00f, 0.89f, 0.85f, 1f)),
    ];

    /// <summary>Resolves Light/Dark theme-aware colors from <see cref="ArcDesignTokens"/>.</summary>
    public static AvatarUploadPalette ResolvePalette(ArcDesignTokens tokens)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        bool isDark = tokens.IsDark;
        return new AvatarUploadPalette(
            IsDark: isDark,
            Surface: tokens.Surface,
            SurfaceMuted: tokens.SurfaceMuted,
            Border: tokens.Border,
            BorderSubtle: tokens.BorderSubtle,
            BorderStrong: tokens.BorderStrong,
            Accent: tokens.Accent,
            AccentSubtle: tokens.AccentSubtle,
            Danger: tokens.Danger,
            DangerSubtle: tokens.DangerSubtle,
            Foreground: tokens.Foreground,
            TextSecondary: tokens.TextSecondary,
            TextMuted: tokens.TextMuted,
            Scrim: tokens.Scrim.A > 0.05f ? tokens.Scrim : new Color(0f, 0f, 0f, isDark ? 0.56f : 0.46f),
            ControlThumb: tokens.ControlThumb.A > 0.05f ? tokens.ControlThumb : Color.White,
            FocusRing: tokens.FocusRing,
            GridLine: new Color(1f, 1f, 1f, isDark ? 0.30f : 0.36f),
            CropFrameRadius: (float)tokens.RadiusPanel);
    }

    internal static Color WithAlpha(Color color, float alpha)
        => new(color.R, color.G, color.B, Math.Clamp(alpha, 0f, 1f));

    internal static Color LerpColor(Color a, Color b, float t)
    {
        float u = Math.Clamp(t, 0f, 1f);
        return new Color(
            a.R + (b.R - a.R) * u,
            a.G + (b.G - a.G) * u,
            a.B + (b.B - a.B) * u,
            a.A + (b.A - a.A) * u);
    }
}

/// <summary>Resolved Light/Dark palette used by retained <see cref="DrawingSurface"/> painters.</summary>
public readonly record struct AvatarUploadPalette(
    bool IsDark,
    Color Surface,
    Color SurfaceMuted,
    Color Border,
    Color BorderSubtle,
    Color BorderStrong,
    Color Accent,
    Color AccentSubtle,
    Color Danger,
    Color DangerSubtle,
    Color Foreground,
    Color TextSecondary,
    Color TextMuted,
    Color Scrim,
    Color ControlThumb,
    Color FocusRing,
    Color GridLine,
    float CropFrameRadius);
