---
title: "Lightbox gallery"
summary: "Responsive thumbnail grid opening into a full-viewport zoomable lightbox with shared-element crop flight, rotation, and swipe navigation."
---

<Demo name="LightboxGallery" />

## When to use

`LightboxGallery` displays a collection of photographs as a responsive grid of uniform tiles and opens any chosen tile into a full-viewport lightbox dialog. On open, the tile flies out of its cropped frame into the full uncropped photograph on a dark backdrop-blurred scrim; on close, it shrinks back into whichever photo's tile is currently on screen. Inside the lightbox, users can step between photos via arrows, keyboard, or horizontal swipes, zoom around the pointer via scroll wheel, pinch, double-click, or toolbar controls (`MaxZoom`), rotate in 90° increments, or pull up/down to dismiss.

- **Albums and trip galleries**: large sets of photos meant to be browsed together and inspected one by one at full size.
- **Portfolios and design showcases**: work that deserves unobstructed, full-viewport viewing with optional caption details.
- **Ticket, listing, and message attachments**: visual evidence or product shots anchored cleanly in a compact tile grid.

## When not to use

- **One product with several angles**: e-commerce product pages need thumbnails beside pricing and variant selectors; use [Product gallery](/arc/product-gallery).
- **Mixed-aspect photo walls**: when photos should retain their natural portrait/landscape shapes inside the grid itself, use [Photo grid](/arc/photo-grid).
- **Multi-page documents and scans**: paginated PDFs or reports need page fitting and continuous reading controls; use [Page viewer](/arc/page-viewer).

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and special visuals controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<LightboxGallery Label="Walking trip photos"
                 MaxWidth="640"
                 MinTileWidth="140"
                 TileAspectRatio="1"
                 Spacing="8"
                 MaxZoom="4"
                 ShowFilmstrip="true"
                 Images="@photos" />
```

### C#

```csharp
using AwA.Arc.Special;

var photos = new[]
{
    new LightboxGalleryImage
    {
        Id = "ridge",
        Title = "Dawn ridge",
        Caption = "First light on the ridge, from the hut at 2,100 m",
        AspectRatio = 1.5,
        SceneIndex = 0,
    },
    new LightboxGalleryImage
    {
        Id = "harbour",
        Title = "Harbour dusk",
        Caption = "Boats coming home as the harbour lights come on",
        AspectRatio = 0.75,
        SceneIndex = 1,
    },
};

LightboxGallery? galleryRef = null;
var gallery = new LightboxGallery
{
    Label = "Walking trip photos",
    Columns = 4,
    MaxWidth = 640,
    MaxZoom = 6.0,
    Images = photos,
    OnReady = g => galleryRef = g,
    OnOpenIndexChanged = (idx, img) => Console.WriteLine(idx < 0 ? "Closed" : $"Viewing #{idx}: {img?.Title}"),
    OnZoomChanged = zoomed => Console.WriteLine($"Zoomed: {zoomed}"),
};

// Imperative control via OnReady reference:
// galleryRef?.Open(0);
```

### Grid tiles and filmstrip

When `Columns` is `0` (the default), the grid fits as many columns as `MinTileWidth` (`160`) allows within `MaxWidth`; set a positive `Columns` count to lock the column layout. `TileAspectRatio` (`1.0` square by default, or `1.5` for 3:2 wide tiles) crops only the grid tile, while the lightbox displays each photo uncropped at its `AspectRatio`. Set `ShowFilmstrip = true` to display a thumbnail strip along the bottom bar inside the lightbox, or `ReduceTransparency = true` to disable backdrop blur behind the dark scrim.

### Imperative and controlled opening

Bind `OpenIndex` (`-1` when closed) for controlled state, or leave it `null` and start from `DefaultOpenIndex` (`-1`). Use `OnReady` to capture the mounted instance and call `Open(index)`, `Close()`, `ZoomBy(factor)`, `ResetZoom()`, `RotateClockwise()`, `RotateCounterClockwise()`, or `ResetRotation()`. Read-only properties `Count`, `CurrentOpenIndex`, `IsOpen`, `IsZoomed`, and `RotationDegrees` expose live status.

### Best practices

- Supply `Caption` or `Description` on every `LightboxGalleryImage` so assistive technology announces meaningful context for each tile.
- Provide `AspectRatio` when known so the lightbox frames the photo accurately before a full-resolution `Source` bitmap finishes decoding.
- Supply lighter `Thumbnail` bitmaps for large grids so scrolling stays responsive before a user opens full-size artwork.
- Avoid placing nested interactive controls inside tiles; each tile acts as a single button opening the lightbox.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Shared-element crop flight**: Opening morphs the tile into the centered lightbox on a critically damped spring (`0.46 s`), recalculating the crop per frame so the photo uncrops smoothly without stretching while corners melt to square. Closing flies the active photo back into its matching tile (`0.4 s`).
- **Swipe, zoom, and pull-to-dismiss**: Horizontal swipes carry momentum with rubber-band ends; wheel, double-click, and toolbar zoom anchor around the pointer; vertical drags scale down and clear the backdrop to dismiss past `18%` height or `700 px/s`.
- **Deterministic timing**: Uses AwAUI's `UIClock` on `DrawingSurface` with zero per-frame DOM rebuilds, honoring `ArcThemeManager.MotionLevel` (or per-instance `MotionLevel`): **Full** plays all springs, **Reduced** uses short `160 ms` crossfades without spatial flight, and **Off** snaps immediately.

## Accessibility and keyboard

- The tile grid exposes `role="list"` with `aria-label` from `Label`, and each tile exposes `role="listitem"` with an `aria-label` formatted via `ImageNameFormat` (for example `"Photo 3 of 12"`).
- The open lightbox exposes `role="dialog"`, `aria-modal="true"`, `aria-labelledby`, and optional `aria-describedby` pointing to the caption, trapping focus inside the dialog and returning focus to the current photo's tile on close.
- Toolbar buttons use `CloseLabel`, `PreviousLabel`, `NextLabel`, `ZoomInLabel`, `ZoomOutLabel`, `RotateLeftLabel`, and `RotateRightLabel`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown` | Moves focus between grid tiles when closed; steps photos (or pans when zoomed) inside the lightbox. |
| `Enter` / `Space` | Opens the lightbox on the focused grid tile. |
| `+` / `-` / `0` | Zooms in, zooms out, or resets zoom to `1×` inside the lightbox. |
| `r` / `Shift+R` | Rotates clockwise or counter-clockwise by `90°`. |
| `Home` / `End` | Jumps to the first or last tile/photo. |
| `Escape` | Closes the active lightbox and restores focus to its tile. |

## API reference

Public properties, methods, and callbacks on `LightboxGallery`:

| Property / Method | Type | Default | Description |
| --- | --- | --- | --- |
| `Images` | `IReadOnlyList<LightboxGalleryImage>?` | `null` | Photographs to display; defaults to twelve built-in landscape scenes when null. |
| `OpenIndex` | `int?` | `null` | Controlled index of the open photo (`-1` when closed); null uses internal state. |
| `DefaultOpenIndex` | `int` | `-1` | Initial open photo index when uncontrolled. |
| `Columns` | `int` | `0` | Fixed column count; `0` fits as many columns as `MinTileWidth` permits. |
| `MinTileWidth` | `double` | `160` | Minimum tile width in px before responsive column wrapping drops a column. |
| `TileAspectRatio` | `double` | `1` | Tile width divided by height (`1.0` square, `1.5` for 3:2 wide tiles). |
| `Spacing` | `double` | `8` | Gap between grid tiles in px. |
| `MaxWidth` | `double?` | `null` | Optional maximum width of the tile grid container in px. |
| `MaxZoom` | `double` | `4` | Maximum zoom multiple of the fitted photo size (clamped `1..16`). |
| `ShowFilmstrip` | `bool` | `false` | Displays a thumbnail filmstrip in the lightbox bottom bar. |
| `Backdrop` | `Color?` | `null` | Optional custom lightbox backdrop color; null uses `#F00B0B0D`. |
| `ReduceTransparency` | `bool` | `false` | Disables backdrop blur behind the dark lightbox scrim. |
| `Label` | `string` | `"Photos"` | Accessible name (`aria-label`) of the grid and lightbox dialog. |
| `ImageNameFormat` | `string` | `"Photo {0} of {1}"` | Position format string (`{0}` = 1-based index, `{1}` = total count). |
| `CloseLabel` / `PreviousLabel` / `NextLabel` | `string` | `"Close"` / `"Previous photo"` / `"Next photo"` | Accessible labels for lightbox close and navigation buttons. |
| `ZoomInLabel` / `ZoomOutLabel` | `string` | `"Zoom in"` / `"Zoom out"` | Accessible labels for zoom toolbar buttons. |
| `RotateLeftLabel` / `RotateRightLabel` | `string` | `"Rotate counter-clockwise"` / `"Rotate clockwise"` | Accessible labels for rotation toolbar buttons. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override; null reads `ArcThemeManager`. |
| `OnOpenIndexChanged` | `Action<int, LightboxGalleryImage>?` | `null` | Invoked when the open index changes (`-1` and `null` when closed). |
| `OnZoomChanged` | `Action<bool>?` | `null` | Invoked when zoom state toggles between `1×` and zoomed in. |
| `OnReady` | `Action<LightboxGallery>?` | `null` | Invoked with the mounted instance for imperative control. |
| `Count` / `CurrentOpenIndex` / `IsOpen` / `IsZoomed` / `RotationDegrees` | `int` / `bool` | `—` | Read-only properties exposing item count, open index, open/zoom state, and rotation angle. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Open(index)` / `Close()` | `void` | `—` | Imperatively opens the lightbox at `index` or closes it. |
| `ZoomBy(factor)` / `ResetZoom()` | `void` | `—` | Zooms relative to current scale or resets to `1×` fitted view. |
| `RotateClockwise()` / `RotateCounterClockwise()` / `ResetRotation()` | `void` | `—` | Rotates the active photo in `90°` increments or resets to `0°`. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Plays full spring physics, shared-element flights, and continuous transitions. |
| `Reduced` | `1` | Replaces spatial movement and spring flights with brief crossfades. |
| `Off` | `2` | Disables motion and snaps immediately to the target state. |

### `LightboxGalleryImage` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | Stable identifier for the photo entry. |
| `Title` | `string` | `""` | Short title of the photograph. |
| `Caption` | `string?` | `null` | Caption displayed beneath the photo in the lightbox. |
| `Description` | `string?` | `null` | Accessible description read by assistive technology; falls back to `Caption` or `Title`. |
| `Source` | `Bitmap?` | `null` | Full-resolution bitmap shown in the lightbox. |
| `Thumbnail` | `Bitmap?` | `null` | Optional smaller bitmap for grid tiles; falls back to `Source` when null. |
| `Painter` | `Action<DrawingContext, Rect>?` | `null` | Optional custom vector painter invoked when `Source` is null. |
| `SceneIndex` | `int?` | `null` | Optional built-in landscape scene index (`0..11`) for procedural artwork. |
| `AccentColor` | `Color?` | `null` | Optional sky/accent tint override for procedural artwork. |
| `AspectRatio` | `double` | `0` | Natural width divided by height; shapes the lightbox photo frame. |
| `Tag` | `object?` | `null` | Arbitrary caller payload associated with this image. |

## Related

- [Product gallery](/arc/product-gallery): Single-item showcase with thumbnail strip and pointer-tracked hover zoom.
- [Photo grid](/arc/photo-grid): Justified or masonry photo wall preserving natural aspect ratios.
- [Card to article](/arc/card-to-article): Shared-element card expansion into a full reading layout.
- [Infinite moodboard](/arc/infinite-moodboard): Endless 2D spatial moodboard canvas with momentum panning.
- [Cover flow](/arc/cover-flow): Projective 3D perspective album carousel with mirrored reflections.

## Source

- `src/AwA.Arc.Special.Visuals/Galleries/LightboxGallery.cs`
- NuGet package: `AwAUI.Arc.Special`
