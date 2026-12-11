using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="MoneyInput"/>, registered via
/// <see cref="ComponentDemoRegistry.RegisterComponent"/> to take precedence over <c>DemosTrack1</c>.
/// Demonstrates the full ISO 4217 multi-precision catalog (0-decimal JPY/KRW, 2-decimal USD/EUR/GBP/CNY,
/// 3-decimal KWD/BHD), caret-preserving live grouping, searchable keyboard-navigable currency picker,
/// quick-add chips, arrow-key stepping (Shift ×10), imperative spring refusal kick, and Light/Dark OKLCH theming.
/// </summary>
public static partial class MoneyInputDemo
{
    private static readonly IReadOnlyList<PlaygroundChoice> s_currencyChoices =
    [
        new("USD", "USD ($ · 2 dec)"),
        new("EUR", "EUR (€ · 2 dec)"),
        new("GBP", "GBP (£ · 2 dec)"),
        new("JPY", "JPY (¥ · 0 dec)"),
        new("KWD", "KWD (3 dec)"),
        new("CHF", "CHF (2 dec)"),
        new("INR", "INR (₹ · 2 dec)"),
        new("CNY", "CNY (¥ · 2 dec)"),
    ];

    private static readonly IReadOnlyList<PlaygroundChoice> s_sizeChoices =
    [
        new("Small", "Small"),
        new("Medium", "Medium"),
        new("Large", "Large"),
    ];

    private static readonly IReadOnlyList<PlaygroundChoice> s_motionChoices =
    [
        new("Full", "Full"),
        new("Reduced", "Reduced"),
        new("Off", "Off"),
    ];

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("money-input", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "MoneyInput",
            [
                new PlaygroundKnob("Currency", PlaygroundKnobKind.Choice, "USD", Group: "Format", Choices: s_currencyChoices),
                new PlaygroundKnob("Size", PlaygroundKnobKind.Choice, "Medium", Group: "Appearance", Choices: s_sizeChoices),
                new PlaygroundKnob("ShowQuickAdd", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
                new PlaygroundKnob("EnforceLimits", PlaygroundKnobKind.Switch, true, Group: "Validation"),
                new PlaygroundKnob("SearchableMenu", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
                new PlaygroundKnob("ReadOnly", PlaygroundKnobKind.Switch, false, Group: "State"),
                new PlaygroundKnob("Disabled", PlaygroundKnobKind.Switch, false, Group: "State"),
                new PlaygroundKnob("Motion", PlaygroundKnobKind.Choice, "Full", Group: "Motion", Choices: s_motionChoices),
            ],
            (IReadOnlyDictionary<string, object> values, ToastStore toasts) => new MoneyInputPlaygroundHost
            {
                Currency = GetString(values, "Currency", "USD"),
                Size = ParseSize(GetString(values, "Size", "Medium")),
                ShowQuickAdd = GetBool(values, "ShowQuickAdd", true),
                EnforceLimits = GetBool(values, "EnforceLimits", true),
                SearchableMenu = GetBool(values, "SearchableMenu", true),
                ReadOnly = GetBool(values, "ReadOnly", false),
                Disabled = GetBool(values, "Disabled", false),
                Motion = ParseMotion(GetString(values, "Motion", "Full")),
                Toasts = toasts,
            },
            (IReadOnlyDictionary<string, object> values) =>
            {
                string currency = GetString(values, "Currency", "USD");
                string size = GetString(values, "Size", "Medium");
                bool limits = GetBool(values, "EnforceLimits", true);
                bool searchable = GetBool(values, "SearchableMenu", true);
                bool readOnly = GetBool(values, "ReadOnly", false);
                bool disabled = GetBool(values, "Disabled", false);
                string limitsAttrs = limits ? "\n            Minimum=\"5\" Maximum=\"2500\"" : "";
                string sizeAttr = size != "Medium" ? $"\n            Size=\"ControlSize.{size}\"" : "";
                string searchAttr = !searchable ? "\n            SearchableCurrencyMenu=\"false\"" : "";
                string stateAttrs = (readOnly ? "\n            ReadOnly=\"true\"" : "") + (disabled ? "\n            Disabled=\"true\"" : "");
                return $"""
                    @using AwA.Arc

                    <MoneyInput Label="Transfer amount"
                                DefaultValue="250.00m"
                                DefaultCurrency="{currency}"{limitsAttrs}{sizeAttr}{searchAttr}{stateAttrs} />
                    """;
            },
            (IReadOnlyDictionary<string, object> values) =>
            {
                string currency = GetString(values, "Currency", "USD");
                string size = GetString(values, "Size", "Medium");
                bool showQuickAdd = GetBool(values, "ShowQuickAdd", true);
                bool limits = GetBool(values, "EnforceLimits", true);
                bool searchable = GetBool(values, "SearchableMenu", true);
                bool readOnly = GetBool(values, "ReadOnly", false);
                bool disabled = GetBool(values, "Disabled", false);
                string motion = GetString(values, "Motion", "Full");

                var lines = new List<string>
                {
                    "new MoneyInput",
                    "{",
                    "    Label = \"Transfer amount\",",
                    "    DefaultValue = 250.00m,",
                    $"    DefaultCurrency = \"{currency}\",",
                };
                if (limits)
                {
                    lines.Add("    Minimum = 5m,");
                    lines.Add("    Maximum = 2500m,");
                }
                if (!showQuickAdd) lines.Add("    QuickAddAmounts = [],");
                if (!searchable) lines.Add("    SearchableCurrencyMenu = false,");
                if (size != "Medium") lines.Add($"    Size = ControlSize.{size},");
                if (readOnly) lines.Add("    ReadOnly = true,");
                if (disabled) lines.Add("    Disabled = true,");
                if (motion != "Full") lines.Add($"    MotionLevel = ArcMotionLevel.{motion},");
                lines.Add("};");
                return string.Join("\n", lines);
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Playground",
                    "ISO 4217 currency input with caret-preserving live grouping, searchable currency menu, animated symbol swap, quick-add chips, range limits with imperative refusal kick, and arrow-key stepping (Shift ×10).",
                    _ => new MoneyInputPlaygroundHost(),
                    """
                    new MoneyInput
                    {
                        Label = "Transfer amount",
                        DefaultValue = 250.00m,
                        DefaultCurrency = "USD",
                        Minimum = 5m,
                        Maximum = 2500m,
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Multi-precision ISO 4217 (0, 2 & 3 decimals)",
                    "Automatically adapts minor-unit precision: 0-decimal JPY/KRW, 2-decimal EUR (single-currency locked), and 3-decimal KWD/BHD.",
                    _ => new Div
                    {
                        Class = "grid w-full max-w-[640px] grid-cols-1 sm:grid-cols-3 gap-4",
                        Children =
                        [
                            new MoneyInput
                            {
                                Label = "Tokyo stipend (JPY)",
                                DefaultValue = 15000m,
                                DefaultCurrency = "JPY",
                                Currencies = ["JPY", "KRW", "USD"],
                                QuickAddAmounts = [1000m, 5000m],
                            },
                            new MoneyInput
                            {
                                Label = "Invoice (EUR locked)",
                                DefaultValue = 420.50m,
                                DefaultCurrency = "EUR",
                                Currencies = ["EUR"],
                                QuickAddAmounts = [50m, 100m],
                            },
                            new MoneyInput
                            {
                                Label = "Kuwaiti Dinar (3 dec)",
                                DefaultValue = 12.345m,
                                DefaultCurrency = "KWD",
                                Currencies = ["KWD", "BHD", "USD"],
                                QuickAddAmounts = [1m, 5m],
                            },
                        ],
                    },
                    """
                    new MoneyInput { Label = "Tokyo stipend", DefaultCurrency = "JPY", DefaultValue = 15000m };
                    new MoneyInput { Label = "Invoice", DefaultCurrency = "EUR", Currencies = ["EUR"], DefaultValue = 420.50m };
                    new MoneyInput { Label = "Kuwaiti Dinar", DefaultCurrency = "KWD", DefaultValue = 12.345m };
                    """),
                new ComponentDemoSection(
                    "Locale suffix, error & disabled states",
                    "Supports culture-aware suffix symbols (e.g. de-DE), explicit ErrorMessage overrides, descriptions, and disabled escrow fields.",
                    _ => new Div
                    {
                        Class = "grid w-full max-w-[640px] grid-cols-1 sm:grid-cols-2 gap-4",
                        Children =
                        [
                            new MoneyInput
                            {
                                Label = "Payout request",
                                DefaultValue = 5000m,
                                DefaultCurrency = "USD",
                                QuickAddAmounts = [],
                                ErrorMessage = "Exceeds available balance ($3,420.00).",
                            },
                            new MoneyInput
                            {
                                Label = "Reserved escrow (de-DE)",
                                DefaultValue = 1200.50m,
                                DefaultCurrency = "EUR",
                                Culture = global::AwA.Arc.ArcCulture.Get("de-DE"),
                                QuickAddAmounts = [],
                                Description = "Released automatically on milestone sign-off.",
                                Disabled = true,
                            },
                        ],
                    },
                    """
                    new MoneyInput { Label = "Payout request", DefaultValue = 5000m, ErrorMessage = "Exceeds available balance ($3,420.00)." };
                    new MoneyInput { Label = "Reserved escrow", DefaultCurrency = "EUR", Culture = global::AwA.Arc.ArcCulture.Get("de-DE"), Disabled = true };
                    """),
            ],
            [
                new("Value / DefaultValue", "decimal?", "null", "Controlled or initial amount in major units (e.g. 12.50m)."),
                new("Currency / DefaultCurrency", "string?", "\"USD\"", "Controlled or initial ISO 4217 currency code."),
                new("Currencies", "IReadOnlyList<string>?", "DefaultCodes", "Allowed currency codes; single code renders as static text."),
                new("SearchableCurrencyMenu", "bool", "true", "Enables live search filtering inside the currency picker popover."),
                new("QuickAddAmounts", "IReadOnlyList<decimal>?", "[10, 50, 100]", "Quick-add chip increments; pass empty list to hide."),
                new("Minimum / Maximum", "decimal?", "null", "Min/max bounds with range hint, blur validation, and imperative refusal kick."),
                new("Step", "decimal", "1m", "ArrowUp/ArrowDown increment (Shift multiplies by 10)."),
                new("Culture", "CultureInfo?", "en-US", "Formatting culture controlling group/decimal separators and symbol placement."),
                new("OnValueChanged", "Action<MoneyInputValueChange>?", "null", "Rich change callback with minor units, formatted string, and change source."),
                new("OnCurrencyChanged", "Action<MoneyInputCurrencyChange>?", "null", "Rich currency change callback with old/new code and source."),
                new("MotionLevel", "ArcMotionLevel?", "null", "Optional motion override (Full, Reduced, Off)."),
            ]);
    }

    private sealed partial class MoneyInputPlaygroundHost : Component
    {
        private readonly State<decimal?> _amount = new((decimal?)250.00m);
        private readonly State<string> _currency = new("USD");
        private string _lastPropCurrency = "USD";

        public string Currency { get; set; } = "USD";
        public ControlSize Size { get; set; } = ControlSize.Medium;
        public bool ShowQuickAdd { get; set; } = true;
        public bool EnforceLimits { get; set; } = true;
        public bool SearchableMenu { get; set; } = true;
        public bool ReadOnly { get; set; }
        public bool Disabled { get; set; }
        public ArcMotionLevel Motion { get; set; } = ArcMotionLevel.Full;
        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            string activeCurrency = _currency.Value;
            if (!string.Equals(_lastPropCurrency, Currency, StringComparison.OrdinalIgnoreCase))
            {
                _lastPropCurrency = Currency;
                activeCurrency = Currency;
            }

            decimal? current = _amount.Value;
            var info = MoneyCurrencies.Resolve(activeCurrency);
            long? minor = current.HasValue ? MoneyCurrencies.ToMinorUnits(current.Value, activeCurrency) : null;

            return new Div
            {
                Class = "flex w-full max-w-[440px] flex-col gap-3",
                Children =
                [
                    new MoneyInput
                    {
                        Label = "Transfer amount",
                        Value = current,
                        Currency = activeCurrency,
                        Currencies = ["USD", "EUR", "GBP", "JPY", "KWD", "CHF", "INR", "CNY", "CAD", "AUD"],
                        Minimum = EnforceLimits ? 5m : null,
                        Maximum = EnforceLimits ? 2500m : null,
                        QuickAddAmounts = ShowQuickAdd ? [10m, 50m, 100m] : [],
                        SearchableCurrencyMenu = SearchableMenu,
                        Size = Size,
                        ReadOnly = ReadOnly,
                        Disabled = Disabled,
                        MotionLevel = Motion,
                        ValueChanged = v => _amount.Value = v,
                        CurrencyChanged = c =>
                        {
                            _currency.Value = c;
                            Toasts?.Show($"Currency switched to {c}");
                        },
                    },
                    new Div
                    {
                        Class = "flex items-center justify-between rounded-[12px] border border-border bg-surface-muted px-3 py-2 text-xs text-secondary tabular-nums",
                        Children =
                        [
                            new UIText(current.HasValue ? $"Formatted: {info.Format(current.Value)}" : "Formatted: (empty)"),
                            new UIText(minor.HasValue ? $"Minor units: {minor.Value.ToString(CultureInfo.InvariantCulture)}" : "Minor units: —"),
                        ],
                    },
                ],
            };
        }
    }

    private static string GetString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is not null ? Convert.ToString(raw, CultureInfo.InvariantCulture) ?? fallback : fallback;

    private static bool GetBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private static ControlSize ParseSize(string s) => s switch
    {
        "Small" => ControlSize.Small,
        "Large" => ControlSize.Large,
        _ => ControlSize.Medium,
    };

    private static ArcMotionLevel ParseMotion(string s) => s switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
