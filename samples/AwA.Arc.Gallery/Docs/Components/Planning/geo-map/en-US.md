---
title: "Geo map"
summary: "2D Web Mercator map with pluggable tile providers, offline graticule fallback, marker clustering, polylines/polygons, GeoJSON parsing and toggleable layers."
---

<Demo name="Offline-ready Web Mercator map" />

## When to use

`GeoMap` — 2D Web Mercator map with pluggable tile providers, offline graticule fallback, marker clustering, polylines/polygons, GeoJSON parsing and toggleable layers.

- Use when you need 2D Web Mercator map with pluggable tile providers, offline graticule fallback, marker clustering, polylines/polygons, GeoJSON parsing and toggleable layers.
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

`GeoMap` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **Semantic roles**: `region`.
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

- **Responsive**: 2D Web Mercator map control featuring pluggable tile providers (IGeoTileProvider) with clean offline graticule fallback, pan/zoom/FitBounds, distance-based marker clustering, polylines, polygons, AOT-safe GeoJSON parsing, toggleable layers, and click/hover callbacks.

## API reference

Public properties and callbacks on `GeoMap`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AriaLabel` | `string` | `"Geographic map"` | Accessible name exposed to assistive technology when visible text is insufficient. |
| `Center` | `GeoCoordinate` | `GeoCoordinate` | Controls the center setting. |
| `ClusterRadiusPx` | `double` | `42` | Controls the cluster radius px setting. |
| `EnableClustering` | `bool` | `true` | Enables the clustering behavior when true. |
| `GeoJson` | `string?` | `null` | Text value controlling the component's geo json content. |
| `Height` | `double` | `—` | Viewport height in logical pixels. |
| `MaxZoom` | `double` | `18` | Controls the max zoom setting. |
| `MinZoom` | `double` | `1` | Controls the min zoom setting. |
| `TileProvider` | `IGeoTileProvider?` | `null` | Optional tile source; falls back to an offline graticule when null. |
| `Zoom` | `double` | `2` | Controls the zoom setting. |
| `Layers` | `IReadOnlyList<GeoLayer>?` | `null` | Toggleable overlay layer descriptors. |
| `Markers` | `IReadOnlyList<GeoMarker>?` | `null` | Collection or structured markers data consumed by the component. |
| `Polygons` | `IReadOnlyList<GeoPolygon>?` | `null` | Collection or structured polygons data consumed by the component. |
| `Polylines` | `IReadOnlyList<GeoPolyline>?` | `null` | Collection or structured polylines data consumed by the component. |
| `OnClusterClick` | `Action<GeoCluster>?` | `null` | Invoked when the cluster click event occurs; inspect the delegate signature for its event payload. |
| `OnLayerToggle` | `Action<string, bool>?` | `null` | Invoked when the layer toggle event occurs; inspect the delegate signature for its event payload. |
| `OnMapClick` | `Action<GeoCoordinate>?` | `null` | Invoked when the map click event occurs; inspect the delegate signature for its event payload. |
| `OnMarkerClick` | `Action<GeoMarker>?` | `null` | Invoked when the marker click event occurs; inspect the delegate signature for its event payload. |
| `OnMarkerHover` | `Action<GeoMarker>?` | `null` | Invoked when the marker hover event occurs; inspect the delegate signature for its event payload. |
| `OnViewportChange` | `Action<GeoCoordinate, double>?` | `null` | Invoked after viewport changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentCenter` | `GeoCoordinate` | `not extracted` | Read-only current center state exposed by the component. |
| `CurrentClusters` | `IReadOnlyList<GeoCluster>` | `not extracted` | Read-only current clusters state exposed by the component. |
| `CurrentZoom` | `double` | `not extracted` | Read-only current zoom state exposed by the component. |

## Supporting types

### `GeoCluster` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Center` | `GeoCoordinate` | `—` | Structured data supplied by the consuming application. |
| `ScreenPoint` | `Point` | `—` | Structured data supplied by the consuming application. |
| `Members` | `IReadOnlyList<GeoMarker>` | `—` | Collection data supplied by the consuming application. |
| `IsCluster` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Count` | `int` | `—` | Numeric value supplied by the consuming application. |

### `GeoCoordinate` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Latitude` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Longitude` | `double` | `—` | Numeric value supplied by the consuming application. |
| `ClampedLatitude` | `double` | `—` | Numeric value supplied by the consuming application. |

### `GeoLayer` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Visible` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Opacity` | `float` | `—` | Numeric value supplied by the consuming application. |

### `GeoMarker` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Position` | `GeoCoordinate` | `—` | Structured data supplied by the consuming application. |
| `Label` | `string?` | `—` | Display label shown in the UI. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `LayerId` | `string?` | `—` | Text data supplied by the consuming application. |
| `Radius` | `float` | `—` | Numeric value supplied by the consuming application. |
| `Metadata` | `object?` | `—` | Structured data supplied by the consuming application. |

### `GeoPolygon` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Rings` | `IReadOnlyList<IReadOnlyList<GeoCoordinate>>` | `—` | Collection data supplied by the consuming application. |
| `FillColor` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `StrokeColor` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `StrokeWidth` | `float` | `—` | Numeric value supplied by the consuming application. |
| `LayerId` | `string?` | `—` | Text data supplied by the consuming application. |
| `Label` | `string?` | `—` | Display label shown in the UI. |
| `Metadata` | `object?` | `—` | Structured data supplied by the consuming application. |

### `GeoPolyline` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Points` | `IReadOnlyList<GeoCoordinate>` | `—` | Collection data supplied by the consuming application. |
| `StrokeColor` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `StrokeWidth` | `float` | `—` | Numeric value supplied by the consuming application. |
| `LayerId` | `string?` | `—` | Text data supplied by the consuming application. |
| `Label` | `string?` | `—` | Display label shown in the UI. |
| `Metadata` | `object?` | `—` | Structured data supplied by the consuming application. |

## Related

- [Gantt chart](/arc/gantt-chart): Virtualized WBS Gantt chart with zoom scales, drag move/resize/progress, milestones, dependencies, critical path, baselines and working calendars.
- [Scheduler](/arc/scheduler): Six-view calendar scheduler (Day, WorkWeek, Week, Month, Agenda, ResourceTimeline) with RRULE recurrence, conflict detection and overlap clustering.
- [Kanban view](/arc/kanban-view): Swimlane Kanban board with soft/hard WIP limits, custom card templates, drag/keyboard reordering and AOT-safe layout snapshots.
- [Pivot grid](/arc/pivot-grid): Multi-dimension pivot table with field zone configurator, subtotals/grand totals, Top N filter, drill-down and async remote OLAP source support.
- [Dashboard host](/arc/dashboard-host): Draggable/resizable dashboard host with global filter bus, per-widget refresh/stale indicators, error boundary isolation and JSON layout persistence.

## Source

- `src/AwA.Arc.Planning/GeoMap/GeoMap.cs`
- NuGet package: `AwAUI.Arc.Planning`
