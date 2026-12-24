---
title: "Morph select"
summary: "Grouped option selector with icons, trailing metadata and automatic search."
---

<Demo name="Grouped AI model selector" />

## When to use

`MorphSelect` — Grouped option selector with icons, trailing metadata and automatic search.

- Use when you need grouped option selector with icons, trailing metadata and automatic search.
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

### Compact toolbar alignment

Use Size = Small and PanelAlignment = End when placing MorphSelect at the right edge of a dense editor bar.

<Demo name="Compact toolbar alignment" />

### Forced search & disabled

Enable SearchMode = On for fast keyboard filtering even on shorter lists, or lock with Disabled.

<Demo name="Forced search & disabled" />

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

## Motion

- Arc morph select: a compact trigger that morphs smoothly into a floating option surface with grouped sections, icons, trailing metadata, automatic search for long lists, and keyboard navigation.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Arc morph select: a compact trigger that morphs smoothly into a floating option surface with grouped sections, icons, trailing metadata, automatic search for long lists, and keyboard navigation.
- **ARIA attributes**: `aria-expanded`, `aria-haspopup`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## API reference

Public properties and callbacks on `MorphSelect`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `string` | `""` | Initial selected value when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables interaction. |
| `Label` | `string?` | `null` | Optional label shown above the trigger. |
| `PanelAlignment` | `MorphSelectAlignment` | `Start` | Horizontal anchor alignment (Start or End). |
| `PanelWidth` | `double` | `272` | Minimum expanded surface width in logical pixels. |
| `Placeholder` | `string` | `"Select"` | Placeholder shown when nothing is selected. |
| `SearchMode` | `MorphSelectSearchMode` | `Auto` | Auto (>8 options), On, or Off. |
| `SearchPlaceholder` | `string` | `"Search..."` | Placeholder for the search input. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Trigger size preset. |
| `Value` | `string?` | `null` | Controlled selected option value. |
| `Options` | `IReadOnlyList<MorphSelectOption>` | `[]` | Options with optional Group, Meta, Icon, and IsEnabled. |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked when the selected value changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the trigger. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

### `MorphSelectAlignment` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Start` | `0` |  |
| `End` | `1` |  |

### `MorphSelectOption` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Controlled selected option value. |
| `Label` | `string` | `—` | Optional label shown above the trigger. |
| `Group` | `string?` | `—` | Text data supplied by the consuming application. |
| `Meta` | `string?` | `—` | Text data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `IsEnabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `MorphSelectSearchMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | Automatically shows search when there are more than 8 options. |
| `On` | `1` |  |
| `Off` | `2` |  |

## Related

- [Select](/arc/select): Popover option picker with outline/ghost trigger chrome, descriptions and check indicators.
- [Combobox](/arc/combobox): Searchable dropdown picker with live filtering and keyboard selection.
- [Chip group](/arc/chip-group): Single or multi-select Arc pill filter chips with active accent fill.
- [Multi select](/arc/multi-select): Single-line multi-select with removable chips, +N overflow folding and optional live search.
- [Tree select](/arc/tree-select): Dropdown tree picker with single/multiple modes, cascading checkboxes and ancestor-preserving search.

## Source

- `src/AwA.Arc.Primitives/Selects/MorphSelect.cs`
- NuGet package: `AwAUI.Arc`
