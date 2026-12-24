---
title: "Report designer"
summary: "Visual band-and-element report designer with snap-to-grid drag/resize, property inspector, pre-printed overlay calibration, undo/redo snapshots, JSON save/load, and live preview."
---

<Demo name="Visual band & element designer" />

## When to use

`ReportDesigner` provides a full visual authoring workspace for band-based `ReportDefinition` layouts and pre-printed overlay (`套打`) `PrintTemplateDefinition` templates. Users can add structural bands, drop and snap elements onto millimeter-accurate canvases, edit positions and expressions in the property inspector, calibrate physical print offsets and scales, undo/redo via NativeAOT-safe JSON snapshots, serialize definitions, and toggle straight into an embedded [Report viewer](/arc/report-viewer) preview.

- **Self-service operational report authoring**: let finance, logistics, or operations teams design invoices, dispatch manifests, and grouped summaries visually without editing JSON by hand.
- **Pre-printed form overlay (`套打`) calibration**: bind a `PrintTemplateDefinition` with a scanned background form image and fine-tune `OffsetXMm`, `OffsetYMm`, `ScaleX`, and `ScaleY` (`±0.5 mm` increments) to align dynamic fields with physical paper stock.
- **Complex multi-band layouts**: assemble `ReportHeader`, `PageHeader`, `GroupHeader`, `Detail`, `GroupFooter`, `PageFooter`, `ReportFooter`, `Subreport`, and `CrossTab` pivot bands from a single left sidebar.
- **AOT-safe JSON persistence**: capture and restore full edits cleanly with `SaveJson()`, `LoadJson()`, and `OnJsonSaved` powered by `ReportJsonContext` source-generated serialization.

## When not to use

- **Read-only report previewing, printing, and exporting**: use [Report viewer](/arc/report-viewer) directly when end users only need to browse pages, adjust print settings, or export PDF/HTML/CSV/XLSX.
- **Interactive tabular data analysis in the browser/app**: use [Data grid](/arc/data-grid) or [Pivot grid](/arc/pivot-grid) for live sorting, filtering, and cell editing rather than paginated print layout authoring.
- **Viewing static external PDF files**: use [PDF viewer](/arc/pdf-viewer) when displaying pre-rendered PDF documents without band authoring.

## Usage

Install `AwAUI.Arc.Reporting` and register Arc theme tokens and reporting controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Reporting
```

```csharp
ArcTheme.Register();
AwA.Arc.Reporting.ArcReportingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Reporting

<ReportDesigner Report="@_report"
                DataSource="@_sampleData"
                GridSizeMm="2.0"
                SnapToGrid="true"
                OnReportChanged="SaveDraft"
                OnJsonSaved="PersistJson"
                Class="h-[640px] w-full" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Reporting;

ArcReportingControls.Register();

var designer = new ReportDesigner
{
    Class = "h-[640px] w-full",
    Report = ReportDefinition.CreateDefault("Dispatch Summary"),
    DataSource = sampleDataSource,
    GridSizeMm = 2.0,
    SnapToGrid = true,
    OnReportChanged = updated => SaveDraft(updated),
    OnJsonSaved = json => PersistTemplateJson(json),
};
```

### Anatomy and workspace areas

1. **Top toolbar (`arc-designer-toolbar`)**: displays mode title (`Report Designer` or `Print Template Designer`), `Undo`/`Redo` buttons (up to `100` history snapshots), `Snap`, `Grid`, and `Overlay` toggles, zoom controls (`-` / `+`, `30%` to `250%`), `Save JSON` / `Load JSON` drawer triggers, and the `Preview` / `Back to Design` toggle.
2. **Left sidebar**: contains the element toolbox (`Text`, `Field`, `Image`, `Line`, `Rect`, `CheckBox`, `Barcode`, `Table`) and the band outline/adder (`AddBand` across `ReportHeader`, `PageHeader`, `GroupHeader`, `Detail`, `GroupFooter`, `PageFooter`, `ReportFooter`, `Subreport`, and `CrossTab`).
3. **Design canvas**: millimeter-scaled paper surface with optional alignment grid, scanned form overlay, drag-move and corner resize handles snapped to `GridSizeMm` when `IsSnapToGrid` is active.
4. **Right inspector & calibration panel (`arc-designer-calibration`)**: edits selected band/element geometry, expressions, colors, and `PrintTemplateDefinition` `OffsetXMm` / `OffsetYMm` / `ScaleX` / `ScaleY` calibration controls.
5. **JSON drawer (`arc-designer-json-drawer`) & status bar (`arc-designer-status`)**: collapsible AOT-safe JSON editor (`Generate` / `Apply` / `Close`) and a `role="status"` bar showing recent action feedback plus current band, undo, and redo counts.

### Imperative editing API and shell hooks

`ReportDesigner` exposes programmatic helpers (`Undo()`, `Redo()`, `SelectBand(bandId)`, `SelectElement(bandId, elementId)`, `AddElement(kind, bandId)`, `AddBand(kind)`, `MoveElement(...)`, `ResizeElement(...)`, `DeleteSelected()`, `UpdateCalibration(...)`, `TogglePreview()`, `ToggleSnapToGrid()`, `SaveJson()`, and `LoadJson(json)`) alongside `Class` and `Rest` (`[CaptureUnmatchedAttributes]`).

### Best practices

- **Provide a representative `DataSource`**: passing sample rows ensures toggling `Preview` renders realistic paginated output immediately.
- **Clone persisted callbacks safely**: `OnReportChanged` and `OnTemplateChanged` receive cloned snapshots so external consumers never mutate active designer history buffers.
- **Keep `ShowBackgroundOnPrint` false for physical pre-printed forms**: scanned form overlays help align fields in design and preview modes without over-printing onto pre-printed paper.

## Motion

- `ReportDesigner` emphasizes immediate, high-precision millimeter positioning on the design canvas without spring overshoot during drag or resize operations.
- Embedded `ReportViewer` previews and toolbar buttons honor global `ArcThemeManager.MotionLevel` and `--arc-focus-ring` focus styling.

## Accessibility and keyboard

- **Application region and toolbars**: the root element carries `role="application"`, `tabindex="0"`, `aria-label` (from `AccessibleLabel`, defaulting to `"Report designer"`), `role="toolbar"` on the top bar, and `role="status"` on the bottom status bar.
- **Button semantics**: toolbar and calibration toggles expose `aria-label` and `aria-pressed="true"|"false"`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Ctrl+Z` / `Cmd+Z` | Undoes the last edit (`Undo()`). |
| `Ctrl+Shift+Z` / `Cmd+Shift+Z` or `Ctrl+Y` | Redoes the previously undone edit (`Redo()`). |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown` | Nudges the selected element by `GridSizeMm` (`2.0 mm` default), or by `0.5 mm` fine increments while holding `Shift`. |
| `Delete` / `Backspace` | Deletes the currently selected element, or removes the selected band (when more than one band remains). |

## API reference

Public properties, read-only state, and callbacks on `ReportDesigner`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Report` | `ReportDefinition?` | `null` | Initial or updated report definition bound when `Template` is `null`. |
| `Template` | `PrintTemplateDefinition?` | `null` | Pre-printed overlay template containing paper, calibration offsets, and nested `ReportDefinition`. |
| `DataSource` | `ReportDataSource?` | `null` | Reflection-free sample data used when switching to live preview mode. |
| `GridSizeMm` | `double` | `2.0` | Alignment and snap step in millimeters (`> 0.1 mm`; also used as keyboard nudge step). |
| `SnapToGrid` | `bool` | `true` | Initial snap-to-grid state applied on mount. |
| `AccessibleLabel` | `string?` | `null` | Accessible `aria-label` on the root `application` container (defaults to `"Report designer"`). |
| `OnReportChanged` | `Action<ReportDefinition>?` | `null` | Invoked with a cloned `ReportDefinition` whenever edits or undo/redo occur. |
| `OnTemplateChanged` | `Action<PrintTemplateDefinition>?` | `null` | Invoked with a cloned `PrintTemplateDefinition` when editing a template. |
| `OnJsonSaved` | `Action<string>?` | `null` | Invoked with the serialized JSON payload when `SaveJson()` runs. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc classes merged onto the root workspace container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentReport` | `ReportDefinition` | `ReportDefinition.CreateDefault("Sales Report")` | Read-only reference to the active working `ReportDefinition`. |
| `CurrentTemplate` | `PrintTemplateDefinition?` | `null` | Read-only reference to the active working `PrintTemplateDefinition`, if any. |
| `IsPreviewMode` | `bool` | `false` | Read-only flag indicating whether live `ReportViewer` preview is active. |
| `IsSnapToGrid` | `bool` | `true` | Read-only current snap-to-grid toggle state. |
| `SelectedBandId` | `string?` | `null` | Read-only ID of the currently selected band. |
| `SelectedElementId` | `string?` | `null` | Read-only ID of the currently selected element. |
| `CanUndo` | `bool` | `false` | Read-only flag indicating whether undo history snapshots are available. |
| `CanRedo` | `bool` | `false` | Read-only flag indicating whether redo history snapshots are available. |
| `StatusMessage` | `string` | `""` | Read-only latest status bar message. |

## Supporting types

### `ReportDefinition` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | Generated 10-char GUID | Unique identifier for the report definition. |
| `Name` | `string` | `"Untitled Report"` | Internal or catalog name of the report. |
| `Title` | `string` | `"Report"` | Display title shown in report output and headers. |
| `Author` | `string?` | `null` | Optional author metadata embedded in exports. |
| `Description` | `string?` | `null` | Optional human-readable description of the report template. |
| `Version` | `string` | `"1.0"` | Schema or template version string. |
| `Unit` | `ReportUnit` | `Millimeter` | Coordinate unit used across layout definitions. |
| `PageSettings` | `ReportPageSettings` | `new()` | Physical paper size, orientation, margins, and header/footer heights. |
| `Bands` | `List<ReportBand>` | `[]` | Ordered structural bands composing the report layout. |
| `Parameters` | `Dictionary<string, string>` | `{}` | Default named report parameters (case-insensitive keys). |

### `PrintTemplateDefinition` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | Generated 10-char GUID | Unique identifier for the print template. |
| `Name` | `string` | `"Print Template"` | Display name of the pre-printed overlay template. |
| `Description` | `string?` | `null` | Optional description of the physical paper form. |
| `Version` | `string` | `"1.0"` | Template version string. |
| `PageSettings` | `ReportPageSettings` | `new()` | Physical paper geometry synchronized with the embedded `Report`. |
| `OffsetXMm` | `double` | `0` | Horizontal print calibration offset in millimeters. |
| `OffsetYMm` | `double` | `0` | Vertical print calibration offset in millimeters. |
| `ScaleX` | `double` | `1.0` | Horizontal print scale compensation factor (`0.5`–`1.5`). |
| `ScaleY` | `double` | `1.0` | Vertical print scale compensation factor (`0.5`–`1.5`). |
| `BackgroundImageBase64` | `string?` | `null` | Optional base64-encoded scanned pre-printed form guide image. |
| `BackgroundImageMimeType` | `string` | `"image/png"` | MIME type of the background guide image. |
| `BackgroundImageOpacity` | `double` | `0.45` | Preview opacity (`0..1`) of the scanned background overlay. |
| `ShowBackgroundOnPreview` | `bool` | `true` | Shows the scanned background guide during design and preview. |
| `ShowBackgroundOnPrint` | `bool` | `false` | False by default so physical pre-printed stock is not over-printed with the guide image. |
| `GridSizeMm` | `double` | `5.0` | Alignment grid spacing in millimeters. |
| `SnapToGrid` | `bool` | `true` | Snaps element drag and resize edits to `GridSizeMm`. |
| `ShowGrid` | `bool` | `true` | Displays the millimeter alignment grid on the canvas. |
| `ShowCalibrationCrosshairs` | `bool` | `true` | Draws corner/origin calibration crosshairs during calibration preview. |
| `DetailRegionStartYMm` | `double` | `0` | Starting vertical coordinate (mm) for dynamic detail rows on pre-printed forms. |
| `DetailRegionHeightMm` | `double` | `0` | Reserved vertical height (mm) for dynamic detail rows on pre-printed forms. |

### `ReportBand` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | Generated 10-char GUID | Unique identifier of the band. |
| `Name` | `string` | `""` | Display label shown in the band outline. |
| `Kind` | `ReportBandKind` | `Detail` | Structural role (`ReportHeader`, `Detail`, `GroupHeader`, `CrossTab`, etc.). |
| `HeightMm` | `double` | `12.0` | Band height in millimeters. |
| `Visible` | `bool` | `true` | Controls whether the band renders during pagination. |
| `KeepTogether` | `bool` | `false` | Prevents splitting the band's elements across a page break when possible. |
| `PageBreakBefore` | `bool` | `false` | Forces a page break immediately before rendering the band. |
| `PageBreakAfter` | `bool` | `false` | Forces a page break immediately after rendering the band. |
| `GroupExpression` | `string?` | `null` | Grouping key expression used by `GroupHeader` / `GroupFooter` bands. |
| `GroupLevel` | `int` | `0` | Zero-based nesting level for multi-level grouping. |
| `RepeatOnEveryPage` | `bool` | `false` | Repeats group headers at the top of continued pages. |
| `SortAscending` | `bool?` | `null` | Sorts rows by group key ascending (`true`), descending (`false`), or preserves order (`null`). |
| `BackgroundColor` | `string?` | `null` | Optional hex background fill color for the band strip. |
| `BorderColor` | `string?` | `null` | Optional hex border stroke color for the band strip. |
| `BorderWidthMm` | `double` | `0` | Border thickness in millimeters around the band. |
| `Elements` | `List<ReportElement>` | `[]` | Positioned visual elements (`Text`, `Field`, `Barcode`, `Table`, etc.) inside the band. |
| `SubreportDefinition` | `ReportDefinition?` | `null` | Nested report definition rendered when `Kind` is `Subreport`. |
| `SubreportDataKey` | `string?` | `null` | Sub-dataset key resolved from `ReportDataSource` for `Subreport` bands. |
| `CrossTab` | `CrossTabDefinition?` | `null` | Pivot matrix configuration used when `Kind` is `CrossTab`. |

### `CrossTabDefinition` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `RowField` | `string` | `""` | Data field name providing pivot row headers. |
| `ColumnField` | `string` | `""` | Data field name providing pivot column headers. |
| `ValueField` | `string` | `""` | Numeric field name aggregated in pivot cells. |
| `Aggregate` | `CrossTabAggregate` | `Sum` | Summary function (`Sum`, `Count`, `Avg`, `Min`, or `Max`). |
| `DataKey` | `string?` | `null` | Optional named sub-dataset key; when empty, aggregates active band rows. |
| `ShowRowTotals` | `bool` | `true` | Appends a summary total column for each row. |
| `ShowColumnTotals` | `bool` | `true` | Appends a summary total row for each column. |
| `ShowGrandTotal` | `bool` | `true` | Renders the grand total intersection cell. |
| `CornerLabel` | `string` | `""` | Label displayed in the top-left pivot corner cell. |
| `TotalLabel` | `string` | `"Total"` | Label used on row and column total headers. |
| `Format` | `string?` | `null` | Optional .NET numeric format string (for example `"N2"`). |
| `RowHeaderWidthMm` | `double` | `36.0` | Width of the row header column in millimeters. |
| `ColumnWidthMm` | `double` | `24.0` | Width of each dynamic data column in millimeters. |
| `RowHeightMm` | `double` | `7.5` | Height of each pivot table row in millimeters. |
| `HeaderBackgroundColor` | `string` | `"#EEF2F7"` | Hex background color for pivot header cells. |
| `TotalBackgroundColor` | `string` | `"#F4F6F9"` | Hex background color for total summary cells. |
| `BorderColor` | `string` | `"#CBD5E1"` | Hex border color for pivot grid lines. |
| `FontSizePt` | `double` | `8.5` | Typography size in points inside pivot cells. |

### `ReportDataSource` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Rows` | `IReadOnlyList<IReportRow>` | `[]` | Primary reflection-free row collection (`DictionaryReportRow` or `TypedReportRow<T>`). |
| `SubDatasets` | `IReadOnlyDictionary<string, ReportDataSource>` | `{}` | Named child datasets for `Table`, `Subreport`, and `CrossTab` bands. |
| `Parameters` | `IReadOnlyDictionary<string, object?>` | `{}` | Report-level parameter dictionary accessible in band expressions. |

### `ReportPageSettings` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PaperSize` | `ReportPaperSize` | `A4` | Physical paper preset (`A4`, `A3`, `A5`, `Letter`, `Legal`, or `Custom`). |
| `Orientation` | `ReportOrientation` | `Portrait` | Page orientation (`Portrait` or `Landscape`). |
| `CustomWidthMm` | `double` | `210.0` | Custom paper width in millimeters when `PaperSize` is `Custom`. |
| `CustomHeightMm` | `double` | `297.0` | Custom paper height in millimeters when `PaperSize` is `Custom`. |
| `Margins` | `ReportMargins` | `10 mm` uniform | Top, right, bottom, and left page margins in millimeters. |
| `PageHeaderHeightMm` | `double` | `0` | Optional explicit height reservation for page headers in millimeters. |
| `PageFooterHeightMm` | `double` | `0` | Optional explicit height reservation for page footers in millimeters. |

### `ReportMargins` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `TopMm` | `double` | `10.0` | Top page margin in millimeters. |
| `RightMm` | `double` | `10.0` | Right page margin in millimeters. |
| `BottomMm` | `double` | `10.0` | Bottom page margin in millimeters. |
| `LeftMm` | `double` | `10.0` | Left page margin in millimeters. |

### `ReportBandKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `ReportHeader` | `0` | Rendered once at the beginning of the report. |
| `PageHeader` | `1` | Repeated at the top of every paginated page. |
| `GroupHeader` | `2` | Rendered when a `GroupExpression` key begins a new group. |
| `Detail` | `3` | Repeated once per data row in `ReportDataSource.Rows`. |
| `GroupFooter` | `4` | Rendered at the end of a group (ideal for subtotals). |
| `PageFooter` | `5` | Repeated at the bottom of every page (ideal for page numbers). |
| `ReportFooter` | `6` | Rendered once after all detail and group bands finish. |
| `Subreport` | `7` | Embeds a nested `ReportDefinition` bound to a sub-dataset. |
| `CrossTab` | `8` | Renders a dynamic row/column pivot aggregation matrix. |

### `ReportPaperSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `A4` | `0` | ISO A4 (`210 × 297 mm`). |
| `A3` | `1` | ISO A3 (`297 × 420 mm`). |
| `A5` | `2` | ISO A5 (`148 × 210 mm`). |
| `Letter` | `3` | US Letter (`215.9 × 279.4 mm`). |
| `Legal` | `4` | US Legal (`215.9 × 355.6 mm`). |
| `Custom` | `5` | User-defined paper dimensions via `CustomWidthMm` and `CustomHeightMm`. |

### `ReportOrientation` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Portrait` | `0` | Vertical page orientation (width <= height for standard sizes). |
| `Landscape` | `1` | Horizontal page orientation swapping paper width and height. |

### `ReportUnit` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Millimeter` | `0` | Coordinates and dimensions expressed in physical millimeters (default). |
| `Point` | `1` | Coordinates and dimensions expressed in typographic points (`72 pt = 1 inch`). |

## Related

- [Report viewer](/arc/report-viewer): Multi-page paginated report previewer with zoom, print settings, overlay toggles, and PDF/HTML/CSV/XLSX export.
- [Invoice studio](/arc/invoice-studio): Pre-built invoice authoring and billing preview block.
- [PDF viewer](/arc/pdf-viewer): Dedicated viewer for static PDF documents.
- [Data grid](/arc/data-grid): Interactive tabular grid for live sorting, filtering, and editing.

## Source

- `src/AwA.Arc.Reporting/UI/ReportDesigner.cs`
- NuGet package: `AwAUI.Arc.Reporting`
