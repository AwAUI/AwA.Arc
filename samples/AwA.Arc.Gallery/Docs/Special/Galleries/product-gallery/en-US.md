---
title: "Product gallery"
summary: "Multi-angle product showcase with thumbnail strip and zoom."
---

<Demo name="ProductGallery" />

## When to use

`ProductGallery` — Multi-angle product showcase with thumbnail strip and zoom.

- Use when you need multi-angle product showcase with thumbnail strip and zoom.
- **Signature brand interactions**: add tactile glass, dock magnification, physics particles, or kinetic surfaces sparingly to hero flows.
- **High-craft product showcases**: elevate marketing pages, onboarding moments, or interactive explorers without breaking dark/light tokens.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`ProductGallery` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Selected**: marks the active item with semantic accent/foreground tokens and keyboard focus tracking.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- E-commerce product showcase gallery with a three-slot sliding stage, critically damped spring settling, pointer-tracked hover magnification, horizontal touch swipe with rubber-band resistance and flick momentum, previous/next overlay icon buttons, tabular image counter pill, keyboard arrow navigation, thumbnail strip with animated accent selection ring, and Full/Reduced/Off motion compliance.
- All per-frame motion renders directly on DrawingSurface + imperative style overrides with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- E-commerce product showcase gallery with a three-slot sliding stage, critically damped spring settling, pointer-tracked hover magnification, horizontal touch swipe with rubber-band resistance and flick momentum, previous/next overlay icon buttons, tabular image counter pill, keyboard arrow navigation, thumbnail strip with animated accent selection ring, and Full/Reduced/Off motion compliance.
- **Semantic roles**: `group`, `region`.
- **ARIA attributes**: `aria-current`, `aria-disabled`, `aria-hidden`, `aria-label`, `aria-roledescription`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: E-commerce product showcase gallery with a three-slot sliding stage, critically damped spring settling, pointer-tracked hover magnification, horizontal touch swipe with rubber-band resistance and flick momentum, previous/next overlay icon buttons, tabular image counter pill, keyboard arrow navigation, thumbnail strip with animated accent selection ring, and Full/Reduced/Off motion compliance.
- **Performance**: All per-frame motion renders directly on DrawingSurface + imperative style overrides with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `ProductGallery`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AspectRatio` | `double` | `1` | Stage width divided by height (default 1.0 square). |
| `DefaultSelectedIndex` | `int` | `0` | Initial selected index when uncontrolled (default 0). |
| `ImageNameFormat` | `string` | `"Image {0} of {1}"` | Accessible announcement format; {0} is 1-based position and {1} is total count. |
| `IsHoverZoomEnabled` | `bool` | `true` | Whether moving a mouse or pen over the stage zooms into the product (default true). |
| `Label` | `string` | `"Product images"` | Accessible name for the gallery, such as the product name (default "Product images"). |
| `MaxWidth` | `float?` | `null` | Optional maximum gallery width in px (defaults to 440 px when Bottom, 560 px when vertical strip). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override; null follows ArcThemeManager. |
| `NextLabel` | `string` | `"Next image"` | Accessible name of the next button (default "Next image"). |
| `PreviousLabel` | `string` | `"Previous image"` | Accessible name of the previous button (default "Previous image"). |
| `SelectedIndex` | `int?` | `null` | Controlled selected index; null lets the gallery manage selection internally. |
| `StageWidth` | `float?` | `null` | Optional explicit stage width in px; overrides width derived from MaxWidth. |
| `Stretch` | `ProductGalleryStretch` | `ProductGalleryStretch.Uniform` | How pictures fit the stage frame (default Uniform). |
| `ThumbnailPlacement` | `ProductGalleryThumbnailPlacement` | `ProductGalleryThumbnailPlacement.Bottom` | Where the thumbnail strip sits relative to the stage: Bottom (default), Left/Start, or End. |
| `ZoomScale` | `double` | `2` | Hover magnification factor (default 2.0, clamped to 1..6; 1 disables hover zoom). |
| `Images` | `IReadOnlyList<ProductGalleryImage>?` | `null` | Product angles to display; defaults to the official 5-view Oat speckled stoneware mug. |
| `OnReady` | `Action<ProductGallery>?` | `null` | Optional callback invoked with this component instance on mount. |
| `OnSelectionChanged` | `Action<int, ProductGalleryImage>?` | `null` | Raised whenever the active image index changes. |
| `OnZoomChanged` | `Action<bool>?` | `null` | Raised when hover zoom enters or exits. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Count` | `int` | `not extracted` | Read-only count state exposed by the component. |
| `IsZoomed` | `bool` | `not extracted` | Read-only is zoomed state exposed by the component. |
| `SelectedImage` | `ProductGalleryImage?` | `not extracted` | Read-only selected image state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ProductGalleryImage` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Optional stable identifier for this angle. |
| `Title` | `string` | `—` | Optional short title for this product angle. |
| `Description` | `string?` | `—` | Accessible description read by assistive technology (e.g. "Oat glaze. Front, handle on the right"). |
| `AccentColor` | `Color?` | `—` | Optional accent color tint for procedural studio renders when Source is null. |
| `Source` | `Bitmap?` | `—` | Optional full-resolution bitmap shown on the stage. |
| `Thumbnail` | `Bitmap?` | `—` | Optional smaller thumbnail bitmap; null falls back to Source. |
| `Painter` | `Action<DrawingContext, Rect>?` | `—` | Optional custom vector painter for the stage view. |
| `ThumbnailPainter` | `Action<DrawingContext, Rect>?` | `—` | Optional custom vector painter for the thumbnail view. |
| `ViewIndex` | `int?` | `—` | Optional procedural stoneware mug view index (0..4) when using built-in studio art. |
| `GlazeIndex` | `int?` | `—` | Optional procedural stoneware mug glaze index (0 = Oat, 1 = Tide, 2 = Terracotta). |

### `ProductGalleryStretch` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Uniform` | `0` | Preserves aspect ratio and fits the entire picture inside the stage on its muted ground (default). |
| `UniformToFill` | `1` | Preserves aspect ratio while filling the stage, cropping overflow evenly. |
| `Fill` | `2` | Stretches the picture to fill the stage bounds exactly. |
| `None` | `3` | Displays the picture at its native pixel dimensions centered inside the stage. |

### `ProductGalleryThumbnailPlacement` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Bottom` | `0` | A horizontal row under the stage picture (default). |
| `Left` | `1` | A vertical column down the left side of the stage picture. |
| `Start` | `1` | Backwards-compatible alias for Left. |
| `End` | `2` | A vertical column down the right side of the stage picture. |

## Related

- [Cover flow](/arc/cover-flow): Projective 3D perspective album carousel with mirrored floor reflections.
- [Folder stack](/arc/folder-stack): Interactive layered folder preview fanning cards on hover/click.
- [Infinite moodboard](/arc/infinite-moodboard): Pannable spatial moodboard canvas of curated visual tiles.
- [Lightbox gallery](/arc/lightbox-gallery): Thumbnail grid opening into a focused lightbox preview.
- [Photo grid](/arc/photo-grid): Responsive masonry/bento photographic gallery layout.

## Source

- `src/AwA.Arc.Special.Visuals/Galleries/ProductGallery.cs`
- NuGet package: `AwAUI.Arc.Special`
