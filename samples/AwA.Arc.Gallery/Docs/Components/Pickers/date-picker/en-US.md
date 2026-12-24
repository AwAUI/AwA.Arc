---
title: "Date picker"
summary: "Formatted date trigger paired with a floating Calendar popover."
---

<Demo name="Date field" />

## When to use

`DatePicker` pairs a compact form trigger button with a floating [Calendar](/arc/calendar) popover. It displays a formatted `DateOnly` readout (or `Placeholder`) inside a field-sized trigger so surrounding form rows, labels, and helper text stay aligned while the month grid opens only on demand.

- **Start, due, and milestone dates in forms**: keep issue dates, deadlines, and target launch dates aligned alongside [Input](/arc/input) and [Select](/arc/select) fields in multi-column forms.
- **Invoice and billing cutoffs**: show a clean ISO 8601 (`yyyy-MM-dd`) or localized date readout while storing a strongly typed `DateOnly?` value.
- **Single-day report filters**: let operators pick a snapshot day in a compact toolbar without dedicating permanent screen space to a full month grid.

## When not to use

- **An always-visible month grid**: use [Calendar](/arc/calendar) when users compare days across a month on booking pages or scheduling consoles.
- **A start and end date span**: use [Date range picker](/arc/date-range-picker) when users choose two endpoints with hover preview, quick presets, and Apply/Cancel confirmation.
- **Month, quarter, or fiscal year reporting periods**: use [Date period picker](/arc/date-period-picker) for aligned accounting intervals and closed-period locking.
- **A time of day**: pair [Time picker](/arc/time-picker) beside `DatePicker` when a schedule requires hours, minutes, or seconds (`DateOnly` carries no time component).
- **A short list of named periods**: use [Select](/arc/select) or [Segmented control](/arc/segmented-control) for options like "This week" or "Next billing cycle".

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

<Field Label="Release date" Description="Target production rollout day.">
    <DatePicker Placeholder="Select release date"
                Format="yyyy-MM-dd"
                SelectedDate="@_date.Value"
                SelectedDateChanged="@(d => _date.Value = d)" />
</Field>

@code {
    readonly State<DateOnly?> _date = new(DateOnly.FromDateTime(DateTime.Today));
}
```

### C# usage

```csharp
using AwA.Arc;

var picker = new DatePicker
{
    Placeholder = "Select release date",
    Format = "yyyy-MM-dd",
    Size = ControlSize.Medium,
    DefaultDate = DateOnly.FromDateTime(DateTime.Today),
    SelectedDateChanged = date => SaveReleaseDate(date),
};
```

### Anatomy

1. **Trigger button** (`data-slot="arc-date-picker-trigger"`): a full-width (`min-w-[200px]`) rounded button styled with `rounded-control border border-border bg-surface shadow-resting`.
2. **Calendar icon & formatted value**: a `16px` calendar glyph (`ArcIcons.Calendar`) followed by the formatted `DateOnly` in `tabular-nums` (`CultureInfo.InvariantCulture`) or the muted `Placeholder` (`"Pick a date"` by default).
3. **Chevron indicator**: a trailing `16px` chevron-down glyph on the right edge of the trigger.
4. **Floating popover** (`data-slot="arc-popover-content"`): anchored below the trigger (`Side.Bottom`, `PopperAlign.Start`, `SideOffset = 6`) hosting an interactive `Calendar` initialized to the current `SelectedDate` and `DisplayMonth`. Picking any day updates the selection and closes the popover automatically.

### Sizes and states

- **Control sizes (`Size`)**: matches sibling inputs and selects via `ArcParts.SizeInputHeightClass` (`Small` = `--arc-control-sm` / `36px`, `Medium` = `--arc-control-md` / `44px`, `Large` = `--arc-control-lg` / `50px` in standard density).
- **Disabled (`Disabled`)**: applies `disabled` to the trigger button, dims opacity to `50%`, disables pointer events, and prevents opening the popover.
- **Controlled vs. uncontrolled**: pass `SelectedDate` + `SelectedDateChanged` for controlled form state, or pass `DefaultDate` (leaving `SelectedDate` as `null`) for uncontrolled self-managed selection.

## Examples

### Sizes & disabled state

Match form field density with `Small`, `Medium`, and `Large` triggers plus the `Disabled` state.

<Demo name="Sizes & disabled state" />

### Display formats

Switch between ISO 8601 (`yyyy-MM-dd`), month-name (`MMM dd, yyyy`), and slash-separated (`dd/MM/yyyy`) display patterns while keeping a strongly typed `DateOnly` value.

<Demo name="Display formats" />

### Best practices

- **Pair with `Field`**: wrap `DatePicker` in [Field](/arc/field) when a form needs a visible label, helper description, or validation message row.
- **Match `Size` across form rows**: keep `Small`, `Medium`, or `Large` consistent with neighboring `Input`, `Select`, and `TimePicker` controls on the same row.
- **Pick unambiguous formats**: prefer `yyyy-MM-dd` or `MMM dd, yyyy` in international teams so `04/05/2026` is never misread across MM/DD and DD/MM locales.

## Motion

- Opening the calendar popover plays `animate-arc-popup-in` anchored `6px` below the trigger.
- Trigger borders transition smoothly on hover (`hover:border-border-strong`) and focus (`focus-visible:ring-2 focus-visible:ring-focus-ring`).

## Accessibility and keyboard

- **Trigger semantics**: renders a native `<button type="button">` with clear focus-visible ring (`--arc-focus-ring`) and `disabled` attribute propagation when `Disabled` is `true`.
- **Nested calendar grid**: once opened, the floating `Calendar` exposes `role="grid"` and full-date `aria-label` strings (`D` format) on every day button, plus `aria-pressed="true"` on the active date.
- Provide a descriptive `aria-label` via an enclosing [Field](/arc/field) or explicit heading when multiple date triggers appear on the same screen.

| Key | Action |
| --- | --- |
| `Enter` / `Space` (on trigger) | Opens or toggles the floating `Calendar` popover. |
| `Tab` / `Shift+Tab` | Moves between the trigger, popover month navigation buttons, and day cells. |
| `Enter` / `Space` (on day cell) | Picks the focused day, invokes `SelectedDateChanged`, and closes the popover. |
| `Escape` | Dismisses the open popover and returns focus to the trigger. |

## API reference

Public properties and callbacks on `DatePicker`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `SelectedDate` | `DateOnly?` | `null` | Controlled selected date value. Leave `null` for uncontrolled mode. |
| `DefaultDate` | `DateOnly?` | `null` | Initial date when uncontrolled. |
| `SelectedDateChanged` | `Action<DateOnly>?` | `null` | Callback raised when a date is chosen from the popover. |
| `Placeholder` | `string` | `"Pick a date"` | Placeholder label shown when no date is selected. |
| `Format` | `string` | `"yyyy-MM-dd"` | `DateOnly` format pattern rendered inside the trigger. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Control height preset (`Small`, `Medium`, or `Large`). |
| `Disabled` | `bool` | `false` | Disables the trigger and prevents opening the popover. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the trigger button. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact height (`36px` in standard density). |
| `Medium` | `1` | Default form field height (`44px` in standard density). |
| `Large` | `2` | Tall height for hero forms or touch layouts (`50px` in standard density). |

## Related

- [Calendar](/arc/calendar): Interactive month grid with month navigation, today highlight, and accent selection pill.
- [Date range picker](/arc/date-range-picker): Dual-month calendar range picker with presets, hover preview, and Apply/Cancel draft workflow.
- [Date period picker](/arc/date-period-picker): Month, Quarter, and Fiscal Year selector with presets, fiscal year start month, and closed accounting period indicators.
- [Time picker](/arc/time-picker): 12h/24h time selector supporting step-list and multi-column Hour/Minute/Second layouts.
- [Field](/arc/field): Form field wrapper providing label, description, and validation message layout.

## Source

- `src/AwA.Arc.Primitives/Pickers/DatePicker.cs`
- NuGet package: `AwAUI.Arc`
