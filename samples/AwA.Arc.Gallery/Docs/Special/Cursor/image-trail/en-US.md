---
title: "Image trail"
summary: "A surface where pointer movement spawns a kinetic stack of framed pictures that pop in tilted along the path, rest briefly, and sink smoothly away."
---

<Demo name="ImageTrail" />

## When to use

`ImageTrail` turns pointer movement into a flowing trail of framed images. Every `Spacing` pixels of travel (72 px default), a picture pops in from 60% scale with a slight overshoot spring, tilted slightly toward the horizontal direction of motion, rests for `Lifetime` (900 ms default), and sinks smoothly away over 400 ms. Pictures cycle sequentially through `Sources` (defaulting to twelve curated editorial landscapes when omitted), while foreground content in `Children` or `Child` sits cleanly underneath (`z-10`) and stays readable once the trail fades.

- **Portfolio and studio hero sections**: showcase a body of visual work through playful exploration rather than a static grid.
- **Event, travel, or campaign headers**: evoke many moments behind a single bold headline.
- **Interactive empty canvases**: reward curiosity beneath a centered prompt (`Hint`) or `"Demo sweep"` button.

## When not to use

- **Images users need to inspect closely or select**: each frame rests for roughly one second; use [Carousel](/arc/carousel) or [Photo grid](/arc/photo-grid).
- **Dense surfaces packed with interactive buttons**: the trail renders at `z-20` over content and obscures buttons while pictures linger.
- **Touch-first pages where tapping is primary**: on touch screens, trails follow a finger only while actively dragging so normal page scrolling remains unobstructed.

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

<ImageTrail Label="Field notes"
            Height="360"
            ImageSize="140"
            Spacing="72"
            ImageCornerRadius="12"
            Class="w-full">
    <text class="text-4xl font-semibold text-foreground">Field notes</text>
</ImageTrail>
```

### Programmatic C# usage, custom pictures, and imperative triggers

```csharp
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

var trail = new ImageTrail
{
    Label = "Editorial archive",
    Height = 320f,
    ImageSize = 132f,
    Spacing = 68.0,
    Lifetime = TimeSpan.FromMilliseconds(900),
    MaxImages = 14,
    Sources =
    [
        new ImageTrailPicture { Image = photoBitmap1, Alt = "Alpine ridge at dawn" },
        new ImageTrailPicture { SceneIndex = 2, AspectRatio = 4f / 3f, Alt = "Amber dusk horizon" },
        new ImageTrailPicture
        {
            AspectRatio = 1f,
            Painter = (dc, box) => dc.FillRect(box, Color.FromRgb(42, 98, 128)),
        },
    ],
    Child = new Text("Move pointer or press Demo sweep")
    {
        Class = "text-2xl font-semibold text-foreground",
    },
};

// Trigger drops or sweeps from code:
trail.DropAt(new Point(220f, 125f));
trail.SweepDemo();
trail.Clear();
```

### Size, spacing, and pace

- `ImageSize` (default 140 px) sets the longer edge of each frame while preserving each picture's aspect ratio (`EffectiveAspectRatio`).
- `Spacing` (default 72 px) controls pointer travel distance between drops; fast flicks interpolate evenly spaced drops along the trajectory instead of clumping.
- `Lifetime` (default 900 ms) controls how long a picture rests before sinking 22 px and fading out over 400 ms; `MaxImages` (default 14) caps simultaneous frames on screen, retiring the oldest first.

## Anatomy and states

1. **Foreground layer** (`Children` / `Child` / `Content`, or standalone `Hint`): centered underneath the trail (`z-10`) so typography stays legible at rest.
2. **Trail canvas** (`DrawingSurface` at `z-20`, `pointer-events-none`): draws rounded-clipped frames with `ShadowRaised` shadows, `SurfaceMuted` placeholder fill, picture artwork, and 1 px `BorderSubtle` hairlines, all clipped cleanly to the root's rounded surface.
3. **Demo sweep trigger** (standalone mode when `ShowDemoSweep` is `true` or `null` without children): bottom-right pill button invoking `SweepDemo()`.

### Content guidelines

Provide at least 6–12 visually cohesive pictures in `Sources` so sweeps feel varied rather than repetitive, keep foreground headlines concise with strong contrast, and pass `[]` to `Sources` only when you want to suppress drops temporarily.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Pop-in & tilt**: new frames scale from 60% with a subtle overshoot spring over 220 ms, picking up up to ±6° random tilt plus up to ±4° velocity lean along horizontal movement.
- **Rest & sink-out**: after `Lifetime`, frames sink 22 px downward, shrink slightly, and fade out over 400 ms; frames render on `DrawingSurface` with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel` (and `MotionLevelOverride`): **Full** runs spring pop, velocity tilt, and sink; **Reduced** fades frames cleanly in and out in place without pop, tilt, or sink; **Off** suppresses the trail completely.

## Accessibility and keyboard

- The outer container is a focusable `role="group"` (`TabIndex = 0`) named by `Label` with `aria-roledescription="image trail"`, while decorative trail frames on the canvas carry `aria-hidden="true"` so screen readers stay focused on `Children`.
- Keyboard focus draws a 2 px focus ring 4 px outside the surface perimeter.

| Key | Action |
| --- | --- |
| `Tab` | Focuses the image trail surface (and standalone Demo sweep button) |
| `Arrow` keys | Walks a virtual trail cursor 24 px per press (`72 px` with `Shift`) |
| `Enter` / `Space` | Drops a picture at the current virtual cursor position |
| `Escape` | Clears all visible trail frames immediately |

## API reference

Public properties and methods on `ImageTrail`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Height` | `float` | `250` | Fixed height in logical pixels (defaults to `250` standalone; sizes via `MinHeight` with children). |
| `Hint` | `string` | `"Glide cursor across the canvas"` | Centered prompt shown behind the trail in standalone mode without children. |
| `ImageCornerRadius` | `float` | `12` | Corner radius of each dropped picture in logical pixels. |
| `ImageSize` | `float` | `140` | Longer edge length of each dropped picture in logical pixels. |
| `Label` | `string` | `"Image trail"` | Accessible group name of the surface. |
| `Lifetime` | `TimeSpan` | `900ms` | How long each picture rests before sinking away. |
| `MaxImages` | `int` | `14` | Maximum simultaneous frames visible on screen (oldest retires first). |
| `MaxWidth` | `float?` | `null` | Optional maximum width in logical pixels. |
| `MinHeight` | `float?` | `240` | Minimum height in logical pixels. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `ShowDemoSweep` | `bool?` | `null` | Controls the bottom-right `Demo sweep` button; defaults to `true` standalone and `false` with children. |
| `Spacing` | `double` | `72` | Pointer travel distance in logical pixels between consecutive picture drops. |
| `Width` | `float` | `440` | Fixed width in logical pixels (standalone defaults to `440` without container width classes). |
| `Cards` | `IReadOnlyList<ImageTrailCard>?` | `null` | Legacy gradient artwork cards used when `Sources` is `null`. |
| `Sources` | `IReadOnlyList<ImageTrailPicture>?` | `null` | Pictures cycled in order; `null` defaults to 12 built-in editorial landscape scenes (`[]` suppresses drops). |
| `Child` | `Node?` | `null` | Single foreground overlay child rendered underneath the trail when `Children` is empty. |
| `Content` | `Node?` | `null` | Alias for `Child`. |
| `Children` | `NodeList?` | `null` | Foreground overlay children rendered underneath the trail (`z-10`). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Additional inline CSS styles appended to the root container. |
| `DroppedCount` | `int` | `read-only` | Total number of pictures dropped since the trail started. |
| `VisibleImages` | `int` | `read-only` | Number of pictures currently visible on the trail. |

Imperative methods:

- `void DropAt(Point point)`: drops a single picture at `point` (local coordinates).
- `void SweepDemo()`: sweeps an arc across the surface leaving a velocity-tilted trail.
- `void Clear()`: removes all currently visible pictures from the trail.

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring pop-in, velocity-driven tilt, and 22 px sink-out transitions. |
| `Reduced` | `1` | Frames fade in and out cleanly in place without pop, tilt, or vertical sink. |
| `Off` | `2` | Trail suppressed; no pictures drop on pointer or keyboard movement. |

### `ImageTrailCard` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Display title rendered inside legacy stylized gradient cards. |
| `StartColor` | `Color` | `—` | Starting gradient color for the card artwork. |
| `EndColor` | `Color` | `—` | Ending gradient color for the card artwork. |
| `Tag` | `string` | `""` | Optional badge text rendered on the legacy card. |

### `ImageTrailPicture` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Image` | `Bitmap?` | `null` | Optional bitmap image drawn inside the rounded frame. |
| `SceneIndex` | `int?` | `null` | Optional index (`0..11`) selecting one of the twelve built-in editorial landscape scenes. |
| `Painter` | `Action<DrawingContext, Rect>?` | `null` | Optional custom vector/pixel draw callback invoked inside the clipped frame. |
| `AspectRatio` | `float` | `4f / 3f` | Natural width/height ratio (overridden by `Image` pixel dimensions when provided). |
| `Alt` | `string?` | `null` | Optional descriptive alternative text. |
| `EffectiveAspectRatio` | `float` | `computed` | Resolved width/height ratio used to fit the longer side to `ImageSize`. |

## Related

- [Gravity well](/arc/gravity-well): Orbital tile grid that bends and ripples around the pointer.
- [Dot grid](/arc/dot-grid): Spring-animated dot matrix with radial lens glow and click shockwave ripples.
- [Carousel](/arc/carousel): Interactive slide viewer for inspecting images one at a time.
- [Photo grid](/arc/photo-grid): Static masonry/grid layout when pictures must stay inspectable.

## Source

- `src/AwA.Arc.Special.Motion/Cursor/ImageTrail.cs`
- NuGet package: `AwAUI.Arc.Special`
