using System;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Spreadsheet;

public sealed partial class Spreadsheet
{
    private void HandleCellPointerDown(PointerEvent e, SpreadsheetWorkbook wb, SpreadsheetSheet sheet, int row, int col)
    {
        if (e.Button != PointerButtons.Left) return;

        // Close popovers on grid click
        _fgPaletteOpen.Value = false;
        _bgPaletteOpen.Value = false;
        _exportMenuOpen.Value = false;

        if (_editing.Peek() && (_selection.ActiveCell.Row != row || _selection.ActiveCell.Column != col))
        {
            CommitEdit();
        }

        var addr = sheet.ResolveAnchor(row, col);
        double nowMs = Root?.Clock is { } clk ? clk.Now.TotalMilliseconds : Environment.TickCount64;
        bool isDoubleClick = _lastClickAddr.HasValue && _lastClickAddr.Value == addr && (nowMs - _lastClickMs) < 360.0;
        _lastClickMs = nowMs;
        _lastClickAddr = addr;

        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        if (shift)
        {
            _selection.ExtendTo(sheet, addr.Row, addr.Column);
        }
        else
        {
            _selection.SelectCell(sheet, addr.Row, addr.Column);
        }

        if (isDoubleClick && !ReadOnly && !sheet.IsCellReadOnly(addr.Row, addr.Column))
        {
            BeginEdit();
            return;
        }

        _draggingSelection = true;
        _lastDragCell = addr;
        _dragPointerId = e.PointerId;
        OnSelectionChanged?.Invoke(_selection);
        _ = wb;
        BumpRevision();
    }

    private void HandleCellPointerEnter(SpreadsheetSheet sheet, int row, int col)
    {
        var next = new SpreadsheetAddress(row, col);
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
            _selection.ExtendTo(sheet, row, col);
            OnSelectionChanged?.Invoke(_selection);
            BumpRevision();
        }
    }

    private void BeginFillDrag(PointerEvent e, int row, int col)
    {
        if (e.Button != PointerButtons.Left || ReadOnly || ActiveSheet.ReadOnly) return;
        e.StopPropagation();
        e.PreventDefault();
        _draggingFill = true;
        _fillTarget = new SpreadsheetAddress(row, col);
        _lastDragCell = _fillTarget;
        _dragPointerId = e.PointerId;
        _viewportRef.Current?.SetPointerCapture(e.PointerId);
        BumpRevision();
    }

    private void BeginColumnResize(PointerEvent e, SpreadsheetSheet sheet, int col)
    {
        if (e.Button != PointerButtons.Left) return;
        e.StopPropagation();
        e.PreventDefault();
        _resizingColIndex = col;
        _resizingRowIndex = -1;
        _resizeStartPos = e.Position.X;
        _resizeStartSize = sheet.GetColumnWidth(col);
        _resizePointerId = e.PointerId;
        _viewportRef.Current?.SetPointerCapture(e.PointerId);
    }

    private void BeginRowResize(PointerEvent e, SpreadsheetSheet sheet, int row)
    {
        if (e.Button != PointerButtons.Left) return;
        e.StopPropagation();
        e.PreventDefault();
        _resizingRowIndex = row;
        _resizingColIndex = -1;
        _resizeStartPos = e.Position.Y;
        _resizeStartSize = sheet.GetRowHeight(row);
        _resizePointerId = e.PointerId;
        _viewportRef.Current?.SetPointerCapture(e.PointerId);
    }

    private void HandleAxisResizeMove(PointerEvent e, SpreadsheetSheet sheet)
    {
        if (_resizePointerId != e.PointerId) return;
        if (_resizingColIndex >= 0)
        {
            double nextW = Math.Clamp(_resizeStartSize + (e.Position.X - _resizeStartPos), SpreadsheetLimits.MinColumnWidth, SpreadsheetLimits.MaxColumnWidth);
            sheet.SetColumnWidth(_resizingColIndex, nextW);
            _axisCacheVersion = -1;
            BumpRevision();
        }
        else if (_resizingRowIndex >= 0)
        {
            double nextH = Math.Clamp(_resizeStartSize + (e.Position.Y - _resizeStartPos), SpreadsheetLimits.MinRowHeight, SpreadsheetLimits.MaxRowHeight);
            sheet.SetRowHeight(_resizingRowIndex, nextH);
            _axisCacheVersion = -1;
            BumpRevision();
        }
    }

    private void HandleGridPointerMove(PointerEvent e, SpreadsheetSheet sheet, int frozenRows, int frozenCols)
    {
        if (_resizePointerId == e.PointerId)
        {
            HandleAxisResizeMove(e, sheet);
            return;
        }
        if ((!_draggingSelection && !_draggingFill) || _dragPointerId != e.PointerId) return;
        if (_viewportRef.Current is not { } vp) return;

        double localX = e.Position.X - vp.BoundingRect.X - RowHeaderWidth + _scrollLeft.Peek();
        double localY = e.Position.Y - vp.BoundingRect.Y - ColumnHeaderHeight + _scrollTop.Peek();
        int col = FindIndexAtOffset(_colOffsets, sheet.ColumnCount, Math.Max(0.0, localX));
        int row = FindIndexAtOffset(_rowOffsets, sheet.RowCount, Math.Max(0.0, localY));
        _ = frozenRows;
        _ = frozenCols;

        var next = new SpreadsheetAddress(row, col);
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
            _selection.ExtendTo(sheet, row, col);
            OnSelectionChanged?.Invoke(_selection);
            BumpRevision();
        }
    }

    private void HandleGridPointerUp(PointerEvent e, SpreadsheetWorkbook wb, SpreadsheetSheet sheet)
    {
        if (_resizePointerId == e.PointerId)
        {
            _viewportRef.Current?.ReleasePointerCapture(e.PointerId);
            if (_resizingColIndex >= 0)
            {
                double finalW = sheet.GetColumnWidth(_resizingColIndex);
                if (Math.Abs(finalW - _resizeStartSize) >= 0.5)
                {
                    wb.History.Record(new SpreadsheetResizeCommand(sheet.Id, true, _resizingColIndex, _resizeStartSize, finalW));
                }
            }
            else if (_resizingRowIndex >= 0)
            {
                double finalH = sheet.GetRowHeight(_resizingRowIndex);
                if (Math.Abs(finalH - _resizeStartSize) >= 0.5)
                {
                    wb.History.Record(new SpreadsheetResizeCommand(sheet.Id, false, _resizingRowIndex, _resizeStartSize, finalH));
                }
            }
            _resizingColIndex = -1;
            _resizingRowIndex = -1;
            _resizePointerId = null;
            return;
        }

        if (_draggingFill && _fillTarget.HasValue)
        {
            SpreadsheetRange src = _selection.Range;
            SpreadsheetRange dst = SpreadsheetClipboardPayload.ComputeFillBounds(src, _fillTarget.Value);
            int filled = wb.FillRange(sheet, src, dst);
            if (filled > 0)
            {
                _selection.SelectRange(sheet, dst);
                _statusMessage.Value = $"Filled {filled} cell(s)";
                OnSelectionChanged?.Invoke(_selection);
            }
        }

        if (_dragPointerId == e.PointerId)
        {
            _viewportRef.Current?.ReleasePointerCapture(e.PointerId);
            _dragPointerId = null;
        }
        _draggingSelection = false;
        _draggingFill = false;
        _fillTarget = null;
        _lastDragCell = null;
    }

    internal void HandleGridKeyDown(KeyEvent e, SpreadsheetWorkbook wb, SpreadsheetSheet sheet, int pageSize = 15)
    {
        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        bool ctrl = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        bool alt = (e.Modifiers & KeyModifiers.Alt) != 0;

        if (_editing.Peek()) return;

        if (ctrl && !alt)
        {
            switch (e.Key)
            {
                case "z" or "Z":
                    e.PreventDefault();
                    if (shift) Redo();
                    else Undo();
                    return;
                case "y" or "Y":
                    e.PreventDefault();
                    Redo();
                    return;
                case "c" or "C":
                    e.PreventDefault();
                    Copy();
                    return;
                case "x" or "X":
                    e.PreventDefault();
                    Cut();
                    return;
                case "v" or "V":
                    e.PreventDefault();
                    Paste();
                    return;
                case "d" or "D":
                    e.PreventDefault();
                    FillDown();
                    return;
                case "b" or "B":
                    e.PreventDefault();
                    ToggleBold();
                    return;
                case "i" or "I":
                    e.PreventDefault();
                    ToggleItalic();
                    return;
                case "u" or "U":
                    e.PreventDefault();
                    ToggleUnderline();
                    return;
                case "a" or "A":
                    e.PreventDefault();
                    _selection.SelectAll(sheet);
                    OnSelectionChanged?.Invoke(_selection);
                    BumpRevision();
                    return;
            }
        }

        switch (e.Key)
        {
            case "ArrowUp":
                e.PreventDefault();
                _selection.Navigate(sheet, SpreadsheetNavKey.Up, extend: shift, ctrl: ctrl, pageSize: pageSize);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "ArrowDown":
                e.PreventDefault();
                _selection.Navigate(sheet, SpreadsheetNavKey.Down, extend: shift, ctrl: ctrl, pageSize: pageSize);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "ArrowLeft":
                e.PreventDefault();
                _selection.Navigate(sheet, SpreadsheetNavKey.Left, extend: shift, ctrl: ctrl, pageSize: pageSize);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "ArrowRight":
                e.PreventDefault();
                _selection.Navigate(sheet, SpreadsheetNavKey.Right, extend: shift, ctrl: ctrl, pageSize: pageSize);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "Tab":
                e.PreventDefault();
                _selection.Navigate(sheet, shift ? SpreadsheetNavKey.ShiftTab : SpreadsheetNavKey.Tab);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "Enter":
                e.PreventDefault();
                _selection.Navigate(sheet, shift ? SpreadsheetNavKey.ShiftEnter : SpreadsheetNavKey.Enter);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "Home":
                e.PreventDefault();
                _selection.Navigate(sheet, SpreadsheetNavKey.Home, extend: shift, ctrl: ctrl, pageSize: pageSize);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "End":
                e.PreventDefault();
                _selection.Navigate(sheet, SpreadsheetNavKey.End, extend: shift, ctrl: ctrl, pageSize: pageSize);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "PageUp":
                e.PreventDefault();
                _selection.Navigate(sheet, SpreadsheetNavKey.PageUp, extend: shift, ctrl: ctrl, pageSize: pageSize);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "PageDown":
                e.PreventDefault();
                _selection.Navigate(sheet, SpreadsheetNavKey.PageDown, extend: shift, ctrl: ctrl, pageSize: pageSize);
                OnSelectionChanged?.Invoke(_selection);
                BumpRevision();
                return;
            case "F2":
                e.PreventDefault();
                BeginEdit();
                return;
            case "Delete":
            case "Backspace":
                if (!ReadOnly && !sheet.ReadOnly)
                {
                    e.PreventDefault();
                    int cleared = wb.ClearRange(sheet, _selection.Range);
                    if (cleared > 0) _statusMessage.Value = $"Cleared {cleared} cell(s)";
                }
                return;
            case "Escape":
                _fgPaletteOpen.Value = false;
                _bgPaletteOpen.Value = false;
                _exportMenuOpen.Value = false;
                _selection.SelectCell(sheet, _selection.ActiveCell.Row, _selection.ActiveCell.Column);
                BumpRevision();
                return;
        }

        if (!ctrl && !alt && e.Key.Length == 1 && !char.IsControl(e.Key[0]) &&
            !ReadOnly && !sheet.IsCellReadOnly(_selection.ActiveCell.Row, _selection.ActiveCell.Column))
        {
            e.PreventDefault();
            BeginEdit(initialDraft: e.Key, inFormulaBar: false);
        }
    }
}
