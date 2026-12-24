---
title: "Time picker"
summary: "12h/24h time selector supporting step-list and multi-column Hour/Minute/Second layouts."
---

<Demo name="Playground" />

## When to use

`TimePicker` — 12h/24h time selector supporting step-list and multi-column Hour/Minute/Second layouts.

- Use when you need 12h/24h time selector supporting step-list and multi-column Hour/Minute/Second layouts.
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

### Steps, clock formats & seconds columns

Compare 12-hour 15-minute slots, 24-hour 5-minute intervals, and multi-column Second precision.

<Demo name="Steps, clock formats & seconds columns" />

### Sizes & disabled state

Available in Small, Medium, and Large heights to align with sibling date and text inputs.

<Demo name="Sizes & disabled state" />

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

- **ARIA attributes**: `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: 12h/24h time selector supporting step-list and multi-column Hour/Minute/Second layouts.

## API reference

Public properties and callbacks on `TimePicker`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ClockFormat` | `TimePickerClockFormat` | `TwelveHour` | Auto, TwelveHour, or TwentyFourHour. |
| `DefaultTime` | `TimeOnly?` | `TimeOnly` | Initial selected time when uncontrolled (default 09:00). |
| `Disabled` | `bool` | `false` | Disables interaction. |
| `DropDownLayout` | `TimePickerDropDownLayout` | `Auto` | Auto, List, or multi-column Columns layout. |
| `MinuteStep` | `int` | `15` | Minutes between options in list mode or minute column (default 15). |
| `Placeholder` | `string` | `"Select a time"` | Placeholder displayed when no time is chosen. |
| `Precision` | `TimePickerPrecision` | `Minute` | Minute or Second precision. |
| `SecondStep` | `int` | `1` | Seconds between options in the second column when Precision is Second (default 1). |
| `SelectedTime` | `TimeOnly?` | `null` | Controlled selected time. Leave null for uncontrolled mode. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Trigger height preset. |
| `SelectedTimeChanged` | `Action<TimeOnly>?` | `null` | Raised when the user picks a new time. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the trigger button. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

### `TimePickerClockFormat` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | Uses the active culture's short time pattern. |
| `TwelveHour` | `1` | 12-hour clock with AM/PM designators (e.g. "9:15 AM"). |
| `TwentyFourHour` | `2` | 24-hour clock (e.g. "09:15"). |

### `TimePickerDropDownLayout` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | Uses the active culture's short time pattern. |
| `List` | `1` | Single scrolling list of times spaced by MinuteStep. |
| `Columns` | `2` | Side-by-side columns for Hour, Minute, (Second), and (AM/PM). |

### `TimePickerPrecision` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Minute` | `0` |  |
| `Second` | `1` |  |

## Related

- [Calendar](/arc/calendar): Interactive month grid with month navigation, today highlight and accent selection pill.
- [Date picker](/arc/date-picker): Formatted date trigger paired with a floating Calendar popover.
- [Date range picker](/arc/date-range-picker): Dual-month calendar range picker with presets, hover preview and Apply/Cancel draft workflow.
- [Date period picker](/arc/date-period-picker): Month, Quarter, and Fiscal Year selector with presets, fiscal year start month, and closed accounting period indicators.
- [Color picker](/arc/color-picker): Arc accent swatches, custom hex input, live preview and OKLCH (L, C, H) readout.

## Source

- `src/AwA.Arc.Primitives/Pickers/TimePicker.cs`
- NuGet package: `AwAUI.Arc`
