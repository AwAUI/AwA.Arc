using System;

namespace AwA.Arc.Dock;

/// <summary>
/// An auto-hidden pane entry pinned to one edge of a <see cref="DockWorkspace"/>.
/// </summary>
public sealed class DockAutoHideEntry
{
    private double _extent;

    public DockAutoHideEntry(
        DockPane pane,
        DockEdge edge,
        double extent = DockPane.DefaultPreferredSize,
        string? previousGroupId = null,
        int previousTabIndex = 0)
    {
        ArgumentNullException.ThrowIfNull(pane);
        Pane = pane;
        Edge = edge;
        _extent = double.IsFinite(extent) && extent >= 120 ? extent : DockPane.DefaultPreferredSize;
        PreviousGroupId = previousGroupId;
        PreviousTabIndex = Math.Max(0, previousTabIndex);
    }

    /// <summary>The auto-hidden pane.</summary>
    public DockPane Pane { get; }

    /// <summary>Edge strip hosting this entry.</summary>
    public DockEdge Edge { get; set; }

    /// <summary>Remembered flyout width (for Left/Right) or height (for Top/Bottom) in logical pixels.</summary>
    public double Extent
    {
        get => _extent;
        set
        {
            if (double.IsFinite(value))
            {
                _extent = Math.Clamp(value, 140.0, 960.0);
            }
        }
    }

    /// <summary>Id of the group this pane belonged to before auto-hiding (used when pinning back).</summary>
    public string? PreviousGroupId { get; set; }

    /// <summary>Tab index within the previous group before auto-hiding.</summary>
    public int PreviousTabIndex { get; set; }

    /// <summary>True while this entry's flyout drawer is expanded.</summary>
    public bool IsExpanded { get; internal set; }
}
