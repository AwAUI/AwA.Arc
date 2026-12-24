---
title: "Cover flow"
summary: "Projective 3D perspective album carousel with mirrored floor reflections, momentum flicking, and critically damped spring settling."
---

<Demo name="CoverFlow" />

## When to use

`CoverFlow` presents a shelf of albums, books, or featured visual items by the cover artwork people recognize. The centered cover faces forward with its title and subtitle underneath, while neighboring covers turn toward it in true 3D perspective (`Perspective`, `TiltAngle`) and recede into the distance above a glossy floor with gradient-faded reflections. Dragging moves the row with the pointer and adds rubber-band resistance past the ends; flicking coasts with exponential momentum decay and settles smoothly onto a cover, while clicking a side cover brings it to center and activating the centered cover invokes it.

- **Music, podcasts, and audiobooks**: browse albums, playlists, or episodes by their cover artwork.
- **Books, magazines, and zines**: showcase a reading list or issue archive using taller 2:3 book proportions.
- **Featured collections and templates**: highlight a curated set of themes, games, or films in a hero showcase.
- **Touch or trackpad browsing**: let users flick across an entire shelf in a single swipe and snap cleanly to an item.

## When not to use

- **Finding items by name or metadata**: a searchable [Table](/arc/table) or [Data grid](/arc/data-grid) is faster than flicking through covers.
- **Large media libraries**: only a handful of covers are visible at once; use [Photo grid](/arc/photo-grid) or [Lightbox gallery](/arc/lightbox-gallery) for larger collections.
- **Mixed-aspect photography**: photos with varying orientations look cramped in perspective; use [Photo grid](/arc/photo-grid) to preserve natural ratios.
- **Single-slide rich content**: use [Carousel](/arc/carousel) when each slide holds mixed text, actions, and media rather than a cover shelf.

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

<CoverFlow Label="Albums"
           DefaultSelectedIndex="4"
           CoverWidth="180"
           CoverAspectRatio="1"
           TiltAngle="55"
           ShowsReflection="true"
           Items="@albums" />
```

### C#

```csharp
using AwA.Arc.Special;

var albums = new[]
{
    new CoverFlowItem { Title = "Paper Lanterns", Subtitle = "Mira Vale", PaletteIndex = 0 },
    new CoverFlowItem { Title = "Copper Hours", Subtitle = "The Lindens", PaletteIndex = 1 },
    new CoverFlowItem { Title = "North of Nowhere", Subtitle = "Oskar Fen", PaletteIndex = 2 },
};

var flow = new CoverFlow
{
    Label = "Albums",
    DefaultSelectedIndex = 1,
    CoverWidth = 180f,
    CoverAspectRatio = 1f,
    TiltAngle = 55f,
    ShowsReflection = true,
    Items = albums,
    OnSelectionChanged = (index, item) => Console.WriteLine($"Centered {index}: {item.Title}"),
    OnItemInvoked = (index, item) => Console.WriteLine($"Opened {item.Title} by {item.Subtitle}"),
};
```

### Proportions and floor reflections

`CoverWidth` (default `180`, clamped `40..800`) and `CoverAspectRatio` (default `1` for square albums) shape the covers. For books or posters, set `CoverAspectRatio` to `0.6667f` (2:3), soften `TiltAngle` (such as `40f` instead of `55f`), and set `ShowsReflection = false` to omit the glossy floor. You can also tune `Perspective` (`650`), `CenterGap` (`0.62`), `SideSpacing` (`52`), and `SideScale` (`0.86`).

### Custom artwork and invocation

Each `CoverFlowItem` accepts an `Image` bitmap (cropped with `UniformToFill` and automatically mirrored into the reflection), a procedural `Painter` delegate (`Action<DrawingContext, Rect, TextEngine>`), or a `PaletteIndex` / `AccentColor` for built-in editorial artwork. Clicking the centered cover or pressing `Enter` / `Space` raises `OnItemInvoked(index, item)`. Setting `SelectedIndex` puts the carousel in controlled mode; leaving it `null` uses `DefaultSelectedIndex`.

### Best practices

- Provide a `Title` for every `CoverFlowItem`: it appears beneath the centered cover and is announced by screen readers.
- Start near the middle when a collection has no strict first item so both left and right perspective wings are visible.
- Set `ShowNavigationControls = false` if you provide external stepper buttons, or keep the default `true` for subtle flanking chevrons.
- Avoid text-heavy artwork at small `CoverWidth` values because side covers are angled and shaded.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Projective 3D stage**: Every cover position, angle, and scale interpolates continuously from a single floating-point scroll position painted onto a `DrawingSurface` with `PushPerspectiveLayer`, avoiding per-frame DOM rebuilds.
- **Drag and flick physics**: Dragging tracks the pointer 1:1 with rubber-band resistance beyond the first and last covers; releasing projects the flick with exponential momentum decay and settles via a critically damped spring.
- **Motion levels**: Honors `ArcThemeManager.MotionLevel` — **Full** enables drag momentum and spring settling, **Reduced** crossfades captions and snaps cover positions without spatial coasting, and **Off** snaps immediately.

## Accessibility and keyboard

- The cover stage is a single tab stop with `aria-label` (from `Label`), `aria-roledescription="cover flow"`, and `aria-valuetext` formatted from the active cover's title, subtitle, and `ItemNameFormat` (for example `"Glass Garden, Ayla Brook, 5 of 12"`).
- Previous and next chevron buttons expose localized `aria-label` values when `ShowNavigationControls` is `true`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | Moves the previous or next cover to the center. |
| `PageUp` / `PageDown` | Jumps five covers backward or forward. |
| `Home` / `End` | Jumps to the first or last cover. |
| `Enter` / `Space` | Invokes the centered cover (`OnItemInvoked`). |

## API reference

Public properties and callbacks on `CoverFlow`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<CoverFlowItem>?` | `null` | Covers to display; defaults to twelve built-in studio albums when null or empty. |
| `SelectedIndex` | `int?` | `null` | Controlled index of the centered cover; when null, managed internally. |
| `DefaultSelectedIndex` | `int` | `4` | Initial centered cover index when uncontrolled. |
| `CoverWidth` | `float` | `180` | Width of each cover in px (clamped to `40..800`). |
| `CoverAspectRatio` | `float` | `1` | Cover width divided by height (`1` for square albums, `0.6667` for 2:3 books). |
| `TiltAngle` | `float` | `55` | Rotation angle of side covers in degrees (clamped to `0..80`; `0` lays them flat). |
| `ShowsReflection` | `bool` | `true` | Whether mirrored gradient-faded reflections appear under the covers. |
| `Perspective` | `float` | `650` | Eye-to-stage perspective distance in px. |
| `SideSpacing` | `float` | `52` | Horizontal spacing between consecutive side covers in px. |
| `CenterGap` | `float` | `0.62` | Distance from the centered cover to its first neighbor as a ratio of `CoverWidth`. |
| `SideScale` | `float` | `0.86` | Relative scale of angled side covers compared to the centered cover. |
| `ReflectionHeight` | `float` | `0.32` | Floor reflection height as a ratio of cover height. |
| `ReflectionGap` | `float` | `3` | Vertical gap in px between a cover and its floor reflection. |
| `Label` | `string` | `"Covers"` | Accessible name (`aria-label`) for the cover stage. |
| `ItemNameFormat` | `string` | `"{0} of {1}"` | Position format string (`{0}` = 1-based index, `{1}` = total count). |
| `ShowNavigationControls` | `bool` | `true` | Whether subtle previous/next chevron buttons flank the caption. |
| `OnSelectionChanged` | `Action<int, CoverFlowItem>?` | `null` | Invoked whenever the centered cover index changes. |
| `OnItemInvoked` | `Action<int, CoverFlowItem>?` | `null` | Invoked when the centered cover is clicked or activated with `Enter` / `Space`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `CoverFlowItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `""` | Primary line under the centered cover (album or book title). |
| `Subtitle` | `string?` | `null` | Secondary line under the centered cover (artist or author). |
| `Image` | `Bitmap?` | `null` | Optional cover bitmap rendered with `UniformToFill` cropping and mirrored reflection. |
| `Painter` | `Action<DrawingContext, Rect, TextEngine>?` | `null` | Optional custom vector/typography painter for procedural cover artwork. |
| `PaletteIndex` | `int?` | `null` | Optional built-in palette index when neither `Image` nor `Painter` is supplied. |
| `AccentColor` | `Color?` | `null` | Optional accent color override for procedural cover artwork. |
| `Tag` | `object?` | `null` | Arbitrary caller payload associated with the cover. |

## Related

- [Carousel](/arc/carousel): Slide-based media and content carousel with indicators.
- [Holo card](/arc/holo-card): Interactive collectible card with 3D perspective tilt and foil sheen.
- [Folder stack](/arc/folder-stack): Interactive layered folder preview fanning cards on hover or click.
- [Lightbox gallery](/arc/lightbox-gallery): Thumbnail grid opening into a full-viewport zoomable lightbox.
- [Photo grid](/arc/photo-grid): Responsive justified or masonry photographic gallery layout.

## Source

- `src/AwA.Arc.Special.Visuals/Galleries/CoverFlow.cs`
- NuGet package: `AwAUI.Arc.Special`
