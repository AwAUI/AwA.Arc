using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.Threading;
using AwAUI.Svg;
using AwAUI.Tailwind;
using AwAUI.UI;

namespace AwA.Arc.Spreadsheet;

/// <summary>Registers the bundled <c>AwA.Arc.Spreadsheet</c> Tailwind stylesheet.</summary>
public static class ArcSpreadsheetControls
{
    public static void Register() => ArcSpreadsheetTailwind.Register();
}

internal static class ArcSpreadsheetIcons
{
    private static readonly ConcurrentDictionary<string, SvgDocument> s_cache = new(StringComparer.Ordinal);

    private static SvgDocument Get(string name, string pathData)
        => s_cache.GetOrAdd(name, _ => SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
            "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
            pathData + "</svg>"));

    public static SvgDocument AlignLeft => Get("align-left", "<path d=\"M21 6H3M15 12H3M17 18H3\"/>");
    public static SvgDocument AlignCenter => Get("align-center", "<path d=\"M21 6H3M17 12H7M19 18H5\"/>");
    public static SvgDocument AlignRight => Get("align-right", "<path d=\"M21 6H3M21 12H9M21 18H7\"/>");
    public static SvgDocument Scissors => Get("scissors", "<circle cx=\"6\" cy=\"6\" r=\"3\"/><path d=\"M8.12 8.12 12 12\"/><path d=\"M20 4 8.12 15.88\"/><circle cx=\"6\" cy=\"18\" r=\"3\"/><path d=\"M14.8 14.8 20 20\"/>");
    public static SvgDocument MergeCells => Get("merge-cells", "<rect x=\"3\" y=\"4\" width=\"18\" height=\"16\" rx=\"2\"/><path d=\"M3 10h18M9 10v10M15 10v10M9 15h6M10 13l-2 2 2 2M14 13l2 2-2 2\"/>");
    public static SvgDocument FreezePane => Get("freeze-pane", "<rect x=\"3\" y=\"4\" width=\"18\" height=\"16\" rx=\"2\"/><path d=\"M3 10h18M9 4v16\"/><path d=\"M15 13v4M13 15h4\"/>");
}

internal static class ArcSpreadsheetParts
{
    private static long s_idCounter;

    internal static string NextId(string prefix)
        => prefix + "-" + Interlocked.Increment(ref s_idCounter).ToString(CultureInfo.InvariantCulture);

    internal static string Cn(string? a, string? b = null, string? c = null, string? d = null)
    {
        bool ha = !string.IsNullOrEmpty(a);
        bool hb = !string.IsNullOrEmpty(b);
        bool hc = !string.IsNullOrEmpty(c);
        bool hd = !string.IsNullOrEmpty(d);
        int count = (ha ? 1 : 0) + (hb ? 1 : 0) + (hc ? 1 : 0) + (hd ? 1 : 0);
        if (count == 0) return string.Empty;
        if (count == 1) return ha ? a! : hb ? b! : hc ? c! : d!;
        if (count == 2)
        {
            string first = ha ? a! : hb ? b! : c!;
            string second = hd ? d! : hc ? c! : b!;
            return TailwindMerge.Cn(first, second);
        }
        return TailwindMerge.Cn(a, b, c, d);
    }

    internal static T Style<T>(T node, string slot, string? defaults, string? userClass, AttributeDictionary? rest)
        where T : ElementNode
    {
        node.Attributes["data-slot"] = slot;
        if (rest is { Count: > 0 })
        {
            node.MergeAttributes(rest);
        }
        node.Class = Cn(defaults, node.Class.Text, userClass);
        return node;
    }

    internal static AwAUI.UI.Svg Glyph(SvgDocument doc, string? className = "size-3.5 shrink-0 pointer-events-none")
    {
        var svg = new AwAUI.UI.Svg(doc) { Class = className ?? string.Empty };
        svg.Attributes["aria-hidden"] = "true";
        return svg;
    }
}
