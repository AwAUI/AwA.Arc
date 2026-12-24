---
title: "Week calendar"
summary: "A week planner where you drag to add, move and resize events and undo the last change, with a month and calendar toggles beside the grid, an all-day row, and three-day or agenda views when narrow."
---

<Demo name="Week calendar" />

## When to use

`WeekCalendar` is a full-page hourly scheduling screen combining a toolbar stepper, a mini-month and layered calendar sidebar, a collapsible multi-day all-day strip, and a single retained 60fps `DrawingSurface` time grid. Overlapping events pack into side-by-side columns automatically, teammate read-only layers render as hatched busy blocks, and users can drag directly on the canvas to create, move across days, or resize events down to 15-minute increments with single-step Undo.

- **Hourly scheduling and time-blocking apps**: inspect meetings, focus blocks, and multi-day trips on one vertical clock with a live `now` indicator and time zone label (`TimeZoneLabel`).
- **Team and resource availability overlays**: toggle personal or company calendars alongside read-only teammate calendars (`ReadOnly = true`) rendered with hatched busy patterns so schedules can be compared without clutter.
- **Direct canvas manipulation with instant persistence callbacks**: capture created, updated, and deleted events via `OnEventCreate`, `OnEventUpdate`, and `OnEventDelete` while keeping root `BuildCount` at 1.

## When not to use

- **Full-month planning and multi-week trip lanes**: use [Month calendar](/arc/month-calendar), which organizes an entire month with a docked 24-hour day summary panel.
- **Picking a single date in a form**: use [Calendar](/arc/calendar) or [Date picker](/arc/date-picker).
- **A flat chronological feed without hourly grid lines**: use [Timeline](/arc/timeline) when most hours of the day are empty.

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

<WeekCalendar Title="Team Week"
              DefaultView="week"
              StartHour="8"
              EndHour="20"
              TimeZoneLabel="PST"
              DefaultDate="@(new DateOnly(2026, 11, 12))" />
```

### C#

```csharp
using System;
using AwA.Arc.Blocks;

var planner = new WeekCalendar
{
    Title = "Engineering Schedule",
    DefaultView = "workweek",
    StartHour = 8,
    EndHour = 19,
    TimeZoneLabel = "UTC",
    Calendars =
    [
        new WeekCalendarSource("eng", "Engineering", "sky", "eng@acme.dev"),
        new WeekCalendarSource("team", "Alex Rivera", "teal", "alex@acme.dev", ReadOnly: true),
    ],
    InitialEvents =
    [
        new WeekCalendarEvent("e1", "Architecture review", "eng", new DateOnly(2026, 11, 12), 600, 660,
            Location: "Room 4B", Rsvp: "yes"),
    ],
    OnEventUpdate = ev => Console.WriteLine($"Updated {ev.Title} ({ev.Date})"),
};
```

### Anatomy and states

1. **Top toolbar**: Houses `Today`, Previous/Next navigation buttons, the formatted date range title and week number, a 5-mode `SegmentedControl` (`Week`, `Work week`, `3 days`, `Day`, `Agenda`), a compact `Calendars` popover trigger below `900 px`, and `+ New event`.
2. **Sidebar and compact popover**: Shows an interactive mini-month navigator (`ShiftMiniMonth` / `JumpToDate`), grouped `My Calendars` toggles, and `Teammates` overlay toggles.
3. **All-day strip and hourly `DrawingSurface`**: Renders sticky day headers, a collapsible multi-day all-day lane strip (collapsing above two lanes unless expanded via `ToggleAllDayExpanded`), hourly rules from `StartHour` to `EndHour`, the current-time `now` marker (`NowMinutes`), and overlapping column-packed timed cards.
4. **Direct drag interactions**: Dragging empty grid slots creates an event snapped to 15-minute boundaries; dragging an event card reschedules its day and time; dragging the bottom `10 px` resize handle adjusts duration; clicking opens the floating Event Inspector popover with inline title editing, calendar switching, RSVP controls (`yes` / `maybe` / `no`), conference link copy, and delete.
5. **Agenda view and Undo toast**: Switching to `agenda` renders chronological day cards on the same surface; edits, moves, resizes, and deletes push a snapshot onto the Undo toast (`UndoLastChange` or `Ctrl+Z`).

### Design tokens

Tokens referenced by this screen and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Navigating across weeks or jumping to a date animates a horizontal critically damped spring slide (`_paneSlideX`) on the surface, while hover fills and slot highlights fade smoothly via `_hoverSlotAlpha` and `_eventHoverAlpha` with zero idle timers once settled.
- `ArcThemeManager.MotionLevel` (or the local `MotionLevel` override) scales all motion: **Full** plays the spring range slides and hover fades, **Reduced** suppresses spatial slides in favor of immediate swaps/fades, and **Off** snaps every transition immediately.

## Accessibility and keyboard

- **Roles and live announcements**: The grid surface carries `Role.Region` with an accessible label, calendar toggles expose `checkbox` semantics with `aria-checked`, the floating inspector uses `dialog`, and navigation, view switches, toggles, and event edits announce updates via a `status` live region (`aria-live="polite"`, `aria-atomic="true"`).
- **Non-color cues**: Calendar swatches are paired with explicit names, pending invitations draw with dashed borders, declined events render with strikethrough titles, and read-only teammate overlays use diagonal hatching.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | Steps backward or forward by one visible span (1, 3, or 7 days). |
| `T` | Jumps to `TodayDate` and centers the active week. |
| `N` | Creates a quick event at the next free slot and opens the inspector. |
| `W` / `D` | Switches directly to `Week` or `Day` view. |
| `Delete` / `Backspace` | Deletes the currently selected event (with Undo toast). |
| `Ctrl+Z` / `Cmd+Z` | Undoes the last create, move, resize, or delete action. |
| `Escape` | Cancels an active pointer drag, closes the compact calendars popover or event inspector, or clears event selection. |

## API reference

Public properties and callbacks on `WeekCalendar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Week calendar"` | Accessible label and screen title applied to the grid region. |
| `DefaultView` | `string` | `"week"` | Initial view mode (`"week"`, `"workweek"`, `"3day"`, `"day"`, or `"agenda"`). |
| `DefaultDate` | `DateOnly?` | `null` | Initial anchor date shown when mounted (defaults to `TodayDate`). |
| `TodayDate` | `DateOnly?` | `null` | Optional override for today's date (defaults to `2026-11-12`). |
| `NowMinutes` | `int` | `735` | Minutes from midnight for the current-time indicator line (`735` = 12:15 PM). |
| `StartHour` | `int` | `8` | First visible hour in the vertical time grid (clamped to `0..22`). |
| `EndHour` | `int` | `21` | Last visible hour in the vertical time grid (clamped to `StartHour + 2..24`). |
| `TimeZoneLabel` | `string` | `"PST"` | Short time-zone label rendered in the gutter header corner. |
| `Calendars` | `IReadOnlyList<WeekCalendarSource>?` | `null` | Optional list of calendar and teammate sources; loads default datasets when `null`. |
| `InitialEvents` | `IReadOnlyList<WeekCalendarEvent>?` | `null` | Optional initial event list; loads default sample events when `null`. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion intensity override for testing or local control. |
| `OnReady` | `Action<WeekCalendar>?` | `null` | Invoked once when mounted for programmatic control or test inspection. |
| `OnViewChange` | `Action<string>?` | `null` | Invoked whenever the active view mode changes. |
| `OnEventCreate` | `Action<WeekCalendarEvent>?` | `null` | Invoked when a new event is created via drag or `+ New event`. |
| `OnEventUpdate` | `Action<WeekCalendarEvent>?` | `null` | Invoked when an event is moved, resized, renamed, RSVP'd, or reassigned. |
| `OnEventDelete` | `Action<WeekCalendarEvent>?` | `null` | Invoked when an event is deleted. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveDragLabel` | `string?` | `not extracted` | Read-only live time/date label of the active drag preview, or `null`. |
| `ActiveView` | `string` | `not extracted` | Read-only active view mode (`"week"`, `"workweek"`, `"3day"`, `"day"`, or `"agenda"`). |
| `AnchorDate` | `DateOnly` | `not extracted` | Read-only anchor date determining the visible range. |
| `Events` | `IReadOnlyList<WeekCalendarEvent>` | `not extracted` | Read-only current list of events in the planner. |
| `HasUndoToast` | `bool` | `not extracted` | Read-only flag indicating whether an Undo toast is currently visible. |
| `HiddenCalendarIds` | `IReadOnlyCollection<string>` | `not extracted` | Read-only collection of currently hidden calendar source IDs. |
| `IsDragActive` | `bool` | `not extracted` | Read-only flag indicating whether a drag-create, move, or resize is in progress. |
| `IsInspectorOpen` | `bool` | `not extracted` | Read-only flag indicating whether the floating Event Inspector popover is open. |
| `MiniMonth` | `DateOnly` | `not extracted` | Read-only first day of the month shown in the sidebar mini-month navigator. |
| `SelectedEventId` | `string?` | `not extracted` | Read-only ID of the currently selected event, or `null`. |
| `VisibleDays` | `IReadOnlyList<DateOnly>` | `not extracted` | Read-only ordered list of dates currently visible in the grid. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` | Disables motion and applies all visual updates immediately. |

### `WeekCalendarAttendee` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Attendee display name shown in the event inspector. |
| `Email` | `string` | `—` | Attendee email address. |
| `Status` | `string` | `"yes"` | RSVP status string (`"yes"`, `"maybe"`, `"no"`, or `"pending"`). |
| `IsOrganizer` | `bool` | `false` | Whether this attendee is the event organizer. |

### `WeekCalendarConference` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Provider` | `string` | `—` | Video conferencing provider name. |
| `Url` | `string` | `—` | Meeting URL surfaced with a copy button inside the inspector. |

### `WeekCalendarEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier for the event. |
| `Title` | `string` | `—` | Event title drawn on the block and editable in the inspector. |
| `CalendarId` | `string` | `—` | Identifier of the owning `WeekCalendarSource`. |
| `Date` | `DateOnly` | `—` | Starting calendar date of the event. |
| `StartMinute` | `int` | `—` | Start time in minutes from midnight. |
| `EndMinute` | `int` | `—` | End time in minutes from midnight. |
| `IsAllDay` | `bool` | `false` | Places the event in the sticky all-day strip when `true`. |
| `SpanDays` | `int` | `1` | Number of consecutive days spanned by an all-day bar. |
| `Location` | `string?` | `null` | Optional room or location subtitle. |
| `Description` | `string?` | `null` | Optional event description shown in the inspector. |
| `Rsvp` | `string?` | `null` | Signed-in user's RSVP state (`"yes"`, `"maybe"`, `"no"`, or `"pending"`). |
| `Conference` | `WeekCalendarConference?` | `null` | Optional attached video conference link. |
| `Attendees` | `IReadOnlyList<WeekCalendarAttendee>?` | `null` | Optional list of attendees and organizer info. |

### `WeekCalendarSource` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier referenced by `WeekCalendarEvent.CalendarId`. |
| `Name` | `string` | `—` | Display label shown in the sidebar and event inspector. |
| `ColorTone` | `string` | `—` | Semantic color tone (`"sky"`, `"violet"`, `"teal"`, `"rose"`, `"green"`, `"amber"`, `"orchid"`). |
| `Account` | `string` | `—` | Account or group header used to organize sources in the sidebar. |
| `DefaultHidden` | `bool` | `false` | Whether the calendar starts unchecked on mount. |
| `ReadOnly` | `bool` | `false` | Marks teammate overlays as read-only and renders their events with hatched busy fills. |

## Related

- [Month calendar](/arc/month-calendar): Monthly planning workspace with multi-day bars and a docked day overview panel.
- [Calendar](/arc/calendar): Compact month grid primitive for single or range date selection.
- [Date picker](/arc/date-picker): Form input popover for picking a single date.
- [Timeline](/arc/timeline): Vertical chronological activity stream without hourly time slots.

## Source

- `src/AwA.Arc.Blocks.Screens.Support/Screens/Calendars/WeekCalendar.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
