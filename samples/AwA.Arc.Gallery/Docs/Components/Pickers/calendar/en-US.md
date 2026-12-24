---
title: "Calendar"
summary: "Interactive month grid with month navigation, today highlight, and accent selection pill."
---

<Demo name="Single date" />

## When to use

`Calendar` renders an inline month grid on the page, keeping the selected day, month navigation, and today indicator visible at all times. Use it on screens where the calendar itself is the primary workspace—booking views, appointment scheduling panels, or date-selection dashboards where people compare several days before committing. When you only need a compact form trigger that opens a calendar on demand, reach for [Date picker](/arc/date-picker) instead.

- **Stay dates on a booking page**: a guest selects a check-in date in a hotel or rental flow while keeping weekends and surrounding dates visible without opening a popup.
- **Appointment scheduling consoles**: an operator picks a clinic or service day first so available time slots can load for that exact date.
- **Leave and shift planning**: a team lead marks a day for a shift change or leave request while editing neighboring form details on the same screen.
- **Single-day report anchors**: an analyst picks a statement or snapshot date directly from an always-visible month grid beside KPI summaries.

## When not to use

- **A compact date field inside a form**: use [Date picker](/arc/date-picker). It renders a trigger button with a formatted `DateOnly` readout and opens `Calendar` in a floating popover so form rows stay aligned.
- **A start and end date span**: use [Date range picker](/arc/date-range-picker). It pairs dual month grids with hover preview, quick presets, and an Apply/Cancel draft workflow.
- **A time of day**: pair [Time picker](/arc/time-picker) alongside a date control. `Calendar` works exclusively with `DateOnly` values and has no time component.
- **Dated records with columns and sorting**: use [Data grid](/arc/data-grid) for invoices, orders, or audit logs sorted by date.
- **Multi-month event scheduling**: use [Month calendar](/arc/month-calendar), [Week calendar](/arc/week-calendar), or [Scheduler](/arc/scheduler) when you need event bars, multi-day spans, or time grids.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once at application startup:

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

<Calendar SelectedDate="@_selected.Value"
          SelectedDateChanged="@(date => _selected.Value = date)" />

@code {
    readonly State<DateOnly> _selected = new(DateOnly.FromDateTime(DateTime.Today));
}
```

### C# usage

```csharp
using AwA.Arc;

var selected = DateOnly.FromDateTime(DateTime.Today);

var calendar = new Calendar
{
    SelectedDate = selected,
    DisplayMonth = new DateOnly(2026, 11, 1),
    SelectedDateChanged = date => selected = date,
};
```

### Anatomy

1. **Header bar**: displays the previous-month chevron button on the left, the localized month and year title (`MMMM yyyy` from `CultureInfo.CurrentCulture`) in the center, and the next-month chevron button on the right. Both navigation buttons are `32px` circular ghost icon buttons (`size-8 rounded-pill`).
2. **Weekday strip**: seven short weekday labels (`ShortestDayNames`) ordered from the resolved first day of the week (`CalendarMath.ResolveFirstDayOfWeek`).
3. **Six-week day grid**: a 7-column grid populated by `CalendarMath.LayoutMonth` with `36px × 36px` (`h-9 w-9 rounded-pill`) day buttons using tabular numerals (`tabular-nums`). Leading and trailing days from neighboring months appear at `50%` opacity (`opacity-50`).
4. **Today & selection indicators**: today's cell carries a subtle `1px` accent ring (`ring-1 ring-accent text-accent`), while the selected day fills with `--arc-accent` and `--arc-accent-foreground`.
5. **Surface container**: a fixed `288px`-wide (`w-[288px]`) rounded panel (`rounded-panel border border-border bg-surface p-4 shadow-resting`). Because the grid always renders six rows, height stays constant when stepping across months.

### Controlled and uncontrolled selection

- **Controlled**: set `SelectedDate` (`DateOnly?`) and update your state inside `SelectedDateChanged`. The selected highlight reflects `SelectedDate` immediately on rebuild.
- **Uncontrolled**: leave `SelectedDate` as `null` and optionally pass `DefaultDate` so the calendar manages its own internal selection via `ControllableState<DateOnly?>`.
- **Stepping months**: clicking a day from an adjacent month (`data-outside-month="true"`) selects that day and automatically advances or rewinds the visible month grid to that day's month.

## Examples

### Uncontrolled default date

Provide `DefaultDate` for self-managed selection without wiring external state.

<Demo name="Uncontrolled default date" />

### Programmatic month navigation

Pass `DisplayMonth` (any `DateOnly` in the target month) to jump the visible month view from application state without altering the current `SelectedDate`:

```xml
@using AwA.Arc

<Calendar DefaultDate="@(new DateOnly(2026, 11, 12))"
          DisplayMonth="@_visibleMonth.Value" />

@code {
    readonly State<DateOnly?> _visibleMonth = new(new DateOnly(2026, 12, 1));
}
```

### Best practices

- **Keep `Calendar` for inline month browsing**: if space is tight or the date sits inside a multi-field form, switch to [Date picker](/arc/date-picker).
- **Avoid duplicate month headings**: the header already displays the active month and year, so title the surrounding card by its domain purpose (such as "Stay dates" or "Deployment day") rather than repeating the month name.
- **Pair with a readable summary**: when the chosen date drives downstream actions (like check-in calculations), display the formatted date beside your primary action button for easy review.

### Composition and shell properties

`Calendar` supports `Class` to merge additional Tailwind/Arc utility classes onto the root `grid` container (for example, adjusting shadow or spacing). Standard design tokens (`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-surface`, `--arc-border`, `--arc-foreground`) adapt automatically across Light, Dark, and High Contrast themes.

## Motion

- Day buttons and month navigation chevrons use smooth `transition-colors` feedback on hover, selection, and keyboard focus rings.
- No continuous background timers or idle animations run when the grid is at rest.

## Accessibility and keyboard

- **Grid semantics**: the root container exposes `role="grid"` with `aria-label` set to the active month and year (e.g., `"November 2026"`).
- **Day buttons**: each cell is a native `<button type="button">` with `aria-label` formatted using the culture's long date pattern (`dt.ToString("D", culture)`). Selected cells expose `aria-pressed="true"` and `data-selected="true"`; today exposes `data-today="true"`; adjacent-month cells expose `data-outside-month="true"`.
- **Navigation buttons**: previous and next month controls have explicit `"Previous month"` and `"Next month"` accessible labels.
- **Focus visibility**: all interactive buttons display a 2px `--arc-focus-ring` indicator on `focus-visible`.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between the month navigation buttons and day cells in the grid. |
| `Enter` / `Space` | Activates the focused navigation button (steps month) or selects the focused day cell. |

## API reference

Public properties and callbacks on `Calendar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `SelectedDate` | `DateOnly?` | `null` | Controlled selected date. Leave `null` for uncontrolled mode. |
| `DefaultDate` | `DateOnly?` | `null` | Initial selected date when uncontrolled. |
| `SelectedDateChanged` | `Action<DateOnly>?` | `null` | Callback invoked whenever the user picks a day. |
| `DisplayMonth` | `DateOnly?` | `null` | Optional month to display (year and month are used to jump the visible grid). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |

## Related

- [Date picker](/arc/date-picker): Formatted date trigger paired with a floating `Calendar` popover.
- [Date range picker](/arc/date-range-picker): Dual-month calendar range picker with presets, hover preview, and Apply/Cancel draft workflow.
- [Date period picker](/arc/date-period-picker): Month, Quarter, and Fiscal Year selector with presets, fiscal year start month, and closed accounting period indicators.
- [Time picker](/arc/time-picker): 12h/24h time selector supporting step-list and multi-column Hour/Minute/Second layouts.
- [Month calendar](/arc/month-calendar): Full-screen month event grid for team schedules and multi-day spans.

## Source

- `src/AwA.Arc.Primitives/Pickers/Calendar.cs`
- NuGet package: `AwAUI.Arc`
