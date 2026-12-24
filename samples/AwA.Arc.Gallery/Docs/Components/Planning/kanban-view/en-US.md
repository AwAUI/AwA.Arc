---
title: "Kanban view"
summary: "Swimlane Kanban board with soft/hard WIP limits, custom card templates, drag/keyboard reordering and AOT-safe layout snapshots."
---

<Demo name="Kanban board with WIP limits" />

## When to use

`KanbanView` — Swimlane Kanban board with soft/hard WIP limits, custom card templates, drag/keyboard reordering and AOT-safe layout snapshots.

- Use when you need swimlane Kanban board with soft/hard WIP limits, custom card templates, drag/keyboard reordering and AOT-safe layout snapshots.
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

### Interaction states

- **Read-only** (`ReadOnly`): keeps values selectable and visible while blocking edits.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Swimlane Kanban board with soft/hard WIP limits, custom card templates, drag/keyboard reordering and AOT-safe layout snapshots.
- Controlled multi-column Kanban board supporting custom RenderCard templates, swimlanes, intra-column and cross-column pointer drag, Soft AND Hard WIP limits, direct keyboard move/reorder (`Space` pick/drop and `Alt+Arrow`), and AOT-safe JSON order/layout persistence.
- **Semantic roles**: `list`, `listitem`, `region`.
- **ARIA attributes**: `aria-grabbed`, `aria-label`.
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
| `Space` | Activates the focused control, toggles selection, or opens the menu. |

## Responsive and performance notes

- **Responsive**: Swimlane Kanban board with soft/hard WIP limits, custom card templates, drag/keyboard reordering and AOT-safe layout snapshots.
- **Responsive**: Controlled multi-column Kanban board supporting custom RenderCard templates, swimlanes, intra-column and cross-column pointer drag, Soft AND Hard WIP limits, direct keyboard move/reorder (`Space` pick/drop and `Alt+Arrow`), and AOT-safe JSON order/layout persistence.
- **Performance**: Controlled multi-column Kanban board supporting custom RenderCard templates, swimlanes, intra-column and cross-column pointer drag, Soft AND Hard WIP limits, direct keyboard move/reorder (`Space` pick/drop and `Alt+Arrow`), and AOT-safe JSON order/layout persistence.

## API reference

Public properties and callbacks on `KanbanView`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AriaLabel` | `string` | `"Kanban board"` | Accessible name exposed to assistive technology when visible text is insufficient. |
| `ReadOnly` | `bool` | `false` | Prevents editing while preserving normal readability and selection behavior. |
| `SelectedCardId` | `string?` | `null` | Text value controlling the component's selected card id content. |
| `Cards` | `IReadOnlyList<KanbanCard>?` | `null` | Ordered cards placed by column and swimlane. |
| `Columns` | `IReadOnlyList<KanbanColumnDef>?` | `null` | Column definitions with optional soft/hard WIP limits. |
| `Swimlanes` | `IReadOnlyList<KanbanSwimlaneDef>?` | `null` | Optional horizontal swimlane partitions. |
| `OnCardMove` | `Action<KanbanCardMoveEvent>?` | `null` | Invoked when the card move event occurs; inspect the delegate signature for its event payload. |
| `OnCardSelect` | `Action<KanbanCard>?` | `null` | Invoked when the card select event occurs; inspect the delegate signature for its event payload. |
| `OnLayoutChange` | `Action<KanbanBoardLayoutSnapshot>?` | `null` | Invoked after layout changes; inspect the delegate signature for the updated value or event payload. |
| `OnWipLimitExceeded` | `Action<KanbanWipViolationEvent>?` | `null` | Invoked when the wip limit exceeded event occurs; inspect the delegate signature for its event payload. |
| `RenderCard` | `Func<KanbanCardContext, Node>?` | `null` | Optional custom card template. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BlockedColumnId` | `string?` | `not extracted` | Read-only blocked column id state exposed by the component. |
| `CurrentCards` | `IReadOnlyList<KanbanCard>` | `not extracted` | Read-only current cards state exposed by the component. |
| `FocusedCardId` | `string?` | `not extracted` | Read-only focused card id state exposed by the component. |
| `GrabbedCardId` | `string?` | `not extracted` | Read-only grabbed card id state exposed by the component. |

## Supporting types

### `KanbanBoardLayoutSnapshot` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Version` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Columns` | `List<KanbanColumnLayoutSnapshot>` | `—` | Collection data supplied by the consuming application. |
| `CollapsedSwimlanes` | `List<string>?` | `—` | Collection data supplied by the consuming application. |

### `KanbanCard` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `ColumnId` | `string` | `—` | Text data supplied by the consuming application. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `SwimlaneId` | `string?` | `—` | Text data supplied by the consuming application. |
| `Subtitle` | `string?` | `—` | Text data supplied by the consuming application. |
| `Tags` | `IReadOnlyList<string>?` | `—` | Collection data supplied by the consuming application. |
| `AccentColor` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `Order` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Payload` | `object?` | `—` | Structured data supplied by the consuming application. |

### `KanbanCardContext` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Card` | `KanbanCard` | `—` | Structured data supplied by the consuming application. |
| `Column` | `KanbanColumnDef` | `—` | Structured data supplied by the consuming application. |
| `SwimlaneId` | `string?` | `—` | Text data supplied by the consuming application. |
| `IndexInCell` | `int` | `—` | Numeric value supplied by the consuming application. |
| `IsSelected` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsGrabbed` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsDragging` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `KanbanCardMoveEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `CardId` | `string` | `—` | Text data supplied by the consuming application. |
| `FromColumnId` | `string` | `—` | Text data supplied by the consuming application. |
| `ToColumnId` | `string` | `—` | Text data supplied by the consuming application. |
| `FromSwimlaneId` | `string?` | `—` | Text data supplied by the consuming application. |
| `ToSwimlaneId` | `string?` | `—` | Text data supplied by the consuming application. |
| `FromIndex` | `int` | `—` | Numeric value supplied by the consuming application. |
| `ToIndex` | `int` | `—` | Numeric value supplied by the consuming application. |
| `BlockedByWipLimit` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `KanbanColumnDef` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `WipLimit` | `int?` | `—` | Structured data supplied by the consuming application. |
| `WipMode` | `KanbanWipMode` | `—` | Structured data supplied by the consuming application. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `Collapsed` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `KanbanColumnLayoutSnapshot` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `ColumnId` | `string` | `—` | Text data supplied by the consuming application. |
| `Collapsed` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `CardOrderBySwimlane` | `Dictionary<string, List<string>>` | `—` | Collection data supplied by the consuming application. |

### `KanbanSwimlaneDef` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Collapsed` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `KanbanWipMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` |  |
| `Soft` | `1` |  |
| `Hard` | `2` |  |

### `KanbanWipViolationEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `ColumnId` | `string` | `—` | Text data supplied by the consuming application. |
| `CurrentCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Limit` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Mode` | `KanbanWipMode` | `—` | Structured data supplied by the consuming application. |
| `CardId` | `string` | `—` | Text data supplied by the consuming application. |
| `WasBlocked` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Gantt chart](/arc/gantt-chart): Virtualized WBS Gantt chart with zoom scales, drag move/resize/progress, milestones, dependencies, critical path, baselines and working calendars.
- [Scheduler](/arc/scheduler): Six-view calendar scheduler (Day, WorkWeek, Week, Month, Agenda, ResourceTimeline) with RRULE recurrence, conflict detection and overlap clustering.
- [Pivot grid](/arc/pivot-grid): Multi-dimension pivot table with field zone configurator, subtotals/grand totals, Top N filter, drill-down and async remote OLAP source support.
- [Dashboard host](/arc/dashboard-host): Draggable/resizable dashboard host with global filter bus, per-widget refresh/stale indicators, error boundary isolation and JSON layout persistence.
- [Org chart](/arc/org-chart): Hierarchical organization chart with custom node templates, pan/zoom/fit, cycle-guarded reparenting, search highlighting and SVG export.

## Source

- `src/AwA.Arc.Planning/Kanban/KanbanView.cs`
- NuGet package: `AwAUI.Arc.Planning`
