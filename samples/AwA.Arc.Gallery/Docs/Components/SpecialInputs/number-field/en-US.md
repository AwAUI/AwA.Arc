---
title: "Number field"
summary: "Numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping."
---

<Demo name="Playground" />

## When to use

`NumberField` — Numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping.

- Use when you need numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping.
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

<NumberField DefaultValue="8" Min="0" Max="10" />
```

## Examples

### Price & Negative range

Combine decimal formatting and live totals, or allow negative values below zero.

<Demo name="Price & Negative range" />

### Sizes & Disabled

Small, Medium, and Large stepper sizes plus disabled state.

<Demo name="Sizes & Disabled" />

## Anatomy and states

### Variants and sizes

- **`ControlSize`**: `Small`, `Medium`, `Large`

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Controlled / Uncontrolled** (`Value` vs. `DefaultValue`): pass `Value` + `ValueChanged` for state ownership, or `DefaultValue` for self-managed state.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-lg`, `--arc-control-md`, `--arc-control-sm`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping.
- **ARIA attributes**: `aria-label`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |

## API reference

Public properties and callbacks on `NumberField`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowNegative` | `bool` | `true` | When false, clamps or refuses negative values. |
| `AllowZero` | `bool` | `true` | When false, forbids zero as a committed value and skips over zero when stepping. |
| `DefaultValue` | `double` | `0` | Initial value when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `Format` | `string?` | `null` | Standard numeric format string (e.g. '0.00') for display. |
| `Max` | `double?` | `null` | Maximum value accepted by the control. |
| `Min` | `double?` | `null` | Minimum value accepted by the control. |
| `Mode` | `NumberFieldMode` | `NumberFieldMode.Number` | Interpretation mode: plain Number, Percentage (25 -> 25%), or Ratio (0.25 -> 25%). |
| `Precision` | `int?` | `null` | Explicit decimal rounding/display precision (null preserves step-based rounding and general format). |
| `RoundingMode` | `MidpointRounding` | `MidpointRounding.AwayFromZero` | Rounding mode used when Precision is set or stepping. |
| `ShowSteppers` | `bool` | `true` | When false, hides the +/- stepper buttons for compact numeric inputs (e.g. IP octets or ports) while keeping keyboard stepping and clamping. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Selects the component size and spacing scale. |
| `Step` | `double` | `1` | Increment applied by buttons and arrow keys. |
| `Unit` | `string?` | `null` | Optional unit suffix displayed inside the input shell (defaults to "%" in Percentage/Ratio modes). |
| `Value` | `double?` | `null` | Controlled numeric value. |
| `Presets` | `IReadOnlyList<double>?` | `null` | Optional quick-value preset chips rendered beneath the field. |
| `ValueChanged` | `Action<double>?` | `null` | Callback fired on step or valid input commit. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

### `NumberFieldMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Number` | `0` | Plain numeric value with optional unit suffix. |
| `Percentage` | `1` | Percentage points (e.g. value `25` displays as `25 %`). |
| `Ratio` | `2` | Decimal ratio (e.g. stored value `0.25` displays as `25 %`; entering `50` stores `0.5`). |

## Related

- [Quantity morph](/arc/quantity-morph): Add button that grows into a quantity stepper while its plus stays under your finger: rolling digits, minus turns into remove, folds back to Add at zero and shakes off presses past the limit.
- [Tag input](/arc/tag-input): Multi-value pill token editor with Enter/comma creation and Backspace removal.
- [Shortcut recorder](/arc/shortcut-recorder): Captures keyboard modifier combinations and renders Arc Kbd keycap badges.
- [Money input](/arc/money-input): Formatted ISO 4217 currency input with currency menu, quick-add chips and range validation.
- [Phone input](/arc/phone-input): International phone input with searchable country picker, national formatting and E.164 output.

## Source

- `src/AwA.Arc.Primitives/SpecialInputs/NumberField.cs`
- NuGet package: `AwAUI.Arc`
