using System;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Numeric comparison operator for <see cref="NumberFilterBox"/>.</summary>
public enum NumberFilterOperator
{
    Equals,
    NotEquals,
    GreaterThan,
    GreaterThanOrEqual,
    LessThan,
    LessThanOrEqual,
    Between,
}

/// <summary>
/// Compact numeric filter box with cycling comparison operator (=, !=, >, >=, &lt;, &lt;=, Between),
/// single or dual min/max range inputs, optional unit adornment, and one-click reset.
/// </summary>
public sealed partial class NumberFilterBox : Component
{
    private static readonly NumberFilterOperator[] s_operators =
    [
        NumberFilterOperator.Equals,
        NumberFilterOperator.GreaterThanOrEqual,
        NumberFilterOperator.LessThanOrEqual,
        NumberFilterOperator.GreaterThan,
        NumberFilterOperator.LessThan,
        NumberFilterOperator.Between,
        NumberFilterOperator.NotEquals,
    ];

    private readonly ControllableState<NumberFilterOperator> _operator = new();
    private readonly State<string> _rawPrimary = new("");
    private readonly State<string> _rawSecondary = new("");
    private double? _lastControlledPrimary;
    private double? _lastControlledSecondary;

    /// <summary>Primary numeric value (or minimum bound when <see cref="NumberFilterOperator.Between"/>).</summary>
    public double? Value { get; set; }

    /// <summary>Upper bound numeric value used when <see cref="Operator"/> is <see cref="NumberFilterOperator.Between"/>.</summary>
    public double? UpperValue { get; set; }

    /// <summary>Invoked when the primary value changes.</summary>
    public Action<double?>? ValueChanged { get; set; }

    /// <summary>Invoked when the upper bound changes in <see cref="NumberFilterOperator.Between"/> mode.</summary>
    public Action<double?>? UpperValueChanged { get; set; }

    /// <summary>Controlled comparison operator.</summary>
    public NumberFilterOperator? Operator { get; set; }

    /// <summary>Initial uncontrolled operator (default <see cref="NumberFilterOperator.GreaterThanOrEqual"/>).</summary>
    public NumberFilterOperator DefaultOperator { get; set; } = NumberFilterOperator.GreaterThanOrEqual;

    /// <summary>Invoked when the comparison operator changes.</summary>
    public Action<NumberFilterOperator>? OperatorChanged { get; set; }

    /// <summary>Optional label rendered above the filter box.</summary>
    public string? Label { get; set; }

    /// <summary>Optional unit suffix displayed inside the frame (e.g. "ms", "$", "%").</summary>
    public string? Unit { get; set; }

    /// <summary>Placeholder for the primary input.</summary>
    public string Placeholder { get; set; } = "Value";

    /// <summary>Placeholder for the upper bound input in Between mode.</summary>
    public string UpperPlaceholder { get; set; } = "Max";

    /// <summary>Disables interaction.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Evaluates whether <paramref name="candidate"/> matches the configured numeric filter.</summary>
    public static bool Matches(double candidate, NumberFilterOperator op, double? value, double? upperValue = null)
    {
        if (op == NumberFilterOperator.Between)
        {
            if (value is not null && candidate < value.Value) return false;
            if (upperValue is not null && candidate > upperValue.Value) return false;
            return true;
        }
        if (value is null) return true;
        double v = value.Value;
        return op switch
        {
            NumberFilterOperator.Equals => Math.Abs(candidate - v) < 1e-9,
            NumberFilterOperator.NotEquals => Math.Abs(candidate - v) >= 1e-9,
            NumberFilterOperator.GreaterThan => candidate > v,
            NumberFilterOperator.GreaterThanOrEqual => candidate >= v,
            NumberFilterOperator.LessThan => candidate < v,
            NumberFilterOperator.LessThanOrEqual => candidate <= v,
            _ => true,
        };
    }

    protected override Node Build()
    {
        var op = _operator.Sync(Operator, DefaultOperator, OperatorChanged);

        if (Value != _lastControlledPrimary)
        {
            _lastControlledPrimary = Value;
            _rawPrimary.Value = Value.HasValue ? Value.Value.ToString("0.####", CultureInfo.InvariantCulture) : "";
        }
        if (UpperValue != _lastControlledSecondary)
        {
            _lastControlledSecondary = UpperValue;
            _rawSecondary.Value = UpperValue.HasValue ? UpperValue.Value.ToString("0.####", CultureInfo.InvariantCulture) : "";
        }

        string primaryText = _rawPrimary.Value;
        string secondaryText = _rawSecondary.Value;
        bool isBetween = op == NumberFilterOperator.Between;
        bool hasAny = !string.IsNullOrEmpty(primaryText) || (isBetween && !string.IsNullOrEmpty(secondaryText));

        var opBtn = new UIButton(OperatorSymbol(op))
        {
            Disabled = Disabled,
            Class = "inline-flex h-6 min-w-[2.25rem] shrink-0 items-center justify-center rounded-control bg-surface-muted px-2 text-[11px] font-semibold tabular-nums text-secondary hover:bg-border-subtle hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-40",
            OnClick = _ =>
            {
                int idx = Array.IndexOf(s_operators, op);
                var next = s_operators[(idx + 1) % s_operators.Length];
                _operator.Set(next);
            },
        };
        opBtn.Attributes["type"] = "button";
        opBtn.Attributes["title"] = "Operator: " + op + " (click to cycle)";
        opBtn.Attributes["data-slot"] = "arc-number-filter-operator";

        var primaryInput = new UIInput
        {
            Disabled = Disabled,
            Value = primaryText,
            Placeholder = isBetween ? "Min" : Placeholder,
            Class = "h-full min-w-[56px] flex-1 bg-transparent text-xs tabular-nums text-foreground placeholder:text-muted outline-none",
            OnInput = e =>
            {
                string raw = e.Value ?? "";
                _rawPrimary.Value = raw;
                double? parsed = TryParseDouble(raw);
                _lastControlledPrimary = parsed;
                ValueChanged?.Invoke(parsed);
            },
        };
        primaryInput.Attributes["data-slot"] = "arc-number-filter-input";

        var barChildren = new NodeList(6) { opBtn, primaryInput };

        if (isBetween)
        {
            barChildren.Add(new UIText("–") { Class = "text-xs text-muted select-none" });
            var secondaryInput = new UIInput
            {
                Disabled = Disabled,
                Value = secondaryText,
                Placeholder = UpperPlaceholder,
                Class = "h-full min-w-[56px] flex-1 bg-transparent text-xs tabular-nums text-foreground placeholder:text-muted outline-none",
                OnInput = e =>
                {
                    string raw = e.Value ?? "";
                    _rawSecondary.Value = raw;
                    double? parsed = TryParseDouble(raw);
                    _lastControlledSecondary = parsed;
                    UpperValueChanged?.Invoke(parsed);
                },
            };
            secondaryInput.Attributes["data-slot"] = "arc-number-filter-upper";
            barChildren.Add(secondaryInput);
        }

        if (!string.IsNullOrEmpty(Unit))
        {
            barChildren.Add(new UIText(Unit) { Class = "shrink-0 text-[11px] font-medium text-muted select-none" });
        }

        if (hasAny && !Disabled)
        {
            var clear = new UIButton
            {
                Class = "inline-flex size-5 shrink-0 items-center justify-center rounded-pill text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ =>
                {
                    _rawPrimary.Value = "";
                    _rawSecondary.Value = "";
                    _lastControlledPrimary = null;
                    _lastControlledSecondary = null;
                    ValueChanged?.Invoke(null);
                    UpperValueChanged?.Invoke(null);
                },
                Children = [ArcParts.Glyph(ArcIcons.X, "size-3 pointer-events-none")],
            };
            clear.Attributes["type"] = "button";
            clear.Attributes["aria-label"] = "Clear number filter";
            clear.Attributes["data-slot"] = "arc-number-filter-clear";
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
            "arc-number-filter-box",
            "flex w-full flex-col gap-1",
            Class,
            Rest);
        root.Attributes["data-operator"] = op.ToString().ToLowerInvariant();
        return root;
    }

    private static double? TryParseDouble(string raw)
        => double.TryParse(raw.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && double.IsFinite(v)
            ? v
            : null;

    private static string OperatorSymbol(NumberFilterOperator op) => op switch
    {
        NumberFilterOperator.Equals => "=",
        NumberFilterOperator.NotEquals => "≠",
        NumberFilterOperator.GreaterThan => ">",
        NumberFilterOperator.GreaterThanOrEqual => "≥",
        NumberFilterOperator.LessThan => "<",
        NumberFilterOperator.LessThanOrEqual => "≤",
        NumberFilterOperator.Between => "a..b",
        _ => "=",
    };
}
