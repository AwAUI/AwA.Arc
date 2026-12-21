using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace AwA.Arc.Planning;

/// <summary>
/// Source-generated <see cref="JsonSerializerContext"/> ensuring 100% NativeAOT and trimming-safe
/// serialization across all <c>AwA.Arc.Planning</c> controls (Kanban layouts, Dashboard layouts,
/// MindMap documents, Pivot configurations).
/// </summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    UseStringEnumConverter = true)]
[JsonSerializable(typeof(KanbanBoardLayoutSnapshot))]
[JsonSerializable(typeof(KanbanColumnLayoutSnapshot))]
[JsonSerializable(typeof(List<KanbanColumnLayoutSnapshot>))]
[JsonSerializable(typeof(Dictionary<string, List<string>>))]
[JsonSerializable(typeof(DashboardLayoutSnapshot))]
[JsonSerializable(typeof(DashboardWidgetPlacementSnapshot))]
[JsonSerializable(typeof(List<DashboardWidgetPlacementSnapshot>))]
[JsonSerializable(typeof(MindMapDocumentSnapshot))]
[JsonSerializable(typeof(MindMapNodeSnapshot))]
[JsonSerializable(typeof(List<MindMapNodeSnapshot>))]
[JsonSerializable(typeof(PivotConfigurationSnapshot))]
[JsonSerializable(typeof(PivotFieldSnapshot))]
[JsonSerializable(typeof(List<PivotFieldSnapshot>))]
[JsonSerializable(typeof(PivotTopNFilterSnapshot))]
[JsonSerializable(typeof(List<string>))]
public sealed partial class PlanningJsonContext : JsonSerializerContext
{
}

/// <summary>AOT-serializable snapshot of a <see cref="KanbanView"/> column order and collapsed states.</summary>
public sealed record KanbanBoardLayoutSnapshot(
    int Version,
    List<KanbanColumnLayoutSnapshot> Columns,
    List<string>? CollapsedSwimlanes = null);

/// <summary>AOT-serializable order and collapse state for a single Kanban column.</summary>
public sealed record KanbanColumnLayoutSnapshot(
    string ColumnId,
    bool Collapsed,
    Dictionary<string, List<string>> CardOrderBySwimlane);

/// <summary>AOT-serializable snapshot of <see cref="DashboardHost"/> widget placements.</summary>
public sealed record DashboardLayoutSnapshot(
    int Version,
    int Columns,
    List<DashboardWidgetPlacementSnapshot> Widgets);

/// <summary>AOT-serializable placement for a single dashboard widget.</summary>
public sealed record DashboardWidgetPlacementSnapshot(
    string Id,
    int Col,
    int Row,
    int ColSpan,
    int RowSpan,
    bool Hidden = false);

/// <summary>AOT-serializable snapshot of a <see cref="MindMap"/> document.</summary>
public sealed record MindMapDocumentSnapshot(
    int Version,
    string RootId,
    MindMapLayoutMode Layout,
    List<MindMapNodeSnapshot> Nodes);

/// <summary>AOT-serializable node record in a <see cref="MindMapDocumentSnapshot"/>.</summary>
public sealed record MindMapNodeSnapshot(
    string Id,
    string? ParentId,
    string Text,
    string? ColorHex = null,
    bool Collapsed = false,
    int Order = 0,
    string? Note = null);

/// <summary>AOT-serializable snapshot of a <see cref="PivotGrid"/> configuration.</summary>
public sealed record PivotConfigurationSnapshot(
    int Version,
    List<PivotFieldSnapshot> Fields,
    PivotTopNFilterSnapshot? TopN = null,
    List<string>? CollapsedRowPaths = null,
    List<string>? CollapsedColumnPaths = null);

/// <summary>AOT-serializable snapshot of a single pivot field assignment.</summary>
public sealed record PivotFieldSnapshot(
    string Key,
    PivotZone Zone,
    PivotAggregate Aggregate = PivotAggregate.Sum,
    PivotSortDirection SortDirection = PivotSortDirection.None,
    List<string>? IncludedMembers = null,
    double? MinValue = null,
    double? MaxValue = null);

/// <summary>AOT-serializable Top N filter snapshot.</summary>
public sealed record PivotTopNFilterSnapshot(
    string DimensionKey,
    string MeasureKey,
    int Count,
    bool Ascending = false);
