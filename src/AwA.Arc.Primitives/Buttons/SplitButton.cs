using System;
using System.Collections.Generic;
using AwA.Arc.Motion;
using AwAUI.Controls.Primitives;
using AwAUI.Svg;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>An action entry in a <see cref="SplitButton"/> dropdown menu.</summary>
public sealed record SplitButtonItem(
    string Label,
    Action? OnClick = null,
    SvgDocument? Icon = null,
    bool IsDanger = false,
    bool Disabled = false);

/// <summary>
/// Arc split button: whole-pill press scale on primary press (120ms in, 580ms CSS spring release), stationary
/// chevron menu anchor with spring rotation, P4 <see cref="TextMorph"/> + P5 <see cref="ArcSpringWidth"/> label,
/// and staggered P19 menu items.
/// </summary>
public sealed partial class SplitButton : Component
{
    private const string MenuSurfaceClass =
        "z-50 min-w-[13rem] rounded-panel border border-border bg-surface-raised p-[5px] text-foreground shadow-floating outline-none " +
        "origin-(--aw-popper-transform-origin) data-[state=open]:animate-arc-menu-in data-[state=closed]:animate-arc-menu-out " +
        "data-[state=closed]:pointer-events-none";

    private const string MenuItemBaseClass =
        "flex w-full min-h-[36px] items-center gap-2.5 rounded-[20px] px-[11px] py-1.5 text-left text-sm font-medium transition-colors outline-none cursor-pointer " +
        "hover:bg-surface-muted focus-visible:bg-surface-muted disabled:pointer-events-none disabled:opacity-45";

    private State<bool> _open => field ??= new(false);
    private State<bool> _primaryPressed => field ??= new(false);

    public string Label { get; set; } = "";
    public SvgDocument? Icon { get; set; }
    public Action<PointerEvent>? OnPrimaryClick { get; set; }
    public IReadOnlyList<SplitButtonItem>? Items { get; set; }
    public ButtonVariant Variant { get; set; } = ButtonVariant.Primary;
    public ControlSize Size { get; set; } = ControlSize.Medium;
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool open = _open.Value;
        bool primaryPressed = _primaryPressed.Value && !Disabled;
        bool hasItems = Items is { Count: > 0 };
        bool fullMotion = ArcThemeManager.MotionLevel == ArcMotionLevel.Full;

        var primaryRowChildren = new NodeList();
        if (Icon is not null)
        {
            primaryRowChildren.Add(new ArcBlurSwap
            {
                ContentKey = Icon.GetHashCode().ToString(System.Globalization.CultureInfo.InvariantCulture),
                Mode = ArcSwapMode.Pop,
                Class = "size-4 shrink-0",
                Content = ArcParts.Glyph(Icon),
            });
        }
        primaryRowChildren.Add(new TextMorph
        {
            Text = Label ?? "",
            Matching = TextMorphMatching.PrefixSuffix,
        });

        var primaryContent = new ArcSpringWidth
        {
            ContentKey = Label ?? "",
            Spring = ArcSpring.Morph,
            Children =
            [
                new Span
                {
                    Class = "inline-flex items-center justify-center gap-2 whitespace-nowrap",
                    Children = primaryRowChildren,
                },
            ],
        };

        var primaryAttrs = new AttributeDictionary
        {
            ["data-split-part"] = "primary",
        };

        var primaryButton = new Button
        {
            Variant = Variant,
            Size = Size,
            Disabled = Disabled,
            IsPressScaleEnabled = false, // Whole pill scales via [data-slot=arc-split-button][data-primary-pressed=true]
            OnClick = OnPrimaryClick,
            Class = "rounded-none border-0 shadow-none",
            Children = [primaryContent],
            Rest = primaryAttrs,
        };

        // Wrap primary button in an event wrapper to drive whole-pill press scale without interfering with Button.OnClick
        var primaryHost = new Span
        {
            Class = "inline-flex items-stretch",
            OnPointerDown = e =>
            {
                if (!Disabled && !e.DefaultPrevented) _primaryPressed.Value = true;
            },
            OnPointerUp = _ => { if (_primaryPressed.Peek()) _primaryPressed.Value = false; },
            OnPointerLeave = _ => { if (_primaryPressed.Peek()) _primaryPressed.Value = false; },
            OnPointerCancel = _ => { if (_primaryPressed.Peek()) _primaryPressed.Value = false; },
            Children = [primaryButton],
        };

        string triggerWidthClass = Size switch
        {
            ControlSize.Small => "w-[32px]",
            ControlSize.Large => "w-[42px]",
            _ => "w-[38px]",
        };

        string chevronClass = open
            ? "size-4 shrink-0 pointer-events-none arc-chevron rotate-180"
            : "size-4 shrink-0 pointer-events-none arc-chevron";

        var triggerAttrs = new AttributeDictionary
        {
            ["data-split-part"] = "trigger",
            ["aria-label"] = string.IsNullOrEmpty(Label) ? "More actions" : Label + " more actions",
            ["aria-haspopup"] = "menu",
            ["aria-expanded"] = open ? "true" : "false",
            ["data-state"] = open ? "open" : "closed",
        };

        var triggerButton = new Button
        {
            Variant = Variant,
            Size = Size,
            Disabled = Disabled || !hasItems,
            IsPressScaleEnabled = false, // Menu anchor never scales on press
            Class = ArcParts.Cn("rounded-none border-0 px-0 shadow-none", triggerWidthClass),
            Children = [ArcParts.Glyph(ArcIcons.ChevronDown, chevronClass)],
            Rest = triggerAttrs,
        };

        string outerFrameClass = Variant switch
        {
            ButtonVariant.Primary =>
                "inline-flex w-fit items-stretch overflow-hidden rounded-control border border-foreground bg-foreground shadow-resting",
            ButtonVariant.Secondary =>
                "inline-flex w-fit items-stretch overflow-hidden rounded-pill border border-border bg-surface",
            ButtonVariant.Danger =>
                "inline-flex w-fit items-stretch overflow-hidden rounded-control border border-border bg-surface",
            _ =>
                "inline-flex w-fit items-stretch overflow-hidden rounded-control border border-transparent bg-transparent",
        };

        var group = ArcParts.Style(
            new Div
            {
                Children =
                [
                    primaryHost,
                    new PopoverPrimitive.Trigger
                    {
                        AsChild = true,
                        Children = [triggerButton],
                    },
                ],
            },
            "arc-split-button",
            ArcParts.Cn(outerFrameClass, Disabled ? "opacity-[0.52]" : null),
            Class,
            Rest);
        if (group.Role == Role.None)
        {
            group.Role = Role.Group;
        }
        if (primaryPressed)
        {
            group.Attributes["data-primary-pressed"] = "true";
        }
        group.Attributes["data-variant"] = Variant.ToString().ToLowerInvariant();
        group.Attributes["data-state"] = open ? "open" : "closed";

        var menuChildren = new NodeList();
        if (Items is not null)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                SplitButtonItem item = Items[i];
                var itemChildren = new NodeList();
                if (item.Icon is not null)
                {
                    itemChildren.Add(ArcParts.Glyph(item.Icon, "size-4 shrink-0 pointer-events-none"));
                }
                itemChildren.Add(new UIText(item.Label));

                int staggerDelay = Math.Min(i, 4) * 35;
                var menuItem = new UIButton
                {
                    Key = i,
                    Role = Role.MenuItem,
                    Disabled = Disabled || item.Disabled,
                    Class = ArcParts.Cn(
                        MenuItemBaseClass,
                        item.IsDanger ? "text-danger hover:bg-danger-subtle focus-visible:bg-danger-subtle" : "text-foreground",
                        fullMotion && open ? "animate-arc-menu-item-in" : null),
                    Style = fullMotion && open && staggerDelay > 0
                        ? FormattableString.Invariant($"animation-delay: {staggerDelay}ms;")
                        : null,
                    OnClick = e =>
                    {
                        if (e.DefaultPrevented || Disabled || item.Disabled)
                        {
                            return;
                        }
                        _open.Value = false;
                        item.OnClick?.Invoke();
                    },
                    Children = itemChildren,
                };
                menuItem.Attributes["type"] = "button";
                menuItem.Attributes["data-slot"] = "arc-split-button-item";
                menuChildren.Add(menuItem);
            }
        }

        var contentAttrs = ArcParts.AttributesFor("arc-popover-content", MenuSurfaceClass, null, null);
        contentAttrs["role"] = "menu";

        return new PopoverPrimitive.Root
        {
            Open = open && !Disabled,
            OnOpenChange = next => _open.Value = next && !Disabled && hasItems,
            Children =
            [
                group,
                new PopoverPrimitive.Portal
                {
                    Children =
                    [
                        new PopoverPrimitive.Content
                        {
                            Side = Side.Bottom,
                            Align = PopperAlign.End,
                            SideOffset = 4,
                            CollisionPadding = 12,
                            Attributes = contentAttrs,
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col gap-0.5",
                                    Children = menuChildren,
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }
}
