---
title: "Spreadsheet"
summary: "Calculable multi-sheet workbook grid with Excel-compatible formula engine, dependency graph, cycle detection, merged cells, freeze panes, undo/redo, XLSX/CSV/TSV and JSON snapshots."
---

<Demo name="Calculable multi-sheet workbook" />

## When to use

`AwA.Arc.Spreadsheet.Spreadsheet` is a full-featured, Excel-style multi-sheet workbook control for AwAUI. Backed by `SpreadsheetWorkbook`, it combines a sparse cell store and dependency-tracked formula engine (`=SUM(B2:B4)`, cycle detection, injectable `TodayProvider`) with a virtualized grid viewport, sticky freeze panes, merged cells, interactive row/column resizing, relative-shifting copy/cut/paste and fill-handle drags, full undo/redo history, and zero-dependency `.xlsx`, CSV, TSV, and AOT-safe JSON import/export.

- **Financial modeling, budgeting, and pricing calculators**: build live multi-sheet models where formula dependencies recalculate automatically and users inspect `Count`, `Sum`, and `Avg` in the status bar.
- **Operational data editing and bulk import/export**: edit tabular schedules directly in-app and round-trip zero-dependency OOXML `.xlsx`, CSV/TSV, or JSON workbook snapshots via host hooks (`OnImportRequested`, `OnExportXlsx`, `OnExportCsv`, `OnExportTsv`, `OnExportJson`).
- **Audit-ready read-only reports**: freeze header rows/columns (`SetFreezePanes`), merge section banners (`MergeCells`), and lock sheets or the entire control (`ReadOnly`) while preserving selection and copy.

## When not to use

- **Read-only or row-oriented business tables with sorting/filtering**: use [Data grid](/arc/data-grid) or [Table](/arc/table) when users inspect structured records rather than editing cell formulas.
- **Lightweight spreadsheet-style grid without workbook tabs or formula engine**: use [Spreadsheet grid](/arc/spreadsheet-grid) if you only need a lightweight grid surface.
- **Editing a single formula expression**: use [Formula editor](/arc/formula-editor) when you need a standalone expression input rather than a multi-sheet grid.

## Usage

Install `AwAUI.Arc.Spreadsheet` and register Arc theme tokens and spreadsheet controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Spreadsheet
```

```csharp
ArcTheme.Register();
AwA.Arc.Spreadsheet.ArcSpreadsheetControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Spreadsheet

<Spreadsheet Workbook="@_workbook"
             Height="460"
             ShowToolbar="true"
             ShowFormulaBar="true"
             ShowSheetTabs="true"
             ShowStatusBar="true" />
```

### C# component

```csharp
using AwA.Arc.Spreadsheet;

ArcSpreadsheetControls.Register();

var wb = new SpreadsheetWorkbook("Q4 Budget");
var sheet = wb.ActiveSheet;
sheet.SetFreezePanes(1, 1);
wb.SetCellInput("A1", "Category");
wb.SetCellInput("B1", "Planned");
wb.SetCellInput("C1", "Actual");
wb.SetCellInput("D1", "Variance");
wb.SetCellInput("A2", "R&D");
wb.SetCellInput("B2", "12000");
wb.SetCellInput("C2", "11400");
wb.SetCellInput("D2", "=C2-B2");
wb.AddSheet("Assumptions", switchTo: false);

var grid = new Spreadsheet
{
    Workbook = wb,
    Height = 460f,
    OnWorkbookChanged = evt => Console.WriteLine($"{evt.Reason}: {evt.AffectedCells} cell(s)"),
    OnExportXlsx = bytes => File.WriteAllBytes("budget.xlsx", bytes),
};
```

### Anatomy

1. **Toolbar** (`ShowToolbar`): Undo/Redo, Cut/Copy/Paste, Bold/Italic/Underline, Left/Center/Right alignment, 16-swatch Text and Fill color pickers, Merge/Unmerge cells, Freeze/Unfreeze panes at active cell, plus Import and Export (`XLSX`, `CSV`, `TSV`, `JSON`) menus.
2. **Formula bar** (`ShowFormulaBar`): A1 address name box (`data-slot="arc-spreadsheet-namebox"`) for jumping to cells, `fx` indicator, and formula/raw-input editor (`data-slot="arc-spreadsheet-formula-input"`).
3. **Virtualized grid viewport**: sticky column/row headers with drag-resize handles, sticky frozen panes, merged cell rendering, selection range overlay, and bottom-right fill handle.
4. **Sheet tab bar** (`ShowSheetTabs`): add-sheet (`+`) button, sheet tabs (double-click active tab to rename, `×` to delete when multiple sheets exist), and optional per-sheet `TabColor` stripe.
5. **Status bar** (`ShowStatusBar`, `data-slot="arc-spreadsheet-statusbar"`): active cell address, selection aggregates (`Count`, `Sum`, `Avg`), frozen-pane badge, `Read-only` badge, and transient action status messages.

### Clipboard, file interop, and programmatic actions

Wire `ReadSystemClipboard` / `WriteSystemClipboard` (or `OnCopyText` / `OnPasteTextRequested`) to bridge OS clipboard text, and handle `OnImportRequested`, `OnExportXlsx`, `OnExportCsv`, `OnExportTsv`, and `OnExportJson` for file dialogs. `Spreadsheet` also exposes imperative helpers (`Undo()`, `Redo()`, `Copy()`, `Cut()`, `Paste()`, `FillDown()`, `ToggleMerge()`, `ToggleFreezeAtActive()`, `ExportXlsxBytes()`, `ImportXlsxBytes()`, `ExportCsv()`, `ImportCsv()`, `ExportTsv()`, `ImportTsv()`, `ExportJson()`).

### Interaction states

- **Read-only (`ReadOnly` or `SpreadsheetSheet.ReadOnly`)**: keeps cells selectable, navigable, and copyable while blocking edits, toolbar mutations, sheet deletion, and fill-handle drags.
- **Per-cell read-only & merged anchors**: editing resolves merged cells to their anchor address (`ResolveAnchor`) and respects individual cell `ReadOnly` locks.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root panel, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Instant grid virtualization & crisp tool feedback**: scrolling, selection extension, axis resizing, and cell editing update synchronously without frame-lagging springs, while toolbar buttons use lightweight `transition-colors` feedback.

## Accessibility and keyboard

- **Semantic roles & ARIA**: the workbook container exposes `role="region"` and `aria-label` (`AriaLabel`), toolbar buttons carry descriptive `aria-label` and `aria-pressed` states, and the name box and formula bar expose `"Active cell address"` and `"Formula bar"` labels.
- **Full keyboard navigation**: supports arrow navigation, `Shift` range extension, `Ctrl/Cmd` edge jumps, inline editing on `F2` or typing any printable character, and spreadsheet shortcut chords.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowUp` / `Down` / `Left` / `Right` | Moves active cell (`Shift` extends selection; `Ctrl`/`Cmd` jumps across populated edges). |
| `Tab` / `Shift+Tab` | Moves active cell right or left (or commits edit and advances). |
| `Enter` / `Shift+Enter` | Moves active cell down or up (or commits edit and advances). |
| `Home` / `End` / `PageUp` / `PageDown` | Navigates to row/sheet boundaries or scrolls by page. |
| `F2` or printable character | Enters inline cell edit mode on the active cell. |
| `Delete` / `Backspace` | Clears the selected cell range (unless read-only). |
| `Escape` | Closes open color/export popovers, cancels edit, or collapses selection to active cell. |
| `Ctrl`/`Cmd` + `Z` / `Y` / `Shift+Z` | Undoes or redoes the latest workbook command. |
| `Ctrl`/`Cmd` + `C` / `X` / `V` | Copies, cuts, or pastes the selection with relative formula shifting. |
| `Ctrl`/`Cmd` + `D` | Fills down from the top row of the selection (`FillDown`). |
| `Ctrl`/`Cmd` + `B` / `I` / `U` | Toggles Bold, Italic, or Underline styling on the selection. |
| `Ctrl`/`Cmd` + `A` | Selects the entire active sheet. |

## API reference

Public properties, callbacks, and inspection members on `AwA.Arc.Spreadsheet.Spreadsheet`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AriaLabel` | `string` | `"Spreadsheet"` | Accessible label for the workbook region. |
| `Culture` | `CultureInfo?` | `null` | Culture used for CSV/TSV delimited import/export formatting (defaults to `InvariantCulture`). |
| `Height` | `float` | `520f` | Control height in logical pixels. |
| `ReadOnly` | `bool` | `false` | Prevents edits while preserving selection, navigation, and copy behavior. |
| `ShowFormulaBar` | `bool` | `true` | Controls whether the address name box and formula bar are visible. |
| `ShowSheetTabs` | `bool` | `true` | Controls whether the bottom sheet tab bar is visible. |
| `ShowStatusBar` | `bool` | `true` | Controls whether the bottom status and selection statistics bar is visible. |
| `ShowToolbar` | `bool` | `true` | Controls whether the formatting and import/export toolbar is visible. |
| `ViewportWidth` | `double` | `0` (`Auto`) | Optional explicit grid viewport width in pixels for deterministic horizontal virtualization. |
| `Workbook` | `SpreadsheetWorkbook?` | `Internal` | External workbook model backing sheets, formulas, merges, and history. |
| `OnCopyText` | `Action<string>?` | `null` | Invoked with TSV clipboard text whenever cells are copied or cut. |
| `OnExportCsv` | `Action<string>?` | `null` | Invoked with generated CSV text when CSV export is triggered. |
| `OnExportJson` | `Action<string>?` | `null` | Invoked with AOT-safe JSON snapshot text when JSON export is triggered. |
| `OnExportTsv` | `Action<string>?` | `null` | Invoked with generated TSV text when TSV export is triggered. |
| `OnExportXlsx` | `Action<byte[]>?` | `null` | Invoked with OOXML `.xlsx` archive bytes when XLSX export is triggered. |
| `OnImportRequested` | `Action?` | `null` | Invoked when the user clicks the toolbar Import button. |
| `OnPasteTextRequested` | `Func<string?>?` | `null` | Fallback host callback queried for external clipboard text during `Paste()`. |
| `OnSelectionChanged` | `Action<SpreadsheetSelection>?` | `null` | Invoked whenever the active cell or selection range changes. |
| `OnWorkbookChanged` | `Action<SpreadsheetChangeEvent>?` | `null` | Invoked whenever the bound workbook mutates or recalculates. |
| `ReadSystemClipboard` | `Func<string?>?` | `null` | Host hook returning system clipboard text for `Paste()`. |
| `WriteSystemClipboard` | `Action<string>?` | `null` | Host hook receiving TSV clipboard text on `Copy()` / `Cut()`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveSheet` | `SpreadsheetSheet` | `not extracted` | Read-only active `SpreadsheetSheet` of `ActiveWorkbook`. |
| `ActiveWorkbook` | `SpreadsheetWorkbook` | `not extracted` | Read-only resolved workbook (`Workbook` or the internal fallback instance). |
| `CanRedo` | `bool` | `not extracted` | Read-only flag indicating whether `Redo()` is available. |
| `CanUndo` | `bool` | `not extracted` | Read-only flag indicating whether `Undo()` is available. |
| `IsEditing` | `bool` | `not extracted` | Read-only flag indicating whether a cell or the formula bar is currently being edited. |
| `Selection` | `SpreadsheetSelection` | `not extracted` | Read-only current selection state (`ActiveCell`, `AnchorCell`, `Range`). |

## Supporting types

### `SpreadsheetAddress` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Row` | `int` | `—` | Zero-based row index. |
| `Column` | `int` | `—` | Zero-based column index. |
| `IsValid` | `bool` | `—` | True when `Row >= 0` and `Column >= 0`. |

### `SpreadsheetChangeEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Reason` | `SpreadsheetChangeReason` | `—` | Category of workbook mutation that occurred. |
| `SheetId` | `string?` | `—` | Identifier of the affected sheet, or `null` for workbook-wide events. |
| `AffectedCells` | `int` | `—` | Number of cells modified or recalculated by the operation. |

### `SpreadsheetChangeReason` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Edit` | `0` | Cell value or formula edited interactively or programmatically. |
| `Paste` | `1` | Range populated via paste. |
| `Cut` | `2` | Range copied and cleared via cut. |
| `Clear` | `3` | Range contents cleared. |
| `Fill` | `4` | Range populated via fill-down or drag fill handle. |
| `Style` | `5` | Cell font, alignment, or color style updated. |
| `Merge` | `6` | Cells merged into a spanning region. |
| `Unmerge` | `7` | Merged cell region split back into individual cells. |
| `Resize` | `8` | Column width or row height resized. |
| `Freeze` | `9` | Frozen row or column count updated. |
| `Sheet` | `10` | Sheet added, deleted, renamed, or switched. |
| `Recalculate` | `11` | Formula dependency graph recalculated. |
| `Undo` | `12` | Previous workbook command undone. |
| `Redo` | `13` | Previously undone command reapplied. |
| `Import` | `14` | Workbook or sheet data imported from XLSX/CSV/TSV/JSON. |

### `SpreadsheetHistory` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `MaxEntries` | `int` | `—` | Maximum number of undo entries retained in the stack. |
| `UndoCount` | `int` | `—` | Number of commands currently available to undo. |
| `RedoCount` | `int` | `—` | Number of commands currently available to redo. |
| `CanUndo` | `bool` | `—` | True when at least one command can be undone. |
| `CanRedo` | `bool` | `—` | True when at least one command can be redone. |
| `NextUndoDescription` | `string?` | `—` | Human-readable label of the next command to undo. |
| `NextRedoDescription` | `string?` | `—` | Human-readable label of the next command to redo. |

### `SpreadsheetRange` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Start` | `SpreadsheetAddress` | `—` | Anchor corner address of the range. |
| `End` | `SpreadsheetAddress` | `—` | Opposite corner address of the range. |
| `MinRow` | `int` | `—` | Normalized top-most row index. |
| `MaxRow` | `int` | `—` | Normalized bottom-most row index. |
| `MinColumn` | `int` | `—` | Normalized left-most column index. |
| `MaxColumn` | `int` | `—` | Normalized right-most column index. |
| `RowCount` | `int` | `—` | Total number of rows spanned (`MaxRow - MinRow + 1`). |
| `ColumnCount` | `int` | `—` | Total number of columns spanned (`MaxColumn - MinColumn + 1`). |
| `CellCount` | `long` | `—` | Total number of cells contained in the normalized range. |
| `IsSingleCell` | `bool` | `—` | True when `RowCount == 1` and `ColumnCount == 1`. |

### `SpreadsheetSelection` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveCell` | `SpreadsheetAddress` | `—` | Currently focused cell address edited by typing or the formula bar. |
| `AnchorCell` | `SpreadsheetAddress` | `—` | Starting corner of the active range selection. |
| `Range` | `SpreadsheetRange` | `—` | Normalized rectangular selection range. |

### `SpreadsheetSheet` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique sheet identifier. |
| `Name` | `string` | `—` | Visible worksheet tab name. |
| `ReadOnly` | `bool` | `—` | Prevents edits on this sheet while preserving selection and reading. |
| `TabColor` | `string?` | `—` | Optional CSS accent color shown on the sheet tab top border. |
| `GridLinesVisible` | `bool` | `—` | Controls whether grid cell borders are drawn. |
| `DefaultColumnWidth` | `double` | `—` | Default logical pixel width for columns without custom sizing. |
| `DefaultRowHeight` | `double` | `—` | Default logical pixel height for rows without custom sizing. |
| `FrozenRows` | `int` | `—` | Number of sticky frozen header rows at the top of the grid. |
| `FrozenColumns` | `int` | `—` | Number of sticky frozen header columns at the left of the grid. |
| `PopulatedCellCount` | `int` | `—` | Number of non-empty cells stored in the sparse sheet model. |
| `MergedRanges` | `IReadOnlyList<SpreadsheetMergeRange>` | `—` | Active merged cell regions on this sheet. |
| `ColumnWidths` | `IReadOnlyDictionary<int, double>` | `—` | Custom widths keyed by zero-based column index. |
| `RowHeights` | `IReadOnlyDictionary<int, double>` | `—` | Custom heights keyed by zero-based row index. |
| `RowCount` | `int` | `—` | Visible grid row count (at least `DefaultSheetRows`, expanding with content). |
| `ColumnCount` | `int` | `—` | Visible grid column count (at least `DefaultSheetColumns`, expanding with content). |

### `SpreadsheetSheetCellRef` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `SheetName` | `string` | `—` | Name of the sheet containing the referenced cell. |
| `Row` | `int` | `—` | Zero-based row index. |
| `Column` | `int` | `—` | Zero-based column index. |
| `Address` | `SpreadsheetAddress` | `—` | Combined `SpreadsheetAddress` for `(Row, Column)`. |

### `SpreadsheetWorkbook` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Sheets` | `IReadOnlyList<SpreadsheetSheet>` | `—` | Ordered collection of worksheets in the workbook. |
| `History` | `SpreadsheetHistory` | `—` | Undo/redo command stack for workbook edits. |
| `Version` | `int` | `—` | Monotonically incremented revision counter bumped on mutations. |
| `ActiveSheetIndex` | `int` | `—` | Zero-based index of the currently active worksheet. |
| `ActiveSheet` | `SpreadsheetSheet` | `—` | Currently active `SpreadsheetSheet` instance. |
| `TodayProvider` | `Func<DateTime>` | `—` | Optional injectable clock used by the `TODAY()` formula function (defaults to local date). |
| `LastRecalculatedCount` | `int` | `—` | Count of formula cells evaluated during the most recent recalculation pass. |
| `LastRecalculatedCells` | `IReadOnlyList<SpreadsheetSheetCellRef>` | `—` | Exact cells evaluated during the most recent recalculation pass. |

## Related

- [Data grid](/arc/data-grid): Virtualized data table with sorting, filtering, and row selection for structured business records.
- [Spreadsheet grid](/arc/spreadsheet-grid): Lightweight spreadsheet-style grid surface without multi-sheet workbook chrome.
- [Formula editor](/arc/formula-editor): Standalone syntax-aware expression editor for formula inputs.
- [Table](/arc/table): Lightweight semantic table primitive for static or simple tabular data.

## Source

- `src/AwA.Arc.Spreadsheet/UI/Spreadsheet.cs`
- NuGet package: `AwAUI.Arc.Spreadsheet`
