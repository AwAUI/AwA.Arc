---
title: "Activity rings"
summary: "Concentric fitness-style multi-ring completion gauges."
---

<Demo name="ActivityRings" />

## When to use

`ActivityRings` — Concentric fitness-style multi-ring completion gauges.

- Use when you need concentric fitness-style multi-ring completion gauges.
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

`ActivityRings` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Each ring fills clockwise from 12 o'clock on a spring with 90 ms stagger on first view, renders with luminous OKLCH sweep gradients and start-cap directional arrow glyphs, and continues wrapping past 100% up to 4 laps with a crisp curved drop shadow under its leading cap.
- Hovering or focusing a ring or legend row lifts that ring's luminosity, softly dims siblings, and reveals a live centered metric readout — animated entirely via DrawingSurface + `InvalidatePaint()` with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Hovering or focusing a ring or legend row lifts that ring's luminosity, softly dims siblings, and reveals a live centered metric readout — animated entirely via DrawingSurface + `InvalidatePaint()` with zero per-frame DOM rebuilds.
- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-description`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Hovering or focusing a ring or legend row lifts that ring's luminosity, softly dims siblings, and reveals a live centered metric readout — animated entirely via DrawingSurface + `InvalidatePaint()` with zero per-frame DOM rebuilds.
- **Performance**: Each ring fills clockwise from 12 o'clock on a spring with 90 ms stagger on first view, renders with luminous OKLCH sweep gradients and start-cap directional arrow glyphs, and continues wrapping past 100% up to 4 laps with a crisp curved drop shadow under its leading cap.

## API reference

Public properties and callbacks on `ActivityRings`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Diameter` | `float` | `168` | Outer diameter of the rings in logical pixels (default 168; shrinks to fit tighter containers). |
| `FillBounce` | `double` | `0.18` | Spring bounce factor in `[0, 0.9]` (default 0.18, matching official `ActivityRingsToken.FillBounce`). |
| `FillDuration` | `TimeSpan` | `TimeSpan` | Spring visual fill duration (default 900 ms, matching official `ActivityRingsToken.FillDuration`). |
| `GoalReachedText` | `string` | `"goal reached"` | Text read after a goal's name when its ring closes, such as "goal reached". |
| `IsLegendVisible` | `bool` | `true` | Whether the legend with each goal's name and rolling value is shown next to the rings. |
| `Label` | `string` | `"Activity"` | Accessible name of the activity rings group. |
| `LegendSpacing` | `float` | `24` | Spacing between the rings canvas and legend in logical pixels (default 24). |
| `ReplayToken` | `int` | `0` | Incrementing this token declaratively invokes Replay without needing an imperative ref. |
| `RingGap` | `float` | `3` | Radial spacing between adjacent rings in logical pixels (default 3). |
| `RingStagger` | `TimeSpan` | `TimeSpan` | Stagger delay between rings on first view or Replay (default 90 ms). |
| `RingThickness` | `float` | `15` | Stroke thickness of each ring in logical pixels (default 15). |
| `ShowStartArrows` | `bool` | `true` | Whether to render directional arrow glyphs inside the 12 o'clock start caps when ring thickness >= 10 px. |
| `Rings` | `IReadOnlyList<ActivityRing>?` | `null` | Concentric rings ordered outer-to-inner; defaults to Move, Exercise, and Stand. |
| `OnGoalReached` | `Action<ActivityRing>?` | `null` | Invoked when a ring transitions from below its goal to at or above 100% after first view. |
| `OnHoveredIndexChanged` | `Action<int?>?` | `null` | Invoked whenever the hovered/focused ring index changes (`null` when cleared). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Announcement` | `string?` | `not extracted` | Read-only announcement state exposed by the component. |
| `FocusedIndex` | `int?` | `not extracted` | Read-only focused index state exposed by the component. |
| `HoveredIndex` | `int?` | `not extracted` | Read-only hovered index state exposed by the component. |

## Supporting types

### `ActivityRing` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Accessible name of the activity rings group. |
| `Value` | `double` | `—` | Primary value carried by the model. |
| `Goal` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Unit` | `string?` | `—` | Text data supplied by the consuming application. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `EndColor` | `Color?` | `—` | Optional sweep-gradient endpoint color for the leading edge of the arc. When null, a luminous OKLCH highlight is derived automatically from Color or the theme series color. |
| `Progress` | `double` | `—` | Numeric value supplied by the consuming application. |

## Related

- [Booking pill](/arc/booking-pill): Compact interactive reservation pill with slot confirmation.
- [Date reel](/arc/date-reel): Tactile horizontal scrolling date picker reel.
- [Server rack](/arc/server-rack): Interactive brushed-aluminum infrastructure rack with telescopic slide-out telemetry drawers and power-cycle simulation.
- [Time dial](/arc/time-dial): Rotary circular time dial with radial hand selection.

## Source

- `src/AwA.Arc.Special.Visuals/Data/ActivityRings.cs`
- NuGet package: `AwAUI.Arc.Special`
