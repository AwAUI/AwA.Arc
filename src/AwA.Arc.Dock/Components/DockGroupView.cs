using System;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Dock;

/// <summary>
/// Renders a <see cref="DockGroup"/> card: <see cref="DockTabStrip"/>, pane header actions
/// (pin/auto-hide, float, maximize/restore, close), and the active <see cref="DockPane"/> content body.
/// </summary>
public sealed partial class DockGroupView : Component
{
    /// <summary>Group rendered by this view.</summary>
    public DockGroup? Group { get; set; }

    /// <summary>Workspace owning the group (optional when using explicit callbacks).</summary>
    public DockWorkspace? Workspace { get; set; }

    /// <summary>Floating mode controlling whether the Float action is offered.</summary>
    public DockFloatingMode FloatingMode { get; set; } = DockFloatingMode.Overlay;

    /// <summary>Whether this group is currently maximized.</summary>
    public bool IsMaximized { get; set; }

    /// <summary>Whether layout mutations are locked.</summary>
    public bool IsLocked { get; set; }

    /// <summary>Change revision propagated from <see cref="DockWorkspace.Version"/>.</summary>
    public int Revision { get; set; }

    /// <summary>Optional element ref registered by <see cref="DockLayout"/> for drag hit-testing.</summary>
    public Ref<Element>? GroupRef { get; set; }

    /// <summary>Invoked when a tab drag begins.</summary>
    public Action<DockPane, DockGroup, PointerEvent>? OnTabDragStart { get; set; }

    /// <summary>Invoked when a group header drag begins.</summary>
    public Action<DockGroup, PointerEvent>? OnGroupDragStart { get; set; }

    /// <summary>Additional Tailwind classes merged onto the group container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var group = Group;
        if (group is null)
        {
            return new Div { Class = "hidden" };
        }

        var workspace = Workspace ?? group.Workspace;
        var activePane = group.ActivePane;
        bool isFloating = group.Float is not null;
        bool isDocGroup = group.IsDocumentGroup;
        bool isWorkspaceActive = activePane is not null
            && workspace is not null
            && string.Equals(workspace.ActivePaneId, activePane.Id, StringComparison.Ordinal);

        // Header actions
        var actions = new NodeList(4);
        if (activePane is not null && !IsLocked)
        {
            if (activePane.CanAutoHide && !isFloating && !isDocGroup)
            {
                actions.Add(ArcDockParts.ActionButton(
                    ArcDockParts.PinOffGlyph,
                    "Auto-hide " + activePane.Title,
                    _ => workspace?.AutoHidePane(activePane),
                    "arc-dock-action-autohide"));
            }

            if (activePane.CanFloat && FloatingMode != DockFloatingMode.Disabled && !isFloating)
            {
                actions.Add(ArcDockParts.ActionButton(
                    ArcIcons.ExternalLink,
                    "Float " + activePane.Title,
                    _ => workspace?.FloatPane(activePane),
                    "arc-dock-action-float"));
            }

            if (activePane.CanMaximize && !isFloating)
            {
                actions.Add(ArcDockParts.ActionButton(
                    IsMaximized ? ArcIcons.Minimize2 : ArcIcons.Maximize2,
                    IsMaximized ? "Restore layout" : "Maximize group",
                    _ =>
                    {
                        if (workspace is null) return;
                        if (IsMaximized) workspace.RestoreMaximized();
                        else workspace.MaximizeGroup(group.Id);
                    },
                    "arc-dock-action-maximize"));
            }

            if (activePane.CanClose)
            {
                actions.Add(ArcDockParts.ActionButton(
                    ArcIcons.X,
                    "Close " + activePane.Title,
                    _ => workspace?.ClosePane(activePane),
                    "arc-dock-action-close"));
            }
        }

        var tabStrip = new DockTabStrip
        {
            Group = group,
            WorkspaceActivePaneId = workspace?.ActivePaneId,
            IsLocked = IsLocked,
            Revision = Revision,
            OnActivatePane = p =>
            {
                if (workspace is not null) workspace.ActivatePane(p);
                else group.ActivatePane(p);
            },
            OnClosePane = p =>
            {
                if (workspace is not null) workspace.ClosePane(p);
                else group.RemovePane(p);
            },
            OnTabDragStart = OnTabDragStart,
        };

        var headerChildren = new NodeList(2) { tabStrip };
        if (actions.Count > 0)
        {
            var actionBar = new Div
            {
                Class = "flex shrink-0 items-center gap-0.5 px-1.5",
                OnPointerDown = e => e.StopPropagation(),
                Children = actions,
            };
            actionBar.Attributes["data-slot"] = "arc-dock-group-actions";
            headerChildren.Add(actionBar);
        }

        var header = new Div
        {
            Class = ArcDockParts.Cn(
                "flex h-8 shrink-0 items-center justify-between border-b border-border bg-surface-muted/60 select-none",
                isWorkspaceActive ? "border-b-border-strong" : null),
            OnPointerDown = e =>
            {
                if (e.Button == PointerButtons.Left && !IsLocked && activePane is { CanMove: true })
                {
                    if (workspace is not null) workspace.ActivatePane(activePane);
                    OnGroupDragStart?.Invoke(group, e);
                }
            },
            Children = headerChildren,
        };
        header.Attributes["data-slot"] = "arc-dock-group-header";

        Node? bodyContent = activePane?.ResolveContent();
        var body = new Div
        {
            Class = "relative flex min-h-0 min-w-0 flex-1 flex-col overflow-auto bg-surface p-3",
            Children = bodyContent is not null
                ? [bodyContent]
                : [new UIText(activePane?.Title ?? "Empty group") { Class = "text-xs text-muted" }],
        };
        body.Attributes["data-slot"] = "arc-dock-group-body";
        if (activePane is not null)
        {
            body.Attributes["data-pane-id"] = activePane.Id;
        }

        var container = new Div
        {
            Ref = GroupRef,
            OnPointerDown = _ =>
            {
                if (activePane is not null && workspace is not null
                    && !string.Equals(workspace.ActivePaneId, activePane.Id, StringComparison.Ordinal))
                {
                    workspace.ActivatePane(activePane);
                }
            },
            Children = [header, body],
        };
        container.Attributes["data-group-id"] = group.Id;
        container.Attributes["data-group-kind"] = isDocGroup ? "document" : "tool";
        container.Attributes["data-active"] = isWorkspaceActive ? "true" : "false";

        return ArcDockParts.Style(
            container,
            "arc-dock-group",
            ArcDockParts.Cn(
                "flex h-full w-full min-h-0 min-w-0 flex-col overflow-hidden rounded-panel border bg-surface text-foreground",
                isWorkspaceActive ? "border-border-strong" : "border-border"),
            Class,
            Rest);
    }
}
