using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AwA.Arc.DataGrid;

/// <summary>Request payload sent to an <see cref="IDataGridRemoteSource"/>.</summary>
public sealed class DataGridRemoteRequest
{
    public int PageIndex { get; init; }

    public int PageSize { get; init; } = 50;

    public IReadOnlyList<DataGridSort> Sorts { get; init; } = Array.Empty<DataGridSort>();

    public IReadOnlyDictionary<string, DataGridFilter> Filters { get; init; } =
        new Dictionary<string, DataGridFilter>(StringComparer.Ordinal);

    public DataGridFilterGroup? FilterGroup { get; init; }

    public string SearchQuery { get; init; } = string.Empty;

    public bool SearchRegex { get; init; }

    public IReadOnlyList<string> GroupBy { get; init; } = Array.Empty<string>();

    public IReadOnlyDictionary<string, IReadOnlyList<DataGridAggregateDefinition>>? Aggregates { get; init; }

    public long Sequence { get; init; }
}

/// <summary>Server-side page result returned from an <see cref="IDataGridRemoteSource"/>.</summary>
public sealed class DataGridRemoteResult
{
    public required IReadOnlyList<DataGridRow> Rows { get; init; }

    public int TotalCount { get; init; }

    /// <summary>Optional server-computed totals keyed by column key.</summary>
    public IReadOnlyDictionary<string, decimal?>? Totals { get; init; }

    /// <summary>Optional server-computed multi-summary totals keyed by column key.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<DataGridAggregateResult>>? AllTotals { get; init; }
}

/// <summary>Async abstraction for server-side remote paging, sorting, filtering, grouping, and aggregation.</summary>
public interface IDataGridRemoteSource
{
    Task<DataGridRemoteResult> LoadAsync(DataGridRemoteRequest request, CancellationToken cancellationToken);
}
