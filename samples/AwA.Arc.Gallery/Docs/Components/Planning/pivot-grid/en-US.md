---
title: "Pivot grid"
summary: "Multi-dimension pivot table with field zone configurator, subtotals/grand totals, Top N filter, drill-down and async remote OLAP source support."
---

<Demo name="Multi-dimension pivot table" />

## When to use

`PivotGrid` — Multi-dimension pivot table with field zone configurator, subtotals/grand totals, Top N filter, drill-down and async remote OLAP source support.

- Use when you need multi-dimension pivot table with field zone configurator, subtotals/grand totals, Top N filter, drill-down and async remote OLAP source support.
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

- **Loading** (`IsLoading`): indicates asynchronous progress and prevents duplicate triggers while active.
- **Error / Invalid**: surfaces semantic danger styling and validation feedback without shifting surrounding layout.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **Semantic roles**: `alert`, `grid`, `gridcell`, `region`, `row`, `status`.
- **ARIA attributes**: `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `PivotGrid`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AriaLabel` | `string` | `"Pivot grid"` | Accessible name exposed to assistive technology when visible text is insufficient. |
| `RemoteSource` | `IPivotRemoteSource?` | `null` | Optional async OLAP source with cancellation and Retry. |
| `ShowConfigurator` | `bool` | `true` | Displays the interactive field zone configurator. |
| `TopN` | `PivotTopNFilter?` | `null` | Optional Top N dimension filter. |
| `Fields` | `IReadOnlyList<PivotField>?` | `null` | Dimension and measure descriptors assigned to Row/Column/Value zones. |
| `Rows` | `IReadOnlyList<object>?` | `null` | Typed records or dictionary rows aggregated without reflection. |
| `OnDrillDown` | `Action<PivotDrillDownArgs>?` | `null` | Invoked when the drill down event occurs; inspect the delegate signature for its event payload. |
| `OnFieldsChange` | `Action<IReadOnlyList<PivotField>>?` | `null` | Invoked after fields changes; inspect the delegate signature for the updated value or event payload. |
| `OnTopNChange` | `Action<PivotTopNFilter>?` | `null` | Invoked after top n changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentResult` | `PivotResult?` | `not extracted` | Read-only current result state exposed by the component. |
| `ErrorMessage` | `string?` | `not extracted` | Read-only error message state exposed by the component. |
| `IsLoading` | `bool` | `not extracted` | Shows the component's loading state and suppresses normal activation while loading. |

## Supporting types

### `PivotAggregate` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Sum` | `0` |  |
| `Average` | `1` |  |
| `Count` | `2` |  |
| `Min` | `3` |  |
| `Max` | `4` |  |
| `DistinctCount` | `5` |  |

### `PivotAxisNode` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PathKey` | `string` | `—` | Text data supplied by the consuming application. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Path` | `IReadOnlyList<string>` | `—` | Collection data supplied by the consuming application. |
| `Depth` | `int` | `—` | Numeric value supplied by the consuming application. |
| `IsSubtotal` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsGrandTotal` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `HasChildren` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsCollapsed` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `PivotDrillDownArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `RowPath` | `IReadOnlyList<string>` | `—` | Collection data supplied by the consuming application. |
| `ColumnPath` | `IReadOnlyList<string>` | `—` | Collection data supplied by the consuming application. |
| `MeasureKey` | `string` | `—` | Text data supplied by the consuming application. |
| `Value` | `double?` | `—` | Primary value carried by the model. |
| `MatchingRows` | `IReadOnlyList<object>` | `—` | Collection data supplied by the consuming application. |

### `PivotField` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Zone` | `PivotZone` | `—` | Structured data supplied by the consuming application. |
| `Aggregate` | `PivotAggregate` | `—` | Structured data supplied by the consuming application. |
| `NumberFormat` | `string?` | `—` | Text data supplied by the consuming application. |
| `Getter` | `Func<object, object>?` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `NumericGetter` | `Func<object, double?>?` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `SortDirection` | `PivotSortDirection` | `—` | Structured data supplied by the consuming application. |
| `IncludedMembers` | `IReadOnlySet<string>?` | `—` | Collection data supplied by the consuming application. |
| `MinValue` | `double?` | `—` | Structured data supplied by the consuming application. |
| `MaxValue` | `double?` | `—` | Structured data supplied by the consuming application. |

### `PivotResult` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Rows` | `IReadOnlyList<PivotAxisNode>` | `—` | Collection data supplied by the consuming application. |
| `Columns` | `IReadOnlyList<PivotAxisNode>` | `—` | Collection data supplied by the consuming application. |
| `MeasureFields` | `IReadOnlyList<PivotField>` | `—` | Collection data supplied by the consuming application. |
| `Values` | `double?[]` | `—` | Collection data supplied by the consuming application. |
| `FormattedValues` | `string[]` | `—` | Collection data supplied by the consuming application. |
| `FilteredRowCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `TotalRowCount` | `int` | `—` | Numeric value supplied by the consuming application. |

### `PivotSortDirection` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` |  |
| `Ascending` | `1` |  |
| `Descending` | `2` |  |

### `PivotTopNFilter` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `DimensionKey` | `string` | `—` | Text data supplied by the consuming application. |
| `MeasureKey` | `string` | `—` | Text data supplied by the consuming application. |
| `Count` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Ascending` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `PivotZone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Unused` | `0` |  |
| `Rows` | `1` |  |
| `Columns` | `2` |  |
| `Values` | `3` |  |
| `Filters` | `4` |  |

## Related

- [Gantt chart](/arc/gantt-chart): Virtualized WBS Gantt chart with zoom scales, drag move/resize/progress, milestones, dependencies, critical path, baselines and working calendars.
- [Scheduler](/arc/scheduler): Six-view calendar scheduler (Day, WorkWeek, Week, Month, Agenda, ResourceTimeline) with RRULE recurrence, conflict detection and overlap clustering.
- [Kanban view](/arc/kanban-view): Swimlane Kanban board with soft/hard WIP limits, custom card templates, drag/keyboard reordering and AOT-safe layout snapshots.
- [Dashboard host](/arc/dashboard-host): Draggable/resizable dashboard host with global filter bus, per-widget refresh/stale indicators, error boundary isolation and JSON layout persistence.
- [Org chart](/arc/org-chart): Hierarchical organization chart with custom node templates, pan/zoom/fit, cycle-guarded reparenting, search highlighting and SVG export.

## Source

- `src/AwA.Arc.Planning/Pivot/PivotGrid.cs`
- NuGet package: `AwAUI.Arc.Planning`
