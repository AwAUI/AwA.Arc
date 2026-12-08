using System;
using System.Collections.Generic;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Dock;

/// <summary>
/// Edge tab strip rendering auto-hidden panes pinned to the Left, Right, Top, or Bottom edge of a <see cref="DockLayout"/>.
/// Clicking an edge tab toggles its <see cref="DockAutoHideFlyout"/> drawer.
/// </summary>
public sealed partial class DockAutoHideStrip : Component
{
    /// <summary>Which edge this strip sits on.</summary>
    public DockEdge Edge { get; set; } = DockEdge.Left;

    /// <summary>Auto-hidden entries along this edge.</summary>
    public IReadOnlyList<DockAutoHideEntry> Entries { get; set; } = Array.Empty<DockAutoHideEntry>();

    /// <summary>Pane ID of the currently expanded flyout, if any.</summary>
    public string? ExpandedPaneId { get; set; }

    /// <summary>Change revision propagated from <see cref="DockWorkspace.Version"/>.</summary>
    public int Revision { get; set; }

    /// <summary>Invoked when an edge tab is clicked.</summary>
    public Action<DockAutoHideEntry>? OnSelectEntry { get; set; }

    /// <summary>Additional Tailwind classes merged onto the strip container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var entries = Entries ?? Array.Empty<DockAutoHideEntry>();
        if (entries.Count == 0)
        {
            return new Div { Class = "hidden" };
        }

        bool vertical = Edge is DockEdge.Left or DockEdge.Right;
        var buttons = new NodeList(entries.Count);

        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            bool expanded = string.Equals(entry.Pane.Id, ExpandedPaneId, StringComparison.Ordinal);

            var contentChildren = new NodeList(2);
            if (entry.Pane.Icon is not null)
            {
                contentChildren.Add(ArcDockParts.Glyph(entry.Pane.Icon, "size-3.5 shrink-0 pointer-events-none"));
            }
            contentChildren.Add(new UIText(entry.Pane.Title)
            {
                Class = "truncate text-[11px] font-medium leading-none",
            });

            string indicatorClass = expanded
                ? Edge switch
                {
                    DockEdge.Left => "border-l-2 border-l-accent bg-surface text-foreground",
                    DockEdge.Right => "border-r-2 border-r-accent bg-surface text-foreground",
                    DockEdge.Top => "border-t-2 border-t-accent bg-surface text-foreground",
                    _ => "border-b-2 border-b-accent bg-surface text-foreground",
                }
                : "border-transparent bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground";

            var btn = new UIButton
            {
                Key = "ah-" + entry.Pane.Id,
                Class = ArcDockParts.Cn(
                    "inline-flex items-center justify-center gap-1.5 rounded-control border transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    vertical ? "w-full px-1.5 py-2 flex-col" : "h-7 px-2.5 flex-row",
                    indicatorClass),
                OnClick = _ => OnSelectEntry?.Invoke(entry),
                Children = contentChildren,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-dock-autohide-tab";
            btn.Attributes["data-pane-id"] = entry.Pane.Id;
            btn.Attributes["data-expanded"] = expanded ? "true" : "false";
            btn.Attributes["aria-pressed"] = expanded ? "true" : "false";
            btn.Attributes["title"] = entry.Pane.Title;
            buttons.Add(btn);
        }

        string edgeBorder = Edge switch
        {
            DockEdge.Left => "border-r border-border flex-col w-9 py-1.5 px-1",
            DockEdge.Right => "border-l border-border flex-col w-9 py-1.5 px-1",
            DockEdge.Top => "border-b border-border flex-row h-9 px-1.5 py-1",
            _ => "border-t border-border flex-row h-9 px-1.5 py-1",
        };

        var strip = new Div
        {
            Role = Role.Toolbar,
            Children = buttons,
        };
        strip.Attributes["data-edge"] = Edge.ToString().ToLowerInvariant();

        return ArcDockParts.Style(
            strip,
            "arc-dock-autohide-strip",
            ArcDockParts.Cn("flex shrink-0 items-center gap-1 bg-surface-muted/70 select-none", edgeBorder),
            Class,
            Rest);
    }
}
