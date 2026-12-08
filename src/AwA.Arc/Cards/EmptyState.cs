using System;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Centered empty-state placeholder with a muted icon badge, title, description, and optional actions.</summary>
public sealed partial class EmptyState : Component
{
    /// <summary>Glyph rendered in the centered badge (defaults to <see cref="ArcIcons.Inbox"/>).</summary>
    public SvgDocument? Icon { get; set; }

    /// <summary>Primary headline.</summary>
    public string? Title { get; set; }

    /// <summary>Supporting explanation text.</summary>
    public string? Description { get; set; }

    /// <summary>Optional primary call-to-action button label.</summary>
    public string? ActionLabel { get; set; }

    /// <summary>Callback invoked when the primary call-to-action button is clicked.</summary>
    public Action? OnAction { get; set; }

    /// <summary>Optional custom action buttons rendered below the description.</summary>
    public NodeList? Actions { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    protected override Node Build()
    {
        var iconDoc = Icon ?? ArcIcons.Inbox;
        var children = new NodeList
        {
            new Div
            {
                Class = "flex size-12 items-center justify-center rounded-control border border-border bg-surface-muted text-secondary shadow-resting",
                Children = [ArcParts.Glyph(iconDoc, "size-5 pointer-events-none")],
            },
        };

        if (!string.IsNullOrEmpty(Title))
        {
            children.Add(new UIText(Title)
            {
                Class = "mt-1 text-base font-semibold leading-snug text-foreground",
            });
        }

        if (!string.IsNullOrEmpty(Description))
        {
            children.Add(new UIText(Description)
            {
                Class = "max-w-sm text-sm leading-relaxed text-secondary",
            });
        }

        var actionRow = new NodeList();
        if (!string.IsNullOrEmpty(ActionLabel))
        {
            var cta = new UIButton(ActionLabel)
            {
                Class = "inline-flex h-[var(--arc-control-sm)] items-center justify-center rounded-pill bg-accent px-4 text-sm font-medium text-accent-foreground hover:bg-accent-strong transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                OnClick = _ => OnAction?.Invoke(),
            };
            cta.Attributes["type"] = "button";
            actionRow.Add(cta);
        }
        if (Actions is { Count: > 0 })
        {
            actionRow.AddRange(Actions);
        }

        if (actionRow.Count > 0)
        {
            children.Add(new Div
            {
                Class = "mt-2 flex flex-wrap items-center justify-center gap-2",
                Children = actionRow,
            });
        }

        var root = new Div
        {
            Class = ArcParts.Cn(
                "flex w-full flex-col items-center justify-center gap-2 rounded-panel border border-dashed border-border bg-surface px-6 py-12 text-center",
                Class),
            Children = children,
        };
        root.Attributes["data-slot"] = "arc-empty-state";
        return root;
    }
}
