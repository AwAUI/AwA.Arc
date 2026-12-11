using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="PhoneInput"/>:
/// interactive playground with live E.164/status inspector, international paste auto-detection
/// (+44 trunk-zero stripping, +1 Canada area codes, +86, 0081), preferred/regional country pools,
/// and built-in validation / error / read-only / disabled states.
/// </summary>
public static partial class PhoneInputDemo
{
    private static readonly PlaygroundChoice[] s_countryChoices =
    [
        new("US", "US (+1)"),
        new("GB", "GB (+44)"),
        new("CN", "CN (+86)"),
        new("JP", "JP (+81)"),
        new("DE", "DE (+49)"),
        new("FR", "FR (+33)"),
        new("CA", "CA (+1)"),
        new("SG", "SG (+65)"),
    ];
    private static readonly PlaygroundChoice[] s_sizeChoices =
    [
        new("Small", "Small"),
        new("Medium", "Medium"),
        new("Large", "Large"),
    ];

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("phone-input", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "PhoneInput",
            [
                new PlaygroundKnob("Country", PlaygroundKnobKind.Choice, "US", Group: "Format", Choices: s_countryChoices),
                new PlaygroundKnob("Size", PlaygroundKnobKind.Choice, "Medium", Group: "Appearance", Choices: s_sizeChoices),
                new PlaygroundKnob("IsValidationEnabled", PlaygroundKnobKind.Switch, true, Group: "Validation"),
                new PlaygroundKnob("ShowFormatGuide", PlaygroundKnobKind.Switch, true, Group: "Format"),
                new PlaygroundKnob("ShowClearButton", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
                new PlaygroundKnob("ReadOnly", PlaygroundKnobKind.Switch, false, Group: "State"),
                new PlaygroundKnob("Disabled", PlaygroundKnobKind.Switch, false, Group: "State"),
            ],
            (values, _) => new PlaygroundPreview
            {
                Country = GetString(values, "Country", "US"),
                Size = ParseSize(GetString(values, "Size", "Medium")),
                IsValidationEnabled = GetBool(values, "IsValidationEnabled", true),
                ShowFormatGuide = GetBool(values, "ShowFormatGuide", true),
                ShowClearButton = GetBool(values, "ShowClearButton", true),
                ReadOnly = GetBool(values, "ReadOnly", false),
                Disabled = GetBool(values, "Disabled", false),
            },
            values =>
            {
                string country = GetString(values, "Country", "US");
                string size = GetString(values, "Size", "Medium");
                var lines = new List<string>
                {
                    "@using AwA.Arc",
                    "",
                    "<PhoneInput",
                    "    Label=\"Phone number\"",
                    $"    DefaultCountry=\"{country}\"",
                };
                if (size != "Medium") lines.Add($"    Size=\"ControlSize.{size}\"");
                if (!GetBool(values, "IsValidationEnabled", true)) lines.Add("    IsValidationEnabled=\"false\"");
                if (!GetBool(values, "ShowFormatGuide", true)) lines.Add("    ShowFormatGuide=\"false\"");
                if (!GetBool(values, "ShowClearButton", true)) lines.Add("    ShowClearButton=\"false\"");
                if (GetBool(values, "ReadOnly", false)) lines.Add("    ReadOnly=\"true\"");
                if (GetBool(values, "Disabled", false)) lines.Add("    Disabled=\"true\"");
                lines.Add("    OnValueChanged=\"info => HandlePhone(info)\" />");
                return string.Join("\n", lines);
            },
            values =>
            {
                string country = GetString(values, "Country", "US");
                string size = GetString(values, "Size", "Medium");
                var lines = new List<string>
                {
                    "new PhoneInput",
                    "{",
                    "    Label = \"Phone number\",",
                    $"    DefaultCountry = \"{country}\",",
                };
                if (size != "Medium") lines.Add($"    Size = ControlSize.{size},");
                if (!GetBool(values, "IsValidationEnabled", true)) lines.Add("    IsValidationEnabled = false,");
                if (!GetBool(values, "ShowFormatGuide", true)) lines.Add("    ShowFormatGuide = false,");
                if (!GetBool(values, "ShowClearButton", true)) lines.Add("    ShowClearButton = false,");
                if (GetBool(values, "ReadOnly", false)) lines.Add("    ReadOnly = true,");
                if (GetBool(values, "Disabled", false)) lines.Add("    Disabled = true,");
                lines.Add("    OnValueChanged = info => HandlePhone(info),");
                lines.Add("};");
                return string.Join("\n", lines);
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive playground",
                    "210+ country catalog with precomputed search index, virtualized picker listbox, live faint typing guide, as-you-type national formatting, and E.164 normalization. Type \"+\" in the number field to jump straight into calling-code search.",
                    _ => new PlaygroundPreview(),
                    """
                    new PhoneInput
                    {
                        Label = "Phone number",
                        DefaultCountry = "US",
                        DefaultValue = "+14155550132",
                        OnValueChanged = info => HandlePhone(info),
                    };
                    """,
                    IsHero: true,
                    Playground: playground,
                    AwauiCode: """
                    @using AwA.Arc

                    <PhoneInput
                        Label="Phone number"
                        DefaultCountry="US"
                        DefaultValue="+14155550132"
                        OnValueChanged="info => HandlePhone(info)" />
                    """),
                new ComponentDemoSection(
                    "International auto-detection & paste",
                    "Pasting numbers with \"+\" or \"00\" automatically selects the matching country (longest calling code wins, +1 disambiguates Canada by area code, and trunk zeros like \"+44 (0)7911...\" are stripped cleanly).",
                    _ => new PasteDetectionDemo(),
                    """
                    var parsed = PhoneNumbers.Parse("+1 416 555 0148");
                    // parsed.Value.Country.Iso == "CA"
                    // parsed.Value.National == "4165550148"
                    """,
                    AwauiCode: """
                    <PhoneInput
                        Label="International number"
                        DefaultCountry="US"
                        Value="@e164"
                        Country="@country" />
                    """),
                new ComponentDemoSection(
                    "Preferred countries & regional pools",
                    "Pin frequent regions at the top under Suggested via PreferredCountries, or restrict the picker to a focused regional subset via Countries.",
                    _ => new Div
                    {
                        Class = "grid w-full max-w-[640px] grid-cols-1 sm:grid-cols-2 gap-4",
                        Children =
                        [
                            new PhoneInput
                            {
                                Label = "London office",
                                DefaultCountry = "GB",
                                DefaultValue = "+447400123456",
                                PreferredCountries = ["GB", "US", "DE", "FR"],
                            },
                            new PhoneInput
                            {
                                Label = "APAC support desk",
                                DefaultCountry = "JP",
                                DefaultValue = "+819012345678",
                                Countries = ["JP", "SG", "CN", "KR", "AU", "NZ", "HK", "TW"],
                                PreferredCountries = ["JP", "SG", "CN"],
                            },
                        ],
                    },
                    """
                    new PhoneInput
                    {
                        Label = "APAC support desk",
                        DefaultCountry = "JP",
                        Countries = ["JP", "SG", "CN", "KR", "AU", "NZ"],
                        PreferredCountries = ["JP", "SG", "CN"],
                    };
                    """),
                new ComponentDemoSection(
                    "Validation, error, read-only & disabled states",
                    "Built-in length validation reports country-specific digit counts after blur, explicit ErrorMessage overrides it, and ReadOnly / Disabled preserve verified numbers.",
                    _ => new Div
                    {
                        Class = "grid w-full max-w-[640px] grid-cols-1 sm:grid-cols-2 gap-4",
                        Children =
                        [
                            new PhoneInput
                            {
                                Label = "SMS recovery",
                                DefaultCountry = "US",
                                DefaultValue = "+1415",
                                ErrorMessage = "Enter a complete 10-digit US number.",
                            },
                            new PhoneInput
                            {
                                Label = "Verified 2FA device",
                                DefaultCountry = "US",
                                DefaultValue = "+16505550188",
                                Description = "Contact security admin to change.",
                                Disabled = true,
                            },
                            new PhoneInput
                            {
                                Label = "Billing contact (read-only)",
                                DefaultCountry = "DE",
                                DefaultValue = "+4915123456789",
                                ReadOnly = true,
                            },
                            new PhoneInput
                            {
                                Label = "Required on-call number",
                                DefaultCountry = "GB",
                                IsRequired = true,
                                Description = "Blur with partial digits to see built-in length validation.",
                            },
                        ],
                    },
                    """
                    new PhoneInput
                    {
                        Label = "SMS recovery",
                        DefaultCountry = "US",
                        DefaultValue = "+1415",
                        ErrorMessage = "Enter a complete 10-digit US number.",
                    };
                    """),
            ],
            [
                new("Value / DefaultValue", "string?", "\"\"", "Controlled or initial E.164 phone number (e.g. \"+14155550132\")."),
                new("ValueChanged", "Action<string>?", "null", "Invoked whenever the normalized E.164 value changes."),
                new("OnValueChanged", "Action<PhoneInputValueChangedInfo>?", "null", "Rich change callback with OldValue, NewValue, Country, Formatted, Status, and IsValid."),
                new("Country / DefaultCountry", "string?", "\"US\"", "Controlled or initial ISO 3166-1 alpha-2 country code."),
                new("CountryChanged", "Action<string>?", "null", "Invoked when the selected country changes via picker or auto-detection."),
                new("Countries", "IReadOnlyList<string>?", "null (all 210+)", "Optional ISO allow-list limiting the countries shown in the picker."),
                new("PreferredCountries", "IReadOnlyList<string>?", "[\"US\",\"CA\",\"GB\"]", "Pinned at the top under Suggested; pass an empty array to hide Suggested."),
                new("IsValidationEnabled", "bool", "true", "Enables built-in country length validation after blur."),
                new("ShowFormatGuide", "bool", "true", "Displays the faint live typing guide in the country's expected format."),
                new("ShowClearButton", "bool", "true", "Shows a clear button inside the field when digits are present."),
                new("IsRequired / ReadOnly / Disabled", "bool", "false", "Form accessibility and interactivity states."),
                new("Label / Description / ErrorMessage", "string?", "null", "Field chrome copy; ErrorMessage overrides built-in validation."),
                new("Size", "ControlSize", "Medium", "Control height preset (Small, Medium, Large)."),
            ]);
    }

    private static string GetString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is string s && !string.IsNullOrEmpty(s) ? s : fallback;

    private static bool GetBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private static ControlSize ParseSize(string s) => s switch
    {
        "Small" => ControlSize.Small,
        "Large" => ControlSize.Large,
        _ => ControlSize.Medium,
    };

    private sealed partial class PlaygroundPreview : Component
    {
        private readonly State<string> _e164 = new("+14155550132");
        private readonly State<string> _iso = new("US");
        private readonly State<PhoneNumberStatus> _status = new(PhoneNumberStatus.Valid);
        private string _lastPropCountry = "US";

        public string Country { get; set; } = "US";
        public ControlSize Size { get; set; } = ControlSize.Medium;
        public bool IsValidationEnabled { get; set; } = true;
        public bool ShowFormatGuide { get; set; } = true;
        public bool ShowClearButton { get; set; } = true;
        public bool ReadOnly { get; set; }
        public bool Disabled { get; set; }

        protected override Node Build()
        {
            if (!string.Equals(_lastPropCountry, Country, StringComparison.OrdinalIgnoreCase))
            {
                _lastPropCountry = Country;
                var c = PhoneNumbers.FindByIso(Country);
                _iso.Value = c.Iso;
                _e164.Value = PhoneNumbers.ToE164(c, PhoneNumbers.DigitsOnly(c.Example));
                _status.Value = PhoneNumberStatus.Valid;
            }

            string e164 = _e164.Value;
            string iso = _iso.Value;
            var status = _status.Value;

            return new Div
            {
                Class = "flex w-full max-w-[400px] flex-col gap-3",
                Children =
                [
                    new PhoneInput
                    {
                        Label = "Phone number",
                        Description = "Search by country name, ISO code, or calling code.",
                        Value = e164,
                        Country = iso,
                        Size = Size,
                        IsValidationEnabled = IsValidationEnabled,
                        ShowFormatGuide = ShowFormatGuide,
                        ShowClearButton = ShowClearButton,
                        ReadOnly = ReadOnly,
                        Disabled = Disabled,
                        ValueChanged = v => _e164.Value = v,
                        CountryChanged = c => _iso.Value = c,
                        OnValueChanged = info => _status.Value = info.Status,
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-2 rounded-control border border-border-subtle bg-surface-muted/50 px-3 py-2 text-xs",
                        Children =
                        [
                            new Span("E.164:") { Class = "text-muted" },
                            new Span(string.IsNullOrEmpty(e164) ? "—" : e164) { Class = "font-mono font-medium text-foreground tabular-nums" },
                            new Span("·") { Class = "text-muted" },
                            new Span(iso) { Class = "font-medium text-secondary" },
                            new Span("·") { Class = "text-muted" },
                            new Span(status.ToString())
                            {
                                Class = status == PhoneNumberStatus.Valid ? "font-medium text-success" : "text-secondary",
                            },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class PasteDetectionDemo : Component
    {
        private static readonly (string Label, string Raw)[] s_samples =
        [
            ("UK + trunk 0", "+44 (0)7911 123456"),
            ("Canada (+1 416)", "+1 416 555 0148"),
            ("China (+86)", "+86 138 0013 8000"),
            ("Japan (0081)", "0081 90 1234 5678"),
        ];

        private readonly State<string> _e164 = new("+14155550132");
        private readonly State<string> _iso = new("US");
        private readonly State<string> _lastSample = new("Click a sample to simulate pasting an international number");

        protected override Node Build()
        {
            var pills = new NodeList(s_samples.Length);
            for (int i = 0; i < s_samples.Length; i++)
            {
                var sample = s_samples[i];
                var btn = new UIButton
                {
                    Key = sample.Label,
                    Class = "inline-flex h-7 items-center rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer",
                    OnClick = _ =>
                    {
                        var parsed = PhoneNumbers.Parse(sample.Raw);
                        if (parsed is { } match)
                        {
                            _iso.Value = match.Country.Iso;
                            _e164.Value = PhoneNumbers.ToE164(match.Country, match.National);
                            _lastSample.Value = $"Parsed \"{sample.Raw}\" -> {match.Country.Name} ({match.Country.Iso}) · {PhoneNumbers.ToE164(match.Country, match.National)}";
                        }
                    },
                    Children = [new UIText(sample.Label)],
                };
                btn.Attributes["type"] = "button";
                pills.Add(btn);
            }

            return new Div
            {
                Class = "flex w-full max-w-[440px] flex-col gap-3",
                Children =
                [
                    new Div { Class = "flex flex-wrap gap-1.5", Children = pills },
                    new PhoneInput
                    {
                        Label = "International number",
                        Value = _e164.Value,
                        Country = _iso.Value,
                        ValueChanged = v => _e164.Value = v,
                        CountryChanged = c => _iso.Value = c,
                    },
                    new UIText(_lastSample.Value) { Class = "text-xs text-muted tabular-nums" },
                ],
            };
        }
    }
}
