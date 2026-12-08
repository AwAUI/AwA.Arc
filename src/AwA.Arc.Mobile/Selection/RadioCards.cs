using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>Option descriptor for mobile <see cref="RadioCards"/>.</summary>
public sealed record MobileRadioCardOption(
    string Value,
    string Title,
    string? Description = null,
    string? Badge = null,
    SvgDocument? Icon = null,
    bool Disabled = false);

/// <summary>Touch-sized selectable card used inside <see cref="RadioCards"/> or standalone.</summary>
public sealed partial class RadioCard : Component
{
    private const string BaseClass =
        "arc-mobile-press flex min-h-[44px] min-w-0 w-full flex-col items-start gap-2 rounded-[18px] border p-4 text-left select-none outline-none cursor-pointer " +
        "focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-45 disabled:pointer-events-none";

    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public string? Badge { get; set; }
    public SvgDocument? Icon { get; set; }
    public bool Selected { get; set; }
    public bool Disabled { get; set; }
    public Action<PointerEvent>? OnClick { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool selected = Selected;
        bool disabled = Disabled;

        var headerLeft = new Div { Class = "flex min-w-0 items-center gap-2" };
        if (Icon is not null)
        {
            headerLeft.Children.Add(MobileParts.Glyph(Icon, "size-[18px] shrink-0 text-accent pointer-events-none"));
        }
        if (!string.IsNullOrEmpty(Title))
        {
            headerLeft.Children.Add(new UIText(Title)
            {
                Class = "text-[15px] font-semibold text-foreground truncate",
            });
        }
        if (!string.IsNullOrEmpty(Badge))
        {
            headerLeft.Children.Add(new Span
            {
                Class = "rounded-pill bg-surface-muted border border-border px-2 py-0.5 text-[11px] font-medium text-secondary shrink-0",
                Children = [new UIText(Badge)],
            });
        }

        var indicator = new Span
        {
            Class = MobileParts.Cn(
                "inline-flex size-5 shrink-0 items-center justify-center rounded-full border transition-colors",
                selected ? "border-control-on bg-control-on" : "border-border-strong bg-surface"),
            Children = selected
                ? [new Span { Class = "size-2 rounded-full bg-control-glyph pointer-events-none" }]
                : new NodeList(),
        };
        indicator.Attributes["aria-hidden"] = "true";

        var cardChildren = new NodeList
        {
            new Div
            {
                Class = "flex w-full items-center justify-between gap-2",
                Children = [headerLeft, indicator],
            },
        };

        if (!string.IsNullOrEmpty(Description))
        {
            cardChildren.Add(new UIText(Description)
            {
                Class = "text-[13px] leading-snug text-secondary",
            });
        }

        var btn = new UIButton
        {
            Role = Role.Radio,
            Disabled = disabled,
            Children = cardChildren,
            OnClick = e =>
            {
                if (disabled)
                {
                    e.PreventDefault();
                    return;
                }
                OnClick?.Invoke(e);
            },
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-state"] = selected ? "checked" : "unchecked";
        btn.Attributes["aria-checked"] = selected ? "true" : "false";
        if (disabled) btn.Attributes["data-disabled"] = "true";

        MobileParts.TouchTarget(btn);
        return MobileParts.Style(
            btn,
            "arc-mobile-radio-card",
            MobileParts.Cn(
                BaseClass,
                selected
                    ? "border-control-on bg-control-on-subtle ring-1 ring-control-on"
                    : "border-border bg-surface"),
            Class,
            Rest);
    }
}

/// <summary>Touch-first grid of selectable <see cref="RadioCard"/> options with <see cref="Haptics"/>.</summary>
public sealed partial class RadioCards : Component
{
    private readonly ControllableState<string> _value = new(StringComparer.Ordinal);

    public IReadOnlyList<MobileRadioCardOption>? Options { get; set; }
    public string? Value { get; set; }
    public string DefaultValue { get; set; } = "";
    public Action<string>? ValueChanged { get; set; }
    public int Columns { get; set; } = 2;
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string selectedValue = _value.Sync(Value, DefaultValue, ValueChanged);
        string colsClass = Math.Max(1, Columns) switch
        {
            1 => "grid-cols-1",
            3 => "grid-cols-3",
            _ => "grid-cols-2",
        };

        var cards = new NodeList();
        if (Options is not null)
        {
            for (int i = 0; i < Options.Count; i++)
            {
                var opt = Options[i];
                bool selected = string.Equals(opt.Value, selectedValue, StringComparison.Ordinal);
                bool disabled = Disabled || opt.Disabled;
                cards.Add(new RadioCard
                {
                    Key = opt.Value.Length > 0 ? opt.Value : i.ToString(CultureInfo.InvariantCulture),
                    Title = opt.Title,
                    Description = opt.Description,
                    Badge = opt.Badge,
                    Icon = opt.Icon,
                    Selected = selected,
                    Disabled = disabled,
                    OnClick = _ =>
                    {
                        if (!disabled && !selected)
                        {
                            Haptics.Trigger(HapticKind.Selection);
                            _value.Set(opt.Value);
                        }
                    },
                });
            }
        }

        var root = new Div { Children = cards };
        root.Attributes["role"] = "radiogroup";
        root.Attributes["data-value"] = selectedValue;
        return MobileParts.Style(
            root,
            "arc-mobile-radio-cards",
            MobileParts.Cn("grid w-full gap-3", colsClass),
            Class,
            Rest);
    }
}
