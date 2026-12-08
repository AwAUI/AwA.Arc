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
        => s_cache.GetOrAdd(name, _ =>
        {
            var doc = SvgDocument.Parse(
                "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
                "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
                "<path d=\"" + pathData + "\"/></svg>");
            s_paths[doc] = pathData;
            return doc;
        });

    /// <summary>Returns the raw 24x24 SVG path <c>d</c> string for a built-in <see cref="ArcIcons"/> document, or null.</summary>
    public static string? GetPathData(SvgDocument? doc)
        => doc is not null && s_paths.TryGetValue(doc, out var path) ? path : null;
}
