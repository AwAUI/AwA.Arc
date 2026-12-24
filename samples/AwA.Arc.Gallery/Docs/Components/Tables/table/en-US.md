---
title: "Table"
summary: "Sortable data table with sticky headers, natural/numeric tri-state sorting, FLIP row glides, single/multi selection, and O(1) virtualization for 5,000+ rows."
---

<Demo name="Interactive Playground" />

## When to use

`Table` displays structured records that share a uniform column schema and lets users sort, select, resize, and scan them efficiently. It provides sticky headers, tri-state natural/numeric sorting with FLIP row transitions, single or multi-row selection (including header Select-All indeterminate state and `Shift+click` range selection), loading skeletons, density presets, and automatic viewport virtualization above 60 rows.

- **Invoices, orders, and billing ledgers**: Sort by issue date, amount (`IsNumeric: true`), or status, and multi-select rows for bulk download or resend actions.
- **Admin project and user directories**: Combine a [Filter toolbar](/arc/filter-toolbar) above `Table` to narrow rows by facet or `FilterQuery`, then select rows using the checkbox column (`Selectable="true"`).
- **Telemetry and job execution logs**: Render thousands of rows inside a bounded `MaxHeight` viewport with O(1) virtualization, sticky headers, and custom status badges via `TableRow.CellNodes`.
- **Single-record master-detail lists**: Use `SelectionMode="TableSelectionMode.Single"` or `OnRowActivated` so clicking or pressing `Enter` on a row opens its detail drawer.

## When not to use

- **Hierarchical records with expandable child rows**: Use [Tree table](/arc/tree-table), which adds indent guides, cascading tri-state selection, and subtree roll-ups.
- **User-defined manual ordering by drag-and-drop**: Use [Reorderable list](/arc/reorderable-list), since column sorting cannot represent custom manual sequences.
- **Spreadsheet-style range selection, frozen columns, or inline cell formulas**: Use [Data grid](/arc/data-grid) or [Spreadsheet](/arc/spreadsheet).
- **Multi-dimensional cross-tabulation**: Use [Pivot grid](/arc/pivot-grid).
- **Chronological event feeds**: Use [Timeline](/arc/timeline).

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

<Table Caption="Projects"
       Columns="@_columns"
       Rows="@_rows"
       Selectable="true"
       Hoverable="true"
       Striped="true"
       DefaultSortKey="score"
       DefaultSortDirection="@TableSortDirection.Descending"
       SelectedIds="@_selected.Value"
       SelectedIdsChanged="@(ids => _selected.Value = ids)" />
```

### Programmatic C# usage

```csharp
var table = new Table
{
    Caption = "Projects",
    Columns =
    [
        new TableColumn("Project", "name", MinWidth: 160, Resizable: true),
        new TableColumn("Owner", "owner", MinWidth: 120, Resizable: true),
        new TableColumn("Score", "score", AlignRight: true, IsNumeric: true, Width: "96px"),
    ],
    Rows =
    [
        new TableRow("aurora", new Dictionary<string, string> { ["name"] = "Aurora redesign", ["owner"] = "Emma", ["score"] = "92" }),
        new TableRow("billing", new Dictionary<string, string> { ["name"] = "Billing migration", ["owner"] = "Noah", ["score"] = "86" }),
    ],
    Selectable = true,
    Hoverable = true,
    DefaultSortKey = "score",
    DefaultSortDirection = TableSortDirection.Descending,
    OnRowActivated = (row, idx) => OpenProject(row.Id),
};
```

### Anatomy

1. **Header row** (`StickyHeader`): Pinned above the body (`44 px` in `Default` density, `34 px` in `Compact`, `48 px` in `Comfortable`). Sortable headers render interactive sort triggers with directional chevrons; optional column resize handles appear when `ResizableColumns` or `TableColumn.Resizable` is enabled.
2. **Checkbox column** (`Selectable`, `SelectAllLabel`): `44 px` wide (`36 px` in `Compact`) at the start of the row, with a tri-state Select-All checkbox in the header (`aria-checked` tracks checked, unchecked, and mixed states).
3. **Body rows & cells**: Uniform density-governed rows (`52 px` `Default`, `36 px` `Compact`, `56 px` `Comfortable`). Right-aligns columns where `AlignRight` or `IsNumeric` is `true`, and renders custom `Node` badges or pills when `TableRow.CellNodes` provides an entry for that column key.
4. **Loading & empty states** (`IsLoading`, `SkeletonRows`, `EmptyText`): Renders `SkeletonRows` animated placeholder rows when loading with empty data, a translucent loading veil with `LoadingMessage` when reloading existing rows, or `EmptyText` when filtered results are empty.
5. **Footer bar** (`ShowFooter`, `Footer`, `ClearSelectionLabel`): Automatically shown when `Selectable` is `true` or `Footer` is supplied; summarizes total/selected counts using `ItemNameOne`, `ItemNameOther`, and `SelectedNoun`, paired with a `Clear selection` button and optional custom `Footer` content (such as [Pagination](/arc/pagination)).

### 5,000-Row Virtualized Dataset

When row count exceeds `60` rows (`TableTokens.VirtualizationThreshold`) and `Virtualize` is `null` or `true`, `Table` automatically activates O(1) viewport windowing (`DefaultViewportHeight = 420 px`, `OverscanRows = 6`). Only visible rows plus overscan are materialized in the DOM, while sorting and filtering run over the cached `TableViewIndex`.

<Demo name="5,000-Row Virtualized Dataset" />

### Sorting, filtering & selection modes

- **Tri-state sorting**: Clicking a sortable header cycles `Ascending` → `Descending` → `None` (returning to source order when `IsSortClearable` is `true`, or toggling `Ascending`/`Descending` when `false`). Sorting compares numbers naturally when `IsNumeric` is `true` (or auto-detected) and supports custom `TableColumn.Comparer`.
- **View-index filtering**: Supply `FilterQuery` for fast substring matching across row IDs and cell values, or `FilterPredicate` for structured filtering from a [Filter toolbar](/arc/filter-toolbar).
- **Selection modes**: `Selectable="true"` defaults to `TableSelectionMode.Multiple` (with `Shift+click` range selection and `SelectsOnRowClick`); setting `SelectedIndex` / `SelectedIndexChanged` defaults to `TableSelectionMode.Single`; `SelectionMode` overrides either explicitly.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`

## Motion

- **FLIP sort glides**: Changing the active sort column or direction captures row positions before reordering and glides surviving rows smoothly to their new vertical slots via `RowFlipAnimator`.
- **Zero idle timers**: `HasActiveAnimationTimer` is `true` only during active sort transitions and immediately returns to `false` once settled.
- Honors `ArcThemeManager.MotionLevel` (and `MotionLevelOverride`): **Full** plays FLIP spring glides, **Reduced** uses subtle fades without spatial displacement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: Column headers expose `role="columnheader"` with `aria-sort` (`ascending`, `descending`, or `none`); table dimensions and row positions expose `aria-rowcount`, `aria-colcount`, and `aria-rowindex`.
- **ARIA states**: Selection controls expose `aria-checked` (including `"mixed"` on the Select-All header), rows expose `aria-selected` and `aria-disabled`, and `IsLoading` sets `aria-busy="true"`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` / `ArrowUp` | Moves keyboard focus to the next or previous visible row and scrolls it into view. |
| `Home` / `End` | Jumps focus to the first or last visible row. |
| `PageDown` / `PageUp` | Advances or rewinds focus by one viewport page of rows. |
| `Space` | Toggles selection on the focused row (`Shift+Space` extends the range in multi-select mode). |
| `Enter` | Invokes `OnRowActivated` for the focused row, or toggles selection if `OnRowActivated` is unset. |
| `Ctrl+A` / `Cmd+A` | Selects all enabled visible rows in `TableSelectionMode.Multiple`. |
| `Escape` | Clears the current row selection when one or more rows are selected. |

## API reference

Public properties and callbacks on `Table`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Bordered` | `bool` | `false` | Adds vertical cell dividers between columns. |
| `Caption` | `string` | `"Data table"` | Accessible table caption and `aria-label`. |
| `ClearSelectionLabel` | `string` | `"Clear selection"` | Label of the Clear selection button in the footer. |
| `DefaultSortDirection` | `TableSortDirection` | `TableSortDirection.Ascending` | Initial uncontrolled sort direction used with `DefaultSortKey`. |
| `DefaultSortKey` | `string?` | `null` | Initial uncontrolled sort column key applied once on first build. |
| `Density` | `TableDensity` | `TableDensity.Default` | Row and header density preset (`Default`, `Compact`, `Comfortable`). |
| `EmptyText` | `string` | `"No rows to display."` | Message shown when there are no visible rows. |
| `EstimatedRowHeight` | `double?` | `null` | Optional fixed row height override used by the virtualizer. |
| `FilterQuery` | `string?` | `null` | Optional substring filter applied across row IDs and cell values (cached in view index). |
| `Hoverable` | `bool` | `true` | Highlights rows on pointer hover. |
| `IsLoading` | `bool` | `false` | Displays a loading skeleton (when empty) or a loading veil over existing rows. |
| `IsSortClearable` | `bool` | `true` | When true, a third click on a sorted column clears the sort; when false, toggles Asc/Desc. |
| `ItemNameOne` | `string` | `"row"` | Singular item noun in the footer count line. |
| `ItemNameOther` | `string` | `"rows"` | Plural item noun in the footer count line. |
| `LoadingMessage` | `string` | `"Loading rows"` | Label shown alongside the loading indicator. |
| `MaxHeight` | `double?` | `null` | Optional fixed viewport height (in logical pixels) for internal vertical scrolling. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance `Full` / `Reduced` / `Off` override; follows `ArcThemeManager.MotionLevel` when null. |
| `OverscanRows` | `int` | `6` | Number of overscan rows materialized above and below the visible viewport. |
| `ResizableColumns` | `bool` | `false` | Enables pointer-drag column resizing on headers. |
| `SelectAllLabel` | `string` | `"Select all rows"` | Accessible name of the Select-All checkbox in the header. |
| `Selectable` | `bool` | `false` | Enables the checkbox column, multi-select, `Shift+click` range selection, and footer count/Clear bar. |
| `SelectedIndex` | `int?` | `null` | Controlled single-selected source row index. |
| `SelectedNoun` | `string` | `"selected"` | Noun used when rows are selected in the footer count line. |
| `SelectionMode` | `TableSelectionMode?` | `null` | Explicit selection mode override (`Multiple` when `Selectable` is true, else `Single` if single-select hooks are set). |
| `SelectsOnRowClick` | `bool` | `true` | When true, clicking anywhere on a row toggles selection; when false, only the checkbox toggles. |
| `ShowFooter` | `bool?` | `null` | Controls footer visibility (`null` shows the footer automatically when `Selectable` is true or `Footer` is provided). |
| `SkeletonRows` | `int` | `5` | Number of skeleton placeholder rows rendered when loading with no data. |
| `SortDirection` | `TableSortDirection?` | `null` | Controlled active sort direction. |
| `SortKey` | `string?` | `null` | Controlled active sort column key. |
| `StickyHeader` | `bool` | `true` | Keeps the header pinned above the scrollable table body. |
| `Striped` | `bool` | `false` | Alternates subtle OKLCH zebra shading across visible rows. |
| `Virtualize` | `bool?` | `null` | Controls viewport row virtualization (`null` enables automatically above 60 rows). |
| `Columns` | `IReadOnlyList<TableColumn>` | `[]` | Column definitions supporting alignment, width, sorting, resizing, numeric mode, and custom comparer. |
| `Rows` | `IReadOnlyList<TableRow>` | `[]` | Row records with stable `Id`, `Cells`, optional `CellNodes`, and `Disabled` flag. |
| `SelectedIds` | `IReadOnlyCollection<string>?` | `null` | Controlled set of selected row IDs for multi-select mode. |
| `Footer` | `Node?` | `null` | Optional custom footer summary or pagination node rendered inside the footer bar. |
| `FilterPredicate` | `Func<TableRow, bool>?` | `null` | Optional predicate filter applied before sorting. |
| `OnReady` | `Action<Table>?` | `null` | Optional callback invoked once after the first build with this `Table` instance. |
| `OnRowActivated` | `Action<TableRow, int>?` | `null` | Invoked when a row is activated via `Enter` or double-click (passes row and original source index). |
| `SelectedIdsChanged` | `Action<IReadOnlyList<string>>?` | `null` | Invoked whenever multi-selection changes, passing selected row IDs in display order. |
| `SelectedIndexChanged` | `Action<int>?` | `null` | Invoked when a row is selected in single-select mode (passes the original source index). |
| `SortChanged` | `Action<string?, TableSortDirection>?` | `null` | Invoked when the user changes sort column or direction. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the outer table container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveSortDirection` | `TableSortDirection` | `TableSortDirection.None` | Read-only current active sort direction. |
| `ActiveSortKey` | `string?` | `null` | Read-only current active sort column key. |
| `BuildCount` | `int` | `0` | Read-only count of `Build()` executions. |
| `FocusedDisplayIndex` | `int` | `-1` | Read-only focused display row index (`-1` when none). |
| `HasActiveAnimationTimer` | `bool` | `false` | Read-only flag indicating whether a sort FLIP animation is running. |
| `IsVirtualized` | `bool` | `false` | Read-only flag indicating whether viewport virtualization is active. |
| `SelectedCount` | `int` | `0` | Read-only count of currently selected rows. |
| `TotalRowCount` | `int` | `0` | Read-only total number of rows after filtering. |
| `VisibleEndIndex` | `int` | `0` | Read-only exclusive end index of materialized rows. |
| `VisibleRowCount` | `int` | `0` | Read-only number of row nodes currently materialized in the DOM. |
| `VisibleStartIndex` | `int` | `0` | Read-only inclusive start index of materialized rows. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and FLIP row glide transitions. |
| `Reduced` | `1` | Reduced motion: quick fades without spatial row glides. |
| `Off` | `2` | Immediate reordering with all animation timers disabled. |

### `TableColumn` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Header` | `string` | `—` | Visible column header label. |
| `Key` | `string` | `—` | Cell dictionary lookup key and sort identifier. |
| `AlignRight` | `bool` | `false` | Convenience flag to right-align header and cell text. |
| `Sortable` | `bool` | `true` | Enables interactive click sorting on the column header. |
| `Alignment` | `TableColumnAlignment?` | `null` | Explicit horizontal alignment overriding `AlignRight` and `IsNumeric`. |
| `Width` | `string?` | `null` | Optional CSS width (for example `"108px"` or `"20%"`). |
| `MinWidth` | `double?` | `null` | Minimum column width in logical pixels (also used as lower bound during resize). |
| `Resizable` | `bool` | `false` | Enables drag-to-resize handle on this column header. |
| `IsNumeric` | `bool?` | `null` | Enables numeric sort comparison and right-alignment when `Alignment` is unset. |
| `Comparer` | `Func<string, string, int>?` | `null` | Custom string comparer delegate for domain-specific ascending sort order. |
| `EffectiveAlignment` | `TableColumnAlignment` | `—` | Computed horizontal alignment resolved from `Alignment`, `AlignRight`, and `IsNumeric`. |

### `TableColumnAlignment` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Left` | `0` | Left-aligns column header and cell text. |
| `Center` | `1` | Centers column header and cell text. |
| `Right` | `2` | Right-aligns column header and cell text (standard for numeric columns). |

### `TableDensity` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Default` | `0` | Standard Arc density (44 px header, 52 px rows, 16 px inline padding). |
| `Compact` | `1` | Compact Arc density (34 px header, 36 px rows, 12 px inline padding). |
| `Comfortable` | `2` | Comfortable density (48 px header, 56 px rows, 18 px inline padding). |

### `TableRow` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique row identifier used for selection tracking and FLIP animations. |
| `Cells` | `IReadOnlyDictionary<string, string>` | `—` | Map of column `Key` to formatted string cell text. |
| `CellNodes` | `IReadOnlyDictionary<string, Node>?` | `null` | Optional per-column custom AwAUI `Node` overrides (such as badges or action buttons). |
| `Disabled` | `bool` | `false` | Marks the row non-interactive and excludes it from selection toggles. |

### `TableSelectionMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Row selection is disabled; clicking rows does not toggle selection. |
| `Single` | `1` | At most one row is selected at a time, tracked by source row index (`SelectedIndex`). |
| `Multiple` | `2` | Multi-row checkbox selection with Select-All header and `Shift+click` range selection. |

### `TableSortDirection` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Unsorted; rows preserve their filtered source order. |
| `Ascending` | `1` | Sorts column values in ascending order (`A → Z` / `0 → 9`). |
| `Descending` | `2` | Sorts column values in descending order (`Z → A` / `9 → 0`). |

## Related

- [Tree table](/arc/tree-table): Hierarchical collapsible data table with smooth FLIP sorting, guides, and tri-state selection.
- [Reorderable list](/arc/reorderable-list): Drag-and-drop and keyboard reorderable list with grip handles and move controls.
- [Filter toolbar](/arc/filter-toolbar): Active filter chips paired with a two-step `FilterMenu`, search input, and `Clear all`.
- [Text filter box](/arc/text-filter-box): Compact text filter input with cycling string comparison operator pill.
- [Number filter box](/arc/number-filter-box): Numeric comparison filter supporting single values and `Between` (`a..b`) ranges.
- [Data grid](/arc/data-grid): Spreadsheet-grade grid with frozen columns, grouping, and inline cell editing.

## Source

- `src/AwA.Arc.Tables/Tables/Table.cs`
- NuGet package: `AwAUI.Arc`
