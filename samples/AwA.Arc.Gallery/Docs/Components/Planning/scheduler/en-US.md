---
title: "Scheduler"
summary: "Six-view calendar scheduler (Day, WorkWeek, Week, Month, Agenda, ResourceTimeline) with RRULE recurrence, conflict detection and overlap clustering."
---

<Demo name="Six-view resource scheduler" />

## When to use

`Scheduler` — Six-view calendar scheduler (Day, WorkWeek, Week, Month, Agenda, ResourceTimeline) with RRULE recurrence, conflict detection and overlap clustering.

- Use when you need six-view calendar scheduler (Day, WorkWeek, Week, Month, Agenda, ResourceTimeline) with RRULE recurrence, conflict detection and overlap clustering.
- **Project delivery tracking**: coordinate WBS schedules, milestones, dependencies, Kanban lanes, and recurring calendar events.
- **Executive BI and spatial insights**: slice multidimensional data, arrange dashboard widgets, map locations, or inspect org hierarchies.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Planning` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Planning
```

```csharp
ArcTheme.Register();
AwA.Arc.Planning.ArcPlanningControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`Scheduler` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Read-only** (`ReadOnly`): keeps values selectable and visible while blocking edits.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **Semantic roles**: `region`.
- **ARIA attributes**: `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Responsive**: Unified, controlled scheduling control supporting `Day`, `WorkWeek`, `Week`, `Month`, `Agenda`, and `ResourceTimeline` views (with cross-resource drag), drag move and edge-resize (including on Month view), RFC 5545 RRULE recurrence expansion, single-vs-series edit callbacks, overlap clustering layout, and real-time conflict detection badges.

## API reference

Public properties and callbacks on `Scheduler`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AriaLabel` | `string` | `"Scheduler"` | Accessible name exposed to assistive technology when visible text is insufficient. |
| `Date` | `DateOnly?` | `Today` | Anchor date for the active schedule view. |
| `EndHour` | `int` | `20` | Controls the end hour setting. |
| `Height` | `double` | `560` | Height of the component or drawing surface, in device-independent units. |
| `ReadOnly` | `bool` | `false` | Prevents editing while preserving normal readability and selection behavior. |
| `StartHour` | `int` | `8` | Controls the start hour setting. |
| `View` | `SchedulerView` | `Week` | Day, WorkWeek, Week, Month, Agenda, or ResourceTimeline. |
| `WeekStart` | `DayOfWeek` | `DayOfWeek.Monday` | Selects the week start mode or option. |
| `Events` | `IReadOnlyList<SchedulerEvent>?` | `[]` | Calendar events with optional RFC 5545 RRULE recurrence. |
| `Resources` | `IReadOnlyList<SchedulerResource>?` | `[]` | Rooms or people with capacity for conflict detection. |
| `OnConflictsChange` | `Action<IReadOnlyList<SchedulerConflict>>?` | `null` | Invoked after conflicts changes; inspect the delegate signature for the updated value or event payload. |
| `OnDateChange` | `Action<DateOnly>?` | `null` | Invoked after date changes; inspect the delegate signature for the updated value or event payload. |
| `OnEventChange` | `Action<SchedulerEventChangeEvent>?` | `null` | Raised on drag move, resize, or series/single recurring edits. |
| `OnEventSelect` | `Action<SchedulerEventOccurrence>?` | `null` | Invoked when the event select event occurs; inspect the delegate signature for its event payload. |
| `OnViewChange` | `Action<SchedulerView>?` | `null` | Invoked after view changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveDate` | `DateOnly` | `not extracted` | Read-only active date state exposed by the component. |
| `ActiveView` | `SchedulerView` | `not extracted` | Read-only active view state exposed by the component. |

## Supporting types

### `SchedulerConflict` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OccurrenceAId` | `string` | `—` | Text data supplied by the consuming application. |
| `OccurrenceBId` | `string` | `—` | Text data supplied by the consuming application. |
| `ResourceId` | `string?` | `—` | Text data supplied by the consuming application. |
| `OverlapStart` | `DateTimeOffset` | `—` | Structured data supplied by the consuming application. |
| `OverlapEnd` | `DateTimeOffset` | `—` | Structured data supplied by the consuming application. |

### `SchedulerEditScope` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Single` | `0` |  |
| `Series` | `1` |  |

### `SchedulerEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Start` | `DateTimeOffset` | `—` | Structured data supplied by the consuming application. |
| `End` | `DateTimeOffset` | `—` | Structured data supplied by the consuming application. |
| `IsAllDay` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `ResourceId` | `string?` | `—` | Text data supplied by the consuming application. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `Location` | `string?` | `—` | Text data supplied by the consuming application. |
| `Recurrence` | `SchedulerRecurrenceRule?` | `—` | Structured data supplied by the consuming application. |
| `SeriesId` | `string?` | `—` | Text data supplied by the consuming application. |
| `OriginalStart` | `DateTimeOffset?` | `—` | Structured data supplied by the consuming application. |
| `ReadOnly` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Metadata` | `object?` | `—` | Structured data supplied by the consuming application. |

### `SchedulerEventChangeEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `SourceEvent` | `SchedulerEvent` | `—` | Structured data supplied by the consuming application. |
| `Occurrence` | `SchedulerEventOccurrence` | `—` | Structured data supplied by the consuming application. |
| `NewStart` | `DateTimeOffset` | `—` | Structured data supplied by the consuming application. |
| `NewEnd` | `DateTimeOffset` | `—` | Structured data supplied by the consuming application. |
| `NewResourceId` | `string?` | `—` | Text data supplied by the consuming application. |
| `Scope` | `SchedulerEditScope` | `—` | Structured data supplied by the consuming application. |
| `ChangeKind` | `string` | `—` | Text data supplied by the consuming application. |

### `SchedulerEventOccurrence` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `SourceEvent` | `SchedulerEvent` | `—` | Structured data supplied by the consuming application. |
| `OccurrenceId` | `string` | `—` | Text data supplied by the consuming application. |
| `Start` | `DateTimeOffset` | `—` | Structured data supplied by the consuming application. |
| `End` | `DateTimeOffset` | `—` | Structured data supplied by the consuming application. |
| `IsRecurring` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `OriginalOccurrenceStart` | `DateTimeOffset` | `—` | Structured data supplied by the consuming application. |
| `HasConflict` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `ConflictCount` | `int` | `—` | Numeric value supplied by the consuming application. |

### `SchedulerRecurrenceFrequency` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Daily` | `0` |  |
| `Weekly` | `1` |  |
| `Monthly` | `2` |  |
| `Yearly` | `3` |  |

### `SchedulerRecurrenceRule` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Frequency` | `SchedulerRecurrenceFrequency` | `—` | Structured data supplied by the consuming application. |
| `Interval` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Count` | `int?` | `—` | Structured data supplied by the consuming application. |
| `Until` | `DateTimeOffset?` | `—` | Structured data supplied by the consuming application. |
| `ByDay` | `IReadOnlyList<DayOfWeek>?` | `—` | Collection data supplied by the consuming application. |
| `ByMonthDay` | `int?` | `—` | Structured data supplied by the consuming application. |
| `Exceptions` | `IReadOnlyList<DateOnly>?` | `—` | Collection data supplied by the consuming application. |

### `SchedulerResource` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Group` | `string?` | `—` | Text data supplied by the consuming application. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `Capacity` | `int` | `—` | Numeric value supplied by the consuming application. |

### `SchedulerView` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Day` | `0` |  |
| `WorkWeek` | `1` |  |
| `Week` | `2` |  |
| `Month` | `3` |  |
| `Agenda` | `4` |  |
| `ResourceTimeline` | `5` |  |

## Related

- [Gantt chart](/arc/gantt-chart): Virtualized WBS Gantt chart with zoom scales, drag move/resize/progress, milestones, dependencies, critical path, baselines and working calendars.
- [Kanban view](/arc/kanban-view): Swimlane Kanban board with soft/hard WIP limits, custom card templates, drag/keyboard reordering and AOT-safe layout snapshots.
- [Pivot grid](/arc/pivot-grid): Multi-dimension pivot table with field zone configurator, subtotals/grand totals, Top N filter, drill-down and async remote OLAP source support.
- [Dashboard host](/arc/dashboard-host): Draggable/resizable dashboard host with global filter bus, per-widget refresh/stale indicators, error boundary isolation and JSON layout persistence.
- [Org chart](/arc/org-chart): Hierarchical organization chart with custom node templates, pan/zoom/fit, cycle-guarded reparenting, search highlighting and SVG export.

## Source

- `src/AwA.Arc.Planning/Scheduler/Scheduler.cs`
- NuGet package: `AwAUI.Arc.Planning`
