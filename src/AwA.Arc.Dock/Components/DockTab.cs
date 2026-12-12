using System;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Dock;

/// <summary>
/// A single dock tab displaying optional icon, pane title, dirty/modified indicator dot,
/// active highlight bar, close button, middle-click close, and pointer drag initiation.
/// </summary>
public sealed partial class DockTab : Component
{
    /// <summary>Pane represented by this tab.</summary>
    public DockPane? Pane { get; set; }

    /// <summary>Whether this tab is the active tab of its group.</summary>
    public bool IsActive { get; set; }

    /// <summary>Whether this tab belongs to the currently active group in the workspace.</summary>
    public bool IsWorkspaceActive { get; set; }

    /// <summary>Whether this tab belongs to a document group.</summary>
    public bool IsDocumentTab { get; set; }

    /// <summary>Whether layout drag/close mutations are locked.</summary>
    public bool IsLocked { get; set; }

    /// <summary>Change revision propagated from <see cref="DockWorkspace.Version"/>.</summary>
    public int Revision { get; set; }

    /// <summary>Invoked when the user clicks to activate this tab.</summary>
    public Action<DockPane>? OnActivate { get; set; }

    /// <summary>Invoked when the user clicks the close button or middle-clicks the tab.</summary>
    public Action<DockPane>? OnClose { get; set; }

    /// <summary>Invoked when the user initiates a drag gesture on this tab.</summary>
    public Action<DockPane, PointerEvent>? OnDragStart { get; set; }

    /// <summary>Additional Tailwind classes merged onto the tab container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var pane = Pane;
        if (pane is null)
        {
            return new Div { Class = "hidden" };
        }

        var children = new NodeList(4);

        if (pane.Icon is not null)
        {
            children.Add(ArcDockParts.Glyph(
                pane.Icon,
                ArcDockParts.Cn(
                    "size-3.5 shrink-0 pointer-events-none",
                    IsActive ? "text-foreground" : "text-muted")));
        }

        children.Add(new UIText(pane.Title)
        {
            Class = ArcDockParts.Cn(
                "truncate text-xs leading-none select-none",
                IsActive ? "font-medium text-foreground" : "font-normal text-secondary"),
        });

        if (pane.IsDirty)
        {
            var dot = new Span
            {
                Class = "size-1.5 shrink-0 rounded-pill bg-accent",
            };
            dot.Attributes["data-slot"] = "arc-dock-tab-dirty";
            dot.Attributes["aria-label"] = "Unsaved changes";
            dot.Attributes["title"] = "Unsaved changes";
            children.Add(dot);
        }

        if (pane.CanClose && !IsLocked)
        {
            var closeBtn = new UIButton
            {
                Class = ArcDockParts.Cn(
                    "inline-flex size-4 shrink-0 items-center justify-center rounded-control border-0 bg-transparent p-0 text-muted hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    IsActive ? "opacity-80 hover:opacity-100" : "opacity-50 group-hover/dock-tab:opacity-100"),
                OnPointerDown = e => e.StopPropagation(),
                OnClick = e =>
                {
                    e.StopPropagation();
                    OnClose?.Invoke(pane);
                },
                Children = [ArcDockParts.Glyph(ArcIcons.X, "size-2.5 pointer-events-none")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["aria-label"] = "Close " + pane.Title;
            closeBtn.Attributes["title"] = "Close";
            closeBtn.Attributes["data-slot"] = "arc-dock-tab-close";
            children.Add(closeBtn);
        }

        string activeBarClass = IsActive
            ? (IsWorkspaceActive ? "border-b-2 border-b-accent" : "border-b-2 border-b-border-strong")
            : "border-b-2 border-b-transparent";

        var tab = new Div
        {
            Role = Role.Tab,
            TabIndex = IsActive ? 0 : -1,
            OnPointerDown = e =>
            {
                if (e.Button == PointerButtons.Middle)
                {
                    if (pane.CanClose && !IsLocked)
                    {
                        e.PreventDefault();
                        e.StopPropagation();
                        OnClose?.Invoke(pane);
                    }
                    return;
                }
                if (e.Button == PointerButtons.Left)
                {
                    e.StopPropagation();
                    OnActivate?.Invoke(pane);
                    if (!IsLocked && pane.CanMove)
                    {
                        OnDragStart?.Invoke(pane, e);
                    }
                }
            },
            OnClick = e =>
            {
                e.StopPropagation();
                OnActivate?.Invoke(pane);
            },
            OnKeyDown = e =>
            {
                if (e.Key is "Enter" or " ")
                {
                    e.PreventDefault();
                    OnActivate?.Invoke(pane);
                }
            },
            Children = children,
        };

        tab.Attributes["aria-selected"] = IsActive ? "true" : "false";
        tab.Attributes["data-pane-id"] = pane.Id;
        tab.Attributes["data-active"] = IsActive ? "true" : "false";
        tab.Attributes["data-dirty"] = pane.IsDirty ? "true" : "false";
        tab.Attributes["data-document"] = IsDocumentTab ? "true" : "false";

        return ArcDockParts.Style(
            tab,
            "arc-dock-tab",
            ArcDockParts.Cn(
                "group/dock-tab relative flex h-8 max-w-[200px] shrink-0 items-center gap-1.5 px-2.5 transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                IsActive
                    ? "bg-surface text-foreground"
                    : "bg-transparent text-secondary hover:bg-surface-muted/70 hover:text-foreground",
                activeBarClass),
            Class,
            Rest);
    }
}
