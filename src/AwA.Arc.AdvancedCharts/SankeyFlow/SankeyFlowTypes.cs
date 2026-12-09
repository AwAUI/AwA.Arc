using System;
using AwAUI;

namespace AwA.Arc.AdvancedCharts;

/// <summary>
/// One stage node of a <see cref="SankeyFlow"/> diagram. When <see cref="Column"/> is <c>null</c>,
/// the node is placed one column after the furthest node that flows into it.
/// </summary>
public sealed record SankeyNode(
    string Id,
    string Label,
    int? Column = null,
    Color? Color = null);

/// <summary>
/// One directed flow of a <see cref="SankeyFlow"/>, drawn as a smooth cubic Bézier ribbon
/// from <see cref="SourceId"/> to <see cref="TargetId"/> with thickness proportional to <see cref="Value"/>.
/// Zero, negative, non-finite values, and self-loops are ignored; repeated pairs are summed.
/// </summary>
public sealed record SankeyLink(
    string SourceId,
    string TargetId,
    double Value);

/// <summary>Arguments raised when <see cref="SankeyFlow"/> particle flow is toggled.</summary>
public sealed class SankeyFlowParticlesChangedEventArgs : EventArgs
{
    public SankeyFlowParticlesChangedEventArgs(bool isEnabled) => IsEnabled = isEnabled;

    /// <summary>True when drifting flow particles are enabled.</summary>
    public bool IsEnabled { get; }
}

/// <summary>
/// What an active trace starts from: a resolved node index when <see cref="Node"/> &gt;= 0,
/// or a resolved link index when <see cref="Node"/> &lt; 0 and <see cref="Link"/> &gt;= 0.
/// </summary>
public readonly record struct SankeyTraceTarget(int Node, int Link)
{
    public bool IsNode => Node >= 0;
    public bool IsLink => Node < 0 && Link >= 0;
}
