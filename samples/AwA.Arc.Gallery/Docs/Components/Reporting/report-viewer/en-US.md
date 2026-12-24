---
title: "Report viewer"
summary: "Multi-page band report previewer with zoom and fit controls, pre-printed form overlay calibration, collapsible print settings, and PDF/HTML/CSV/XLSX export."
---

<Demo name="Multi-page report previewer" />

## When to use

`ReportViewer` renders paginated `ReportDefinition`, `PrintTemplateDefinition`, or pre-rendered `RenderedReport` documents with crisp vector primitives (`ReportPageCanvas`), page navigation, zoom and fit-to-width/page controls, pre-printed background overlay toggles (`套打` calibration preview), collapsible print settings, and built-in pure-C# exports to PDF, HTML, CSV, and XLSX.

- **Operational dispatch, billing, and statement previews**: supply a `ReportDefinition` and reflection-free `ReportDataSource` (`FromDictionaries` or `FromTyped`) to paginate and inspect multi-page documents before printing or downloading.
- **Pre-printed form (`套打`) alignment verification**: pass a `PrintTemplateDefinition` to toggle the scanned form overlay (`Overlay`), display `ShowCalibrationCrosshairs`, and fine-tune `OffsetXMm` / `OffsetYMm` (`±0.5 mm`) directly inside the `Page Setup` panel.
- **One-click multi-format export**: wire `OnExport` (binary `byte[]` for PDF/XLSX/HTML/CSV) or `OnExportText` (`string` for HTML/CSV), or invoke `ExportPdf()`, `ExportHtml()`, `ExportCsv()`, and `ExportXlsx()` programmatically.
- **Controlled async loading and error presentation**: toggle `Loading="true"` while querying report rows, or pass `ErrorMessage` to display a clear `role="alert"` failure state without crashing the page.

## When not to use

- **Interactive band and element authoring**: use [Report designer](/arc/report-designer) when users need to add bands, drag/resize fields on a grid, or edit template JSON.
- **Displaying existing static PDF files**: use [PDF viewer](/arc/pdf-viewer) when previewing pre-generated external PDF streams without `AwA.Arc.Reporting` layout definitions.
- **Live data exploration and sorting**: use [Data grid](/arc/data-grid) or [Pivot grid](/arc/pivot-grid) when users want to filter, sort, and edit records interactively rather than preview print pages.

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

<ReportViewer Report="@_report"
              DataSource="@_dataSource"
              InitialZoom="0.85"
              ShowToolbar="true"
              ShowPrintSettings="false"
              OnExport="HandleExport"
              OnPrint="HandlePrint"
              Class="h-[520px] w-full" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Reporting;

ArcReportingControls.Register();

var viewer = new ReportViewer
{
    Class = "h-[520px] w-full",
    Report = reportDefinition,
    DataSource = dataSource,
    InitialZoom = 0.85,
    ViewportHeightPx = 460.0,
    OnExport = (format, bytes) => SaveExportedFile(format, bytes),
    OnPrint = rendered => PrintDocument(rendered),
};
```

### Anatomy and operational states

1. **Toolbar (`arc-report-toolbar`)**: optional (`ShowToolbar="true"`), featuring `Prev` / page input / `Next` navigation, zoom controls (`-`, percentage readout, `+`, `Fit W`, `Fit P`), conditional `Overlay` toggle (when `Template` or `BackgroundForm` exists), `Page Setup` toggle, `Export` dropdown (`role="menu"` with PDF, HTML, CSV, XLSX), and an optional `Print` button (shown when `OnPrint` is provided).
2. **Stage canvas**: renders the active `RenderedPage` inside `ReportPageCanvas`, or cleanly switches to dedicated **Loading** (`arc-report-loading`, `role="status"`), **Error** (`arc-report-error`, `role="alert"`), or **Empty** (`arc-report-empty`) panels when applicable.
3. **Print settings panel (`arc-report-print-settings`)**: collapsible right drawer toggled by `Page Setup` or `ShowPrintSettings="true"`, offering `PaperSize` presets (`A4`, `A3`, `A5`, `Letter`, `Legal`), `Orientation` (`Portrait` / `Landscape`), margin readout, and `±0.5 mm` X/Y calibration nudges when previewing a print template.
4. **Status bar (`arc-report-status`)**: displays feedback (`"Exported PDF (12,340 bytes)"`, etc.) inside a `role="status"` strip at the bottom of the viewer.

### Imperative commands and shell properties

Call `GoToPage(page)`, `NextPage()`, `PreviousPage()`, `SetZoom(zoom)`, `FitWidth()`, `FitPage()`, `ToggleBackgroundForm()`, `TogglePrintSettings()`, `ApplyPageSettings(settings)`, `ApplyCalibrationOffsets(xMm, yMm)`, `Refresh()`, or `ExportPdf()` / `ExportHtml()` / `ExportCsv()` / `ExportXlsx()` directly from code. `Class` and `Rest` (`[CaptureUnmatchedAttributes]`) forward styling and attributes onto the root region.

### Best practices

- **Render once with `RenderedReport` when sharing across UI and background jobs**: pre-render via `ReportEngine.Render(...)` and pass `RenderedReport` directly to skip re-paginating on mount.
- **Set `ViewportWidthPx` and `ViewportHeightPx` accurately**: `FitWidth()` and `FitPage()` compute optimal zoom factors against these viewport dimensions when explicit container arguments are omitted.
- **Guard `ExportCsv()` and `ExportXlsx()` with a definition or rendered report**: both exporters use `Report`/`Template` when present and fall back cleanly to `RenderedReport`.

## Motion

- `ReportViewer` keeps page switching, zoom scaling, and calibration nudges crisp and immediate so operators can inspect exact alignment without motion blur.
- Interactive toolbar buttons, menu items, and print setting toggles honor global `ArcThemeManager.MotionLevel` and `--arc-focus-ring` focus rings.

## Accessibility and keyboard

- **ARIA roles and attributes**: root viewer carries `role="region"`, `tabindex="0"`, and `aria-label` (from `AccessibleLabel`, defaulting to `"Report viewer"`); toolbar uses `role="toolbar"`; export dropdown uses `role="menu"` / `role="menuitem"` with `aria-haspopup="menu"` and `aria-expanded`; toggle buttons expose `aria-pressed`; loading/status and error states use `role="status"` and `role="alert"`.

### Keyboard interaction

When focus is inside the viewer container:

| Key | Action |
| --- | --- |
| `ArrowRight` / `PageDown` | Advances to the next page (`NextPage()`). |
| `ArrowLeft` / `PageUp` | Moves to the previous page (`PreviousPage()`). |
| `Home` | Jumps to page `1`. |
| `End` | Jumps to the last page (`TotalPages`). |
| `+` / `=` | Zooms in by `+15%` (up to `300%`). |
| `-` | Zooms out by `-15%` (down to `25%`). |
| `Escape` | Closes the open export menu, or closes the print settings panel if open. |

## API reference

Public properties, read-only state, and callbacks on `ReportViewer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Report` | `ReportDefinition?` | `null` | Band report definition rendered via `ReportEngine` when `RenderedReport` and `Template` are `null`. |
| `Template` | `PrintTemplateDefinition?` | `null` | Pre-printed overlay template rendered in calibration preview mode. |
| `DataSource` | `ReportDataSource?` | `null` | Reflection-free tabular data source bound to band expressions. |
| `RenderedReport` | `RenderedReport?` | `null` | Optional pre-rendered paginated report overriding `Report` and `Template`. |
| `Loading` | `bool` | `false` | Displays the loading status panel while fetching or rendering data. |
| `ErrorMessage` | `string?` | `null` | Displays an alert panel with the given error text when non-empty. |
| `ShowToolbar` | `bool` | `true` | Shows or hides the top navigation, zoom, and export toolbar. |
| `ShowPrintSettings` | `bool` | `false` | Opens the collapsible print settings panel on mount. |
| `ShowCalibrationCrosshairs` | `bool` | `false` | Forces calibration crosshairs on rendered pages. |
| `InitialZoom` | `double` | `0.85` | Starting zoom factor applied on mount, clamped between `0.25` and `3.0`. |
| `ViewportWidthPx` | `double` | `960` | Fallback viewport width in pixels used by `FitWidth()` and `FitPage()`. |
| `ViewportHeightPx` | `double` | `680` | Fallback viewport height in pixels used by `FitPage()`. |
| `AccessibleLabel` | `string?` | `null` | Accessible `aria-label` on the root `region` container (defaults to `"Report viewer"`). |
| `OnExport` | `Action<ReportExportFormat, byte[]>?` | `null` | Invoked with format and UTF-8/binary payload bytes after PDF, HTML, CSV, or XLSX export. |
| `OnExportText` | `Action<ReportExportFormat, string>?` | `null` | Invoked with format and string output after HTML or CSV export. |
| `OnPageChanged` | `Action<int>?` | `null` | Invoked with the new 1-based page number when navigating pages. |
| `OnPrint` | `Action<RenderedReport>?` | `null` | Enables the `Print` toolbar button and receives the active `RenderedReport` when clicked. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentPageIndex` | `int` | `0` | Read-only zero-based index of the currently displayed page. |
| `CurrentPageNumber` | `int` | `1` | Read-only one-based page number of the currently displayed page. |
| `TotalPages` | `int` | `0` | Read-only total page count of the resolved `RenderedReport`. |
| `CurrentZoom` | `double` | `0.85` | Read-only current zoom multiplier (`0.25`–`3.0`). |
| `IsBackgroundVisible` | `bool` | `true` | Read-only flag indicating whether the pre-printed background overlay is visible. |
| `IsExportMenuOpen` | `bool` | `false` | Read-only flag indicating whether the export dropdown menu is open. |
| `IsPrintSettingsOpen` | `bool` | `false` | Read-only flag indicating whether the print settings side panel is open. |
| `StatusNote` | `string` | `""` | Read-only latest status message shown in the bottom bar. |

## Supporting types

### `ReportExportFormat` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Pdf` | `0` | Pure-C# PDF 1.4 multi-page vector document (`.pdf`). |
| `Html` | `1` | Self-contained responsive HTML report document (`.html`). |
| `Csv` | `2` | Comma-separated tabular data export (`.csv`). |
| `Xlsx` | `3` | OpenXML Excel spreadsheet workbook export (`.xlsx`). |

### `RenderedReport` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Report title captured at render time. |
| `Author` | `string?` | `null` | Optional author metadata carried from `ReportDefinition`. |
| `GeneratedAt` | `DateTimeOffset` | `—` | Timestamp when the report was paginated. |
| `PageSettings` | `ReportPageSettings` | `—` | Paper dimensions, orientation, and margins used for rendering. |
| `Pages` | `IReadOnlyList<RenderedPage>` | `[]` | Immutable list of paginated pages containing vector primitives. |
| `TotalPages` | `int` | `Pages.Count` | Computed total page count. |
| `Warnings` | `IReadOnlyList<string>` | `[]` | Non-fatal diagnostic warnings emitted during rendering. |
| `OffsetXMm` | `double` | `0` | Applied horizontal calibration offset in millimeters. |
| `OffsetYMm` | `double` | `0` | Applied vertical calibration offset in millimeters. |
| `ScaleX` | `double` | `1.0` | Applied horizontal scale compensation factor. |
| `ScaleY` | `double` | `1.0` | Applied vertical scale compensation factor. |
| `BackgroundForm` | `RenderedBackgroundForm?` | `null` | Optional pre-printed background guide carried for preview and PDF export. |
| `CalibrationPreview` | `bool` | `false` | Indicates whether the report was rendered in calibration preview mode. |

### `RenderedPage` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PageNumber` | `int` | `—` | One-based page index within `RenderedReport.Pages`. |
| `WidthMm` | `double` | `—` | Oriented physical page width in millimeters. |
| `HeightMm` | `double` | `—` | Oriented physical page height in millimeters. |
| `Margins` | `ReportMargins` | `—` | Applied page margins in millimeters. |
| `Primitives` | `IReadOnlyList<RenderedPrimitive>` | `[]` | Positioned vector text, line, rect, checkbox, image, and barcode primitives. |
| `RowsOnPage` | `IReadOnlyList<IReportRow>` | `[]` | Data rows rendered on this specific page. |
| `HasCalibrationCrosshairs` | `bool` | `false` | Controls whether calibration crosshairs render on this page. |
| `BackgroundForm` | `RenderedBackgroundForm?` | `null` | Optional background form overlay attached to this page. |

### `RenderedBackgroundForm` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Base64` | `string?` | `null` | Base64-encoded guide image payload. |
| `Bytes` | `byte[]?` | `null` | Optional raw byte payload of the guide image. |
| `MimeType` | `string` | `"image/png"` | MIME type of the background guide image. |
| `Opacity` | `double` | `0.45` | Preview opacity (`0..1`). |
| `ShowOnPreview` | `bool` | `true` | Controls background visibility in preview mode. |
| `ShowOnPrint` | `bool` | `false` | Controls background inclusion during print/PDF export. |

### `ReportDefinition`, `PrintTemplateDefinition`, `ReportBand`, `CrossTabDefinition`, `ReportDataSource`, `ReportMargins`, `ReportBandKind`, `ReportOrientation`

See [Report designer](/arc/report-designer#supporting-types) for full member tables covering `ReportDefinition`, `PrintTemplateDefinition`, `ReportBand`, `CrossTabDefinition`, `ReportDataSource`, `ReportMargins`, `ReportBandKind`, and `ReportOrientation`.

## Related

- [Report designer](/arc/report-designer): Visual band-and-element designer with snap-to-grid editing, overlay calibration, undo/redo, and JSON authoring.
- [PDF viewer](/arc/pdf-viewer): Dedicated viewer for pre-generated external PDF documents.
- [Invoice studio](/arc/invoice-studio): Pre-built invoice authoring and billing preview block.
- [Data grid](/arc/data-grid): Interactive tabular data grid with sorting, filtering, and editing.

## Source

- `src/AwA.Arc.Reporting/UI/ReportViewer.cs`
- NuGet package: `AwAUI.Arc.Reporting`
