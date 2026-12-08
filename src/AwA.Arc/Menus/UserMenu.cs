using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Compact avatar pill trigger paired with an elevated Arc menu containing a profile header and actions.</summary>
public sealed partial class UserMenu : Component
{
    public string Name { get; set; } = "";
    public string? Email { get; set; }
    public string? Initials { get; set; }
    public string? StatusColor { get; set; }
    public IReadOnlyList<ArcMenuItem>? Items { get; set; }
    public PopperAlign Align { get; set; } = PopperAlign.End;
    public Side Side { get; set; } = Side.Bottom;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string initials = ResolveInitials(Initials, Name);

        var triggerButton = ArcParts.Style(
            new UIButton
            {
                Children =
                [
                    BuildAvatar(initials, "size-7 text-xs", StatusColor),
                    new Span { Class = "max-w-[9rem] truncate text-left", Children = [Name] },
                    ArcParts.Glyph(ArcIcons.ChevronDown, "size-3.5 text-secondary shrink-0 pointer-events-none"),
                ],
            },
            "arc-user-menu-trigger",
            "inline-flex items-center justify-between gap-2.5 rounded-pill border border-border bg-surface py-1 pr-3 pl-1.5 " +
            "text-left text-sm font-medium text-foreground shadow-resting transition-colors outline-none cursor-pointer " +
            "hover:bg-surface-muted focus-visible:ring-2 focus-visible:ring-focus-ring",
            Class,
            Rest);
        triggerButton.Attributes["type"] = "button";

        var headerInfo = new NodeList
        {
            new UIText { Class = "truncate text-sm font-semibold text-foreground", Children = [Name] },
        };
        if (!string.IsNullOrEmpty(Email))
        {
            headerInfo.Add(new UIText { Class = "truncate text-xs text-secondary", Children = [Email] });
        }

        var header = new Div
        {
            Class = "mb-1 flex items-center gap-3 border-b border-border-subtle px-2.5 pt-2 pb-3",
            Children =
            [
                BuildAvatar(initials, "size-9 text-sm", StatusColor),
                new Div { Class = "flex min-w-0 flex-1 flex-col text-left", Children = headerInfo },
            ],
        };
        header.Attributes["data-slot"] = "arc-user-menu-header";

        return new PopoverPrimitive.Root
        {
            Children =
            [
                new PopoverPrimitive.Trigger
                {
                    AsChild = true,
                    Children = [triggerButton],
                },
                new ArcMenuSurface
                {
                    Header = header,
                    Items = Items,
                    Side = Side,
                    Align = Align,
                    SideOffset = 6f,
                    Class = "min-w-[14.5rem]",
                },
            ],
        };
    }

    private static Div BuildAvatar(string initials, string sizeClass, string? statusColor)
    {
        var avatarChildren = new NodeList
        {
            new Span { Class = "leading-none select-none", Children = [initials] },
        };

        if (!string.IsNullOrWhiteSpace(statusColor))
        {
            bool isTailwindClass = statusColor.StartsWith("bg-", StringComparison.Ordinal);
            var dot = new Span
            {
                Class = ArcParts.Cn(
                    "absolute right-0 bottom-0 size-2.5 rounded-full ring-2 ring-surface",
                    isTailwindClass ? statusColor : "bg-success"),
            };
            if (!isTailwindClass)
            {
                dot.Style = "background-color: " + statusColor;
            }
            dot.Attributes["aria-hidden"] = "true";
            avatarChildren.Add(dot);
        }

        var avatar = new Div
        {
            Class = ArcParts.Cn(
                "relative inline-flex shrink-0 items-center justify-center rounded-pill bg-accent font-semibold text-accent-foreground",
                sizeClass),
            Children = avatarChildren,
        };
        avatar.Attributes["data-slot"] = "arc-user-menu-avatar";
        return avatar;
    }

    private static string ResolveInitials(string? explicitInitials, string name)
    {
        if (!string.IsNullOrWhiteSpace(explicitInitials))
            return explicitInitials.Trim().ToUpper(CultureInfo.InvariantCulture);

        if (string.IsNullOrWhiteSpace(name))
            return "?";

        string[] parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1)
            return parts[0].Length >= 2
                ? parts[0][..2].ToUpper(CultureInfo.InvariantCulture)
                : parts[0].ToUpper(CultureInfo.InvariantCulture);

        return string.Concat(
            char.ToUpper(parts[0][0], CultureInfo.InvariantCulture),
            char.ToUpper(parts[^1][0], CultureInfo.InvariantCulture));
    }
}
