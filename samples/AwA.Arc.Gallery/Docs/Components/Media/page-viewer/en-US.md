---
title: "Page viewer"
summary: "Virtualized multi-page document and image viewer with Single, Continuous, and TwoPage spread layouts, pointer-anchored zoom, rotation, IPageSource rendering, and PageLayer overlays."
---

<Demo name="Interactive PageViewer" />

## When to use

`PageViewer` renders multi-page documents and image sets on a retained `DrawingSurface` with `O(log n)` viewport virtualization and a byte-budgeted LRU render cache (`192 MB` default), keeping per-frame DOM rebuilds at zero during continuous scrolling, panning, and zooming. Pages render as crisp white paper sheets with elevation shadows in both light and dark themes.

- **Scanned contracts, invoices, and archival records**: inspect multi-page document sets with page jump inputs, `0°/90°/180°/270°` rotation, and pointer-anchored wheel zoom (`25%–400%` by default).
- **Publishing proofs and book spreads**: switch `LayoutMode` to `PageLayoutMode.TwoPage` to inspect facing pages side by side with `FitMode` (`Width`, `Height`, `Page`, or `None`).
- **Large server- or worker-rendered reports**: implement `IPageSource` so only visible pages and their immediate neighbors are rendered asynchronously on demand, with optional `EnableProgressiveThumbnails` previews.
- **Custom interactive overlays**: attach `PageLayer` subclasses (`AddLayer` / `RemoveLayer`) for marks, stamps (`StampWatermarkLayer`), or annotations (`ImageAnnotationLayer`).

## When not to use

- **Reading a PDF file with outline, text search, selection, and password prompts**: use [PDF viewer](/arc/pdf-viewer) from `AwAUI.Arc.Pdf`.
- **Annotating documents with rectangle/polygon tools and OCR sync out of the box**: use [Image annotator](/arc/image-annotator).
- **Browsing a short horizontal deck of peer cards**: use [Carousel](/arc/carousel).
- **Comparing two aligned versions of one image**: use [Image compare](/arc/image-compare).
- **Reflowing prose documents**: use [Markdown](/arc/markdown) instead of fixed-aspect paper pages.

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

<PageViewer Pages="@_specPages"
            DefaultLayoutMode="PageLayoutMode.Continuous"
            DefaultFitMode="PageFitMode.Width"
            ViewportHeight="420"
            ShowToolbar="true"
            ShowRotationControls="true" />
```

### Programmatic C# and `IPageSource` usage

Supply `Pages`, `ItemsSource` (bitmaps or `PageImage` items), or an `IPageSource` implementation for on-demand asynchronous rendering:

```csharp
using AwA.Arc;

var viewer = new PageViewer
{
    PageSource = new ReportPageSource(),
    DefaultLayoutMode = PageLayoutMode.TwoPage,
    DefaultFitMode = PageFitMode.Page,
    EnableProgressiveThumbnails = true,
    ViewportHeight = 460f,
    OnPageChanged = e => Console.WriteLine($"Page {e.OldIndex + 1} -> {e.NewIndex + 1}"),
    OnReady = ctrl =>
    {
        ctrl.AddLayer(new StampWatermarkLayer());
        ctrl.GoToPage(2);
    },
};
```

## Examples

### 120-page virtualized continuous document

`O(log n)` cumulative-height layout and retained `DrawingSurface` virtualization materialize only the visible pages regardless of document length, keeping per-frame DOM rebuilds strictly at `0` during continuous scroll and zoom.

<Demo name="120-page virtualized continuous document" />

### Two-page spread & on-demand IPageSource

Side-by-side book spread layout (`PageLayoutMode.TwoPage`) backed by an LRU-cached `IPageSource` bitmap renderer with progressive thumbnails and zero `PaintSurface` overhead.

<Demo name="Two-page spread & on-demand IPageSource" />

### Anatomy and states

1. **Toolbar (`ShowToolbar`)**: displays previous/next page buttons, direct page jump input, total page count, layout mode toggles (`Single`, `Continuous`, `TwoPage`), zoom out / preset menu / zoom in, fit mode selector, `Select` vs `Pan` interaction toggle, and optional CCW/CW rotation controls (`ShowRotationControls`). Customize the ends with `ToolbarStart` and `ToolbarEnd`.
2. **Paper canvas**: neutral backdrop (`bg-surface-muted`) rendering white paper sheets with elevation shadows in both light and dark themes.
3. **Overlay slots**: optional `LeadingPane` beside the viewport and floating `ContentOverlay` above it, plus custom `PageLayer` renderers clipped per page.
4. **Loading & error states**: `IsLoading` surfaces progressive progress, while `ErrorMessage` renders an accessible banner with a **Retry** action wired to `OnRetry`.

### Composition and shell properties

`PageViewer` merges `Class` onto the outer container and forwards unmatched attributes through `Rest`. All primary modes (`CurrentPage`, `Zoom`, `LayoutMode`, `FitMode`, `InteractionMode`, `Rotation`) support both controlled (`Prop` + `PropChanged`) and uncontrolled (`DefaultProp`) patterns, plus imperative methods via `OnReady` (`GoToPage`, `NextPage`, `PreviousPage`, `ZoomIn`, `ZoomOut`, `ResetZoom`, `ZoomBy`, `SetFitMode`, `RotateClockwise`, `RotateCounterClockwise`, `ScrollIntoView`, `PageHitTest`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Spring scroll and zoom**: toolbar zoom steps, `GoToPage`, and `ScrollIntoView` animate smoothly via `UIClock` when `ArcThemeManager.MotionLevel` (or the per-viewer `MotionLevel` override) is `Full`.
- **Direct wheel and pinch tracking**: wheel zoom about the pointer tracks immediately without lag, and sharper `IPageSource` bitmaps settle after the `120 ms` scheduler settle delay without flickering.
- **Reduced / Off motion**: switches zoom and page jumps immediately without spring travel.

## Accessibility and keyboard

- **Contrast and focus**: toolbar buttons and inputs preserve OKLCH contrast across Light and Dark themes with visible focus rings; provide a descriptive `aria-label` via `Rest` when presenting a named document.
- **Keyboard shortcuts**: focus the viewport to pan, turn pages, zoom, and rotate without touching the mouse.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowUp` / `ArrowDown` | Scrolls vertically by `PageViewerTokens.ArrowKeyStep`. |
| `ArrowLeft` / `ArrowRight` | Turns pages in `Single` layout, or scrolls horizontally in `Continuous` / `TwoPage` layouts. |
| `PageUp` / `PageDown` | Scrolls one viewport height, or steps to the previous/next page in `Single` layout. |
| `Home` / `End` | Jumps to the first or last page. |
| `+` / `=` / `-` / `0` | Zooms in, zooms out, or resets zoom to `100%` (also works with `Ctrl`/`Cmd`). |
| `R` / `Shift+R` | Rotates the pages clockwise or counter-clockwise by `90°`. |
| Hold `Space` + Drag | Temporarily switches pointer dragging to pan mode regardless of `InteractionMode`. |

## Responsive and performance notes

- **Zero DOM rebuilds during scroll/zoom**: continuous scrolling, panning, and zooming mutate plain viewport fields and repaint only the retained `DrawingSurface`, keeping `BuildCount` unchanged.
- **Byte-budgeted LRU cache**: `PageRenderScheduler` enforces `RenderCacheBytes` (`192 MB` default) while guaranteeing visible pages are never evicted.

## API reference

Public properties and callbacks on `PageViewer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CurrentPage` | `int?` | `null` | Controlled zero-based current page index. |
| `DefaultFitMode` | `PageFitMode` | `PageFitMode.None` | Initial fit mode when `FitMode` is uncontrolled. |
| `DefaultInteractionMode` | `PageInteractionMode` | `PageInteractionMode.Select` | Initial pointer interaction mode (`Select` or `Pan`) when uncontrolled. |
| `DefaultLayoutMode` | `PageLayoutMode` | `PageLayoutMode.Single` | Initial layout mode (`Single`, `Continuous`, or `TwoPage`) when uncontrolled. |
| `DefaultPage` | `int` | `0` | Initial zero-based page index when `CurrentPage` is uncontrolled. |
| `DefaultRotation` | `int` | `0` | Initial page rotation in degrees (`0`, `90`, `180`, or `270`) when uncontrolled. |
| `DefaultZoom` | `double` | `1` | Initial zoom factor (`1.0 = 100%`) when `Zoom` is uncontrolled. |
| `EnableProgressiveThumbnails` | `bool` | `false` | Fetches downsampled progressive thumbnails before full-resolution page bitmaps arrive. |
| `ErrorMessage` | `string?` | `null` | Optional error message displayed in a banner with a retry trigger. |
| `FitMode` | `PageFitMode?` | `null` | Controlled fit mode (`None`, `Width`, `Height`, or `Page`). |
| `InteractionMode` | `PageInteractionMode?` | `null` | Controlled pointer interaction mode (`Select` dispatches to `PageLayer`; `Pan` drags the viewport). |
| `LayoutMode` | `PageLayoutMode?` | `null` | Controlled layout mode (`Single`, `Continuous`, or `TwoPage`). |
| `MaxZoom` | `double` | `4` | Maximum allowed zoom factor (`4.0 = 400%`). |
| `MinZoom` | `double` | `0.25` | Minimum allowed zoom factor (`0.25 = 25%`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance override for `ArcThemeManager.MotionLevel`. |
| `PageSource` | `IPageSource?` | `null` | On-demand asynchronous page renderer with LRU caching (takes precedence over `ItemsSource` and `Pages`). |
| `RenderCacheBytes` | `long` | `192 MB` | Byte budget for cached page bitmaps (visible pages are never evicted). |
| `Rotation` | `int?` | `null` | Controlled page rotation in degrees (`0`, `90`, `180`, or `270`). |
| `ShowRotationControls` | `bool` | `true` | Shows rotate CCW and CW buttons in the toolbar. |
| `ShowToolbar` | `bool` | `true` | Shows or hides the top viewer toolbar. |
| `ThumbnailMaxDimension` | `int` | `256` | Maximum pixel dimension for progressive thumbnails. |
| `ViewportHeight` | `float` | `380` | Viewport height in device-independent units. |
| `Zoom` | `double?` | `null` | Controlled zoom factor clamped to `[MinZoom, MaxZoom]`. |
| `ItemsSource` | `IEnumerable?` | `null` | Collection of `Bitmap`, `PageImage`, or `PageViewerPage` items wrapped in `ImagePageSource`. |
| `Pages` | `IReadOnlyList<PageViewerPage>` | `[]` | Declarative document pages with dimensions, title, `Content`, or `Bitmap` image. |
| `ContentOverlay` | `Node?` | `null` | Optional floating overlay positioned above the page viewport. |
| `LeadingPane` | `Node?` | `null` | Optional side panel rendered to the left of the page viewport. |
| `ToolbarEnd` | `Node?` | `null` | Optional custom node placed at the trailing end of the toolbar. |
| `ToolbarStart` | `Node?` | `null` | Optional custom node placed at the leading start of the toolbar. |
| `CurrentPageChanged` | `Action<int>?` | `null` | Invoked when the zero-based current page index changes. |
| `FitModeChanged` | `Action<PageFitMode>?` | `null` | Invoked when `FitMode` changes. |
| `InteractionModeChanged` | `Action<PageInteractionMode>?` | `null` | Invoked when `InteractionMode` changes. |
| `LayoutModeChanged` | `Action<PageLayoutMode>?` | `null` | Invoked when `LayoutMode` changes. |
| `OnPageChanged` | `Action<PageChangedEventArgs>?` | `null` | Rich page-change callback providing both `OldIndex` and `NewIndex`. |
| `OnReady` | `Action<PageViewer>?` | `null` | Invoked once on mount with this `PageViewer` instance for imperative calls. |
| `OnRetry` | `Action?` | `null` | Callback invoked when clicking Retry on the error banner. |
| `RotationChanged` | `Action<int>?` | `null` | Invoked when page rotation changes. |
| `ThumbnailLoader` | `Func<int, PixelSize, CancellationToken, ValueTask<PageImage>>?` | `null` | Custom progressive thumbnail loader cached inside the scheduler's LRU budget. |
| `ZoomChanged` | `Action<double>?` | `null` | Invoked when the zoom factor changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the outer container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActivePage` | `int` | `0` | Read-only active zero-based page index. |
| `ActiveRotation` | `int` | `0` | Read-only active page rotation in degrees. |
| `ActiveZoom` | `double` | `1` | Read-only target zoom factor. |
| `BuildCount` | `int` | `0` | Read-only number of `Build()` calls (verifies zero per-frame rebuilds during scroll/zoom). |
| `DisplayZoom` | `double` | `1` | Read-only current interpolated display zoom factor. |
| `FailedPageCount` | `int` | `0` | Read-only count of pages whose `IPageSource` render failed. |
| `HasError` | `bool` | `false` | Read-only flag indicating an explicit `ErrorMessage` or scheduler failure. |
| `IsAnimating` | `bool` | `false` | Read-only flag indicating whether a zoom or scroll spring is currently active. |
| `IsLoading` | `bool` | `false` | Read-only flag indicating pending asynchronous page renders. |
| `IsPanning` | `bool` | `false` | Read-only flag indicating an active pointer pan drag. |
| `LastPaintedPageCount` | `int` | `0` | Read-only count of pages drawn in the most recent `DrawingSurface` paint pass. |
| `Layers` | `IReadOnlyList<PageLayer>` | `[]` | Read-only list of attached `PageLayer` overlays. |
| `LayoutEngine` | `PageLayoutEngine` | `—` | Read-only layout engine computing page and spread coordinates. |
| `MaterializedOverlayCount` | `int` | `0` | Read-only count of materialized virtualized page content slots in the last build. |
| `PageCount` | `int` | `0` | Read-only total number of pages in the active document source. |
| `PaintCount` | `int` | `0` | Read-only count of retained `DrawingSurface` paint passes. |
| `RenderScheduler` | `PageRenderScheduler` | `—` | Read-only scheduler coordinating asynchronous rendering and LRU eviction. |
| `ScrollOffset` | `Point` | `(0, 0)` | Read-only current scroll offset in logical canvas coordinates. |
| `VisibleRange` | `(int First, int Last)` | `(-1, -1)` | Read-only inclusive index range of pages currently visible in the viewport. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades without scale or stretch springs. |
| `Off` | `2` | Instant transitions with motion animations disabled. |

### `PageChangedEventArgs` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldIndex` | `int` | `—` | Zero-based index of the previously active page. |
| `NewIndex` | `int` | `—` | Zero-based index of the newly active page. |

### `PageFitMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Keeps the explicit zoom factor without auto-fitting. |
| `Width` | `1` | Fits pages to the viewport width (widest page/spread in continuous/two-page, current page in single). |
| `Height` | `2` | Fits pages to the viewport height (tallest page in continuous/two-page, current page in single). |
| `Page` | `3` | Fits a whole page or two-page spread inside the viewport. |

### `PageImage` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Bitmap` | `Bitmap` | `—` | Rendered bitmap pixels for the page. |
| `OwnsBitmap` | `bool` | `—` | When `true`, `PageViewer` disposes `Bitmap` when evicted from the LRU cache. |

### `PageInteractionMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Select` | `0` | Pointer drags pass through to attached `PageLayer` overlays. |
| `Pan` | `1` | Pointer drags pan the page canvas. |

### `PageLayer` (class)

Abstract overlay class for per-page custom vector drawing (`Render`), pointer input (`OnPointerPressed`, `OnPointerMoved`, `OnPointerReleased`), cursor resolution, and invalidation.

### `PageLayoutMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Single` | `0` | Shows only the current page; navigation swaps pages. |
| `Continuous` | `1` | Stacks all pages in a single vertical scrolling column. |
| `TwoPage` | `2` | Pairs two pages side by side per spread row in a vertical scrolling column. |

### `PageRenderScheduler` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `SettleDelay` | `TimeSpan` | `120 ms` | Delay before requesting sharper bitmaps after zoom or fast scrolling settles. |
| `EnableProgressiveThumbnails` | `bool` | `false` | Fetches low-resolution thumbnails before full-resolution page renders when enabled. |
| `ThumbnailMaxDimension` | `int` | `256` | Maximum pixel dimension for progressive thumbnails. |
| `ThumbnailLoader` | `Func<int, PixelSize, CancellationToken, ValueTask<PageImage>>?` | `null` | Optional custom thumbnail loader cached under the LRU budget. |
| `HasError` | `bool` | `false` | True when one or more page renders failed. |
| `FailedPageCount` | `int` | `0` | Total number of pages currently in a failed render state. |
| `LastErrorMessage` | `string?` | `null` | Error message captured from the most recent failed render. |
| `IsLoading` | `bool` | `false` | True while asynchronous page renders are actively running or queued. |
| `CachedBytes` | `long` | `0` | Total bytes currently held in the owned bitmap LRU cache. |
| `CachedCount` | `int` | `0` | Number of page bitmaps currently cached. |
| `RunningCount` | `int` | `0` | Number of in-flight render tasks. |
| `QueuedCount` | `int` | `0` | Number of queued render requests waiting for execution. |
| `CompletedRenderCount` | `int` | `0` | Total completed page renders for diagnostics and testing. |
| `Budget` | `long` | `192 MB` | Maximum byte budget for owned bitmaps in the LRU cache. |

### `PageViewerPage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier for the page. |
| `Title` | `string?` | `—` | Optional display title for the page. |
| `Width` | `float` | `—` | Page width in page-space DIPs at 100% zoom. |
| `Height` | `float` | `—` | Page height in page-space DIPs at 100% zoom. |
| `Content` | `Node?` | `—` | Optional declarative AwAUI node content rendered on the page sheet. |
| `Image` | `Bitmap?` | `—` | Optional preloaded bitmap image rendered on the page sheet. |

## Related

- [PDF viewer](/arc/pdf-viewer): Full PDF viewer adding thumbnails, outline navigation, search, text selection, and password prompts.
- [Image annotator](/arc/image-annotator): Document/image annotation workbench built on `PageViewer` with OCR sync and watermark layers.
- [Carousel](/arc/carousel): Horizontal slide deck for browsing a short row of peer cards.
- [Image compare](/arc/image-compare): Draggable split frame comparing two aligned visuals.

## Source

- `src/AwA.Arc.Extras/Media/PageViewer.cs`
- NuGet package: `AwAUI.Arc`
