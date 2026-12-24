---
title: "Phone input"
summary: "International phone number field with a virtualized searchable 210+ country picker, live national formatting, typing guide, E.164 output, and blur validation."
---

<Demo name="Interactive playground" />

## When to use

`PhoneInput` collects a telephone number together with its country code, handling the details that plain text inputs miss: calling code selection, as-you-type national formatting, trunk-prefix stripping, international paste detection, and normalized E.164 output (`+14155550132`). Users choose a country once (or paste an international number directly), type their national digits alongside a faint live format guide, and your application receives canonical E.164 strings plus structured validation status.

- **Sign-up, onboarding, and SMS 2FA**: capture a complete mobile number before verification codes are sent, validating expected digit counts on blur so incomplete numbers are caught cleanly.
- **Checkout and delivery logistics**: preselect the shipping country with `DefaultCountry` and pin key shipping markets at the top of the picker via `PreferredCountries`.
- **CRM records and support desks**: store normalized `Value` E.164 strings unchanged across customer records so dialers, SMS alerts, and webhooks share one canonical format.
- **Regional compliance and licensed markets**: restrict the searchable picker to specific ISO 3166-1 alpha-2 regions using `Countries`.

## When not to use

- **Free-form text or unformatted extensions**: use [Input](/arc/input) when the value is an arbitrary reference, internal extension, or note that does not require a country code.
- **One-time verification codes**: use [OTP input](/arc/otp-input) for segmented 4- to 8-digit SMS or authenticator passcodes.
- **Selecting from a non-country list**: use [Select](/arc/select) or [Combobox](/arc/combobox) for picking plans, queues, or categories.
- **Quantities or monetary figures**: use [Number field](/arc/number-field) or [Money input](/arc/money-input) for numeric values that carry arithmetic or currency semantics.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc

<PhoneInput
    Label="Phone number"
    DefaultCountry="US"
    DefaultValue="+14155550132"
    OnValueChanged="info => HandlePhone(info)" />
```

### C# component

```csharp
using AwA.Arc;

var phone = new PhoneInput
{
    Label = "Mobile number",
    DefaultCountry = "GB",
    PreferredCountries = ["GB", "US", "DE", "FR"],
    IsRequired = true,
    Description = "Used for delivery updates on dispatch day.",
    OnValueChanged = info =>
    {
        Console.WriteLine($"{info.NewValue} ({info.Country.Iso}) · {info.Status} · valid={info.IsValid}");
    },
};
```

### Anatomy

1. **Country trigger button**: displays the country flag, calling code (`+1`), and dropdown chevron (`data-slot="arc-phone-country-trigger"`), opening the virtualized country picker popover.
2. **National number editor**: single-line `tel` input formatted as you type with the selected country's separator mask.
3. **Typing guide overlay**: faint ghost digits showing the remaining expected national format (`ShowFormatGuide="true"`).
4. **Clear button**: optional button (`ShowClearButton="true"`) inside the trailing edge that clears digits and resets validation state.
5. **Virtualized country picker**: popover (`data-slot="arc-phone-picker-popup"`) with a `combobox` search input, clear-search button, and virtualized 210+ country `listbox` grouped into `Suggested` and `All countries`.
6. **Field chrome**: optional `Label`, `Description`, and `ErrorMessage` (or built-in blur length validation).

### International auto-detection & paste

Typing `+` alone in the empty number field opens the country picker seeded for calling-code search. Pasting or entering an international string starting with `+` or `00` (such as `"+44 (0)7911 123456"`, `"+1 416 555 0148"`, or `"0081 90 1234 5678"`) automatically resolves the matching country via `PhoneNumbers.Parse`—disambiguating `+1` Canadian area codes and stripping national trunk prefixes cleanly.

<Demo name="International auto-detection & paste" />

### Preferred countries & regional pools

Use `PreferredCountries` (defaults to `["US", "CA", "GB"]`) to pin high-frequency regions under the `Suggested` heading at the top of the list; pass an empty array to show a single alphabetical list. Pass `Countries` to restrict the picker pool to an explicit ISO allow-list (preferred countries outside `Countries` are filtered automatically).

<Demo name="Preferred countries & regional pools" />

### Validation, error, read-only & disabled states

When `IsValidationEnabled` is `true`, blurring a field that contains digits validates the national length against the selected country's `PhoneCountry.Lengths` and displays `ValidationTextFormat` (`"Numbers in {0} have {1} digits"`) if `Incomplete` or `TooLong`. Setting `ErrorMessage` overrides built-in validation immediately. `ReadOnly` locks editing and hides picker interaction while keeping the number selectable; `Disabled` dims the control and disables focus/input.

<Demo name="Validation, error, read-only & disabled states" />

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root wrapper, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Picker popover & chevron**: opening the country picker animates the popover entry (`animate-arc-menu-in`) and rotates the trigger chevron smoothly in **Full** motion.
- **Motion levels**: honors `ArcThemeManager.MotionLevel`: **Reduced** switches the popover to a quick opacity fade (`transition-opacity duration-100`), and **Off** snaps open/closed and swaps highlights immediately.

## Accessibility and keyboard

- **Semantic roles & ARIA**: exposes `aria-haspopup="listbox"` and `aria-expanded` on the country trigger, `role="combobox"` on the search field, `role="listbox"` on the virtualized list, `aria-required` when `IsRequired` is true, and a `role="status"` (`aria-live="polite"`) live region for country changes and search match counts.
- **Descriptive labels**: localize picker controls with `SearchLabel`, `SearchPlaceholder`, `ListLabel`, `SuggestedLabel`, `AllCountriesLabel`, `ClearSearchLabel`, `ClearNumberLabel`, and `CloseListLabel`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves between the country trigger, number editor, and clear button (inside search, closes picker and moves focus). |
| `ArrowDown` / `ArrowUp` (on trigger) | Opens the country picker popover. |
| Printable character (on trigger) | Opens the country picker pre-seeded with that character in the search box. |
| `+` (in empty number input) | Opens the country picker seeded for calling-code search. |
| `ArrowDown` / `ArrowUp` (in search) | Moves the active highlight down or up by one country row. |
| `PageDown` / `PageUp` (in search) | Moves the active highlight by 8 rows. |
| `Home` / `End` (in empty search) | Jumps to the first or last row in the list. |
| `Enter` (in search) | Selects the highlighted country, caps national digits if needed, and focuses the number input. |
| `Escape` (in search) | Closes the country picker and returns focus to the country trigger. |

## API reference

Public properties, callbacks, and inspection members on `PhoneInput`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllCountriesLabel` | `string` | `"All countries"` | Header label for the full country list when a `Suggested` group is shown. |
| `ClearNumberLabel` | `string` | `"Clear phone number"` | Accessible name of the phone number clear button. |
| `ClearSearchLabel` | `string` | `"Clear search"` | Accessible name of the picker search clear button. |
| `CloseListLabel` | `string` | `"Close country list"` | Accessible name of the close-picker chevron button. |
| `Country` | `string?` | `null` | Controlled ISO 3166-1 alpha-2 country code. |
| `DefaultCountry` | `string` | `"US"` | Initial country ISO code when uncontrolled. |
| `DefaultValue` | `string` | `""` | Initial E.164 phone number when uncontrolled. |
| `Description` | `string?` | `null` | Optional helper description rendered beneath the field. |
| `Disabled` | `bool` | `false` | Disables pointer and keyboard interaction. |
| `ErrorMessage` | `string?` | `null` | Explicit error message overriding built-in blur validation. |
| `IsRequired` | `bool` | `false` | Marks the input as required for forms and assistive technology. |
| `IsValidationEnabled` | `bool` | `true` | Enables built-in country length validation after blur. |
| `Label` | `string?` | `null` | Optional visible field label. |
| `ListLabel` | `string` | `"Countries"` | Accessible name of the country listbox. |
| `NoMatchesTextFormat` | `string` | `"No countries match “{0}”"` | Empty search message format (`{0}` is the trimmed query). |
| `ReadOnly` | `bool` | `false` | Prevents editing and picker changes while keeping the value selectable. |
| `SearchLabel` | `string` | `"Search countries or calling codes"` | Accessible name of the picker's search input. |
| `SearchPlaceholder` | `string` | `"Country or code"` | Placeholder of the picker's search input. |
| `ShowClearButton` | `bool` | `true` | Shows a clear button inside the field when digits are present. |
| `ShowFormatGuide` | `bool` | `true` | Displays the faint live typing guide in the country's expected format. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Control height preset (`Small`, `Medium`, `Large`). |
| `SuggestedLabel` | `string` | `"Suggested"` | Header label for the preferred countries group. |
| `ValidationTextFormat` | `string` | `"Numbers in {0} have {1} digits"` | Built-in validation message format (`{0}` country name, `{1}` expected lengths). |
| `Value` | `string?` | `null` | Controlled E.164 phone number (e.g. `"+14155550132"`). |
| `Countries` | `IReadOnlyList<string>?` | `null (all 210+)` | Optional ISO allow-list limiting the countries shown in the picker. |
| `PreferredCountries` | `IReadOnlyList<string>?` | `["US","CA","GB"]` | Countries pinned at the top under `Suggested`; pass an empty array to hide. |
| `CountryChanged` | `Action<string>?` | `null` | Invoked when the selected country changes via picker or auto-detection. |
| `OnValueChanged` | `Action<PhoneInputValueChangedInfo>?` | `null` | Rich change callback with `OldValue`, `NewValue`, `Country`, `Formatted`, `Status`, and `IsValid`. |
| `ValueChanged` | `Action<string>?` | `null` | Invoked whenever the normalized E.164 value changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveOptionIndex` | `int` | `not extracted` | Read-only index of the currently highlighted picker row (`-1` when none). |
| `CurrentStatus` | `PhoneNumberStatus` | `not extracted` | Read-only current validation status of the phone number. |
| `FilteredCountryCount` | `int` | `not extracted` | Read-only count of countries matching the active search query. |
| `IsPickerOpen` | `bool` | `not extracted` | Read-only state indicating whether the country picker popup is open. |
| `LastAnnouncement` | `string` | `not extracted` | Read-only most recent polite live-region announcement text. |
| `RenderedOptionCount` | `int` | `not extracted` | Read-only count of rows materialized in the virtualized DOM window. |
| `SelectedCountry` | `PhoneCountry` | `not extracted` | Read-only currently selected `PhoneCountry` descriptor. |
| `TotalCountryCount` | `int` | `not extracted` | Read-only total number of countries in the active picker pool. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact control height preset. |
| `Medium` | `1` | Default control height preset. |
| `Large` | `2` | Tall control height preset for prominent or touch forms. |

### `PhoneCountry` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Iso` | `string` | `—` | ISO 3166-1 alpha-2 code, such as `"US"`. |
| `Name` | `string` | `—` | English country name, such as `"United States"`. |
| `Dial` | `string` | `—` | Calling code without the leading plus, such as `"44"`. |
| `Patterns` | `IReadOnlyList<string>` | `—` | National format masks (`#` is a digit, other characters are separators). |
| `Example` | `string` | `—` | Realistic national number used for placeholder and typing guide. |
| `Trunk` | `string` | `—` | National trunk prefix stripped during E.164 normalization (e.g. `"0"`). |
| `AreaCodes` | `IReadOnlyList<string>?` | `—` | Area codes used to disambiguate countries sharing a calling code (e.g. Canada in `+1`). |
| `Flag` | `string` | `—` | Regional indicator flag glyph for `Iso`. |
| `Lengths` | `IReadOnlyList<int>` | `—` | Valid national digit counts derived from `Patterns`. |
| `MinLength` | `int` | `—` | Shortest valid national digit length. |
| `MaxLength` | `int` | `—` | Longest valid national digit length. |

### `PhoneInputValueChangedInfo` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldValue` | `string` | `—` | Previous E.164 value (`""` when empty). |
| `NewValue` | `string` | `—` | New E.164 value (`""` when cleared). |
| `Country` | `PhoneCountry` | `—` | Active `PhoneCountry` descriptor after the edit. |
| `Formatted` | `string` | `—` | National number formatted for display (preserving typed trunk prefix). |
| `Status` | `PhoneNumberStatus` | `—` | Current validation status against `Country.Lengths`. |
| `IsValid` | `bool` | `—` | `true` when `Status` equals `PhoneNumberStatus.Valid`. |

### `PhoneNumberStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Empty` | `0` | No national digits (a typed trunk prefix alone is still empty). |
| `Incomplete` | `1` | Fewer digits than a valid length, or a length between two valid ones. |
| `Valid` | `2` | Matches a valid national digit length for the selected country. |
| `TooLong` | `3` | More digits than the country's longest valid length. |

## Related

- [Input](/arc/input): Standard single-line text field for free-form strings and identifiers.
- [OTP input](/arc/otp-input): Segmented one-time passcode input for SMS verification flows.
- [Money input](/arc/money-input): Formatted ISO 4217 currency input with currency menu, quick-add chips and range validation.
- [Number field](/arc/number-field): Numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping.
- [Select](/arc/select): Dropdown option picker for fixed lists of choices.

## Source

- `src/AwA.Arc.Primitives/SpecialInputs/PhoneInput.cs`
- NuGet package: `AwAUI.Arc`
