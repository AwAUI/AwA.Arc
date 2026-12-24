---
title: "Product gallery"
summary: "Multi-angle product showcase with a spring-sliding three-slot stage, pointer-tracked hover magnification, touch swipe momentum, and thumbnail rail."
---

<Demo name="ProductGallery" />

## When to use

`ProductGallery` provides the media stage at the top of a product detail page. One primary view fills the main stage while additional angles wait in a horizontal bottom strip or a vertical side column (`ThumbnailPlacement`). Moving a mouse or pen over the stage zooms into the surface (`ZoomScale`) and tracks the pointer smoothly so shoppers can inspect textures, stitching, or fine print without opening a modal. On touch screens, horizontal swipes glide through angles with flick momentum and rubber-band resistance at the ends.

- **E-commerce product pages**: showcase studio angles, material close-ups, and lifestyle shots alongside pricing and variant selectors.
- **Marketplace listings**: present rooms, vehicles, or handmade goods where buyers inspect multiple angles before purchasing.
- **Colorway and finish switching**: swap `Images` when a user picks a different finish while keeping the same viewing angle (`SelectedIndex`) on stage.

## When not to use

- **Browsing large photo albums**: a grid that expands photos into a full-viewport dialog suits albums better; use [Lightbox gallery](/arc/lightbox-gallery).
- **Editorial photography walls**: stories with mixed portrait and landscape images read more naturally in [Photo grid](/arc/photo-grid).
- **Before/after image comparison**: when comparing two aligned states side by side with a divider handle, use [Image compare](/arc/image-compare).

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

<ProductGallery Label="Speckled stoneware mug"
                MaxWidth="440"
                AspectRatio="1"
                ThumbnailPlacement="ProductGalleryThumbnailPlacement.Bottom"
                Stretch="ProductGalleryStretch.Uniform"
                ZoomScale="2"
                Images="@mugImages" />
```

### C#

```csharp
using AwA.Arc.Special;

var mugImages = new[]
{
    new ProductGalleryImage { Id = "front", Title = "Front", Description = "Oat glaze. Front, handle on the right", ViewIndex = 0, GlazeIndex = 0 },
    new ProductGalleryImage { Id = "side", Title = "Side", Description = "Handle side profile", ViewIndex = 1, GlazeIndex = 0 },
    new ProductGalleryImage { Id = "glaze", Title = "Glaze", Description = "Close-up of the speckled glaze", ViewIndex = 2, GlazeIndex = 0 },
};

ProductGallery? galleryRef = null;
var gallery = new ProductGallery
{
    Label = "Speckled stoneware mug",
    MaxWidth = 560f,
    ThumbnailPlacement = ProductGalleryThumbnailPlacement.Left,
    AspectRatio = 1.25,
    ZoomScale = 2.5,
    Images = mugImages,
    OnReady = g => galleryRef = g,
    OnSelectionChanged = (idx, img) => Console.WriteLine($"Angle {idx}: {img.Description}"),
    OnZoomChanged = zoomed => Console.WriteLine($"Hover zoom: {zoomed}"),
};
```

### Thumbnail placement, framing, and hover zoom

- `ThumbnailPlacement` places the thumbnail strip at the `Bottom` (default horizontal row), `Left` / `Start` (left vertical column), or `End` (right vertical column).
- `AspectRatio` (`1.0` default) and `Stretch` (`Uniform`, `UniformToFill`, `Fill`, `None`) shape the stage and fit images onto its muted ground.
- `ZoomScale` (`2.0` default, clamped `1..6`) controls hover magnification; set `IsHoverZoomEnabled = false` or `ZoomScale = 1.0` to disable hover magnification.

### Variant synchronization and imperative control

When switching product variants or glazes, pass the new `Images` collection while keeping `SelectedIndex` synced so the shopper stays on the same angle. Capture the instance via `OnReady` to call `Select(index)`, `SelectNext()`, or `SelectPrevious()`, and inspect `Count`, `SelectedImage`, or `IsZoomed`.

### Best practices

- Place the cleanest studio front angle first in `Images` as the default landing view.
- Supply `Source` images at least `2×` the rendered stage resolution so `ZoomScale` reveals crisp surface detail.
- Keep identical camera angles in the same order across color or material variants so `SelectedIndex` maps cleanly when swapping `Images`.
- Provide descriptive `Description` text on every `ProductGalleryImage` for screen readers instead of relying on text baked into images.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Three-slot spring stage**: Selecting a thumbnail or arrow slides the incoming angle in from its natural side on a critically damped spring (`DrawingSurface` + imperative transforms, zero DOM rebuilds), jumping directly between the previous and next visible frames even across multiple indices.
- **Swipe & hover zoom**: Touch drags follow `1:1` with rubber-band ends and commit at half-width or flick velocity above `360 px/s`; hover zoom eases in over `240 ms`, tracks the pointer on a short spring while fading overlay arrows/counter, and eases out over `160 ms`.
- **Motion levels**: Uses AwAUI's `UIClock` and honors `ArcThemeManager.MotionLevel` (or per-instance `MotionLevel`) — **Full** plays slide springs and smooth zoom growth, **Reduced** crossfades images (`160 ms`) and snaps zoom scale, and **Off** snaps immediately.

## Accessibility and keyboard

- The stage container exposes `role="region"`, `aria-roledescription="carousel"`, and `aria-label` from `Label`.
- Thumbnail buttons sit inside a `role="group"` strip with `aria-label="Thumbnails"`, roving `TabIndex`, `aria-current`, and `aria-label` formatted via `ImageNameFormat` (for example `"Image 2 of 5"`).
- Overlay previous/next buttons expose `PreviousLabel`, `NextLabel`, and `aria-disabled` at the boundaries.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | Slides to the previous or next angle (or `ArrowUp` / `ArrowDown` when thumbnails are placed vertically on `Left` / `End`). |
| `Home` / `End` | Jumps to the first or last product image. |
| `Tab` | Moves focus between the main stage and the active thumbnail button. |
| `Escape` | Exits active hover zoom immediately. |

## API reference

Public properties, methods, and callbacks on `ProductGallery`:

| Property / Method | Type | Default | Description |
| --- | --- | --- | --- |
| `Images` | `IReadOnlyList<ProductGalleryImage>?` | `null` | Product angles to display; defaults to the built-in 5-view stoneware mug collection when null. |
| `SelectedIndex` | `int?` | `null` | Controlled selected angle index; null manages selection internally. |
| `DefaultSelectedIndex` | `int` | `0` | Initial selected angle index when uncontrolled. |
| `ZoomScale` | `double` | `2` | Hover magnification factor (clamped `1..6`; `1` disables hover zoom). |
| `IsHoverZoomEnabled` | `bool` | `true` | Enables pointer-tracked hover magnification on mouse and pen input. |
| `ThumbnailPlacement` | `ProductGalleryThumbnailPlacement` | `Bottom` | Placement of the thumbnail strip (`Bottom`, `Left` / `Start`, or `End`). |
| `Stretch` | `ProductGalleryStretch` | `Uniform` | How pictures fit within the stage bounds. |
| `AspectRatio` | `double` | `1` | Stage width divided by height (`1.0` square, `1.25` for 5:4 stage). |
| `MaxWidth` | `float?` | `null` | Optional maximum gallery width in px (defaults to `440` for bottom strip, `560` for side strip). |
| `StageWidth` | `float?` | `null` | Optional explicit stage width in px; overrides width derived from `MaxWidth`. |
| `Label` | `string` | `"Product images"` | Accessible name (`aria-label`) for the gallery stage. |
| `ImageNameFormat` | `string` | `"Image {0} of {1}"` | Position format string (`{0}` = 1-based index, `{1}` = total count). |
| `PreviousLabel` / `NextLabel` | `string` | `"Previous image"` / `"Next image"` | Accessible labels for previous and next stage overlay buttons. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override; null follows `ArcThemeManager`. |
| `OnSelectionChanged` | `Action<int, ProductGalleryImage>?` | `null` | Invoked whenever the selected image index changes. |
| `OnZoomChanged` | `Action<bool>?` | `null` | Invoked when hover zoom enters or exits. |
| `OnReady` | `Action<ProductGallery>?` | `null` | Invoked with the mounted instance for imperative control. |
| `Count` / `SelectedImage` / `IsZoomed` | `int` / `ProductGalleryImage?` / `bool` | `—` | Read-only properties exposing image count, active image, and hover zoom state. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Select(index)` / `SelectNext()` / `SelectPrevious()` | `bool` | `—` | Imperatively navigates to a specific index or adjacent product view. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Plays full spring slide transitions and smooth hover zoom growth. |
| `Reduced` | `1` | Replaces slide springs with `160 ms` crossfades and snaps zoom transitions. |
| `Off` | `2` | Disables motion and snaps immediately to the selected angle and zoom state. |

### `ProductGalleryImage` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | Optional stable identifier for this product angle. |
| `Title` | `string` | `""` | Optional short title for this angle. |
| `Description` | `string?` | `null` | Accessible description read by assistive technology. |
| `AccentColor` | `Color?` | `null` | Optional accent tint for procedural studio renders when `Source` is null. |
| `Source` | `Bitmap?` | `null` | Full-resolution bitmap shown on the main stage. |
| `Thumbnail` | `Bitmap?` | `null` | Optional smaller thumbnail bitmap; falls back to `Source` when null. |
| `Painter` | `Action<DrawingContext, Rect>?` | `null` | Optional custom vector painter for the main stage view. |
| `ThumbnailPainter` | `Action<DrawingContext, Rect>?` | `null` | Optional custom vector painter for the thumbnail tile. |
| `ViewIndex` | `int?` | `null` | Optional built-in stoneware mug angle index (`0..4`). |
| `GlazeIndex` | `int?` | `null` | Optional built-in glaze index (`0` = Oat, `1` = Tide, `2` = Terracotta). |

### `ProductGalleryStretch` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Uniform` | `0` | Fits the entire picture inside the stage while preserving aspect ratio (default). |
| `UniformToFill` | `1` | Fills the stage completely while preserving aspect ratio, cropping overflow evenly. |
| `Fill` | `2` | Stretches the picture to fill the exact stage bounds. |
| `None` | `3` | Renders the picture centered at its native pixel size. |

### `ProductGalleryThumbnailPlacement` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Bottom` | `0` | Places a horizontal thumbnail row beneath the stage (default). |
| `Left` | `1` | Places a vertical thumbnail column along the left edge of the stage. |
| `Start` | `1` | Alias for `Left` matching start-edge placement conventions. |
| `End` | `2` | Places a vertical thumbnail column along the trailing right edge of the stage. |

## Related

- [Lightbox gallery](/arc/lightbox-gallery): Thumbnail grid opening into a full-viewport zoomable lightbox.
- [Photo grid](/arc/photo-grid): Justified or masonry photo grid preserving natural aspect ratios.
- [Image compare](/arc/image-compare): Interactive before/after comparison stage with draggable divider.
- [Turntable viewer](/arc/turntable-viewer): Continuous 48-frame 360° product rotation viewer.
- [Product detail](/arc/product-detail): Complete product detail layout with options and purchase actions.

## Source

- `src/AwA.Arc.Special.Visuals/Galleries/ProductGallery.cs`
- NuGet package: `AwAUI.Arc.Special`
