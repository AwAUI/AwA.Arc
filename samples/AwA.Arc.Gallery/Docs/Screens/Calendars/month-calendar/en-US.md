---
title: "Month calendar"
summary: "A calendar app around a month, with event chips and bars packed into lanes and N more, a docked day panel with busy time, free gaps to block and event details, dragging to reschedule or plan across days, and upcoming, invitation and teammate views."
---

<Demo name="Month calendar" />

## When to use

`MonthCalendar` is a full-page monthly planning screen built around a three-pane shell: a navigation sidebar, a single retained 60fps `DrawingSurface` month grid, and a docked day/event/editor panel. The grid packs all-day and multi-day spans into horizontal bars above timed event chips with `+N more` overflow, while the right panel breaks down busy vs. free time on a 24-hour strip, surfaces blockable focus gaps, and lets users inspect, RSVP, create, or edit events in place.

- **Full monthly scheduling workspace**: display multi-day launches, holidays, and timed meetings together with sidebar calendar toggles (`Only` solo filter and team calendars) and live search.
- **Interactive in-place rescheduling**: let users drag existing events across days (with a 5-second undo toast) or drag across empty cells to open the multi-day creation form prefilled with that range.
- **Invitation triage and focus blocking**: review pending invitations in a dedicated view with Going / Maybe / Decline actions, or turn open workday gaps into focus blocks in one click.

## When not to use

- **Hour-by-hour time blocking and vertical drag resizing**: use [Week calendar](/arc/week-calendar), which renders an hourly time grid with overlap column packing.
- **Picking a single date or range inside a form**: use [Calendar](/arc/calendar), [Date picker](/arc/date-picker), or [Date range picker](/arc/date-range-picker).
- **Dependency-linked project schedules**: use [Gantt timeline](/arc/gantt-timeline) when tasks require milestone bars and predecessor links.

## Usage

Install `AwAUI.Arc.Blocks.Screens` and register Arc theme tokens and support screen styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensSupportControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<MonthCalendar Title="Studio Calendar"
               Today="@(new DateOnly(2026, 11, 12))"
               Class="h-[760px]" />
```

### C#

```csharp
using System;
using AwA.Arc.Blocks;

var calendar = new MonthCalendar
{
    Title = "Copperline Schedule",
    Today = new DateOnly(2026, 11, 12),
    OnReady = cal =>
    {
        cal.GoToMonth(new DateOnly(2026, 11, 1));
        cal.SelectDate(new DateOnly(2026, 11, 12));
    },
};
```

### Anatomy and states

1. **Workspace sidebar**: Switches between `Calendar`, `Upcoming` (four-week agenda), `Invitations` (with live pending badge), `My Calendars` visibility checkboxes plus `Only` solo filtering, and `Teammates` calendars.
2. **Top header and live search**: Provides month navigation arrows, `Today`, active view breadcrumb, live title filter (`SearchQuery`), and a `?` keyboard shortcuts dialog trigger.
3. **Retained month `DrawingSurface`**: Renders five- or six-week grids with weekday headers, sorted multi-day spanning lanes, timed event chips, `+N more` overflow triggers, and pointer drag ghosts. Below the `500 px` dot-mode breakpoint, day cells switch to compact load indicators paired with the selected day's schedule list.
4. **Docked right panel**: Transitions cleanly across **Day Overview** (24-hour busy strip, all-day items, schedule rows, and one-click `QuickBlockFocusTime` gaps), **Event Detail** (time, location, copyable video link, interactive RSVP segmented control, attendees, calendar reassignment, and delete), and **Create / Edit Form**.
5. **Programmatic control**: Call `GoToMonth`, `JumpToToday`, `SelectDate`, `OpenEvent`, `OpenCreateForm`, `MoveEventByDays`, `RespondRsvp`, `QuickBlockFocusTime`, `SaveEvent`, `DeleteEvent`, and `UndoLastAction` directly on the component instance without triggering root `Build()` rebuilds.

### Design tokens

Tokens referenced by this screen and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Month navigation drives a horizontal spring slide (`_monthSlideX`) on the retained grid surface, while moved or newly blocked focus events play a highlight flash (`_flashProgress`) at 60fps with zero idle timers once settled.
- Responsive sidebars and right-panel drawers animate in and out according to `ArcThemeManager.MotionLevel` (or the local `MotionLevel` override): **Full** runs spring motion, **Reduced** replaces spatial slides with short crossfades, and **Off** snaps immediately.

## Accessibility and keyboard

- **Roles and live announcements**: Exposes `dialog` semantics for the shortcuts modal and compact drawers, and announces month changes, selected dates, opened events, RSVP updates, and filter switches through a polite `status` live region (`aria-live="polite"`, `aria-atomic="true"`).
- **ARIA attributes**: Interactive triggers and view buttons expose `aria-current`, `aria-pressed`, `aria-label`, `aria-labelledby`, and `aria-modal` where applicable.
- **Visual distinction**: Pending invitations render with dashed outlines, declined events render with strikethrough titles, and calendars pair OKLCH color swatches with explicit labels.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | Moves focused day by 1 day, or shifts the open event by ±1 day when held with `Alt`. |
| `ArrowUp` / `ArrowDown` | Moves focused day by 1 week, or shifts the open event by ±7 days when held with `Alt`. |
| `Enter` | Opens the focused day in the Day Overview panel. |
| `PageUp` / `PageDown` | Navigates to the previous or next month. |
| `T` | Jumps back to `Today` and selects it. |
| `N` | Opens the Create Event form for the currently selected day. |
| `Delete` / `Backspace` | Deletes the currently open event (with Undo toast). |
| `Escape` | Closes the shortcuts modal, dismisses compact drawers, or returns the right panel to Day Overview. |
| `?` | Toggles the keyboard shortcuts modal. |

## API reference

Public properties and callbacks on `MonthCalendar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Calendar"` | Primary workspace heading displayed in the calendar shell. |
| `Today` | `DateOnly?` | `null` | Optional initial date treated as today (defaults to `2026-11-12` when `null`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override for testing or local control. |
| `OnReady` | `Action<MonthCalendar>?` | `null` | Invoked once when mounted for programmatic control or test inspection. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the screen root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveView` | `string` | `not extracted` | Read-only active navigation view (`"calendar"`, `"upcoming"`, `"invites"`, or `"person:<id>"`). |
| `Events` | `IReadOnlyList<MonthCalendarEvent>` | `not extracted` | Read-only current list of calendar events. |
| `FocusedDate` | `DateOnly` | `not extracted` | Read-only keyboard-focused date inside the month grid. |
| `IsShortcutsOpen` | `bool` | `not extracted` | Read-only flag indicating whether the keyboard shortcuts dialog is open. |
| `PendingInvitationCount` | `int` | `not extracted` | Read-only count of events with `MonthCalendarRsvp.Pending`. |
| `SearchQuery` | `string` | `not extracted` | Read-only live search filter text. |
| `SelectedDate` | `DateOnly` | `not extracted` | Read-only selected date shown in the Day Overview panel. |
| `SelectedEventId` | `string?` | `not extracted` | Read-only ID of the event currently open in the Event Detail pane, or `null`. |
| `SoloCalendarId` | `string?` | `not extracted` | Read-only ID of the solo-filtered calendar source when active, or `null`. |
| `ToastMessage` | `string?` | `not extracted` | Read-only active Undo toast message, or `null`. |
| `VisibleMonth` | `DateOnly` | `not extracted` | Read-only first day of the month currently rendered in the grid. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` | Disables motion and applies all visual updates immediately. |

### `MonthCalendarAttendee` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PersonId` | `string` | `—` | Identifier referencing a `MonthCalendarPerson` in the workspace directory. |
| `Status` | `MonthCalendarRsvp` | `MonthCalendarRsvp.Yes` | Current RSVP response for the attendee. |

### `MonthCalendarEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier for the event. |
| `Title` | `string` | `—` | Event title rendered on the grid chip/bar and detail pane. |
| `CalendarId` | `string` | `—` | Identifier of the owning `MonthCalendarSource`. |
| `StartDate` | `DateOnly` | `—` | First calendar day on which the event occurs. |
| `EndDate` | `DateOnly?` | `null` | Optional inclusive end date for multi-day spanning bars. |
| `StartMinute` | `int?` | `null` | Minutes from midnight when timed; `null` marks an all-day event. |
| `EndMinute` | `int?` | `null` | Optional end minute from midnight (defaults to 60 minutes after `StartMinute`). |
| `Location` | `string?` | `null` | Optional room or physical location string. |
| `OrganizerId` | `string?` | `null` | Optional `MonthCalendarPerson` ID for the event organizer. |
| `Rsvp` | `MonthCalendarRsvp` | `MonthCalendarRsvp.None` | Signed-in user's RSVP status for this event. |
| `Attendees` | `IReadOnlyList<MonthCalendarAttendee>?` | `null` | Optional list of invited attendees and their replies. |
| `Video` | `MonthCalendarVideo?` | `null` | Optional video conferencing provider and join URL. |
| `Notes` | `string?` | `null` | Optional event notes displayed in the detail pane. |
| `EffectiveEndDate` | `DateOnly` | `—` | Computed inclusive end date (`EndDate` when later than `StartDate`, else `StartDate`). |
| `IsTimed` | `bool` | `—` | Computed flag indicating whether `StartMinute` has a value. |
| `IsMultiDay` | `bool` | `—` | Computed flag indicating whether the event spans multiple days. |
| `EffectiveEndMinute` | `int` | `—` | Computed end minute clamped to `1439`. |
| `DurationMinutes` | `int` | `—` | Computed timed duration in minutes (`0` for all-day events). |

### `MonthCalendarRsvp` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | No RSVP tracking applies (standard self-owned event). |
| `Yes` | `1` | Accepted / attending (`Going`). |
| `Maybe` | `2` | Tentative response (`Maybe`). |
| `No` | `3` | Declined; event title renders struck through and no longer counts as busy time. |
| `Pending` | `4` | Awaiting user reply; highlighted in the Invitations queue with an outlined chip. |

### `MonthCalendarVideo` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Provider` | `string` | `—` | Conferencing provider display name (for example `"Video room"`). |
| `Url` | `string` | `—` | Meeting join URL surfaced with a one-click copy action. |

## Related

- [Week calendar](/arc/week-calendar): Hourly week planner with drag-to-create, move, resize, and undo.
- [Calendar](/arc/calendar): Compact month grid primitive for single or range date selection.
- [Date picker](/arc/date-picker): Form input popover for choosing a single date.
- [Gantt timeline](/arc/gantt-timeline): Multi-phase project timeline with task dependencies.

## Source

- `src/AwA.Arc.Blocks.Screens.Support/Screens/Calendars/MonthCalendar.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
