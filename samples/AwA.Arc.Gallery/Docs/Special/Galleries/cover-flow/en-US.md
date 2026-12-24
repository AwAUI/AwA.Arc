---
title: "Cover flow"
summary: "Projective 3D perspective album carousel with mirrored floor reflections."
---

<Demo name="CoverFlow" />

## When to use

`CoverFlow` — Projective 3D perspective album carousel with mirrored floor reflections.

- Use when you need projective 3D perspective album carousel with mirrored floor reflections.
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

`CoverFlow` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Selected**: marks the active item with semantic accent/foreground tokens and keyboard focus tracking.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- A row of covers in true 3D perspective: the centred cover faces forward with its title underneath, and covers on either side turn toward it, stacked into the distance with mirrored gradient-faded reflections on the floor.
- Dragging follows the pointer with rubber-band resistance past the ends; flicking coasts with exponential momentum decay and settles via a critically damped spring.
- All per-frame motion paints directly on a DrawingSurface using PushPerspectiveLayer with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-label`, `aria-roledescription`, `aria-valuetext`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |

## Responsive and performance notes

- **Responsive**: Dragging follows the pointer with rubber-band resistance past the ends; flicking coasts with exponential momentum decay and settles via a critically damped spring.

## API reference

Public properties and callbacks on `CoverFlow`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CenterGap` | `float` | `0.62` | Distance from the centred cover to its first neighbour as a share of cover width (default 0.62). |
| `CoverAspectRatio` | `float` | `1` | A cover's width divided by its height (default 1 for square albums; 0.6667 for 2:3 books). |
| `CoverWidth` | `float` | `180` | The width of a cover in px (default 180, clamped to 40..800). |
| `DefaultSelectedIndex` | `int` | `4` | Initial centred cover index when uncontrolled (default 4, matching official Preview demo). |
| `ItemNameFormat` | `string` | `"{0} of {1}"` | Position announcement format; {0} is 1-based position and {1} is cover count. |
| `Label` | `string` | `"Covers"` | Accessible name for the cover stage (default "Covers"). |
| `Perspective` | `float` | `650` | Distance from the eye to the covers in px (default 650, matching `CoverFlowToken.Perspective`). |
| `ReflectionGap` | `float` | `3` | Vertical gap in px between a cover and its reflection (default 3). |
| `ReflectionHeight` | `float` | `0.32` | Height of the floor reflection as a share of the cover's height (default 0.32). |
| `SelectedIndex` | `int?` | `null` | Controlled index of the centred cover; when null, the control manages selection internally. |
| `ShowNavigationControls` | `bool` | `true` | Whether subtle previous/next chevron buttons flank the caption (default true). |
| `ShowsReflection` | `bool` | `true` | Whether the covers stand on a glossy floor with mirrored reflections under them (default true). |
| `SideScale` | `float` | `0.86` | Scale of a turned side cover relative to the centred cover (default 0.86). |
| `SideSpacing` | `float` | `52` | Horizontal spacing between consecutive side covers in px (default 52). |
| `TiltAngle` | `float` | `55` | How far the side covers turn in degrees (default 55, clamped to 0..80; 0 lays them flat). |
| `Items` | `IReadOnlyList<CoverFlowItem>?` | `null` | The covers to show; defaults to the twelve official ArcGallery albums when null or empty. |
| `OnItemInvoked` | `Action<int, CoverFlowItem>?` | `null` | Raised when the centred cover is clicked/tapped or Enter/Space is pressed. |
| `OnSelectionChanged` | `Action<int, CoverFlowItem>?` | `null` | Raised whenever the centred cover index changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `CoverFlowItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | The first line under the centred cover, such as an album or book title. |
| `Subtitle` | `string?` | `—` | The second line under the centred cover, such as the artist or author. |
| `Image` | `Bitmap?` | `—` | Optional cover bitmap rendered with UniformToFill cropping and mirrored floor reflection. |
| `Painter` | `Action<DrawingContext, Rect, TextEngine>?` | `—` | Optional custom vector/typography painter for procedural cover artwork. |
| `PaletteIndex` | `int?` | `—` | Optional editorial palette/motif index when neither Image nor Painter is supplied. |
| `AccentColor` | `Color?` | `—` | Optional accent color override for procedural cover artwork. |
| `Tag` | `object?` | `—` | Arbitrary caller payload associated with this cover. |

## Related

- [Folder stack](/arc/folder-stack): Interactive layered folder preview fanning cards on hover/click.
- [Infinite moodboard](/arc/infinite-moodboard): Pannable spatial moodboard canvas of curated visual tiles.
- [Lightbox gallery](/arc/lightbox-gallery): Thumbnail grid opening into a focused lightbox preview.
- [Photo grid](/arc/photo-grid): Responsive masonry/bento photographic gallery layout.
- [Product gallery](/arc/product-gallery): Multi-angle product showcase with thumbnail strip and zoom.

## Source

- `src/AwA.Arc.Special.Visuals/Galleries/CoverFlow.cs`
- NuGet package: `AwAUI.Arc.Special`
