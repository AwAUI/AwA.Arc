---
title: "Gravity well"
summary: "A grid of square tiles that bends toward the pointer like spacetime around a heavy mass, shrinking and sinking into the well while clicks radiate 900 px/s shockwaves."
---

<Demo name="GravityWell" />

## When to use

`GravityWell` arranges square tiles in a responsive grid and warps them around the pointer as if a gravitational mass sat beneath it. Tiles near the well lean inward, shrink down toward `0.56×`, dim slightly, and sink beneath shallower neighbors on underdamped springs; clicking, tapping, or pressing `Space`/`Enter` launches a 900 px/s shockwave outward that kicks each tile away from the origin and flashes its 2 px accent ring as the front passes. Without `Children`, `GravityWell` renders a self-contained standalone grid with a `"Pulse"` action button; with `Children`, every child node becomes a square tile clipped to `TileCornerRadius`.

- **Team, customer, and partner walls**: display dozens of avatars, logos, or badges in a playful interactive grid.
- **Landing-page moodboards and swatch showcases**: convey the breadth of a visual collection in a compact block.
- **Interactive decorative sets**: stickers, icons, or color tiles that invite exploration and shockwave triggers.

## When not to use

- **Grids requiring accurate scanning or click targeting** such as file pickers or action launchers: tiles shift away under the pointer; use a static layout or [Photo grid](/arc/photo-grid).
- **Large galleries of hundreds of items**: every tile runs an individual spring simulation; keep collections around 30–60 tiles or use a virtualized grid.

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and Special Motion controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Special

<GravityWell Label="Team" Columns="6" Gap="8" Radius="150" Strength="1">
    <div class="w-full h-full" style="background: #d9c2a5;" />
    <div class="w-full h-full" style="background: #b8c7a3;" />
    <div class="w-full h-full" style="background: #a9bcd6;" />
    <div class="w-full h-full" style="background: #d9b4be;" />
    <div class="w-full h-full" style="background: #c7c1d9;" />
    <div class="w-full h-full" style="background: #b9d4cf;" />
</GravityWell>
```

### Programmatic C# usage and shockwave handling

```csharp
using AwA.Arc.Special;
using AwAUI.UI;

var well = new GravityWell
{
    Label = "Customers",
    Columns = 0, // auto-fill as many columns >= MinTileSize (56 px) as fit
    MinTileSize = 56.0,
    Gap = 8.0,
    Radius = 150.0,
    Strength = 1.0,
    TileCornerRadius = 12f,
    Children = [.. BuildCustomerTiles()],
    OnPulse = e => ShuffleCustomers(e.Origin),
};

// Trigger a shockwave programmatically:
well.Pulse(new Point(180f, 120f));
```

### Columns, reach, and strength

- **Responsive columns**: leave `Columns` at `0` (default with `Children`) to auto-fill as many square columns as stay at least `MinTileSize` wide (56 px default), sharing remaining width evenly across `Gap` (8 px default). Set `Columns > 0` only when the grid must maintain a fixed column count across all widths.
- **Reach & pull**: `Radius` (default 150 px) sets how far the well bends surrounding tiles; `Strength` (default `1.0`, typically `0` to `1.5`) scales pull depth and shrink intensity.
- **Shockwave callbacks**: `OnPulsed` receives `Point` and `OnPulse` receives `GravityWellPulseEventArgs` (with `Origin` in local grid pixels) whenever a click, tap, `Space`, `Enter`, or `Pulse(Point)` launches a wave.

## Anatomy and states

1. **Grid container**: CSS grid (`repeat(auto-fill, minmax(MinTileSize, 1fr))` or fixed columns) keeping every tile in its DOM slot (`aspect-ratio: 1 / 1`) so screen-reader order never scrambles when tiles overlap visually.
2. **Tile wrapper & clipper**: clips each child to `TileCornerRadius` (default 12 px) over a muted surface background (`bg-surface-muted`) and hosts a 2 px accent flash ring (`border-radius: TileCornerRadius + 2px`).
3. **Standalone canvas mode** (when `Children` is `null` or empty): renders a `Width × Height` (`440 × 268` default) `DrawingSurface` grid (`Columns` × `Rows`) with a `"Pulse"` button and hint footer.

### Content guidelines

Use a cohesive set of ~30–60 square assets (center-cropped photos or logos) and name the grid meaningfully via `Label` (`"Team"`, `"Customers"`). Avoid placing clickable buttons or links inside moving tiles because the gravitational pull shifts targets away from the pointer.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Critically damped well & underdamped tile wake**: the well center tracks the pointer smoothly without overshooting, while each tile settles on its own underdamped spring—deep tiles lean inward, shrink toward `0.56×`, dim, and drop in z-index beneath shallower neighbors.
- **900 px/s shockwave**: clicking or pressing `Space`/`Enter` sends an expanding ring outward; as its front crosses each tile, it kicks the tile away from `Origin`, dips scale briefly, and flashes its 2 px accent ring.
- **Zero-rebuild updates**: every frame writes only imperative transforms, opacity, and z-index (`SetStyleOverride`) or repaints `DrawingSurface`, stopping automatically when all springs reach rest.
- Honors `ArcThemeManager.MotionLevel` (and `MotionLevelOverride`): **Full** runs gravitational bending and shockwave kicks; **Reduced** holds tiles stationary and only flashes accent rings on shockwaves; **Off** snaps everything to rest immediately.

## Accessibility and keyboard

- Renders as a focusable `role="group"` named by `Label` with `aria-roledescription="gravity well"`; child tiles retain their own accessible names and DOM reading order regardless of visual stacking.
- Keyboard focus highlights the current tile under the well and shows a 2 px focus ring; pointer focus shows none.

| Key | Action |
| --- | --- |
| `Tab` | Focuses the grid and places the well on the current tile (`CurrentIndex`) |
| `ArrowLeft` / `ArrowRight` | Moves the keyboard well to the previous or next tile |
| `ArrowUp` / `ArrowDown` | Moves the keyboard well one row up or down |
| `Home` / `End` | Jumps the keyboard well to the first or last tile |
| `Space` / `Enter` | Emits a shockwave pulse centered on the current tile |

## API reference

Public properties, callbacks, and methods on `GravityWell`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Columns` | `int` | `0` | Fixed column count; `0` auto-fills columns at least `MinTileSize` wide when `Children` are supplied (standalone mode uses 6). |
| `Gap` | `double` | `8` | Gap between adjacent tiles in logical pixels. |
| `Height` | `float` | `268` | Height in logical pixels for standalone mode; rich mode sizes naturally by tile rows. |
| `Label` | `string` | `"Gravity well"` | Accessible name of the gravity well grid group. |
| `MinTileSize` | `double` | `56` | Minimum tile width in logical pixels when `Columns` is `0`. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `Radius` | `double` | `150` | Reach radius of the gravitational well in logical pixels. |
| `Rows` | `int` | `4` | Row count in standalone fallback mode when `Children` is empty. |
| `Strength` | `double` | `1` | Gravitational pull strength multiplier (`0` to `~1.5`). |
| `TileCornerRadius` | `float` | `12` | Corner radius of each square tile in logical pixels. |
| `Width` | `float` | `440` | Explicit width in logical pixels (standalone defaults to `440`; rich mode fills container width unless set). |
| `OnPulse` | `Action<GravityWellPulseEventArgs>?` | `null` | Invoked with `GravityWellPulseEventArgs` whenever a shockwave starts. |
| `OnPulsed` | `Action<Point>?` | `null` | Invoked with the origin `Point` whenever a shockwave starts. |
| `Children` | `NodeList?` | `null` | Child nodes rendered as square tiles inside the grid. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Additional inline CSS styles appended to the root container. |
| `ColumnCount` | `int` | `read-only` | Effective number of columns in the current grid layout. |
| `CurrentIndex` | `int` | `read-only` | Tile index currently targeted by keyboard focus. |
| `TileSize` | `double` | `read-only` | Side length of each square tile in logical pixels. |

Imperative method:

- `void Pulse(Point origin)`: triggers a shockwave pulse from `origin` (local grid pixels) and invokes `OnPulsed` and `OnPulse`.

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full gravitational spring bending, tile scale/opacity/z-index shifts, and shockwave ring flashes. |
| `Reduced` | `1` | Keeps tiles stationary while shockwaves flash the 2 px accent rings. |
| `Off` | `2` | All motion disabled; tiles remain static with no shockwave rings. |

### `GravityWellPulseEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Origin` | `Point` | `—` | Coordinates where the shockwave started, in logical pixels from the top-left of the grid. |

## Related

- [Dot grid](/arc/dot-grid): Spring-animated dot matrix with radial lens glow and click shockwave ripples.
- [Image trail](/arc/image-trail): Kinetic stack of preview frames trailing behind cursor movement.
- [Carousel](/arc/carousel): Focused slide-by-slide viewer for inspecting individual images.
- [Card stack](/arc/card-stack): Draggable stacked cards for interactive browsing.

## Source

- `src/AwA.Arc.Special.Motion/Cursor/GravityWell.cs`
- NuGet package: `AwAUI.Arc.Special`
