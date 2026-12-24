---
title: "Infinite moodboard"
summary: "Endless 2D toroidal moodboard canvas with momentum coasting, depth parallax, cursor-centered wheel zoom, and shared-element spring lightbox."
---

<Demo name="InfiniteMoodboard" />

## When to use

`InfiniteMoodboard` arranges photographs and visual studies across a boundless two-dimensional plane that wraps seamlessly in every direction using deterministic toroidal tiling with zero overlap and non-repeating neighbors. Dragging throws the canvas with exponential momentum coasting while each tile carries a subtle parallax depth and velocity tilt. Clicking or activating any tile expands it in a continuous shared-element spring morph over a blurred scrim, supporting pull-down-to-dismiss and reverse return flight.

- **Creative references and mood boards**: exploratory walls of photography, materials, color palettes, and sketches meant for spatial roaming.
- **Editorial portfolios and archives**: visual collections where visitors discover studies freely and inspect any tile full frame without leaving the board.
- **Design direction reviews**: curated reference sets where built-in OKLCH procedural compositions tinted by `AccentColor` render immediately even before external bitmaps load.

## When not to use

- **Ordered lists or searchable catalogs**: an infinite wraparound plane has no fixed start or end; use [Photo grid](/arc/photo-grid) when reading order or live filtering matters.
- **Deep inspection of high-resolution photos**: when visitors need pan-and-zoom inside individual images plus rotation tools, use [Lightbox gallery](/arc/lightbox-gallery).
- **Fixed product angle strips**: for several views of a single item alongside product copy, use [Product gallery](/arc/product-gallery).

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

<InfiniteMoodboard Label="Studio reference board"
                   Height="420"
                   CellWidth="188"
                   CellHeight="208"
                   Gap="18"
                   ShowZoomControls="true"
                   ShowCaptions="true"
                   Items="@studies" />
```

### C#

```csharp
using AwA.Arc.Special;
using AwAUI;

var studies = new[]
{
    new MoodboardItem
    {
        Id = "kiln-glaze",
        Title = "Kiln glaze No. 4",
        Caption = "Stoneware test tile fired in reduction at 1,280 °C.",
        AccentColor = Color.FromRgb(0xC9, 0x6A, 0x4B),
        AspectRatio = 0.78,
    },
    new MoodboardItem
    {
        Id = "harbour-dusk",
        Title = "Harbour dusk",
        Caption = "Sodium streetlamps reflecting across slack tide.",
        AccentColor = Color.FromRgb(0x2E, 0x4A, 0x7D),
        AspectRatio = 1.48,
    },
};

InfiniteMoodboard? boardRef = null;
var board = new InfiniteMoodboard
{
    Label = "Studio reference board",
    Height = 420f,
    CellWidth = 188f,
    CellHeight = 208f,
    Gap = 18f,
    Friction = 0.94,
    Items = studies,
    OnReady = instance => boardRef = instance,
    OnSelectionChanged = (_, next) => Console.WriteLine(next is null ? "Board" : $"Viewing {next.Title}"),
    OnItemInvoked = (item, index) => Console.WriteLine($"Invoked #{index}: {item.Title}"),
};
```

### Grid geometry, momentum, and zoom

- `CellWidth` (`200`, clamped `48..800`) and `CellHeight` (`220`, clamped `48..800`) set the bounding cell slot on the toroidal grid, while `Gap` (`18`, clamped `0..160`) enforces minimum clearance between neighboring tiles.
- `Friction` (`0.94`, clamped `0.5..0.995`) sets per-60Hz-frame momentum retention during coasting.
- `ShowZoomControls` (`true`) displays the top-right zoom and reset HUD pill; when `IsZoomEnabled` is `true`, wheel zooming centers around the cursor and clicking a tile expands it full frame.
- Use `OnReady` to capture the mounted instance for imperative navigation: `Open(item)`, `Close()`, `PanBy(dx, dy)`, `SetZoom(nextZoom, viewportPivot)`, and `ResetView()`.

### Best practices

- Supply at least 8–12 distinct `MoodboardItem` entries so toroidal repetition stays well separated across wide viewports.
- Mix portrait, square, and landscape `AspectRatio` values to give the staggered grid an editorial rhythm.
- Provide `Title` (and optionally `Caption`) on each item so the expanded caption pill and screen readers describe every tile.
- Pair free-roaming boards with a visible `Reset view` action calling `ResetView()` so users can always glide back to the origin.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Momentum coasting & parallax**: Dragging tracks the pointer directly and coasts with frame-rate-independent exponential decay (`Friction`); tiles apply deterministic depth parallax and subtle velocity tilt painted directly onto a `DrawingSurface` with zero DOM rebuilds.
- **Shared-element spring morph**: Expanding a tile flies it from its live slot to fill the viewport while the world-locked dot grid and background recede behind a blurred scrim; pulling downward past the threshold or pressing `Escape` flies it cleanly back.
- **Motion levels**: Honors `ArcThemeManager.MotionLevel` — **Full** enables momentum coasting, parallax, tilt, and shared-element springs; **Reduced** crossfades expanded previews in place without coasting or tilt; **Off** snaps immediately.

## Accessibility and keyboard

- The canvas viewport exposes `role="region"` and `aria-label` from `Label`.
- Zoom HUD controls expose descriptive `aria-label` attributes (`Zoom in`, `Zoom out`, `Reset view`).
- Hidden items (`IsVisible = false`) are omitted from tiling, and disabled items (`IsEnabled = false`) cannot be invoked or expanded.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown` | On the board, pans the canvas; when expanded, `ArrowLeft` / `ArrowRight` steps to the previous or next item. |
| `Home` / `End` | On the board, resets view or moves to the end; when expanded, jumps to the first or last item. |
| `+` / `0` | Zooms in or resets zoom on the board. |
| `Enter` / `Space` | Invokes/expands the active tile, or closes the expanded photo. |
| `Escape` | Closes the expanded photo and returns to the board. |

## API reference

Public properties, methods, and callbacks on `InfiniteMoodboard`:

| Property / Method | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<MoodboardItem>?` | `null` | Items tiled across the infinite canvas; defaults to 12 curated editorial studies. |
| `SelectedItem` | `MoodboardItem?` | `null` | Controlled or initial expanded item (`null` shows the board). |
| `Width` | `float?` | `null` | Optional explicit viewport width in px; `null` fills container width (`w-full`). |
| `Height` | `float` | `420` | Viewport height in px (clamped to at least `240`). |
| `CellWidth` | `float` | `200` | Width of one toroidal grid cell in px (clamped `48..800`). |
| `CellHeight` | `float` | `220` | Height of one toroidal grid cell in px (clamped `48..800`). |
| `Gap` | `float` | `18` | Minimum clearance between adjacent cells in px (clamped `0..160`). |
| `Friction` | `double` | `0.94` | Per-60Hz-frame momentum retention factor while coasting (clamped `0.5..0.995`). |
| `IsZoomEnabled` | `bool` | `true` | Enables full-frame tile expansion and wheel/cursor zoom. |
| `ShowCaptions` | `bool` | `true` | Shows the floating title/caption pill beneath the expanded photo. |
| `ShowZoomControls` | `bool` | `true` | Shows the floating top-right zoom and reset HUD pill. |
| `Label` | `string` | `"Moodboard"` | Accessible name (`aria-label`) of the moodboard region. |
| `OnSelectionChanged` | `Action<MoodboardItem, MoodboardItem>?` | `null` | Invoked when expanded selection opens, switches, or closes (`oldItem`, `newItem`). |
| `OnItemInvoked` | `Action<MoodboardItem, int>?` | `null` | Invoked when a tile is clicked or activated with `Enter` / `Space`. |
| `OnReady` | `Action<InfiniteMoodboard>?` | `null` | Receives the mounted instance for imperative control. |
| `IsExpanded` | `bool` | `false` | Read-only state indicating whether a tile is currently expanded full frame. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the outer frame. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Open(item)` / `Close()` | `void` | `—` | Imperatively expands an item or closes the expanded view. |
| `PanBy(dx, dy)` / `ResetView()` | `void` | `—` | Pans the canvas by pixel deltas or glides back to `(0, 0)` at 1× zoom. |
| `SetZoom(nextZoom, viewportPivot)` | `void` | `—` | Imperatively sets zoom level, optionally anchored around a viewport point. |

## Supporting types

### `MoodboardItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | Optional stable identifier used for deterministic procedural art and ratio seeding. |
| `Title` | `string` | `""` | Tile title shown in the expanded caption bar and used for accessibility. |
| `Caption` | `string?` | `null` | Optional secondary caption shown in the expanded view. |
| `Image` | `Bitmap?` | `null` | Optional bitmap rendered with `UniformToFill`; falls back to OKLCH artwork when null. |
| `Painter` | `Action<DrawingContext, Rect>?` | `null` | Optional custom procedural painter invoked inside the clipped card bounds. |
| `AspectRatio` | `double` | `0` | Width divided by height (`0` uses the image's natural aspect ratio or a seeded ratio). |
| `AccentColor` | `Color?` | `null` | Optional accent seed color for built-in OKLCH procedural artwork. |
| `IsEnabled` | `bool` | `true` | Whether the item can be focused, invoked, and expanded. |
| `IsVisible` | `bool` | `true` | Whether the item is tiled onto the board and included in navigation. |

## Related

- [Lightbox gallery](/arc/lightbox-gallery): Finite thumbnail grid opening into a zoomable full-window lightbox.
- [Photo grid](/arc/photo-grid): Justified or masonry photo grid preserving each photo's aspect ratio.
- [Cover flow](/arc/cover-flow): Projective 3D perspective album carousel with mirrored reflections.
- [Gradient mesh](/arc/gradient-mesh): Interactive mesh gradient surface and ambient visual canvas.

## Source

- `src/AwA.Arc.Special.Visuals/Galleries/InfiniteMoodboard.cs`
- NuGet package: `AwAUI.Arc.Special`
