---
title: "Kanban view"
summary: "Controlled multi-column and swimlane Kanban board featuring soft/hard WIP limits, custom card templates, pointer and keyboard drag/reorder, and AOT-safe JSON layout persistence."
---

<Demo name="Kanban board with WIP limits" />

## When to use

`KanbanView` renders a structured column-and-swimlane workflow board with explicit work-in-progress (WIP) enforcement, custom card rendering (`RenderCard`), pointer drag-and-drop, accessible keyboard pick-and-drop (`Space` + Arrow keys or `Alt+Arrow`), and source-generated JSON layout persistence (`KanbanLayoutSerializer`).

- **Engineering sprint & delivery boards**: enforce `KanbanWipMode.Hard` on active development columns to block overloaded transitions and `KanbanWipMode.Soft` on review stages to surface warning borders and toast alerts.
- **Cross-team or priority-tiered swimlanes**: partition columns horizontally with `Swimlanes` (`KanbanSwimlaneDef`) so urgent incidents, backend tasks, and frontend work can be collapsed or tracked independently.
- **Domain-specific card layouts**: use `KanbanCard.Create<T>(..., payload)` and `RenderCard` to render strongly typed issue priorities, avatars, or SLA timers without boxing gymnastics.
- **Persisted board order & collapsed state**: capture column order, per-swimlane card order, and collapsed lane states via `SerializeLayoutJson()` and restore them via `ApplyLayoutJson()`.

## When not to use

- **Pre-populated project sprint demo block with built-in filters**: use [Kanban board](/arc/kanban-board) or [Project board](/arc/project-board) when you want a ready-made composite block with preset filters rather than a controlled `AwAUI.Arc.Planning` primitive.
- **AI agent status lanes (`Queued`, `Running`, `Needs you`, `Done`)**: use [Agent tasks](/arc/agent-tasks) for agent monitoring and unblocking inspectors.
- **Time-scaled dependency planning**: use [Gantt chart](/arc/gantt-chart) when tasks span calendar start/end dates with WBS rollups and critical-path links.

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

<KanbanView Columns="@_columns"
            Swimlanes="@_swimlanes"
            Cards="@_cards"
            OnCardMove="@HandleCardMove"
            OnWipLimitExceeded="@HandleWipExceeded" />

@code {
    readonly KanbanColumnDef[] _columns =
    [
        new("todo", "To Do", WipMode: KanbanWipMode.None),
        new("doing", "In Progress", WipLimit: 2, WipMode: KanbanWipMode.Hard),
        new("review", "Review", WipLimit: 1, WipMode: KanbanWipMode.Soft),
        new("done", "Done"),
    ];

    readonly KanbanSwimlaneDef[] _swimlanes =
    [
        new("platform", "Platform"),
        new("ui", "Design System"),
    ];

    readonly KanbanCard[] _cards =
    [
        new("c1", "todo", "Audit AOT warnings", SwimlaneId: "platform", Order: 0),
        new("c2", "doing", "Ship Gallery pages", SwimlaneId: "ui", Order: 0),
        new("c3", "review", "Verify localization", SwimlaneId: "ui", Order: 0),
    ];

    void HandleCardMove(KanbanCardMoveEvent e) { }
    void HandleWipExceeded(KanbanWipViolationEvent e) { }
}
```

### Programmatic C# usage

```csharp
using AwA.Arc.Planning;
using AwAUI.UI;

public sealed record SprintIssue(string Key, string Assignee, int Points);

var board = new KanbanView
{
    Columns =
    [
        new("backlog", "Backlog"),
        new("active", "Active", WipLimit: 3, WipMode: KanbanWipMode.Hard),
        new("done", "Done"),
    ],
    Cards =
    [
        KanbanCard.Create("i1", "active", "Implement WIP guard", new SprintIssue("ARC-104", "Alice", 3)),
    ],
    RenderCard = ctx =>
    {
        var issue = ctx.Card.GetPayload<SprintIssue>();
        return new Div
        {
            Class = "flex flex-col gap-1",
            Children =
            [
                new Text($"{issue?.Key} · {ctx.Card.Title}") { Class = "text-xs font-semibold text-foreground" },
                new Text($"{issue?.Assignee} ({issue?.Points} pts)") { Class = "text-[11px] text-secondary" },
            ],
        };
    },
    OnLayoutChange = snap => SaveLayout(KanbanLayoutSerializer.Serialize(snap)),
};
```

## Anatomy and states

`KanbanView` organizes columns and optional swimlane partitions inside an `arc-kanban-view` container:

1. **Swimlane headers (`[data-slot="arc-kanban-swimlane-toggle"]`)**: when `Swimlanes` is provided, each lane renders a collapsible row header above its column strip.
2. **Column shells (`[data-slot="arc-kanban-column"]`)**: display the column title, current/limit count `Badge` (`count/limit` or `count`), and collapse toggle button (shrinking collapsed columns to `w-14`).
3. **Card items (`[data-slot="arc-kanban-card"]`)**: render either the custom `RenderCard(KanbanCardContext)` node or the default title + `Subtitle` + `Tags` badge stack.

### Interaction states

- **Soft WIP exceeded**: when a cross-column move pushes a `KanbanWipMode.Soft` column above `WipLimit`, the move succeeds, the column border turns `--arc-warning`, the count badge switches to `BadgeVariant.Warning`, and `OnWipLimitExceeded` fires with `WasBlocked = false`.
- **Hard WIP blocked**: when a cross-column move targets a `KanbanWipMode.Hard` column already at or above `WipLimit`, the move is rejected, `BlockedColumnId` marks the column with `--arc-danger` border/tint, `OnWipLimitExceeded` fires with `WasBlocked = true`, and `OnCardMove` emits `BlockedByWipLimit = true`.
- **Grabbed / Dragging**: keyboard-grabbed cards highlight with `FocusRing` and `shadow-floating` while setting `aria-grabbed="true"`; pointer-dragged cards dim to `opacity-60` and highlight hovered target columns (`border-accent`).
- **Read-only (`ReadOnly`)**: disables card dragging, `TryMoveCard`, and keyboard moves while allowing card selection and focus navigation.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by `KanbanView` and `AwAUI.Arc.Planning`:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-danger-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`, `--arc-warning`

## Motion

- Cards transition border, background, shadow, and opacity over `140ms var(--ease-arc-standard)` via `.arc-plan-card` in `arc-planning.css`.
- Honors `ArcThemeManager.MotionLevel`: **Reduced** and **Off** disable `.arc-plan-card` transitions via `[data-arc-motion=reduced]` / `[data-arc-motion=off]`, snapping grab, hover, and WIP highlight states immediately.

## Accessibility and keyboard

- **Semantic roles**: the board exposes `role="region"` (`aria-label` from `AriaLabel`), each column exposes `role="list"` (`aria-label="{col.Title}"`), and each card exposes `role="listitem"`, `aria-grabbed="true|false"`, and `aria-label="{card.Title}"`.
- **Live announcements**: grabbing, dropping, cancelling, moving cards, and hitting Soft/Hard WIP limits announce full descriptions through `[data-slot="arc-planning-announcer"]` (`role="status"`, `aria-live="polite"`).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowUp` / `ArrowDown` | Moves focus between cards inside the current column/swimlane (when not grabbed). |
| `Space` | Picks up the focused card into keyboard grab mode, or drops a grabbed card in its new position. |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown` (while grabbed) | Moves the grabbed card across columns or reorders it vertically inside the current cell. |
| `Enter` (while grabbed) | Confirms and drops the grabbed card at its current position. |
| `Escape` (while grabbed) | Cancels the move and restores the card to its original column, swimlane, and index. |
| `Alt+ArrowLeft` / `Alt+ArrowRight` / `Alt+ArrowUp` / `Alt+ArrowDown` | Immediately moves or reorders the focused card without entering grab mode. |

## Responsive and performance notes

- **Responsive**: columns maintain `min-w-[220px]` (`w-64` expanded, `w-14` collapsed) inside an `overflow-x-auto` board container so multi-column layouts remain legible on narrower screens without crushing card text.
- **Performance**: `KanbanLayoutSerializer` uses source-generated `PlanningJsonContext` for zero-reflection NativeAOT serialization of column order, swimlane card order, and collapsed state.

## API reference

Public properties, read-only state, and callbacks on `KanbanView`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Columns` | `IReadOnlyList<KanbanColumnDef>?` | `null` | Column definitions including optional WIP limits and enforcement modes. |
| `Swimlanes` | `IReadOnlyList<KanbanSwimlaneDef>?` | `null` | Optional horizontal swimlane partitions rendered across columns. |
| `Cards` | `IReadOnlyList<KanbanCard>?` | `null` | Ordered cards placed by `ColumnId`, `SwimlaneId`, and `Order`. |
| `RenderCard` | `Func<KanbanCardContext, Node>?` | `null` | Optional custom card template builder receiving card, column, and interaction state. |
| `SelectedCardId` | `string?` | `null` | Externally controlled selected card identifier. |
| `ReadOnly` | `bool` | `false` | Disables pointer and keyboard card moves while preserving selection and collapse toggles. |
| `AriaLabel` | `string` | `"Kanban board"` | Accessible name exposed on the board `region`. |
| `OnCardMove` | `Action<KanbanCardMoveEvent>?` | `null` | Raised on card moves and reorders (including blocked Hard WIP attempts). |
| `OnWipLimitExceeded` | `Action<KanbanWipViolationEvent>?` | `null` | Raised when moving into a column meets or exceeds its Soft or Hard `WipLimit`. |
| `OnCardSelect` | `Action<KanbanCard?>?` | `null` | Raised when a card receives focus or pointer selection. |
| `OnLayoutChange` | `Action<KanbanBoardLayoutSnapshot>?` | `null` | Raised with a new layout snapshot after moves or column/swimlane collapse toggles. |
| `CurrentCards` | `IReadOnlyList<KanbanCard>` | `—` | Read-only current ordered list of cards managed by the board. |
| `FocusedCardId` | `string?` | `—` | Read-only identifier of the currently focused card. |
| `GrabbedCardId` | `string?` | `—` | Read-only identifier of the card currently picked up in keyboard grab mode. |
| `BlockedColumnId` | `string?` | `—` | Read-only identifier of the column that most recently blocked a move due to a Hard WIP limit. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `KanbanWipMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Disables WIP limit enforcement and warnings on the column. |
| `Soft` | `1` | Allows moves past `WipLimit` while highlighting the column and firing `OnWipLimitExceeded`. |
| `Hard` | `2` | Blocks cross-column moves once `WipLimit` is reached and flags `BlockedColumnId`. |

### `KanbanColumnDef` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique column identifier. |
| `Title` | `string` | `—` | Display header title of the column. |
| `WipLimit` | `int?` | `null` | Maximum card count allowed before triggering Soft or Hard WIP handling. |
| `WipMode` | `KanbanWipMode` | `KanbanWipMode.Soft` | Policy applied when `WipLimit` is reached or exceeded. |
| `Color` | `Color?` | `null` | Optional accent color associated with the column. |
| `Collapsed` | `bool` | `false` | Initial collapsed state of the column. |

### `KanbanSwimlaneDef` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique swimlane identifier. |
| `Title` | `string` | `—` | Swimlane header label. |
| `Collapsed` | `bool` | `false` | Initial collapsed state of the swimlane row. |

### `KanbanCard` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique card identifier. |
| `ColumnId` | `string` | `—` | Identifier of the column hosting this card. |
| `Title` | `string` | `—` | Primary card title shown in the default template and `aria-label`. |
| `SwimlaneId` | `string?` | `null` | Optional swimlane identifier (`null` for single-lane boards). |
| `Subtitle` | `string?` | `null` | Secondary line displayed below `Title` in the default template. |
| `Tags` | `IReadOnlyList<string>?` | `null` | Tag badges rendered at the bottom of the default card body. |
| `AccentColor` | `Color?` | `null` | Optional accent color metadata for custom card templates. |
| `Order` | `int` | `0` | Sort index within its column/swimlane cell. |
| `Payload` | `object?` | `null` | Optional strongly typed domain object retrieved via `GetPayload<T>()`. |

### `KanbanCardContext` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Card` | `KanbanCard` | `—` | Card model being rendered. |
| `Column` | `KanbanColumnDef` | `—` | Host column definition. |
| `SwimlaneId` | `string?` | `—` | Swimlane ID of the current cell, or `null`. |
| `IndexInCell` | `int` | `—` | Zero-based position of the card inside its column/swimlane cell. |
| `IsSelected` | `bool` | `—` | Whether the card is currently selected or focused. |
| `IsGrabbed` | `bool` | `—` | Whether the card is picked up in keyboard grab mode. |
| `IsDragging` | `bool` | `—` | Whether the card is actively being dragged by pointer. |

### `KanbanCardMoveEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `CardId` | `string` | `—` | Identifier of the card that moved or attempted to move. |
| `FromColumnId` | `string` | `—` | Source column ID. |
| `ToColumnId` | `string` | `—` | Target column ID. |
| `FromSwimlaneId` | `string?` | `—` | Source swimlane ID, if any. |
| `ToSwimlaneId` | `string?` | `—` | Target swimlane ID, if any. |
| `FromIndex` | `int` | `—` | Original zero-based cell index. |
| `ToIndex` | `int` | `—` | Final zero-based cell index (unchanged if blocked). |
| `BlockedByWipLimit` | `bool` | `—` | `true` when a Hard WIP limit rejected the move. |

### `KanbanWipViolationEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `ColumnId` | `string` | `—` | Target column ID that reached or exceeded its limit. |
| `CurrentCount` | `int` | `—` | Card count in the target column prior to the move. |
| `Limit` | `int` | `—` | Configured `WipLimit` for the column. |
| `Mode` | `KanbanWipMode` | `—` | Enforcement mode (`Soft` or `Hard`). |
| `CardId` | `string` | `—` | Card attempting to enter the column. |
| `WasBlocked` | `bool` | `—` | `true` when `Mode == KanbanWipMode.Hard` prevented the move. |

### `KanbanBoardLayoutSnapshot` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Version` | `int` | `1` | Schema version written by `KanbanLayoutSerializer` (`CurrentVersion = 1`). |
| `Columns` | `List<KanbanColumnLayoutSnapshot>` | `—` | Ordered column layout and card-order snapshots. |
| `CollapsedSwimlanes` | `List<string>?` | `null` | Identifiers of collapsed swimlanes, if any. |

### `KanbanColumnLayoutSnapshot` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `ColumnId` | `string` | `—` | Column identifier. |
| `Collapsed` | `bool` | `—` | Whether the column is collapsed. |
| `CardOrderBySwimlane` | `Dictionary<string, List<string>>` | `—` | Ordered card IDs keyed by swimlane ID (or `"__default__"` when unlaned). |

## Related

- [Kanban board](/arc/kanban-board): Pre-composed Kanban block with built-in filtering and sample workflows.
- [Project board](/arc/project-board): Ready-made team project board block.
- [Gantt chart](/arc/gantt-chart): Virtualized WBS Gantt chart with dependencies and critical path analysis.
- [Scheduler](/arc/scheduler): Six-view calendar scheduler with RRULE recurrence and conflict detection.
- [Dashboard host](/arc/dashboard-host): Draggable/resizable dashboard host with global filter bus.

## Source

- `src/AwA.Arc.Planning/Kanban/KanbanView.cs`
- `src/AwA.Arc.Planning/Kanban/KanbanModels.cs`
- NuGet package: `AwAUI.Arc.Planning`
