using System;
using System.Globalization;
using System.Threading;
using AwAUI.Svg;
using AwAUI.Tailwind;
using AwAUI.UI;

namespace AwA.Arc.Mobile;

/// <summary>Registers the <c>AwA.Arc.Mobile</c> Tailwind stylesheet.</summary>
public static class ArcMobileControls
{
    public static void Register() => ArcMobileTailwind.Register();
}

/// <summary>Shared touch-ergonomics, class merging, attribute, and SVG glyph helpers for <c>AwA.Arc.Mobile</c>.</summary>
public static class MobileParts
{
    /// <summary>Minimum touch target extent in device-independent pixels (Apple HIG / WCAG 2.2 AAA).</summary>
    public const double MinTouchTarget = 44;

    private static long s_idCounter;

    public static bool IsReducedMotion => ArcThemeManager.MotionLevel != ArcMotionLevel.Full;

    public static string NextId(string prefix)
        => prefix + "-" + Interlocked.Increment(ref s_idCounter).ToString(CultureInfo.InvariantCulture);

    public static string Cn(string? a, string? b = null, string? c = null, string? d = null)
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

    public static T Style<T>(T node, string slot, string? defaults, string? userClass, AttributeDictionary? rest)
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

    public static T TouchTarget<T>(T node)
        where T : ElementNode
    {
        node.Attributes["data-touch-target"] = "44";
        return node;
    }

    public static AwAUI.UI.Svg Glyph(SvgDocument doc, string? className = "size-5 shrink-0 pointer-events-none")
    {
        var svg = new AwAUI.UI.Svg(doc) { Class = className ?? "" };
        svg.Attributes["aria-hidden"] = "true";
        return svg;
    }
}
