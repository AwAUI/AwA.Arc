---
title: "Date period picker"
summary: "Month, Quarter, and Fiscal Year selector with presets, fiscal year start month, and closed accounting period indicators."
---

<Demo name="Month, quarter & fiscal year picker" />

## When to use

`DatePeriodPicker` selects a structured accounting or reporting period—a calendar month, fiscal quarter, or 12-month fiscal year—and resolves it into an inclusive `DatePeriod` (`Start` and `End` `DateOnly` bounds plus a canonical `Label`). Use it in finance, analytics, and executive reporting views where users think in fiscal periods rather than arbitrary start/end days.

- **Financial close and ledger reporting**: controllers switch between `Month`, `Quarter`, and `Fiscal Year` views while closed periods (`ClosedPeriods`) display a lock icon and are blocked from selection unless `AllowClosedPeriods` is enabled.
- **Custom fiscal calendars**: organizations whose fiscal year begins in April (`FiscalYearStartMonth = 4`), July (`7`), or October (`10`) get automatically aligned `FY` quarters and 12-month spans via `DatePeriodMath`.
- **Executive KPI filters with quick shortcuts**: analysts jump to `This month`, `Last month`, `This quarter`, `Last quarter`, `This FY`, or `Last FY` in one click from the preset rail while seeing the exact inclusive date range right in the trigger and footer.

## When not to use

- **Arbitrary start and end day spans**: use [Date range picker](/arc/date-range-picker) when users need to pick custom multi-day windows (such as 14-day campaigns or hotel stays) rather than aligned months, quarters, or fiscal years.
- **A single calendar day**: use [Date picker](/arc/date-picker) for due dates, birthdays, or invoice issue dates, or [Calendar](/arc/calendar) when an inline month grid should stay visible on screen.
- **A short list of custom named options**: use [Select](/arc/select) or [Segmented control](/arc/segmented-control) when options are non-calendar buckets such as "All time" or "Custom cohort".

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

<DatePeriodPicker SelectedPeriod="@_period.Value"
                  SelectedPeriodChanged="@(p => _period.Value = p)"
                  FiscalYearStartMonth="4"
                  ClosedPeriods="@_closedPeriods"
                  AllowClosedPeriods="false" />

@code {
    readonly State<DatePeriod?> _period = new(DatePeriodMath.ResolveQuarter(2026, 2, fiscalYearStartMonth: 4));
    readonly ClosedDatePeriod[] _closedPeriods =
    [
        new(new DateOnly(2026, 1, 1), new DateOnly(2026, 3, 31), "Q1 Closed"),
    ];
}
```

### C# usage

```csharp
using AwA.Arc;

var picker = new DatePeriodPicker
{
    DefaultPeriod = DatePeriodMath.ResolveQuarter(2026, 2, fiscalYearStartMonth: 4),
    FiscalYearStartMonth = 4,
    ClosedPeriods =
    [
        new ClosedDatePeriod(new DateOnly(2026, 1, 1), new DateOnly(2026, 3, 31), "Q1 Closed"),
    ],
    AllowClosedPeriods = false,
    SelectedPeriodChanged = period => LoadLedger(period),
};
```

### Anatomy

1. **Trigger button** (`data-slot="arc-date-period-picker-trigger"`): displays a calendar-days icon, the active `DatePeriod.Label` (or `Placeholder`), an optional inline date-range hint (`MMM d – MMM d, yyyy` when `ShowDateRangePreview` is `true` on `sm:`+ widths), and a rotating chevron.
2. **Preset rail** (`data-slot="arc-date-period-presets"`): an optional `144px` left rail (`ShowPresets = true`) listing `DatePeriodPresets.Default` filtered to `AllowedGranularities`. Presets overlapping a closed period show a lock glyph and are disabled unless `AllowClosedPeriods` is `true`.
3. **Granularity switcher** (`data-slot="arc-date-period-granularities"`): a segmented tab strip (`role="tablist"`) switching between `Month`, `Quarter`, and `Fiscal Year` (hidden automatically if `AllowedGranularities` contains only one value).
4. **Year navigation header**: steps by 1 year in `Month` and `Quarter` views, or by 9 years in `FiscalYear` view (`YYYY – YYYY`), respecting `MinYear` and `MaxYear`.
5. **Period grid** (`data-slot="arc-date-period-grid"`): a 3-column grid for months (`Jan`–`Dec`) and fiscal years (9-year window), or a 2-column grid for quarters (`Q1`–`Q4` with month sub-ranges like `Apr–Jun`).
6. **Footer preview** (`data-slot="arc-date-period-footer"`): displays the active `DatePeriod.Label` and full `yyyy-MM-dd – yyyy-MM-dd` range when a period is selected and `ShowDateRangePreview` is `true`.

### Fiscal year configuration and `DatePeriodMath`

Set `FiscalYearStartMonth` (`1..12`, clamped by `DatePeriodMath.NormalizeStartMonth`) to align quarters and fiscal years with your organization's accounting calendar:

- When `FiscalYearStartMonth` is `1` (January), quarters format as `2026 Q1`–`2026 Q4` and fiscal years as `2026`.
- When `FiscalYearStartMonth` is non-January (e.g., `4` for April), quarters format as `FY2026 Q1` (`Apr–Jun`) through `FY2026 Q4` (`Jan–Mar`), and fiscal years as `FY2026` (`Apr 26–Mar 27`).
- Use `DatePeriodMath.ResolveMonth`, `ResolveQuarter`, `ResolveFiscalYear`, and `ResolvePeriodContaining` to construct controlled values or defaults in code.

### Closed and disabled periods

- **`ClosedPeriods`**: any cell or preset overlapping a `ClosedDatePeriod` displays a lock icon (`ArcIcons.Lock`), dashed muted border, and strikethrough text, with `data-closed-period="true"`. When `AllowClosedPeriods` is `false` (default), closed cells are non-interactive; set `AllowClosedPeriods = true` when closed periods should still be inspectable in read-only reports.
- **`DisabledPeriods` & `IsPeriodDisabled`**: disable individual `DatePeriod` values or supply a dynamic predicate alongside `MinYear` and `MaxYear` bounds.

### Sizes and states

- **Trigger height (`ControlSize`)**: `Small` (`--arc-control-sm`, `36px` in standard density), `Medium` (`--arc-control-md`, `44px`, default), and `Large` (`--arc-control-lg`, `50px`).
- **Disabled (`Disabled`)**: dims the trigger to `50%` opacity (`disabled:opacity-50`), suppresses pointer/keyboard activation, and prevents opening the popover.

## Motion

- Opening the popover animates with `animate-arc-popup-in`, while the trigger chevron rotates `180°` smoothly via `.arc-chevron`.
- Tab pills, preset buttons, and period cells apply crisp `transition-colors` state transitions.

## Accessibility and keyboard

- **Trigger semantics**: exposes `aria-haspopup="dialog"`, `aria-expanded` (`"true"` / `"false"`), and `data-state` (`"open"` / `"closed"`).
- **Switcher & grid semantics**: granularity buttons form a `role="tablist"` with `aria-selected`; the period grid uses `role="listbox"` with `role="option"` cells, `aria-selected`, and descriptive `aria-label` values (appending `" (Closed period)"` or custom `ClosedDatePeriod.Label` when closed).

| Key | Action |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | Moves focus between adjacent periods in the grid. |
| `ArrowUp` / `ArrowDown` | Moves focus up or down by one grid row (`2` or `3` columns depending on granularity). |
| `Enter` / `Space` | Selects the focused period (if not blocked/disabled) and closes the popover. |
| `Escape` | Closes the popover without changing the selected period. |

## API reference

Public properties and callbacks on `DatePeriodPicker`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `SelectedPeriod` | `DatePeriod?` | `null` | Controlled selected period. Leave `null` for uncontrolled mode. |
| `DefaultPeriod` | `DatePeriod?` | `null` | Initial period when uncontrolled. |
| `SelectedPeriodChanged` | `Action<DatePeriod?>?` | `null` | Callback invoked when the user selects a period. |
| `Granularity` | `DatePeriodGranularity?` | `null` | Controlled active granularity (`Month`, `Quarter`, `FiscalYear`). |
| `DefaultGranularity` | `DatePeriodGranularity` | `DatePeriodGranularity.Month` | Initial granularity when uncontrolled. |
| `GranularityChanged` | `Action<DatePeriodGranularity>?` | `null` | Callback invoked when granularity changes. |
| `AllowedGranularities` | `IReadOnlyList<DatePeriodGranularity>?` | `null` | Granularity tabs exposed in the popover switcher (defaults to all three). |
| `FiscalYearStartMonth` | `int` | `1` | First month of the fiscal year (`1..12`, e.g. `1` = Jan, `4` = Apr, `7` = Jul, `10` = Oct). |
| `Presets` | `IReadOnlyList<DatePeriodPreset>?` | `DatePeriodPresets.Default` | Shortcut presets displayed in the side rail. |
| `ShowPresets` | `bool` | `true` | Shows or hides the preset rail beside the period grid. |
| `ClosedPeriods` | `IReadOnlyList<ClosedDatePeriod>?` | `null` | Accounting periods overlaid with a lock indicator on cells and presets. |
| `AllowClosedPeriods` | `bool` | `false` | When `true`, closed periods remain selectable while still displaying a closed indicator. |
| `DisabledPeriods` | `IReadOnlySet<DatePeriod>?` | `null` | Explicit set of disabled `DatePeriod` values. |
| `IsPeriodDisabled` | `Func<DatePeriod, bool>?` | `null` | Predicate returning `true` for periods that cannot be selected. |
| `MinYear` | `int?` | `null` | Optional lower year bound. |
| `MaxYear` | `int?` | `null` | Optional upper year bound. |
| `ShowDateRangePreview` | `bool` | `true` | Shows the resolved inclusive date range in the trigger and popover footer. |
| `Placeholder` | `string` | `"Select period"` | Trigger placeholder when no period is selected. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Trigger height preset (`Small`, `Medium`, `Large`). |
| `Disabled` | `bool` | `false` | Disables trigger interaction and prevents opening the popover. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the trigger button. |
| `Rest` | `AttributeDictionary?` | `null` | Unmatched HTML/ARIA attributes forwarded to the trigger element. |

## Supporting types

### `ClosedDatePeriod` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Start` | `DateOnly` | `—` | Inclusive start date of the closed accounting period. |
| `End` | `DateOnly` | `—` | Inclusive end date of the closed accounting period. |
| `Label` | `string?` | `null` | Optional label announced in accessibility text and validation messages (defaults to `"Closed period"`). |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact height (`36px` in standard density). |
| `Medium` | `1` | Default form control height (`44px` in standard density). |
| `Large` | `2` | Tall height for prominent headers or touch targets (`50px` in standard density). |

### `DatePeriod` (readonly record struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Granularity` | `DatePeriodGranularity` | `—` | Period granularity (`Month`, `Quarter`, or `FiscalYear`). |
| `Year` | `int` | `—` | Calendar year (for `Month`) or fiscal year number (for `Quarter` / `FiscalYear`). |
| `Index` | `int` | `—` | Month number (`1..12`), quarter index (`1..4`), or `1` for fiscal years. |
| `Start` | `DateOnly` | `—` | Inclusive first day of the resolved period. |
| `End` | `DateOnly` | `—` | Inclusive last day of the resolved period. |
| `Label` | `string` | `—` | Canonical display label (such as `"2026-04"`, `"FY2026 Q1"`, or `"FY2026"`). |

### `DatePeriodGranularity` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Month` | `0` | Calendar month granularity (`Jan`–`Dec`). |
| `Quarter` | `1` | Three-month fiscal quarter granularity (`Q1`–`Q4`). |
| `FiscalYear` | `2` | Twelve-month fiscal year granularity (`9`-year grid per page). |

### `DatePeriodPreset` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Button text shown in the left preset rail (such as `"This quarter"`). |
| `Granularity` | `DatePeriodGranularity` | `—` | Target granularity switched to when the preset is clicked. |
| `Resolve` | `Func<DateOnly, int, DatePeriod>` | `—` | Resolver receiving `(today, fiscalYearStartMonth)` and returning the target `DatePeriod`. |

## Related

- [Calendar](/arc/calendar): Interactive month grid with month navigation, today highlight, and accent selection pill.
- [Date picker](/arc/date-picker): Formatted date trigger paired with a floating `Calendar` popover.
- [Date range picker](/arc/date-range-picker): Dual-month calendar range picker with presets, hover preview, and Apply/Cancel draft workflow.
- [Time picker](/arc/time-picker): 12h/24h time selector supporting step-list and multi-column Hour/Minute/Second layouts.
- [Color picker](/arc/color-picker): Arc accent swatches, custom hex input, live preview, and OKLCH (`L`, `C`, `H`) readout.

## Source

- `src/AwA.Arc.Primitives/Pickers/DatePeriodPicker.cs`
- NuGet package: `AwAUI.Arc`
