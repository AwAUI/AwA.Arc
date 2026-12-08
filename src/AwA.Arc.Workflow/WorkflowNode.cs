using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Svg;

namespace AwA.Arc.Workflow;

/// <summary>A positioned node in a <see cref="WorkflowGraph"/>.</summary>
public sealed class WorkflowNode
{
    public const double DefaultWidth = 220.0;
    public const double DefaultHeight = 84.0;

    public WorkflowNode()
    {
        Id = WorkflowParts.NextId("node");
    }

    public WorkflowNode(
        string? id,
        string title,
        double x = 0,
        double y = 0,
        double width = DefaultWidth,
        double height = DefaultHeight,
        string? subtitle = null,
        string? kind = null)
    {
        Id = string.IsNullOrWhiteSpace(id) ? WorkflowParts.NextId("node") : id;
        Title = title ?? string.Empty;
        Subtitle = subtitle;
        Kind = kind;
        X = x;
        Y = y;
        Width = width > 0 ? width : DefaultWidth;
        Height = height > 0 ? height : DefaultHeight;
    }

    /// <summary>Unique identifier within the <see cref="WorkflowGraph"/>.</summary>
    public string Id { get; set; }

    /// <summary>Primary heading displayed on the node card.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Secondary description or status detail shown below <see cref="Title"/>.</summary>
    public string? Subtitle { get; set; }

    /// <summary>Semantic node kind (for example <c>"trigger"</c>, <c>"action"</c>, <c>"condition"</c>).</summary>
    public string? Kind { get; set; }

    /// <summary>Optional display category / group tag.</summary>
    public string? Category { get; set; }

    /// <summary>Optional vector glyph rendered in the node header.</summary>
    public SvgDocument? Icon { get; set; }

    /// <summary>Optional serializable icon identifier preserved across JSON export/import.</summary>
    public string? IconKey { get; set; }

    /// <summary>Left coordinate in world space.</summary>
    public double X { get; set; }

    /// <summary>Top coordinate in world space.</summary>
    public double Y { get; set; }

    /// <summary>Width of the node card in world units.</summary>
    public double Width { get; set; } = DefaultWidth;

    /// <summary>Height of the node card in world units.</summary>
    public double Height { get; set; } = DefaultHeight;

    /// <summary>Current execution or validation state.</summary>
    public WorkflowNodeState State { get; set; } = WorkflowNodeState.Idle;

    /// <summary>Input and output ports attached to this node.</summary>
    public List<WorkflowPort> Ports { get; set; } = new();

    /// <summary>Arbitrary in-process payload associated with the node (not serialized to JSON).</summary>
    public object? Data { get; set; }

    /// <summary>Serializable string key/value metadata preserved across copy/paste and JSON export/import.</summary>
    public Dictionary<string, string> Metadata { get; set; } = new(StringComparer.Ordinal);

    /// <summary>When true, interactive dragging and deletion of this node are prevented.</summary>
    public bool IsLocked { get; set; }

    /// <summary>Whether this node is currently selected.</summary>
    public bool IsSelected { get; set; }

    /// <summary>World-space bounding rectangle of this node.</summary>
    public Rect Bounds => new((float)X, (float)Y, (float)Math.Max(1.0, Width), (float)Math.Max(1.0, Height));

    /// <summary>World-space center of this node.</summary>
    public Point Center => new((float)(X + Width * 0.5), (float)(Y + Height * 0.5));

    /// <summary>Adds a port to <see cref="Ports"/> and returns it.</summary>
    public WorkflowPort AddPort(WorkflowPort port)
    {
        ArgumentNullException.ThrowIfNull(port);
        Ports.Add(port);
        return port;
    }

    /// <summary>Creates and adds an input port to this node.</summary>
    public WorkflowPort AddInput(
        string id,
        string? label = null,
        WorkflowPortSide side = WorkflowPortSide.Left,
        string? dataType = null,
        int maxConnections = int.MaxValue,
        double? offset = null)
        => AddPort(new WorkflowPort(id, WorkflowPortDirection.Input, side, label, dataType, maxConnections, offset));

    /// <summary>Creates and adds an output port to this node.</summary>
    public WorkflowPort AddOutput(
        string id,
        string? label = null,
        WorkflowPortSide side = WorkflowPortSide.Right,
        string? dataType = null,
        int maxConnections = int.MaxValue,
        double? offset = null)
        => AddPort(new WorkflowPort(id, WorkflowPortDirection.Output, side, label, dataType, maxConnections, offset));

    /// <summary>Finds a port by id, or returns null when not found.</summary>
    public WorkflowPort? FindPort(string? portId)
    {
        if (string.IsNullOrEmpty(portId)) return null;
        for (int i = 0; i < Ports.Count; i++)
        {
            if (string.Equals(Ports[i].Id, portId, StringComparison.Ordinal))
            {
                return Ports[i];
            }
        }
        return null;
    }

    /// <summary>Computes the normalized offset <c>[0, 1]</c> along a port's side.</summary>
    public double GetPortNormalizedOffset(WorkflowPort port)
    {
        ArgumentNullException.ThrowIfNull(port);
        if (port.Offset is { } explicitOffset && double.IsFinite(explicitOffset))
        {
            return Math.Clamp(explicitOffset, 0.0, 1.0);
        }

        int index = 0;
        int total = 0;
        for (int i = 0; i < Ports.Count; i++)
        {
            var candidate = Ports[i];
            if (candidate.Side != port.Side) continue;
            if (ReferenceEquals(candidate, port) || string.Equals(candidate.Id, port.Id, StringComparison.Ordinal))
            {
                index = total;
            }
            total++;
        }

        if (total <= 1) return 0.5;
        return (index + 1.0) / (total + 1.0);
    }

    /// <summary>Computes the world-space position of <paramref name="port"/> on this node's perimeter.</summary>
    public Point GetPortWorldPosition(WorkflowPort port)
    {
        ArgumentNullException.ThrowIfNull(port);
        double t = GetPortNormalizedOffset(port);
        return AnchorOnSide(port.Side, t);
    }

    /// <summary>
    /// Computes the world-space position for <paramref name="portId"/>, or falls back to the implicit side center
    /// determined by <paramref name="fallbackDirection"/> and <paramref name="layoutDirection"/>.
    /// </summary>
    public Point GetPortWorldPosition(
        string? portId,
        WorkflowPortDirection fallbackDirection = WorkflowPortDirection.Output,
        WorkflowLayoutDirection layoutDirection = WorkflowLayoutDirection.LeftToRight)
    {
        if (FindPort(portId) is { } port)
        {
            return GetPortWorldPosition(port);
        }
        return AnchorOnSide(DefaultSideFor(fallbackDirection, layoutDirection), 0.5);
    }

    /// <summary>Returns the anchor side for <paramref name="portId"/> or the default side for the given direction.</summary>
    public WorkflowPortSide GetPortSide(
        string? portId,
        WorkflowPortDirection fallbackDirection = WorkflowPortDirection.Output,
        WorkflowLayoutDirection layoutDirection = WorkflowLayoutDirection.LeftToRight)
    {
        if (FindPort(portId) is { } port)
        {
            return port.Side;
        }
        return DefaultSideFor(fallbackDirection, layoutDirection);
    }

    internal static WorkflowPortSide DefaultSideFor(WorkflowPortDirection direction, WorkflowLayoutDirection layout)
        => layout == WorkflowLayoutDirection.TopToBottom
            ? (direction == WorkflowPortDirection.Input ? WorkflowPortSide.Top : WorkflowPortSide.Bottom)
            : (direction == WorkflowPortDirection.Input ? WorkflowPortSide.Left : WorkflowPortSide.Right);

    private Point AnchorOnSide(WorkflowPortSide side, double t)
    {
        double w = Math.Max(1.0, Width);
        double h = Math.Max(1.0, Height);
        return side switch
        {
            WorkflowPortSide.Left => new Point((float)X, (float)(Y + h * t)),
            WorkflowPortSide.Right => new Point((float)(X + w), (float)(Y + h * t)),
            WorkflowPortSide.Top => new Point((float)(X + w * t), (float)Y),
            WorkflowPortSide.Bottom => new Point((float)(X + w * t), (float)(Y + h)),
            _ => Center,
        };
    }

    /// <summary>Creates a detached copy of this node (ports and metadata cloned; execution state reset to Idle).</summary>
    public WorkflowNode Clone(string? newId = null, bool preserveState = false)
    {
        var copy = new WorkflowNode(newId ?? Id, Title, X, Y, Width, Height, Subtitle, Kind)
        {
            Category = Category,
            Icon = Icon,
            IconKey = IconKey,
            State = preserveState ? State : WorkflowNodeState.Idle,
            Data = Data,
            IsLocked = IsLocked,
            IsSelected = false,
        };
        for (int i = 0; i < Ports.Count; i++)
        {
            copy.Ports.Add(Ports[i].Clone());
        }
        foreach (var kv in Metadata)
        {
            copy.Metadata[kv.Key] = kv.Value;
        }
        return copy;
    }

    public override string ToString()
        => string.IsNullOrEmpty(Title) ? Id : $"{Id}: {Title}";
}
