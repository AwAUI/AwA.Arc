---
title: "Filter toolbar"
summary: "Active filter chips paired with a two-step FilterMenu, inline search box, trailing actions, and Clear all reset."
---

<Demo name="Live issue table powered by FilterToolbar" />

## When to use

`FilterToolbar` sits above a [Table](/arc/table), [Tree table](/arc/tree-table), or list view to keep active facets visible as removable chips alongside a two-step `Add filter` menu, an inline search input, trailing page actions, and a conditional `Clear all` control. It replaces scattered dropdowns with a single, consistent exploration bar.

- **Faceted order and issue lists**: Filter engineering issues or fulfillment orders by status, priority, environment, or owner, showing active constraints like `Status: Open` as pill chips that clear individually or all at once.
- **Incident and ticket queues**: Keep current triage slices explicit when sharing screenshots or switching shifts, combining structured `FilterField` pills with live keyword search.
- **Billing and audit tables**: Pair filter chips with trailing `Actions` such as an `Export CSV` or `Refresh` button aligned to the end of the toolbar.
- **Chip-only filtering headers**: Set `ShowSearch="false"` when a dataset only needs structured facet selection without a free-text search box.

## When not to use

- **A small fixed set of mutually exclusive or multi-toggle views** (such as All / Open / Closed): Use [Chip group](/arc/chip-group) or [Segmented control](/arc/segmented-control) so every option stays visible without opening a menu.
- **Free-text search without structured facets**: Use [Search field](/arc/search-field) directly rather than wrapping a solo search box in a toolbar.
- **Typed string or numeric comparison operators** (such as `StartsWith`, `NotContains`, or `Between a..b`): Use [Text filter box](/arc/text-filter-box) or [Number filter box](/arc/number-filter-box).
- **Picking one or many values inside a record form**: Use [Select](/arc/select), [Combobox](/arc/combobox), or [Multi-select](/arc/multi-select); `FilterToolbar` narrows a collection view rather than editing a field on a record.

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

<FilterToolbar Fields="@_fields"
               ActiveFilters="@_activeFilters.Value"
               FiltersChanged="@(next => _activeFilters.Value = next)"
               SearchQuery="@_query.Value"
               SearchQueryChanged="@(q => _query.Value = q)"
               SearchPlaceholder="Search issues..." />
```

### Programmatic C# usage

```csharp
var toolbar = new FilterToolbar
{
    Fields =
    [
        new FilterField("status", "Status",
        [
            new FilterOption("open", "Open", Hint: "14"),
            new FilterOption("closed", "Closed", Hint: "38"),
        ], ArcIcons.CircleDot),
        new FilterField("env", "Environment",
        [
            new FilterOption("prod", "Production"),
            new FilterOption("staging", "Staging"),
        ], ArcIcons.Server),
    ],
    DefaultActiveFilters = [new FilterChip("status", "Status", "Open")],
    FiltersChanged = chips => ApplyFilterChips(chips),
    SearchQueryChanged = q => ApplySearch(q),
};
```

### Anatomy

1. **Inline search box** (`ShowSearch`, `SearchQuery`, `SearchPlaceholder`, `data-slot="arc-filter-toolbar-search"`): A `w-52` pill input with a `Search` glyph and a conditional clear button (`data-slot="arc-filter-toolbar-clear-search"`) when non-empty.
2. **Two-step `FilterMenu`** (`Fields`, `AddFilterLabel`): Rendered whenever `Fields` is non-empty. Clicking the trigger opens a floating `w-56` menu panel (`data-slot="arc-filter-menu-panel"`) with inline search (`Filter fields...` / `Filter <field>...`), field rows with optional icons and chevrons, a back header (`data-slot="arc-filter-menu-back"`), and option rows with optional `Hint` counts and checkmarks on already-applied values.
3. **Active filter chips** (`ActiveFilters` / `DefaultActiveFilters`, `data-slot="arc-filter-chip"`): Pill badges showing `Label` and `: Value` (or `Label` alone when `Value` is null or empty) plus a dedicated remove button (`data-slot="arc-filter-chip-remove"`). Selecting a new option for an existing `FilterField.Id` replaces the previous chip for that field automatically.
4. **Clear all button** (`ClearAllLabel`, `data-slot="arc-filter-toolbar-clear"`): Appears automatically whenever at least one chip is active or `SearchQuery` is non-empty, clearing both chips and search text in one click.
5. **Trailing actions** (`Actions`): Right-aligned (`ml-auto`) slot for secondary buttons such as CSV export or view toggles.

### Custom actions & standalone FilterMenu

Pass any `NodeList` to `Actions` to append export or view controls at the trailing end of the toolbar, or set `ShowSearch="false"` for chip-only filtering. You can also instantiate `FilterMenu` standalone outside `FilterToolbar` with `OnSelectFilter` to place the two-step picker in a custom header.

<Demo name="Custom actions & standalone FilterMenu" />

```csharp
new FilterToolbar
{
    ShowSearch = false,
    DefaultActiveFilters = [new("env", "Environment", "Production")],
    Fields =
    [
        new("env", "Environment", [new("prod", "Production", "12"), new("staging", "Staging", "4")], ArcIcons.Server),
        new("region", "Region", [new("us", "us-east-1", "9"), new("eu", "eu-west-1", "7")], ArcIcons.Globe),
    ],
    Actions =
    [
        new Button
        {
            Size = ControlSize.Small,
            Variant = ButtonVariant.Secondary,
            OnClick = _ => ExportCsv(),
            Children = [new Text("Export CSV")],
        },
    ],
};
```

### Controlled vs. uncontrolled state

- **Controlled**: Supply `ActiveFilters` + `FiltersChanged` and `SearchQuery` + `SearchQueryChanged` when a parent view or state container owns the filtered query and shares it with a `Table` below.
- **Uncontrolled**: Supply `DefaultActiveFilters` and omit `ActiveFilters` and `SearchQuery` when `FilterToolbar` manages its own chip list and search query internally while notifying listeners via callbacks.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Horizontal FLIP chip glide**: When chips are added or removed, surviving chips and the `Clear all` button capture their horizontal rects and glide smoothly to their new slots using `ArcMotionPresets.Smooth` (`SpringSolver`) without full DOM teardown.
- **Chip and menu transitions**: Newly inserted chips pop in with `animate-arc-pop-in`, the `FilterMenu` panel enters with `animate-arc-menu-in`, and stepping between fields and options plays `animate-arc-tab-next` / `animate-arc-tab-prev`.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring glide and entry animations, **Reduced** falls back to short transitions without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: The root toolbar carries `role="toolbar"` with `aria-label="Filters"`; the two-step picker uses `role="menu"` and `role="menuitem"` on field and option rows.
- **ARIA attributes**: The `Add filter` trigger exposes `aria-haspopup="menu"` and `aria-expanded`; each chip remove button carries `aria-label="Remove <Chip.Text>"`; clear-search uses `aria-label="Clear search"`.
- **Keyboard dismissal**: Pressing `Escape` inside the `FilterMenu` search box closes the menu immediately.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus across the inline search input, `Add filter` trigger, chip remove buttons, `Clear all`, and trailing actions. |
| `Enter` / `Space` | Opens or closes `FilterMenu` on the trigger, selects a field or option, or activates a chip remove / `Clear all` button. |
| `Escape` | Closes the open `FilterMenu` panel when focused inside its search input. |

## API reference

Public properties and callbacks on `FilterToolbar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AddFilterLabel` | `string` | `"Add filter"` | Label for the Add filter trigger. |
| `ClearAllLabel` | `string` | `"Clear all"` | Label for the Clear all button. |
| `Disabled` | `bool` | `false` | Disables the search box, Add filter trigger, chip removal, and Clear all button. |
| `SearchPlaceholder` | `string` | `"Search..."` | Placeholder for the inline search input. |
| `SearchQuery` | `string?` | `null` | Controlled search text. |
| `ShowSearch` | `bool` | `true` | Shows the inline search input when true. |
| `ActiveFilters` | `IReadOnlyList<FilterChip>?` | `null` | Controlled list of applied filter chips. |
| `DefaultActiveFilters` | `IReadOnlyList<FilterChip>?` | `null` | Initial active filter chips in uncontrolled mode. |
| `Fields` | `IReadOnlyList<FilterField>` | `[]` | Filterable fields available inside the two-step Add filter menu. |
| `Actions` | `NodeList?` | `null` | Trailing toolbar action nodes aligned to the right end of the bar. |
| `FiltersChanged` | `Action<IReadOnlyList<FilterChip>>?` | `null` | Raised when chips are added, replaced, removed, or cleared. |
| `SearchQueryChanged` | `Action<string>?` | `null` | Invoked when the inline search query changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `FilterChip` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Field identifier; adding a chip with an existing `Id` replaces the prior chip for that field. |
| `Label` | `string` | `—` | Human-readable field label shown before the colon on the chip. |
| `Value` | `string?` | `null` | Selected option display text; when null or empty, only `Label` is shown. |
| `Text` | `string` | `—` | Computed formatted display text (`"Label: Value"` or `"Label"`). |

### `FilterField` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable field identifier shared with produced `FilterChip.Id` values. |
| `Label` | `string` | `—` | Display label shown in the first step of `FilterMenu` and in the back header. |
| `Options` | `IReadOnlyList<FilterOption>` | `—` | Selectable option list shown in the second step of `FilterMenu`. |
| `Icon` | `SvgDocument?` | `null` | Optional leading icon rendered beside the field label in the menu. |

### `FilterOption` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Underlying option value emitted in `data-value` and used as fallback display text. |
| `Label` | `string?` | `null` | Optional human-friendly display label overriding `Value` in the UI and chip. |
| `Hint` | `string?` | `null` | Optional trailing hint text (such as an item count) aligned right in the menu row. |
| `Icon` | `SvgDocument?` | `null` | Optional leading icon rendered beside the option label. |
| `Text` | `string` | `—` | Computed display text (`Label` when non-empty, otherwise `Value`). |

### `FilterMenu` (component)

Standalone two-step filter picker component used internally by `FilterToolbar` and available directly for custom toolbars:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Fields` | `IReadOnlyList<FilterField>` | `[]` | Filterable field definitions shown in step one. |
| `ActiveFilters` | `IReadOnlyList<FilterChip>?` | `null` | Currently applied chips used to show active checkmarks in step two. |
| `TriggerLabel` | `string` | `"Add filter"` | Trigger button text. |
| `OnSelectFilter` | `Action<FilterChip>?` | `null` | Invoked with the chosen `FilterChip` when an option is picked. |
| `Disabled` | `bool` | `false` | Disables the trigger button. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the menu root wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Table](/arc/table): Sortable data table commonly paired beneath `FilterToolbar`.
- [Tree table](/arc/tree-table): Hierarchical data table with built-in ancestor-preserving search.
- [Text filter box](/arc/text-filter-box): Compact text filter input with cycling string comparison operator pill.
- [Number filter box](/arc/number-filter-box): Numeric comparison filter supporting single values and `Between` (`a..b`) ranges.
- [Chip group](/arc/chip-group): Fixed inline toggle chips for simple single-click view switching.

## Source

- `src/AwA.Arc.Tables/Tables/FilterToolbar.cs`
- NuGet package: `AwAUI.Arc`
