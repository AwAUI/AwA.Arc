---
title: "Availability picker"
summary: "Find a meeting time across several people's calendars, see who is free at each time, and book the one that works."
---

<Demo name="Availability picker" />

## When to use

`AvailabilityPicker` helps an organizer choose a shared meeting time across multiple attendees' schedules. An attendee pill bar lets you include or exclude specific teammates, a three-day grid highlights slots where everyone is free alongside partial-conflict counts, and a summary footer explains exact conflicts before booking the selected slot in place.

- **Cross-team design reviews or interview loops**: Compare open windows across engineering, design, and product attendees without switching out to a full calendar app.
- **Interactive booking with live conflict visibility**: Toggle optional participants off to immediately see new conflict-free slots open up, while still allowing a partial-conflict slot to be booked when one attendee can move an existing hold.
- **In-place confirmation flows**: Confirm a slot directly from the footer bar and keep a clear booked badge in the header until a different attendee set or time is chosen.

## When not to use

- **Choosing a single calendar date**: Use [Calendar](/arc/calendar) or [Date picker](/arc/date-picker) when you only need a date rather than multi-person time slots.
- **Entering an arbitrary clock time**: Use [Time picker](/arc/time-picker) when users type or scrub any free-form time instead of picking from proposed slots.
- **Ranking slots from plain-language preferences**: Use [Smart scheduler](/arc/smart-scheduler) when users describe constraints such as morning preference or lunch protection and want scored recommendations.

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

<AvailabilityPicker MeetingTitle="Design Review · v2.4 Polish"
                    Class="max-w-3xl" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var picker = new AvailabilityPicker
{
    MeetingTitle = "Q3 Architecture Sync",
    Class = "max-w-3xl",
};
```

## Anatomy and states

### Header, attendee filter bar, availability grid, and booking footer

1. **Header bar**: Rendered via `BlockParts.HeaderBar` with `ArcIcons.CalendarDays`, displaying `MeetingTitle`, a dynamic subtitle reporting the selected attendee count (`"{count} attendee(s) selected · Pick a shared open slot"`), and a trailing `Badge` showing `"30 min · Zoom"` before confirmation or `"Booked: {day} {time}"` (`BadgeVariant.Success`, `ShowDot = true`) once booked.
2. **Attendee pill bar**: Lists `BlockParts.PillButton` toggles for each teammate (`Maya Lin`, `Devon Brooks`, `Priya Nair`, `Alex Rivera`). Toggling an attendee recalculates every slot's availability immediately and clears any prior booking confirmation; the last remaining attendee cannot be deselected so at least one participant stays active.
3. **Three-day slot grid (`grid-cols-1 sm:grid-cols-3`)**: Organizes `Tue 12`, `Wed 13`, and `Thu 14` across four time slots (`09:30`, `11:00`, `14:00`, `16:00`), defaulting to `Wed 13|11:00`.
   - **All attendees free**: Tinted with `border-success/35 bg-success-subtle/25` and `text-success` count (`"{free}/{total} free"`).
   - **Selected slot**: Highlighted with `border-accent bg-accent-subtle text-accent font-semibold`.
   - **Partial conflict**: Styled on a neutral muted surface (`border-border bg-surface-muted/40`) so conflicting times remain inspectable and bookable.
4. **Booking footer**: Displays `"Selected: {day} {time} (30m)"`, lists who is free and who has a conflict (or `"Everyone available"`), and provides the primary `"Book slot"` `Button` (`ArcIcons.CalendarCheck`), which transitions to `"Booked"` upon confirmation.

### Composition and shell properties

`AvailabilityPicker` is wrapped in `BlockParts.Shell` (`data-slot="arc-block-availability-picker"`): `Class` merges Tailwind/Arc utility classes onto the root container, and `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-success-subtle`, `--arc-surface`, `--arc-surface-muted`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- Slot rows apply `.arc-app-row` (`140ms var(--ease-arc-standard)`) for smooth background and border color transitions on hover and selection.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays standard `140ms` row transitions; **Reduced** narrows `.arc-app-row` transitions to `120ms` opacity fades; **Off** snaps state changes immediately.

## Accessibility and keyboard

- Attendee pills expose `type="button"` and `aria-pressed` (`"true"` / `"false"`), and display clear `focus-visible` rings via `--arc-focus-ring`.
- Every time slot button uses `type="button"` and pairs monospace `tabular-nums` timestamps with explicit `"{free}/{total} free"` text so availability never relies on color alone.
- The footer spells out both free and conflicting attendee names in text before confirmation.
- A polite `BlockAnnouncer` live region (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces `"Booked meeting for {day} {time}"` when a slot is booked.

## API reference

Public properties on `AvailabilityPicker`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `MeetingTitle` | `string` | `"Design Review · v2.4 Polish"` | Heading text displayed in the block header bar. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Smart scheduler](/arc/smart-scheduler): Natural-language constraint input that ranks conflict-free meeting windows with match scores.
- [Week calendar](/arc/week-calendar): Full seven-day interactive schedule view for inspecting calendar blocks directly.
- [Calendar](/arc/calendar) and [Date picker](/arc/date-picker): Single-date selection primitives for forms and scheduling filters.
- [Release readiness](/arc/release-readiness): Pre-ship checklist gate with automated/manual checks and one-click confirmation.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Projects/AvailabilityPicker.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
