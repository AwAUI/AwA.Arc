---
title: "Cursor trail draw"
summary: "Freehand fading ink & laser trail canvas following pointer gestures."
---

<Demo name="CursorTrailDraw" />

## When to use

`CursorTrailDraw` — Freehand fading ink & laser trail canvas following pointer gestures.

- Use when you need freehand fading ink & laser trail canvas following pointer gestures.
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
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`CursorTrailDraw` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Ink follows the pointer with sub-stepped exponential smoothing and takes its width from pen pressure or pointer velocity (thinning with speed and tapering at both ends); the laser pointer leaves a thinning, self-fading trail; and rough circles, ellipses, rectangles, squares, triangles, quads, and straight lines spring into clean shapes on release with a floating chip offering "Keep original".
- All per-frame animation renders directly onto DrawingSurface via `InvalidatePaint()` with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-description`, `aria-hidden`, `aria-level`, `aria-live`, `aria-pressed`.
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

- **Responsive**: Freehand fading ink & laser trail canvas following pointer gestures.
- **Responsive**: Ink follows the pointer with sub-stepped exponential smoothing and takes its width from pen pressure or pointer velocity (thinning with speed and tapering at both ends); the laser pointer leaves a thinning, self-fading trail; and rough circles, ellipses, rectangles, squares, triangles, quads, and straight lines spring into clean shapes on release with a floating chip offering "Keep original".
- **Performance**: All per-frame animation renders directly onto DrawingSurface via `InvalidatePaint()` with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `CursorTrailDraw`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | Optional override color for the accent ink, the laser, and the picked tool; null uses theme Accent. |
| `Height` | `float` | `0` | Optional fixed canvas height in logical pixels. Leave 0 to follow 16:10 (or 4:5 below 560 px) aspect ratio. |
| `Hint` | `string` | `"Sketch a rough circle, box or line and it tidies itself up."` | Helper hint displayed centered on an empty board; empty string hides it. |
| `IsPaused` | `bool` | `false` | Stops all animation: shapes land at once and the laser shows only its dot. Drawing still works. |
| `IsSnapEnabled` | `bool?` | `null` | Optional controlled shape-snapping toggle. |
| `Label` | `string` | `"Whiteboard"` | Heading and accessible name of the board (default "Whiteboard"). |
| `LaserFade` | `TimeSpan` | `TimeSpan` | How long laser trails linger before fading out (default 700 ms). |
| `MaxWidth` | `float?` | `904` | Optional maximum card width in logical pixels (default 904, matching official ArcGallery). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to MotionLevel). |
| `PenSize` | `double` | `4` | Pen width in logical px at half pressure (default 4.0); strokes thin with speed and taper at both ends. |
| `PlaysIntro` | `bool` | `true` | Whether the board plays a short sketch once when it starts empty (default true): a rough box and circle snap clean, an accent line joins them, then the laser sweeps under the circle. |
| `SelectedInkId` | `string?` | `null` | Optional controlled ink id. |
| `Smoothing` | `double` | `0.5` | How far the ink trails the pointer, from 0 (raw) to 1 (very smooth); default 0.5 (~21 ms). |
| `Speed` | `double` | `1` | Multiplies the speed of the snap spring, the laser fade, and the intro (default 1.0). |
| `Tool` | `CursorTrailDrawTool?` | `null` | Optional controlled active tool. |
| `Width` | `float` | `0` | Optional fixed canvas width in logical pixels. Leave 0 for responsive width up to MaxWidth. |
| `Inks` | `IReadOnlyList<CursorTrailDrawInk>?` | `null` | Available ink swatches; defaults to Ink, Accent, and Red. |
| `OnItemsChanged` | `Action<CursorTrailDrawChange, CursorTrailDrawItem, IReadOnlyList<CursorTrailDrawItem>>?` | `null` | Invoked whenever strokes are added, snapped, reverted, undone, or cleared. |
| `OnReady` | `Action<CursorTrailDraw>?` | `null` | Invoked once when this instance is mounted so parents can invoke PlayIntro or SetItems. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Items` | `IReadOnlyList<CursorTrailDrawItem>` | `not extracted` | Items rendered or managed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `CursorTrailDrawChange` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Added` | `0` | A freehand stroke landed. |
| `Snapped` | `1` | A stroke landed and snapped to a clean shape. |
| `KeptAsDrawn` | `2` | A snapped shape went back to the stroke as drawn. |
| `Undone` | `3` | The last item was removed. |
| `Cleared` | `4` | Every item was removed. |

### `CursorTrailDrawInk` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Heading and accessible name of the board (default "Whiteboard"). |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `IsEnabled` | `bool` | `—` | Whether this ink can be picked in the toolbar (default true). |
| `IsVisible` | `bool` | `—` | Whether this ink is shown in the toolbar (default true). Items drawn with a hidden ink keep their color. |

### `CursorTrailDrawItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Shape` | `CursorTrailDrawShape` | `—` | Structured data supplied by the consuming application. |
| `InkId` | `string` | `—` | Text data supplied by the consuming application. |
| `Width` | `double` | `—` | Optional fixed canvas width in logical pixels. Leave 0 for responsive width up to MaxWidth. |
| `Points` | `IReadOnlyList<Point>` | `—` | Collection data supplied by the consuming application. |

### `CursorTrailDrawShape` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Stroke` | `0` | Freehand ink, kept as drawn. |
| `Line` | `1` | A straight line (two points). |
| `Circle` | `2` | A circle (its outline as points). |
| `Ellipse` | `3` | An ellipse (its outline as points). |
| `Rectangle` | `4` | A rectangle (four corners). |
| `Square` | `5` | A square (four corners). |
| `Triangle` | `6` | A triangle (three corners). |
| `Quad` | `7` | Any other four-sided shape (four corners). |

### `CursorTrailDrawTool` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Pen` | `0` | Ink that stays on the board; rough shapes snap clean when snapping is on. |
| `Laser` | `1` | A pointer that leaves a short trail which fades on its own; nothing is added to the board. |

## Related

- [Dot grid](/arc/dot-grid): Spring-animated dot matrix with radial lens glow and click shockwave ripples.
- [Gesture onboarding](/arc/gesture-onboarding): Animated pointer/touch gesture cue for first-run walkthroughs.
- [Gravity well](/arc/gravity-well): Orbital particle canvas with gravitational lensing pull and click shockwaves.
- [Image trail](/arc/image-trail): Kinetic stack of preview frames trailing behind cursor movement.
- [Ink fluid](/arc/ink-fluid): Multi-layer watercolor & ink diffusion surface reacting to pointer strokes.

## Source

- `src/AwA.Arc.Special.Motion/Cursor/CursorTrailDraw.cs`
- NuGet package: `AwAUI.Arc.Special`
