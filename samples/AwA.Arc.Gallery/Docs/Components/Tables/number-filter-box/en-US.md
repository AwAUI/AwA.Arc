---
title: "Number filter box"
summary: "Compact numeric comparison filter with a cycling operator pill (=, ≠, >, ≥, <, ≤, a..b), dual Between range inputs, unit suffix, and reset."
---

<Demo name="Live latency filter with Between range" />

## When to use

`NumberFilterBox` provides a compact filter input tailored for numeric thresholds and ranges. It pairs a clickable comparison operator pill (`=`, `≥`, `≤`, `>`, `<`, `a..b`, `≠`) with one or two numeric inputs (automatically switching to min/max inputs in `Between` mode), an optional trailing unit suffix (`ms`, `USD`, `%`, `Mbps`), and a one-click clear button. It includes `NumberFilterBox.Matches(...)` so view models or filter pipelines can evaluate rows consistently without duplicating comparison logic.

- **Service latency and SLA filtering**: Filter endpoint telemetry by `P95 latency` in milliseconds using `GreaterThanOrEqual` (`≥`) or a `Between` (`a..b`) window.
- **Order, invoice, and pricing queries**: Constrain product or billing tables by minimum/maximum amount (`Order amount ≥ 150 USD`) alongside [Text filter box](/arc/text-filter-box) controls.
- **Error budget and quota alerts**: Set upper-bound thresholds (`Error budget < 1.5 %`) with clear trailing unit labels.

## When not to use

- **Quick discrete facet chips above a table**: Use [Filter toolbar](/arc/filter-toolbar) or [Chip group](/arc/chip-group) when users pick from pre-defined buckets rather than typing numbers.
- **Visual range scrubbing with continuous tick marks**: Use [Slider](/arc/slider) when dragging a bounded range thumb fits better than typing exact numeric values.
- **Entering a plain numeric field in a record editor**: Use [Number field](/arc/number-field) when there is no comparison operator needed.
- **Filtering string fields**: Use [Text filter box](/arc/text-filter-box).

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and table controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcTablesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<NumberFilterBox Label="P95 latency"
                 Operator="@_op.Value"
                 OperatorChanged="@(next => _op.Value = next)"
                 Value="@_minLatency.Value"
                 ValueChanged="@(v => _minLatency.Value = v)"
                 UpperValue="@_maxLatency.Value"
                 UpperValueChanged="@(v => _maxLatency.Value = v)"
                 Unit="ms" />
```

### Programmatic C# usage

```csharp
var filterBox = new NumberFilterBox
{
    Label = "P95 latency",
    DefaultOperator = NumberFilterOperator.Between,
    Value = 25,
    UpperValue = 180,
    Unit = "ms",
    ValueChanged = min => UpdateRange(min, currentMax),
    UpperValueChanged = max => UpdateRange(currentMin, max),
    OperatorChanged = op => UpdateOperator(op),
};

// Evaluate candidate values with the built-in helper:
bool passes = NumberFilterBox.Matches(endpoint.P95Ms, op, minVal, maxVal);
```

### Anatomy

1. **Field label** (`Label`): Optional `text-xs font-medium text-secondary` caption rendered above the control frame.
2. **Operator pill** (`data-slot="arc-number-filter-operator"`): Compact `tabular-nums` button displaying `=`, `≠`, `>`, `≥`, `<`, `≤`, or `a..b`. Clicking cycles through `Equals` → `GreaterThanOrEqual` → `LessThanOrEqual` → `GreaterThan` → `LessThan` → `Between` → `NotEquals`.
3. **Primary numeric input** (`data-slot="arc-number-filter-input"`): Parses invariant floating-point numbers (`Value` / `ValueChanged`); displays `Placeholder` (`"Value"` by default, or `"Min"` in `Between` mode).
4. **Range separator & upper input** (`data-slot="arc-number-filter-upper"`): Rendered when `Operator == NumberFilterOperator.Between`, separated by an en dash (`–`) with `UpperPlaceholder` (`"Max"` by default) bound to `UpperValue` / `UpperValueChanged`.
5. **Unit suffix & clear button** (`Unit`, `data-slot="arc-number-filter-clear"`): Optional trailing unit label (e.g., `ms`, `USD`, `%`) followed by an `X` clear button whenever either input contains text and `!Disabled`.

### Single-bound operators & units

Pair `DefaultOperator` (or controlled `Operator`) with `Unit` suffixes such as `ms`, `USD`, `%`, or `Mbps` for financial and SLA threshold queries, or set `Disabled="true"` to lock a fixed port or policy bound.

<Demo name="Single-bound operators & units" />

```csharp
new NumberFilterBox { Label = "Order amount", DefaultOperator = NumberFilterOperator.GreaterThanOrEqual, Value = 150, Unit = "USD" };
new NumberFilterBox { Label = "Error budget", DefaultOperator = NumberFilterOperator.LessThan, Value = 1.5, Unit = "%" };
new NumberFilterBox { Label = "Bandwidth window", DefaultOperator = NumberFilterOperator.Between, Value = 100, UpperValue = 800, Unit = "Mbps" };
```

### Interaction states

- **Focus-within ring**: Focusing either numeric input highlights the outer frame with `border-accent` and `ring-2 ring-focus-ring`.
- **Disabled** (`Disabled`): Disables operator cycling, text input, and hides the clear action while dimming the operator pill (`disabled:opacity-40`).
- **Evaluation semantics**: `NumberFilterBox.Matches` returns `true` when `value` is `null` (or both bounds are `null` in `Between` mode), uses `1e-9` tolerance for floating-point `Equals`/`NotEquals`, and treats either bound in `Between` as optional (open-ended min or max).

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- The operator pill and clear trigger apply smooth color transitions (`transition-colors`) on hover and active press without shifting input widths.

## Accessibility and keyboard

- **ARIA & attributes**: The clear button sets `aria-label="Clear number filter"`; the operator button exposes a `title` tooltip (`"Operator: <Op> (click to cycle)"`); the root wrapper exposes `data-operator` for styling and testing hooks.
- **Keyboard focus**: `Tab` moves cleanly between the operator pill, primary input, optional upper bound input, and clear button with `focus-visible:ring-2 focus-visible:ring-focus-ring`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus across the operator pill, numeric input(s), and clear button. |
| `Enter` / `Space` | Cycles the comparison operator when focused on the operator pill, or clears values when focused on the clear button. |

## API reference

Public properties and callbacks on `NumberFilterBox`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultOperator` | `NumberFilterOperator` | `NumberFilterOperator.GreaterThanOrEqual` | Initial uncontrolled comparison operator. |
| `Disabled` | `bool` | `false` | Disables numeric editing and operator cycling. |
| `Label` | `string?` | `null` | Optional label rendered above the filter box. |
| `Operator` | `NumberFilterOperator?` | `null` | Controlled comparison operator. |
| `Placeholder` | `string` | `"Value"` | Placeholder for the primary input (replaced by `"Min"` in `Between` mode). |
| `Unit` | `string?` | `null` | Trailing unit suffix displayed inside the input frame (e.g., `"ms"`, `"USD"`, `"%"`). |
| `UpperPlaceholder` | `string` | `"Max"` | Placeholder for the upper bound input in `Between` mode. |
| `UpperValue` | `double?` | `null` | Upper bound numeric value used when `Operator` is `Between`. |
| `Value` | `double?` | `null` | Primary numeric value (or lower bound when `Operator` is `Between`). |
| `OperatorChanged` | `Action<NumberFilterOperator>?` | `null` | Invoked when the comparison operator changes. |
| `UpperValueChanged` | `Action<double?>?` | `null` | Invoked when the upper bound changes in `Between` mode. |
| `ValueChanged` | `Action<double?>?` | `null` | Invoked when the primary numeric value changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `NumberFilterOperator` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Equals` | `0` | Matches values equal to `Value` (`=`, within `1e-9` floating-point tolerance). |
| `NotEquals` | `1` | Matches values not equal to `Value` (`≠`). |
| `GreaterThan` | `2` | Matches values strictly greater than `Value` (`>`). |
| `GreaterThanOrEqual` | `3` | Matches values greater than or equal to `Value` (`≥`). |
| `LessThan` | `4` | Matches values strictly less than `Value` (`<`). |
| `LessThanOrEqual` | `5` | Matches values less than or equal to `Value` (`≤`). |
| `Between` | `6` | Matches values within the inclusive `[Value, UpperValue]` range (`a..b`); either bound may be omitted. |

## Related

- [Text filter box](/arc/text-filter-box): Compact text filter input with cycling string comparison operator pill.
- [Filter toolbar](/arc/filter-toolbar): Active filter chips paired with a two-step `FilterMenu`, search input, and `Clear all`.
- [Table](/arc/table): Sortable data table whose rows can be filtered with `NumberFilterBox.Matches`.
- [Number field](/arc/number-field): Plain numeric input for record forms without comparison operators.
- [Slider](/arc/slider): Visual range control for bounded continuous scrubbing.

## Source

- `src/AwA.Arc.Tables/Tables/NumberFilterBox.cs`
- NuGet package: `AwAUI.Arc`
