---
title: "Mind map"
summary: "Interactive mind map supporting Radial/Balanced/Tree layouts, inline editing, undo/redo, cycle-guarded reparenting, JSON persistence and SVG export."
---

<Demo name="Balanced & radial mind map" />

## When to use

`MindMap` — Interactive mind map supporting Radial/Balanced/Tree layouts, inline editing, undo/redo, cycle-guarded reparenting, JSON persistence and SVG export.

- Use when you need interactive mind map supporting Radial/Balanced/Tree layouts, inline editing, undo/redo, cycle-guarded reparenting, JSON persistence and SVG export.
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

- **Semantic roles**: `tree`, `treeitem`.
- **ARIA attributes**: `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Backspace` | Deletes the preceding character, token, or chip. |
| `Delete` | Removes the selected item or deletes the following character. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Tab` / `Shift+Tab` | Moves keyboard focus forward or backward through focusable controls. |

## Responsive and performance notes

- **Responsive**: Interactive mind map supporting Radial/Balanced/Tree layouts, inline editing, undo/redo, cycle-guarded reparenting, JSON persistence and SVG export.
- **Responsive**: Interactive MindMap control featuring radial/balanced/left/right auto-layout, inline node editing, add child/sibling/delete, collapse/expand, drag-to-reparent with cycle guard, pan/zoom/fit-to-view, undo/redo history, AOT-safe JSON save/load, and SVG export.

## API reference

Public properties and callbacks on `MindMap`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AriaLabel` | `string` | `"Mind map"` | Accessible name exposed to assistive technology when visible text is insufficient. |
| `Document` | `MindMapDocument?` | `null` | Root ID, layout mode, and node collection. |
| `Height` | `double` | `480` | Stage height in logical pixels. |
| `ReadOnly` | `bool` | `false` | Disables editing, reparenting, and node mutation. |
| `OnDocumentChange` | `Action<MindMapDocument>?` | `null` | Invoked after document changes; inspect the delegate signature for the updated value or event payload. |
| `OnExportSvg` | `Action<string>?` | `null` | Receives generated SVG markup on export. |
| `OnNodeSelect` | `Action<MindMapNode>?` | `null` | Invoked when the node select event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CanRedo` | `bool` | `not extracted` | Read-only can redo state exposed by the component. |
| `CanUndo` | `bool` | `not extracted` | Read-only can undo state exposed by the component. |
| `CurrentDocument` | `MindMapDocument` | `not extracted` | Read-only current document state exposed by the component. |
| `EditingNodeId` | `string?` | `not extracted` | Read-only editing node id state exposed by the component. |
| `SelectedNodeId` | `string?` | `not extracted` | Read-only selected node id state exposed by the component. |
| `Zoom` | `double` | `not extracted` | Read-only zoom state exposed by the component. |

## Supporting types

### `MindMapDocument` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `RootId` | `string` | `—` | Text data supplied by the consuming application. |
| `Layout` | `MindMapLayoutMode` | `—` | Structured data supplied by the consuming application. |
| `Nodes` | `IReadOnlyList<MindMapNode>` | `—` | Collection data supplied by the consuming application. |

### `MindMapLayoutMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Radial` | `0` |  |
| `Balanced` | `1` |  |
| `TreeRight` | `2` |  |
| `TreeLeft` | `3` |  |

### `MindMapNode` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `ParentId` | `string?` | `—` | Text data supplied by the consuming application. |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `Collapsed` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Order` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Note` | `string?` | `—` | Text data supplied by the consuming application. |

## Related

- [Gantt chart](/arc/gantt-chart): Virtualized WBS Gantt chart with zoom scales, drag move/resize/progress, milestones, dependencies, critical path, baselines and working calendars.
- [Scheduler](/arc/scheduler): Six-view calendar scheduler (Day, WorkWeek, Week, Month, Agenda, ResourceTimeline) with RRULE recurrence, conflict detection and overlap clustering.
- [Kanban view](/arc/kanban-view): Swimlane Kanban board with soft/hard WIP limits, custom card templates, drag/keyboard reordering and AOT-safe layout snapshots.
- [Pivot grid](/arc/pivot-grid): Multi-dimension pivot table with field zone configurator, subtotals/grand totals, Top N filter, drill-down and async remote OLAP source support.
- [Dashboard host](/arc/dashboard-host): Draggable/resizable dashboard host with global filter bus, per-widget refresh/stale indicators, error boundary isolation and JSON layout persistence.

## Source

- `src/AwA.Arc.Planning/MindMap/MindMap.cs`
- NuGet package: `AwAUI.Arc.Planning`
