---
title: "Multi select"
summary: "Single-line multi-select dropdown displaying removable chips, +N overflow folding, clear-all button, and optional live search."
---

<Demo name="Playground" />

## When to use

`MultiSelect` lets users pick multiple values from a predefined list inside a compact trigger that stays single-line friendly. Selected options appear inside the trigger as removable chips in selection order, overflow beyond `MaxVisibleChips` folds cleanly into a `"+N"` pill, and the popover menu remains open while toggling items so multiple choices take one visit.

- **Issue labels and ticket tags** in trackers where labels (`Bug`, `Billing`, `Urgent`) must come from a controlled team taxonomy.
- **Alert notification channels** (`Email`, `Slack`, `PagerDuty`) in observability rules where every active destination is visible at a glance.
- **Filter toolbars for tables and queues**: combine assignees, environments, or regions without expanding vertical toolbar height.
- **Searchable multi-value catalogs**: enable `IsSearchable="true"` when choosing multiple cities, repositories, or teams from a long list.

## When not to use

- **Every option should stay visible on screen for one-click toggling**: use [Chip group](/arc/chip-group).
- **Users type and invent their own free-text tags**: use [Tag input](/arc/tag-input).
- **Only one option may be chosen**: use [Select](/arc/select) for short lists or [Combobox](/arc/combobox) for searchable catalogs.
- **Dual-pane bulk transfer with select-all**: use [Transfer box](/arc/transfer-box).
- **Hierarchical tree checkboxes**: use [Tree select](/arc/tree-select).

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

<MultiSelect Options="_channels"
             Values="@_selected.Value"
             ValuesChanged="next => _selected.Value = next"
             IsSearchable="true"
             MaxVisibleChips="2"
             Placeholder="Pick channels..." />

@code {
    readonly State<IReadOnlyList<string>> _selected = new((IReadOnlyList<string>)["email", "slack"]);
    readonly SelectOption[] _channels =
    [
        new("email", "Email", "Send incident digest"),
        new("slack", "Slack", "Post to #ops-alerts"),
        new("pagerduty", "PagerDuty", "Page on-call engineer"),
        new("sms", "SMS", "Disabled on sandbox", IsEnabled: false),
    ];
}
```

### Programmatic C#

```csharp
var labelPicker = new MultiSelect
{
    Options = labels,
    DefaultValues = ["bug", "docs"],
    MaxVisibleChips = 1,
    IsSearchable = true,
    SearchPlaceholder = "Filter labels...",
    EmptyText = "No matching labels.",
    Size = ControlSize.Medium,
    Variant = FieldVariant.Outline,
    ValuesChanged = next => UpdateFilters(next),
};
```

### Anatomy

1. **Trigger**: A `role="combobox"` container styled by `FieldVariant` and `ControlSize`, displaying either muted `Placeholder`, removable selection chips (`max-w-[140px]`), an optional `"+N"` overflow pill, a one-click clear button (`IsClearable`), and a rotating chevron.
2. **Search bar** (when `IsSearchable` is `true`): Auto-focused filter input at the top of the popover matching `Label`, `Value`, and `Description` case-insensitively.
3. **Multi-select listbox**: A `role="listbox"` (`aria-multiselectable="true"`, `max-h-60`) list with an `ArcListHighlight` glider, checkbox indicators, optional two-line `Description`, and `EmptyText` fallback.

### Chip overflow folding (+N)

`MaxVisibleChips` (default `2`) caps how many removable chips render inline inside the trigger before remaining selections fold into an accent `"+N"` badge. Set `MaxVisibleChips="1"` in narrow filter bars or `MaxVisibleChips="0"` to display only the count badge while keeping the full selection editable inside the dropdown.

<Demo name="Chip overflow folding (+N)" />

### Ghost variant & disabled state

Set `Variant = FieldVariant.Ghost` to drop the resting border and background fill for subtle placement inside table headers or inline filter strips—hover, focus, and open states still highlight cleanly. Set `Disabled = true` to lock the trigger at 50% opacity and hide individual chip remove and clear buttons while keeping assigned tags readable.

<Demo name="Ghost variant & disabled state" />

### Sizes and state ownership

- **`ControlSize`**: `Small` (`--arc-control-sm`), `Medium` (`--arc-control-md`, default), and `Large` (`--arc-control-lg`).
- **Controlled vs. uncontrolled**: pass `Values` + `ValuesChanged` for external state ownership, or `DefaultValues` for self-managed state. Selected values preserve pick order.

## Motion

- The popover animates open and closed via `animate-arc-menu-in` and `animate-arc-menu-out`, and the trigger chevron rotates (`arc-chevron`) to match open state.
- An `ArcListHighlight` glider tracks pointer hover and focus across option rows while checkboxes transition cleanly on toggle.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays menu and glider transitions, **Reduced** uses short crossfades, and **Off** updates immediately.

## Accessibility and keyboard

- The trigger carries `role="combobox"`, `aria-haspopup="listbox"`, `aria-expanded`, and `data-state`.
- Each inline chip remove button carries a descriptive `aria-label` (`"Remove {Label}"`), and the clear button is labeled `"Clear selection"`.
- The dropdown list exposes `role="listbox"` and `aria-multiselectable="true"`, with `role="option"` and `aria-selected` on each item.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` / `Space` / `ArrowDown` (trigger) | Opens the multi-select dropdown popover (and focuses the search input when `IsSearchable` is true). |
| `Escape` (open) | Closes the dropdown popover and clears the search query. |
| `Tab` / `Shift+Tab` | Moves focus between removable chip buttons, the clear button, and open option rows. |

## API reference

Public properties and callbacks on `MultiSelect`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Options` | `IReadOnlyList<SelectOption>` | `[]` | Available options with optional `Description`, `Icon`, and `IsEnabled`. |
| `Values` | `IReadOnlyList<string>?` | `null` | Controlled list of selected option values. |
| `DefaultValues` | `IReadOnlyList<string>?` | `null` | Initial selected option values when uncontrolled. |
| `ValuesChanged` | `Action<IReadOnlyList<string>>?` | `null` | Callback invoked when options are toggled or cleared. |
| `Placeholder` | `string` | `"Select options"` | Placeholder text shown when no options are selected. |
| `MaxVisibleChips` | `int` | `2` | Maximum chips rendered in the trigger before folding excess items into `+N`. |
| `IsSearchable` | `bool` | `false` | Displays a live filter input at the top of the dropdown popover. |
| `SearchPlaceholder` | `string` | `"Search..."` | Placeholder text inside the dropdown search input. |
| `EmptyText` | `string` | `"No matches found."` | Empty-state message shown when search yields no matching options. |
| `IsClearable` | `bool` | `true` | Shows a one-click clear-all button while one or more options are selected. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Trigger height preset (`Small`, `Medium`, `Large`). |
| `Variant` | `FieldVariant` | `FieldVariant.Outline` | Trigger visual style (`Outline` or `Ghost`). |
| `Disabled` | `bool` | `false` | Disables interaction, hides remove/clear buttons, and dims the trigger. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the trigger. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact trigger height (`--arc-control-sm`) for dense toolbars. |
| `Medium` | `1` | Standard form trigger height (`--arc-control-md`). |
| `Large` | `2` | Prominent trigger height (`--arc-control-lg`). |

### `FieldVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Outline` | `0` | Standard bordered surface trigger for forms and inspectors. |
| `Ghost` | `1` | Borderless transparent trigger at rest for toolbars and table headers, filling on hover or open. |

### `SelectOption` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Unique option value stored in `Values`. |
| `Label` | `string` | `—` | Display text rendered inside chips and dropdown rows. |
| `Description` | `string?` | `null` | Optional secondary description shown beneath `Label` in the dropdown. |
| `Icon` | `SvgDocument?` | `null` | Optional icon attached to the option descriptor. |
| `IsEnabled` | `bool` | `true` | Enables or disables toggling this option. |

## Related

- [Chip group](/arc/chip-group): Flat pill filter chips keeping every option visible on screen.
- [Tag input](/arc/tag-input): Free-text tag composer for user-created tags.
- [Select](/arc/select): Single-option popover picker with outline/ghost trigger chrome.
- [Combobox](/arc/combobox): Single-option searchable dropdown picker.
- [Tree select](/arc/tree-select): Hierarchical dropdown picker with cascading checkboxes and `+N` chips.

## Source

- `src/AwA.Arc.Primitives/Selects/MultiSelect.cs`
- NuGet package: `AwAUI.Arc`
