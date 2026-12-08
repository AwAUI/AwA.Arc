using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AwA.Arc.DataGrid;

/// <summary>Serializable column filter entry inside <see cref="DataGridLayoutState"/>.</summary>
public sealed class DataGridFilterState
{
    public string? Expression { get; set; }

    public List<string>? Values { get; set; }
}

/// <summary>
/// Serializable snapshot of a grid's user layout: column order, widths, visibility, left/right pinning,
/// multi-column sorts, filters, grouping, and density. Uses source-generated <see cref="DataGridJsonContext"/>
/// for full NativeAOT and trimming compatibility.
/// </summary>
public sealed class DataGridLayoutState
{
    public int Version { get; set; } = 1;

    public List<string>? ColumnOrder { get; set; }

    public Dictionary<string, double>? ColumnWidths { get; set; }

    public List<string>? HiddenColumns { get; set; }

    public List<string>? LeftPinnedColumns { get; set; }

    public List<string>? RightPinnedColumns { get; set; }

    public List<DataGridSort> SortDescriptions { get; set; } = [];

    public Dictionary<string, DataGridFilterState> Filters { get; set; } = [];

    public List<string> GroupBy { get; set; } = [];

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
[JsonSerializable(typeof(DataGridSort))]
public sealed partial class DataGridJsonContext : JsonSerializerContext;
