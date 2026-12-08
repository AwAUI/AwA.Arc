using System;

namespace AwA.Arc.Workflow;

/// <summary>An input or output connection anchor on a <see cref="WorkflowNode"/>.</summary>
public sealed class WorkflowPort
{
    public WorkflowPort()
    {
        Id = WorkflowParts.NextId("port");
    }

    public WorkflowPort(
        string? id,
        WorkflowPortDirection direction,
        WorkflowPortSide? side = null,
        string? label = null,
        string? dataType = null,
        int maxConnections = int.MaxValue,
        double? offset = null)
    {
        Id = string.IsNullOrWhiteSpace(id) ? WorkflowParts.NextId("port") : id;
        Direction = direction;
        Side = side ?? (direction == WorkflowPortDirection.Input ? WorkflowPortSide.Left : WorkflowPortSide.Right);
        Label = label;
        DataType = dataType;
        MaxConnections = maxConnections <= 0 ? int.MaxValue : maxConnections;
        Offset = offset;
    }

    /// <summary>Unique port identifier within its owning node.</summary>
    public string Id { get; set; }

    /// <summary>Optional human-readable port label.</summary>
    public string? Label { get; set; }

    /// <summary>Whether this port accepts incoming edges (<see cref="WorkflowPortDirection.Input"/>) or emits outgoing edges.</summary>
    public WorkflowPortDirection Direction { get; set; }

    /// <summary>Which side of the node card this port sits on.</summary>
    public WorkflowPortSide Side { get; set; } = WorkflowPortSide.Left;

    /// <summary>Optional data type tag used to validate port compatibility (null, empty, or <c>"any"</c> matches any type).</summary>
    public string? DataType { get; set; }

    /// <summary>Maximum number of simultaneous edges allowed on this port.</summary>
    public int MaxConnections { get; set; } = int.MaxValue;

    /// <summary>
    /// Optional normalized position along <see cref="Side"/> in the range <c>[0, 1]</c>.
    /// When null, ports sharing the same side are distributed evenly.
    /// </summary>
    public double? Offset { get; set; }

    /// <summary>Creates a deep copy of this port preserving all metadata.</summary>
    public WorkflowPort Clone(string? newId = null)
        => new(newId ?? Id, Direction, Side, Label, DataType, MaxConnections, Offset);

    /// <summary>Returns true when <paramref name="sourceType"/> can connect to <paramref name="targetType"/>.</summary>
    public static bool AreDataTypesCompatible(string? sourceType, string? targetType)
    {
        if (string.IsNullOrWhiteSpace(sourceType) || string.IsNullOrWhiteSpace(targetType))
        {
            return true;
        }
        if (string.Equals(sourceType, "any", StringComparison.OrdinalIgnoreCase)
            || string.Equals(targetType, "any", StringComparison.OrdinalIgnoreCase)
            || string.Equals(sourceType, "*", StringComparison.Ordinal)
            || string.Equals(targetType, "*", StringComparison.Ordinal))
        {
            return true;
        }
        return string.Equals(sourceType, targetType, StringComparison.OrdinalIgnoreCase);
    }

    public override string ToString()
        => $"{Direction}({Id}{(string.IsNullOrEmpty(Label) ? "" : ": " + Label)})";
}
