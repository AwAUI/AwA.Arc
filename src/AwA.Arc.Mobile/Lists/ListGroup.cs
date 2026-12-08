using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>
/// Inset grouped card section holding mobile list rows (<see cref="ListItem"/>, <see cref="ListCell"/>,
/// <see cref="SwipeableRow"/>) with optional header, footer, and hairline dividers between items.
/// </summary>
public sealed partial class ListGroup : Component
{
    public string? Header { get; set; }
    public string? Footer { get; set; }
    public bool Inset { get; set; } = true;
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var sectionChildren = new NodeList();

        if (!string.IsNullOrEmpty(Header))
        {
            var header = new UIText(Header)
            {
                Class = "px-4 pb-1.5 text-xs font-semibold uppercase tracking-wide text-secondary",
            };
            header.Attributes["data-slot"] = "arc-mobile-list-group-header";
            sectionChildren.Add(header);
        }

        var rows = new NodeList();
        if (Children is { Count: > 0 })
        {
            for (int i = 0; i < Children.Count; i++)
            {
                if (i > 0)
                {
                    var divider = new Div
                    {
                        Class = "h-px bg-border-subtle ml-4",
                    };
                    divider.Attributes["data-slot"] = "arc-mobile-list-group-divider";
                    divider.Attributes["aria-hidden"] = "true";
                    rows.Add(divider);
                }
                rows.Add(Children[i]);
            }
        }

        var card = new Div
        {
            Class = Inset
                ? "flex flex-col overflow-hidden rounded-[16px] border border-border bg-surface shadow-resting"
                : "flex flex-col overflow-hidden border-y border-border bg-surface",
            Children = rows,
        };
        card.Attributes["data-slot"] = "arc-mobile-list-group-card";
        card.Attributes["role"] = "list";
        sectionChildren.Add(card);

        if (!string.IsNullOrEmpty(Footer))
        {
            var footer = new UIText(Footer)
            {
                Class = "px-4 pt-1.5 text-xs leading-relaxed text-muted",
            };
            footer.Attributes["data-slot"] = "arc-mobile-list-group-footer";
            sectionChildren.Add(footer);
        }

        var root = new Div { Children = sectionChildren };
        return MobileParts.Style(
            root,
            "arc-mobile-list-group",
            MobileParts.Cn("flex w-full flex-col", Inset ? "px-4" : null),
            Class,
            Rest);
    }
}
