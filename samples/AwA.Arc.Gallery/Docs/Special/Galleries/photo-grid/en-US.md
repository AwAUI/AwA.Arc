---
title: "Photo grid"
summary: "Responsive masonry/bento photographic gallery layout."
---

<Demo name="PhotoGrid" />

## When to use

`PhotoGrid` — Responsive masonry/bento photographic gallery layout.

- Use when you need responsive masonry/bento photographic gallery layout.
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

`PhotoGrid` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Selected**: marks the active item with semantic accent/foreground tokens and keyboard focus tracking.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Selecting a photo (via click, Enter, or Space) opens it wide on a row of its own while sibling photos spring-glide around it via FLIP reflow.
- When the grid is resized, photos are added/removed/reordered (including live INotifyCollectionChanged collections), or the layout switches between Justified and Masonry, every photo glides smoothly on a single DrawingSurface with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `list`.
- **ARIA attributes**: `aria-label`, `aria-valuetext`.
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
| `Space` | Activates the focused control, toggles selection, or opens the menu. |

## Responsive and performance notes

- **Responsive**: Responsive masonry/bento photographic gallery layout.
- **Responsive**: When the grid is resized, photos are added/removed/reordered (including live INotifyCollectionChanged collections), or the layout switches between Justified and Masonry, every photo glides smoothly on a single DrawingSurface with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `PhotoGrid`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ColumnWidth` | `float` | `220` | The narrowest a masonry column gets before dropping a column (default 220). |
| `DefaultSelectedIndex` | `int` | `-1` | Initial selected photo index when uncontrolled (default -1). |
| `ImageNameFormat` | `string` | `"Photo {0} of {1}"` | How a photo is announced; {0} is its 1-based position and {1} is count (default "Photo {0} of {1}"). |
| `IsSelectionEnabled` | `bool` | `true` | Whether clicking or pressing Enter/Space selects a photo (default true). |
| `Label` | `string` | `"Photos"` | The grid's accessible name (default "Photos"). |
| `Layout` | `PhotoGridLayout` | `PhotoGridLayout.Justified` | Justified rows (default) or masonry columns. |
| `RowHeight` | `float` | `200` | The height a justified row aims for (default 200). |
| `SelectedIndex` | `int?` | `null` | Optional controlled selected photo index (-1 for none). When null, managed internally. |
| `SelectedMaxHeight` | `float` | `520` | The tallest the selected photo is drawn on its own row (default 520). |
| `ShowCaptionOnHover` | `bool` | `true` | Whether hovered and selected tiles reveal a subtle bottom editorial caption scrim (default true). |
| `Spacing` | `float` | `6` | Space between photos, both ways (default 6). |
| `Photos` | `IReadOnlyList<PhotoGridPhoto>?` | `null` | The photos to show. Accepts any IReadOnlyList{T}, including ObservableCollection{T} (changes are tracked live and animated with FLIP reflow). Defaults to GridPhotos when null. |
| `OnSelectionChanged` | `Action<int, PhotoGridPhoto>?` | `null` | Raised when the selected photo changes, passing the new index (-1 for none) and photo. |
| `OnSelectionIndicesChanged` | `Action<int, int, PhotoGridPhoto>?` | `null` | Raised when the selected photo changes, passing (oldIndex, newIndex, photo). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Count` | `int` | `not extracted` | Read-only count state exposed by the component. |

## Supporting types

### `PhotoGridLayout` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Justified` | `0` | Rows of even height that fill the width exactly: each row takes photos until they would be wider than the grid at the target height, then all of them are scaled together to fit. Every photo keeps its proportions; the last row keeps the target height. |
| `Masonry` | `1` | Columns of equal width; each photo goes to the shortest column at its own height. |

### `PhotoGridPhoto` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Optional stable identifier for this photo. |
| `Title` | `string` | `—` | Short editorial title shown in hover/selected captions. |
| `Description` | `string?` | `—` | What the photo shows, read by assistive technology and shown in captions. |
| `AspectRatio` | `double` | `—` | The picture's width divided by its height. Giving it lets the grid lay the photo out before it has loaded; 0 (the default) uses Image's intrinsic proportions when supplied, and 3:2 (1.5) until then. |
| `AccentColor` | `Color?` | `—` | Optional accent tint override for procedural editorial artwork. |
| `Image` | `Bitmap?` | `—` | Optional real photograph Bitmap rendered with UniformToFill cropping. |
| `SceneIndex` | `int?` | `—` | Optional landscape scene index (0..11) from PhotoGridArt. |
| `Painter` | `Action<DrawingContext, Rect>?` | `—` | Optional custom vector painter for procedural artwork. |
| `Tag` | `object?` | `—` | Arbitrary caller payload associated with this photo. |

## Related

- [Cover flow](/arc/cover-flow): Projective 3D perspective album carousel with mirrored floor reflections.
- [Folder stack](/arc/folder-stack): Interactive layered folder preview fanning cards on hover/click.
- [Infinite moodboard](/arc/infinite-moodboard): Pannable spatial moodboard canvas of curated visual tiles.
- [Lightbox gallery](/arc/lightbox-gallery): Thumbnail grid opening into a focused lightbox preview.
- [Product gallery](/arc/product-gallery): Multi-angle product showcase with thumbnail strip and zoom.

## Source

- `src/AwA.Arc.Special.Visuals/Galleries/PhotoGrid.cs`
- NuGet package: `AwAUI.Arc.Special`
