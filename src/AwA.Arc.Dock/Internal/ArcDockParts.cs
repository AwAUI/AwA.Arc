using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.Threading;
using AwAUI.Svg;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc.Dock;

/// <summary>Registers the bundled <c>AwA.Arc.Dock</c> Tailwind stylesheet.</summary>
public static class ArcDockControls
{
    public static void Register() => ArcDockTailwind.Register();
}

internal static class ArcDockParts
{
    private static long s_idCounter;
    private static readonly ConcurrentDictionary<string, SvgDocument> s_glyphCache = new(StringComparer.Ordinal);

    internal static string NextId(string prefix)
        => prefix + "-" + Interlocked.Increment(ref s_idCounter).ToString(CultureInfo.InvariantCulture);

    internal static string Cn(string? a, string? b = null, string? c = null, string? d = null)
    {
        bool ha = !string.IsNullOrEmpty(a);
        bool hb = !string.IsNullOrEmpty(b);
        bool hc = !string.IsNullOrEmpty(c);
        bool hd = !string.IsNullOrEmpty(d);
        int count = (ha ? 1 : 0) + (hb ? 1 : 0) + (hc ? 1 : 0) + (hd ? 1 : 0);
        if (count == 0) return "";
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
        var svg = new AwAUI.UI.Svg(doc) { Class = className ?? "" };
        svg.Attributes["aria-hidden"] = "true";
        return svg;
    }

    internal static UIButton ActionButton(
        SvgDocument icon,
        string label,
        Action<PointerEvent> onClick,
        string slot,
        string? extraClass = null)
    {
        var btn = new UIButton
        {
            Class = Cn(
                "inline-flex size-6 shrink-0 items-center justify-center rounded-control border-0 bg-transparent p-0 text-muted hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                extraClass),
            OnPointerDown = e => e.StopPropagation(),
            OnClick = e =>
            {
                e.StopPropagation();
                onClick(e);
            },
            Children = [Glyph(icon, "size-3.5 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = label;
        btn.Attributes["title"] = label;
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    internal static SvgDocument PinOffGlyph => GetGlyph(
        "pin-off",
        "M12 17v5 M15 9.34V7a1 1 0 0 1 1-1 2 2 0 0 0 0-4H7.89 M2 2l20 20 M9 9v1.76a2 2 0 0 1-1.11 1.79l-1.78.9A2 2 0 0 0 5 15.24V16a1 1 0 0 0 1 1h11");

    internal static SvgDocument DockCenterGlyph => GetGlyph(
        "dock-center",
        "M4 4h16v16H4z M8 8h8v8H8z");

    internal static SvgDocument DockLeftGlyph => GetGlyph(
        "dock-left",
        "M4 4h16v16H4z M4 4h7v16H4z");

    internal static SvgDocument DockRightGlyph => GetGlyph(
        "dock-right",
        "M4 4h16v16H4z M13 4h7v16h-7z");

    internal static SvgDocument DockTopGlyph => GetGlyph(
        "dock-top",
        "M4 4h16v16H4z M4 4h16v7H4z");

    internal static SvgDocument DockBottomGlyph => GetGlyph(
        "dock-bottom",
        "M4 4h16v16H4z M4 13h16v7H4z");

    internal static SvgDocument RedockGlyph => GetGlyph(
        "redock",
        "M4 4h16v16H4z M9 15l6-6 M15 15V9H9");

    private static SvgDocument GetGlyph(string key, string pathData)
        => s_glyphCache.GetOrAdd(key, static (_, d) => SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
            "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
            "<path d=\"" + d + "\"/></svg>"), pathData);
}
