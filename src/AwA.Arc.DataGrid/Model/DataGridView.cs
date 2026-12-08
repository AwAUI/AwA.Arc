using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AwA.Arc.DataGrid;

/// <summary>Collapsible group header node in a grouped <see cref="DataGridView"/>.</summary>
public sealed class DataGridGroupNode
{
    public required string Id { get; init; }

    public required string ColumnKey { get; init; }

    public object? Value { get; init; }

    public required string DisplayLabel { get; init; }

    public int Level { get; init; }

    public required int[] SourceIndices { get; init; }

    public int RowCount => SourceIndices.Length;

    public IReadOnlyList<DataGridGroupNode>? Children { get; init; }

    public required IReadOnlyDictionary<string, decimal?> Aggregates { get; init; }
}

/// <summary>One display line in the grid body: either a collapsible group header or a data row.</summary>
public readonly record struct DataGridViewLine(
    bool IsGroupHeader,
    DataGridGroupNode? Group,
    DataGridRow? Row,
    int SourceIndex,
    int DisplayRowIndex,
    int RowNumber);

/// <summary>Input specification for building a <see cref="DataGridView"/>.</summary>
public sealed class DataGridViewQuery
{
    public IReadOnlyList<DataGridSort> Sorts { get; init; } = Array.Empty<DataGridSort>();

    public IReadOnlyDictionary<string, DataGridFilter> Filters { get; init; } =
        new Dictionary<string, DataGridFilter>(StringComparer.Ordinal);

    public string SearchQuery { get; init; } = string.Empty;

    public IReadOnlyList<string> GroupBy { get; init; } = Array.Empty<string>();

    public IReadOnlySet<string>? CollapsedGroups { get; init; }

    public IReadOnlySet<string>? HiddenColumns { get; init; }

    public IReadOnlyList<string>? ColumnOrder { get; init; }

    public IReadOnlyDictionary<string, DataGridPinSide>? PinOverrides { get; init; }

    public CultureInfo? Culture { get; init; }
}

/// <summary>
/// Materialized view pipeline over a <see cref="DataGridStore"/>: resolves visible/pinned columns,
/// filters rows (expression + global search), sorts stably across multiple keys, separates top/bottom
/// pinned rows, builds nested collapsible groups with per-column aggregates, and computes totals.
/// Designed for 10,000+ rows.
/// </summary>
public sealed class DataGridView
{
    public static readonly DataGridView Empty = new();

    private DataGridView()
    {
    }

    public int StoreVersion { get; private set; } = -1;

    /// <summary>Visible columns pinned to the left edge.</summary>
    public IReadOnlyList<DataGridColumn> LeftPinnedColumns { get; private set; } = Array.Empty<DataGridColumn>();

    /// <summary>Visible scrollable center columns.</summary>
    public IReadOnlyList<DataGridColumn> CenterColumns { get; private set; } = Array.Empty<DataGridColumn>();

    /// <summary>Visible columns pinned to the right edge.</summary>
    public IReadOnlyList<DataGridColumn> RightPinnedColumns { get; private set; } = Array.Empty<DataGridColumn>();

    /// <summary>All visible columns in display order: LeftPinned -> Center -> RightPinned.</summary>
    public IReadOnlyList<DataGridColumn> VisibleColumns { get; private set; } = Array.Empty<DataGridColumn>();

    /// <summary>Source indices of all filtered rows (including top/bottom pinned and collapsed groups).</summary>
    public int[] FilteredSourceIndices { get; private set; } = Array.Empty<int>();

    /// <summary>All filtered rows in display order.</summary>
    public IReadOnlyList<DataGridRow> FilteredRows { get; private set; } = Array.Empty<DataGridRow>();

    /// <summary>Rows pinned to the top edge (frozen above scrollable body).</summary>
    public IReadOnlyList<DataGridRow> TopPinnedRows { get; private set; } = Array.Empty<DataGridRow>();

    /// <summary>Rows pinned to the bottom edge (frozen below scrollable body, above totals).</summary>
    public IReadOnlyList<DataGridRow> BottomPinnedRows { get; private set; } = Array.Empty<DataGridRow>();

    /// <summary>Scrollable body lines (group headers + unpinned data rows outside collapsed groups).</summary>
    public IReadOnlyList<DataGridViewLine> BodyLines { get; private set; } = Array.Empty<DataGridViewLine>();

    /// <summary>All visible data rows in selection row space (TopPinned + visible Body data rows + BottomPinned).</summary>
    public IReadOnlyList<DataGridRow> DisplayRows { get; private set; } = Array.Empty<DataGridRow>();

    /// <summary>Top-level group nodes when grouping is active; null when ungrouped.</summary>
    public IReadOnlyList<DataGridGroupNode>? Groups { get; private set; }

    public bool IsGrouped => Groups is { Count: > 0 };

    /// <summary>Summary totals keyed by column key across all filtered rows.</summary>
    public IReadOnlyDictionary<string, decimal?> Totals { get; private set; } =
        new Dictionary<string, decimal?>(StringComparer.Ordinal);

    /// <summary>Builds a complete view from <paramref name="store"/> and <paramref name="query"/>.</summary>
    public static DataGridView Build(DataGridStore store, DataGridViewQuery? query = null)
    {
        ArgumentNullException.ThrowIfNull(store);
        query ??= new DataGridViewQuery();
        CultureInfo culture = query.Culture ?? CultureInfo.InvariantCulture;

        var view = new DataGridView { StoreVersion = store.Version };

        // 1. Resolve column order, visibility, and Left/Center/Right pinning
        ResolveColumns(store, query, out var leftCols, out var centerCols, out var rightCols, out var visibleCols);
        view.LeftPinnedColumns = leftCols;
        view.CenterColumns = centerCols;
        view.RightPinnedColumns = rightCols;
        view.VisibleColumns = visibleCols;

        // 2. Filter rows (column filter expressions + global search)
        Func<int, bool>? matcher = CreateMatcher(store, visibleCols, query, culture);
        var topIndices = new List<int>();
        var bodyIndices = new List<int>();
        var bottomIndices = new List<int>();

        for (int i = 0; i < store.RowCount; i++)
        {
            if (matcher is not null && !matcher(i))
            {
                continue;
            }
            switch (store.Rows[i].PinSide)
            {
                case DataGridRowPinSide.Top:
                    topIndices.Add(i);
                    break;
                case DataGridRowPinSide.Bottom:
                    bottomIndices.Add(i);
                    break;
                default:
                    bodyIndices.Add(i);
                    break;
            }
        }

        // 3. Multi-column sorting (applied to unpinned body rows; pinned top/bottom rows stay stable in their pin bands)
        int[] sortedBody = bodyIndices.ToArray();
        var activeSorts = new List<DataGridSort>();
        for (int i = 0; i < query.Sorts.Count; i++)
        {
            DataGridSort s = query.Sorts[i];
            if (s.Direction != DataGridSortDirection.None && store.IndexOfColumn(s.Key) >= 0)
            {
                activeSorts.Add(s);
            }
        }

        if (activeSorts.Count > 0 && sortedBody.Length > 1)
        {
            var values = new object?[activeSorts.Count][];
            var orders = new IReadOnlyDictionary<string, int>?[activeSorts.Count];
            for (int k = 0; k < activeSorts.Count; k++)
            {
                int colIdx = store.IndexOfColumn(activeSorts[k].Key);
                values[k] = store.GetNormalizedColumn(colIdx);
                DataGridColumn col = store.Columns[colIdx];
                orders[k] = col.ColumnType == DataGridColumnType.Select && col.SelectOptions is { Count: > 0 }
                    ? DataGridSorting.OptionOrder(col.SelectOptions)
                    : null;
            }
            DataGridSorting.SortIndices(sortedBody, values, activeSorts, orders, culture);
        }

        // 4. Grouping over body rows
        var groupCols = new List<int>();
        var seenGroup = new HashSet<int>();
        for (int i = 0; i < query.GroupBy.Count; i++)
        {
            int colIdx = store.IndexOfColumn(query.GroupBy[i]);
            if (colIdx >= 0 && seenGroup.Add(colIdx))
            {
                groupCols.Add(colIdx);
            }
        }

        var topRows = new List<DataGridRow>(topIndices.Count);
        for (int i = 0; i < topIndices.Count; i++) topRows.Add(store.Rows[topIndices[i]]);

        var bottomRows = new List<DataGridRow>(bottomIndices.Count);
        for (int i = 0; i < bottomIndices.Count; i++) bottomRows.Add(store.Rows[bottomIndices[i]]);

        var displayRows = new List<DataGridRow>(topIndices.Count + sortedBody.Length + bottomIndices.Count);
        displayRows.AddRange(topRows);

        var bodyLines = new List<DataGridViewLine>(sortedBody.Length);
        int[] orderedBodyIndices;

        if (groupCols.Count > 0)
        {
            DataGridGroupNode[] groups = BuildGroups(store, visibleCols, sortedBody, groupCols, 0, string.Empty, activeSorts, culture);
            view.Groups = groups;

            var flattened = new List<int>(sortedBody.Length);
            IReadOnlySet<string>? collapsed = query.CollapsedGroups;
            int rowNumber = topRows.Count + 1;

            void ExpandGroup(DataGridGroupNode node)
            {
                bodyLines.Add(new DataGridViewLine(true, node, null, -1, displayRows.Count, 0));
                if (collapsed is not null && collapsed.Contains(node.Id))
                {
                    return;
                }
                if (node.Children is { Count: > 0 } children)
                {
                    for (int i = 0; i < children.Count; i++)
                    {
                        ExpandGroup(children[i]);
                    }
                    return;
                }
                for (int i = 0; i < node.SourceIndices.Length; i++)
                {
                    int srcIdx = node.SourceIndices[i];
                    DataGridRow row = store.Rows[srcIdx];
                    int dispIdx = displayRows.Count;
                    displayRows.Add(row);
                    bodyLines.Add(new DataGridViewLine(false, null, row, srcIdx, dispIdx, rowNumber++));
                }
            }

            for (int g = 0; g < groups.Length; g++)
            {
                flattened.AddRange(groups[g].SourceIndices);
                ExpandGroup(groups[g]);
            }
            orderedBodyIndices = flattened.ToArray();
        }
        else
        {
            orderedBodyIndices = sortedBody;
            int rowNumber = topRows.Count + 1;
            for (int i = 0; i < sortedBody.Length; i++)
            {
                int srcIdx = sortedBody[i];
                DataGridRow row = store.Rows[srcIdx];
                int dispIdx = displayRows.Count;
                displayRows.Add(row);
                bodyLines.Add(new DataGridViewLine(false, null, row, srcIdx, dispIdx, rowNumber++));
            }
        }

        displayRows.AddRange(bottomRows);

        // Combine all filtered indices (Top + Body + Bottom)
        int totalFiltered = topIndices.Count + orderedBodyIndices.Length + bottomIndices.Count;
        var allFilteredIndices = new int[totalFiltered];
        var allFilteredRows = new List<DataGridRow>(totalFiltered);
        int cursor = 0;
        for (int i = 0; i < topIndices.Count; i++)
        {
            allFilteredIndices[cursor++] = topIndices[i];
            allFilteredRows.Add(store.Rows[topIndices[i]]);
        }
        for (int i = 0; i < orderedBodyIndices.Length; i++)
        {
            allFilteredIndices[cursor++] = orderedBodyIndices[i];
            allFilteredRows.Add(store.Rows[orderedBodyIndices[i]]);
        }
        for (int i = 0; i < bottomIndices.Count; i++)
        {
            allFilteredIndices[cursor++] = bottomIndices[i];
            allFilteredRows.Add(store.Rows[bottomIndices[i]]);
        }

        view.TopPinnedRows = topRows;
        view.BottomPinnedRows = bottomRows;
        view.BodyLines = bodyLines;
        view.DisplayRows = displayRows;
        view.FilteredSourceIndices = allFilteredIndices;
        view.FilteredRows = allFilteredRows;

        // 5. Compute column totals across all filtered rows
        view.Totals = ComputeAggregates(store, visibleCols, allFilteredIndices);
        return view;
    }

    private static void ResolveColumns(
        DataGridStore store,
        DataGridViewQuery query,
        out List<DataGridColumn> left,
        out List<DataGridColumn> center,
        out List<DataGridColumn> right,
        out List<DataGridColumn> visible)
    {
        var ordered = new List<DataGridColumn>(store.ColumnCount);
        var added = new HashSet<string>(StringComparer.Ordinal);

        if (query.ColumnOrder is { Count: > 0 } order)
        {
            for (int i = 0; i < order.Count; i++)
            {
                DataGridColumn? col = store.GetColumn(order[i]);
                if (col is not null && added.Add(col.Key))
                {
                    ordered.Add(col);
                }
            }
        }
        for (int i = 0; i < store.ColumnCount; i++)
        {
            DataGridColumn col = store.Columns[i];
            if (added.Add(col.Key))
            {
                ordered.Add(col);
            }
        }

        left = new List<DataGridColumn>();
        center = new List<DataGridColumn>();
        right = new List<DataGridColumn>();

        for (int i = 0; i < ordered.Count; i++)
        {
            DataGridColumn col = ordered[i];
            bool isHidden = query.HiddenColumns is not null
                ? query.HiddenColumns.Contains(col.Key)
                : col.Hidden;
            if (isHidden)
            {
                continue;
            }

            DataGridPinSide pin = col.PinSide;
            if (query.PinOverrides is not null && query.PinOverrides.TryGetValue(col.Key, out DataGridPinSide ov))
            {
                pin = ov;
            }

            switch (pin)
            {
                case DataGridPinSide.Left:
                    left.Add(col);
                    break;
                case DataGridPinSide.Right:
                    right.Add(col);
                    break;
                default:
                    center.Add(col);
                    break;
            }
        }

        visible = new List<DataGridColumn>(left.Count + center.Count + right.Count);
        visible.AddRange(left);
        visible.AddRange(center);
        visible.AddRange(right);

        if (visible.Count == 0 && store.ColumnCount > 0)
        {
            DataGridColumn fallback = store.Columns[0];
            center.Add(fallback);
            visible.Add(fallback);
        }
    }

    private static Func<int, bool>? CreateMatcher(
        DataGridStore store,
        IReadOnlyList<DataGridColumn> visibleCols,
        DataGridViewQuery query,
        CultureInfo culture)
    {
        var tests = new List<Func<int, bool>>();

        foreach (var (colKey, filter) in query.Filters)
        {
            int colIdx = store.IndexOfColumn(colKey);
            if (colIdx < 0 || filter is null)
            {
                continue;
            }

            DataGridColumn col = store.Columns[colIdx];
            object?[] colVals = store.GetNormalizedColumn(colIdx);

            if (filter.Values is { Count: > 0 } keepValues)
            {
                var set = new HashSet<string>(keepValues, StringComparer.OrdinalIgnoreCase);
                tests.Add(rowIdx => set.Contains(DataGridSorting.TextOf(colVals[rowIdx])));
                continue;
            }

            if (!string.IsNullOrWhiteSpace(filter.Expression))
            {
                Func<object?, bool>? pred = DataGridFilterExpression.Compile(col.ColumnType, filter.Expression, culture);
                if (pred is not null)
                {
                    tests.Add(rowIdx => pred(colVals[rowIdx]));
                }
            }
        }

        string search = (query.SearchQuery ?? string.Empty).Trim();
        if (search.Length > 0 && visibleCols.Count > 0)
        {
            string[] words = search.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (words.Length > 0)
            {
                var searchCols = new (object?[] Values, DataGridColumn Col)[visibleCols.Count];
                for (int i = 0; i < visibleCols.Count; i++)
                {
                    int colIdx = store.IndexOfColumn(visibleCols[i].Key);
                    searchCols[i] = (store.GetNormalizedColumn(colIdx), visibleCols[i]);
                }

                CompareInfo compare = culture.CompareInfo;
                const CompareOptions opts = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace | CompareOptions.IgnoreWidth | CompareOptions.IgnoreKanaType;

                tests.Add(rowIdx =>
                {
                    for (int w = 0; w < words.Length; w++)
                    {
                        string word = words[w];
                        bool matched = false;
                        for (int c = 0; c < searchCols.Length; c++)
                        {
                            object? val = searchCols[c].Values[rowIdx];
                            if (val is null) continue;
                            string rawText = DataGridSorting.TextOf(val);
                            if (compare.IndexOf(rawText, word, opts) >= 0)
                            {
                                matched = true;
                                break;
                            }
                            string dispText = DataGridValueFormat.Format(val, searchCols[c].Col, culture);
                            if (!string.Equals(dispText, rawText, StringComparison.Ordinal) &&
                                compare.IndexOf(dispText, word, opts) >= 0)
                            {
                                matched = true;
                                break;
                            }
                        }
                        if (!matched) return false;
                    }
                    return true;
                });
            }
        }

        if (tests.Count == 0)
        {
            return null;
        }

        Func<int, bool>[] allTests = tests.ToArray();
        return rowIdx =>
        {
            for (int i = 0; i < allTests.Length; i++)
            {
                if (!allTests[i](rowIdx))
                {
                    return false;
                }
            }
            return true;
        };
    }

    private static DataGridGroupNode[] BuildGroups(
        DataGridStore store,
        IReadOnlyList<DataGridColumn> visibleCols,
        int[] rows,
        List<int> groupCols,
        int level,
        string parentId,
        List<DataGridSort> activeSorts,
        CultureInfo culture)
    {
        int colIdx = groupCols[level];
        DataGridColumn col = store.Columns[colIdx];
        object?[] values = store.GetNormalizedColumn(colIdx);

        var buckets = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        var order = new List<string>();
        var firstVal = new Dictionary<string, object?>(StringComparer.Ordinal);

        for (int i = 0; i < rows.Length; i++)
        {
            int srcIdx = rows[i];
            object? val = values[srcIdx];
            string key = DataGridSorting.TextOf(val);
            if (!buckets.TryGetValue(key, out List<int>? list))
            {
                list = new List<int>();
                buckets[key] = list;
                order.Add(key);
                firstVal[key] = val;
            }
            list.Add(srcIdx);
        }

        // Sort group buckets according to column sort direction (default Ascending)
        DataGridSortDirection dir = DataGridSortDirection.Ascending;
        for (int s = 0; s < activeSorts.Count; s++)
        {
            if (string.Equals(activeSorts[s].Key, col.Key, StringComparison.Ordinal))
            {
                dir = activeSorts[s].Direction;
                break;
            }
        }

        IReadOnlyDictionary<string, int>? optOrder = col.ColumnType == DataGridColumnType.Select && col.SelectOptions is { Count: > 0 }
            ? DataGridSorting.OptionOrder(col.SelectOptions)
            : null;

        string[] keys = order.ToArray();
        var groupVals = new object?[][] { keys.Select(k => firstVal[k]).ToArray() };
        var idxOrder = new int[keys.Length];
        for (int i = 0; i < idxOrder.Length; i++) idxOrder[i] = i;
        DataGridSorting.SortIndices(idxOrder, groupVals, [new DataGridSort(col.Key, dir)], [optOrder], culture);

        var nodes = new DataGridGroupNode[idxOrder.Length];
        for (int i = 0; i < idxOrder.Length; i++)
        {
            string key = keys[idxOrder[i]];
            int[] members = buckets[key].ToArray();
            string id = parentId.Length == 0 ? $"{col.Key}={key}" : $"{parentId}\u001f{col.Key}={key}";
            object? rawVal = firstVal[key];
            string label = DataGridSorting.IsEmpty(rawVal)
                ? "(Empty)"
                : DataGridValueFormat.Format(rawVal, col, culture);

            DataGridGroupNode[]? children = null;
            if (level + 1 < groupCols.Count)
            {
                children = BuildGroups(store, visibleCols, members, groupCols, level + 1, id, activeSorts, culture);
                var combined = new List<int>(members.Length);
                for (int c = 0; c < children.Length; c++) combined.AddRange(children[c].SourceIndices);
                members = combined.ToArray();
            }

            nodes[i] = new DataGridGroupNode
            {
                Id = id,
                ColumnKey = col.Key,
                Value = rawVal,
                DisplayLabel = label,
                Level = level,
                SourceIndices = members,
                Children = children,
                Aggregates = ComputeAggregates(store, visibleCols, members),
            };
        }

        return nodes;
    }

    private static Dictionary<string, decimal?> ComputeAggregates(
        DataGridStore store,
        IReadOnlyList<DataGridColumn> columns,
        int[] rowIndices)
    {
        var result = new Dictionary<string, decimal?>(columns.Count, StringComparer.Ordinal);
        for (int c = 0; c < columns.Count; c++)
        {
            DataGridColumn col = columns[c];
            DataGridAggregate agg = col.Aggregate != DataGridAggregate.None
                ? col.Aggregate
                : DataGridAggregates.DefaultFor(col.ColumnType);
            if (agg == DataGridAggregate.None)
            {
                continue;
            }

            int colIdx = store.IndexOfColumn(col.Key);
            if (colIdx < 0) continue;
            object?[] values = store.GetNormalizedColumn(colIdx);

            var acc = new DataGridAggregates.Accumulator();
            for (int r = 0; r < rowIndices.Length; r++)
            {
                acc.Add(values[rowIndices[r]]);
            }
            result[col.Key] = acc.Result(agg);
        }
        return result;
    }
}
