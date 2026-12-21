using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Dock;

/// <summary>
/// Renders a <see cref="DockSplit"/> recursively with proportional flex panes and interactive
/// draggable sash dividers that resize sibling weights live.
/// </summary>
public sealed partial class DockSplitView : Component
{
    private readonly Ref<Element> _containerRef = new();
    private readonly Dictionary<string, Ref<Element>> _slotRefs = new(StringComparer.Ordinal);
    private PointerDragSession<(int DividerIndex, double StartFirstWeight, double StartSecondWeight, double TotalWeight)> _sashDrag;
    private Element? _activeSashElement;
    private DockSplit? _draggingSplit;
    private double _pendingFirstWeight;
    private double _pendingSecondWeight;
    private bool _hasPendingResize;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    /// <summary>Split node rendered by this view.</summary>
    public DockSplit? Split { get; set; }

    /// <summary>Owning workspace.</summary>
    public DockWorkspace? Workspace { get; set; }

    /// <summary>Floating mode propagated to child groups.</summary>
    public DockFloatingMode FloatingMode { get; set; } = DockFloatingMode.Overlay;

    /// <summary>Whether divider resizing and drag operations are locked.</summary>
    public bool IsLocked { get; set; }

    /// <summary>Change revision propagated from <see cref="DockWorkspace.Version"/>.</summary>
    public int Revision { get; set; }

    /// <summary>Fallback content rendered inside an empty <see cref="DockDocumentArea"/>.</summary>
    public Node? EmptyDocumentContent { get; set; }

    /// <summary>Callback returning an element <see cref="Ref{T}"/> for each group (for drag hit-testing).</summary>
    public Func<string, Ref<Element>>? ResolveGroupRef { get; set; }

    /// <summary>Invoked when a tab drag begins.</summary>
    public Action<DockPane, DockGroup, PointerEvent>? OnTabDragStart { get; set; }

    /// <summary>Invoked when a group header drag begins.</summary>
    public Action<DockGroup, PointerEvent>? OnGroupDragStart { get; set; }

    /// <summary>Additional Tailwind classes merged onto the split container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        ClearDragOverrides();
        _sashDrag.End();
        _slotRefs.Clear();
    }

    private Ref<Element> GetSlotRef(string nodeId)
    {
        if (!_slotRefs.TryGetValue(nodeId, out var r))
        {
            r = new Ref<Element>();
            _slotRefs[nodeId] = r;
        }
        return r;
    }

    protected override Node Build()
    {
        _buildCount++;
        var split = Split;
        if (split is null || split.Children.Count == 0)
        {
            return new Div { Class = "hidden" };
        }

        bool horizontal = split.Orientation == DockOrientation.Horizontal;
        var children = split.Children;
        double totalWeight = split.TotalWeight();
        if (totalWeight <= 0) totalWeight = children.Count;

        var items = new NodeList(children.Count * 2 - 1);
        for (int i = 0; i < children.Count; i++)
        {
            var child = children[i];
            double pct = (child.Weight / totalWeight) * 100.0;
            Node renderedChild = RenderDockNode(child);

            var slot = new Div
            {
                Key = "slot-" + child.Id,
                Ref = GetSlotRef(child.Id),
                Class = "flex min-h-0 min-w-0 overflow-hidden",
                Style = FormattableString.Invariant(
                    $"flex: 1 1 {pct:0.###}%; min-width: {(horizontal ? Math.Min(child.MinSize, 120) : 0):0.#}px; min-height: {(!horizontal ? Math.Min(child.MinSize, 80) : 0):0.#}px;"),
                Children = [renderedChild],
            };
            slot.Attributes["data-slot"] = "arc-dock-split-pane";
            slot.Attributes["data-node-id"] = child.Id;
            items.Add(slot);

            if (i < children.Count - 1)
            {
                int dividerIdx = i;
                items.Add(BuildSash(split, dividerIdx, horizontal, isDragging: false));
            }
        }

        var container = new Div
        {
            Ref = _containerRef,
            Children = items,
        };
        container.Attributes["data-split-id"] = split.Id;
        container.Attributes["data-orientation"] = horizontal ? "horizontal" : "vertical";

        return ArcDockParts.Style(
            container,
            "arc-dock-split",
            horizontal
                ? "flex h-full w-full min-h-0 min-w-0 flex-row items-stretch"
                : "flex h-full w-full min-h-0 min-w-0 flex-col items-stretch",
            Class,
            Rest);
    }

    private Node RenderDockNode(DockNode node)
    {
        switch (node)
        {
            case DockSplit childSplit:
                return new DockSplitView
                {
                    Key = childSplit.Id,
                    Split = childSplit,
                    Workspace = Workspace,
                    FloatingMode = FloatingMode,
                    IsLocked = IsLocked,
                    Revision = Revision,
                    EmptyDocumentContent = EmptyDocumentContent,
                    ResolveGroupRef = ResolveGroupRef,
                    OnTabDragStart = OnTabDragStart,
                    OnGroupDragStart = OnGroupDragStart,
                };

            case DockGroup group:
                return new DockGroupView
                {
                    Key = group.Id,
                    Group = group,
                    Workspace = Workspace,
                    FloatingMode = FloatingMode,
                    IsLocked = IsLocked,
                    Revision = Revision,
                    GroupRef = ResolveGroupRef?.Invoke(group.Id),
                    OnTabDragStart = OnTabDragStart,
                    OnGroupDragStart = OnGroupDragStart,
                };

            case DockDocumentArea docArea:
                return RenderDocumentArea(docArea);

            default:
                return new Div { Class = "flex-1" };
        }
    }

    private Node RenderDocumentArea(DockDocumentArea area)
    {
        if (area.LayoutMode == DockDocumentLayoutMode.Mdi)
        {
            return new DockMdiArea
            {
                Key = area.Id,
                DocumentArea = area,
                Workspace = Workspace,
                IsLocked = IsLocked,
                Revision = Revision,
                EmptyDocumentContent = EmptyDocumentContent,
            };
        }

        Node inner;
        if (area.Root is not null)
        {
            inner = RenderDockNode(area.Root);
        }
        else if (EmptyDocumentContent is not null)
        {
            inner = EmptyDocumentContent;
        }
        else
        {
            inner = new Div
            {
                Class = "flex h-full w-full items-center justify-center rounded-panel border border-dashed border-border bg-surface-muted/30 p-6 text-xs text-muted",
                Children = [new AwAUI.UI.Text("No open documents")],
            };
        }

        var wrapper = new Div
        {
            Key = area.Id,
            Class = "flex h-full w-full min-h-0 min-w-0 flex-col overflow-hidden",
            Children = [inner],
        };
        wrapper.Attributes["data-slot"] = "arc-dock-document-area";
        wrapper.Attributes["data-node-id"] = area.Id;
        wrapper.Attributes["data-layout-mode"] = "tabbed";
        return wrapper;
    }

    private Div BuildSash(DockSplit split, int dividerIndex, bool horizontal, bool isDragging)
    {
        var hitArea = new Div
        {
            Class = horizontal
                ? "absolute inset-y-0 -left-1 -right-1 bg-transparent"
                : "absolute inset-x-0 -top-1 -bottom-1 bg-transparent",
            Style = horizontal ? "cursor: col-resize;" : "cursor: row-resize;",
        };
        hitArea.Attributes["aria-hidden"] = "true";

        var sash = new Div
        {
            Key = "sash-" + split.Id + "-" + dividerIndex.ToString(CultureInfo.InvariantCulture),
            Role = Role.Separator,
            TabIndex = IsLocked ? -1 : 0,
            Class = ArcDockParts.Cn(
                "arc-dock-sash relative z-10 shrink-0 select-none outline-none focus-visible:bg-accent",
                horizontal ? "w-1.5 mx-0.5" : "h-1.5 my-0.5",
                isDragging ? "bg-accent" : "bg-transparent hover:bg-border-strong"),
            Style = "touch-action: none; " + (IsLocked ? "" : horizontal ? "cursor: col-resize;" : "cursor: row-resize;"),
            OnPointerDown = e => BeginSashDrag(e, split, dividerIndex),
            OnPointerMove = e => UpdateSashDrag(e, split, horizontal),
            OnPointerUp = e => EndSashDrag(e),
            OnPointerCancel = _ => CancelSashDrag(),
            OnKeyDown = e => HandleSashKeyDown(e, split, dividerIndex, horizontal),
            Children = [hitArea],
        };
        sash.Attributes["data-slot"] = "arc-dock-sash";
        sash.Attributes["data-divider-index"] = dividerIndex.ToString(CultureInfo.InvariantCulture);
        sash.Attributes["aria-orientation"] = horizontal ? "vertical" : "horizontal";
        sash.Attributes["aria-label"] = "Resize dock split";
        return sash;
    }

    private void BeginSashDrag(PointerEvent e, DockSplit split, int dividerIndex)
    {
        if (IsLocked || e.DefaultPrevented || e.Button != PointerButtons.Left || e.CurrentTarget is not { } handle)
        {
            return;
        }
        if (dividerIndex < 0 || dividerIndex >= split.Children.Count - 1)
        {
            return;
        }

        e.PreventDefault();
        e.StopPropagation();
        double w1 = split.Children[dividerIndex].Weight;
        double w2 = split.Children[dividerIndex + 1].Weight;
        double total = split.TotalWeight();
        _sashDrag.Begin(handle, e, (dividerIndex, w1, w2, total));
        _draggingSplit = split;
        _activeSashElement = handle;
        _pendingFirstWeight = w1;
        _pendingSecondWeight = w2;
        _hasPendingResize = false;
        handle.SetAttributeOverride("data-dragging", "true");
        handle.SetStyleOverride("background-color", "var(--arc-accent)");
    }

    private void UpdateSashDrag(PointerEvent e, DockSplit split, bool horizontal)
    {
        if (!_sashDrag.IsActiveFor(e) || _containerRef.Current is not { } container)
        {
            return;
        }
        var rect = container.BoundingRect;
        float extent = horizontal ? rect.Width : rect.Height;
        if (!(extent > 1f))
        {
            return;
        }

        var (idx, startW1, startW2, total) = _sashDrag.State;
        if (idx < 0 || idx >= split.Children.Count - 1)
        {
            return;
        }

        float deltaPx = horizontal
            ? e.Position.X - _sashDrag.StartPosition.X
            : e.Position.Y - _sashDrag.StartPosition.Y;

        double deltaWeight = (deltaPx / extent) * total;
        double pair = startW1 + startW2;
        double minWeight = Math.Min(pair * 0.45, Math.Max(0.02, total * 0.06));
        double nextW1 = Math.Clamp(startW1 + deltaWeight, minWeight, pair - minWeight);
        double nextW2 = pair - nextW1;

        var firstChild = split.Children[idx];
        var secondChild = split.Children[idx + 1];
        firstChild.Weight = nextW1;
        secondChild.Weight = nextW2;
        _pendingFirstWeight = nextW1;
        _pendingSecondWeight = nextW2;
        _hasPendingResize = true;

        double safeTotal = total > 0 ? total : split.Children.Count;
        double pct1 = (nextW1 / safeTotal) * 100.0;
        double pct2 = (nextW2 / safeTotal) * 100.0;
        if (_slotRefs.TryGetValue(firstChild.Id, out var firstRef) && firstRef.Current is { IsAttached: true } firstEl)
        {
            firstEl.SetStyleOverride("flex", FormattableString.Invariant($"1 1 {pct1:0.###}%"));
        }
        if (_slotRefs.TryGetValue(secondChild.Id, out var secondRef) && secondRef.Current is { IsAttached: true } secondEl)
        {
            secondEl.SetStyleOverride("flex", FormattableString.Invariant($"1 1 {pct2:0.###}%"));
        }
    }

    private void EndSashDrag(PointerEvent e)
    {
        var state = _sashDrag.State;
        if (_sashDrag.EndIfMatches(e))
        {
            var split = _draggingSplit;
            bool commit = _hasPendingResize;
            double w1 = _pendingFirstWeight;
            double w2 = _pendingSecondWeight;
            ClearDragOverrides();
            if (commit && split is not null)
            {
                split.ResizeChildren(state.DividerIndex, w1, state.DividerIndex + 1, w2);
            }
        }
    }

    private void CancelSashDrag()
    {
        var state = _sashDrag.State;
        if (_sashDrag.End())
        {
            var split = _draggingSplit;
            bool revert = _hasPendingResize;
            ClearDragOverrides();
            if (revert && split is not null)
            {
                split.ResizeChildren(state.DividerIndex, state.StartFirstWeight, state.DividerIndex + 1, state.StartSecondWeight);
            }
        }
    }

    private void ClearDragOverrides()
    {
        if (_activeSashElement is { } sashEl)
        {
            sashEl.SetStyleOverride("background-color", null);
            sashEl.SetAttributeOverride("data-dragging", null);
            _activeSashElement = null;
        }
        if (_draggingSplit is { } split)
        {
            for (int i = 0; i < split.Children.Count; i++)
            {
                if (_slotRefs.TryGetValue(split.Children[i].Id, out var r))
                {
                    r.Current?.SetStyleOverride("flex", null);
                }
            }
            _draggingSplit = null;
        }
        _hasPendingResize = false;
    }

    private void HandleSashKeyDown(KeyEvent e, DockSplit split, int dividerIndex, bool horizontal)
    {
        if (IsLocked || e.DefaultPrevented)
        {
            return;
        }
        double step = (e.Modifiers & KeyModifiers.Shift) != 0 ? 0.1 : 0.03;
        double delta = e.Key switch
        {
            "ArrowLeft" when horizontal => -step,
            "ArrowRight" when horizontal => step,
            "ArrowUp" when !horizontal => -step,
            "ArrowDown" when !horizontal => step,
            _ => 0,
        };
        if (Math.Abs(delta) > 0)
        {
            e.PreventDefault();
            split.ResizeDivider(dividerIndex, delta);
        }
    }
}
