using System;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;

namespace AwA.Arc;

/// <summary>Anchored floating popover root with controlled or uncontrolled open state.</summary>
public sealed partial class Popover : Component
{
    public bool? Open { get; set; }
    public bool DefaultOpen { get; set; }
    public bool Modal { get; set; }
    public Action<bool>? OpenChanged { get; set; }
    public Action<bool>? OnOpenChange { get; set; }
    public NodeList? Children { get; set; }

    protected override Node Build() => new PopoverPrimitive.Root
    {
        Open = Open,
        DefaultOpen = DefaultOpen,
        Modal = Modal,
        OnOpenChange = OpenChanged + OnOpenChange,
        Children = Children,
    };
}

/// <summary>Element that toggles the enclosing <see cref="Popover"/> on click.</summary>
public sealed partial class PopoverTrigger : Component
{
    public bool AsChild { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build() => new PopoverPrimitive.Trigger
    {
        AsChild = AsChild,
        Children = Children,
        Attributes = ArcParts.AttributesFor("arc-popover-trigger", null, Class, Rest),
    };
}

/// <summary>Elevated Arc popover surface positioned relative to its <see cref="PopoverTrigger"/>.</summary>
public sealed partial class PopoverContent : Component
{
    private const string SurfaceClass =
        "z-50 min-w-[12rem] max-w-[min(22rem,calc(100vw-20px))] w-72 rounded-panel border border-border bg-surface-raised p-4 text-foreground shadow-floating outline-none " +
        "origin-(--aw-popper-transform-origin) data-[state=open]:animate-arc-menu-in data-[state=closed]:animate-arc-menu-out";

    public Side Side { get; set; } = Side.Bottom;
    public float SideOffset { get; set; } = 6f;
    public PopperAlign Align { get; set; } = PopperAlign.Center;
    public float AlignOffset { get; set; }
    public bool AvoidCollisions { get; set; } = true;
    public float CollisionPadding { get; set; } = 8f;
    public PopperSticky Sticky { get; set; } = PopperSticky.Partial;
    public bool HideWhenDetached { get; set; }
    public int ZOrder { get; set; }
    public Action<FocusScopeAutoFocusEvent>? OnOpenAutoFocus { get; set; }
    public Action<FocusScopeAutoFocusEvent>? OnCloseAutoFocus { get; set; }
    public Action<DismissableLayerEvent<Element>>? OnEscapeKeyDown { get; set; }
    public Action<DismissableLayerEvent<Element>>? OnPointerDownOutside { get; set; }
    public Action<DismissableLayerEvent<Element>>? OnFocusOutside { get; set; }
    public Action<DismissableLayerEvent<Element>>? OnInteractOutside { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build() => new PopoverPrimitive.Portal
    {
        ZOrder = ZOrder,
        Children =
        [
            new PopoverPrimitive.Content
            {
                Side = Side,
                SideOffset = SideOffset,
                Align = Align,
                AlignOffset = AlignOffset,
                AvoidCollisions = AvoidCollisions,
                CollisionPadding = CollisionPadding,
                Sticky = Sticky,
                HideWhenDetached = HideWhenDetached,
                OnOpenAutoFocus = OnOpenAutoFocus,
                OnCloseAutoFocus = OnCloseAutoFocus,
                OnEscapeKeyDown = OnEscapeKeyDown,
                OnPointerDownOutside = OnPointerDownOutside,
                OnFocusOutside = OnFocusOutside,
                OnInteractOutside = OnInteractOutside,
                Attributes = ArcParts.AttributesFor("arc-popover-content", SurfaceClass, Class, Rest),
                Children = Children,
            },
        ],
    };
}
