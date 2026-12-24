---
title: "Kanban board"
summary: "A team board whose cards lift, tilt with the pointer and spring into the slot that opens for them, with swimlanes by person, live work-in-progress limits, quick add and a details drawer."
---

<Demo name="Kanban board" />

## When to use

`KanbanBoard` — A team board whose cards lift, tilt with the pointer and spring into the slot that opens for them, with swimlanes by person, live work-in-progress limits, quick add and a details drawer.

- Use when you need a team board whose cards lift, tilt with the pointer and spring into the slot that opens for them, with swimlanes by person, live work-in-progress limits, quick add and a details drawer.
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

`KanbanBoard` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- A team board whose cards lift, tilt with the pointer and spring into the slot that opens for them, with swimlanes by person, live work-in-progress limits, quick add and a details drawer.
- Full-page Kanban board screen (1:1 port of official `uiarc.dev/components/screens/kanban-board`): Features a responsive project & saved-views sidebar with live Cycle Progress card, multi-facet filter toolbar (search, priority, labels, Group by swimlanes, keyboard shortcuts), a single retained 60fps DrawingSurface rendering all columns, WIP limit indicators, crisp vector cards with cached TextLayouts, pointer drag-and-drop with floating tilted overlay card, dashed drop placeholders and spring settle with zero VDOM rebuilds, inline column quick-add composer, keyboard navigation, and an isolated slide-over Peek Details Panel with subtasks, linked items, and live activity/comment composer.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Full-page Kanban board screen (1:1 port of official `uiarc.dev/components/screens/kanban-board`): Features a responsive project & saved-views sidebar with live Cycle Progress card, multi-facet filter toolbar (search, priority, labels, Group by swimlanes, keyboard shortcuts), a single retained 60fps DrawingSurface rendering all columns, WIP limit indicators, crisp vector cards with cached TextLayouts, pointer drag-and-drop with floating tilted overlay card, dashed drop placeholders and spring settle with zero VDOM rebuilds, inline column quick-add composer, keyboard navigation, and an isolated slide-over Peek Details Panel with subtasks, linked items, and live activity/comment composer.
- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-atomic`, `aria-current`, `aria-expanded`, `aria-label`, `aria-live`, `aria-pressed`.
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

- **Responsive**: A team board whose cards lift, tilt with the pointer and spring into the slot that opens for them, with swimlanes by person, live work-in-progress limits, quick add and a details drawer.
- **Responsive**: Full-page Kanban board screen (1:1 port of official `uiarc.dev/components/screens/kanban-board`): Features a responsive project & saved-views sidebar with live Cycle Progress card, multi-facet filter toolbar (search, priority, labels, Group by swimlanes, keyboard shortcuts), a single retained 60fps DrawingSurface rendering all columns, WIP limit indicators, crisp vector cards with cached TextLayouts, pointer drag-and-drop with floating tilted overlay card, dashed drop placeholders and spring settle with zero VDOM rebuilds, inline column quick-add composer, keyboard navigation, and an isolated slide-over Peek Details Panel with subtasks, linked items, and live activity/comment composer.
- **Performance**: Full-page Kanban board screen (1:1 port of official `uiarc.dev/components/screens/kanban-board`): Features a responsive project & saved-views sidebar with live Cycle Progress card, multi-facet filter toolbar (search, priority, labels, Group by swimlanes, keyboard shortcuts), a single retained 60fps DrawingSurface rendering all columns, WIP limit indicators, crisp vector cards with cached TextLayouts, pointer drag-and-drop with floating tilted overlay card, dashed drop placeholders and spring settle with zero VDOM rebuilds, inline column quick-add composer, keyboard navigation, and an isolated slide-over Peek Details Panel with subtasks, linked items, and live activity/comment composer.

## API reference

Public properties and callbacks on `KanbanBoard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CurrentUserId` | `string` | `"emma"` | Current signed-in user ID (used by "My issues" and activity log). |
| `Cycle` | `KanbanCycle` | `KanbanCycle` | Active sprint/cycle descriptor shown in the sidebar Cycle Progress card. |
| `DefaultView` | `string` | `"p-checkout"` | Initial sidebar view ID (`"p-checkout"`, `"all"`, `"my"`, `"high"`, `"cycle"`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override for testing or local control. |
| `Title` | `string` | `"Larkspur"` | Workspace title displayed in the sidebar and breadcrumb root. |
| `Columns` | `IReadOnlyList<KanbanColumn>` | `4 items` | Columns rendered left-to-right on the Kanban board. |
| `InitialCards` | `IReadOnlyList<KanbanCardItem>?` | `null` | Optional initial card list; when null, loads the rich official multi-project dataset. |
| `Labels` | `IReadOnlyList<KanbanLabel>` | `6 items` | Label taxonomy available on cards and filter menus. |
| `People` | `IReadOnlyList<KanbanPerson>` | `8 items` | Team members available as assignees and comment authors. |
| `Projects` | `IReadOnlyList<KanbanProject>` | `4 items` | Projects listed in the left sidebar. |
| `OnCardsChange` | `Action<IReadOnlyList<KanbanCardItem>>?` | `null` | Invoked whenever the card collection changes. |
| `OnReady` | `Action<KanbanBoard>?` | `null` | Invoked once on mount for programmatic control or test inspection. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the outer screen container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveView` | `string` | `not extracted` | Read-only active view state exposed by the component. |
| `Cards` | `IReadOnlyList<KanbanCardItem>` | `not extracted` | Read-only cards state exposed by the component. |
| `ComposerColumnId` | `string?` | `not extracted` | Read-only composer column id state exposed by the component. |
| `GroupBy` | `KanbanGroupBy` | `not extracted` | Read-only group by state exposed by the component. |
| `HasActiveFilters` | `bool` | `not extracted` | Read-only has active filters state exposed by the component. |
| `IsDragging` | `bool` | `not extracted` | Read-only is dragging state exposed by the component. |
| `IsShortcutsOpen` | `bool` | `not extracted` | Read-only is shortcuts open state exposed by the component. |
| `SearchQuery` | `string` | `not extracted` | Read-only search query state exposed by the component. |
| `SelectedCardId` | `string?` | `not extracted` | Read-only selected card id state exposed by the component. |
| `VisibleCards` | `IReadOnlyList<KanbanCardItem>` | `not extracted` | Read-only visible cards state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `KanbanCardItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `ColumnId` | `string` | `—` | Text data supplied by the consuming application. |
| `Title` | `string` | `—` | Workspace title displayed in the sidebar and breadcrumb root. |
| `AssigneeId` | `string` | `—` | Text data supplied by the consuming application. |
| `Priority` | `string` | `—` | Text data supplied by the consuming application. |
| `Labels` | `IReadOnlyList<string>` | `—` | Label taxonomy available on cards and filter menus. |
| `ProjectId` | `string` | `—` | Text data supplied by the consuming application. |
| `Points` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Due` | `string?` | `—` | Text data supplied by the consuming application. |
| `CommentCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `Subtasks` | `IReadOnlyList<KanbanSubtask>?` | `—` | Collection data supplied by the consuming application. |
| `Links` | `IReadOnlyList<KanbanLink>?` | `—` | Collection data supplied by the consuming application. |

### `KanbanColumn` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Kind` | `string` | `—` | Text data supplied by the consuming application. |
| `WipLimit` | `int?` | `—` | Structured data supplied by the consuming application. |

### `KanbanCycle` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Start` | `string` | `—` | Text data supplied by the consuming application. |
| `End` | `string` | `—` | Text data supplied by the consuming application. |
| `Today` | `string` | `—` | Text data supplied by the consuming application. |

### `KanbanGroupBy` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` |  |
| `Priority` | `1` |  |
| `Assignee` | `2` |  |
| `Project` | `3` |  |

### `KanbanLabel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Tone` | `string` | `—` | Text data supplied by the consuming application. |

### `KanbanLink` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `string` | `—` | Text data supplied by the consuming application. |
| `Title` | `string` | `—` | Workspace title displayed in the sidebar and breadcrumb root. |
| `Detail` | `string?` | `—` | Text data supplied by the consuming application. |
| `State` | `string?` | `—` | Text data supplied by the consuming application. |

### `KanbanPerson` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Role` | `string` | `—` | Text data supplied by the consuming application. |

### `KanbanProject` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `Tone` | `string` | `—` | Text data supplied by the consuming application. |

### `KanbanSubtask` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |
| `Done` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Project board](/arc/project-board): A compact sprint board: arrow buttons step each card to the next or previous stage and it flies to its new column, under a sprint line, the team and an All work / My work switch.
- [Gantt timeline](/arc/gantt-timeline): A project timeline of phases and tasks on a calendar: drag bars to move or resize them, dependency arrows that turn red on conflicts, day, week and month zoom, folding phases and undo.

## Source

- `src/AwA.Arc.Blocks.Screens.Workspace/Screens/Projects/KanbanBoard.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
