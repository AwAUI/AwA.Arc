using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc;

/// <summary>
/// Resolved Light/Dark OKLCH palette for <see cref="MoneyInput"/> derived from <see cref="ArcDesignTokens"/>,
/// mirroring official <c>TKCode.Arc/SpecialInputs/MoneyInput/MoneyInputToken.cs</c>.
/// </summary>
public sealed record MoneyInputPalette(
    bool IsDark,
    Color Foreground,
    Color TextSecondary,
    Color TextMuted,
    Color GhostDigitColor,
    Color HighlightFill,
    Color Surface,
    Color SurfaceRaised,
    Color SurfaceMuted,
    Color Border,
    Color BorderStrong,
    Color Accent,
    Color AccentSubtle,
    Color Warning,
    Color Danger);

/// <summary>
/// Official 1:1 geometry, spring, and OKLCH color tokens for <see cref="MoneyInput"/>
/// (ported from <c>TKCode.Arc/SpecialInputs/MoneyInput/MoneyInputToken.cs</c> and <c>money-input.module.css</c>).
/// </summary>
public static class MoneyInputTokens
{
    /// <summary>Shell height: <c>var(--money-input-height, 76px)</c>.</summary>
    public const double ShellHeight = 76.0;

    /// <summary>Shell left padding (18px).</summary>
    public const double ShellPaddingLeft = 18.0;

    /// <summary>Shell right padding (8px).</summary>
    public const double ShellPaddingRight = 8.0;

    /// <summary>Gap between amount stage and currency switch (8px).</summary>
    public const double ShellGap = 8.0;

    /// <summary>Amount font size: <c>var(--text-3xl)</c> (36px).</summary>
    public const double AmountFontSize = 36.0;

    /// <summary>Amount line box: 36px on a 1.2 line (43.2px).</summary>
    public const double AmountLineHeight = 36.0 * 1.2;

    /// <summary>Amount tracking: <c>var(--tracking-display)</c> (-0.03em at 36px = -1.08px).</summary>
    public const double AmountLetterSpacing = -0.03 * 36.0;

    /// <summary>Currency switch pill height (36px).</summary>
    public const double CurrencyButtonHeight = 36.0;

    /// <summary>Currency switch left padding (12px).</summary>
    public const double CurrencyButtonPaddingLeft = 12.0;

    /// <summary>Currency switch right padding (8px).</summary>
    public const double CurrencyButtonPaddingRight = 8.0;

    /// <summary>Currency switch code-to-chevron gap (4px).</summary>
    public const double CurrencyButtonGap = 4.0;

    /// <summary>Currency switch chevron size (16px).</summary>
    public const double ChevronSize = 16.0;

    /// <summary>Static single-currency code horizontal padding (10px).</summary>
    public const double StaticCodePaddingX = 10.0;

    /// <summary>Currency menu popover width (256px).</summary>
    public const double MenuWidth = 256.0;

    /// <summary>Currency menu padding (6px).</summary>
    public const double MenuPadding = 6.0;

    /// <summary>Currency menu list max height before scrolling (288px).</summary>
    public const double MenuListMaxHeight = 288.0;

    /// <summary>Currency menu vertical offset below shell (8px).</summary>
    public const double MenuOffset = 8.0;

    /// <summary>Currency option row min height (36px).</summary>
    public const double OptionMinHeight = 36.0;

    /// <summary>Currency option corner radius (14px).</summary>
    public const double OptionRadius = 14.0;

    /// <summary>Currency option horizontal padding (10px).</summary>
    public const double OptionPaddingX = 10.0;

    /// <summary>Currency option internal gap (10px).</summary>
    public const double OptionGap = 10.0;

    /// <summary>Vertical spacing between option rows (2px).</summary>
    public const double OptionSpacing = 2.0;

    /// <summary>Centered symbol column width in currency menu rows (22px).</summary>
    public const double OptionSymbolWidth = 22.0;

    /// <summary>Selected check glyph size in currency menu rows (16px).</summary>
    public const double CheckSize = 16.0;

    /// <summary>Quick-add chip height (30px).</summary>
    public const double ChipHeight = 30.0;

    /// <summary>Quick-add chip horizontal padding (12px).</summary>
    public const double ChipPaddingX = 12.0;

    /// <summary>Spacing between quick-add chips (6px).</summary>
    public const double ChipSpacing = 6.0;

    /// <summary>Opacity of quick-add chips when the amount is at <see cref="MoneyInput.Maximum"/> (0.45).</summary>
    public const double ChipMutedOpacity = 0.45;

    /// <summary>Toolbar top padding (12px).</summary>
    public const double ToolbarPaddingTop = 12.0;

    /// <summary>Toolbar row gap when wrapped (8px).</summary>
    public const double ToolbarRowGap = 8.0;

    /// <summary>Toolbar column gap between chips and range hint (12px).</summary>
    public const double ToolbarColumnGap = 12.0;

    /// <summary>Limit refusal range flash duration (1400ms).</summary>
    public const int FlashDurationMs = 1400;

    /// <summary>Refusal kick initial velocity (px/s), multiplied by direction (+1 max, -1 min).</summary>
    public const double KickVelocity = 160.0;

    /// <summary>Symbol swap enter rise in em (0.4em).</summary>
    public const double SymbolEnterRiseEm = 0.4;

    /// <summary>Symbol swap exit lift in em (-0.3em).</summary>
    public const double SymbolExitRiseEm = -0.3;

    /// <summary>Refusal kick physical spring: <c>KICK = physical(0.42, 0.3)</c>.</summary>
    public static readonly SpringSpec KickSpring = SpringSpec.FromVisual(0.42, 0.3);

    /// <summary>Currency menu highlight &amp; chevron glide spring: <c>GLIDE = physical(0.28, 0.08)</c>.</summary>
    public static readonly SpringSpec GlideSpring = SpringSpec.FromVisual(0.28, 0.08);

    /// <summary>Symbol swap spring: <c>Snappy = physical(0.26, 0.12)</c>.</summary>
    public static readonly SpringSpec SnappySpring = SpringSpec.FromVisual(0.26, 0.12);

    /// <summary>Resolves the OKLCH palette for the given <see cref="ArcDesignTokens"/> (Light or Dark).</summary>
    public static MoneyInputPalette ResolvePalette(ArcDesignTokens tokens)
    {
        bool isDark = tokens.IsDark;
        Color ghost = Oklch.WithAlpha(tokens.TextMuted, 0.55);
        Color highlight = Oklch.WithAlpha(tokens.Foreground, 0.065);
        return new MoneyInputPalette(
            IsDark: isDark,
            Foreground: tokens.Foreground,
            TextSecondary: tokens.TextSecondary,
            TextMuted: tokens.TextMuted,
            GhostDigitColor: ghost,
            HighlightFill: highlight,
            Surface: tokens.Surface,
            SurfaceRaised: tokens.SurfaceRaised,
            SurfaceMuted: tokens.SurfaceMuted,
            Border: tokens.Border,
            BorderStrong: tokens.BorderStrong,
            Accent: tokens.Accent,
            AccentSubtle: tokens.AccentSubtle,
            Warning: tokens.Warning,
            Danger: tokens.Danger);
    }
}
