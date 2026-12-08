using System;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>Arc rounded-panel surface container with optional elevation and interactive hover treatment.</summary>
public sealed partial class Card : Component
{
    /// <summary>When true, applies raised surface background and shadow.</summary>
    public bool Elevated { get; set; }

    /// <summary>When true, applies interactive hover border/shadow styling and pointer cursor.</summary>
    public bool Interactive { get; set; }

    /// <summary>Additional Tailwind classes merged onto the card.</summary>
    public string? Class { get; set; }

    /// <summary>Card body nodes (typically <see cref="CardHeader"/>, <see cref="CardContent"/>, <see cref="CardFooter"/>).</summary>
    public NodeList? Children { get; set; }

    /// <summary>Optional click handler; also enables interactive cursor styling.</summary>
    public Action<PointerEvent>? OnClick { get; set; }

    /// <summary>Additional attributes forwarded to the root element.</summary>
    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool isInteractive = Interactive || OnClick is not null;
        string defaults = ArcParts.Cn(
            "flex flex-col rounded-panel border border-border text-foreground",
            Elevated ? "bg-surface-raised shadow-raised" : "bg-surface shadow-resting",
            isInteractive ? "cursor-pointer hover:border-border-strong hover:shadow-raised focus-visible:ring-2 focus-visible:ring-focus-ring" : null);

        var root = new Div
        {
            OnClick = OnClick,
            Children = Children ?? new NodeList(),
        };
        if (isInteractive)
        {
            root.Attributes["data-interactive"] = "true";
        }
        return ArcParts.Style(root, "arc-card", defaults, Class, Rest);
    }
}

/// <summary>Header section of a <see cref="Card"/>.</summary>
public sealed partial class CardHeader : Component
{
    public string? Class { get; set; }

    public NodeList? Children { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var node = new Div { Children = Children ?? new NodeList() };
        return ArcParts.Style(node, "arc-card-header", "flex flex-col gap-1.5 px-6 pt-6 pb-3", Class, Rest);
    }
}

/// <summary>Title heading rendered inside a <see cref="CardHeader"/>.</summary>
public sealed partial class CardTitle : Component
{
    public string? Class { get; set; }

    public NodeList? Children { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var node = new Div
        {
            Role = Role.Heading,
            Children = Children ?? new NodeList(),
        };
        return ArcParts.Style(node, "arc-card-title", "text-lg font-semibold leading-tight tracking-tight text-foreground", Class, Rest);
    }
}

/// <summary>Supporting muted subtitle rendered inside a <see cref="CardHeader"/>.</summary>
public sealed partial class CardDescription : Component
{
    public string? Class { get; set; }

    public NodeList? Children { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var node = new Div { Children = Children ?? new NodeList() };
        return ArcParts.Style(node, "arc-card-description", "text-sm leading-relaxed text-secondary", Class, Rest);
    }
}

/// <summary>Main body slot of a <see cref="Card"/>.</summary>
public sealed partial class CardContent : Component
{
    public string? Class { get; set; }

    public NodeList? Children { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var node = new Div { Children = Children ?? new NodeList() };
        return ArcParts.Style(node, "arc-card-content", "px-6 py-3", Class, Rest);
    }
}

/// <summary>Footer action row of a <see cref="Card"/>.</summary>
public sealed partial class CardFooter : Component
{
    public string? Class { get; set; }

    public NodeList? Children { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var node = new Div { Children = Children ?? new NodeList() };
        return ArcParts.Style(node, "arc-card-footer", "flex items-center gap-3 px-6 pt-3 pb-6", Class, Rest);
    }
}
