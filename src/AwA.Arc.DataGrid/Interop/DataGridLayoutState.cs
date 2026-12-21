using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AwA.Arc.DataGrid;

/// <summary>Serializable column filter entry inside <see cref="DataGridLayoutState"/>.</summary>
public sealed class DataGridFilterState
{
    public string? Expression { get; set; }

    public List<string>? Values { get; set; }

    public DataGridFilterCombinator Combinator { get; set; } = DataGridFilterCombinator.And;

    public List<DataGridFilterRuleState>? Rules { get; set; }
}

/// <summary>Serializable filter rule DTO for AOT-safe layout persistence.</summary>
public sealed class DataGridFilterRuleState
{
    public string ColumnKey { get; set; } = string.Empty;

    public DataGridFilterOperator Operator { get; set; } = DataGridFilterOperator.Contains;

    public string? Value { get; set; }

    public string? ValueTo { get; set; }

    public bool Enabled { get; set; } = true;
}

/// <summary>Serializable compound filter group DTO for AOT-safe layout persistence.</summary>
public sealed class DataGridFilterGroupState
{
    public DataGridFilterCombinator Combinator { get; set; } = DataGridFilterCombinator.And;

    public List<DataGridFilterRuleState> Rules { get; set; } = [];

    public List<DataGridFilterGroupState> Groups { get; set; } = [];

    public static DataGridFilterGroupState FromGroup(DataGridFilterGroup group)
    {
        var state = new DataGridFilterGroupState
        {
            Combinator = group.Combinator,
        };
        for (int i = 0; i < group.Rules.Count; i++)
        {
            DataGridFilterRule r = group.Rules[i];
            state.Rules.Add(new DataGridFilterRuleState
            {
                ColumnKey = r.ColumnKey,
                Operator = r.Operator,
                Value = r.Value,
                ValueTo = r.ValueTo,
                Enabled = r.Enabled,
            });
        }
        for (int i = 0; i < group.Groups.Count; i++)
        {
            state.Groups.Add(FromGroup(group.Groups[i]));
        }
        return state;
    }

    public DataGridFilterGroup ToGroup()
    {
        var group = new DataGridFilterGroup
        {
            Combinator = Combinator,
        };
        for (int i = 0; i < Rules.Count; i++)
        {
            DataGridFilterRuleState r = Rules[i];
            group.Rules.Add(new DataGridFilterRule
            {
                ColumnKey = r.ColumnKey,
                Operator = r.Operator,
                Value = r.Value,
                ValueTo = r.ValueTo,
                Enabled = r.Enabled,
            });
        }
        for (int i = 0; i < Groups.Count; i++)
        {
            group.Groups.Add(Groups[i].ToGroup());
        }
        return group;
    }
}

/// <summary>Serializable column aggregate override entry inside <see cref="DataGridLayoutState"/>.</summary>
public sealed class DataGridAggregateState
{
    public DataGridAggregate Kind { get; set; } = DataGridAggregate.None;

    public string? Label { get; set; }
}

/// <summary>
/// Serializable snapshot of a grid's user layout: column order, widths, visibility, left/right pinning,
/// multi-column sorts, filters, compound filter group, grouping, group footers, aggregates, density,
/// view mode, wrapping, auto row height, filter row mode, and conditional rule toggles.
/// Uses source-generated <see cref="DataGridJsonContext"/> for full NativeAOT and trimming compatibility.
/// </summary>
public sealed class DataGridLayoutState
{
    public int Version { get; set; } = 2;

    public List<string>? ColumnOrder { get; set; }

    public Dictionary<string, double>? ColumnWidths { get; set; }

    public List<string>? HiddenColumns { get; set; }

    public List<string>? LeftPinnedColumns { get; set; }

    public List<string>? RightPinnedColumns { get; set; }

    public List<DataGridSort> SortDescriptions { get; set; } = [];

    public Dictionary<string, DataGridFilterState> Filters { get; set; } = [];

    public DataGridFilterGroupState? FilterGroup { get; set; }

    public DataGridFilterRowMode FilterRowMode { get; set; } = DataGridFilterRowMode.Live;

    public List<string> GroupBy { get; set; } = [];

    public bool ShowGroupFooters { get; set; }

    public Dictionary<string, List<DataGridAggregateState>>? AggregateOverrides { get; set; }

    public Dictionary<string, bool>? ConditionalRuleEnabled { get; set; }

    public List<string>? WrapTextColumns { get; set; }

    public bool AutoRowHeight { get; set; }

    public DataGridViewMode ViewMode { get; set; } = DataGridViewMode.Table;

    public DataGridDensity Density { get; set; } = DataGridDensity.Standard;

    /// <summary>Serializes this layout state to JSON using AOT-safe source generation.</summary>
    public string ToJson()
        => JsonSerializer.Serialize(this, DataGridJsonContext.Default.DataGridLayoutState);

    /// <summary>Deserializes a layout state from JSON; returns null on invalid or empty JSON.</summary>
    public static DataGridLayoutState? FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }
        try
        {
            return JsonSerializer.Deserialize(json, DataGridJsonContext.Default.DataGridLayoutState);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

/// <summary>AOT-safe System.Text.Json source generation context for <see cref="DataGridLayoutState"/>.</summary>
[JsonSourceGenerationOptions(
    GenerationMode = JsonSourceGenerationMode.Metadata,
    UseStringEnumConverter = true,
    PropertyNameCaseInsensitive = true,
    WriteIndented = false)]
[JsonSerializable(typeof(DataGridLayoutState))]
[JsonSerializable(typeof(DataGridFilterState))]
[JsonSerializable(typeof(DataGridFilterRuleState))]
[JsonSerializable(typeof(DataGridFilterGroupState))]
[JsonSerializable(typeof(DataGridAggregateState))]
[JsonSerializable(typeof(DataGridSort))]
public sealed partial class DataGridJsonContext : JsonSerializerContext;
