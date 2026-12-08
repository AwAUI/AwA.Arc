using System;
using AwAUI.UI;

namespace AwA.Arc.Dock;

/// <summary>
/// Floating window host component for a <see cref="DockFloat"/>.
/// Adapts between window-style chrome and overlay card presentation according to <see cref="Mode"/>.
/// </summary>
public sealed partial class DockFloatingWindow : Component
{
    /// <summary>Floating model hosted by this window.</summary>
    public DockFloat? Float { get; set; }

    /// <summary>Owning workspace.</summary>
    public DockWorkspace? Workspace { get; set; }

    /// <summary>Effective floating presentation mode.</summary>
    public DockFloatingMode Mode { get; set; } = DockFloatingMode.Auto;

    /// <summary>Whether moving, resizing, redocking, or closing is locked.</summary>
    public bool IsLocked { get; set; }

    /// <summary>Change revision propagated from <see cref="DockWorkspace.Version"/>.</summary>
    public int Revision { get; set; }

    /// <summary>Invoked when this floating window should come to the front.</summary>
    public Action<DockFloat>? OnBringToFront { get; set; }

    /// <summary>Invoked when the user requests redocking.</summary>
    public Action<DockFloat>? OnRedock { get; set; }

    /// <summary>Invoked when the user closes the floating window.</summary>
    public Action<DockFloat>? OnClose { get; set; }

    /// <summary>Invoked when a nested tab drag starts.</summary>
    public Action<DockPane, DockGroup, PointerEvent>? OnTabDragStart { get; set; }

    /// <summary>Optional ref resolver for nested groups.</summary>
    public Func<string, Ref<Element>>? ResolveGroupRef { get; set; }

    /// <summary>Additional Tailwind classes merged onto the floating window surface.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        if (Mode == DockFloatingMode.Disabled || Float is null || Float.Root is null)
        {
            return new Div { Class = "hidden" };
        }

        string extraChrome = Mode == DockFloatingMode.Window
            ? "ring-1 ring-border-strong shadow-floating"
            : "";

        return new DockFloatingCard
        {
            Float = Float,
            Workspace = Workspace,
            IsLocked = IsLocked,
            Revision = Revision,
            OnBringToFront = OnBringToFront,
            OnRedock = OnRedock,
            OnClose = OnClose,
            OnTabDragStart = OnTabDragStart,
            ResolveGroupRef = ResolveGroupRef,
            Class = ArcDockParts.Cn(extraChrome, Class),
            Rest = Rest,
        };
    }
}
