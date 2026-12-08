using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;

namespace AwA.Arc.DataGrid;

/// <summary>
/// Exports filtered, selected, or full grid data to CSV, TSV, AOT-safe JSON, and zero-dependency OOXML <c>.xlsx</c>.
/// </summary>
public static class DataGridExporter
{
    public static string ExportToCsv(
        DataGridStore store,
        DataGridView view,
        DataGridExportScope scope = DataGridExportScope.Filtered,
        DataGridSelection? selection = null,
        bool includeHeaders = true,
        bool neutralizeFormulas = true,
        CultureInfo? culture = null)
    {
        List<List<string>> matrix = BuildTextMatrix(store, view, scope, selection, includeHeaders, culture);
        return DataGridClipboardText.ToCsv(matrix, neutralizeFormulas);
    }

    public static string ExportToTsv(
        DataGridStore store,
        DataGridView view,
        DataGridExportScope scope = DataGridExportScope.Filtered,
        DataGridSelection? selection = null,
        bool includeHeaders = true,
        CultureInfo? culture = null)
    {
        List<List<string>> matrix = BuildTextMatrix(store, view, scope, selection, includeHeaders, culture);
        return DataGridClipboardText.ToTsv(matrix);
    }

    /// <summary>Exports rows as an AOT-safe JSON array of objects using <see cref="Utf8JsonWriter"/> (zero reflection).</summary>
    public static string ExportToJson(
        DataGridStore store,
        DataGridView view,
        DataGridExportScope scope = DataGridExportScope.Filtered,
        DataGridSelection? selection = null,
        bool indented = false)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(view);

        (IReadOnlyList<DataGridColumn> cols, IReadOnlyList<DataGridRow> rows) = ResolveScope(store, view, scope, selection);

        using var ms = new MemoryStream();
        using (var writer = new Utf8JsonWriter(ms, new JsonWriterOptions { Indented = indented }))
        {
            writer.WriteStartArray();
            for (int r = 0; r < rows.Count; r++)
            {
                DataGridRow row = rows[r];
                writer.WriteStartObject();
                writer.WriteString("id", row.Id);
                for (int c = 0; c < cols.Count; c++)
                {
                    DataGridColumn col = cols[c];
                    object? val = store.GetValue(row.Id, col.Key);
                    writer.WritePropertyName(col.Key);
                    WriteJsonValue(writer, val);
                }
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
        }
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    /// <summary>Exports rows to an OOXML <c>.xlsx</c> workbook byte array.</summary>
    public static byte[] ExportToXlsx(
        DataGridStore store,
        DataGridView view,
        DataGridExportScope scope = DataGridExportScope.Filtered,
        DataGridSelection? selection = null,
        DataGridXlsxOptions? options = null)
    {
        using var ms = new MemoryStream();
        WriteXlsx(ms, store, view, scope, selection, options);
        return ms.ToArray();
    }

    /// <summary>Writes an OOXML <c>.xlsx</c> workbook directly to <paramref name="stream"/>.</summary>
    public static void WriteXlsx(
        Stream stream,
        DataGridStore store,
        DataGridView view,
        DataGridExportScope scope = DataGridExportScope.Filtered,
        DataGridSelection? selection = null,
        DataGridXlsxOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(view);

        (IReadOnlyList<DataGridColumn> cols, IReadOnlyList<DataGridRow> rows) = ResolveScope(store, view, scope, selection);

        var xlsxCols = new DataGridXlsxColumn[cols.Count];
        for (int c = 0; c < cols.Count; c++)
        {
            DataGridColumn col = cols[c];
            DataGridAggregate agg = col.Aggregate != DataGridAggregate.None
                ? col.Aggregate
                : DataGridAggregates.DefaultFor(col.ColumnType);
            xlsxCols[c] = new DataGridXlsxColumn(col.Header, col.CellFormat, agg, col.Width);
        }

        IReadOnlyList<DataGridExportNode> nodes;
        if (scope == DataGridExportScope.Filtered && view.IsGrouped && view.Groups is { Count: > 0 })
        {
            nodes = BuildGroupExportNodes(store, cols, view.Groups);
        }
        else
        {
            var flat = new DataGridExportNode[rows.Count];
            for (int r = 0; r < rows.Count; r++)
            {
                var rowVals = new object?[cols.Count];
                for (int c = 0; c < cols.Count; c++)
                {
                    rowVals[c] = store.GetValue(rows[r].Id, cols[c].Key);
                }
                flat[r] = DataGridExportNode.Row(rowVals);
            }
            nodes = flat;
        }

        DataGridXlsxOptions resolvedOptions = options ?? new DataGridXlsxOptions
        {
            FreezeColumns = scope == DataGridExportScope.Selected ? 0 : view.LeftPinnedColumns.Count,
        };
        DataGridXlsx.Write(stream, xlsxCols, nodes, resolvedOptions);
    }

    private static List<List<string>> BuildTextMatrix(
        DataGridStore store,
        DataGridView view,
        DataGridExportScope scope,
        DataGridSelection? selection,
        bool includeHeaders,
        CultureInfo? culture)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(view);

        (IReadOnlyList<DataGridColumn> cols, IReadOnlyList<DataGridRow> rows) = ResolveScope(store, view, scope, selection);
        var matrix = new List<List<string>>(rows.Count + (includeHeaders ? 1 : 0));

        if (includeHeaders)
        {
            var headerRow = new List<string>(cols.Count);
            for (int c = 0; c < cols.Count; c++) headerRow.Add(cols[c].Header);
            matrix.Add(headerRow);
        }

        for (int r = 0; r < rows.Count; r++)
        {
            DataGridRow row = rows[r];
            var line = new List<string>(cols.Count);
            for (int c = 0; c < cols.Count; c++)
            {
                object? val = store.GetValue(row.Id, cols[c].Key);
                string cell = culture is not null
                    ? DataGridValueFormat.Format(val, cols[c], culture)
                    : DataGridClipboardText.RawValue(val);
                line.Add(cell);
            }
            matrix.Add(line);
        }
        return matrix;
    }

    private static (IReadOnlyList<DataGridColumn> Columns, IReadOnlyList<DataGridRow> Rows) ResolveScope(
        DataGridStore store,
        DataGridView view,
        DataGridExportScope scope,
        DataGridSelection? selection)
    {
        if (scope == DataGridExportScope.All)
        {
            return (store.Columns, store.Rows);
        }

        if (scope == DataGridExportScope.Selected && selection is not null)
        {
            if (selection.SelectedRowIds.Count > 0)
            {
                var selectedRows = new List<DataGridRow>();
                for (int r = 0; r < view.FilteredRows.Count; r++)
                {
                    if (selection.SelectedRowIds.Contains(view.FilteredRows[r].Id))
                    {
                        selectedRows.Add(view.FilteredRows[r]);
                    }
                }
                return (view.VisibleColumns, selectedRows);
            }

            if (selection.PrimaryRange is { } range)
            {
                DataGridCellRange norm = range.Normalize();
                var cols = new List<DataGridColumn>();
                for (int c = Math.Max(0, norm.MinColumn); c <= Math.Min(view.VisibleColumns.Count - 1, norm.MaxColumn); c++)
                {
                    cols.Add(view.VisibleColumns[c]);
                }
                var rows = new List<DataGridRow>();
                for (int r = Math.Max(0, norm.MinRow); r <= Math.Min(view.DisplayRows.Count - 1, norm.MaxRow); r++)
                {
                    rows.Add(view.DisplayRows[r]);
                }
                return (cols, rows);
            }
        }

        return (view.VisibleColumns, view.FilteredRows);
    }

    private static DataGridExportNode[] BuildGroupExportNodes(
        DataGridStore store,
        IReadOnlyList<DataGridColumn> cols,
        IReadOnlyList<DataGridGroupNode> groups)
    {
        var result = new DataGridExportNode[groups.Count];
        for (int g = 0; g < groups.Count; g++)
        {
            DataGridGroupNode node = groups[g];
            DataGridExportNode[] children;
            if (node.Children is { Count: > 0 } subGroups)
            {
                children = BuildGroupExportNodes(store, cols, subGroups);
            }
            else
            {
                children = new DataGridExportNode[node.SourceIndices.Length];
                for (int i = 0; i < node.SourceIndices.Length; i++)
                {
                    DataGridRow row = store.Rows[node.SourceIndices[i]];
                    var vals = new object?[cols.Count];
                    for (int c = 0; c < cols.Count; c++) vals[c] = store.GetValue(row.Id, cols[c].Key);
                    children[i] = DataGridExportNode.Row(vals);
                }
            }
            result[g] = DataGridExportNode.Group(node.DisplayLabel, children);
        }
        return result;
    }

    private static void WriteJsonValue(Utf8JsonWriter writer, object? value)
    {
        switch (value)
        {
            case null:
                writer.WriteNullValue();
                break;
            case string s:
                writer.WriteStringValue(s);
                break;
            case decimal d:
                writer.WriteNumberValue(d);
                break;
            case int i:
                writer.WriteNumberValue(i);
                break;
            case long l:
                writer.WriteNumberValue(l);
                break;
            case double dbl when double.IsFinite(dbl):
                writer.WriteNumberValue(dbl);
                break;
            case float f when float.IsFinite(f):
                writer.WriteNumberValue(f);
                break;
            case bool b:
                writer.WriteBooleanValue(b);
                break;
            case DateOnly day:
                writer.WriteStringValue(day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                break;
            case DateTime dt:
                writer.WriteStringValue(dt.ToString("O", CultureInfo.InvariantCulture));
                break;
            default:
                writer.WriteStringValue(value.ToString());
                break;
        }
    }
}
