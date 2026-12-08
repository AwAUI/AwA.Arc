using System;
using System.Collections.Generic;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc;

/// <summary>A single segment in a <see cref="Breadcrumb"/> trail.</summary>
public sealed record BreadcrumbItem(
    string Label = "",
    string? Href = null,
    Action? OnClick = null,
    bool IsCurrent = false);

/// <summary>Hierarchical navigation trail with chevron separators and a bold current item.</summary>
public sealed partial class Breadcrumb : Component
{
    public IReadOnlyList<BreadcrumbItem>? Items { get; set; }
    public Node? Separator { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var listChildren = new NodeList();

        if (Items is { Count: > 0 } items)
        {
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (i > 0)
                {
                    var sep = new Span
                    {
                        Role = Role.Presentation,
                        Class = "inline-flex items-center text-muted select-none",
                        Children = [Separator ?? ArcParts.Glyph(ArcIcons.ChevronRight, "size-3.5 shrink-0 pointer-events-none")],
                    };
                    sep.Attributes["aria-hidden"] = "true";
                    sep.Attributes["data-slot"] = "arc-breadcrumb-separator";
                    listChildren.Add(sep);
                }

                bool isCurrent = item.IsCurrent;
                Node entry;
                if (isCurrent)
                {
                    var current = new Span
                    {
                        Class = "font-semibold text-foreground",
                        Children = [item.Label],
                    };
                    current.Attributes["aria-current"] = "page";
                    current.Attributes["data-slot"] = "arc-breadcrumb-current";
                    entry = current;
                }
                else if (item.OnClick is not null || !string.IsNullOrEmpty(item.Href))
                {
                    var action = item.OnClick;
                    var link = new UIButton
                    {
                        Role = !string.IsNullOrEmpty(item.Href) ? Role.Link : Role.Button,
                        Class = "inline-flex items-center rounded-control px-1 py-0.5 text-secondary transition-colors hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                        Children = [item.Label],
                        OnClick = e =>
                        {
                            if (!e.DefaultPrevented) action?.Invoke();
                        },
                    };
                    link.Attributes["type"] = "button";
                    if (!string.IsNullOrEmpty(item.Href))
                        link.Attributes["href"] = item.Href;
                    link.Attributes["data-slot"] = "arc-breadcrumb-link";
                    entry = link;
                }
                else
                {
                    var label = new Span
                    {
                        Class = i == items.Count - 1 ? "font-semibold text-foreground" : "text-secondary",
                        Children = [item.Label],
                    };
                    label.Attributes["data-slot"] = "arc-breadcrumb-label";
                    entry = label;
                }

                var li = new Div
                {
                    Role = Role.ListItem,
                    Class = "inline-flex items-center",
                    Children = [entry],
                };
                listChildren.Add(li);
            }
        }

        var list = new Div
        {
            Role = Role.List,
            Class = "flex flex-wrap items-center gap-1.5 text-sm",
            Children = listChildren,
        };

        var nav = ArcParts.Style(
            new Div
            {
                Role = Role.Navigation,
                Children = [list],
            },
            "arc-breadcrumb",
            "flex items-center",
            Class,
            Rest);
        nav.Attributes["aria-label"] ??= "Breadcrumb";
        return nav;
    }
}
