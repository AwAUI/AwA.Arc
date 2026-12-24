---
title: "Date range picker"
summary: "Dual-month calendar range picker with presets, hover preview, and Apply/Cancel draft workflow."
---

<Demo name="Playground" />

## When to use

`DateRangePicker` selects an inclusive span of calendar days as a single `DateRange` value (`Start` and `End` `DateOnly` endpoints). Its trigger displays the applied range in one compact line, while clicking opens a floating popover with a quick-preset rail, one or two month grids, zero-rebuild hover range previews, and an explicit Apply/Cancel draft footer so half-picked spans never trigger premature queries.

- **Analytics and revenue filters**: let users pick common presets (`Today`, `Yesterday`, `Last 7 days`, `Last 30 days`, `This month`, `Last month`, `This quarter`, `Year to date`) or refine an exact custom span before firing a report query on Apply.
- **Hotel stays and leave requests**: constrain check-in and check-out windows with `MinDate`, `MaxDate`, `MaxRangeDays`, `DisabledDates`, or `IsDateDisabled` while previewing the inclusive day count in the footer.
- **Accounting and invoice exports**: overlay `ClosedPeriods` (`ClosedDatePeriod`) with strikethrough styling and tooltips, preventing users from applying ranges that overlap locked books unless `AllowClosedPeriods` is `true`.
- **Compact sidebars and toolbars**: set `MonthCount="DateRangePickerMonths.One"` and hide presets (`ShowPresets="false"`) when horizontal space is limited.

## When not to use

- **A single calendar date**: use [Date picker](/arc/date-picker) for a single due date or birth date, or [Calendar](/arc/calendar) when one month should stay open on the page.
- **Aligned fiscal months, quarters, or years**: use [Date period picker](/arc/date-period-picker) when users choose accounting periods rather than arbitrary day endpoints.
- **A time of day or shift hour**: use [Time picker](/arc/time-picker); `DateRange` stores `DateOnly` dates with no time component.
- **A short fixed list of named intervals**: use [Select](/arc/select) when users only pick from preset labels and never need a calendar.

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

<DateRangePicker SelectedRange="@_range.Value"
                 SelectedRangeChanged="@(r => _range.Value = r)"
                 MonthCount="DateRangePickerMonths.Auto"
                 ShowPresets="true" />

@code {
    readonly State<DateRange?> _range = new(
        new DateRange(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 14)));
}
```

### C# usage

```csharp
using AwA.Arc;

var picker = new DateRangePicker
{
    DefaultRange = new DateRange(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 14)),
    MinDate = new DateOnly(2026, 11, 1),
    MaxDate = new DateOnly(2027, 1, 31),
    MaxRangeDays = 14,
    SelectedRangeChanged = range => LoadReport(range),
};
```

### Anatomy

1. **Trigger button** (`data-slot="arc-date-range-picker-trigger"`): a rounded field button (`min-w-[240px]`) displaying a `16px` calendar-range icon (`ArcIcons.CalendarRange`), the formatted `Start – End` string (or `Placeholder`), and a rotating chevron (`rotate-180` when open).
2. **Preset rail** (`data-slot="arc-date-range-presets"`): a `152px` left column (`ShowPresets = true`) listing `DateRangePresets.Default` or your custom `Presets`. Clicking a preset populates the draft range (clamped to `MinDate`, `MaxDate`, and `MaxRangeDays`) and jumps the month view to its start.
3. **One or two month grids**: each `244px` month pane renders a month navigation header (`Previous month` on the first pane, `Next month` on the last pane), weekday headers, and a 6-row grid of `32px` (`h-8 w-8`) day buttons.
4. **Validation & status footer** (`data-slot="arc-date-range-footer"`): displays either the live draft range and inclusive day count (`"Dec 1 – Dec 14, 2026 · 14 days"`), a single-endpoint prompt (`"Pick an end date"`), or a `role="alert"` validation warning (when `MaxRangeDays` is exceeded or an overlapping `ClosedDatePeriod` is blocked), paired with `Cancel` and `Apply` buttons.

### Draft workflow and hover preview

Inside the open popover, selections remain a draft until the user clicks **Apply**:

- Clicking the first day sets `_draftStart`; moving the pointer across other valid days updates `data-preview-selected` and `data-preview-in-range` attributes directly on pooled day `Element` references via `SetAttributeOverride`—providing instant range highlighting without rebuilding the component tree.
- Clicking a second day orders the endpoints (`DateRange.Ordered`), sets `_draftEnd`, and enables **Apply**.
- Clicking **Cancel**, pressing `Escape`, or clicking outside the popover discards the draft and leaves `SelectedRange` unchanged.

### Constraints and closed periods

- **`MinDate` / `MaxDate` / `DisabledDates` / `IsDateDisabled`**: individually blocked days render at `30%` opacity with `pointer-events-none` and `data-disabled-date="true"`.
- **`MaxRangeDays`**: when a start day is picked, days farther away than `MaxRangeDays - 1` become non-interactive (`data-exceeds-max-range="true"`), and presets exceeding the cap are clamped or flagged in the footer alert.
- **`ClosedPeriods` & `AllowClosedPeriods`**: days inside a `ClosedDatePeriod` render with strikethrough text (`line-through`), `data-closed-period="true"`, and a `title` tooltip; when `AllowClosedPeriods` is `false` (default), closed days are disabled and ranges spanning across a closed period trigger an `alert` warning in the footer.

## Examples

### Booking window with Min/Max bounds

Constrain selectable dates with `MinDate` and `MaxDate` and hide the preset rail for hotel stays or sprint scheduling.

<Demo name="Booking window with Min/Max bounds" />

### Single-month compact & custom format

Switch to `MonthCount = DateRangePickerMonths.One` for narrow sidebars and format dates using any standard .NET `DateOnly` format string.

<Demo name="Single-month compact & custom format" />

### Best practices

- **Keep heavy queries tied to `SelectedRangeChanged`**: because selections stay in draft until **Apply**, subscribing to `SelectedRangeChanged` guarantees downstream charts or exports never fetch for half-selected ranges.
- **Keep custom presets inside `MinDate`/`MaxDate`**: `DateRangePicker` clamps preset picks to bounds, so aligning preset definitions with your business window prevents confusing shifts.
- **Account for inclusive `Days`**: `DateRange.Days` counts both `Start` and `End` (`End.DayNumber - Start.DayNumber + 1`), so a 3-day span (`Mar 3 – Mar 5`) equals `2` nights (`range.Days - 1`).

## Motion

- The popover opens with `animate-arc-popup-in` (`6px` below the trigger), and the trigger chevron rotates `180°` smoothly via `.arc-chevron`.
- Day cells, preset buttons, and footer actions use `transition-colors` for crisp hover and selection feedback.

## Accessibility and keyboard

- **Trigger & overlay**: trigger exposes `data-state` (`"open"` / `"closed"`), `disabled` when `Disabled` is `true`, and `focus-visible:ring-2 focus-visible:ring-focus-ring`.
- **Day labels & alerts**: every day button carries a full-culture long-date `aria-label` (appending `" (Closed period)"` or `" (Closed: <Label>)"` for closed periods), and footer validation errors expose `role="alert"`.

| Key | Action |
| --- | --- |
| `Enter` / `Space` (on trigger) | Opens the range picker popover. |
| `Tab` / `Shift+Tab` | Navigates across presets, month navigation chevrons, day buttons, `Cancel`, and `Apply`. |
| `Enter` / `Space` (on day / preset / footer) | Picks the focused start or end day, applies a preset draft, or triggers `Cancel` / `Apply`. |
| `Escape` | Closes the popover and discards any uncommitted draft changes. |

## Responsive and performance notes

- **Zero-rebuild hover preview**: dragging or hovering between the first and second click updates `data-preview-selected` and `data-preview-in-range` via pooled `Ref<Element>` attribute overrides (`SetAttributeOverride`) without triggering component rebuilds.
- **Compact layout option**: use `MonthCount = DateRangePickerMonths.One` in narrow columns or mobile-width panels to display a single `244px` month pane.

## API reference

Public properties and callbacks on `DateRangePicker`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `SelectedRange` | `DateRange?` | `null` | Controlled applied range. Leave `null` for uncontrolled mode. |
| `DefaultRange` | `DateRange?` | `null` | Initial range when uncontrolled. |
| `SelectedRangeChanged` | `Action<DateRange?>?` | `null` | Callback invoked when the user applies a range. |
| `Presets` | `IReadOnlyList<DateRangePreset>?` | `DateRangePresets.Default` | Preset shortcuts displayed beside the calendar (`null` uses the 8 built-in presets). |
| `ShowPresets` | `bool` | `true` | When `false`, hides the preset rail. |
| `MonthCount` | `DateRangePickerMonths` | `DateRangePickerMonths.Auto` | Visible calendar months (`Auto` defaults to `Two`, `One` shows a single month). |
| `MinDate` | `DateOnly?` | `null` | Minimum selectable date. |
| `MaxDate` | `DateOnly?` | `null` | Maximum selectable date. |
| `MaxRangeDays` | `int?` | `null` | Optional maximum inclusive span in calendar days (e.g. `7` allows a 7-day range). |
| `DisabledDates` | `IReadOnlySet<DateOnly>?` | `null` | Optional explicit set of individually disabled dates. |
| `IsDateDisabled` | `Func<DateOnly, bool>?` | `null` | Optional predicate returning `true` for dates that cannot be selected. |
| `ClosedPeriods` | `IReadOnlyList<ClosedDatePeriod>?` | `null` | Closed accounting periods rendered with closed indicators and blocked unless `AllowClosedPeriods` is `true`. |
| `AllowClosedPeriods` | `bool` | `false` | When `true`, closed periods remain visually indicated but can still be selected. |
| `Placeholder` | `string` | `"Select dates"` | Placeholder displayed when no range is selected. |
| `Format` | `string` | `"MMM d, yyyy"` | `DateOnly` display format string for trigger and footer readouts. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Trigger height preset (`Small`, `Medium`, `Large`). |
| `Disabled` | `bool` | `false` | Disables trigger interaction and prevents opening the popover. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the trigger button. |
| `Rest` | `AttributeDictionary?` | `null` | Unmatched HTML/ARIA attributes forwarded to the trigger element. |

## Supporting types

### `ClosedDatePeriod` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Start` | `DateOnly` | `—` | Inclusive start date of the closed period. |
| `End` | `DateOnly` | `—` | Inclusive end date of the closed period. |
| `Label` | `string?` | `null` | Optional tooltip and accessibility label for the closed period. |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact height (`36px` in standard density). |
| `Medium` | `1` | Default form control height (`44px` in standard density). |
| `Large` | `2` | Tall height for prominent toolbars or touch targets (`50px` in standard density). |

### `DateRange` (readonly record struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Start` | `DateOnly` | `—` | Inclusive start date of the selected range. |
| `End` | `DateOnly` | `—` | Inclusive end date of the selected range. |
| `Days` | `int` | `—` | Computed inclusive span in calendar days (`End.DayNumber - Start.DayNumber + 1`). |

### `DateRangePickerMonths` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | Default layout rendering two side-by-side months in the popover. |
| `One` | `1` | Compact single-month layout for narrow sidebars and small viewports. |
| `Two` | `2` | Explicit dual-month side-by-side layout. |

### `DateRangePreset` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Button label shown in the preset rail (e.g., `"Last 7 days"`). |
| `ResolveRange` | `Func<DateOnly, DateRange>` | `—` | Function receiving local `today` and returning the corresponding `DateRange`. |

## Related

- [Calendar](/arc/calendar): Interactive month grid with month navigation, today highlight, and accent selection pill.
- [Date picker](/arc/date-picker): Formatted date trigger paired with a floating `Calendar` popover.
- [Date period picker](/arc/date-period-picker): Month, Quarter, and Fiscal Year selector with presets, fiscal year start month, and closed accounting period indicators.
- [Time picker](/arc/time-picker): 12h/24h time selector supporting step-list and multi-column Hour/Minute/Second layouts.
- [Color picker](/arc/color-picker): Arc accent swatches, custom hex input, live preview, and OKLCH (`L`, `C`, `H`) readout.

## Source

- `src/AwA.Arc.Primitives/Pickers/DateRangePicker.cs`
- NuGet package: `AwAUI.Arc`
