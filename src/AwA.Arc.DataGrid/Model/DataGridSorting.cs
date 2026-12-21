using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AwA.Arc.DataGrid;

/// <summary>
/// Type-aware multi-column stable sorting for grid rows.
/// Numbers compare numerically, dates chronologically, booleans logically, select values by option order,
/// and text naturally (<c>CompareOptions.NumericOrdering</c>). Empty values always sink to the bottom.
/// </summary>
public static class DataGridSorting
{
    private const CompareOptions TextOptions =
        CompareOptions.IgnoreCase |
        CompareOptions.IgnoreNonSpace |
        CompareOptions.IgnoreWidth |
        CompareOptions.IgnoreKanaType |
        CompareOptions.NumericOrdering;

    /// <summary>True for null or empty string values.</summary>
    public static bool IsEmpty(object? value)
        => value is null || value is string { Length: 0 };

    /// <summary>
    /// Cycles sort state for <paramref name="columnKey"/>: None -> Ascending -> Descending -> None.
    /// When <paramref name="multiSort"/> is true (Shift+Click), preserves other sort keys in priority order.
    /// </summary>
    public static IReadOnlyList<DataGridSort> ToggleSort(
        IReadOnlyList<DataGridSort> current,
        string columnKey,
        bool multiSort = false)
    {
        var next = multiSort ? new List<DataGridSort>(current) : new List<DataGridSort>(1);
        int idx = -1;
        for (int i = 0; i < current.Count; i++)
        {
            if (string.Equals(current[i].Key, columnKey, StringComparison.Ordinal))
            {
                idx = i;
                break;
            }
        }

        if (idx < 0 || current[idx].Direction == DataGridSortDirection.None)
        {
            if (idx >= 0 && multiSort)
            {
                next[idx] = new DataGridSort(columnKey, DataGridSortDirection.Ascending);
            }
            else
            {
                next.Add(new DataGridSort(columnKey, DataGridSortDirection.Ascending));
            }
        }
        else if (current[idx].Direction == DataGridSortDirection.Ascending)
        {
            if (multiSort)
            {
                next[idx] = new DataGridSort(columnKey, DataGridSortDirection.Descending);
            }
            else
            {
                next.Add(new DataGridSort(columnKey, DataGridSortDirection.Descending));
            }
        }
        else if (multiSort)
        {
            next.RemoveAt(idx);
        }
        // Single-column sort descending -> None leaves next empty.
        return next;
    }

    /// <summary>Compares two non-empty normalized values in ascending order.</summary>
    public static int Compare(
        object? a,
        object? b,
        IReadOnlyDictionary<string, int>? optionOrder = null,
        CultureInfo? culture = null)
    {
        culture ??= CultureInfo.InvariantCulture;
        if (optionOrder is not null && a is string sa && b is string sb &&
            optionOrder.TryGetValue(sa, out int ia) && optionOrder.TryGetValue(sb, out int ib))
        {
            return ia.CompareTo(ib);
        }

        switch (a)
        {
            case decimal da when b is decimal db:
                return da.CompareTo(db);
            case DateOnly ta when b is DateOnly tb:
                return ta.CompareTo(tb);
            case DateTime dta when b is DateTime dtb:
                return dta.CompareTo(dtb);
            case bool ba when b is bool bb:
                return ba.CompareTo(bb);
        }

        return culture.CompareInfo.Compare(TextOf(a), TextOf(b), TextOptions);
    }

    /// <summary>Sorts a sequence of items stably by <paramref name="keys"/>.</summary>
    public static List<T> Sort<T>(
        IEnumerable<T> rows,
        IReadOnlyList<DataGridSort> keys,
        Func<T, string, object?> valueOf,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, int>>? optionOrders = null,
        CultureInfo? culture = null)
    {
        var list = rows.ToList();
        var activeKeys = keys.Where(k => k.Direction != DataGridSortDirection.None).ToList();
        if (activeKeys.Count == 0 || list.Count < 2)
        {
            return list;
        }

        var columns = new object?[activeKeys.Count][];
        var orders = new IReadOnlyDictionary<string, int>?[activeKeys.Count];
        for (int k = 0; k < activeKeys.Count; k++)
        {
            var values = new object?[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                values[i] = valueOf(list[i], activeKeys[k].Key);
            }
            columns[k] = values;
            orders[k] = optionOrders is not null && optionOrders.TryGetValue(activeKeys[k].Key, out var order) ? order : null;
        }

        int[] indices = new int[list.Count];
        for (int i = 0; i < indices.Length; i++) indices[i] = i;

        SortIndices(indices, columns, activeKeys, orders, culture ?? CultureInfo.InvariantCulture);

        var result = new List<T>(list.Count);
        for (int i = 0; i < indices.Length; i++) result.Add(list[indices[i]]);
        return result;
    }

    internal static void SortIndices(
        int[] indices,
        object?[][] values,
        IReadOnlyList<DataGridSort> keys,
        IReadOnlyDictionary<string, int>?[] optionOrders,
        CultureInfo culture)
    {
        if (keys.Count == 0 || indices.Length < 2)
        {
            return;
        }

        CompareInfo compare = culture.CompareInfo;
        Array.Sort(indices, (x, y) =>
        {
            for (int k = 0; k < keys.Count; k++)
            {
                DataGridSortDirection dir = keys[k].Direction;
                if (dir == DataGridSortDirection.None)
                {
                    continue;
                }

                object?[] column = values[k];
                object? a = column[x];
                object? b = column[y];
                bool emptyA = IsEmpty(a);
                bool emptyB = IsEmpty(b);
                if (emptyA || emptyB)
                {
                    if (emptyA && emptyB) continue;
                    return emptyA ? 1 : -1;
                }

                int result;
                IReadOnlyDictionary<string, int>? order = optionOrders[k];
                if (order is not null && a is string sa && b is string sb &&
                    order.TryGetValue(sa, out int ia) && order.TryGetValue(sb, out int ib))
                {
                    result = ia.CompareTo(ib);
                }
                else if (a is decimal da && b is decimal db)
                {
                    result = da.CompareTo(db);
                }
                else if (a is DateOnly ta && b is DateOnly tb)
                {
                    result = ta.CompareTo(tb);
                }
                else if (a is DateTime dta && b is DateTime dtb)
                {
                    result = dta.CompareTo(dtb);
                }
                else if (a is bool ba && b is bool bb)
                {
                    result = ba.CompareTo(bb);
                }
                else
                {
                    result = compare.Compare(TextOf(a), TextOf(b), TextOptions);
                }

                if (result != 0)
                {
                    return dir == DataGridSortDirection.Ascending ? result : -result;
                }
            }
            return x.CompareTo(y);
        });
    }

    public static IReadOnlyDictionary<string, int> OptionOrder(IEnumerable<string> options)
    {
        var order = new Dictionary<string, int>(StringComparer.Ordinal);
        int i = 0;
        foreach (string option in options)
        {
            order.TryAdd(option, i++);
        }
        return order;
    }

    internal static string TextOf(object? value) => value switch
    {
        null => string.Empty,
        string s => s,
        decimal d => d.ToString(CultureInfo.InvariantCulture),
        DateOnly day => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DateTime dt => dt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
        bool flag => flag ? "true" : "false",
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty,
    };
}
