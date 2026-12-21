using System;
using System.Collections.Generic;

namespace AwA.Arc.DataGrid;

/// <summary>
/// Virtualization engine that computes visible row ranges in O(1) and visible column ranges in O(log C)
/// from scroll offsets and viewport dimensions for 10,000+ rows.
/// </summary>
public sealed class DataGridViewportLayout
{
    public static readonly DataGridViewportLayout Empty = new(
        totalRowCount: 0,
        rowHeight: 40.0,
        firstVisibleRow: 0,
        lastVisibleRow: -1,
        totalContentHeight: 0.0,
        columnLefts: Array.Empty<double>(),
        columnWidths: Array.Empty<double>(),
        firstVisibleColumn: 0,
        lastVisibleColumn: -1,
        totalContentWidth: 0.0);

    private readonly double[]? _rowTops;
    private readonly double[]? _rowHeights;

    private DataGridViewportLayout(
        int totalRowCount,
        double rowHeight,
        int firstVisibleRow,
        int lastVisibleRow,
        double totalContentHeight,
        double[] columnLefts,
        double[] columnWidths,
        int firstVisibleColumn,
        int lastVisibleColumn,
        double totalContentWidth,
        double[]? rowTops = null,
        double[]? rowHeights = null)
    {
        TotalRowCount = totalRowCount;
        RowHeight = rowHeight;
        FirstVisibleRow = firstVisibleRow;
        LastVisibleRow = lastVisibleRow;
        TotalContentHeight = totalContentHeight;
        ColumnLefts = columnLefts;
        ColumnWidths = columnWidths;
        FirstVisibleColumn = firstVisibleColumn;
        LastVisibleColumn = lastVisibleColumn;
        TotalContentWidth = totalContentWidth;
        _rowTops = rowTops;
        _rowHeights = rowHeights;
    }

    public int TotalRowCount { get; }

    public double RowHeight { get; }

    /// <summary>First visible (including overscan) row index; 0 when empty.</summary>
    public int FirstVisibleRow { get; }

    /// <summary>Last visible (including overscan) row index, inclusive; -1 when there are no rows.</summary>
    public int LastVisibleRow { get; }

    /// <summary>Number of rows in [<see cref="FirstVisibleRow"/>..<see cref="LastVisibleRow"/>].</summary>
    public int VisibleRowCount => LastVisibleRow >= FirstVisibleRow ? LastVisibleRow - FirstVisibleRow + 1 : 0;

    public double TotalContentHeight { get; }

    public double TopSpacerHeight => VisibleRowCount > 0
        ? (_rowTops is not null ? _rowTops[FirstVisibleRow] : FirstVisibleRow * RowHeight)
        : 0.0;

    public double BottomSpacerHeight => VisibleRowCount > 0
        ? Math.Max(0.0, TotalContentHeight - (_rowTops is not null && _rowHeights is not null
            ? _rowTops[LastVisibleRow] + _rowHeights[LastVisibleRow]
            : (LastVisibleRow + 1) * RowHeight))
        : 0.0;

    public bool HasVariableRowHeights => _rowTops is not null;

    public IReadOnlyList<double> ColumnLefts { get; }

    public IReadOnlyList<double> ColumnWidths { get; }

    public int TotalColumnCount => ColumnWidths.Count;

    /// <summary>First visible (including overscan) column index; 0 when empty.</summary>
    public int FirstVisibleColumn { get; }

    /// <summary>Last visible (including overscan) column index, inclusive; -1 when there are no columns.</summary>
    public int LastVisibleColumn { get; }

    /// <summary>Number of columns in [<see cref="FirstVisibleColumn"/>..<see cref="LastVisibleColumn"/>].</summary>
    public int VisibleColumnCount => LastVisibleColumn >= FirstVisibleColumn ? LastVisibleColumn - FirstVisibleColumn + 1 : 0;

    public double TotalContentWidth { get; }

    /// <summary>Row height in pixels for a given <see cref="DataGridDensity"/>.</summary>
    public static double RowHeightFor(DataGridDensity density) => density switch
    {
        DataGridDensity.Compact => 32.0,
        DataGridDensity.Comfortable => 48.0,
        _ => 40.0,
    };

    /// <summary>
    /// Computes visible row and column windows for the given viewport metrics.
    /// Row range runs in O(1); column range uses binary search over prefix widths in O(log C).
    /// </summary>
    public static DataGridViewportLayout Compute(
        int totalRowCount,
        double rowHeight,
        double scrollTop,
        double viewportHeight,
        IReadOnlyList<double> columnWidths,
        double scrollLeft = 0.0,
        double viewportWidth = double.PositiveInfinity,
        int overscanRows = 6,
        int overscanColumns = 2)
    {
        double safeRowH = Math.Max(16.0, rowHeight);
        int safeRows = Math.Max(0, totalRowCount);
        double clampedScrollTop = Math.Max(0.0, double.IsFinite(scrollTop) ? scrollTop : 0.0);
        double safeViewH = Math.Max(0.0, double.IsFinite(viewportHeight) ? viewportHeight : 0.0);
        int safeRowOverscan = Math.Max(0, overscanRows);

        int firstRow = 0;
        int lastRow = -1;
        double totalHeight = safeRows * safeRowH;

        if (safeRows > 0)
        {
            int rawFirst = (int)Math.Floor(clampedScrollTop / safeRowH);
            int rawLast = safeViewH > 0.0
                ? (int)Math.Ceiling((clampedScrollTop + safeViewH) / safeRowH) - 1
                : safeRows - 1;
            firstRow = Math.Clamp(rawFirst - safeRowOverscan, 0, safeRows - 1);
            lastRow = Math.Clamp(Math.Max(rawFirst, rawLast) + safeRowOverscan, firstRow, safeRows - 1);
        }

        int colCount = columnWidths?.Count ?? 0;
        var lefts = new double[colCount];
        var widths = new double[colCount];
        double cursor = 0.0;
        for (int c = 0; c < colCount; c++)
        {
            double w = Math.Max(1.0, columnWidths![c]);
            lefts[c] = cursor;
            widths[c] = w;
            cursor += w;
        }

        int firstCol = 0;
        int lastCol = -1;
        if (colCount > 0)
        {
            if (!double.IsFinite(viewportWidth) || viewportWidth <= 0.0)
            {
                firstCol = 0;
                lastCol = colCount - 1;
            }
            else
            {
                double clampedScrollLeft = Math.Max(0.0, double.IsFinite(scrollLeft) ? scrollLeft : 0.0);
                double viewRight = clampedScrollLeft + viewportWidth;
                int rawFirstCol = FindColumnAt(lefts, widths, clampedScrollLeft);
                int rawLastCol = FindColumnAt(lefts, widths, Math.Max(clampedScrollLeft, viewRight - 0.001));
                int safeColOverscan = Math.Max(0, overscanColumns);
                firstCol = Math.Clamp(rawFirstCol - safeColOverscan, 0, colCount - 1);
                lastCol = Math.Clamp(rawLastCol + safeColOverscan, firstCol, colCount - 1);
            }
        }

        return new DataGridViewportLayout(
            safeRows,
            safeRowH,
            firstRow,
            lastRow,
            totalHeight,
            lefts,
            widths,
            firstCol,
            lastCol,
            cursor);
    }

    /// <summary>
    /// Computes visible row and column windows for variable-height rows (e.g. expanded master-detail panels or auto row height)
    /// using binary search over prefix heights in O(log N).
    /// </summary>
    public static DataGridViewportLayout ComputeVariable(
        IReadOnlyList<double> rowHeights,
        double defaultRowHeight,
        double scrollTop,
        double viewportHeight,
        IReadOnlyList<double> columnWidths,
        double scrollLeft = 0.0,
        double viewportWidth = double.PositiveInfinity,
        int overscanRows = 6,
        int overscanColumns = 2)
    {
        int rowCount = rowHeights?.Count ?? 0;
        double safeRowH = Math.Max(16.0, defaultRowHeight);
        var tops = new double[rowCount];
        var heights = new double[rowCount];
        double totalH = 0.0;
        for (int r = 0; r < rowCount; r++)
        {
            double h = Math.Max(16.0, rowHeights![r]);
            tops[r] = totalH;
            heights[r] = h;
            totalH += h;
        }

        double clampedScrollTop = Math.Max(0.0, double.IsFinite(scrollTop) ? scrollTop : 0.0);
        double safeViewH = Math.Max(0.0, double.IsFinite(viewportHeight) ? viewportHeight : 0.0);
        int safeRowOverscan = Math.Max(0, overscanRows);

        int firstRow = 0;
        int lastRow = -1;
        if (rowCount > 0)
        {
            int rawFirst = FindColumnAt(tops, heights, clampedScrollTop);
            int rawLast = safeViewH > 0.0
                ? FindColumnAt(tops, heights, Math.Max(clampedScrollTop, clampedScrollTop + safeViewH - 0.001))
                : rowCount - 1;
            firstRow = Math.Clamp(rawFirst - safeRowOverscan, 0, rowCount - 1);
            lastRow = Math.Clamp(Math.Max(rawFirst, rawLast) + safeRowOverscan, firstRow, rowCount - 1);
        }

        DataGridViewportLayout colMetrics = Compute(0, safeRowH, 0, 0, columnWidths, scrollLeft, viewportWidth, 0, overscanColumns);
        return new DataGridViewportLayout(
            rowCount,
            safeRowH,
            firstRow,
            lastRow,
            totalH,
            (double[])colMetrics.ColumnLefts,
            (double[])colMetrics.ColumnWidths,
            colMetrics.FirstVisibleColumn,
            colMetrics.LastVisibleColumn,
            colMetrics.TotalContentWidth,
            tops,
            heights);
    }

    /// <summary>Returns the top Y coordinate (in content space) of <paramref name="rowIndex"/>.</summary>
    public double RowTop(int rowIndex)
    {
        int idx = Math.Max(0, rowIndex);
        if (_rowTops is not null && idx < _rowTops.Length)
        {
            return _rowTops[idx];
        }
        return idx * RowHeight;
    }

    /// <summary>Returns the height of <paramref name="rowIndex"/>.</summary>
    public double RowHeightAt(int rowIndex)
    {
        if (_rowHeights is not null && (uint)rowIndex < (uint)_rowHeights.Length)
        {
            return _rowHeights[rowIndex];
        }
        return RowHeight;
    }

    /// <summary>O(1) (fixed height) or O(log N) (variable height) hit test mapping content Y coordinate to a row index (-1 if empty or out of bounds).</summary>
    public int RowAtY(double y)
    {
        if (TotalRowCount == 0 || y < 0.0)
        {
            return -1;
        }
        if (_rowTops is not null && _rowHeights is not null)
        {
            return FindColumnAt(_rowTops, _rowHeights, y);
        }
        int idx = (int)Math.Floor(y / RowHeight);
        return Math.Clamp(idx, 0, TotalRowCount - 1);
    }

    /// <summary>
    /// Computes the visible slice [First..Last] inside the center (non-pinned) column range along with left/right spacer widths.
    /// Runs in O(log C).
    /// </summary>
    public (int FirstCenterOffset, int LastCenterOffset, double LeftSpacerWidth, double RightSpacerWidth) ComputeCenterWindow(
        int leftPinCount,
        int rightPinCount,
        double scrollLeft,
        double viewportWidth,
        int overscanColumns = 2)
    {
        int totalCols = ColumnWidths.Count;
        int centerStart = Math.Clamp(leftPinCount, 0, totalCols);
        int centerEnd = Math.Clamp(totalCols - rightPinCount, centerStart, totalCols);
        int centerCount = centerEnd - centerStart;
        if (centerCount <= 0)
        {
            return (0, -1, 0.0, 0.0);
        }

        if (!double.IsFinite(viewportWidth) || viewportWidth <= 0.0)
        {
            return (0, centerCount - 1, 0.0, 0.0);
        }

        double leftPinnedW = 0.0;
        for (int i = 0; i < centerStart; i++) leftPinnedW += ColumnWidths[i];
        double rightPinnedW = 0.0;
        for (int i = centerEnd; i < totalCols; i++) rightPinnedW += ColumnWidths[i];

        double availW = Math.Max(1.0, viewportWidth - leftPinnedW - rightPinnedW);
        var centerLefts = new double[centerCount];
        var centerWidths = new double[centerCount];
        double cursor = 0.0;
        for (int i = 0; i < centerCount; i++)
        {
            double w = ColumnWidths[centerStart + i];
            centerLefts[i] = cursor;
            centerWidths[i] = w;
            cursor += w;
        }

        double clampedScroll = Math.Max(0.0, double.IsFinite(scrollLeft) ? scrollLeft : 0.0);
        int rawFirst = FindColumnAt(centerLefts, centerWidths, clampedScroll);
        int rawLast = FindColumnAt(centerLefts, centerWidths, Math.Max(clampedScroll, clampedScroll + availW - 0.001));
        int safeOverscan = Math.Max(0, overscanColumns);
        int first = Math.Clamp(rawFirst - safeOverscan, 0, centerCount - 1);
        int last = Math.Clamp(Math.Max(rawFirst, rawLast) + safeOverscan, first, centerCount - 1);

        double leftSpacer = centerLefts[first];
        double rightSpacer = Math.Max(0.0, cursor - (centerLefts[last] + centerWidths[last]));
        return (first, last, leftSpacer, rightSpacer);
    }

    /// <summary>O(log C) hit test mapping content X coordinate to a column index (-1 if empty or before 0).</summary>
    public int ColumnAtX(double x)
    {
        if (ColumnWidths.Count == 0 || x < 0.0)
        {
            return -1;
        }
        return FindColumnAt(ColumnLefts, ColumnWidths, x);
    }

    private static int FindColumnAt(IReadOnlyList<double> lefts, IReadOnlyList<double> widths, double x)
    {
        int count = widths.Count;
        if (count == 0)
        {
            return -1;
        }
        if (x <= 0.0)
        {
            return 0;
        }

        int lo = 0;
        int hi = count - 1;
        while (lo < hi)
        {
            int mid = lo + ((hi - lo) >> 1);
            double right = lefts[mid] + widths[mid];
            if (x < right)
            {
                hi = mid;
            }
            else
            {
                lo = mid + 1;
            }
        }
        return lo;
    }
}
