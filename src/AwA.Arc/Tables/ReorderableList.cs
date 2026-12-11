using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Motion;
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
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "RowFlipAnimator is disposed in Component.OnUnmount.")]
public sealed partial class ReorderableList : Component
{
    private readonly record struct RowMetrics(double Top, double Height, double CenterY);

    private const double RowDragThresholdPx = 4.0;

    private readonly State<ReorderableListItem[]?> _internalItems = new((ReorderableListItem[]?)null);
    private readonly State<int> _draggingIndex = new(-1);
    private readonly State<int> _dropTargetIndex = new(-1);
    private readonly Ref<Element> _listRef = new();
    private readonly RowFlipAnimator _flip = new();

    private double _dragOffsetY;
    private string? _draggingItemId;
    private long _dragPointerId = -1;
    private int _pendingDragIndex = -1;
    private double _dragStartPointerY;
    private double _listTopAtStart;
    private double _dragStepY = 60.0;
    private double _dragRowHeight = 54.0;
    private RowMetrics[] _rowMetrics = Array.Empty<RowMetrics>();
    private string _lastOrderKey = "";
    private int _buildCount;

    internal int BuildCount => _buildCount;
    internal bool IsFlipAnimating => _flip.IsAnimating;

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
        if (_dragPointerId >= 0)
        {
            _listRef.Current?.ReleasePointerCapture(_dragPointerId);
        }
        _dragPointerId = -1;
        _pendingDragIndex = -1;
        _draggingItemId = null;
        _rowMetrics = Array.Empty<RowMetrics>();
        _flip.Dispose();
    }

    protected override Node Build()
    {
        _buildCount++;
        var items = ResolveItems();
        int dragIdx = Disabled ? -1 : _draggingIndex.Value;
        int dropIdx = Disabled ? -1 : _dropTargetIndex.Value;
        double dragOffsetY = dragIdx >= 0 ? _dragOffsetY : 0.0;
        bool isActiveDrag = dragIdx >= 0 && dragIdx < items.Count && dropIdx >= 0 && dropIdx < items.Count;

        // Track rows for zero-rebuild 60Hz FLIP spring glide on MoveItem, Alt+Arrow, external reorders, and drag drop
        string orderKey = BuildOrderKey(items);
        if (!isActiveDrag && _lastOrderKey.Length > 0 && !string.Equals(_lastOrderKey, orderKey, StringComparison.Ordinal))
        {
            _flip.CaptureBeforeReorder(_listRef.Current);
        }
        _lastOrderKey = orderKey;
        _flip.BeginBuild(isAbsolutePositioned: false);

        var rows = new NodeList(items.Count + (isActiveDrag ? 1 : 0));

        if (isActiveDrag && dropIdx < _rowMetrics.Length)
        {
            double slotTop = _rowMetrics[dropIdx].Top - _listTopAtStart;
            double slotH = _dragRowHeight > 1.0 ? _dragRowHeight : _rowMetrics[dropIdx].Height;
            var dropSlot = new Div
            {
                Key = "__arc-reorder-drop-slot",
                Class = "pointer-events-none absolute top-0 right-2.5 left-2.5 z-0 rounded-control border border-dashed border-accent/45 bg-accent-subtle/25 transition-transform duration-[467ms] ease-[var(--ease-arc-snappy)]",
                Style = FormattableString.Invariant($"height: {slotH:0.##}px; transform: translate3d(0, {slotTop:0.##}px, 0);"),
            };
            dropSlot.Attributes["data-slot"] = "arc-reorder-drop-slot";
            dropSlot.Attributes["aria-hidden"] = "true";
            rows.Add(dropSlot);
        }

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            int idx = i;
            bool isDragging = isActiveDrag && idx == dragIdx;
            bool rowDisabled = Disabled || item.Disabled;
            bool canMoveUp = !rowDisabled && idx > 0 && !items[idx - 1].Disabled;
            bool canMoveDown = !rowDisabled && idx < items.Count - 1 && !items[idx + 1].Disabled;

            double translateY = 0.0;
            if (isDragging)
            {
                translateY = dragOffsetY;
            }
            else if (isActiveDrag)
            {
                if (dragIdx < dropIdx && idx > dragIdx && idx <= dropIdx)
                {
                    translateY = -_dragStepY;
                }
                else if (dragIdx > dropIdx && idx >= dropIdx && idx < dragIdx)
                {
                    translateY = _dragStepY;
                }
            }

            var handle = new Div
            {
                Class = ArcParts.Cn(
                    "inline-flex size-7 shrink-0 items-center justify-center rounded-control text-muted transition-colors",
                    rowDisabled
                        ? "opacity-40 cursor-not-allowed"
                        : isDragging
                            ? "cursor-grabbing bg-accent-subtle/60 text-accent"
                            : "cursor-grab hover:bg-surface-muted hover:text-foreground"),
                OnPointerDown = e =>
                {
                    if (!rowDisabled) BeginPointerDrag(e, idx, items, immediate: true);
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
                    disabled: !canMoveUp);
                moveUp.OnPointerDown = e => e.StopPropagation();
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
                    disabled: !canMoveDown);
                moveDown.OnPointerDown = e => e.StopPropagation();
                moveDown.Attributes["data-slot"] = "arc-reorder-down";

                rowChildren.Add(new Div
                {
                    Class = "flex shrink-0 items-center gap-0.5",
                    Children = [moveUp, moveDown],
                });
            }

            string? rowTransformStyle = isDragging
                ? FormattableString.Invariant($"transform: translate3d(0, {translateY:0.##}px, 0) scale(1.015); z-index: 20;")
                : isActiveDrag
                    ? FormattableString.Invariant($"transform: translate3d(0, {translateY:0.##}px, 0); z-index: 1;")
                    : null;

            _flip.RegisterRow(item.Id, idx * _dragStepY);
            var row = new Div
            {
                Key = item.Id,
                Ref = _flip.GetRowRef(item.Id),
                Role = Role.ListItem,
                TabIndex = rowDisabled ? -1 : 0,
                Class = ArcParts.Cn(
                    "relative flex w-full items-center gap-2.5 rounded-control border px-2.5 py-2 select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isDragging
                        ? "border-accent bg-surface-raised shadow-floating ring-1 ring-accent/25 cursor-grabbing"
                        : isActiveDrag
                            ? "border-border-subtle bg-surface transition-transform duration-[467ms] ease-[var(--ease-arc-snappy)]"
                            : rowDisabled
                                ? "border-border-subtle bg-surface-muted/40 opacity-75"
                                : "border-border-subtle bg-surface transition-colors hover:border-border hover:bg-surface-muted/40 cursor-grab"),
                Style = rowTransformStyle,
                OnPointerDown = e =>
                {
                    if (!rowDisabled) BeginPointerDrag(e, idx, items, immediate: false);
                },
                OnKeyDown = e =>
                {
                    if (e.Key == "Escape" && _draggingIndex.Peek() >= 0)
                    {
                        e.PreventDefault();
                        CancelDrag();
                        return;
                    }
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
            if (isActiveDrag && idx == dropIdx) row.Attributes["data-drop-target"] = "true";
            rows.Add(row);
        }

        var list = new Div
        {
            Ref = _listRef,
            Role = Role.List,
            AriaLabel = AriaLabel ?? "Reorderable list",
            OnPointerMove = e =>
            {
                if (_dragPointerId == e.PointerId)
                {
                    HandlePointerMove(e, items);
                }
            },
            OnPointerUp = e =>
            {
                if (_dragPointerId == e.PointerId)
                {
                    HandlePointerUp(e, items);
                }
            },
            OnPointerCancel = e =>
            {
                if (_dragPointerId == e.PointerId)
                {
                    CancelDrag();
                }
            },
            Children = rows,
        };

        if (!isActiveDrag)
        {
            _flip.EndBuild(Root, _listRef.Current, ArcThemeManager.MotionLevel);
        }

        return ArcParts.Style(
            list,
            "arc-reorderable-list",
            ArcParts.Cn(
                "relative flex w-full flex-col gap-1.5 rounded-panel border border-border bg-surface p-2.5 shadow-resting select-none",
                isActiveDrag ? "cursor-grabbing" : null),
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

    private void BeginPointerDrag(PointerEvent e, int index, IReadOnlyList<ReorderableListItem> items, bool immediate)
    {
        if (Disabled || index < 0 || index >= items.Count || items[index].Disabled) return;
        if (e.Button != PointerButtons.Left && e.PointerType == PointerType.Mouse) return;

        // If the handle already started the drag on this pointerdown, ignore the bubbled row handler.
        if (_dragPointerId == e.PointerId) return;

        e.StopPropagation();
        e.PreventDefault();

        if (e.CurrentTarget is { IsFocusable: true } focusableRow)
        {
            focusableRow.Focus();
        }

        var captureHost = _listRef.Current ?? e.CurrentTarget;
        captureHost?.SetPointerCapture(e.PointerId);

        _dragPointerId = e.PointerId;
        _dragStartPointerY = e.Position.Y;
        SnapshotRowGeometry(items.Count);

        if (immediate)
        {
            _flip.Cancel();
            _pendingDragIndex = -1;
            _draggingItemId = items[index].Id;
            _dragOffsetY = 0.0;
            _draggingIndex.Value = index;
            _dropTargetIndex.Value = index;
        }
        else
        {
            _pendingDragIndex = index;
        }
    }

    private void SnapshotRowGeometry(int count)
    {
        var listEl = _listRef.Current;
        if (listEl is not { IsAttached: true } || count <= 0)
        {
            _rowMetrics = Array.Empty<RowMetrics>();
            _listTopAtStart = 0.0;
            _dragStepY = 60.0;
            _dragRowHeight = 54.0;
            return;
        }

        var listRect = listEl.GetBoundingClientRect();
        _listTopAtStart = listRect.Y;

        var metrics = new RowMetrics[count];
        int found = 0;
        var children = listEl.Children;
        for (int i = 0; i < children.Count && found < count; i++)
        {
            var child = children[i];
            if (!string.Equals(child.GetAttribute("data-slot"), "arc-reorder-item", StringComparison.Ordinal))
            {
                continue;
            }
            var r = child.GetBoundingClientRect();
            metrics[found++] = new RowMetrics(r.Y, r.Height, r.Y + r.Height * 0.5);
        }

        if (found == count && metrics[0].Height > 1.0)
        {
            _rowMetrics = metrics;
            _dragRowHeight = metrics[0].Height;
            _dragStepY = count >= 2 && metrics[1].Top > metrics[0].Top
                ? metrics[1].Top - metrics[0].Top
                : metrics[0].Height + 6.0;
            return;
        }

        // Fallback to uniform slots inside list content box
        double pad = 10.0;
        double innerH = Math.Max(count * 48.0, listRect.Height - pad * 2.0);
        double step = innerH / count;
        double rowH = Math.Max(24.0, step - 6.0);
        for (int i = 0; i < count; i++)
        {
            double top = listRect.Y + pad + i * step;
            metrics[i] = new RowMetrics(top, rowH, top + rowH * 0.5);
        }
        _rowMetrics = metrics;
        _dragRowHeight = rowH;
        _dragStepY = step;
    }

    private void HandlePointerMove(PointerEvent e, IReadOnlyList<ReorderableListItem> items)
    {
        int dragIdx = _draggingIndex.Peek();
        if (dragIdx < 0)
        {
            if (_pendingDragIndex < 0 || _pendingDragIndex >= items.Count) return;
            if (Math.Abs(e.Position.Y - _dragStartPointerY) < RowDragThresholdPx) return;

            _flip.Cancel();
            dragIdx = _pendingDragIndex;
            _pendingDragIndex = -1;
            _draggingItemId = items[dragIdx].Id;
            _dragOffsetY = 0.0;
            _draggingIndex.Value = dragIdx;
            _dropTargetIndex.Value = dragIdx;
        }

        if (items.Count <= 1 || dragIdx < 0 || dragIdx >= items.Count) return;

        GetUnlockedBounds(items, dragIdx, out int minAllowed, out int maxAllowed);

        double rawDeltaY = e.Position.Y - _dragStartPointerY;
        double clampedDeltaY = rawDeltaY;

        if (_rowMetrics.Length == items.Count)
        {
            double minDelta = _rowMetrics[minAllowed].Top - _rowMetrics[dragIdx].Top - 10.0;
            double maxDelta = _rowMetrics[maxAllowed].Top - _rowMetrics[dragIdx].Top + 10.0;
            clampedDeltaY = Math.Clamp(rawDeltaY, minDelta, maxDelta);

            double dragCenterY = _rowMetrics[dragIdx].CenterY + clampedDeltaY;
            int target = dragIdx;
            if (dragCenterY < _rowMetrics[dragIdx].CenterY)
            {
                for (int i = dragIdx - 1; i >= minAllowed; i--)
                {
                    if (dragCenterY < _rowMetrics[i].CenterY)
                    {
                        target = i;
                    }
                    else
                    {
                        break;
                    }
                }
            }
            else if (dragCenterY > _rowMetrics[dragIdx].CenterY)
            {
                for (int i = dragIdx + 1; i <= maxAllowed; i++)
                {
                    if (dragCenterY > _rowMetrics[i].CenterY)
                    {
                        target = i;
                    }
                    else
                    {
                        break;
                    }
                }
            }

            if (Math.Abs(_dragOffsetY - clampedDeltaY) > 0.25)
            {
                _dragOffsetY = clampedDeltaY;
                ApplyDraggedRowTransform(items[dragIdx].Id, clampedDeltaY);
            }
            if (_dropTargetIndex.Peek() != target)
            {
                _dropTargetIndex.Value = target;
            }
            return;
        }

        // Fallback when row metrics are unavailable
        if (_listRef.Current is not { IsAttached: true } listEl) return;
        var rect = listEl.GetBoundingClientRect();
        if (rect.Height <= 1f) return;
        double rel = Math.Clamp((e.Position.Y - rect.Y) / rect.Height, 0.0, 0.9999);
        int fallbackTarget = Math.Clamp((int)(rel * items.Count), minAllowed, maxAllowed);
        _dragOffsetY = clampedDeltaY;
        ApplyDraggedRowTransform(items[dragIdx].Id, clampedDeltaY);
        if (_dropTargetIndex.Peek() != fallbackTarget)
        {
            _dropTargetIndex.Value = fallbackTarget;
        }
    }

    private void ApplyDraggedRowTransform(string itemId, double offsetY)
    {
        if (_flip.GetRowRef(itemId).Current is { IsAttached: true } el)
        {
            el.SetStyleOverride("transform", FormattableString.Invariant($"translate3d(0, {offsetY:0.##}px, 0) scale(1.015)"));
        }
    }

    private void ClearDraggedRowOverride()
    {
        if (_draggingItemId is { Length: > 0 } id && _flip.GetRowRef(id).Current is { IsAttached: true } el)
        {
            el.SetStyleOverride("transform", null);
        }
    }

    private static string BuildOrderKey(IReadOnlyList<ReorderableListItem> items)
    {
        if (items.Count == 0) return "";
        if (items.Count == 1) return items[0].Id;
        var sb = new System.Text.StringBuilder(items.Count * 10);
        for (int i = 0; i < items.Count; i++)
        {
            if (i > 0) sb.Append('\x1f');
            sb.Append(items[i].Id);
        }
        return sb.ToString();
    }

    private void HandlePointerUp(PointerEvent e, IReadOnlyList<ReorderableListItem> items)
    {
        long pointerId = _dragPointerId;
        int from = _draggingIndex.Peek();
        int to = _dropTargetIndex.Peek();

        // Capture visual positions (including the dragged row's live transform & displaced siblings)
        // before releasing drag state so drop glides smoothly onto final slots via FLIP!
        if (from >= 0)
        {
            _flip.CaptureBeforeReorder(_listRef.Current, fadeNewRows: false, includeTransforms: true);
        }

        ReleaseDragState(pointerId);

        if (from >= 0 && to >= 0 && from != to)
        {
            MoveItemCore(items, from, to, captureBefore: false);
        }
    }

    private void CancelDrag()
    {
        bool wasDragging = _draggingIndex.Peek() >= 0;
        if (wasDragging)
        {
            _flip.CaptureBeforeReorder(_listRef.Current, fadeNewRows: false, includeTransforms: true);
        }
        ReleaseDragState(_dragPointerId);
    }

    private void ReleaseDragState(long pointerId)
    {
        if (pointerId >= 0)
        {
            _listRef.Current?.ReleasePointerCapture(pointerId);
        }
        ClearDraggedRowOverride();
        _dragPointerId = -1;
        _pendingDragIndex = -1;
        _draggingItemId = null;
        _dragOffsetY = 0.0;
        _rowMetrics = Array.Empty<RowMetrics>();
        if (_draggingIndex.Peek() != -1) _draggingIndex.Value = -1;
        if (_dropTargetIndex.Peek() != -1) _dropTargetIndex.Value = -1;
    }

    private static void GetUnlockedBounds(IReadOnlyList<ReorderableListItem> items, int index, out int minAllowed, out int maxAllowed)
    {
        minAllowed = index;
        while (minAllowed > 0 && !items[minAllowed - 1].Disabled)
        {
            minAllowed--;
        }
        maxAllowed = index;
        while (maxAllowed < items.Count - 1 && !items[maxAllowed + 1].Disabled)
        {
            maxAllowed++;
        }
    }

    private static bool CanMoveRange(IReadOnlyList<ReorderableListItem> items, int fromIndex, int toIndex)
    {
        int lo = Math.Min(fromIndex, toIndex);
        int hi = Math.Max(fromIndex, toIndex);
        for (int i = lo; i <= hi; i++)
        {
            if (items[i].Disabled) return false;
        }
        return true;
    }

    /// <summary>Moves an item from <paramref name="fromIndex"/> to <paramref name="toIndex"/>.</summary>
    public void MoveItem(IReadOnlyList<ReorderableListItem> current, int fromIndex, int toIndex)
        => MoveItemCore(current, fromIndex, toIndex, captureBefore: true);

    private void MoveItemCore(IReadOnlyList<ReorderableListItem> current, int fromIndex, int toIndex, bool captureBefore)
    {
        if (Disabled || current is null || fromIndex == toIndex) return;
        if (fromIndex < 0 || fromIndex >= current.Count || toIndex < 0 || toIndex >= current.Count) return;
        if (!CanMoveRange(current, fromIndex, toIndex)) return;

        if (captureBefore)
        {
            _flip.CaptureBeforeReorder(_listRef.Current);
        }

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
