using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using AwAUI;
using StreamMark.AwAUI.Rendering;

namespace AwA.Arc;

/// <summary>
/// Resolves a <see cref="MarkdownStyle"/> from <see cref="ArcDesignTokens"/> so Markdown typography, colors,
/// borders, code surfaces, and radii follow Arc's active light/dark appearance, accent, and density reactively.
/// Results are cached per <see cref="ArcDesignTokens"/> instance so repeated <c>Build()</c> passes return the
/// exact same <see cref="MarkdownStyle"/> reference and preserve <c>StreamMark</c> block layout caches.
/// </summary>
public static class MarkdownArcStyle
{
    private static readonly IReadOnlyList<string> s_defaultSans =
        ["Inter", "-apple-system", "SF Pro Text", "Segoe UI", "PingFang SC", "Microsoft YaHei", "sans-serif"];
    private static readonly IReadOnlyList<string> s_defaultMono =
        ["JetBrains Mono", "SF Mono", "Menlo", "Cascadia Code", "Consolas", "monospace"];

    private static readonly ConditionalWeakTable<ArcDesignTokens, ConcurrentDictionary<StyleKey, MarkdownStyle>> s_cache = new();

    private readonly record struct StyleKey(
        double FontSize,
        double ResolvedLineHeight,
        double BlockSpacing,
        Color Foreground,
        IReadOnlyList<string> FontFamilies,
        IReadOnlyList<string> MonospaceFontFamilies);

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
        var sans = fontFamilies ?? s_defaultSans;
        var mono = monospaceFontFamilies ?? s_defaultMono;

        var table = s_cache.GetOrCreateValue(tokens);
        var key = new StyleKey(fontSize, resolvedLineHeight, blockSpacing, fg, sans, mono);
        if (table.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var radius = (float)Math.Clamp(tokens.RadiusControl * 0.5, 0, 12);
        var created = new MarkdownStyle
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
            FontFamilies = sans,
            MonospaceFontFamilies = mono,
            FontSize = fontSize,
            LineHeight = resolvedLineHeight,
            BlockSpacing = blockSpacing,
            CornerRadius = radius,
        };

        if (table.Count < 32)
        {
            table.TryAdd(key, created);
        }
        return created;
    }
}
