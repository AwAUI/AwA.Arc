---
title: "Gesture onboarding"
summary: "Animated pointer/touch gesture cue for first-run walkthroughs."
---

<Demo name="GestureOnboarding" />

## When to use

`GestureOnboarding` — Animated pointer/touch gesture cue for first-run walkthroughs.

- Use when you need animated pointer/touch gesture cue for first-run walkthroughs.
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

`GestureOnboarding` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Animated pointer/touch gesture cue for first-run walkthroughs.
- Each slide pairs a live 10:9 mini-interface (inbox swipe, photo album press-and-hold peek, media post double-tap heart burst, and activity pull-to-refresh) with a translucent animated hand coach, floating done pill, smooth progress ring, labelled step list (wide) / expanding dot strip (compact), and full keyboard & reduced-motion support.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Each slide pairs a live 10:9 mini-interface (inbox swipe, photo album press-and-hold peek, media post double-tap heart burst, and activity pull-to-refresh) with a translucent animated hand coach, floating done pill, smooth progress ring, labelled step list (wide) / expanding dot strip (compact), and full keyboard & reduced-motion support.
- **ARIA attributes**: `aria-live`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: Animated pointer/touch gesture cue for first-run walkthroughs.

## API reference

Public properties and callbacks on `GestureOnboarding`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | Optional accent color overriding ripples, trail, rings, archive tray, heart burst and completion marks. |
| `AutoAdvance` | `bool` | `true` | Whether completing a step automatically advances to the next slide after 1.3 s (default true). |
| `CoachDelay` | `TimeSpan` | `TimeSpan` | How long the animated coach waits before reappearing after user interaction stops (default 2.4 s). |
| `Compact` | `bool?` | `null` | Optional layout mode override (when null, automatically switches to compact below 600 px). |
| `CurrentIndex` | `int?` | `null` | Optional controlled active slide index. |
| `IsCompleted` | `bool?` | `null` | Optional controlled completion state. |
| `IsPaused` | `bool` | `false` | Holds the animated coach in its canonical key pose while keeping all interactive gestures active. |
| `Label` | `string` | `"Gesture onboarding"` | Accessible name for the onboarding carousel. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override (defaults to MotionLevel). |
| `ShowProgress` | `bool` | `true` | Whether to show the step list / progress dots and completion ring (default true). |
| `ShowSkip` | `bool` | `true` | Whether to show the Skip control on incomplete slides (default true). |
| `Speed` | `double` | `1` | Speed multiplier of the animated coach hint; 0 holds the coach in its canonical key pose (default 1.0). |
| `Steps` | `IReadOnlyList<GestureOnboardingStep>?` | `null` | Optional custom slides; defaults to the four curated gesture steps. |
| `OnCompleted` | `Action?` | `null` | Invoked when the entire tour finishes. |
| `OnReady` | `Action<GestureOnboarding>?` | `null` | Invoked once when the component mounts, passing this instance for programmatic control. |
| `OnSelectionChanged` | `Action<int>?` | `null` | Invoked when the active slide index changes. |
| `OnSkipped` | `Action?` | `null` | Invoked when the user skips a step via the Skip button or Escape key. |
| `OnStepCompleted` | `Action<GestureOnboardingStep, int>?` | `null` | Invoked whenever an individual gesture step is completed. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Optional inline CSS style appended to the root container. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `GestureKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Swipe` | `0` | Swipe an inbox message row horizontally past the threshold to reveal and trigger Archive. |
| `PressAndHold` | `1` | Press and hold a target while a radial ring fills to open a peek preview and quick actions. |
| `DoubleTap` | `2` | Double tap a media card to pop a springy heart burst at the tap point and like the post. |
| `PullToRefresh` | `3` | Pull an activity feed downward with rubber-band resistance to spin the indicator and load a new row. |

### `GestureOnboardingStep` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Gesture` | `GestureKind` | `—` | Structured data supplied by the consuming application. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Description` | `string` | `—` | Human-readable descriptive text. |
| `Hint` | `string` | `—` | Text data supplied by the consuming application. |
| `CompletedLabel` | `string` | `—` | Text data supplied by the consuming application. |
| `Label` | `string?` | `—` | Accessible name for the onboarding carousel. |
| `IsEnabled` | `bool` | `—` | Whether this step can be selected and practiced (default ). |
| `IsVisible` | `bool` | `—` | Whether this step is shown in the carousel (default ). |

## Related

- [Cursor trail draw](/arc/cursor-trail-draw): Freehand fading ink & laser trail canvas following pointer gestures.
- [Dot grid](/arc/dot-grid): Spring-animated dot matrix with radial lens glow and click shockwave ripples.
- [Gravity well](/arc/gravity-well): Orbital particle canvas with gravitational lensing pull and click shockwaves.
- [Image trail](/arc/image-trail): Kinetic stack of preview frames trailing behind cursor movement.
- [Ink fluid](/arc/ink-fluid): Multi-layer watercolor & ink diffusion surface reacting to pointer strokes.

## Source

- `src/AwA.Arc.Special.Motion/Cursor/GestureOnboarding.cs`
- NuGet package: `AwAUI.Arc.Special`
