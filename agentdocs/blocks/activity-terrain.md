# Activity terrain

> A week of hourly activity as a 3D terrain: orbit and zoom it, hover an hour for its numbers, fly to a bar, press it flat into a heat map, and read the total, the peak hours and the busiest day beside it.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Showpieces`
- Class: `AwA.Arc.Blocks.ActivityTerrain`
- Install package: `AwAUI.Arc.Blocks.Analytics`
- Gallery: https://awaui.com/arc/blocks/activity-terrain
- Canonical markdown: https://awaui.com/arc/blocks/activity-terrain.md
- Generated from AwA.Arc `0.1.9`

## Agent selection contract

### Use this when
- Use when you need a week of hourly activity as a 3D terrain: orbit and zoom it, hover an hour for its numbers, fly to a bar, press it flat into a heat map, and read the total, the peak hours and the busiest day beside it.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Blocks;

new ActivityTerrain
{
    Title = "Activity terrain",
    Subtitle = "Drag to orbit, click a peak to fly in, or flatten into a 2D heatmap.",
    OnReady = terrain => terrain.SetOrbit(-32),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `MotionLevel` | `ArcMotionLevel?` | `Theme default` | `set` | `configuration` | Full springs & inertia, or instant snap when Reduced/Off. |
| `Subtitle` | `string` | `"A week of hourly activity in 3D: drag to orbit, click a peak to fly in, or press flat into a heatmap."` | `set` | `configuration` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `"Activity terrain"` | `set` | `configuration` | Primary title displayed by the component. |
| `Days` | `IReadOnlyList<ActivityDaySeries>?` | `null` | `set` | `data` | Optional custom 7×24 hourly dataset overriding built-in metrics. |
| `Metrics` | `IReadOnlyList<ActivityTerrainMetric>` | `DefaultMetrics (3)` | `set` | `data` | Selectable 7×24 weekly metrics with spring bar morphing. |
| `OnReady` | `Action<ActivityTerrain>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveDayIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only active day index state exposed by the component. |
| `ActiveHourIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only active hour index state exposed by the component. |
| `ActiveMetricId` | `string` | `not extracted` | `get` | `read-only` | Read-only active metric id state exposed by the component. |
| `ActiveOrbitDeg` | `double` | `not extracted` | `get` | `read-only` | Read-only active orbit deg state exposed by the component. |
| `ActiveViewMode` | `string` | `not extracted` | `get` | `read-only` | Read-only active view mode state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ActivityDaySeries` (record)

One day of 24 hourly activity buckets rendered by ActivityTerrain.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Day` | `string` | `` | Text data supplied by the consuming application. |
| `Hours` | `IReadOnlyList<double>` | `` | Collection data supplied by the consuming application. |

### `ActivityTerrainMetric` (record)

Metric dataset selectable inside ActivityTerrain.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Unit` | `string` | `` | Text data supplied by the consuming application. |
| `Days` | `IReadOnlyList<ActivityDaySeries>` | `` | Collection data supplied by the consuming application. |

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

## Implementation notes

3D weekly hourly activity terrain (1:1 port of official `uiarc.dev/components/blocks/activity-terrain`): Renders a 7×24 hourly extruded 3D bar terrain on a retained DrawingSurface with depth-sorted isometric/perspective faces, smooth 60Hz spring flattening into a top-down 2D heatmap, metric switching with staggered spring bar morphing, drag-to-orbit with inertia, zoom controls, direct 3D bar hover tooltip &amp; click-to-fly focus, and a synced summary panel with weekly total, busiest day, and clickable peak hours.

## Accessibility and interaction

- 3D weekly hourly activity terrain (1:1 port of official `uiarc.dev/components/blocks/activity-terrain`): Renders a 7×24 hourly extruded 3D bar terrain on a retained DrawingSurface with depth-sorted isometric/perspective faces, smooth 60Hz spring flattening into a top-down 2D heatmap, metric switching with staggered spring bar morphing, drag-to-orbit with inertia, zoom controls, direct 3D bar hover tooltip &amp; click-to-fly focus, and a synced summary panel with weekly total, busiest day, and clickable peak hours.

## Motion

- 3D weekly hourly activity terrain (1:1 port of official `uiarc.dev/components/blocks/activity-terrain`): Renders a 7×24 hourly extruded 3D bar terrain on a retained DrawingSurface with depth-sorted isometric/perspective faces, smooth 60Hz spring flattening into a top-down 2D heatmap, metric switching with staggered spring bar morphing, drag-to-orbit with inertia, zoom controls, direct 3D bar hover tooltip &amp; click-to-fly focus, and a synced summary panel with weekly total, busiest day, and clickable peak hours.

## Responsive and platform behavior

- A week of hourly activity as a 3D terrain: orbit and zoom it, hover an hour for its numbers, fly to a bar, press it flat into a heat map, and read the total, the peak hours and the busiest day beside it.
- 3D weekly hourly activity terrain (1:1 port of official `uiarc.dev/components/blocks/activity-terrain`): Renders a 7×24 hourly extruded 3D bar terrain on a retained DrawingSurface with depth-sorted isometric/perspective faces, smooth 60Hz spring flattening into a top-down 2D heatmap, metric switching with staggered spring bar morphing, drag-to-orbit with inertia, zoom controls, direct 3D bar hover tooltip &amp; click-to-fly focus, and a synced summary panel with weekly total, busiest day, and clickable peak hours.

## Performance

- 3D weekly hourly activity terrain (1:1 port of official `uiarc.dev/components/blocks/activity-terrain`): Renders a 7×24 hourly extruded 3D bar terrain on a retained DrawingSurface with depth-sorted isometric/perspective faces, smooth 60Hz spring flattening into a top-down 2D heatmap, metric switching with staggered spring bar morphing, drag-to-orbit with inertia, zoom controls, direct 3D bar hover tooltip &amp; click-to-fly focus, and a synced summary panel with weekly total, busiest day, and clickable peak hours.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Activity terrain

Interactive 7×24 hourly 3D activity terrain with 3 selectable metrics, drag-to-orbit with inertia, click-to-fly peak hours, and smooth spring flattening into a 2D heatmap.

````csharp
using AwA.Arc.Blocks;

new ActivityTerrain
{
    Title = "Activity terrain",
    Subtitle = "Drag to orbit, click a peak to fly in, or flatten into a 2D heatmap.",
    OnReady = terrain => terrain.SetOrbit(-32),
};
````

### Custom dataset · Support ticket bursts

Pass your own 7×24 ActivityDaySeries list to visualize any weekly operational rhythm.

````csharp
new ActivityTerrain
{
    Title = "Support queue load",
    Days = mySevenByTwentyFourSeries,
};
````

## Related

- [Revenue globe](https://awaui.com/arc/blocks/revenue-globe.md): A live payments map: arcs fly from every city to headquarters on a dotted globe, with a day timeline to replay or scrub and the revenue, regions and top cities beside it.
- [Customer galaxy](https://awaui.com/arc/blocks/customer-galaxy.md): Every customer as a dot sized by revenue and colored by health, turning as a galaxy; group them into clusters, fly in, and read the totals.
- [Semantic zoom](https://awaui.com/arc/blocks/semantic-zoom.md): An organization map you zoom through from teams to projects to a single task, each level showing new detail, with breadcrumbs, a minimap, a guided tour and the numbers of whatever is in view.
- [Layout morph](https://awaui.com/arc/blocks/layout-morph.md): One set of cards in six views, from a grid, masonry and list to a fanned stack, a 3D carousel and a helix, with every card flying to its new place.
- [Exploded view](https://awaui.com/arc/blocks/exploded-view.md): A screen that comes apart in 3D: its five layers tip back, separate with callout labels, take turns in focus with a caption each, and close into one screen again.

## Source and validation

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/ActivityTerrain.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.1.9. Do not edit this file directly; update the generator or its curated metadata.
