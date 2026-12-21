using System;

namespace AwA.Arc.Dock;

/// <summary>Split direction of a <see cref="DockSplit"/>.</summary>
public enum DockOrientation
{
    /// <summary>Children arranged left to right.</summary>
    Horizontal,

    /// <summary>Children arranged top to bottom.</summary>
    Vertical,
}

/// <summary>Semantic role of a <see cref="DockGroup"/>.</summary>
public enum DockGroupKind
{
    /// <summary>Tool window group (Explorer, Terminal, Inspector, etc.).</summary>
    Tool,

    /// <summary>Document editor group inside a <see cref="DockDocumentArea"/>.</summary>
    Document,
}

/// <summary>Edge of a <see cref="DockLayout"/> where auto-hide strips and edge-docked panes attach.</summary>
public enum DockEdge
{
    Left,
    Right,
    Top,
    Bottom,
}

/// <summary>Drop target zone computed during a dock drag operation.</summary>
public enum DockDropZone
{
    /// <summary>Join the hovered group as a tab.</summary>
    Center,

    /// <summary>Split the hovered group and dock to its left.</summary>
    Left,

    /// <summary>Split the hovered group and dock to its right.</summary>
    Right,

    /// <summary>Split the hovered group and dock above it.</summary>
    Top,

    /// <summary>Split the hovered group and dock below it.</summary>
    Bottom,

    /// <summary>Dock along the outer left edge of the entire workspace.</summary>
    RootLeft,

    /// <summary>Dock along the outer right edge of the entire workspace.</summary>
    RootRight,

    /// <summary>Dock along the outer top edge of the entire workspace.</summary>
    RootTop,

    /// <summary>Dock along the outer bottom edge of the entire workspace.</summary>
    RootBottom,

    /// <summary>Detach into a floating window or card.</summary>
    Float,
}

/// <summary>Current docking state of a <see cref="DockPane"/>.</summary>
public enum DockPaneState
{
    /// <summary>Docked inside a group in the main tree (or detached).</summary>
    Docked,

    /// <summary>Collapsed to an auto-hide strip along an edge.</summary>
    AutoHidden,

    /// <summary>Hosted inside a floating card or window.</summary>
    Floating,
}

/// <summary>Document presentation mode inside a <see cref="DockDocumentArea"/>.</summary>
public enum DockDocumentLayoutMode
{
    /// <summary>Documents are arranged as tabbed groups and splits (default).</summary>
    Tabbed,

    /// <summary>Documents are hosted as overlapping draggable/resizable MDI child windows.</summary>
    Mdi,
}

/// <summary>How floating panes are hosted inside <see cref="DockLayout"/>.</summary>
public enum DockFloatingMode
{
    /// <summary>Automatically selects overlay cards or native windows depending on host capabilities.</summary>
    Auto,

    /// <summary>Prefers dedicated floating window presentation.</summary>
    Window,

    /// <summary>Renders floating panes as raised overlay cards inside the layout bounds.</summary>
    Overlay,

    /// <summary>Disables floating panes.</summary>
    Disabled,
}

/// <summary>Category of mutation applied to a <see cref="DockWorkspace"/>.</summary>
public enum DockLayoutChangeKind
{
    Move,
    Close,
    Open,
    Float,
    Dock,
    AutoHide,
    Pin,
    Resize,
    Activate,
    Maximize,
    Restore,
    Reorder,
    Load,
    Structure,
}

/// <summary>Event arguments carrying a <see cref="DockPane"/> reference.</summary>
public class DockPaneEventArgs : EventArgs
{
    public DockPaneEventArgs(DockPane? pane)
    {
        Pane = pane;
    }

    public DockPane? Pane { get; }
}

/// <summary>Cancellable event arguments raised before a <see cref="DockPane"/> is closed.</summary>
public sealed class DockPaneClosingEventArgs : DockPaneEventArgs
{
    public DockPaneClosingEventArgs(DockPane pane) : base(pane)
    {
    }

    /// <summary>Set to <c>true</c> to cancel closing the pane.</summary>
    public bool Cancel { get; set; }
}

/// <summary>Event arguments raised when a <see cref="DockWorkspace"/> mutates.</summary>
public sealed class DockLayoutChangedEventArgs : EventArgs
{
    public DockLayoutChangedEventArgs(DockLayoutChangeKind kind, DockPane? pane = null)
    {
        Kind = kind;
        Pane = pane;
    }

    public DockLayoutChangeKind Kind { get; }

    public DockPane? Pane { get; }
}
