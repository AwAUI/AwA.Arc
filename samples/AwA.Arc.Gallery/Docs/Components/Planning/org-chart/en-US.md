---
title: "Org chart"
summary: "Hierarchical organization chart with custom node templates, pan/zoom/fit, cycle-guarded reparenting, search highlighting and SVG export."
---

<Demo name="Interactive org hierarchy" />

## When to use

`OrgChart` — Hierarchical organization chart with custom node templates, pan/zoom/fit, cycle-guarded reparenting, search highlighting and SVG export.

- Use when you need hierarchical organization chart with custom node templates, pan/zoom/fit, cycle-guarded reparenting, search highlighting and SVG export.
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

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **Semantic roles**: `tree`, `treeitem`.
- **ARIA attributes**: `aria-expanded`, `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: Reusable hierarchical organization chart supporting custom RenderNode templates, expand/collapse, pan/zoom/fit-to-view, drag-to-reparent with cycle guard, search highlighting, and XML-escaped SVG export.

## API reference

Public properties and callbacks on `OrgChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowReparent` | `bool` | `true` | Enables cycle-guarded drag-to-reparent. |
| `AriaLabel` | `string` | `"Organization chart"` | Accessible name exposed to assistive technology when visible text is insufficient. |
| `Height` | `double` | `500` | Height of the component or drawing surface, in device-independent units. |
| `Orientation` | `OrgChartOrientation` | `TopToBottom` | Layout orientation. |
| `SearchQuery` | `string?` | `null` | Highlights matching nodes. |
| `SelectedNodeId` | `string?` | `null` | Text value controlling the component's selected node id content. |
| `Nodes` | `IReadOnlyList<OrgNode>?` | `null` | Hierarchical nodes linked by ParentId. |
| `OnExportSvg` | `Action<string>?` | `null` | Invoked when the export svg event occurs; inspect the delegate signature for its event payload. |
| `OnNodeSelect` | `Action<OrgNode>?` | `null` | Invoked when the node select event occurs; inspect the delegate signature for its event payload. |
| `OnReparent` | `Action<OrgReparentEvent>?` | `null` | Invoked when the reparent event occurs; inspect the delegate signature for its event payload. |
| `OnReparentRejected` | `Action<OrgReparentResult>?` | `null` | Invoked when the reparent rejected event occurs; inspect the delegate signature for its event payload. |
| `OnToggleCollapse` | `Action<string, bool>?` | `null` | Invoked when the toggle collapse event occurs; inspect the delegate signature for its event payload. |
| `RenderNode` | `Func<OrgNode, OrgNodeContext, Node>?` | `null` | Optional custom node card template. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentNodes` | `IReadOnlyList<OrgNode>` | `not extracted` | Read-only current nodes state exposed by the component. |
| `PanX` | `double` | `not extracted` | Read-only pan x state exposed by the component. |
| `PanY` | `double` | `not extracted` | Read-only pan y state exposed by the component. |
| `Zoom` | `double` | `not extracted` | Read-only zoom state exposed by the component. |

## Supporting types

### `OrgChartOrientation` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `TopToBottom` | `0` |  |
| `LeftToRight` | `1` |  |

### `OrgNode` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `ParentId` | `string?` | `—` | Text data supplied by the consuming application. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Subtitle` | `string?` | `—` | Text data supplied by the consuming application. |
| `Badge` | `string?` | `—` | Text data supplied by the consuming application. |
| `AvatarInitials` | `string?` | `—` | Text data supplied by the consuming application. |
| `AccentColor` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `Collapsed` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Tag` | `object?` | `—` | Structured data supplied by the consuming application. |

### `OrgNodeContext` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsSelected` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsSearchMatch` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsCollapsed` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `HasChildren` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `DescendantCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `IsDropTarget` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsInvalidDropTarget` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `OrgReparentEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `NodeId` | `string` | `—` | Text data supplied by the consuming application. |
| `OldParentId` | `string?` | `—` | Text data supplied by the consuming application. |
| `NewParentId` | `string?` | `—` | Text data supplied by the consuming application. |
| `UpdatedNodes` | `IReadOnlyList<OrgNode>` | `—` | Collection data supplied by the consuming application. |

### `OrgReparentResult` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Succeeded` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `NodeId` | `string` | `—` | Text data supplied by the consuming application. |
| `OldParentId` | `string?` | `—` | Text data supplied by the consuming application. |
| `NewParentId` | `string?` | `—` | Text data supplied by the consuming application. |
| `ErrorReason` | `string?` | `—` | Text data supplied by the consuming application. |

## Related

- [Gantt chart](/arc/gantt-chart): Virtualized WBS Gantt chart with zoom scales, drag move/resize/progress, milestones, dependencies, critical path, baselines and working calendars.
- [Scheduler](/arc/scheduler): Six-view calendar scheduler (Day, WorkWeek, Week, Month, Agenda, ResourceTimeline) with RRULE recurrence, conflict detection and overlap clustering.
- [Kanban view](/arc/kanban-view): Swimlane Kanban board with soft/hard WIP limits, custom card templates, drag/keyboard reordering and AOT-safe layout snapshots.
- [Pivot grid](/arc/pivot-grid): Multi-dimension pivot table with field zone configurator, subtotals/grand totals, Top N filter, drill-down and async remote OLAP source support.
- [Dashboard host](/arc/dashboard-host): Draggable/resizable dashboard host with global filter bus, per-widget refresh/stale indicators, error boundary isolation and JSON layout persistence.

## Source

- `src/AwA.Arc.Planning/OrgChart/OrgChart.cs`
- NuGet package: `AwAUI.Arc.Planning`
