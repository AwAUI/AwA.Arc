using System;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Sleek top announcement strip with an accent badge pill, optional call-to-action, and dismiss button.</summary>
public sealed partial class AnnouncementBar : Component
{
    private State<bool> _dismissed => field ??= new(false);

    /// <summary>Optional accent pill badge rendered at the start of the strip.</summary>
    public string? Badge { get; set; }

    /// <summary>Announcement message text.</summary>
    public string? Message { get; set; }

    /// <summary>Optional inline action button label.</summary>
    public string? ActionLabel { get; set; }

    /// <summary>Callback invoked when the inline action button is clicked.</summary>
    public Action? OnAction { get; set; }

    /// <summary>When true (default), renders a trailing dismiss button.</summary>
    public bool Dismissible { get; set; } = true;

    /// <summary>Callback invoked when the announcement bar is dismissed.</summary>
    public Action? OnDismiss { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root element.</summary>
    public string? Class { get; set; }

    protected override Node Build()
    {
        if (_dismissed.Value)
        {
            return new Fragment();
        }

        var contentChildren = new NodeList();
        if (!string.IsNullOrEmpty(Badge))
        {
            contentChildren.Add(new Div
            {
                Class = "inline-flex shrink-0 items-center rounded-pill bg-accent px-2.5 py-0.5 text-xs font-semibold text-accent-foreground",
                Children = [new UIText(Badge)],
            });
        }

        if (!string.IsNullOrEmpty(Message))
        {
            contentChildren.Add(new UIText(Message) { Class = "text-sm font-medium text-foreground leading-snug" });
        }

        if (!string.IsNullOrEmpty(ActionLabel))
        {
            var actionButton = new UIButton
            {
                Class = "inline-flex shrink-0 items-center gap-1 rounded-pill px-2.5 py-1 text-xs font-semibold text-accent hover:bg-accent-subtle transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                OnClick = _ => OnAction?.Invoke(),
                Children =
                [
                    new UIText(ActionLabel),
                    ArcParts.Glyph(ArcIcons.ArrowRight, "size-3.5 shrink-0 pointer-events-none"),
                ],
            };
            actionButton.Attributes["type"] = "button";
            contentChildren.Add(actionButton);
        }

        var rootChildren = new NodeList
        {
            new Div
            {
                Class = "flex flex-1 flex-wrap items-center justify-center gap-2.5 min-w-0",
                Children = contentChildren,
            },
        };

        if (Dismissible)
        {
            rootChildren.Add(ArcParts.IconButton(
                ArcIcons.X,
                "Dismiss announcement",
                _ =>
                {
                    _dismissed.Value = true;
                    OnDismiss?.Invoke();
                },
                "size-7 shrink-0"));
        }

        var root = new Div
        {
            Role = Role.Status,
            Class = ArcParts.Cn(
                "flex w-full items-center gap-3 border-b border-border bg-surface-muted px-4 py-2 text-sm text-foreground",
                Class),
            Children = rootChildren,
        };
        root.Attributes["data-slot"] = "arc-announcement-bar";
        return root;
    }
}
