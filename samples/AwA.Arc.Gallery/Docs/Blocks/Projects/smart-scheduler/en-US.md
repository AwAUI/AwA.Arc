---
title: "Smart scheduler"
summary: "Find a meeting time by saying what matters in plain words: ranked slots appear with match scores, plain-language reasons, and team calendar context, ready to book."
---

<Demo name="Smart scheduler" />

## When to use

`SmartScheduler` helps teams pick an optimal meeting window by combining a live-parsed natural-language preference input with interactive constraint chips (`Prefer mornings`, `Protect lunch`, `No back-to-back`). As you type duration, time-of-day, day-of-week, lunch/buffer keywords, or participant names—or toggle constraint chips—parsed interpretation badges update inline and candidate time slots dynamically re-score, adjust their formatted time ranges, and re-order to surface the top `"Best match"` window ready for one-click booking.

- **Scheduling assistants and AI calendar tools**: Pair a free-text preference prompt with quick toggle constraints so users can immediately see how typed phrases (such as `"30 min afternoon with Priya"`) and chips like `"Protect lunch"` or `"No back-to-back"` affect slot rankings and durations.
- **Cross-team meetings with soft preferences**: Distinguish a `98% fit` conflict-free morning buffer slot from a `64% fit` slot that overlaps lunch, explaining the exact tradeoff in plain words.
- **Fast one-click slot confirmation**: Highlight the top recommendation with a primary `"Book"` button and transition any chosen slot to a confirmed `"Booked"` state in place.

## When not to use

- **Inspecting who is free per slot manually**: Use [Availability picker](/arc/availability-picker) when the organizer wants to toggle individual attendees on or off across a day/time matrix.
- **Browsing or dragging events across a full week grid**: Use [Week calendar](/arc/week-calendar) for full multi-day calendar layout and direct event inspection.
- **Picking a single clock time or date**: Use [Date picker](/arc/date-picker) or [Time picker](/arc/time-picker) for straightforward form inputs.

## Usage

Install `AwAUI.Arc.Blocks.App` and register Arc theme tokens and app blocks once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<SmartScheduler Class="max-w-3xl" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var scheduler = new SmartScheduler
{
    Class = "max-w-3xl",
};
```

## Anatomy and states

### Header, preference input, constraint chips, and ranked slot cards

1. **Header bar**: Uses `BlockParts.HeaderBar` with `ArcIcons.CalendarCheck`, showing `"Smart scheduler"`, `"Describe your ideal meeting constraints to rank conflict-free slots"`, and an `"Auto-ranked"` `Badge` paired with `ArcIcons.Sparkles`.
2. **Preferences, constraint chips, and parsed summary**:
   - **Prompt input**: An AwA.Arc `Input` labeled `"Scheduling preferences"` with a leading `ArcIcons.Sparkles` icon, prefilled with `"45 min with Design & Platform, prefer mornings with buffer"`. `ParsePrompt` extracts duration (`15–120` min from minutes/hours, defaulting to `45` min), time window (`morning`/`am` vs. `afternoon`/`pm`), lunch protection (`avoid lunch`/`no lunch`/`protect lunch`), buffer preference (`buffer`/`no back-to-back`), preferred day (`tue`, `wed`, `thu`), and known participants (`Maya`, `Devon`, `Priya`, `Design`, `Platform`, `Engineering`).
   - **Constraint chips**: Three `BlockParts.PillButton` toggles (`"Prefer mornings"`, `"Protect lunch"`, `"No back-to-back"`). Combined with parsed prompt criteria, these adjust each slot's `AdjustedScore` (clamped to `10–99`) and re-sort descending; explicit typed morning/afternoon intent takes priority in window scoring.
   - **Parsed criteria badges**: Directly below the chips, `Badge` pills display the interpreted duration (`"{N} min"`), detected time window (`"Morning"` / `"Afternoon"`), preferred day (`"TUE"` / `"WED"` / `"THU"`), and matched attendees.
3. **Ranked slot cards**: Each row renders `.arc-app-row` styling (`border-accent/50 bg-accent-subtle/15` for the top pick, `border-success bg-success-subtle/20` when booked):
   - Date and dynamically formatted time range (`"{DayLabel} · {TimeRange}"`, recalculated from the slot's start time and parsed duration), fit score `Badge` (`"{AdjustedScore}% fit"`, `Success` at `90%+`), and `"Best match"` `Badge` (`BadgeVariant.Accent`) on the first ranked slot.
   - Plain-language `Reason` and `"Team context: {BusyNote}"`.
   - `"Book"` / `"Booked"` `Button` (`ArcIcons.CalendarCheck` switching to `ArcIcons.CircleCheck` with `text-success`).

### Composition and shell properties

`SmartScheduler` is wrapped in `BlockParts.Shell` (`data-slot="arc-block-smart-scheduler"`): `Class` merges Tailwind/Arc utility classes onto the root container, and `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-success-subtle`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- Ranked slot rows use `.arc-app-row` (`140ms var(--ease-arc-standard)`) to transition border and surface fills smoothly when a slot is booked.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays standard `140ms` row transitions; **Reduced** narrows `.arc-app-row` transitions to `120ms` opacity fades; **Off** applies state changes immediately.

## Accessibility and keyboard

- Constraint pill buttons expose `type="button"`, `aria-pressed` (`"true"` / `"false"`), and visible focus rings (`--arc-focus-ring`).
- Fit scores (`"{AdjustedScore}% fit"`), `"Best match"` badges, scheduling reasons, and team busy notes are always presented in plain text alongside color accents.
- The preference `Input`, constraint pills, and per-slot `"Book"` buttons follow natural keyboard tab order.
- A polite `BlockAnnouncer` live region (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces `"Meeting slot booked"` when a slot is confirmed.

## API reference

Public properties on `SmartScheduler`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `SmartScheduler.RecommendedSlot` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique slot identifier used to key badges/buttons and track the booked slot. |
| `DayLabel` | `string` | `—` | Formatted day label displayed at the start of the slot heading (for example, `"Wed, May 13"`). |
| `TimeRange` | `string` | `—` | Formatted meeting time span (for example, `"10:00 – 10:45 AM"`). |
| `Score` | `int` | `—` | Base fit score (`0–100`) adjusted dynamically by active constraint chips. |
| `Morning` | `bool` | `—` | Indicates whether the slot falls in the morning, earning a bonus when `"Prefer mornings"` is active. |
| `AvoidsLunch` | `bool` | `—` | Indicates whether the slot avoids midday lunch hours; penalized when `false` and `"Protect lunch"` is active. |
| `NoBackToBack` | `bool` | `—` | Indicates whether the slot leaves buffer time before and after adjacent meetings. |
| `Reason` | `string` | `—` | Human-readable explanation summarizing why the slot is a strong fit. |
| `BusyNote` | `string` | `—` | Nearby calendar context showing adjacent teammate holds. |

## Related

- [Availability picker](/arc/availability-picker): Grid-based attendee toggle and multi-day availability matrix.
- [Week calendar](/arc/week-calendar): Full weekly schedule surface for viewing calendar events in time columns.
- [Input](/arc/input) and [Button](/arc/button): Primitives used for preference entry and slot booking triggers.
- [Task breakdown](/arc/task-breakdown): Planning block for splitting a project epic into estimated, assigned subtasks.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Projects/SmartScheduler.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
