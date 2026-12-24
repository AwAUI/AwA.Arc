---
title: "Gantt timeline"
summary: "A project timeline of phases and tasks on a calendar: drag bars to move or resize them, dependency arrows that turn red on conflicts, day, week and month zoom, folding phases and undo."
---

<Demo name="Gantt timeline" />

## When to use

`GanttTimeline` — A project timeline of phases and tasks on a calendar: drag bars to move or resize them, dependency arrows that turn red on conflicts, day, week and month zoom, folding phases and undo.

- Use when you need a project timeline of phases and tasks on a calendar: drag bars to move or resize them, dependency arrows that turn red on conflicts, day, week and month zoom, folding phases and undo.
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
AwA.Arc.Blocks.ArcBlocksScreensWorkspaceControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`GanttTimeline` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Full-page interactive Gantt timeline screen (1:1 port of official `uiarc.dev/components/screens/gantt-timeline`): Features Timeline / List / Activity view switching, search filter, Phase / Team / Owner grouping, Day / Week / Month spring zoom, Today jump, dependency conflict detection, Undo/Reset, a single retained 60fps DrawingSurface with pinned task-name tree, two-tier time header, weekend shading, Today indicator pill, collapsible group summary bars, vector orthogonal dependency arrows, diamond milestones, real pointer drag-to-reschedule and edge drag-to-resize with snap ghost and live tooltip, plus an isolated right-hand Task Details / Project Health panel — all with zero per-frame VDOM rebuilds and zero idle timers.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-atomic`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Responsive**: A project timeline of phases and tasks on a calendar: drag bars to move or resize them, dependency arrows that turn red on conflicts, day, week and month zoom, folding phases and undo.
- **Responsive**: Full-page interactive Gantt timeline screen (1:1 port of official `uiarc.dev/components/screens/gantt-timeline`): Features Timeline / List / Activity view switching, search filter, Phase / Team / Owner grouping, Day / Week / Month spring zoom, Today jump, dependency conflict detection, Undo/Reset, a single retained 60fps DrawingSurface with pinned task-name tree, two-tier time header, weekend shading, Today indicator pill, collapsible group summary bars, vector orthogonal dependency arrows, diamond milestones, real pointer drag-to-reschedule and edge drag-to-resize with snap ghost and live tooltip, plus an isolated right-hand Task Details / Project Health panel — all with zero per-frame VDOM rebuilds and zero idle timers.
- **Performance**: Full-page interactive Gantt timeline screen (1:1 port of official `uiarc.dev/components/screens/gantt-timeline`): Features Timeline / List / Activity view switching, search filter, Phase / Team / Owner grouping, Day / Week / Month spring zoom, Today jump, dependency conflict detection, Undo/Reset, a single retained 60fps DrawingSurface with pinned task-name tree, two-tier time header, weekend shading, Today indicator pill, collapsible group summary bars, vector orthogonal dependency arrows, diamond milestones, real pointer drag-to-reschedule and edge drag-to-resize with snap ghost and live tooltip, plus an isolated right-hand Task Details / Project Health panel — all with zero per-frame VDOM rebuilds and zero idle timers.

## API reference

Public properties and callbacks on `GanttTimeline`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultGrouping` | `string` | `"phase"` | Initial row grouping (`"phase"`, `"team"`, or `"owner"`). |
| `DefaultZoom` | `string` | `"week"` | Initial zoom level (`"day"`, `"week"`, or `"month"`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override for testing or local control. |
| `Title` | `string` | `"Atlas 4.0"` | Project title shown in header and summary panel. |
| `Today` | `DateTime` | `DateTime` | Reference "today" date in UTC (defaults to 2026-11-12 matching official dataset). |
| `Workspace` | `string` | `"Waypoint"` | Workspace label shown in the top breadcrumb. |
| `DefaultCollapsed` | `IReadOnlyList<string>` | `1 items` | Initial collapsed lane IDs (defaults to `["discovery"]`). |
| `Phases` | `IReadOnlyList<GanttPhase>` | `4 items` | Phases used when grouping rows by phase. |
| `Tasks` | `IReadOnlyList<GanttTaskItem>` | `18 items` | Initial task and milestone items. |
| `Teams` | `IReadOnlyList<GanttTeam>` | `4 items` | Teams with OKLCH color tones. |
| `Updates` | `IReadOnlyList<GanttActivityUpdate>` | `8 items` | Initial activity updates. |
| `OnReady` | `Action<GanttTimeline>?` | `null` | Invoked once when mounted for programmatic control or test inspection. |
| `OnTasksChange` | `Action<IReadOnlyList<GanttTaskItem>>?` | `null` | Invoked whenever the schedule is mutated. |
| `OnZoomChange` | `Action<string>?` | `null` | Invoked whenever the zoom level changes. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the outer screen root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveGrouping` | `string` | `not extracted` | Read-only active grouping state exposed by the component. |
| `ActiveView` | `string` | `not extracted` | Read-only active view state exposed by the component. |
| `ActiveZoom` | `string` | `not extracted` | Read-only active zoom state exposed by the component. |
| `CollapsedLanes` | `IReadOnlySet<string>` | `not extracted` | Read-only collapsed lanes state exposed by the component. |
| `ConflictCount` | `int` | `not extracted` | Read-only conflict count state exposed by the component. |
| `CurrentTasks` | `IReadOnlyList<GanttTaskItem>` | `not extracted` | Read-only current tasks state exposed by the component. |
| `IsDetailsPanelOpen` | `bool` | `not extracted` | Read-only is details panel open state exposed by the component. |
| `OverallCompletion` | `double` | `not extracted` | Read-only overall completion state exposed by the component. |
| `SearchQuery` | `string` | `not extracted` | Read-only search query state exposed by the component. |
| `SelectedTaskId` | `string?` | `not extracted` | Read-only selected task id state exposed by the component. |
| `UndoCount` | `int` | `not extracted` | Read-only undo count state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `BlockStatusTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Neutral` | `0` |  |
| `Accent` | `1` |  |
| `Success` | `2` |  |
| `Warning` | `3` |  |
| `Danger` | `4` |  |

### `GanttActivityUpdate` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Person` | `string` | `—` | Text data supplied by the consuming application. |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |
| `TaskId` | `string?` | `—` | Text data supplied by the consuming application. |
| `At` | `string` | `—` | Text data supplied by the consuming application. |

### `GanttPhase` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |

### `GanttTaskItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `PhaseId` | `string` | `—` | Text data supplied by the consuming application. |
| `Title` | `string` | `—` | Project title shown in header and summary panel. |
| `Owner` | `string` | `—` | Text data supplied by the consuming application. |
| `StartDay` | `int` | `—` | Numeric value supplied by the consuming application. |
| `DurationDays` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Tone` | `BlockStatusTone` | `—` | Structured data supplied by the consuming application. |
| `DependsOnId` | `string?` | `—` | Text data supplied by the consuming application. |
| `Progress` | `double` | `—` | Numeric value supplied by the consuming application. |
| `IsMilestone` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `TeamId` | `string?` | `—` | Text data supplied by the consuming application. |
| `DependsOn` | `IReadOnlyList<string>?` | `—` | Collection data supplied by the consuming application. |
| `Links` | `IReadOnlyList<GanttTaskLink>?` | `—` | Collection data supplied by the consuming application. |

### `GanttTaskLink` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `string` | `—` | Text data supplied by the consuming application. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Detail` | `string?` | `—` | Text data supplied by the consuming application. |
| `Url` | `string?` | `—` | Text data supplied by the consuming application. |

### `GanttTeam` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Tone` | `string` | `—` | Text data supplied by the consuming application. |

## Related

- [Kanban board](/arc/kanban-board): A team board whose cards lift, tilt with the pointer and spring into the slot that opens for them, with swimlanes by person, live work-in-progress limits, quick add and a details drawer.
- [Project board](/arc/project-board): A compact sprint board: arrow buttons step each card to the next or previous stage and it flies to its new column, under a sprint line, the team and an All work / My work switch.

## Source

- `src/AwA.Arc.Blocks.Screens.Workspace/Screens/Projects/GanttTimeline.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
