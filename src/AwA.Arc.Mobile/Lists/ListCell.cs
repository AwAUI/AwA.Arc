using System;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>
/// Touch-first 44px+ list cell row with optional leading icon/node, title, subtitle,
/// trailing value/accessory/chevron, and press feedback when interactive.
/// </summary>
public sealed partial class ListCell : Component
{
    private const string BaseClass =
        "flex w-full min-h-[44px] items-center justify-between gap-3 bg-surface px-4 py-2.5 text-left text-foreground";

    public Node? Leading { get; set; }
    public SvgDocument? Icon { get; set; }
    public string? Title { get; set; }
    public string? Subtitle { get; set; }
    public string? Value { get; set; }
    public Node? Trailing { get; set; }
    public bool ShowChevron { get; set; }
    public bool Disabled { get; set; }
    public Action<PointerEvent>? OnClick { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var rowChildren = new NodeList();

        if (Leading is not null)
        {
            rowChildren.Add(new Div
            {
                Class = "flex shrink-0 items-center justify-center",
                Children = [Leading],
            });
        }
        else if (Icon is not null)
        {
            rowChildren.Add(new Div
            {
                Class = "flex size-8 shrink-0 items-center justify-center rounded-[10px] bg-surface-muted text-accent",
                Children = [MobileParts.Glyph(Icon, "size-[18px] pointer-events-none")],
            });
        }

        if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Subtitle))
        {
            var textCol = new NodeList();
            if (!string.IsNullOrEmpty(Title))
            {
                textCol.Add(new UIText(Title)
                {
                    Class = "text-[15px] font-medium leading-snug text-foreground truncate",
                });
            }
            if (!string.IsNullOrEmpty(Subtitle))
            {
                textCol.Add(new UIText(Subtitle)
                {
                    Class = "text-[13px] leading-snug text-secondary truncate",
                });
            }
            rowChildren.Add(new Div
            {
                Class = "flex min-w-0 flex-1 flex-col gap-0.5",
                Children = textCol,
            });
        }

        if (Children is { Count: > 0 })
        {
            rowChildren.Add(new Div
            {
                Class = "flex min-w-0 flex-1 flex-col",
                Children = Children,
            });
        }

        if (!string.IsNullOrEmpty(Value) || Trailing is not null || ShowChevron)
        {
            var trailingChildren = new NodeList();
            if (!string.IsNullOrEmpty(Value))
            {
                trailingChildren.Add(new UIText(Value)
                {
                    Class = "text-[14px] text-secondary shrink-0",
                });
            }
            if (Trailing is not null)
            {
                trailingChildren.Add(Trailing);
            }
            if (ShowChevron)
            {
                trailingChildren.Add(MobileParts.Glyph(ArcIcons.ChevronRight, "size-4 shrink-0 text-muted pointer-events-none"));
            }
            rowChildren.Add(new Div
            {
                Class = "flex shrink-0 items-center gap-2",
                Children = trailingChildren,
            });
        }

        if (OnClick is not null)
        {
            bool disabled = Disabled;
            var btn = new UIButton
            {
                Disabled = disabled,
                Children = rowChildren,
                OnClick = e =>
                {
                    if (disabled)
                    {
                        e.PreventDefault();
                        return;
                    }
                    Haptics.Trigger(HapticKind.Selection);
                    OnClick.Invoke(e);
                },
            };
            btn.Attributes["type"] = "button";
            if (disabled) btn.Attributes["data-disabled"] = "true";
            MobileParts.TouchTarget(btn);
            return MobileParts.Style(
                btn,
                "arc-mobile-list-cell",
                MobileParts.Cn(
                    BaseClass,
                    "arc-mobile-row-press border-0 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring disabled:opacity-45 disabled:pointer-events-none"),
                Class,
                Rest);
        }

        var div = new Div { Children = rowChildren };
        if (Disabled) div.Attributes["data-disabled"] = "true";
        MobileParts.TouchTarget(div);
        return MobileParts.Style(
            div,
            "arc-mobile-list-cell",
            MobileParts.Cn(BaseClass, Disabled ? "opacity-45" : null),
            Class,
            Rest);
    }
}
