using AwAUI.Controls.Primitives;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Ribbon;

/// <summary>
/// Two-part ribbon command button combining a primary action button (<see cref="RibbonButton.OnClick"/>)
/// with a secondary chevron dropdown trigger (<see cref="RibbonDropDownButton.MenuItems"/>).
/// <para>
/// In <see cref="RibbonItemSize.Large"/> size the icon forms the top primary action and the label + chevron form the bottom
/// dropdown trigger; in <see cref="RibbonItemSize.Medium"/> and <see cref="RibbonItemSize.Small"/> sizes they sit side by side.
/// </para>
/// </summary>
public sealed partial class RibbonSplitButton : RibbonDropDownButton
{
    protected override Node Build()
    {
        bool open = SyncDropDownOpen(out bool hasItems);
        var displaySize = ResolveDisplaySize();
        bool isLarge = displaySize == RibbonItemSize.Large;

        var primaryChildren = new NodeList(2);
        if (Icon is not null)
        {
            primaryChildren.Add(ArcRibbonParts.Glyph(
                Icon,
                isLarge ? "size-5 shrink-0 pointer-events-none" : "size-4 shrink-0 pointer-events-none"));
        }
        if (displaySize == RibbonItemSize.Medium && !string.IsNullOrEmpty(Label))
        {
            primaryChildren.Add(new UIText(Label)
            {
                Class = "truncate text-xs font-medium leading-none",
            });
        }

        var primaryButton = new UIButton
        {
            Disabled = !IsEnabled,
            Class = ArcRibbonParts.Cn(
                "inline-flex items-center justify-center border-0 bg-transparent text-foreground transition-colors outline-none select-none cursor-pointer " +
                "hover:bg-surface-muted focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none",
                isLarge
                    ? "h-[38px] w-full px-2 pt-1.5 pb-0.5 rounded-t-control"
                    : displaySize == RibbonItemSize.Medium
                        ? "h-full gap-1.5 px-2 rounded-l-control"
                        : "h-full min-w-[24px] px-1.5 rounded-l-control"),
            OnClick = e =>
            {
                if (!IsEnabled || e.DefaultPrevented) return;
                SetDropDownOpen(false);
                OnClick?.Invoke();
                EmitInvoked();
            },
            Children = primaryChildren,
        };
        primaryButton.Attributes["type"] = "button";
        primaryButton.Attributes["data-split-part"] = "primary";
        if (!string.IsNullOrEmpty(Label)) primaryButton.Attributes["aria-label"] = Label;

        var secondaryChildren = new NodeList(2);
        if (isLarge && !string.IsNullOrEmpty(Label))
        {
            secondaryChildren.Add(new UIText(Label)
            {
                Class = "max-w-[66px] truncate text-center text-[11px] font-medium leading-tight",
            });
        }
        secondaryChildren.Add(ArcRibbonParts.Glyph(
            ArcIcons.ChevronDown,
            ArcRibbonParts.Cn("size-3 shrink-0 text-muted arc-ribbon-chevron", open ? "rotate-180 text-foreground" : null)));

        var secondaryButton = new UIButton
        {
            Disabled = !IsEnabled || !hasItems,
            Class = ArcRibbonParts.Cn(
                "inline-flex items-center justify-center border-0 bg-transparent text-foreground transition-colors outline-none select-none cursor-pointer " +
                "hover:bg-surface-muted focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none",
                isLarge
                    ? "h-[34px] w-full flex-col gap-0.5 px-1.5 pb-1 rounded-b-control border-t border-transparent group-hover/split:border-border-subtle"
                    : "h-full w-[16px] px-0 rounded-r-control border-l border-transparent group-hover/split:border-border-subtle"),
            Children = secondaryChildren,
        };
        secondaryButton.Attributes["type"] = "button";
        secondaryButton.Attributes["data-split-part"] = "dropdown";
        secondaryButton.Attributes["aria-label"] = string.IsNullOrEmpty(Label) ? "More options" : Label + " options";
        secondaryButton.Attributes["aria-haspopup"] = "menu";
        secondaryButton.Attributes["aria-expanded"] = open ? "true" : "false";
        secondaryButton.Attributes["data-state"] = open ? "open" : "closed";

        var frameChildren = new NodeList(3)
        {
            primaryButton,
            new PopoverPrimitive.Trigger
            {
                AsChild = true,
                Children = [secondaryButton],
            },
        };
        if (ShowKeyTip && ArcRibbonParts.ShouldShowKeyTip(KeyTip, KeyTipPrefix))
        {
            frameChildren.Add(ArcRibbonParts.BuildKeyTipBadge(KeyTip!, KeyTipPrefix));
        }

        string frameLayoutClass = isLarge
            ? "min-w-[54px] h-[74px] flex-col"
            : "h-[24px] flex-row items-stretch";

        var frame = ArcRibbonParts.Style(
            new Div
            {
                Role = Role.Group,
                Children = frameChildren,
            },
            "arc-ribbon-split-button",
            ArcRibbonParts.Cn(
                "group/split relative inline-flex shrink-0 overflow-hidden rounded-control border transition-colors",
                frameLayoutClass,
                open
                    ? "border-border bg-surface-muted/70"
                    : "border-transparent bg-transparent hover:border-border-subtle",
                !IsEnabled ? "opacity-40 pointer-events-none" : null),
            Class,
            Rest);
        frame.Attributes["data-size"] = displaySize.ToString().ToLowerInvariant();
        frame.Attributes["data-state"] = open ? "open" : "closed";
        if (!string.IsNullOrEmpty(Id)) frame.Attributes["data-command-id"] = Id;

        return new PopoverPrimitive.Root
        {
            Open = open,
            OnOpenChange = next => SetDropDownOpen(next && hasItems),
            Children =
            [
                WrapInteractiveChrome(frame),
                BuildMenuPortalContent(),
            ],
        };
    }
}
