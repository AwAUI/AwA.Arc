using AwAUI;
using StreamMark.AwAUI.Rendering;

namespace AwA.Arc;

/// <summary>
/// Resolves a <see cref="MarkdownStyle"/> from <see cref="ArcDesignTokens"/> so Markdown typography, colors,
/// borders, code surfaces, and radii follow Arc's active light/dark appearance, accent, and density reactively.
/// </summary>
public static class MarkdownArcStyle
{
    private static readonly IReadOnlyList<string> s_defaultSans =
        ["Inter", "-apple-system", "SF Pro Text", "Segoe UI", "PingFang SC", "Microsoft YaHei", "sans-serif"];
    private static readonly IReadOnlyList<string> s_defaultMono =
        ["JetBrains Mono", "SF Mono", "Menlo", "Cascadia Code", "Consolas", "monospace"];

    public static MarkdownStyle FromTokens(
        ArcDesignTokens tokens,
        double fontSize = 14,
        double lineHeight = double.NaN,
        double leading = 1.6,
        double blockSpacing = 12,
        IReadOnlyList<string>? fontFamilies = null,
        IReadOnlyList<string>? monospaceFontFamilies = null,
        Color? foregroundOverride = null)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        var resolvedLineHeight = double.IsNaN(lineHeight) ? Math.Round(fontSize * leading) : lineHeight;
        var fg = foregroundOverride ?? tokens.Foreground;
        var radius = (float)Math.Clamp(tokens.RadiusControl * 0.5, 0, 12);

        return new MarkdownStyle
        {
            IsDark = tokens.IsDark,
            ForegroundColor = fg,
            SecondaryForegroundColor = tokens.TextSecondary,
            LinkForegroundColor = tokens.AccentStrong,
            SelectionBackgroundColor = tokens.AccentSubtle,
            CodeBackgroundColor = tokens.Surface,
            CodeBorderColor = tokens.Border,
            InlineCodeBackgroundColor = tokens.SurfaceMuted,
            InlineCodeForegroundColor = fg,
            ListMarkerForegroundColor = tokens.TextMuted,
            MarkBackgroundColor = tokens.WarningSubtle,
            SearchHighlightBackgroundColor = tokens.WarningSubtle,
            SearchCurrentBackgroundColor = tokens.Warning,
            QuoteBorderColor = tokens.BorderStrong,
            TableBorderColor = tokens.Border,
            TableHeaderBackgroundColor = tokens.SurfaceMuted,
            HoverBackgroundColor = tokens.SurfaceMuted,
            FontFamilies = fontFamilies ?? s_defaultSans,
            MonospaceFontFamilies = monospaceFontFamilies ?? s_defaultMono,
            FontSize = fontSize,
            LineHeight = resolvedLineHeight,
            BlockSpacing = blockSpacing,
            CornerRadius = radius,
        };
    }
}
