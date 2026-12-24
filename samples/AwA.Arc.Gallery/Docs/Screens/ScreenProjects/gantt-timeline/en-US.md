---
title: "Gantt timeline"
summary: "Interactive project timeline screen with collapsible phase, team, or owner lanes, day/week/month spring zoom, dependency conflict arrows, bar drag-to-reschedule and resize, undo/reset, and a task details panel."
---

<Demo name="Gantt timeline" />

## When to use

`GanttTimeline` is a full-page schedule planning screen for roadmaps that span weeks or months and where tasks depend on one another. Tasks sit inside collapsible lanes grouped by phase, team, or owner; each lane displays an aggregate progress summary bar, dependency arrows connect predecessor and successor work (turning red when a task starts before its prerequisite finishes), and a Today line anchors where the plan currently stands.

- **Multi-phase product roadmaps**: let leads drag task bars horizontally to reschedule or drag bar edges to extend and shorten durations, snapping cleanly to whole days with full `Undo()` and `ResetPlan()` history.
- **Dependency-driven release schedules**: surface late prerequisites automatically via orthogonal dependency arrows and the live conflict count in the Project Health summary panel.
- **Cross-functional planning views**: switch between Timeline, sortable List, and Activity views or regroup rows by `phase`, `team`, or `owner` without losing selection or schedule state.
- **Focused task inspection**: click any bar or row to inspect and step through start dates, due dates, working-day length, completion percentage, blockers, external links, and activity history in the side panel.

## When not to use

- **CPM scheduling with custom grid headers and external state stores**: use [Gantt chart](/arc/gantt-chart) when you want a controlled `AwAUI.Arc.Planning` primitive wired to your own schedule engine rather than an all-in-one screen.
- **Status-column workflows without calendar bars**: use [Kanban board](/arc/kanban-board) or [Project board](/arc/project-board) when work is tracked by stage columns and milestones rather than start-to-end date spans.
- **Hourly or intra-day time blocking**: use [Week calendar](/arc/week-calendar) or [Month calendar](/arc/month-calendar) when events happen at specific hours of the day.
- **AI agent execution traces**: use [Agent timeline](/arc/agent-timeline) to inspect parallel agent tool calls, handoffs, and thinking/waiting spans.

## Usage

Install `AwAUI.Arc.Blocks.Screens` and register Arc theme tokens and workspace controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensWorkspaceControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<GanttTimeline Title="Atlas 4.0"
               Workspace="Waypoint"
               Today="@_today"
               DefaultZoom="week"
               DefaultGrouping="phase"
               DefaultCollapsed="@_collapsed"
               Phases="@_phases"
               Teams="@_teams"
               Tasks="@_tasks"
               OnTasksChange="@HandleTasksChanged"
               OnZoomChange="@HandleZoomChanged" />

@code {
    readonly DateTime _today = new(2026, 11, 12, 0, 0, 0, DateTimeKind.Utc);
    readonly string[] _collapsed = ["discovery"];

    readonly GanttPhase[] _phases =
    [
        new("design", "Design"),
        new("build", "Build"),
    ];

    readonly GanttTeam[] _teams =
    [
        new("design", "Design", "orchid"),
        new("platform", "Platform", "teal"),
    ];

    readonly GanttTaskItem[] _tasks =
    [
        new("nav", "design", "Navigation model", "Emma Collins", 22, 16, BlockStatusTone.Accent, Progress: 1.0, TeamId: "design"),
        new("api", "build", "API contracts", "Daniel Kim", 28, 19, BlockStatusTone.Success, Progress: 0.75, TeamId: "platform", DependsOn: ["nav"]),
        new("handoff", "design", "Design handoff", "Emma Collins", 46, 0, BlockStatusTone.Accent, IsMilestone: true, TeamId: "design", DependsOn: ["nav", "api"]),
    ];

    void HandleTasksChanged(IReadOnlyList<GanttTaskItem> updated) { }
    void HandleZoomChanged(string zoom) { }
}
```

### Programmatic C# usage

```csharp
using System;
using AwA.Arc.Blocks;

var timeline = new GanttTimeline
{
    Title = "Atlas 4.0",
    Workspace = "Waypoint",
    Today = new DateTime(2026, 11, 12, 0, 0, 0, DateTimeKind.Utc),
    DefaultZoom = "week",
    DefaultGrouping = "phase",
    OnReady = gantt => gantt.ScrollToToday(),
    OnTasksChange = tasks => SaveSchedule(tasks),
};
```

### Anatomy and workspace views

`GanttTimeline` composes four isolated UI regions around a single retained `DrawingSurface`:

1. **Header and toolbar (`GanttHeaderLeaf`)**: displays the workspace breadcrumb, project title, `Timeline` / `List` / `Activity` view switcher, search input, `Phase` / `Team` / `Owner` grouping switch, `Day` / `Week` / `Month` zoom switcher, `Today` jump button, panel toggle, and `New task` action.
2. **Retained timeline canvas (`[data-slot="arc-gantt-canvas"]`)**: draws the pinned left task tree (`252px` wide, narrowing to `136px` below `560px`), two-tier calendar header, weekend shading, Today hairline, group summary progress bars, orthogonal rounded-elbow dependency arrows, task bars, and diamond milestones.
3. **Secondary views (`[data-slot="arc-gantt-list-view"]` and `[data-slot="arc-gantt-activity-view"]`)**: switches to a sortable multi-column task table (`Task`, `Start`, `Due`, `Progress`, `Owner`, `Status`) or a clickable activity feed that reveals and selects the referenced task on the timeline.
4. **Details and Project Health panel (`[data-slot="arc-gantt-side-panel"]`)**: shows overall completion, team remaining-day workloads, and conflict/behind-schedule alerts when no task is selected, or switches to an interactive task inspector with date/duration/progress steppers and `Depends on` / `Blocks` links when a task is active.
5. **Footer status bar (`GanttFooterLeaf`)**: displays live drag/edit feedback or conflict warnings alongside `Undo` and `Reset` controls.

### Programmatic control

Use `SetView(view)`, `SetZoom(zoom)`, `SetGrouping(grouping)`, `SetSearchQuery(query)`, `ToggleLane(laneId)`, `SelectTask(taskId, openPanel)`, `RevealTask(taskId, openPanel)`, `ScrollToToday()`, `AddNewTask()`, `Undo()`, and `ResetPlan()` to drive the workspace externally without rebuilding the parent tree.

### Composition and shell properties

`GanttTimeline` supports standard AwAUI composition hooks: `Class` merges utility classes onto the outer screen container, and `Rest` forwards unmatched attributes to the root element.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Bar drag and snap**: dragging a task bar updates its visual position at 60fps with a dashed snap ghost, vertical alignment guide, and floating date-range tooltip; on release, the bar settles onto its snapped day using `ArcMotionPresets.Snappy` springs.
- **Rubber-band minimum duration**: resizing a bar edge shorter than one day applies soft rubber-band resistance before clamping to a 1-day minimum.
- **Zoom, scroll, and lane folding**: `Day` (`34px/day`), `Week` (`15px/day`), and `Month` (`5px/day`) zoom transitions interpolate smoothly around the viewport's center day via `ArcMotionPresets.Smooth`, while `ScrollToToday()`, `RevealTask()`, lane collapse chevrons, and row heights animate cleanly with zero per-frame VDOM rebuilds.
- **Motion level compliance**: honors `ArcThemeManager.MotionLevel` and the local `MotionLevel` override—`Full` enables all spring physics, while `Reduced` and `Off` snap scale, scroll, and bar positions immediately.

## Accessibility and keyboard

- **Live announcements**: a polite `role="status"` (`aria-live="polite"`, `aria-atomic="true"`) announcer (`[data-slot="arc-block-announcer"]`) reports view changes, zoom changes, grouping switches, lane fold toggles, and undo/reset actions.
- **Surface focus**: the retained `DrawingSurface` is keyboard focusable (`TabIndex="0"`, `Role.Region`) with `AriaLabel` set to `"<Title> Gantt chart"`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves keyboard focus to the next visible task or milestone row. |
| `ArrowUp` | Moves keyboard focus to the previous visible task or milestone row. |
| `Alt + ArrowLeft` / `Alt + ArrowRight` | Shifts the focused task's start day 1 day earlier or later. |
| `Alt + Shift + ArrowLeft` / `Alt + Shift + ArrowRight` | Shortens or extends the focused non-milestone task's duration by 1 day. |
| `Enter` / `Space` | Selects the focused task and opens the right-hand details panel. |
| `Escape` | Clears the active task selection and returns the side panel to Project Health. |

## Responsive behavior

- **Task column breakpoint**: when the canvas width drops below `560px`, the pinned left task-name column narrows from `252px` to `136px` and hides owner mini-avatars to preserve horizontal timeline space.
- **Side panel docking**: when the component width is `980px` or wider, the `312px` Task Details / Project Health panel docks inline beside the canvas; below `980px`, it collapses by default and opens as a `300px` floating overlay drawer.
- **Wheel and pan scrolling**: horizontal trackpad deltas, `Shift + Wheel`, vertical wheel (when rows fit vertically), and pointer dragging on empty chart background pan the timeline smoothly.

## API reference

Public properties and callbacks on `GanttTimeline`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Atlas 4.0"` | Project title shown in header and summary panel. |
| `Workspace` | `string` | `"Waypoint"` | Workspace label shown in the top breadcrumb. |
| `Today` | `DateTime` | `2026-11-12` (UTC) | Reference "today" date in UTC used for the Today line and initial scroll position. |
| `Phases` | `IReadOnlyList<GanttPhase>` | `DefaultPhases` (4 items) | Phases used when grouping rows by phase. |
| `Teams` | `IReadOnlyList<GanttTeam>` | `DefaultTeams` (4 items) | Teams with OKLCH color tones (`orchid`, `sky`, `teal`, `amber`). |
| `Tasks` | `IReadOnlyList<GanttTaskItem>` | `DefaultTasks` (18 items) | Initial task and milestone items rendered on the timeline. |
| `Updates` | `IReadOnlyList<GanttActivityUpdate>` | `DefaultUpdates` (8 items) | Initial activity updates shown in the Activity view and task inspector. |
| `DefaultZoom` | `string` | `"week"` | Initial zoom level (`"day"`, `"week"`, or `"month"`). |
| `DefaultGrouping` | `string` | `"phase"` | Initial row grouping (`"phase"`, `"team"`, or `"owner"`). |
| `DefaultCollapsed` | `IReadOnlyList<string>` | `["discovery"]` | Initial collapsed lane IDs. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override for testing or local control. |
| `OnReady` | `Action<GanttTimeline>?` | `null` | Invoked once when mounted for programmatic control or test inspection. |
| `OnTasksChange` | `Action<IReadOnlyList<GanttTaskItem>>?` | `null` | Invoked whenever the schedule is mutated via drag, keyboard, stepper, or undo/reset. |
| `OnZoomChange` | `Action<string>?` | `null` | Invoked whenever the zoom level changes. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the outer screen root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveView` | `string` | `"timeline"` (initial) | Read-only active view (`"timeline"`, `"list"`, or `"activity"`). |
| `ActiveZoom` | `string` | `"week"` (initial) | Read-only active zoom level (`"day"`, `"week"`, or `"month"`). |
| `ActiveGrouping` | `string` | `"phase"` (initial) | Read-only active lane grouping (`"phase"`, `"team"`, or `"owner"`). |
| `SelectedTaskId` | `string?` | `null` | Read-only ID of the currently selected task or milestone. |
| `SearchQuery` | `string` | `""` | Read-only active task search filter query. |
| `ConflictCount` | `int` | Computed | Read-only count of tasks with dependency scheduling conflicts. |
| `UndoCount` | `int` | `0` | Read-only number of snapshots currently on the undo stack. |
| `IsDetailsPanelOpen` | `bool` | `true` (when wide) | Read-only visibility state of the right-hand details panel. |
| `CurrentTasks` | `IReadOnlyList<GanttTaskItem>` | Computed | Read-only current mutable snapshot of scheduled tasks. |
| `CollapsedLanes` | `IReadOnlySet<string>` | Computed | Read-only set of currently collapsed lane IDs. |
| `OverallCompletion` | `double` | Computed | Read-only duration-weighted completion fraction (`0.0` to `1.0`). |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades without spatial spring flights or zoom glides. |
| `Off` | `2` | Immediate state updates with all animations disabled. |

### `BlockStatusTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Neutral` | `0` | Neutral slate tone for standard or unassigned items. |
| `Accent` | `1` | Primary brand accent tone for active design or mobile work. |
| `Success` | `2` | Teal/green tone indicating healthy platform or completed progress. |
| `Warning` | `3` | Amber tone highlighting upcoming deadlines or at-risk growth items. |
| `Danger` | `4` | Alert tone used for schedule conflicts and critical blockers. |

### `GanttTaskStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Done` | `0` | Task progress is complete (`100%`) or milestone date has passed without conflict. |
| `OnTrack` | `1` | Active task progressing on schedule with no dependency violations. |
| `Behind` | `2` | Task is unfinished past Today or lagging behind expected elapsed progress. |
| `Conflict` | `3` | Task starts before one or more of its dependency tasks have finished. |
| `Upcoming` | `4` | Future scheduled task or milestone starting after Today. |

### `GanttPhase` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable phase identifier referenced by `GanttTaskItem.PhaseId`. |
| `Name` | `string` | `—` | Display heading shown on the phase lane row. |

### `GanttTeam` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable team identifier referenced by `GanttTaskItem.TeamId`. |
| `Name` | `string` | `—` | Team display name shown in lane headers and workload bars. |
| `Tone` | `string` | `—` | Semantic OKLCH tone name (`"orchid"`, `"sky"`, `"teal"`, or `"amber"`). |

### `GanttTaskItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for the task or milestone. |
| `PhaseId` | `string` | `—` | Phase ID used for phase grouping. |
| `Title` | `string` | `—` | Task or milestone label rendered in the left tree and on bars. |
| `Owner` | `string` | `—` | Full name of the person responsible for the task. |
| `StartDay` | `int` | `—` | Zero-based start day offset from the timeline origin. |
| `DurationDays` | `int` | `—` | Duration in calendar days (`0` for single-day milestones). |
| `Tone` | `BlockStatusTone` | `—` | Semantic color tone applied to the task bar. |
| `DependsOnId` | `string?` | `null` | Optional single predecessor task ID for legacy dependency wiring. |
| `Progress` | `double` | `0.0` | Completion fraction from `0.0` to `1.0`. |
| `IsMilestone` | `bool` | `false` | Renders the item as a diamond milestone marker instead of a bar. |
| `TeamId` | `string?` | `null` | Optional team ID used when grouping by team and computing team workload. |
| `DependsOn` | `IReadOnlyList<string>?` | `null` | List of predecessor task IDs connected by dependency arrows. |
| `Links` | `IReadOnlyList<GanttTaskLink>?` | `null` | External specs, issues, or PR links displayed in the task details panel. |

### `GanttTaskLink` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `string` | `—` | Source kind identifier (for example `"github"` or `"figma"`). |
| `Label` | `string` | `—` | Primary link label shown in the details drawer. |
| `Detail` | `string?` | `null` | Secondary metadata such as branch, PR state, or file subtitle. |
| `Url` | `string?` | `null` | Optional target URL for the linked artifact. |

### `GanttActivityUpdate` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for the activity entry. |
| `Person` | `string` | `—` | Name of the team member who performed the action. |
| `Text` | `string` | `—` | Summary description of the schedule or status update. |
| `TaskId` | `string?` | `null` | Optional associated task ID for jump-to-task navigation. |
| `At` | `string` | `—` | Human-readable relative or short timestamp string. |

## Related

- [Gantt chart](/arc/gantt-chart): Controlled WBS scheduling primitive with critical-path highlighting and external state bindings.
- [Kanban board](/arc/kanban-board): Team board with pointer-tilted card drag-and-drop, swimlanes, WIP limits, and peek details drawer.
- [Project board](/arc/project-board): Multi-project overview workspace with animated KPI cards, milestone track, and stage-grouped tasks.
- [Week calendar](/arc/week-calendar): Intra-day time-slot scheduler for hours within a week.

## Source

- `src/AwA.Arc.Blocks.Screens.Workspace/Screens/Projects/GanttTimeline.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
