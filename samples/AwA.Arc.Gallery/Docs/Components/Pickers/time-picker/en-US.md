---
title: "Time picker"
summary: "12h/24h time selector supporting evenly spaced step lists and multi-column Hour/Minute/Second layouts."
---

<Demo name="Playground" />

## When to use

`TimePicker` lets users pick a `TimeOnly` value from either an evenly spaced step list (`15` minutes by default) or side-by-side Hour, Minute, optional Second, and optional AM/PM columns inside a floating popover. It formats the display for 12-hour or 24-hour clocks (`TimePickerClockFormat`) while always emitting strongly typed 24-hour `TimeOnly` values.

- **Meeting and appointment slots**: offer uniform 15-minute or 30-minute slots in clinic, salon, or calendar booking forms so users only select valid schedule increments.
- **Deployment windows and cron triggers**: switch to `TimePickerClockFormat.TwentyFourHour` with `MinuteStep = 5` in operations consoles where 24-hour notation is standard.
- **Exact second-level cutovers**: set `Precision = TimePickerPrecision.Second` (or `DropDownLayout = TimePickerDropDownLayout.Columns`) to present independent scrollable columns for `Hr`, `Min`, `Sec`, and `AM`/`PM` with a `Done` confirmation button.
- **Date-and-time forms**: pair `TimePicker` beside [Date picker](/arc/date-picker) inside a [Field](/arc/field) row and combine them with `date.ToDateTime(time)` in application logic.

## When not to use

- **A small list of named time buckets**: use [Select](/arc/select) when options are labels like "Morning", "Afternoon", or "End of day" rather than clock times.
- **A calendar date or multi-day span**: use [Date picker](/arc/date-picker) for a single day, [Calendar](/arc/calendar) for an inline month grid, or [Date range picker](/arc/date-range-picker) for a date span.
- **Free-text time entry**: `TimePicker` picks from generated step options or columns and does not parse typed strings; use [Input](/arc/input) with custom validation if users must type arbitrary strings.
- **A duration such as 90 minutes or 2 hours**: use [Number field](/arc/number-field) for elapsed quantities rather than time-of-day values.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<Field Label="Meeting time" Description="Every 15 minutes.">
    <TimePicker SelectedTime="@_time.Value"
                SelectedTimeChanged="@(t => _time.Value = t)"
                MinuteStep="15"
                ClockFormat="TimePickerClockFormat.TwelveHour" />
</Field>

@code {
    readonly State<TimeOnly?> _time = new(new TimeOnly(9, 30));
}
```

### C# usage

```csharp
using AwA.Arc;

var picker = new TimePicker
{
    DefaultTime = new TimeOnly(14, 45, 30),
    Precision = TimePickerPrecision.Second,
    ClockFormat = TimePickerClockFormat.TwentyFourHour,
    SecondStep = 5,
    SelectedTimeChanged = time => ScheduleCutover(time),
};
```

### Anatomy

1. **Trigger button** (`data-slot="arc-time-picker-trigger"`): a rounded field button (`min-w-[168px]`) displaying a `16px` clock glyph (`ArcIcons.Clock`), the formatted `TimeOnly` readout in `tabular-nums` (or `Placeholder`), and a rotating chevron (`rotate-180` when open).
2. **Step list popover** (`data-slot="arc-time-picker-list"`, `role="listbox"`): used when `DropDownLayout` is `List` or `Auto` with `Minute` precision. Renders a `max-h-[250px]` scrolling list of `34px`-tall `role="option"` rows spaced by `MinuteStep` (`1..720`), with a gliding `ArcListHighlight` hover/focus backdrop and a check icon on the active time.
3. **Multi-column popover** (`data-slot="arc-time-picker-column-*"`): used when `DropDownLayout` is `Columns` or `Auto` with `Precision = TimePickerPrecision.Second`. Displays `52px`-wide (`max-h-[216px]`) scrollable columns for `Hr`, `Min` (`MinuteStep` clamped `1..30`), optional `Sec` (`SecondStep` clamped `1..30`), and optional `AM`/`PM` (when 12-hour), plus a bottom `Done` button (`data-slot="arc-time-picker-done"`).

### Clock formats, precision, and defaults

- **`ClockFormat`**: `TwelveHour` (default, e.g. `"9:15 AM"` / `"9:15:30 AM"`), `TwentyFourHour` (`"09:15"` / `"09:15:30"`), or `Auto` (inspects `CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern` for `'H'` to choose 24-hour vs. 12-hour).
- **`DropDownLayout` & `Precision`**: `Auto` shows a single scrolling list for `Minute` precision and automatically switches to side-by-side columns when `Precision = TimePickerPrecision.Second`. Set `DropDownLayout = TimePickerDropDownLayout.Columns` explicitly if you want columns even at minute precision (for example with `MinuteStep = 1`).
- **`DefaultTime` & null values**: `DefaultTime` initializes to `09:00` (`new TimeOnly(9, 0)`). Set `DefaultTime = null` (or pass `SelectedTime = null` in controlled mode) if you want the trigger to display `Placeholder` (`"Select a time"`) until the user chooses a value.
- **Immediate selection behavior**: in list mode, clicking an option sets `SelectedTime` and closes the popover; in column mode, clicking a cell updates that unit (`Hour`, `Minute`, `Second`, or `AM`/`PM`) live while keeping the popover open until the user clicks `Done` or dismisses the popover.

## Examples

### Steps, clock formats & seconds columns

Compare 12-hour 15-minute slots, 24-hour 5-minute intervals, and multi-column `Second` precision.

<Demo name="Steps, clock formats & seconds columns" />

### Sizes & disabled state

Available in `Small`, `Medium`, and `Large` heights to align with sibling date and text inputs.

<Demo name="Sizes & disabled state" />

### Best practices

- **Set `DefaultTime = null` for required inputs**: when a user must explicitly pick a time rather than accidentally submitting `09:00`, pass `DefaultTime = null` so `Placeholder` renders clearly.
- **Use `Columns` for fine-grained steps**: if `MinuteStep = 1` or `Precision = Second`, multi-column layout avoids scrolling through hundreds of list entries.
- **Match `Size` to neighboring fields**: keep `Small` (`36px`), `Medium` (`44px`), or `Large` (`50px`) aligned with adjacent `DatePicker` and `Input` controls.

## Motion

- The popover opens with `data-[state=open]:animate-arc-menu-in` and closes with `animate-arc-menu-out`, while the trigger chevron rotates `180°` via `.arc-chevron`.
- Inside both the step list and column lists, `ArcListHighlight` glides smoothly behind the hovered or focused row (`rounded-[12px]` in list mode, `rounded-[10px]` in column cells).

## Accessibility and keyboard

- **Trigger & listbox semantics**: the trigger exposes `data-state` (`"open"` / `"closed"`) and `disabled` when `Disabled` is `true`. List options use `role="listbox"` and `role="option"` with `aria-selected="true"` / `"false"`.
- **Focus rings**: all trigger, option, column cell, and `Done` buttons surface clear `--arc-focus-ring` focus indicators.

| Key | Action |
| --- | --- |
| `Enter` / `Space` (on trigger) | Opens or toggles the time selector popover. |
| `Tab` / `Shift+Tab` | Moves focus between options, columns, and the `Done` button inside the popover. |
| `Enter` / `Space` (on option or cell) | Selects the focused time slot (closing list mode) or updates the active column unit. |
| `Escape` | Dismisses the open popover and returns focus to the trigger. |

## Responsive and performance notes

- **Trigger minimum width**: the trigger enforces `min-w-[168px]` (`min-w-[max(11rem,var(--aw-popper-anchor-width,0px))]` on the popover) so 12-hour and second-precision readouts do not truncate prematurely.
- **Independent column highlighters**: each column maintains its own `ArcListHighlight` instance and resets highlight geometry cleanly when the popover closes.

## API reference

Public properties and callbacks on `TimePicker`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `SelectedTime` | `TimeOnly?` | `null` | Controlled selected time. Leave `null` for uncontrolled mode. |
| `DefaultTime` | `TimeOnly?` | `09:00` | Initial selected time when uncontrolled (`new TimeOnly(9, 0)`). |
| `SelectedTimeChanged` | `Action<TimeOnly>?` | `null` | Callback raised when the user picks or updates a time. |
| `ClockFormat` | `TimePickerClockFormat` | `TimePickerClockFormat.TwelveHour` | Display format (`Auto`, `TwelveHour`, or `TwentyFourHour`). |
| `Precision` | `TimePickerPrecision` | `TimePickerPrecision.Minute` | Smallest editable unit (`Minute` or `Second`). |
| `DropDownLayout` | `TimePickerDropDownLayout` | `TimePickerDropDownLayout.Auto` | Popup presentation (`Auto`, `List`, or `Columns`). |
| `MinuteStep` | `int` | `15` | Minutes between options (`1..720` in list mode; clamped `1..30` in column mode). |
| `SecondStep` | `int` | `1` | Seconds between options in the `Sec` column when `Precision` is `Second` (`1..30`). |
| `Placeholder` | `string` | `"Select a time"` | Placeholder displayed when no time is chosen. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Trigger height preset (`Small`, `Medium`, `Large`). |
| `Disabled` | `bool` | `false` | Disables trigger interaction and prevents opening the popover. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the trigger button. |
| `Rest` | `AttributeDictionary?` | `null` | Unmatched HTML/ARIA attributes forwarded to the trigger element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact height (`36px` in standard density). |
| `Medium` | `1` | Default form control height (`44px` in standard density). |
| `Large` | `2` | Tall height for prominent toolbars or touch targets (`50px` in standard density). |

### `TimePickerClockFormat` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | Inspects `CultureInfo.CurrentCulture` short time pattern to choose 12h or 24h display. |
| `TwelveHour` | `1` | 12-hour clock with `AM`/`PM` designators (e.g. `"9:15 AM"`). |
| `TwentyFourHour` | `2` | 24-hour clock format (e.g. `"09:15"` or `"22:15:30"`). |

### `TimePickerDropDownLayout` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | Renders `List` for `Minute` precision and switches to `Columns` for `Second` precision. |
| `List` | `1` | Single scrolling list of times spaced by `MinuteStep`. |
| `Columns` | `2` | Side-by-side scrollable columns for Hour, Minute, optional Second, and optional `AM`/`PM`. |

### `TimePickerPrecision` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Minute` | `0` | Hour and minute precision (`h:mm tt` / `HH:mm`). |
| `Second` | `1` | Hour, minute, and second precision (`h:mm:ss tt` / `HH:mm:ss`). |

## Related

- [Calendar](/arc/calendar): Interactive month grid with month navigation, today highlight, and accent selection pill.
- [Date picker](/arc/date-picker): Formatted date trigger paired with a floating `Calendar` popover.
- [Date range picker](/arc/date-range-picker): Dual-month calendar range picker with presets, hover preview, and Apply/Cancel draft workflow.
- [Date period picker](/arc/date-period-picker): Month, Quarter, and Fiscal Year selector with presets, fiscal year start month, and closed accounting period indicators.
- [Color picker](/arc/color-picker): Arc accent swatches, custom hex input, live preview, and OKLCH (`L`, `C`, `H`) readout.

## Source

- `src/AwA.Arc.Primitives/Pickers/TimePicker.cs`
- NuGet package: `AwAUI.Arc`
