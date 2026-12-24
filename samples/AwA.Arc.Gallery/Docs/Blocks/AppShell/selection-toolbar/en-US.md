---
title: "Selection toolbar"
summary: "A floating bar that rises over a list or table while items are selected, with the count, select all, bulk actions and a way to clear the selection."
---

<Demo name="Selection toolbar" />

## When to use

`SelectionToolbar` pairs a multi-select checklist (`SelectableRow`) with a high-contrast floating bulk-action bar that appears whenever one or more rows are checked. Users see a rolling count badge (`AnimatedCounter`), toggle `"Select all"` / `"Deselect all"`, run batch operations (`Tag`, `Archive`, `Delete`), or dismiss the selection with `"Clear"`, with immediate status feedback and a `"Reset list"` recovery trigger.

- **Sprint backlogs, issue trackers, and file lists**: let users check multiple items and apply a priority tag, archive completed rows, or delete obsolete entries in one batch.
- **Inbox and moderation queues**: separate safe bulk mutations (`Secondary`) from destructive batch removal (`ButtonVariant.Danger`) at the trailing end of the action bar.
- **Admin tables and batch workflows**: show a clear live count of selected items so operators know exactly how many rows a bulk action will affect before clicking.

## When not to use

- **Single-item row actions**: place an inline button or [Dropdown menu](/arc/dropdown-menu) / [Context menu](/arc/context-menu) directly on the row instead of requiring multi-row selection.
- **Persistent toolbars unrelated to row selection**: place always-visible page actions inside [Page header](/arc/page-header) or [Floating button group](/arc/floating-button-group).
- **Large multi-column tabular grids**: use [Data grid](/arc/data-grid) or [Table](/arc/table) when you need sortable columns, sticky headers, and custom selection bar composition.

## Usage

Install `AwAUI.Arc.Blocks.App` and register Arc theme tokens and app block styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<SelectionToolbar Class="max-w-3xl w-full" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var toolbar = new SelectionToolbar
{
    Class = "max-w-3xl w-full",
};
```

## Anatomy and states

### Anatomy

1. **Header bar**: uses `BlockParts.HeaderBar` with a `ListChecks` icon, `"Sprint backlog"` title, live active item count subtitle, and a `"Reset list"` `Ghost` button that restores the 5 sample `SelectableRow` items and default selection (`"r1"`, `"r3"`).
2. **Selectable checklist**: each non-archived `SelectableRow` renders a `Checkbox`, item `Title`, `Owner` subtitle, and trailing `Tag` badge. Checked rows receive a subtle accent background (`bg-accent-subtle/25`).
3. **Empty list state**: when every row is archived or deleted, renders a centered `EmptyState` (`Archive` icon, `"All items cleared"`).
4. **Floating bulk-action bar**: visible only while `selectedCount > 0`. Styled in inverted high-contrast chrome (`bg-foreground text-background shadow-floating`), it houses an `AnimatedCounter` pill (`"2 selected"`), a `"Select all"` / `"Deselect all"` toggle, `"Tag"` (`Secondary`), `"Archive"` (`Secondary`), `"Delete"` (`Danger`), and `"Clear"` (`Ghost`).
5. **Action feedback strip**: appears below the toolbar after any bulk operation or reset (for example, `"Archived 2 item(s)"`) and mirrors to `BlockAnnouncer`.

### Bulk action behavior

- **Tag**: updates `Tag` to `"Priority"` on every currently selected row while keeping selection active.
- **Archive**: marks selected rows `Archived = true`, hides them from the active list, and clears selection.
- **Delete**: removes selected rows from the backing list and clears selection.

### Composition and shell properties

All AwA.Arc blocks share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the `arc-block-selection-toolbar` card shell, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Row highlight transitions animate over `140ms` (`--ease-arc-standard`) via `.arc-app-row` as checkboxes toggle, while the selected count badge animates increments and decrements via `AnimatedCounter`.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays row color transitions and counter animations, **Reduced** simplifies transitions to `120ms` opacity fades, and **Off** snaps immediately.

## Accessibility and keyboard

- Every row `Checkbox` and floating bar `Button` participates in standard `Tab` / `Shift+Tab` keyboard focus order and activates via `Space` or `Enter`.
- A `BlockAnnouncer` live region (`role="status"`, `aria-live="polite"`) announces batch action results (`"Tagged 2 item(s) as Priority"`, `"Archived 2 item(s)"`, `"Deleted 2 item(s)"`, `"Restored sample items"`).
- Provide a descriptive `aria-label` via `Rest` when multiple selectable lists share the same screen.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus across `"Reset list"`, row `Checkbox` controls, and the floating toolbar actions (`Select all`, `Tag`, `Archive`, `Delete`, `Clear`). |
| `Space` | Toggles the focused row `Checkbox` or activates the focused toolbar button. |
| `Enter` | Activates the focused toolbar action button. |

## API reference

Public properties and callbacks on `SelectionToolbar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `SelectableRow` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique row identifier tracked in the selected ID set. |
| `Title` | `string` | `—` | Primary task or record title displayed beside the row `Checkbox`. |
| `Owner` | `string` | `—` | Secondary assignee or owner name displayed beneath `Title`. |
| `Tag` | `string` | `—` | Category badge text displayed at the trailing edge of the row (updated to `"Priority"` by `"Tag"`). |
| `Archived` | `bool` | `false` | When `true`, omits the row from the active checklist until `"Reset list"` restores the sample data. |

## Related

- [Floating button group](/arc/floating-button-group): Floating action pill when tools are not tied to row selection.
- [Checkbox](/arc/checkbox): Row selection toggle primitive used for each item in the list.
- [Table](/arc/table): Full data table for structured multi-column records.
- [Data grid](/arc/data-grid): High-density grid with column sorting and row selection.
- [Inbox sidebar](/arc/inbox-sidebar): Mail navigation sidebar commonly paired with bulk message triage.
- [Page header](/arc/page-header): Top-level header for persistent, non-selection page actions.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/AppShell/SelectionToolbar.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
