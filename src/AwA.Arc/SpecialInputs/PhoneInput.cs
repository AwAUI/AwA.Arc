using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Validation status of a national phone number against its country's expected lengths.</summary>
public enum PhoneNumberStatus
{
    Empty,
    Incomplete,
    Valid,
    TooLong,
}

/// <summary>Country entry for <see cref="PhoneInput"/>.</summary>
public sealed class PhoneCountry
{
    public PhoneCountry(
        string iso,
        string name,
        string dial,
        IReadOnlyList<string> patterns,
        string example,
        string trunk = "0",
        IReadOnlyList<string>? areaCodes = null)
    {
        Iso = iso;
        Name = name;
        Dial = dial;
        Patterns = patterns;
        Example = example;
        Trunk = trunk;
        AreaCodes = areaCodes;

        int min = int.MaxValue;
        int max = 0;
        for (int i = 0; i < patterns.Count; i++)
        {
            int cap = PhoneNumbers.Capacity(patterns[i]);
            if (cap < min) min = cap;
            if (cap > max) max = cap;
        }
        MinLength = min == int.MaxValue ? 0 : min;
        MaxLength = max;
        Flag = PhoneNumbers.Flag(iso);
    }

    public string Iso { get; }
    public string Name { get; }
    public string Dial { get; }
    public IReadOnlyList<string> Patterns { get; }
    public string Example { get; }
    public string Trunk { get; }
    public IReadOnlyList<string>? AreaCodes { get; }
    public string Flag { get; }
    public int MinLength { get; }
    public int MaxLength { get; }
}

/// <summary>Compact international phone metadata, as-you-type formatter, E.164 converter, and parser.</summary>
public static class PhoneNumbers
{
    private static readonly string[] s_caAreaCodes =
        "204 226 236 249 250 263 289 306 343 354 365 367 368 382 387 403 416 418 428 431 437 438 450 468 474 506 514 519 548 579 581 584 587 604 613 639 647 672 683 705 709 742 753 778 780 782 807 819 825 867 873 879 902 905".Split(' ');

    public static IReadOnlyList<PhoneCountry> All { get; } = Array.AsReadOnly(new PhoneCountry[]
    {
        new("US", "United States", "1", ["(###) ###-####"], "(415) 555-0132", ""),
        new("CA", "Canada", "1", ["(###) ###-####"], "(416) 555-0148", "", s_caAreaCodes),
        new("GB", "United Kingdom", "44", ["#### ######"], "7911 123456"),
        new("CN", "China", "86", ["### #### ####"], "138 0013 8000"),
        new("JP", "Japan", "81", ["## #### ####"], "90 1234 5678"),
        new("DE", "Germany", "49", ["### #######", "#### #######"], "151 23456789"),
        new("FR", "France", "33", ["# ## ## ## ##"], "6 12 34 56 78"),
        new("AU", "Australia", "61", ["### ### ###"], "412 345 678"),
        new("IN", "India", "91", ["##### #####"], "98765 43210"),
        new("SG", "Singapore", "65", ["#### ####"], "8123 4567", ""),
        new("HK", "Hong Kong", "852", ["#### ####"], "9123 4567", ""),
        new("TW", "Taiwan", "886", ["### ### ###"], "912 345 678"),
        new("KR", "South Korea", "82", ["## #### ####"], "10 1234 5678"),
        new("CH", "Switzerland", "41", ["## ### ## ##"], "79 123 45 67"),
        new("NL", "Netherlands", "31", ["# #### ####"], "6 1234 5678"),
        new("SE", "Sweden", "46", ["## ### ## ##"], "70 123 45 67"),
        new("ES", "Spain", "34", ["### ### ###"], "612 345 678", ""),
        new("IT", "Italy", "39", ["### ### ####"], "312 345 6789", ""),
        new("BR", "Brazil", "55", ["(##) #####-####"], "(11) 91234-5678"),
        new("MX", "Mexico", "52", ["## #### ####"], "55 1234 5678", ""),
    });

    public static PhoneCountry FindByIso(string? iso)
    {
        if (!string.IsNullOrWhiteSpace(iso))
        {
            for (int i = 0; i < All.Count; i++)
            {
                if (string.Equals(All[i].Iso, iso.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return All[i];
                }
            }
        }
        return All[0];
    }

    public static int Capacity(string pattern)
    {
        int count = 0;
        for (int i = 0; i < pattern.Length; i++)
        {
            if (pattern[i] == '#') count++;
        }
        return count;
    }

    public static string Flag(string iso)
    {
        if (iso.Length != 2) return iso;
        int a = char.ToUpperInvariant(iso[0]) - 'A';
        int b = char.ToUpperInvariant(iso[1]) - 'A';
        if ((uint)a >= 26 || (uint)b >= 26) return iso;
        return string.Concat(char.ConvertFromUtf32(0x1F1E6 + a), char.ConvertFromUtf32(0x1F1E6 + b));
    }

    public static string DigitsOnly(string text)
    {
        var sb = new StringBuilder(text.Length);
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] is >= '0' and <= '9') sb.Append(text[i]);
        }
        return sb.ToString();
    }

    public static string FormatNational(string digits, PhoneCountry country)
    {
        if (digits.Length == 0) return "";
        string pattern = country.Patterns[country.Patterns.Count - 1];
        for (int i = 0; i < country.Patterns.Count; i++)
        {
            if (digits.Length <= Capacity(country.Patterns[i]))
            {
                pattern = country.Patterns[i];
                break;
            }
        }

        var sb = new StringBuilder(pattern.Length + 4);
        int di = 0;
        for (int pi = 0; pi < pattern.Length && di < digits.Length; pi++)
        {
            if (pattern[pi] == '#')
            {
                sb.Append(digits[di++]);
            }
            else
            {
                sb.Append(pattern[pi]);
            }
        }
        while (di < digits.Length)
        {
            sb.Append(digits[di++]);
        }
        return sb.ToString();
    }

    public static string ToE164(PhoneCountry country, string nationalDigits)
    {
        string stripped = StripTrunk(nationalDigits, country);
        return stripped.Length == 0 ? "" : "+" + country.Dial + stripped;
    }

    public static PhoneNumberStatus GetStatus(PhoneCountry country, string nationalDigits)
    {
        string stripped = StripTrunk(nationalDigits, country);
        if (stripped.Length == 0) return PhoneNumberStatus.Empty;
        if (stripped.Length > country.MaxLength) return PhoneNumberStatus.TooLong;
        for (int i = 0; i < country.Patterns.Count; i++)
        {
            if (stripped.Length == Capacity(country.Patterns[i])) return PhoneNumberStatus.Valid;
        }
        return PhoneNumberStatus.Incomplete;
    }

    public static (PhoneCountry Country, string NationalDigits)? TryParseInternational(string input)
    {
        string trimmed = input.Trim();
        if (!trimmed.StartsWith('+') && !trimmed.StartsWith("00", StringComparison.Ordinal))
        {
            return null;
        }

        string allDigits = DigitsOnly(trimmed.StartsWith("00", StringComparison.Ordinal) ? trimmed.Substring(2) : trimmed);
        if (allDigits.Length == 0) return null;

        PhoneCountry? best = null;
        for (int i = 0; i < All.Count; i++)
        {
            var c = All[i];
            if (allDigits.StartsWith(c.Dial, StringComparison.Ordinal))
            {
                if (best is null || c.Dial.Length > best.Dial.Length)
                {
                    best = c;
                }
            }
        }

        if (best is null) return null;
        string rest = allDigits.Substring(best.Dial.Length);

        // Distinguish Canada inside +1 by area code
        if (best.Dial == "1" && rest.Length >= 3)
        {
            string area = rest.Substring(0, 3);
            for (int i = 0; i < All.Count; i++)
            {
                if (All[i].Dial == "1" && All[i].AreaCodes is { } codes)
                {
                    for (int k = 0; k < codes.Count; k++)
                    {
                        if (string.Equals(codes[k], area, StringComparison.Ordinal))
                        {
                            best = All[i];
                            break;
                        }
                    }
                }
            }
        }

        return (best, rest);
    }

    private static string StripTrunk(string digits, PhoneCountry country)
    {
        if (country.Trunk.Length > 0 && digits.StartsWith(country.Trunk, StringComparison.Ordinal))
        {
            return digits.Substring(country.Trunk.Length);
        }
        return digits;
    }
}

/// <summary>
/// Arc phone input: international phone number field with searchable country selector popover, live as-you-type
/// national formatting, E.164 output value, auto-detection of pasted international numbers, and valid check indicator.
/// </summary>
public sealed partial class PhoneInput : Component
{
    private static readonly IReadOnlyList<string> s_defaultPreferred = Array.AsReadOnly(new[] { "US", "CA", "GB" });

    private readonly ControllableState<string> _value = new(StringComparer.Ordinal);
    private readonly ControllableState<string> _country = new(StringComparer.OrdinalIgnoreCase);
    private readonly State<bool> _pickerOpen = new(false);
    private readonly State<string> _search = new("");
    private readonly State<bool> _touched = new(false);
    private readonly Ref<Element> _inputRef = new();
    private readonly Ref<Element> _searchRef = new();

    /// <summary>Controlled E.164 phone number (e.g. "+14155550132").</summary>
    public string? Value { get; set; }

    /// <summary>Initial E.164 phone number when uncontrolled.</summary>
    public string DefaultValue { get; set; } = "";

    /// <summary>Callback invoked when the E.164 value changes.</summary>
    public Action<string>? ValueChanged { get; set; }

    /// <summary>Controlled ISO 3166-1 alpha-2 country code (default "US").</summary>
    public string? Country { get; set; }

    /// <summary>Initial country ISO code when uncontrolled.</summary>
    public string DefaultCountry { get; set; } = "US";

    /// <summary>Callback invoked when the selected country changes.</summary>
    public Action<string>? CountryChanged { get; set; }

    /// <summary>Optional preferred countries listed first under "Suggested".</summary>
    public IReadOnlyList<string>? PreferredCountries { get; set; }

    /// <summary>Enables built-in length validation after blur (default true).</summary>
    public bool IsValidationEnabled { get; set; } = true;

    /// <summary>Optional visible field label.</summary>
    public string? Label { get; set; }

    /// <summary>Optional helper description.</summary>
    public string? Description { get; set; }

    /// <summary>Explicit error message overriding built-in validation.</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>Control height preset.</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>Disables interaction.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string currentE164 = _value.Sync(Value is not null, Value ?? "", DefaultValue, ValueChanged);
        string currentIso = _country.Sync(Country is not null, Country ?? "US", DefaultCountry, CountryChanged);
        var country = PhoneNumbers.FindByIso(currentIso);

        string nationalDigits = ExtractNationalDigits(currentE164, country);
        string formatted = PhoneNumbers.FormatNational(nationalDigits, country);
        var status = PhoneNumbers.GetStatus(country, nationalDigits);
        bool pickerOpen = !Disabled && _pickerOpen.Value;

        string? validationError = ErrorMessage;
        if (string.IsNullOrEmpty(validationError) && IsValidationEnabled && _touched.Value &&
            status is PhoneNumberStatus.Incomplete or PhoneNumberStatus.TooLong)
        {
            string expectedLen = country.MinLength == country.MaxLength
                ? country.MaxLength.ToString(CultureInfo.InvariantCulture)
                : country.MinLength.ToString(CultureInfo.InvariantCulture) + "–" + country.MaxLength.ToString(CultureInfo.InvariantCulture);
            validationError = $"Numbers in {country.Name} have {expectedLen} digits";
        }

        UseEffect(() =>
        {
            if (pickerOpen)
            {
                _searchRef.Current?.Focus();
            }
            return null;
        }, pickerOpen);

        var countryTrigger = BuildCountryPicker(country, nationalDigits, pickerOpen);

        var input = new UIInput
        {
            Ref = _inputRef,
            Value = formatted,
            Placeholder = country.Example,
            InputType = "tel",
            InputMode = "tel",
            Disabled = Disabled,
            Class = "h-full w-full min-w-0 flex-1 border-0 bg-transparent text-sm font-medium tabular-nums text-foreground placeholder:text-muted outline-none disabled:cursor-not-allowed",
            OnInput = e => HandlePhoneInput(e.Value, country),
            OnBlur = _ => _touched.Value = true,
        };
        input.Attributes["data-slot"] = "arc-phone-input-control";

        Node? suffix = null;
        if (status == PhoneNumberStatus.Valid)
        {
            var badge = new Span
            {
                Class = "inline-flex size-5 items-center justify-center rounded-pill bg-success-subtle text-success",
                Children = [ArcParts.Glyph(ArcIcons.Check, "size-3 pointer-events-none")],
            };
            badge.Attributes["data-slot"] = "arc-phone-valid";
            suffix = badge;
        }

        var attrs = new AttributeDictionary(Rest);
        attrs["data-slot"] = "arc-phone-input";
        attrs["data-country"] = country.Iso;
        attrs["data-status"] = status.ToString().ToLowerInvariant();

        var frame = new FieldFrame
        {
            Size = Size,
            Invalid = !string.IsNullOrEmpty(validationError),
            Disabled = Disabled,
            Prefix = countryTrigger,
            Suffix = suffix,
            Class = Class,
            Rest = attrs,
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

        if (string.IsNullOrEmpty(Label) && string.IsNullOrEmpty(Description) && string.IsNullOrEmpty(validationError))
        {
            return frame;
        }

        return new Field
        {
            Label = Label,
            Description = Description,
            ErrorMessage = validationError,
            Size = Size,
            Children = [frame],
        };
    }

    private Node BuildCountryPicker(PhoneCountry active, string nationalDigits, bool open)
    {
        var trigger = new UIButton
        {
            Disabled = Disabled,
            AriaLabel = $"{active.Name} +{active.Dial}",
            Class = "inline-flex h-7 items-center gap-1.5 rounded-[8px] border-r border-border-subtle pr-2.5 pl-1 text-xs font-medium text-foreground transition-colors " +
                    "hover:bg-surface-muted outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
            OnClick = e =>
            {
                e.StopPropagation();
                if (!Disabled)
                {
                    _search.Value = "";
                    _pickerOpen.Value = !open;
                }
            },
            Children =
            [
                new Span(active.Flag) { Class = "text-sm leading-none" },
                new Span("+" + active.Dial) { Class = "tabular-nums text-secondary" },
                ArcParts.Glyph(ArcIcons.ChevronDown, ArcParts.Cn("size-3.5 text-muted arc-chevron pointer-events-none", open ? "rotate-180" : null)),
            ],
        };
        trigger.Attributes["type"] = "button";
        trigger.Attributes["data-slot"] = "arc-phone-country-trigger";
        trigger.Attributes["aria-expanded"] = open ? "true" : "false";

        var popupChildren = new NodeList();
        if (open)
        {
            string query = _search.Value;
            var searchInput = new UIInput
            {
                Ref = _searchRef,
                Value = query,
                Placeholder = "Country or code...",
                Class = "h-8 min-w-0 flex-1 border-0 bg-transparent text-xs text-foreground placeholder:text-muted outline-none",
                OnInput = e => _search.Value = e.Value,
                OnKeyDown = e =>
                {
                    if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
                    {
                        e.PreventDefault();
                        _pickerOpen.Value = false;
                    }
                },
            };
            searchInput.Attributes["data-slot"] = "arc-phone-country-search";
            popupChildren.Add(new Div
            {
                Class = "flex items-center gap-2 border-b border-border px-3 py-1",
                Children = [ArcParts.Glyph(ArcIcons.Search, "size-3.5 shrink-0 text-muted pointer-events-none"), searchInput],
            });

            var filtered = FilterCountries(query, PreferredCountries ?? s_defaultPreferred);
            var list = new Div { Class = "flex max-h-60 w-[260px] flex-col gap-0.5 overflow-y-auto overscroll-contain p-1" };

            if (filtered.Count == 0)
            {
                list.Children.Add(new UIText($"No countries match \"{query}\"") { Class = "py-5 text-center text-xs text-muted" });
            }
            else
            {
                for (int i = 0; i < filtered.Count; i++)
                {
                    var c = filtered[i];
                    bool selected = string.Equals(c.Iso, active.Iso, StringComparison.OrdinalIgnoreCase);
                    var captured = c;
                    var row = new UIButton
                    {
                        Key = c.Iso,
                        Class = ArcParts.Cn(
                            "flex w-full items-center justify-between gap-2 rounded-[10px] px-2.5 py-1.5 text-left text-xs transition-colors outline-none cursor-pointer",
                            selected ? "bg-accent-subtle font-medium text-accent" : "text-foreground hover:bg-surface-muted"),
                        OnClick = _ =>
                        {
                            _country.Set(captured.Iso);
                            _pickerOpen.Value = false;
                            _search.Value = "";
                            if (nationalDigits.Length > 0)
                            {
                                _value.Set(PhoneNumbers.ToE164(captured, nationalDigits));
                            }
                            _inputRef.Current?.Focus();
                        },
                        Children =
                        [
                            new Div
                            {
                                Class = "flex min-w-0 items-center gap-2",
                                Children =
                                [
                                    new Span(c.Flag) { Class = "text-sm" },
                                    new UIText(c.Name) { Class = "truncate" },
                                ],
                            },
                            new Span("+" + c.Dial) { Class = "shrink-0 tabular-nums text-muted" },
                        ],
                    };
                    row.Attributes["type"] = "button";
                    row.Attributes["data-slot"] = "arc-phone-country-option";
                    list.Children.Add(row);
                }
            }
            popupChildren.Add(list);
        }

        return new PopoverPrimitive.Root
        {
            Open = open,
            OnOpenChange = next => _pickerOpen.Value = next,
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
                            Align = PopperAlign.Start,
                            SideOffset = 6,
                            Class = "z-50 animate-arc-menu-in rounded-[18px] border border-border bg-surface-raised shadow-floating outline-none overflow-hidden",
                            Children = popupChildren,
                        },
                    ],
                },
            ],
        };
    }

    private void HandlePhoneInput(string raw, PhoneCountry activeCountry)
    {
        if (raw.TrimStart().StartsWith('+'))
        {
            var parsed = PhoneNumbers.TryParseInternational(raw);
            if (parsed is { } match)
            {
                _country.Set(match.Country.Iso);
                string capped = match.NationalDigits.Length > match.Country.MaxLength + 2
                    ? match.NationalDigits.Substring(0, match.Country.MaxLength + 2)
                    : match.NationalDigits;
                _value.Set(PhoneNumbers.ToE164(match.Country, capped));
                return;
            }
        }

        string digits = PhoneNumbers.DigitsOnly(raw);
        int cap = activeCountry.MaxLength + 2;
        if (digits.Length > cap) digits = digits.Substring(0, cap);
        _value.Set(PhoneNumbers.ToE164(activeCountry, digits));
    }

    private static string ExtractNationalDigits(string e164, PhoneCountry country)
    {
        if (string.IsNullOrEmpty(e164)) return "";
        string digits = PhoneNumbers.DigitsOnly(e164);
        if (e164.StartsWith('+') && digits.StartsWith(country.Dial, StringComparison.Ordinal))
        {
            return digits.Substring(country.Dial.Length);
        }
        return digits;
    }

    private static List<PhoneCountry> FilterCountries(string query, IReadOnlyList<string> preferred)
    {
        string trimmed = query.Trim().TrimStart('+');
        var list = new List<PhoneCountry>(PhoneNumbers.All.Count);
        var added = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (trimmed.Length == 0)
        {
            for (int i = 0; i < preferred.Count; i++)
            {
                var c = PhoneNumbers.FindByIso(preferred[i]);
                if (added.Add(c.Iso)) list.Add(c);
            }
        }

        for (int i = 0; i < PhoneNumbers.All.Count; i++)
        {
            var c = PhoneNumbers.All[i];
            if (trimmed.Length == 0)
            {
                if (added.Add(c.Iso)) list.Add(c);
            }
            else if (c.Name.Contains(trimmed, StringComparison.OrdinalIgnoreCase) ||
                     c.Iso.Contains(trimmed, StringComparison.OrdinalIgnoreCase) ||
                     c.Dial.StartsWith(trimmed, StringComparison.Ordinal))
            {
                list.Add(c);
            }
        }
        return list;
    }
}
