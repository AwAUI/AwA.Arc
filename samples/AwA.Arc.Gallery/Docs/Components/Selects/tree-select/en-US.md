---
title: "Tree select"
summary: "Dropdown tree picker with single/multiple modes, cascading checkboxes and ancestor-preserving search."
---

<Demo name="Cascading multi-select organization tree" />

## When to use

`TreeSelect` — Dropdown tree picker with single/multiple modes, cascading checkboxes and ancestor-preserving search.

- Use when you need dropdown tree picker with single/multiple modes, cascading checkboxes and ancestor-preserving search.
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

### Single selection, LeafOnly & ShowFullPath

Require selecting a leaf node and format the trigger as the full ancestor breadcrumb path.

<Demo name="Single selection, LeafOnly & ShowFullPath" />

### Check strategy comparison & disabled

Switch CheckStrategy between Leaves, Parents (collapses fully checked subtrees), and All.

<Demo name="Check strategy comparison & disabled" />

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

- Arc tree select: dropdown over a collapsible hierarchy supporting single selection (with optional LeafOnly and ShowFullPath) or multi-select with cascading three-state checkboxes (`aria-checked` true/mixed/false), async lazy loading with loading/error states, search match highlight & scroll-to-match positioning, and full tree keyboard navigation.
- **ARIA attributes**: `aria-checked`, `aria-expanded`, `aria-label`, `aria-level`, `aria-multiselectable`, `aria-posinset`, `aria-selected`, `aria-setsize`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## API reference

Public properties and callbacks on `TreeSelect`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CheckStrategy` | `TreeSelectCheckStrategy` | `Leaves` | Leaves, Parents, or All reporting in Multiple mode. |
| `DefaultValue` | `string` | `""` | Default selected value when uncontrolled (Single mode). |
| `Disabled` | `bool` | `false` | Disables interaction. |
| `ExpandDepth` | `int` | `1` | Initial auto-expand depth (0 = collapsed, 1 = roots open, -1 = expand all). |
| `IsClearable` | `bool` | `true` | Shows a clear button when a selection exists (default true). |
| `IsSearchable` | `bool` | `true` | Enables ancestor-preserving tree filtering. |
| `LeafOnly` | `bool` | `false` | Restricts selection in Single mode to leaf nodes. |
| `MaxVisibleChips` | `int` | `2` | Maximum chips shown in Multiple mode before folding into "+N". |
| `PathSeparator` | `string` | `" / "` | Separator placed between path segments when ShowFullPath is true. |
| `Placeholder` | `string` | `"Select an option"` | Placeholder displayed when nothing is selected. |
| `SearchPlaceholder` | `string` | `"Search tree..."` | Search input placeholder. |
| `SelectionMode` | `TreeSelectMode` | `Single` | Single or Multiple cascading checkbox mode. |
| `ShowFullPath` | `bool` | `false` | Displays the joined ancestor path in Single mode. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Control height preset. |
| `Value` | `string?` | `null` | Controlled selected node value (Single mode). |
| `DefaultValues` | `IReadOnlyList<string>?` | `null` | Default selected values when uncontrolled (Multiple mode). |
| `Nodes` | `IReadOnlyList<TreeSelectNode>` | `[]` | Root hierarchical tree nodes. |
| `Values` | `IReadOnlyList<string>?` | `null` | Controlled selected node values (Multiple mode). |
| `LoadChildrenAsync` | `Func<TreeSelectNode, CancellationToken, Task<IReadOnlyList<TreeSelectNode>>>?` | `null` | Optional async lazy loader invoked when expanding a node with HasChildren. |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked when the single selected value changes. |
| `ValuesChanged` | `Action<IReadOnlyList<string>>?` | `null` | Callback invoked when the multi-selected values change. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the trigger. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

### `TreeSelectCheckStrategy` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Leaves` | `0` | Reports only checked leaf nodes. |
| `Parents` | `1` | Reports a fully checked parent in place of its subtree. |
| `All` | `2` | Reports every fully checked node (parents and leaves). |

### `TreeSelectMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Single` | `0` | Clicking a node selects it and closes the dropdown. |
| `Multiple` | `1` | Every row shows a three-state checkbox; checking a parent checks its enabled descendants. |

### `TreeSelectNode` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Controlled selected node value (Single mode). |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `IsEnabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Children` | `IReadOnlyList<TreeSelectNode>?` | `—` | Collection data supplied by the consuming application. |
| `HasChildren` | `bool` | `—` | When true, marks this node as expandable for async lazy loading even when Children is initially empty. |

## Related

- [Select](/arc/select): Popover option picker with outline/ghost trigger chrome, descriptions and check indicators.
- [Combobox](/arc/combobox): Searchable dropdown picker with live filtering and keyboard selection.
- [Chip group](/arc/chip-group): Single or multi-select Arc pill filter chips with active accent fill.
- [Multi select](/arc/multi-select): Single-line multi-select with removable chips, +N overflow folding and optional live search.
- [Cascader](/arc/cascader): Multi-column level-by-level hierarchical picker with path display and clear button.

## Source

- `src/AwA.Arc.Primitives/Selects/TreeSelect.cs`
- NuGet package: `AwAUI.Arc`
