---
title: "Month calendar"
summary: "A calendar app around a month, with event chips and bars packed into lanes and N more, a docked day panel with busy time, free gaps to block and event details, dragging to reschedule or plan across days, and upcoming, invitation and teammate views."
---

<Demo name="Month calendar" />

## When to use

`MonthCalendar` — A calendar app around a month, with event chips and bars packed into lanes and N more, a docked day panel with busy time, free gaps to block and event details, dragging to reschedule or plan across days, and upcoming, invitation and teammate views.

- Use when you need a calendar app around a month, with event chips and bars packed into lanes and N more, a docked day panel with busy time, free gaps to block and event details, dragging to reschedule or plan across days, and upcoming, invitation and teammate views.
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

`MonthCalendar` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Full-page monthly calendar screen (1:1 port of official `uiarc.dev/components/screens/month-calendar`): Features a lightweight isolated-leaf app shell (sidebar with Calendar/Upcoming/Invitations navigation, My Calendars toggle + `Only` solo filter, Teammates calendars, live search, keyboard shortcuts modal, Undo toast, and docked right Day/Event/Create-Edit panel stack with 24h busy-time strip, free-gap Quick-Block, video link copy button, and interactive RSVP controls) paired with a SINGLE retained 60fps DrawingSurface month grid supporting multi-day spanning event lanes, `+N more` overflow, real pointer drag-to-reschedule and drag-to-create range, keyboard navigation, and zero per-frame VDOM rebuilds.
- **Semantic roles**: `dialog`, `status`.
- **ARIA attributes**: `aria-atomic`, `aria-current`, `aria-label`, `aria-labelledby`, `aria-live`, `aria-modal`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Backspace` | Deletes the preceding character, token, or chip. |
| `Delete` | Removes the selected item or deletes the following character. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |

## Responsive and performance notes

- **Responsive**: Full-page monthly calendar screen (1:1 port of official `uiarc.dev/components/screens/month-calendar`): Features a lightweight isolated-leaf app shell (sidebar with Calendar/Upcoming/Invitations navigation, My Calendars toggle + `Only` solo filter, Teammates calendars, live search, keyboard shortcuts modal, Undo toast, and docked right Day/Event/Create-Edit panel stack with 24h busy-time strip, free-gap Quick-Block, video link copy button, and interactive RSVP controls) paired with a SINGLE retained 60fps DrawingSurface month grid supporting multi-day spanning event lanes, `+N more` overflow, real pointer drag-to-reschedule and drag-to-create range, keyboard navigation, and zero per-frame VDOM rebuilds.
- **Performance**: Full-page monthly calendar screen (1:1 port of official `uiarc.dev/components/screens/month-calendar`): Features a lightweight isolated-leaf app shell (sidebar with Calendar/Upcoming/Invitations navigation, My Calendars toggle + `Only` solo filter, Teammates calendars, live search, keyboard shortcuts modal, Undo toast, and docked right Day/Event/Create-Edit panel stack with 24h busy-time strip, free-gap Quick-Block, video link copy button, and interactive RSVP controls) paired with a SINGLE retained 60fps DrawingSurface month grid supporting multi-day spanning event lanes, `+N more` overflow, real pointer drag-to-reschedule and drag-to-create range, keyboard navigation, and zero per-frame VDOM rebuilds.

## API reference

Public properties and callbacks on `MonthCalendar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override for testing or local control. |
| `Title` | `string` | `"Calendar"` | Optional heading override. |
| `Today` | `DateOnly?` | `null` | Optional initial today date override. |
| `OnReady` | `Action<MonthCalendar>?` | `null` | Invoked once when mounted for programmatic control or test inspection. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the screen root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveView` | `string` | `not extracted` | Read-only active view state exposed by the component. |
| `Events` | `IReadOnlyList<MonthCalendarEvent>` | `not extracted` | Read-only events state exposed by the component. |
| `FocusedDate` | `DateOnly` | `not extracted` | Read-only focused date state exposed by the component. |
| `IsShortcutsOpen` | `bool` | `not extracted` | Read-only is shortcuts open state exposed by the component. |
| `PendingInvitationCount` | `int` | `not extracted` | Read-only pending invitation count state exposed by the component. |
| `SearchQuery` | `string` | `not extracted` | Read-only search query state exposed by the component. |
| `SelectedDate` | `DateOnly` | `not extracted` | Read-only selected date state exposed by the component. |
| `SelectedEventId` | `string?` | `not extracted` | Read-only selected event id state exposed by the component. |
| `SoloCalendarId` | `string?` | `not extracted` | Read-only solo calendar id state exposed by the component. |
| `ToastMessage` | `string?` | `not extracted` | Read-only toast message state exposed by the component. |
| `VisibleMonth` | `DateOnly` | `not extracted` | Read-only visible month state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `MonthCalendarAttendee` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PersonId` | `string` | `—` | Text data supplied by the consuming application. |
| `Status` | `MonthCalendarRsvp` | `—` | Structured data supplied by the consuming application. |

### `MonthCalendarEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Optional heading override. |
| `CalendarId` | `string` | `—` | Text data supplied by the consuming application. |
| `StartDate` | `DateOnly` | `—` | Structured data supplied by the consuming application. |
| `EndDate` | `DateOnly?` | `—` | Structured data supplied by the consuming application. |
| `StartMinute` | `int?` | `—` | Structured data supplied by the consuming application. |
| `EndMinute` | `int?` | `—` | Structured data supplied by the consuming application. |
| `Location` | `string?` | `—` | Text data supplied by the consuming application. |
| `OrganizerId` | `string?` | `—` | Text data supplied by the consuming application. |
| `Rsvp` | `MonthCalendarRsvp` | `—` | Structured data supplied by the consuming application. |
| `Attendees` | `IReadOnlyList<MonthCalendarAttendee>?` | `—` | Collection data supplied by the consuming application. |
| `Video` | `MonthCalendarVideo?` | `—` | Structured data supplied by the consuming application. |
| `Notes` | `string?` | `—` | Text data supplied by the consuming application. |
| `EffectiveEndDate` | `DateOnly` | `—` | Structured data supplied by the consuming application. |
| `IsTimed` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsMultiDay` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `EffectiveEndMinute` | `int` | `—` | Numeric value supplied by the consuming application. |
| `DurationMinutes` | `int` | `—` | Numeric value supplied by the consuming application. |

### `MonthCalendarRsvp` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` |  |
| `Yes` | `1` |  |
| `Maybe` | `2` |  |
| `No` | `3` |  |
| `Pending` | `4` |  |

### `MonthCalendarVideo` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Provider` | `string` | `—` | Text data supplied by the consuming application. |
| `Url` | `string` | `—` | Text data supplied by the consuming application. |

## Related

- [Week calendar](/arc/week-calendar): A week planner where you drag to add, move and resize events and undo the last change, with a month and calendar toggles beside the grid, an all-day row, and three-day or agenda views when narrow.

## Source

- `src/AwA.Arc.Blocks.Screens.Support/Screens/Calendars/MonthCalendar.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
