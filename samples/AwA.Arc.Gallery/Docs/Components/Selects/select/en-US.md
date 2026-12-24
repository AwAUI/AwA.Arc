---
title: "Select"
summary: "Popover option picker with outline/ghost trigger chrome, descriptions and check indicators."
---

<Demo name="Playground" />

## When to use

`Select` — Popover option picker with outline/ghost trigger chrome, descriptions and check indicators.

- Use for choosing one option from a compact list.
- Use when the option set is too large or visually repetitive for radio cards.
- **Constrained option lists**: choose from known categories, roles, statuses, or hierarchical taxonomies without free-text typos.
- **Multi-value filtering**: combine tags, teams, or attributes in a compact single-line trigger or dual-pane shuttle control.

## When not to use

- Use radio-group or radio-cards for a small set that benefits from always-visible choices, multi-select for multiple values, and combobox-style search controls when filtering is central.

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

<FormItem Label="Region" Description="Where your workspace data is stored.">
    <Select Options="_regions" Placeholder="Select a region" />
</FormItem>

@code {
    readonly SelectOption[] _regions =
    [
        new("na", "North America", "12 ms · Primary cluster", ArcIcons.Globe),
        new("eu", "Europe", "28 ms · GDPR compliant", ArcIcons.Server),
        new("apac", "Asia Pacific", "64 ms · Edge replica", ArcIcons.Cloud),
    ];
}
```

## Examples

### Variant

Borderless Ghost triggers sit quietly inside table headers and filter toolbars until hovered or opened.

<Demo name="Variant" />

### Sizes & Disabled

Small, Medium, and Large heights alongside a locked disabled Select and disabled option rows.

<Demo name="Sizes & Disabled" />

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

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-lg`, `--arc-control-md`, `--arc-control-sm`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Arc dropdown select control backed by PopoverPrimitive with keyboard and click selection.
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

Public properties and callbacks on `Select`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `string` | `""` | Initial selected value when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables opening the dropdown and dims the trigger. |
| `Placeholder` | `string?` | `"Select an option..."` | Muted trigger hint shown when no option is selected. |
| `Size` | `ControlSize` | `Medium` | Trigger height and typography scale. |
| `Value` | `string?` | `null` | Controlled selected option value. |
| `Variant` | `FieldVariant` | `Outline` | Trigger chrome: Outline or Ghost. |
| `Options` | `IReadOnlyList<SelectOption>` | `[]` | Option records with Value, Label, Description, Icon, and IsEnabled. |
| `ValueChanged` | `Action<string>?` | `null` | Callback fired when the user picks an option. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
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

- [Combobox](/arc/combobox): Searchable dropdown picker with live filtering and keyboard selection.
- [Chip group](/arc/chip-group): Single or multi-select Arc pill filter chips with active accent fill.
- [Multi select](/arc/multi-select): Single-line multi-select with removable chips, +N overflow folding and optional live search.
- [Tree select](/arc/tree-select): Dropdown tree picker with single/multiple modes, cascading checkboxes and ancestor-preserving search.
- [Cascader](/arc/cascader): Multi-column level-by-level hierarchical picker with path display and clear button.

## Source

- `src/AwA.Arc.Primitives/Selects/Select.cs`
- NuGet package: `AwAUI.Arc`
