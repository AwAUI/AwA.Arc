using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;

namespace AwA.Arc;

/// <summary>Right-click (secondary pointer button) context menu anchored at the pointer position.</summary>
public sealed partial class ContextMenu : Component
{
    private ArcContextAnchorState _anchorState => field ??= new();

    public IReadOnlyList<ArcMenuItem>? Items { get; set; }
    public NodeList? Children { get; set; }
    public bool? Open { get; set; }
    public bool DefaultOpen { get; set; }
    public Action<bool>? OpenChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build() => new PopoverPrimitive.Root
    {
        Open = Open,
        DefaultOpen = DefaultOpen,
        Modal = true,
        OnOpenChange = OpenChanged,
        Children =
        [
            new ArcContextMenuTarget
            {
                AnchorState = _anchorState,
                TriggerChildren = Children,
            },
            new ArcMenuSurface
            {
                Items = Items,
                Side = Side.Bottom,
                Align = PopperAlign.Start,
                SideOffset = 2f,
                Class = Class,
                Rest = Rest,
            },
        ],
    };
}

internal sealed class ArcContextAnchorState
{
    internal Rect Anchor;
}

internal sealed partial class ArcContextMenuTarget : Component
{
    public ArcContextAnchorState? AnchorState { get; set; }
    public NodeList? TriggerChildren { get; set; }

    protected override Node Build()
    {
        var context = Use<PopoverPrimitive.Context>();
        var shared = context.Shared;
        var anchorState = AnchorState!;

        var target = new Div
        {
            Class = "select-none",
            Children = TriggerChildren ?? new NodeList(),
            OnPointerDown = e =>
            {
                if (e.DefaultPrevented || e.CurrentTarget is { IsDisabled: true }) return;
                bool isSecondary = e.Button == PointerButtons.Right
                    || (e.Button == PointerButtons.Left && (e.Modifiers & KeyModifiers.Control) != 0);
                if (!isSecondary) return;

                e.PreventDefault();
                anchorState.Anchor = new Rect(e.Position.X, e.Position.Y, 0, 0);
                if (shared.IsOpen) Invalidate();
                else shared.SetOpen(true);
            },
        };
        target.Attributes["data-slot"] = "arc-context-menu-trigger";
        target.Attributes["aria-haspopup"] = "menu";
        target.Attributes["aria-expanded"] = context.Open ? "true" : "false";
        target.Attributes["data-state"] = context.Open ? "open" : "closed";

        return new PopperAnchor
        {
            AsChild = true,
            VirtualRect = () => anchorState.Anchor,
            Children = [target],
        };
    }
}
