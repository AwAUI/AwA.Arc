---
title: "Spreadsheet"
summary: "Calculable multi-sheet workbook grid with Excel-compatible formula engine, dependency graph, cycle detection, merged cells, freeze panes, undo/redo, XLSX/CSV/TSV and JSON snapshots."
---

<Demo name="Calculable multi-sheet workbook" />

## When to use

`AwA.Arc.Spreadsheet.Spreadsheet` — Calculable multi-sheet workbook grid with Excel-compatible formula engine, dependency graph, cycle detection, merged cells, freeze panes, undo/redo, XLSX/CSV/TSV and JSON snapshots.

- Use when you need calculable multi-sheet workbook grid with Excel-compatible formula engine, dependency graph, cycle detection, merged cells, freeze panes, undo/redo, XLSX/CSV/TSV and JSON snapshots.
- **Financial modeling and budgeting**: calculate multi-sheet workbooks with Excel-compatible formulas, freeze panes, and undo/redo.
- **Import/export operational tools**: inspect, edit, and round-trip CSV, TSV, XLSX, and JSON snapshots directly in-app.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Spreadsheet` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Spreadsheet
```

```csharp
ArcTheme.Register();
AwA.Arc.Spreadsheet.ArcSpreadsheetControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

### Interaction states

- **Read-only** (`ReadOnly`): keeps values selectable and visible while blocking edits.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Calculable multi-sheet Excel-style Spreadsheet control for AwAUI: sparse cell model, merged cells, sticky frozen panes, virtualized grid viewport, formula bar with cell-address name box, sheet tab bar, formatting/merge/freeze toolbar, relative-shifting copy/cut/paste and fill handle, Undo/Redo, keyboard navigation, zero-dependency OOXML `.xlsx` import/export, CSV/TSV, and AOT-safe JSON snapshots.
- **Semantic roles**: `region`.
- **ARIA attributes**: `aria-label`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Calculable multi-sheet Excel-style Spreadsheet control for AwAUI: sparse cell model, merged cells, sticky frozen panes, virtualized grid viewport, formula bar with cell-address name box, sheet tab bar, formatting/merge/freeze toolbar, relative-shifting copy/cut/paste and fill handle, Undo/Redo, keyboard navigation, zero-dependency OOXML `.xlsx` import/export, CSV/TSV, and AOT-safe JSON snapshots.
- **Performance**: Calculable multi-sheet Excel-style Spreadsheet control for AwAUI: sparse cell model, merged cells, sticky frozen panes, virtualized grid viewport, formula bar with cell-address name box, sheet tab bar, formatting/merge/freeze toolbar, relative-shifting copy/cut/paste and fill handle, Undo/Redo, keyboard navigation, zero-dependency OOXML `.xlsx` import/export, CSV/TSV, and AOT-safe JSON snapshots.

## API reference

Public properties and callbacks on `AwA.Arc.Spreadsheet.Spreadsheet`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AriaLabel` | `string` | `"Spreadsheet"` | Accessible label for the workbook region. |
| `Culture` | `CultureInfo?` | `null` | Controls the culture setting. |
| `Height` | `float` | `—` | Control height in logical pixels. |
| `ReadOnly` | `bool` | `false` | Prevents editing while preserving normal readability and selection behavior. |
| `ShowFormulaBar` | `bool` | `true` | Controls whether the formula bar is visible. |
| `ShowSheetTabs` | `bool` | `true` | Controls whether the sheet tabs is visible. |
| `ShowStatusBar` | `bool` | `true` | Controls whether the status bar is visible. |
| `ShowToolbar` | `bool` | `true` | Controls whether the toolbar is visible. |
| `ViewportWidth` | `double` | `Auto` | Optional explicit grid viewport width. |
| `Workbook` | `SpreadsheetWorkbook?` | `Internal` | External workbook model backing sheets, formulas, merges, and history. |
| `OnCopyText` | `Action<string>?` | `null` | Invoked when the copy text event occurs; inspect the delegate signature for its event payload. |
| `OnExportCsv` | `Action<string>?` | `null` | Invoked when the export csv event occurs; inspect the delegate signature for its event payload. |
| `OnExportJson` | `Action<string>?` | `null` | Invoked when the export json event occurs; inspect the delegate signature for its event payload. |
| `OnExportTsv` | `Action<string>?` | `null` | Invoked when the export tsv event occurs; inspect the delegate signature for its event payload. |
| `OnExportXlsx` | `Action<byte[]>?` | `null` | Invoked when the export xlsx event occurs; inspect the delegate signature for its event payload. |
| `OnImportRequested` | `Action?` | `null` | Invoked when the import requested event occurs; inspect the delegate signature for its event payload. |
| `OnPasteTextRequested` | `Func<string>?` | `null` | Invoked when the paste text requested event occurs; inspect the delegate signature for its event payload. |
| `OnSelectionChanged` | `Action<SpreadsheetSelection>?` | `null` | Invoked after selection changes; inspect the delegate signature for the updated value or event payload. |
| `OnWorkbookChanged` | `Action<SpreadsheetChangeEvent>?` | `null` | Invoked after workbook changes; inspect the delegate signature for the updated value or event payload. |
| `ReadSystemClipboard` | `Func<string>?` | `null` | Invoked when the read system clipboard event occurs; inspect the delegate signature for its event payload. |
| `WriteSystemClipboard` | `Action<string>?` | `null` | Invoked when the write system clipboard event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveSheet` | `SpreadsheetSheet` | `not extracted` | Read-only active sheet state exposed by the component. |
| `ActiveWorkbook` | `SpreadsheetWorkbook` | `not extracted` | Read-only active workbook state exposed by the component. |
| `CanRedo` | `bool` | `not extracted` | Read-only can redo state exposed by the component. |
| `CanUndo` | `bool` | `not extracted` | Read-only can undo state exposed by the component. |
| `IsEditing` | `bool` | `not extracted` | Read-only is editing state exposed by the component. |
| `Selection` | `SpreadsheetSelection` | `not extracted` | Read-only selection state exposed by the component. |

## Supporting types

### `SpreadsheetAddress` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Row` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Column` | `int` | `—` | Numeric value supplied by the consuming application. |
| `IsValid` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `SpreadsheetChangeEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Reason` | `SpreadsheetChangeReason` | `—` | Structured data supplied by the consuming application. |
| `SheetId` | `string?` | `—` | Text data supplied by the consuming application. |
| `AffectedCells` | `int` | `—` | Numeric value supplied by the consuming application. |

### `SpreadsheetChangeReason` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Edit` | `0` |  |
| `Paste` | `1` |  |
| `Cut` | `2` |  |
| `Clear` | `3` |  |
| `Fill` | `4` |  |
| `Style` | `5` |  |
| `Merge` | `6` |  |
| `Unmerge` | `7` |  |
| `Resize` | `8` |  |
| `Freeze` | `9` |  |
| `Sheet` | `10` |  |
| `Recalculate` | `11` |  |
| `Undo` | `12` |  |
| `Redo` | `13` |  |
| `Import` | `14` |  |

### `SpreadsheetHistory` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `MaxEntries` | `int` | `—` | Numeric value supplied by the consuming application. |
| `UndoCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `RedoCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `CanUndo` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `CanRedo` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `NextUndoDescription` | `string?` | `—` | Text data supplied by the consuming application. |
| `NextRedoDescription` | `string?` | `—` | Text data supplied by the consuming application. |

### `SpreadsheetRange` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Start` | `SpreadsheetAddress` | `—` | Structured data supplied by the consuming application. |
| `End` | `SpreadsheetAddress` | `—` | Structured data supplied by the consuming application. |
| `MinRow` | `int` | `—` | Numeric value supplied by the consuming application. |
| `MaxRow` | `int` | `—` | Numeric value supplied by the consuming application. |
| `MinColumn` | `int` | `—` | Numeric value supplied by the consuming application. |
| `MaxColumn` | `int` | `—` | Numeric value supplied by the consuming application. |
| `RowCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `ColumnCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `CellCount` | `long` | `—` | Numeric value supplied by the consuming application. |
| `IsSingleCell` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `SpreadsheetSelection` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveCell` | `SpreadsheetAddress` | `—` | Structured data supplied by the consuming application. |
| `AnchorCell` | `SpreadsheetAddress` | `—` | Structured data supplied by the consuming application. |
| `Range` | `SpreadsheetRange` | `—` | Structured data supplied by the consuming application. |

### `SpreadsheetSheet` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `ReadOnly` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `TabColor` | `string?` | `—` | Text data supplied by the consuming application. |
| `GridLinesVisible` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `DefaultColumnWidth` | `double` | `—` | Numeric value supplied by the consuming application. |
| `DefaultRowHeight` | `double` | `—` | Numeric value supplied by the consuming application. |
| `FrozenRows` | `int` | `—` | Numeric value supplied by the consuming application. |
| `FrozenColumns` | `int` | `—` | Numeric value supplied by the consuming application. |
| `PopulatedCellCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `MergedRanges` | `IReadOnlyList<SpreadsheetMergeRange>` | `—` | Collection data supplied by the consuming application. |
| `ColumnWidths` | `IReadOnlyDictionary<int, double>` | `—` | Collection data supplied by the consuming application. |
| `RowHeights` | `IReadOnlyDictionary<int, double>` | `—` | Collection data supplied by the consuming application. |
| `RowCount` | `int` | `—` | Visible grid row count (at least DefaultSheetRows, expands with content). |
| `ColumnCount` | `int` | `—` | Visible grid column count (at least DefaultSheetColumns, expands with content). |

### `SpreadsheetSheetCellRef` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `SheetName` | `string` | `—` | Text data supplied by the consuming application. |
| `Row` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Column` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Address` | `SpreadsheetAddress` | `—` | Structured data supplied by the consuming application. |

### `SpreadsheetWorkbook` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Sheets` | `IReadOnlyList<SpreadsheetSheet>` | `—` | Collection data supplied by the consuming application. |
| `History` | `SpreadsheetHistory` | `—` | Structured data supplied by the consuming application. |
| `Version` | `int` | `—` | Numeric value supplied by the consuming application. |
| `ActiveSheetIndex` | `int` | `—` | Numeric value supplied by the consuming application. |
| `ActiveSheet` | `SpreadsheetSheet` | `—` | Structured data supplied by the consuming application. |
| `TodayProvider` | `Func<DateTime>` | `—` | Optional injectable clock used by the `TODAY()` formula function (defaults to local date). |
| `LastRecalculatedCount` | `int` | `—` | Count of formula cells evaluated during the most recent recalculation pass. |
| `LastRecalculatedCells` | `IReadOnlyList<SpreadsheetSheetCellRef>` | `—` | Exact cells evaluated during the most recent recalculation pass (diagnostics & tests). |

## Source

- `src/AwA.Arc.Spreadsheet/UI/Spreadsheet.cs`
- NuGet package: `AwAUI.Arc.Spreadsheet`
