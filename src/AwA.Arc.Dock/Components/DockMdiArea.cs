using System;
using System.Collections.Generic;
using System.Linq;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Dock;

/// <summary>
/// Classic MDI child document window host rendered when <see cref="DockDocumentArea.LayoutMode"/>
/// is <see cref="DockDocumentLayoutMode.Mdi"/>. Provides overlapping draggable/resizable child windows,
/// maximize/restore/minimize buttons, a bottom minimize bar, and toolbar commands for
/// <see cref="DockDocumentArea.Cascade"/>, <see cref="DockDocumentArea.TileHorizontal"/>,
/// <see cref="DockDocumentArea.TileVertical"/>, and toggling back to Tabbed mode.
/// </summary>
public sealed partial class DockMdiArea : Component
{
    private readonly Ref<Element> _stageRef = new();
    private readonly Dictionary<string, Ref<Element>> _windowRefs = new(StringComparer.Ordinal);
    private readonly State<int> _mdiTick = new(0);
    private PointerDragSession<(string PaneId, double StartX, double StartY)> _moveDrag;
    private PointerDragSession<(string PaneId, double StartW, double StartH)> _resizeDrag;
    private bool _hasPendingMove;
    private bool _hasPendingResize;

    /// <summary>Document area model hosting the MDI child windows.</summary>
    public DockDocumentArea? DocumentArea { get; set; }

    /// <summary>Owning workspace (optional).</summary>
    public DockWorkspace? Workspace { get; set; }

    /// <summary>Whether moving, resizing, maximizing, minimizing, and closing are locked.</summary>
    public bool IsLocked { get; set; }

    /// <summary>Change revision propagated from <see cref="DockWorkspace.Version"/>.</summary>
    public int Revision { get; set; }

    /// <summary>Fallback node rendered when no documents are open.</summary>
    public Node? EmptyDocumentContent { get; set; }

    /// <summary>Additional Tailwind classes merged onto the MDI container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        ClearAllOverrides();
        _moveDrag.End();
        _resizeDrag.End();
        _windowRefs.Clear();
    }

    private Ref<Element> GetWindowRef(string paneId)
    {
        if (!_windowRefs.TryGetValue(paneId, out var r))
        {
            r = new Ref<Element>();
            _windowRefs[paneId] = r;
        }
        return r;
    }

    protected override Node Build()
    {
        _ = _mdiTick.Value;
        var area = DocumentArea;
        if (area is null)
        {
            return new Div { Class = "hidden" };
        }

        var workspace = Workspace ?? area.Workspace;
        var panes = area.GetDocumentPanes();

        // Build top MDI command bar
        var toolbar = BuildToolbar(area);

        // Sort open windows by ZOrder without mutating model state in Build()
        var ordered = new List<(DockPane Pane, DockMdiWindowState State)>(panes.Count);
        var minimized = new List<(DockPane Pane, DockMdiWindowState State)>();
        int fallbackZ = 1;
        for (int i = 0; i < panes.Count; i++)
        {
            var pane = panes[i];
            var st = area.GetMdiState(pane.Id) ?? new DockMdiWindowState
            {
                PaneId = pane.Id,
                X = 16.0 + (i % 8) * 28.0,
                Y = 16.0 + (i % 8) * 28.0,
                ZOrder = fallbackZ++,
            };
            if (st.IsMinimized)
            {
                minimized.Add((pane, st));
            }
            else
            {
                ordered.Add((pane, st));
            }
        }
        ordered.Sort((a, b) => a.State.ZOrder.CompareTo(b.State.ZOrder));

        var stageChildren = new NodeList(Math.Max(1, ordered.Count));
        if (panes.Count == 0)
        {
            stageChildren.Add(EmptyDocumentContent ?? new Div
            {
                Class = "flex h-full w-full items-center justify-center rounded-panel border border-dashed border-border bg-surface-muted/30 p-6 text-xs text-muted",
                Children = [new UIText("No open documents")],
            });
        }
        else
        {
            for (int i = 0; i < ordered.Count; i++)
            {
                var (pane, st) = ordered[i];
                bool isActive = workspace is not null
                    && string.Equals(workspace.ActivePaneId, pane.Id, StringComparison.Ordinal);
                stageChildren.Add(BuildChildWindow(area, workspace, pane, st, isActive, i + 1));
            }
        }

        var stage = new Div
        {
            Ref = _stageRef,
            Role = Role.Region,
            Class = "relative min-h-0 min-w-0 flex-1 overflow-hidden bg-surface-muted/25",
            Children = stageChildren,
        };
        stage.Attributes["data-slot"] = "arc-dock-mdi-stage";
        stage.Attributes["aria-label"] = "MDI Document Workspace";

        var rootChildren = new NodeList(3) { toolbar, stage };
        if (minimized.Count > 0)
        {
            rootChildren.Add(BuildMinimizeBar(area, minimized));
        }

        var container = new Div
        {
            Key = area.Id,
            Children = rootChildren,
        };
        container.Attributes["data-node-id"] = area.Id;
        container.Attributes["data-layout-mode"] = "mdi";

        return ArcDockParts.Style(
            container,
            "arc-dock-mdi-area",
            "flex h-full w-full min-h-0 min-w-0 flex-col overflow-hidden rounded-panel border border-border bg-surface text-foreground",
            Class,
            Rest);
    }

    private Node BuildToolbar(DockDocumentArea area)
    {
        var actions = new NodeList(4)
        {
            ToolbarButton("Tabbed", "Switch to tabbed document mode", "arc-dock-mdi-toggle-tabbed", () =>
            {
                area.LayoutMode = DockDocumentLayoutMode.Tabbed;
                BumpTick();
            }),
            ToolbarButton("Cascade", "Cascade document windows", "arc-dock-mdi-cascade", () =>
            {
                var (w, h) = GetStageSize();
                area.Cascade(w, h);
                BumpTick();
            }),
            ToolbarButton("Tile H", "Tile document windows horizontally", "arc-dock-mdi-tile-horizontal", () =>
            {
                var (w, h) = GetStageSize();
                area.TileHorizontal(w, h);
                BumpTick();
            }),
            ToolbarButton("Tile V", "Tile document windows vertically", "arc-dock-mdi-tile-vertical", () =>
            {
                var (w, h) = GetStageSize();
                area.TileVertical(w, h);
                BumpTick();
            }),
        };

        var bar = new Div
        {
            Role = Role.Toolbar,
            Class = "flex h-8 shrink-0 items-center justify-between gap-2 border-b border-border bg-surface-muted/70 px-2 select-none",
            Children =
            [
                new UIText("MDI Documents") { Class = "text-[11px] font-semibold uppercase tracking-wide text-muted" },
                new Div { Class = "flex items-center gap-1", Children = actions },
            ],
        };
        bar.Attributes["data-slot"] = "arc-dock-mdi-toolbar";
        bar.Attributes["aria-label"] = "MDI layout controls";
        return bar;
    }

    private static Node ToolbarButton(string label, string ariaLabel, string slot, Action onClick)
    {
        var btn = new UIButton
        {
            Class = "inline-flex h-6 items-center justify-center rounded-control border border-border-subtle bg-surface px-2 text-[11px] font-medium text-foreground transition-colors outline-none cursor-pointer hover:bg-surface-muted focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = e =>
            {
                if (e.DefaultPrevented) return;
                onClick();
            },
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = ariaLabel;
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private Node BuildChildWindow(
        DockDocumentArea area,
        DockWorkspace? workspace,
        DockPane pane,
        DockMdiWindowState st,
        bool isActive,
        int zIndex)
    {
        bool maximized = st.IsMaximized;
        var winActions = new NodeList(3);
        if (!IsLocked)
        {
            winActions.Add(ArcDockParts.ActionButton(
                ArcIcons.Minus,
                "Minimize " + pane.Title,
                _ =>
                {
                    area.MinimizeMdiWindow(pane.Id);
                    BumpTick();
                },
                "arc-dock-mdi-minimize"));

            winActions.Add(ArcDockParts.ActionButton(
                maximized ? ArcIcons.Minimize2 : ArcIcons.Maximize2,
                maximized ? "Restore " + pane.Title : "Maximize " + pane.Title,
                _ =>
                {
                    if (maximized) area.RestoreMdiWindow(pane.Id);
                    else area.MaximizeMdiWindow(pane.Id);
                    BumpTick();
                },
                "arc-dock-mdi-maximize"));

            if (pane.CanClose)
            {
                winActions.Add(ArcDockParts.ActionButton(
                    ArcIcons.X,
                    "Close " + pane.Title,
                    _ =>
                    {
                        if (workspace is not null) workspace.ClosePane(pane);
                        else pane.Group?.RemovePane(pane);
                        BumpTick();
                    },
                    "arc-dock-mdi-close"));
            }
        }

        var titleBar = new Div
        {
            Class = ArcDockParts.Cn(
                "flex h-7 shrink-0 items-center justify-between gap-2 border-b border-border px-2 select-none",
                isActive ? "bg-accent-subtle/60 text-foreground" : "bg-surface-muted/80 text-secondary"),
            Style = IsLocked || maximized ? "" : "cursor: move; touch-action: none;",
            OnPointerDown = e => BeginMove(e, area, pane, st),
            OnPointerMove = e => UpdateMove(e, area, pane.Id),
            OnPointerUp = e => EndMove(e, area),
            OnPointerCancel = _ => CancelMove(area),
            Children =
            [
                new UIText(pane.Title) { Class = "truncate text-xs font-semibold text-foreground" },
                new Div
                {
                    Class = "flex shrink-0 items-center gap-0.5",
                    OnPointerDown = e => e.StopPropagation(),
                    Children = winActions,
                },
            ],
        };
        titleBar.Attributes["data-slot"] = "arc-dock-mdi-titlebar";

        Node? bodyContent = pane.ResolveContent();
        var body = new Div
        {
            Class = "relative flex min-h-0 min-w-0 flex-1 flex-col overflow-auto bg-surface p-2.5",
            Children = bodyContent is not null
                ? [bodyContent]
                : [new UIText(pane.Title) { Class = "text-xs text-muted" }],
        };
        body.Attributes["data-slot"] = "arc-dock-mdi-body";

        var winChildren = new NodeList(3) { titleBar, body };
        if (!IsLocked && !maximized)
        {
            var grip = new Div
            {
                Class = "absolute right-0 bottom-0 z-10 size-3.5 rounded-br-panel bg-transparent hover:bg-accent/40 transition-colors select-none",
                Style = "cursor: nwse-resize; touch-action: none;",
                OnPointerDown = e => BeginResize(e, area, pane, st),
                OnPointerMove = e => UpdateResize(e, area, pane.Id),
                OnPointerUp = e => EndResize(e, area),
                OnPointerCancel = _ => CancelResize(area),
            };
            grip.Attributes["data-slot"] = "arc-dock-mdi-resize";
            grip.Attributes["aria-label"] = "Resize " + pane.Title;
            winChildren.Add(grip);
        }

        string posStyle = maximized
            ? FormattableString.Invariant($"left: 0px; top: 0px; right: 0px; bottom: 0px; z-index: {zIndex};")
            : FormattableString.Invariant(
                $"left: {st.X:0.#}px; top: {st.Y:0.#}px; width: {st.Width:0.#}px; height: {st.Height:0.#}px; z-index: {zIndex};");

        var win = new Div
        {
            Key = "mdi-" + pane.Id,
            Ref = GetWindowRef(pane.Id),
            Role = Role.Dialog,
            Style = posStyle,
            Class = ArcDockParts.Cn(
                "absolute flex flex-col overflow-hidden rounded-panel border bg-surface shadow-raised text-foreground",
                isActive ? "border-accent ring-1 ring-accent/40" : "border-border-strong"),
            OnPointerDown = _ =>
            {
                area.BringMdiWindowToFront(pane.Id);
                BumpTick();
            },
            Children = winChildren,
        };
        win.Attributes["data-slot"] = "arc-dock-mdi-window";
        win.Attributes["data-pane-id"] = pane.Id;
        win.Attributes["data-active"] = isActive ? "true" : "false";
        win.Attributes["data-maximized"] = maximized ? "true" : "false";
        win.Attributes["data-minimized"] = "false";
        win.Attributes["aria-label"] = pane.Title;
        return win;
    }

    private Node BuildMinimizeBar(DockDocumentArea area, List<(DockPane Pane, DockMdiWindowState State)> minimized)
    {
        var items = new NodeList(minimized.Count);
        for (int i = 0; i < minimized.Count; i++)
        {
            var pane = minimized[i].Pane;
            var chip = new UIButton
            {
                Key = "mdi-min-" + pane.Id,
                Class = "inline-flex h-6 max-w-[180px] items-center gap-1.5 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground transition-colors outline-none cursor-pointer hover:border-accent hover:bg-accent-subtle/40 focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = e =>
                {
                    if (e.DefaultPrevented) return;
                    area.RestoreMdiWindow(pane.Id);
                    area.BringMdiWindowToFront(pane.Id);
                    BumpTick();
                },
                Children =
                [
                    ArcDockParts.Glyph(ArcIcons.Maximize2, "size-3 shrink-0 text-muted pointer-events-none"),
                    new UIText(pane.Title) { Class = "truncate" },
                ],
            };
            chip.Attributes["type"] = "button";
            chip.Attributes["data-slot"] = "arc-dock-mdi-minimized-item";
            chip.Attributes["data-pane-id"] = pane.Id;
            chip.Attributes["aria-label"] = "Restore " + pane.Title;
            items.Add(chip);
        }

        var bar = new Div
        {
            Role = Role.Toolbar,
            Class = "flex h-8 shrink-0 items-center gap-1.5 overflow-x-auto border-t border-border bg-surface-muted/80 px-2",
            Children = items,
        };
        bar.Attributes["data-slot"] = "arc-dock-mdi-minimize-bar";
        bar.Attributes["aria-label"] = "Minimized documents";
        return bar;
    }

    private (double Width, double Height) GetStageSize()
    {
        if (_stageRef.Current is { IsAttached: true } stage)
        {
            var r = stage.BoundingRect;
            if (r.IsFinite && r.Width > 0 && r.Height > 0)
            {
                return (r.Width, r.Height);
            }
        }
        return (960.0, 600.0);
    }

    private void BeginMove(PointerEvent e, DockDocumentArea area, DockPane pane, DockMdiWindowState st)
    {
        if (IsLocked || st.IsMaximized || e.Button != PointerButtons.Left || e.CurrentTarget is not { } bar)
        {
            return;
        }
        e.PreventDefault();
        e.StopPropagation();
        area.BringMdiWindowToFront(pane.Id);
        _hasPendingMove = false;
        _moveDrag.Begin(bar, e, (pane.Id, st.X, st.Y));
    }

    private void UpdateMove(PointerEvent e, DockDocumentArea area, string paneId)
    {
        if (!_moveDrag.IsActiveFor(e) || !string.Equals(_moveDrag.State.PaneId, paneId, StringComparison.Ordinal))
        {
            return;
        }
        var (_, startX, startY) = _moveDrag.State;
        double nextX = Math.Max(0.0, startX + (e.Position.X - _moveDrag.StartPosition.X));
        double nextY = Math.Max(0.0, startY + (e.Position.Y - _moveDrag.StartPosition.Y));
        var st = area.GetMdiState(paneId);
        if (st is not null)
        {
            st.X = nextX;
            st.Y = nextY;
        }
        _hasPendingMove = true;
        if (_windowRefs.TryGetValue(paneId, out var r) && r.Current is { IsAttached: true } el)
        {
            el.SetStyleOverrides([
                new("left", FormattableString.Invariant($"{nextX:0.#}px")),
                new("top", FormattableString.Invariant($"{nextY:0.#}px")),
            ]);
        }
    }

    private void EndMove(PointerEvent e, DockDocumentArea area)
    {
        var state = _moveDrag.State;
        if (!_moveDrag.EndIfMatches(e)) return;
        bool commit = _hasPendingMove;
        _hasPendingMove = false;
        ClearOverrides(state.PaneId);
        if (commit && area.GetMdiState(state.PaneId) is { } st)
        {
            area.SetMdiWindowBounds(state.PaneId, st.X, st.Y, st.Width, st.Height, notify: true);
            BumpTick();
        }
    }

    private void CancelMove(DockDocumentArea area)
    {
        var state = _moveDrag.State;
        if (!_moveDrag.End()) return;
        bool revert = _hasPendingMove;
        _hasPendingMove = false;
        ClearOverrides(state.PaneId);
        if (revert && area.GetMdiState(state.PaneId) is { } st)
        {
            area.SetMdiWindowBounds(state.PaneId, state.StartX, state.StartY, st.Width, st.Height, notify: false);
            BumpTick();
        }
    }

    private void BeginResize(PointerEvent e, DockDocumentArea area, DockPane pane, DockMdiWindowState st)
    {
        if (IsLocked || st.IsMaximized || e.Button != PointerButtons.Left || e.CurrentTarget is not { } grip)
        {
            return;
        }
        e.PreventDefault();
        e.StopPropagation();
        _hasPendingResize = false;
        _resizeDrag.Begin(grip, e, (pane.Id, st.Width, st.Height));
    }

    private void UpdateResize(PointerEvent e, DockDocumentArea area, string paneId)
    {
        if (!_resizeDrag.IsActiveFor(e) || !string.Equals(_resizeDrag.State.PaneId, paneId, StringComparison.Ordinal))
        {
            return;
        }
        var (_, startW, startH) = _resizeDrag.State;
        double nextW = Math.Max(DockMdiWindowState.MinWidth, startW + (e.Position.X - _resizeDrag.StartPosition.X));
        double nextH = Math.Max(DockMdiWindowState.MinHeight, startH + (e.Position.Y - _resizeDrag.StartPosition.Y));
        var st = area.GetMdiState(paneId);
        if (st is not null)
        {
            st.Width = nextW;
            st.Height = nextH;
        }
        _hasPendingResize = true;
        if (_windowRefs.TryGetValue(paneId, out var r) && r.Current is { IsAttached: true } el)
        {
            el.SetStyleOverrides([
                new("width", FormattableString.Invariant($"{nextW:0.#}px")),
                new("height", FormattableString.Invariant($"{nextH:0.#}px")),
            ]);
        }
    }

    private void EndResize(PointerEvent e, DockDocumentArea area)
    {
        var state = _resizeDrag.State;
        if (!_resizeDrag.EndIfMatches(e)) return;
        bool commit = _hasPendingResize;
        _hasPendingResize = false;
        ClearOverrides(state.PaneId);
        if (commit && area.GetMdiState(state.PaneId) is { } st)
        {
            area.SetMdiWindowBounds(state.PaneId, st.X, st.Y, st.Width, st.Height, notify: true);
            BumpTick();
        }
    }

    private void CancelResize(DockDocumentArea area)
    {
        var state = _resizeDrag.State;
        if (!_resizeDrag.End()) return;
        bool revert = _hasPendingResize;
        _hasPendingResize = false;
        ClearOverrides(state.PaneId);
        if (revert && area.GetMdiState(state.PaneId) is { } st)
        {
            area.SetMdiWindowBounds(state.PaneId, st.X, st.Y, state.StartW, state.StartH, notify: false);
            BumpTick();
        }
    }

    private void ClearOverrides(string paneId)
    {
        if (!string.IsNullOrEmpty(paneId) && _windowRefs.TryGetValue(paneId, out var r) && r.Current is { } el)
        {
            el.SetStyleOverride("left", null);
            el.SetStyleOverride("top", null);
            el.SetStyleOverride("width", null);
            el.SetStyleOverride("height", null);
        }
    }

    private void ClearAllOverrides()
    {
        foreach (var kv in _windowRefs)
        {
            if (kv.Value.Current is { } el)
            {
                el.SetStyleOverride("left", null);
                el.SetStyleOverride("top", null);
                el.SetStyleOverride("width", null);
                el.SetStyleOverride("height", null);
            }
        }
    }

    private void BumpTick() => _mdiTick.Value = _mdiTick.Peek() + 1;
}
