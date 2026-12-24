---
title: "Image annotator"
summary: "Document and image annotation workspace combining PageViewer, rectangle/polygon/point drawing tools, vertex editing, undo/redo, JSON import/export, OCR comparison sync, and watermark layers."
---

<Demo name="Annotator with OCR sync" />

## When to use

`ImageAnnotator` composes `PageViewer` with `ImageAnnotationLayer`, an interactive drawing toolbar, an editable annotation list sidebar, and an optional side-by-side OCR or field-recognition comparison pane. Users can zoom and pan scanned documents, draw rectangles, multi-vertex polygons, or point markers, drag vertices, undo/redo edits, and synchronize selection bidirectionally between the canvas and structured recognition results.

- **Document AI, OCR, and invoice extraction review**: pair bounding boxes with `ComparisonBuilder` so clicking an annotation highlights the extracted text and confidence score, and clicking a list row scrolls the canvas directly to that box.
- **Medical imaging, inspection, and defect tagging**: mark points, polygons, or rectangular regions across multi-page scans with auto-numbered badges (`ShowNumbers`) and color-coded categories.
- **Signed or stamped record verification**: layer `StampWatermarkLayer` presets (`Confidential`, `Approved`, custom seals) over pages via `ExtraLayers`.
- **Read-only audit review**: set `ReadOnly="true"` to lock geometry and hide undo/redo/delete actions while keeping selection, pan/zoom, and OCR inspection active.

## When not to use

- **Viewing or reading multi-page documents without drawing tools**: use [Page viewer](/arc/page-viewer) directly.
- **Reading full PDF documents with table of contents and text search**: use [PDF viewer](/arc/pdf-viewer).
- **Comparing two versions of an image side by side**: use [Image compare](/arc/image-compare).
- **Capturing freehand signatures**: use [Signature pad](/arc/signature-pad).

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and extra controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<ImageAnnotator Class="w-full"
                Pages="@_pages"
                DefaultAnnotations="@_annotations"
                ViewportHeight="420"
                ShowAnnotationList="true"
                ShowNumbers="true"
                ComparisonTitle="Recognition Result"
                ComparisonBuilder="@(sel => BuildOcrComparison(sel))" />
```

### Programmatic C# usage

Pass static `Pages` or an on-demand `IPageSource`, supply `DefaultAnnotations` (uncontrolled) or `Annotations` + `AnnotationsChanged` (controlled), and optionally export or restore AOT-safe JSON payloads via `ExportJson()` and `ImportJson()`:

```csharp
using AwA.Arc;
using AwAUI.UI;

var pages = new PageViewerPage[]
{
    new("inv-1", "Invoice Page 1", 400f, 520f),
};

ImageAnnotation[] annotations =
[
    new("ann-1", 1, AnnotationShapeKind.Rectangle,
        [new(36, 48), new(196, 48), new(196, 92), new(36, 92)],
        "Total", OcrText: "$1,250.00", Confidence: 0.97),
    new("ann-2", 2, AnnotationShapeKind.Point,
        [new(260, 180)],
        "Stamp", OcrText: "APPROVED", Confidence: 0.94),
];

var annotator = new ImageAnnotator
{
    Pages = pages,
    DefaultAnnotations = annotations,
    ComparisonBuilder = sel => new Text(sel is null
        ? "Select an annotation to inspect OCR text."
        : $"{sel.Label}: {sel.OcrText} ({sel.Confidence:P0})"),
    OnReady = ctrl => _annotator = ctrl,
};

// Export or restore annotations:
string json = _annotator.ExportJson("inv-1");
```

## Examples

### StampWatermarkLayer overlay

Compose preset text or seal watermarks on top of `PageViewer` or `ImageAnnotator` using `ExtraLayers`:

<Demo name="StampWatermarkLayer overlay" />

```csharp
var stamps = new StampWatermarkLayer();
stamps.AddItem(StampPresets.Confidential(x: 90f, y: 120f, StampPageRule.AllPages));
stamps.AddItem(StampPresets.Approved(x: 200f, y: 310f, StampPageRule.SinglePage, pageIndex: 0));

var annotator = new ImageAnnotator
{
    Pages = pages,
    DefaultAnnotations = annotations,
    ExtraLayers = [stamps],
};
```

### Anatomy and states

1. **Toolbar (`arc-image-annotator-toolbar`)**: switches between `Select`, `Rectangle`, `Polygon`, and `Point` tools, displays a **Finish Polygon** commit button once a draft polygon has at least 3 vertices, and exposes **Undo**, **Redo**, and **Delete** buttons (replaced by a **Read-only** badge when `ReadOnly="true"`).
2. **Embedded `PageViewer` stage**: hosts the `ImageAnnotationLayer` and any `ExtraLayers`, preserving zoom, pan, fit modes, and page rotation.
3. **Annotation list sidebar (`arc-image-annotator-list`)**: displays color-coded numbered badges, inline label editing for the selected item when not read-only, shape kind / confidence metadata, and per-item delete buttons.
4. **Comparison panel (`arc-image-annotator-comparison`)**: optional right-hand region rendered by `ComparisonBuilder(selectedAnnotation)` or static `ComparisonSlot`.

### Composition and shell properties

`ImageAnnotator` supports `Class` (merged onto the root region container), `Rest` (forwarded to the root element), `Annotations` / `AnnotationsChanged`, `SelectedAnnotationId` / `SelectedAnnotationIdChanged`, and `OnReady` for imperative access to `Layer`, `Viewer`, `Undo()`, `Redo()`, `SelectAnnotation()`, `ExportJson()`, and `ImportJson()`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

`ImageAnnotator` delegates viewport zoom and scroll-into-view transitions to the embedded `PageViewer`, which respects `ArcThemeManager.MotionLevel`. Tool toggles, list selection highlights, and vertex drags update immediately for crisp precision during editing.

## Accessibility and keyboard

- **Semantic regions & toolbars**: the root uses `Role.Region` (`aria-label="Image annotator"`), the toolbar uses `Role.Toolbar` with `aria-pressed` on active tool buttons, the sidebar uses `Role.List` / `Role.ListItem`, and the comparison pane exposes `Role.Region` labeled by `ComparisonTitle`.
- **Keyboard editing**: list items focus via `Tab` and select on `Enter` or `Space`; shortcuts below operate when focus is not inside an inline text input.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Ctrl+Z` / `Cmd+Z` | Undoes the last annotation addition, move, vertex edit, or deletion (when not `ReadOnly`). |
| `Ctrl+Shift+Z` / `Cmd+Shift+Z` | Redoes the most recently undone annotation snapshot. |
| `Delete` / `Backspace` | Deletes the currently selected annotation (when not `ReadOnly`). |
| `Escape` | Cancels an in-progress polygon draft and clears the active selection. |
| `Enter` / `Space` | Selects the focused item in the annotation list sidebar. |

## Responsive and performance notes

- **Virtualized page canvas**: inherits `PageViewer`'s `DrawingSurface` virtualization and byte-budgeted LRU render cache while keeping annotation vector overlays decoupled from DOM rebuilds.
- **Responsive layout**: stacks the annotation sidebar below the viewer on narrow viewports and docks it beside the canvas (`lg:flex-row`) on wide screens.

## API reference

Public properties and callbacks on `ImageAnnotator`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ComparisonTitle` | `string` | `"Recognition Result"` | Heading text for the optional OCR or field-comparison pane. |
| `ListTitle` | `string` | `"Annotations"` | Heading text for the annotation list sidebar. |
| `PageSource` | `IPageSource?` | `null` | Optional on-demand `IPageSource` passed to the embedded `PageViewer`. |
| `ReadOnly` | `bool` | `false` | Locks creating, editing, dragging, or deleting annotations while keeping inspection active. |
| `SelectedAnnotationId` | `string?` | `null` | Controlled selected annotation ID; leave `null` for uncontrolled selection. |
| `ShowAnnotationList` | `bool` | `true` | Shows or hides the annotation list sidebar. |
| `ShowNumbers` | `bool` | `true` | Displays auto-numbering circular badges next to each annotation on the canvas. |
| `ViewportHeight` | `float` | `420` | Height of the embedded `PageViewer` viewport in logical pixels. |
| `Annotations` | `IReadOnlyList<ImageAnnotation>?` | `null` | Controlled annotations list; leave `null` for internal state. |
| `DefaultAnnotations` | `IReadOnlyList<ImageAnnotation>?` | `null` | Initial annotation shapes used in uncontrolled mode. |
| `ExtraLayers` | `IReadOnlyList<PageLayer>?` | `null` | Additional `PageLayer` overlays (such as `StampWatermarkLayer`) mounted on the viewer. |
| `Pages` | `IReadOnlyList<PageViewerPage>` | `[]` | Page descriptors displayed in the embedded `PageViewer`. |
| `ComparisonSlot` | `Node?` | `null` | Optional static side-by-side OCR or comparison content node. |
| `AnnotationsChanged` | `Action<IReadOnlyList<ImageAnnotation>>?` | `null` | Invoked whenever the annotation list changes. |
| `ComparisonBuilder` | `Func<ImageAnnotation?, Node?>?` | `null` | Reactive comparison panel builder receiving the currently selected annotation. |
| `OnReady` | `Action<ImageAnnotator>?` | `null` | Invoked once mounted for programmatic control or testing. |
| `SelectedAnnotationIdChanged` | `Action<string?>?` | `null` | Invoked whenever canvas or list selection changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveTool` | `AnnotationTool` | `Select` | Read-only active drawing or selection tool on `Layer`. |
| `CanRedo` | `bool` | `false` | Read-only flag indicating whether a redo snapshot is available. |
| `CanUndo` | `bool` | `false` | Read-only flag indicating whether an undo snapshot is available. |
| `Layer` | `ImageAnnotationLayer` | `—` | Read-only underlying `ImageAnnotationLayer` managing geometry and undo/redo history. |
| `Viewer` | `PageViewer?` | `null` | Read-only reference to the embedded `PageViewer` once mounted. |

## Supporting types

### `AnnotationPoint` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `X` | `float` | `—` | Horizontal coordinate in page-space device-independent units. |
| `Y` | `float` | `—` | Vertical coordinate in page-space device-independent units. |

### `AnnotationShapeKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Rectangle` | `0` | Four-corner rectangular bounding box annotation. |
| `Polygon` | `1` | Multi-vertex closed polygon annotation (`>= 3` vertices). |
| `Point` | `2` | Single coordinate pin / keypoint annotation. |

### `AnnotationTool` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Select` | `0` | Pointer selects, drags bodies, and drags individual vertices without drawing new shapes. |
| `Rectangle` | `1` | Pointer drag creates a new rectangular bounding box. |
| `Polygon` | `2` | Pointer clicks append polygon vertices until completed or closed. |
| `Point` | `3` | Pointer click places a single point marker. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades without scale or stretch springs. |
| `Off` | `2` | Instant state transitions with all motion disabled. |

### `ImageAnnotation` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for the annotation record. |
| `Number` | `int` | `—` | One-based sequence number displayed in the canvas badge and list. |
| `Kind` | `AnnotationShapeKind` | `—` | Geometry kind (`Rectangle`, `Polygon`, or `Point`). |
| `Points` | `IReadOnlyList<AnnotationPoint>` | `—` | Ordered vertex coordinates in page-space DIPs. |
| `Label` | `string` | `—` | Editable display label shown in the annotation list. |
| `Category` | `string` | `—` | Semantic category tag assigned to the annotation. |
| `ColorHex` | `string` | `—` | Hex color string used for strokes, fills, and badge tint. |
| `PageIndex` | `int` | `—` | Zero-based index of the page containing this annotation. |
| `Notes` | `string?` | `—` | Optional reviewer notes attached to the annotation. |
| `Confidence` | `double?` | `—` | Optional model recognition confidence score (`0.0–1.0`). |
| `OcrText` | `string?` | `—` | Optional recognized text string associated with the region. |

### `ImageAnnotationLayer` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Annotations` | `IReadOnlyList<ImageAnnotation>` | `—` | Current list of annotations managed by the layer. |
| `Tool` | `AnnotationTool` | `—` | Active drawing or selection tool. |
| `ReadOnly` | `bool` | `—` | Disables creating, editing, or dragging annotations when `true`. |
| `SelectedId` | `string?` | `—` | Currently selected annotation ID, or `null`. |
| `ShowNumbers` | `bool` | `—` | Displays auto-numbering circular badges next to each annotation. |
| `DefaultColorHex` | `string` | `—` | Default hex color (`"#2F6BFF"`) assigned to newly drawn annotations. |
| `DefaultCategory` | `string` | `—` | Default category (`"Region"`) assigned to newly drawn annotations. |
| `CanUndo` | `bool` | `—` | True when at least one undo snapshot is available. |
| `CanRedo` | `bool` | `—` | True when at least one redo snapshot is available. |
| `DraftPolygonPointCount` | `int` | `—` | Number of vertices in the currently active polygon draft. |

### `PageChangedEventArgs` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldIndex` | `int` | `—` | Zero-based index of the previously active page. |
| `NewIndex` | `int` | `—` | Zero-based index of the newly active page. |

### `PageFitMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Preserves the explicit zoom level without automatic refitting. |
| `Width` | `1` | Scales pages to fill the viewport width. |
| `Height` | `2` | Scales pages to fill the viewport height. |
| `Page` | `3` | Fits a complete page or spread inside the viewport. |

### `PageImage` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Bitmap` | `Bitmap` | `—` | Rendered page pixel bitmap. |
| `OwnsBitmap` | `bool` | `—` | When `true`, `PageViewer` disposes `Bitmap` upon cache eviction. |

### `PageInteractionMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Select` | `0` | Forwards pointer drags to interactive `PageLayer` overlays such as `ImageAnnotationLayer`. |
| `Pan` | `1` | Pointer drag pans the document viewport. |

### `PageLayer` (class)

Base overlay class attached to `PageViewer` (`AddLayer` / `RemoveLayer`) for custom per-page drawing and pointer hit-testing.

### `PageLayoutMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Single` | `0` | Displays only the current page in the viewport. |
| `Continuous` | `1` | Stacks all pages in a single vertical scrolling column. |
| `TwoPage` | `2` | Displays two pages side by side per spread row in a scrolling column. |

## Related

- [Page viewer](/arc/page-viewer): Multi-page document viewer powering `ImageAnnotator`'s zoom, pan, and layer canvas.
- [PDF viewer](/arc/pdf-viewer): Full PDF reader with thumbnails, outline sidebar, text search, and selection.
- [Image compare](/arc/image-compare): Interactive draggable before/after comparison frame.
- [Signature pad](/arc/signature-pad): Freehand ink canvas for signatures and sketches.

## Source

- `src/AwA.Arc.Extras/Media/ImageAnnotator.cs`
- NuGet package: `AwAUI.Arc`
