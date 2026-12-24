---
title: "Combobox"
summary: "Searchable dropdown picker with live filtering across labels, values, and descriptions, plus keyboard selection."
---

<Demo name="Searchable" />

## When to use

`Combobox` is a single-value dropdown picker built for catalogs that are too long to scan visually, where users already know part of the name, identifier, or description they want. Opening the trigger reveals an auto-focused search input at the top of the popover, filtering `Options` in real time as the user types.

- **Time zones, countries, or currencies** in account settings where typing `"berlin"` or `"UTC"` locates the target immediately.
- **Assignees or team owners** in CRM and ticketing forms where a long member directory needs fast filtering.
- **Framework, runtime, or SKU catalogs** where each `SelectOption` can carry both a title and a secondary `Description` matched by the search box.
- **Deployment targets and cloud regions** where disabled options stay visible in the list to show unavailable targets.

## When not to use

- **Short, fixed lists of 3–7 options**: use [Select](/arc/select) so users can scan and pick without an extra search input.
- **Choosing multiple values**: use [Multi select](/arc/multi-select) with `IsSearchable="true"`, which keeps selected tokens visible in the trigger.
- **Multi-column tables with pagination, recents, or favorites**: use [Lookup](/arc/lookup).
- **Frequently toggled inline facets**: use [Chip group](/arc/chip-group) so every option stays visible on screen.
- **Free-form text entry outside a fixed catalog**: use [Input](/arc/input).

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

<Combobox Options="_frameworks"
          Value="@_selected.Value"
          ValueChanged="v => _selected.Value = v"
          Placeholder="Select stack layer..."
          SearchPlaceholder="Filter stack..."
          EmptyText="No matching layer." />

@code {
    readonly State<string> _selected = new("arc");
    readonly SelectOption[] _frameworks =
    [
        new("arc", "AwA.Arc", "Design system primitives and motion"),
        new("ui", "AwAUI", "Retained UI runtime and Tailwind engine"),
        new("charts", "AwA.Arc.Charts", "Data visualization components"),
    ];
}
```

### Programmatic C#

```csharp
var timeZonePicker = new Combobox
{
    Options = timeZoneOptions,
    DefaultValue = "europe-berlin",
    Placeholder = "Choose time zone...",
    SearchPlaceholder = "Search city or offset...",
    EmptyText = "No time zone matches.",
    Size = ControlSize.Medium,
    ValueChanged = tz => SaveDefaultTimeZone(tz),
};
```

### Anatomy

1. **Trigger button**: A full-width `role="combobox"` button showing the selected option's optional `Icon` and `Label` (or muted `Placeholder`) alongside a `ChevronsUpDown` glyph.
2. **Search header**: Automatically focused when the popover opens, featuring a magnifying glass icon, live filter `Input` (`SearchPlaceholder`), and a one-click clear-filter button while a query is non-empty.
3. **Scrollable listbox**: Up to `max-h-60` list (`role="listbox"`) with an `ArcListHighlight` glider, `SelectOption` rows showing `Icon`, `Label`, optional `Description`, and a trailing check icon on the active selection, or `EmptyText` when no options match.

### Sizes and states

- **`ControlSize`**: `Small` (`--arc-control-sm`), `Medium` (`--arc-control-md`, default), and `Large` (`--arc-control-lg`).
- **Live filtering**: matches the trimmed search string case-insensitively against `SelectOption.Label`, `SelectOption.Value`, and `SelectOption.Description`, resetting when the popover closes.
- **Disabled options & trigger**: setting `IsEnabled = false` on a `SelectOption` renders it at 40% opacity and skips it during arrow-key navigation; setting `Disabled = true` locks the trigger at 50% opacity and closes any open popup.
- **Controlled vs. uncontrolled**: use `Value` + `ValueChanged` for external state ownership, or `DefaultValue` for self-managed state.

## Motion

- The popover panel enters and exits with `animate-arc-menu-in` and `animate-arc-menu-out`, anchored below the trigger.
- An `ArcListHighlight` glider tracks the currently highlighted option smoothly on pointer hover and keyboard stepping.
- Honors `ArcThemeManager.MotionLevel`: **Full** animates the menu surface and highlight glider, **Reduced** falls back to short crossfades, and **Off** snaps immediately.

## Accessibility and keyboard

- The trigger exposes `role="combobox"`, `aria-haspopup="listbox"`, and `aria-expanded`.
- The dropdown list carries `role="listbox"`, while each row carries `role="option"`, `aria-selected`, and `data-highlighted`.
- Opening the popover moves focus directly into the search input so users can type immediately while navigating the filtered list with arrow keys.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` / `ArrowUp` (trigger) | Opens the dropdown popover and focuses the search input. |
| Typing (search input) | Filters options by `Label`, `Value`, and `Description` in real time. |
| `ArrowDown` / `ArrowUp` (open) | Moves the active highlight to the next or previous enabled option, wrapping around ends. |
| `Enter` (open) | Commits the currently highlighted enabled option and closes the popover. |
| `Escape` (open) | Closes the popover without changing the selected value and clears the search query. |

## API reference

Public properties and callbacks on `Combobox`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Options` | `IReadOnlyList<SelectOption>` | `[]` | Searchable option list matched by `Label`, `Value`, and `Description`. |
| `Value` | `string?` | `null` | Controlled selected option value. |
| `DefaultValue` | `string` | `""` | Initial selected value when uncontrolled. |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked when an option is selected. |
| `Placeholder` | `string?` | `"Select..."` | Placeholder text displayed in the trigger when no value is selected. |
| `SearchPlaceholder` | `string?` | `"Search..."` | Placeholder text displayed inside the popover search input. |
| `EmptyText` | `string?` | `"No results found."` | Empty-state message displayed when no options match the query. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Trigger height and typography preset (`Small`, `Medium`, `Large`). |
| `Disabled` | `bool` | `false` | Disables pointer and keyboard interaction and dims the trigger. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the trigger. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact trigger height (`--arc-control-sm`) for dense toolbars. |
| `Medium` | `1` | Standard form trigger height (`--arc-control-md`). |
| `Large` | `2` | Prominent trigger height (`--arc-control-lg`). |

### `SelectOption` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Unique identifier committed to `Value` when picked. |
| `Label` | `string` | `—` | Primary option title displayed in the trigger and dropdown list. |
| `Description` | `string?` | `null` | Optional secondary line displayed under `Label` and included in search matching. |
| `Icon` | `SvgDocument?` | `null` | Optional leading icon shown in both the trigger and dropdown row. |
| `IsEnabled` | `bool` | `true` | Enables or disables picking this option; disabled items are skipped by arrow keys. |

## Related

- [Select](/arc/select): Popover option picker without search for short, fixed lists.
- [Multi select](/arc/multi-select): Single-line multi-select with removable chips, `+N` overflow folding, and optional live search.
- [Lookup](/arc/lookup): Multi-column table picker with pagination, recents, favorites, and async loading.
- [Morph select](/arc/morph-select): Grouped option selector with trailing metadata and automatic search above 8 options.
- [Chip group](/arc/chip-group): Single or multi-select Arc pill filter chips with active accent fill.

## Source

- `src/AwA.Arc.Primitives/Selects/Combobox.cs`
- NuGet package: `AwAUI.Arc`
