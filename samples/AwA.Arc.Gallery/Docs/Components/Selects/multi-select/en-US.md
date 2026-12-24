---
title: "Multi select"
summary: "Single-line multi-select with removable chips, +N overflow folding and optional live search."
---

<Demo name="Playground" />

## When to use

`MultiSelect` — Single-line multi-select with removable chips, +N overflow folding and optional live search.

- Use when you need single-line multi-select with removable chips, +N overflow folding and optional live search.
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

### Chip overflow folding (+N)

Set MaxVisibleChips = 1 in compact filter toolbars to fold additional selections into a clean +N pill.

<Demo name="Chip overflow folding (+N)" />

### Ghost variant & disabled state

Use FieldVariant.Ghost inside subtle filter strips and Disabled to show read-only assigned tags.

<Demo name="Ghost variant & disabled state" />

## Anatomy and states

### Variants and sizes

- **`ControlSize`**: `Small`, `Medium`, `Large`

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-lg`, `--arc-control-md`, `--arc-control-sm`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-expanded`, `aria-haspopup`, `aria-label`, `aria-multiselectable`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## API reference

Public properties and callbacks on `MultiSelect`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | Disables interaction. |
| `EmptyText` | `string` | `"No matches found."` | Empty-state copy shown when search matches no options. |
| `IsClearable` | `bool` | `true` | Displays a one-click clear button when non-empty. |
| `IsSearchable` | `bool` | `false` | Displays a filter input inside the dropdown. |
| `MaxVisibleChips` | `int` | `2` | Maximum chips shown before folding into +N. |
| `Placeholder` | `string` | `"Select options"` | Placeholder shown when nothing is selected. |
| `SearchPlaceholder` | `string` | `"Search..."` | Placeholder text for the search input. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Trigger size preset. |
| `Variant` | `FieldVariant` | `FieldVariant.Outline` | Trigger visual chrome. |
| `DefaultValues` | `IReadOnlyList<string>?` | `null` | Initial selected option values when uncontrolled. |
| `Options` | `IReadOnlyList<SelectOption>` | `[]` | Available options with optional descriptions and icons. |
| `Values` | `IReadOnlyList<string>?` | `null` | Controlled list of selected option values. |
| `ValuesChanged` | `Action<IReadOnlyList<string>>?` | `null` | Raised when options are toggled or cleared. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the trigger. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

### `FieldVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Outline` | `0` |  |
| `Ghost` | `1` |  |

### `SelectOption` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Primary value carried by the model. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `IsEnabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Select](/arc/select): Popover option picker with outline/ghost trigger chrome, descriptions and check indicators.
- [Combobox](/arc/combobox): Searchable dropdown picker with live filtering and keyboard selection.
- [Chip group](/arc/chip-group): Single or multi-select Arc pill filter chips with active accent fill.
- [Tree select](/arc/tree-select): Dropdown tree picker with single/multiple modes, cascading checkboxes and ancestor-preserving search.
- [Cascader](/arc/cascader): Multi-column level-by-level hierarchical picker with path display and clear button.

## Source

- `src/AwA.Arc.Primitives/Selects/MultiSelect.cs`
- NuGet package: `AwAUI.Arc`
