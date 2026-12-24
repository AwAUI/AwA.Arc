---
title: "Money input"
summary: "Formatted ISO 4217 currency input with caret-preserving live grouping, searchable currency menu, quick-add chips, and minor-unit output."
---

<Demo name="Playground" />

## When to use

`MoneyInput` is a dedicated currency input field for monetary amounts. It formats digits with locale-aware grouping as the user types without jumping the caret, displays faded ghost decimals for unfilled minor digits, switches between 0-, 2-, and 3-decimal ISO 4217 currencies, and exposes both major-unit `decimal?` values (`12.50m`) and integer `MinorUnits` (`1250`) required by payment and ledger APIs.

- **Payment and checkout forms**: let customers enter tips, donations, or custom transfer amounts with quick-add chips (`+$10`, `+$50`, `+$100`) and a hard `Maximum` matching card or order limits.
- **Refund and credit consoles**: let support agents issue partial refunds up to the captured payment total, displaying the allowed range beneath the field before typing begins.
- **Multi-currency invoices and expense claims**: keep the numeric amount intact when switching currency codes via the searchable currency popover, automatically adapting minor-unit precision (0-decimal JPY/KRW, 2-decimal USD/EUR, 3-decimal KWD/BHD).
- **Budgets, limits, and treasury transfers**: validate `Minimum` on blur so users can finish typing multi-digit figures before seeing range feedback, while exceeding `Maximum` triggers an immediate spring refusal kick.
- **Accounting and RMB workflows**: configure `NegativeStyle` (`Minus`, `Parentheses`, `RedAccent`, `ParenthesesRed`) and `ShowChineseUppercase` when financial tables or compliance forms require accounting notation.

## When not to use

- **Plain quantities, counts, or percentages without currency**: use [Number field](/arc/number-field), which provides +/- stepper buttons and percentage/ratio modes without currency symbols or minor-unit rounding.
- **Approximate values picked along a range**: use [Slider](/arc/slider) when choosing a relative position matters more than typing an exact figure.
- **Dense inspector properties adjusted by dragging**: use [Scrub input](/arc/scrub-input) for compact layout or styling numbers that users drag to tweak.
- **Numeric identifiers such as invoice IDs, account numbers, or postal codes**: use [Input](/arc/input), because `MoneyInput` inserts group separators and strips non-numeric characters.
- **Selecting a price tier from predefined plans**: use [Select](/arc/select) or [Combobox](/arc/combobox) when the user picks an existing record rather than typing an amount.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once at application startup:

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

<MoneyInput Label="Transfer amount"
            DefaultValue="250.00m"
            DefaultCurrency="USD"
            Minimum="5"
            Maximum="2500"
            Description="Arrow keys step by 1 unit; hold Shift to step by 10." />
```

### C# component

```csharp
using AwA.Arc;

var amount = new MoneyInput
{
    Label = "Refund amount",
    DefaultValue = 84.50m,
    DefaultCurrency = "USD",
    Minimum = 5m,
    Maximum = 120m,
    QuickAddAmounts = [10m, 25m],
    Description = "Returned to the original payment method in 3–5 business days.",
    OnValueChanged = change =>
    {
        Console.WriteLine($"{change.Formatted} ({change.Currency}), minor={change.MinorUnits}, via {change.ChangeSource}");
    },
};
```

### Anatomy

1. **Shell frame**: rounded surface frame with focus ring on keyboard focus and danger border on validation errors.
2. **Currency symbol & amount display**: leading or trailing currency symbol determined by `Culture`, paired with caret-preserving grouped digits and faded ghost decimals for unfilled minor places.
3. **Currency selector**: a button showing the active ISO 4217 code and chevron that opens a searchable, keyboard-navigable popover list; when `Currencies` contains a single code, it renders as static text.
4. **Quick-add chips**: pill buttons (`+$10`, `+$50`, `+$100` by default) beneath the shell that increment the amount by fixed major-unit steps; pass an empty list to hide them.
5. **Range hint**: muted text showing the allowed bounds (`"$5.00 to $2,500.00"`, `"Up to ..."`, or `"At least ..."`) that flashes in the danger color if an edit is refused.
6. **Field chrome**: optional `Label`, `Description`, `ErrorMessage` (via `Field`), and optional `ShowChineseUppercase` RMB uppercase readout.

### Multi-precision ISO 4217 and currency picker

`Currencies` configures the codes shown in the picker (`DefaultCodes` includes USD, EUR, GBP, JPY, CAD, AUD, CHF, and INR). The built-in catalog covers 40+ currencies across 0-decimal (JPY, KRW, VND, CLP, ISK), 2-decimal (USD, EUR, GBP, CNY, INR), and 3-decimal (KWD, BHD, OMR, JOD, TND) precision, and falls back to .NET region metadata for other ISO codes. Switching currencies preserves the major-unit amount and recalculates minor units.

<Demo name="Multi-precision ISO 4217 (0, 2 & 3 decimals)" />

### Culture, errors, and interaction states

- **Formatting culture (`Culture`)**: defaults to `en-US` rather than ambient thread culture so amounts format consistently across machines. Setting `Culture` (for example `de-DE`) controls group/decimal separators and suffix symbol placement.
- **Validation & `ErrorMessage`**: `Maximum` is enforced immediately during typing and stepping (refusing overflow with a kick and range flash). `Minimum` is checked on blur so short intermediate digits are not prematurely flagged. Setting `ErrorMessage` overrides built-in range messages.
- **Controlled vs. uncontrolled**: bind `Value` + `ValueChanged` (or `OnValueChanged`) and `Currency` + `CurrencyChanged` (or `OnCurrencyChanged`) for controlled state, or use `DefaultValue` and `DefaultCurrency` for self-managed state.
- **Disabled & ReadOnly**: `Disabled` suppresses all interaction and dims the field; `ReadOnly` keeps the field focusable and selectable while blocking edits and chip increments.

<Demo name="Locale suffix, error & disabled states" />

### Composition and shell properties

`MoneyInput` supports standard AwA.Arc composition hooks: `Class` merges Tailwind/Arc utility classes onto the root container, `Rest` forwards unmatched attributes, `Ref` exposes the underlying `Element`, and `OnReady` provides the mounted instance for calling `OpenCurrencyMenu()` or `CloseCurrencyMenu()`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Refusal kick & range flash**: typing or stepping past `Maximum` (or below `0` when `AllowNegative` is false) triggers an imperative spring translation (`VisualProps.TranslateX`) on the frame via `SetVisualOverride` and flashes the range hint in the danger token color.
- **Symbol swap & menu highlight glide**: switching currencies animates symbol position transitions, and moving through the currency picker glides the active row highlight imperatively with zero per-frame DOM rebuilds.
- **Motion levels**: honors `MotionLevel` override or `ArcThemeManager.MotionLevel`: **Full** plays spring physics and gliding highlights, **Reduced** suppresses spatial kicks and uses short crossfades, and **Off** snaps immediately with zero active animation timers.

## Accessibility and keyboard

- **Semantic roles & live announcements**: uses a polite `role="status"` (`aria-live="polite"`) live region to announce currency changes, limit refusals, and arrow/chip steps without interrupting digit-by-digit typing.
- **ARIA attributes**: exposes `aria-expanded`, `aria-haspopup="listbox"`, `aria-label`, `aria-invalid`, and `aria-disabled` on the currency trigger, quick-add chips, and input elements.
- **Descriptive labels**: always provide a `Label` (or `aria-label` via `Rest`) so screen readers announce the monetary field's purpose.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowUp` / `ArrowDown` | Steps the amount by `Step` (holds Shift for `10 × Step`). |
| `PageUp` / `PageDown` | Steps the amount by `10 × Step`. |
| `Enter` | Settles the draft to full currency precision and moves the caret to the end. |
| `Backspace` / `Delete` | Deletes digits cleanly even when the caret sits beside a group separator. |
| `ArrowDown` / `ArrowUp` (on trigger) | Opens the currency picker popover. |
| `Home` / `End` (in menu) | Jumps to the first or last filtered currency option. |
| `Enter` / `Space` (in menu) | Selects the highlighted currency and preserves the major-unit amount. |
| `Escape` (in menu) | Closes the currency picker and returns focus to the currency button. |
| `Tab` / `Shift+Tab` | Moves focus between the editor, currency trigger, and quick-add chips (closes open menu). |

## API reference

Public properties, callbacks, and inspection members on `MoneyInput`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowNegative` | `bool` | `true` | Allows entering and stepping into negative values. |
| `Culture` | `CultureInfo?` | `en-US` | Formatting culture controlling group/decimal separators and symbol placement. |
| `Currency` | `string?` | `null` | Controlled ISO 4217 currency code. |
| `DefaultCurrency` | `string` | `"USD"` | Initial currency code when uncontrolled. |
| `DefaultValue` | `decimal?` | `null` | Initial amount when uncontrolled. |
| `Description` | `string?` | `null` | Optional helper description displayed beneath the field. |
| `Disabled` | `bool` | `false` | Disables pointer and keyboard interaction. |
| `DisplayDigits` | `int?` | `null` | Optional display precision override; defaults to the active currency's ISO minor digits. |
| `ErrorMessage` | `string?` | `null` | Explicit error message overriding built-in min/max validation. |
| `Label` | `string?` | `null` | Optional field label. |
| `Maximum` | `decimal?` | `null` | Maximum allowed amount (exceeding triggers refusal kick and range flash). |
| `MaximumErrorFormat` | `string` | `"The maximum is {0}"` | Built-in error format shown above maximum after blur. |
| `MaximumOnlyFormat` | `string` | `"Up to {0}"` | Range hint format when only `Maximum` is set. |
| `Minimum` | `decimal?` | `null` | Minimum allowed amount (validated on blur). |
| `MinimumErrorFormat` | `string` | `"The minimum is {0}"` | Built-in error format shown below minimum after blur. |
| `MinimumOnlyFormat` | `string` | `"At least {0}"` | Range hint format when only `Minimum` is set. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion override (`Full`, `Reduced`, `Off`). |
| `NegativeStyle` | `MoneyNegativeStyle` | `MoneyNegativeStyle.Minus` | Visual presentation for negative amounts. |
| `Placeholder` | `string` | `"0.00"` | Placeholder shown when empty. |
| `RangeFormat` | `string` | `"{0} to {1}"` | Range hint format when both limits are set (`{0}` minimum, `{1}` maximum). |
| `ReadOnly` | `bool` | `false` | Prevents editing while keeping the field focusable and selectable. |
| `RoundingMode` | `MidpointRounding` | `MidpointRounding.AwayFromZero` | Rounding mode applied when settling, stepping, displaying, and converting minor units. |
| `SearchableCurrencyMenu` | `bool` | `true` | Enables live search filtering inside the currency picker popover. |
| `ShowChineseUppercase` | `bool` | `false` | Displays Chinese RMB uppercase spelling beneath the field when true. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Field size preset (`Small`, `Medium`, `Large`). |
| `Step` | `decimal` | `1m` | ArrowUp/ArrowDown increment (Shift multiplies by 10). |
| `StorageDigits` | `int?` | `null` | Optional storage precision override; defaults to the active currency's ISO minor digits. |
| `Value` | `decimal?` | `null` | Controlled amount in major units (e.g. `12.50m` for `$12.50`). |
| `Currencies` | `IReadOnlyList<string>?` | `DefaultCodes` | Allowed currency codes; a single code renders as static text. |
| `QuickAddAmounts` | `IReadOnlyList<decimal>?` | `[10, 50, 100]` | Quick-add chip increments; pass an empty list to hide. |
| `CurrencyChanged` | `Action<string>?` | `null` | Callback invoked when the currency changes. |
| `OnCurrencyChanged` | `Action<MoneyInputCurrencyChange>?` | `null` | Rich currency change callback with old/new code and source. |
| `OnReady` | `Action<MoneyInput>?` | `null` | Optional callback invoked once the component instance is mounted and ready. |
| `OnValueChanged` | `Action<MoneyInputValueChange>?` | `null` | Rich change callback with minor units, formatted string, and change source. |
| `ValueChanged` | `Action<decimal?>?` | `null` | Callback invoked when the amount changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Draft` | `string` | `not extracted` | Read-only canonical editing draft (e.g. `"1234.5"`). |
| `FormattedValue` | `string` | `not extracted` | Read-only formatted currency string using current style and digits. |
| `IsCurrencyMenuOpen` | `bool` | `not extracted` | Read-only state indicating whether the currency picker popover is open. |
| `IsKicking` | `bool` | `not extracted` | Read-only state indicating whether a refusal kick spring is running. |
| `IsLimitFlashing` | `bool` | `not extracted` | Read-only state indicating whether the range hint is flashing. |
| `MinorUnits` | `long?` | `not extracted` | Current amount in integer minor units (e.g. `1250` cents for `$12.50`), or `null` when empty. |
| `Palette` | `MoneyInputPalette` | `not extracted` | Read-only resolved OKLCH palette snapshot. |
| `RangeText` | `string` | `not extracted` | Read-only formatted range hint text. |
| `ShownError` | `string?` | `not extracted` | Read-only currently displayed validation or explicit error message. |
| `SubtreeStats` | `MoneyInputSubtreeStats` | `not extracted` | Read-only performance and animation telemetry snapshot. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades without spatial springs or kicks. |
| `Off` | `2` | Motion disabled: immediate state transitions with zero animation timers. |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact control height and typography scale. |
| `Medium` | `1` | Default control height and spacing scale. |
| `Large` | `2` | Prominent control height for primary or touch-first forms. |

### `MoneyInputChangeSource` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Programmatic` | `0` | Value was set by code or controlled prop. |
| `Type` | `1` | Typing or deleting in the editor (Backspace, Delete, cut, raw input). |
| `Paste` | `2` | A paste into the editor. |
| `Key` | `3` | `ArrowUp`, `ArrowDown`, `PageUp`, or `PageDown` step. |
| `Chip` | `4` | A quick-add chip increment. |
| `Currency` | `5` | Currency switched and amount carried across. |
| `Automation` | `6` | Assistive technology or programmatic automation helper set the value. |

### `MoneyInputCurrencyChange` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldCurrency` | `string` | `—` | Previous ISO 4217 currency code. |
| `NewCurrency` | `string` | `—` | Newly selected ISO 4217 currency code. |
| `ChangeSource` | `MoneyInputCurrencyChangeSource` | `—` | Origin of the currency change (`Programmatic` or `Menu`). |

### `MoneyInputCurrencyChangeSource` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Programmatic` | `0` | Currency was set by code or controlled prop. |
| `Menu` | `1` | The user chose a currency in the picker menu. |

### `MoneyInputPalette` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsDark` | `bool` | `—` | Indicates whether the resolved theme palette is dark mode. |
| `Foreground` | `Color` | `—` | Primary ink color for formatted digits and labels. |
| `TextSecondary` | `Color` | `—` | Secondary ink color for currency codes and helper text. |
| `TextMuted` | `Color` | `—` | Muted ink color for placeholders and range hints. |
| `GhostDigitColor` | `Color` | `—` | Faded color used for unfilled minor-unit ghost digits. |
| `HighlightFill` | `Color` | `—` | Active option highlight fill inside the currency menu. |
| `Surface` | `Color` | `—` | Primary input frame background color. |
| `SurfaceRaised` | `Color` | `—` | Elevated popover background color for the currency menu. |
| `SurfaceMuted` | `Color` | `—` | Subtle fill for quick-add chips and hover states. |
| `Border` | `Color` | `—` | Resting border color of the input frame and chips. |
| `BorderStrong` | `Color` | `—` | Focused or hovered border color. |
| `Accent` | `Color` | `—` | Accent color for focus rings and selected menu indicators. |
| `AccentSubtle` | `Color` | `—` | Subtle accent background tint. |
| `Warning` | `Color` | `—` | Semantic warning color token. |
| `Danger` | `Color` | `—` | Semantic danger color used for errors and limit flashes. |

### `MoneyInputSubtreeStats` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `MountedOptions` | `int` | `—` | Number of currency option rows currently mounted in the menu. |
| `IsMenuOpen` | `bool` | `—` | Whether the currency picker popover is open. |
| `ActiveAnimationTimers` | `int` | `—` | Number of active frame or timeout timers currently scheduled. |
| `ImperativeFrames` | `int` | `—` | Cumulative imperative animation frames executed without DOM rebuilds. |
| `DomBuilds` | `int` | `—` | Total `Build()` executions performed by the component instance. |

### `MoneyInputValueChange` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldValue` | `decimal?` | `—` | Previous amount in major units, or `null` if previously empty. |
| `NewValue` | `decimal?` | `—` | New amount in major units, or `null` if cleared. |
| `Currency` | `string` | `—` | Active ISO 4217 currency code at the time of change. |
| `MinorUnits` | `long?` | `—` | New amount converted to integer minor units, or `null` when empty. |
| `Formatted` | `string` | `—` | Formatted display string reflecting `NegativeStyle` and `DisplayDigits`. |
| `ChangeSource` | `MoneyInputChangeSource` | `—` | Origin of the amount change (`Type`, `Chip`, `Key`, etc.). |

### `MoneyNegativeStyle` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Minus` | `0` | Prefixes a leading minus sign (e.g. `-$1,234.50`). |
| `Parentheses` | `1` | Wraps the formatted amount in accounting parentheses (e.g. `($1,234.50)`). |
| `RedAccent` | `2` | Prefixes a leading minus sign and highlights the value in the danger/red accent color. |
| `ParenthesesRed` | `3` | Wraps the amount in accounting parentheses and highlights it in the danger/red accent color. |

## Related

- [Number field](/arc/number-field): Numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping.
- [Quantity morph](/arc/quantity-morph): Add button that grows into a quantity stepper while its plus stays under your finger.
- [Scrub input](/arc/scrub-input): Figma-style drag-to-scrub number field with arithmetic expression evaluation and unit cycling.
- [Input](/arc/input): Single-line text field for free-form strings and identifiers.
- [Phone input](/arc/phone-input): International phone input with searchable country picker, national formatting and E.164 output.

## Source

- `src/AwA.Arc.Primitives/SpecialInputs/MoneyInput.cs`
- NuGet package: `AwAUI.Arc`
