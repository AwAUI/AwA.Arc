---
title: "Gantt chart"
summary: "Virtualized WBS Gantt chart with zoom scales, drag move/resize/progress, milestones, dependencies, critical path, baselines and working calendars."
---

<Demo name="Virtualized WBS Gantt chart" />

## When to use

`GanttChart` — Virtualized WBS Gantt chart with zoom scales, drag move/resize/progress, milestones, dependencies, critical path, baselines and working calendars.

- Use when you need virtualized WBS Gantt chart with zoom scales, drag move/resize/progress, milestones, dependencies, critical path, baselines and working calendars.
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

`GanttChart` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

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
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Space` | Activates the focused control, toggles selection, or opens the menu. |

## Responsive and performance notes

- **Responsive**: Virtualized WBS Gantt chart with zoom scales, drag move/resize/progress, milestones, dependencies, critical path, baselines and working calendars.
- **Responsive**: Reusable, controlled, virtualized Gantt chart control supporting multi-level WBS hierarchies, zoom levels (`Hour`/`Day`/`Week`/`Month`/`Quarter`), drag move/resize/progress, milestones, drag-to-create dependencies with critical path calculation, baseline bars comparison, today line, custom working calendars/holidays, and true row & column viewport virtualization.
- **Performance**: Virtualized WBS Gantt chart with zoom scales, drag move/resize/progress, milestones, dependencies, critical path, baselines and working calendars.
- **Performance**: Reusable, controlled, virtualized Gantt chart control supporting multi-level WBS hierarchies, zoom levels (`Hour`/`Day`/`Week`/`Month`/`Quarter`), drag move/resize/progress, milestones, drag-to-create dependencies with critical path calculation, baseline bars comparison, today line, custom working calendars/holidays, and true row & column viewport virtualization.

## API reference

Public properties and callbacks on `GanttChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AriaLabel` | `string` | `"Gantt chart"` | Accessible name exposed to assistive technology when visible text is insufficient. |
| `Calendar` | `GanttWorkingCalendar?` | `Default` | Working days and holiday calendar. |
| `Height` | `double` | `—` | Viewport height in logical pixels. |
| `ReadOnly` | `bool` | `false` | Prevents editing while preserving normal readability and selection behavior. |
| `RowHeight` | `double` | `34` | Controls the row height setting. |
| `SelectedTaskId` | `string?` | `null` | Text value controlling the component's selected task id content. |
| `ShowBaseline` | `bool` | `true` | Controls whether the baseline is visible. |
| `ShowCriticalPath` | `bool` | `true` | Controls whether the critical path is visible. |
| `ShowProgressHandles` | `bool` | `true` | Controls whether the progress handles is visible. |
| `ShowTodayLine` | `bool` | `true` | Controls whether the today line is visible. |
| `Today` | `DateTimeOffset?` | `null` | Controls the today setting. |
| `TreeColumnWidth` | `double` | `248` | Controls the tree column width setting. |
| `Zoom` | `GanttZoomLevel` | `GanttZoomLevel.Week` | Selects the zoom mode or option. |
| `Dependencies` | `IReadOnlyList<GanttDependency>?` | `[]` | Task-to-task links used for critical path calculation. |
| `Tasks` | `IReadOnlyList<GanttTask>?` | `[]` | WBS tasks with summary rollups, progress, and baseline dates. |
| `OnDependencyCreate` | `Action<GanttDependencyCreateEvent>?` | `null` | Invoked when the dependency create event occurs; inspect the delegate signature for its event payload. |
| `OnTaskChange` | `Action<GanttTaskChangeEvent>?` | `null` | Invoked after task changes; inspect the delegate signature for the updated value or event payload. |
| `OnTaskSelect` | `Action<GanttTask>?` | `null` | Invoked when the task select event occurs; inspect the delegate signature for its event payload. |
| `OnToggleCollapse` | `Action<string, bool>?` | `null` | Invoked when the toggle collapse event occurs; inspect the delegate signature for its event payload. |
| `OnZoomChange` | `Action<GanttZoomLevel>?` | `null` | Invoked after zoom changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveZoom` | `GanttZoomLevel` | `not extracted` | Read-only active zoom state exposed by the component. |
| `ScrollX` | `double` | `not extracted` | Read-only scroll x state exposed by the component. |
| `ScrollY` | `double` | `not extracted` | Read-only scroll y state exposed by the component. |
| `VisibleRows` | `IReadOnlyList<GanttRow>` | `not extracted` | Read-only visible rows state exposed by the component. |

## Supporting types

### `GanttDependency` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `FromTaskId` | `string` | `—` | Text data supplied by the consuming application. |
| `ToTaskId` | `string` | `—` | Text data supplied by the consuming application. |
| `Type` | `GanttDependencyType` | `—` | Structured data supplied by the consuming application. |
| `Lag` | `TimeSpan` | `—` | Structured data supplied by the consuming application. |

### `GanttDependencyCreateEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `FromTaskId` | `string` | `—` | Text data supplied by the consuming application. |
| `ToTaskId` | `string` | `—` | Text data supplied by the consuming application. |
| `Type` | `GanttDependencyType` | `—` | Structured data supplied by the consuming application. |

### `GanttDependencyType` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `FinishToStart` | `0` |  |
| `StartToStart` | `1` |  |
| `FinishToFinish` | `2` |  |
| `StartToFinish` | `3` |  |

### `GanttRow` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Task` | `GanttTask` | `—` | Structured data supplied by the consuming application. |
| `Depth` | `int` | `—` | Numeric value supplied by the consuming application. |
| `WbsCode` | `string` | `—` | Text data supplied by the consuming application. |
| `HasChildren` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsCollapsed` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `EffectiveStart` | `DateTimeOffset` | `—` | Structured data supplied by the consuming application. |
| `EffectiveEnd` | `DateTimeOffset` | `—` | Structured data supplied by the consuming application. |
| `EffectiveProgress` | `double` | `—` | Numeric value supplied by the consuming application. |
| `IsCritical` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `TotalFloat` | `TimeSpan` | `—` | Structured data supplied by the consuming application. |

### `GanttTask` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Start` | `DateTimeOffset` | `—` | Structured data supplied by the consuming application. |
| `End` | `DateTimeOffset` | `—` | Structured data supplied by the consuming application. |
| `Progress` | `double` | `—` | Numeric value supplied by the consuming application. |
| `ParentId` | `string?` | `—` | Text data supplied by the consuming application. |
| `IsMilestone` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsSummary` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `BaselineStart` | `DateTimeOffset?` | `—` | Structured data supplied by the consuming application. |
| `BaselineEnd` | `DateTimeOffset?` | `—` | Structured data supplied by the consuming application. |
| `Assignee` | `string?` | `—` | Text data supplied by the consuming application. |
| `WbsCode` | `string?` | `—` | Text data supplied by the consuming application. |
| `Collapsed` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `ReadOnly` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Metadata` | `object?` | `—` | Structured data supplied by the consuming application. |
| `Duration` | `TimeSpan` | `—` | Structured data supplied by the consuming application. |

### `GanttTaskChangeEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Task` | `GanttTask` | `—` | Structured data supplied by the consuming application. |
| `PreviousStart` | `DateTimeOffset` | `—` | Structured data supplied by the consuming application. |
| `PreviousEnd` | `DateTimeOffset` | `—` | Structured data supplied by the consuming application. |
| `PreviousProgress` | `double` | `—` | Numeric value supplied by the consuming application. |
| `ChangeKind` | `string` | `—` | Text data supplied by the consuming application. |

### `GanttWorkingCalendar` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `WorkingDays` | `IReadOnlySet<DayOfWeek>` | `—` | Collection data supplied by the consuming application. |
| `Holidays` | `IReadOnlySet<DateOnly>` | `—` | Collection data supplied by the consuming application. |
| `WorkStartHour` | `int` | `—` | Numeric value supplied by the consuming application. |
| `WorkEndHour` | `int` | `—` | Numeric value supplied by the consuming application. |
| `SkipNonWorkingDays` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `GanttZoomLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Hour` | `0` |  |
| `Day` | `1` |  |
| `Week` | `2` |  |
| `Month` | `3` |  |
| `Quarter` | `4` |  |

## Related

- [Scheduler](/arc/scheduler): Six-view calendar scheduler (Day, WorkWeek, Week, Month, Agenda, ResourceTimeline) with RRULE recurrence, conflict detection and overlap clustering.
- [Kanban view](/arc/kanban-view): Swimlane Kanban board with soft/hard WIP limits, custom card templates, drag/keyboard reordering and AOT-safe layout snapshots.
- [Pivot grid](/arc/pivot-grid): Multi-dimension pivot table with field zone configurator, subtotals/grand totals, Top N filter, drill-down and async remote OLAP source support.
- [Dashboard host](/arc/dashboard-host): Draggable/resizable dashboard host with global filter bus, per-widget refresh/stale indicators, error boundary isolation and JSON layout persistence.
- [Org chart](/arc/org-chart): Hierarchical organization chart with custom node templates, pan/zoom/fit, cycle-guarded reparenting, search highlighting and SVG export.

## Source

- `src/AwA.Arc.Planning/Gantt/GanttChart.cs`
- NuGet package: `AwAUI.Arc.Planning`
