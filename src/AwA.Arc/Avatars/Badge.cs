using System.Collections.Generic;
using AwAUI.Tailwind;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>Visual style variant for <see cref="Badge"/>.</summary>
public enum BadgeVariant
{
    Default,
    Accent,
    Secondary,
    Outline,
    Success,
    Warning,
    Danger,
}

/// <summary>Compact Arc pill badge with CVA semantic variants and an optional leading status dot.</summary>
public sealed partial class Badge : Component
{
    private static readonly Cva<BadgeVariant> s_badge = new(
        "inline-flex min-h-[24px] items-center gap-1.5 rounded-pill border px-2.5 py-0.5 text-xs font-medium leading-tight whitespace-nowrap transition-colors",
        new Dictionary<BadgeVariant, string>
        {
            [BadgeVariant.Default] = "bg-surface-muted border-border text-secondary",
            [BadgeVariant.Accent] = "bg-accent border-transparent text-accent-foreground",
            [BadgeVariant.Secondary] = "bg-accent-subtle border-accent/25 text-accent",
            [BadgeVariant.Outline] = "bg-transparent border-border-strong text-foreground",
            [BadgeVariant.Success] = "bg-success-subtle border-success/25 text-success",
            [BadgeVariant.Warning] = "bg-warning-subtle border-warning/25 text-warning",
            [BadgeVariant.Danger] = "bg-danger-subtle border-danger/25 text-danger",
        });

    private static readonly Cva<BadgeVariant> s_dot = new(
        "size-1.5 shrink-0 rounded-pill",
        new Dictionary<BadgeVariant, string>
        {
            [BadgeVariant.Default] = "bg-secondary",
            [BadgeVariant.Accent] = "bg-accent-foreground",
            [BadgeVariant.Secondary] = "bg-accent",
            [BadgeVariant.Outline] = "bg-foreground",
            [BadgeVariant.Success] = "bg-success",
            [BadgeVariant.Warning] = "bg-warning",
            [BadgeVariant.Danger] = "bg-danger",
        });

    /// <summary>Semantic style variant.</summary>
    public BadgeVariant Variant { get; set; } = BadgeVariant.Default;

    /// <summary>When true, renders a small circular indicator dot before the badge content.</summary>
    public bool ShowDot { get; set; }

    /// <summary>Additional Tailwind classes merged onto the badge.</summary>
    public string? Class { get; set; }

    /// <summary>Badge label or inline content.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Additional attributes forwarded to the root element.</summary>
    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var content = new NodeList();
        if (ShowDot)
        {
            var dot = new Div { Class = s_dot.Of(Variant) };
            dot.Attributes["aria-hidden"] = "true";
            content.Add(dot);
        }
        if (Children is not null)
        {
            content.AddRange(Children);
        }

        var root = new Div { Children = content };
        root.Attributes["data-variant"] = Variant.ToString().ToLowerInvariant();
        return ArcParts.Style(root, "arc-badge", s_badge.Of(Variant), Class, Rest);
    }
}
