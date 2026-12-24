---
title: "Text filter box"
summary: "Compact text filter input with a cycling string comparison operator pill (Contains, Equals, Starts, Ends, Excludes) and one-click clear."
---

<Demo name="Live service filter with operator cycling" />

## When to use

`TextFilterBox` pairs a compact text input with a clickable comparison operator pill (`Contains`, `Equals`, `Starts`, `Ends`, `Excludes`) and a conditional clear button. It captures a structured text condition without embedding table logic, and exposes `TextFilterBox.Matches(...)` for consistent ordinal case-insensitive evaluation across service catalogs, log streams, and filter panels.

- **Service and resource catalogs**: Filter microservice names or container tags using `Contains`, `StartsWith` (`Starts`), or `NotContains` (`Excludes`) without writing multiple separate inputs.
- **File and namespace browsers**: Narrow `.cs` or `.awaui` paths by prefix (`AwA.Arc`), suffix (`.awaui`), or exclusion patterns (`legacy`).
- **Stacked field-level filter bars**: Combine `TextFilterBox` with [Number filter box](/arc/number-filter-box) above a [Table](/arc/table) when users need column-specific operator control beyond global substring search.

## When not to use

- **Single global search box over an entire list**: Use [Search field](/arc/search-field) when no comparison operator selector is needed.
- **Selecting from known discrete values** (status, owner, environment): Use [Filter toolbar](/arc/filter-toolbar), [Select](/arc/select), or [Chip group](/arc/chip-group).
- **Filtering numeric values or ranges**: Use [Number filter box](/arc/number-filter-box).
- **Multi-line or free-form text editing**: Use [Input](/arc/input) or [Textarea](/arc/textarea).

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

<TextFilterBox Label="Service name"
               Placeholder="Filter services..."
               Value="@_query.Value"
               ValueChanged="@(v => _query.Value = v)"
               Operator="@_op.Value"
               OperatorChanged="@(next => _op.Value = next)" />
```

### Programmatic C# usage

```csharp
var filter = new TextFilterBox
{
    Label = "Service name",
    DefaultOperator = TextFilterOperator.StartsWith,
    DefaultValue = "AwA.Arc",
    ValueChanged = q => ApplyTextFilter(q),
    OperatorChanged = op => ApplyOperator(op),
};

// Evaluate candidate strings with the built-in helper:
bool matches = TextFilterBox.Matches(service.Name, query, op);
```

### Anatomy

1. **Field label** (`Label`): Optional `text-xs font-medium text-secondary` caption rendered above the input frame.
2. **Operator pill or filter icon** (`ShowOperator`, `data-slot="arc-text-filter-operator"`): When `ShowOperator` is `true`, displays a compact pill button cycling through `Contains` → `Equals` → `Starts` → `Ends` → `Excludes`. When `ShowOperator` is `false`, renders a static `ArcIcons.Filter` glyph instead.
3. **Text input** (`data-slot="arc-text-filter-input"`): Flex-1 input bound to `Value` / `DefaultValue` and `ValueChanged`, showing `Placeholder` (`"Filter text..."` by default).
4. **Clear button** (`data-slot="arc-text-filter-clear"`): Appears at the trailing edge whenever `value` is non-empty and `!Disabled`, clearing text back to `""` in one click while preserving the selected operator.

### Operators, operator-hidden & disabled

Configure `DefaultOperator` (or controlled `Operator`) for prefix, suffix, or exclusion matching, set `ShowOperator="false"` for simple substring matching with a filter glyph, or set `Disabled="true"` to lock the condition.

<Demo name="Operators, operator-hidden & disabled" />

```csharp
new TextFilterBox { Label = "Namespace prefix", DefaultOperator = TextFilterOperator.StartsWith, DefaultValue = "AwA.Arc" };
new TextFilterBox { Label = "Exclude pattern", DefaultOperator = TextFilterOperator.NotContains, DefaultValue = "legacy" };
new TextFilterBox { Label = "Plain match (no pill)", ShowOperator = false, DefaultValue = "tokens" };
new TextFilterBox { Label = "Locked filter", DefaultValue = "prod-*", Disabled = true };
```

### Interaction states & matching semantics

- **Controlled / uncontrolled**: Pass `Value` + `ValueChanged` (and `Operator` + `OperatorChanged`) for parent-owned state, or `DefaultValue` / `DefaultOperator` for self-managed state.
- **Disabled** (`Disabled`): Disables both the operator pill (`disabled:opacity-40`) and text input, and hides the clear button.
- **Matching rules**: `TextFilterBox.Matches` returns `true` when `needle` is null or empty, and performs `StringComparison.OrdinalIgnoreCase` checks for all five operators.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- The operator pill and clear button apply smooth color transitions (`transition-colors`) on pointer hover without shifting surrounding controls.

## Accessibility and keyboard

- **ARIA & attributes**: The clear button exposes `aria-label="Clear text filter"`; the operator pill sets `title="Operator: <Label> (click to cycle)"`; the root wrapper sets `data-operator` (`contains`, `equals`, `startswith`, `endswith`, `notcontains`).
- **Keyboard focus**: `Tab` moves sequentially through the operator pill, text input, and clear button with `focus-visible:ring-2 focus-visible:ring-focus-ring`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between the operator pill, text input, and clear button. |
| `Enter` / `Space` | Cycles the string comparison operator when focused on the operator pill, or clears text when focused on the clear button. |

## API reference

Public properties and callbacks on `TextFilterBox`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultOperator` | `TextFilterOperator` | `TextFilterOperator.Contains` | Initial uncontrolled comparison operator. |
| `DefaultValue` | `string` | `""` | Initial uncontrolled filter text. |
| `Disabled` | `bool` | `false` | Disables text editing and operator cycling. |
| `Label` | `string?` | `null` | Optional field label rendered above the filter box. |
| `Operator` | `TextFilterOperator?` | `null` | Controlled comparison operator. |
| `Placeholder` | `string` | `"Filter text..."` | Input placeholder text. |
| `ShowOperator` | `bool` | `true` | Shows the clickable operator selector pill (renders a filter icon when false). |
| `Value` | `string?` | `null` | Controlled filter text. |
| `OperatorChanged` | `Action<TextFilterOperator>?` | `null` | Invoked when the comparison operator changes. |
| `ValueChanged` | `Action<string>?` | `null` | Invoked when the filter text changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `TextFilterOperator` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Contains` | `0` | Matches when the candidate contains the needle (`OrdinalIgnoreCase`); pill label `"Contains"`. |
| `Equals` | `1` | Matches when the candidate equals the needle (`OrdinalIgnoreCase`); pill label `"Equals"`. |
| `StartsWith` | `2` | Matches when the candidate starts with the needle (`OrdinalIgnoreCase`); pill label `"Starts"`. |
| `EndsWith` | `3` | Matches when the candidate ends with the needle (`OrdinalIgnoreCase`); pill label `"Ends"`. |
| `NotContains` | `4` | Matches when the candidate does not contain the needle (`OrdinalIgnoreCase`); pill label `"Excludes"`. |

## Related

- [Number filter box](/arc/number-filter-box): Compact numeric comparison filter supporting single values and `Between` (`a..b`) ranges.
- [Filter toolbar](/arc/filter-toolbar): Active filter chips paired with a two-step `FilterMenu`, search input, and `Clear all`.
- [Table](/arc/table): Sortable data table whose string columns can be filtered via `TextFilterBox.Matches`.
- [Search field](/arc/search-field): Standalone search input without comparison operator cycling.

## Source

- `src/AwA.Arc.Tables/Tables/TextFilterBox.cs`
- NuGet package: `AwAUI.Arc`
