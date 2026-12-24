---
title: "Geo map"
summary: "2D Web Mercator map with pluggable tile providers, offline graticule fallback, distance-based marker clustering, polylines, polygons, toggleable layers, and AOT-safe GeoJSON parsing."
---

<Demo name="Offline-ready Web Mercator map" />

## When to use

`GeoMap` renders an interactive 2D Web Mercator (`EPSG:3857`) map on AwAUI's retained `DrawingSurface`. When `TileProvider` is `null` or offline, it renders a clean latitude/longitude graticule backdrop with zero network requests; when a provider such as `TemplateGeoTileProvider` is supplied, raster tiles composite smoothly beneath vector markers, distance-based clusters, polylines, polygons, and parsed `GeoJson` features.

- **Air-gapped or offline desktop deployments**: ship geographic point clusters, supply routes, and region boundaries using the built-in graticule or custom local tile loaders without requiring external map SDKs or internet connectivity.
- **Global fleet, hub, and route telemetry**: plot hubs with `GeoMarker`, flight or shipping corridors with `GeoPolyline`, and geofence territories with `GeoPolygon`, grouped onto toggleable `GeoLayer` buttons.
- **Dense spatial point sets**: enable `EnableClustering = true` and tune `ClusterRadiusPx` so overlapping markers merge into count bubbles that zoom in automatically on click.
- **GeoJSON overlay ingestion**: pass raw `Point`, `LineString`, `Polygon`, `Feature`, or `FeatureCollection` strings to `GeoJson` for zero-reflection NativeAOT parsing via `GeoJsonParser`.

## When not to use

- **Country/region thematic fill explorer with metric choropleth legends**: use [Choropleth explorer](/arc/choropleth-explorer) when visualizing regional metric intensity rather than pan/zoom tile coordinates.
- **Store or office directory cards paired with pins**: use [Offices map](/arc/offices-map) for pre-composed office location cards and directory lists.
- **3D rotating globe revenue showcase**: use [Revenue globe](/arc/revenue-globe) for spherical 3D visualization.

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

<GeoMap Layers="@_layers"
        Markers="@_markers"
        Polylines="@_routes"
        Center="@(new GeoCoordinate(36.0, -10.0))"
        Zoom="2.0"
        EnableClustering="true"
        ClusterRadiusPx="42"
        Height="400"
        OnMarkerClick="@HandleMarkerClick"
        OnLayerToggle="@HandleLayerToggle" />

@code {
    readonly GeoLayer[] _layers =
    [
        new("hubs", "Hubs", Visible: true),
        new("routes", "Routes", Visible: true),
    ];

    readonly GeoMarker[] _markers =
    [
        new("sf", new GeoCoordinate(37.7749, -122.4194), "San Francisco", LayerId: "hubs"),
        new("ny", new GeoCoordinate(40.7128, -74.0060), "New York", LayerId: "hubs"),
        new("ldn", new GeoCoordinate(51.5072, -0.1276), "London", LayerId: "hubs"),
    ];

    readonly GeoPolyline[] _routes =
    [
        new("us-eu", [new(37.7749, -122.4194), new(40.7128, -74.0060), new(51.5072, -0.1276)], LayerId: "routes"),
    ];

    void HandleMarkerClick(GeoMarker marker) { }
    void HandleLayerToggle(string layerId, bool visible) { }
}
```

### Programmatic C# usage

```csharp
using AwA.Arc.Planning;

var tiles = new TemplateGeoTileProvider(
    urlTemplate: "https://tile.example.com/{z}/{x}/{y}.png",
    attribution: "© Example Map Contributors",
    loader: async (z, x, y, ct) => await LoadCachedBitmapAsync(z, x, y, ct));

var map = new GeoMap
{
    TileProvider = tiles,
    Center = new GeoCoordinate(35.6762, 139.6503),
    Zoom = 5.0,
    MinZoom = 1.0,
    MaxZoom = 18.0,
    GeoJson = geoJsonPayload,
    Height = 460.0,
    OnMapClick = coord => Console.WriteLine($"{coord.Latitude:F4}, {coord.Longitude:F4}"),
};
```

## Anatomy and states

`GeoMap` pairs a compact layer/zoom toolbar (`GeoToolbarLeaf`) with a retained `DrawingSurface` (`[data-slot="arc-geomap-surface"]`):

1. **Toolbar**: provides `−` / `+` zoom buttons, current tabular zoom readout (`z2.0`), **Fit** (`FitAll()`) viewport button, and per-layer visibility toggles (`[data-slot="arc-geomap-layer-toggle"]`) populated from `Layers`.
2. **Offline graticule backdrop**: draws Web Mercator longitude/latitude grid lines (`PaintGraticule`), highlighting the prime meridian and equator with `--arc-border-strong` and adaptive degree step intervals (`30°` down to `0.05°`).
3. **Raster tile overlay**: when `TileProvider` is present, `PaintTiles` computes visible XYZ slippy tiles (`GeoMapEngine.GetVisibleTiles`), loads bitmaps asynchronously without blocking the UI thread, and keeps the graticule visible if any tile fails or is offline.
4. **Vector layers**: paints `Polygons` (supporting outer + inner hole rings), `Polylines`, and distance-clustered `Markers` (cluster badges show member count and zoom in `+2.0` on click).
5. **Attribution footer**: renders `TileProvider.Attribution` in the bottom-right corner when non-empty.

### Interaction states

- **Hovered marker**: increases the marker radius by `2.5px` and fires `OnMarkerHover`.
- **Cluster vs. single marker**: clicking a cluster invokes `OnClusterClick` and zooms in by `2.0` centered on the cluster; clicking an individual marker fires `OnMarkerClick`; clicking empty map space fires `OnMapClick` with unprojected WGS-84 coordinates.
- **Hidden layer**: toggling a `GeoLayer` hides all markers, polylines, and polygons matching its `LayerId` and fires `OnLayerToggle`.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by `GeoMap` and `AwAUI.Arc.Planning`:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-series-2`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`

## Motion

- `GeoMap` paints directly onto `DrawingSurface` during pointer panning, wheel zooming, and tile arrival without DOM rebuilds.
- Toolbar zoom and layer buttons follow `ArcThemeManager.MotionLevel`, disabling CSS button transitions under **Reduced** and **Off**.

## Accessibility and keyboard

- **Semantic roles**: the outer wrapper and `DrawingSurface` expose `role="region"` and `aria-label` (`AriaLabel`, default `"Geographic map"`).
- **Live announcements**: fitting bounds (`FitBounds` / `FitAll`) emits status updates via `[data-slot="arc-planning-announcer"]` (`role="status"`, `aria-live="polite"`).
- **Toolbar labels**: zoom in, zoom out, fit, and layer toggles carry descriptive `aria-label` and `aria-pressed` states.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | Pans the map west or east by `60` screen pixels. |
| `ArrowUp` / `ArrowDown` | Pans the map north or south by `60` screen pixels. |
| `+` / `=` | Zooms in by `1.0` level (clamped to `MaxZoom`). |
| `-` | Zooms out by `1.0` level (clamped to `MinZoom`). |
| `0` | Calls `FitAll()` to frame all visible markers, polylines, and polygons. |

## Responsive and performance notes

- **Responsive**: `Measure` expands to fill the parent width while respecting `Height` (`460` default, minimum `200`).
- **Performance**: `TileProvider` bitmaps are cached by `GeoTileIndex(Z, X, Y)` and disposed on `OnUnmount`; `GeoJsonParser` reads UTF-8 JSON without reflection; `GeoMapEngine.ClusterMarkers` aggregates nearby markers before painting labels.

## API reference

Public properties, read-only state, and callbacks on `GeoMap`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Center` | `GeoCoordinate` | `(20.0, 0.0)` | Initial viewport center in WGS-84 latitude/longitude degrees. |
| `Zoom` | `double` | `2.0` | Initial Web Mercator zoom level. |
| `MinZoom` | `double` | `1.0` | Minimum allowed zoom level. |
| `MaxZoom` | `double` | `18.0` | Maximum allowed zoom level. |
| `EnableClustering` | `bool` | `true` | Enables distance-based clustering of nearby markers. |
| `ClusterRadiusPx` | `double` | `42.0` | Screen-pixel radius used to merge adjacent markers into a `GeoCluster`. |
| `TileProvider` | `IGeoTileProvider?` | `null` | Optional raster tile provider; falls back cleanly to the offline graticule when `null`. |
| `Layers` | `IReadOnlyList<GeoLayer>?` | `null` | Named overlay layers rendered as toggle buttons in the toolbar. |
| `Markers` | `IReadOnlyList<GeoMarker>?` | `null` | Point markers overlaid on the map. |
| `Polylines` | `IReadOnlyList<GeoPolyline>?` | `null` | Polyline path overlays overlaid on the map. |
| `Polygons` | `IReadOnlyList<GeoPolygon>?` | `null` | Polygon area overlays (outer + inner rings). |
| `GeoJson` | `string?` | `null` | Optional GeoJSON string parsed via AOT-safe `GeoJsonParser` into markers, polylines, and polygons. |
| `Height` | `double` | `460` | Viewport height of the map canvas in logical pixels (minimum `200`). |
| `AriaLabel` | `string` | `"Geographic map"` | Accessible name exposed on the root region and drawing surface. |
| `OnMarkerClick` | `Action<GeoMarker>?` | `null` | Invoked when an unclustered marker is clicked. |
| `OnMarkerHover` | `Action<GeoMarker?>?` | `null` | Invoked when pointer hover enters or leaves a marker (`null` on leave). |
| `OnClusterClick` | `Action<GeoCluster>?` | `null` | Invoked when a merged marker cluster is clicked (before zooming in). |
| `OnMapClick` | `Action<GeoCoordinate>?` | `null` | Invoked with unprojected WGS-84 coordinates when empty map space is clicked. |
| `OnViewportChange` | `Action<GeoCoordinate, double>?` | `null` | Invoked with `(center, zoom)` whenever panning or zooming updates the viewport. |
| `OnLayerToggle` | `Action<string, bool>?` | `null` | Invoked with `(layerId, isVisible)` when a layer toggle is clicked. |
| `CurrentCenter` | `GeoCoordinate` | `—` | Read-only current center coordinate of the map viewport. |
| `CurrentZoom` | `double` | `—` | Read-only current zoom level of the map viewport. |
| `CurrentClusters` | `IReadOnlyList<GeoCluster>` | `—` | Read-only clusters and single-marker items computed during the latest paint pass. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `GeoCoordinate` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Latitude` | `double` | `—` | WGS-84 latitude in decimal degrees (`-90..90`). |
| `Longitude` | `double` | `—` | WGS-84 longitude in decimal degrees (`-180..180`). |
| `ClampedLatitude` | `double` | `—` | Latitude clamped to Web Mercator limits (`±85.0511°`). |

### `GeoLayer` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Layer identifier matched against feature `LayerId` properties. |
| `Name` | `string` | `—` | Human-readable layer label shown on the toolbar toggle button. |
| `Visible` | `bool` | `true` | Initial visibility state of the layer. |
| `Opacity` | `float` | `1f` | Layer opacity multiplier (`0..1`). |

### `GeoMarker` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique marker identifier. |
| `Position` | `GeoCoordinate` | `—` | Geographic marker location. |
| `Label` | `string?` | `null` | Optional text badge rendered next to unclustered markers. |
| `Color` | `Color?` | `null` | Optional fill color; defaults to `--arc-accent`. |
| `LayerId` | `string?` | `null` | Optional `GeoLayer.Id` controlling visibility. |
| `Radius` | `float` | `6f` | Circle radius in logical pixels. |
| `Metadata` | `object?` | `null` | Optional domain payload attached to the marker. |

### `GeoPolyline` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique polyline identifier. |
| `Points` | `IReadOnlyList<GeoCoordinate>` | `—` | Ordered vertices along the path. |
| `StrokeColor` | `Color?` | `null` | Optional stroke color; defaults to `--arc-series-2`. |
| `StrokeWidth` | `float` | `2.2f` | Line stroke width in logical pixels. |
| `LayerId` | `string?` | `null` | Optional `GeoLayer.Id` controlling visibility. |
| `Label` | `string?` | `null` | Optional descriptive label for the route. |
| `Metadata` | `object?` | `null` | Optional domain payload attached to the polyline. |

### `GeoPolygon` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique polygon identifier. |
| `Rings` | `IReadOnlyList<IReadOnlyList<GeoCoordinate>>` | `—` | Outer boundary ring followed by optional inner cutout rings. |
| `FillColor` | `Color?` | `null` | Optional interior fill; defaults to `20%` opacity `--arc-accent`. |
| `StrokeColor` | `Color?` | `null` | Optional outline color; defaults to `--arc-accent`. |
| `StrokeWidth` | `float` | `1.6f` | Outline width in logical pixels. |
| `LayerId` | `string?` | `null` | Optional `GeoLayer.Id` controlling visibility. |
| `Label` | `string?` | `null` | Optional descriptive label for the region. |
| `Metadata` | `object?` | `null` | Optional domain payload attached to the polygon. |

### `GeoCluster` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Center` | `GeoCoordinate` | `—` | Centroid geographic coordinate of the cluster. |
| `ScreenPoint` | `Point` | `—` | Projected screen coordinate in surface space. |
| `Members` | `IReadOnlyList<GeoMarker>` | `—` | Contained markers (`Count == 1` when unclustered). |
| `IsCluster` | `bool` | `—` | `true` when `Members.Count > 1`. |
| `Count` | `int` | `—` | Number of markers represented by this cluster item. |

## Related

- [Choropleth explorer](/arc/choropleth-explorer): Regional intensity map block with metric legend and hover inspection.
- [Offices map](/arc/offices-map): Pre-composed office locations map paired with contact directory cards.
- [Revenue globe](/arc/revenue-globe): 3D spherical globe visualization for global regional metrics.
- [Dashboard host](/arc/dashboard-host): Draggable/resizable dashboard container with shared filter bus.

## Source

- `src/AwA.Arc.Planning/GeoMap/GeoMap.cs`
- `src/AwA.Arc.Planning/GeoMap/GeoMapModels.cs`
- `src/AwA.Arc.Planning/GeoMap/GeoMapEngine.cs`
- NuGet package: `AwAUI.Arc.Planning`
