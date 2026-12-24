---
title: "Date reel"
summary: "Tactile horizontal scrolling date picker reel."
---

<Demo name="DateReel" />

## When to use

`DateReel` — Tactile horizontal scrolling date picker reel.

- Use when you need tactile horizontal scrolling date picker reel.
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

`DateReel` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- A cylindrical three-wheel date picker (Day · Month · Year) ported 1:1 from official `AwA.Arc`'s `DateReel`: drag or flick a wheel and it coasts with exponential momentum before settling onto a row on a velocity-preserving `ArcSpring.Smooth` spring; mouse wheel, trackpad, tapping rows above or below center, and arrow / PageUp / PageDown / Home / End keys turn it too.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: All three drum columns render directly on DrawingSurface via InvalidatePaint with cylindrical `cos(angle)` foreshortening and zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `DateReel`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ColumnPadding` | `double` | `10` | Horizontal padding inside each column in logical pixels (default 10). |
| `ColumnSpacing` | `double` | `4` | Horizontal spacing between columns in logical pixels (default 4). |
| `CultureName` | `string` | `"en-US"` | Culture used to format month names and day digits (default `en-US`). |
| `DayLabel` | `string` | `"Day"` | Accessible name of the day wheel (default "Day"). |
| `DefaultSelectedDate` | `DateTime?` | `null` | Optional initial selected date when SelectedDate is omitted. |
| `EdgeFade` | `double` | `0.85` | Strength of cylindrical edge opacity falloff (0 = none, 1 = full; default 0.85). |
| `FlickDecay` | `double` | `0.995` | Per-millisecond exponential flick decay (default 0.995). |
| `ItemHeight` | `double` | `36` | Height of one row and the center selection band in logical pixels (default 36). |
| `MaxDate` | `DateTime` | `DateTime` | Latest selectable date (default 2100-12-31). Its year is the last row of the year wheel. |
| `MinDate` | `DateTime` | `DateTime` | Earliest selectable date (default 1900-01-01). Its year is the first row of the year wheel. |
| `MonthLabel` | `string` | `"Month"` | Accessible name of the month wheel (default "Month"). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional motion level override (defaults to MotionLevel). |
| `Order` | `DateReelOrder` | `DateReelOrder.MonthDayYear` | Order of the wheels from left to right (MonthDayYear, DayMonthYear, or YearMonthDay). |
| `PageRows` | `int` | `5` | Rows stepped by PageUp and PageDown (default 5). |
| `SelectedDate` | `DateTime?` | `null` | Selected date (time of day is dropped; kept between MinDate and MaxDate). Defaults to today when omitted. |
| `UsesFullMonthNames` | `bool` | `true` | Whether the month wheel shows full names (March) instead of abbreviated ones (Mar). Default true. |
| `VisibleItemCount` | `int` | `5` | Odd number of visible rows per wheel (3, 5, 7, or 9; default 5). |
| `Width` | `float?` | `null` | Optional explicit width in logical pixels (e.g. 300 or 260). |
| `YearLabel` | `string` | `"Year"` | Accessible name of the year wheel (default "Year"). |
| `OnReady` | `Action<DateReel>?` | `null` | Optional callback invoked on mount with this component instance for imperative control or testing. |
| `OnSelectedDateChanged` | `Action<DateTime, DateTime>?` | `null` | Invoked when the selected date changes (`oldDate`, `newDate`). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentDate` | `DateTime` | `not extracted` | Read-only current date state exposed by the component. |
| `DayCount` | `int` | `not extracted` | Read-only day count state exposed by the component. |
| `DayPosition` | `double` | `not extracted` | Read-only day position state exposed by the component. |
| `IsTurning` | `bool` | `not extracted` | Read-only is turning state exposed by the component. |
| `MonthPosition` | `double` | `not extracted` | Read-only month position state exposed by the component. |
| `YearPosition` | `double` | `not extracted` | Read-only year position state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `DateReelOrder` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `MonthDayYear` | `0` | Month, day, year (March 14 2026). |
| `DayMonthYear` | `1` | Day, month, year (14 March 2026). |
| `YearMonthDay` | `2` | Year, month, day (2026 March 14). |

## Related

- [Activity rings](/arc/activity-rings): Concentric fitness-style multi-ring completion gauges.
- [Booking pill](/arc/booking-pill): Compact interactive reservation pill with slot confirmation.
- [Server rack](/arc/server-rack): Interactive brushed-aluminum infrastructure rack with telescopic slide-out telemetry drawers and power-cycle simulation.
- [Time dial](/arc/time-dial): Rotary circular time dial with radial hand selection.

## Source

- `src/AwA.Arc.Special.Visuals/Data/DateReel.cs`
- NuGet package: `AwAUI.Arc.Special`
