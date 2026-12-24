---
title: "DataGrid (Spreadsheet)"
summary: "Virtualized spreadsheet-grade DataGrid supporting 10k+ rows, pinned left/right columns and top/bottom rows, banded column headers, nested grouping, inline editing, smart fill, find and replace, conditional formatting, and AOT-safe CSV/TSV/JSON/XLSX/HTML/PDF export."
---

<Demo name="Virtualized Spreadsheet DataGrid" />

## When to use

`AwA.Arc.DataGrid.DataGrid` is a spreadsheet-grade interactive grid engineered for dense operational ledgers, financial tables, and editable datasets with 10,000+ rows. It combines two-axis viewport virtualization with Excel-like range selection, drag-to-fill series, multi-range clipboard (`TSV`/`CSV`/`HTML`), header filter popups, nested grouping with aggregates, conditional formatting rules, master-detail expansion, and server-side paging.

- **Enterprise revenue ledgers and financial models**: display thousands of records with pinned `Left`/`Right` summary columns, banded `ColumnGroups`, inline `=` formula recalculation, and `Sum`/`Avg`/`Min`/`Max`/`Count` footer totals.
- **Bulk spreadsheet-style data entry**: double-click or press `Enter` to edit typed cells (`Text`, `Number`, `Currency`, `Percent`, `Date`, `DateTime`, `Select`, `Boolean`, `Lookup`, `Masked`), drag the fill handle, paste TSV blocks from Excel, and undo/redo (`Ctrl+Z` / `Ctrl+Y`).
- **Interactive analytics and BI explorers**: drag column headers onto the group panel to build nested groupings with `ShowGroupFooters`, apply type-aware AND/OR filter builders, and overlay data bars, color scales, or sparklines via `ConditionalFormatRules`.
- **Multi-view & remote-paged datasets**: switch between `Table`, `Card`, `Tile`, and `Layout` view modes (`ShowViewSwitcher`), bind `IDataGridRemoteSource` for server-side paging, and export filtered or selected data via `DataGridExporter`.

## When not to use

- **Simple read-only tables under a few hundred rows**: use [Table](/arc/table) when you only need clean semantic rows, sorting, and row actions without spreadsheet cell selection or formula editing.
- **Hierarchical parent-child trees with expand/collapse columns**: use [Tree table](/arc/tree-table) when rows form an arbitrary-depth tree rather than flat or grouped tabular records.
- **Key-value inspector sidebars**: use [Property grid](/arc/property-grid) for editing typed properties of a single selected object.
- **Cross-tab OLAP aggregation cubes**: use [Pivot grid](/arc/pivot-grid) and [Pivot builder](/arc/pivot-builder) when users dynamically pivot dimensions across rows and columns.

## Usage

Install `AwAUI.Arc.DataGrid` and register Arc theme tokens and DataGrid controls once during application startup:

```bash
dotnet add package AwAUI.Arc.DataGrid
```

```csharp
ArcTheme.Register();
AwA.Arc.DataGrid.ArcDataGridControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

Bind a `DataGridStore` (or `Columns` and `Rows` directly) to `<DataGrid />` inside `@using AwA.Arc.DataGrid`:

```xml
@using AwA.Arc.DataGrid

<DataGrid Store="@_store"
          Title="Enterprise ARR Ledger"
          Height="460"
          ShowToolbar="true"
          ShowTotals="true"
          ShowStatusBar="true"
          ShowGroupPanel="true"
          Striped="true"
          OnCellsChanged="@HandleCellsChanged"
          OnSelectionChanged="@HandleSelectionChanged" />
```

### Programmatic C# usage

Create `DataGridColumn` definitions and `DataGridRow` records inside a `DataGridStore`, attach conditional formatting or custom `CellTemplate` / `CellEditorTemplate` hooks, and mount `AwA.Arc.DataGrid.DataGrid`:

```csharp
using AwA.Arc.DataGrid;

var columns = new[]
{
    new DataGridColumn("account", "Account") { Width = 180, PinSide = DataGridPinSide.Left, Editable = true },
    new DataGridColumn("region", "Region") { Width = 110, ColumnType = DataGridColumnType.Select, SelectOptions = ["NA", "EMEA", "APAC"] },
    new DataGridColumn("seats", "Seats") { Width = 90, ColumnType = DataGridColumnType.Number, Editable = true, Aggregate = DataGridAggregate.Sum },
    new DataGridColumn("arr", "ARR") { Width = 130, ColumnType = DataGridColumnType.Currency, CurrencySymbol = "$", Decimals = 0, Aggregate = DataGridAggregate.Sum },
};

var store = new DataGridStore(columns, rows);

var grid = new AwA.Arc.DataGrid.DataGrid
{
    Store = store,
    Title = "Enterprise ARR Ledger",
    ShowToolbar = true,
    ShowTotals = true,
    ShowStatusBar = true,
    AllowAddRow = true,
    Height = 460f,
    OnExportText = (format, payload) => SaveExport(format, payload),
};
```

### Filtering, grouping, validation, and export

- **Filtering & Find**: header filter popups combine value checklists with type-aware condition operators (`AND`/`OR` combinators), active filter chips, filter history presets, and an optional live filter row (`DefaultFilterRowMode`). Press `Ctrl+F` to open the regex-capable find and replace bar.
- **Validation**: attach `DataGridColumn.Validator` or `ValidationRules` and set `ShowValidationErrors="true"` to highlight invalid cells and render the bottom validation summary panel.
- **Master-detail**: provide `DetailRowBuilder`, `DetailTabs`, or `DetailAsyncLoader` to expand rich per-row detail panels directly beneath rows.
- **Export & persistence**: export via toolbar actions or `DataGridExporter` (`CSV`, `TSV`, `JSON`, OOXML `.xlsx`, `HTML`, `PDF` with print preview via `Ctrl+P`), and persist column widths, order, pins, grouping, filters, and density as AOT-safe JSON via `OnLayoutChanged` and `SetLayoutState`.

## Anatomy and states

1. **Toolbar** (`ShowToolbar`): search box, filter row toggle, group panel toggle, column chooser, density switcher, view-mode switcher (`ShowViewSwitcher`), undo/redo triggers, and export menu.
2. **Drag-and-drop Group Panel** (`ShowGroupPanel` or active drag): chip strip for nested grouping and `ShowGroupFooters` summary rows.
3. **Virtualized Viewport**: pinned left/right column panes, pinned top/bottom row bands, optional banded `ColumnGroups`, frozen row-number (`ShowRowNumbers`) and selection checkbox (`ShowCheckboxes`) gutters, and overscan-buffered center cells (`overscanRows: 6`, `overscanColumns: 2`).
4. **Active Filter & Validation Summary Strips**: bottom filter chip bar and clickable validation error summary.
5. **Status Bar** (`data-slot="arc-datagrid-statusbar"`): live cell address, selected range `Count` / `Sum` / `Avg`, remote pagination controls (when `RemoteSource` is set), status messages, and quick `Undo (N)` action.

### Interaction states

- **Loading (`IsLoading` or remote `DataGridLoadState.Loading`)**: replaces the viewport with a structured loading overlay and suppresses conflicting mutations.
- **Error (`ErrorMessage` or remote `DataGridLoadState.Error`)**: displays an error overlay with a retry button wired to `OnRetry` or `RemoteSource` reload.
- **Inline editing & fill**: supports cell-range selection, drag-fill handles, and `Ctrl+D` fill-down across selected rows.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

`DataGrid` animates row reorder/sort transitions via `RowFlipAnimator` and cell-change flash highlights while keeping high-frequency scroll virtualization free of layout thrash. Motion respects `ArcThemeManager.MotionLevel`.

## Accessibility and keyboard

- Full keyboard cell navigation (`ArrowUp`/`Down`/`Left`/`Right`, `Tab`/`Shift+Tab`), range selection (`Shift` + arrows), and spreadsheet shortcuts operate directly on the grid viewport when inline editing is not active.
- Provide a descriptive `Title` or `aria-label` via `Rest` when placing multiple grids on a single dashboard.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowUp` / `ArrowDown` / `ArrowLeft` / `ArrowRight` | Moves cell focus (hold `Shift` to extend range selection; hold `Ctrl` / `⌘` to jump edges). |
| `Tab` / `Shift+Tab` | Moves horizontally across cells, wrapping between rows. |
| `Ctrl+Z` / `Ctrl+Shift+Z` (or `Ctrl+Y`) | Undoes or redoes cell edits, pastes, clears, and fills. |
| `Ctrl+C` / `Ctrl+X` / `Ctrl+V` | Copies, cuts, or pastes multi-range TSV/CSV/HTML selections. |
| `Ctrl+D` | Fills the top row's values down across the selected cell range. |
| `Ctrl+A` | Selects all visible rows and columns. |
| `Ctrl+F` / `Ctrl+P` | Opens the find & replace bar or print preview modal. |

## Responsive and performance notes

- **Two-axis virtualization**: `DataGridViewportLayout` slices both vertical rows and horizontal center columns (`LastCenterColumnWindow`) using fixed or variable (`AutoRowHeight` / expanded detail) line heights. Set `ViewportWidth` when deterministic server/headless horizontal column windowing is required before browser measurement.
- **NativeAOT safe**: layout state snapshots and `DataGridExporter` CSV/TSV/JSON/XLSX writers avoid runtime reflection.

## API reference

Public properties and callbacks on `AwA.Arc.DataGrid.DataGrid`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowAddRow` | `bool` | `false` | Enables inline creation of new rows via the toolbar or `NewRowFactory`. |
| `AutoRowHeight` | `bool` | `false` | Computes variable row heights automatically for wrapped text cells. |
| `Culture` | `CultureInfo?` | `null` | Culture used for number, currency, date formatting, and condition parsing. |
| `DefaultDensity` | `DataGridDensity` | `DataGridDensity.Standard` | Initial uncontrolled row density preset. |
| `DefaultFilterRowMode` | `DataGridFilterRowMode` | `DataGridFilterRowMode.Live` | Initial filter-row evaluation timing (`Live` vs manual apply). |
| `DefaultViewMode` | `DataGridViewMode` | `DataGridViewMode.Table` | Initial presentation mode (`Table`, `Card`, `Tile`, or `Layout`). |
| `DetailRowHeight` | `float` | `160` | Default height in pixels added for expanded master-detail panels. |
| `ErrorMessage` | `string?` | `null` | Explicit error message triggering the error + retry overlay. |
| `Height` | `float` | `460` | Viewport height of the grid body in device-independent pixels. |
| `IsLoading` | `bool` | `false` | Displays the loading overlay and prevents edits while data loads. |
| `PageSize` | `int` | `50` | Number of rows requested per page when `RemoteSource` is active. |
| `PrintOptions` | `DataGridPrintOptions?` | `null` | Default print and PDF export configuration. |
| `RemoteSource` | `IDataGridRemoteSource?` | `null` | Optional server-side paging, sorting, filtering, and totals provider. |
| `SearchPlaceholder` | `string` | `"Search..."` | Placeholder text displayed in the toolbar search box. |
| `ShowCheckboxes` | `bool` | `true` | Displays row-selection checkboxes in the leading gutter. |
| `ShowGroupFooters` | `bool` | `false` | Renders summary footer rows beneath each expanded group. |
| `ShowGroupPanel` | `bool` | `false` | Always displays the drag-and-drop grouping chip bar above the grid. |
| `ShowRowNumbers` | `bool` | `true` | Displays 1-based row indices in the leading gutter. |
| `ShowStatusBar` | `bool` | `true` | Displays the bottom selection address, range aggregates, and undo bar. |
| `ShowToolbar` | `bool` | `true` | Shows search, filter, grouping, density, and export controls. |
| `ShowTotals` | `bool` | `true` | Displays the bottom aggregation footer (`Sum`/`Avg`/`Min`/`Max`/`Count`). |
| `ShowValidationErrors` | `bool` | `false` | Highlights invalid cells and enables the validation summary strip. |
| `ShowViewSwitcher` | `bool` | `true` | Displays the `Table`/`Card`/`Tile`/`Layout` view-mode switcher in the toolbar. |
| `Store` | `DataGridStore?` | `null` | Mutable column/row store with validation, undo/redo, TSV paste, and fill-series. |
| `Striped` | `bool` | `false` | Alternates subtle row background striping. |
| `Title` | `string?` | `null` | Primary header title displayed in the grid chrome. |
| `ViewportWidth` | `double` | `0` | Optional explicit viewport width in pixels for deterministic horizontal column virtualization. |
| `ColumnGroups` | `IReadOnlyList<DataGridColumnGroup>?` | `null` | Optional multi-level banded column header groups. |
| `Columns` | `IReadOnlyList<DataGridColumn>?` | `null` | Column definitions used when `Store` is not provided. |
| `ConditionalFormatRules` | `IReadOnlyList<DataGridConditionalFormatRule>?` | `null` | Conditional formatting rules (cell/row styles, data bars, color scales, icon sets). |
| `DetailTabs` | `IReadOnlyList<DataGridDetailTab>?` | `null` | Tabbed detail definitions rendered inside expanded master-detail rows. |
| `Rows` | `IReadOnlyList<DataGridRow>?` | `null` | Row records used when `Store` is not provided. |
| `CardTemplate` | `Func<DataGridRow, DataGridView, Node>?` | `null` | Custom node factory used when `ViewMode` is `Card`. |
| `DetailAsyncLoader` | `Func<DataGridRow, CancellationToken, Task<Node>>?` | `null` | Asynchronous detail loader invoked when a master-detail row expands. |
| `DetailRowBuilder` | `Func<DataGridRow, Node>?` | `null` | Synchronous detail node builder for expanded master-detail rows. |
| `LayoutTemplate` | `Func<DataGridRow, DataGridView, Node>?` | `null` | Custom node factory used when `ViewMode` is `Layout`. |
| `NewRowFactory` | `Func<DataGridStore, DataGridRow>?` | `null` | Factory creating default row objects when `AllowAddRow` adds a row. |
| `OnCellsChanged` | `Action<IReadOnlyList<DataGridCellChange>, DataGridChangeReason>?` | `null` | Invoked whenever cells mutate via edit, paste, cut, clear, fill, replace, or undo/redo. |
| `OnExportPdf` | `Action<byte[]>?` | `null` | Invoked with generated PDF bytes when PDF export runs. |
| `OnExportText` | `Action<DataGridExportFormat, string>?` | `null` | Invoked with serialized `CSV`, `TSV`, `JSON`, or `HTML` text on export. |
| `OnExportXlsx` | `Action<byte[]>?` | `null` | Invoked with generated OOXML `.xlsx` bytes when Excel export runs. |
| `OnLayoutChanged` | `Action<DataGridLayoutState>?` | `null` | Invoked when column order, widths, pins, grouping, sorting, or density change. |
| `OnPrintRequested` | `Action<DataGridPrintOptions>?` | `null` | Invoked when the user triggers printing from print preview. |
| `OnRetry` | `Action?` | `null` | Invoked when the user clicks retry in a local error state. |
| `OnRowClick` | `Action<DataGridRow>?` | `null` | Invoked when a grid row is clicked. |
| `OnSelectionChanged` | `Action<DataGridSelection>?` | `null` | Invoked whenever active cell, range, or checked-row selection changes. |
| `TileTemplate` | `Func<DataGridRow, DataGridView, Node>?` | `null` | Custom node factory used when `ViewMode` is `Tile`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveStore` | `DataGridStore` | `Resolved store` | Read-only active `DataGridStore` (either bound `Store` or internal store). |
| `CanRedo` | `bool` | `false` | Read-only flag indicating whether `Redo()` is available. |
| `CanUndo` | `bool` | `false` | Read-only flag indicating whether `Undo()` is available. |
| `CurrentLayout` | `DataGridViewportLayout` | `Empty` | Read-only computed viewport row and column windowing geometry. |
| `CurrentView` | `DataGridView` | `Empty` | Read-only materialized filtered, sorted, and grouped view projection. |
| `FindController` | `DataGridFindController` | `Instance` | Read-only find/replace controller managing active match highlights. |
| `LastCenterColumnWindow` | `ValueTuple<int, int, double, double>` | `(0, -1, 0, 0)` | Read-only `(FirstCenter, LastCenter, LeftSpacer, RightSpacer)` virtualization window. |
| `Selection` | `DataGridSelection` | `Instance` | Read-only active cell, cell-range, and checked-row selection state. |
| `ViewMode` | `DataGridViewMode` | `Table` | Read-only current active view mode (`Table`, `Card`, `Tile`, `Layout`). |

## Supporting types

### `DataGridAggregate` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | No summary aggregation computed for this column. |
| `Sum` | `1` | Sums numeric values across visible or grouped rows. |
| `Avg` | `2` | Computes the arithmetic mean of numeric values. |
| `Min` | `3` | Computes the minimum value in the column. |
| `Max` | `4` | Computes the maximum value in the column. |
| `Count` | `5` | Counts non-empty cells in the column. |
| `Custom` | `6` | Delegates aggregation to a custom `DataGridAggregateDefinition`. |

### `DataGridAlign` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Left` | `0` | Left-aligns cell content and header text. |
| `Center` | `1` | Centers cell content and header text horizontally. |
| `Right` | `2` | Right-aligns cell content and header text (default for numeric types). |

### `DataGridCellAddress` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Row` | `int` | `—` | Zero-based display row index. |
| `Column` | `int` | `—` | Zero-based visible column index. |

### `DataGridCellChange` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `RowId` | `string` | `—` | Identifier of the mutated row. |
| `ColumnKey` | `string` | `—` | Key of the mutated column. |
| `OldValue` | `object?` | `—` | Cell value before the mutation. |
| `NewValue` | `object?` | `—` | Cell value after the mutation. |

### `DataGridCellError` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `RowId` | `string` | `—` | Identifier of the row containing the validation error. |
| `ColumnKey` | `string` | `—` | Key of the column containing the validation error. |
| `Message` | `string` | `—` | Human-readable validation error message. |

### `DataGridCellFormat` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Type` | `DataGridColumnType` | `—` | Column data type driving formatting rules. |
| `Decimals` | `int` | `—` | Decimal precision applied when formatting numeric values. |
| `CurrencySymbol` | `string` | `—` | Currency prefix or symbol used for `Currency` columns. |
| `FormatString` | `string?` | `—` | Optional .NET format string (for example `"N2"` or `"yyyy-MM-dd"`). |
| `IsNumeric` | `bool` | `—` | True when the formatted column represents a numeric quantity. |

### `DataGridCellRange` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Row0` | `int` | `—` | Anchor row index where selection began. |
| `Column0` | `int` | `—` | Anchor column index where selection began. |
| `Row1` | `int` | `—` | Active/focus row index where selection ends. |
| `Column1` | `int` | `—` | Active/focus column index where selection ends. |
| `MinRow` | `int` | `—` | Normalized top-most row index in the range. |
| `MaxRow` | `int` | `—` | Normalized bottom-most row index in the range. |
| `MinColumn` | `int` | `—` | Normalized left-most column index in the range. |
| `MaxColumn` | `int` | `—` | Normalized right-most column index in the range. |
| `RowCount` | `int` | `—` | Number of rows spanned by the normalized range. |
| `ColumnCount` | `int` | `—` | Number of columns spanned by the normalized range. |
| `CellCount` | `int` | `—` | Total number of cells (`RowCount * ColumnCount`) in the range. |
| `IsSingleCell` | `bool` | `—` | True when the range covers exactly one cell. |

### `DataGridChangeReason` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Edit` | `0` | Committed from an inline cell editor. |
| `Paste` | `1` | Applied from clipboard paste. |
| `Cut` | `2` | Cleared as part of a clipboard cut operation. |
| `Clear` | `3` | Cleared via `Delete` or programmatic clear. |
| `Fill` | `4` | Populated via drag-fill handle or `Ctrl+D` fill-down. |
| `RowAdd` | `5` | Introduced by inserting a new row. |
| `RowDelete` | `6` | Triggered by deleting one or more rows. |
| `Replace` | `7` | Updated via find-and-replace. |
| `Undo` | `8` | Reverted by an undo transaction. |
| `Redo` | `9` | Re-applied by a redo transaction. |

### `DataGridColumn` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Unique column key matching row dictionary keys. |
| `Header` | `string` | `—` | Display header text. |
| `ColumnType` | `DataGridColumnType` | `—` | Column value type controlling formatting, sorting, filtering, and editing. |
| `Width` | `double` | `—` | Initial or preferred column width in pixels. |
| `MinWidth` | `double` | `—` | Minimum allowed width in pixels during resizing. |
| `MaxWidth` | `double` | `—` | Maximum allowed width in pixels during resizing. |
| `PinSide` | `DataGridPinSide` | `—` | Horizontal pinning edge (`None`, `Left`, or `Right`). |
| `Sortable` | `bool` | `—` | Whether clicking the header sorts by this column. |
| `Filterable` | `bool` | `—` | Whether the column participates in filter row and popup expressions. |
| `Editable` | `bool` | `—` | Whether cells in this column can be edited inline, pasted into, cleared, or filled. |
| `Hidden` | `bool` | `—` | Whether the column is hidden by default. |
| `Align` | `DataGridAlign?` | `—` | Explicit alignment; when `null`, numeric columns align right, booleans align center, and others align left. |
| `Format` | `string?` | `—` | Optional format string (e.g. `"N2"`, `"C2"`, `"P1"`, `"yyyy-MM-dd"`). |
| `Decimals` | `int` | `—` | Number of decimal places when formatting numeric values without an explicit format specifier. |
| `CurrencySymbol` | `string` | `—` | Currency symbol for `Currency` columns. |
| `SelectOptions` | `IReadOnlyList<string>?` | `—` | Allowed options for `Select` columns. |
| `Aggregate` | `DataGridAggregate` | `—` | Summary aggregation function displayed in totals and group header rows. |
| `Validator` | `Func<object, DataGridValidationResult>?` | `—` | Optional validator invoked before committing edits to cells in this column. |
| `ValidationRules` | `IReadOnlyList<DataGridValidationRule>?` | `—` | Declarative validation rules evaluated alongside `Validator`. |
| `Band` | `string?` | `—` | Optional column band/group header path (e.g. `"Sales"` or `"Sales/Q1"`) for multi-level headers. |

### `DataGridColumnGroup` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for the banded header group. |
| `Header` | `string` | `—` | Visible band header label spanning child columns. |
| `ColumnKeys` | `IReadOnlyList<string>` | `—` | Column keys belonging directly to this band header. |
| `Children` | `IReadOnlyList<DataGridColumnGroup>?` | `—` | Optional nested child column groups for multi-level banded headers. |

### `DataGridColumnType` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Text` | `0` | Single-line plain text value. |
| `Number` | `1` | Numeric scalar formatted and sorted numerically. |
| `Currency` | `2` | Monetary amount prefixed with `CurrencySymbol`. |
| `Percent` | `3` | Ratio formatted as a percentage. |
| `Boolean` | `4` | True/false value rendered as an interactive checkbox or switch. |
| `Date` | `5` | Calendar date without time-of-day display. |
| `Select` | `6` | Enumerated string chosen from `SelectOptions`. |
| `Badge` | `7` | Categorical status rendered inside a semantic pill badge. |
| `DateTime` | `8` | Timestamp displaying both date and time components. |
| `MultilineText` | `9` | Wrapped multi-line text supporting `AutoRowHeight`. |
| `Image` | `10` | Thumbnail image resolved from a URI or source string. |
| `Sparkline` | `11` | Inline micro-trend series plotted inside the cell. |
| `Lookup` | `12` | Foreign-key lookup value resolved against reference items. |
| `Masked` | `13` | Pattern-masked text value (e.g. phone, tax ID, or code). |

### `DataGridConditionalFormatRule` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique rule identifier for toggling and persistence. |
| `Name` | `string` | `—` | Human-readable rule label shown in formatting menus. |
| `ColumnKey` | `string` | `—` | Target column key; empty or null applies when `RowLevel` is true. |
| `RuleType` | `DataGridConditionalRuleType` | `—` | Evaluation rule kind (value comparison, expression, top-N, duplicate, etc.). |
| `VisualType` | `DataGridConditionalVisualType` | `—` | Visual presentation (cell style, data bar, color scale, or icon set). |
| `Priority` | `int` | `—` | Evaluation priority (lower numbers take precedence). |
| `Enabled` | `bool` | `—` | Whether the conditional formatting rule is currently active. |
| `Operator` | `DataGridFilterOperator` | `—` | Comparison operator used for rule-based conditions. |
| `Value` | `string?` | `—` | Primary comparison threshold or target value. |
| `ValueTo` | `string?` | `—` | Upper bound value for range operators such as `Between`. |
| `Expression` | `string?` | `—` | Formula or expression evaluated per row when using expression rules. |
| `TextPattern` | `string?` | `—` | Substring or regex pattern matched against text cells. |
| `TopNCount` | `int` | `—` | Rank count or percentage threshold for Top/Bottom N rules. |
| `TopNIsPercent` | `bool` | `—` | When true, interprets `TopNCount` as a percentage instead of an absolute count. |
| `TopNBottom` | `bool` | `—` | When true, selects the bottom N items instead of the top N. |
| `Predicate` | `Func<object, DataGridRow, bool>?` | `—` | Custom C# predicate `(cellValue, row) => bool` for programmatic highlighting. |
| `RowLevel` | `bool` | `—` | When true, applies style formatting across the entire row. |
| `BackgroundCss` | `string?` | `—` | CSS background class or token applied when the rule matches. |
| `ForegroundCss` | `string?` | `—` | CSS text color class or token applied when the rule matches. |
| `FontWeight` | `string?` | `—` | Optional CSS font-weight override applied when the rule matches. |

## Related

- [Table](/arc/table): Lightweight semantic data table for smaller read-only datasets.
- [Tree table](/arc/tree-table): Expandable hierarchical tree grid for parent-child datasets.
- [Property grid](/arc/property-grid): Key-value property inspector for object attributes.
- [Pivot grid](/arc/pivot-grid): Multi-dimensional cross-tab aggregation table.
- [Dock layout](/arc/dock-layout): IDE-grade docking workspace often hosting `DataGrid` document panes.

## Source

- `src/AwA.Arc.DataGrid/UI/DataGrid.cs`
- NuGet package: `AwAUI.Arc.DataGrid`
