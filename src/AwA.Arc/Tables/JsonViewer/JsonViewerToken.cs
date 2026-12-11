using System;
using System.Globalization;
using AwAUI;

namespace AwA.Arc;

/// <summary>Row density mode for <see cref="JsonViewer"/> matching TKCode.Arc's Regular and Compact tokens.</summary>
public enum JsonViewerDensity
{
    Regular,
    Compact,
}

/// <summary>Type of a JSON value shown by <see cref="JsonViewer"/>.</summary>
public enum JsonViewerValueType
{
    Object,
    Array,
    String,
    Number,
    Boolean,
    Null,
}

/// <summary>What a <see cref="JsonViewer"/> copy action copies.</summary>
public enum JsonViewerCopyKind
{
    Value,
    Path,
}

/// <summary>
/// Resolved geometry and Light/Dark OKLCH syntax palette snapshot for one <see cref="JsonViewer"/> render.
/// Mirrors <c>TKCode.Arc/Tables/JsonViewer/JsonViewerToken.cs</c> and Arc's OKLCH syntax palette.
/// </summary>
public sealed class JsonViewerPalette
{
    public bool IsDark { get; init; }
    public JsonViewerDensity Density { get; init; }

    public double RowSlotHeight { get; init; }
    public double IndentWidth { get; init; }
    public double TreeFontSize { get; init; }
    public double SmallFontSize { get; init; }
    public double TreeMaxHeight { get; init; }
    public double ToolSize { get; init; }
    public double InsetToolSize { get; init; }
    public double PathCopySize { get; init; }

    public Color KeyColor { get; init; }
    public Color IndexColor { get; init; }
    public Color StringColor { get; init; }
    public Color NumberColor { get; init; }
    public Color BooleanColor { get; init; }
    public Color NullColor { get; init; }
    public Color PunctuationColor { get; init; }
    public Color RowHoverFill { get; init; }
    public Color ActiveRowFill { get; init; }
    public Color MarkFill { get; init; }
    public Color MarkCurrentFill { get; init; }
    public Color GuideColor { get; init; }
    public Color GuideActiveColor { get; init; }
    public Color ActionPressedFill { get; init; }

    public string KeyColorCss { get; init; } = "";
    public string IndexColorCss { get; init; } = "";
    public string StringColorCss { get; init; } = "";
    public string NumberColorCss { get; init; } = "";
    public string BooleanColorCss { get; init; } = "";
    public string NullColorCss { get; init; } = "";
    public string PunctuationColorCss { get; init; } = "";
    public string RowHoverFillCss { get; init; } = "";
    public string ActiveRowFillCss { get; init; } = "";
    public string MarkFillCss { get; init; } = "";
    public string MarkCurrentFillCss { get; init; } = "";
    public string GuideColorCss { get; init; } = "";
    public string GuideActiveColorCss { get; init; } = "";
    public string ActionPressedFillCss { get; init; } = "";
}

/// <summary>
/// Official TKCode.Arc <c>JsonViewerToken</c> geometry constants and O(1) reference-cached OKLCH syntax palette resolver.
/// </summary>
public static class JsonViewerTokens
{
    // Regular density (TKCode.Arc JsonViewerToken.CalculateTokenValues)
    public const double RegularRowSlotHeight = 30.0;
    public const double RegularIndentWidth = 16.0;
    public const double RegularTreeFontSize = 13.0;
    public const double RegularSmallFontSize = 12.0;
    public const double RegularToolSize = 34.0;
    public const double RegularInsetToolSize = 26.0;
    public const double RegularPathCopySize = 30.0;

    // Compact density (TKCode.Arc JsonViewerToken.ApplyCompact)
    public const double CompactRowSlotHeight = 24.0;
    public const double CompactIndentWidth = 12.0;
    public const double CompactTreeFontSize = 12.0;
    public const double CompactSmallFontSize = 11.0;
    public const double CompactToolSize = 28.0;
    public const double CompactInsetToolSize = 22.0;
    public const double CompactPathCopySize = 24.0;

    // Layout & virtualization defaults
    public const double DefaultMaxTreeHeight = 420.0;
    public const int DefaultOverscan = 5;
    public const int DefaultVirtualizationThreshold = 40;
    public const int CopyResetMilliseconds = 1400;

    // Single-slot per-density cache keyed by ArcDesignTokens reference (ArcDesignTokens is memoized by ArcThemeManager).
    private static ArcDesignTokens? s_cachedRegularTokens;
    private static JsonViewerPalette? s_cachedRegularPalette;
    private static ArcDesignTokens? s_cachedCompactTokens;
    private static JsonViewerPalette? s_cachedCompactPalette;

    /// <summary>Resolves (with O(1) reference caching) the OKLCH syntax palette and geometry for <paramref name="tokens"/> and <paramref name="density"/>.</summary>
    public static JsonViewerPalette ResolvePalette(ArcDesignTokens tokens, JsonViewerDensity density)
    {
        ArgumentNullException.ThrowIfNull(tokens);

        if (density == JsonViewerDensity.Compact)
        {
            if (ReferenceEquals(s_cachedCompactTokens, tokens) && s_cachedCompactPalette is not null)
            {
                return s_cachedCompactPalette;
            }
            var computed = ComputePalette(tokens, density);
            s_cachedCompactTokens = tokens;
            s_cachedCompactPalette = computed;
            return computed;
        }
        else
        {
            if (ReferenceEquals(s_cachedRegularTokens, tokens) && s_cachedRegularPalette is not null)
            {
                return s_cachedRegularPalette;
            }
            var computed = ComputePalette(tokens, density);
            s_cachedRegularTokens = tokens;
            s_cachedRegularPalette = computed;
            return computed;
        }
    }

    private static JsonViewerPalette ComputePalette(ArcDesignTokens tokens, JsonViewerDensity density)
    {
        bool isDark = tokens.IsDark;
        bool compact = density == JsonViewerDensity.Compact;

        // Hand-tuned Arc OKLCH syntax palette (shared with CodeBlockSyntaxColors)
        Color keyColor = tokens.Foreground;
        Color indexColor = tokens.TextMuted;
        Color stringColor = isDark ? Oklch.ToColor(0.77, 0.15, 150) : Oklch.ToColor(0.46, 0.13, 150);
        Color numberColor = isDark ? Oklch.ToColor(0.80, 0.14, 75) : Oklch.ToColor(0.50, 0.14, 55);
        Color booleanColor = isDark ? Oklch.ToColor(0.78, 0.16, 285) : Oklch.ToColor(0.48, 0.15, 285);
        Color nullColor = tokens.TextMuted;
        Color punctuationColor = tokens.TextSecondary;

        // 1:1 TKCode.Arc JsonViewerToken.cs OKLab mixes:
        // RowHoverFill = Oklch.MixOklab(n.Surface, n.Foreground, 0.035);
        // MarkFill = Oklch.WithAlpha(n.Warning, 0.22);
        // MarkCurrentFill = Oklch.WithAlpha(n.Warning, 0.48);
        // ActionPressedFill = Oklch.WithAlpha(n.Foreground, 0.08);
        Color rowHoverFill = Oklch.MixOklab(tokens.Surface, tokens.Foreground, 0.035);
        Color activeRowFill = tokens.SurfaceMuted;
        Color markFill = Oklch.WithAlpha(tokens.Warning, 0.22);
        Color markCurrentFill = Oklch.WithAlpha(tokens.Warning, 0.48);
        Color guideColor = Oklch.WithAlpha(tokens.Foreground, isDark ? 0.13 : 0.10);
        Color guideActiveColor = Oklch.WithAlpha(tokens.Accent, isDark ? 0.72 : 0.65);
        Color actionPressedFill = Oklch.WithAlpha(tokens.Foreground, 0.08);

        return new JsonViewerPalette
        {
            IsDark = isDark,
            Density = density,
            RowSlotHeight = compact ? CompactRowSlotHeight : RegularRowSlotHeight,
            IndentWidth = compact ? CompactIndentWidth : RegularIndentWidth,
            TreeFontSize = compact ? CompactTreeFontSize : RegularTreeFontSize,
            SmallFontSize = compact ? CompactSmallFontSize : RegularSmallFontSize,
            TreeMaxHeight = DefaultMaxTreeHeight,
            ToolSize = compact ? CompactToolSize : RegularToolSize,
            InsetToolSize = compact ? CompactInsetToolSize : RegularInsetToolSize,
            PathCopySize = compact ? CompactPathCopySize : RegularPathCopySize,
            KeyColor = keyColor,
            IndexColor = indexColor,
            StringColor = stringColor,
            NumberColor = numberColor,
            BooleanColor = booleanColor,
            NullColor = nullColor,
            PunctuationColor = punctuationColor,
            RowHoverFill = rowHoverFill,
            ActiveRowFill = activeRowFill,
            MarkFill = markFill,
            MarkCurrentFill = markCurrentFill,
            GuideColor = guideColor,
            GuideActiveColor = guideActiveColor,
            ActionPressedFill = actionPressedFill,
            KeyColorCss = Oklch.ToCssHex(keyColor),
            IndexColorCss = Oklch.ToCssHex(indexColor),
            StringColorCss = Oklch.ToCssHex(stringColor),
            NumberColorCss = Oklch.ToCssHex(numberColor),
            BooleanColorCss = Oklch.ToCssHex(booleanColor),
            NullColorCss = Oklch.ToCssHex(nullColor),
            PunctuationColorCss = Oklch.ToCssHex(punctuationColor),
            RowHoverFillCss = Oklch.ToCssHex(rowHoverFill),
            ActiveRowFillCss = Oklch.ToCssHex(activeRowFill),
            MarkFillCss = FormatCssRgba(markFill),
            MarkCurrentFillCss = FormatCssRgba(markCurrentFill),
            GuideColorCss = FormatCssRgba(guideColor),
            GuideActiveColorCss = FormatCssRgba(guideActiveColor),
            ActionPressedFillCss = FormatCssRgba(actionPressedFill),
        };
    }

    private static string FormatCssRgba(Color c)
    {
        int r = Math.Clamp((int)Math.Round(c.R * 255.0), 0, 255);
        int g = Math.Clamp((int)Math.Round(c.G * 255.0), 0, 255);
        int b = Math.Clamp((int)Math.Round(c.B * 255.0), 0, 255);
        return string.Format(CultureInfo.InvariantCulture, "rgba({0},{1},{2},{3:0.###})", r, g, b, c.A);
    }
}
