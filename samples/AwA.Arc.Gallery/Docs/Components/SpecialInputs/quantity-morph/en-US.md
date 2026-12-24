---
title: "Quantity morph"
summary: "Add button that grows into a quantity stepper while its plus stays under your finger: rolling digits, minus turns into remove, folds back to Add at zero and shakes off presses past the limit."
---

<Demo name="Add to cart" />

## When to use

`QuantityMorph` — Add button that grows into a quantity stepper while its plus stays under your finger: rolling digits, minus turns into remove, folds back to Add at zero and shakes off presses past the limit.

- Use when you need add button that grows into a quantity stepper while its plus stays under your finger: rolling digits, minus turns into remove, folds back to Add at zero and shakes off presses past the limit.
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

### Packs of five

The minimum stays in the cart. Arrow keys change the quantity in steps of five.

<Demo name="Packs of five" />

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

## Motion

- An Add button that morphs into a quantity stepper while keeping its trailing `+` icon anchored in place.
- Digits roll on odometer wheels, minus morphs into a danger-tinted remove icon at the minimum, reaching zero folds back into Add, and presses past limits bounce with a stiff-spring refusal impulse and floating note.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `group`, `spinbutton`.
- **ARIA attributes**: `aria-atomic`, `aria-disabled`, `aria-hidden`, `aria-label`, `aria-live`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Backspace` | Deletes the preceding character, token, or chip. |
| `Delete` | Removes the selected item or deletes the following character. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |

## API reference

Public properties and callbacks on `QuantityMorph`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AddLabel` | `string` | `"Add"` | Label on the collapsed button (default `"Add"`). |
| `DefaultValue` | `int` | `0` | Start at zero to show Add. |
| `Disabled` | `bool` | `false` | Disables every control. |
| `Max` | `int` | `10` | Largest allowed quantity (default 10). The value slot reserves width for this many digits. |
| `Min` | `int` | `1` | Smallest active quantity in the cart (default 1). Add jumps directly to Min. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `Name` | `string?` | `null` | Product name used in accessible labels and live-region announcements. |
| `Removable` | `bool` | `true` | Allow removal when the minimum is reached. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Control height: Small (36px) or Medium (44px). Default Medium. |
| `Step` | `int` | `1` | Amount each press adds or removes (default 1; PageUp/PageDown moves 5 steps). |
| `Value` | `int?` | `null` | Controlled quantity (0 shows the collapsed Add button). |
| `LimitMessage` | `Func<QuantityRefuseReason, int, string>?` | `null` | Custom note text shown above the pill when a press is refused. |
| `OnRefuse` | `Action<QuantityRefuseReason>?` | `null` | Receive an attempted step past a limit. |
| `ValueChanged` | `Action<int>?` | `null` | Called whenever the quantity changes, including 0 when removed. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Additional inline CSS styles merged onto the root element. |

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

### `QuantityRefuseReason` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Min` | `0` | Smallest active quantity in the cart (default 1). Add jumps directly to Min. |
| `Max` | `1` | Largest allowed quantity (default 10). The value slot reserves width for this many digits. |

## Related

- [Number field](/arc/number-field): Numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping.
- [Tag input](/arc/tag-input): Multi-value pill token editor with Enter/comma creation and Backspace removal.
- [Shortcut recorder](/arc/shortcut-recorder): Captures keyboard modifier combinations and renders Arc Kbd keycap badges.
- [Money input](/arc/money-input): Formatted ISO 4217 currency input with currency menu, quick-add chips and range validation.
- [Phone input](/arc/phone-input): International phone input with searchable country picker, national formatting and E.164 output.

## Source

- `src/AwA.Arc.Primitives/SpecialInputs/QuantityMorph.cs`
- NuGet package: `AwAUI.Arc`
