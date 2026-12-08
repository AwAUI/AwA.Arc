using System;
using AwAUI.Platform;
using AwAUI.UI;
using UILabel = AwAUI.UI.Label;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Arc form container that arranges fields vertically and dispatches <see cref="OnSubmit"/> on submit buttons or Enter.</summary>
public sealed partial class Form : Component
{
    public Action? OnSubmit { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var form = ArcParts.Style(
            new FormElement { Children = Children ?? new NodeList() },
            "arc-form",
            "flex w-full flex-col gap-5",
            Class,
            Rest);

        if (OnSubmit is { } submit)
        {
            var prevClick = form.OnClick;
            form.OnClick = e =>
            {
                prevClick?.Invoke(e);
                if (e.DefaultPrevented) return;
                if (IsSubmitButtonTarget(e.Target, e.CurrentTarget))
                {
                    e.PreventDefault();
                    submit();
                }
            };

            var prevKeyDown = form.OnKeyDown;
            form.OnKeyDown = e =>
            {
                prevKeyDown?.Invoke(e);
                if (e.DefaultPrevented) return;
                if (string.Equals(e.Key, "Enter", StringComparison.Ordinal) &&
                    e.Modifiers == KeyModifiers.None &&
                    e.Target is { } target &&
                    string.Equals(target.Tag, "input", StringComparison.OrdinalIgnoreCase))
                {
                    e.PreventDefault();
                    submit();
                }
            };
        }

        return form;
    }

    private static bool IsSubmitButtonTarget(Element? target, Element? boundary)
    {
        for (var el = target; el is not null && !ReferenceEquals(el, boundary); el = el.Parent)
        {
            if (string.Equals(el.Tag, "button", StringComparison.OrdinalIgnoreCase))
            {
                return string.Equals(el.GetAttribute("type"), "submit", StringComparison.OrdinalIgnoreCase);
            }
        }
        return false;
    }

    private sealed class FormElement : ElementNode
    {
        protected override Element CreateElement() => new Element("form");
    }
}

/// <summary>Arc form field wrapper pairing a label, required indicator, control slot, helper description, and danger error message.</summary>
public sealed partial class FormItem : Component
{
    public string? Label { get; set; }
    public string? For { get; set; }
    public string? Description { get; set; }
    public string? Error { get; set; }
    public bool Required { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool hasError = !string.IsNullOrEmpty(Error);

        var item = ArcParts.Style(
            new Div(),
            "arc-form-item",
            "flex w-full flex-col gap-1.5",
            Class,
            Rest);
        if (hasError)
        {
            item.Attributes["data-invalid"] = "true";
        }

        if (!string.IsNullOrEmpty(Label))
        {
            var labelNode = new UILabel
            {
                For = For,
                Class = ArcParts.Cn(
                    "inline-flex items-center gap-1 text-sm font-medium select-none",
                    hasError ? "text-danger" : "text-foreground"),
                Children = [new UIText(Label)],
            };
            labelNode.Attributes["data-slot"] = "arc-form-label";

            if (Required)
            {
                var asterisk = new Span("*") { Class = "text-danger" };
                asterisk.Attributes["aria-hidden"] = "true";
                labelNode.Children.Add(asterisk);
            }

            item.Children.Add(labelNode);
        }

        if (Children is not null)
        {
            item.Children.AddRange(Children);
        }

        if (!string.IsNullOrEmpty(Description))
        {
            var desc = new UIText(Description)
            {
                Class = "text-xs text-secondary",
            };
            desc.Attributes["data-slot"] = "arc-form-description";
            item.Children.Add(desc);
        }

        if (hasError)
        {
            var errorRow = new Div
            {
                Role = Role.Alert,
                Class = "inline-flex items-center gap-1.5 text-xs font-medium text-danger",
                Children =
                [
                    ArcParts.Glyph(ArcIcons.CircleAlert, "size-3.5 shrink-0 pointer-events-none"),
                    new UIText(Error),
                ],
            };
            errorRow.Attributes["data-slot"] = "arc-form-error";
            item.Children.Add(errorRow);
        }

        return item;
    }
}
