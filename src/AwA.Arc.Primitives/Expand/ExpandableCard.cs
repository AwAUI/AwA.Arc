using System;
using AwA.Arc.Motion;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Arc card surface whose body expands and collapses when its header is clicked.</summary>
public sealed partial class ExpandableCard : Component
{
    private ControllableState<bool> _expanded => field ??= new();
    private string _id => field ??= ArcParts.NextId("arc-expandable-card");

    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public string? Badge { get; set; }
    public bool? Expanded { get; set; }
    public bool DefaultExpanded { get; set; }
    public Action<bool>? ExpandedChanged { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool open = _expanded.Sync(Expanded, DefaultExpanded, ExpandedChanged);

        var titleRowChildren = new NodeList
        {
            new UIText { Class = "text-sm font-semibold text-foreground", Children = [Title] },
        };

        if (!string.IsNullOrEmpty(Badge))
        {
            var badge = new Span
            {
                Class = "inline-flex items-center rounded-pill bg-surface-muted px-2.5 py-0.5 text-xs font-medium text-secondary",
                Children = [Badge],
            };
            badge.Attributes["data-slot"] = "arc-expandable-card-badge";
            titleRowChildren.Add(badge);
        }

        var headerTextChildren = new NodeList
        {
            new Div { Class = "flex flex-wrap items-center gap-2", Children = titleRowChildren },
        };

        if (!string.IsNullOrEmpty(Description))
        {
            headerTextChildren.Add(new UIText
            {
                Class = "text-xs leading-relaxed text-secondary",
                Children = [Description],
            });
        }

        var chevron = ArcParts.Glyph(
            ArcIcons.ChevronDown,
            open
                ? "size-[18px] shrink-0 text-foreground arc-chevron rotate-180 pointer-events-none"
                : "size-[18px] shrink-0 text-muted arc-chevron pointer-events-none");

        var headerButton = new UIButton
        {
            Id = _id + "-header",
            Class = "flex w-full items-center justify-between gap-4 px-5 py-4 text-left whitespace-normal transition-colors outline-none " +
                    "hover:bg-surface-muted/60 focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
            Children =
            [
                new Div { Class = "flex min-w-0 flex-1 flex-col gap-1 text-left", Children = headerTextChildren },
                chevron,
            ],
            OnClick = e =>
            {
                if (!e.DefaultPrevented)
                    _expanded.Set(!open);
            },
        };
        headerButton.Attributes["type"] = "button";
        headerButton.Attributes["aria-expanded"] = open ? "true" : "false";
        headerButton.Attributes["aria-controls"] = _id + "-body";
        headerButton.Attributes["data-slot"] = "arc-expandable-card-header";

        var body = new Div
        {
            Id = _id + "-body",
            Role = Role.Region,
            Class = ArcParts.Cn(
                "border-t border-border-subtle px-5 py-4 text-sm text-foreground",
                open ? null : "pointer-events-none"),
            Children = Children ?? new NodeList(),
        };
        body.Attributes["aria-labelledby"] = _id + "-header";
        body.Attributes["data-state"] = open ? "open" : "closed";
        body.Attributes["aria-hidden"] = open ? null : "true";
        body.Attributes["data-slot"] = open ? "arc-expandable-card-body" : "arc-expandable-card-body-closing";

        var disclosure = new ArcSpringDisclosure
        {
            IsOpen = open,
            Spring = ArcSpring.Smooth,
            Children = [body],
        };

        var cardChildren = new NodeList { headerButton, disclosure };

        var card = ArcParts.Style(
            new Div { Children = cardChildren },
            "arc-expandable-card",
            "flex flex-col overflow-hidden rounded-surface border border-border bg-surface shadow-resting",
            Class,
            Rest);
        card.Attributes["data-state"] = open ? "open" : "closed";
        return card;
    }
}
