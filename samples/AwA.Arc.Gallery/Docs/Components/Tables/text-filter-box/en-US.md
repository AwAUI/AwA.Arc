---
title: "Text filter box"
summary: "Compact text filter input with cycling string comparison operator pill."
---

<Demo name="Live service filter with operator cycling" />

## When to use

`TextFilterBox` — Compact text filter input with cycling string comparison operator pill.

- Use when you need compact text filter input with cycling string comparison operator pill.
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

### Operators, operator-hidden & disabled

Configure default string comparison operators or hide the operator pill for simple substring inputs.

<Demo name="Operators, operator-hidden & disabled" />

## Anatomy and states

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

## API reference

Public properties and callbacks on `TextFilterBox`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultOperator` | `TextFilterOperator` | `TextFilterOperator.Contains` | Initial uncontrolled operator (default Contains). |
| `DefaultValue` | `string` | `""` | Initial uncontrolled filter text. |
| `Disabled` | `bool` | `false` | Disables interaction. |
| `Label` | `string?` | `null` | Optional field label rendered above the filter box. |
| `Operator` | `TextFilterOperator?` | `null` | Controlled comparison operator. |
| `Placeholder` | `string` | `"Filter text..."` | Input placeholder text. |
| `ShowOperator` | `bool` | `true` | Shows the clickable operator selector pill. |
| `Value` | `string?` | `null` | Controlled filter text. |
| `OperatorChanged` | `Action<TextFilterOperator>?` | `null` | Invoked when the operator changes. |
| `ValueChanged` | `Action<string>?` | `null` | Invoked when the filter text changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `TextFilterOperator` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Contains` | `0` |  |
| `Equals` | `1` |  |
| `StartsWith` | `2` |  |
| `EndsWith` | `3` |  |
| `NotContains` | `4` |  |

## Related

- [Table](/arc/table): Sortable data table with smooth FLIP row reordering, column alignment, striping, hover highlight and row selection.
- [Tree table](/arc/tree-table): Hierarchical collapsible data table with smooth FLIP sorting, row selection and keyboard navigation.
- [Reorderable list](/arc/reorderable-list): Drag-and-drop and keyboard reorderable list with grip handles and move controls.
- [Filter toolbar](/arc/filter-toolbar): Active filter chips paired with a two-step FilterMenu, search input and Clear all.
- [Number filter box](/arc/number-filter-box): Numeric comparison filter supporting single values and Between (a..b) ranges.

## Source

- `src/AwA.Arc.Tables/Tables/TextFilterBox.cs`
- NuGet package: `AwAUI.Arc`
