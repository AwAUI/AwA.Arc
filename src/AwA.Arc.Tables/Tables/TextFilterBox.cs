using System;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>String comparison operator for <see cref="TextFilterBox"/>.</summary>
public enum TextFilterOperator
{
    Contains,
    Equals,
    StartsWith,
    EndsWith,
    NotContains,
}

/// <summary>
/// Compact text filter input with cycling match operator pill (Contains, Equals, Starts with, Ends with, Does not contain)
/// and one-click clear control.
/// </summary>
public sealed partial class TextFilterBox : Component
{
    private static readonly TextFilterOperator[] s_operators =
    [
        TextFilterOperator.Contains,
        TextFilterOperator.Equals,
        TextFilterOperator.StartsWith,
        TextFilterOperator.EndsWith,
        TextFilterOperator.NotContains,
    ];

    private readonly ControllableState<string> _value = new();
    private readonly ControllableState<TextFilterOperator> _operator = new();

    /// <summary>Controlled filter text.</summary>
    public string? Value { get; set; }

    /// <summary>Initial uncontrolled filter text.</summary>
    public string DefaultValue { get; set; } = "";

    /// <summary>Invoked when the filter text changes.</summary>
    public Action<string>? ValueChanged { get; set; }

    /// <summary>Controlled comparison operator.</summary>
    public TextFilterOperator? Operator { get; set; }

    /// <summary>Initial uncontrolled operator (default <see cref="TextFilterOperator.Contains"/>).</summary>
    public TextFilterOperator DefaultOperator { get; set; } = TextFilterOperator.Contains;

    /// <summary>Invoked when the operator changes.</summary>
    public Action<TextFilterOperator>? OperatorChanged { get; set; }

    /// <summary>Optional field label rendered above the filter box.</summary>
    public string? Label { get; set; }

    /// <summary>Input placeholder text.</summary>
    public string Placeholder { get; set; } = "Filter text...";

    /// <summary>Shows the operator selector toggle button (default true).</summary>
    public bool ShowOperator { get; set; } = true;

    /// <summary>Disables interaction.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Evaluates whether <paramref name="candidate"/> matches the given <paramref name="op"/> and <paramref name="needle"/>.</summary>
    public static bool Matches(string? candidate, string? needle, TextFilterOperator op)
    {
        if (string.IsNullOrEmpty(needle)) return true;
        string text = candidate ?? "";
        return op switch
        {
            TextFilterOperator.Equals => string.Equals(text, needle, StringComparison.OrdinalIgnoreCase),
            TextFilterOperator.StartsWith => text.StartsWith(needle, StringComparison.OrdinalIgnoreCase),
            TextFilterOperator.EndsWith => text.EndsWith(needle, StringComparison.OrdinalIgnoreCase),
            TextFilterOperator.NotContains => !text.Contains(needle, StringComparison.OrdinalIgnoreCase),
            _ => text.Contains(needle, StringComparison.OrdinalIgnoreCase),
        };
    }

    protected override Node Build()
    {
        string value = _value.Sync(Value, DefaultValue ?? "", ValueChanged);
        var op = _operator.Sync(Operator, DefaultOperator, OperatorChanged);

        var barChildren = new NodeList(4);
        if (ShowOperator)
        {
            var opBtn = new UIButton(OperatorShortLabel(op))
            {
                Disabled = Disabled,
                Class = "inline-flex h-6 shrink-0 items-center rounded-control bg-surface-muted px-2 text-[11px] font-medium text-secondary hover:bg-border-subtle hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-40",
                OnClick = _ =>
                {
                    int idx = Array.IndexOf(s_operators, op);
                    var next = s_operators[(idx + 1) % s_operators.Length];
                    _operator.Set(next);
                },
            };
            opBtn.Attributes["type"] = "button";
            opBtn.Attributes["title"] = "Operator: " + OperatorShortLabel(op) + " (click to cycle)";
            opBtn.Attributes["data-slot"] = "arc-text-filter-operator";
            barChildren.Add(opBtn);
        }
        else
        {
            barChildren.Add(ArcParts.Glyph(ArcIcons.Filter, "size-3.5 shrink-0 text-muted pointer-events-none"));
        }

        var input = new UIInput
        {
            Disabled = Disabled,
            Value = value,
            Placeholder = Placeholder,
            Class = "h-full min-w-0 flex-1 bg-transparent text-xs text-foreground placeholder:text-muted outline-none",
            OnInput = e => _value.Set(e.Value ?? ""),
        };
        input.Attributes["data-slot"] = "arc-text-filter-input";
        barChildren.Add(input);

        if (!string.IsNullOrEmpty(value) && !Disabled)
        {
            var clear = new UIButton
            {
                Class = "inline-flex size-5 shrink-0 items-center justify-center rounded-pill text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => _value.Set(""),
                Children = [ArcParts.Glyph(ArcIcons.X, "size-3 pointer-events-none")],
            };
            clear.Attributes["type"] = "button";
            clear.Attributes["aria-label"] = "Clear text filter";
            clear.Attributes["data-slot"] = "arc-text-filter-clear";
            barChildren.Add(clear);
        }

        var frame = new Div
        {
            Class = "flex h-9 w-full items-center gap-2 rounded-control border border-border bg-surface px-2.5 focus-within:border-accent focus-within:ring-2 focus-within:ring-focus-ring",
            Children = barChildren,
        };

        var children = new NodeList(2);
        if (!string.IsNullOrEmpty(Label))
        {
            children.Add(new UIText(Label) { Class = "text-xs font-medium text-secondary" });
        }
        children.Add(frame);

        var root = ArcParts.Style(
            new Div { Children = children },
            "arc-text-filter-box",
            "flex w-full flex-col gap-1",
            Class,
            Rest);
        root.Attributes["data-operator"] = op.ToString().ToLowerInvariant();
        return root;
    }

    private static string OperatorShortLabel(TextFilterOperator op) => op switch
    {
        TextFilterOperator.Equals => "Equals",
        TextFilterOperator.StartsWith => "Starts",
        TextFilterOperator.EndsWith => "Ends",
        TextFilterOperator.NotContains => "Excludes",
        _ => "Contains",
    };
}
