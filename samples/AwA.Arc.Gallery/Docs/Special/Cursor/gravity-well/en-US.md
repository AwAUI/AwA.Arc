---
title: "Gravity well"
summary: "Orbital particle canvas with gravitational lensing pull and click shockwaves."
---

<Demo name="GravityWell" />

## When to use

`GravityWell` — Orbital particle canvas with gravitational lensing pull and click shockwaves.

- Use when you need orbital particle canvas with gravitational lensing pull and click shockwaves.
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

`GravityWell` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Tiles near the critically damped gravitational well lean in, shrink, dim, and sink under shallower neighbors on their own underdamped springs; a click, tap, Space, or Enter sends a 900 px/s shockwave outward that kicks each tile once as its front passes and flashes its 2 px accent ring.
- Animates with ZERO per-frame DOM rebuilds via imperative SetStyleOverride and DrawingSurface + InvalidatePaint.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`, `aria-roledescription`.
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
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `Space` | Activates the focused control, toggles selection, or opens the menu. |

## Responsive and performance notes

- **Responsive**: A grid of square tiles that bends toward the pointer like spacetime around a heavy mass.

## API reference

Public properties and callbacks on `GravityWell`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Columns` | `int` | `0` | Fixed column count; 0 (the default with Children) fits as many columns as MinTileSize allows (CSS `repeat(auto-fill, minmax(MinTileSize, 1fr))`). |
| `Gap` | `double` | `8` | Gap between adjacent tiles in logical pixels (default 8). |
| `Height` | `float` | `268` | Optional height in logical pixels for standalone mode (default 268). When Children are provided, height is determined naturally by the square tile rows. |
| `Label` | `string` | `"Gravity well"` | Accessible name of the gravity well grid (default "Gravity well"). |
| `MinTileSize` | `double` | `56` | Smallest tile width in logical pixels when Columns is 0 (default 56). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to the active theme's ArcMotionLevel). |
| `Radius` | `double` | `150` | Reach of the gravitational well in logical pixels (default 150). |
| `Rows` | `int` | `4` | Row count in standalone fallback mode when no Children are provided (default 4). |
| `Strength` | `double` | `1` | Pull strength multiplier, 0 to about 1.5 (default 1.0). |
| `TileCornerRadius` | `float` | `12` | Corner radius of each tile in logical pixels (default 12, matching `RadiusStep12`). |
| `Width` | `float` | `440` | Optional width in logical pixels (defaults to 440 in standalone mode; when Children are provided, fills its container width unless explicitly set). |
| `OnPulse` | `Action<GravityWellPulseEventArgs>?` | `null` | Typed event callback invoked whenever a shockwave pulse originates in the grid. |
| `OnPulsed` | `Action<Point>?` | `null` | Invoked whenever a shockwave pulse originates at a point in the grid. |
| `Children` | `NodeList?` | `null` | Arbitrary child nodes; each child becomes one square tile in the gravity well grid. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Additional inline CSS styles appended onto the root container. |
| `ColumnCount` | `int` | `not extracted` | Read-only column count state exposed by the component. |
| `CurrentIndex` | `int` | `not extracted` | Read-only current index state exposed by the component. |
| `TileSize` | `double` | `not extracted` | Read-only tile size state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `GravityWellPulseEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Origin` | `Point` | `—` | Where the shockwave started, in logical pixels from the top-left of the grid. |

## Related

- [Cursor trail draw](/arc/cursor-trail-draw): Freehand fading ink & laser trail canvas following pointer gestures.
- [Dot grid](/arc/dot-grid): Spring-animated dot matrix with radial lens glow and click shockwave ripples.
- [Gesture onboarding](/arc/gesture-onboarding): Animated pointer/touch gesture cue for first-run walkthroughs.
- [Image trail](/arc/image-trail): Kinetic stack of preview frames trailing behind cursor movement.
- [Ink fluid](/arc/ink-fluid): Multi-layer watercolor & ink diffusion surface reacting to pointer strokes.

## Source

- `src/AwA.Arc.Special.Motion/Cursor/GravityWell.cs`
- NuGet package: `AwAUI.Arc.Special`
