using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;

namespace AwA.Arc;

/// <summary>Arc numeric input with minus/plus stepper buttons, min/max clamping, and arrow-key stepping.</summary>
public sealed partial class NumberField : Component
{
    private static readonly Cva<ControlSize> SizeVariants = new(
        "inline-flex w-full min-w-0 items-center rounded-control border border-border bg-surface shadow-resting " +
        "transition-[border-color,box-shadow] hover:border-border-strong " +
        "focus-within:border-border-strong focus-within:ring-2 focus-within:ring-focus-ring",
        new Dictionary<ControlSize, string>
        {
            [ControlSize.Small] = "h-[var(--arc-control-sm)] px-1 text-[13px]",
            [ControlSize.Medium] = "h-[var(--arc-control-md)] px-1.5 text-sm",
            [ControlSize.Large] = "h-[var(--arc-control-lg)] px-2 text-[15px]",
        });

    private readonly ControllableState<double> _value = new();
    private readonly State<string?> _draft = new((string?)null);
    private readonly State<int> _shakeCount = new(0);
    private readonly State<bool> _shaking = new(false);
    private IDisposable? _shakeTimer;

    public double? Value { get; set; }
    public double DefaultValue { get; set; }
    public Action<double>? ValueChanged { get; set; }
    public double? Min { get; set; }
    public double? Max { get; set; }
    public double Step { get; set; } = 1;
    public string? Format { get; set; }
    public ControlSize Size { get; set; } = ControlSize.Medium;
    /// <summary>When false, hides the +/- stepper buttons for compact numeric inputs (e.g. IP octets or ports) while keeping keyboard stepping and clamping.</summary>
    public bool ShowSteppers { get; set; } = true;
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _shakeTimer?.Dispose();
        _shakeTimer = null;
    }

    protected override Node Build()
    {
        double clampedDefault = Clamp(DefaultValue);
        double current = Clamp(_value.Sync(Value, clampedDefault, ValueChanged));
        double step = Step > 0 && double.IsFinite(Step) ? Step : 1;
        bool shaking = _shaking.Value;
        int shakeCount = _shakeCount.Value;

        bool canDecrement = !Disabled && (!Min.HasValue || current > Min.Value);
        bool canIncrement = !Disabled && (!Max.HasValue || current < Max.Value);

        string btnSize = Size switch
        {
            ControlSize.Small => "size-6",
            ControlSize.Large => "size-9",
            _ => "size-8",
        };
        string iconSize = Size == ControlSize.Small ? "size-3.5" : "size-4";
        string inputPadding = Size switch
        {
            ControlSize.Small => "px-1",
            ControlSize.Large => "px-2",
            _ => "px-1.5",
        };

        var decBtn = new UIButton
        {
            Disabled = !canDecrement,
            Class = ArcParts.Cn(
                "inline-flex shrink-0 items-center justify-center rounded-[12px] text-secondary transition-colors outline-none " +
                "hover:bg-surface-muted hover:text-foreground active:scale-95 " +
                "focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-35 cursor-pointer",
                btnSize),
            OnClick = _ => StepBy(current, -step),
            Children = [ArcParts.Glyph(ArcIcons.Minus, iconSize + " pointer-events-none")],
        };
        decBtn.Attributes["type"] = "button";
        decBtn.Attributes["aria-label"] = "Decrease value";
        decBtn.Attributes["data-slot"] = "arc-number-decrement";

        var incBtn = new UIButton
        {
            Disabled = !canIncrement,
            Class = ArcParts.Cn(
                "inline-flex shrink-0 items-center justify-center rounded-[12px] text-secondary transition-colors outline-none " +
                "hover:bg-surface-muted hover:text-foreground active:scale-95 " +
                "focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-35 cursor-pointer",
                btnSize),
            OnClick = _ => StepBy(current, step),
            Children = [ArcParts.Glyph(ArcIcons.Plus, iconSize + " pointer-events-none")],
        };
        incBtn.Attributes["type"] = "button";
        incBtn.Attributes["aria-label"] = "Increase value";
        incBtn.Attributes["data-slot"] = "arc-number-increment";

        string display = _draft.Value ?? FormatValue(current);

        var input = new UIInput
        {
            Value = display,
            InputMode = "decimal",
            Disabled = Disabled,
            Class = ArcParts.Cn(
                "h-full w-full min-w-0 flex-1 border-0 bg-transparent py-0 text-center font-medium tabular-nums text-foreground outline-none disabled:cursor-not-allowed",
                inputPadding),
            OnInput = e =>
            {
                _draft.Value = e.Value;
                if (TryParse(e.Value, out double parsed))
                {
                    double clamped = Clamp(parsed);
                    if (clamped == parsed)
                    {
                        _value.Set(clamped);
                    }
                }
            },
            OnBlur = _ => CommitDraft(),
            OnSubmit = _ => CommitDraft(),
            OnKeyDown = e =>
            {
                if (Disabled) return;
                switch (e.Key)
                {
                    case "ArrowUp":
                        e.PreventDefault();
                        StepBy(current, step);
                        break;
                    case "ArrowDown":
                        e.PreventDefault();
                        StepBy(current, -step);
                        break;
                    case "PageUp":
                        e.PreventDefault();
                        StepBy(current, step * 10);
                        break;
                    case "PageDown":
                        e.PreventDefault();
                        StepBy(current, -step * 10);
                        break;
                    case "Home" when Min.HasValue:
                        e.PreventDefault();
                        CommitValue(Min.Value);
                        break;
                    case "End" when Max.HasValue:
                        e.PreventDefault();
                        CommitValue(Max.Value);
                        break;
                    case "Enter":
                        CommitDraft();
                        break;
                }
            },
        };
        input.Attributes["data-slot"] = "arc-number-input";
        input.Attributes["aria-valuenow"] = current.ToString("R", CultureInfo.InvariantCulture);
        if (Min.HasValue) input.Attributes["aria-valuemin"] = Min.Value.ToString("R", CultureInfo.InvariantCulture);
        if (Max.HasValue) input.Attributes["aria-valuemax"] = Max.Value.ToString("R", CultureInfo.InvariantCulture);

        var decWrap = new Span
        {
            Class = "inline-flex shrink-0",
            OnClick = _ =>
            {
                if (!Disabled && !canDecrement)
                {
                    TriggerLimitShake();
                }
            },
            Children = [decBtn],
        };

        var incWrap = new Span
        {
            Class = "inline-flex shrink-0",
            OnClick = _ =>
            {
                if (!Disabled && !canIncrement)
                {
                    TriggerLimitShake();
                }
            },
            Children = [incBtn],
        };

        NodeList children = ShowSteppers
            ? [decWrap, input, incWrap]
            : [input];

        var root = ArcParts.Style(
            new Div { Children = children },
            "arc-number-field",
            SizeVariants.Of(
                Size,
                ArcParts.Cn(
                    Disabled ? "pointer-events-none opacity-50" : null,
                    shaking ? "animate-arc-limit-shake" : null)),
            Class,
            Rest);
        if (!ShowSteppers) root.Attributes["data-steppers"] = "false";
        if (Disabled) root.Attributes["data-disabled"] = "true";
        if (shaking)
        {
            root.Attributes["data-shaking"] = "true";
            root.Attributes["data-shake-count"] = shakeCount.ToString(CultureInfo.InvariantCulture);
        }
        return root;
    }

    private void TriggerLimitShake()
    {
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            return;
        }

        _shakeTimer?.Dispose();
        _shakeTimer = null;
        _shakeCount.Update(c => c + 1);
        _shaking.Value = true;

        var clock = Root?.Clock;
        if (clock is not null)
        {
            _shakeTimer = clock.Schedule(TimeSpan.FromMilliseconds(340), () =>
            {
                _shakeTimer = null;
                if (IsMounted) _shaking.Value = false;
            });
        }
        else
        {
            _shaking.Value = false;
        }
    }

    private void StepBy(double current, double delta)
    {
        if ((delta < 0 && Min.HasValue && current <= Min.Value) ||
            (delta > 0 && Max.HasValue && current >= Max.Value))
        {
            TriggerLimitShake();
            return;
        }

        double next = RoundToStep(current + delta);
        CommitValue(next);
    }

    private void CommitDraft()
    {
        string? raw = _draft.Peek();
        _draft.Value = null;
        if (raw is null) return;
        if (TryParse(raw, out double parsed))
        {
            CommitValue(parsed);
        }
    }

    private void CommitValue(double value)
    {
        _draft.Value = null;
        _value.Set(Clamp(value));
    }

    private double Clamp(double value)
    {
        if (double.IsNaN(value)) return Min ?? 0;
        if (Min.HasValue && value < Min.Value) value = Min.Value;
        if (Max.HasValue && value > Max.Value) value = Max.Value;
        return value;
    }

    private double RoundToStep(double value)
    {
        double step = Step > 0 && double.IsFinite(Step) ? Step : 1;
        int decimals = DecimalPlaces(step);
        return decimals <= 12 ? Math.Round(value, decimals, MidpointRounding.AwayFromZero) : value;
    }

    private string FormatValue(double value)
        => string.IsNullOrEmpty(Format)
            ? value.ToString("G", CultureInfo.InvariantCulture)
            : value.ToString(Format, CultureInfo.InvariantCulture);

    private static bool TryParse(string text, out double result)
        => double.TryParse(text.Trim(), NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out result)
            && double.IsFinite(result);

    private static int DecimalPlaces(double value)
    {
        string text = value.ToString("R", CultureInfo.InvariantCulture);
        int expIndex = text.IndexOf('E', StringComparison.OrdinalIgnoreCase);
        int end = expIndex < 0 ? text.Length : expIndex;
        int dot = text.IndexOf('.', StringComparison.Ordinal);
        int places = dot < 0 ? 0 : end - dot - 1;
        if (expIndex >= 0 && int.TryParse(text.AsSpan(expIndex + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int exp))
        {
            places -= exp;
        }
        return Math.Max(0, places);
    }
}
