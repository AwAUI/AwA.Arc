using System;
using System.Globalization;
using AwAUI;

namespace AwA.Arc;

/// <summary>Row density mode for <see cref="TreeTable"/> matching TKCode.Arc's Regular and Compact tokens.</summary>
public enum TreeTableDensity
{
    Regular,
    Compact,
}

/// <summary>Tri-state checkbox state for <see cref="TreeTable"/> rows and select-all header.</summary>
public enum TreeTableCheckState
{
    Unchecked,
    Indeterminate,
    Checked,
}

/// <summary>Async lazy-loading lifecycle state for expandable tree nodes in <see cref="TreeTable"/> and <see cref="TreeView"/>.</summary>
public enum TreeNodeLoadState
{
    Idle = 0,
    Loading,
    Loaded,
    Error,
}

/// <summary>Subtree roll-up aggregate function applied to a <see cref="TreeTableColumn"/>.</summary>
public enum TreeTableAggregateKind
{
    None = 0,
    Sum,
    Avg,
    Min,
    Max,
    Count,
    Custom,
}

/// <summary>
/// Resolved geometry and OKLCH palette snapshot for one <see cref="TreeTable"/> render.
/// Mirrors <c>TKCode.Arc/Tables/TreeTable/TreeTableToken.cs</c> and <c>TreeTablePalette.cs</c>.
/// </summary>
public sealed class TreeTablePalette
{
    public bool IsDark { get; init; }
    public TreeTableDensity Density { get; init; }

    public double RowHeight { get; init; }
    public double HeaderHeight { get; init; }
    public double IndentWidth { get; init; }
    public double ChevronExtent { get; init; }
    public double CheckColumnWidth { get; init; }
    public double TreeCellMargin { get; init; }
    public double CellInlinePadding { get; init; }
    public double TableCornerRadius { get; init; }

    public Color StripeBackground { get; init; }
    public Color StripeHoverBackground { get; init; }
    public Color RowHoverBackground { get; init; }
    public Color SelectedBackground { get; init; }
    public Color HeaderBackground { get; init; }
    public Color GuideColor { get; init; }
    public Color GuideActiveColor { get; init; }
    public Color DividerColor { get; init; }

    public string StripeBgCss { get; init; } = "";
    public string StripeHoverBgCss { get; init; } = "";
    public string RowHoverBgCss { get; init; } = "";
    public string SelectedBgCss { get; init; } = "";
    public string HeaderBgCss { get; init; } = "";
    public string GuideColorCss { get; init; } = "";
    public string GuideActiveColorCss { get; init; } = "";
    public string DividerColorCss { get; init; } = "";
}

/// <summary>
/// Official TKCode.Arc <c>TreeTableToken</c> geometry constants and cached OKLCH palette resolver.
/// </summary>
public static class TreeTableTokens
{
    // Regular density (TKCode.Arc TreeTableToken.CalculateTokenValues)
    public const double RegularRowHeight = 44.0;
    public const double RegularHeaderHeight = 40.0;
    public const double RegularIndentWidth = 20.0;
    public const double RegularChevronExtent = 24.0;
    public const double RegularCheckColumnWidth = 44.0;
    public const double RegularTreeCellMargin = 10.0;
    public const double RegularCellInlinePadding = 12.0;
    public const double RegularTableCornerRadius = 26.0;

    // Compact density (TKCode.Arc TreeTableToken.ApplyCompact)
    public const double CompactRowHeight = 32.0;
    public const double CompactHeaderHeight = 32.0;
    public const double CompactIndentWidth = 16.0;
    public const double CompactChevronExtent = 20.0;
    public const double CompactCheckColumnWidth = 36.0;
    public const double CompactTreeCellMargin = 8.0;
    public const double CompactCellInlinePadding = 10.0;
    public const double CompactTableCornerRadius = 16.0;

    // Virtualization defaults (TKCode.Arc TreeTableRowsHost c5af74c8)
    public const int DefaultOverscan = 4;
    public const int DefaultVirtualizationThreshold = 40;
    public const double DefaultViewportHeight = 440.0;

    // Single-slot per-density cache keyed by ArcDesignTokens reference (ArcDesignTokens is memoized by ArcThemeManager).
    private static ArcDesignTokens? s_cachedRegularTokens;
    private static TreeTablePalette? s_cachedRegularPalette;
    private static ArcDesignTokens? s_cachedCompactTokens;
    private static TreeTablePalette? s_cachedCompactPalette;

    /// <summary>Resolves (with O(1) reference caching) the OKLCH palette and geometry for <paramref name="tokens"/> and <paramref name="density"/>.</summary>
    public static TreeTablePalette ResolvePalette(ArcDesignTokens tokens, TreeTableDensity density)
    {
        ArgumentNullException.ThrowIfNull(tokens);

        if (density == TreeTableDensity.Compact)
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

    private static TreeTablePalette ComputePalette(ArcDesignTokens tokens, TreeTableDensity density)
    {
        bool isDark = tokens.IsDark;
        bool compact = density == TreeTableDensity.Compact;

        // 1:1 TKCode.Arc TreeTableToken.cs OKLab mixes:
        // StripeBackground = Oklch.MixOklab(n.Surface, n.Foreground, 0.02);
        // StripeHoverBackground = Oklch.MixOklab(n.SurfaceMuted, n.Foreground, 0.03);
        Color stripeBg = Oklch.MixOklab(tokens.Surface, tokens.Foreground, 0.02);
        Color stripeHoverBg = Oklch.MixOklab(tokens.SurfaceMuted, tokens.Foreground, 0.03);
        Color rowHoverBg = Oklch.MixOklab(tokens.Surface, tokens.Foreground, isDark ? 0.045 : 0.035);
        Color selectedBg = Oklch.MixOklab(tokens.Surface, tokens.Accent, isDark ? 0.16 : 0.10);
        Color headerBg = Oklch.MixOklab(tokens.Surface, tokens.SurfaceMuted, 0.65);
        Color guideColor = Oklch.WithAlpha(tokens.Foreground, isDark ? 0.13 : 0.10);
        Color guideActiveColor = Oklch.WithAlpha(tokens.Accent, isDark ? 0.72 : 0.65);
        Color dividerColor = tokens.BorderSubtle;

        return new TreeTablePalette
        {
            IsDark = isDark,
            Density = density,
            RowHeight = compact ? CompactRowHeight : RegularRowHeight,
            HeaderHeight = compact ? CompactHeaderHeight : RegularHeaderHeight,
            IndentWidth = compact ? CompactIndentWidth : RegularIndentWidth,
            ChevronExtent = compact ? CompactChevronExtent : RegularChevronExtent,
            CheckColumnWidth = compact ? CompactCheckColumnWidth : RegularCheckColumnWidth,
            TreeCellMargin = compact ? CompactTreeCellMargin : RegularTreeCellMargin,
            CellInlinePadding = compact ? CompactCellInlinePadding : RegularCellInlinePadding,
            TableCornerRadius = compact ? CompactTableCornerRadius : RegularTableCornerRadius,
            StripeBackground = stripeBg,
            StripeHoverBackground = stripeHoverBg,
            RowHoverBackground = rowHoverBg,
            SelectedBackground = selectedBg,
            HeaderBackground = headerBg,
            GuideColor = guideColor,
            GuideActiveColor = guideActiveColor,
            DividerColor = dividerColor,
            StripeBgCss = Oklch.ToCssHex(stripeBg),
            StripeHoverBgCss = Oklch.ToCssHex(stripeHoverBg),
            RowHoverBgCss = Oklch.ToCssHex(rowHoverBg),
            SelectedBgCss = Oklch.ToCssHex(selectedBg),
            HeaderBgCss = Oklch.ToCssHex(headerBg),
            GuideColorCss = FormatCssRgba(guideColor),
            GuideActiveColorCss = FormatCssRgba(guideActiveColor),
            DividerColorCss = Oklch.ToCssHex(dividerColor),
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
