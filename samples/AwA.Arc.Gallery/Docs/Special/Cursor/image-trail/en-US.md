---
title: "Image trail"
summary: "Kinetic stack of preview frames trailing behind cursor movement."
---

<Demo name="ImageTrail" />

## When to use

`ImageTrail` — Kinetic stack of preview frames trailing behind cursor movement.

- Use when you need kinetic stack of preview frames trailing behind cursor movement.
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

`ImageTrail` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- A surface that leaves a trail of pictures behind the pointer: every Spacing px of movement a picture pops in where the pointer is with an overshoot spring curve, tilted slightly toward the horizontal direction of travel, rests for Lifetime, and sinks smoothly away, cycling through Sources.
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
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Space` | Activates the focused control, toggles selection, or opens the menu. |

## Responsive and performance notes

- **Responsive**: A surface that leaves a trail of pictures behind the pointer: every Spacing px of movement a picture pops in where the pointer is with an overshoot spring curve, tilted slightly toward the horizontal direction of travel, rests for Lifetime, and sinks smoothly away, cycling through Sources.

## API reference

Public properties and callbacks on `ImageTrail`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Height` | `float` | `250` | Optional fixed height in logical pixels (defaults to 250 in standalone mode, or sizes via MinHeight when Children are provided without an explicit height). |
| `Hint` | `string` | `"Glide cursor across the canvas"` | Centered prompt text visible behind the trail in standalone mode when no children are supplied. |
| `ImageCornerRadius` | `float` | `12` | Corner radius of every picture in logical pixels (default 12, matching `RadiusStep12`). |
| `ImageSize` | `float` | `140` | The longer side of each picture on the trail in logical pixels (default 140). |
| `Label` | `string` | `"Image trail"` | Accessible name of the image trail group (default `"Image trail"`). |
| `Lifetime` | `TimeSpan` | `TimeSpan` | How long a picture rests on the trail before sinking away (default 900ms). |
| `MaxImages` | `int` | `14` | Maximum simultaneous pictures on the trail; oldest gives way first (default 14). |
| `MaxWidth` | `float?` | `null` | Optional maximum width in logical pixels. |
| `MinHeight` | `float?` | `240` | Minimum height in logical pixels (default 240, matching `ImageTrailToken.SurfaceMinHeight`). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to the active theme's ArcMotionLevel). |
| `ShowDemoSweep` | `bool?` | `null` | Controls visibility of the standalone bottom-right `Demo sweep` button (`arc-image-trail-burst`). Defaults to `true` when no Children/Child/Content are supplied, and `false` in rich content mode. |
| `Spacing` | `double` | `72` | Pointer travel distance in logical pixels between consecutive pictures (default 72). |
| `Width` | `float` | `440` | Optional fixed width in logical pixels (defaults to 440 in standalone mode when no Children, MaxWidth, or width class is supplied). |
| `Cards` | `IReadOnlyList<ImageTrailCard>?` | `null` | Backwards-compatible stylized gradient artwork cards (used when Sources is null). |
| `Sources` | `IReadOnlyList<ImageTrailPicture>?` | `null` | Pictures the trail cycles through in order. When null and Cards is null, defaults to the twelve curated editorial landscapes from official ArcGallery (DefaultPhotos). Pass an empty list (`[]`) to suppress dropping any pictures. |
| `Child` | `Node?` | `null` | Optional single foreground child rendered when Children is empty. |
| `Content` | `Node?` | `null` | Alias for Child matching AwAUI `ContentControl.Content`. |
| `Children` | `NodeList?` | `null` | Optional foreground children rendered underneath the trail (never blocked by the trail layer). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Additional inline CSS styles appended to the root container. |
| `DroppedCount` | `int` | `not extracted` | Read-only dropped count state exposed by the component. |
| `VisibleImages` | `int` | `not extracted` | Read-only visible images state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ImageTrailCard` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `StartColor` | `Color` | `—` | Structured data supplied by the consuming application. |
| `EndColor` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Tag` | `string` | `—` | Text data supplied by the consuming application. |

### `ImageTrailPicture` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Image` | `Bitmap?` | `—` | Optional bitmap drawn via DrawImage(Bitmap, Rect, ImageSampling, float). |
| `SceneIndex` | `int?` | `—` | Optional built-in editorial landscape scene index (0..11) from official ArcGallery. |
| `Painter` | `Action<DrawingContext, Rect>?` | `—` | Optional custom vector/pixel painter invoked inside the clipped rounded frame. |
| `AspectRatio` | `float` | `—` | Natural width/height aspect ratio (default 4:3, matching `AwA.Arc.ImageTrailLayer`). When Image is provided, its pixel aspect ratio takes precedence. |
| `Alt` | `string?` | `—` | Optional descriptive alt text. |
| `EffectiveAspectRatio` | `float` | `—` | Effective width/height ratio used to fit the longer side to ImageSize. |

## Related

- [Cursor trail draw](/arc/cursor-trail-draw): Freehand fading ink & laser trail canvas following pointer gestures.
- [Dot grid](/arc/dot-grid): Spring-animated dot matrix with radial lens glow and click shockwave ripples.
- [Gesture onboarding](/arc/gesture-onboarding): Animated pointer/touch gesture cue for first-run walkthroughs.
- [Gravity well](/arc/gravity-well): Orbital particle canvas with gravitational lensing pull and click shockwaves.
- [Ink fluid](/arc/ink-fluid): Multi-layer watercolor & ink diffusion surface reacting to pointer strokes.

## Source

- `src/AwA.Arc.Special.Motion/Cursor/ImageTrail.cs`
- NuGet package: `AwAUI.Arc.Special`
