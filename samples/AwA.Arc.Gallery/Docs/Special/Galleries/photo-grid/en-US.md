---
title: "Photo grid"
summary: "Uncropped justified-row or masonry photographic gallery with in-place hero expansion and live FLIP spring reflow."
---

<Demo name="PhotoGrid" />

## When to use

`PhotoGrid` arranges photographs edge to edge without cropping them. In its default `Justified` layout, each row gathers photos until adding another would exceed the container width at `RowHeight`, then scales the row uniformly so edges align flush across the grid. In `Masonry` layout, each photo lands in the shortest column at its natural aspect ratio. Selecting a photo expands it wide on a dedicated row while surrounding photos smoothly FLIP-glide out of the way, and live updates to an `ObservableCollection<PhotoGridPhoto>` animate additions, removals, reordering, and layout switches in place.

- **Albums and camera rolls**: collections of mixed portrait, square, and landscape photos shown uncropped.
- **Portfolios and visual archives**: editorial grids where every photograph's original framing and proportions matter.
- **Dynamic search results or live feeds**: grids backed by `ObservableCollection<T>` that grow, shrink, or reorder while users browse.

## When not to use

- **Full-screen zoomable photo inspection**: when users need a dark backdrop, pinch/wheel zoom, and rotation controls, use [Lightbox gallery](/arc/lightbox-gallery).
- **Uniform card grids with text and actions**: cards carrying titles, prices, and buttons belong in a standard card grid rather than an edge-to-edge photo wall.
- **Single-product multi-angle views**: for one item beside shopping details, use [Product gallery](/arc/product-gallery).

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

<PhotoGrid Label="Walking trip photos"
           Layout="PhotoGridLayout.Justified"
           RowHeight="160"
           Spacing="6"
           ShowCaptionOnHover="true"
           Photos="@photos" />
```

### C#

```csharp
using System.Collections.ObjectModel;
using AwA.Arc.Special;

var photos = new ObservableCollection<PhotoGridPhoto>
{
    new PhotoGridPhoto { Id = "ridge", Title = "Dawn ridge", Description = "First light on the ridge", AspectRatio = 1.5, SceneIndex = 0 },
    new PhotoGridPhoto { Id = "tower", Title = "Signal tower", Description = "The old stone signal tower", AspectRatio = 0.75, SceneIndex = 1 },
    new PhotoGridPhoto { Id = "dunes", Title = "Noon dunes", Description = "Wind lines on the dunes at noon", AspectRatio = 1.78, SceneIndex = 3 },
};

var grid = new PhotoGrid
{
    Label = "Walking trip photos",
    Layout = PhotoGridLayout.Justified,
    RowHeight = 160f,
    Spacing = 6f,
    Photos = photos,
    OnSelectionChanged = (index, photo) => Console.WriteLine(index < 0 ? "Collapsed" : $"Expanded: {photo?.Title}"),
};
```

### Justified rows vs. Masonry columns

- **`PhotoGridLayout.Justified`** (default): packs photos into rows aiming for `RowHeight` (`200` by default) and scales each full row to fill the exact container width; the trailing incomplete row keeps `RowHeight`.
- **`PhotoGridLayout.Masonry`**: arranges equal-width columns (`ColumnWidth`, default `220`) and places each photo into the shortest column at its natural aspect ratio.

### Live reflow and in-place selection

Pass an `ObservableCollection<PhotoGridPhoto>` to `Photos` so insertions grow in at `92%` scale, removals fade out in place, and moves glide smoothly across the canvas. Clicking a photo (or pressing `Enter` / `Space`) opens it across its own full-width row up to `SelectedMaxHeight` (`520`); clicking it again or pressing `Escape` collapses it. Set `IsSelectionEnabled = false` for a non-interactive photo wall, or bind `SelectedIndex` for controlled expansion.

### Best practices

- Provide `AspectRatio` on each `PhotoGridPhoto` whenever known so the grid computes final geometry before bitmaps finish decoding.
- Choose a `RowHeight` that fits three to five photos per row at your target container width.
- Supply `Description` on each photo so screen readers announce meaningful alt text and hover/selected caption scrims display rich context.
- Avoid mixing extreme panoramas with tiny square thumbnails in `Justified` mode, which forces tall or shallow row scaling.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **FLIP spring reflow**: Every resize, selection toggle, layout switch, or collection change animates each tile from its live painted rectangle to its target rectangle on a critically damped spring (`0.5 s`) directly on a single `DrawingSurface` with zero DOM rebuilds.
- **Collection transitions**: Newly inserted photos grow from `92%` scale and fade in; removed photos fade out at their last location while siblings glide around them.
- **Motion levels**: Honors `ArcThemeManager.MotionLevel` — **Full** plays continuous spring reflows, **Reduced** crossfades moved photos (`240 ms`) without spatial travel, and **Off** snaps immediately.

## Accessibility and keyboard

- The stage exposes `role="list"`, `aria-label` from `Label`, and dynamically updated `aria-valuetext` formatted from `ImageNameFormat` (for example `"Photo 4 of 18"`) as keyboard focus moves across tiles.
- The grid acts as a single focusable tab stop with spatial arrow navigation (`ArrowUp` / `ArrowDown` find the nearest neighbor above or below in the current layout).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | Moves focus to the previous or next photo in sequence. |
| `ArrowUp` / `ArrowDown` | Moves focus spatially to the nearest photo in the row above or below. |
| `Home` / `End` | Jumps focus to the first or last photo. |
| `Enter` / `Space` | Expands the focused photo in place, or collapses it if already selected. |
| `Escape` | Collapses the currently expanded photo. |

## API reference

Public properties and callbacks on `PhotoGrid`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Photos` | `IReadOnlyList<PhotoGridPhoto>?` | `null` | Photos to display; supports `ObservableCollection<PhotoGridPhoto>` for live FLIP reflow. Defaults to built-in landscape photos when null. |
| `Layout` | `PhotoGridLayout` | `PhotoGridLayout.Justified` | Layout algorithm: justified rows (`Justified`) or shortest-column columns (`Masonry`). |
| `RowHeight` | `float` | `200` | Target height of justified rows in px. |
| `ColumnWidth` | `float` | `220` | Minimum column width in px before masonry drops a column. |
| `Spacing` | `float` | `6` | Horizontal and vertical gap between photos in px. |
| `SelectedIndex` | `int?` | `null` | Controlled selected photo index (`-1` for none); null manages selection internally. |
| `DefaultSelectedIndex` | `int` | `-1` | Initial selected photo index when uncontrolled. |
| `IsSelectionEnabled` | `bool` | `true` | Allows clicking or pressing `Enter` / `Space` to expand a photo in place. |
| `SelectedMaxHeight` | `float` | `520` | Maximum height in px for an expanded selected photo. |
| `ShowCaptionOnHover` | `bool` | `true` | Reveals a subtle bottom editorial caption scrim on hovered and selected tiles. |
| `Label` | `string` | `"Photos"` | Accessible name (`aria-label`) for the photo grid. |
| `ImageNameFormat` | `string` | `"Photo {0} of {1}"` | Position format string (`{0}` = 1-based index, `{1}` = total count). |
| `OnSelectionChanged` | `Action<int, PhotoGridPhoto>?` | `null` | Invoked when selection changes (`newIndex`, `photo`). |
| `OnSelectionIndicesChanged` | `Action<int, int, PhotoGridPhoto>?` | `null` | Invoked when selection changes (`oldIndex`, `newIndex`, `photo`). |
| `Count` | `int` | `0` | Read-only number of photos currently laid out in the grid. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `PhotoGridLayout` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Justified` | `0` | Packs photos into uniform-height rows scaled together to fill container width flush, preserving aspect ratios. |
| `Masonry` | `1` | Places each photo into the shortest equal-width column at its natural height. |

### `PhotoGridPhoto` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | Optional stable identifier for the photo. |
| `Title` | `string` | `""` | Short editorial title shown in hover and selected caption scrims. |
| `Description` | `string?` | `null` | Descriptive text exposed to assistive technology and caption overlays. |
| `AspectRatio` | `double` | `0` | Width divided by height (`0` uses the bitmap's intrinsic ratio when provided, otherwise `1.5`). |
| `AccentColor` | `Color?` | `null` | Optional accent tint override for procedural artwork. |
| `Image` | `Bitmap?` | `null` | Optional photograph bitmap rendered with `UniformToFill` cropping. |
| `SceneIndex` | `int?` | `null` | Optional built-in landscape scene index (`0..11`). |
| `Painter` | `Action<DrawingContext, Rect>?` | `null` | Optional custom vector painter for procedural artwork. |
| `Tag` | `object?` | `null` | Arbitrary caller payload associated with this photo. |

## Related

- [Lightbox gallery](/arc/lightbox-gallery): Uniform tile grid opening into a zoomable full-viewport lightbox.
- [Product gallery](/arc/product-gallery): Single-item showcase with thumbnail strip and hover zoom.
- [Card to article](/arc/card-to-article): Story cards expanding into full reading views.
- [Infinite moodboard](/arc/infinite-moodboard): Endless 2D spatial moodboard canvas with momentum panning.
- [Folder stack](/arc/folder-stack): Layered folder preview fanning cards on hover or click.

## Source

- `src/AwA.Arc.Special.Visuals/Galleries/PhotoGrid.cs`
- NuGet package: `AwAUI.Arc.Special`
