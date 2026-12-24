---
title: "Infinite moodboard"
summary: "Pannable spatial moodboard canvas of curated visual tiles."
---

<Demo name="InfiniteMoodboard" />

## When to use

`InfiniteMoodboard` — Pannable spatial moodboard canvas of curated visual tiles.

- Use when you need pannable spatial moodboard canvas of curated visual tiles.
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

`InfiniteMoodboard` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Endless 2D editorial moodboard canvas (1:1 fidelity port of `AwA.Arc.InfiniteMoodboard`): deterministic toroidal tiling with zero overlap and non-repeating neighbors, world-locked spatial dot grid, smooth pointer drag with frame-rate-independent exponential momentum coasting, depth-driven parallax trailing and velocity tilt, cursor-centered wheel zoom + floating zoom/reset HUD, and a shared-element spring morph that expands any tile to fill the frame with pull-down-to-dismiss and reverse return flight.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `region`.
- **ARIA attributes**: `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: Endless 2D editorial moodboard canvas (1:1 fidelity port of `AwA.Arc.InfiniteMoodboard`): deterministic toroidal tiling with zero overlap and non-repeating neighbors, world-locked spatial dot grid, smooth pointer drag with frame-rate-independent exponential momentum coasting, depth-driven parallax trailing and velocity tilt, cursor-centered wheel zoom + floating zoom/reset HUD, and a shared-element spring morph that expands any tile to fill the frame with pull-down-to-dismiss and reverse return flight.

## API reference

Public properties and callbacks on `InfiniteMoodboard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CellHeight` | `float` | `220` | Height of one cell slot in the infinite tiling grid, in pixels (default 220, clamped 48..800). |
| `CellWidth` | `float` | `200` | Width of one cell slot in the infinite tiling grid, in pixels (default 200, clamped 48..800). |
| `Friction` | `double` | `0.94` | Per-60Hz-frame momentum retention factor while coasting (default 0.94, clamped 0.5..0.995). |
| `Gap` | `float` | `18` | Minimum spacing between adjacent cells in pixels (default 18, clamped 0..160). |
| `Height` | `float` | `420` | Viewport height in pixels (default 420, clamped to at least 240). |
| `IsZoomEnabled` | `bool` | `true` | Whether clicking/activating a photo expands it full frame and wheel zoom is enabled (default true). |
| `Label` | `string` | `"Moodboard"` | Accessible name of the moodboard region (default "Moodboard"). |
| `SelectedItem` | `MoodboardItem?` | `null` | Optional controlled/initial expanded item. |
| `ShowCaptions` | `bool` | `true` | Whether the floating caption pill is displayed beneath the expanded photo (default true). |
| `ShowZoomControls` | `bool` | `true` | Whether the floating top-right zoom and reset HUD pill is displayed on the canvas (default true). |
| `Width` | `float?` | `null` | Optional explicit viewport width in pixels; when null, fills container width (`w-full`). |
| `Items` | `IReadOnlyList<MoodboardItem>?` | `null` | The items tiled infinitely across the canvas; defaults to the 12 official ArcGallery editorial studies. |
| `OnItemInvoked` | `Action<MoodboardItem, int>?` | `null` | Invoked when a tile is clicked/tapped or activated with Enter/Space. |
| `OnReady` | `Action<InfiniteMoodboard>?` | `null` | Optional callback receiving the mounted InfiniteMoodboard instance for imperative control (e.g. ResetView, Close). |
| `OnSelectionChanged` | `Action<MoodboardItem, MoodboardItem>?` | `null` | Invoked whenever the expanded photo selection changes (opened, switched, or closed). |
| `Class` | `string?` | `null` | Optional extra CSS/Tailwind classes for the outer moodboard frame. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `IsExpanded` | `bool` | `not extracted` | Read-only is expanded state exposed by the component. |

## Supporting types

### `MoodboardItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | An optional stable identifier for deterministic procedural art and aspect ratio seeding. |
| `Title` | `string` | `—` | The item's title, displayed in the expanded caption bar and exposed for accessibility. |
| `Caption` | `string?` | `—` | An optional secondary caption or description shown in the expanded lightbox view. |
| `Image` | `Bitmap?` | `—` | Optional bitmap image rendered with UniformToFill cropping. When null, the moodboard renders an OKLCH editorial gradient and geometric motif composition derived from AccentColor. |
| `Painter` | `Action<DrawingContext, Rect>?` | `—` | Optional custom procedural painter invoked inside the clipped card bounds when Image is null. |
| `AspectRatio` | `double` | `—` | The item's width divided by its height. 0 (default) uses Image's natural aspect ratio or a deterministic editorial ratio from `AwA.Arc`. |
| `AccentColor` | `Color?` | `—` | Optional accent seed color used for the built-in OKLCH procedural artwork. |
| `IsEnabled` | `bool` | `—` | Whether the item can be focused, invoked and expanded (default true). |
| `IsVisible` | `bool` | `—` | Whether the item is tiled onto the board and included in navigation (default true). |

## Related

- [Cover flow](/arc/cover-flow): Projective 3D perspective album carousel with mirrored floor reflections.
- [Folder stack](/arc/folder-stack): Interactive layered folder preview fanning cards on hover/click.
- [Lightbox gallery](/arc/lightbox-gallery): Thumbnail grid opening into a focused lightbox preview.
- [Photo grid](/arc/photo-grid): Responsive masonry/bento photographic gallery layout.
- [Product gallery](/arc/product-gallery): Multi-angle product showcase with thumbnail strip and zoom.

## Source

- `src/AwA.Arc.Special.Visuals/Galleries/InfiniteMoodboard.cs`
- NuGet package: `AwAUI.Arc.Special`
