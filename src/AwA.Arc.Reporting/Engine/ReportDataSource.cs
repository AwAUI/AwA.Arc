using System;
using System.Collections.Generic;
using System.Linq;

namespace AwA.Arc.Reporting;

/// <summary>Reflection-free row abstraction bound to <see cref="ReportDataSource"/>.</summary>
public interface IReportRow
{
    /// <summary>Attempts to read a field value by name (case-insensitive).</summary>
    bool TryGetValue(string fieldName, out object? value);

    /// <summary>Gets the declared field names exposed by this row.</summary>
    IReadOnlyCollection<string> FieldNames { get; }
}

/// <summary>Dictionary-backed <see cref="IReportRow"/> supporting dotted nested dictionary paths.</summary>
public sealed class DictionaryReportRow : IReportRow
{
    private readonly Dictionary<string, object?> _values;

    public DictionaryReportRow(IDictionary<string, object?> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        _values = new Dictionary<string, object?>(values.Count, StringComparer.OrdinalIgnoreCase);
        foreach (KeyValuePair<string, object?> kv in values)
        {
            _values[kv.Key] = kv.Value;
        }
    }

    private DictionaryReportRow(Dictionary<string, object?> copy) => _values = copy;

    /// <summary>Creates a row wrapper from a read-only dictionary.</summary>
    public static DictionaryReportRow FromReadOnly(IReadOnlyDictionary<string, object?> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var copy = new Dictionary<string, object?>(values.Count, StringComparer.OrdinalIgnoreCase);
        foreach (KeyValuePair<string, object?> kv in values)
        {
            copy[kv.Key] = kv.Value;
        }
        return new DictionaryReportRow(copy);
    }

    public IReadOnlyCollection<string> FieldNames => _values.Keys;

    public bool TryGetValue(string fieldName, out object? value)
    {
        if (string.IsNullOrEmpty(fieldName))
        {
            value = null;
            return false;
        }

        if (_values.TryGetValue(fieldName, out value))
        {
            return true;
        }

        int dot = fieldName.IndexOf('.');
        if (dot > 0)
        {
            string head = fieldName[..dot];
            string tail = fieldName[(dot + 1)..];
            if (_values.TryGetValue(head, out object? nested) && nested is not null)
            {
                return TryReadNested(nested, tail, out value);
            }
        }

        value = null;
        return false;
    }

    internal static bool TryReadNested(object container, string path, out object? value)
    {
        switch (container)
        {
            case IReportRow row:
                return row.TryGetValue(path, out value);
            case IReadOnlyDictionary<string, object?> roDict:
                if (roDict.TryGetValue(path, out value)) return true;
                foreach (KeyValuePair<string, object?> kv in roDict)
                {
                    if (string.Equals(kv.Key, path, StringComparison.OrdinalIgnoreCase))
                    {
                        value = kv.Value;
                        return true;
                    }
                }
                break;
            case IDictionary<string, object?> dict:
                if (dict.TryGetValue(path, out value)) return true;
                foreach (KeyValuePair<string, object?> kv in dict)
                {
                    if (string.Equals(kv.Key, path, StringComparison.OrdinalIgnoreCase))
                    {
                        value = kv.Value;
                        return true;
                    }
                }
                break;
        }

        int dot = path.IndexOf('.');
        if (dot > 0)
        {
            string head = path[..dot];
            string tail = path[(dot + 1)..];
            if (TryReadNested(container, head, out object? next) && next is not null)
            {
                return TryReadNested(next, tail, out value);
            }
        }

        value = null;
        return false;
    }
}

/// <summary>Reflection-free typed row adapter backed by explicit getter delegates.</summary>
public sealed class TypedReportRow<T> : IReportRow
{
    private readonly T _item;
    private readonly IReadOnlyDictionary<string, Func<T, object?>> _getters;

    public TypedReportRow(T item, IReadOnlyDictionary<string, Func<T, object?>> getters)
    {
        _item = item;
        _getters = getters ?? throw new ArgumentNullException(nameof(getters));
    }

    public T Item => _item;

    public IReadOnlyCollection<string> FieldNames => _getters.Keys as IReadOnlyCollection<string> ?? _getters.Keys.ToList();

    public bool TryGetValue(string fieldName, out object? value)
    {
        if (string.IsNullOrEmpty(fieldName))
        {
            value = null;
            return false;
        }

        if (_getters.TryGetValue(fieldName, out Func<T, object?>? getter))
        {
            value = getter(_item);
            return true;
        }

        foreach (KeyValuePair<string, Func<T, object?>> kv in _getters)
        {
            if (string.Equals(kv.Key, fieldName, StringComparison.OrdinalIgnoreCase))
            {
                value = kv.Value(_item);
                return true;
            }
        }

        int dot = fieldName.IndexOf('.');
        if (dot > 0)
        {
            string head = fieldName[..dot];
            string tail = fieldName[(dot + 1)..];
            if (TryGetValue(head, out object? nested) && nested is not null)
            {
                return DictionaryReportRow.TryReadNested(nested, tail, out value);
            }
        }

        value = null;
        return false;
    }
}

/// <summary>
/// Zero-reflection report data source holding rows, optional report-level parameters, and named sub-datasets
/// for <see cref="ReportBandKind.Subreport"/>, <see cref="ReportElementKind.Table"/>, and <see cref="ReportBandKind.CrossTab"/>.
/// </summary>
public sealed class ReportDataSource
{
    private static readonly ReportDataSource s_empty = new([], null, null);

    public IReadOnlyList<IReportRow> Rows { get; }
    public IReadOnlyDictionary<string, ReportDataSource> SubDatasets { get; }
    public IReadOnlyDictionary<string, object?> Parameters { get; }

    public ReportDataSource(
        IReadOnlyList<IReportRow> rows,
        IReadOnlyDictionary<string, ReportDataSource>? subDatasets = null,
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        Rows = rows ?? throw new ArgumentNullException(nameof(rows));

        var subs = new Dictionary<string, ReportDataSource>(StringComparer.OrdinalIgnoreCase);
        if (subDatasets is not null)
        {
            foreach (KeyValuePair<string, ReportDataSource> kv in subDatasets)
            {
                subs[kv.Key] = kv.Value;
            }
        }
        SubDatasets = subs;

        var parms = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        if (parameters is not null)
        {
            foreach (KeyValuePair<string, object?> kv in parameters)
            {
                parms[kv.Key] = kv.Value;
            }
        }
        Parameters = parms;
    }

    public static ReportDataSource Empty() => s_empty;

    /// <summary>Creates a data source from dictionary rows.</summary>
    public static ReportDataSource FromDictionaries(
        IEnumerable<IDictionary<string, object?>> rows,
        IReadOnlyDictionary<string, ReportDataSource>? subDatasets = null,
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var list = new List<IReportRow>();
        foreach (IDictionary<string, object?> row in rows)
        {
            list.Add(new DictionaryReportRow(row));
        }
        return new ReportDataSource(list, subDatasets, parameters);
    }

    /// <summary>Creates a data source from strongly typed objects using explicit reflection-free getter delegates.</summary>
    public static ReportDataSource FromTyped<T>(
        IEnumerable<T> items,
        IReadOnlyDictionary<string, Func<T, object?>> getters,
        IReadOnlyDictionary<string, ReportDataSource>? subDatasets = null,
        IReadOnlyDictionary<string, object?>? parameters = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(getters);
        var normalized = new Dictionary<string, Func<T, object?>>(getters.Count, StringComparer.OrdinalIgnoreCase);
        foreach (KeyValuePair<string, Func<T, object?>> kv in getters)
        {
            normalized[kv.Key] = kv.Value;
        }
        var list = new List<IReportRow>();
        foreach (T item in items)
        {
            list.Add(new TypedReportRow<T>(item, normalized));
        }
        return new ReportDataSource(list, subDatasets, parameters);
    }

    /// <summary>Returns a derived data source sharing parameters and sub-datasets with replaced rows.</summary>
    public ReportDataSource WithRows(IReadOnlyList<IReportRow> rows)
        => new(rows, SubDatasets, Parameters);

    /// <summary>Resolves a sub-dataset by checking the current row first, then <see cref="SubDatasets"/>.</summary>
    public ReportDataSource ResolveSubDataset(string? key, IReportRow? currentRow)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return this;
        }

        if (currentRow is not null && currentRow.TryGetValue(key, out object? nested) && nested is not null)
        {
            switch (nested)
            {
                case ReportDataSource ds:
                    return ds;
                case IEnumerable<IReportRow> rowSeq:
                    return new ReportDataSource(rowSeq.ToList(), SubDatasets, Parameters);
                case IEnumerable<IDictionary<string, object?>> dictSeq:
                    return FromDictionaries(dictSeq, SubDatasets, Parameters);
                case IEnumerable<IReadOnlyDictionary<string, object?>> roDictSeq:
                {
                    var rows = new List<IReportRow>();
                    foreach (IReadOnlyDictionary<string, object?> d in roDictSeq)
                    {
                        rows.Add(DictionaryReportRow.FromReadOnly(d));
                    }
                    return new ReportDataSource(rows, SubDatasets, Parameters);
                }
            }
        }

        if (SubDatasets.TryGetValue(key, out ReportDataSource? sub))
        {
            return sub;
        }

        return Empty();
    }
}
