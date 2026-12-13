using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.DataGrid;

public sealed partial class DataGrid
{
    private void HandleCellPointerDown(PointerEvent e, DataGridStore store, DataGridView view, int rowIdx, int colIdx)
    {
        if (e.Button != PointerButtons.Left) return;

        // Commit any open edit in another cell first
        if (_editSession.IsEditing && (_editSession.DisplayRowIndex != rowIdx || _editSession.VisibleColumnIndex != colIdx))
        {
            if (!_editSession.Commit(store, EffectiveCulture).IsValid)
            {
                BumpRevision();
                return;
            }
        }

        var addr = new DataGridCellAddress(rowIdx, colIdx);
        double nowMs = Root?.Clock is { } clk ? clk.Now.TotalMilliseconds : Environment.TickCount64;
        bool isDoubleClick = _lastClickAddr.HasValue && _lastClickAddr.Value == addr && (nowMs - _lastClickMs) < 360.0;
        _lastClickMs = nowMs;
        _lastClickAddr = addr;

        if (isDoubleClick)
        {
            if (_editSession.Begin(store, view, rowIdx, colIdx, initialDraft: null, EffectiveCulture))
            {
                BumpRevision();
            }
            return;
        }

        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        bool ctrl = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;

        if (shift && _selection.ActiveCell.HasValue)
        {
            _selection.ExtendTo(rowIdx, colIdx);
        }
        else
        {
            _selection.SelectCell(rowIdx, colIdx, additive: ctrl);
        }

        _draggingSelection = true;
        _lastDragCell = addr;
        _dragPointerId = e.PointerId;
        OnSelectionChanged?.Invoke(_selection);
        BumpRevision();
    }

    private void HandleCellPointerEnter(int rowIdx, int colIdx)
    {
        var next = new DataGridCellAddress(rowIdx, colIdx);
        if (_draggingFill)
        {
            if (_fillTarget == next) return;
            _fillTarget = next;
            BumpRevision();
            return;
        }
        if (_draggingSelection)
        {
            if (_lastDragCell == next) return;
            _lastDragCell = next;
            _selection.ExtendTo(rowIdx, colIdx);
            OnSelectionChanged?.Invoke(_selection);
            BumpRevision();
        }
    }

    private void BeginFillDrag(PointerEvent e, int rowIdx, int colIdx)
    {
        if (e.Button != PointerButtons.Left) return;
        e.StopPropagation();
        e.PreventDefault();
        _draggingFill = true;
        _fillTarget = new DataGridCellAddress(rowIdx, colIdx);
        _lastDragCell = _fillTarget;
        _dragPointerId = e.PointerId;
        _bodyRef.Current?.SetPointerCapture(e.PointerId);
        BumpRevision();
    }

    private void HandleBodyPointerMove(PointerEvent e, DataGridView view, DataGridViewportLayout layout)
    {
        if ((!_draggingSelection && !_draggingFill) || _dragPointerId != e.PointerId) return;
        if (_bodyRef.Current is not { } bodyEl) return;

        double localX = e.Position.X - bodyEl.BoundingRect.X - GutterWidth;
        double localY = e.Position.Y - bodyEl.BoundingRect.Y;
        int col = layout.ColumnAtX(Math.Max(0.0, localX));
        int bodyLine = layout.RowAtY(Math.Max(0.0, localY));
        if (col < 0 || bodyLine < 0 || bodyLine >= view.BodyLines.Count) return;

        int dispRow = view.BodyLines[bodyLine].DisplayRowIndex;
        if (dispRow < 0 || dispRow >= view.DisplayRows.Count) return;

        var next = new DataGridCellAddress(dispRow, col);
        if (_draggingFill)
        {
            if (_fillTarget == next) return;
            _fillTarget = next;
            BumpRevision();
        }
        else if (_draggingSelection)
        {
            if (_lastDragCell == next) return;
            _lastDragCell = next;
            _selection.ExtendTo(dispRow, col);
            OnSelectionChanged?.Invoke(_selection);
            BumpRevision();
        }
    }

    private void EndPointerInteractions(PointerEvent e, DataGridStore store, DataGridView view)
    {
        if (!_draggingFill && !_draggingSelection && _dragPointerId != e.PointerId) return;

        if (_draggingFill && _fillTarget.HasValue && _selection.PrimaryRange is { } srcRange)
        {
            DataGridCellRange dstRange = DataGridFillSeries.ComputeAxisLockedBounds(srcRange, _fillTarget.Value);
            int filled = store.FillRange(view, srcRange, dstRange);
            if (filled > 0)
            {
                _selection.SelectRange(dstRange);
                _statusMessage.Value = $"Filled {filled} cell(s)";
                OnSelectionChanged?.Invoke(_selection);
            }
        }

        if (_dragPointerId == e.PointerId)
        {
            _bodyRef.Current?.ReleasePointerCapture(e.PointerId);
            _dragPointerId = null;
        }
        _draggingSelection = false;
        _draggingFill = false;
        _fillTarget = null;
        _lastDragCell = null;
        BumpRevision();
    }

    private void BeginColumnResize(PointerEvent e, string colKey, double startWidth)
    {
        if (e.Button != PointerButtons.Left) return;
        e.StopPropagation();
        e.PreventDefault();
        ClearColumnResizeOverrides();
        _resizingColKey = colKey;
        _resizeStartX = e.Position.X;
        _resizeStartW = startWidth;
        _resizePendingW = startWidth;
        _hasPendingResize = false;
        _resizePointerId = e.PointerId;
        CollectColumnElements(_rootRef.Current, colKey, _resizingColElements);
        if (e.CurrentTarget is { } handleEl)
        {
            handleEl.SetPointerCapture(e.PointerId);
            _resizingHandleEl = handleEl;
            handleEl.SetStyleOverride("background-color", "var(--arc-accent)");
        }
    }

    private void MoveColumnResize(PointerEvent e, DataGridColumn col)
    {
        if (_resizingColKey != col.Key || _resizePointerId != e.PointerId) return;
        double nextW = col.ClampWidth(_resizeStartW + (e.Position.X - _resizeStartX));
        if (Math.Abs(nextW - _resizePendingW) < 0.5) return;
        _resizePendingW = nextW;
        _hasPendingResize = true;
        string flexVal = FormattableString.Invariant($"0 0 {nextW:0}px");
        string widthVal = FormattableString.Invariant($"{nextW:0}px");
        for (int i = 0; i < _resizingColElements.Count; i++)
        {
            var cell = _resizingColElements[i];
            if (cell.IsAttached)
            {
                cell.SetStyleOverrides([new("flex", flexVal), new("width", widthVal)]);
            }
        }
    }

    private void EndColumnResize(PointerEvent e)
    {
        if (_resizePointerId != e.PointerId) return;
        string? colKey = _resizingColKey;
        double pendingW = _resizePendingW;
        bool commit = _hasPendingResize;
        _resizingColKey = null;
        _resizePointerId = null;
        _hasPendingResize = false;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        ClearColumnResizeOverrides();
        if (commit && colKey is not null)
        {
            var next = new Dictionary<string, double>(_colWidths.Peek(), StringComparer.Ordinal)
            {
                [colKey] = pendingW,
            };
            _colWidths.Value = next;
        }
        NotifyLayoutChanged();
    }

    private void ClearColumnResizeOverrides()
    {
        if (_resizingHandleEl is { } h)
        {
            h.SetStyleOverride("background-color", null);
            _resizingHandleEl = null;
        }
        for (int i = 0; i < _resizingColElements.Count; i++)
        {
            var cell = _resizingColElements[i];
            cell.SetStyleOverride("flex", null);
            cell.SetStyleOverride("width", null);
        }
        _resizingColElements.Clear();
    }

    private static void CollectColumnElements(Element? root, string colKey, List<Element> results)
    {
        results.Clear();
        if (root is null) return;
        var stack = new Stack<Element>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var cur = stack.Pop();
            if (string.Equals(cur.GetAttribute("data-col-key"), colKey, StringComparison.Ordinal))
            {
                results.Add(cur);
            }
            for (int i = cur.Children.Count - 1; i >= 0; i--)
            {
                stack.Push(cur.Children[i]);
            }
        }
    }

    private void HandleGridKeyDown(KeyEvent e, DataGridStore store, DataGridView view, int pageSize)
    {
        if (e.DefaultPrevented || _editSession.IsEditing) return;

        bool ctrl = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        bool alt = (e.Modifiers & KeyModifiers.Alt) != 0;

        // Global shortcuts
        if (ctrl && (e.Key == "z" || e.Key == "Z"))
        {
            e.PreventDefault();
            if (shift) Redo();
            else Undo();
            return;
        }
        if (ctrl && (e.Key == "y" || e.Key == "Y"))
        {
            e.PreventDefault();
            Redo();
            return;
        }
        if (ctrl && (e.Key == "f" || e.Key == "F"))
        {
            e.PreventDefault();
            OpenFind();
            return;
        }
        if (ctrl && (e.Key == "a" || e.Key == "A"))
        {
            e.PreventDefault();
            _selection.SelectAll(view.DisplayRows.Count, view.VisibleColumns.Count);
            OnSelectionChanged?.Invoke(_selection);
            BumpRevision();
            return;
        }

        int rowCount = view.DisplayRows.Count;
        int colCount = view.VisibleColumns.Count;
        if (rowCount == 0 || colCount == 0) return;

        if (ctrl && (e.Key == "c" || e.Key == "C"))
        {
            e.PreventDefault();
            CopySelectionToClipboard(store, view, cut: false);
            return;
        }
        if (ctrl && (e.Key == "x" || e.Key == "X"))
        {
            e.PreventDefault();
            CopySelectionToClipboard(store, view, cut: true);
            return;
        }
        if (ctrl && (e.Key == "v" || e.Key == "V"))
        {
            e.PreventDefault();
            _ = PasteFromClipboardAsync(store, view);
            return;
        }
        if (ctrl && (e.Key == "d" || e.Key == "D"))
        {
            e.PreventDefault();
            if (_selection.PrimaryRange is { } range)
            {
                DataGridCellRange norm = range.Normalize();
                if (norm.RowCount > 1)
                {
                    var topRow = new DataGridCellRange(norm.MinRow, norm.MinColumn, norm.MinRow, norm.MaxColumn);
                    int filled = store.FillRange(view, topRow, norm);
                    if (filled > 0)
                    {
                        _statusMessage.Value = $"Filled down {filled} cell(s)";
                        BumpRevision();
                    }
                }
            }
            return;
        }

        switch (e.Key)
        {
            case "ArrowUp":
                e.PreventDefault();
                _selection.Navigate(DataGridNavigationKey.Up, rowCount, colCount, pageSize, shift, ctrl);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "ArrowDown":
                e.PreventDefault();
                _selection.Navigate(DataGridNavigationKey.Down, rowCount, colCount, pageSize, shift, ctrl);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "ArrowLeft":
                e.PreventDefault();
                _selection.Navigate(DataGridNavigationKey.Left, rowCount, colCount, pageSize, shift, ctrl);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "ArrowRight":
                e.PreventDefault();
                _selection.Navigate(DataGridNavigationKey.Right, rowCount, colCount, pageSize, shift, ctrl);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "Tab":
                e.PreventDefault();
                _selection.Navigate(shift ? DataGridNavigationKey.ShiftTab : DataGridNavigationKey.Tab, rowCount, colCount, pageSize);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "Home":
                e.PreventDefault();
                _selection.Navigate(DataGridNavigationKey.Home, rowCount, colCount, pageSize, shift, ctrl);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "End":
                e.PreventDefault();
                _selection.Navigate(DataGridNavigationKey.End, rowCount, colCount, pageSize, shift, ctrl);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "PageUp":
                e.PreventDefault();
                _selection.Navigate(DataGridNavigationKey.PageUp, rowCount, colCount, pageSize, shift, ctrl);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "PageDown":
                e.PreventDefault();
                _selection.Navigate(DataGridNavigationKey.PageDown, rowCount, colCount, pageSize, shift, ctrl);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "Enter":
            case "F2":
                if (_selection.ActiveCell is { } active)
                {
                    e.PreventDefault();
                    if (_editSession.Begin(store, view, active.Row, active.Column, initialDraft: null, EffectiveCulture))
                    {
                        BumpRevision();
                    }
                }
                return;
            case "Delete":
            case "Backspace":
                if (_selection.PrimaryRange is { } delRange)
                {
                    e.PreventDefault();
                    int cleared = store.ClearRange(view, delRange, DataGridChangeReason.Clear);
                    if (cleared > 0)
                    {
                        _statusMessage.Value = $"Cleared {cleared} cell(s)";
                        BumpRevision();
                    }
                }
                return;
            case "Escape":
                _columnsMenuOpen.Value = false;
                _groupMenuOpen.Value = false;
                _exportMenuOpen.Value = false;
                if (_selection.ActiveCell is { } act)
                {
                    _selection.SelectCell(act.Row, act.Column);
                    BumpRevision();
                }
                return;
        }

        // Direct typing starts inline editing with the typed character
        if (!ctrl && !alt && e.Key.Length == 1 && !char.IsControl(e.Key[0]) && _selection.ActiveCell is { } typeTarget)
        {
            if (_editSession.Begin(store, view, typeTarget.Row, typeTarget.Column, initialDraft: e.Key, EffectiveCulture))
            {
                e.PreventDefault();
                BumpRevision();
            }
        }
    }

    private void CommitActiveEditAndMove(DataGridStore store, DataGridView view, bool moveDown, bool moveRight, bool moveLeft = false)
    {
        DataGridValidationResult result = _editSession.Commit(store, EffectiveCulture);
        if (!result.IsValid)
        {
            BumpRevision();
            return;
        }

        if (moveDown)
        {
            _selection.Navigate(DataGridNavigationKey.Enter, view.DisplayRows.Count, view.VisibleColumns.Count);
        }
        else if (moveRight)
        {
            _selection.Navigate(DataGridNavigationKey.Tab, view.DisplayRows.Count, view.VisibleColumns.Count);
        }
        else if (moveLeft)
        {
            _selection.Navigate(DataGridNavigationKey.ShiftTab, view.DisplayRows.Count, view.VisibleColumns.Count);
        }

        OnSelectionChanged?.Invoke(_selection);
        BumpRevision();
    }

    private void CopySelectionToClipboard(DataGridStore store, DataGridView view, bool cut)
    {
        if (_selection.PrimaryRange is not { } range) return;
        DataGridCellRange norm = range.Normalize();
        var matrix = new List<IReadOnlyList<string>>(norm.RowCount);
        for (int r = norm.MinRow; r <= norm.MaxRow && r < view.DisplayRows.Count; r++)
        {
            DataGridRow row = view.DisplayRows[r];
            var line = new List<string>(norm.ColumnCount);
            for (int c = norm.MinColumn; c <= norm.MaxColumn && c < view.VisibleColumns.Count; c++)
            {
                line.Add(store.GetFormattedValue(row.Id, view.VisibleColumns[c].Key, EffectiveCulture));
            }
            matrix.Add(line);
        }

        string tsv = DataGridClipboardText.ToTsv(matrix);
        if (cut)
        {
            store.ClearRange(view, norm, DataGridChangeReason.Cut);
            CopyToClipboard(tsv, $"Cut {norm.CellCount} cell(s)");
            BumpRevision();
        }
        else
        {
            CopyToClipboard(tsv, $"Copied {norm.CellCount} cell(s)");
        }
    }

    private async Task PasteFromClipboardAsync(DataGridStore store, DataGridView view)
    {
        if (Root?.Input.Clipboard is not { } clip) return;
        string? text = await clip.GetTextAsync().ConfigureAwait(false);
        if (string.IsNullOrEmpty(text)) return;

        DataGridCellAddress anchor = _selection.ActiveCell ?? new DataGridCellAddress(0, 0);
        int pasted = store.PasteTsv(view, anchor, text, EffectiveCulture);
        if (pasted > 0)
        {
            _statusMessage.Value = $"Pasted {pasted} cell(s)";
            BumpRevision();
        }
    }

    private void CopyToClipboard(string text, string status)
    {
        if (Root?.Input.Clipboard is { } clip)
        {
            _ = clip.SetTextAsync(text);
        }
        _statusMessage.Value = status;
    }

    private void ToggleSelectAllRows(DataGridView view, bool selectAll)
    {
        int limit = Math.Min(view.FilteredRows.Count, 500);
        for (int i = 0; i < limit; i++)
        {
            _selection.SetRowChecked(view.FilteredRows[i].Id, selectAll);
        }
        OnSelectionChanged?.Invoke(_selection);
        BumpRevision();
    }

    private void ToggleGroupCollapsed(string groupId)
    {
        var next = new HashSet<string>(_collapsedGroups.Peek(), StringComparer.Ordinal);
        if (!next.Remove(groupId)) next.Add(groupId);
        _collapsedGroups.Value = next;
        _cachedViewKey = int.MinValue;
    }

    private void SetColumnFilter(string colKey, string expression)
    {
        var next = new Dictionary<string, DataGridFilter>(_filters.Peek(), StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(expression))
        {
            next.Remove(colKey);
        }
        else
        {
            next[colKey] = new DataGridFilter(expression.Trim());
        }
        _filters.Value = next;
        _scrollTop.Value = 0f;
        _cachedViewKey = int.MinValue;
        NotifyLayoutChanged();
    }

    private void FlashChanges(IReadOnlyList<DataGridCellChange> changes)
    {
        if (changes.Count == 0) return;
        _flashTimer?.Dispose();
        var set = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < changes.Count; i++)
        {
            set.Add(changes[i].RowId + ":" + changes[i].ColumnKey);
        }
        _flashedKeys.Value = set;
        if (Root?.Clock is { } clock)
        {
            _flashTimer = clock.Schedule(TimeSpan.FromMilliseconds(900), () =>
            {
                _flashTimer = null;
                if (IsMounted)
                {
                    _flashedKeys.Value = new HashSet<string>(StringComparer.Ordinal);
                }
            });
        }
    }
}
