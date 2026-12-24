---
title: "Data grid"
summary: "Interactive spreadsheet data grid with virtualized 10,000+ row scrolling, range selection, fill handle, inline typed editing, multi-column sorting, filters, grouping and rolling totals."
---

<Demo name="Preview" />

## When to use

`DataGrid` (in `AwA.Arc.AdvancedCharts`) is a spreadsheet-style working surface built for dense, editable tabular datasets. It combines a search and bulk-action toolbar, column visibility and header menus, per-column expression filters, pinned left gutter and columns, rectangular range selection with a fill handle, inline typed editing with Undo/Redo, grouping, and sticky rolling totals.

- **Renewal pipelines and CRM consoles**: Manage thousands of accounts (`PageSize = 0` virtualizes 10,000+ rows smoothly) with a pinned `Account` column, `Select` stage dropdowns, `Currency` ARR totals, and CSV export via `OnBulkExport`.
- **Budget and forecast sheets**: Edit numeric, currency, and percentage cells inline, extend values downward via the fill handle or `Ctrl+D`, copy TSV ranges with `Ctrl+C`, and undo or redo changes cleanly.
- **Ledger and operational reconciliation**: Group rows by category or region from the column header menu, apply expression filters (for example `>10000` or `!Closed`), and inspect live `Sum` / `Avg` selection stats in the footer.

## When not to use

- **Read-only tables with lightweight sorting or row selection**: use [Table](/arc/table) when you do not need range selection, inline editing, or fill handles.
- **Hierarchical parent-child rows**: use [Tree table](/arc/tree-table) or [Tree view](/arc/tree-view) instead of flat value grouping.
- **Editing properties of a single selected object**: use [Property grid](/arc/property-grid) or a structured [Form](/arc/form).
- **Rich multi-line cards or reorderable feeds**: use [Card](/arc/card) or [Reorderable list](/arc/reorderable-list).

## Usage

Install `AwAUI.Arc.AdvancedCharts` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc.AdvancedCharts
```

```csharp
ArcTheme.Register();
AwA.Arc.AdvancedCharts.ArcAdvancedChartsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.AdvancedCharts

<DataGrid Title="Renewals"
          PageSize="0"
          MaxHeight="420"
          DefaultDensity="DataGridDensity.Standard"
          ShowReset="true"
          ShowTotals="true"
          ShowSelectionStats="true"
          Columns="@_columns"
          Rows="@_rows"
          OnBulkExport="@HandleBulkExport"
          OnRowClick="@HandleRowClick" />
```

### Imperative C# usage

```csharp
var columns = new DataGridColumn[]
{
    new("account", "Account", DataGridAlign.Left, Width: 192f, MinWidth: 120f, Pinned: true, Type: DataGridColumnType.Text),
    new("stage", "Stage", DataGridAlign.Left, Width: 132f, Type: DataGridColumnType.Select, Options: ["Discovery", "Proposal", "Negotiation", "Closed won"]),
    new("arr", "ARR", DataGridAlign.Right, Numeric: true, Width: 124f, Type: DataGridColumnType.Currency),
    new("health", "Health", DataGridAlign.Right, Numeric: true, IsPercent: true, Width: 96f, Type: DataGridColumnType.Percent),
    new("renews", "Renews", DataGridAlign.Right, Width: 124f, Type: DataGridColumnType.Date),
};

var grid = new DataGrid
{
    Title = "Renewals",
    PageSize = 0,
    MaxHeight = 420f,
    ShowReset = true,
    Columns = columns,
    Rows = renewalRows,
    OnBulkExport = selectedRows => ExportCsv(selectedRows),
};
```

## Anatomy and states

### Anatomy

1. **Toolbar**: Hosts `Title`, full-text search (`SearchPlaceholder`), filter-row toggle, column visibility picker, density selector (`Compact` 32 px, `Standard` 40 px, `Comfortable` 48 px), optional `ShowReset` button, and contextual bulk actions (`OnBulkExport`) when rows are checked.
2. **Sticky header & column menus**: Displays each column's `Header`, drag-to-resize right edge, multi-column sort indicator (`Shift+Click` to stack sort keys), and header menu for grouping (`Group by`), pinning (`Pinned`), or hiding columns.
3. **Optional expression filter row**: Supports per-column filter queries across text, numeric, currency, percent, select, and date values.
4. **Sticky left gutter & pinned columns**: Shows optional row indices (`ShowRowNumbers`) and selection checkboxes (`Selectable`), followed by any `Pinned` columns that remain anchored while scrolling horizontally.
5. **Spreadsheet selection, active cell & fill handle**: Drag or `Shift+Click` / `Shift+Arrow` to select a rectangular range; drag the bottom-right fill handle or press `Ctrl+D` to fill values down; double-click or press `Enter` / `F2` to edit inline according to `DataGridColumnType`.
6. **Sticky totals & status bar**: `ShowTotals` displays rolling column totals at the bottom, while `ShowSelectionStats` reports the active range coordinates alongside live `Count`, `Sum`, and `Avg` readouts and Undo status messages.

### Virtualization vs. pagination

- Set `PageSize = 0` (the default) to enable virtualized scrolling inside `MaxHeight`, keeping scrolling across 10,000+ rows O(visible) by memoizing filtered rows and column totals.
- Set `PageSize > 0` to switch to classic page-by-page navigation.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`

### Best practices

- Provide stable, unique `Id` values on every `DataGridRow` so edits, selection checkboxes, and cell flash highlights remain consistent across sorts and filters.
- Pin key identifier columns (`Pinned: true`) and right-align `Numeric` columns (`DataGridAlign.Right`) so financial and percentage figures scan cleanly.
- Mark computed or read-only columns `Editable: false` so inline editors, `Delete`/`Backspace` clears, and fill handles skip them.

## Motion

- Active cell and rectangular range selection overlays animate smoothly on `ArcMotionPresets.Snappy` springs, and edited or filled cells show a brief highlight flash.
- Row reordering and filtering transitions leverage `RowFlipAnimator` and respect `ArcThemeManager.MotionLevel` (**Full**, **Reduced**, and **Off**).

## Accessibility and keyboard

- **Semantic roles**: Uses `role="grid"` with `aria-label` and `aria-hidden` on decorative resize grips and overlay chrome.
- **Keyboard-first spreadsheet editing**: Supports directional navigation, `Shift`-extended range selection, inline editing, clipboard copy, fill-down, and Undo/Redo without requiring a pointer.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowUp` / `ArrowDown` / `ArrowLeft` / `ArrowRight` | Moves the active cell cursor across rows and visible columns (`Shift` extends the rectangular selection range). |
| `Enter` or `F2` | Opens the inline editor for the active cell when `Editable` is `true`. |
| `Escape` | Closes an open column menu, cancels inline editing, collapses a multi-cell range, or clears row selection. |
| `Delete` or `Backspace` | Clears editable cells within the current selection range (recorded as an Undo step). |
| `Ctrl+C` / `Cmd+C` | Copies the selected cell range as tab-separated values (TSV) to the clipboard. |
| `Ctrl+D` / `Cmd+D` | Fills values from the top row of the selection down through the selected range. |
| `Ctrl+Z` / `Cmd+Z` | Undoes the most recent cell edit, clear, fill, or row deletion. |
| `Ctrl+Y` or `Ctrl+Shift+Z` | Redoes the previously undone change. |

## API reference

Public properties and callbacks on `DataGrid`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultDensity` | `DataGridDensity` | `Standard` | Initial row height density preset (`Compact`, `Standard`, or `Comfortable`). |
| `MaxHeight` | `float` | `400` | Maximum viewport height in pixels for virtualized scrolling. |
| `PageSize` | `int` | `0` | `0` enables virtualized scrolling; values greater than `0` enable classic pagination. |
| `SearchPlaceholder` | `string` | `"Search"` | Placeholder text displayed in the toolbar search input. |
| `Selectable` | `bool` | `true` | Enables row selection checkboxes in the sticky left gutter. |
| `ShowReset` | `bool` | `false` | Shows a Reset button in the toolbar to restore initial filters, sorts, and layout. |
| `ShowRowNumbers` | `bool` | `true` | Displays 1-based row indices in the sticky left gutter. |
| `ShowSelectionStats` | `bool` | `true` | Shows active range coordinates with live `Count`, `Sum`, and `Avg` stats in the footer. |
| `ShowTotals` | `bool` | `true` | Displays the sticky rolling totals row at the bottom of the grid. |
| `Title` | `string?` | `null` | Optional grid title displayed in the toolbar. |
| `Columns` | `IReadOnlyList<DataGridColumn>` | `[]` | Column definitions specifying keys, headers, types, widths, pinning, and select options. |
| `Rows` | `IReadOnlyList<DataGridRow>` | `[]` | Row records keyed by `Id` with string cell values mapped by column `Key`. |
| `OnBulkExport` | `Action<IReadOnlyList<DataGridRow>>?` | `null` | Invoked with checked rows when triggering bulk export from the toolbar. |
| `OnRowClick` | `Action<DataGridRow>?` | `null` | Invoked when a row is clicked. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `DataGridAlign` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Left` | `0` | Aligns header and cell text to the left edge (default for text and select columns). |
| `Center` | `1` | Centers header and cell content horizontally. |
| `Right` | `2` | Aligns header and cell text to the right edge (recommended for numeric, currency, and percent columns). |

### `DataGridColumn` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Field key matched against `DataGridRow.Cells`. |
| `Header` | `string` | `—` | Column header label shown in the sticky header row. |
| `Align` | `DataGridAlign` | `Left` | Horizontal alignment of column header and cell content. |
| `Sortable` | `bool` | `true` | Enables clicking (or `Shift+Click`) on the header to sort by this column. |
| `Numeric` | `bool` | `false` | Marks the column as numeric for sorting and rolling totals calculation. |
| `IsBadge` | `bool` | `false` | Renders cell values inside a compact pill badge. |
| `WidthClass` | `string?` | `null` | Optional Tailwind width class override. |
| `Editable` | `bool` | `true` | Allows inline editing, clearing, and fill-handle updates on cells in this column. |
| `IsPercent` | `bool` | `false` | Formats and aggregates column values as percentages. |
| `Type` | `DataGridColumnType` | `Text` | Typed formatting and inline editing mode (`Text`, `Number`, `Currency`, `Percent`, `Select`, `Date`). |
| `Width` | `float` | `140` | Initial column width in pixels (clamped between `MinWidth` and `560`). |
| `MinWidth` | `float` | `72` | Minimum column width in pixels when drag-resizing. |
| `Pinned` | `bool` | `false` | Pins the column to the sticky left edge during horizontal scrolling. |
| `Options` | `IReadOnlyList<string>?` | `null` | Allowed dropdown choices when `Type` is `DataGridColumnType.Select`. |

### `DataGridColumnType` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Text` | `0` | General plain-text column edited with a standard inline text input. |
| `Number` | `1` | Numeric column supporting numeric sorting, totals, and decimal input. |
| `Currency` | `2` | Currency-formatted numeric column aggregated in totals and selection stats. |
| `Percent` | `3` | Percentage column supporting percent parsing and average/summary stats. |
| `Select` | `4` | Enumerated choice column edited via dropdown options from `DataGridColumn.Options`. |
| `Date` | `5` | Date column supporting chronological sorting and formatted date display. |

### `DataGridDensity` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Compact` | `0` | Dense 32 px row height for scanning maximum records on screen. |
| `Standard` | `1` | Balanced 40 px row height (default). |
| `Comfortable` | `2` | Spacious 48 px row height with extra vertical breathing room. |

### `DataGridRow` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique, stable row identifier used for edits, selection, and virtualization keys. |
| `Cells` | `IReadOnlyDictionary<string, string>` | `—` | Cell values keyed by `DataGridColumn.Key`. |

## Related

- [Table](/arc/table): Lightweight structured table for read-only or simple selectable rows.
- [Tree table](/arc/tree-table): Expandable hierarchical tabular rows for nested datasets.
- [Property grid](/arc/property-grid): Key-value inspector for editing properties of a single object.
- [Beeswarm](/arc/beeswarm): Distribution plot for visually exploring records before drilling into tabular cells.

## Source

- `src/AwA.Arc.AdvancedCharts/DataGrid.cs`
- NuGet package: `AwAUI.Arc.AdvancedCharts`
