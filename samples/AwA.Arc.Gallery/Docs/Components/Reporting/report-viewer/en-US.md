---
title: "Report viewer"
summary: "Multi-page band report previewer with zoom, fit-width/page, pre-printed form overlay calibration, print settings and PDF/HTML/CSV/XLSX export."
---

<Demo name="Multi-page report previewer" />

## When to use

`ReportViewer` — Multi-page band report previewer with zoom, fit-width/page, pre-printed form overlay calibration, print settings and PDF/HTML/CSV/XLSX export.

- Use when you need multi-page band report previewer with zoom, fit-width/page, pre-printed form overlay calibration, print settings and PDF/HTML/CSV/XLSX export.
- **Print-ready operational reports**: preview paginated band layouts, calibrate pre-printed overlays, and export PDF/HTML/CSV/XLSX.
- **Self-service template authoring**: let analysts design and persist report layouts visually with snap-to-grid controls.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Reporting` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Reporting
```

```csharp
ArcTheme.Register();
AwA.Arc.Reporting.ArcReportingControls.Register();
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

- Multi-page report preview component featuring zoom, fit-width/fit-page, page jump navigation, pre-printed background form overlay toggle (套打 calibration preview), export menu (PDF/HTML/CSV/XLSX), collapsible print settings panel, loading/empty/error states, ARIA semantics, and keyboard shortcuts.
- **Semantic roles**: `alert`, `menu`, `menuitem`, `region`, `status`, `toolbar`.
- **ARIA attributes**: `aria-expanded`, `aria-haspopup`, `aria-label`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |

## API reference

Public properties and callbacks on `ReportViewer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccessibleLabel` | `string?` | `null` | Text used for the accessible label. |
| `DataSource` | `ReportDataSource?` | `null` | Reflection-free tabular data source bound to band expressions. |
| `ErrorMessage` | `string?` | `null` | Text value controlling the component's error message content. |
| `InitialZoom` | `double` | `0.85` | Starting zoom factor clamped between 0.25 and 3.0. |
| `Loading` | `bool` | `false` | Controls the loading behavior or state. |
| `RenderedReport` | `RenderedReport?` | `null` | Controls the rendered report setting. |
| `Report` | `ReportDefinition?` | `null` | Controls the report setting. |
| `ShowCalibrationCrosshairs` | `bool` | `false` | Controls whether the calibration crosshairs is visible. |
| `ShowPrintSettings` | `bool` | `false` | Opens the collapsible print settings panel on mount. |
| `ShowToolbar` | `bool` | `true` | Controls whether the toolbar is visible. |
| `Template` | `PrintTemplateDefinition?` | `null` | Controls the template setting. |
| `ViewportHeightPx` | `double` | `680` | Controls the viewport height px setting. |
| `ViewportWidthPx` | `double` | `960` | Controls the viewport width px setting. |
| `OnExport` | `Action<ReportExportFormat, byte[]>?` | `null` | Receives exported PDF/HTML/CSV/XLSX payload bytes. |
| `OnExportText` | `Action<ReportExportFormat, string>?` | `null` | Invoked when the export text event occurs; inspect the delegate signature for its event payload. |
| `OnPageChanged` | `Action<int>?` | `null` | Invoked after page changes; inspect the delegate signature for the updated value or event payload. |
| `OnPrint` | `Action<RenderedReport>?` | `null` | Invoked when the print event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentPageIndex` | `int` | `not extracted` | Read-only current page index state exposed by the component. |
| `CurrentPageNumber` | `int` | `not extracted` | Read-only current page number state exposed by the component. |
| `CurrentZoom` | `double` | `not extracted` | Read-only current zoom state exposed by the component. |
| `IsBackgroundVisible` | `bool` | `not extracted` | Read-only is background visible state exposed by the component. |
| `IsExportMenuOpen` | `bool` | `not extracted` | Read-only is export menu open state exposed by the component. |
| `IsPrintSettingsOpen` | `bool` | `not extracted` | Read-only is print settings open state exposed by the component. |
| `StatusNote` | `string` | `not extracted` | Read-only status note state exposed by the component. |
| `TotalPages` | `int` | `not extracted` | Read-only total pages state exposed by the component. |

## Supporting types

### `CrossTabDefinition` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `RowField` | `string` | `—` | Text data supplied by the consuming application. |
| `ColumnField` | `string` | `—` | Text data supplied by the consuming application. |
| `ValueField` | `string` | `—` | Text data supplied by the consuming application. |
| `Aggregate` | `CrossTabAggregate` | `—` | Structured data supplied by the consuming application. |
| `DataKey` | `string?` | `—` | Optional named sub-dataset key; when empty, aggregates the active band rows. |
| `ShowRowTotals` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `ShowColumnTotals` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `ShowGrandTotal` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `CornerLabel` | `string` | `—` | Text data supplied by the consuming application. |
| `TotalLabel` | `string` | `—` | Text data supplied by the consuming application. |
| `Format` | `string?` | `—` | Text data supplied by the consuming application. |
| `RowHeaderWidthMm` | `double` | `—` | Numeric value supplied by the consuming application. |
| `ColumnWidthMm` | `double` | `—` | Numeric value supplied by the consuming application. |
| `RowHeightMm` | `double` | `—` | Numeric value supplied by the consuming application. |
| `HeaderBackgroundColor` | `string` | `—` | Text data supplied by the consuming application. |
| `TotalBackgroundColor` | `string` | `—` | Text data supplied by the consuming application. |
| `BorderColor` | `string` | `—` | Text data supplied by the consuming application. |
| `FontSizePt` | `double` | `—` | Numeric value supplied by the consuming application. |

### `PrintTemplateDefinition` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `Version` | `string` | `—` | Text data supplied by the consuming application. |
| `PageSettings` | `ReportPageSettings` | `—` | Structured data supplied by the consuming application. |
| `OffsetXMm` | `double` | `—` | Numeric value supplied by the consuming application. |
| `OffsetYMm` | `double` | `—` | Numeric value supplied by the consuming application. |
| `ScaleX` | `double` | `—` | Numeric value supplied by the consuming application. |
| `ScaleY` | `double` | `—` | Numeric value supplied by the consuming application. |
| `BackgroundImageBase64` | `string?` | `—` | Text data supplied by the consuming application. |
| `BackgroundImageMimeType` | `string` | `—` | Text data supplied by the consuming application. |
| `BackgroundImageOpacity` | `double` | `—` | Numeric value supplied by the consuming application. |
| `ShowBackgroundOnPreview` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `ShowBackgroundOnPrint` | `bool` | `—` | False by default for 套打 so pre-printed paper stock is not over-printed with the guide image. |
| `GridSizeMm` | `double` | `—` | Numeric value supplied by the consuming application. |
| `SnapToGrid` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `ShowGrid` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `ShowCalibrationCrosshairs` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `DetailRegionStartYMm` | `double` | `—` | Numeric value supplied by the consuming application. |
| `DetailRegionHeightMm` | `double` | `—` | Numeric value supplied by the consuming application. |

### `RenderedBackgroundForm` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Base64` | `string?` | `—` | Text data supplied by the consuming application. |
| `Bytes` | `byte[]?` | `—` | Collection data supplied by the consuming application. |
| `MimeType` | `string` | `—` | Text data supplied by the consuming application. |
| `Opacity` | `double` | `—` | Numeric value supplied by the consuming application. |
| `ShowOnPreview` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `ShowOnPrint` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `RenderedPage` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PageNumber` | `int` | `—` | Numeric value supplied by the consuming application. |
| `WidthMm` | `double` | `—` | Numeric value supplied by the consuming application. |
| `HeightMm` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Margins` | `ReportMargins` | `—` | Structured data supplied by the consuming application. |
| `Primitives` | `IReadOnlyList<RenderedPrimitive>` | `—` | Collection data supplied by the consuming application. |
| `RowsOnPage` | `IReadOnlyList<IReportRow>` | `—` | Collection data supplied by the consuming application. |
| `HasCalibrationCrosshairs` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `BackgroundForm` | `RenderedBackgroundForm?` | `—` | Structured data supplied by the consuming application. |

### `RenderedReport` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Author` | `string?` | `—` | Text data supplied by the consuming application. |
| `GeneratedAt` | `DateTimeOffset` | `—` | Structured data supplied by the consuming application. |
| `PageSettings` | `ReportPageSettings` | `—` | Structured data supplied by the consuming application. |
| `Pages` | `IReadOnlyList<RenderedPage>` | `—` | Collection data supplied by the consuming application. |
| `TotalPages` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Warnings` | `IReadOnlyList<string>` | `—` | Collection data supplied by the consuming application. |
| `OffsetXMm` | `double` | `—` | Numeric value supplied by the consuming application. |
| `OffsetYMm` | `double` | `—` | Numeric value supplied by the consuming application. |
| `ScaleX` | `double` | `—` | Numeric value supplied by the consuming application. |
| `ScaleY` | `double` | `—` | Numeric value supplied by the consuming application. |
| `BackgroundForm` | `RenderedBackgroundForm?` | `—` | Structured data supplied by the consuming application. |
| `CalibrationPreview` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `ReportBand` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Kind` | `ReportBandKind` | `—` | Structured data supplied by the consuming application. |
| `HeightMm` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Visible` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `KeepTogether` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `PageBreakBefore` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `PageBreakAfter` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `GroupExpression` | `string?` | `—` | Text data supplied by the consuming application. |
| `GroupLevel` | `int` | `—` | Numeric value supplied by the consuming application. |
| `RepeatOnEveryPage` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `SortAscending` | `bool?` | `—` | When set, sorts rows by the group key ascending (true) or descending (false); null preserves input order. |
| `BackgroundColor` | `string?` | `—` | Text data supplied by the consuming application. |
| `BorderColor` | `string?` | `—` | Text data supplied by the consuming application. |
| `BorderWidthMm` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Elements` | `List<ReportElement>` | `—` | Collection data supplied by the consuming application. |
| `SubreportDefinition` | `ReportDefinition?` | `—` | Structured data supplied by the consuming application. |
| `SubreportDataKey` | `string?` | `—` | Text data supplied by the consuming application. |
| `CrossTab` | `CrossTabDefinition?` | `—` | Structured data supplied by the consuming application. |

### `ReportBandKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `ReportHeader` | `0` |  |
| `PageHeader` | `1` |  |
| `GroupHeader` | `2` |  |
| `Detail` | `3` |  |
| `GroupFooter` | `4` |  |
| `PageFooter` | `5` |  |
| `ReportFooter` | `6` |  |
| `Subreport` | `7` |  |
| `CrossTab` | `8` |  |

### `ReportDataSource` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Rows` | `IReadOnlyList<IReportRow>` | `—` | Collection data supplied by the consuming application. |
| `SubDatasets` | `IReadOnlyDictionary<string, ReportDataSource>` | `—` | Collection data supplied by the consuming application. |
| `Parameters` | `IReadOnlyDictionary<string, object>` | `—` | Collection data supplied by the consuming application. |

### `ReportDefinition` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Author` | `string?` | `—` | Text data supplied by the consuming application. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `Version` | `string` | `—` | Text data supplied by the consuming application. |
| `Unit` | `ReportUnit` | `—` | Structured data supplied by the consuming application. |
| `PageSettings` | `ReportPageSettings` | `—` | Structured data supplied by the consuming application. |
| `Bands` | `List<ReportBand>` | `—` | Collection data supplied by the consuming application. |
| `Parameters` | `Dictionary<string, string>` | `—` | Collection data supplied by the consuming application. |

### `ReportExportFormat` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Pdf` | `0` |  |
| `Html` | `1` |  |
| `Csv` | `2` |  |
| `Xlsx` | `3` |  |

### `ReportMargins` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `TopMm` | `double` | `—` | Numeric value supplied by the consuming application. |
| `RightMm` | `double` | `—` | Numeric value supplied by the consuming application. |
| `BottomMm` | `double` | `—` | Numeric value supplied by the consuming application. |
| `LeftMm` | `double` | `—` | Numeric value supplied by the consuming application. |

### `ReportOrientation` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Portrait` | `0` |  |
| `Landscape` | `1` |  |

## Related

- [Report designer](/arc/report-designer): Visual band-and-element report designer with snap-to-grid drag/resize, property inspector, overlay calibration, undo/redo, JSON save/load and live preview.

## Source

- `src/AwA.Arc.Reporting/UI/ReportViewer.cs`
- NuGet package: `AwAUI.Arc.Reporting`
