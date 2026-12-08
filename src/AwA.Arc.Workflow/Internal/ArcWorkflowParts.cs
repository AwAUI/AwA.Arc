using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.Threading;
using AwAUI;
using AwAUI.Svg;
using AwAUI.Tailwind;
using AwAUI.UI;

namespace AwA.Arc.Workflow;

/// <summary>Registers the bundled <c>AwA.Arc.Workflow</c> Tailwind stylesheet.</summary>
public static class ArcWorkflowControls
{
    public static void Register() => ArcWorkflowTailwind.Register();
}

internal static class WorkflowParts
{
    private static long s_idCounter;
    private static readonly ConcurrentDictionary<uint, string> s_cssColorCache = new();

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

    internal static AwAUI.UI.Svg Glyph(SvgDocument doc, string? className = "size-4 shrink-0 pointer-events-none")
    {
        var svg = new AwAUI.UI.Svg(doc) { Class = className ?? "" };
        svg.Attributes["aria-hidden"] = "true";
        return svg;
    }

    internal static Color WithAlpha(Color c, float alpha)
        => new(c.R, c.G, c.B, Math.Clamp(alpha, 0f, 1f));

    internal static string CssColor(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        uint key = (r << 24) | (g << 16) | (b << 8) | a;
        if (s_cssColorCache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        string css = a == 255
            ? FormattableString.Invariant($"rgb({r},{g},{b})")
            : FormattableString.Invariant($"rgba({r},{g},{b},{c.A:0.###})");
        if (s_cssColorCache.Count > 256)
        {
            s_cssColorCache.Clear();
        }
        s_cssColorCache[key] = css;
        return css;
    }

    internal static Color StateColor(ArcDesignTokens tokens, WorkflowNodeState state)
        => state switch
        {
            WorkflowNodeState.Running => tokens.Accent,
            WorkflowNodeState.Succeeded => tokens.Success,
            WorkflowNodeState.Failed => tokens.Danger,
            WorkflowNodeState.Warning => tokens.Warning,
            WorkflowNodeState.Skipped => tokens.TextMuted,
            _ => tokens.BorderStrong,
        };

    internal static double Snap(double value, double gridSize)
        => gridSize > 0 && double.IsFinite(gridSize)
            ? Math.Round(value / gridSize) * gridSize
            : value;
}
