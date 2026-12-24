---
title: "Lightbox gallery"
summary: "Thumbnail grid opening into a focused lightbox preview."
---

<Demo name="LightboxGallery" />

## When to use

`LightboxGallery` — Thumbnail grid opening into a focused lightbox preview.

- Use when you need thumbnail grid opening into a focused lightbox preview.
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

`LightboxGallery` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- A responsive grid of photographs that opens any tile into a full-viewport lightbox with shared-element crop-expanding zoom flight, backdrop-blurred dark scrim, 3-slot horizontal swipe carousel with momentum projection and rubber-band ends, anchored wheel/double-click/button zoom with rubber-banded pan & coast, vertical pull-to-dismiss, full keyboard navigation, and Full/Reduced/Off motion compliance.
- All per-frame motion paints directly on DrawingSurface and imperative style overrides with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Thumbnail grid opening into a focused lightbox preview.
- A responsive grid of photographs that opens any tile into a full-viewport lightbox with shared-element crop-expanding zoom flight, backdrop-blurred dark scrim, 3-slot horizontal swipe carousel with momentum projection and rubber-band ends, anchored wheel/double-click/button zoom with rubber-banded pan & coast, vertical pull-to-dismiss, full keyboard navigation, and Full/Reduced/Off motion compliance.
- **Semantic roles**: `dialog`, `list`, `listitem`.
- **ARIA attributes**: `aria-describedby`, `aria-hidden`, `aria-label`, `aria-labelledby`, `aria-modal`.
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

- **Responsive**: A responsive grid of photographs that opens any tile into a full-viewport lightbox with shared-element crop-expanding zoom flight, backdrop-blurred dark scrim, 3-slot horizontal swipe carousel with momentum projection and rubber-band ends, anchored wheel/double-click/button zoom with rubber-banded pan & coast, vertical pull-to-dismiss, full keyboard navigation, and Full/Reduced/Off motion compliance.

## API reference

Public properties and callbacks on `LightboxGallery`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Backdrop` | `Color?` | `null` | Optional custom lightbox backdrop color; null uses official `#F00B0B0D` near-black. |
| `CloseLabel` | `string` | `"Close"` | Accessible label of the close button (default "Close"). |
| `Columns` | `int` | `0` | Fixed column count; 0 (default) fits as many columns as MinTileWidth allows. |
| `DefaultOpenIndex` | `int` | `-1` | Initial open picture index when uncontrolled (default -1, closed). |
| `ImageNameFormat` | `string` | `"Photo {0} of {1}"` | Format announcing a photo; {0} is 1-based position and {1} is count. |
| `Label` | `string` | `"Photos"` | Accessible name of the gallery and lightbox dialog (default "Photos"). |
| `MaxWidth` | `double?` | `null` | Optional maximum width of the tile grid container in px. |
| `MaxZoom` | `double` | `4` | Maximum zoom multiple of the fitted photo size (default 4.0, clamped to 1..16). |
| `MinTileWidth` | `double` | `160` | Minimum tile width in px before the responsive grid drops a column (default 160). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override for testing/demos; null reads ArcThemeManager. |
| `NextLabel` | `string` | `"Next photo"` | Accessible label of the next button (default "Next photo"). |
| `OpenIndex` | `int?` | `null` | Controlled index of the open picture (-1 when closed); null uses internal state. |
| `PreviousLabel` | `string` | `"Previous photo"` | Accessible label of the previous button (default "Previous photo"). |
| `ReduceTransparency` | `bool` | `false` | When true, disables backdrop blur behind the dark lightbox scrim. |
| `RotateLeftLabel` | `string` | `"Rotate counter-clockwise"` | Accessible label of the rotate counter-clockwise button (default "Rotate counter-clockwise"). |
| `RotateRightLabel` | `string` | `"Rotate clockwise"` | Accessible label of the rotate clockwise button (default "Rotate clockwise"). |
| `ShowFilmstrip` | `bool` | `false` | Whether to show a subtle thumbnail filmstrip in the lightbox bottom bar (default false). |
| `Spacing` | `double` | `8` | Gap between grid tiles in px (default 8, matching `LightboxGalleryToken.TileSpacing`). |
| `TileAspectRatio` | `double` | `1` | Tile width divided by height (default 1.0 for square tiles; 1.5 for 3:2 wide tiles). |
| `ZoomInLabel` | `string` | `"Zoom in"` | Accessible label of the zoom in button (default "Zoom in"). |
| `ZoomOutLabel` | `string` | `"Zoom out"` | Accessible label of the zoom out button (default "Zoom out"). |
| `Images` | `IReadOnlyList<LightboxGalleryImage>?` | `null` | The pictures to display; defaults to the twelve official ArcGallery landscapes. |
| `OnOpenIndexChanged` | `Action<int, LightboxGalleryImage>?` | `null` | Invoked whenever the open photo index changes (-1 and null when closed). |
| `OnReady` | `Action<LightboxGallery>?` | `null` | Invoked with this gallery instance when mounted, for code-driven Open calls. |
| `OnZoomChanged` | `Action<bool>?` | `null` | Invoked whenever the zoomed state flips between 1x and zoomed in. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Count` | `int` | `not extracted` | Read-only count state exposed by the component. |
| `CurrentOpenIndex` | `int` | `not extracted` | Read-only current open index state exposed by the component. |
| `IsOpen` | `bool` | `not extracted` | Read-only is open state exposed by the component. |
| `IsZoomed` | `bool` | `not extracted` | Read-only is zoomed state exposed by the component. |
| `RotationDegrees` | `int` | `not extracted` | Read-only rotation degrees state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `LightboxGalleryImage` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the photo entry. |
| `Title` | `string` | `—` | Short title of the photograph. |
| `Caption` | `string?` | `—` | Caption line shown under the picture in the lightbox. |
| `Description` | `string?` | `—` | Accessible description read by assistive technology; falls back to Caption or Title. |
| `Source` | `Bitmap?` | `—` | Optional full-resolution bitmap shown in the lightbox. |
| `Thumbnail` | `Bitmap?` | `—` | Optional smaller bitmap for the grid tile; null uses Source. |
| `Painter` | `Action<DrawingContext, Rect>?` | `—` | Optional custom vector painter invoked when no Source bitmap is provided. |
| `SceneIndex` | `int?` | `—` | Optional offline ArcGallery landscape scene index (0..11) for procedural artwork. |
| `AccentColor` | `Color?` | `—` | Optional sky/accent tint override for procedural artwork. |
| `AspectRatio` | `double` | `—` | Natural width divided by height; shapes the lightbox photo frame. |
| `Tag` | `object?` | `—` | Arbitrary caller payload associated with this image. |

## Related

- [Cover flow](/arc/cover-flow): Projective 3D perspective album carousel with mirrored floor reflections.
- [Folder stack](/arc/folder-stack): Interactive layered folder preview fanning cards on hover/click.
- [Infinite moodboard](/arc/infinite-moodboard): Pannable spatial moodboard canvas of curated visual tiles.
- [Photo grid](/arc/photo-grid): Responsive masonry/bento photographic gallery layout.
- [Product gallery](/arc/product-gallery): Multi-angle product showcase with thumbnail strip and zoom.

## Source

- `src/AwA.Arc.Special.Visuals/Galleries/LightboxGallery.cs`
- NuGet package: `AwAUI.Arc.Special`
