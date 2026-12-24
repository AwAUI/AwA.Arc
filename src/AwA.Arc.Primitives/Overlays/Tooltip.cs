using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;

namespace AwA.Arc;

/// <summary>Ergonomic hover/focus tooltip built on <see cref="PopoverPrimitive"/> with high-contrast Arc pill styling.</summary>
public sealed partial class Tooltip : Component
{
    private ArcHoverInteraction _interaction => field ??= new();

    public string? Content { get; set; }
    public Side Side { get; set; } = Side.Top;
    public float SideOffset { get; set; } = 8f;
    public int DelayMs { get; set; } = 250;
    public int CloseDelayMs { get; set; } = 100;
    public NodeList? Children { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build() => new PopoverPrimitive.Root
    {
        Children =
        [
            new ArcTooltipInner
            {
                Interaction = _interaction,
                Content = Content,
                Side = Side,
                SideOffset = SideOffset,
                DelayMs = DelayMs,
                CloseDelayMs = CloseDelayMs,
                Class = Class,
                Rest = Rest,
                TriggerChildren = Children,
            },
        ],
    };

    protected override void OnUnmount() => _interaction.Reset();
}

internal sealed partial class ArcTooltipInner : Component
{
    private const string PillClass =
        "z-50 w-fit max-w-[15rem] rounded-control border border-background/15 bg-foreground px-3.5 py-2 text-xs font-medium text-background " +
        "shadow-raised pointer-events-none select-none " +
        "data-[state=open]:animate-arc-tooltip-in data-[state=closed]:animate-arc-tooltip-out";

    public ArcHoverInteraction? Interaction { get; set; }
    public string? Content { get; set; }
    public Side Side { get; set; } = Side.Top;
    public float SideOffset { get; set; } = 8f;
    public int DelayMs { get; set; } = 250;
    public int CloseDelayMs { get; set; } = 100;
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }
    public NodeList? TriggerChildren { get; set; }

    private bool _opened;

    protected override Node Build()
    {
        var context = Use<PopoverPrimitive.Context>();
        var interaction = Interaction!;
        var shared = context.Shared;
        bool open = context.Open && !string.IsNullOrEmpty(Content);

        var trigger = new Div
        {
            Class = "inline-flex items-center",
            Children = TriggerChildren ?? new NodeList(),
            OnPointerEnter = e =>
            {
                if (!e.DefaultPrevented && e.PointerType != PointerType.Touch && e.Buttons == PointerButtons.None)
                    interaction.SetHover(shared, Root?.Clock, hovered: true, isContent: false, DelayMs, CloseDelayMs);
            },
            OnPointerLeave = e =>
            {
                if (e.PointerType != PointerType.Touch)
                    interaction.SetHover(shared, Root?.Clock, hovered: false, isContent: false, DelayMs, CloseDelayMs);
            },
            OnFocusIn = e =>
            {
                if (!e.DefaultPrevented && e.Origin != FocusOrigin.Pointer)
                    interaction.SetFocus(shared, focused: true);
            },
            OnFocusOut = e =>
            {
                if (e.CurrentTarget?.IsInclusiveAncestorOf(e.RelatedTarget) != true)
                    interaction.SetFocus(shared, focused: false);
            },
            OnPointerDown = e =>
            {
                if (!e.DefaultPrevented) interaction.Dismiss(shared);
            },
        };
        trigger.Attributes["data-slot"] = "arc-tooltip-trigger";
        trigger.Attributes["data-state"] = open ? "open" : "closed";
        if (open) trigger.Attributes["aria-describedby"] = shared.ContentId;

        var anchor = new PopoverPrimitive.Anchor
        {
            AsChild = true,
            Children = [trigger],
        };

        // Content that has never been shown would be built only for the gate to throw it away, for every closed tooltip on screen.
        if (!open && !_opened) return new Fragment([anchor, new PresenceGate()]);
        _opened = true;

        var attrs = ArcParts.AttributesFor("arc-tooltip-content", PillClass, Class, Rest);
        attrs["data-state"] = open ? "open" : "closed";
        if (!open) attrs["aria-hidden"] = "true";

        var popper = new PopperContent
        {
            Id = shared.ContentId,
            Role = Role.Tooltip,
            Side = Side,
            SideOffset = SideOffset,
            Align = PopperAlign.Center,
            AvoidCollisions = true,
            CollisionPadding = 8f,
            Attributes = attrs,
            Children = string.IsNullOrEmpty(Content) ? [] : [Content],
        };

        var layer = new DismissableLayer
        {
            Active = open,
            OnFocusOutside = e => e.PreventDefault(),
            OnDismiss = open ? _ => interaction.Dismiss(shared) : null,
            Children = [popper],
        };

        var portal = new PresenceGate
        {
            Present = open,
            Children = [new Portal { Children = [layer] }],
        };

        return new Fragment([anchor, portal]);
    }
}
