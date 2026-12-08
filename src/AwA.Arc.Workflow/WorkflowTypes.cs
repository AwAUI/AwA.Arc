using System;
using AwAUI;

namespace AwA.Arc.Workflow;

/// <summary>Data flow direction of a <see cref="WorkflowPort"/>.</summary>
public enum WorkflowPortDirection
{
    /// <summary>Accepts incoming edges into a node.</summary>
    Input,

    /// <summary>Emits outgoing edges from a node.</summary>
    Output,
}

/// <summary>Edge of a <see cref="WorkflowNode"/> where a <see cref="WorkflowPort"/> is anchored.</summary>
public enum WorkflowPortSide
{
    Left,
    Right,
    Top,
    Bottom,
}

/// <summary>Execution or validation state of a workflow node or edge.</summary>
public enum WorkflowNodeState
{
    Idle,
    Running,
    Succeeded,
    Failed,
    Skipped,
    Warning,
}

/// <summary>Routing geometry used to draw a <see cref="WorkflowEdge"/>.</summary>
public enum WorkflowEdgeStyle
{
    /// <summary>Smooth cubic Bezier curve leaving and entering along port normals.</summary>
    Bezier,

    /// <summary>Right-angle orthogonal step routing with subtle rounded corners.</summary>
    Orthogonal,

    /// <summary>Direct straight segment between endpoints.</summary>
    Straight,
}

/// <summary>Primary flow axis for <see cref="WorkflowAutoLayout"/> and default port anchoring.</summary>
public enum WorkflowLayoutDirection
{
    /// <summary>Nodes progress horizontally from left to right.</summary>
    LeftToRight,

    /// <summary>Nodes progress vertically from top to bottom.</summary>
    TopToBottom,
}

/// <summary>Background grid style drawn behind the <see cref="WorkflowCanvas"/>.</summary>
public enum WorkflowGridStyle
{
    /// <summary>Regular dot matrix scaled with the viewport.</summary>
    Dots,

    /// <summary>Regular orthogonal grid lines.</summary>
    Lines,

    /// <summary>Plain canvas background with no grid markings.</summary>
    None,
}

/// <summary>Snapshot of an in-progress port-to-port draft connection wire.</summary>
public readonly record struct WorkflowDraftConnection(
    string SourceNodeId,
    string SourcePortId,
    WorkflowPortDirection SourceDirection,
    WorkflowPortSide SourceSide,
    Point StartWorld,
    Point CurrentWorld,
    string? HoverTargetNodeId = null,
    string? HoverTargetPortId = null,
    bool IsTargetValid = false);
