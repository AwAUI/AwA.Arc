---
title: "Transfer box"
summary: "Dual-pane shuttle box with select-all checkboxes, filtering and move/move-all controls."
---

<Demo name="Playground" />

## When to use

`TransferBox` — Dual-pane shuttle box with select-all checkboxes, filtering and move/move-all controls.

- Use when you need dual-pane shuttle box with select-all checkboxes, filtering and move/move-all controls.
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

### Disabled items & minimal shuttle

Lock mandatory items via IsEnabled = false and omit search when lists are short.

<Demo name="Disabled items & minimal shuttle" />

## Anatomy and states

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `TransferBox`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | Disables interaction. |
| `EmptyText` | `string` | `"No items"` | Empty text when a pane has no items. |
| `IsMoveAllVisible` | `bool` | `false` | Shows "Move all" buttons alongside move-selected buttons. |
| `IsSearchable` | `bool` | `false` | Shows a search input under each pane header. |
| `IsSelectAllVisible` | `bool` | `true` | Shows a select-all checkbox in each pane header (default true). |
| `SearchPlaceholder` | `string` | `"Search..."` | Placeholder for pane search inputs. |
| `SourceHeader` | `string` | `"Available"` | Title of the left pane (default "Available"). |
| `TargetHeader` | `string` | `"Selected"` | Title of the right pane (default "Selected"). |
| `DefaultTargetKeys` | `IReadOnlyList<string>?` | `null` | Initial keys in the target pane when uncontrolled. |
| `Items` | `IReadOnlyList<TransferBoxItem>` | `[]` | All transferable items with Key, Label, Description, and IsEnabled. |
| `TargetKeys` | `IReadOnlyList<string>?` | `null` | Controlled keys currently placed in the right (target) pane. |
| `OnTransfer` | `Action<TransferBoxDirection, IReadOnlyList<string>>?` | `null` | Reports direction and moved keys. |
| `TargetKeysChanged` | `Action<IReadOnlyList<string>>?` | `null` | Raised whenever items move between panes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `TransferBoxDirection` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `ToTarget` | `0` |  |
| `ToSource` | `1` |  |

### `TransferBoxItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `IsEnabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Select](/arc/select): Popover option picker with outline/ghost trigger chrome, descriptions and check indicators.
- [Combobox](/arc/combobox): Searchable dropdown picker with live filtering and keyboard selection.
- [Chip group](/arc/chip-group): Single or multi-select Arc pill filter chips with active accent fill.
- [Multi select](/arc/multi-select): Single-line multi-select with removable chips, +N overflow folding and optional live search.
- [Tree select](/arc/tree-select): Dropdown tree picker with single/multiple modes, cascading checkboxes and ancestor-preserving search.

## Source

- `src/AwA.Arc.Primitives/Selects/TransferBox.cs`
- NuGet package: `AwAUI.Arc`
