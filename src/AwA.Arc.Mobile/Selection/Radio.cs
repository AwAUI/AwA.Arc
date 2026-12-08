using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>Option descriptor for a mobile <see cref="Radio"/> group.</summary>
public sealed record RadioOption(
    string Value,
    string Label,
    string? Description = null,
    bool Disabled = false);

/// <summary>
/// Touch-first mobile radio control with 44px minimum hit targets and <see cref="HapticKind.Selection"/> feedback.
/// Works either as a radio group when <see cref="Options"/> is supplied, or as a standalone radio item when
/// <see cref="Label"/> / <see cref="Checked"/> is used.
/// </summary>
public sealed partial class Radio : Component
{
    private readonly ControllableState<string> _value = new(StringComparer.Ordinal);
    private readonly ControllableState<bool> _checked = new();

    public IReadOnlyList<RadioOption>? Options { get; set; }
    public string? Value { get; set; }
    public string DefaultValue { get; set; } = "";
    public Action<string>? ValueChanged { get; set; }

    public bool? Checked { get; set; }
    public bool DefaultChecked { get; set; }
    public Action<bool>? CheckedChanged { get; set; }
    public string? Label { get; set; }
    public string? Description { get; set; }

    public bool Disabled { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        if (Options is { Count: > 0 })
        {
            return BuildGroup();
        }

        bool isChecked = _checked.Sync(Checked, DefaultChecked, CheckedChanged);
        bool disabled = Disabled;
        var item = BuildRadioButton(
            key: null,
            selected: isChecked,
            label: Label,
            description: Description,
            disabled: disabled,
            onSelect: () =>
            {
                if (!isChecked)
                {
                    Haptics.Trigger(HapticKind.Selection);
                    _checked.Set(true);
                }
            });

        return MobileParts.Style(
            item,
            "arc-mobile-radio",
            null,
            Class,
            Rest);
    }

    private Node BuildGroup()
    {
        string selectedValue = _value.Sync(Value, DefaultValue, ValueChanged);
        var items = new NodeList();

        for (int i = 0; i < Options!.Count; i++)
        {
            var option = Options[i];
            bool selected = string.Equals(option.Value, selectedValue, StringComparison.Ordinal);
            bool disabled = Disabled || option.Disabled;
            string key = option.Value.Length > 0 ? option.Value : i.ToString(CultureInfo.InvariantCulture);

            var btn = BuildRadioButton(
                key: key,
                selected: selected,
                label: option.Label,
                description: option.Description,
                disabled: disabled,
                onSelect: () =>
                {
                    if (!selected)
                    {
                        Haptics.Trigger(HapticKind.Selection);
                        _value.Set(option.Value);
                    }
                });
            btn.Attributes["data-slot"] = "arc-mobile-radio-option";
            items.Add(btn);
        }

        var group = new Div
        {
            Children = items,
        };
        group.Attributes["role"] = "radiogroup";
        group.Attributes["data-value"] = selectedValue;
        return MobileParts.Style(
            group,
            "arc-mobile-radio",
            "flex w-full flex-col gap-1",
            Class,
            Rest);
    }

    private static UIButton BuildRadioButton(
        string? key,
        bool selected,
        string? label,
        string? description,
        bool disabled,
        Action onSelect)
    {
        var ringChildren = new NodeList();
        if (selected)
        {
            ringChildren.Add(new Span { Class = "size-2.5 rounded-full bg-control-glyph pointer-events-none" });
        }

        var ring = new Span
        {
            Class = MobileParts.Cn(
                "inline-flex size-[22px] shrink-0 items-center justify-center rounded-full border transition-colors pointer-events-none",
                selected
                    ? "border-control-on bg-control-on"
                    : "border-border-strong bg-surface"),
            Children = ringChildren,
        };
        ring.Attributes["aria-hidden"] = "true";

        var rowChildren = new NodeList { ring };
        if (!string.IsNullOrEmpty(label) || !string.IsNullOrEmpty(description))
        {
            var textStack = new NodeList();
            if (!string.IsNullOrEmpty(label))
            {
                textStack.Add(new UIText(label)
                {
                    Class = "text-[15px] font-medium leading-snug text-foreground",
                });
            }
            if (!string.IsNullOrEmpty(description))
            {
                textStack.Add(new UIText(description)
                {
                    Class = "text-xs leading-relaxed text-secondary",
                });
            }
            rowChildren.Add(new Div
            {
                Class = "flex min-w-0 flex-1 flex-col gap-0.5 text-left",
                Children = textStack,
            });
        }

        var btn = new UIButton
        {
            Key = key,
            Role = Role.Radio,
            Disabled = disabled,
            Class = "arc-mobile-press inline-flex min-h-[44px] min-w-[44px] items-center justify-start gap-3 rounded-control border-0 bg-transparent px-1 py-1 select-none outline-none cursor-pointer focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-45 disabled:pointer-events-none",
            Children = rowChildren,
            OnClick = e =>
            {
                if (disabled)
                {
                    e.PreventDefault();
                    return;
                }
                onSelect();
            },
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-state"] = selected ? "checked" : "unchecked";
        btn.Attributes["aria-checked"] = selected ? "true" : "false";
        if (disabled) btn.Attributes["data-disabled"] = "true";
        MobileParts.TouchTarget(btn);
        return btn;
    }
}
