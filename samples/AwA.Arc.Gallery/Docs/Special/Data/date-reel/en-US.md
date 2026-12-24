---
title: "Date reel"
summary: "A cylindrical three-wheel date picker for day, month, and year. Drag or flick a wheel and it coasts with momentum before settling onto a row in the center band."
---

<Demo name="DateReel" />

## When to use

`DateReel` picks a single date using three side-by-side cylindrical wheels — day, month, and year — drawn on `DrawingSurface` with `cos(angle)` foreshortening and edge fade. Dragging turns a wheel 1:1 under the pointer; releasing with speed lets it coast with exponential decay (`FlickDecay`) before settling onto the nearest row on a velocity-preserving spring. The day and month wheels loop seamlessly, the year wheel stops at `MinDate` and `MaxDate` with rubber-band resistance, and switching months automatically adjusts the day wheel length (28, 29, 30, or 31 days).

- **Dates far from today**: birthdays, anniversaries, or passport expiry dates where paging a calendar month by month is tedious.
- **Touch and narrow layouts**: tall 36 px rows make flicking and tapping adjacent rows effortless.
- **Forms where weekday context is unnecessary**: pickers that only need an exact day, month, and year.

## When not to use

- **Dates near today or date ranges**: when weekday layout or check-in/check-out spans matter, use [Calendar](/arc/calendar), [Date picker](/arc/date-picker), or [Date range picker](/arc/date-range-picker).
- **Keyboard-first desktop entry**: a typed date input is faster when users already know the digits by heart.
- **Showing availability**: spinning drums cannot visualize which dates are free or booked.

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

<DateReel SelectedDate="@(new DateTime(2026, 3, 14))"
          Order="DateReelOrder.MonthDayYear"
          VisibleItemCount="5"
          UsesFullMonthNames="true" />
```

### C#

```csharp
using AwA.Arc.Special;

var birthDateReel = new DateReel
{
    DefaultSelectedDate = new DateTime(1996, 8, 24),
    MinDate = new DateTime(1920, 1, 1),
    MaxDate = new DateTime(2026, 12, 31),
    Order = DateReelOrder.DayMonthYear,
    CultureName = "en-US",
    YearLabel = "Birth year",
    OnSelectedDateChanged = (oldDate, newDate) =>
    {
        Console.WriteLine($"Changed from {oldDate:yyyy-MM-dd} to {newDate:yyyy-MM-dd}");
    },
};
```

### Order, bounds, and localization

- `Order` arranges the three wheels left-to-right (`MonthDayYear`, `DayMonthYear`, or `YearMonthDay`).
- `CultureName` and `UsesFullMonthNames` control month formatting (`"March"` vs. `"Mar"`) and digit formatting.
- `MinDate` and `MaxDate` bound the year wheel and fade out-of-range day/month rows; settling on an out-of-range row springs the wheel back inside the allowed span.
- `VisibleItemCount` accepts odd row counts `3`, `5`, `7`, or `9` (default `5`), while `ItemHeight` (36 px default) scales both the row height and the center selection band.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Pointer drags follow 1:1; flicking projects velocity forward (`FlickDecay = 0.995`) to the landing row and hands off smoothly to `ArcSpring.Smooth`.
- Dragging the non-looping year wheel past `MinDate.Year` or `MaxDate.Year` applies rubber-band stretch resistance and springs back on release.
- Rows bend along a cylinder with `cos(angle)` foreshortening and `EdgeFade` opacity falloff, rendered via `DrawingSurface.InvalidatePaint()` with cached text layouts and zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel` (or per-instance `MotionLevelOverride`): **Full** runs momentum coasting, rubber-banding, and spring settling; **Reduced** and **Off** jump directly to the target row.

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Flick | Coasts with momentum and settles on a spring | Jumps to target row | Jumps to target row |
| Keys, wheel, or row tap | Springs smoothly to the row | Jumps to row | Jumps to row |
| Out-of-range selection | Springs back into `[MinDate, MaxDate]` | Jumps back | Jumps back |

## Accessibility and keyboard

- Each wheel exposes spinner semantics named by `DayLabel`, `MonthLabel`, and `YearLabel`, with its own tab stop.
- Keyboard focus highlights the center selection band of the focused wheel; pointer focus suppresses the focus ring.
- Tapping any visible row above or below the center band rotates that row into the selection band.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves keyboard focus across the three wheels. |
| `ArrowUp` / `ArrowDown` | Steps the focused wheel backward or forward by one row. |
| `PageUp` / `PageDown` | Steps by `PageRows` rows (default `5`). |
| `Home` / `End` | Jumps to the first or last row of the focused wheel. |
| `ArrowLeft` / `ArrowRight` | Moves keyboard focus to the adjacent wheel on the left or right. |

## Responsive behavior

- Default width is `300 px` when `UsesFullMonthNames` is true (`260 px` when false), or an explicit `Width` can be provided; the three columns share available width with the month column receiving extra room.
- Vertical wheel drags turn the drum while horizontal swipes continue scrolling surrounding pages. Mouse wheels step one row per notch and trackpads accumulate smooth deltas.

## API reference

Public properties and callbacks on `DateReel`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `SelectedDate` | `DateTime?` | `null` | Controlled selected date (time of day dropped; clamped to `[MinDate, MaxDate]`). Defaults to today when omitted. |
| `DefaultSelectedDate` | `DateTime?` | `null` | Initial selected date when `SelectedDate` is omitted. |
| `MinDate` | `DateTime` | `1900-01-01` | Earliest selectable date; determines the first row of the year wheel. |
| `MaxDate` | `DateTime` | `2100-12-31` | Latest selectable date; determines the last row of the year wheel. |
| `Order` | `DateReelOrder` | `DateReelOrder.MonthDayYear` | Left-to-right column order of the three wheels. |
| `CultureName` | `string` | `"en-US"` | Culture used to format month names and day digits. |
| `UsesFullMonthNames` | `bool` | `true` | Shows full month names (`March`) when true, or abbreviated names (`Mar`) when false. |
| `VisibleItemCount` | `int` | `5` | Odd number of visible rows per wheel (`3`, `5`, `7`, or `9`). |
| `DayLabel` | `string` | `"Day"` | Accessible name of the day wheel. |
| `MonthLabel` | `string` | `"Month"` | Accessible name of the month wheel. |
| `YearLabel` | `string` | `"Year"` | Accessible name of the year wheel. |
| `ItemHeight` | `double` | `36` | Height of each row and the center selection band in logical pixels. |
| `ColumnPadding` | `double` | `10` | Horizontal padding inside each column in logical pixels. |
| `ColumnSpacing` | `double` | `4` | Horizontal spacing between columns in logical pixels. |
| `EdgeFade` | `double` | `0.85` | Cylindrical edge opacity falloff strength (`0` = none, `1` = full). |
| `FlickDecay` | `double` | `0.995` | Per-millisecond exponential momentum decay factor after flick release. |
| `PageRows` | `int` | `5` | Number of rows stepped on `PageUp` and `PageDown`. |
| `Width` | `float?` | `null` | Optional explicit width in logical pixels (defaults to `300` or `260` depending on `UsesFullMonthNames`). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `OnSelectedDateChanged` | `Action<DateTime, DateTime>?` | `null` | Invoked when the selected date changes (`oldDate`, `newDate`). |
| `OnReady` | `Action<DateReel>?` | `null` | Optional callback invoked on mount with the component instance. |
| `CurrentDate` | `DateTime` | `—` | Read-only currently selected date clamped to `[MinDate, MaxDate]`. |
| `IsTurning` | `bool` | `—` | Read-only flag indicating whether any wheel is being dragged or settling on a spring. |
| `DayCount` | `int` | `—` | Read-only number of days currently on the day wheel (`28`–`31`). |
| `DayPosition` | `double` | `—` | Read-only fractional 0-based row position of the day wheel. |
| `MonthPosition` | `double` | `—` | Read-only fractional 0-based row position of the month wheel. |
| `YearPosition` | `double` | `—` | Read-only fractional 0-based row position of the year wheel. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, flick momentum, and rubber-band overscroll. |
| `Reduced` | `1` | Reduced motion: steps jump directly to the target row without coasting. |
| `Off` | `2` | Snaps immediately to the target row without animation. |

### `DateReelOrder` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `MonthDayYear` | `0` | Month, day, year (for example `March 14 2026`). |
| `DayMonthYear` | `1` | Day, month, year (for example `14 March 2026`). |
| `YearMonthDay` | `2` | Year, month, day (for example `2026 March 14`). |

## Related

- [Calendar](/arc/calendar): Month grid view for browsing weeks and availability.
- [Date picker](/arc/date-picker): Input-backed calendar popover for near-term dates.
- [Date range picker](/arc/date-range-picker): Start-to-end date span picker.
- [Time dial](/arc/time-dial): Rotary circular dial for picking time of day or duration.

## Source

- `src/AwA.Arc.Special.Visuals/Data/DateReel.cs`
- NuGet package: `AwAUI.Arc.Special`
