using System.Collections.Generic;

namespace AwA.Arc.Dock;

/// <summary>AOT-serializable snapshot of a complete <see cref="DockWorkspace"/>.</summary>
public sealed class DockLayoutSnapshot
{
    public string Format { get; set; } = DockLayoutSerializer.CurrentFormat;

    public int SchemaVersion { get; set; } = DockLayoutSerializer.CurrentSchemaVersion;

    public string? ActivePaneId { get; set; }

    public string? MaximizedPaneId { get; set; }

    public string? MaximizedGroupId { get; set; }

    public DockNodeSnapshot? Root { get; set; }

    public List<DockAutoHideSnapshot> AutoHide { get; set; } = new();

    public List<DockFloatSnapshot> Floats { get; set; } = new();

    public List<string> ActivationHistory { get; set; } = new();
}

/// <summary>AOT-serializable discriminated snapshot of a <see cref="DockNode"/> (split, group, or documents).</summary>
public sealed class DockNodeSnapshot
{
    /// <summary>Discriminator: <c>"split"</c>, <c>"group"</c>, or <c>"documents"</c>.</summary>
    public string Kind { get; set; } = "group";

    public string? Id { get; set; }

    public double Weight { get; set; } = 1.0;

    public double MinSize { get; set; } = DockNode.DefaultMinSize;

    // Split fields
    public DockOrientation? Orientation { get; set; }

    public List<DockNodeSnapshot>? Children { get; set; }

    // Group fields
    public DockGroupKind? GroupKind { get; set; }

    public List<string>? PaneIds { get; set; }

    public string? ActivePaneId { get; set; }

    // Document area fields
    public DockNodeSnapshot? DocumentRoot { get; set; }

    public DockDocumentLayoutMode? DocumentLayoutMode { get; set; }

    public List<DockMdiWindowSnapshot>? MdiWindows { get; set; }
}

/// <summary>AOT-serializable snapshot of a <see cref="DockMdiWindowState"/> inside a <see cref="DockDocumentArea"/>.</summary>
public sealed class DockMdiWindowSnapshot
{
    public string PaneId { get; set; } = "";

    public double X { get; set; }

    public double Y { get; set; }

    public double Width { get; set; } = DockMdiWindowState.DefaultWidth;

    public double Height { get; set; } = DockMdiWindowState.DefaultHeight;

    public int ZOrder { get; set; } = 1;

    public bool IsMinimized { get; set; }

    public bool IsMaximized { get; set; }
}

/// <summary>AOT-serializable snapshot of a <see cref="DockFloat"/>.</summary>
public sealed class DockFloatSnapshot
{
    public string? Id { get; set; }

    public string? Title { get; set; }

    public double X { get; set; }

    public double Y { get; set; }

    public double Width { get; set; } = DockFloat.DefaultWidth;

    public double Height { get; set; } = DockFloat.DefaultHeight;

    public int ZOrder { get; set; }

    public bool IsMaximized { get; set; }

    public DockFloatingMode Mode { get; set; } = DockFloatingMode.Overlay;

    public DockNodeSnapshot? Root { get; set; }
}

/// <summary>AOT-serializable snapshot of a <see cref="DockAutoHideEntry"/>.</summary>
public sealed class DockAutoHideSnapshot
{
    public string PaneId { get; set; } = "";

    public DockEdge Edge { get; set; } = DockEdge.Left;

    public double Extent { get; set; } = DockPane.DefaultPreferredSize;

    public string? PreviousGroupId { get; set; }

    public int PreviousTabIndex { get; set; }
}
