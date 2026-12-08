using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AwA.Arc.Workflow;

/// <summary>Serializable DTO representing a <see cref="WorkflowPort"/>.</summary>
public sealed class WorkflowPortDto
{
    public string Id { get; set; } = string.Empty;
    public string? Label { get; set; }
    public WorkflowPortDirection Direction { get; set; }
    public WorkflowPortSide Side { get; set; }
    public string? DataType { get; set; }
    public int? MaxConnections { get; set; }
    public double? Offset { get; set; }
}

/// <summary>Serializable DTO representing a <see cref="WorkflowNode"/>.</summary>
public sealed class WorkflowNodeDto
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Subtitle { get; set; }
    public string? Kind { get; set; }
    public string? Category { get; set; }
    public string? IconKey { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; } = WorkflowNode.DefaultWidth;
    public double Height { get; set; } = WorkflowNode.DefaultHeight;
    public WorkflowNodeState State { get; set; } = WorkflowNodeState.Idle;
    public bool IsLocked { get; set; }
    public List<WorkflowPortDto>? Ports { get; set; }
    public Dictionary<string, string>? Metadata { get; set; }
}

/// <summary>Serializable DTO representing a <see cref="WorkflowEdge"/>.</summary>
public sealed class WorkflowEdgeDto
{
    public string Id { get; set; } = string.Empty;
    public string SourceNodeId { get; set; } = string.Empty;
    public string? SourcePortId { get; set; }
    public string TargetNodeId { get; set; } = string.Empty;
    public string? TargetPortId { get; set; }
    public string? Label { get; set; }
    public WorkflowEdgeStyle? Style { get; set; }
    public bool IsAnimated { get; set; }
    public WorkflowNodeState State { get; set; } = WorkflowNodeState.Idle;
}

/// <summary>Serializable snapshot of an entire <see cref="WorkflowGraph"/>.</summary>
public sealed class WorkflowGraphSnapshot
{
    public const string CurrentFormat = "awa-arc-workflow";
    public const int CurrentVersion = 1;

    public string Format { get; set; } = CurrentFormat;
    public int Version { get; set; } = CurrentVersion;
    public bool AllowCycles { get; set; }
    public List<WorkflowNodeDto> Nodes { get; set; } = new();
    public List<WorkflowEdgeDto> Edges { get; set; } = new();
}

/// <summary>Serializable clipboard payload holding a detached subset of workflow nodes and internal edges.</summary>
public sealed class WorkflowClipboardData
{
    public const string CurrentFormat = "awa-arc-workflow-clipboard";
    public const int CurrentVersion = 1;

    public string Format { get; set; } = CurrentFormat;
    public int Version { get; set; } = CurrentVersion;
    public List<WorkflowNodeDto> Nodes { get; set; } = new();
    public List<WorkflowEdgeDto> Edges { get; set; } = new();

    public bool IsEmpty => Nodes.Count == 0;
}

/// <summary>Source-generated AOT/trimming-safe JSON serialization context for <c>AwA.Arc.Workflow</c>.</summary>
[JsonSourceGenerationOptions(
    GenerationMode = JsonSourceGenerationMode.Default,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    PropertyNameCaseInsensitive = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    WriteIndented = false)]
[JsonSerializable(typeof(WorkflowGraphSnapshot))]
[JsonSerializable(typeof(WorkflowClipboardData))]
[JsonSerializable(typeof(WorkflowNodeDto))]
[JsonSerializable(typeof(WorkflowPortDto))]
[JsonSerializable(typeof(WorkflowEdgeDto))]
public sealed partial class WorkflowJsonContext : JsonSerializerContext;

[JsonSourceGenerationOptions(
    GenerationMode = JsonSourceGenerationMode.Default,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    PropertyNameCaseInsensitive = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    WriteIndented = true)]
[JsonSerializable(typeof(WorkflowGraphSnapshot))]
[JsonSerializable(typeof(WorkflowClipboardData))]
internal sealed partial class WorkflowIndentedJsonContext : JsonSerializerContext;

/// <summary>
/// In-process clipboard and AOT-safe JSON serializer for copying, pasting, and duplicating workflow subgraphs.
/// </summary>
public sealed class WorkflowClipboard
{
    /// <summary>Shared default clipboard instance used by <see cref="WorkflowCanvas"/> shortcuts.</summary>
    public static WorkflowClipboard Shared { get; } = new();

    private WorkflowClipboardData? _data;

    /// <summary>Most recently copied clipboard payload, or null when empty.</summary>
    public WorkflowClipboardData? Current => _data;

    /// <summary>True when the clipboard holds at least one node.</summary>
    public bool HasData => _data is { Nodes.Count: > 0 };

    /// <summary>Clears the stored clipboard payload.</summary>
    public void Clear() => _data = null;

    /// <summary>Stores an explicit clipboard payload.</summary>
    public void SetData(WorkflowClipboardData? data) => _data = data;

    /// <summary>Copies currently selected nodes (and edges between them) from <paramref name="graph"/>.</summary>
    public WorkflowClipboardData CopySelection(WorkflowGraph graph)
    {
        ArgumentNullException.ThrowIfNull(graph);
        var data = graph.CopySelection();
        if (!data.IsEmpty)
        {
            _data = data;
        }
        return data;
    }

    /// <summary>Copies the specified nodes (and edges between them) from <paramref name="graph"/>.</summary>
    public WorkflowClipboardData CopyNodes(WorkflowGraph graph, IEnumerable<string> nodeIds)
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(nodeIds);
        var data = graph.CopyNodes(nodeIds);
        if (!data.IsEmpty)
        {
            _data = data;
        }
        return data;
    }

    /// <summary>Pastes the current clipboard payload into <paramref name="graph"/> with a positional offset.</summary>
    public IReadOnlyList<WorkflowNode> Paste(WorkflowGraph graph, double offsetX = 32, double offsetY = 32)
    {
        ArgumentNullException.ThrowIfNull(graph);
        if (_data is null || _data.IsEmpty)
        {
            return Array.Empty<WorkflowNode>();
        }
        return graph.Paste(_data, offsetX, offsetY);
    }

    /// <summary>Duplicates currently selected nodes in <paramref name="graph"/> without overwriting <see cref="Current"/>.</summary>
    public IReadOnlyList<WorkflowNode> DuplicateSelection(WorkflowGraph graph, double offsetX = 32, double offsetY = 32)
    {
        ArgumentNullException.ThrowIfNull(graph);
        return graph.DuplicateSelection(offsetX, offsetY);
    }

    /// <summary>Serializes a clipboard payload to AOT-safe JSON using <see cref="WorkflowJsonContext"/>.</summary>
    public static string ToJson(WorkflowClipboardData data, bool indented = false)
    {
        ArgumentNullException.ThrowIfNull(data);
        return indented
            ? JsonSerializer.Serialize(data, WorkflowIndentedJsonContext.Default.WorkflowClipboardData)
            : JsonSerializer.Serialize(data, WorkflowJsonContext.Default.WorkflowClipboardData);
    }

    /// <summary>Parses a clipboard payload from JSON using <see cref="WorkflowJsonContext"/>.</summary>
    public static bool TryFromJson(string? json, [NotNullWhen(true)] out WorkflowClipboardData? data)
    {
        data = null;
        if (string.IsNullOrWhiteSpace(json)) return false;
        try
        {
            var parsed = JsonSerializer.Deserialize(json, WorkflowJsonContext.Default.WorkflowClipboardData);
            if (parsed is null || parsed.Nodes.Count == 0) return false;
            data = parsed;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    internal static WorkflowNodeDto ToDto(WorkflowNode node, bool preserveState)
    {
        List<WorkflowPortDto>? ports = null;
        if (node.Ports.Count > 0)
        {
            ports = new List<WorkflowPortDto>(node.Ports.Count);
            for (int i = 0; i < node.Ports.Count; i++)
            {
                var p = node.Ports[i];
                ports.Add(new WorkflowPortDto
                {
                    Id = p.Id,
                    Label = p.Label,
                    Direction = p.Direction,
                    Side = p.Side,
                    DataType = p.DataType,
                    MaxConnections = p.MaxConnections == int.MaxValue ? null : p.MaxConnections,
                    Offset = p.Offset,
                });
            }
        }

        Dictionary<string, string>? metadata = null;
        if (node.Metadata.Count > 0)
        {
            metadata = new Dictionary<string, string>(node.Metadata, StringComparer.Ordinal);
        }

        return new WorkflowNodeDto
        {
            Id = node.Id,
            Title = node.Title,
            Subtitle = node.Subtitle,
            Kind = node.Kind,
            Category = node.Category,
            IconKey = node.IconKey,
            X = double.IsFinite(node.X) ? node.X : 0,
            Y = double.IsFinite(node.Y) ? node.Y : 0,
            Width = node.Width > 0 && double.IsFinite(node.Width) ? node.Width : WorkflowNode.DefaultWidth,
            Height = node.Height > 0 && double.IsFinite(node.Height) ? node.Height : WorkflowNode.DefaultHeight,
            State = preserveState ? node.State : WorkflowNodeState.Idle,
            IsLocked = node.IsLocked,
            Ports = ports,
            Metadata = metadata,
        };
    }

    internal static WorkflowNode FromDto(WorkflowNodeDto dto, string? overrideId = null)
    {
        var node = new WorkflowNode(
            overrideId ?? dto.Id,
            dto.Title ?? string.Empty,
            dto.X,
            dto.Y,
            dto.Width > 0 ? dto.Width : WorkflowNode.DefaultWidth,
            dto.Height > 0 ? dto.Height : WorkflowNode.DefaultHeight,
            dto.Subtitle,
            dto.Kind)
        {
            Category = dto.Category,
            IconKey = dto.IconKey,
            State = dto.State,
            IsLocked = dto.IsLocked,
        };

        if (dto.Ports is { Count: > 0 })
        {
            for (int i = 0; i < dto.Ports.Count; i++)
            {
                var p = dto.Ports[i];
                node.Ports.Add(new WorkflowPort(
                    p.Id,
                    p.Direction,
                    p.Side,
                    p.Label,
                    p.DataType,
                    p.MaxConnections ?? int.MaxValue,
                    p.Offset));
            }
        }

        if (dto.Metadata is { Count: > 0 })
        {
            foreach (var kv in dto.Metadata)
            {
                node.Metadata[kv.Key] = kv.Value;
            }
        }

        return node;
    }

    internal static WorkflowEdgeDto ToDto(WorkflowEdge edge, bool preserveState)
        => new()
        {
            Id = edge.Id,
            SourceNodeId = edge.SourceNodeId,
            SourcePortId = edge.SourcePortId,
            TargetNodeId = edge.TargetNodeId,
            TargetPortId = edge.TargetPortId,
            Label = edge.Label,
            Style = edge.Style,
            IsAnimated = edge.IsAnimated,
            State = preserveState ? edge.State : WorkflowNodeState.Idle,
        };

    internal static WorkflowEdge FromDto(WorkflowEdgeDto dto, string? overrideId = null, string? sourceNodeId = null, string? targetNodeId = null)
        => new(
            sourceNodeId ?? dto.SourceNodeId,
            targetNodeId ?? dto.TargetNodeId,
            dto.SourcePortId,
            dto.TargetPortId,
            overrideId ?? dto.Id,
            dto.Label)
        {
            Style = dto.Style,
            IsAnimated = dto.IsAnimated,
            State = dto.State,
        };
}
