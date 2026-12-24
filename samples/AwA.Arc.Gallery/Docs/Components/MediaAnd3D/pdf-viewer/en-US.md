---
title: "PDF viewer"
summary: "Full-featured PDF document viewer with page navigation, outline sidebar, text search, selection, zoom and safe link policy."
---

<Demo name="Interactive PDF Document Viewer" />

## When to use

`PdfViewer` — Full-featured PDF document viewer with page navigation, outline sidebar, text search, selection, zoom and safe link policy.

- Use when you need full-featured PDF document viewer with page navigation, outline sidebar, text search, selection, zoom and safe link policy.
- **Developer and ops consoles**: embed live terminal emulation, PDF inspection, or native media playback directly in desktop apps.
- **Interactive 3D product previews**: load glTF/GLB assets with orbit camera controls, raycast picking, and lighting presets.
- **Synchronized caption and waveform playback**: review audio or video assets with frame-accurate seeking and keyboard shortcuts.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Pdf` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Pdf
```

```csharp
ArcTheme.Register();
AwA.Arc.Pdf.ArcPdfControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`PdfViewer` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Error / Invalid**: surfaces semantic danger styling and validation feedback without shifting surrounding layout.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: Full-featured PDF viewer component for AwAUI supporting page rendering, thumbnails sidebar, outline/TOC navigation, NFKC/whole-word full-document search with highlights, text selection, internal & safe-scheme external links (PdfLinkPolicy), zoom/rotation, and password prompt state.

## API reference

Public properties and callbacks on `PdfViewer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultLayoutMode` | `PdfLayoutMode` | `PdfLayoutMode.Single` | Initial page layout mode (Single or Continuous). |
| `Document` | `PdfDocument?` | `null` | Opened PDF document instance (SimulatedPdfDocument or native PDFium backend). |
| `ErrorKind` | `PdfErrorKind?` | `null` | Controls the error kind setting. |
| `ErrorMessage` | `string?` | `null` | Text value controlling the component's error message content. |
| `Height` | `float` | `640` | Height of the component or drawing surface, in device-independent units. |
| `ShowSidebar` | `bool` | `true` | Displays collapsible Thumbnails / Outline navigation pane. |
| `ShowToolbar` | `bool` | `true` | Displays page navigation, zoom, rotation and search toolbar. |
| `Source` | `PdfSource?` | `null` | Controls the source setting. |
| `Width` | `float` | `920` | Width of the component or drawing surface, in device-independent units. |
| `OnExternalLinkClick` | `Action<Uri>?` | `null` | Invoked when a safe-scheme external URI link is activated. |
| `OnPageChanged` | `Action<int>?` | `null` | Invoked after page changes; inspect the delegate signature for the updated value or event payload. |
| `OnPasswordSubmit` | `Action<string>?` | `null` | Invoked when the password submit event occurs; inspect the delegate signature for its event payload. |
| `OnSelectionChanged` | `Action<string>?` | `null` | Invoked after selection changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveMatchIndex` | `int` | `not extracted` | Read-only active match index state exposed by the component. |
| `CurrentFitMode` | `PdfFitMode` | `not extracted` | Read-only current fit mode state exposed by the component. |
| `CurrentLayoutMode` | `PdfLayoutMode` | `not extracted` | Read-only current layout mode state exposed by the component. |
| `CurrentPageIndex` | `int` | `not extracted` | Read-only current page index state exposed by the component. |
| `CurrentZoom` | `double` | `not extracted` | Read-only current zoom state exposed by the component. |
| `Outline` | `IReadOnlyList<PdfOutlineItem>` | `not extracted` | Read-only outline state exposed by the component. |
| `RotationDegrees` | `int` | `not extracted` | Read-only rotation degrees state exposed by the component. |
| `SearchMatches` | `IReadOnlyList<PdfSearchMatch>` | `not extracted` | Read-only search matches state exposed by the component. |
| `SelectedText` | `string` | `not extracted` | Read-only selected text state exposed by the component. |

## Supporting types

### `PdfDestination` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PageIndex` | `int` | `—` | Numeric value supplied by the consuming application. |
| `PointInPage` | `Point?` | `—` | Structured data supplied by the consuming application. |

### `PdfDocument` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PageCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Info` | `PdfDocumentInfo` | `—` | Structured data supplied by the consuming application. |

### `PdfDocumentInfo` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string?` | `—` | Display title shown in the UI. |
| `Author` | `string?` | `—` | Text data supplied by the consuming application. |
| `Subject` | `string?` | `—` | Text data supplied by the consuming application. |
| `Keywords` | `string?` | `—` | Text data supplied by the consuming application. |
| `Creator` | `string?` | `—` | Text data supplied by the consuming application. |
| `Producer` | `string?` | `—` | Text data supplied by the consuming application. |
| `Created` | `DateTimeOffset?` | `—` | Structured data supplied by the consuming application. |
| `Modified` | `DateTimeOffset?` | `—` | Structured data supplied by the consuming application. |

### `PdfErrorKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `BackendUnavailable` | `0` |  |
| `NotFound` | `1` |  |
| `Network` | `2` |  |
| `Corrupt` | `3` |  |
| `Unsupported` | `4` |  |
| `PasswordRequired` | `5` |  |
| `Aborted` | `6` |  |

### `PdfFitMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Custom` | `0` | Uses the caller's explicit zoom factor. |
| `FitWidth` | `1` | Scales pages so page width fits the stage width. |
| `FitPage` | `2` | Scales pages so an entire page fits within the stage viewport. |

### `PdfLayoutMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Single` | `0` | Displays one page centered in the viewport. |
| `Continuous` | `1` | Stacks pages vertically inside a scrollable continuous viewport. |

### `PdfOutlineItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Destination` | `PdfDestination?` | `—` | Structured data supplied by the consuming application. |
| `Children` | `IReadOnlyList<PdfOutlineItem>` | `—` | Collection data supplied by the consuming application. |

### `PdfSearchMatch` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PageIndex` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Start` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Length` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Rects` | `Rect[]` | `—` | Collection data supplied by the consuming application. |
| `Bounds` | `Rect` | `—` | Structured data supplied by the consuming application. |

### `PdfSource` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `PdfSourceKind` | `—` | Structured data supplied by the consuming application. |
| `FilePath` | `string?` | `—` | Text data supplied by the consuming application. |
| `Bytes` | `ReadOnlyMemory<byte>` | `—` | Structured data supplied by the consuming application. |
| `OpenStream` | `Func<Stream>?` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Uri` | `Uri?` | `—` | Structured data supplied by the consuming application. |
| `DisplayName` | `string?` | `—` | Text data supplied by the consuming application. |

### `PdfSourceKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `File` | `0` |  |
| `Bytes` | `1` |  |
| `Stream` | `2` |  |
| `Uri` | `3` |  |

## Related

- [Terminal](/arc/terminal-view): High-performance VT100/xterm terminal emulator with TrueColor SGR, OSC hyperlinks, CJK wide glyphs, alternate screen, search, selection and row-cache painting.
- [Audio player](/arc/audio-player): Native AVFoundation & PCM/WAV audio player with cover art, interactive waveform scrubbing, playlist controls, loop, volume and keyboard shortcuts.
- [Video player](/arc/video-player): Zero-copy Metal/AVFoundation video surface and player with WebP posters, WebVTT/SRT captions, chapter markers, scrubbing, speed and keyboard shortcuts.
- [Graphics 3D](/arc/graphics-3d): GPU OpenGL & software PBR 3D scene graph, glTF/GLB loader with textures & animations, OrbitControls, Raycaster picking, Viewport3D and ModelViewer.

## Source

- `src/AwA.Arc.Pdf/Viewer/PdfViewer.cs`
- NuGet package: `AwAUI.Arc.Pdf`
