---
title: "Week calendar"
summary: "A week planner where you drag to add, move and resize events and undo the last change, with a month and calendar toggles beside the grid, an all-day row, and three-day or agenda views when narrow."
---

<Demo name="Week calendar" />

## When to use

`WeekCalendar` — A week planner where you drag to add, move and resize events and undo the last change, with a month and calendar toggles beside the grid, an all-day row, and three-day or agenda views when narrow.

- Use when you need a week planner where you drag to add, move and resize events and undo the last change, with a month and calendar toggles beside the grid, an all-day row, and three-day or agenda views when narrow.
- **Complete workspace templates**: assemble full-page CRM, calendar, inbox, commerce, or project views wired to Arc tokens.
- **Interactive product prototypes**: demonstrate realistic multi-panel workflows with keyboard navigation and live state.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Blocks.Screens` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensSupportControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`WeekCalendar` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `checkbox`, `dialog`, `status`.
- **ARIA attributes**: `aria-atomic`, `aria-checked`, `aria-keyshortcuts`, `aria-label`, `aria-live`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `Backspace` | Deletes the preceding character, token, or chip. |
| `Delete` | Removes the selected item or deletes the following character. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Responsive**: A week planner where you drag to add, move and resize events and undo the last change, with a month and calendar toggles beside the grid, an all-day row, and three-day or agenda views when narrow.
- **Responsive**: Full-page Week Calendar screen (1:1 port of official `uiarc.dev/components/screens/week-calendar`): Features a responsive top toolbar (Today / Prev / Next stepper, live date range title, 5 view modes `Week` / `Work week` / `3 days` / `Day` / `Agenda`, `+ New event`), responsive left sidebar with interactive mini-month navigator, grouped My Calendars toggles, and Teammates read-only overlay toggles (hatched busy blocks), plus a single retained 60fps DrawingSurface rendering the sticky day header, collapsible multi-day all-day strip, hourly grid with current-time `now` indicator, automatic overlap column packing, direct pointer drag-to-create / drag-to-move / drag-to-resize with zero VDOM rebuilds, floating Event Popover with inline RSVP & conference copy, Agenda view, and Undo toast.
- **Performance**: Full-page Week Calendar screen (1:1 port of official `uiarc.dev/components/screens/week-calendar`): Features a responsive top toolbar (Today / Prev / Next stepper, live date range title, 5 view modes `Week` / `Work week` / `3 days` / `Day` / `Agenda`, `+ New event`), responsive left sidebar with interactive mini-month navigator, grouped My Calendars toggles, and Teammates read-only overlay toggles (hatched busy blocks), plus a single retained 60fps DrawingSurface rendering the sticky day header, collapsible multi-day all-day strip, hourly grid with current-time `now` indicator, automatic overlap column packing, direct pointer drag-to-create / drag-to-move / drag-to-resize with zero VDOM rebuilds, floating Event Popover with inline RSVP & conference copy, Agenda view, and Undo toast.

## API reference

Public properties and callbacks on `WeekCalendar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultDate` | `DateOnly?` | `null` | Controls the default date setting. |
| `DefaultView` | `string` | `"week"` | Text value controlling the component's default view content. |
| `EndHour` | `int` | `21` | Controls the end hour setting. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides or selects the Arc motion intensity used by this component. |
| `NowMinutes` | `int` | `735` | Controls the now minutes setting. |
| `StartHour` | `int` | `8` | Controls the start hour setting. |
| `TimeZoneLabel` | `string` | `"PST"` | Text used for the time zone label. |
| `Title` | `string` | `"Week calendar"` | Primary title displayed by the component. |
| `TodayDate` | `DateOnly?` | `null` | Controls the today date setting. |
| `Calendars` | `IReadOnlyList<WeekCalendarSource>?` | `null` | Collection or structured calendars data consumed by the component. |
| `InitialEvents` | `IReadOnlyList<WeekCalendarEvent>?` | `null` | Collection or structured initial events data consumed by the component. |
| `OnEventCreate` | `Action<WeekCalendarEvent>?` | `null` | Invoked when the event create event occurs; inspect the delegate signature for its event payload. |
| `OnEventDelete` | `Action<WeekCalendarEvent>?` | `null` | Invoked when the event delete event occurs; inspect the delegate signature for its event payload. |
| `OnEventUpdate` | `Action<WeekCalendarEvent>?` | `null` | Invoked when the event update event occurs; inspect the delegate signature for its event payload. |
| `OnReady` | `Action<WeekCalendar>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnViewChange` | `Action<string>?` | `null` | Invoked after view changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveDragLabel` | `string?` | `not extracted` | Read-only active drag label state exposed by the component. |
| `ActiveView` | `string` | `not extracted` | Read-only active view state exposed by the component. |
| `AnchorDate` | `DateOnly` | `not extracted` | Read-only anchor date state exposed by the component. |
| `Events` | `IReadOnlyList<WeekCalendarEvent>` | `not extracted` | Read-only events state exposed by the component. |
| `HasUndoToast` | `bool` | `not extracted` | Read-only has undo toast state exposed by the component. |
| `HiddenCalendarIds` | `IReadOnlyCollection<string>` | `not extracted` | Read-only hidden calendar ids state exposed by the component. |
| `IsDragActive` | `bool` | `not extracted` | Read-only is drag active state exposed by the component. |
| `IsInspectorOpen` | `bool` | `not extracted` | Read-only is inspector open state exposed by the component. |
| `MiniMonth` | `DateOnly` | `not extracted` | Read-only mini month state exposed by the component. |
| `SelectedEventId` | `string?` | `not extracted` | Read-only selected event id state exposed by the component. |
| `VisibleDays` | `IReadOnlyList<DateOnly>` | `not extracted` | Read-only visible days state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `WeekCalendarAttendee` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Email` | `string` | `—` | Text data supplied by the consuming application. |
| `Status` | `string` | `—` | Text data supplied by the consuming application. |
| `IsOrganizer` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `WeekCalendarConference` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Provider` | `string` | `—` | Text data supplied by the consuming application. |
| `Url` | `string` | `—` | Text data supplied by the consuming application. |

### `WeekCalendarEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `CalendarId` | `string` | `—` | Text data supplied by the consuming application. |
| `Date` | `DateOnly` | `—` | Structured data supplied by the consuming application. |
| `StartMinute` | `int` | `—` | Numeric value supplied by the consuming application. |
| `EndMinute` | `int` | `—` | Numeric value supplied by the consuming application. |
| `IsAllDay` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `SpanDays` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Location` | `string?` | `—` | Text data supplied by the consuming application. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `Rsvp` | `string?` | `—` | Text data supplied by the consuming application. |
| `Conference` | `WeekCalendarConference?` | `—` | Structured data supplied by the consuming application. |
| `Attendees` | `IReadOnlyList<WeekCalendarAttendee>?` | `—` | Collection data supplied by the consuming application. |

### `WeekCalendarSource` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `ColorTone` | `string` | `—` | Text data supplied by the consuming application. |
| `Account` | `string` | `—` | Text data supplied by the consuming application. |
| `DefaultHidden` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `ReadOnly` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Month calendar](/arc/month-calendar): A calendar app around a month, with event chips and bars packed into lanes and N more, a docked day panel with busy time, free gaps to block and event details, dragging to reschedule or plan across days, and upcoming, invitation and teammate views.

## Source

- `src/AwA.Arc.Blocks.Screens.Support/Screens/Calendars/WeekCalendar.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
