using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc;

/// <summary>
/// Resolved OKLCH color palette for <see cref="CommentThread"/> in Light and Dark appearances.
/// </summary>
public readonly record struct CommentThreadPalette(
    bool IsDark,
    Color Surface,
    Color SurfaceMuted,
    Color SurfaceElevated,
    Color Border,
    Color BorderSubtle,
    Color Foreground,
    Color Secondary,
    Color Muted,
    Color Accent,
    Color AccentSubtle,
    Color Danger,
    Color Success,
    Color SendHoverBackground,
    Color DangerHoverBackground,
    Color ResolvedIconBackground,
    Color RailColor,
    Color RailHoverColor,
    Color MentionBackground,
    Color MentionForeground,
    Color ReactionBackground,
    Color ReactionActiveBackground,
    Color ReactionActiveBorder,
    Color ReactionActiveForeground,
    Color RoleBadgeBackground,
    Color RoleBadgeForeground,
    Color DeletedDotColor);

/// <summary>
/// Exact TKCode.Arc <c>CommentThreadToken</c> geometry constants, motion specs, and OKLCH palette resolver.
/// </summary>
public static class CommentThreadTokens
{
    /// <summary>Radius of the resolved chip (22px).</summary>
    public const double ResolvedRadius = 22.0;

    /// <summary>Body text line height: 14 * 1.4 = 19.6px.</summary>
    public const double BodyLineHeight = 14.0 * 1.4;

    /// <summary>Small text line height: 12 * 1.4 = 16.8px.</summary>
    public const double SmallLineHeight = 12.0 * 1.4;

    /// <summary>Header gap between heading and controls (12px).</summary>
    public const double HeaderGap = 12.0;

    /// <summary>Comment padding (10px).</summary>
    public const double CommentPadding = 10.0;

    /// <summary>Gap between avatar and comment column (10px).</summary>
    public const double CommentGap = 10.0;

    /// <summary>Comment highlight radius (16px).</summary>
    public const double CommentRadius = 16.0;

    /// <summary>Avatar diameter in comments and main composer (28px).</summary>
    public const double AvatarDiameter = 28.0;

    /// <summary>Avatar diameter in resolved chip stack (22px).</summary>
    public const double ResolvedAvatarDiameter = 22.0;

    /// <summary>Avatar diameter in @mention suggestion rows (20px).</summary>
    public const double SuggestionAvatarDiameter = 20.0;

    /// <summary>Avatar diameter in collapsed replies toggle stack (18px).</summary>
    public const double ToggleAvatarDiameter = 18.0;

    /// <summary>Vertical gap inside a comment column (2px).</summary>
    public const double MainGap = 2.0;

    /// <summary>Gap between author name, role badge, and timestamp (8px).</summary>
    public const double MetaGap = 8.0;

    /// <summary>Footer minimum height (30px).</summary>
    public const double FooterMinHeight = 30.0;

    /// <summary>Action button height (28px).</summary>
    public const double ActionHeight = 28.0;

    /// <summary>Gap between action buttons (2px).</summary>
    public const double ActionsGap = 2.0;

    /// <summary>Picker emoji button diameter (28px).</summary>
    public const double EmojiButtonSize = 28.0;

    /// <summary>Picker emoji font size (16px).</summary>
    public const double EmojiFontSize = 16.0;

    /// <summary>Reply indentation (24px on normal width, 12px under 420px).</summary>
    public const double ReplyIndent = 24.0;
    public const double NarrowReplyIndent = 12.0;
    public const double NarrowBreakpoint = 420.0;

    /// <summary>Composer field height bounds (38–160px) and radius (14px).</summary>
    public const double FieldMinHeight = 38.0;
    public const double FieldMaxHeight = 160.0;
    public const double FieldRadius = 14.0;

    /// <summary>Send / Save button height (38px full, 32px compact edit).</summary>
    public const double SendHeight = 38.0;
    public const double CompactSendHeight = 32.0;

    /// <summary>Resolve / Reopen pill button height (32px) and check badge diameter (24px).</summary>
    public const double ResolveHeight = 32.0;
    public const double ResolvedIconSize = 24.0;

    /// <summary>Avatar stack overlap (-5px).</summary>
    public const double StackOverlap = -5.0;

    /// <summary>Official TKCode.Arc height spring: <c>SpringSpec.FromVisual(0.42, 0)</c>.</summary>
    public static readonly SpringSpec HeightSpring = SpringSpec.FromVisual(0.42, 0.0);

    /// <summary>Resolves the Light/Dark OKLCH palette from <see cref="ArcDesignTokens"/>.</summary>
    public static CommentThreadPalette ResolvePalette(ArcDesignTokens tokens)
    {
        bool isDark = tokens.IsDark;
        Color sendHover = Oklch.MixOklab(tokens.Foreground, tokens.Background, 0.14);
        Color dangerHover = Oklch.WithAlpha(tokens.Danger, 0.09);
        Color resolvedBg = Oklch.WithAlpha(tokens.Success, 0.14);
        Color railColor = isDark
            ? Oklch.WithAlpha(tokens.Border, 0.85)
            : Oklch.MixOklab(tokens.Border, tokens.Foreground, 0.06);
        Color railHover = isDark
            ? Oklch.MixOklab(tokens.Accent, tokens.Foreground, 0.20)
            : tokens.Accent;
        Color mentionBg = Oklch.WithAlpha(tokens.Accent, isDark ? 0.22 : 0.12);
        Color mentionFg = isDark
            ? Oklch.MixOklab(tokens.Accent, tokens.Foreground, 0.28)
            : tokens.Accent;
        Color reactionBg = isDark
            ? Oklch.WithAlpha(tokens.SurfaceMuted, 0.75)
            : tokens.SurfaceMuted;
        Color reactionActiveBg = Oklch.WithAlpha(tokens.Accent, isDark ? 0.22 : 0.12);
        Color reactionActiveBorder = Oklch.WithAlpha(tokens.Accent, isDark ? 0.55 : 0.40);
        Color reactionActiveFg = mentionFg;
        Color roleBadgeBg = isDark
            ? Oklch.WithAlpha(tokens.Foreground, 0.09)
            : Oklch.WithAlpha(tokens.Foreground, 0.06);
        Color roleBadgeFg = tokens.TextSecondary;
        Color deletedDot = Oklch.WithAlpha(tokens.TextMuted, 0.45);

        return new CommentThreadPalette(
            IsDark: isDark,
            Surface: tokens.Surface,
            SurfaceMuted: tokens.SurfaceMuted,
            SurfaceElevated: tokens.SurfaceRaised,
            Border: tokens.Border,
            BorderSubtle: tokens.BorderSubtle,
            Foreground: tokens.Foreground,
            Secondary: tokens.TextSecondary,
            Muted: tokens.TextMuted,
            Accent: tokens.Accent,
            AccentSubtle: tokens.AccentSubtle,
            Danger: tokens.Danger,
            Success: tokens.Success,
            SendHoverBackground: sendHover,
            DangerHoverBackground: dangerHover,
            ResolvedIconBackground: resolvedBg,
            RailColor: railColor,
            RailHoverColor: railHover,
            MentionBackground: mentionBg,
            MentionForeground: mentionFg,
            ReactionBackground: reactionBg,
            ReactionActiveBackground: reactionActiveBg,
            ReactionActiveBorder: reactionActiveBorder,
            ReactionActiveForeground: reactionActiveFg,
            RoleBadgeBackground: roleBadgeBg,
            RoleBadgeForeground: roleBadgeFg,
            DeletedDotColor: deletedDot);
    }

    /// <summary>Computes deterministic OKLCH background and foreground colors for an author avatar.</summary>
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
