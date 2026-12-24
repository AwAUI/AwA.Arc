---
title: "Time dial"
summary: "Rotary circular time dial with radial hand selection."
---

<Demo name="TimeDial" />

## When to use

`TimeDial` — Rotary circular time dial with radial hand selection.

- Use when you need rotary circular time dial with radial hand selection.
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

`TimeDial` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Controlled / Uncontrolled** (`Value` vs. `DefaultValue`): pass `Value` + `ValueChanged` for state ownership, or `DefaultValue` for self-managed state.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- The value snaps to Step, the handle and press elevation follow on damped springs, and all frames render directly on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-disabled`, `aria-hidden`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`, `aria-valuetext`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |

## Responsive and performance notes

- **Performance**: The value snaps to Step, the handle and press elevation follow on damped springs, and all frames render directly on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `TimeDial`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AmText` | `string` | `"AM"` | Text for times before noon (default "AM"). |
| `DefaultValue` | `TimeSpan?` | `null` | Initial value when uncontrolled (Value is null). |
| `Disabled` | `bool` | `false` | When true, dims the dial to 50% opacity and disables all interaction. |
| `HoursText` | `string` | `"hr"` | Unit shown under a duration of an hour or more (default "hr"). |
| `Is24Hour` | `bool` | `false` | Shows a time of day as 19:05 instead of 7:05 PM (time mode only). |
| `Label` | `string` | `"Time"` | Accessible name of the dial, such as "Wake-up time" or "Focus length". |
| `LargeStep` | `TimeSpan` | `TimeSpan` | What PageUp and PageDown move by. Default 1 hour. |
| `Maximum` | `TimeSpan` | `TimeSpan` | The longest duration (duration mode only). Default 2 hours. |
| `Minimum` | `TimeSpan` | `TimeSpan` | The shortest duration (duration mode only). Default zero. |
| `MinutesText` | `string` | `"min"` | Unit shown under a duration of less than an hour (default "min"). |
| `Mode` | `TimeDialMode` | `TimeDialMode.Time` | Whether the dial picks a time of day or a length of time. |
| `PmText` | `string` | `"PM"` | Text for times from noon on (default "PM"). |
| `Size` | `float` | `240` | Dial diameter in logical pixels. Default 240 px (official `TimeDialToken.DialSize`). |
| `Step` | `TimeSpan` | `TimeSpan` | The value snaps to multiples of this while dragging, and arrow keys move by it. Default 5 minutes. |
| `TurnLength` | `TimeSpan` | `TimeSpan` | How much one full turn of the handle adds (duration mode only). Default 1 hour. |
| `Value` | `TimeSpan?` | `null` | Controlled time of day (0:00 to 23:59) or duration, depending on Mode. Omit for uncontrolled mode. |
| `OnReady` | `Action<TimeDial>?` | `null` | Optional callback delivering the mounted component instance for imperative control or testing. |
| `OnValueChanged` | `Action<TimeSpan>?` | `null` | Invoked continuously as the value changes during dragging, wheel scrolling, stepping, or AM/PM toggling. |
| `OnValueCommitted` | `Action<TimeSpan>?` | `null` | Invoked when a drag ends, a key/wheel step moves the value, or AM and PM are switched. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentValue` | `TimeSpan` | `not extracted` | Read-only current value state exposed by the component. |
| `IsPressed` | `bool` | `not extracted` | Read-only is pressed state exposed by the component. |
| `MaxMinutes` | `double` | `not extracted` | Read-only max minutes state exposed by the component. |
| `MinMinutes` | `double` | `not extracted` | Read-only min minutes state exposed by the component. |
| `PressProgress` | `double` | `not extracted` | Read-only press progress state exposed by the component. |
| `ReadoutText` | `string` | `not extracted` | The readout as drawn in the center of the dial: "7:30 AM", "18:45", "25 min", or "1:25 hr". |
| `ShownMinutes` | `double` | `not extracted` | Read-only shown minutes state exposed by the component. |
| `StepMinutes` | `double` | `not extracted` | Read-only step minutes state exposed by the component. |
| `Track` | `ValueTuple<Point, double>` | `not extracted` | Read-only track state exposed by the component. |
| `TurnMinutes` | `double` | `not extracted` | Read-only turn minutes state exposed by the component. |
| `ValueText` | `string` | `not extracted` | Read-only value text state exposed by the component. |

## Supporting types

### `TimeDialMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Time` | `0` | A time of day. One turn is twelve hours; going past 12 o'clock switches between AM and PM. |
| `Duration` | `1` | A length of time from Minimum to Maximum; one turn is TurnLength. |

## Related

- [Activity rings](/arc/activity-rings): Concentric fitness-style multi-ring completion gauges.
- [Booking pill](/arc/booking-pill): Compact interactive reservation pill with slot confirmation.
- [Date reel](/arc/date-reel): Tactile horizontal scrolling date picker reel.
- [Server rack](/arc/server-rack): Interactive brushed-aluminum infrastructure rack with telescopic slide-out telemetry drawers and power-cycle simulation.

## Source

- `src/AwA.Arc.Special.Visuals/Data/TimeDial.cs`
- NuGet package: `AwAUI.Arc.Special`
