---
title: "Scrub input"
summary: "Figma-style drag-to-scrub number field with arithmetic expression evaluation and unit cycling."
---

<Demo name="Interactive Transform Inspector" />

## When to use

`ScrubInput` — Figma-style drag-to-scrub number field with arithmetic expression evaluation and unit cycling.

- Use when you need figma-style drag-to-scrub number field with arithmetic expression evaluation and unit cycling.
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

### Cycling units & commit telemetry

Provide Units to click-cycle suffixes (px → % → rem) and observe live ValueChanged vs settled OnCommit callbacks.

<Demo name="Cycling units & commit telemetry" />

### Sizes & disabled state

Compare Small and Medium inspector densities alongside a locked field.

<Demo name="Sizes & disabled state" />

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

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## API reference

Public properties and callbacks on `ScrubInput`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowNegative` | `bool` | `true` | When false, clamps or refuses negative values. |
| `AllowZero` | `bool` | `true` | When false, forbids zero values and skips over zero while scrubbing or stepping. |
| `DefaultUnit` | `string` | `""` | Initial unit when uncontrolled. |
| `DefaultValue` | `double` | `0` | Initial value when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables interaction. |
| `IsWrapping` | `bool` | `false` | Wraps modulo [Minimum, Maximum] (ideal for 0..360° angles). |
| `Label` | `string` | `"X"` | Draggable handle label (double-click resets to ResetValue). |
| `Maximum` | `double` | `Infinity` | Upper bound (default unbounded). |
| `Minimum` | `double` | `-Infinity` | Lower bound (default unbounded). |
| `Mode` | `NumberFieldMode` | `NumberFieldMode.Number` | Interpretation mode: plain Number, Percentage (25 -> 25%), or Ratio (0.25 -> 25%). |
| `PixelsPerStep` | `double` | `4` | Pixels of horizontal drag per step (default 4). |
| `Precision` | `int?` | `null` | Optional explicit decimal precision for rounding and display. |
| `ResetValue` | `double` | `0` | Value restored when double-clicking the label handle. |
| `RoundingMode` | `MidpointRounding` | `MidpointRounding.AwayFromZero` | Rounding strategy applied when rounding values. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Size preset (Small or Medium). |
| `Step` | `double` | `1` | Base step per arrow key or scrub unit (default 1). |
| `Unit` | `string?` | `null` | Current unit suffix (e.g. "px", "%", "°"). |
| `Value` | `double?` | `null` | Controlled numeric value. |
| `Presets` | `IReadOnlyList<double>?` | `null` | Optional quick-value preset chips rendered beneath the scrub field. |
| `Units` | `IReadOnlyList<string>?` | `null` | Optional list of cycleable units (e.g. ["px", "%", "rem"]). |
| `OnCommit` | `Action<double, ScrubInputChangeSource>?` | `null` | Fires when a scrub drag or edit settles. |
| `UnitChanged` | `Action<string>?` | `null` | Callback invoked when unit changes. |
| `ValueChanged` | `Action<double>?` | `null` | Callback invoked when value changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the container. |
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

### `ScrubInputChangeSource` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Programmatic` | `0` |  |
| `Scrub` | `1` |  |
| `Type` | `2` |  |
| `Key` | `3` |  |
| `Reset` | `4` |  |

## Related

- [Number field](/arc/number-field): Numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping.
- [Quantity morph](/arc/quantity-morph): Add button that grows into a quantity stepper while its plus stays under your finger: rolling digits, minus turns into remove, folds back to Add at zero and shakes off presses past the limit.
- [Tag input](/arc/tag-input): Multi-value pill token editor with Enter/comma creation and Backspace removal.
- [Shortcut recorder](/arc/shortcut-recorder): Captures keyboard modifier combinations and renders Arc Kbd keycap badges.
- [Money input](/arc/money-input): Formatted ISO 4217 currency input with currency menu, quick-add chips and range validation.

## Source

- `src/AwA.Arc.Primitives/SpecialInputs/ScrubInput.cs`
- NuGet package: `AwAUI.Arc`
