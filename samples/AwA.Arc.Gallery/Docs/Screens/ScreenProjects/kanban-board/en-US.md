---
title: "Kanban board"
summary: "Full-page multi-project Kanban workspace with saved views, cycle progress tracking, faceted filters, swimlane grouping, WIP limits, pointer drag-and-drop with spring settle, quick add, and a slide-over issue details drawer."
---

<Demo name="Kanban board" />

## When to use

`KanbanBoard` is a complete issue-tracking screen for product and engineering teams managing work across ordered workflow stages. Cards are rendered on a single retained `DrawingSurface` with live column counts, work-in-progress (`WipLimit`) warning indicators, multi-facet filtering, optional swimlanes, inline quick-add composers, and a slide-over Peek Details Panel with subtasks, linked PRs/designs, and live comments.

- **Multi-project team workspaces**: pair a left sidebar of saved views (`All issues`, `My issues`, `High priority`, `Active cycle`) and colored project scopes with a live `Cycle` progress card.
- **Tactile drag-and-drop prioritization**: lift cards after a `5px` pointer move—tilting subtly with horizontal velocity—while dashed placeholders preview the target slot and spring settle places the card with zero VDOM rebuilds.
- **Work-in-progress guardrails**: attach `WipLimit` to active columns (`In Progress`, `Review`) so column wells tint warm amber and display live `count / limit` readouts as cards enter or leave.
- **Swimlane triage by facet**: switch `GroupBy` (`KanbanGroupBy`) between `None`, `Priority`, `Assignee`, and `Project` to inspect workload distribution across people or priority tiers.

## When not to use

- **Controlled Kanban primitive with custom `RenderCard` templates**: use [Kanban view](/arc/kanban-view) when you need `KanbanWipMode.Hard` enforcement, custom card rendering, and AOT-safe JSON layout serialization inside your own shell.
- **Milestone-driven project overview and portfolio screen**: use [Project board](/arc/project-board) when your workspace centers on project KPIs, milestone progress tracks, and stage-grouped task rows rather than column cards.
- **Date-span schedules with dependency arrows**: use [Gantt timeline](/arc/gantt-timeline) when tasks require start/end calendar bars and predecessor dependency checks.
- **Autonomous AI agent queues**: use [Agent tasks](/arc/agent-tasks) for monitoring `Queued`, `Running`, and `Needs you` agent workflows.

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

<KanbanBoard Title="Larkspur"
             CurrentUserId="emma"
             DefaultView="p-checkout"
             Columns="@_columns"
             People="@_people"
             Projects="@_projects"
             Labels="@_labels"
             Cycle="@_cycle"
             InitialCards="@_cards"
             OnCardsChange="@HandleCardsChanged" />

@code {
    readonly KanbanColumn[] _columns =
    [
        new("backlog", "Backlog", "backlog"),
        new("progress", "In Progress", "started", WipLimit: 4),
        new("review", "Review", "review", WipLimit: 3),
        new("done", "Done", "done"),
    ];

    readonly KanbanPerson[] _people =
    [
        new("emma", "Emma Collins", "Product designer"),
        new("marcus", "Marcus Johnson", "Frontend engineer"),
    ];

    readonly KanbanProject[] _projects =
    [
        new("checkout", "Checkout v3", "CHK", "teal"),
    ];

    readonly KanbanLabel[] _labels =
    [
        new("frontend", "Frontend", "sky"),
        new("bug", "Bug", "rose"),
    ];

    readonly KanbanCycle _cycle = new("Cycle 24", "Nov 9", "Nov 22", "Nov 12");

    readonly KanbanCardItem[] _cards =
    [
        new("CHK-101", "progress", "Implement one-click Apple Pay sheet", "emma", "high", ["frontend"], "checkout", Points: 5, Due: "Nov 14"),
        new("CHK-102", "review", "Audit receipt contrast in dark mode", "marcus", "medium", ["frontend"], "checkout", Points: 2),
    ];

    void HandleCardsChanged(IReadOnlyList<KanbanCardItem> cards) { }
}
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var board = new KanbanBoard
{
    Title = "Larkspur",
    CurrentUserId = "emma",
    DefaultView = "p-checkout",
    OnReady = kb => kb.SetGroupBy(KanbanGroupBy.Assignee),
    OnCardsChange = cards => PersistBoardSnapshot(cards),
};
```

### Anatomy and interactive regions

`KanbanBoard` is composed of isolated leaf components so interactions never rebuild the outer screen:

1. **Sidebar (`SidebarLeaf` / `CompactSidebarOverlayLeaf`)**: renders the workspace identity, saved views (`All issues`, `My issues`, `High priority`, `Active cycle`), project list with open-issue counts, and the interactive `Cycle` progress card (`[data-slot="arc-kanban-cycle-card"]`).
2. **Header and filter toolbar (`FilterToolbarLeaf`)**: includes the sidebar toggle, workspace breadcrumb, `SearchField` (`/` shortcut hint), `Priority` and `Labels` filter popovers, `Clear` button, `Group by` `SegmentedControl` (`None`, `Priority`, `Assignee`, `Project`), keyboard shortcuts modal trigger (`?`), and `New issue` button.
3. **Quick-add composer (`QuickAddComposerLeaf`)**: opens inline above the board when clicking any column's `+` icon, pressing `c`, or clicking `New issue`, appending new auto-numbered issues (such as `CHK-103`) directly into the target column.
4. **Retained board canvas (`[data-slot="arc-kanban-surface"]`)**: renders all columns, WIP badges, swimlane headers, priority bars, label pills, due-date badges, subtask progress counters, comment counts, and assignee avatars on a single `DrawingSurface`.
5. **Peek Details Panel (`PeekDrawerLeaf`)**: opens on card click or `Enter` with breadcrumb navigation, previous/next issue steppers, editable properties (status, priority, assignee, points, due date), interactive subtask checklist, linked PR/design artifacts, and a live comment composer.

### Programmatic control

Drive the board externally using `SetActiveView(viewId)`, `SetSearchQuery(query)`, `TogglePriorityFilter(priorityId)`, `ToggleLabelFilter(labelId)`, `ClearFilters()`, `SetGroupBy(groupBy)`, `SelectCard(cardId)`, `OpenComposer(columnId)`, `CreateCard(columnId, title)`, `MoveCardToColumn(cardId, targetColumnId, targetIndex)`, `MoveCardByDelta(cardId, columnDelta)`, `ToggleSubtask(cardId, subtaskId)`, `AddSubtask(cardId, text)`, `AddComment(cardId, text)`, `UpdateCard(...)`, `ToggleSidebar()`, and `ToggleShortcutsModal(...)`.

### Composition and shell properties

`KanbanBoard` merges `Class` onto the outer screen container (`arc-screen-kanban-board`) and forwards unmatched attributes through `Rest`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Card lift and velocity tilt**: dragging a pointer `5px` or more promotes a card into a floating overlay scaled to `1.025x` with dynamic horizontal tilt (clamped to `±4.5°`) driven by `ArcMotionPresets.Snappy`, while the static board replays from a cached `DisplayList` for smooth 60–120fps rendering.
- **Spring settle into slot**: releasing the card animates X/Y position, scale, and tilt back to level directly into the target dashed placeholder via `ArcMotionPresets.Responsive`.
- **Motion level compliance**: respects `ArcThemeManager.MotionLevel` and the local `MotionLevel` override—`Reduced` and `Off` skip floating tilt and spring flights and commit column moves immediately.

## Accessibility and keyboard

- **Live announcements**: a polite `role="status"` (`aria-live="polite"`, `aria-atomic="true"`) announcer (`[data-slot="arc-block-announcer"]`) reports view switches, filter clears, swimlane grouping changes, newly created issues, card moves, and posted comments.
- **Toolbar & drawer semantics**: navigation buttons expose `aria-current="page"`, filter triggers expose `aria-expanded` and `aria-pressed`, and icon-only controls include explicit `aria-label` descriptions (`Toggle sidebar`, `Keyboard shortcuts`, `Previous issue`, `Next issue`, `Close details`).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` / `ArrowUp` | Moves focus to the next or previous card inside the current column and swimlane. |
| `ArrowLeft` / `ArrowRight` | Moves focus horizontally to the adjacent column in the same swimlane. |
| `Enter` | Opens the focused card in the right-hand Peek Details Panel. |
| `c` | Opens the inline quick-add composer for the first column. |
| `?` | Toggles the keyboard shortcuts reference modal. |
| `Escape` | Cancels an active drag, closes the shortcuts modal or quick-add composer, or closes the details drawer. |

## Responsive behavior

- **Sidebar collapse**: below `900px`, the fixed left sidebar hides and `ToggleSidebar()` opens it as a `224px` slide-over drawer overlay with scrim; at `900px` and above, `ToggleSidebar()` collapses or expands the inline sidebar.
- **Adaptive column widths**: columns share available width evenly down to `224px`; between `660px` and narrower widths, the canvas fits up to 3 columns (`210px–260px`), 2 columns at `500px–659px`, or a single readable column (`surfaceWidth - 64px`) below `500px` with horizontal wheel scrolling.
- **Compact header metadata**: issue count summaries hide below `520px`, the `Group by` label hides below `1120px`, and the search field expands to full width below `560px`.

## API reference

Public properties and callbacks on `KanbanBoard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Larkspur"` | Workspace title displayed in the sidebar and breadcrumb root. |
| `Columns` | `IReadOnlyList<KanbanColumn>` | `DefaultColumns` (4 items) | Columns rendered left-to-right on the Kanban board. |
| `People` | `IReadOnlyList<KanbanPerson>` | `DefaultPeople` (8 items) | Team members available as assignees and comment authors. |
| `Projects` | `IReadOnlyList<KanbanProject>` | `DefaultProjects` (4 items) | Projects listed in the left sidebar. |
| `Labels` | `IReadOnlyList<KanbanLabel>` | `DefaultLabels` (6 items) | Label taxonomy available on cards and filter menus. |
| `InitialCards` | `IReadOnlyList<KanbanCardItem>?` | `null` | Optional initial card list; when `null`, loads the built-in multi-project dataset. |
| `Cycle` | `KanbanCycle` | `DefaultCycle` | Active sprint/cycle descriptor shown in the sidebar Cycle Progress card. |
| `DefaultView` | `string` | `"p-checkout"` | Initial sidebar view ID (`"p-checkout"`, `"all"`, `"my"`, `"high"`, `"cycle"`). |
| `CurrentUserId` | `string` | `"emma"` | Current signed-in user ID used by "My issues" and activity logging. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override for testing or local control. |
| `OnReady` | `Action<KanbanBoard>?` | `null` | Invoked once on mount for programmatic control or test inspection. |
| `OnCardsChange` | `Action<IReadOnlyList<KanbanCardItem>>?` | `null` | Invoked whenever cards are moved, created, edited, commented on, or toggled. |
| `Class` | `string?` | `null` | Additional utility classes merged onto the outer screen container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveView` | `string` | `"p-checkout"` (initial) | Read-only active sidebar view ID. |
| `GroupBy` | `KanbanGroupBy` | `KanbanGroupBy.None` | Read-only horizontal swimlane grouping mode. |
| `SearchQuery` | `string` | `""` | Read-only text filter query applied to card titles, IDs, and labels. |
| `SelectedCardId` | `string?` | `null` | Read-only ID of the card currently shown in the Peek Details Panel. |
| `IsDragging` | `bool` | `false` | Read-only flag indicating whether a pointer drag session is active. |
| `IsShortcutsOpen` | `bool` | `false` | Read-only open state of the keyboard shortcuts modal. |
| `ComposerColumnId` | `string?` | `null` | Read-only target column ID when the quick-add composer is open. |
| `Cards` | `IReadOnlyList<KanbanCardItem>` | Computed | Read-only full list of cards in the workspace. |
| `VisibleCards` | `IReadOnlyList<KanbanCardItem>` | Computed | Read-only filtered list of cards currently visible in the active view. |
| `HasActiveFilters` | `bool` | `false` | Read-only flag indicating whether search, priority, or label filters are active. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, drag tilt, and settle transitions. |
| `Reduced` | `1` | Reduced motion: quick fades without spatial flights or drag tilt. |
| `Off` | `2` | Immediate updates with all animations disabled. |

### `KanbanGroupBy` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Flat single-row board with no horizontal swimlanes. |
| `Priority` | `1` | Groups cards into horizontal swimlanes by issue priority (`Urgent`, `High`, `Medium`, `Low`, `No priority`). |
| `Assignee` | `2` | Groups cards into horizontal swimlanes by assigned team member. |
| `Project` | `3` | Groups cards into horizontal swimlanes by project. |

### `KanbanColumn` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique column identifier referenced by `KanbanCardItem.ColumnId`. |
| `Name` | `string` | `—` | Column heading displayed above the card well. |
| `Kind` | `string` | `"started"` | Stage glyph kind (`"backlog"`, `"started"`, `"review"`, or `"done"`). |
| `WipLimit` | `int?` | `null` | Optional maximum card count before the column well triggers an over-limit warning. |

### `KanbanPerson` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique member identifier referenced by `AssigneeId` and `CurrentUserId`. |
| `Name` | `string` | `—` | Display name used for avatars, swimlane headers, and assignee pickers. |
| `Role` | `string` | `""` | Job title or role shown in tooltips and detail panels. |

### `KanbanProject` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique project identifier referenced by `KanbanCardItem.ProjectId`. |
| `Name` | `string` | `—` | Project title displayed in the sidebar and issue breadcrumbs. |
| `Key` | `string` | `—` | Short uppercase prefix (for example `"CHK"`) used when auto-numbering new issues. |
| `Tone` | `string` | `—` | Semantic color name (`"teal"`, `"violet"`, `"sky"`, `"amber"`, etc.) for the project dot. |

### `KanbanLabel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique label identifier referenced by `KanbanCardItem.Labels`. |
| `Name` | `string` | `—` | Human-readable label pill text. |
| `Tone` | `string` | `—` | Semantic color name for the label indicator dot and pill tint. |

### `KanbanCycle` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Cycle or sprint title displayed in the sidebar progress card. |
| `Start` | `string` | `—` | Cycle start date label (for example `"Nov 9"`). |
| `End` | `string` | `—` | Cycle end date label used to compute remaining days. |
| `Today` | `string` | `—` | Current date label inside the cycle window. |

### `KanbanCardItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Issue key identifier (for example `"CHK-101"`). |
| `ColumnId` | `string` | `—` | Current column ID where the card appears. |
| `Title` | `string` | `—` | Issue title displayed on the card and in the peek drawer. |
| `AssigneeId` | `string` | `—` | Assigned member ID from `People`. |
| `Priority` | `string` | `—` | Priority ID (`"urgent"`, `"high"`, `"medium"`, `"low"`, or `"none"`). |
| `Labels` | `IReadOnlyList<string>` | `—` | List of label IDs matching entries in `Labels`. |
| `ProjectId` | `string` | `—` | Owning project ID matching an entry in `Projects`. |
| `Points` | `int` | `3` | Story-point estimate used in cycle progress totals. |
| `Due` | `string?` | `null` | Optional short due date label (for example `"Nov 14"`). |
| `CommentCount` | `int` | `0` | Number of comments displayed on the card footer. |
| `Description` | `string?` | `null` | Detailed issue description editable inside the Peek Details Panel. |
| `Subtasks` | `IReadOnlyList<KanbanSubtask>?` | `null` | Optional checklist of sub-issues rendered on the card and in the drawer. |
| `Links` | `IReadOnlyList<KanbanLink>?` | `null` | Optional linked pull requests or design files shown in the drawer. |

### `KanbanSubtask` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique subtask identifier within the card. |
| `Text` | `string` | `—` | Subtask checklist description. |
| `Done` | `bool` | `—` | Completion state toggled via the drawer checklist. |

### `KanbanLink` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `string` | `—` | Linked artifact type (for example `"pr"` or `"figma"`). |
| `Title` | `string` | `—` | Primary link title shown in the drawer's Links section. |
| `Detail` | `string?` | `null` | Optional branch, file, or summary subtitle. |
| `State` | `string?` | `null` | Optional badge state such as `"Open"` or `"Merged"`. |

### `KanbanActivity` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique activity entry identifier. |
| `PersonId` | `string` | `—` | ID of the team member who triggered the event or wrote the comment. |
| `Kind` | `string` | `—` | Entry kind (`"event"` for audit entries or `"comment"` for user comments). |
| `Text` | `string` | `—` | Comment body or audit action description. |
| `At` | `string` | `—` | Short timestamp string shown alongside the entry. |

## Related

- [Kanban view](/arc/kanban-view): Controlled `AwAUI.Arc.Planning` primitive with soft/hard WIP limits, custom `RenderCard` templates, and JSON layout snapshots.
- [Project board](/arc/project-board): Multi-project overview screen with KPI stat cards, milestone tracks, and collapsible stage-grouped tasks.
- [Gantt timeline](/arc/gantt-timeline): Calendar roadmap screen with drag-to-reschedule bars and dependency conflict arrows.
- [Reorderable list](/arc/reorderable-list): Lightweight single-column drag-and-drop list primitive.

## Source

- `src/AwA.Arc.Blocks.Screens.Workspace/Screens/Projects/KanbanBoard.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
