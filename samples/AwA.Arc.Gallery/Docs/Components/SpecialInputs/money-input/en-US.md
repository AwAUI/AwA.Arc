---
title: "Money input"
summary: "Formatted ISO 4217 currency input with currency menu, quick-add chips and range validation."
---

<Demo name="Playground" />

## When to use

`MoneyInput` — Formatted ISO 4217 currency input with currency menu, quick-add chips and range validation.

- Use when you need formatted ISO 4217 currency input with currency menu, quick-add chips and range validation.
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

## Examples

### Multi-precision ISO 4217 (0, 2 & 3 decimals)

Automatically adapts minor-unit precision: 0-decimal JPY/KRW, 2-decimal EUR (single-currency locked), and 3-decimal KWD/BHD.

<Demo name="Multi-precision ISO 4217 (0, 2 & 3 decimals)" />

### Locale suffix, error & disabled states

Supports culture-aware suffix symbols (e.g. de-DE), explicit ErrorMessage overrides, descriptions, and disabled escrow fields.

<Demo name="Locale suffix, error & disabled states" />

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

- Arc money input: formatted ISO 4217 currency amount field with caret-preserving live grouping, ghost decimal preview, searchable keyboard-navigable currency picker popover with gliding highlight, animated currency symbol swap, quick-add chips, min/max validation with range hint and imperative spring refusal kick, and arrow-key stepping (Shift ×10).
- All animations (refusal kick, range flash, currency symbol swap, menu highlight glide) run imperatively via SetStyleOverride with zero per-frame DOM rebuilds and zero idle timers when settled or unmounted.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Arc money input: formatted ISO 4217 currency amount field with caret-preserving live grouping, ghost decimal preview, searchable keyboard-navigable currency picker popover with gliding highlight, animated currency symbol swap, quick-add chips, min/max validation with range hint and imperative spring refusal kick, and arrow-key stepping (Shift ×10).
- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-disabled`, `aria-expanded`, `aria-haspopup`, `aria-hidden`, `aria-invalid`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Backspace` | Deletes the preceding character, token, or chip. |
| `Delete` | Removes the selected item or deletes the following character. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |
| `Tab` / `Shift+Tab` | Moves keyboard focus forward or backward through focusable controls. |

## API reference

Public properties and callbacks on `MoneyInput`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowNegative` | `bool` | `true` | Allows entering and stepping into negative values (default true). |
| `Culture` | `CultureInfo?` | `en-US` | Formatting culture controlling group/decimal separators and symbol placement. |
| `Currency` | `string?` | `null` | Controlled ISO 4217 currency code (default "USD"). |
| `DefaultCurrency` | `string` | `"USD"` | Initial currency code when uncontrolled. |
| `DefaultValue` | `decimal?` | `null` | Initial amount when uncontrolled. |
| `Description` | `string?` | `null` | Optional helper description. |
| `Disabled` | `bool` | `false` | Disables interaction. |
| `DisplayDigits` | `int?` | `null` | Optional display precision override; defaults to the active currency's ISO minor digits. |
| `ErrorMessage` | `string?` | `null` | Explicit error message overriding built-in min/max validation. |
| `Label` | `string?` | `null` | Optional field label. |
| `Maximum` | `decimal?` | `null` | Maximum allowed amount (exceeding triggers refusal kick & range flash). |
| `MaximumErrorFormat` | `string` | `"The maximum is {0}"` | Built-in error above maximum (after blur). |
| `MaximumOnlyFormat` | `string` | `"Up to {0}"` | Range text when only maximum is set. |
| `Minimum` | `decimal?` | `null` | Minimum allowed amount (validated on blur). |
| `MinimumErrorFormat` | `string` | `"The minimum is {0}"` | Built-in error below minimum (after blur). |
| `MinimumOnlyFormat` | `string` | `"At least {0}"` | Range text when only minimum is set. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion override (Full, Reduced, Off). |
| `NegativeStyle` | `MoneyNegativeStyle` | `MoneyNegativeStyle.Minus` | Visual presentation for negative amounts (minus, parentheses, red accent, or both). |
| `Placeholder` | `string` | `"0.00"` | Placeholder shown when empty. |
| `RangeFormat` | `string` | `"{0} to {1}"` | Range text when both limits are set; {0} is minimum, {1} is maximum. |
| `ReadOnly` | `bool` | `false` | Prevents editing while keeping the field focusable and selectable. |
| `RoundingMode` | `MidpointRounding` | `MidpointRounding.AwayFromZero` | Rounding mode applied when settling, stepping, displaying, and converting minor units. |
| `SearchableCurrencyMenu` | `bool` | `true` | Enables live search filtering inside the currency picker popover. |
| `ShowChineseUppercase` | `bool` | `false` | When true, displays the Chinese RMB uppercase spelling beneath the field. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Field size preset. |
| `Step` | `decimal` | `1m` | ArrowUp/ArrowDown increment (Shift multiplies by 10). |
| `StorageDigits` | `int?` | `null` | Optional storage precision override; defaults to the active currency's ISO minor digits. |
| `Value` | `decimal?` | `null` | Controlled amount in major units (e.g. 12.50m for $12.50). |
| `Currencies` | `IReadOnlyList<string>?` | `DefaultCodes` | Allowed currency codes; single code renders as static text. |
| `QuickAddAmounts` | `IReadOnlyList<decimal>?` | `[10, 50, 100]` | Quick-add chip increments; pass empty list to hide. |
| `CurrencyChanged` | `Action<string>?` | `null` | Callback invoked when the currency changes. |
| `OnCurrencyChanged` | `Action<MoneyInputCurrencyChange>?` | `null` | Rich currency change callback with old/new code and source. |
| `OnReady` | `Action<MoneyInput>?` | `null` | Optional callback invoked once the component instance is mounted and ready. |
| `OnValueChanged` | `Action<MoneyInputValueChange>?` | `null` | Rich change callback with minor units, formatted string, and change source. |
| `ValueChanged` | `Action<decimal?>?` | `null` | Callback invoked when the amount changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Draft` | `string` | `not extracted` | Read-only draft state exposed by the component. |
| `FormattedValue` | `string` | `not extracted` | Read-only formatted value state exposed by the component. |
| `IsCurrencyMenuOpen` | `bool` | `not extracted` | Read-only is currency menu open state exposed by the component. |
| `IsKicking` | `bool` | `not extracted` | Read-only is kicking state exposed by the component. |
| `IsLimitFlashing` | `bool` | `not extracted` | Read-only is limit flashing state exposed by the component. |
| `MinorUnits` | `long?` | `not extracted` | Current amount in integer minor units (e.g. 1250 cents for $12.50), or null when empty. |
| `Palette` | `MoneyInputPalette` | `not extracted` | Read-only palette state exposed by the component. |
| `RangeText` | `string` | `not extracted` | Read-only range text state exposed by the component. |
| `ShownError` | `string?` | `not extracted` | Read-only shown error state exposed by the component. |
| `SubtreeStats` | `MoneyInputSubtreeStats` | `not extracted` | Read-only subtree stats state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

### `MoneyInputChangeSource` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Programmatic` | `0` | Value was set by code or controlled prop. |
| `Type` | `1` | Typing or deleting in the editor (Backspace, Delete, cut, raw input). |
| `Paste` | `2` | A paste into the editor. |
| `Key` | `3` | ArrowUp / ArrowDown / PageUp / PageDown. |
| `Chip` | `4` | A quick-add chip. |
| `Currency` | `5` | The user chose another currency and the amount was carried across (Convert). |
| `Automation` | `6` | An assistive technology or programmatic automation helper set the value. |

### `MoneyInputCurrencyChange` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldCurrency` | `string` | `—` | Text data supplied by the consuming application. |
| `NewCurrency` | `string` | `—` | Text data supplied by the consuming application. |
| `ChangeSource` | `MoneyInputCurrencyChangeSource` | `—` | Structured data supplied by the consuming application. |

### `MoneyInputCurrencyChangeSource` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Programmatic` | `0` | Value was set by code or controlled prop. |
| `Menu` | `1` | The user chose a currency in the menu. |

### `MoneyInputPalette` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsDark` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Foreground` | `Color` | `—` | Structured data supplied by the consuming application. |
| `TextSecondary` | `Color` | `—` | Structured data supplied by the consuming application. |
| `TextMuted` | `Color` | `—` | Structured data supplied by the consuming application. |
| `GhostDigitColor` | `Color` | `—` | Structured data supplied by the consuming application. |
| `HighlightFill` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Surface` | `Color` | `—` | Structured data supplied by the consuming application. |
| `SurfaceRaised` | `Color` | `—` | Structured data supplied by the consuming application. |
| `SurfaceMuted` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Border` | `Color` | `—` | Structured data supplied by the consuming application. |
| `BorderStrong` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Accent` | `Color` | `—` | Structured data supplied by the consuming application. |
| `AccentSubtle` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Warning` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Danger` | `Color` | `—` | Structured data supplied by the consuming application. |

### `MoneyInputSubtreeStats` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `MountedOptions` | `int` | `—` | Numeric value supplied by the consuming application. |
| `IsMenuOpen` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `ActiveAnimationTimers` | `int` | `—` | Numeric value supplied by the consuming application. |
| `ImperativeFrames` | `int` | `—` | Numeric value supplied by the consuming application. |
| `DomBuilds` | `int` | `—` | Numeric value supplied by the consuming application. |

### `MoneyInputValueChange` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldValue` | `decimal?` | `—` | Structured data supplied by the consuming application. |
| `NewValue` | `decimal?` | `—` | Structured data supplied by the consuming application. |
| `Currency` | `string` | `—` | The user chose another currency and the amount was carried across (Convert). |
| `MinorUnits` | `long?` | `—` | Structured data supplied by the consuming application. |
| `Formatted` | `string` | `—` | Text data supplied by the consuming application. |
| `ChangeSource` | `MoneyInputChangeSource` | `—` | Structured data supplied by the consuming application. |

### `MoneyNegativeStyle` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Minus` | `0` | Prefixes a leading minus sign (e.g. "-$1,234.50"). |
| `Parentheses` | `1` | Wraps the formatted amount in accounting parentheses (e.g. "($1,234.50)"). |
| `RedAccent` | `2` | Prefixes a leading minus sign and highlights the value in the danger/red accent color. |
| `ParenthesesRed` | `3` | Wraps the amount in accounting parentheses and highlights it in the danger/red accent color. |

## Related

- [Number field](/arc/number-field): Numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping.
- [Quantity morph](/arc/quantity-morph): Add button that grows into a quantity stepper while its plus stays under your finger: rolling digits, minus turns into remove, folds back to Add at zero and shakes off presses past the limit.
- [Tag input](/arc/tag-input): Multi-value pill token editor with Enter/comma creation and Backspace removal.
- [Shortcut recorder](/arc/shortcut-recorder): Captures keyboard modifier combinations and renders Arc Kbd keycap badges.
- [Phone input](/arc/phone-input): International phone input with searchable country picker, national formatting and E.164 output.

## Source

- `src/AwA.Arc.Primitives/SpecialInputs/MoneyInput.cs`
- NuGet package: `AwAUI.Arc`
