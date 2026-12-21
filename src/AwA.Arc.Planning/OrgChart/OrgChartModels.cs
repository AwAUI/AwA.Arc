using System;
using System.Collections.Generic;
using AwAUI;

namespace AwA.Arc.Planning;

/// <summary>Tree layout direction for <see cref="OrgChart"/>.</summary>
public enum OrgChartOrientation
{
    TopToBottom,
    LeftToRight,
}

/// <summary>Generic hierarchical node model for <see cref="OrgChart"/>.</summary>
public sealed record OrgNode(
    string Id,
    string? ParentId,
    string Title,
    string? Subtitle = null,
    string? Badge = null,
    string? AvatarInitials = null,
    Color? AccentColor = null,
    bool Collapsed = false,
    object? Tag = null);

/// <summary>Context passed to <see cref="OrgChart.RenderNode"/>.</summary>
public sealed record OrgNodeContext(
    bool IsSelected,
    bool IsSearchMatch,
    bool IsCollapsed,
    bool HasChildren,
    int DescendantCount,
    bool IsDropTarget,
    bool IsInvalidDropTarget);

/// <summary>Computed world-space geometry for a visible node in <see cref="OrgChart"/>.</summary>
public sealed record OrgLayoutNode(
    OrgNode Node,
    double X,
    double Y,
    double Width,
    double Height,
    int Depth,
    bool HasChildren,
    bool IsCollapsed,
    int DescendantCount,
    bool IsSearchMatch);

/// <summary>Directed connector between parent and child layout nodes.</summary>
public sealed record OrgLayoutEdge(
    string FromId,
    string ToId,
    double FromX,
    double FromY,
    double ToX,
    double ToY);

/// <summary>Result of validating or attempting a reparent operation.</summary>
public sealed record OrgReparentResult(
    bool Succeeded,
    string NodeId,
    string? OldParentId,
    string? NewParentId,
    string? ErrorReason = null);

/// <summary>Event emitted when a valid reparent completes.</summary>
public sealed record OrgReparentEvent(
    string NodeId,
    string? OldParentId,
    string? NewParentId,
    IReadOnlyList<OrgNode> UpdatedNodes);
