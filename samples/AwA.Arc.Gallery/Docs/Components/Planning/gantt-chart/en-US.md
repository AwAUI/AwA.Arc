---
title: "Gantt chart"
summary: "Virtualized WBS Gantt chart with five zoom scales, drag move/resize/progress, milestones, drag-to-create dependencies, critical path analysis, baselines, and custom working calendars."
---

<Demo name="Virtualized WBS Gantt chart" />

## When to use

`GanttChart` renders large hierarchical project schedules onto a retained `DrawingSurface` with a pinned left WBS tree column and a horizontally/vertically virtualized timeline. Summary tasks automatically roll up child date spans and progress, dependencies connect tasks across rows with cycle validation and Critical Path Method (CPM) float calculation, and non-working weekends or holidays from `GanttWorkingCalendar` shade columns and guide drag snapping.

- **Software release & program roadmaps**: organize epics, deliverables, and diamond milestones (`IsMilestone = true`) across `Hour`, `Day`, `Week`, `Month`, or `Quarter` scales and compare current progress against `BaselineStart` / `BaselineEnd` bars.
- **Dependency-driven schedule planning**: connect tasks by dragging from link ports (`FinishToStart`, `StartToStart`, `FinishToFinish`, `StartToFinish`) while `GanttEngine` highlights zero-float critical-path bars and arrows in danger red.
- **Engineering capacity & holiday-aware scheduling**: supply a `GanttWorkingCalendar` with custom `WorkingDays` and `Holidays` so dragged bars skip non-working days (`SkipNonWorkingDays = true`).
- **High-volume WBS schedules**: viewport row and column virtualization (`ComputeVisibleRowRange` / `ComputeVisibleColumnRange`) paints only visible rows and timeline ticks, keeping interaction responsive on thousands of tasks.

## When not to use

- **Compact inline timeline block without CPM or drag editing**: use [Gantt timeline](/arc/gantt-timeline) or [Timeline](/arc/timeline) for lightweight milestone strips and read-only delivery blocks.
- **Day-to-day appointments and room/person booking**: use [Scheduler](/arc/scheduler) for hour-by-hour calendars, RFC 5545 recurrence, and resource conflict badges.
- **Stage-based pull workflow with WIP caps**: use [Kanban view](/arc/kanban-view) when cards flow across status columns rather than calendar dates.
- **Collapsible tabular data without a time axis**: use [Tree table](/arc/tree-table) for hierarchical grids focused on columns and cell metrics.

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

<GanttChart Tasks="@_tasks"
            Dependencies="@_deps"
            Zoom="GanttZoomLevel.Week"
            ShowBaseline="true"
            ShowCriticalPath="true"
            ShowTodayLine="true"
            Height="420"
            OnTaskChange="@HandleTaskChange"
            OnDependencyCreate="@HandleDependencyCreate" />

@code {
    static readonly DateTimeOffset BaseDate = new(2026, 11, 2, 9, 0, 0, TimeSpan.Zero);

    GanttTask[] _tasks =
    [
        new("phase-1", "Release 0.4", BaseDate, BaseDate.AddDays(1), IsSummary: true),
        new("t1", "Spec & Design", BaseDate, BaseDate.AddDays(3), Progress: 1.0, ParentId: "phase-1",
            BaselineStart: BaseDate, BaselineEnd: BaseDate.AddDays(2)),
        new("t2", "Core Implementation", BaseDate.AddDays(3), BaseDate.AddDays(10), Progress: 0.6, ParentId: "phase-1"),
        new("m1", "GA Launch", BaseDate.AddDays(10), BaseDate.AddDays(10), IsMilestone: true, ParentId: "phase-1"),
    ];

    GanttDependency[] _deps =
    [
        new("d1", "t1", "t2"),
        new("d2", "t2", "m1"),
    ];

    void HandleTaskChange(GanttTaskChangeEvent e) { }
    void HandleDependencyCreate(GanttDependencyCreateEvent e) { }
}
```

### Programmatic C# usage

```csharp
using AwA.Arc.Planning;

var calendar = new GanttWorkingCalendar
{
    Holidays = new HashSet<DateOnly> { new(2026, 11, 11) },
    SkipNonWorkingDays = true,
};

var gantt = new GanttChart
{
    Tasks = tasks,
    Dependencies = dependencies,
    Calendar = calendar,
    Zoom = GanttZoomLevel.Day,
    TreeColumnWidth = 260,
    RowHeight = 36,
    Height = 460,
    OnTaskSelect = task => Console.WriteLine(task?.Title),
};
```

## Anatomy and states

`GanttChart` pairs a declarative toolbar (`GanttToolbarLeaf`) with a retained `DrawingSurface` (`[data-slot="arc-gantt-surface"]`) that repaints directly when data, zoom, scroll, or theme tokens change:

1. **Toolbar**: segmented zoom switcher (`Hour`, `Day`, `Week`, `Month`, `Quarter`), **Today** scroll button, **Critical path** and **Baseline** toggle buttons, and **Expand** / **Collapse** WBS actions.
2. **Pinned WBS tree column**: displays hierarchical `WbsCode` prefixes (`1`, `1.1`), indentation by depth, and interactive collapse/expand chevrons for parent summary groups.
3. **Timeline header & non-working shading**: draws zoom-appropriate date/time ticks; in `Hour` and `Day` views, non-working days and holidays from `Calendar` are shaded automatically.
4. **Task bars, milestones & baselines**: summary rows render compact rollup brackets, leaf tasks render progress-filled rounded bars with left/right edge resize handles (`8px`), optional progress drag handles (`ShowProgressHandles`), link connector ports for drag-to-create dependencies, optional baseline strips underneath, and diamond markers for `IsMilestone`.
5. **Dependencies & Today line**: orthogonal routed arrows with arrowheads highlight critical-path links (`ShowCriticalPath`) and a vertical `"Today"` marker tracks `Today ?? DateTimeOffset.UtcNow`.

### Interaction states

- **Read-only (`ReadOnly` or `GanttTask.ReadOnly`)**: disables bar move, edge resize, progress drag, and dependency creation while preserving collapse/expand, scrolling, zooming, and selection.
- **Selected & hovered**: highlights the active WBS row and bar outline with `FocusRing` and exposes progress/link handles on hover or selection.
- **Critical path (`ShowCriticalPath`)**: colors zero-float tasks and critical dependency edges using `--arc-danger`.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by `GanttChart` and `AwAUI.Arc.Planning`:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`

## Motion

- `GanttChart` paints directly onto `DrawingSurface` on pointer drag, wheel scrolling, zoom changes, and theme updates without DOM rebuilds or per-frame CSS transitions.
- Toolbar buttons honor `ArcThemeManager.MotionLevel` via `arc-planning.css`, disabling hover/active transitions when **Reduced** or **Off** is configured.

## Accessibility and keyboard

- **Semantic roles**: the outer wrapper and `DrawingSurface` expose `role="region"` and `aria-label` (`AriaLabel`, default `"Gantt chart"`).
- **Live announcements**: zoom changes, **Today** jumps, expand/collapse toggles, task updates, and rejected cyclic dependencies announce status updates via `[data-slot="arc-planning-announcer"]` (`role="status"`, `aria-live="polite"`).
- **Focus**: the drawing surface is keyboard focusable (`TabIndex="0"`).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` / `ArrowUp` | Moves selection to the next or previous visible WBS row and fires `OnTaskSelect`. |
| `ArrowLeft` / `ArrowRight` | Scrolls the timeline horizontally by `60` pixels. |
| `Enter` / `Space` | Toggles collapse/expand on the currently selected summary task. |
| `+` / `=` | Zooms in one step toward `GanttZoomLevel.Hour`. |
| `-` | Zooms out one step toward `GanttZoomLevel.Quarter`. |

## Responsive and performance notes

- **Responsive**: `Measure` fills available container width (`TreeColumnWidth` is capped at `48%` of surface width) and renders at `Height` (`460` default, minimum `180`).
- **Performance**: `Paint` computes `ComputeVisibleRowRange` (2-row overscan) and `ComputeVisibleColumnRange` (1-column overscan) so only on-screen rows, dependency edges, and timeline columns are laid out and painted; `TextLayout` instances are cached in an LRU-bounded dictionary.

## API reference

Public properties, read-only state, and callbacks on `GanttChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Tasks` | `IReadOnlyList<GanttTask>?` | `[]` | WBS tasks, summary groups, milestones, progress (`0..1`), and baseline dates. |
| `Dependencies` | `IReadOnlyList<GanttDependency>?` | `[]` | Directed task dependencies used for arrow rendering and CPM critical path analysis. |
| `Zoom` | `GanttZoomLevel` | `GanttZoomLevel.Week` | Initial or controlled timeline scale (`Hour`, `Day`, `Week`, `Month`, `Quarter`). |
| `Calendar` | `GanttWorkingCalendar?` | `Default` | Working weekday set, holiday dates, working hours, and non-working day snapping rules. |
| `Today` | `DateTimeOffset?` | `null` | Reference timestamp for the Today marker line; defaults to `DateTimeOffset.UtcNow`. |
| `ShowBaseline` | `bool` | `true` | Shows or hides baseline comparison bars beneath tasks. |
| `ShowCriticalPath` | `bool` | `true` | Highlights critical-path tasks and dependencies with danger tokens. |
| `ShowTodayLine` | `bool` | `true` | Displays the vertical Today indicator line across the timeline. |
| `ShowProgressHandles` | `bool` | `true` | Shows draggable completion handles on hovered/selected non-read-only task bars. |
| `ReadOnly` | `bool` | `false` | Disables interactive move, resize, progress edit, and dependency creation. |
| `RowHeight` | `double` | `34` | Height in logical pixels of each WBS row (clamped to `>= 22`). |
| `TreeColumnWidth` | `double` | `248` | Width in logical pixels of the pinned WBS tree column (clamped to `>= 120` and `<= 48%` of surface width). |
| `Height` | `double` | `460` | Viewport height of the Gantt canvas in logical pixels (minimum `180`). |
| `SelectedTaskId` | `string?` | `null` | Externally controlled selected task identifier. |
| `AriaLabel` | `string` | `"Gantt chart"` | Accessible name exposed on the root region and drawing surface. |
| `OnTaskChange` | `Action<GanttTaskChangeEvent>?` | `null` | Raised when a task is moved, resized, or has its progress updated. |
| `OnDependencyCreate` | `Action<GanttDependencyCreateEvent>?` | `null` | Raised when dragging between task link ports creates a valid acyclic dependency. |
| `OnTaskSelect` | `Action<GanttTask?>?` | `null` | Raised when a task row or bar is selected. |
| `OnToggleCollapse` | `Action<string, bool>?` | `null` | Raised with `(taskId, isCollapsed)` when a summary group is toggled. |
| `OnZoomChange` | `Action<GanttZoomLevel>?` | `null` | Raised when the active zoom scale changes. |
| `ActiveZoom` | `GanttZoomLevel` | `—` | Read-only active zoom level currently rendered by the chart. |
| `ScrollX` | `double` | `—` | Read-only horizontal timeline scroll offset in pixels. |
| `ScrollY` | `double` | `—` | Read-only vertical row scroll offset in pixels. |
| `VisibleRows` | `IReadOnlyList<GanttRow>` | `—` | Read-only flattened visible WBS rows after collapse filtering and CPM rollup. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `GanttZoomLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Hour` | `0` | Hourly tick columns (`44 px/hour`) for intra-day shift scheduling. |
| `Day` | `1` | Daily tick columns (`40 px/day`) with non-working day shading. |
| `Week` | `2` | Weekly tick columns (`16 px/day`) suited to sprint and multi-week plans. |
| `Month` | `3` | Monthly tick columns (`5 px/day`) for quarterly/annual overviews. |
| `Quarter` | `4` | Quarterly tick columns (`2 px/day`) for multi-year roadmaps. |

### `GanttDependencyType` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `FinishToStart` | `0` | Successor cannot start until predecessor finishes (`FS`). |
| `StartToStart` | `1` | Successor cannot start until predecessor starts (`SS`). |
| `FinishToFinish` | `2` | Successor cannot finish until predecessor finishes (`FF`). |
| `StartToFinish` | `3` | Successor cannot finish until predecessor starts (`SF`). |

### `GanttTask` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique task identifier. |
| `Title` | `string` | `—` | Task title rendered in the WBS tree column. |
| `Start` | `DateTimeOffset` | `—` | Planned start timestamp. |
| `End` | `DateTimeOffset` | `—` | Planned finish timestamp. |
| `Progress` | `double` | `0.0` | Normalized completion ratio in `[0.0, 1.0]`. |
| `ParentId` | `string?` | `null` | Optional parent WBS task ID for hierarchy nesting. |
| `IsMilestone` | `bool` | `false` | Renders the item as a zero-duration diamond milestone. |
| `IsSummary` | `bool` | `false` | Marks the task as a summary rollup container. |
| `Color` | `Color?` | `null` | Optional custom bar/diamond fill color. |
| `BaselineStart` | `DateTimeOffset?` | `null` | Optional original baseline start for variance comparison. |
| `BaselineEnd` | `DateTimeOffset?` | `null` | Optional original baseline finish for variance comparison. |
| `Assignee` | `string?` | `null` | Optional assignee name associated with the task. |
| `WbsCode` | `string?` | `null` | Optional explicit WBS code; auto-generated hierarchically if omitted. |
| `Collapsed` | `bool` | `false` | Initial collapsed state for parent tasks. |
| `ReadOnly` | `bool` | `false` | Locks this individual task against drag move, resize, and progress edits. |
| `Metadata` | `object?` | `null` | Optional domain object attached to the task. |
| `Duration` | `TimeSpan` | `—` | Computed duration (`TimeSpan.Zero` for milestones). |

### `GanttDependency` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique dependency edge identifier. |
| `FromTaskId` | `string` | `—` | Predecessor task ID. |
| `ToTaskId` | `string` | `—` | Successor task ID. |
| `Type` | `GanttDependencyType` | `FinishToStart` | Dependency link semantics (`FS`, `SS`, `FF`, `SF`). |
| `Lag` | `TimeSpan` | `default` | Optional lag/lead offset applied during CPM evaluation. |

### `GanttWorkingCalendar` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `WorkingDays` | `IReadOnlySet<DayOfWeek>` | `Mon–Fri` | Set of weekdays treated as working days. |
| `Holidays` | `IReadOnlySet<DateOnly>` | `Empty` | Specific calendar dates excluded from working days. |
| `WorkStartHour` | `int` | `9` | Nominal workday start hour (`0–23`). |
| `WorkEndHour` | `int` | `17` | Nominal workday end hour (`0–23`). |
| `SkipNonWorkingDays` | `bool` | `true` | Skips non-working days when measuring durations and snapping dragged bars. |

### `GanttRow` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Task` | `GanttTask` | `—` | Source task record. |
| `Depth` | `int` | `—` | Zero-based nesting depth in the WBS tree. |
| `WbsCode` | `string` | `—` | Resolved hierarchical WBS code (e.g. `"1.2"`). |
| `HasChildren` | `bool` | `—` | Whether this row has child tasks. |
| `IsCollapsed` | `bool` | `—` | Current collapsed state of the row. |
| `EffectiveStart` | `DateTimeOffset` | `—` | Rolled-up start date for summary rows or task `Start`. |
| `EffectiveEnd` | `DateTimeOffset` | `—` | Rolled-up end date for summary rows or task `End`. |
| `EffectiveProgress` | `double` | `—` | Duration-weighted rollup progress for summary rows or task `Progress`. |
| `IsCritical` | `bool` | `—` | `true` when CPM `TotalFloat` is zero or negative. |
| `TotalFloat` | `TimeSpan` | `—` | Computed CPM slack before delaying project finish. |

### `GanttTaskChangeEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Task` | `GanttTask` | `—` | Updated task record with new dates or progress. |
| `PreviousStart` | `DateTimeOffset` | `—` | Task start prior to the edit. |
| `PreviousEnd` | `DateTimeOffset` | `—` | Task finish prior to the edit. |
| `PreviousProgress` | `double` | `—` | Completion ratio prior to the edit. |
| `ChangeKind` | `string` | `—` | Edit type (`"move"`, `"resize"`, or `"progress"`). |

### `GanttDependencyCreateEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `FromTaskId` | `string` | `—` | Predecessor task ID. |
| `ToTaskId` | `string` | `—` | Successor task ID. |
| `Type` | `GanttDependencyType` | `—` | Created dependency type (defaults to `FinishToStart`). |

## Related

- [Gantt timeline](/arc/gantt-timeline): Lightweight declarative timeline block for compact milestone views.
- [Scheduler](/arc/scheduler): Six-view calendar scheduler with RRULE recurrence, conflict detection, and overlap clustering.
- [Kanban view](/arc/kanban-view): Swimlane Kanban board with soft/hard WIP limits and AOT-safe layout snapshots.
- [Dashboard host](/arc/dashboard-host): Draggable/resizable dashboard host with global filter bus and error boundary isolation.
- [Tree table](/arc/tree-table): Hierarchical grid for tabular metrics without a timeline axis.

## Source

- `src/AwA.Arc.Planning/Gantt/GanttChart.cs`
- `src/AwA.Arc.Planning/Gantt/GanttModels.cs`
- `src/AwA.Arc.Planning/Gantt/GanttEngine.cs`
- NuGet package: `AwAUI.Arc.Planning`
