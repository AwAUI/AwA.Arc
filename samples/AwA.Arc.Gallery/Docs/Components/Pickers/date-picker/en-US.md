---
title: "Date picker"
summary: "Formatted date trigger paired with a floating Calendar popover."
---

<Demo name="Date field" />

## When to use

`DatePicker` — Formatted date trigger paired with a floating Calendar popover.

- Use when you need formatted date trigger paired with a floating Calendar popover.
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

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<DatePicker Placeholder="Select release date"
            Format="yyyy-MM-dd"
            SelectedDate="@_date.Value"
            SelectedDateChanged="@(d => _date.Value = d)" />

@code {
    readonly State<DateOnly?> _date = new(DateOnly.FromDateTime(DateTime.Today));
}
```

## Examples

### Sizes & disabled state

Match form field density with Small, Medium, and Large triggers plus disabled state.

<Demo name="Sizes & disabled state" />

### Display formats

Switch between ISO 8601, month-name, and slash-separated display formats while storing a strongly typed DateOnly.

<Demo name="Display formats" />

## Anatomy and states

Use DatePicker inside forms for start dates, invoice dates, and deadlines so surrounding fields stay compact while the calendar opens in a popover.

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

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `DatePicker`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultDate` | `DateOnly?` | `null` | Initial date when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables the trigger and prevents opening the popover. |
| `Format` | `string` | `"yyyy-MM-dd"` | DateOnly format pattern rendered inside the trigger. |
| `Placeholder` | `string` | `"Pick a date"` | Placeholder label shown when no date is selected. |
| `SelectedDate` | `DateOnly?` | `null` | Controlled selected date value. |
| `Size` | `ControlSize` | `Medium` | Control height preset: Small, Medium, or Large. |
| `SelectedDateChanged` | `Action<DateOnly>?` | `null` | Callback raised when a date is chosen from the popover. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the trigger button. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

## Related

- [Calendar](/arc/calendar): Interactive month grid with month navigation, today highlight and accent selection pill.
- [Date range picker](/arc/date-range-picker): Dual-month calendar range picker with presets, hover preview and Apply/Cancel draft workflow.
- [Date period picker](/arc/date-period-picker): Month, Quarter, and Fiscal Year selector with presets, fiscal year start month, and closed accounting period indicators.
- [Time picker](/arc/time-picker): 12h/24h time selector supporting step-list and multi-column Hour/Minute/Second layouts.
- [Color picker](/arc/color-picker): Arc accent swatches, custom hex input, live preview and OKLCH (L, C, H) readout.

## Source

- `src/AwA.Arc.Primitives/Pickers/DatePicker.cs`
- NuGet package: `AwAUI.Arc`
