using System;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Single-choice radio group providing selection context to descendant <see cref="RadioGroupItem"/> controls.
/// </summary>
public sealed partial class RadioGroup : Component
{
    private ControllableState<string> _value => field ??= new(StringComparer.Ordinal);

    public string? Value { get; set; }
    public string DefaultValue { get; set; } = "";
    public Action<string>? ValueChanged { get; set; }
    public Action<string>? OnValueChange { get; set; }
    public Orientation Orientation { get; set; } = Orientation.Vertical;
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string value = _value.Sync(Value, DefaultValue, ValueChanged + OnValueChange);
        bool horizontal = Orientation == Orientation.Horizontal;

        var root = ArcParts.Style(
            new Div { Children = Children ?? new NodeList() },
            "arc-radio-group",
            horizontal ? "flex flex-row flex-wrap items-center gap-4" : "flex flex-col gap-2.5",
            Class,
            Rest);

        root.Attributes["role"] = "radiogroup";
        root.Attributes["aria-orientation"] = horizontal ? "horizontal" : "vertical";
        root.Attributes["data-orientation"] = horizontal ? "horizontal" : "vertical";
        root.Attributes["aria-disabled"] = Disabled ? "true" : null;
        root.Attributes["data-disabled"] = Disabled ? "" : null;

        return Provide(new Scope(value, Disabled, _value.Set), root);
    }

    internal sealed record Scope(string Value, bool Disabled, Action<string> Select);
}

/// <summary>
/// An individual selectable radio item inside a <see cref="RadioGroup"/>.
/// </summary>
public sealed partial class RadioGroupItem : Component
{
    private const string ItemBaseClass =
        "group inline-flex items-start gap-2.5 text-left bg-transparent border-0 p-0 cursor-pointer outline-none select-none " +
        "disabled:cursor-not-allowed disabled:opacity-50";

    private const string IndicatorBaseClass =
        "mt-0.5 inline-flex size-[17px] shrink-0 items-center justify-center rounded-full border border-border-strong bg-surface " +
        "group-hover:border-foreground group-focus-visible:ring-2 group-focus-visible:ring-focus-ring group-focus-visible:ring-offset-2 group-focus-visible:ring-offset-background " +
        "data-[state=checked]:border-control-on data-[state=checked]:bg-control-on";

    public string Value { get; set; } = "";
    public string? Label { get; set; }
    public string? Description { get; set; }
    public bool Disabled { get; set; }
    public string? Id { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var group = Use<RadioGroup.Scope>();
        string value = Value ?? "";
        bool selected = value.Length > 0 && string.Equals(value, group.Value, StringComparison.Ordinal);
        bool disabled = group.Disabled || Disabled;
        string state = selected ? "checked" : "unchecked";

        var indicator = new Div { Class = IndicatorBaseClass };
        indicator.Attributes["data-slot"] = "arc-radio-indicator";
        indicator.Attributes["data-state"] = state;
        indicator.Attributes["aria-hidden"] = "true";
        if (selected)
        {
            indicator.Children.Add(new Div { Class = "size-[7px] rounded-full bg-control-glyph pointer-events-none animate-arc-dot-pop" });
        }

        var content = new NodeList { indicator };
        bool hasText = !string.IsNullOrEmpty(Label) || !string.IsNullOrEmpty(Description) || (Children is { Count: > 0 });
        if (hasText)
        {
            var body = new Div { Class = "flex flex-col gap-0.5 min-w-0" };
            if (!string.IsNullOrEmpty(Label))
            {
                body.Children.Add(new UIText(Label) { Class = "text-sm font-medium text-foreground leading-snug" });
            }
            if (!string.IsNullOrEmpty(Description))
            {
                body.Children.Add(new UIText(Description) { Class = "text-[13px] text-secondary leading-snug" });
            }
            if (Children is { Count: > 0 })
            {
                body.Children.AddRange(Children);
            }
            content.Add(body);
        }

        var button = ArcParts.Style(
            new UIButton
            {
                Id = Id,
                Role = Role.Radio,
                Disabled = disabled,
                OnClick = e =>
                {
                    if (!e.DefaultPrevented && !disabled && value.Length > 0)
                    {
                        group.Select(value);
                    }
                },
                Children = content,
            },
            "arc-radio-item",
            ItemBaseClass,
            Class,
            Rest);

        button.Attributes["type"] = "button";
        button.Attributes["aria-checked"] = selected ? "true" : "false";
        button.Attributes["data-state"] = state;
        button.Attributes["data-disabled"] = disabled ? "" : null;
        return button;
    }
}
