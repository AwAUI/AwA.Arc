using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Currency metadata resolved for <see cref="MoneyInput"/>.</summary>
public sealed record MoneyCurrencyInfo(string Code, string Symbol, int Digits, string Name);

/// <summary>Built-in ISO 4217 currency catalog and minor-unit helpers for <see cref="MoneyInput"/>.</summary>
public static class MoneyCurrencies
{
    private static readonly Dictionary<string, MoneyCurrencyInfo> s_map = Build(
        new("USD", "$", 2, "US Dollar"),
        new("EUR", "€", 2, "Euro"),
        new("GBP", "£", 2, "British Pound"),
        new("JPY", "¥", 0, "Japanese Yen"),
        new("CAD", "$", 2, "Canadian Dollar"),
        new("AUD", "$", 2, "Australian Dollar"),
        new("CHF", "CHF", 2, "Swiss Franc"),
        new("INR", "₹", 2, "Indian Rupee"),
        new("CNY", "¥", 2, "Chinese Yuan"),
        new("HKD", "$", 2, "Hong Kong Dollar"),
        new("SGD", "$", 2, "Singapore Dollar"),
        new("KRW", "₩", 0, "South Korean Won"),
        new("SEK", "kr", 2, "Swedish Krona"),
        new("NOK", "kr", 2, "Norwegian Krone"),
        new("MXN", "$", 2, "Mexican Peso"),
        new("BRL", "R$", 2, "Brazilian Real"),
        new("KWD", "KWD", 3, "Kuwaiti Dinar"));

    /// <summary>Default currency menu codes.</summary>
    public static IReadOnlyList<string> DefaultCodes { get; } =
        Array.AsReadOnly(new[] { "USD", "EUR", "GBP", "JPY", "CAD", "AUD", "CHF", "INR" });

    /// <summary>Looks up a currency by ISO 4217 code (case-insensitive); falls back to a 2-decimal descriptor.</summary>
    public static MoneyCurrencyInfo Lookup(string? code)
    {
        string norm = string.IsNullOrWhiteSpace(code) ? "USD" : code.Trim().ToUpperInvariant();
        return s_map.TryGetValue(norm, out var info) ? info : new MoneyCurrencyInfo(norm, norm, 2, norm);
    }

    /// <summary>Converts major units (e.g. 12.50 USD) to integer minor units (e.g. 1250 cents).</summary>
    public static long ToMinorUnits(decimal amount, string? currencyCode)
    {
        int digits = Lookup(currencyCode).Digits;
        decimal factor = Pow10(digits);
        return (long)Math.Round(amount * factor, 0, MidpointRounding.AwayFromZero);
    }

    /// <summary>Formats a monetary amount with symbol and fixed minor digits.</summary>
    public static string Format(decimal amount, string? currencyCode, CultureInfo? culture = null)
    {
        var info = Lookup(currencyCode);
        var ci = culture ?? CultureInfo.GetCultureInfo("en-US");
        string fmt = "N" + info.Digits.ToString(CultureInfo.InvariantCulture);
        return info.Symbol + amount.ToString(fmt, ci);
    }

    private static decimal Pow10(int digits)
    {
        decimal result = 1m;
        for (int i = 0; i < digits; i++) result *= 10m;
        return result;
    }

    private static Dictionary<string, MoneyCurrencyInfo> Build(params MoneyCurrencyInfo[] items)
    {
        var map = new Dictionary<string, MoneyCurrencyInfo>(items.Length, StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < items.Length; i++) map[items[i].Code] = items[i];
        return map;
    }
}

/// <summary>
/// Arc money input: formatted currency amount field with live grouping, ISO 4217 currency selector popover,
/// quick-add amount chips, min/max validation with range hint and limit shake, and arrow-key stepping (Shift ×10).
/// </summary>
public sealed partial class MoneyInput : Component
{
    private static readonly IReadOnlyList<decimal> s_defaultQuickAdd = Array.AsReadOnly(new[] { 10m, 50m, 100m });

    private readonly ControllableState<decimal?> _value = new();
    private readonly ControllableState<string> _currency = new(StringComparer.OrdinalIgnoreCase);
    private readonly State<string?> _draft = new((string?)null);
    private readonly State<bool> _currencyMenuOpen = new(false);
    private readonly State<bool> _touched = new(false);
    private readonly State<bool> _shaking = new(false);
    private readonly Ref<Element> _inputRef = new();
    private IDisposable? _shakeTimer;

    /// <summary>Controlled amount in major units (e.g. 12.50m for $12.50).</summary>
    public decimal? Value { get; set; }

    /// <summary>Initial amount when uncontrolled.</summary>
    public decimal? DefaultValue { get; set; }

    /// <summary>Callback invoked when the amount changes.</summary>
    public Action<decimal?>? ValueChanged { get; set; }

    /// <summary>Controlled ISO 4217 currency code (default "USD").</summary>
    public string? Currency { get; set; }

    /// <summary>Initial currency code when uncontrolled.</summary>
    public string DefaultCurrency { get; set; } = "USD";

    /// <summary>Callback invoked when the currency changes.</summary>
    public Action<string>? CurrencyChanged { get; set; }

    /// <summary>Currency codes offered in the selector dropdown; a single code renders as static text.</summary>
    public IReadOnlyList<string>? Currencies { get; set; }

    /// <summary>Minimum allowed amount (validated on blur).</summary>
    public decimal? Minimum { get; set; }

    /// <summary>Maximum allowed amount (exceeding triggers limit shake).</summary>
    public decimal? Maximum { get; set; }

    /// <summary>Quick-add chip amounts (default 10, 50, 100). Pass empty list to hide chips.</summary>
    public IReadOnlyList<decimal>? QuickAddAmounts { get; set; }

    /// <summary>Step amount for ArrowUp/ArrowDown keys (default 1; Shift multiplies by 10).</summary>
    public decimal Step { get; set; } = 1m;

    /// <summary>Optional field label.</summary>
    public string? Label { get; set; }

    /// <summary>Optional helper description.</summary>
    public string? Description { get; set; }

    /// <summary>Explicit error message overriding built-in min/max validation.</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>Placeholder shown when empty.</summary>
    public string Placeholder { get; set; } = "0.00";

    /// <summary>Field size preset.</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>Disables interaction.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _shakeTimer?.Dispose();
        _shakeTimer = null;
    }

    protected override Node Build()
    {
        var current = _value.Sync(Value.HasValue, Value, DefaultValue, ValueChanged);
        string currencyCode = _currency.Sync(Currency is not null, Currency ?? "USD", DefaultCurrency, CurrencyChanged);
        var info = MoneyCurrencies.Lookup(currencyCode);
        var currencies = Currencies ?? MoneyCurrencies.DefaultCodes;
        var quickAdd = QuickAddAmounts ?? s_defaultQuickAdd;
        var culture = CultureInfo.GetCultureInfo("en-US");
        bool menuOpen = !Disabled && _currencyMenuOpen.Value && currencies.Count > 1;
        bool shaking = _shaking.Value;

        string? validationError = ErrorMessage;
        if (string.IsNullOrEmpty(validationError) && _touched.Value && current.HasValue)
        {
            if (Minimum.HasValue && current.Value < Minimum.Value)
            {
                validationError = "The minimum is " + MoneyCurrencies.Format(Minimum.Value, info.Code, culture);
            }
            else if (Maximum.HasValue && current.Value > Maximum.Value)
            {
                validationError = "The maximum is " + MoneyCurrencies.Format(Maximum.Value, info.Code, culture);
            }
        }

        string displayValue = _draft.Value ?? FormatEditable(current, info.Digits, culture);
        decimal step = Step > 0m ? Step : 1m;

        var input = new UIInput
        {
            Ref = _inputRef,
            Value = displayValue,
            Placeholder = info.Digits == 0 ? "0" : Placeholder,
            InputMode = info.Digits == 0 ? "numeric" : "decimal",
            Disabled = Disabled,
            Class = "h-full w-full min-w-0 flex-1 border-0 bg-transparent text-base font-medium tabular-nums text-foreground placeholder:text-muted outline-none disabled:cursor-not-allowed",
            OnInput = e => HandleRawInput(e.Value, info),
            OnBlur = _ =>
            {
                _touched.Value = true;
                SettleDraft(info);
            },
            OnKeyDown = e =>
            {
                if (Disabled) return;
                decimal mult = e.Modifiers.HasFlag(KeyModifiers.Shift) ? 10m : 1m;
                switch (e.Key)
                {
                    case "ArrowUp":
                        e.PreventDefault();
                        StepAmount(current, step * mult, info);
                        break;
                    case "ArrowDown":
                        e.PreventDefault();
                        StepAmount(current, -step * mult, info);
                        break;
                    case "PageUp":
                        e.PreventDefault();
                        StepAmount(current, step * 10m, info);
                        break;
                    case "PageDown":
                        e.PreventDefault();
                        StepAmount(current, -step * 10m, info);
                        break;
                    case "Enter":
                        SettleDraft(info);
                        break;
                }
            },
        };
        input.Attributes["data-slot"] = "arc-money-input-control";

        Node currencySlot = BuildCurrencySlot(info, currencies, menuOpen, current);

        var frame = new FieldFrame
        {
            Size = Size,
            Invalid = !string.IsNullOrEmpty(validationError),
            Disabled = Disabled,
            Prefix = new Span(info.Symbol)
            {
                Class = "text-sm font-semibold text-secondary select-none",
            },
            Suffix = currencySlot,
            Class = shaking ? "animate-arc-limit-shake" : null,
            OnPointerDown = e =>
            {
                if (Disabled || e.DefaultPrevented) return;
                if (e.Target is not null && !string.Equals(e.Target.Tag, "button", StringComparison.OrdinalIgnoreCase))
                {
                    _inputRef.Current?.Focus();
                }
            },
            Children = [input],
        };

        var rootChildren = new NodeList { frame };

        // Quick-add chips + range readout toolbar
        string rangeText = FormatRangeHint(Minimum, Maximum, info.Code, culture);
        if (quickAdd.Count > 0 || rangeText.Length > 0)
        {
            var toolbar = new Div { Class = "flex flex-wrap items-center justify-between gap-2" };
            toolbar.Attributes["data-slot"] = "arc-money-toolbar";

            if (quickAdd.Count > 0)
            {
                var chips = new Div { Class = "flex flex-wrap items-center gap-1.5" };
                for (int i = 0; i < quickAdd.Count; i++)
                {
                    decimal delta = quickAdd[i];
                    var chipBtn = new UIButton
                    {
                        Key = delta.ToString(CultureInfo.InvariantCulture),
                        Disabled = Disabled,
                        Class = "inline-flex h-6 items-center rounded-pill border border-border bg-surface-muted px-2.5 text-xs font-medium tabular-nums text-secondary transition-colors " +
                                "hover:border-border-strong hover:text-foreground active:scale-95 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-45 cursor-pointer",
                        OnClick = _ => StepAmount(current, delta, info),
                        Children = [new UIText("+" + info.Symbol + delta.ToString("G", culture))],
                    };
                    chipBtn.Attributes["type"] = "button";
                    chipBtn.Attributes["data-slot"] = "arc-money-quick-add";
                    chips.Children.Add(chipBtn);
                }
                toolbar.Children.Add(chips);
            }

            if (rangeText.Length > 0)
            {
                var rangeNode = new UIText(rangeText)
                {
                    Class = ArcParts.Cn("text-xs tabular-nums", shaking ? "font-medium text-danger" : "text-muted"),
                };
                rangeNode.Attributes["data-slot"] = "arc-money-range";
                toolbar.Children.Add(rangeNode);
            }

            rootChildren.Add(toolbar);
        }

        var inner = ArcParts.Style(
            new Div { Children = rootChildren },
            "arc-money-input",
            "flex w-full flex-col gap-2",
            Class,
            Rest);
        inner.Attributes["data-currency"] = info.Code;
        if (current.HasValue)
        {
            inner.Attributes["data-minor-units"] = MoneyCurrencies.ToMinorUnits(current.Value, info.Code).ToString(CultureInfo.InvariantCulture);
        }

        if (string.IsNullOrEmpty(Label) && string.IsNullOrEmpty(Description) && string.IsNullOrEmpty(validationError))
        {
            return inner;
        }

        return new Field
        {
            Label = Label,
            Description = Description,
            ErrorMessage = validationError,
            Size = Size,
            Children = [inner],
        };
    }

    private Node BuildCurrencySlot(MoneyCurrencyInfo active, IReadOnlyList<string> currencies, bool menuOpen, decimal? currentValue)
    {
        if (currencies.Count <= 1)
        {
            var staticCode = new Span(active.Code)
            {
                Class = "text-xs font-semibold tracking-wide text-secondary select-none",
            };
            staticCode.Attributes["data-slot"] = "arc-money-currency-static";
            return staticCode;
        }

        var trigger = new UIButton
        {
            Disabled = Disabled,
            Class = "inline-flex h-7 items-center gap-1 rounded-[8px] border border-transparent px-2 text-xs font-semibold tracking-wide text-secondary transition-colors " +
                    "hover:bg-surface-muted hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
            OnClick = e =>
            {
                e.StopPropagation();
                if (!Disabled) _currencyMenuOpen.Value = !menuOpen;
            },
            Children =
            [
                new UIText(active.Code),
                ArcParts.Glyph(ArcIcons.ChevronDown, ArcParts.Cn("size-3.5 text-muted arc-chevron pointer-events-none", menuOpen ? "rotate-180" : null)),
            ],
        };
        trigger.Attributes["type"] = "button";
        trigger.Attributes["data-slot"] = "arc-money-currency-trigger";
        trigger.Attributes["aria-expanded"] = menuOpen ? "true" : "false";

        var list = new Div { Class = "flex max-h-56 min-w-[180px] flex-col gap-0.5 overflow-y-auto p-1" };
        if (menuOpen)
        {
            for (int i = 0; i < currencies.Count; i++)
            {
                var entry = MoneyCurrencies.Lookup(currencies[i]);
                bool isCurrent = string.Equals(entry.Code, active.Code, StringComparison.OrdinalIgnoreCase);
                string nextCode = entry.Code;

                var itemBtn = new UIButton
                {
                    Key = entry.Code,
                    Class = ArcParts.Cn(
                        "flex w-full items-center justify-between gap-2 rounded-[10px] px-2.5 py-1.5 text-left text-xs transition-colors outline-none cursor-pointer",
                        isCurrent ? "bg-accent-subtle font-semibold text-accent" : "text-foreground hover:bg-surface-muted"),
                    OnClick = _ =>
                    {
                        _currency.Set(nextCode);
                        _currencyMenuOpen.Value = false;
                        _draft.Value = null;
                        if (currentValue.HasValue)
                        {
                            decimal rounded = Math.Round(currentValue.Value, entry.Digits, MidpointRounding.AwayFromZero);
                            if (rounded != currentValue.Value)
                            {
                                _value.Set(rounded);
                            }
                        }
                    },
                    Children =
                    [
                        new Div
                        {
                            Class = "flex min-w-0 items-center gap-2",
                            Children =
                            [
                                new Span(entry.Code) { Class = "font-semibold tabular-nums" },
                                new UIText(entry.Name) { Class = "truncate text-secondary" },
                            ],
                        },
                        new Span(entry.Symbol) { Class = "shrink-0 text-muted" },
                    ],
                };
                itemBtn.Attributes["type"] = "button";
                itemBtn.Attributes["data-slot"] = "arc-money-currency-option";
                list.Children.Add(itemBtn);
            }
        }

        return new PopoverPrimitive.Root
        {
            Open = menuOpen,
            OnOpenChange = next => _currencyMenuOpen.Value = next,
            Children =
            [
                new PopoverPrimitive.Anchor { Children = [trigger] },
                new PopoverPrimitive.Portal
                {
                    Children =
                    [
                        new PopoverPrimitive.Content
                        {
                            Side = Side.Bottom,
                            Align = PopperAlign.End,
                            SideOffset = 6,
                            Class = "z-50 animate-arc-menu-in rounded-[16px] border border-border bg-surface-raised shadow-floating outline-none",
                            Children = [list],
                        },
                    ],
                },
            ],
        };
    }

    private void HandleRawInput(string raw, MoneyCurrencyInfo info)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            _draft.Value = "";
            _value.Set(null);
            return;
        }

        if (TryParseMoney(raw, info.Digits, out decimal parsed))
        {
            if (Maximum.HasValue && parsed > Maximum.Value)
            {
                TriggerLimitShake();
                return;
            }
            _draft.Value = raw;
            _value.Set(parsed);
        }
        else
        {
            _draft.Value = raw;
        }
    }

    private void SettleDraft(MoneyCurrencyInfo info)
    {
        string? raw = _draft.Peek();
        _draft.Value = null;
        if (raw is null) return;
        if (string.IsNullOrWhiteSpace(raw))
        {
            _value.Set(null);
            return;
        }
        if (TryParseMoney(raw, info.Digits, out decimal parsed))
        {
            if (Maximum.HasValue && parsed > Maximum.Value)
            {
                parsed = Maximum.Value;
                TriggerLimitShake();
            }
            _value.Set(parsed);
        }
    }

    private void StepAmount(decimal? current, decimal delta, MoneyCurrencyInfo info)
    {
        decimal baseVal = current ?? 0m;
        decimal next = Math.Round(baseVal + delta, info.Digits, MidpointRounding.AwayFromZero);
        if (next < 0m && (!Minimum.HasValue || Minimum.Value >= 0m))
        {
            next = Minimum ?? 0m;
        }
        if (Maximum.HasValue && next > Maximum.Value)
        {
            next = Maximum.Value;
            TriggerLimitShake();
        }
        if (Minimum.HasValue && next < Minimum.Value)
        {
            next = Minimum.Value;
            TriggerLimitShake();
        }
        _draft.Value = null;
        _value.Set(next);
    }

    private void TriggerLimitShake()
    {
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full) return;
        _shakeTimer?.Dispose();
        _shaking.Value = true;
        if (Root?.Clock is { } clock)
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

    private static string FormatEditable(decimal? value, int digits, CultureInfo culture)
    {
        if (!value.HasValue) return "";
        return value.Value.ToString("N" + digits.ToString(CultureInfo.InvariantCulture), culture);
    }

    private static string FormatRangeHint(decimal? min, decimal? max, string code, CultureInfo culture)
    {
        if (min.HasValue && max.HasValue)
        {
            return MoneyCurrencies.Format(min.Value, code, culture) + " to " + MoneyCurrencies.Format(max.Value, code, culture);
        }
        if (max.HasValue)
        {
            return "Up to " + MoneyCurrencies.Format(max.Value, code, culture);
        }
        if (min.HasValue)
        {
            return "At least " + MoneyCurrencies.Format(min.Value, code, culture);
        }
        return "";
    }

    internal static bool TryParseMoney(string raw, int digits, out decimal result)
    {
        var sb = new StringBuilder(raw.Length);
        int dotCount = 0;
        int commaCount = 0;
        for (int i = 0; i < raw.Length; i++)
        {
            char c = raw[i];
            if (char.IsDigit(c) || (c == '-' && sb.Length == 0))
            {
                sb.Append(c);
            }
            else if (c == '.')
            {
                dotCount++;
                sb.Append(c);
            }
            else if (c == ',')
            {
                commaCount++;
                sb.Append(c);
            }
        }

        string cleaned = sb.ToString();
        if (cleaned.Length == 0 || cleaned == "-")
        {
            result = 0m;
            return false;
        }

        // Normalize European "1.234,56" vs US "1,234.56"
        if (commaCount == 1 && dotCount == 0 && cleaned.Length - cleaned.IndexOf(',') - 1 <= digits)
        {
            cleaned = cleaned.Replace(',', '.');
        }
        else if (commaCount >= 1 && dotCount >= 1 && cleaned.LastIndexOf(',') > cleaned.LastIndexOf('.'))
        {
            cleaned = cleaned.Replace(".", "").Replace(',', '.');
        }
        else
        {
            cleaned = cleaned.Replace(",", "");
        }

        if (decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal parsed))
        {
            result = Math.Round(parsed, digits, MidpointRounding.AwayFromZero);
            return true;
        }
        result = 0m;
        return false;
    }
}
