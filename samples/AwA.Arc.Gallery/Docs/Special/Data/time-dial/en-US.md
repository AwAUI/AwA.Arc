---
title: "Time dial"
summary: "A rotary circular dial for picking a time of day or a duration. Drag the handle around the track or tap anywhere on the ring; it snaps to steps and responds to arrow keys and scroll wheels."
---

<Demo name="TimeDial" />

## When to use

`TimeDial` lets users pick a time by turning a handle around a circular track while a crisp centered readout displays the current value (`7:30 AM`, `18:45`, `25 min`, or `1:25 hr`). Values snap to `Step` as the pointer moves, so rough drags still land cleanly on 5- or 15-minute increments. In `TimeDialMode.Time`, one full turn spans twelve hours and dragging past 12 o'clock automatically switches between AM and PM (or users can click the center readout or press `A` / `P`). In `TimeDialMode.Duration`, the track fills clockwise from 12 o'clock between `Minimum` and `Maximum`, wrapping past full turns of `TurnLength`.

- **Alarms and quiet-hours pickers**: wake-up times, bedtime schedules, or reminder triggers.
- **Timers and session lengths**: Pomodoro focus blocks, cooking timers, or meeting durations.
- **Touch-friendly surfaces**: a large circular track with generous grab slack for thumb interaction.

## When not to use

- **Typing exact times from memory**: use [Time picker](/arc/time-picker) when desktop users prefer numeric input or dropdown lists.
- **Multi-day or multi-week spans**: a circular dial represents hours and minutes, not calendar dates.
- **Compact dense forms**: the dial works best around `240 px` square (`160 px` minimum comfortable diameter).

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and Special Visuals controls once at startup:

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

<TimeDial Label="Wake-up time"
          Value="@(new TimeSpan(7, 30, 0))"
          Step="@(TimeSpan.FromMinutes(5))"
          Is24Hour="false" />
```

### C#

```csharp
using AwA.Arc.Special;

var focusDial = new TimeDial
{
    Label = "Focus length",
    Mode = TimeDialMode.Duration,
    DefaultValue = TimeSpan.FromMinutes(25),
    Minimum = TimeSpan.FromMinutes(5),
    Maximum = TimeSpan.FromHours(2),
    TurnLength = TimeSpan.FromHours(1),
    Step = TimeSpan.FromMinutes(5),
    OnValueCommitted = duration => Console.WriteLine($"Committed {duration.TotalMinutes} min"),
};
```

### Time mode vs. duration mode

- **`TimeDialMode.Time` (default)**: `Value` represents time of day (`0:00` to `23:59`). Set `Is24Hour="true"` to render `19:05` instead of `7:05 PM`, or customize `AmText` / `PmText`. Clicking the center readout or calling `SwitchHalfOfDay()` toggles AM and PM in 12-hour mode.
- **`TimeDialMode.Duration`**: `Value` is clamped between `Minimum` and `Maximum`. Each full clockwise turn adds `TurnLength` (1 hour default), filling the track ring per lap; customize `HoursText` and `MinutesText` for localization.

`OnValueChanged` fires continuously while dragging, scrolling, or stepping; `OnValueCommitted` fires on pointer release, key/wheel steps, or AM/PM switches.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- The orbital handle follows value changes on damped springs (`ArcMotionPresets.Snappy` while dragging so each `Step` clicks cleanly into place, and `ArcMotionPresets.Smooth` for track taps or programmatic jumps, always taking the shortest arc in Time mode).
- Holding the handle smoothly scales its press elevation (`PressProgress`) up by 12% on a spring.
- All track arcs, tick marks, handle shadows, and center readouts render directly on `DrawingSurface` via `InvalidatePaint()` with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** runs spring following and handle press scale; **Reduced** and **Off** jump immediately to the target angle.

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Drag and key steps | Handle springs cleanly onto each step | Jumps to step | Jumps to step |
| Press far side of track | Handle springs to target angle | Jumps to target | Jumps to target |
| Holding handle | Press scale grows by 12% | No size change | No size change |

## Accessibility and keyboard

- The canvas exposes `role="slider"`, `tabindex="0"` (when not `Disabled`), `aria-label` from `Label`, numeric minute bounds (`aria-valuemin`, `aria-valuemax`, `aria-valuenow`), and spoken `aria-valuetext` (`ValueText`, such as `"7:30 AM"` or `"1 hr 25 min"`).
- Keyboard focus draws the focus ring around the dial handle; pointer clicks omit the focus ring.
- Setting `Disabled="true"` dims the root to 50% opacity, sets `aria-disabled="true"`, and blocks pointer, wheel, and keyboard input.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowUp` / `ArrowRight` | Adds one `Step` and commits. |
| `ArrowDown` / `ArrowLeft` | Subtracts one `Step` and commits. |
| `PageUp` / `PageDown` | Adds or subtracts `LargeStep` (default `1 hour`). |
| `Home` / `End` | Jumps to `MinMinutes` or `MaxMinutes` (for example `12:00 AM` or the last step before midnight). |
| `A` / `P` | Switches directly to AM or PM in 12-hour `Time` mode. |

## Responsive behavior

- Renders as a square canvas of `Size` logical pixels (`240` default, minimum `100`).
- Pointer hit testing includes generous slack inside and outside the track radius, and pointer capture keeps angle tracking smooth even when dragging outside the dial bounds.

## API reference

Public properties and callbacks on `TimeDial`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `TimeSpan?` | `null` | Controlled time of day (`0:00`–`23:59`) or duration depending on `Mode`. Omit for uncontrolled mode. |
| `DefaultValue` | `TimeSpan?` | `null` | Initial value when `Value` is omitted. |
| `Mode` | `TimeDialMode` | `TimeDialMode.Time` | Whether the dial picks a time of day or a duration. |
| `Step` | `TimeSpan` | `5 min` | Snap increment while dragging and step size for arrow keys. |
| `LargeStep` | `TimeSpan` | `1 hr` | Increment stepped by `PageUp` and `PageDown`. |
| `Minimum` | `TimeSpan` | `TimeSpan.Zero` | Shortest selectable duration in `Duration` mode. |
| `Maximum` | `TimeSpan` | `2 hr` | Longest selectable duration in `Duration` mode. |
| `TurnLength` | `TimeSpan` | `1 hr` | Duration added per full clockwise turn in `Duration` mode. |
| `Is24Hour` | `bool` | `false` | Displays time of day in 24-hour format (such as `19:05`) in `Time` mode. |
| `Size` | `float` | `240` | Dial diameter in logical pixels (minimum `100`). |
| `Label` | `string` | `"Time"` | Accessible name of the slider dial. |
| `AmText` | `string` | `"AM"` | Period label for times before noon. |
| `PmText` | `string` | `"PM"` | Period label for times from noon onward. |
| `HoursText` | `string` | `"hr"` | Unit label shown for durations of one hour or more. |
| `MinutesText` | `string` | `"min"` | Unit label shown for durations under one hour. |
| `Disabled` | `bool` | `false` | Dims the dial to 50% opacity and disables all interaction. |
| `OnValueChanged` | `Action<TimeSpan>?` | `null` | Invoked continuously while dragging, scrolling, stepping, or toggling AM/PM. |
| `OnValueCommitted` | `Action<TimeSpan>?` | `null` | Invoked when a drag ends, a key/wheel step completes, or AM/PM switches. |
| `OnReady` | `Action<TimeDial>?` | `null` | Optional callback delivering the component instance on mount. |
| `CurrentValue` | `TimeSpan` | `—` | Read-only coerced current value. |
| `ValueText` | `string` | `—` | Read-only spoken value string for assistive technology (`"7:30 AM"`, `"1 hr 25 min"`). |
| `ReadoutText` | `string` | `—` | Read-only formatted text drawn in the center of the dial (`"7:30 AM"`, `"18:45"`, `"25 min"`). |
| `ShownMinutes` | `double` | `—` | Read-only spring-interpolated handle position in minutes. |
| `PressProgress` | `double` | `—` | Read-only handle press spring value (`0` at rest, `1` while held). |
| `IsPressed` | `bool` | `—` | Read-only flag indicating whether the track handle is currently grabbed. |
| `TurnMinutes` | `double` | `—` | Read-only minutes represented by one full 360-degree turn. |
| `StepMinutes` | `double` | `—` | Read-only snap step in minutes. |
| `MinMinutes` | `double` | `—` | Read-only minimum allowed value in minutes. |
| `MaxMinutes` | `double` | `—` | Read-only maximum allowed value in minutes. |
| `Track` | `(Point Center, double Radius)` | `—` | Read-only center point and track midpoint radius in local coordinates. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `TimeDialMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Time` | `0` | Time of day: one full turn is 12 hours, and crossing 12 o'clock toggles between AM and PM. |
| `Duration` | `1` | Elapsed duration between `Minimum` and `Maximum`, where each full turn adds `TurnLength`. |

## Related

- [Time picker](/arc/time-picker): Text and list-based exact time input.
- [Countdown](/arc/countdown): Live ticking countdown display.
- [Date reel](/arc/date-reel): Cylindrical three-wheel picker for calendar dates.
- [Slider](/arc/slider): Linear range slider for plain numeric values.

## Source

- `src/AwA.Arc.Special.Visuals/Data/TimeDial.cs`
- NuGet package: `AwAUI.Arc.Special`
