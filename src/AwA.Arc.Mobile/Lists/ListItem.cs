using System;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>
/// Interactive touch-first mobile list row with 44px minimum height, leading icon/slot,
/// title, description, trailing accessory, optional chevron, and selected state.
/// </summary>
public sealed partial class ListItem : Component
{
    private const string BaseClass =
        "arc-mobile-row-press flex w-full min-h-[44px] items-center justify-between gap-3 border-0 bg-surface px-4 py-2.5 " +
        "text-left text-foreground select-none outline-none cursor-pointer " +
        "focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring " +
        "disabled:pointer-events-none disabled:opacity-45";

    public Node? Leading { get; set; }
    public SvgDocument? Icon { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public Node? Trailing { get; set; }
    public bool ShowChevron { get; set; }
    public bool Selected { get; set; }
    public bool Disabled { get; set; }
    public Action<PointerEvent>? OnClick { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool disabled = Disabled;
        bool selected = Selected;

        var content = new NodeList();
        if (Leading is not null)
        {
            content.Add(new Div
            {
                Class = "flex shrink-0 items-center justify-center",
                Children = [Leading],
            });
        }
        else if (Icon is not null)
        {
            content.Add(new Div
            {
                Class = "flex size-8 shrink-0 items-center justify-center rounded-[10px] bg-surface-muted text-accent",
                Children = [MobileParts.Glyph(Icon, "size-[18px] pointer-events-none")],
            });
        }

        if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description))
        {
            var textStack = new NodeList();
            if (!string.IsNullOrEmpty(Title))
            {
                textStack.Add(new UIText(Title)
                {
                    Class = "text-[15px] font-medium leading-snug text-foreground truncate",
                });
            }
            if (!string.IsNullOrEmpty(Description))
            {
                textStack.Add(new UIText(Description)
                {
                    Class = "text-[13px] leading-snug text-secondary truncate",
                });
            }
            content.Add(new Div
            {
                Class = "flex min-w-0 flex-1 flex-col gap-0.5",
                Children = textStack,
            });
        }

        if (Children is { Count: > 0 })
        {
            content.Add(new Div
            {
                Class = "flex min-w-0 flex-1 flex-col",
                Children = Children,
            });
        }

        if (Trailing is not null || ShowChevron || selected)
        {
            var right = new NodeList();
            if (Trailing is not null)
            {
                right.Add(Trailing);
            }
            if (selected)
            {
                right.Add(MobileParts.Glyph(ArcIcons.Check, "size-4 shrink-0 text-accent pointer-events-none"));
            }
            if (ShowChevron)
            {
                right.Add(MobileParts.Glyph(ArcIcons.ChevronRight, "size-4 shrink-0 text-muted pointer-events-none"));
            }
            content.Add(new Div
            {
                Class = "flex shrink-0 items-center gap-2",
                Children = right,
            });
        }

        var btn = new UIButton
        {
            Disabled = disabled,
            Children = content,
            OnClick = e =>
            {
                if (disabled)
                {
                    e.PreventDefault();
                    return;
                }
                Haptics.Trigger(HapticKind.Selection);
                OnClick?.Invoke(e);
            },
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["role"] = "listitem";
        btn.Attributes["data-selected"] = selected ? "true" : "false";
        btn.Attributes["aria-selected"] = selected ? "true" : "false";
        if (disabled) btn.Attributes["data-disabled"] = "true";

        MobileParts.TouchTarget(btn);
        return MobileParts.Style(
            btn,
            "arc-mobile-list-item",
            MobileParts.Cn(BaseClass, selected ? "bg-accent-subtle/40" : null),
            Class,
            Rest);
    }
}
