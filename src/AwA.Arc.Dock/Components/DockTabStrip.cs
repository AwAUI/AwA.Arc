using System;
using AwAUI.UI;

namespace AwA.Arc.Dock;

/// <summary>
/// Horizontal tab strip rendering the <see cref="DockTab"/> items of a <see cref="DockGroup"/>.
/// </summary>
public sealed partial class DockTabStrip : Component
{
    /// <summary>Group whose panes are rendered as tabs.</summary>
    public DockGroup? Group { get; set; }

    /// <summary>Currently active pane ID across the entire workspace.</summary>
    public string? WorkspaceActivePaneId { get; set; }

    /// <summary>Whether drag and close interactions are disabled.</summary>
    public bool IsLocked { get; set; }

    /// <summary>Change revision propagated from <see cref="DockWorkspace.Version"/>.</summary>
    public int Revision { get; set; }

    /// <summary>Invoked when a tab is activated.</summary>
    public Action<DockPane>? OnActivatePane { get; set; }

    /// <summary>Invoked when a tab requests closing.</summary>
    public Action<DockPane>? OnClosePane { get; set; }

    /// <summary>Invoked when a drag gesture starts on a tab.</summary>
    public Action<DockPane, DockGroup, PointerEvent>? OnTabDragStart { get; set; }

    /// <summary>Additional Tailwind classes merged onto the tab strip.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var group = Group;
        if (group is null)
        {
            return new Div { Class = "hidden" };
        }

        var panes = group.Panes;
        string? activeId = group.ActivePaneId;
        bool isDocGroup = group.IsDocumentGroup;
        bool groupIsActive = activeId is not null
            && string.Equals(activeId, WorkspaceActivePaneId, StringComparison.Ordinal);

        var tabNodes = new NodeList(panes.Count);
        for (int i = 0; i < panes.Count; i++)
        {
            var pane = panes[i];
            bool isActive = string.Equals(pane.Id, activeId, StringComparison.Ordinal);
            tabNodes.Add(new DockTab
            {
                Key = pane.Id,
                Pane = pane,
                IsActive = isActive,
                IsWorkspaceActive = groupIsActive,
                IsDocumentTab = isDocGroup,
                IsLocked = IsLocked,
                Revision = Revision,
                OnActivate = OnActivatePane,
                OnClose = OnClosePane,
                OnDragStart = (p, e) => OnTabDragStart?.Invoke(p, group, e),
            });
        }

        var strip = new Div
        {
            Role = Role.TabList,
            Children = tabNodes,
        };
        strip.Attributes["data-group-id"] = group.Id;
        strip.Attributes["data-document-strip"] = isDocGroup ? "true" : "false";

        return ArcDockParts.Style(
            strip,
            "arc-dock-tab-strip",
            "flex min-w-0 flex-1 items-stretch gap-0.5 overflow-x-auto overflow-y-hidden",
            Class,
            Rest);
    }
}
