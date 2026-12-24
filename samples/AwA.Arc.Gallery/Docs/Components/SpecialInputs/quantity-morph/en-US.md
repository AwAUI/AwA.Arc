---
title: "Quantity morph"
summary: "Add button that morphs into a quantity stepper while keeping its trailing + icon anchored in place: rolling digits, danger trash morph at minimum, collapse to Add at zero, and spring refusal past limits."
---

<Demo name="Add to cart" />

## When to use

`QuantityMorph` is a morphing cart and item-count pill built for dense product cards, menus, and checkout lists. At quantity `0` (when `Removable` is `true`), it renders as a compact `"Add +"` pill; tapping it expands smoothly leftward into `[Minus/Trash | Rolling Qty | Plus]` while keeping the `+` button anchored directly under the user's pointer for rapid repeat taps.

- **Product cards and food-delivery menus**: save horizontal card space until an item is added, then let shoppers increment multiple times without moving their finger or cursor.
- **Line-item cart drawers**: morph the minus button into a danger-tinted trash icon when `Value == Min` and `Removable` is `true`, folding back to `"Add"` when removed to `0`.
- **Bundle and case quantities**: configure `Min`, `Max`, and `Step` (for example packs of 5 with `Removable="false"`) so minimum order quantities stay enforced and limit presses explain why with a floating note.

## When not to use

- **Typing arbitrary large numbers directly**: use [Number field](/arc/number-field) when users need to type `"125"` via keyboard instead of stepping in small increments.
- **Fine-grained continuous tuning in design panels**: use [Scrub input](/arc/scrub-input) or [Slider](/arc/slider).
- **Monetary amounts**: use [Money input](/arc/money-input) for currency formatting and minor-unit precision.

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

<QuantityMorph Name="notebook"
               Min="1"
               Max="3"
               Value="@_qty.Value"
               ValueChanged="v => _qty.Value = v" />

@code {
    readonly State<int> _qty = new(0);
}
```

### C# component

```csharp
using AwA.Arc;

var stepper = new QuantityMorph
{
    Name = "espresso shot",
    DefaultValue = 0,
    Min = 1,
    Max = 5,
    Step = 1,
    Removable = true,
    LimitMessage = (reason, limit) => reason == QuantityRefuseReason.Max
        ? $"Max {limit} shots per cup"
        : $"Minimum {limit}",
    ValueChanged = qty => Console.WriteLine($"Quantity: {qty}"),
    OnRefuse = reason => Console.WriteLine($"Refused at {reason}"),
};
```

### Anatomy

1. **Collapsed Add button** (`data-slot="arc-quantity-add"`): displayed when `Value == 0` and `Removable` is `true`, rendering `AddLabel` next to a trailing circular `+` badge.
2. **Decrease / Remove button** (`data-slot="arc-quantity-minus"`): morphs smoothly via `ArcBlurSwap` between a `Minus` icon and a danger-tinted `Trash2` icon when at `Min` with `Removable="true"`.
3. **Rolling quantity spinbutton** (`data-slot="arc-quantity-value"`): focusable `role="spinbutton"` slot whose digits roll via `ArcRollingDigits` in `Full` motion and reserve width for `Max` digits.
4. **Anchored Plus button** (`data-slot="arc-quantity-plus"`): remains pinned to the trailing edge of the pill across expand/collapse transitions.
5. **Floating limit note** (`data-slot="arc-quantity-note"`): temporary pill badge above the trailing edge (hidden from screen readers with `aria-hidden="true"`, mirrored in the polite live region) shown for 1,800 ms when a limit press is refused.

### Packs, minimum locks, and custom refusal notes

When `Removable="false"`, the pill remains expanded at `Min` (defaulting `0` initial values up to `Min`), disables removal via `Delete`/`Backspace`, and invokes `OnRefuse(QuantityRefuseReason.Min)` with a refusal impulse if stepped below `Min`. Use `Step` for pack sizes (e.g. `Min = 5`, `Max = 25`, `Step = 5`) and `LimitMessage` to customize the floating limit note.

<Demo name="Packs of five" />

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root wrapper, `Style` appends inline CSS styles, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Morphing width & anchored `+`**: expands with `ArcMotionPresets.Morph` spring physics and folds back with a critically damped close spring (`SpringSpec.FromVisual(0.28, 0.0)`), driving pill width imperatively via `SetStyleOverride` with zero per-frame DOM rebuilds.
- **Rolling digits, icon swap & limit refusal**: quantity changes roll through `ArcRollingDigits`, minus/trash icons swap via `ArcBlurSwap`, and pressing past `Min` or `Max` fires a stiff-spring horizontal velocity impulse (`VisualProps.TranslateX`).
- **Motion levels**: honors `MotionLevelOverride` or `ArcThemeManager.MotionLevel`: **Reduced** keeps blur/fade swaps without width springs or refusal kicks; **Off** snaps immediately with static digits and icons.

## Accessibility and keyboard

- **Semantic roles & ARIA**: the outer container uses `role="group"` (labeled by `Name` when set), the central slot acts as a focusable `role="spinbutton"` exposing `aria-valuenow`, `aria-valuemin`, `aria-valuemax`, and `aria-label`, and a visually hidden `aria-live="polite"` (`aria-atomic="true"`) span announces additions, removals, quantities, and limit refusals.
- **Focus continuity**: clicking Add while focused transfers focus into the `spinbutton`; removing down to `0` returns focus to the collapsed Add button.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` / `Space` (collapsed) | Activates the Add button and expands to `Min`. |
| `ArrowUp` / `ArrowRight` | Increments quantity by `Step` (or refuses at `Max`). |
| `ArrowDown` / `ArrowLeft` | Decrements quantity by `Step` (removes to `0` at `Min` when `Removable` is true). |
| `PageUp` / `PageDown` | Increments or decrements by `5 × Step`. |
| `Home` / `End` | Jumps directly to `Min` or `Max`. |
| `Delete` / `Backspace` | Removes the item (`0`) when `Removable` is true, or triggers `Min` refusal when false. |
| `Tab` / `Shift+Tab` | Moves focus into or out of the single focusable `spinbutton` (or collapsed Add button). |

## API reference

Public properties and callbacks on `QuantityMorph`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AddLabel` | `string` | `"Add"` | Label shown on the collapsed Add button. |
| `DefaultValue` | `int` | `0` | Initial quantity when uncontrolled (`0` shows the collapsed Add button when `Removable` is true). |
| `Disabled` | `bool` | `false` | Disables all buttons and keyboard stepping. |
| `Max` | `int` | `10` | Largest allowed quantity; reserves digit width for this many digits. |
| `Min` | `int` | `1` | Smallest active quantity in the cart (`Add` jumps directly to `Min`). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (`Full`, `Reduced`, `Off`). |
| `Name` | `string?` | `null` | Product name used in accessible labels and live-region announcements. |
| `Removable` | `bool` | `true` | Allows stepping or deleting down to `0` when `Min` is reached. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Control height preset: `Small` (`36px`) or `Medium` (`44px`). |
| `Step` | `int` | `1` | Quantity increment per press (`PageUp`/`PageDown` move `5 × Step`). |
| `Value` | `int?` | `null` | Controlled quantity (`0` shows the collapsed Add button). |
| `LimitMessage` | `Func<QuantityRefuseReason, int, string>?` | `null` | Custom note text displayed above the pill when a press is refused. |
| `OnRefuse` | `Action<QuantityRefuseReason>?` | `null` | Callback invoked when a press past `Min` or `Max` is refused. |
| `ValueChanged` | `Action<int>?` | `null` | Callback fired whenever the quantity changes, including `0` when removed. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Additional inline CSS styles merged onto the root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring width morph, rolling digits, icon swap, and refusal impulse. |
| `Reduced` | `1` | Reduced motion: keeps subtle swaps without spatial springs or shakes. |
| `Off` | `2` | Motion disabled: immediate state and text updates with zero animation timers. |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact 36 px pill height and 34 px stepper cells. |
| `Medium` | `1` | Default 44 px pill height and 40 px stepper cells. |
| `Large` | `2` | Falls back to the default 44 px pill geometry in `QuantityMorph`. |

### `QuantityRefuseReason` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Min` | `0` | Attempted to step or delete below `Min` while `Removable` is `false`. |
| `Max` | `1` | Attempted to increment past `Max`. |

## Related

- [Number field](/arc/number-field): Numeric stepper with +/- buttons, direct keyboard input, min/max clamping and presets.
- [Scrub input](/arc/scrub-input): Figma-style drag-to-scrub number field with arithmetic expression evaluation and unit cycling.
- [Money input](/arc/money-input): Formatted ISO 4217 currency input with currency menu, quick-add chips and range validation.
- [Slider](/arc/slider): Continuous range slider for picking an approximate value along a track.

## Source

- `src/AwA.Arc.Primitives/SpecialInputs/QuantityMorph.cs`
- NuGet package: `AwAUI.Arc`
