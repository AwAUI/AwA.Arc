---
title: "Transfer box"
summary: "Dual-pane shuttle selector with select-all checkboxes, optional per-pane search, counts, and move/move-all controls."
---

<Demo name="Playground" />

## When to use

`TransferBox` places two lists side by side—available items on the left and selected items on the right—with shuttle buttons between them so users can compare both sets simultaneously while moving entries back and forth. It excels in configuration workflows where seeing what remains unselected is just as important as seeing what has been assigned.

- **Role and permission assignment**: display ungranted capabilities in the source pane and active role permissions in the target pane, complete with `Description` subtitles.
- **Project and team membership**: enable `IsSearchable="true"` so managers can locate and shuttle people across large rosters without scrolling endlessly.
- **Table column customization**: move columns between `Hidden` and `Visible` panes with clear item counts in each header.
- **Bulk environment or channel routing**: enable `IsMoveAllVisible="true"` when operators frequently promote or clear an entire filtered list at once.

## When not to use

- **Compact form fields where selected values should sit inline**: use [Multi select](/arc/multi-select) instead of dedicating two side-by-side panels.
- **A small set of 3–8 options**: use [Chip group](/arc/chip-group) or a stack of [Checkbox](/arc/checkbox) rows.
- **Ordering matters among the chosen items**: use [Reorderable list](/arc/reorderable-list), as `TransferBox` appends transferred keys to `TargetKeys` without drag reordering.
- **Hierarchical folder or org trees**: use [Tree select](/arc/tree-select) or [Tree view](/arc/tree-view).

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

<TransferBox Items="_permissions"
             TargetKeys="@_granted.Value"
             TargetKeysChanged="next => _granted.Value = next"
             SourceHeader="Available"
             TargetHeader="Granted"
             IsSearchable="true"
             IsMoveAllVisible="true" />

@code {
    readonly State<IReadOnlyList<string>> _granted = new((IReadOnlyList<string>)["read", "export"]);
    readonly TransferBoxItem[] _permissions =
    [
        new("read", "Read records", "View workspace entities"),
        new("write", "Edit records", "Create and modify entries"),
        new("export", "Export CSV", "Download filtered reports"),
        new("admin", "Billing admin", "Locked by org policy", IsEnabled: false),
    ];
}
```

### Programmatic C#

```csharp
var shuttle = new TransferBox
{
    Items = allColumns,
    DefaultTargetKeys = ["name", "status"],
    SourceHeader = "Hidden columns",
    TargetHeader = "Visible columns",
    IsSelectAllVisible = true,
    IsSearchable = true,
    SearchPlaceholder = "Filter columns...",
    EmptyText = "No columns",
    OnTransfer = (dir, keys) => AuditMove(dir, keys),
    TargetKeysChanged = keys => ApplyVisibleColumns(keys),
};
```

### Anatomy

1. **Source & target panes**: Equal-width (`min-w-0 flex-1`) bordered cards (`rounded-panel`) displaying a header bar with an optional select-all `Checkbox` (`IsSelectAllVisible`), pane title (`SourceHeader` / `TargetHeader`), and `"checked/total"` or `"total"` count.
2. **Optional pane search bars** (`IsSearchable`): Independent filter inputs beneath each pane header matching `Label`, `Key`, and `Description` case-insensitively.
3. **Scrollable item lists**: Fixed-height (`h-[220px]`) `role="listbox"` lists rendering each `TransferBoxItem` with a visual checkbox, `Label`, and optional `Description`, or `EmptyText` / `"No matches"` when empty.
4. **Shuttle action column**: Centered vertical stack of 36 px square icon buttons (`Move selected to Target`, `Move selected to Source`, and optional `Move all` buttons when `IsMoveAllVisible` is `true`).

### Disabled items & minimal shuttle

Set `IsEnabled: false` on individual `TransferBoxItem` records to keep mandatory or policy-locked items visible at 45% opacity while excluding them from select-all checkboxes and move-all transfers. For short lists that need no chrome overhead, keep `IsSearchable="false"` and `IsMoveAllVisible="false"` (or hide the header checkboxes via `IsSelectAllVisible="false"`). Setting `Disabled = true` locks both panes and all shuttle buttons.

<Demo name="Disabled items & minimal shuttle" />

## Motion

- Action shuttle buttons respond with `active:scale-95` press feedback and smooth hover/border transitions.
- Row hover backgrounds, selection tints (`bg-accent-subtle/50`), and checkbox states crossfade cleanly on interaction.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays button press scaling and state transitions, **Reduced** softens transitions, and **Off** snaps immediately.

## Accessibility and keyboard

- Each pane renders a `role="listbox"` container with `role="option"` item buttons exposing `aria-selected` (`"true"` / `"false"`).
- Header select-all controls use Arc `Checkbox` with proper indeterminate (`mixed`) state whenever a subset of enabled items in the pane is checked.
- Every shuttle button includes a descriptive `aria-label` built from `SourceHeader` and `TargetHeader` (e.g., `"Move selected to Selected"`).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus across the select-all checkbox, optional search input, list rows, and shuttle action buttons. |
| `Enter` / `Space` (row) | Toggles the checked state of the focused `TransferBoxItem`. |
| `Enter` / `Space` (shuttle button) | Transfers the checked (or all visible enabled) items to the opposite pane and triggers `OnTransfer`. |

## API reference

Public properties and callbacks on `TransferBox`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<TransferBoxItem>` | `[]` | Complete universe of items distributed between the source and target panes. |
| `TargetKeys` | `IReadOnlyList<string>?` | `null` | Controlled keys currently placed in the right (target) pane. |
| `DefaultTargetKeys` | `IReadOnlyList<string>?` | `null` | Initial target keys when uncontrolled. |
| `TargetKeysChanged` | `Action<IReadOnlyList<string>>?` | `null` | Callback invoked whenever items move between panes. |
| `OnTransfer` | `Action<TransferBoxDirection, IReadOnlyList<string>>?` | `null` | Optional callback reporting the transfer direction and moved keys. |
| `SourceHeader` | `string` | `"Available"` | Title displayed in the left (source) pane header. |
| `TargetHeader` | `string` | `"Selected"` | Title displayed in the right (target) pane header. |
| `IsSelectAllVisible` | `bool` | `true` | Shows a tri-state select-all `Checkbox` in each pane header. |
| `IsMoveAllVisible` | `bool` | `false` | Shows "Move all" buttons above and below the move-selected buttons. |
| `IsSearchable` | `bool` | `false` | Displays a search filter input beneath each pane header. |
| `SearchPlaceholder` | `string` | `"Search..."` | Placeholder text for the per-pane search inputs. |
| `EmptyText` | `string` | `"No items"` | Empty-state copy shown when a pane contains no items. |
| `Disabled` | `bool` | `false` | Disables all checkboxes, search inputs, and shuttle buttons. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `TransferBoxDirection` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `ToTarget` | `0` | Moves items from the left source pane into the right target pane (`TargetKeys`). |
| `ToSource` | `1` | Moves items from the right target pane back to the left source pane. |

### `TransferBoxItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Unique item identifier tracked in `TargetKeys` and `OnTransfer`. |
| `Label` | `string` | `—` | Primary display label rendered on the item row. |
| `Description` | `string?` | `null` | Optional secondary description shown beneath `Label`. |
| `IsEnabled` | `bool` | `true` | Enables or disables selecting and transferring this item. |

## Related

- [Multi select](/arc/multi-select): Compact single-line multi-select with chips for inline form fields.
- [Chip group](/arc/chip-group): Flat pill filter chips for small, always-visible option sets.
- [Reorderable list](/arc/reorderable-list): Drag-sortable list when the sequence of chosen items matters.
- [Tree select](/arc/tree-select): Hierarchical dropdown picker with cascading checkboxes.
- [Checkbox](/arc/checkbox): Standalone tri-state checkbox control for individual boolean options.

## Source

- `src/AwA.Arc.Primitives/Selects/TransferBox.cs`
- NuGet package: `AwAUI.Arc`
