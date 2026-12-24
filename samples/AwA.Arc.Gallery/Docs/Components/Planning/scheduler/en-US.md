---
title: "Scheduler"
summary: "Six-view calendar scheduler (Day, WorkWeek, Week, Month, Agenda, ResourceTimeline) with RFC 5545 RRULE recurrence expansion, single-vs-series editing, overlap clustering, and real-time conflict detection."
---

<Demo name="Six-view resource scheduler" />

## When to use

`Scheduler` renders appointments, shifts, and resource bookings across six switchable views (`Day`, `WorkWeek`, `Week`, `Month`, `Agenda`, and `ResourceTimeline`) on a retained `DrawingSurface`. Events support RFC 5545 `RRULE` recurrence (`SchedulerRecurrenceRule.ParseRRule` / `ToRRuleString`), drag move and edge resize (across time-grid, month cells, and cross-resource lanes), overlap cluster packing so concurrent meetings share columns cleanly, real-time capacity conflict detection, and an inline Single-vs-Series prompt when dragging recurring occurrences.

- **Meeting room & shared asset booking**: pair `Resources` (`Capacity`) with `SchedulerView.ResourceTimeline` so operators can drag bookings across rooms while conflict badges (`[data-slot="arc-scheduler-conflict-badge"]`) flag double-booked capacity immediately.
- **Recurring team calendars & shift rotations**: attach a `SchedulerRecurrenceRule` (`Daily`, `Weekly`, `Monthly`, `Yearly`, `Interval`, `Count`, `Until`, `ByDay`, `ByMonthDay`, `Exceptions`) and let users choose **Only this occurrence** vs. **Entire series** when editing.
- **Multi-scale personal & operational agendas**: let users switch between hourly `Day` / `WorkWeek` / `Week` time grids, 6-week `Month` overview with multi-day drag/resize, and chronological `Agenda` lists without losing selection or state.

## When not to use

- **Compact inline booking & AI slot finder block**: use [Smart scheduler](/arc/smart-scheduler) or [Availability picker](/arc/availability-picker) for self-service meeting slot selection rather than full calendar management.
- **Lightweight date picker or month/week strip**: use [Calendar](/arc/calendar), [Month calendar](/arc/month-calendar), or [Week calendar](/arc/week-calendar) when selecting dates rather than dragging multi-resource events.
- **WBS task dependencies & critical path planning**: use [Gantt chart](/arc/gantt-chart) for multi-month project deliverables, baselines, and CPM float analysis.

## Usage

Install `AwAUI.Arc.Planning` and register Arc theme tokens and planning controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Planning
```

```csharp
ArcTheme.Register();
AwA.Arc.Planning.ArcPlanningControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Planning

<Scheduler Events="@_events"
           Resources="@_resources"
           Date="@_anchorDate"
           View="SchedulerView.Week"
           StartHour="8"
           EndHour="20"
           Height="480"
           OnEventChange="@HandleEventChange"
           OnConflictsChange="@HandleConflictsChange" />

@code {
    readonly DateOnly _anchorDate = new(2026, 11, 2);
    static readonly DateTimeOffset BaseMon = new(2026, 11, 2, 10, 0, 0, TimeSpan.Zero);

    readonly SchedulerResource[] _resources =
    [
        new("atlas", "Atlas Room", Capacity: 1),
        new("orion", "Orion Room", Capacity: 2),
    ];

    readonly SchedulerEvent[] _events =
    [
        new("standup", "Weekly Review", BaseMon, BaseMon.AddHours(1), ResourceId: "atlas",
            Recurrence: new SchedulerRecurrenceRule(SchedulerRecurrenceFrequency.Weekly, Count: 4)),
        new("crit", "Design Crit", BaseMon.AddMinutes(30), BaseMon.AddMinutes(90), ResourceId: "atlas"),
    ];

    void HandleEventChange(SchedulerEventChangeEvent e) { }
    void HandleConflictsChange(IReadOnlyList<SchedulerConflict> conflicts) { }
}
```

### Programmatic C# usage

```csharp
using AwA.Arc.Planning;

var rule = SchedulerRecurrenceRule.ParseRRule("FREQ=WEEKLY;INTERVAL=1;BYDAY=MO,WE,FR;COUNT=12");

var scheduler = new Scheduler
{
    Events =
    [
        new SchedulerEvent(
            Id: "shift-1",
            Title: "On-call Handoff",
            Start: new DateTimeOffset(2026, 11, 2, 9, 0, 0, TimeSpan.Zero),
            End: new DateTimeOffset(2026, 11, 2, 10, 0, 0, TimeSpan.Zero),
            ResourceId: "ops",
            Recurrence: rule),
    ],
    Resources = [new("ops", "Operations Desk", Capacity: 1)],
    View = SchedulerView.ResourceTimeline,
    Date = new DateOnly(2026, 11, 2),
    WeekStart = DayOfWeek.Monday,
    Height = 560.0,
    OnEventSelect = occ => Console.WriteLine(occ?.SourceEvent.Title),
};
```

## Anatomy and states

`Scheduler` pairs a navigation/view toolbar (`SchedulerToolbarLeaf`) and an on-demand recurring edit scope banner (`ScopePromptLeaf`) with a retained `DrawingSurface` (`[data-slot="arc-scheduler-surface"]`):

1. **Toolbar**: provides **Today**, Previous/Next chevron navigation, active month/year header, a danger conflict count `Badge` (`[data-slot="arc-scheduler-conflict-badge"]`) when `Conflicts.Count > 0`, and a `SegmentedControl` for `Day`, `Work Week`, `Week`, `Month`, `Agenda`, and `Resources` (`ResourceTimeline`).
2. **Recurring scope prompt (`[data-slot="arc-scheduler-scope-prompt"]`)**: appears automatically when a recurring occurrence is moved or resized without an explicit `SchedulerEditScope`, offering **Only this occurrence** (`[data-slot="arc-scheduler-scope-single"]`), **Entire series** (`[data-slot="arc-scheduler-scope-series"]`), and **Cancel**.
3. **Six-view canvas**:
   - `Day`, `WorkWeek`, `Week`: hourly vertical time grids (`StartHour..EndHour`) with side-by-side overlap cluster packing (`SchedulerEngine.LayoutOverlapClusters`).
   - `Month`: 7×6 calendar grid supporting drag-and-drop between day cells and horizontal edge resizing (`EdgePx = 7px`).
   - `Agenda`: chronological list of expanded occurrences in the visible 14-day window.
   - `ResourceTimeline`: horizontal resource lanes (`Resources`) snapping moves/resizes to 30-minute increments and permitting cross-resource lane reassignment.

### Interaction states

- **Conflict detected (`HasConflict`)**: occurrences exceeding resource `Capacity` display a `--arc-danger` left bar, outline stroke, and circular `"!"` badge; `OnConflictsChange` delivers the full `SchedulerConflict` list.
- **Recurring occurrence (`IsRecurring`)**: prefixes titles with `"↻ "` and prompts for `Single` vs. `Series` scope on interactive edits.
- **Selected**: outlines the selected occurrence card with `--arc-focus-ring`.
- **Read-only (`ReadOnly` or `SchedulerEvent.ReadOnly`)**: disables drag move, edge resize, and scope prompts while keeping view switching, date navigation, and selection active.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by `Scheduler` and `AwAUI.Arc.Planning`:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-warning-subtle`

## Motion

- `Scheduler` repaints its six views directly on `DrawingSurface` whenever `View`, `Date`, `Events`, `Resources`, or theme tokens change, avoiding DOM churn.
- Toolbar view tabs and scope prompt buttons follow `ArcThemeManager.MotionLevel` via `arc-planning.css`, disabling transitions under **Reduced** and **Off**.

## Accessibility and keyboard

- **Semantic roles**: the outer wrapper and `DrawingSurface` expose `role="region"` and `aria-label` (`AriaLabel`, default `"Scheduler"`).
- **Live announcements**: view switches, recurring scope prompts, and committed single/series updates announce updates through `[data-slot="arc-planning-announcer"]` (`role="status"`, `aria-live="polite"`).
- **Button labels**: previous/next navigation buttons carry `"Previous"` and `"Next"` `aria-label` attributes, and the surface is keyboard focusable (`TabIndex="0"`).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | Navigates backward or forward by one view step (`1` day, `7` days, `1` month, or `14` days in `Agenda`). |
| `T` | Jumps `ActiveDate` to today (`GoToday()`). |
| `Escape` | Dismisses an open recurring Single-vs-Series edit prompt (`CancelPendingScope()`). |
| `Tab` / `Shift+Tab` | Moves focus between toolbar navigation buttons, view segmented controls, scope prompt actions, and the drawing surface. |

## Responsive and performance notes

- **Responsive**: `Measure` expands to fill the parent width while maintaining `Height` (`560` default, minimum `220`); time-grid hour heights and resource columns scale proportionally to available surface bounds.
- **Performance**: `SchedulerEngine.ExpandOccurrences` bounds recurrence expansion to the active date window (`MaxGeneratedPerSeries = 2000`) and caches `TextLayout` instances across `Paint` passes.

## API reference

Public properties, read-only state, and callbacks on `Scheduler`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Events` | `IReadOnlyList<SchedulerEvent>?` | `[]` | Calendar events with optional RFC 5545 `SchedulerRecurrenceRule` schedules. |
| `Resources` | `IReadOnlyList<SchedulerResource>?` | `[]` | Rooms, people, or assets with `Capacity` used for `ResourceTimeline` and conflict detection. |
| `View` | `SchedulerView` | `SchedulerView.Week` | Active layout view (`Day`, `WorkWeek`, `Week`, `Month`, `Agenda`, or `ResourceTimeline`). |
| `Date` | `DateOnly?` | `Today` | Anchor date determining the visible range; defaults to current UTC date. |
| `StartHour` | `int` | `8` | First visible hour in time-grid and `ResourceTimeline` views (`0..22`). |
| `EndHour` | `int` | `20` | Last visible hour in time-grid and `ResourceTimeline` views (`StartHour + 2..24`). |
| `WeekStart` | `DayOfWeek` | `DayOfWeek.Monday` | First day of the week used in `Week` and `Month` layouts. |
| `ReadOnly` | `bool` | `false` | Disables drag move, resize, and recurring edits while allowing navigation and selection. |
| `Height` | `double` | `560` | Viewport height of the scheduler canvas in logical pixels (minimum `220`). |
| `AriaLabel` | `string` | `"Scheduler"` | Accessible name exposed on the root region and drawing surface. |
| `OnViewChange` | `Action<SchedulerView>?` | `null` | Raised when the user switches the active `SchedulerView`. |
| `OnDateChange` | `Action<DateOnly>?` | `null` | Raised when navigation or Today updates the anchor date. |
| `OnEventSelect` | `Action<SchedulerEventOccurrence?>?` | `null` | Raised when an occurrence card is clicked. |
| `OnEventChange` | `Action<SchedulerEventChangeEvent>?` | `null` | Raised after an occurrence is moved, resized, or reassigned (including resolved `SchedulerEditScope`). |
| `OnConflictsChange` | `Action<IReadOnlyList<SchedulerConflict>>?` | `null` | Raised whenever visible occurrences are recomputed with detected overlap conflicts. |
| `ActiveView` | `SchedulerView` | `—` | Read-only active view currently displayed by the scheduler. |
| `ActiveDate` | `DateOnly` | `—` | Read-only anchor date currently displayed by the scheduler. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `SchedulerView` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Day` | `0` | Single-day hourly time grid. |
| `WorkWeek` | `1` | Five-day Monday–Friday hourly time grid. |
| `Week` | `2` | Seven-day hourly time grid starting on `WeekStart`. |
| `Month` | `3` | Six-row 7-column monthly overview with multi-day drag/resize. |
| `Agenda` | `4` | Chronological list of upcoming occurrences over a 14-day window. |
| `ResourceTimeline` | `5` | Horizontal lanes per `SchedulerResource` supporting cross-resource drag. |

### `SchedulerRecurrenceFrequency` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Daily` | `0` | Repeats every `Interval` days. |
| `Weekly` | `1` | Repeats every `Interval` weeks (optionally filtered by `ByDay`). |
| `Monthly` | `2` | Repeats every `Interval` months (optionally on `ByMonthDay`). |
| `Yearly` | `3` | Repeats every `Interval` years. |

### `SchedulerEditScope` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Single` | `0` | Detaches and modifies only the selected occurrence (adding its date to `Exceptions`). |
| `Series` | `1` | Updates the entire recurring `SchedulerEvent` series definition. |

### `SchedulerRecurrenceRule` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Frequency` | `SchedulerRecurrenceFrequency` | `—` | Base RFC 5545 recurrence frequency (`Daily`, `Weekly`, `Monthly`, `Yearly`). |
| `Interval` | `int` | `1` | Step interval between recurrences (`>= 1`). |
| `Count` | `int?` | `null` | Optional maximum number of occurrences generated. |
| `Until` | `DateTimeOffset?` | `null` | Optional inclusive end timestamp bounding recurrence expansion. |
| `ByDay` | `IReadOnlyList<DayOfWeek>?` | `null` | Optional weekday filter list (maps to RRULE `BYDAY`). |
| `ByMonthDay` | `int?` | `null` | Optional day of month (`1..31`, maps to RRULE `BYMONTHDAY`). |
| `Exceptions` | `IReadOnlyList<DateOnly>?` | `null` | Specific dates excluded from expansion (e.g. overridden single occurrences). |

### `SchedulerResource` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique resource identifier referenced by `SchedulerEvent.ResourceId`. |
| `Name` | `string` | `—` | Resource display label shown in `ResourceTimeline` gutter. |
| `Group` | `string?` | `null` | Optional grouping name for the resource. |
| `Color` | `Color?` | `null` | Optional indicator dot color in the resource gutter. |
| `Capacity` | `int` | `1` | Maximum concurrent occurrences allowed before raising a `SchedulerConflict`. |

### `SchedulerEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique event identifier. |
| `Title` | `string` | `—` | Event title drawn inside occurrence cards. |
| `Start` | `DateTimeOffset` | `—` | Event start timestamp. |
| `End` | `DateTimeOffset` | `—` | Event end timestamp. |
| `IsAllDay` | `bool` | `false` | Marks the event as an all-day entry. |
| `ResourceId` | `string?` | `null` | Optional `SchedulerResource.Id` assigned to this event. |
| `Color` | `Color?` | `null` | Optional accent color for the occurrence card. |
| `Description` | `string?` | `null` | Optional extended event description. |
| `Location` | `string?` | `null` | Optional location text. |
| `Recurrence` | `SchedulerRecurrenceRule?` | `null` | Optional RFC 5545 recurrence rule expanding this event into a series. |
| `SeriesId` | `string?` | `null` | Parent series ID when detached as a single-occurrence exception. |
| `OriginalStart` | `DateTimeOffset?` | `null` | Original occurrence start before a single-instance override. |
| `ReadOnly` | `bool` | `false` | Locks this individual event against drag move and resize. |
| `Metadata` | `object?` | `null` | Optional domain object attached to the event. |

### `SchedulerEventOccurrence` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `SourceEvent` | `SchedulerEvent` | `—` | Backing `SchedulerEvent` definition. |
| `OccurrenceId` | `string` | `—` | Unique expanded occurrence identifier (`Id` or `Id@timestamp`). |
| `Start` | `DateTimeOffset` | `—` | Concrete occurrence start timestamp. |
| `End` | `DateTimeOffset` | `—` | Concrete occurrence end timestamp. |
| `IsRecurring` | `bool` | `—` | `true` when generated from a `Recurrence` rule. |
| `OriginalOccurrenceStart` | `DateTimeOffset` | `—` | Original start timestamp prior to local edits. |
| `HasConflict` | `bool` | `false` | `true` when concurrent bookings exceed resource `Capacity`. |
| `ConflictCount` | `int` | `0` | Number of overlapping conflicts detected on this occurrence. |

### `SchedulerConflict` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OccurrenceAId` | `string` | `—` | First conflicting occurrence ID. |
| `OccurrenceBId` | `string` | `—` | Second conflicting occurrence ID. |
| `ResourceId` | `string?` | `—` | Shared resource ID where capacity was exceeded, or `null`. |
| `OverlapStart` | `DateTimeOffset` | `—` | Start timestamp of the overlapping interval. |
| `OverlapEnd` | `DateTimeOffset` | `—` | End timestamp of the overlapping interval. |

### `SchedulerEventChangeEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `SourceEvent` | `SchedulerEvent` | `—` | Original event prior to applying the edit. |
| `Occurrence` | `SchedulerEventOccurrence` | `—` | Occurrence that was dragged or resized. |
| `NewStart` | `DateTimeOffset` | `—` | Updated start timestamp. |
| `NewEnd` | `DateTimeOffset` | `—` | Updated end timestamp. |
| `NewResourceId` | `string?` | `—` | Updated `ResourceId` (changed when dragged across `ResourceTimeline` lanes). |
| `Scope` | `SchedulerEditScope` | `—` | Confirmed edit scope (`Single` or `Series`). |
| `ChangeKind` | `string` | `—` | Edit kind (`"move"` or `"resize"`). |

## Related

- [Smart scheduler](/arc/smart-scheduler): AI-assisted booking and slot-suggestion workflow block.
- [Availability picker](/arc/availability-picker): Compact slot-selection control for self-service booking.
- [Gantt chart](/arc/gantt-chart): Virtualized WBS Gantt chart with dependencies and critical path analysis.
- [Kanban view](/arc/kanban-view): Swimlane Kanban board with soft/hard WIP limits and JSON snapshots.
- [Dashboard host](/arc/dashboard-host): Draggable/resizable dashboard host with shared filter bus.

## Source

- `src/AwA.Arc.Planning/Scheduler/Scheduler.cs`
- `src/AwA.Arc.Planning/Scheduler/SchedulerModels.cs`
- `src/AwA.Arc.Planning/Scheduler/SchedulerEngine.cs`
- NuGet package: `AwAUI.Arc.Planning`
