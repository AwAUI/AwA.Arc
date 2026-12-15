# DataGrid (Spreadsheet)

> Virtualized spreadsheet-grade data grid supporting 10k+ rows, pinned columns/rows, grouping, inline editing, smart fill series, find and CSV/TSV/JSON/XLSX export.

## Identity

- Kind: `component`
- Section / category: `Components` / `Applications`
- Class: `AwA.Arc.DataGrid.DataGrid`
- Install package: `AwAUI.Arc.DataGrid`
- Gallery: https://awaui.com/arc/core/spreadsheet-grid
- Canonical markdown: https://awaui.com/arc/components/spreadsheet-grid.md
- Generated from AwA.Arc `0.1.9`

## Agent selection contract

### Use this when
- Use when you need virtualized spreadsheet-grade data grid supporting 10k+ rows, pinned columns/rows, grouping, inline editing, smart fill series, find and CSV/TSV/JSON/XLSX export.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.DataGrid
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.DataGrid.ArcDataGridControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
var store = new DataGridStore(columns, rows);
new AwA.Arc.DataGrid.DataGrid
{
    Store = store,
    Title = "Enterprise ARR Ledger",
    ShowToolbar = true,
    ShowTotals = true,
    ShowStatusBar = true,
    Height = 460f,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Culture` | `CultureInfo?` | `null` | `set` | `configuration` | Controls the culture setting. |
| `DefaultDensity` | `DataGridDensity` | `DataGridDensity.Standard` | `set` | `configuration` | Selects the default density mode or option. |
| `Height` | `float` | `460` | `set` | `configuration` | Height of the component or drawing surface, in device-independent units. |
| `SearchPlaceholder` | `string` | `"Search..."` | `set` | `configuration` | Placeholder text displayed in the search input. |
| `ShowCheckboxes` | `bool` | `true` | `set` | `configuration` | Controls whether the checkboxes is visible. |
| `ShowRowNumbers` | `bool` | `true` | `set` | `configuration` | Controls whether the row numbers is visible. |
| `ShowStatusBar` | `bool` | `true` | `set` | `configuration` | Controls whether the status bar is visible. |
| `ShowToolbar` | `bool` | `true` | `set` | `configuration` | Shows search, filter, grouping, density and export toolbar. |
| `ShowTotals` | `bool` | `true` | `set` | `configuration` | Displays bottom aggregation footer (Sum/Avg/Min/Max/Count). |
| `Store` | `DataGridStore?` | `null` | `set` | `configuration` | Column/row data store with validation, undo/redo, TSV paste and fill-series. |
| `Striped` | `bool` | `false` | `set` | `configuration` | Controls the striped behavior or state. |
| `Title` | `string?` | `null` | `set` | `configuration` | Primary title displayed by the component. |
| `Columns` | `IReadOnlyList<DataGridColumn>?` | `null` | `set` | `data` | Column definitions used when Store is not provided. |
| `Rows` | `IReadOnlyList<DataGridRow>?` | `null` | `set` | `data` | Row records used when Store is not provided. |
| `OnCellsChanged` | `Action<IReadOnlyList<DataGridCellChange>, DataGridChangeReason>?` | `null` | `set` | `callback` | Invoked after cells changes; inspect the delegate signature for the updated value or event payload. |
| `OnExportText` | `Action<DataGridExportFormat, string>?` | `null` | `set` | `callback` | Invoked when the export text event occurs; inspect the delegate signature for its event payload. |
| `OnExportXlsx` | `Action<byte[]>?` | `null` | `set` | `callback` | Invoked when the export xlsx event occurs; inspect the delegate signature for its event payload. |
| `OnLayoutChanged` | `Action<DataGridLayoutState>?` | `null` | `set` | `callback` | Invoked after layout changes; inspect the delegate signature for the updated value or event payload. |
| `OnRowClick` | `Action<DataGridRow>?` | `null` | `set` | `callback` | Invoked when the row click event occurs; inspect the delegate signature for its event payload. |
| `OnSelectionChanged` | `Action<DataGridSelection>?` | `null` | `set` | `callback` | Invoked after selection changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveStore` | `DataGridStore` | `not extracted` | `get` | `read-only` | Read-only active store state exposed by the component. |
| `CanRedo` | `bool` | `not extracted` | `get` | `read-only` | Read-only can redo state exposed by the component. |
| `CanUndo` | `bool` | `not extracted` | `get` | `read-only` | Read-only can undo state exposed by the component. |
| `FindController` | `DataGridFindController` | `not extracted` | `get` | `read-only` | Read-only find controller state exposed by the component. |
| `Selection` | `DataGridSelection` | `not extracted` | `get` | `read-only` | Read-only selection state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `DataGridAggregate` (enum)

Summary aggregation function for totals and group headers.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` |  |
| `Sum` | `` | `1` |  |
| `Avg` | `` | `2` |  |
| `Min` | `` | `3` |  |
| `Max` | `` | `4` |  |
| `Count` | `` | `5` |  |

### `DataGridAlign` (enum)

Horizontal text alignment of a DataGridColumn.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Left` | `` | `0` |  |
| `Center` | `` | `1` |  |
| `Right` | `` | `2` |  |

### `DataGridCellAddress` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Row` | `int` | `` | Numeric value supplied by the consuming application. |
| `Column` | `int` | `` | Numeric value supplied by the consuming application. |

### `DataGridCellChange` (record)

Single cell mutation recorded in history and change events.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `RowId` | `string` | `` | Text data supplied by the consuming application. |
| `ColumnKey` | `string` | `` | Text data supplied by the consuming application. |
| `OldValue` | `object?` | `` | Structured data supplied by the consuming application. |
| `NewValue` | `object?` | `` | Structured data supplied by the consuming application. |

### `DataGridCellFormat` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Type` | `DataGridColumnType` | `` | Structured data supplied by the consuming application. |
| `Decimals` | `int` | `` | Numeric value supplied by the consuming application. |
| `CurrencySymbol` | `string` | `` | Text data supplied by the consuming application. |
| `FormatString` | `string?` | `` | Text data supplied by the consuming application. |
| `IsNumeric` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `DataGridCellRange` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Row0` | `int` | `` | Numeric value supplied by the consuming application. |
| `Column0` | `int` | `` | Numeric value supplied by the consuming application. |
| `Row1` | `int` | `` | Numeric value supplied by the consuming application. |
| `Column1` | `int` | `` | Numeric value supplied by the consuming application. |
| `MinRow` | `int` | `` | Numeric value supplied by the consuming application. |
| `MaxRow` | `int` | `` | Numeric value supplied by the consuming application. |
| `MinColumn` | `int` | `` | Numeric value supplied by the consuming application. |
| `MaxColumn` | `int` | `` | Numeric value supplied by the consuming application. |
| `RowCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `ColumnCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `CellCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `IsSingleCell` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `DataGridChangeReason` (enum)

Reason why cells or rows were mutated.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Edit` | `` | `0` |  |
| `Paste` | `` | `1` |  |
| `Cut` | `` | `2` |  |
| `Clear` | `` | `3` |  |
| `Fill` | `` | `4` |  |
| `RowAdd` | `` | `5` |  |
| `RowDelete` | `` | `6` |  |
| `Replace` | `` | `7` |  |
| `Undo` | `` | `8` |  |
| `Redo` | `` | `9` |  |

### `DataGridColumn` (class)

Column definition for DataGrid and DataGridStore.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Unique column key matching row dictionary keys. |
| `Header` | `string` | `` | Display header text. |
| `ColumnType` | `DataGridColumnType` | `` | Column value type controlling formatting, sorting, filtering, and editing. |
| `Width` | `double` | `` | Initial or preferred column width in pixels. |
| `MinWidth` | `double` | `` | Minimum allowed width in pixels during resizing. |
| `MaxWidth` | `double` | `` | Maximum allowed width in pixels during resizing. |
| `PinSide` | `DataGridPinSide` | `` | Horizontal pinning edge (None, Left, or Right). |
| `Sortable` | `bool` | `` | Whether clicking the header sorts by this column. |
| `Filterable` | `bool` | `` | Whether the column participates in filter row expressions. |
| `Editable` | `bool` | `` | Whether cells in this column can be edited inline, pasted into, cleared, or filled. |
| `Hidden` | `bool` | `` | Whether the column is hidden by default. |
| `Align` | `DataGridAlign?` | `` | Explicit alignment; when null, numeric columns align right, booleans align center, and others align left. |
| `Format` | `string?` | `` | Optional format string (e.g. `"N2"`, `"C2"`, `"P1"`, `"yyyy-MM-dd"`). |
| `Decimals` | `int` | `` | Number of decimal places when formatting numeric values without an explicit numeric format specifier. |
| `CurrencySymbol` | `string` | `` | Currency symbol for Currency columns. |
| `SelectOptions` | `IReadOnlyList<string>?` | `` | Allowed options for Select columns. |
| `Aggregate` | `DataGridAggregate` | `` | Summary aggregation function displayed in totals and group header rows. |
| `Validator` | `Func<object, DataGridValidationResult>?` | `` | Optional validator invoked before committing edits to cells in this column. |
| `IsNumeric` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `EffectiveAlign` | `DataGridAlign` | `` | Structured data supplied by the consuming application. |
| `CellFormat` | `DataGridCellFormat` | `` | Resolved format descriptor combining ColumnType, Decimals, CurrencySymbol, and Format. |

### `DataGridColumnType` (enum)

Data type, formatting, and editor mode of a DataGridColumn.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `` | `0` |  |
| `Number` | `` | `1` |  |
| `Currency` | `` | `2` |  |
| `Percent` | `` | `3` |  |
| `Boolean` | `` | `4` |  |
| `Date` | `` | `5` |  |
| `Select` | `` | `6` |  |
| `Badge` | `` | `7` |  |

### `DataGridDensity` (enum)

Row height density preset (Compact 32px / Standard 40px / Comfortable 48px).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Compact` | `` | `0` |  |
| `Standard` | `` | `1` |  |
| `Comfortable` | `` | `2` |  |

### `DataGridExportFormat` (enum)

Export serialization format.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Csv` | `` | `0` |  |
| `Tsv` | `` | `1` |  |
| `Json` | `` | `2` |  |
| `Xlsx` | `` | `3` |  |

### `DataGridFilterState` (class)

Serializable column filter entry inside DataGridLayoutState.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Expression` | `string?` | `` | Text data supplied by the consuming application. |
| `Values` | `List<string>?` | `` | Collection data supplied by the consuming application. |

### `DataGridFindController` (class)

Find-and-replace controller scanning visible cells in row-major order with next/previous navigation and O(1) cell highlight lookup.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `IsOpen` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Query` | `string` | `` | Text data supplied by the consuming application. |
| `MatchCase` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `MatchWholeCell` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Matches` | `IReadOnlyList<DataGridCellAddress>` | `` | Collection data supplied by the consuming application. |
| `MatchCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `CurrentIndex` | `int` | `` | Zero-based index into Matches (-1 when there are no matches). |
| `CurrentMatch` | `DataGridCellAddress?` | `` | Structured data supplied by the consuming application. |

### `DataGridLayoutState` (class)

Serializable snapshot of a grid's user layout: column order, widths, visibility, left/right pinning, multi-column sorts, filters, grouping, and density. Uses source-generated DataGridJsonContext for full NativeAOT and trimming compatibility.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Version` | `int` | `` | Numeric value supplied by the consuming application. |
| `ColumnOrder` | `List<string>?` | `` | Collection data supplied by the consuming application. |
| `ColumnWidths` | `Dictionary<string, double>?` | `` | Collection data supplied by the consuming application. |
| `HiddenColumns` | `List<string>?` | `` | Collection data supplied by the consuming application. |
| `LeftPinnedColumns` | `List<string>?` | `` | Collection data supplied by the consuming application. |
| `RightPinnedColumns` | `List<string>?` | `` | Collection data supplied by the consuming application. |
| `SortDescriptions` | `List<DataGridSort>` | `` | Collection data supplied by the consuming application. |
| `Filters` | `Dictionary<string, DataGridFilterState>` | `` | Collection data supplied by the consuming application. |
| `GroupBy` | `List<string>` | `` | Collection data supplied by the consuming application. |
| `Density` | `DataGridDensity` | `` | Structured data supplied by the consuming application. |

### `DataGridPinSide` (enum)

Horizontal pinning edge of a DataGridColumn.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` |  |
| `Left` | `` | `1` |  |
| `Right` | `` | `2` |  |

### `DataGridRow` (class)

Row record for DataGrid and DataGridStore, supporting keyed cell values and vertical row pinning (Top / Bottom).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Unique stable identifier for this row. |
| `PinSide` | `DataGridRowPinSide` | `` | Vertical pinning side for frozen top/bottom rows. |
| `Values` | `IReadOnlyDictionary<string, object>` | `` | Collection data supplied by the consuming application. |

### `DataGridRowPinSide` (enum)

Vertical pinning edge of a DataGridRow.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` |  |
| `Top` | `` | `1` |  |
| `Bottom` | `` | `2` |  |

### `DataGridSelection` (class)

Spreadsheet selection model supporting active cell, rectangular ranges, multi-range selection, row/column header selection, select-all, and keyboard navigation.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `ActiveCell` | `DataGridCellAddress?` | `` | Active anchor cell. |
| `Extent` | `DataGridCellAddress?` | `` | Structured data supplied by the consuming application. |
| `PrimaryRange` | `DataGridCellRange?` | `` | Structured data supplied by the consuming application. |
| `Ranges` | `IReadOnlyList<DataGridCellRange>` | `` | Collection data supplied by the consuming application. |
| `SelectedRowIds` | `IReadOnlySet<string>` | `` | Collection data supplied by the consuming application. |
| `SelectedColumns` | `IReadOnlySet<int>` | `` | Collection data supplied by the consuming application. |
| `HasSelection` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `DataGridSort` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Direction` | `DataGridSortDirection` | `` | Structured data supplied by the consuming application. |

### `DataGridStore` (class)

High-performance mutable backing store for DataGrid with lazy column-major value caching, cell validation, clipboard paste, smart fill handle execution, and full Undo/Redo command history.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Columns` | `IReadOnlyList<DataGridColumn>` | `` | Collection data supplied by the consuming application. |
| `Rows` | `IReadOnlyList<DataGridRow>` | `` | Collection data supplied by the consuming application. |
| `ColumnCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `RowCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `Version` | `int` | `` | Monotonically incremented on any structural or data mutation. |
| `StructureVersion` | `int` | `` | Monotonically incremented when row or column collections change. |
| `CanUndo` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `CanRedo` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `UndoCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `RedoCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `UndoLimit` | `int` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

Full-featured spreadsheet-grade interactive DataGrid component for AwAUI: virtualized scrolling for 10,000+ rows, pinned left/right columns, pinned top/bottom rows, multi-column sorting, per-column expression filtering, nested grouping with aggregates, sticky rolling totals footer, active cell &amp; multi-range selection, draggable smart fill handle, inline typed editing with validation, full Undo/Redo, clipboard TSV/CSV copy/cut/paste, find &amp; replace bar, layout state persistence, and CSV/TSV/JSON/XLSX export.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Full-featured spreadsheet-grade interactive DataGrid component for AwAUI: virtualized scrolling for 10,000+ rows, pinned left/right columns, pinned top/bottom rows, multi-column sorting, per-column expression filtering, nested grouping with aggregates, sticky rolling totals footer, active cell &amp; multi-range selection, draggable smart fill handle, inline typed editing with validation, full Undo/Redo, clipboard TSV/CSV copy/cut/paste, find &amp; replace bar, layout state persistence, and CSV/TSV/JSON/XLSX export.

## Performance

- Virtualized spreadsheet-grade data grid supporting 10k+ rows, pinned columns/rows, grouping, inline editing, smart fill series, find and CSV/TSV/JSON/XLSX export.
- Full-featured spreadsheet-grade interactive DataGrid component for AwAUI: virtualized scrolling for 10,000+ rows, pinned left/right columns, pinned top/bottom rows, multi-column sorting, per-column expression filtering, nested grouping with aggregates, sticky rolling totals footer, active cell &amp; multi-range selection, draggable smart fill handle, inline typed editing with validation, full Undo/Redo, clipboard TSV/CSV copy/cut/paste, find &amp; replace bar, layout state persistence, and CSV/TSV/JSON/XLSX export.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Virtualized Spreadsheet DataGrid

High-density 8-column enterprise revenue ledger with pinned Account/Status columns, Region/Tier grouping, quick filters, formula recalculation (=Seats×Price×12), totals and CSV/TSV/JSON/XLSX export.

````csharp
var store = new DataGridStore(columns, rows);
new AwA.Arc.DataGrid.DataGrid
{
    Store = store,
    Title = "Enterprise ARR Ledger",
    ShowToolbar = true,
    ShowTotals = true,
    ShowStatusBar = true,
    Height = 460f,
};
````

## Related

- [Dock layout](https://awaui.com/arc/components/dock-layout.md): IDE-grade docking workspace with split panes, document tabs, auto-hide strips, floating windows, MRU switcher and AOT JSON layout persistence.
- [Ribbon](https://awaui.com/arc/components/ribbon.md): Responsive Office-style command ribbon with contextual tabs, Quick Access Toolbar, progressive collapse priorities and minimized mode.
- [Workflow canvas](https://awaui.com/arc/components/workflow-canvas.md): Interactive node-graph workflow editor with typed ports, Bézier/orthogonal edges, minimap, zoom controls, auto-layout, clipboard and undo/redo.
- [Rich text editor](https://awaui.com/arc/components/rich-text-editor.md): Structured block-based rich text editor with formatting toolbar, syntax-highlighted code blocks, tables, task lists and Markdown/HTML round-trip.
- [A2UI surface](https://awaui.com/arc/components/a2ui-surface.md): Agent-driven declarative UI protocol (A2UI v1.0) renderer with Basic & Arc catalogs, JSON Pointer two-way bindings, functions and outbound action dispatch.

## Source and validation

- `src/AwA.Arc.DataGrid/UI/DataGrid.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.1.9. Do not edit this file directly; update the generator or its curated metadata.
