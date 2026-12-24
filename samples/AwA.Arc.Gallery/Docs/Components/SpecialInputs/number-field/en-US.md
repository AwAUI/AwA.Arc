---
title: "Number field"
summary: "Bounded numeric stepper with +/- buttons, unit suffix, percentage/ratio modes, quick presets, and keyboard arrow stepping."
---

<Demo name="Playground" />

## When to use

`NumberField` is a bounded numeric input flanked by minus and plus stepper buttons. It fits settings and form fields where the user enters an exact number and frequently nudges it by a consistent step—team seat counts, line-item quantities, retry counts, timeouts, or unit prices. The control enforces `Min`, `Max`, `AllowZero`, and `AllowNegative` both during stepping and on blur/Enter commit, and triggers a limit shake when a user tries to step past an inclusive boundary.

- **Seat and license counts in admin consoles**: let administrators adjust team seats between `Min="1"` and `Max="10"` with clear +/- steppers and `Home`/`End` bounds.
- **Line-item quantities and unit prices**: pair `Step="0.5"` and `Format="0.00"` for pricing or decimal increments with controlled rounding (`Precision` and `RoundingMode`).
- **Percentages, ratios, and threshold settings**: use `Mode="NumberFieldMode.Percentage"` (`25` displays as `25 %`) or `Mode="NumberFieldMode.Ratio"` (stores `0.25`, displays `25 %`) alongside quick-select `Presets` chips.
- **Compact numeric cells without chrome**: set `ShowSteppers="false"` for port numbers, IP octets, or table cells that still need numeric parsing, clamping, and keyboard arrow stepping.

## When not to use

- **Approximate values across a continuous range**: use [Slider](/arc/slider) when dragging along a visual track matters more than typing an exact figure.
- **Currency amounts requiring ISO codes and minor units**: use [Money input](/arc/money-input), which provides locale grouping, ghost decimals, and `long? MinorUnits`.
- **Dense inspector panels adjusted by dragging**: use [Scrub input](/arc/scrub-input), which turns the label into a horizontal drag handle and evaluates arithmetic expressions.
- **Digit strings that are identifiers, not quantities**: use [Input](/arc/input) for postal codes, order numbers, or phone extensions, and [OTP input](/arc/otp-input) for verification codes.
- **Cart buttons that collapse back to "Add" at zero**: use [Quantity morph](/arc/quantity-morph) for e-commerce add-to-cart pills.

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

<NumberField DefaultValue="8" Min="0" Max="10" Step="1" />
```

### C# component

```csharp
using AwA.Arc;

var seats = new NumberField
{
    Value = _seats.Value,
    ValueChanged = v => _seats.Value = v,
    Min = 1,
    Max = 50,
    Step = 1,
    Unit = "seats",
    Presets = [1, 5, 10, 25],
};
```

### Anatomy

1. **Decrease stepper button**: square icon button (`data-slot="arc-number-decrement"`) with a minus glyph, hidden when `ShowSteppers="false"`. Clicking at `Min` triggers the limit shake.
2. **Numeric editor**: centered, `tabular-nums` decimal input (`data-slot="arc-number-input"`) that accepts live valid drafts and snaps/clamps on `Enter` or blur.
3. **Unit badge**: optional unit suffix (`data-slot="arc-number-unit"`) inside the right side of the shell; defaults to `"%"` in `Percentage` and `Ratio` modes when `Unit` is unset.
4. **Increase stepper button**: square icon button (`data-slot="arc-number-increment"`) with a plus glyph; clicking at `Max` triggers the limit shake.
5. **Preset pills**: optional row of quick-value chips (`data-slot="arc-number-presets"`) rendered beneath the shell when `Presets` is provided.

### Price, decimal precision, and negative range

Set `Step` to control step rounding (when `Precision` is null, stepping rounds to the decimal places of `Step`), or specify `Precision` and `Format` explicitly for fixed decimal formatting. Set `AllowNegative="true"` (the default) with a negative `Min` to support temperature, offset, or variance ranges, or `AllowZero="false"` to skip over zero when stepping.

<Demo name="Price & Negative range" />

### Sizes and disabled state

`Size` adjusts height, padding, and stepper button dimensions across `ControlSize.Small`, `ControlSize.Medium`, and `ControlSize.Large`. Setting `Disabled="true"` dims the shell, suppresses pointer and keyboard input, and prevents stepping or preset selection.

<Demo name="Sizes & Disabled" />

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, `Rest` forwards unmatched attributes (such as `aria-label`), `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-lg`, `--arc-control-md`, `--arc-control-sm`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Limit shake**: clicking a disabled-at-limit stepper wrapper or stepping past `Min`/`Max` via keyboard adds `animate-arc-limit-shake` for 340 ms when `ArcThemeManager.MotionLevel` is `ArcMotionLevel.Full`.
- **Motion levels**: when `ArcThemeManager.MotionLevel` is `Reduced` or `Off`, the limit shake animation is skipped and values clamp immediately.

## Accessibility and keyboard

- **ARIA attributes**: sets `aria-valuenow`, `aria-valuemin` (when `Min` or `AllowNegative` floor applies), and `aria-valuemax` (when `Max` is set) on the numeric input, plus `aria-label="Decrease value"` and `aria-label="Increase value"` on the stepper buttons.
- **Labeling**: wrap in a `Field` or `FormItem`, or pass `aria-label` via `Rest`, whenever no visible label accompanies the input.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowUp` / `ArrowDown` | Steps the value by `+Step` or `-Step` (skips zero when `AllowZero` is false). |
| `PageUp` / `PageDown` | Steps the value by `+10 × Step` or `-10 × Step`. |
| `Home` | Jumps to the effective minimum when bounded. |
| `End` | Jumps to `Max` when bounded. |
| `Enter` | Commits and clamps the current typed draft. |
| `Tab` / `Shift+Tab` | Moves focus between stepper buttons, the numeric input, and any preset chips. |

## API reference

Public properties and callbacks on `NumberField`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowNegative` | `bool` | `true` | When false, clamps or refuses negative values. |
| `AllowZero` | `bool` | `true` | When false, forbids zero as a committed value and skips over zero when stepping. |
| `DefaultValue` | `double` | `0` | Initial value when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables user interaction and dims the field. |
| `Format` | `string?` | `null` | Standard numeric format string (e.g. `'0.00'`) for display. |
| `Max` | `double?` | `null` | Maximum inclusive value accepted by the control. |
| `Min` | `double?` | `null` | Minimum inclusive value accepted by the control. |
| `Mode` | `NumberFieldMode` | `NumberFieldMode.Number` | Interpretation mode: plain `Number`, `Percentage`, or `Ratio`. |
| `Precision` | `int?` | `null` | Explicit decimal rounding/display precision (`null` preserves step-based rounding and general format). |
| `RoundingMode` | `MidpointRounding` | `MidpointRounding.AwayFromZero` | Rounding mode used when `Precision` is set or stepping. |
| `ShowSteppers` | `bool` | `true` | When false, hides the +/- stepper buttons while keeping keyboard stepping and clamping. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Selects the component height and spacing scale (`Small`, `Medium`, `Large`). |
| `Step` | `double` | `1` | Increment applied by buttons and arrow keys. |
| `Unit` | `string?` | `null` | Optional unit suffix displayed inside the shell (defaults to `"%"` in `Percentage`/`Ratio` modes). |
| `Value` | `double?` | `null` | Controlled numeric value. |
| `Presets` | `IReadOnlyList<double>?` | `null` | Optional quick-value preset chips rendered beneath the field. |
| `ValueChanged` | `Action<double>?` | `null` | Callback fired on step, preset click, or valid input commit. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact control height (`--arc-control-sm`) and 13 px typography. |
| `Medium` | `1` | Default control height (`--arc-control-md`) and 14 px typography. |
| `Large` | `2` | Tall control height (`--arc-control-lg`) and 15 px typography. |

### `NumberFieldMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Number` | `0` | Plain numeric value with optional unit suffix. |
| `Percentage` | `1` | Percentage points (e.g. value `25` displays as `25 %`). |
| `Ratio` | `2` | Decimal ratio (e.g. stored value `0.25` displays as `25 %`; entering `50` stores `0.5`). |

## Related

- [Quantity morph](/arc/quantity-morph): Add button that grows into a quantity stepper while its plus stays under your finger.
- [Scrub input](/arc/scrub-input): Figma-style drag-to-scrub number field with arithmetic expression evaluation and unit cycling.
- [Money input](/arc/money-input): Formatted ISO 4217 currency input with currency menu, quick-add chips and range validation.
- [Slider](/arc/slider): Continuous range slider for picking an approximate position along a track.
- [Input](/arc/input): Single-line text input for identifiers and non-numeric strings.

## Source

- `src/AwA.Arc.Primitives/SpecialInputs/NumberField.cs`
- NuGet package: `AwAUI.Arc`
