using System;
using System.Collections.Generic;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;

namespace AwA.Arc.Ribbon;

/// <summary>
/// Ribbon command button that opens a dropdown menu of <see cref="RibbonMenuItem"/>s when clicked.
/// </summary>
public partial class RibbonDropDownButton : RibbonButton
{
    private readonly ControllableState<bool> _open = new();

    /// <summary>Entries rendered inside the dropdown popup menu.</summary>
    public IReadOnlyList<RibbonMenuItem> MenuItems { get; set; } = Array.Empty<RibbonMenuItem>();

    /// <summary>Callback invoked when the user selects a <see cref="RibbonMenuItem"/>.</summary>
    public Action<RibbonMenuItem>? OnSelectItem { get; set; }

    /// <summary>Optional controlled open state of the dropdown popup.</summary>
    public bool? IsDropDownOpen { get; set; }

    /// <summary>Callback invoked whenever the dropdown popup opens or closes.</summary>
    public Action<bool>? OnDropDownOpenChange { get; set; }

    protected bool SyncDropDownOpen(out bool hasItems)
    {
        var items = MenuItems;
        hasItems = items is { Count: > 0 };
        bool open = _open.Sync(IsDropDownOpen, false, OnDropDownOpenChange);
        return open && IsEnabled && hasItems;
    }

    protected void SetDropDownOpen(bool next)
    {
        bool hasItems = MenuItems is { Count: > 0 };
        _open.Set(next && IsEnabled && hasItems);
    }

    protected Node BuildMenuPortalContent()
    {
        var items = MenuItems ?? Array.Empty<RibbonMenuItem>();
        var itemNodes = ArcRibbonParts.BuildMenuItemNodes(
            items,
            selected =>
            {
                SetDropDownOpen(false);
                OnSelectItem?.Invoke(selected);
                EmitInvoked(selected);
            },
            parentDisabled: !IsEnabled);

        var contentAttrs = ArcRibbonParts.AttributesFor(
            "arc-ribbon-dropdown-menu",
            ArcRibbonParts.MenuSurfaceClass,
            null,
            null);
        contentAttrs["role"] = "menu";

        return new PopoverPrimitive.Portal
        {
            Children =
            [
                new PopoverPrimitive.Content
                {
                    Side = Side.Bottom,
                    Align = PopperAlign.Start,
                    SideOffset = 4f,
                    CollisionPadding = 10f,
                    Attributes = contentAttrs,
                    Children = [new Div { Class = "flex flex-col gap-0.5", Children = itemNodes }],
                },
            ],
        };
    }

    protected override Node Build()
    {
        bool open = SyncDropDownOpen(out bool hasItems);
        var displaySize = ResolveDisplaySize();

        var triggerButton = BuildStandardButton(
            displaySize,
            isChecked: false,
            isOpen: open,
            showChevron: true,
            slotName: "arc-ribbon-dropdown-button",
            onClick: OnClick,
            ariaHasPopup: true);

        var wrappedTrigger = WrapInteractiveChrome(
            new PopoverPrimitive.Trigger
            {
                AsChild = true,
                Children = [triggerButton],
            });

        return new PopoverPrimitive.Root
        {
            Open = open,
            OnOpenChange = next => SetDropDownOpen(next && hasItems),
            Children =
            [
                wrappedTrigger,
                BuildMenuPortalContent(),
            ],
        };
    }
}
