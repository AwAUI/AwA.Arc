using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Option descriptor for <see cref="RadioCards"/>.</summary>
public sealed record RadioCardOption(
    string Value,
    string Title,
    string? Description = null,
    string? Badge = null,
    SvgDocument? Icon = null,
    bool IsEnabled = true);

/// <summary>
/// Grid of selectable bordered option cards with accent active ring and check dot indicator.
/// </summary>
public sealed partial class RadioCards : Component
{
    private const string CardBaseClass =
        "flex min-w-0 w-full flex-col items-start gap-2 rounded-[20px] border border-border bg-surface p-4 text-left whitespace-normal arc-press-97 outline-none select-none cursor-pointer " +
        "data-[state=unchecked]:hover:border-border-strong data-[state=unchecked]:active:bg-surface-muted " +
        "focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background " +
        "disabled:cursor-not-allowed disabled:opacity-50 " +
        "data-[state=checked]:border-control-on data-[state=checked]:bg-control-on-subtle data-[state=checked]:ring-1 data-[state=checked]:ring-control-on";

    private ControllableState<string> _value => field ??= new(StringComparer.Ordinal);

    public IReadOnlyList<RadioCardOption>? Options { get; set; }
    public string? Value { get; set; }
    public string DefaultValue { get; set; } = "";
    public Action<string>? ValueChanged { get; set; }
    public Action<string>? OnValueChange { get; set; }
    public int Columns { get; set; } = 2;
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string selectedValue = _value.Sync(Value, DefaultValue, ValueChanged + OnValueChange);
        int cols = Math.Max(1, Columns);

        string colsClass = cols switch
        {
            1 => "grid-cols-1",
            2 => "grid-cols-2",
            3 => "grid-cols-3",
            4 => "grid-cols-4",
            _ => "grid-cols-2",
        };

        var cards = new NodeList();
        if (Options is not null)
        {
            for (int i = 0; i < Options.Count; i++)
            {
                RadioCardOption option = Options[i];
                bool selected = option.Value.Length > 0 && string.Equals(option.Value, selectedValue, StringComparison.Ordinal);
                bool disabled = Disabled || !option.IsEnabled;
                string state = selected ? "checked" : "unchecked";

                var headerLeft = new Div { Class = "flex min-w-0 items-center gap-2" };
                if (option.Icon is not null)
                {
                    headerLeft.Children.Add(ArcParts.Glyph(option.Icon, "size-4 shrink-0 text-foreground pointer-events-none"));
                }
                headerLeft.Children.Add(new UIText(option.Title) { Class = "text-sm font-medium text-foreground truncate" });
                if (!string.IsNullOrEmpty(option.Badge))
                {
                    var badge = new Div
                    {
                        Class = "rounded-pill bg-surface-muted border border-border px-2 py-0.5 text-[11px] font-medium text-secondary shrink-0",
                        Children = [new UIText(option.Badge)],
                    };
                    headerLeft.Children.Add(badge);
                }

                var dot = new Div
                {
                    Class = selected
                        ? "inline-flex size-[18px] shrink-0 items-center justify-center rounded-full border border-control-on bg-control-on"
                        : "inline-flex size-[18px] shrink-0 items-center justify-center rounded-full border border-border-strong bg-surface",
                };
                dot.Attributes["aria-hidden"] = "true";
                if (selected)
                {
                    dot.Children.Add(new Div { Class = "size-[6px] rounded-full bg-control-glyph pointer-events-none animate-arc-dot-pop" });
                }

                var header = new Div
                {
                    Class = "flex w-full items-center justify-between gap-2",
                    Children = [headerLeft, dot],
                };

                var cardChildren = new NodeList { header };
                if (!string.IsNullOrEmpty(option.Description))
                {
                    cardChildren.Add(new UIText(option.Description)
                    {
                        Class = "w-full whitespace-normal text-[13px] text-secondary leading-snug",
                    });
                }

                var card = new UIButton
                {
                    Key = option.Value.Length > 0 ? option.Value : i.ToString(CultureInfo.InvariantCulture),
                    Role = Role.Radio,
                    Disabled = disabled,
                    Class = CardBaseClass,
                    OnClick = e =>
                    {
                        if (!e.DefaultPrevented && !disabled)
                        {
                            _value.Set(option.Value);
                        }
                    },
                    Children = cardChildren,
                };
                card.Attributes["type"] = "button";
                card.Attributes["data-slot"] = "arc-radio-card";
                card.Attributes["data-state"] = state;
                card.Attributes["aria-checked"] = selected ? "true" : "false";
                card.Attributes["data-disabled"] = disabled ? "" : null;
                cards.Add(card);
            }
        }

        var root = ArcParts.Style(
            new Div { Children = cards },
            "arc-radio-cards",
            ArcParts.Cn("grid w-full gap-3", colsClass),
            Class,
            Rest);
        root.Attributes["role"] = "radiogroup";
        if (cols > 4)
        {
            string existing = root.Style.Text is { Length: > 0 } s ? s.TrimEnd().TrimEnd(';') + ";" : "";
            root.Style = existing + "grid-template-columns:repeat(" + cols.ToString(CultureInfo.InvariantCulture) + ",minmax(0,1fr))";
        }
        return root;
    }
}
