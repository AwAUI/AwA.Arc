---
title: "Phone input"
summary: "International phone input with searchable country picker, national formatting and E.164 output."
---

<Demo name="Interactive playground" />

## When to use

`PhoneInput` — International phone input with searchable country picker, national formatting and E.164 output.

- Use when you need international phone input with searchable country picker, national formatting and E.164 output.
- **Typed domain values**: capture currency amounts, international phone numbers, tags, quantities, and keyboard shortcuts with built-in formatting.
- **Precision adjustments**: let power users scrub values smoothly or step numeric ranges with keyboard arrows.
- **Touch and kiosk entry**: accept structured text and numbers cleanly when no hardware keyboard is available.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<PhoneInput
    Label="Phone number"
    DefaultCountry="US"
    DefaultValue="+14155550132"
    OnValueChanged="info => HandlePhone(info)" />
```

## Examples

### International auto-detection & paste

Pasting numbers with "+" or "00" automatically selects the matching country (longest calling code wins, +1 disambiguates Canada by area code, and trunk zeros like "+44 (0)7911..." are stripped cleanly).

<Demo name="International auto-detection & paste" />

### Preferred countries & regional pools

Pin frequent regions at the top under Suggested via PreferredCountries, or restrict the picker to a focused regional subset via Countries.

<Demo name="Preferred countries & regional pools" />

### Validation, error, read-only & disabled states

Built-in length validation reports country-specific digit counts after blur, explicit ErrorMessage overrides it, and ReadOnly / Disabled preserve verified numbers.

<Demo name="Validation, error, read-only & disabled states" />

## Anatomy and states

### Variants and sizes

- **`ControlSize`**: `Small`, `Medium`, `Large`

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Read-only** (`ReadOnly`): keeps values selectable and visible while blocking edits.
- **Error / Invalid**: surfaces semantic danger styling and validation feedback without shifting surrounding layout.
- **Controlled / Uncontrolled** (`Value` vs. `DefaultValue`): pass `Value` + `ValueChanged` for state ownership, or `DefaultValue` for self-managed state.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Arc phone input: international phone number field with a virtualized searchable country picker (210+ countries with precomputed search index), live as-you-type national formatting, faint format guide overlay, E.164 output, automatic international number detection (including +1 Canada area codes and trunk-zero stripping), clear button, length validation, and Light/Dark + Full/Reduced/Off motion compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `combobox`, `listbox`, `status`.
- **ARIA attributes**: `aria-expanded`, `aria-haspopup`, `aria-hidden`, `aria-invalid`, `aria-label`, `aria-live`, `aria-required`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |
| `Tab` / `Shift+Tab` | Moves keyboard focus forward or backward through focusable controls. |

## Responsive and performance notes

- **Performance**: Arc phone input: international phone number field with a virtualized searchable country picker (210+ countries with precomputed search index), live as-you-type national formatting, faint format guide overlay, E.164 output, automatic international number detection (including +1 Canada area codes and trunk-zero stripping), clear button, length validation, and Light/Dark + Full/Reduced/Off motion compliance.

## API reference

Public properties and callbacks on `PhoneInput`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllCountriesLabel` | `string` | `"All countries"` | Header label for the full country list when a Suggested group is shown. |
| `ClearNumberLabel` | `string` | `"Clear phone number"` | Accessible name of the phone number clear button. |
| `ClearSearchLabel` | `string` | `"Clear search"` | Accessible name of the search clear button. |
| `CloseListLabel` | `string` | `"Close country list"` | Accessible name of the close-picker chevron button. |
| `Country` | `string?` | `null` | Controlled ISO 3166-1 alpha-2 country code (default "US"). |
| `DefaultCountry` | `string` | `"US"` | Initial country ISO code when uncontrolled. |
| `DefaultValue` | `string` | `""` | Initial E.164 phone number when uncontrolled. |
| `Description` | `string?` | `null` | Optional helper description. |
| `Disabled` | `bool` | `false` | Disables interaction. |
| `ErrorMessage` | `string?` | `null` | Explicit error message overriding built-in validation. |
| `IsRequired` | `bool` | `false` | Marks the input as required for forms and assistive technology. |
| `IsValidationEnabled` | `bool` | `true` | Enables built-in country length validation after blur. |
| `Label` | `string?` | `null` | Optional visible field label. |
| `ListLabel` | `string` | `"Countries"` | Accessible name of the country listbox. |
| `NoMatchesTextFormat` | `string` | `"No countries match “{0}”"` | Empty search message format; `{0}` is the trimmed query. |
| `ReadOnly` | `bool` | `false` | Prevents editing while keeping the value selectable and readable. |
| `SearchLabel` | `string` | `"Search countries or calling codes"` | Accessible name of the picker's search input. |
| `SearchPlaceholder` | `string` | `"Country or code"` | Placeholder of the picker's search input. |
| `ShowClearButton` | `bool` | `true` | Shows a clear button inside the field when digits are present. |
| `ShowFormatGuide` | `bool` | `true` | Displays the faint live typing guide in the country's expected format. |
| `Size` | `ControlSize` | `Medium` | Control height preset (Small, Medium, Large). |
| `SuggestedLabel` | `string` | `"Suggested"` | Header label for the preferred countries group. |
| `ValidationTextFormat` | `string` | `"Numbers in {0} have {1} digits"` | Built-in validation message format; `{0}` is country name, `{1}` is expected lengths. |
| `Value` | `string?` | `null` | Controlled E.164 phone number (e.g. "+14155550132"). |
| `Countries` | `IReadOnlyList<string>?` | `null (all 210+)` | Optional ISO allow-list limiting the countries shown in the picker. |
| `PreferredCountries` | `IReadOnlyList<string>?` | `["US","CA","GB"]` | Pinned at the top under Suggested; pass an empty array to hide Suggested. |
| `CountryChanged` | `Action<string>?` | `null` | Invoked when the selected country changes via picker or auto-detection. |
| `OnValueChanged` | `Action<PhoneInputValueChangedInfo>?` | `null` | Rich change callback with OldValue, NewValue, Country, Formatted, Status, and IsValid. |
| `ValueChanged` | `Action<string>?` | `null` | Invoked whenever the normalized E.164 value changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveOptionIndex` | `int` | `not extracted` | Read-only active option index state exposed by the component. |
| `CurrentStatus` | `PhoneNumberStatus` | `not extracted` | Read-only current status state exposed by the component. |
| `FilteredCountryCount` | `int` | `not extracted` | Read-only filtered country count state exposed by the component. |
| `IsPickerOpen` | `bool` | `not extracted` | Read-only is picker open state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | Read-only last announcement state exposed by the component. |
| `RenderedOptionCount` | `int` | `not extracted` | Read-only rendered option count state exposed by the component. |
| `SelectedCountry` | `PhoneCountry` | `not extracted` | Read-only selected country state exposed by the component. |
| `TotalCountryCount` | `int` | `not extracted` | Read-only total country count state exposed by the component. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

### `PhoneCountry` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Iso` | `string` | `—` | ISO 3166-1 alpha-2 code, such as "US". |
| `Name` | `string` | `—` | English country name, such as "United States". |
| `Dial` | `string` | `—` | Calling code without the plus, such as "44". |
| `Patterns` | `IReadOnlyList<string>` | `—` | National formats from shortest to longest. `#` is a digit, anything else is a separator. |
| `Example` | `string` | `—` | Realistic national number used for placeholder and typing guide. |
| `Trunk` | `string` | `—` | National trunk prefix people may type before the number (e.g. "0"); empty for none. |
| `AreaCodes` | `IReadOnlyList<string>?` | `—` | Area codes that disambiguate this country when several share a calling code (e.g. Canada inside +1). |
| `Flag` | `string` | `—` | Regional indicator flag glyph for Iso. |
| `Lengths` | `IReadOnlyList<int>` | `—` | Collection data supplied by the consuming application. |
| `MinLength` | `int` | `—` | Shortest valid national length. |
| `MaxLength` | `int` | `—` | Longest valid national length. |

### `PhoneInputValueChangedInfo` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldValue` | `string` | `—` | Text data supplied by the consuming application. |
| `NewValue` | `string` | `—` | Text data supplied by the consuming application. |
| `Country` | `PhoneCountry` | `—` | Structured data supplied by the consuming application. |
| `Formatted` | `string` | `—` | Text data supplied by the consuming application. |
| `Status` | `PhoneNumberStatus` | `—` | Structured data supplied by the consuming application. |
| `IsValid` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `PhoneNumberStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Empty` | `0` | No national digits (a typed trunk prefix alone is still empty). |
| `Incomplete` | `1` | Fewer digits than a valid length, or a length between two valid ones. |
| `Valid` | `2` | A valid length for the country. |
| `TooLong` | `3` | More digits than the longest valid length. |

## Related

- [Number field](/arc/number-field): Numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping.
- [Quantity morph](/arc/quantity-morph): Add button that grows into a quantity stepper while its plus stays under your finger: rolling digits, minus turns into remove, folds back to Add at zero and shakes off presses past the limit.
- [Tag input](/arc/tag-input): Multi-value pill token editor with Enter/comma creation and Backspace removal.
- [Shortcut recorder](/arc/shortcut-recorder): Captures keyboard modifier combinations and renders Arc Kbd keycap badges.
- [Money input](/arc/money-input): Formatted ISO 4217 currency input with currency menu, quick-add chips and range validation.

## Source

- `src/AwA.Arc.Primitives/SpecialInputs/PhoneInput.cs`
- NuGet package: `AwAUI.Arc`
