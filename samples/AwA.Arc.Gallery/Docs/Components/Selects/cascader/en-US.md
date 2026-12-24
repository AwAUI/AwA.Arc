---
title: "Cascader"
summary: "Multi-column level-by-level hierarchical picker with path display, hover or click expansion, and clear button."
---

<Demo name="Playground" />

## When to use

`Cascader` picks one node from a fixed hierarchy level by level. Opening the trigger displays the first column of root options; choosing a parent expands its children in a new column to the right, and selecting a terminal node commits the value and displays the path in the trigger. Use it when the hierarchy has two to five predictable levels and users benefit from seeing sibling choices at every level side by side.

- **Province, city, and district selectors** in address or shipping forms where three geographical levels combine into a single location identifier.
- **Product catalog taxonomies** in merchandising tools such as `"Electronics / Phones / Smartphones"`.
- **Organization and team routing** in admin consoles where a user narrows down from division to department and squad in one control.
- **Multi-tier classification pickers** in support or asset tools where every level has a small, scannable list of siblings.

## When not to use

- **Deep trees or searchable branches**: use [Tree select](/arc/tree-select) when users need ancestor-preserving search, lazy-loaded children, or multi-select checkboxes.
- **A single flat list of options**: use [Select](/arc/select) for short lists or [Combobox](/arc/combobox) when users type to filter a long catalog.
- **Multiple selections across a flat set**: use [Multi select](/arc/multi-select) or [Chip group](/arc/chip-group).
- **An inline page tree that stays visible**: use [Tree view](/arc/tree-view) rather than a dropdown menu.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc

<Cascader Options="_regions"
          Value="@_region.Value"
          ValueChanged="v => _region.Value = v"
          Placeholder="Select a region..."
          PathSeparator=" / " />

@code {
    readonly State<string> _region = new("us-ca-sf");
    readonly CascaderOption[] _regions =
    [
        new("na", "North America", Children:
        [
            new("us", "United States", Children:
            [
                new("us-ca-sf", "San Francisco"),
                new("us-ny-nyc", "New York"),
            ]),
        ]),
        new("eu", "Europe", Children:
        [
            new("de", "Germany", Children:
            [
                new("de-be", "Berlin"),
            ]),
        ]),
    ];
}
```

### Programmatic C#

```csharp
var cascader = new Cascader
{
    Options = regions,
    DefaultValue = "us-ca-sf",
    ExpandTrigger = CascaderExpandTrigger.Hover,
    LeafOnly = false,
    ShowFullPath = true,
    PathSeparator = " › ",
    Size = ControlSize.Medium,
    ValueChanged = code => Console.WriteLine($"Selected code: {code}"),
    SelectedPathChanged = path => Console.WriteLine(string.Join(" / ", path.Select(n => n.Label))),
};
```

### Anatomy

1. **Trigger**: A full-width combo box button (`min-w-[200px]`) displaying the formatted selection or `Placeholder`, an optional clear button (`IsClearable`), and a rotating chevron indicator.
2. **Columns row**: A horizontal popover surface (`rounded-[20px]`) divided by vertical hairlines. Each active level adds a scrollable column (`min-w-[168px]`, `max-h-[280px]`) to the right.
3. **Option rows**: Minimum 34 px tall rows with an animated gliding highlight (`ArcListHighlight`), right chevrons for parent branches, and a check icon on the committed node.

### Hover expand & parent-selectable branches

By default (`ExpandTrigger = CascaderExpandTrigger.Click` and `LeafOnly = true`), clicking a parent opens its children column without committing a value until a leaf is clicked. Set `ExpandTrigger = CascaderExpandTrigger.Hover` to reveal child columns as the pointer moves across parent rows, or set `LeafOnly = false` to let users select intermediate parent nodes while keeping the menu open to drill deeper.

<Demo name="Hover expand & parent-selectable branches" />

### Custom separator & disabled state

When `ShowFullPath` is `true` (the default), the trigger joins every label along `SelectedPath` with `PathSeparator` (`" / "` by default). Set `ShowFullPath = false` to show only the chosen node's own label, or customize `PathSeparator` (for example `" › "` or `" → "`) to match breadcrumb styling. Individual `CascaderOption` entries can set `IsEnabled = false` to prevent expansion or selection, and setting `Disabled = true` locks the entire trigger at 50% opacity.

<Demo name="Custom separator & disabled state" />

### Sizes and states

- **`ControlSize`**: `Small`, `Medium` (default), `Large` — maps directly to Arc's `--arc-control-sm`, `--arc-control-md`, and `--arc-control-lg` trigger heights.
- **Controlled vs. uncontrolled**: pass `Value` + `ValueChanged` for external state ownership, or `DefaultValue` for self-managed state. `SelectedPathChanged` fires with the resolved `IReadOnlyList<CascaderOption>` trail whenever the value changes.
- **Clearable**: when `IsClearable` is `true` (default) and a selection exists, an `X` icon button clears the value and active trail without opening the menu.

## Motion

- The floating column surface animates open and closed (`animate-arc-menu-in` / `animate-arc-menu-out`), while the trigger chevron rotates smoothly (`arc-chevron`) to reflect expanded state.
- Each level column maintains its own `ArcListHighlight` glider that slides smoothly across enabled rows as the pointer or focus moves.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/glider and popover transitions, **Reduced** replaces spatial motion with quick fades, and **Off** updates immediately.

## Accessibility and keyboard

- The trigger renders with `role="combobox"`, `aria-expanded`, and `data-state` (`"open"` or `"closed"`).
- Each option row uses `role="option"` and `aria-selected`, with disabled nodes marked `disabled`.
- Provide a descriptive `aria-label` via `Rest` when `Cascader` is used without an external field label.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` / `Space` / `ArrowDown` | Opens the cascader column popover when closed (preserving the current selection trail). |
| `Escape` | Closes the open popover and resets column highlights. |
| `Tab` / `Shift+Tab` | Moves focus between option buttons inside open columns or out of the control. |

## API reference

Public properties and callbacks on `Cascader`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Options` | `IReadOnlyList<CascaderOption>` | `[]` | Root hierarchical options displayed in the first column. |
| `Value` | `string?` | `null` | Controlled selected node value. |
| `DefaultValue` | `string` | `""` | Initial selected value when uncontrolled. |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked when the selected value changes. |
| `SelectedPathChanged` | `Action<IReadOnlyList<CascaderOption>>?` | `null` | Raised with the full option path from root to selected node. |
| `LeafOnly` | `bool` | `true` | When true, only leaf nodes commit a selection; parent nodes expand their children column. |
| `ExpandTrigger` | `CascaderExpandTrigger` | `CascaderExpandTrigger.Click` | Determines whether parent branches expand on `Click` or `Hover`. |
| `ShowFullPath` | `bool` | `true` | Displays the full joined path in the trigger, or only the selected node label when false. |
| `PathSeparator` | `string` | `" / "` | Separator string placed between labels when `ShowFullPath` is true. |
| `IsClearable` | `bool` | `true` | Shows a clear button in the trigger while a selection exists. |
| `Placeholder` | `string` | `"Select an option"` | Placeholder text displayed when nothing is selected. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Trigger height and padding preset (`Small`, `Medium`, `Large`). |
| `Disabled` | `bool` | `false` | Disables pointer and keyboard interaction and dims the trigger. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the trigger. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `CascaderExpandTrigger` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Click` | `0` | Expands child columns when the user clicks a parent option. |
| `Hover` | `1` | Expands child columns automatically when the pointer hovers over a parent option. |

### `CascaderOption` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Unique node identifier committed to `Value` when selected. |
| `Label` | `string` | `—` | Display text rendered in the column option and trigger path. |
| `IsEnabled` | `bool` | `true` | Enables or disables selecting and expanding this node. |
| `Children` | `IReadOnlyList<CascaderOption>?` | `null` | Optional nested child options rendered in the next column to the right. |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact trigger height (`--arc-control-sm`) for dense toolbars. |
| `Medium` | `1` | Standard form trigger height (`--arc-control-md`). |
| `Large` | `2` | Prominent trigger height (`--arc-control-lg`) for hero inputs. |

## Related

- [Tree select](/arc/tree-select): Dropdown tree picker with single/multiple modes, cascading checkboxes, and ancestor-preserving search.
- [Select](/arc/select): Single-level popover option picker with outline/ghost trigger chrome and descriptions.
- [Combobox](/arc/combobox): Single-level searchable dropdown picker with live filtering.
- [Multi select](/arc/multi-select): Single-line multi-select with removable chips and `+N` overflow folding.
- [Chip group](/arc/chip-group): Single or multi-select Arc pill filter chips with active accent fill.

## Source

- `src/AwA.Arc.Primitives/Selects/Cascader.cs`
- NuGet package: `AwAUI.Arc`
