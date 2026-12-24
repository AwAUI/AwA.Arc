---
title: "Number filter box"
summary: "Numeric comparison filter supporting single values and Between (a..b) ranges."
---

<Demo name="Live latency filter with Between range" />

## When to use

`NumberFilterBox` — Numeric comparison filter supporting single values and Between (a..b) ranges.

- Use when you need numeric comparison filter supporting single values and Between (a..b) ranges.
- **Structured record browsers**: present logs, invoices, users, or hierarchical trees with sortable columns and row selection.
- **Filtered exploration bars**: combine search inputs with typed text/numeric operator pills and removable filter chips.
- **Developer and inspector views**: display formatted code blocks, collapsible JSON payloads, or reorderable priority lists.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcTablesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Single-bound operators & units

Pair with units such as ms, USD, or % for financial and SLA threshold queries.

<Demo name="Single-bound operators & units" />

## Anatomy and states

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `NumberFilterBox`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultOperator` | `NumberFilterOperator` | `NumberFilterOperator.GreaterThanOrEqual` | Initial uncontrolled operator (default GreaterThanOrEqual). |
| `Disabled` | `bool` | `false` | Disables editing and operator cycling. |
| `Label` | `string?` | `null` | Optional label rendered above the filter box. |
| `Operator` | `NumberFilterOperator?` | `null` | Controlled comparison operator. |
| `Placeholder` | `string` | `"Value"` | Placeholder for the primary input. |
| `Unit` | `string?` | `null` | Trailing unit suffix displayed inside the numeric input. |
| `UpperPlaceholder` | `string` | `"Max"` | Placeholder for the upper bound input in Between mode. |
| `UpperValue` | `double?` | `null` | Upper bound numeric value used when Operator is Between. |
| `Value` | `double?` | `null` | Primary numeric value (or minimum bound when Between). |
| `OperatorChanged` | `Action<NumberFilterOperator>?` | `null` | Invoked when the comparison operator changes. |
| `UpperValueChanged` | `Action<double?>?` | `null` | Invoked when the upper bound changes in Between mode. |
| `ValueChanged` | `Action<double?>?` | `null` | Invoked when the primary value changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `NumberFilterOperator` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Equals` | `0` |  |
| `NotEquals` | `1` |  |
| `GreaterThan` | `2` |  |
| `GreaterThanOrEqual` | `3` |  |
| `LessThan` | `4` |  |
| `LessThanOrEqual` | `5` |  |
| `Between` | `6` |  |

## Related

- [Table](/arc/table): Sortable data table with smooth FLIP row reordering, column alignment, striping, hover highlight and row selection.
- [Tree table](/arc/tree-table): Hierarchical collapsible data table with smooth FLIP sorting, row selection and keyboard navigation.
- [Reorderable list](/arc/reorderable-list): Drag-and-drop and keyboard reorderable list with grip handles and move controls.
- [Filter toolbar](/arc/filter-toolbar): Active filter chips paired with a two-step FilterMenu, search input and Clear all.
- [Text filter box](/arc/text-filter-box): Compact text filter input with cycling string comparison operator pill.

## Source

- `src/AwA.Arc.Tables/Tables/NumberFilterBox.cs`
- NuGet package: `AwAUI.Arc`
