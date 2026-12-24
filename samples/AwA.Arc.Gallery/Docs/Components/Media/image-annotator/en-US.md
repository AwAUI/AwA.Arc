---
title: "Image annotator"
summary: "Document/image annotation workspace with rectangle, polygon and point tools, undo/redo, JSON export, OCR sync and StampWatermarkLayer."
---

<Demo name="Annotator with OCR sync" />

## When to use

`ImageAnnotator` — Document/image annotation workspace with rectangle, polygon and point tools, undo/redo, JSON export, OCR sync and StampWatermarkLayer.

- Use when you need document/image annotation workspace with rectangle, polygon and point tools, undo/redo, JSON export, OCR sync and StampWatermarkLayer.
- **Asset inspection and comparison**: browse slide decks, multi-page documents, before/after renders, or annotated scans.
- **Codes and scanning workflows**: render crisp QR codes, linear barcodes, Data Matrix symbols, or capture HID scanner bursts.
- **Visual surfaces and branding**: layer subtle linear-light mesh gradients behind hero headers and showcase cards.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### StampWatermarkLayer overlay

Compose preset text/seal stamps on top of PageViewer or ImageAnnotator via ExtraLayers.

<Demo name="StampWatermarkLayer overlay" />

## Anatomy and states

### Interaction states

- **Read-only** (`ReadOnly`): keeps values selectable and visible while blocking edits.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Backspace` | Deletes the preceding character, token, or chip. |
| `Delete` | Removes the selected item or deletes the following character. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## API reference

Public properties and callbacks on `ImageAnnotator`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ComparisonTitle` | `string` | `"Recognition Result"` | Heading text for the optional OCR / comparison pane. |
| `ListTitle` | `string` | `"Annotations"` | Heading text for the annotation list panel. |
| `PageSource` | `IPageSource?` | `null` | Optional on-demand IPageSource for the embedded PageViewer. |
| `ReadOnly` | `bool` | `false` | When true, disables creating, editing, or dragging annotations. |
| `SelectedAnnotationId` | `string?` | `null` | Controlled selected annotation ID. |
| `ShowAnnotationList` | `bool` | `true` | Shows the annotation/result list sidebar (default true). |
| `ShowNumbers` | `bool` | `true` | Shows auto-numbering circular badges next to each annotation (default true). |
| `ViewportHeight` | `float` | `420` | Height of the image viewport in logical pixels (default 420). |
| `Annotations` | `IReadOnlyList<ImageAnnotation>?` | `null` | Controlled annotations list. Leave null for uncontrolled internal state. |
| `DefaultAnnotations` | `IReadOnlyList<ImageAnnotation>?` | `null` | Initial annotation shapes. |
| `ExtraLayers` | `IReadOnlyList<PageLayer>?` | `null` | Additional overlay layers such as StampWatermarkLayer. |
| `Pages` | `IReadOnlyList<PageViewerPage>` | `[]` | Page descriptors shown in the viewer canvas. |
| `ComparisonSlot` | `Node?` | `null` | Optional static side-by-side OCR / recognition comparison slot. |
| `AnnotationsChanged` | `Action<IReadOnlyList<ImageAnnotation>>?` | `null` | Invoked whenever annotations change. |
| `ComparisonBuilder` | `Func<ImageAnnotation, Node>?` | `null` | Custom OCR or field-comparison panel synchronized with selection. |
| `OnReady` | `Action<ImageAnnotator>?` | `null` | Invoked once when mounted for programmatic control or testing. |
| `SelectedAnnotationIdChanged` | `Action<string>?` | `null` | Fired whenever canvas or list selection changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveTool` | `AnnotationTool` | `not extracted` | Read-only active tool state exposed by the component. |
| `CanRedo` | `bool` | `not extracted` | Read-only can redo state exposed by the component. |
| `CanUndo` | `bool` | `not extracted` | Read-only can undo state exposed by the component. |
| `Layer` | `ImageAnnotationLayer` | `not extracted` | Read-only layer state exposed by the component. |
| `Viewer` | `PageViewer?` | `not extracted` | Read-only viewer state exposed by the component. |

## Supporting types

### `AnnotationPoint` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `X` | `float` | `—` | Numeric value supplied by the consuming application. |
| `Y` | `float` | `—` | Numeric value supplied by the consuming application. |

### `AnnotationShapeKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Rectangle` | `0` |  |
| `Polygon` | `1` |  |
| `Point` | `2` |  |

### `AnnotationTool` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Select` | `0` |  |
| `Rectangle` | `1` |  |
| `Polygon` | `2` |  |
| `Point` | `3` |  |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ImageAnnotation` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Number` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Kind` | `AnnotationShapeKind` | `—` | Structured data supplied by the consuming application. |
| `Points` | `IReadOnlyList<AnnotationPoint>` | `—` | Collection data supplied by the consuming application. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Category` | `string` | `—` | Text data supplied by the consuming application. |
| `ColorHex` | `string` | `—` | Text data supplied by the consuming application. |
| `PageIndex` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Notes` | `string?` | `—` | Text data supplied by the consuming application. |
| `Confidence` | `double?` | `—` | Structured data supplied by the consuming application. |
| `OcrText` | `string?` | `—` | Text data supplied by the consuming application. |

### `ImageAnnotationLayer` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Annotations` | `IReadOnlyList<ImageAnnotation>` | `—` | Controlled annotations list. Leave null for uncontrolled internal state. |
| `Tool` | `AnnotationTool` | `—` | Active drawing or selection tool. |
| `ReadOnly` | `bool` | `—` | When true, disables creating, editing, or dragging annotations. |
| `SelectedId` | `string?` | `—` | Currently selected annotation ID, if any. |
| `ShowNumbers` | `bool` | `—` | Shows auto-numbering circular badges next to each annotation (default true). |
| `DefaultColorHex` | `string` | `—` | Default hex color assigned to newly drawn annotations. |
| `DefaultCategory` | `string` | `—` | Default category assigned to newly drawn annotations. |
| `CanUndo` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `CanRedo` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `DraftPolygonPointCount` | `int` | `—` | Numeric value supplied by the consuming application. |

### `PageChangedEventArgs` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldIndex` | `int` | `—` | Numeric value supplied by the consuming application. |
| `NewIndex` | `int` | `—` | Numeric value supplied by the consuming application. |

### `PageFitMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | The zoom stays where it is set. |
| `Width` | `1` | Pages fill the viewport width (widest page/spread in continuous/two-page, current page in single). |
| `Height` | `2` | Pages fill the viewport height (tallest page in continuous/two-page, current page in single). |
| `Page` | `3` | A whole page (or two-page spread) fits inside the viewport. |

### `PageImage` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Bitmap` | `Bitmap` | `—` | The rendered pixels. |
| `OwnsBitmap` | `bool` | `—` | True when the viewer disposes Bitmap after evicting it. |

### `PageInteractionMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Select` | `0` | Dragging goes to the page layers (such as text selection). |
| `Pan` | `1` | Dragging pans the view. |

### `PageLayer` (class)

### `PageLayoutMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Single` | `0` | Only the current page; moving between pages swaps it. |
| `Continuous` | `1` | All pages in one vertical scrolling column. |
| `TwoPage` | `2` | Two pages side by side per spread row in a scrolling column. |

## Related

- [Carousel](/arc/carousel): Slide deck viewport with prev/next arrows, keyboard navigation and dot indicators.
- [Image compare](/arc/image-compare): Interactive draggable before/after split comparison frame.
- [Page viewer](/arc/page-viewer): Multi-page document viewer with zoom, pagination, Single/Continuous layout and white paper.
- [QR code](/arc/qr-code): Zero-dependency ISO/IEC 18004 QR Code (Versions 1-40) with custom shapes, payloads, status overlays and SVG export.
- [Barcode](/arc/barcode): Zero-dependency 1D linear barcode renderer (Code 128, Code 39, EAN-13/8, UPC-A, ITF, Codabar) with SVG and PNG export.

## Source

- `src/AwA.Arc.Extras/Media/ImageAnnotator.cs`
- NuGet package: `AwAUI.Arc`
