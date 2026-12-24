---
title: "Report designer"
summary: "Visual band-and-element report designer with snap-to-grid drag/resize, property inspector, overlay calibration, undo/redo, JSON save/load and live preview."
---

<Demo name="Visual band & element designer" />

## When to use

`ReportDesigner` — Visual band-and-element report designer with snap-to-grid drag/resize, property inspector, overlay calibration, undo/redo, JSON save/load and live preview.

- Use when you need visual band-and-element report designer with snap-to-grid drag/resize, property inspector, overlay calibration, undo/redo, JSON save/load and live preview.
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

`ReportDesigner` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **Semantic roles**: `application`, `status`, `toolbar`.
- **ARIA attributes**: `aria-label`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Backspace` | Deletes the preceding character, token, or chip. |
| `Delete` | Removes the selected item or deletes the following character. |

## Responsive and performance notes

- **Responsive**: Visual band-and-element report designer with snap-to-grid drag/resize, property inspector, overlay calibration, undo/redo, JSON save/load and live preview.
- **Responsive**: Visual band-and-element report designer supporting band outline, toolbox (Text/Field/Image/Line/Rect/ CheckBox/Barcode/Table/Subreport/CrossTab), drag-move and corner resize with snap-to-grid, property inspector, 套打 X/Y offset & scale calibration controls, undo/redo via AOT JSON snapshots, JSON save/load drawer, and instant preview toggle.

## API reference

Public properties and callbacks on `ReportDesigner`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccessibleLabel` | `string?` | `null` | Text used for the accessible label. |
| `DataSource` | `ReportDataSource?` | `null` | Sample data used when toggling live preview. |
| `GridSizeMm` | `double` | `2.0` | Snap grid step in millimeters. |
| `Report` | `ReportDefinition?` | `null` | Controls the report setting. |
| `SnapToGrid` | `bool` | `true` | Snaps drag-move and resize operations to GridSizeMm. |
| `Template` | `PrintTemplateDefinition?` | `null` | Controls the template setting. |
| `OnJsonSaved` | `Action<string>?` | `null` | Invoked when the json saved event occurs; inspect the delegate signature for its event payload. |
| `OnReportChanged` | `Action<ReportDefinition>?` | `null` | Invoked after report changes; inspect the delegate signature for the updated value or event payload. |
| `OnTemplateChanged` | `Action<PrintTemplateDefinition>?` | `null` | Invoked after template changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CanRedo` | `bool` | `not extracted` | Read-only can redo state exposed by the component. |
| `CanUndo` | `bool` | `not extracted` | Read-only can undo state exposed by the component. |
| `CurrentReport` | `ReportDefinition` | `not extracted` | Read-only current report state exposed by the component. |
| `CurrentTemplate` | `PrintTemplateDefinition?` | `not extracted` | Read-only current template state exposed by the component. |
| `IsPreviewMode` | `bool` | `not extracted` | Read-only is preview mode state exposed by the component. |
| `IsSnapToGrid` | `bool` | `not extracted` | Read-only is snap to grid state exposed by the component. |
| `SelectedBandId` | `string?` | `not extracted` | Read-only selected band id state exposed by the component. |
| `SelectedElementId` | `string?` | `not extracted` | Read-only selected element id state exposed by the component. |
| `StatusMessage` | `string` | `not extracted` | Read-only status message state exposed by the component. |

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

### `ReportPageSettings` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PaperSize` | `ReportPaperSize` | `—` | Structured data supplied by the consuming application. |
| `Orientation` | `ReportOrientation` | `—` | Structured data supplied by the consuming application. |
| `CustomWidthMm` | `double` | `—` | Numeric value supplied by the consuming application. |
| `CustomHeightMm` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Margins` | `ReportMargins` | `—` | Structured data supplied by the consuming application. |
| `PageHeaderHeightMm` | `double` | `—` | Numeric value supplied by the consuming application. |
| `PageFooterHeightMm` | `double` | `—` | Numeric value supplied by the consuming application. |

### `ReportPaperSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `A4` | `0` |  |
| `A3` | `1` |  |
| `A5` | `2` |  |
| `Letter` | `3` |  |
| `Legal` | `4` |  |
| `Custom` | `5` |  |

### `ReportUnit` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Millimeter` | `0` |  |
| `Point` | `1` |  |

## Related

- [Report viewer](/arc/report-viewer): Multi-page band report previewer with zoom, fit-width/page, pre-printed form overlay calibration, print settings and PDF/HTML/CSV/XLSX export.

## Source

- `src/AwA.Arc.Reporting/UI/ReportDesigner.cs`
- NuGet package: `AwAUI.Arc.Reporting`
