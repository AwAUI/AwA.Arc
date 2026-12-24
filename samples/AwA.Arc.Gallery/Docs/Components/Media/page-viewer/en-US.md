---
title: "Page viewer"
summary: "Multi-page document viewer with zoom, pagination, Single/Continuous layout and white paper."
---

<Demo name="Interactive PageViewer" />

## When to use

`PageViewer` — Multi-page document viewer with zoom, pagination, Single/Continuous layout and white paper.

- Use when you need multi-page document viewer with zoom, pagination, Single/Continuous layout and white paper.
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

### Declarative `.awaui` usage

```xml
<PageViewer Pages="@specPages" DefaultLayoutMode="PageLayoutMode.Continuous" ViewportHeight="420" />
```

## Examples

### 120-page virtualized continuous document

O(log n) cumulative-height layout and retained DrawingSurface virtualization materialize only the visible pages regardless of document length, keeping per-frame DOM rebuilds strictly at 0 during continuous scroll and zoom.

<Demo name="120-page virtualized continuous document" />

### Two-page spread & on-demand IPageSource

Side-by-side book spread layout backed by an LRU-cached IPageSource bitmap renderer with zero PaintSurface overhead.

<Demo name="Two-page spread & on-demand IPageSource" />

## Anatomy and states

`PageViewer` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Loading** (`IsLoading`): indicates asynchronous progress and prevents duplicate triggers while active.
- **Error / Invalid**: surfaces semantic danger styling and validation feedback without shifting surrounding layout.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |

## Responsive and performance notes

- **Responsive**: Multi-page document viewer with zoom, pagination, Single/Continuous layout and white paper.
- **Responsive**: Supports Single-page, Continuous-scroll, and Two-page spread layouts; Fit-Width / Fit-Height / Fit-Page / Actual-Size / custom Zoom (25%–400% default, configurable) with wheel-zoom about the pointer; page jump input and Prev/Next buttons; 0°/90°/180°/270° page rotation; crisp white paper sheets with realistic elevation shadows on a neutral canvas backdrop in both Light and Dark OKLCH themes; IPageSource / ImagePageSource and PageLayer overlays; and a retained DrawingSurface presenter with O(log n) viewport virtualization and byte-budgeted LRU render cache causing zero per-frame DOM rebuilds during continuous scroll & zoom.
- **Performance**: Supports Single-page, Continuous-scroll, and Two-page spread layouts; Fit-Width / Fit-Height / Fit-Page / Actual-Size / custom Zoom (25%–400% default, configurable) with wheel-zoom about the pointer; page jump input and Prev/Next buttons; 0°/90°/180°/270° page rotation; crisp white paper sheets with realistic elevation shadows on a neutral canvas backdrop in both Light and Dark OKLCH themes; IPageSource / ImagePageSource and PageLayer overlays; and a retained DrawingSurface presenter with O(log n) viewport virtualization and byte-budgeted LRU render cache causing zero per-frame DOM rebuilds during continuous scroll & zoom.

## API reference

Public properties and callbacks on `PageViewer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CurrentPage` | `int?` | `null` | Controlled zero-based current page index. |
| `DefaultFitMode` | `PageFitMode` | `PageFitMode.None` | Initial uncontrolled fit mode (default None). |
| `DefaultInteractionMode` | `PageInteractionMode` | `PageInteractionMode.Select` | Initial uncontrolled interaction mode (default Select). |
| `DefaultLayoutMode` | `PageLayoutMode` | `PageLayoutMode.Single` | Initial uncontrolled layout mode (default Single). |
| `DefaultPage` | `int` | `0` | Initial uncontrolled zero-based page index. |
| `DefaultRotation` | `int` | `0` | Initial uncontrolled page rotation in degrees (default 0). |
| `DefaultZoom` | `double` | `1` | Initial uncontrolled zoom factor (default 1.0). |
| `EnableProgressiveThumbnails` | `bool` | `false` | Enables progressive downsampled thumbnail caching before full-resolution page renders. |
| `ErrorMessage` | `string?` | `null` | Optional error message shown as an accessible error state with retry action. |
| `FitMode` | `PageFitMode?` | `null` | Controlled fit mode (None, Width, Height, or Page). |
| `InteractionMode` | `PageInteractionMode?` | `Select` | Select (dispatches to PageLayers) or Pan (hand drag scrolling). |
| `LayoutMode` | `PageLayoutMode?` | `null` | Controlled layout mode (Single, Continuous, or TwoPage). |
| `MaxZoom` | `double` | `4` | Largest allowed zoom factor (default 4.0 = 400%). |
| `MinZoom` | `double` | `0.25` | Smallest allowed zoom factor (default 0.25 = 25%). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides global motion level (Full, Reduced, Off). |
| `PageSource` | `IPageSource?` | `null` | On-demand asynchronous page renderer with LRU byte-budgeted caching (takes precedence over Pages). |
| `RenderCacheBytes` | `long` | `192 MB` | LRU rendered bitmap cache byte budget (never evicts visible pages). |
| `Rotation` | `int?` | `null` | Controlled page rotation in degrees (0, 90, 180, or 270). |
| `ShowRotationControls` | `bool` | `true` | Shows rotate CCW / CW buttons in the toolbar (default true). |
| `ShowToolbar` | `bool` | `true` | Shows the top viewer toolbar (default true). |
| `ThumbnailMaxDimension` | `int` | `256` | Maximum pixel dimension for progressive thumbnails (default 256). |
| `ViewportHeight` | `float` | `380` | Viewport height in logical pixels (default 380). |
| `Zoom` | `double?` | `null` | Controlled zoom factor (1.0 = 100%, clamped to [MinZoom, MaxZoom]). |
| `ItemsSource` | `IEnumerable?` | `null` | Collection of Bitmaps, PageImages, or PageViewerPages wrapped in ImagePageSource. |
| `Pages` | `IReadOnlyList<PageViewerPage>` | `[]` | Declarative document pages with Width, Height, Title, Content, or Bitmap Image. |
| `ContentOverlay` | `Node?` | `null` | Optional floating overlay placed above the viewport. |
| `LeadingPane` | `Node?` | `null` | Optional side panel to the left of the page viewport. |
| `ToolbarEnd` | `Node?` | `null` | Optional content at the right end of the toolbar. |
| `ToolbarStart` | `Node?` | `null` | Optional content at the left end of the toolbar. |
| `CurrentPageChanged` | `Action<int>?` | `null` | Invoked when the current page changes. |
| `FitModeChanged` | `Action<PageFitMode>?` | `null` | Invoked when fit mode changes. |
| `InteractionModeChanged` | `Action<PageInteractionMode>?` | `null` | Invoked when interaction mode changes. |
| `LayoutModeChanged` | `Action<PageLayoutMode>?` | `null` | Invoked when layout mode changes. |
| `OnPageChanged` | `Action<PageChangedEventArgs>?` | `null` | Optional rich page-change event with old and new page indices. |
| `OnReady` | `Action<PageViewer>?` | `null` | Invoked once on mount with this PageViewer instance for imperative control. |
| `OnRetry` | `Action?` | `null` | Optional callback invoked when clicking Retry on the error banner. |
| `RotationChanged` | `Action<int>?` | `null` | Invoked when rotation changes. |
| `ThumbnailLoader` | `Func<int, PixelSize, CancellationToken, ValueTask<PageImage>>?` | `null` | Optional custom thumbnail loader hook cached inside the scheduler's LRU budget. |
| `ZoomChanged` | `Action<double>?` | `null` | Invoked when zoom changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the outer container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActivePage` | `int` | `not extracted` | Read-only active page state exposed by the component. |
| `ActiveRotation` | `int` | `not extracted` | Read-only active rotation state exposed by the component. |
| `ActiveZoom` | `double` | `not extracted` | Read-only active zoom state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Number of times Build has executed (verifies 0 per-frame DOM rebuilds). |
| `DisplayZoom` | `double` | `not extracted` | Read-only display zoom state exposed by the component. |
| `FailedPageCount` | `int` | `not extracted` | Read-only failed page count state exposed by the component. |
| `HasError` | `bool` | `not extracted` | Read-only has error state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | Read-only is animating state exposed by the component. |
| `IsLoading` | `bool` | `not extracted` | Shows the component's loading state and suppresses normal activation while loading. |
| `IsPanning` | `bool` | `not extracted` | Read-only is panning state exposed by the component. |
| `LastPaintedPageCount` | `int` | `not extracted` | Read-only last painted page count state exposed by the component. |
| `Layers` | `IReadOnlyList<PageLayer>` | `not extracted` | Read-only layers state exposed by the component. |
| `LayoutEngine` | `PageLayoutEngine` | `not extracted` | Read-only layout engine state exposed by the component. |
| `MaterializedOverlayCount` | `int` | `not extracted` | Number of materialized virtualized page overlay slots in the last build. |
| `PageCount` | `int` | `not extracted` | Read-only page count state exposed by the component. |
| `PaintCount` | `int` | `not extracted` | Number of times the retained DrawingSurface has painted. |
| `RenderScheduler` | `PageRenderScheduler` | `not extracted` | Read-only render scheduler state exposed by the component. |
| `ScrollOffset` | `Point` | `not extracted` | Read-only scroll offset state exposed by the component. |
| `VisibleRange` | `ValueTuple<int, int>` | `not extracted` | Read-only visible range state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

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

### `PageRenderScheduler` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `SettleDelay` | `TimeSpan` | `—` | Settle delay before requesting sharper bitmaps after zoom/detail-scroll stops (default 120 ms). |
| `EnableProgressiveThumbnails` | `bool` | `—` | When true (or when ThumbnailLoader is set), fetches low-res progressive thumbnails before full-res pages. |
| `ThumbnailMaxDimension` | `int` | `—` | Maximum pixel dimension for progressive downsampled thumbnails (default 256). |
| `ThumbnailLoader` | `Func<int, PixelSize, CancellationToken, ValueTask<PageImage>>?` | `—` | Optional custom progressive thumbnail loader hook invoked before full page renders. |
| `HasError` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `FailedPageCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `LastErrorMessage` | `string?` | `—` | Text data supplied by the consuming application. |
| `IsLoading` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `CachedBytes` | `long` | `—` | Numeric value supplied by the consuming application. |
| `CachedCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `RunningCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `QueuedCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `CompletedRenderCount` | `int` | `—` | Total completed renders for diagnostics/testing. |
| `Budget` | `long` | `—` | Byte budget for owned bitmaps in the LRU cache. |

### `PageViewerPage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string?` | `—` | Display title shown in the UI. |
| `Width` | `float` | `—` | Pages fill the viewport width (widest page/spread in continuous/two-page, current page in single). |
| `Height` | `float` | `—` | Pages fill the viewport height (tallest page in continuous/two-page, current page in single). |
| `Content` | `Node?` | `—` | Structured data supplied by the consuming application. |
| `Image` | `Bitmap?` | `—` | Structured data supplied by the consuming application. |

## Related

- [Carousel](/arc/carousel): Slide deck viewport with prev/next arrows, keyboard navigation and dot indicators.
- [Image compare](/arc/image-compare): Interactive draggable before/after split comparison frame.
- [Image annotator](/arc/image-annotator): Document/image annotation workspace with rectangle, polygon and point tools, undo/redo, JSON export, OCR sync and StampWatermarkLayer.
- [QR code](/arc/qr-code): Zero-dependency ISO/IEC 18004 QR Code (Versions 1-40) with custom shapes, payloads, status overlays and SVG export.
- [Barcode](/arc/barcode): Zero-dependency 1D linear barcode renderer (Code 128, Code 39, EAN-13/8, UPC-A, ITF, Codabar) with SVG and PNG export.

## Source

- `src/AwA.Arc.Extras/Media/PageViewer.cs`
- NuGet package: `AwAUI.Arc`
