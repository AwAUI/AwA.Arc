---
title: "Date range picker"
summary: "Dual-month calendar range picker with presets, hover preview and Apply/Cancel draft workflow."
---

<Demo name="Playground" />

## When to use

`DateRangePicker` — Dual-month calendar range picker with presets, hover preview and Apply/Cancel draft workflow.

- Use when you need dual-month calendar range picker with presets, hover preview and Apply/Cancel draft workflow.
- **Scheduling and reporting ranges**: choose exact dates, fiscal periods, or multi-day windows with presets and draft confirmation.
- **Time and color configuration**: pick meeting times, theme accents, or visual swatch tokens with live preview readouts.
- **Expressive reactions and composers**: insert curated emoji or structured values quickly from a searchable popover.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Booking window with Min/Max bounds

Constrain selectable dates with MinDate and MaxDate and hide the preset rail for hotel stays or sprint scheduling.

<Demo name="Booking window with Min/Max bounds" />

### Single-month compact & custom format

Switch to MonthCount = One for narrow sidebars and format dates using any standard .NET DateOnly format string.

<Demo name="Single-month compact & custom format" />

## Anatomy and states

### Variants and sizes

- **`ControlSize`**: `Small`, `Medium`, `Large`

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **Semantic roles**: `alert`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Dual-month calendar range picker with presets, hover preview and Apply/Cancel draft workflow.
- **Responsive**: Selections inside the popover are drafted with live hover preview and committed only on Apply; Cancel or Escape discards.

## API reference

Public properties and callbacks on `DateRangePicker`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowClosedPeriods` | `bool` | `false` | When true, closed periods remain visually indicated but can still be selected. |
| `DefaultRange` | `DateRange?` | `null` | Initial range when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables interaction. |
| `Format` | `string` | `"MMM d, yyyy"` | DateOnly display format string. |
| `MaxDate` | `DateOnly?` | `null` | Maximum selectable date. |
| `MaxRangeDays` | `int?` | `null` | Optional maximum inclusive span in calendar days (e.g. 7 allows a 7-day range). |
| `MinDate` | `DateOnly?` | `null` | Minimum selectable date. |
| `MonthCount` | `DateRangePickerMonths` | `Auto` | Auto, One, or Two visible calendar months. |
| `Placeholder` | `string` | `"Select dates"` | Placeholder displayed when no range is selected. |
| `SelectedRange` | `DateRange?` | `null` | Controlled applied range. Leave null for uncontrolled mode. |
| `ShowPresets` | `bool` | `true` | When false, hides the preset rail. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Trigger height preset. |
| `ClosedPeriods` | `IReadOnlyList<ClosedDatePeriod>?` | `null` | Closed accounting/fiscal periods rendered with closed indicators (and blocked unless AllowClosedPeriods is true). |
| `DisabledDates` | `IReadOnlySet<DateOnly>?` | `null` | Optional explicit set of individually disabled dates. |
| `Presets` | `IReadOnlyList<DateRangePreset>?` | `null` | Preset shortcuts displayed beside the calendar; null uses Default. |
| `IsDateDisabled` | `Func<DateOnly, bool>?` | `null` | Optional predicate returning true for dates that cannot be selected. |
| `SelectedRangeChanged` | `Action<DateRange?>?` | `null` | Raised when the user applies or clears a range. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the trigger button. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ClosedDatePeriod` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Start` | `DateOnly` | `—` | Structured data supplied by the consuming application. |
| `End` | `DateOnly` | `—` | Structured data supplied by the consuming application. |
| `Label` | `string?` | `—` | Display label shown in the UI. |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

### `DateRange` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Start` | `DateOnly` | `—` | Structured data supplied by the consuming application. |
| `End` | `DateOnly` | `—` | Structured data supplied by the consuming application. |
| `Days` | `int` | `—` | Numeric value supplied by the consuming application. |

### `DateRangePickerMonths` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` |  |
| `One` | `1` |  |
| `Two` | `2` |  |

### `DateRangePreset` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `ResolveRange` | `Func<DateOnly, DateRange>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

## Related

- [Calendar](/arc/calendar): Interactive month grid with month navigation, today highlight and accent selection pill.
- [Date picker](/arc/date-picker): Formatted date trigger paired with a floating Calendar popover.
- [Date period picker](/arc/date-period-picker): Month, Quarter, and Fiscal Year selector with presets, fiscal year start month, and closed accounting period indicators.
- [Time picker](/arc/time-picker): 12h/24h time selector supporting step-list and multi-column Hour/Minute/Second layouts.
- [Color picker](/arc/color-picker): Arc accent swatches, custom hex input, live preview and OKLCH (L, C, H) readout.

## Source

- `src/AwA.Arc.Primitives/Pickers/DateRangePicker.cs`
- NuGet package: `AwAUI.Arc`
