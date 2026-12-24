---
title: "Cascader"
summary: "Multi-column level-by-level hierarchical picker with path display and clear button."
---

<Demo name="Playground" />

## When to use

`Cascader` — Multi-column level-by-level hierarchical picker with path display and clear button.

- Use when you need multi-column level-by-level hierarchical picker with path display and clear button.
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

## Examples

### Hover expand & parent-selectable branches

Set ExpandTrigger = Hover to browse levels smoothly, or LeafOnly = false to allow selecting continent/country scopes.

<Demo name="Hover expand & parent-selectable branches" />

### Custom separator & disabled state

Customize PathSeparator to match breadcrumb typography.

<Demo name="Custom separator & disabled state" />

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

- Clicking (or hovering) a parent opens its children in the next column to the right; supports LeafOnly, ShowFullPath, IsClearable, and keyboard navigation.
- **ARIA attributes**: `aria-expanded`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Responsive**: Clicking (or hovering) a parent opens its children in the next column to the right; supports LeafOnly, ShowFullPath, IsClearable, and keyboard navigation.

## API reference

Public properties and callbacks on `Cascader`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `string` | `""` | Initial selected value when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables interaction. |
| `ExpandTrigger` | `CascaderExpandTrigger` | `Click` | Expand child columns on Click or Hover. |
| `IsClearable` | `bool` | `true` | Shows a clear button while a selection exists (default true). |
| `LeafOnly` | `bool` | `true` | Requires selecting a leaf node before committing. |
| `PathSeparator` | `string` | `" / "` | Separator between labels when ShowFullPath is true. |
| `Placeholder` | `string` | `"Select an option"` | Placeholder displayed when nothing is selected. |
| `ShowFullPath` | `bool` | `true` | Displays the full path in the trigger (default true), or only the selected node label. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Trigger size preset. |
| `Value` | `string?` | `null` | Controlled selected node value. |
| `Options` | `IReadOnlyList<CascaderOption>` | `[]` | Hierarchical options tree. |
| `SelectedPathChanged` | `Action<IReadOnlyList<CascaderOption>>?` | `null` | Raised with the full path from root to selected node. |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked when the selected value changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the trigger. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `CascaderExpandTrigger` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Click` | `0` |  |
| `Hover` | `1` |  |

### `CascaderOption` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Controlled selected node value. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `IsEnabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Children` | `IReadOnlyList<CascaderOption>?` | `—` | Collection data supplied by the consuming application. |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

## Related

- [Select](/arc/select): Popover option picker with outline/ghost trigger chrome, descriptions and check indicators.
- [Combobox](/arc/combobox): Searchable dropdown picker with live filtering and keyboard selection.
- [Chip group](/arc/chip-group): Single or multi-select Arc pill filter chips with active accent fill.
- [Multi select](/arc/multi-select): Single-line multi-select with removable chips, +N overflow folding and optional live search.
- [Tree select](/arc/tree-select): Dropdown tree picker with single/multiple modes, cascading checkboxes and ancestor-preserving search.

## Source

- `src/AwA.Arc.Primitives/Selects/Cascader.cs`
- NuGet package: `AwAUI.Arc`
