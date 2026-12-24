---
title: "Scrub input"
summary: "Figma-style drag-to-scrub inspector number field with Shift/Alt step scaling, double-click reset, arithmetic expression evaluation, and unit cycling."
---

<Demo name="Interactive Transform Inspector" />

## When to use

`ScrubInput` is a compact numeric inspector field whose `Label` doubles as a horizontal drag handle (`cursor-ew-resize`). Users drag the label sideways to scrub a value smoothly in real time—holding `Shift` (`×10`) or `Alt` (`×0.1`) for coarse or fine precision—double-click the label to restore `ResetValue`, or click into the editor to type exact values and arithmetic expressions such as `320/2` or `(100-24)/2`.

- **Design and layout inspectors**: adjust `X`, `Y`, `W`, `H`, corner radius, and rotation (`Minimum="0"`, `Maximum="360"`, `IsWrapping="true"`) with live `ValueChanged` updates and settled `OnCommit` telemetry.
- **Settings with switchable units**: supply `Units` (`["px", "%", "rem"]`) so clicking the unit suffix cycles units or typing `50%` switches units automatically.
- **Thresholds, ratios, and percentages**: configure `Mode` (`NumberFieldMode.Percentage` or `NumberFieldMode.Ratio`) alongside `Presets` chips and `AllowZero` / `AllowNegative` constraints.
- **Theme and token editors**: drive live preview updates from `ValueChanged` while persisting expensive document saves only when `OnCommit` fires.

## When not to use

- **Form quantities adjusted with +/- buttons**: use [Number field](/arc/number-field) for cart counts, team seat limits, or checkout forms where visible step buttons are expected.
- **Relative position along a visible range**: use [Slider](/arc/slider) when seeing the full min-to-max track matters more than exact numeric precision.
- **Monetary amounts**: use [Money input](/arc/money-input) for ISO 4217 currency formatting, grouping, and integer minor units.
- **Tabular numeric grids**: use [Data grid](/arc/data-grid) or [Spreadsheet](/arc/spreadsheet) for rows and columns of figures rather than inspector fields.
- **Non-numeric strings**: use [Input](/arc/input) for identifiers, labels, or URLs.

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

<ScrubInput Label="W"
            Value="@_width.Value"
            ValueChanged="v => _width.Value = v"
            Minimum="40"
            Maximum="360"
            Unit="px"
            ResetValue="180" />

@code {
    readonly State<double> _width = new(180);
}
```

### C# component

```csharp
using AwA.Arc;

var padding = new ScrubInput
{
    Label = "Pad",
    DefaultValue = 24,
    Minimum = 0,
    Maximum = 200,
    Step = 1,
    PixelsPerStep = 4,
    Units = ["px", "%", "rem"],
    DefaultUnit = "px",
    ResetValue = 16,
    OnCommit = (val, source) => Console.WriteLine($"Committed {val} via {source}"),
};
```

### Anatomy

1. **Drag handle label** (`data-slot="arc-scrub-handle"`): pointer-captured button with `cursor-ew-resize`. Dragging horizontally scrubs by `Step` per `PixelsPerStep` pixels; double-clicking within 400 ms resets to `ResetValue` and fires `OnCommit(..., ScrubInputChangeSource.Reset)`.
2. **Modifier pill badge** (`data-slot="arc-scrub-modifier"`): floating `"×10"` (`Shift`) or `"×0.1"` (`Alt`) badge rendered above the shell while scrubbing with a modifier key held.
3. **Numeric & expression editor** (`data-slot="arc-scrub-input-control"`): right-aligned `tabular-nums` input that evaluates expressions via `ScrubExpression.Evaluate` on `Enter` or blur.
4. **Unit slot / cycle button** (`data-slot="arc-scrub-unit"`): static unit text when a single unit applies, or an interactive button cycling through `Units` when multiple units are supplied.
5. **Preset chips** (`data-slot="arc-scrub-presets"`): optional row of quick-value pills beneath the shell when `Presets` is configured.

### Arithmetic expressions & cycling units

`ScrubExpression.Evaluate` supports `+`, `-`, `*`, `/`, parentheses `(...)`, `×`/`x`/`÷`/`−`, decimal commas (`1,5em`), and unit suffixes (including `deg` / `°` aliasing). Typing an unknown unit, malformed syntax, or dividing by zero keeps the previous value and triggers a 900 ms danger border and shake (`data-invalid="true"`). `ValueChanged` emits continuously during drags, whereas `OnCommit` fires when a drag settles (`>= 3 px`), an edit commits, an arrow key steps, or a double-click resets.

<Demo name="Cycling units & commit telemetry" />

### Sizes & disabled state

`Size` switches between compact `ControlSize.Small` (`32 px` height, `text-xs`) and `ControlSize.Medium` (`38 px` height, `13 px` text). Setting `Disabled="true"` dims the shell to 50% opacity on `SurfaceMuted` and blocks dragging, typing, and unit cycling.

<Demo name="Sizes & disabled state" />

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the outer shell, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Invalid entry shake**: rejected expressions or negative/zero policy violations apply `border-danger animate-arc-limit-shake` for 900 ms before clearing automatically.
- **Active scrub ring**: dragging the label applies `border-accent ring-2 ring-focus-ring` and highlights the handle in the accent color.
- **Motion levels**: honors `ArcThemeManager.MotionLevel` for border/focus transitions and shake keyframe animations.

## Accessibility and keyboard

- **ARIA attributes**: sets `aria-label="{Label} drag handle"` on the handle button, `aria-label="{Label}"` on the numeric input, and `aria-label="Switch unit"` on the multi-unit toggle button.
- **Keyboard stepping**: supports `Shift` (`×10`) and `Alt` (`×0.1`) scaling directly on `ArrowUp`/`ArrowDown` in addition to pointer drags.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowUp` / `ArrowDown` | Steps the value by `+Step` or `-Step` and fires `OnCommit(..., Key)`. |
| `Shift` + `ArrowUp` / `ArrowDown` | Steps by `10 × Step`. |
| `Alt` + `ArrowUp` / `ArrowDown` | Steps by `0.1 × Step`. |
| `Enter` | Evaluates and commits the typed number or expression (`OnCommit(..., Type)`). |
| `Escape` | Discards the unsubmitted text draft and restores the current formatted value. |
| `Tab` / `Shift+Tab` | Moves focus between the drag handle, numeric input, unit button (if multi-unit), and presets. |

## API reference

Public properties and callbacks on `ScrubInput`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowNegative` | `bool` | `true` | When false, clamps or refuses negative values. |
| `AllowZero` | `bool` | `true` | When false, forbids zero values and skips over zero while scrubbing or stepping. |
| `DefaultUnit` | `string` | `""` | Initial unit suffix when uncontrolled. |
| `DefaultValue` | `double` | `0` | Initial numeric value when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables dragging, typing, stepping, and unit cycling. |
| `IsWrapping` | `bool` | `false` | Wraps modulo `[Minimum, Maximum]` when both bounds are finite (ideal for `0..360°`). |
| `Label` | `string` | `"X"` | Draggable handle label (double-click resets to `ResetValue`). |
| `Maximum` | `double` | `Infinity` | Upper numeric bound. |
| `Minimum` | `double` | `-Infinity` | Lower numeric bound. |
| `Mode` | `NumberFieldMode` | `NumberFieldMode.Number` | Interpretation mode: `Number`, `Percentage`, or `Ratio`. |
| `PixelsPerStep` | `double` | `4` | Horizontal drag pixels required per `Step`. |
| `Precision` | `int?` | `null` | Optional explicit decimal precision for rounding and display. |
| `ResetValue` | `double` | `0` | Value restored when double-clicking the label handle. |
| `RoundingMode` | `MidpointRounding` | `MidpointRounding.AwayFromZero` | Rounding strategy applied when rounding values. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Size preset (`Small` or `Medium`). |
| `Step` | `double` | `1` | Base increment per arrow key or scrub step. |
| `Unit` | `string?` | `null` | Controlled unit suffix (e.g. `"px"`, `"%"`, `"°"`). |
| `Value` | `double?` | `null` | Controlled numeric value. |
| `Presets` | `IReadOnlyList<double>?` | `null` | Optional quick-value preset chips rendered beneath the scrub field. |
| `Units` | `IReadOnlyList<string>?` | `null` | Optional list of cycleable units (e.g. `["px", "%", "rem"]`). |
| `OnCommit` | `Action<double, ScrubInputChangeSource>?` | `null` | Fires when a scrub drag, typed expression, key step, or reset settles. |
| `UnitChanged` | `Action<string>?` | `null` | Callback invoked when the active unit changes. |
| `ValueChanged` | `Action<double>?` | `null` | Callback invoked on every value change (including live scrub frames). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact 32 px inspector row height with `text-xs` typography. |
| `Medium` | `1` | Default 38 px inspector row height with `13 px` typography. |
| `Large` | `2` | Uses the default 38 px inspector row geometry in `ScrubInput`. |

### `NumberFieldMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Number` | `0` | Plain numeric value with optional unit suffix. |
| `Percentage` | `1` | Percentage points (e.g. value `25` displays as `25 %`). |
| `Ratio` | `2` | Decimal ratio (e.g. stored value `0.25` displays as `25 %`; entering `50` stores `0.5`). |

### `ScrubInputChangeSource` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Programmatic` | `0` | Value was updated via a preset click or programmatic assignment. |
| `Scrub` | `1` | User dragged the label handle horizontally (`>= 3 px`). |
| `Type` | `2` | User committed a typed number or arithmetic expression via `Enter` or blur. |
| `Key` | `3` | User stepped the value using `ArrowUp` or `ArrowDown`. |
| `Reset` | `4` | User double-clicked the label handle to restore `ResetValue`. |

## Related

- [Number field](/arc/number-field): Numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping.
- [Slider](/arc/slider): Visual track slider for adjusting a value across a bounded range.
- [Quantity morph](/arc/quantity-morph): Add button that grows into a quantity stepper while its plus stays under your finger.
- [Money input](/arc/money-input): Formatted ISO 4217 currency input with currency menu, quick-add chips and range validation.
- [Data grid](/arc/data-grid): Virtualized tabular grid for large collections of numeric rows.

## Source

- `src/AwA.Arc.Primitives/SpecialInputs/ScrubInput.cs`
- NuGet package: `AwAUI.Arc`
