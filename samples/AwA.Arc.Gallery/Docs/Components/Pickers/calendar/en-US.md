---
title: "Calendar"
summary: "Interactive month grid with month navigation, today highlight and accent selection pill."
---

<Demo name="Single date" />

## When to use

`Calendar` — Interactive month grid with month navigation, today highlight and accent selection pill.

- Use when you need interactive month grid with month navigation, today highlight and accent selection pill.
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

<Calendar SelectedDate="@_selected.Value"
          SelectedDateChanged="@(date => _selected.Value = date)" />

@code {
    readonly State<DateOnly> _selected = new(DateOnly.FromDateTime(DateTime.Today));
}
```

## Examples

### Uncontrolled default date

Provide DefaultDate for self-managed selection without wiring external state.

<Demo name="Uncontrolled default date" />

## Anatomy and states

Use Calendar when the month grid is the primary surface on screen (booking pages, scheduling panels). For a compact form field that opens a calendar popup, use DatePicker.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `Calendar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultDate` | `DateOnly?` | `null` | Initial selected date when uncontrolled. |
| `DisplayMonth` | `DateOnly?` | `null` | Programmatically jumps the visible month grid. |
| `SelectedDate` | `DateOnly?` | `null` | Controlled selected date. Leave null for uncontrolled mode. |
| `SelectedDateChanged` | `Action<DateOnly>?` | `null` | Invoked whenever the user picks a day. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |

## Related

- [Date picker](/arc/date-picker): Formatted date trigger paired with a floating Calendar popover.
- [Date range picker](/arc/date-range-picker): Dual-month calendar range picker with presets, hover preview and Apply/Cancel draft workflow.
- [Date period picker](/arc/date-period-picker): Month, Quarter, and Fiscal Year selector with presets, fiscal year start month, and closed accounting period indicators.
- [Time picker](/arc/time-picker): 12h/24h time selector supporting step-list and multi-column Hour/Minute/Second layouts.
- [Color picker](/arc/color-picker): Arc accent swatches, custom hex input, live preview and OKLCH (L, C, H) readout.

## Source

- `src/AwA.Arc.Primitives/Pickers/Calendar.cs`
- NuGet package: `AwAUI.Arc`
