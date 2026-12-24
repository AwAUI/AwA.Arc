---
title: "Dashboard host"
summary: "Draggable/resizable dashboard host with global filter bus, per-widget refresh/stale indicators, error boundary isolation and JSON layout persistence."
---

<Demo name="Filter-linked dashboard canvas" />

## When to use

`DashboardHost` — Draggable/resizable dashboard host with global filter bus, per-widget refresh/stale indicators, error boundary isolation and JSON layout persistence.

- Use when you need draggable/resizable dashboard host with global filter bus, per-widget refresh/stale indicators, error boundary isolation and JSON layout persistence.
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

- **Semantic roles**: `alert`, `article`, `region`.
- **ARIA attributes**: `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |

## Responsive and performance notes

- **Responsive**: Draggable/resizable dashboard host with global filter bus, per-widget refresh/stale indicators, error boundary isolation and JSON layout persistence.
- **Responsive**: Reusable draggable/resizable dashboard host providing an arbitrary widget catalog, global filter state bus (DashboardFilterBus), per-widget refresh/polling/stale indicators, per-widget error boundary isolation with Retry, and AOT-safe JSON layout save/restore.

## API reference

Public properties and callbacks on `DashboardHost`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AriaLabel` | `string` | `"Dashboard"` | Accessible name exposed to assistive technology when visible text is insufficient. |
| `Columns` | `int` | `12` | Controls the columns setting. |
| `FilterBus` | `DashboardFilterBus?` | `Internal` | Shared cross-widget filter bus. |
| `Gap` | `double` | `12` | Controls the gap setting. |
| `ReadOnly` | `bool` | `false` | Locks widget positions and sizes. |
| `RowHeight` | `double` | `96` | Controls the row height setting. |
| `Widgets` | `IReadOnlyList<DashboardWidget>?` | `null` | Catalog of draggable/resizable dashboard widgets. |
| `Clock` | `Func<DateTimeOffset>?` | `null` | Invoked when the clock event occurs; inspect the delegate signature for its event payload. |
| `OnGlobalFilterChange` | `Action<string, object>?` | `null` | Invoked after global filter changes; inspect the delegate signature for the updated value or event payload. |
| `OnLayoutChange` | `Action<DashboardLayoutSnapshot>?` | `null` | Invoked after layout changes; inspect the delegate signature for the updated value or event payload. |
| `OnWidgetError` | `Action<DashboardWidgetErrorEvent>?` | `null` | Invoked when the widget error event occurs; inspect the delegate signature for its event payload. |
| `OnWidgetRefresh` | `Action<string>?` | `null` | Invoked when the widget refresh event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveFilterBus` | `DashboardFilterBus` | `not extracted` | Read-only active filter bus state exposed by the component. |

## Supporting types

### `DashboardFilterBus` (class)

### `DashboardLayoutSnapshot` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Version` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Columns` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Widgets` | `List<DashboardWidgetPlacementSnapshot>` | `—` | Collection data supplied by the consuming application. |

### `DashboardWidget` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Render` | `Func<DashboardWidgetContext, Node>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Col` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Row` | `int` | `—` | Numeric value supplied by the consuming application. |
| `ColSpan` | `int` | `—` | Numeric value supplied by the consuming application. |
| `RowSpan` | `int` | `—` | Numeric value supplied by the consuming application. |
| `MinColSpan` | `int` | `—` | Numeric value supplied by the consuming application. |
| `MinRowSpan` | `int` | `—` | Numeric value supplied by the consuming application. |
| `RefreshInterval` | `TimeSpan?` | `—` | Structured data supplied by the consuming application. |
| `StaleAfter` | `TimeSpan?` | `—` | Structured data supplied by the consuming application. |
| `RefreshAsync` | `Func<DashboardWidgetContext, CancellationToken, Task>?` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Draggable` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Resizable` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Closable` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Category` | `string?` | `—` | Text data supplied by the consuming application. |

### `DashboardWidgetContext` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `WidgetId` | `string` | `—` | Text data supplied by the consuming application. |
| `GlobalFilters` | `IReadOnlyDictionary<string, object>` | `—` | Collection data supplied by the consuming application. |
| `LastRefreshedAt` | `DateTimeOffset?` | `—` | Structured data supplied by the consuming application. |
| `IsStale` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `RefreshCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `AttemptNumber` | `int` | `—` | Numeric value supplied by the consuming application. |

### `DashboardWidgetErrorEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `WidgetId` | `string` | `—` | Text data supplied by the consuming application. |
| `Exception` | `Exception` | `—` | Structured data supplied by the consuming application. |
| `Phase` | `string` | `—` | Text data supplied by the consuming application. |

### `DashboardWidgetPlacementSnapshot` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Col` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Row` | `int` | `—` | Numeric value supplied by the consuming application. |
| `ColSpan` | `int` | `—` | Numeric value supplied by the consuming application. |
| `RowSpan` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Hidden` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Gantt chart](/arc/gantt-chart): Virtualized WBS Gantt chart with zoom scales, drag move/resize/progress, milestones, dependencies, critical path, baselines and working calendars.
- [Scheduler](/arc/scheduler): Six-view calendar scheduler (Day, WorkWeek, Week, Month, Agenda, ResourceTimeline) with RRULE recurrence, conflict detection and overlap clustering.
- [Kanban view](/arc/kanban-view): Swimlane Kanban board with soft/hard WIP limits, custom card templates, drag/keyboard reordering and AOT-safe layout snapshots.
- [Pivot grid](/arc/pivot-grid): Multi-dimension pivot table with field zone configurator, subtotals/grand totals, Top N filter, drill-down and async remote OLAP source support.
- [Org chart](/arc/org-chart): Hierarchical organization chart with custom node templates, pan/zoom/fit, cycle-guarded reparenting, search highlighting and SVG export.

## Source

- `src/AwA.Arc.Planning/Dashboard/DashboardHost.cs`
- NuGet package: `AwAUI.Arc.Planning`
