using System;
using System.Collections.Generic;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Action dropdown menu with Arc elevated surface, danger tinting, shortcut hints, and Escape/outside-click dismiss.</summary>
public sealed partial class DropdownMenu : Component
{
    public Node? Trigger { get; set; }
    public IReadOnlyList<ArcMenuItem>? Items { get; set; }
    public PopperAlign Align { get; set; } = PopperAlign.Start;
    public Side Side { get; set; } = Side.Bottom;
    public float SideOffset { get; set; } = 6f;
    public bool? Open { get; set; }
    public bool DefaultOpen { get; set; }
    public Action<bool>? OpenChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var children = new NodeList();
        if (Trigger is not null)
        {
            children.Add(new PopoverPrimitive.Trigger
            {
                AsChild = Trigger is ElementNode or SlottableComponent,
                Children = [Trigger],
                Attributes = ArcParts.AttributesFor("arc-dropdown-trigger", null, null, null),
            });
        }

        children.Add(new ArcMenuSurface
        {
            Items = Items,
            Side = Side,
            Align = Align,
            SideOffset = SideOffset,
            Class = Class,
            Rest = Rest,
        });

        return new PopoverPrimitive.Root
        {
            Open = Open,
            DefaultOpen = DefaultOpen,
            OnOpenChange = OpenChanged,
            Children = children,
        };
    }
}

/// <summary>Shared Arc floating menu surface used by <see cref="DropdownMenu"/>, <see cref="ContextMenu"/>, and <see cref="UserMenu"/>.</summary>
internal sealed partial class ArcMenuSurface : Component
{
    private const string SurfaceClass =
        "z-50 flex min-w-[13rem] flex-col gap-0.5 rounded-panel border border-border bg-surface-raised p-[5px] " +
        "text-sm text-foreground shadow-floating outline-none origin-(--aw-popper-transform-origin) " +
        "data-[state=open]:animate-arc-menu-in data-[state=closed]:animate-arc-menu-out";

    public IReadOnlyList<ArcMenuItem>? Items { get; set; }
    public Node? Header { get; set; }
    public Side Side { get; set; } = Side.Bottom;
    public PopperAlign Align { get; set; } = PopperAlign.Start;
    public float SideOffset { get; set; } = 6f;
    public float CollisionPadding { get; set; } = 8f;
    public int ZOrder { get; set; }
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var context = Use<PopoverPrimitive.Context>();
        var shared = context.Shared;
        bool open = context.Open;

        var menuChildren = new NodeList();
        if (Header is not null)
        {
            menuChildren.Add(Header);
        }

        if (Items is not null)
        {
            bool fullMotion = ArcThemeManager.MotionLevel == ArcMotionLevel.Full;
            int itemIdx = 0;
            for (int i = 0; i < Items.Count; i++)
            {
                int staggerDelay = Items[i].IsSeparator ? 0 : Math.Min(itemIdx++, 4) * 35;
                menuChildren.Add(BuildMenuItem(Items[i], shared, fullMotion && open, staggerDelay));
            }
        }

        var attrs = ArcParts.AttributesFor("arc-menu-content", SurfaceClass, Class, Rest);
        attrs["data-state"] = open ? "open" : "closed";
        if (!open) attrs["aria-hidden"] = "true";

        var popper = new PopperContent
        {
            Id = shared.ContentId,
            Role = Role.Menu,
            TabIndex = open ? -1 : null,
            Side = Side,
            SideOffset = SideOffset,
            Align = Align,
            AvoidCollisions = true,
            CollisionPadding = CollisionPadding,
            Attributes = attrs,
            Children = menuChildren,
        };

        var layer = new DismissableLayer
        {
            Active = open,
            DisableOutsidePointerEvents = context.Modal,
            OnInteractOutside = e =>
            {
                if (!context.Modal && shared.TriggerElement?.IsInclusiveAncestorOf(e.Target) == true)
                    e.PreventDefault();
            },
            OnDismiss = open ? _ => shared.SetOpen(false) : null,
            Children = [popper],
        };

        var focusScope = new FocusScope
        {
            Active = open,
            Loop = open,
            Trapped = context.Modal && open,
            Children = [layer],
        };

        return new PresenceGate
        {
            Present = open,
            Children = [new Portal { ZOrder = ZOrder, Children = [focusScope] }],
        };
    }

    private static Node BuildMenuItem(ArcMenuItem item, OpenableShared shared, bool stagger, int staggerDelayMs)
    {
        if (item.IsSeparator)
        {
            var sep = new Div
            {
                Role = Role.Separator,
                Class = "my-1 h-px bg-border-subtle",
            };
            sep.Attributes["data-slot"] = "arc-menu-separator";
            return sep;
        }

        var rowChildren = new NodeList();
        if (item.Icon is not null)
        {
            rowChildren.Add(ArcParts.Glyph(
                item.Icon,
                item.Danger
                    ? "size-4 shrink-0 text-danger pointer-events-none"
                    : "size-4 shrink-0 text-secondary pointer-events-none"));
        }

        rowChildren.Add(new UIText
        {
            Class = "flex-1 truncate text-left",
            Children = [item.Label],
        });

        if (!string.IsNullOrEmpty(item.Shortcut))
        {
            rowChildren.Add(new Span
            {
                Class = item.Danger
                    ? "ml-4 text-xs tracking-wide text-danger/70"
                    : "ml-4 text-xs tracking-wide text-muted",
                Children = [item.Shortcut],
            });
        }

        string itemClass = item.Danger
            ? "flex w-full min-h-[36px] items-center justify-start gap-2.5 rounded-[20px] px-[11px] py-1.5 text-left text-sm font-medium text-danger " +
              "transition-colors outline-none select-none cursor-pointer " +
              "hover:bg-danger-subtle focus-visible:bg-danger-subtle " +
              "disabled:pointer-events-none disabled:opacity-45"
            : "flex w-full min-h-[36px] items-center justify-start gap-2.5 rounded-[20px] px-[11px] py-1.5 text-left text-sm font-medium text-foreground " +
              "transition-colors outline-none select-none cursor-pointer " +
              "hover:bg-surface-muted focus-visible:bg-surface-muted " +
              "disabled:pointer-events-none disabled:opacity-45";

        var button = new UIButton
        {
            Key = item.Id,
            Role = Role.MenuItem,
            Disabled = !item.IsEnabled,
            Class = ArcParts.Cn(itemClass, stagger ? "animate-arc-menu-item-in" : null),
            Style = stagger && staggerDelayMs > 0
                ? FormattableString.Invariant($"animation-delay: {staggerDelayMs}ms;")
                : null,
            Children = rowChildren,
            OnClick = e =>
            {
                if (!item.IsEnabled || e.DefaultPrevented) return;
                shared.SetOpen(false);
                item.OnClick?.Invoke();
            },
        };
        button.Attributes["type"] = "button";
        button.Attributes["data-slot"] = "arc-menu-item";
        if (item.Danger) button.Attributes["data-danger"] = "true";
        return button;
    }
}
