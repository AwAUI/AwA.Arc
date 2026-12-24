using System;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc;

/// <summary>Hover- and focus-triggered floating card with configurable open and close delays.</summary>
public sealed partial class HoverCard : Component
{
    private Scope _scope => field ??= new();

    public bool? Open { get; set; }
    public bool DefaultOpen { get; set; }
    public int OpenDelayMs { get; set; } = 250;
    public int CloseDelayMs { get; set; } = 150;
    public Action<bool>? OpenChanged { get; set; }
    public Action<bool>? OnOpenChange { get; set; }
    public NodeList? Children { get; set; }

    protected override Node Build()
    {
        _scope.OpenDelayMs = OpenDelayMs;
        _scope.CloseDelayMs = CloseDelayMs;
        return Provide(_scope, new PopoverPrimitive.Root
        {
            Open = Open,
            DefaultOpen = DefaultOpen,
            OnOpenChange = OpenChanged + OnOpenChange,
            Children = Children,
        });
    }

    protected override void OnUnmount() => _scope.Interaction.Reset();

    internal sealed class Scope
    {
        internal readonly ArcHoverInteraction Interaction = new();
        internal int OpenDelayMs = 250;
        internal int CloseDelayMs = 150;
    }
}

/// <summary>Anchor element that opens the enclosing <see cref="HoverCard"/> on pointer hover or keyboard focus.</summary>
public sealed partial class HoverCardTrigger : Component
{
    private ArcHoverInteraction? _interaction;

    public bool AsChild { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var scope = Use<HoverCard.Scope>();
        var context = Use<PopoverPrimitive.Context>();
        var interaction = _interaction = scope.Interaction;
        var shared = context.Shared;

        var trigger = new UIButton { Children = Children ?? new NodeList() };
        trigger.MergeAttributes(ArcParts.AttributesFor("arc-hover-card-trigger", "inline-flex items-center cursor-pointer", Class, Rest));
        trigger.Attributes["type"] ??= "button";
        trigger.Attributes["aria-haspopup"] = "dialog";
        trigger.Attributes["aria-expanded"] = context.Open ? "true" : "false";
        trigger.Attributes["aria-controls"] = shared.ContentId;
        trigger.Attributes["data-state"] = context.Open ? "open" : "closed";

        trigger.OnPointerEnter = EventComposition.Chain(trigger.OnPointerEnter, e =>
        {
            if (!e.DefaultPrevented && e.PointerType != PointerType.Touch && e.Buttons == PointerButtons.None
                && e.CurrentTarget is { IsDisabled: false })
            {
                interaction.SetHover(shared, Root?.Clock, hovered: true, isContent: false, scope.OpenDelayMs, scope.CloseDelayMs);
            }
        });
        trigger.OnPointerLeave = EventComposition.Chain(trigger.OnPointerLeave, e =>
        {
            if (e.PointerType != PointerType.Touch)
            {
                interaction.SetHover(shared, Root?.Clock, hovered: false, isContent: false, scope.OpenDelayMs, scope.CloseDelayMs);
            }
        });
        trigger.OnFocusIn = EventComposition.Chain(trigger.OnFocusIn, e =>
        {
            if (!e.DefaultPrevented && e.Origin != FocusOrigin.Pointer)
                interaction.SetFocus(shared, focused: true);
        });
        trigger.OnFocusOut = EventComposition.Chain(trigger.OnFocusOut, e =>
        {
            if (e.CurrentTarget?.IsInclusiveAncestorOf(e.RelatedTarget) != true)
                interaction.SetFocus(shared, focused: false);
        });

        Node anchor = AsChild ? Slot.Merge(trigger, Slot.SingleChild(Children)) : trigger;
        return new PopoverPrimitive.Anchor { AsChild = true, Children = [anchor] };
    }

    protected override void OnUnmount() => _interaction?.Reset();
}

/// <summary>Floating preview card surface that stays open while either trigger or card is hovered.</summary>
public sealed partial class HoverCardContent : Component
{
    private const string SurfaceClass =
        "z-50 w-72 rounded-panel border border-border bg-surface-raised p-4 text-foreground shadow-floating outline-none " +
        "data-[state=open]:animate-arc-popup-in data-[state=closed]:animate-arc-popup-out";

    public Side Side { get; set; } = Side.Bottom;
    public float SideOffset { get; set; } = 6f;
    public PopperAlign Align { get; set; } = PopperAlign.Center;
    public float AlignOffset { get; set; }
    public bool AvoidCollisions { get; set; } = true;
    public float CollisionPadding { get; set; } = 8f;
    public PopperSticky Sticky { get; set; } = PopperSticky.Partial;
    public bool HideWhenDetached { get; set; }
    public int ZOrder { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private bool _opened;

    protected override Node Build()
    {
        var scope = Use<HoverCard.Scope>();
        var context = Use<PopoverPrimitive.Context>();
        var interaction = scope.Interaction;
        var shared = context.Shared;
        bool open = context.Open;

        // Content that has never been shown would be built only for the gate to throw it away, for every closed card on screen.
        if (!open && !_opened) return new PresenceGate();
        _opened = true;

        var attrs = ArcParts.AttributesFor("arc-hover-card-content", SurfaceClass, Class, Rest);
        attrs["data-state"] = open ? "open" : "closed";
        if (!open) attrs["aria-hidden"] = "true";

        attrs["onpointerenter"] = ComposePointer(attrs["onpointerenter"], e =>
        {
            if (!e.DefaultPrevented && e.PointerType != PointerType.Touch)
                interaction.SetHover(shared, Root?.Clock, hovered: true, isContent: true, scope.OpenDelayMs, scope.CloseDelayMs);
        });
        attrs["onpointerleave"] = ComposePointer(attrs["onpointerleave"], e =>
        {
            if (e.PointerType != PointerType.Touch)
                interaction.SetHover(shared, Root?.Clock, hovered: false, isContent: true, scope.OpenDelayMs, scope.CloseDelayMs);
        });
        attrs["onfocusin"] = ComposeFocus(attrs["onfocusin"], _ => interaction.SetFocus(shared, focused: true));
        attrs["onfocusout"] = ComposeFocus(attrs["onfocusout"], e =>
        {
            if (e.CurrentTarget?.IsInclusiveAncestorOf(e.RelatedTarget) != true)
                interaction.SetFocus(shared, focused: false);
        });

        var popper = new PopperContent
        {
            Id = shared.ContentId,
            Side = Side,
            SideOffset = SideOffset,
            Align = Align,
            AlignOffset = AlignOffset,
            AvoidCollisions = AvoidCollisions,
            CollisionPadding = CollisionPadding,
            Sticky = Sticky,
            HideWhenDetached = HideWhenDetached,
            Attributes = attrs,
            Children = Children,
        };

        var layer = new DismissableLayer
        {
            Active = open,
            OnInteractOutside = e =>
            {
                if (shared.TriggerElement?.IsInclusiveAncestorOf(e.Target) == true) e.PreventDefault();
            },
            OnDismiss = _ =>
            {
                if (shared.IsOpen) interaction.Dismiss(shared);
            },
            Children = [popper],
        };

        return new PresenceGate
        {
            Present = open,
            Children = [new Portal { ZOrder = ZOrder, Children = [layer] }],
        };
    }

    private static Action<PointerEvent> ComposePointer(object? existing, Action<PointerEvent> own) => existing switch
    {
        Action<PointerEvent> typed => e => { typed(e); own(e); },
        Action plain => e => { plain(); own(e); },
        _ => own,
    };

    private static Action<FocusEvent> ComposeFocus(object? existing, Action<FocusEvent> own) => existing switch
    {
        Action<FocusEvent> typed => e => { typed(e); own(e); },
        Action plain => e => { plain(); own(e); },
        _ => own,
    };
}

/// <summary>Shared hover/focus timer coordinator using <see cref="UIClock"/> for HoverCard and Tooltip.</summary>
internal sealed class ArcHoverInteraction
{
    private bool _triggerHovered;
    private bool _contentHovered;
    private bool _focused;
    private IDisposable? _timer;
    private int _timerVersion;

    private bool IsHovered => _triggerHovered || _contentHovered;

    internal void SetHover(OpenableShared shared, UIClock? clock, bool hovered, bool isContent, int openDelayMs, int closeDelayMs)
    {
        bool wasHovered = IsHovered;
        if (isContent) _contentHovered = hovered;
        else _triggerHovered = hovered;
        if (wasHovered == IsHovered || _focused) return;
        Schedule(shared, clock, IsHovered, IsHovered ? openDelayMs : closeDelayMs);
    }

    internal void SetFocus(OpenableShared shared, bool focused)
    {
        if (_focused == focused) return;
        _focused = focused;
        if (focused || !IsHovered) Schedule(shared, null, focused, 0);
    }

    internal void Dismiss(OpenableShared shared)
    {
        Reset();
        shared.SetOpen(false);
    }

    internal void Reset()
    {
        CancelTimer();
        _triggerHovered = false;
        _contentHovered = false;
        _focused = false;
    }

    private void Schedule(OpenableShared shared, UIClock? clock, bool open, int delayMs)
    {
        CancelTimer();
        if (shared.IsOpen == open) return;
        if (clock is null || delayMs <= 0)
        {
            shared.SetOpen(open);
            return;
        }

        int version = _timerVersion;
        _timer = clock.Schedule(TimeSpan.FromMilliseconds(delayMs), () =>
        {
            if (version != _timerVersion) return;
            _timer = null;
            shared.SetOpen(open);
        });
    }

    private void CancelTimer()
    {
        _timerVersion++;
        _timer?.Dispose();
        _timer = null;
    }
}
