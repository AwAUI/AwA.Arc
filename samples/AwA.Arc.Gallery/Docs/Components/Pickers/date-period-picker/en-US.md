---
title: "Date period picker"
summary: "Month, Quarter, and Fiscal Year selector with presets, fiscal year start month, and closed accounting period indicators."
---

<Demo name="Month, quarter & fiscal year picker" />

## When to use

`DatePeriodPicker` — Month, Quarter, and Fiscal Year selector with presets, fiscal year start month, and closed accounting period indicators.

- Use when you need month, Quarter, and Fiscal Year selector with presets, fiscal year start month, and closed accounting period indicators.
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

- **ARIA attributes**: `aria-expanded`, `aria-haspopup`, `aria-label`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## API reference

Public properties and callbacks on `DatePeriodPicker`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowClosedPeriods` | `bool` | `false` | When true, closed periods remain selectable. |
| `DefaultGranularity` | `DatePeriodGranularity` | `DatePeriodGranularity.Month` | Initial granularity when uncontrolled (default Month). |
| `DefaultPeriod` | `DatePeriod?` | `null` | Initial period when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables interaction. |
| `FiscalYearStartMonth` | `int` | `1` | First month of the fiscal year (1..12). |
| `Granularity` | `DatePeriodGranularity?` | `null` | Controlled active granularity. |
| `MaxYear` | `int?` | `null` | Optional upper year bound. |
| `MinYear` | `int?` | `null` | Optional lower year bound. |
| `Placeholder` | `string` | `"Select period"` | Trigger placeholder when no period is selected. |
| `SelectedPeriod` | `DatePeriod?` | `null` | Controlled selected period. |
| `ShowDateRangePreview` | `bool` | `true` | Shows the resolved inclusive date range below/beside the selected period label. |
| `ShowPresets` | `bool` | `true` | Shows the preset rail beside the period grid (default true). |
| `Size` | `ControlSize` | `ControlSize.Medium` | Trigger height preset. |
| `AllowedGranularities` | `IReadOnlyList<DatePeriodGranularity>?` | `null` | Granularity tabs exposed in the popover switcher. |
| `ClosedPeriods` | `IReadOnlyList<ClosedDatePeriod>?` | `null` | Accounting periods overlaid with a closed badge. |
| `DisabledPeriods` | `IReadOnlySet<DatePeriod>?` | `null` | Explicit disabled period set. |
| `Presets` | `IReadOnlyList<DatePeriodPreset>?` | `Default` | Shortcut presets displayed in the side rail. |
| `GranularityChanged` | `Action<DatePeriodGranularity>?` | `null` | Callback invoked when granularity changes. |
| `IsPeriodDisabled` | `Func<DatePeriod, bool>?` | `null` | Predicate marking periods as disabled. |
| `SelectedPeriodChanged` | `Action<DatePeriod?>?` | `null` | Callback invoked when the user selects a period. |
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

### `DatePeriod` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Granularity` | `DatePeriodGranularity` | `—` | Structured data supplied by the consuming application. |
| `Year` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Index` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Start` | `DateOnly` | `—` | Structured data supplied by the consuming application. |
| `End` | `DateOnly` | `—` | Structured data supplied by the consuming application. |
| `Label` | `string` | `—` | Display label shown in the UI. |

### `DatePeriodGranularity` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Month` | `0` |  |
| `Quarter` | `1` |  |
| `FiscalYear` | `2` |  |

### `DatePeriodPreset` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Granularity` | `DatePeriodGranularity` | `—` | Controlled active granularity. |
| `Resolve` | `Func<DateOnly, int, DatePeriod>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

## Related

- [Calendar](/arc/calendar): Interactive month grid with month navigation, today highlight and accent selection pill.
- [Date picker](/arc/date-picker): Formatted date trigger paired with a floating Calendar popover.
- [Date range picker](/arc/date-range-picker): Dual-month calendar range picker with presets, hover preview and Apply/Cancel draft workflow.
- [Time picker](/arc/time-picker): 12h/24h time selector supporting step-list and multi-column Hour/Minute/Second layouts.
- [Color picker](/arc/color-picker): Arc accent swatches, custom hex input, live preview and OKLCH (L, C, H) readout.

## Source

- `src/AwA.Arc.Primitives/Pickers/DatePeriodPicker.cs`
- NuGet package: `AwAUI.Arc`
