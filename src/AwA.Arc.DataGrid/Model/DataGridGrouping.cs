using System;
using System.Collections.Generic;
using System.Globalization;

namespace AwA.Arc.DataGrid;

/// <summary>Descriptor for a single summary aggregation attached to a column (supports multiple summaries per column).</summary>
public sealed class DataGridAggregateDefinition
{
    public DataGridAggregateDefinition()
    {
    }

    public DataGridAggregateDefinition(
        DataGridAggregate kind,
        string? label = null,
        Func<IReadOnlyList<object?>, decimal?>? customDelegate = null,
        Func<IReadOnlyList<object?>, string>? customTextDelegate = null)
    {
        Kind = kind;
        Label = label;
        CustomDelegate = customDelegate;
        CustomTextDelegate = customTextDelegate;
    }

    public DataGridAggregate Kind { get; init; } = DataGridAggregate.None;

    public string? Label { get; init; }

    /// <summary>Optional custom numeric aggregate delegate invoked when <see cref="Kind"/> is <see cref="DataGridAggregate.Custom"/>.</summary>
    public Func<IReadOnlyList<object?>, decimal?>? CustomDelegate { get; init; }

    /// <summary>Optional custom text aggregate delegate producing an arbitrary display string.</summary>
    public Func<IReadOnlyList<object?>, string>? CustomTextDelegate { get; init; }

    public string EffectiveLabel => !string.IsNullOrEmpty(Label)
        ? Label
        : Kind switch
        {
            DataGridAggregate.Sum => "Sum",
            DataGridAggregate.Avg => "Avg",
            DataGridAggregate.Min => "Min",
            DataGridAggregate.Max => "Max",
            DataGridAggregate.Count => "Cnt",
            DataGridAggregate.Custom => "Custom",
            _ => string.Empty,
        };
}

/// <summary>Evaluated summary result for one aggregate definition on a column.</summary>
public readonly record struct DataGridAggregateResult(
    DataGridAggregate Kind,
    string Label,
    decimal? Value,
    string? TextOverride = null)
{
    public string Format(DataGridColumn column, CultureInfo? culture = null)
    {
        if (TextOverride is not null) return TextOverride;
        if (!Value.HasValue) return "—";
        if (Kind == DataGridAggregate.Custom)
        {
            return DataGridValueFormat.FormatNumber(Value.Value, column.CellFormat, culture);
        }
        return DataGridValueFormat.FormatAggregate(Value.Value, column, Kind, culture);
    }
}

/// <summary>Banded / multi-level column header group definition.</summary>
public sealed class DataGridColumnGroup
{
    public required string Id { get; init; }

    public required string Header { get; init; }

    /// <summary>Column keys belonging directly to this band header.</summary>
    public IReadOnlyList<string> ColumnKeys { get; init; } = Array.Empty<string>();

    /// <summary>Optional nested child column groups for multi-level banded headers.</summary>
    public IReadOnlyList<DataGridColumnGroup>? Children { get; init; }
}

/// <summary>Vertical cell-merge metadata computed across visible body lines.</summary>
public readonly record struct DataGridCellMergeSpan(bool IsHiddenByMerge, int RowSpan);

/// <summary>Computes vertical cell-merging spans for columns with <see cref="DataGridColumn.MergeSameValue"/> or <see cref="DataGridColumn.MergePredicate"/>.</summary>
public static class DataGridCellMerge
{
    /// <summary>
    /// Computes per-body-line vertical merge spans for a column. Returns null when merging is disabled for <paramref name="column"/>.
    /// </summary>
    public static DataGridCellMergeSpan[]? ComputeForColumn(
        DataGridStore store,
        DataGridView view,
        DataGridColumn column)
    {
        if (!column.MergeSameValue && column.MergePredicate is null)
        {
            return null;
        }

        int lineCount = view.BodyLines.Count;
        var spans = new DataGridCellMergeSpan[lineCount];
        for (int i = 0; i < lineCount; i++)
        {
            spans[i] = new DataGridCellMergeSpan(IsHiddenByMerge: false, RowSpan: 1);
        }

        int colIdx = store.IndexOfColumn(column.Key);
        if (colIdx < 0) return spans;
        object?[] colVals = store.GetNormalizedColumn(colIdx);

        int iLine = 0;
        while (iLine < lineCount)
        {
            DataGridViewLine anchorLine = view.BodyLines[iLine];
            if (anchorLine.IsGroupHeader || anchorLine.IsGroupFooter || anchorLine.Row is null || anchorLine.SourceIndex < 0)
            {
                iLine++;
                continue;
            }

            DataGridRow anchorRow = anchorLine.Row;
            object? anchorVal = colVals[anchorLine.SourceIndex];
            int span = 1;

            int next = iLine + 1;
            while (next < lineCount)
            {
                DataGridViewLine nextLine = view.BodyLines[next];
                if (nextLine.IsGroupHeader || nextLine.IsGroupFooter || nextLine.Row is null || nextLine.SourceIndex < 0)
                {
                    break;
                }

                bool canMerge = column.MergePredicate is { } pred
                    ? pred(anchorRow, nextLine.Row, column)
                    : Equals(anchorVal, colVals[nextLine.SourceIndex]) && !DataGridSorting.IsEmpty(anchorVal);

                if (!canMerge)
                {
                    break;
                }

                spans[next] = new DataGridCellMergeSpan(IsHiddenByMerge: true, RowSpan: 0);
                span++;
                next++;
            }

            spans[iLine] = new DataGridCellMergeSpan(IsHiddenByMerge: false, RowSpan: span);
            iLine = next;
        }

        return spans;
    }
}
