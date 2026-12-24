---
title: "Cursor trail draw"
summary: "An interactive whiteboard where ink thins with speed or pen pressure, a laser pointer fades on its own, and rough shapes spring clean on release."
---

<Demo name="CursorTrailDraw" />

## When to use

`CursorTrailDraw` is a compact sketching board with a floating toolbar. Ink trails the pointer with exponential smoothing and derives stroke width from pen pressure or pointer velocity (thinning on fast sweeps and tapering at both ends). When shape snapping is active, rough circles, ellipses, rectangles, squares, triangles, quads, and straight lines spring into crisp geometry on release while a floating `"Keep original"` chip offers a one-click revert. Switching to the laser pointer leaves a self-thinning, fading trail without adding permanent items to the board.

- **Design reviews, planning, and teaching**: sketch quick boxes, flows, and circles that snap into clean diagrams.
- **Live walkthroughs and product demos**: point with the laser pointer during explanations while the trail clears itself automatically.
- **Interactive landing pages**: let visitors try sketching and shape recognition immediately without opening a full canvas editor.

## When not to use

- **Capturing a legal or form signature**: use [Signature pad](/arc/signature-pad), which optimizes for smooth signature capture and export.
- **Pinning threaded comments onto screenshots**: attach annotations directly to the media item.
- **Full vector editors** requiring multi-selection, layers, text boxes, or infinite zoomable canvases.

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

<CursorTrailDraw Label="Release plan sketch"
                 PlaysIntro="true"
                 PenSize="4"
                 Smoothing="0.5"
                 OnItemsChanged="@HandleItemsChanged" />
```

### Programmatic C# usage and saving sketches

`OnItemsChanged` reports every stroke added, shape snapped, reverted (`KeepAsDrawn`), undone, or cleared. Every `CursorTrailDrawItem` stores centerline coordinates in a 1000-unit board coordinate space (`UnitsWide = 1000.0`), so sketches scale cleanly across board sizes. Capture the instance via `OnReady` to load saved sketches with `SetItems(...)` (which does not fire `OnItemsChanged`) or call `Undo()`, `Clear()`, `KeepAsDrawn()`, and `PlayIntro()`.

```csharp
using AwA.Arc.Special;

var board = new CursorTrailDraw
{
    Label = "Onboarding screen review",
    PlaysIntro = false,
    Inks =
    [
        new CursorTrailDrawInk("ink", "Ink"),
        new CursorTrailDrawInk("accent", "Accent"),
    ],
    OnItemsChanged = (change, item, allItems) =>
    {
        savedSketch = allItems;
    },
};
```

### Inks, tools, and feel

- **Inks**: when `Inks` is omitted, defaults to Ink, Accent, and Red. An ink with `Color == null` automatically tracks theme tokens (`"accent"` uses `AccentColor` or theme `Accent`, `"red"` uses Danger, and any other id uses theme foreground).
- **Controlled or uncontrolled**: bind `Tool`, `SelectedInkId`, and `IsSnapEnabled` or let the floating toolbar manage them interactively.
- **Tuning**: `PenSize` sets base width at half pressure (default 4 px); `Smoothing` (0..1, default 0.5) adjusts tip lag (~21.2 ms at 0.5); `LaserFade` (default 700 ms) sets laser tail lifetime; `Speed` scales snap springs, laser fade, and intro playback.

## Anatomy and states

1. **Header**: `Label` heading (`aria-level="3"`) on the left and tabular live item count on the right.
2. **Board surface**: `DrawingSurface` scaled to 1000 board units wide (16:10 aspect ratio, switching to 4:5 below 560 px) with a subtle dot grid, empty-board `Hint`, and polite `aria-live` status announcements.
3. **Floating snap chip**: appears top-center after a shape snaps clean, offering a `"Keep original"` button that springs the item back to its raw freehand stroke (`KeepAsDrawn()`).
4. **Floating toolbar**: pen/laser tool toggles, ink swatches, shape-snapping toggle, undo, and clear buttons.

### Content guidelines

Give each board a descriptive `Label` (`"Release plan sketch"`, `"Architecture whiteboard"`) because it serves as both the visible heading and accessible region name. Keep `Inks` to 2–4 distinct swatches and disable `PlaysIntro` when loading persisted user drawings.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Intro sketch** (`PlaysIntro="true"`): when starting empty, draws a rough box and circle that snap clean, joins them with an accent line, and sweeps the laser pointer beneath the circle; any pointer or keyboard input takes over immediately.
- **Shape snap spring**: recognized strokes (lines snapped to 0°/45°/90° within 7°, circles, ellipses, leveled rectangles/squares within 10°, triangles, and quads) resample to 96 points and spring into exact geometry with ~10% overshoot; `"Keep original"` springs back along the same path.
- **Laser trail**: thins from head to tail and fades over `LaserFade`.
- Honors `ArcThemeManager.MotionLevel` (and `MotionLevelOverride`) and `IsPaused`: **Full** plays all springs, smoothing, and fades; **Reduced** or `IsPaused="true"` lands shapes immediately and renders only the laser dot; **Off** snaps everything immediately. All rendering occurs directly on `DrawingSurface` with zero per-frame DOM rebuilds.

## Accessibility and keyboard

- The board `DrawingSurface` is focusable (`TabIndex = 0`, `role="region"`) with a descriptive `aria-label` and `aria-description` summarizing keyboard drawing controls and current board contents by shape.
- Toolbar buttons expose `aria-pressed` states and keyboard navigation; a polite live region announces snaps, strokes, undo, clear, and tool/ink switches.

| Key | Action |
| --- | --- |
| `Arrow` keys (with two held for diagonals) | Moves the keyboard drawing cursor across the board (`Shift+Arrow` moves slower) |
| `Space` / `Enter` | Puts the pen down or lifts it to complete a stroke |
| `Escape` | Cancels the stroke currently in progress |
| `P` / `L` | Switches between Pen and Laser tools |
| `S` | Toggles shape snapping on or off |
| `Ctrl+Z` / `Cmd+Z` | Undoes the last item on the board |

## API reference

Public properties and callbacks on `CursorTrailDraw`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | Override color for the accent ink, laser pointer, and active tool indicator. |
| `Height` | `float` | `0` | Fixed canvas height in logical pixels; `0` uses 16:10 (or 4:5 below 560 px) aspect ratio. |
| `Hint` | `string` | `"Sketch a rough circle, box or line and it tidies itself up."` | Centered hint displayed on an empty board; empty string hides it. |
| `IsPaused` | `bool` | `false` | Freezes animations (shapes snap immediately, laser shows dot only) while drawing remains active. |
| `IsSnapEnabled` | `bool?` | `null` | Optional controlled shape-snapping toggle. |
| `Label` | `string` | `"Whiteboard"` | Visible heading and accessible name of the board. |
| `LaserFade` | `TimeSpan` | `700ms` | Duration before laser trails fade away. |
| `MaxWidth` | `float?` | `904` | Maximum card width in logical pixels. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `PenSize` | `double` | `4` | Pen width in logical px at half pressure (thins with speed and tapers at ends). |
| `PlaysIntro` | `bool` | `true` | Plays a short introductory sketch when mounted empty. |
| `SelectedInkId` | `string?` | `null` | Optional controlled ink identifier. |
| `Smoothing` | `double` | `0.5` | Tip smoothing lag from `0` (raw) to `1` (very smooth; ~21.2 ms at `0.5`). |
| `Speed` | `double` | `1` | Speed multiplier for snap springs, laser fade, and intro playback. |
| `Tool` | `CursorTrailDrawTool?` | `null` | Optional controlled active tool (`Pen` or `Laser`). |
| `Width` | `float` | `0` | Fixed canvas width in logical pixels; `0` fills available width up to `MaxWidth`. |
| `Inks` | `IReadOnlyList<CursorTrailDrawInk>?` | `null` | Available ink swatches; defaults to Ink, Accent, and Red. |
| `OnItemsChanged` | `Action<CursorTrailDrawChange, CursorTrailDrawItem?, IReadOnlyList<CursorTrailDrawItem>>?` | `null` | Invoked whenever items are added, snapped, reverted, undone, or cleared. |
| `OnReady` | `Action<CursorTrailDraw>?` | `null` | Invoked once mounted for calling `Undo()`, `Clear()`, `KeepAsDrawn()`, `SetItems()`, or `PlayIntro()`. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Items` | `IReadOnlyList<CursorTrailDrawItem>` | `read-only` | Committed items currently on the board (oldest first). |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full snap spring animations, intro playback, chip springs, and laser fade trail. |
| `Reduced` | `1` | Shapes land immediately, laser shows dot only, and UI transitions skip spatial travel. |
| `Off` | `2` | All motion disabled; strokes, snaps, and clears update instantaneously. |

### `CursorTrailDrawChange` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Added` | `0` | A freehand stroke landed on the board. |
| `Snapped` | `1` | A stroke was recognized and snapped into a clean geometric shape. |
| `KeptAsDrawn` | `2` | A snapped shape was reverted back to its original freehand stroke. |
| `Undone` | `3` | The most recent item was removed via undo. |
| `Cleared` | `4` | All items were cleared from the board. |

### `CursorTrailDrawInk` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for the ink swatch (`"ink"`, `"accent"`, `"red"`, or custom). |
| `Label` | `string` | `—` | Display label and accessible name for the swatch button. |
| `Color` | `Color?` | `null` | Optional explicit ink color; `null` resolves dynamically from theme tokens. |
| `IsEnabled` | `bool` | `true` | Whether this ink can be selected in the toolbar. |
| `IsVisible` | `bool` | `true` | Whether this ink appears in the toolbar (hidden inks preserve existing strokes). |

### `CursorTrailDrawItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier for the board item. |
| `Shape` | `CursorTrailDrawShape` | `—` | Recognized shape category or `Stroke` for freehand ink. |
| `InkId` | `string` | `—` | Identifier of the ink swatch used to draw the item. |
| `Width` | `double` | `—` | Stroke width in board units. |
| `Points` | `IReadOnlyList<Point>` | `—` | Centerline points in 1000-unit-wide board coordinates. |

### `CursorTrailDrawShape` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Stroke` | `0` | Freehand ink kept as originally drawn. |
| `Line` | `1` | Recognized straight line segment (two endpoints). |
| `Circle` | `2` | Recognized circle geometry. |
| `Ellipse` | `3` | Recognized ellipse geometry. |
| `Rectangle` | `4` | Recognized rectangle (four corners). |
| `Square` | `5` | Recognized square (four equal-side corners). |
| `Triangle` | `6` | Recognized triangle (three corners). |
| `Quad` | `7` | Recognized general four-sided polygon (four corners). |

### `CursorTrailDrawTool` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Pen` | `0` | Draws permanent ink strokes onto the board (with optional shape snapping). |
| `Laser` | `1` | Temporary pointing trail that thins and fades automatically without modifying board items. |

## Related

- [Signature pad](/arc/signature-pad): Dedicated smooth ink pad for capturing and exporting signatures.
- [Dot grid](/arc/dot-grid): Spring-animated dot matrix with radial lens glow and click shockwave ripples.
- [Ink fluid](/arc/ink-fluid): Multi-layer watercolor & ink diffusion surface reacting to pointer strokes.
- [Image trail](/arc/image-trail): Kinetic stack of preview frames trailing behind cursor movement.

## Source

- `src/AwA.Arc.Special.Motion/Cursor/CursorTrailDraw.cs`
- NuGet package: `AwAUI.Arc.Special`
