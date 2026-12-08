using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Item model for <see cref="ReorderableList"/>.</summary>
public sealed record ReorderableListItem(
    string Id,
    string Title,
    string? Subtitle = null,
    string? Badge = null,
    SvgDocument? Icon = null,
    bool Disabled = false);

/// <summary>
/// Interactive reorderable list supporting pointer drag-and-drop, keyboard Alt+Arrow reordering,
/// and accessible move-up / move-down controls.
/// </summary>
public sealed partial class ReorderableList : Component
{
    private readonly State<ReorderableListItem[]?> _internalItems = new((ReorderableListItem[]?)null);
    private readonly State<int> _draggingIndex = new(-1);
    private readonly State<int> _dropTargetIndex = new(-1);
    private readonly Ref<Element> _listRef = new();
    private long _dragPointerId = -1;

    /// <summary>Items to display. When <see cref="ItemsChanged"/> is provided, acts as controlled or updates via callback.</summary>
    public IReadOnlyList<ReorderableListItem> Items { get; set; } = Array.Empty<ReorderableListItem>();

    /// <summary>Invoked with the updated list order after any reorder operation.</summary>
    public Action<IReadOnlyList<ReorderableListItem>>? ItemsChanged { get; set; }

    /// <summary>Invoked with <c>(fromIndex, toIndex)</c> whenever an item is moved.</summary>
    public Action<int, int>? OnReorder { get; set; }

    /// <summary>Shows compact up/down buttons on each row for pointer &amp; assistive reordering (default true).</summary>
    public bool ShowMoveButtons { get; set; } = true;

    /// <summary>Disables all drag and keyboard reordering.</summary>
    public bool Disabled { get; set; }

    /// <summary>Accessible label for the reorderable list.</summary>
    public string? AriaLabel { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root list container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _dragPointerId = -1;
    }

    protected override Node Build()
    {
        var items = ResolveItems();
        int dragIdx = Disabled ? -1 : _draggingIndex.Value;
        int dropIdx = Disabled ? -1 : _dropTargetIndex.Value;

        var rows = new NodeList(items.Count);
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            int idx = i;
            bool isDragging = idx == dragIdx;
            bool isDropBefore = dragIdx >= 0 && dropIdx == idx && dropIdx < dragIdx;
            bool isDropAfter = dragIdx >= 0 && dropIdx == idx && dropIdx > dragIdx;
            bool rowDisabled = Disabled || item.Disabled;

            var handle = new Div
            {
                Class = ArcParts.Cn(
                    "inline-flex size-7 shrink-0 items-center justify-center rounded-control text-muted transition-colors",
                    rowDisabled ? "opacity-40" : "cursor-grab active:cursor-grabbing hover:bg-surface-muted hover:text-foreground"),
                OnPointerDown = e =>
                {
                    if (!rowDisabled) BeginDrag(e, idx);
                },
                Children = [ArcParts.Glyph(ArcIcons.GripVertical, "size-4 pointer-events-none")],
            };
            handle.Attributes["data-slot"] = "arc-reorder-handle";
            handle.Attributes["aria-hidden"] = "true";

            var bodyChildren = new NodeList(2);
            bodyChildren.Add(new UIText(item.Title) { Class = "truncate text-sm font-medium text-foreground" });
            if (!string.IsNullOrEmpty(item.Subtitle))
            {
                bodyChildren.Add(new UIText(item.Subtitle) { Class = "truncate text-xs text-secondary" });
            }

            var rowChildren = new NodeList(5) { handle };
            if (item.Icon is not null)
            {
                rowChildren.Add(ArcParts.Glyph(item.Icon, "size-4 shrink-0 text-secondary pointer-events-none"));
            }
            rowChildren.Add(new Div { Class = "flex min-w-0 flex-1 flex-col", Children = bodyChildren });

            if (!string.IsNullOrEmpty(item.Badge))
            {
                rowChildren.Add(new Span(item.Badge)
                {
                    Class = "inline-flex shrink-0 items-center rounded-pill bg-surface-muted px-2 py-0.5 text-[11px] font-medium text-secondary",
                });
            }

            if (ShowMoveButtons)
            {
                var moveUp = ArcParts.IconButton(
                    ArcIcons.ChevronUp,
                    "Move " + item.Title + " up",
                    e =>
                    {
                        e.StopPropagation();
                        MoveItem(items, idx, idx - 1);
                    },
                    "size-7 rounded-control",
                    disabled: rowDisabled || idx == 0);
                moveUp.Attributes["data-slot"] = "arc-reorder-up";

                var moveDown = ArcParts.IconButton(
                    ArcIcons.ChevronDown,
                    "Move " + item.Title + " down",
                    e =>
                    {
                        e.StopPropagation();
                        MoveItem(items, idx, idx + 1);
                    },
                    "size-7 rounded-control",
                    disabled: rowDisabled || idx == items.Count - 1);
                moveDown.Attributes["data-slot"] = "arc-reorder-down";

                rowChildren.Add(new Div
                {
                    Class = "flex shrink-0 items-center gap-0.5",
                    Children = [moveUp, moveDown],
                });
            }

            var row = new Div
            {
                Key = item.Id,
                Role = Role.ListItem,
                TabIndex = rowDisabled ? -1 : 0,
                Class = ArcParts.Cn(
                    "relative flex w-full items-center gap-2.5 rounded-control border px-2.5 py-2 transition-all outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isDragging
                        ? "border-accent bg-accent-subtle/60 shadow-raised opacity-90"
                        : "border-border-subtle bg-surface hover:border-border hover:bg-surface-muted/40",
                    isDropBefore ? "border-t-2 border-t-accent" : null,
                    isDropAfter ? "border-b-2 border-b-accent" : null),
                OnPointerMove = e =>
                {
                    if (_dragPointerId == e.PointerId && dragIdx >= 0)
                    {
                        UpdateDropTarget(e, items.Count);
                    }
                },
                OnPointerUp = e =>
                {
                    if (_dragPointerId == e.PointerId)
                    {
                        CommitDrag(e, items);
                    }
                },
                OnPointerCancel = e =>
                {
                    if (_dragPointerId == e.PointerId)
                    {
                        CancelDrag(e);
                    }
                },
                OnKeyDown = e =>
                {
                    if (rowDisabled) return;
                    if (e.Key == "ArrowUp" && (e.Modifiers.HasFlag(KeyModifiers.Alt) || e.Modifiers.HasFlag(KeyModifiers.Control)))
                    {
                        e.PreventDefault();
                        MoveItem(items, idx, idx - 1);
                    }
                    else if (e.Key == "ArrowDown" && (e.Modifiers.HasFlag(KeyModifiers.Alt) || e.Modifiers.HasFlag(KeyModifiers.Control)))
                    {
                        e.PreventDefault();
                        MoveItem(items, idx, idx + 1);
                    }
                },
                Children = rowChildren,
            };
            row.Attributes["data-slot"] = "arc-reorder-item";
            row.Attributes["data-item-id"] = item.Id;
            row.Attributes["data-index"] = idx.ToString(CultureInfo.InvariantCulture);
            if (isDragging) row.Attributes["data-dragging"] = "true";
            rows.Add(row);
        }

        var list = new Div
        {
            Ref = _listRef,
            Role = Role.List,
            AriaLabel = AriaLabel ?? "Reorderable list",
            Children = rows,
        };

        return ArcParts.Style(
            list,
            "arc-reorderable-list",
            "flex w-full flex-col gap-1.5 rounded-panel border border-border bg-surface p-2.5 shadow-resting",
            Class,
            Rest);
    }

    private IReadOnlyList<ReorderableListItem> ResolveItems()
    {
        if (ItemsChanged is not null)
        {
            return Items ?? Array.Empty<ReorderableListItem>();
        }
        return _internalItems.Value ?? Items ?? Array.Empty<ReorderableListItem>();
    }

    private void BeginDrag(PointerEvent e, int index)
    {
        if (e.Button != PointerButtons.Left && e.PointerType == PointerType.Mouse) return;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
        _dragPointerId = e.PointerId;
        _draggingIndex.Value = index;
        _dropTargetIndex.Value = index;
    }

    private void UpdateDropTarget(PointerEvent e, int count)
    {
        if (count <= 1 || _listRef.Current is not { IsAttached: true } listEl) return;
        var rect = listEl.GetBoundingClientRect();
        if (rect.Height <= 1f) return;
        double rel = Math.Clamp((e.Position.Y - rect.Y) / rect.Height, 0.0, 0.9999);
        int target = Math.Clamp((int)(rel * count), 0, count - 1);
        if (_dropTargetIndex.Peek() != target)
        {
            _dropTargetIndex.Value = target;
        }
    }

    private void CommitDrag(PointerEvent e, IReadOnlyList<ReorderableListItem> items)
    {
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        int from = _draggingIndex.Peek();
        int to = _dropTargetIndex.Peek();
        _dragPointerId = -1;
        _draggingIndex.Value = -1;
        _dropTargetIndex.Value = -1;

        if (from >= 0 && to >= 0 && from != to)
        {
            MoveItem(items, from, to);
        }
    }

    private void CancelDrag(PointerEvent e)
    {
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        _dragPointerId = -1;
        _draggingIndex.Value = -1;
        _dropTargetIndex.Value = -1;
    }

    /// <summary>Moves an item from <paramref name="fromIndex"/> to <paramref name="toIndex"/>.</summary>
    public void MoveItem(IReadOnlyList<ReorderableListItem> current, int fromIndex, int toIndex)
    {
        if (Disabled || current is null || fromIndex == toIndex) return;
        if (fromIndex < 0 || fromIndex >= current.Count || toIndex < 0 || toIndex >= current.Count) return;

        var next = new ReorderableListItem[current.Count];
        for (int i = 0; i < current.Count; i++) next[i] = current[i];

        var moved = next[fromIndex];
        if (fromIndex < toIndex)
        {
            for (int i = fromIndex; i < toIndex; i++) next[i] = next[i + 1];
        }
        else
        {
            for (int i = fromIndex; i > toIndex; i--) next[i] = next[i - 1];
        }
        next[toIndex] = moved;

        if (ItemsChanged is null)
        {
            _internalItems.Value = next;
        }
        ItemsChanged?.Invoke(next);
        OnReorder?.Invoke(fromIndex, toIndex);
    }
}
