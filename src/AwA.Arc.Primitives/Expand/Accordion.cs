using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc.Motion;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Vertically stacked disclosure sections supporting single or multiple open items.</summary>
public sealed partial class Accordion : Component
{
    private ControllableState<string> _single => field ??= new(StringComparer.Ordinal);
    private ControllableState<IReadOnlyList<string>> _multiple => field ??= new();

    public string? Value { get; set; }
    public string DefaultValue { get; set; } = "";
    public Action<string>? ValueChanged { get; set; }
    public bool Multiple { get; set; }
    public IReadOnlyList<string>? Values { get; set; }
    public IReadOnlyList<string>? DefaultValues { get; set; }
    public Action<IReadOnlyList<string>>? ValuesChanged { get; set; }
    public bool Collapsible { get; set; } = true;
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string selected = _single.Sync(Value is not null, Value ?? "", DefaultValue, ValueChanged);
        IReadOnlyList<string> expanded = _multiple.Sync(
            Values is not null,
            Values ?? Array.Empty<string>(),
            DefaultValues ?? Array.Empty<string>(),
            ValuesChanged);

        var root = ArcParts.Style(
            new Div { Children = Children ?? new NodeList() },
            "arc-accordion",
            "flex flex-col border-y border-border",
            Class,
            Rest);
        root.Attributes["data-orientation"] = "vertical";

        return Provide(new Scope(Multiple, Collapsible, Disabled, selected, expanded, Toggle), root);
    }

    private void Toggle(string value)
    {
        if (Disabled) return;

        if (Multiple)
        {
            var current = _multiple.Value ?? Array.Empty<string>();
            if (current.Contains(value, StringComparer.Ordinal))
                _multiple.Set(current.Where(v => !string.Equals(v, value, StringComparison.Ordinal)).ToArray());
            else
                _multiple.Set(current.Concat(new[] { value }).ToArray());
            return;
        }

        if (!string.Equals(_single.Value, value, StringComparison.Ordinal))
            _single.Set(value);
        else if (Collapsible)
            _single.Set("");
    }

    internal sealed record Scope(
        bool Multiple,
        bool Collapsible,
        bool Disabled,
        string Value,
        IReadOnlyList<string> Values,
        Action<string> Toggle)
    {
        internal bool IsOpen(string key) => Multiple
            ? Values.Contains(key, StringComparer.Ordinal)
            : string.Equals(Value, key, StringComparison.Ordinal);
    }
}

/// <summary>A collapsible section within an <see cref="Accordion"/> with rotating chevron and optional subtitle.</summary>
public sealed partial class AccordionItem : Component
{
    private string _id => field ??= ArcParts.NextId("arc-accordion-item");

    public string Value { get; set; } = "";
    public string Title { get; set; } = "";
    public string? Subtitle { get; set; }
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var scope = Use<Accordion.Scope>();
        string key = Value.Length > 0 ? Value : (Title.Length > 0 ? Title : _id);
        bool disabled = Disabled || scope.Disabled;
        bool open = scope.IsOpen(key);

        var titleStack = new NodeList
        {
            new UIText { Class = "text-sm font-medium text-foreground", Children = [Title] },
        };
        if (!string.IsNullOrEmpty(Subtitle))
        {
            titleStack.Add(new UIText { Class = "text-xs text-secondary", Children = [Subtitle] });
        }

        var chevron = ArcParts.Glyph(
            ArcIcons.ChevronDown,
            open
                ? "size-[17px] shrink-0 text-foreground arc-chevron rotate-180 pointer-events-none"
                : "size-[17px] shrink-0 text-muted arc-chevron pointer-events-none");

        var trigger = new UIButton
        {
            Id = _id + "-trigger",
            Disabled = disabled,
            Class = "flex w-full items-center justify-between gap-4 py-4 text-left whitespace-normal transition-colors outline-none " +
                    "hover:text-foreground focus-visible:ring-2 focus-visible:ring-focus-ring rounded-control " +
                    "disabled:pointer-events-none disabled:opacity-40 cursor-pointer",
            Children =
            [
                new Div { Class = "flex min-w-0 flex-1 flex-col gap-0.5 text-left", Children = titleStack },
                chevron,
            ],
            OnClick = e =>
            {
                if (!disabled && !e.DefaultPrevented)
                    scope.Toggle(key);
            },
        };
        trigger.Attributes["type"] = "button";
        trigger.Attributes["aria-expanded"] = open ? "true" : "false";
        trigger.Attributes["aria-controls"] = _id + "-panel";
        trigger.Attributes["data-state"] = open ? "open" : "closed";
        trigger.Attributes["data-slot"] = "arc-accordion-trigger";

        var content = new Div
        {
            Id = _id + "-panel",
            Role = Role.Region,
            Class = ArcParts.Cn(
                "pb-4 text-sm leading-relaxed text-secondary",
                open ? null : "pointer-events-none"),
            Children = Children ?? new NodeList(),
        };
        content.Attributes["aria-labelledby"] = _id + "-trigger";
        content.Attributes["data-state"] = open ? "open" : "closed";
        content.Attributes["aria-hidden"] = open ? null : "true";
        content.Attributes["data-slot"] = open ? "arc-accordion-content" : "arc-accordion-content-closing";

        var disclosure = new ArcSpringDisclosure
        {
            IsOpen = open,
            Spring = ArcSpring.Smooth,
            Children = [content],
        };

        var itemChildren = new NodeList
        {
            new Div { Role = Role.Heading, Class = "flex", Children = [trigger] },
            disclosure,
        };

        var item = ArcParts.Style(
            new Div { Children = itemChildren },
            "arc-accordion-item",
            "border-b border-border-subtle last:border-b-0",
            Class,
            Rest);
        item.Attributes["data-state"] = open ? "open" : "closed";
        if (disabled) item.Attributes["data-disabled"] = "true";
        return item;
    }
}
