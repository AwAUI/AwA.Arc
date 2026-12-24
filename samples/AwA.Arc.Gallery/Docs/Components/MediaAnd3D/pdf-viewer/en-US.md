---
title: "PDF viewer"
summary: "Full-featured PDF document viewer with thumbnails and outline sidebar, Single/Continuous layouts, NFKC/whole-word full-document search, text selection, zoom/rotation, and safe link policy."
---

<Demo name="Interactive PDF Document Viewer" />

## When to use

`PdfViewer` opens and renders PDF documents (`PdfDocument` backed by native PDFium or `SimulatedPdfDocument` for previews and testing) with a full toolbar, collapsible thumbnails and outline sidebar, NFKC-normalized and whole-word full-document search with match highlights, cross-line text selection, `0°/90°/180°/270°` rotation, fit modes, password prompts, and safe URI link handling (`PdfLinkPolicy`).

- **Contracts, invoices, and financial portals**: inspect multi-page PDFs with page navigation, `FitWidth` / `FitPage` scaling, and copyable text selection (`SelectedText`).
- **Technical manuals and specifications**: jump across sections via the collapsible `Outline` table of contents or `Thumbnails` strip, and search terms across every page with match highlighting.
- **Encrypted or protected documents**: handle `PdfErrorKind.PasswordRequired` cleanly through the built-in password prompt and `OnPasswordSubmit` callback.
- **Untrusted external document viewing**: enforce `PdfLinkPolicy` so internal page links navigate safely while external links trigger `OnExternalLinkClick` only for allowed schemes (`http`, `https`, `mailto`).

## When not to use

- **Viewing bitmap scans, image sets, or custom vector `IPageSource` pages without PDF features**: use [Page viewer](/arc/page-viewer) from `AwAUI.Arc`, which has zero PDFium dependency.
- **Drawing bounding-box, polygon, or stamp annotations over pages**: use [Image annotator](/arc/image-annotator).
- **Reflowing prose documents that should wrap to mobile or narrow columns**: use [Markdown](/arc/markdown) or [Rich text viewer](/arc/rich-text-viewer).

## Usage

Install `AwAUI.Arc.Pdf` and register Arc theme tokens and PDF controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Pdf
```

```csharp
ArcTheme.Register();
AwA.Arc.Pdf.ArcPdfControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Pdf

<PdfViewer Document="@_document"
           DefaultLayoutMode="PdfLayoutMode.Continuous"
           ShowToolbar="true"
           ShowSidebar="true"
           Width="920"
           Height="640"
           OnPageChanged="@(p => UpdatePageStatus(p))"
           OnExternalLinkClick="@(uri => ConfirmAndOpen(uri))" />
```

### Programmatic C# usage

Pass a `PdfDocument` (or `PdfSource`), drive navigation and search imperatively via `GoToPage`, `SetZoom`, `SetLayoutMode`, `FitWidth`, `FitPage`, `RotateClockwise`, `SearchAsync`, `NextMatch`, and `PreviousMatch`, and respond to `OnPasswordSubmit` or `OnSelectionChanged`:

```csharp
using AwA.Arc.Pdf;

var doc = new SimulatedPdfDocument(pageCount: 6);

var viewer = new PdfViewer
{
    Document = doc,
    DefaultLayoutMode = PdfLayoutMode.Single,
    ShowToolbar = true,
    ShowSidebar = true,
    Width = 760f,
    Height = 520f,
    OnPageChanged = pageIndex => Console.WriteLine($"Page {pageIndex + 1}"),
    OnExternalLinkClick = uri => OpenExternalBrowser(uri),
    OnPasswordSubmit = pwd => UnlockDocument(pwd),
    OnSelectionChanged = text => CopyOrInspect(text),
};
```

### Anatomy and states

1. **Toolbar (`arc-pdf-toolbar`)**: sidebar toggle, document title, `Prev` / page indicator / `Next`, `Single` vs `Continuous` layout toggles, zoom `−` / percentage readout / `+`, `Fit Width`, `Fit Page`, `Rotate`, and `Find` search toggle.
2. **Search bar (`arc-pdf-search-bar`)**: expands beneath the toolbar with an incremental search input, active match readout (`1 / N`), and `Prev` / `Next` match steppers.
3. **Sidebar (`arc-pdf-sidebar`)**: collapsible `200 px` pane switching between rendered `Thumbnails` (cached up to 24 previews) and clickable `Outline` TOC items.
4. **Stage & paper sheets**: renders pages onto a retained `DrawingSurface` (white paper sheets regardless of Light/Dark theme) with search match highlights, text selection highlights, and clickable links.
5. **Password & error states**: `ErrorKind="PdfErrorKind.PasswordRequired"` renders a password entry form wired to `OnPasswordSubmit`; other `PdfErrorKind` values render an informative failure banner.

### Composition and shell properties

`PdfViewer` merges `Class` onto the outer container via `TailwindMerge.Cn` and forwards unmatched attributes through `Rest`. Data attributes (`data-page`, `data-page-count`, `data-layout`, `data-fit-mode`) reflect active viewer state.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

Page switches, zoom increments, sidebar toggles, and search highlights update crisply without distracting motion, keeping large technical document inspection responsive under all `ArcThemeManager.MotionLevel` settings.

## Accessibility and keyboard

- **ARIA attributes**: layout mode and fit mode toolbar toggles expose `aria-pressed="true"` / `"false"`; attach a document-specific `aria-label` via `Rest` when presenting named PDFs.
- **Keyboard focus**: toolbar buttons, sidebar thumbnails/outline links, search inputs, and password prompts participate cleanly in standard `Tab` / `Shift+Tab` navigation.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves keyboard focus through toolbar buttons, sidebar tabs/items, search bar, and password inputs. |
| `Enter` / `Space` | Activates focused toolbar buttons, thumbnail tiles, or outline entries. |
| `Enter` | Submits the search query or password form when focused inside the input field. |

## Responsive and performance notes

- **Bounded bitmap caching**: continuous scroll mode caches up to `24` (`MaxCachedContinuousPages`) rendered page bitmaps per `(PageIndex, Width, Height, Rotation)` tuple and disposes evicted bitmaps automatically on replacement or unmount.
- **Clamped outer bounds**: `Width` is clamped to `320–2400` px and `Height` to `240–1600` px.

## API reference

Public properties and callbacks on `PdfViewer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultLayoutMode` | `PdfLayoutMode` | `PdfLayoutMode.Single` | Initial page layout mode (`Single` or `Continuous`). |
| `Document` | `PdfDocument?` | `null` | Opened `PdfDocument` instance (`SimulatedPdfDocument` or PDFium-backed document). |
| `ErrorKind` | `PdfErrorKind?` | `null` | Optional error classification displaying either a failure state or the password prompt (`PasswordRequired`). |
| `ErrorMessage` | `string?` | `null` | Optional human-readable error message shown alongside `ErrorKind`. |
| `Height` | `float` | `640` | Viewer height in device-independent units (clamped `240–1600`). |
| `ShowSidebar` | `bool` | `true` | Enables the collapsible Thumbnails / Outline navigation sidebar. |
| `ShowToolbar` | `bool` | `true` | Displays the top navigation, layout, zoom, rotation, and search toolbar. |
| `Source` | `PdfSource?` | `null` | Descriptor of the PDF origin (file, bytes, stream, or URI) used for metadata and `DisplayName`. |
| `Width` | `float` | `920` | Viewer width in device-independent units (clamped `320–2400`). |
| `OnExternalLinkClick` | `Action<Uri>?` | `null` | Invoked when clicking an external link permitted by `PdfLinkPolicy` (`http`, `https`, `mailto`). |
| `OnPageChanged` | `Action<int>?` | `null` | Invoked with the new zero-based page index when navigating between pages. |
| `OnPasswordSubmit` | `Action<string>?` | `null` | Invoked with the entered password when submitting the `PasswordRequired` prompt. |
| `OnSelectionChanged` | `Action<string>?` | `null` | Invoked with `SelectedText` whenever text selection changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveMatchIndex` | `int` | `-1` | Read-only zero-based index of the active item in `SearchMatches`. |
| `CurrentFitMode` | `PdfFitMode` | `PdfFitMode.FitPage` | Read-only active viewport fit mode (`Custom`, `FitWidth`, or `FitPage`). |
| `CurrentLayoutMode` | `PdfLayoutMode` | `PdfLayoutMode.Single` | Read-only active page layout mode (`Single` or `Continuous`). |
| `CurrentPageIndex` | `int` | `0` | Read-only zero-based current page index. |
| `CurrentZoom` | `double` | `1` | Read-only active zoom factor (`0.25–4.0`). |
| `Outline` | `IReadOnlyList<PdfOutlineItem>` | `[]` | Read-only hierarchical table of contents extracted from `Document`. |
| `RotationDegrees` | `int` | `0` | Read-only clockwise page rotation in degrees (`0`, `90`, `180`, or `270`). |
| `SearchMatches` | `IReadOnlyList<PdfSearchMatch>` | `[]` | Read-only list of full-document search matches from the latest `SearchAsync` call. |
| `SelectedText` | `string` | `""` | Read-only text currently selected on the active page. |

## Supporting types

### `PdfDestination` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PageIndex` | `int` | `—` | Zero-based target page index inside the PDF document. |
| `PointInPage` | `Point?` | `—` | Optional target coordinates on the destination page. |

### `PdfDocument` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PageCount` | `int` | `—` | Total number of pages in the opened PDF document. |
| `Info` | `PdfDocumentInfo` | `—` | Document metadata record (title, author, subject, keywords, timestamps). |

### `PdfDocumentInfo` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string?` | `—` | Document title shown in the viewer toolbar when present. |
| `Author` | `string?` | `—` | Document author metadata string. |
| `Subject` | `string?` | `—` | Document subject summary string. |
| `Keywords` | `string?` | `—` | Document keywords string. |
| `Creator` | `string?` | `—` | Application that originally authored the content. |
| `Producer` | `string?` | `—` | PDF generator library or tool that produced the file. |
| `Created` | `DateTimeOffset?` | `—` | Document creation timestamp if recorded in metadata. |
| `Modified` | `DateTimeOffset?` | `—` | Last modification timestamp if recorded in metadata. |

### `PdfErrorKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `BackendUnavailable` | `0` | No PDF rendering backend is registered or available on the current platform. |
| `NotFound` | `1` | Target PDF file path or remote resource could not be found. |
| `Network` | `2` | Network transport failed while fetching a remote PDF source. |
| `Corrupt` | `3` | PDF header, cross-reference table, or stream structure is malformed. |
| `Unsupported` | `4` | PDF uses an unsupported encryption scheme or feature. |
| `PasswordRequired` | `5` | Document is encrypted and requires a password via `OnPasswordSubmit`. |
| `Aborted` | `6` | Loading operation was cancelled before completion. |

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
| `Title` | `string` | `—` | Bookmark or section heading shown in the Outline sidebar. |
| `Destination` | `PdfDestination?` | `—` | Target page and point jumped to when clicked. |
| `Children` | `IReadOnlyList<PdfOutlineItem>` | `—` | Nested child outline entries under this heading. |

### `PdfSearchMatch` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PageIndex` | `int` | `—` | Zero-based page index containing the match. |
| `Start` | `int` | `—` | Starting character offset within the page's extracted text. |
| `Length` | `int` | `—` | Matched substring length in characters. |
| `Rects` | `Rect[]` | `—` | Bounding highlight rectangles covering multi-line or single-line spans. |
| `Bounds` | `Rect` | `—` | Combined bounding rectangle enclosing the entire match. |

### `PdfSource` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `PdfSourceKind` | `—` | Origin classification (`File`, `Bytes`, `Stream`, or `Uri`). |
| `FilePath` | `string?` | `—` | Local file path when `Kind` is `File`. |
| `Bytes` | `ReadOnlyMemory<byte>` | `—` | In-memory PDF bytes when `Kind` is `Bytes`. |
| `OpenStream` | `Func<Stream>?` | `—` | Stream factory delegate invoked when `Kind` is `Stream`. |
| `Uri` | `Uri?` | `—` | Remote or resource URI when `Kind` is `Uri`. |
| `DisplayName` | `string?` | `—` | Fallback title displayed in the toolbar if `PdfDocumentInfo.Title` is absent. |

### `PdfSourceKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `File` | `0` | PDF opened from a local file system path. |
| `Bytes` | `1` | PDF loaded from an in-memory `ReadOnlyMemory<byte>` buffer. |
| `Stream` | `2` | PDF opened via a caller-supplied `Func<Stream>` delegate. |
| `Uri` | `3` | PDF addressed via an HTTP, HTTPS, or application resource `Uri`. |

## Related

- [Page viewer](/arc/page-viewer): Generic multi-page viewer for bitmaps and `IPageSource` renderers without PDF dependencies.
- [Image annotator](/arc/image-annotator): Document and image annotation workbench with OCR sync and watermark stamps.
- [Markdown](/arc/markdown): Reflowable rich prose and technical documentation renderer.
- [Terminal](/arc/terminal-view): High-performance VT100/xterm terminal emulator.

## Source

- `src/AwA.Arc.Pdf/Viewer/PdfViewer.cs`
- NuGet package: `AwAUI.Arc.Pdf`
