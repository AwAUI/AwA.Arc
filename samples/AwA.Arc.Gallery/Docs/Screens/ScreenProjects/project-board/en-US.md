---
title: "Project board"
summary: "A compact sprint board: arrow buttons step each card to the next or previous stage and it flies to its new column, under a sprint line, the team and an All work / My work switch."
---

<Demo name="Project board" />

## When to use

`ProjectBoard` — A compact sprint board: arrow buttons step each card to the next or previous stage and it flies to its new column, under a sprint line, the team and an All work / My work switch.

- Use when you need a compact sprint board: arrow buttons step each card to the next or previous stage and it flies to its new column, under a sprint line, the team and an All work / My work switch.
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

`ProjectBoard` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Full-page Project Overview workspace screen (1:1 port of official `uiarc.dev/components/screens/project-board`): Features the Tidewater multi-project sidebar with colored project icons and progress rings, top view tabs (`Overview`, `Tasks`, `Activity`, `Projects`), project status switcher, team avatar filter, a single retained 60fps DrawingSurface rendering animated stat cards with circular progress ring, interactive milestone track with proportional spring fill bars, collapsible stage-grouped task list with pointer drag-to-reorder / move across stages and zero-rebuild stage toggles, activity feed, portfolio directory, and an isolated right task detail / team panel leaf.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-atomic`, `aria-current`, `aria-live`, `aria-pressed`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: Full-page Project Overview workspace screen (1:1 port of official `uiarc.dev/components/screens/project-board`): Features the Tidewater multi-project sidebar with colored project icons and progress rings, top view tabs (`Overview`, `Tasks`, `Activity`, `Projects`), project status switcher, team avatar filter, a single retained 60fps DrawingSurface rendering animated stat cards with circular progress ring, interactive milestone track with proportional spring fill bars, collapsible stage-grouped task list with pointer drag-to-reorder / move across stages and zero-rebuild stage toggles, activity feed, portfolio directory, and an isolated right task detail / team panel leaf.
- **Performance**: Full-page Project Overview workspace screen (1:1 port of official `uiarc.dev/components/screens/project-board`): Features the Tidewater multi-project sidebar with colored project icons and progress rings, top view tabs (`Overview`, `Tasks`, `Activity`, `Projects`), project status switcher, team avatar filter, a single retained 60fps DrawingSurface rendering animated stat cards with circular progress ring, interactive milestone track with proportional spring fill bars, collapsible stage-grouped task list with pointer drag-to-reorder / move across stages and zero-rebuild stage toggles, activity feed, portfolio directory, and an isolated right task detail / team panel leaf.

## API reference

Public properties and callbacks on `ProjectBoard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultProject` | `string` | `"checkout"` | Initial active project ID (defaults to `"checkout"`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override for testing or local control. |
| `OnReady` | `Action<ProjectBoard>?` | `null` | Invoked once when mounted for programmatic control or test inspection. |
| `OnTaskMove` | `Action<string, string>?` | `null` | Invoked when a task moves to a different workflow stage (`(taskId, newStage)`). |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the outer screen root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveProjectId` | `string` | `not extracted` | Read-only active project id state exposed by the component. |
| `ActiveView` | `string` | `not extracted` | Read-only active view state exposed by the component. |
| `Activity` | `IReadOnlyList<ProjectBoardActivity>` | `not extracted` | Read-only activity state exposed by the component. |
| `ActivityFilter` | `string` | `not extracted` | Read-only activity filter state exposed by the component. |
| `Milestones` | `IReadOnlyList<ProjectBoardMilestone>` | `not extracted` | Read-only milestones state exposed by the component. |
| `PersonFilterId` | `string?` | `not extracted` | Read-only person filter id state exposed by the component. |
| `Projects` | `IReadOnlyList<ProjectBoardProject>` | `not extracted` | Read-only projects state exposed by the component. |
| `SelectedMilestoneId` | `string?` | `not extracted` | Read-only selected milestone id state exposed by the component. |
| `SelectedTaskId` | `string?` | `not extracted` | Read-only selected task id state exposed by the component. |
| `TaskScope` | `string` | `not extracted` | Read-only task scope state exposed by the component. |
| `Tasks` | `IReadOnlyList<ProjectBoardTask>` | `not extracted` | Read-only tasks state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ProjectBoardActivity` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `ProjectId` | `string` | `—` | Text data supplied by the consuming application. |
| `ActorId` | `string` | `—` | Text data supplied by the consuming application. |
| `Kind` | `string` | `—` | Text data supplied by the consuming application. |
| `Verb` | `string` | `—` | Text data supplied by the consuming application. |
| `TaskId` | `string?` | `—` | Text data supplied by the consuming application. |
| `Target` | `string?` | `—` | Text data supplied by the consuming application. |
| `Detail` | `string?` | `—` | Text data supplied by the consuming application. |
| `Tool` | `string?` | `—` | Text data supplied by the consuming application. |
| `Body` | `string?` | `—` | Text data supplied by the consuming application. |
| `Day` | `string` | `—` | Text data supplied by the consuming application. |
| `Time` | `string` | `—` | Text data supplied by the consuming application. |
| `ForMe` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Read` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `ProjectBoardLink` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Tool` | `string` | `—` | Text data supplied by the consuming application. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Detail` | `string` | `—` | Text data supplied by the consuming application. |
| `Url` | `string` | `—` | Text data supplied by the consuming application. |

### `ProjectBoardMilestone` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `ProjectId` | `string` | `—` | Text data supplied by the consuming application. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Date` | `string` | `—` | Text data supplied by the consuming application. |

### `ProjectBoardProject` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Tone` | `string` | `—` | Text data supplied by the consuming application. |
| `LeadId` | `string` | `—` | Text data supplied by the consuming application. |
| `Status` | `string` | `—` | Text data supplied by the consuming application. |
| `StartDate` | `string` | `—` | Text data supplied by the consuming application. |
| `EndDate` | `string` | `—` | Text data supplied by the consuming application. |
| `Summary` | `string` | `—` | Text data supplied by the consuming application. |
| `TeamIds` | `IReadOnlyList<string>` | `—` | Collection data supplied by the consuming application. |
| `Links` | `IReadOnlyList<ProjectBoardLink>` | `—` | Collection data supplied by the consuming application. |

### `ProjectBoardSubtask` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Done` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `ProjectBoardTask` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `ProjectId` | `string` | `—` | Text data supplied by the consuming application. |
| `MilestoneId` | `string?` | `—` | Text data supplied by the consuming application. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Stage` | `string` | `—` | Text data supplied by the consuming application. |
| `AssigneeId` | `string` | `—` | Text data supplied by the consuming application. |
| `DueDate` | `string` | `—` | Text data supplied by the consuming application. |
| `Priority` | `string` | `—` | Text data supplied by the consuming application. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `Subtasks` | `IReadOnlyList<ProjectBoardSubtask>?` | `—` | Collection data supplied by the consuming application. |

## Related

- [Kanban board](/arc/kanban-board): A team board whose cards lift, tilt with the pointer and spring into the slot that opens for them, with swimlanes by person, live work-in-progress limits, quick add and a details drawer.
- [Gantt timeline](/arc/gantt-timeline): A project timeline of phases and tasks on a calendar: drag bars to move or resize them, dependency arrows that turn red on conflicts, day, week and month zoom, folding phases and undo.

## Source

- `src/AwA.Arc.Blocks.Screens.Workspace/Screens/Projects/ProjectBoard.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
