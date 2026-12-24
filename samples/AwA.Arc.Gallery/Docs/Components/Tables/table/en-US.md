---
title: "Table"
summary: "Sortable data table with smooth FLIP row reordering, column alignment, striping, hover highlight and row selection."
---

<Demo name="Interactive Playground" />

## When to use

`Table` — Sortable data table with smooth FLIP row reordering, column alignment, striping, hover highlight and row selection.

- Use when you need sortable data table with smooth FLIP row reordering, column alignment, striping, hover highlight and row selection.
- **Structured record browsers**: present logs, invoices, users, or hierarchical trees with sortable columns and row selection.
- **Filtered exploration bars**: combine search inputs with typed text/numeric operator pills and removable filter chips.
- **Developer and inspector views**: display formatted code blocks, collapsible JSON payloads, or reorderable priority lists.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcTablesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### 5,000-Row Virtualized Dataset

Automatically activates O(1) viewport windowing above 60 rows so 5,000+ records mount and scroll smoothly without materializing 5,000 DOM rows. Includes memoized natural/numeric sorting and live search.

<Demo name="5,000-Row Virtualized Dataset" />

## Anatomy and states

### Interaction states

- **Loading** (`IsLoading`): indicates asynchronous progress and prevents duplicate triggers while active.
- **Selected**: marks the active item with semantic accent/foreground tokens and keyboard focus tracking.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- 1:1 Arc sortable data table with sticky headers, tri-state natural/numeric sorting, single & multi-row selection (header Select-All / Indeterminate checkbox + Shift-click range selection), optional column resizing, density/bordered/striped modes, empty & loading skeleton states, footer summary / pagination slot, full keyboard navigation, cached Light/Dark OKLCH palette, and O(1)-windowed viewport virtualization for 5,000+ rows.
- **Semantic roles**: `columnheader`.
- **ARIA attributes**: `aria-busy`, `aria-checked`, `aria-colcount`, `aria-disabled`, `aria-hidden`, `aria-label`, `aria-rowcount`, `aria-rowindex`, `aria-selected`, `aria-sort`.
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
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |

## Responsive and performance notes

- **Responsive**: Sortable data table with smooth FLIP row reordering, column alignment, striping, hover highlight and row selection.
- **Responsive**: 1:1 Arc sortable data table with sticky headers, tri-state natural/numeric sorting, single & multi-row selection (header Select-All / Indeterminate checkbox + Shift-click range selection), optional column resizing, density/bordered/striped modes, empty & loading skeleton states, footer summary / pagination slot, full keyboard navigation, cached Light/Dark OKLCH palette, and O(1)-windowed viewport virtualization for 5,000+ rows.
- **Performance**: 1:1 Arc sortable data table with sticky headers, tri-state natural/numeric sorting, single & multi-row selection (header Select-All / Indeterminate checkbox + Shift-click range selection), optional column resizing, density/bordered/striped modes, empty & loading skeleton states, footer summary / pagination slot, full keyboard navigation, cached Light/Dark OKLCH palette, and O(1)-windowed viewport virtualization for 5,000+ rows.

## API reference

Public properties and callbacks on `Table`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Bordered` | `bool` | `false` | Adds vertical cell dividers between columns. |
| `Caption` | `string` | `"Data table"` | Accessible table caption / aria-label. |
| `ClearSelectionLabel` | `string` | `"Clear selection"` | Label of the Clear selection button in the footer. |
| `DefaultSortDirection` | `TableSortDirection` | `TableSortDirection.Ascending` | Initial uncontrolled sort direction used with DefaultSortKey (defaults to Ascending). |
| `DefaultSortKey` | `string?` | `null` | Initial uncontrolled sort column key applied once on first build (matching official Arc `defaultSort`). |
| `Density` | `TableDensity` | `TableDensity.Default` | Row and header density preset (Default / Compact / Comfortable). |
| `EmptyText` | `string` | `"No rows to display."` | Message shown when there are no visible rows. |
| `EstimatedRowHeight` | `double?` | `null` | Optional fixed row height override used by the virtualizer. |
| `FilterQuery` | `string?` | `null` | Optional substring filter applied across row IDs and cell values (cached in view index). |
| `Hoverable` | `bool` | `true` | Highlights rows on pointer hover (default `true`). |
| `IsLoading` | `bool` | `false` | Displays a loading skeleton (when empty) or a loading veil over existing rows. |
| `IsSortClearable` | `bool` | `true` | When true (default), a third click on a sorted column clears the sort; when false, toggles Asc/Desc. |
| `ItemNameOne` | `string` | `"row"` | Singular item noun in the footer count line (default `"row"`). |
| `ItemNameOther` | `string` | `"rows"` | Plural item noun in the footer count line (default `"rows"`). |
| `LoadingMessage` | `string` | `"Loading rows"` | Label shown alongside the loading indicator. |
| `MaxHeight` | `double?` | `null` | Optional fixed viewport height (in logical pixels) for internal vertical scrolling. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance with zero idle timers. |
| `OverscanRows` | `int` | `6` | Number of overscan rows materialized above and below the visible viewport. |
| `ResizableColumns` | `bool` | `false` | Enables pointer-drag column resizing on headers. |
| `SelectAllLabel` | `string` | `"Select all rows"` | Accessible name of the Select-All checkbox in the header. |
| `Selectable` | `bool` | `false` | Enables the checkbox column, multi-select, Shift-click range selection, and footer count/Clear bar. |
| `SelectedIndex` | `int?` | `null` | Controlled single-selected source row index. |
| `SelectedNoun` | `string` | `"selected"` | Noun used when rows are selected in the footer count line (default `"selected"`). |
| `SelectionMode` | `TableSelectionMode?` | `null` | Explicit selection mode override. Defaults to Multiple when Selectable is true, else Single when SelectedIndex or SelectedIndexChanged is set. |
| `SelectsOnRowClick` | `bool` | `true` | When true (default), clicking anywhere on a row toggles selection; when false, only the checkbox does. |
| `ShowFooter` | `bool?` | `null` | Controls footer visibility. Null shows the footer automatically when Selectable is true or Footer is provided. |
| `SkeletonRows` | `int` | `5` | Number of skeleton placeholder rows rendered when loading with no data. |
| `SortDirection` | `TableSortDirection?` | `null` | Controlled active sort direction. |
| `SortKey` | `string?` | `null` | Controlled active sort column key. |
| `StickyHeader` | `bool` | `true` | Keeps the header pinned above the scrollable table body (default `true`). |
| `Striped` | `bool` | `false` | Alternates subtle OKLCH zebra shading across visible rows. |
| `Virtualize` | `bool?` | `null` | Controls viewport row virtualization. Null enables virtualization automatically above VirtualizationThreshold rows. |
| `Columns` | `IReadOnlyList<TableColumn>` | `[]` | Column definitions supporting Alignment, Width, MinWidth, Sortable, Resizable, IsNumeric, and custom Comparer. |
| `Rows` | `IReadOnlyList<TableRow>` | `[]` | Row records with stable Id, string Cells, optional custom Node CellNodes, and Disabled flag. |
| `SelectedIds` | `IReadOnlyCollection<string>?` | `null` | Controlled set of selected row IDs for multi-select mode. |
| `Footer` | `Node?` | `null` | Optional custom footer summary or pagination node rendered inside the footer bar. |
| `FilterPredicate` | `Func<TableRow, bool>?` | `null` | Optional predicate filter applied before sorting (cached in view index). |
| `OnReady` | `Action<Table>?` | `null` | Optional callback invoked once after the first build with this Table instance. |
| `OnRowActivated` | `Action<TableRow, int>?` | `null` | Invoked when a row is activated via Enter or double-click (passes row and original source index). |
| `SelectedIdsChanged` | `Action<IReadOnlyList<string>>?` | `null` | Invoked whenever the multi-selection changes, passing selected row IDs in display order. |
| `SelectedIndexChanged` | `Action<int>?` | `null` | Invoked when a row is selected in single-select mode (passes the original source index). |
| `SortChanged` | `Action<string, TableSortDirection>?` | `null` | Invoked when the user changes sort column or direction. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the outer table container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveSortDirection` | `TableSortDirection` | `not extracted` | Read-only active sort direction state exposed by the component. |
| `ActiveSortKey` | `string?` | `not extracted` | Read-only active sort key state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `FocusedDisplayIndex` | `int` | `not extracted` | Read-only focused display index state exposed by the component. |
| `HasActiveAnimationTimer` | `bool` | `not extracted` | Read-only has active animation timer state exposed by the component. |
| `IsVirtualized` | `bool` | `not extracted` | Read-only is virtualized state exposed by the component. |
| `SelectedCount` | `int` | `not extracted` | Number of currently selected rows. |
| `TotalRowCount` | `int` | `not extracted` | Read-only total row count state exposed by the component. |
| `VisibleEndIndex` | `int` | `not extracted` | Read-only visible end index state exposed by the component. |
| `VisibleRowCount` | `int` | `not extracted` | Read-only visible row count state exposed by the component. |
| `VisibleStartIndex` | `int` | `not extracted` | Read-only visible start index state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `TableColumn` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Header` | `string` | `—` | Text data supplied by the consuming application. |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `AlignRight` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Sortable` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Alignment` | `TableColumnAlignment?` | `—` | Structured data supplied by the consuming application. |
| `Width` | `string?` | `—` | Text data supplied by the consuming application. |
| `MinWidth` | `double?` | `—` | Structured data supplied by the consuming application. |
| `Resizable` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsNumeric` | `bool?` | `—` | Structured data supplied by the consuming application. |
| `Comparer` | `Func<string, string, int>?` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `EffectiveAlignment` | `TableColumnAlignment` | `—` | Structured data supplied by the consuming application. |

### `TableColumnAlignment` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Left` | `0` |  |
| `Center` | `1` |  |
| `Right` | `2` |  |

### `TableDensity` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Default` | `0` | Standard Arc density (44px header, 52px rows, 16px inline padding). |
| `Compact` | `1` | Compact Arc density (34px header, 36px rows, 12px inline padding). |
| `Comfortable` | `2` | Comfortable density (48px header, 56px rows, 18px inline padding). |

### `TableRow` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Cells` | `IReadOnlyDictionary<string, string>` | `—` | Collection data supplied by the consuming application. |
| `CellNodes` | `IReadOnlyDictionary<string, Node>?` | `—` | Collection data supplied by the consuming application. |
| `Disabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `TableSelectionMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Rows preserve their original source order. |
| `Single` | `1` |  |
| `Multiple` | `2` |  |

### `TableSortDirection` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Rows preserve their original source order. |
| `Ascending` | `1` |  |
| `Descending` | `2` |  |

## Related

- [Tree table](/arc/tree-table): Hierarchical collapsible data table with smooth FLIP sorting, row selection and keyboard navigation.
- [Reorderable list](/arc/reorderable-list): Drag-and-drop and keyboard reorderable list with grip handles and move controls.
- [Filter toolbar](/arc/filter-toolbar): Active filter chips paired with a two-step FilterMenu, search input and Clear all.
- [Text filter box](/arc/text-filter-box): Compact text filter input with cycling string comparison operator pill.
- [Number filter box](/arc/number-filter-box): Numeric comparison filter supporting single values and Between (a..b) ranges.

## Source

- `src/AwA.Arc.Tables/Tables/Table.cs`
- NuGet package: `AwAUI.Arc`
