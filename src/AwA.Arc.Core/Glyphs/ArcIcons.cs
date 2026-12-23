using System.Collections.Concurrent;
using AwAUI.Svg;

namespace AwA.Arc;

/// <summary>
/// Lucide glyphs used inside Arc controls (24x24 viewBox, 1.75 stroke width, currentColor).
/// Each <see cref="SvgDocument"/> is parsed once on first access and cached alongside its raw path data for P15/P16 morphing.
/// </summary>
public static partial class ArcIcons
{
    private static readonly ConcurrentDictionary<string, SvgDocument> s_cache = new();
    private static readonly ConcurrentDictionary<SvgDocument, string> s_paths = new();

    private static SvgDocument Get(string name, string pathData)
        => s_cache.TryGetValue(name, out var cached) ? cached : s_cache.GetOrAdd(name, static (_, pathData) =>
        {
            var doc = SvgDocument.Parse(
                "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
                "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
                "<path d=\"" + pathData + "\"/></svg>");
            s_paths[doc] = pathData;
            return doc;
        }, pathData);

    /// <summary>Lucide shopping-bag icon (24x24 viewBox, flat base suited for base-anchored catch squash physics).</summary>
    public static SvgDocument ShoppingBag => Get("shopping-bag", "M6 2 3 6v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2V6l-3-4Z M3 6h18 M16 10a4 4 0 0 1-8 0");

    /// <summary>Returns the raw 24x24 SVG path <c>d</c> string for a built-in <see cref="ArcIcons"/> document, or null.</summary>
    public static string? GetPathData(SvgDocument? doc)
        => doc is not null && s_paths.TryGetValue(doc, out var path) ? path : null;
}
