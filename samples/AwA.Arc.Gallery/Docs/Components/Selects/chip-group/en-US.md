---
title: "Chip group"
summary: "Single or multi-select Arc pill filter chips with active accent fill."
---

<Demo name="Filter chips" />

## When to use

`ChipGroup` — Single or multi-select Arc pill filter chips with active accent fill.

- Use when you need single or multi-select Arc pill filter chips with active accent fill.
- **Constrained option lists**: choose from known categories, roles, statuses, or hierarchical taxonomies without free-text typos.
- **Multi-value filtering**: combine tags, teams, or attributes in a compact single-line trigger or dual-pane shuttle control.
- **Large searchable catalogs**: locate records rapidly across long or multi-column lists with live keyboard filtering.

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

<ChipGroup Multiple="true"
           Options="_categories"
           Values="@_selected.Value"
           ValuesChanged="next => _selected.Value = next" />

@code {
    readonly State<IReadOnlyList<string>> _selected = new((IReadOnlyList<string>)["ui", "motion"]);
    readonly ChipOption[] _categories =
    [
        new("ui", "Components", ArcIcons.Layers),
        new("motion", "Motion", ArcIcons.Sparkles),
        new("tokens", "Tokens", ArcIcons.Palette),
        new("charts", "Charts", ArcIcons.ChartBar),
    ];
}
```

## Examples

### Single choice

Set Multiple = false for exclusive status filtering.

<Demo name="Single choice" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-control-sm`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `ChipGroup`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Multiple` | `bool` | `false` | Enables multi-selection via Values/ValuesChanged when true. |
| `Value` | `string?` | `null` | Current value controlled by the component. |
| `Options` | `IReadOnlyList<ChipOption>` | `[]` | Pill descriptors (Value, Label, Icon, IsEnabled). |
| `Values` | `IReadOnlyList<string>?` | `null` | Collection or structured values data consumed by the component. |
| `ValueChanged` | `Action<string>?` | `null` | Invoked after value changes; inspect the delegate signature for the updated value or event payload. |
| `ValuesChanged` | `Action<IReadOnlyList<string>>?` | `null` | Invoked after values changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the chip container. |

## Supporting types

### `ChipOption` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Primary value carried by the model. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `IsEnabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Select](/arc/select): Popover option picker with outline/ghost trigger chrome, descriptions and check indicators.
- [Combobox](/arc/combobox): Searchable dropdown picker with live filtering and keyboard selection.
- [Multi select](/arc/multi-select): Single-line multi-select with removable chips, +N overflow folding and optional live search.
- [Tree select](/arc/tree-select): Dropdown tree picker with single/multiple modes, cascading checkboxes and ancestor-preserving search.
- [Cascader](/arc/cascader): Multi-column level-by-level hierarchical picker with path display and clear button.

## Source

- `src/AwA.Arc.Primitives/Selects/ChipGroup.cs`
- NuGet package: `AwAUI.Arc`
