using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using AwAUI.Controls.Primitives;
using AwAUI.Svg;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Ribbon;

/// <summary>Registers the bundled <c>AwA.Arc.Ribbon</c> Tailwind stylesheet.</summary>
public static class ArcRibbonControls
{
    /// <summary>Registers the generated <c>AwA.Arc.Ribbon</c> stylesheet with AwAUI.</summary>
    public static void Register() => ArcRibbonTailwind.Register();
}

internal static class ArcRibbonParts
{
    private static long s_idCounter;

    internal const string PopupSurfaceClass =
        "z-50 rounded-panel border border-border bg-surface-raised p-1.5 text-foreground shadow-floating outline-none " +
        "arc-ribbon-flyout";

    internal const string MenuSurfaceClass =
        "z-50 flex min-w-[13rem] max-w-[18rem] flex-col gap-0.5 rounded-panel border border-border bg-surface-raised p-1 " +
        "text-xs text-foreground shadow-floating outline-none arc-ribbon-flyout";

    internal const string MenuItemBaseClass =
        "flex w-full min-h-[30px] items-center justify-start gap-2 rounded-control border-0 bg-transparent px-2.5 py-1.5 " +
        "text-left text-xs font-medium transition-colors outline-none select-none cursor-pointer " +
        "hover:bg-surface-muted focus-visible:bg-surface-muted disabled:pointer-events-none disabled:opacity-45";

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

    internal static string? FormatTooltipText(string? tooltip, string? label, string? shortcut, string? description)
    {
        string? head = !string.IsNullOrWhiteSpace(tooltip) ? tooltip : label;
        if (string.IsNullOrWhiteSpace(head) && string.IsNullOrWhiteSpace(description))
        {
            return null;
        }

        string title = head ?? "";
        if (!string.IsNullOrWhiteSpace(shortcut))
        {
            title = string.IsNullOrEmpty(title) ? shortcut : title + " (" + shortcut + ")";
        }

        if (!string.IsNullOrWhiteSpace(description))
        {
            return string.IsNullOrEmpty(title) ? description : title + " — " + description;
        }

        return title;
    }

    internal static Node WrapTooltip(Node trigger, string? tooltipText)
    {
        if (string.IsNullOrWhiteSpace(tooltipText))
        {
            return trigger;
        }

        return new Tooltip
        {
            Content = tooltipText,
            Side = Side.Bottom,
            SideOffset = 6f,
            DelayMs = 450,
            CloseDelayMs = 80,
            Children = [trigger],
        };
    }

    internal static bool ShouldShowKeyTip(string? keyTip, string? activePrefix)
    {
        if (string.IsNullOrWhiteSpace(keyTip))
        {
            return false;
        }
        if (string.IsNullOrEmpty(activePrefix))
        {
            return true;
        }
        return keyTip.Trim().StartsWith(activePrefix, StringComparison.OrdinalIgnoreCase);
    }

    internal static Node BuildKeyTipBadge(string keyTip, string? activePrefix = null)
    {
        string normalized = keyTip.Trim().ToUpperInvariant();
        bool hasPrefix = !string.IsNullOrEmpty(activePrefix);
        bool exact = hasPrefix && string.Equals(normalized, activePrefix, StringComparison.OrdinalIgnoreCase);
        bool partial = hasPrefix && !exact && normalized.StartsWith(activePrefix!, StringComparison.OrdinalIgnoreCase);

        var badge = new Span(normalized)
        {
            Class = Cn(
                "pointer-events-none absolute -top-1.5 -right-1 z-20 inline-flex min-w-[16px] items-center justify-center rounded-[4px] border px-1 py-[1px] text-[9px] font-semibold leading-none tracking-tight shadow-resting",
                exact || partial
                    ? "border-accent bg-accent text-accent-foreground"
                    : "border-border bg-foreground text-background"),
        };
        badge.Attributes["aria-hidden"] = "true";
        badge.Attributes["data-slot"] = "arc-ribbon-keytip";
        badge.Attributes["data-keytip-value"] = normalized;
        if (hasPrefix)
        {
            badge.Attributes["data-keytip-match"] = exact ? "exact" : partial ? "prefix" : "none";
        }
        return badge;
    }

    internal static NodeList BuildMenuItemNodes(
        IReadOnlyList<RibbonMenuItem> items,
        Action<RibbonMenuItem> onSelect,
        bool parentDisabled = false)
    {
        var nodes = new NodeList(items.Count);
        for (int i = 0; i < items.Count; i++)
        {
            RibbonMenuItem item = items[i];
            if (item.IsSeparator)
            {
                var sep = new Div
                {
                    Key = string.IsNullOrEmpty(item.Id) ? "sep-" + i.ToString(CultureInfo.InvariantCulture) : item.Id,
                    Role = Role.Separator,
                    Class = "my-1 h-px bg-border-subtle",
                };
                sep.Attributes["data-slot"] = "arc-ribbon-menu-separator";
                nodes.Add(sep);
                continue;
            }

            var rowChildren = new NodeList(4);
            if (item.IsChecked)
            {
                rowChildren.Add(Glyph(ArcIcons.Check, "size-3.5 shrink-0 text-accent pointer-events-none"));
            }
            else if (item.Icon is not null)
            {
                rowChildren.Add(Glyph(
                    item.Icon,
                    item.IsDanger
                        ? "size-3.5 shrink-0 text-danger pointer-events-none"
                        : "size-3.5 shrink-0 text-secondary pointer-events-none"));
            }
            else
            {
                rowChildren.Add(new Span { Class = "size-3.5 shrink-0" });
            }

            var textCol = new NodeList(2)
            {
                new UIText(item.Label) { Class = "truncate text-left text-xs font-medium" },
            };
            if (!string.IsNullOrEmpty(item.Description))
            {
                textCol.Add(new UIText(item.Description)
                {
                    Class = "truncate text-left text-[11px] font-normal text-muted",
                });
            }

            rowChildren.Add(new Div
            {
                Class = "flex min-w-0 flex-1 flex-col gap-0.5",
                Children = textCol,
            });

            if (!string.IsNullOrEmpty(item.Shortcut))
            {
                rowChildren.Add(new Span(item.Shortcut)
                {
                    Class = item.IsDanger
                        ? "ml-3 shrink-0 text-[11px] text-danger/70"
                        : "ml-3 shrink-0 text-[11px] text-muted",
                });
            }

            bool disabled = parentDisabled || !item.IsEnabled;
            var btn = new UIButton
            {
                Key = string.IsNullOrEmpty(item.Id) ? "mi-" + i.ToString(CultureInfo.InvariantCulture) : item.Id,
                Role = Role.MenuItem,
                Disabled = disabled,
                Class = Cn(
                    MenuItemBaseClass,
                    item.IsDanger
                        ? "text-danger hover:bg-danger-subtle focus-visible:bg-danger-subtle"
                        : "text-foreground"),
                OnClick = e =>
                {
                    if (disabled || e.DefaultPrevented) return;
                    item.OnClick?.Invoke();
                    onSelect(item);
                },
                Children = rowChildren,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-ribbon-menu-item";
            if (item.IsChecked) btn.Attributes["data-checked"] = "true";
            if (item.IsDanger) btn.Attributes["data-danger"] = "true";
            nodes.Add(btn);
        }
        return nodes;
    }
}
