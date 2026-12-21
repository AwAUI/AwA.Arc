using System;
using System.Collections.Generic;

namespace AwA.Arc.DataGrid;

/// <summary>
/// Spreadsheet selection model supporting active cell, rectangular ranges, multi-range selection,
/// row/column header selection, select-all, and keyboard navigation.
/// </summary>
public sealed class DataGridSelection
{
    private readonly List<DataGridCellRange> _ranges = new();
    private readonly HashSet<string> _selectedRowIds = new(StringComparer.Ordinal);
    private readonly HashSet<int> _selectedColumns = new();
    private DataGridCellAddress? _extent;

    /// <summary>Active anchor cell.</summary>
    public DataGridCellAddress? ActiveCell { get; private set; }

    /// <summary>Current extent cell of the primary range.</summary>
    public DataGridCellAddress? Extent => _extent ?? ActiveCell;

    /// <summary>Primary (most recently active) normalized range.</summary>
    public DataGridCellRange? PrimaryRange => _ranges.Count > 0 ? _ranges[^1].Normalize() : null;

    /// <summary>All selected cell ranges (multi-range support).</summary>
    public IReadOnlyList<DataGridCellRange> Ranges => _ranges;

    /// <summary>Row IDs selected via row checkboxes or bulk selection.</summary>
    public IReadOnlySet<string> SelectedRowIds => _selectedRowIds;

    /// <summary>Column indices selected via column header selection.</summary>
    public IReadOnlySet<int> SelectedColumns => _selectedColumns;

    public bool HasSelection => ActiveCell.HasValue || _ranges.Count > 0;

    /// <summary>Selects a single cell; when <paramref name="additive"/> is true (Ctrl+Click), adds a new range.</summary>
    public void SelectCell(int row, int column, bool additive = false)
    {
        if (row < 0 || column < 0) return;
        var addr = new DataGridCellAddress(row, column);
        ActiveCell = addr;
        _extent = addr;
        if (!additive)
        {
            _ranges.Clear();
            _selectedColumns.Clear();
        }
        _ranges.Add(new DataGridCellRange(row, column, row, column));
    }

    /// <summary>Extends the primary range from <see cref="ActiveCell"/> to (<paramref name="row"/>, <paramref name="column"/>).</summary>
    public void ExtendTo(int row, int column)
    {
        if (row < 0 || column < 0) return;
        if (!ActiveCell.HasValue)
        {
            SelectCell(row, column);
            return;
        }
        DataGridCellAddress anchor = ActiveCell.Value;
        _extent = new DataGridCellAddress(row, column);
        var range = new DataGridCellRange(anchor.Row, anchor.Column, row, column);
        if (_ranges.Count == 0)
        {
            _ranges.Add(range);
        }
        else
        {
            _ranges[^1] = range;
        }
    }

    /// <summary>Selects an explicit rectangular range.</summary>
    public void SelectRange(DataGridCellRange range, bool additive = false)
    {
        DataGridCellRange norm = range.Normalize();
        if (norm.MinRow < 0 || norm.MinColumn < 0) return;
        ActiveCell = new DataGridCellAddress(norm.MinRow, norm.MinColumn);
        _extent = new DataGridCellAddress(norm.MaxRow, norm.MaxColumn);
        if (!additive)
        {
            _ranges.Clear();
            _selectedColumns.Clear();
        }
        _ranges.Add(norm);
    }

    /// <summary>Adds an additional range without clearing existing ranges (multi-range selection).</summary>
    public void AddRange(DataGridCellRange range) => SelectRange(range, additive: true);

    /// <summary>Selects an entire row across all visible columns.</summary>
    public void SelectRow(int row, int columnCount, bool extend = false, bool additive = false)
    {
        if (row < 0 || columnCount <= 0) return;
        if (extend && ActiveCell.HasValue)
        {
            int anchorRow = ActiveCell.Value.Row;
            var range = new DataGridCellRange(anchorRow, 0, row, columnCount - 1);
            _extent = new DataGridCellAddress(row, columnCount - 1);
            if (_ranges.Count == 0) _ranges.Add(range);
            else _ranges[^1] = range;
            return;
        }
        SelectRange(new DataGridCellRange(row, 0, row, columnCount - 1), additive);
    }

    /// <summary>Selects an entire column across all visible rows.</summary>
    public void SelectColumn(int column, int rowCount, bool extend = false, bool additive = false)
    {
        if (column < 0 || rowCount <= 0) return;
        if (extend && ActiveCell.HasValue)
        {
            int anchorCol = ActiveCell.Value.Column;
            var range = new DataGridCellRange(0, anchorCol, rowCount - 1, column);
            _extent = new DataGridCellAddress(rowCount - 1, column);
            if (_ranges.Count == 0) _ranges.Add(range);
            else _ranges[^1] = range;
            for (int c = Math.Min(anchorCol, column); c <= Math.Max(anchorCol, column); c++)
            {
                _selectedColumns.Add(c);
            }
            return;
        }
        SelectRange(new DataGridCellRange(0, column, rowCount - 1, column), additive);
        _selectedColumns.Add(column);
    }

    /// <summary>Selects every cell in the grid.</summary>
    public void SelectAll(int rowCount, int columnCount)
    {
        if (rowCount <= 0 || columnCount <= 0)
        {
            Clear();
            return;
        }
        SelectRange(new DataGridCellRange(0, 0, rowCount - 1, columnCount - 1), additive: false);
    }

    public void SetRowChecked(string rowId, bool isChecked)
    {
        if (isChecked) _selectedRowIds.Add(rowId);
        else _selectedRowIds.Remove(rowId);
    }

    public void SetRowsChecked(IEnumerable<string> rowIds, bool isChecked)
    {
        if (rowIds is null) return;
        foreach (string id in rowIds)
        {
            if (isChecked) _selectedRowIds.Add(id);
            else _selectedRowIds.Remove(id);
        }
    }

    public void ToggleRowChecked(string rowId)
    {
        if (!_selectedRowIds.Remove(rowId))
        {
            _selectedRowIds.Add(rowId);
        }
    }

    public void ClearCheckedRows() => _selectedRowIds.Clear();

    public void Clear()
    {
        ActiveCell = null;
        _extent = null;
        _ranges.Clear();
        _selectedColumns.Clear();
        _selectedRowIds.Clear();
    }

    public bool ContainsCell(int row, int column)
    {
        for (int i = 0; i < _ranges.Count; i++)
        {
            if (_ranges[i].Contains(row, column))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Moves active cell or extends selection according to spreadsheet keyboard navigation semantics.</summary>
    public DataGridCellAddress? Navigate(
        DataGridNavigationKey key,
        int rowCount,
        int columnCount,
        int pageSize = 10,
        bool shift = false,
        bool ctrl = false)
    {
        if (rowCount <= 0 || columnCount <= 0)
        {
            return null;
        }

        DataGridCellAddress cur = (shift ? _extent : ActiveCell) ?? ActiveCell ?? new DataGridCellAddress(0, 0);
        int row = Math.Clamp(cur.Row, 0, rowCount - 1);
        int col = Math.Clamp(cur.Column, 0, columnCount - 1);
        int step = Math.Max(1, pageSize);

        switch (key)
        {
            case DataGridNavigationKey.Up:
                row = ctrl ? 0 : Math.Max(0, row - 1);
                break;
            case DataGridNavigationKey.Down:
                row = ctrl ? rowCount - 1 : Math.Min(rowCount - 1, row + 1);
                break;
            case DataGridNavigationKey.Left:
                col = ctrl ? 0 : Math.Max(0, col - 1);
                break;
            case DataGridNavigationKey.Right:
                col = ctrl ? columnCount - 1 : Math.Min(columnCount - 1, col + 1);
                break;
            case DataGridNavigationKey.Tab:
                shift = false;
                if (col + 1 < columnCount)
                {
                    col++;
                }
                else if (row + 1 < rowCount)
                {
                    row++;
                    col = 0;
                }
                break;
            case DataGridNavigationKey.ShiftTab:
                shift = false;
                if (col > 0)
                {
                    col--;
                }
                else if (row > 0)
                {
                    row--;
                    col = columnCount - 1;
                }
                break;
            case DataGridNavigationKey.Enter:
                row = shift ? Math.Max(0, row - 1) : Math.Min(rowCount - 1, row + 1);
                shift = false;
                break;
            case DataGridNavigationKey.Home:
                col = 0;
                if (ctrl) row = 0;
                break;
            case DataGridNavigationKey.End:
                col = columnCount - 1;
                if (ctrl) row = rowCount - 1;
                break;
            case DataGridNavigationKey.PageUp:
                row = Math.Max(0, row - step);
                break;
            case DataGridNavigationKey.PageDown:
                row = Math.Min(rowCount - 1, row + step);
                break;
        }

        if (shift && ActiveCell.HasValue)
        {
            ExtendTo(row, col);
        }
        else
        {
            SelectCell(row, col);
        }

        return Extent;
    }

    /// <summary>Clamps active cell and ranges into the current grid bounds after filtering/deletion.</summary>
    public void Clamp(int rowCount, int columnCount)
    {
        if (rowCount <= 0 || columnCount <= 0)
        {
            ActiveCell = null;
            _extent = null;
            _ranges.Clear();
            return;
        }

        if (ActiveCell.HasValue)
        {
            ActiveCell = new DataGridCellAddress(
                Math.Clamp(ActiveCell.Value.Row, 0, rowCount - 1),
                Math.Clamp(ActiveCell.Value.Column, 0, columnCount - 1));
        }
        if (_extent.HasValue)
        {
            _extent = new DataGridCellAddress(
                Math.Clamp(_extent.Value.Row, 0, rowCount - 1),
                Math.Clamp(_extent.Value.Column, 0, columnCount - 1));
        }

        for (int i = 0; i < _ranges.Count; i++)
        {
            DataGridCellRange r = _ranges[i];
            _ranges[i] = new DataGridCellRange(
                Math.Clamp(r.Row0, 0, rowCount - 1),
                Math.Clamp(r.Column0, 0, columnCount - 1),
                Math.Clamp(r.Row1, 0, rowCount - 1),
                Math.Clamp(r.Column1, 0, columnCount - 1));
        }
    }

    /// <summary>Enumerates every unique cell coordinate across all selected ranges in row-major order.</summary>
    public IReadOnlyList<DataGridCellAddress> GetSelectedCells(int rowCount, int columnCount)
    {
        var seen = new HashSet<DataGridCellAddress>();
        var list = new List<DataGridCellAddress>();
        for (int i = 0; i < _ranges.Count; i++)
        {
            DataGridCellRange norm = _ranges[i].Normalize();
            int r0 = Math.Max(0, norm.MinRow);
            int r1 = Math.Min(rowCount - 1, norm.MaxRow);
            int c0 = Math.Max(0, norm.MinColumn);
            int c1 = Math.Min(columnCount - 1, norm.MaxColumn);
            for (int r = r0; r <= r1; r++)
            {
                for (int c = c0; c <= c1; c++)
                {
                    var addr = new DataGridCellAddress(r, c);
                    if (seen.Add(addr))
                    {
                        list.Add(addr);
                    }
                }
            }
        }
        return list;
    }

    /// <summary>Formats the primary selection range in A1 notation (e.g. "B2" or "A1:C5").</summary>
    public string FormatAddress()
    {
        if (PrimaryRange is not { } range)
        {
            return string.Empty;
        }
        string start = DataGridValueFormat.ColumnLetters(range.MinColumn) + (range.MinRow + 1);
        if (range.IsSingleCell)
        {
            return start;
        }
        string end = DataGridValueFormat.ColumnLetters(range.MaxColumn) + (range.MaxRow + 1);
        return start + ":" + end;
    }
}
