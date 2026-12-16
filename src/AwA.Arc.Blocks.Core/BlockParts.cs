using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Registers the shared <c>AwA.Arc.Blocks.Core</c> Tailwind stylesheet.</summary>
public static class ArcBlocksCoreControls
{
    public static void Register()
    {
        // Cascade ordering: base-package utilities must register before this package's
        // container-query variants, otherwise same-layer plain rules like .flex-col win
        // by document order over the @[...] variants (AwAUI/AwA.Arc#14).
        ArcControls.RegisterPrimitives();
        ArcBlocksCoreTailwind.Register();
    }
}

/// <summary>Tracks whether the latest user interaction was keyboard-driven or pointer-driven.</summary>
public enum BlockFocusModalityKind
{
    Pointer,
    Keyboard,
}

/// <summary>Shared focus modality state used by blocks to distinguish keyboard navigation from pointer clicks.</summary>
public static class BlockFocusModality
{
    private static int s_current;

    public static BlockFocusModalityKind Current => (BlockFocusModalityKind)Volatile.Read(ref s_current);

    public static void MarkKeyboard() => Volatile.Write(ref s_current, (int)BlockFocusModalityKind.Keyboard);

    public static void MarkPointer() => Volatile.Write(ref s_current, (int)BlockFocusModalityKind.Pointer);
}

/// <summary>Polite live-region announcement node for accessible status updates inside blocks.</summary>
public sealed partial class BlockAnnouncer : Component
{
    public string? Message { get; set; }
    public string Politeness { get; set; } = "polite";
    public string? Class { get; set; }

    protected override Node Build()
    {
        var node = new Div
        {
            Class = BlockParts.Cn("sr-only", Class),
            Children = string.IsNullOrEmpty(Message) ? new NodeList() : [new UIText(Message)],
        };
        node.Attributes["data-slot"] = "arc-block-announcer";
        node.Attributes["role"] = "status";
        node.Attributes["aria-live"] = Politeness;
        node.Attributes["aria-atomic"] = "true";
        return node;
    }
}

/// <summary>Semantic tone for block badges, indicators, and status dots.</summary>
public enum BlockStatusTone
{
    Neutral,
    Accent,
    Success,
    Warning,
    Danger,
}

/// <summary>Shared person model used across People, Projects, Support, and Screen blocks.</summary>
public sealed record BlockPerson(
    string Id,
    string Name,
    string Role,
    string Email,
    string? Team = null,
    string? Initials = null,
    PresenceStatus Status = PresenceStatus.Online);

/// <summary>Shared labeled numeric point for compact block charts and sparklines.</summary>
public sealed record BlockMetricPoint(string Label, double Value, double? Previous = null);

/// <summary>Shared navigation item model used by sidebars and command surfaces.</summary>
public sealed record BlockNavItem(
    string Id,
    string Label,
    SvgDocument? Icon = null,
    string? Badge = null,
    string? Section = null,
    IReadOnlyList<BlockNavItem>? Children = null);

/// <summary>Shared styling, formatting, and composition helpers for all AwA.Arc.Blocks packages.</summary>
public static class BlockParts
{
    private static long s_idCounter;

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

    public static AwAUI.UI.Svg Glyph(SvgDocument doc, string? className = "size-4 shrink-0 pointer-events-none")
    {
        var svg = new AwAUI.UI.Svg(doc) { Class = className ?? "" };
        svg.Attributes["aria-hidden"] = "true";
        return svg;
    }

    public static BadgeVariant ToBadgeVariant(BlockStatusTone tone) => tone switch
    {
        BlockStatusTone.Accent => BadgeVariant.Accent,
        BlockStatusTone.Success => BadgeVariant.Success,
        BlockStatusTone.Warning => BadgeVariant.Warning,
        BlockStatusTone.Danger => BadgeVariant.Danger,
        _ => BadgeVariant.Default,
    };

    public static string ToneDotClass(BlockStatusTone tone) => tone switch
    {
        BlockStatusTone.Accent => "bg-accent",
        BlockStatusTone.Success => "bg-success",
        BlockStatusTone.Warning => "bg-warning",
        BlockStatusTone.Danger => "bg-danger",
        _ => "bg-muted",
    };

    public static string ToneTextClass(BlockStatusTone tone) => tone switch
    {
        BlockStatusTone.Accent => "text-accent",
        BlockStatusTone.Success => "text-success",
        BlockStatusTone.Warning => "text-warning",
        BlockStatusTone.Danger => "text-danger",
        _ => "text-secondary",
    };

    public static Div Shell(string slot, string? userClass, AttributeDictionary? rest, NodeList children, string? extraDefaults = null)
    {
        var root = new Div { Children = children };
        return Style(
            root,
            slot,
            Cn("arc-block-card flex flex-col rounded-surface border border-border bg-surface text-foreground shadow-resting overflow-hidden", extraDefaults),
            userClass,
            rest);
    }

    public static Div HeaderBar(string title, string? subtitle = null, Node? trailing = null, SvgDocument? icon = null)
    {
        var leftChildren = new NodeList();
        if (icon is not null)
        {
            leftChildren.Add(new Div
            {
                Class = "flex size-9 shrink-0 items-center justify-center rounded-control border border-border bg-surface-muted text-foreground",
                Children = [Glyph(icon, "size-4")],
            });
        }

        var textCol = new NodeList
        {
            new Div { Class = "text-base font-semibold tracking-tight text-foreground leading-snug", Children = [new UIText(title)] },
        };
        if (!string.IsNullOrEmpty(subtitle))
        {
            textCol.Add(new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(subtitle)] });
        }
        leftChildren.Add(new Div { Class = "flex flex-col gap-0.5 min-w-0", Children = textCol });

        var row = new NodeList
        {
            new Div { Class = "flex items-center gap-3 min-w-0", Children = leftChildren },
        };
        if (trailing is not null)
        {
            row.Add(new Div { Class = "flex items-center gap-2 shrink-0 flex-wrap", Children = [trailing] });
        }

        return new Div
        {
            Class = "flex items-center justify-between gap-4 border-b border-border-subtle px-5 py-4 flex-wrap",
            Children = row,
        };
    }

    public static UIButton PillButton(string label, bool active, Action onClick, string? count = null, SvgDocument? icon = null)
    {
        var children = new NodeList();
        if (icon is not null)
        {
            children.Add(Glyph(icon, "size-3.5"));
        }
        children.Add(new UIText(label));
        if (!string.IsNullOrEmpty(count))
        {
            children.Add(new Span
            {
                Class = active
                    ? "ml-1 rounded-pill bg-background/20 px-1.5 py-0.5 text-[11px] font-semibold"
                    : "ml-1 rounded-pill bg-surface-muted px-1.5 py-0.5 text-[11px] font-medium text-muted",
                Children = [new UIText(count)],
            });
        }

        var btn = new UIButton
        {
            Class = active
                ? "arc-block-pill inline-flex h-8 items-center gap-1.5 rounded-pill border border-foreground bg-foreground px-3 text-xs font-medium text-background cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring"
                : "arc-block-pill inline-flex h-8 items-center gap-1.5 rounded-pill border border-border bg-surface px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => onClick(),
            Children = children,
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-pressed"] = active ? "true" : "false";
        return btn;
    }

    public static Div KpiTile(string label, string value, string? delta = null, bool? positive = null, bool active = false, Action? onClick = null)
    {
        var children = new NodeList
        {
            new Div { Class = "text-xs font-medium text-secondary", Children = [new UIText(label)] },
            new Div { Class = "text-xl font-semibold tracking-tight text-foreground tabular-nums", Children = [new UIText(value)] },
        };
        if (!string.IsNullOrEmpty(delta))
        {
            string deltaClass = positive switch
            {
                true => "text-success",
                false => "text-danger",
                _ => "text-muted",
            };
            children.Add(new Div { Class = Cn("text-xs font-medium tabular-nums", deltaClass), Children = [new UIText(delta)] });
        }

        return new Div
        {
            Class = Cn(
                "flex flex-col gap-1 rounded-panel border px-4 py-3 transition-colors",
                active ? "border-accent bg-accent-subtle/40" : "border-border bg-surface-raised",
                onClick is not null ? "cursor-pointer hover:border-border-strong" : null),
            OnClick = onClick is null ? null : _ => onClick(),
            Children = children,
        };
    }

    public static Div ProgressBar(double fraction, string? barClass = "bg-accent", string? heightClass = "h-2")
    {
        double clamped = Math.Clamp(fraction, 0, 1);
        string pct = (clamped * 100.0).ToString("0.##", CultureInfo.InvariantCulture) + "%";
        var fill = new Div { Class = Cn("arc-block-bar rounded-pill h-full", barClass) };
        fill.Style = "width: " + pct;
        return new Div
        {
            Class = Cn("w-full overflow-hidden rounded-pill bg-surface-muted", heightClass),
            Children = [fill],
        };
    }

    public static string FormatCurrency(double amount, string symbol = "$", int decimals = 0)
    {
        string fmt = decimals == 0 ? "N0" : "N" + decimals.ToString(CultureInfo.InvariantCulture);
        string sign = amount < 0 ? "-" : "";
        return sign + symbol + Math.Abs(amount).ToString(fmt, CultureInfo.InvariantCulture);
    }

    public static string FormatCompact(double value)
    {
        double abs = Math.Abs(value);
        string sign = value < 0 ? "-" : "";
        if (abs >= 1_000_000_000) return sign + (abs / 1_000_000_000.0).ToString("0.#", CultureInfo.InvariantCulture) + "B";
        if (abs >= 1_000_000) return sign + (abs / 1_000_000.0).ToString("0.#", CultureInfo.InvariantCulture) + "M";
        if (abs >= 1_000) return sign + (abs / 1_000.0).ToString("0.#", CultureInfo.InvariantCulture) + "K";
        return value.ToString("0.#", CultureInfo.InvariantCulture);
    }

    public static string FormatSignedPercent(double percent)
    {
        string sign = percent > 0 ? "+" : "";
        return sign + percent.ToString("0.0", CultureInfo.InvariantCulture) + "%";
    }

    public static Color SeriesColor(int index)
    {
        var tokens = ArcThemeManager.Tokens;
        return (((index % 6) + 6) % 6) switch
        {
            0 => tokens.Series1,
            1 => tokens.Series2,
            2 => tokens.Series3,
            3 => tokens.Series4,
            4 => tokens.Accent,
            _ => tokens.Success,
        };
    }

    public static string InitialsOf(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "?";
        string[] parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1) return parts[0].Length >= 2 ? parts[0][..2].ToUpperInvariant() : parts[0].ToUpperInvariant();
        return string.Concat(char.ToUpperInvariant(parts[0][0]), char.ToUpperInvariant(parts[^1][0]));
    }
}
