---
title: "DataGrid (Spreadsheet)"
summary: "Virtualized spreadsheet-grade data grid supporting 10k+ rows, pinned columns/rows, grouping, inline editing, smart fill series, find and CSV/TSV/JSON/XLSX export."
---

<Demo name="Virtualized Spreadsheet DataGrid" />

## When to use

`AwA.Arc.DataGrid.DataGrid` — Virtualized spreadsheet-grade data grid supporting 10k+ rows, pinned columns/rows, grouping, inline editing, smart fill series, find and CSV/TSV/JSON/XLSX export.

- Use when you need virtualized spreadsheet-grade data grid supporting 10k+ rows, pinned columns/rows, grouping, inline editing, smart fill series, find and CSV/TSV/JSON/XLSX export.
- **IDE and desktop workbenches**: compose dockable panes, command ribbons, node-graph editors, or spreadsheet-grade grids.
- **Agent-driven UI surfaces**: render declarative protocol payloads with two-way data bindings and typed action dispatch.
- **Long-form block authoring**: edit rich documents with code blocks, tables, and live Markdown/HTML round-tripping.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.DataGrid` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.DataGrid
```

```csharp
ArcTheme.Register();
AwA.Arc.DataGrid.ArcDataGridControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

### Interaction states

- **Loading** (`IsLoading`): indicates asynchronous progress and prevents duplicate triggers while active.
- **Error / Invalid**: surfaces semantic danger styling and validation feedback without shifting surrounding layout.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Full-featured spreadsheet-grade interactive DataGrid component for AwAUI: virtualized scrolling (vertical & horizontal) for 10,000+ rows, pinned left/right columns, pinned top/bottom rows, banded column headers, drag-to-reorder columns and group chips, multi-column sorting, header filter popups (checklist + type-aware condition operators + AND/OR), bottom active filter chips, filter history & builder, typed filter row, nested grouping with group footers & custom/multiple aggregates, master-detail expandable rows (custom/tabs/sub-table/async lazy-load), auto row height, text wrap, cell merging, conditional formatting (rules/data bars/color scales/icon sets), sparklines, richer inline editors, declarative validation & error summary, multi-range clipboard (TSV/CSV/HTML + tile paste), full Undo/Redo, find & replace (with regex & highlight), CSV/TSV/JSON/XLSX/HTML/PDF export with scope selector & print preview, remote server-side paging mode, pluggable Card/Tile/Layout views, and AOT-safe JSON layout state persistence.
- **Performance**: Virtualized spreadsheet-grade data grid supporting 10k+ rows, pinned columns/rows, grouping, inline editing, smart fill series, find and CSV/TSV/JSON/XLSX export.
- **Performance**: Full-featured spreadsheet-grade interactive DataGrid component for AwAUI: virtualized scrolling (vertical & horizontal) for 10,000+ rows, pinned left/right columns, pinned top/bottom rows, banded column headers, drag-to-reorder columns and group chips, multi-column sorting, header filter popups (checklist + type-aware condition operators + AND/OR), bottom active filter chips, filter history & builder, typed filter row, nested grouping with group footers & custom/multiple aggregates, master-detail expandable rows (custom/tabs/sub-table/async lazy-load), auto row height, text wrap, cell merging, conditional formatting (rules/data bars/color scales/icon sets), sparklines, richer inline editors, declarative validation & error summary, multi-range clipboard (TSV/CSV/HTML + tile paste), full Undo/Redo, find & replace (with regex & highlight), CSV/TSV/JSON/XLSX/HTML/PDF export with scope selector & print preview, remote server-side paging mode, pluggable Card/Tile/Layout views, and AOT-safe JSON layout state persistence.

## API reference

Public properties and callbacks on `AwA.Arc.DataGrid.DataGrid`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowAddRow` | `bool` | `false` | Controls the allow add row behavior or state. |
| `AutoRowHeight` | `bool` | `false` | Controls the auto row height behavior or state. |
| `Culture` | `CultureInfo?` | `null` | Controls the culture setting. |
| `DefaultDensity` | `DataGridDensity` | `DataGridDensity.Standard` | Selects the default density mode or option. |
| `DefaultFilterRowMode` | `DataGridFilterRowMode` | `DataGridFilterRowMode.Live` | Selects the default filter row mode mode or option. |
| `DefaultViewMode` | `DataGridViewMode` | `DataGridViewMode.Table` | Selects the default view mode mode or option. |
| `DetailRowHeight` | `float` | `160` | Controls the detail row height setting. |
| `ErrorMessage` | `string?` | `null` | Text value controlling the component's error message content. |
| `Height` | `float` | `460` | Height of the component or drawing surface, in device-independent units. |
| `IsLoading` | `bool` | `false` | Shows the component's loading state and suppresses normal activation while loading. |
| `PageSize` | `int` | `50` | Controls the page size setting. |
| `PrintOptions` | `DataGridPrintOptions?` | `null` | Controls the print options setting. |
| `RemoteSource` | `IDataGridRemoteSource?` | `null` | Controls the remote source setting. |
| `SearchPlaceholder` | `string` | `"Search..."` | Placeholder text displayed in the search input. |
| `ShowCheckboxes` | `bool` | `true` | Controls whether the checkboxes is visible. |
| `ShowGroupFooters` | `bool` | `false` | When true, renders summary footer rows under each expanded group. |
| `ShowGroupPanel` | `bool` | `false` | When true, always displays the drag-and-drop group panel strip. |
| `ShowRowNumbers` | `bool` | `true` | Controls whether the row numbers is visible. |
| `ShowStatusBar` | `bool` | `true` | Controls whether the status bar is visible. |
| `ShowToolbar` | `bool` | `true` | Shows search, filter, grouping, density and export toolbar. |
| `ShowTotals` | `bool` | `true` | Displays bottom aggregation footer (Sum/Avg/Min/Max/Count). |
| `ShowValidationErrors` | `bool` | `false` | Controls whether the validation errors is visible. |
| `ShowViewSwitcher` | `bool` | `true` | When true, displays the view-mode switcher (Table/Card/Tile/Layout) in the toolbar. |
| `Store` | `DataGridStore?` | `null` | Column/row data store with validation, undo/redo, TSV paste and fill-series. |
| `Striped` | `bool` | `false` | Controls the striped behavior or state. |
| `Title` | `string?` | `null` | Primary title displayed by the component. |
| `ViewportWidth` | `double` | `0` | Optional explicit viewport width in pixels for deterministic horizontal column virtualization. |
| `ColumnGroups` | `IReadOnlyList<DataGridColumnGroup>?` | `null` | Optional multi-level banded column header groups. |
| `Columns` | `IReadOnlyList<DataGridColumn>?` | `null` | Column definitions used when Store is not provided. |
| `ConditionalFormatRules` | `IReadOnlyList<DataGridConditionalFormatRule>?` | `null` | Optional conditional formatting rules (styles, data bars, color scales, icon sets). |
| `DetailTabs` | `IReadOnlyList<DataGridDetailTab>?` | `null` | Collection or structured detail tabs data consumed by the component. |
| `Rows` | `IReadOnlyList<DataGridRow>?` | `null` | Row records used when Store is not provided. |
| `CardTemplate` | `Func<DataGridRow, DataGridView, Node>?` | `null` | Invoked when the card template event occurs; inspect the delegate signature for its event payload. |
| `DetailAsyncLoader` | `Func<DataGridRow, CancellationToken, Task<Node>>?` | `null` | Invoked when the detail async loader event occurs; inspect the delegate signature for its event payload. |
| `DetailRowBuilder` | `Func<DataGridRow, Node>?` | `null` | Invoked when the detail row builder event occurs; inspect the delegate signature for its event payload. |
| `LayoutTemplate` | `Func<DataGridRow, DataGridView, Node>?` | `null` | Invoked when the layout template event occurs; inspect the delegate signature for its event payload. |
| `NewRowFactory` | `Func<DataGridStore, DataGridRow>?` | `null` | Invoked when the new row factory event occurs; inspect the delegate signature for its event payload. |
| `OnCellsChanged` | `Action<IReadOnlyList<DataGridCellChange>, DataGridChangeReason>?` | `null` | Invoked after cells changes; inspect the delegate signature for the updated value or event payload. |
| `OnExportPdf` | `Action<byte[]>?` | `null` | Invoked when the export pdf event occurs; inspect the delegate signature for its event payload. |
| `OnExportText` | `Action<DataGridExportFormat, string>?` | `null` | Invoked when the export text event occurs; inspect the delegate signature for its event payload. |
| `OnExportXlsx` | `Action<byte[]>?` | `null` | Invoked when the export xlsx event occurs; inspect the delegate signature for its event payload. |
| `OnLayoutChanged` | `Action<DataGridLayoutState>?` | `null` | Invoked after layout changes; inspect the delegate signature for the updated value or event payload. |
| `OnPrintRequested` | `Action<DataGridPrintOptions>?` | `null` | Invoked when the print requested event occurs; inspect the delegate signature for its event payload. |
| `OnRetry` | `Action?` | `null` | Invoked when the user requests a retry. |
| `OnRowClick` | `Action<DataGridRow>?` | `null` | Invoked when the row click event occurs; inspect the delegate signature for its event payload. |
| `OnSelectionChanged` | `Action<DataGridSelection>?` | `null` | Invoked after selection changes; inspect the delegate signature for the updated value or event payload. |
| `TileTemplate` | `Func<DataGridRow, DataGridView, Node>?` | `null` | Invoked when the tile template event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveStore` | `DataGridStore` | `not extracted` | Read-only active store state exposed by the component. |
| `CanRedo` | `bool` | `not extracted` | Read-only can redo state exposed by the component. |
| `CanUndo` | `bool` | `not extracted` | Read-only can undo state exposed by the component. |
| `CurrentLayout` | `DataGridViewportLayout` | `not extracted` | Read-only current layout state exposed by the component. |
| `CurrentView` | `DataGridView` | `not extracted` | Read-only current view state exposed by the component. |
| `FindController` | `DataGridFindController` | `not extracted` | Read-only find controller state exposed by the component. |
| `LastCenterColumnWindow` | `ValueTuple<int, int, double, double>` | `not extracted` | Read-only last center column window state exposed by the component. |
| `Selection` | `DataGridSelection` | `not extracted` | Read-only selection state exposed by the component. |
| `ViewMode` | `DataGridViewMode` | `not extracted` | Read-only view mode state exposed by the component. |

## Supporting types

### `DataGridAggregate` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` |  |
| `Sum` | `1` |  |
| `Avg` | `2` |  |
| `Min` | `3` |  |
| `Max` | `4` |  |
| `Count` | `5` |  |
| `Custom` | `6` |  |

### `DataGridAlign` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Left` | `0` |  |
| `Center` | `1` |  |
| `Right` | `2` |  |

### `DataGridCellAddress` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Row` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Column` | `int` | `—` | Numeric value supplied by the consuming application. |

### `DataGridCellChange` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `RowId` | `string` | `—` | Text data supplied by the consuming application. |
| `ColumnKey` | `string` | `—` | Text data supplied by the consuming application. |
| `OldValue` | `object?` | `—` | Structured data supplied by the consuming application. |
| `NewValue` | `object?` | `—` | Structured data supplied by the consuming application. |

### `DataGridCellError` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `RowId` | `string` | `—` | Text data supplied by the consuming application. |
| `ColumnKey` | `string` | `—` | Text data supplied by the consuming application. |
| `Message` | `string` | `—` | Text data supplied by the consuming application. |

### `DataGridCellFormat` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Type` | `DataGridColumnType` | `—` | Structured data supplied by the consuming application. |
| `Decimals` | `int` | `—` | Numeric value supplied by the consuming application. |
| `CurrencySymbol` | `string` | `—` | Text data supplied by the consuming application. |
| `FormatString` | `string?` | `—` | Text data supplied by the consuming application. |
| `IsNumeric` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `DataGridCellRange` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Row0` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Column0` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Row1` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Column1` | `int` | `—` | Numeric value supplied by the consuming application. |
| `MinRow` | `int` | `—` | Numeric value supplied by the consuming application. |
| `MaxRow` | `int` | `—` | Numeric value supplied by the consuming application. |
| `MinColumn` | `int` | `—` | Numeric value supplied by the consuming application. |
| `MaxColumn` | `int` | `—` | Numeric value supplied by the consuming application. |
| `RowCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `ColumnCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `CellCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `IsSingleCell` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `DataGridChangeReason` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Edit` | `0` |  |
| `Paste` | `1` |  |
| `Cut` | `2` |  |
| `Clear` | `3` |  |
| `Fill` | `4` |  |
| `RowAdd` | `5` |  |
| `RowDelete` | `6` |  |
| `Replace` | `7` |  |
| `Undo` | `8` |  |
| `Redo` | `9` |  |

### `DataGridColumn` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Unique column key matching row dictionary keys. |
| `Header` | `string` | `—` | Display header text. |
| `ColumnType` | `DataGridColumnType` | `—` | Column value type controlling formatting, sorting, filtering, and editing. |
| `Width` | `double` | `—` | Initial or preferred column width in pixels. |
| `MinWidth` | `double` | `—` | Minimum allowed width in pixels during resizing. |
| `MaxWidth` | `double` | `—` | Maximum allowed width in pixels during resizing. |
| `PinSide` | `DataGridPinSide` | `—` | Horizontal pinning edge (None, Left, or Right). |
| `Sortable` | `bool` | `—` | Whether clicking the header sorts by this column. |
| `Filterable` | `bool` | `—` | Whether the column participates in filter row expressions. |
| `Editable` | `bool` | `—` | Whether cells in this column can be edited inline, pasted into, cleared, or filled. |
| `Hidden` | `bool` | `—` | Whether the column is hidden by default. |
| `Align` | `DataGridAlign?` | `—` | Explicit alignment; when null, numeric columns align right, booleans align center, and others align left. |
| `Format` | `string?` | `—` | Optional format string (e.g. `"N2"`, `"C2"`, `"P1"`, `"yyyy-MM-dd"`). |
| `Decimals` | `int` | `—` | Number of decimal places when formatting numeric values without an explicit numeric format specifier. |
| `CurrencySymbol` | `string` | `—` | Currency symbol for Currency columns. |
| `SelectOptions` | `IReadOnlyList<string>?` | `—` | Allowed options for Select columns. |
| `Aggregate` | `DataGridAggregate` | `—` | Summary aggregation function displayed in totals and group header rows. |
| `Validator` | `Func<object, DataGridValidationResult>?` | `—` | Optional validator invoked before committing edits to cells in this column. |
| `ValidationRules` | `IReadOnlyList<DataGridValidationRule>?` | `—` | Declarative validation rules evaluated alongside Validator. |
| `Band` | `string?` | `—` | Optional column band/group header path (e.g. `"Sales"` or `"Sales/Q1"`) for multi-level headers. |

### `DataGridColumnGroup` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Header` | `string` | `—` | Text data supplied by the consuming application. |
| `ColumnKeys` | `IReadOnlyList<string>` | `—` | Column keys belonging directly to this band header. |
| `Children` | `IReadOnlyList<DataGridColumnGroup>?` | `—` | Optional nested child column groups for multi-level banded headers. |

### `DataGridColumnType` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Text` | `0` |  |
| `Number` | `1` |  |
| `Currency` | `2` |  |
| `Percent` | `3` |  |
| `Boolean` | `4` |  |
| `Date` | `5` |  |
| `Select` | `6` |  |
| `Badge` | `7` |  |
| `DateTime` | `8` |  |
| `MultilineText` | `9` |  |
| `Image` | `10` |  |
| `Sparkline` | `11` |  |
| `Lookup` | `12` |  |
| `Masked` | `13` |  |

### `DataGridConditionalFormatRule` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `ColumnKey` | `string` | `—` | Target column key; empty or null applies when RowLevel is true or across matching cells. |
| `RuleType` | `DataGridConditionalRuleType` | `—` | Structured data supplied by the consuming application. |
| `VisualType` | `DataGridConditionalVisualType` | `—` | Structured data supplied by the consuming application. |
| `Priority` | `int` | `—` | Evaluation priority (lower numbers take precedence). |
| `Enabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Operator` | `DataGridFilterOperator` | `—` | Structured data supplied by the consuming application. |
| `Value` | `string?` | `—` | Primary value carried by the model. |
| `ValueTo` | `string?` | `—` | Text data supplied by the consuming application. |
| `Expression` | `string?` | `—` | Text data supplied by the consuming application. |
| `TextPattern` | `string?` | `—` | Text data supplied by the consuming application. |
| `TopNCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `TopNIsPercent` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `TopNBottom` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Predicate` | `Func<object, DataGridRow, bool>?` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `RowLevel` | `bool` | `—` | When true, applies style formatting across the whole row. |
| `BackgroundCss` | `string?` | `—` | Text data supplied by the consuming application. |
| `ForegroundCss` | `string?` | `—` | Text data supplied by the consuming application. |
| `FontWeight` | `string?` | `—` | Text data supplied by the consuming application. |

## Related

- [Dock layout](/arc/dock-layout): IDE-grade docking workspace with split panes, document tabs, auto-hide strips, floating windows, MRU switcher and AOT JSON layout persistence.
- [Ribbon](/arc/ribbon): Responsive Office-style command ribbon with contextual tabs, Quick Access Toolbar, progressive collapse priorities and minimized mode.
- [Workflow canvas](/arc/workflow-canvas): Interactive node-graph workflow editor with typed ports, Bézier/orthogonal edges, minimap, zoom controls, auto-layout, clipboard and undo/redo.
- [Rich text editor](/arc/rich-text-editor): Structured block-based rich text editor with formatting toolbar, syntax-highlighted code blocks, tables, task lists and Markdown/HTML round-trip.
- [A2UI surface](/arc/a2ui-surface): Agent-driven declarative UI protocol (A2UI v1.0) renderer with Basic & Arc catalogs, JSON Pointer two-way bindings, functions and outbound action dispatch.

## Source

- `src/AwA.Arc.DataGrid/UI/DataGrid.cs`
- NuGet package: `AwAUI.Arc.DataGrid`
