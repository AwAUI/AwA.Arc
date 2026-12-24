---
title: "Project board"
summary: "Multi-project overview workspace with animated progress KPI cards, interactive milestone track, collapsible stage-grouped task list with drag-to-reorder, activity feed, portfolio directory, and a task detail drawer."
---

<Demo name="Project board" />

## When to use

`ProjectBoard` is a full-page project overview workspace modeled around multi-project navigation, milestone tracking, and stage-grouped execution. It combines a project portfolio sidebar (`Projects`, `My tasks`, `Inbox`, and per-project progress rings), top view tabs (`Overview`, `Tasks`, `Activity`, `Projects`), a single retained 60fps `DrawingSurface` for animated KPI cards, milestone progress tracks, and drag-reorderable task rows, plus a right-hand drawer that toggles between Team & Links overview and a full task editor.

- **Executive & team project hubs**: surface completion percentage (with an animated circular ring), open task count, tasks due this week, and days remaining alongside clickable milestone cards that filter the task list below.
- **Stage-grouped task execution**: toggle task completion in one click, collapse or expand `In progress`, `Review`, `Planned`, and `Done` groups, or drag task grip handles across stages to reprioritize and transition work.
- **Portfolio & personal triage**: switch from a single project's `Overview` to `My tasks`, unread `Inbox` notifications, or the full `Projects` portfolio table without leaving the workspace.
- **Inline task inspection**: click any task row to edit its title, description, stage, priority, assignee, milestone, subtask checklist, and comment thread in the side drawer.

## When not to use

- **Column-based card Kanban with WIP limits and horizontal swimlanes**: use [Kanban board](/arc/kanban-board) or [Kanban view](/arc/kanban-view) when teams move cards horizontally across status columns.
- **Date-bar schedules with predecessor dependency arrows**: use [Gantt timeline](/arc/gantt-timeline) or [Gantt chart](/arc/gantt-chart) when tasks span multi-day calendar bars with dependency conflict detection.
- **Lightweight ship-readiness checklist**: use [Release readiness](/arc/release-readiness) when you only need a compact launch checklist and sign-off summary rather than a full multi-project workspace.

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

<ProjectBoard DefaultProject="checkout"
              MotionLevel="ArcMotionLevel.Full"
              OnTaskMove="@HandleTaskMoved"
              OnReady="@HandleBoardReady" />

@code {
    void HandleTaskMoved(string taskId, string newStage)
    {
        // Persist stage transition for taskId -> newStage
    }

    void HandleBoardReady(ProjectBoard board)
    {
        board.SetView("overview");
    }
}
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var projectBoard = new ProjectBoard
{
    DefaultProject = "checkout",
    OnReady = board =>
    {
        board.SelectMilestone("m-chk-2");
        board.SetTaskScope("all");
    },
    OnTaskMove = (taskId, stage) => SaveTaskStage(taskId, stage),
};
```

### Anatomy and workspace views

`ProjectBoard` coordinates four isolated UI regions around a single retained `DrawingSurface` (`[data-slot="arc-project-canvas"]`):

1. **Sidebar (`SidebarLeaf`)**: lists workspace navigation (`Projects`, `My tasks`, `Inbox` with live unread counts) and active projects with colored icons, progress rings, and live completion percentages.
2. **Top header (`HeaderLeaf`)**: displays the compact sidebar/details toggles, project switcher breadcrumb, `Overview` / `Tasks` / `Activity` / `Projects` tabs, `Share` copy action, and `New task` button.
3. **Retained workspace canvas (`[data-slot="arc-project-canvas"]`)**:
   - **Overview**: project hero, status pill (`On track`, `At risk`, `Off track`, `Paused`, `Completed`), 4 spring-animated KPI stat cards, clickable milestone track cards, collapsible stage-grouped task list with drag handles, and recent activity feed.
   - **Tasks & My tasks**: scope chips (`All`, `Mine`, `This week`), active person/milestone filter chips, and collapsible stage-grouped task rows.
   - **Activity & Inbox**: category filters (`All`, `Comments`, `Updates`, `Code & design`), day-grouped activity timeline, and `Mark all read` action for `Inbox`.
   - **Projects**: portfolio directory with progress rings, target dates, status badges, and tasks due this week.
4. **Right panel (`RightPanelLeaf`)**: displays the Team workload bars and external `Links` (Figma, GitHub, Stripe) when no task is selected (`[data-slot="arc-project-details-panel"]`), or slides in the interactive task detail drawer (`[data-slot="arc-project-task-drawer"]`) with status/priority/assignee/milestone chips, description editor, subtasks, and comments.

### Programmatic control

Drive navigation and task mutations via `SelectProject(projectId)`, `SetView(viewId)`, `SelectMilestone(milestoneId)`, `SetProjectStatus(projectId, status)`, `CycleProjectStatus(projectId)`, `ToggleTaskDone(taskId)`, `SetTaskStage(taskId, stage)`, `ReorderOrMoveTask(taskId, targetStage, targetIndexInStage)`, `ToggleStageCollapsed(stage)`, `SetPersonFilter(personId)`, `SetTaskScope(scope)`, `SetActivityFilter(filter)`, `OpenTask(taskId)`, `CloseTask()`, `UpdateTask(...)`, `ToggleSubtask(taskId, subtaskId)`, `AddSubtask(taskId, label)`, `AddComment(taskId, body)`, `CreateNewTask(milestoneId)`, `CreateNewProject()`, and `MarkAllInboxRead()`.

### Composition and shell properties

`ProjectBoard` applies `Class` to its outer container (`arc-screen-project-board`) and forwards unmatched attributes through `Rest`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **60Hz spring KPI & milestone fills**: completion shares, circular progress rings, stat counters (`open`, `due this week`, `days left`), milestone proportional fill bars, and project progress rings interpolate smoothly with `ArcMotionPresets.Smooth` while milestone selection highlights and stage expand/collapse transitions use `ArcMotionPresets.Snappy`.
- **Zero-rebuild drag-to-reorder**: dragging a task row's grip handle replays a cached static `DisplayList` for the underlying workspace and paints only the floating dragged row and drop indicator line at 60fps.
- **Motion level compliance**: honors `ArcThemeManager.MotionLevel` and the local `MotionLevel` override—`Reduced` and `Off` snap KPI stats, progress rings, and stage toggles immediately.

## Accessibility and keyboard

- **Live announcements**: a polite `role="status"` (`aria-live="polite"`, `aria-atomic="true"`) announcer (`[data-slot="arc-block-announcer"]`) announces project switches, view transitions, milestone filters, task stage changes, subtasks, comments, and copied links.
- **Surface focus**: the retained `DrawingSurface` is keyboard focusable (`TabIndex="0"`, `Role.Region`) with `AriaLabel="Project workspace"`. Team filter buttons expose `aria-pressed`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves keyboard focus to the next visible task row on the canvas. |
| `ArrowUp` | Moves keyboard focus to the previous visible task row on the canvas. |
| `Alt + ArrowUp` / `Alt + ArrowDown` | Reorders the focused task one position up or down within its stage. |
| `x` | Toggles completion (`Done` vs previous stage) on the focused task. |
| `Enter` | Opens the focused task in the right-hand task detail drawer. |
| `Escape` | Closes the open task detail drawer and restores the project details panel. |

## Responsive behavior

- **Canvas breakpoints**: at `WideBreakpoint` (`680px`) and above, the overview renders up to 4 stat columns and up to 5 milestone columns; below `680px`, stats wrap to 2 or 1 column and milestones wrap to 3, 2, or 1 column. Below `CompactBreakpoint` (`520px`), outer canvas padding tightens from `28px` / `24px` to `16px`.
- **Sidebar overlay**: below `840px`, the inline sidebar hides behind a header toggle and opens as a `244px` slide-over drawer (`CompactOverlayLeaf`).
- **Details panel overlay**: below `1080px`, the `288px` inline Team & Links panel hides and opens via the header details button as a slide-over drawer, while the task detail drawer (`312px`) overlays cleanly at any width.

## API reference

Public properties and callbacks on `ProjectBoard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultProject` | `string` | `"checkout"` | Initial active project ID selected when mounted. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override for testing or local control. |
| `OnTaskMove` | `Action<string, string>?` | `null` | Invoked when a task moves to a different workflow stage (`(taskId, newStage)`). |
| `OnReady` | `Action<ProjectBoard>?` | `null` | Invoked once when mounted for programmatic control or test inspection. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the outer screen root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveProjectId` | `string` | `"checkout"` (initial) | Read-only active project ID. |
| `ActiveView` | `string` | `"overview"` (initial) | Read-only active view (`"overview"`, `"tasks"`, `"activity"`, `"projects"`, `"my-tasks"`, `"inbox"`). |
| `SelectedMilestoneId` | `string?` | Computed | Read-only active milestone filter ID, or `null` when unfiltered. |
| `PersonFilterId` | `string?` | `null` | Read-only team member filter ID. |
| `SelectedTaskId` | `string?` | `null` | Read-only ID of the task open in the right-hand detail drawer. |
| `TaskScope` | `string` | `"all"` | Read-only task scope filter (`"all"`, `"mine"`, or `"week"`). |
| `ActivityFilter` | `string` | `"all"` | Read-only activity feed category (`"all"`, `"comments"`, `"updates"`, or `"work"`). |
| `Projects` | `IReadOnlyList<ProjectBoardProject>` | `DefaultProjects` (4 items) | Read-only list of projects in the workspace. |
| `Milestones` | `IReadOnlyList<ProjectBoardMilestone>` | `DefaultMilestones` (16 items) | Read-only list of milestones across projects. |
| `Tasks` | `IReadOnlyList<ProjectBoardTask>` | `DefaultTasks` (43 items) | Read-only list of tasks in the workspace. |
| `Activity` | `IReadOnlyList<ProjectBoardActivity>` | `DefaultActivity` (18 items) | Read-only list of activity and comment events. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics on KPI rings, milestone fills, and stage transitions. |
| `Reduced` | `1` | Reduced motion: quick transitions without spatial or spring animations. |
| `Off` | `2` | Immediate updates with all animations disabled. |

### `ProjectBoardPerson` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique team member identifier. |
| `Name` | `string` | `—` | Full name displayed in avatars, assignees, and activity rows. |
| `Role` | `string` | `—` | Member role subtitle shown in the Team panel. |

### `ProjectBoardLink` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Tool` | `string` | `—` | Source tool key (`"figma"`, `"github"`, or `"stripe"`). |
| `Label` | `string` | `—` | Primary link title in the project's Links list. |
| `Detail` | `string` | `—` | Secondary subtitle such as repository path or spec note. |
| `Url` | `string` | `—` | Target URL copied to clipboard on click. |

### `ProjectBoardProject` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique project identifier. |
| `Name` | `string` | `—` | Project display name shown in the sidebar and hero header. |
| `Tone` | `string` | `—` | Semantic accent color tone (`"teal"`, `"violet"`, `"sky"`, `"amber"`, etc.). |
| `LeadId` | `string` | `—` | Member ID of the project lead. |
| `Status` | `string` | `—` | Health status (`"On track"`, `"At risk"`, `"Off track"`, `"Paused"`, or `"Completed"`). |
| `StartDate` | `string` | `—` | ISO start date string (`YYYY-MM-DD`). |
| `EndDate` | `string` | `—` | ISO target end date string (`YYYY-MM-DD`). |
| `Summary` | `string` | `—` | Short project overview description displayed under the title. |
| `TeamIds` | `IReadOnlyList<string>` | `—` | List of member IDs assigned to the project. |
| `Links` | `IReadOnlyList<ProjectBoardLink>` | `—` | External tool links attached to the project. |

### `ProjectBoardMilestone` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique milestone identifier. |
| `ProjectId` | `string` | `—` | Owning project ID. |
| `Name` | `string` | `—` | Milestone label rendered on the interactive milestone track. |
| `Date` | `string` | `—` | ISO target date string (`YYYY-MM-DD`). |

### `ProjectBoardSubtask` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique subtask identifier. |
| `Label` | `string` | `—` | Checklist label displayed in the task detail drawer. |
| `Done` | `bool` | `—` | Completion state of the subtask. |

### `ProjectBoardTask` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Task key identifier (for example `"CHK-101"`). |
| `ProjectId` | `string` | `—` | Owning project ID. |
| `MilestoneId` | `string?` | `—` | Optional associated milestone ID. |
| `Title` | `string` | `—` | Task title shown in stage lists and editable in the drawer. |
| `Stage` | `string` | `—` | Workflow stage (`"Planned"`, `"In progress"`, `"Review"`, or `"Done"`). |
| `AssigneeId` | `string` | `—` | Assigned member ID. |
| `DueDate` | `string` | `—` | ISO due date string (`YYYY-MM-DD`). |
| `Priority` | `string` | `—` | Priority level (`"Urgent"`, `"High"`, `"Medium"`, or `"Low"`). |
| `Description` | `string?` | `null` | Optional task description editable in the drawer. |
| `Subtasks` | `IReadOnlyList<ProjectBoardSubtask>?` | `null` | Optional checklist subtasks belonging to the task. |

### `ProjectBoardActivity` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique activity event identifier. |
| `ProjectId` | `string` | `—` | Associated project ID. |
| `ActorId` | `string` | `—` | Member ID of the person who performed the action. |
| `Kind` | `string` | `—` | Event category (`"comment"`, `"status"`, `"task"`, `"work"`, etc.). |
| `Verb` | `string` | `—` | Short action verb phrase shown in the feed. |
| `TaskId` | `string?` | `null` | Optional associated task ID opened on row click. |
| `Target` | `string?` | `null` | Optional target label for non-task updates. |
| `Detail` | `string?` | `null` | Optional trailing detail (such as `"to Review"`). |
| `Tool` | `string?` | `null` | Optional external tool name (`"github"`, `"figma"`, etc.). |
| `Body` | `string?` | `null` | Optional comment body text. |
| `Day` | `string` | `"2026-11-12"` | ISO date string used to group feed entries by day. |
| `Time` | `string` | `"Just now"` | Human-readable time label. |
| `ForMe` | `bool` | `false` | Whether the event appears in the current user's `Inbox`. |
| `Read` | `bool` | `true` | Read state used for unread `Inbox` badge counts. |

## Related

- [Kanban board](/arc/kanban-board): Column-based Kanban screen with pointer-tilted card drag, swimlanes, and WIP limits.
- [Gantt timeline](/arc/gantt-timeline): Calendar roadmap screen with phase/team grouping and dependency conflict arrows.
- [Release readiness](/arc/release-readiness): Focused launch sign-off checklist and readiness indicator block.
- [Task breakdown](/arc/task-breakdown): Expandable parent-task and subtask breakdown block.

## Source

- `src/AwA.Arc.Blocks.Screens.Workspace/Screens/Projects/ProjectBoard.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
