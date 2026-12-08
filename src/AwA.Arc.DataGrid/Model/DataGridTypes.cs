using System;
using System.Collections.Generic;

namespace AwA.Arc.DataGrid;

/// <summary>Data type, formatting, and editor mode of a <see cref="DataGridColumn"/>.</summary>
public enum DataGridColumnType
{
    Text = 0,
    Number = 1,
    Currency = 2,
    Percent = 3,
    Boolean = 4,
    Date = 5,
    Select = 6,
    Badge = 7,
}

/// <summary>Horizontal text alignment of a <see cref="DataGridColumn"/>.</summary>
public enum DataGridAlign
{
    Left = 0,
    Center = 1,
    Right = 2,
}

/// <summary>Horizontal pinning edge of a <see cref="DataGridColumn"/>.</summary>
public enum DataGridPinSide
{
    None = 0,
    Left = 1,
    Right = 2,
}

/// <summary>Vertical pinning edge of a <see cref="DataGridRow"/>.</summary>
public enum DataGridRowPinSide
{
    None = 0,
    Top = 1,
    Bottom = 2,
}

/// <summary>Sort direction of a <see cref="DataGridSort"/> key.</summary>
public enum DataGridSortDirection
{
    None = 0,
    Ascending = 1,
    Descending = 2,
}

/// <summary>Summary aggregation function for totals and group headers.</summary>
public enum DataGridAggregate
{
    None = 0,
    Sum = 1,
    Avg = 2,
    Min = 3,
    Max = 4,
    Count = 5,
}

/// <summary>Row height density preset (Compact 32px / Standard 40px / Comfortable 48px).</summary>
public enum DataGridDensity
{
    Compact = 0,
    Standard = 1,
    Comfortable = 2,
}

/// <summary>Export serialization format.</summary>
public enum DataGridExportFormat
{
    Csv = 0,
    Tsv = 1,
    Json = 2,
    Xlsx = 3,
}

/// <summary>Row scope for export operations.</summary>
public enum DataGridExportScope
{
    All = 0,
    Filtered = 1,
    Selected = 2,
}

/// <summary>Reason why cells or rows were mutated.</summary>
public enum DataGridChangeReason
{
    Edit = 0,
    Paste = 1,
    Cut = 2,
    Clear = 3,
    Fill = 4,
    RowAdd = 5,
    RowDelete = 6,
    Replace = 7,
    Undo = 8,
    Redo = 9,
}

/// <summary>Keyboard navigation command for <see cref="DataGridSelection"/>.</summary>
public enum DataGridNavigationKey
{
    Up,
    Down,
    Left,
    Right,
    Tab,
    ShiftTab,
    Enter,
    Home,
    End,
    PageUp,
    PageDown,
}

/// <summary>Result of validating a cell value.</summary>
public readonly record struct DataGridValidationResult(bool IsValid, string? ErrorMessage = null)
{
    public static DataGridValidationResult Ok => new(true, null);

    public static DataGridValidationResult Error(string message)
        => new(false, string.IsNullOrWhiteSpace(message) ? "Invalid value" : message);
}

/// <summary>Zero-based cell coordinate in display row / visible column space.</summary>
public readonly record struct DataGridCellAddress(int Row, int Column);

/// <summary>Rectangular range of cells in display row / visible column space.</summary>
public readonly record struct DataGridCellRange(int Row0, int Column0, int Row1, int Column1)
{
    public int MinRow => Math.Min(Row0, Row1);

    public int MaxRow => Math.Max(Row0, Row1);

    public int MinColumn => Math.Min(Column0, Column1);

    public int MaxColumn => Math.Max(Column0, Column1);

    public int RowCount => MaxRow - MinRow + 1;

    public int ColumnCount => MaxColumn - MinColumn + 1;

    public int CellCount => RowCount * ColumnCount;

    public bool IsSingleCell => Row0 == Row1 && Column0 == Column1;

    public bool Contains(int row, int column)
        => row >= MinRow && row <= MaxRow && column >= MinColumn && column <= MaxColumn;

    public DataGridCellRange Normalize()
        => new(MinRow, MinColumn, MaxRow, MaxColumn);
}

/// <summary>Single sort key in multi-column sort priority order.</summary>
public readonly record struct DataGridSort(string Key, DataGridSortDirection Direction = DataGridSortDirection.Ascending);

/// <summary>Column filter definition: an expression string or an explicit set of kept values.</summary>
public sealed record DataGridFilter(string? Expression = null, IReadOnlyList<string>? Values = null);

/// <summary>Formatting descriptor for a column's values.</summary>
public readonly record struct DataGridCellFormat(
    DataGridColumnType Type,
    int Decimals = 0,
    string CurrencySymbol = "$",
    string? FormatString = null)
{
    public bool IsNumeric => Type is DataGridColumnType.Number or DataGridColumnType.Currency or DataGridColumnType.Percent;
}

/// <summary>Single cell mutation recorded in history and change events.</summary>
public sealed record DataGridCellChange(string RowId, string ColumnKey, object? OldValue, object? NewValue);

/// <summary>Validation error attached to a specific cell.</summary>
public readonly record struct DataGridCellError(string RowId, string ColumnKey, string Message);
