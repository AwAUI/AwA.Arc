using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading;
using AwAUI.Svg;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc;

/// <summary>Module hook so <see cref="ArcTheme.Register"/> registers the generated Tailwind stylesheet.</summary>
public static class ArcControls
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Initialize()
    {
        ArcThemeManager.AddStyleRegistrar(RegisterPrimitives);
    }

    /// <summary>Registers only the AwA.Arc.Primitives Tailwind stylesheet, without replaying theme style registrars. Dependent packages call this before their own stylesheets so base utilities always enter the cascade first (AwAUI/AwA.Arc#14).</summary>
    public static void RegisterPrimitives() => TailwindStyles.Register();

    /// <summary>Registers the bundled AwA.Arc.Primitives Tailwind stylesheet and any loaded AwA.Arc.* stylesheets.</summary>
    public static void Register()
    {
        TailwindStyles.Register();
        ArcThemeManager.RegisterStyles();
    }
}

/// <summary>Shared styling, attribute, and SVG glyph helpers used across AwA.Arc components.</summary>
internal static class ArcParts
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
        string? existing = node.Class.Text;
        node.Class = Cn(defaults, existing, userClass);
        return node;
    }

    internal static AttributeDictionary AttributesFor(string slot, string? defaults, string? userClass, AttributeDictionary? rest)
    {
        var attrs = rest is { Count: > 0 } ? new AttributeDictionary(rest) : new AttributeDictionary();
        string? existing = rest is { Count: > 0 } ? Convert.ToString(attrs["class"], CultureInfo.InvariantCulture) : null;
        string merged = Cn(defaults, existing, userClass);
        attrs["class"] = merged.Length == 0 ? null : merged;
        attrs["data-slot"] = slot;
        return attrs;
    }

    internal static AwAUI.UI.Svg Glyph(SvgDocument doc, string? className = "size-4 shrink-0 pointer-events-none")
    {
        var svg = new AwAUI.UI.Svg(doc) { Class = className ?? "" };
        svg.Attributes["aria-hidden"] = "true";
        return svg;
    }

    internal static string SizeHeightClass(ControlSize size) => size switch
    {
        ControlSize.Small => "min-h-[var(--arc-control-sm)] px-3 text-[13px]",
        ControlSize.Large => "min-h-[var(--arc-control-lg)] px-5 text-[15px]",
        _ => "min-h-[var(--arc-control-md)] px-4 text-sm",
    };

    internal static string SizeInputHeightClass(ControlSize size) => size switch
    {
        ControlSize.Small => "h-[var(--arc-control-sm)] px-3 text-[13px]",
        ControlSize.Large => "h-[var(--arc-control-lg)] px-4 text-[15px]",
        _ => "h-[var(--arc-control-md)] px-3.5 text-sm",
    };

    internal static UIButton IconButton(SvgDocument icon, string ariaLabel, Action<PointerEvent> onClick, string? extraClass = null, bool disabled = false)
    {
        var btn = new UIButton
        {
            Disabled = disabled,
            Class = TailwindMerge.Cn(
                "inline-flex size-8 items-center justify-center rounded-control text-secondary hover:bg-surface-muted hover:text-foreground transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-40 cursor-pointer",
                extraClass),
            OnClick = onClick,
            Children = [Glyph(icon, "size-4 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = ariaLabel;
        return btn;
    }
}
