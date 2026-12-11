using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Pro;

/// <summary>
/// Geometry tokens, springs, and theme-derived palette for <see cref="ShareAccess"/>,
/// matching official <c>TKCode.Arc</c> <c>ShareAccessToken</c> 1:1.
/// </summary>
public static class ShareAccessTokens
{
    /// <summary>The dialog is fluid up to this width (520 px).</summary>
    public const double DialogMaxWidth = 520.0;

    /// <summary>Space between the dialog's edge and its content (24 px).</summary>
    public const double DialogPadding = 24.0;

    /// <summary>The padding in narrow dialogs (16 px).</summary>
    public const double NarrowDialogPadding = 16.0;

    /// <summary>Below this width the invite row stacks and the dialog uses compact padding (460 px).</summary>
    public const double NarrowWidth = 460.0;

    /// <summary>Space between the dialog's sections (22 px).</summary>
    public const double SectionGap = 22.0;

    /// <summary>Space between a section heading and its content (8 px).</summary>
    public const double HeadingGap = 8.0;

    /// <summary>Space between neighbouring controls in a row (8 px).</summary>
    public const double InlineGap = 8.0;

    /// <summary>Height of one person row (52 px).</summary>
    public const double RowHeight = 52.0;

    /// <summary>Space between the avatar and the name in a person row (12 px).</summary>
    public const double AvatarGap = 12.0;

    /// <summary>The list of people scrolls beyond this height (260 px).</summary>
    public const double ListMaxHeight = 260.0;

    /// <summary>Width of the role picker beside the address field (136 px).</summary>
    public const double InviteRoleWidth = 136.0;

    /// <summary>Width of the link role picker (128 px).</summary>
    public const double LinkRoleWidth = 128.0;

    /// <summary>Side of the round tile that shows the link scope's icon (36 px).</summary>
    public const double ScopeTileSize = 36.0;

    /// <summary>Size of the icon inside the scope tile (18 px).</summary>
    public const double ScopeIconSize = 18.0;

    /// <summary>Duration of the newly-invited/restored row accent highlight fade under Full motion.</summary>
    public const double HighlightFadeSeconds = 1.10;

    /// <summary>Duration of the newly-invited/restored row accent highlight fade under Reduced motion.</summary>
    public const double HighlightReducedSeconds = 0.45;

    /// <summary>Crossfade duration under Reduced motion (seconds).</summary>
    public const double ReducedFadeSeconds = 0.14;

    /// <summary>Default Copy link confirmation hold time before returning to idle (ms).</summary>
    public const int CopyResetMs = 1900;

    /// <summary>Default Remove-with-Undo banner auto-dismiss timeout (ms).</summary>
    public const int DefaultUndoTimeoutMs = 6000;

    /// <summary>Critically damped spring for the rolling collaborator count odometer.</summary>
    public static readonly SpringSpec RollSpring = SpringSpec.FromVisual(0.28, 0.0);

    /// <summary>Snappy Arc spring for Lock ↔ Users ↔ Globe icon pop and check stroke-draw.</summary>
    public static readonly SpringSpec IconPopSpring = SpringSpec.FromVisual(0.26, 0.12);

    /// <summary>Stiff refusal shake spring (k=961, c=62) for invalid or duplicate email input.</summary>
    public static readonly SpringSpec ShakeSpring = SpringSpec.FromPhysical(961.0, 62.0);

    /// <summary>Resolves Light/Dark theme-aware surface, icon, and highlight colors from <see cref="ArcDesignTokens"/>.</summary>
    public static ShareAccessPalette ResolvePalette(ArcDesignTokens tokens)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        bool isDark = tokens.IsDark;
        return new ShareAccessPalette(
            IsDark: isDark,
            RestrictedTileBg: tokens.SurfaceMuted,
            RestrictedTileBorder: tokens.Border,
            RestrictedIconFg: tokens.TextSecondary,
            OpenTileBg: tokens.AccentSubtle,
            OpenTileBorder: WithAlpha(tokens.Accent, isDark ? 0.34f : 0.24f),
            OpenIconFg: tokens.Accent,
            RowHighlight: WithAlpha(tokens.Accent, isDark ? 0.22f : 0.14f),
            CopyIconFg: tokens.Foreground,
            CopyDisabledFg: tokens.TextMuted,
            CopiedCheckFg: tokens.Success);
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

    internal static string ToCssRgba(Color color)
    {
        int r = Math.Clamp((int)MathF.Round(color.R * 255f), 0, 255);
        int g = Math.Clamp((int)MathF.Round(color.G * 255f), 0, 255);
        int b = Math.Clamp((int)MathF.Round(color.B * 255f), 0, 255);
        float a = Math.Clamp(color.A, 0f, 1f);
        return FormattableString.Invariant($"rgba({r}, {g}, {b}, {a:0.###})");
    }
}

/// <summary>Resolved Light/Dark palette used by <see cref="ShareAccess"/> painters and direct style overrides.</summary>
public readonly record struct ShareAccessPalette(
    bool IsDark,
    Color RestrictedTileBg,
    Color RestrictedTileBorder,
    Color RestrictedIconFg,
    Color OpenTileBg,
    Color OpenTileBorder,
    Color OpenIconFg,
    Color RowHighlight,
    Color CopyIconFg,
    Color CopyDisabledFg,
    Color CopiedCheckFg);
