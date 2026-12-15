# Semantic zoom

> An organization map you zoom through from teams to projects to a single task, each level showing new detail, with breadcrumbs, a minimap, a guided tour and the numbers of whatever is in view.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Showpieces`
- Class: `AwA.Arc.Blocks.SemanticZoom`
- Install package: `AwAUI.Arc.Blocks.Analytics`
- Gallery: https://awaui.com/arc/blocks/semantic-zoom
- Canonical markdown: https://awaui.com/arc/blocks/semantic-zoom.md
- Generated from AwA.Arc `0.1.9`

## Agent selection contract

### Use this when
- Use when you need an organization map you zoom through from teams to projects to a single task, each level showing new detail, with breadcrumbs, a minimap, a guided tour and the numbers of whatever is in view.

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

new SemanticZoom
{
    Title = "Semantic organization zoom",
    OnReady = map => map.FlyToTeam("platform"),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides or selects the Arc motion intensity used by this component. |
| `Subtitle` | `string` | `"Zoom smoothly across an infinite canvas map: Organization → Teams → Projects → Tasks & People."` | `set` | `configuration` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `"Semantic organization zoom"` | `set` | `configuration` | Primary title displayed by the component. |
| `Teams` | `IReadOnlyList<SemanticTeam>` | `DefaultTeams (3)` | `set` | `data` | Hierarchical teams → projects → tasks & assignees rendered on the map. |
| `OnReady` | `Action<SemanticZoom>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

### `SemanticProject` (record)

Project node visible at depth 2 inside SemanticZoom.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Lead` | `string` | `` | Text data supplied by the consuming application. |
| `ProgressPct` | `int` | `` | Numeric value supplied by the consuming application. |
| `Tasks` | `IReadOnlyList<SemanticTask>` | `` | Collection data supplied by the consuming application. |

### `SemanticTeam` (record)

Organization team cluster visible at depth 1 inside SemanticZoom.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Mission` | `string` | `` | Text data supplied by the consuming application. |
| `Headcount` | `int` | `` | Numeric value supplied by the consuming application. |
| `Velocity` | `int` | `` | Numeric value supplied by the consuming application. |
| `ColorIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `Projects` | `IReadOnlyList<SemanticProject>` | `` | Collection data supplied by the consuming application. |

## Implementation notes

Infinite-zoom semantic organization canvas (1:1 port of official `uiarc.dev/components/blocks/semantic-zoom`): Renders a continuous world-space company map on a retained DrawingSurface where Teams → Projects → Tasks &amp; People smoothly fade in with level-of-detail (LOD) crossfading as the camera zooms in. Features 60Hz spring fly-to camera transitions, drag-to-pan, click-to-fly-in, breadcrumbs, a synchronized interactive minimap, guided tour playback, and a live in-view metrics &amp; people inspector panel with zero text overlap.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Infinite-zoom semantic organization canvas (1:1 port of official `uiarc.dev/components/blocks/semantic-zoom`): Renders a continuous world-space company map on a retained DrawingSurface where Teams → Projects → Tasks &amp; People smoothly fade in with level-of-detail (LOD) crossfading as the camera zooms in.
- Features 60Hz spring fly-to camera transitions, drag-to-pan, click-to-fly-in, breadcrumbs, a synchronized interactive minimap, guided tour playback, and a live in-view metrics &amp; people inspector panel with zero text overlap.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Infinite-zoom semantic organization canvas (1:1 port of official `uiarc.dev/components/blocks/semantic-zoom`): Renders a continuous world-space company map on a retained DrawingSurface where Teams → Projects → Tasks &amp; People smoothly fade in with level-of-detail (LOD) crossfading as the camera zooms in.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Semantic zoom

Continuous infinite-zoom canvas map revealing Organization → Teams → Projects → Tasks & People with LOD crossfading, click-to-fly camera springs, breadcrumbs, guided tour, and synchronized minimap.

````csharp
using AwA.Arc.Blocks;

new SemanticZoom
{
    Title = "Semantic organization zoom",
    OnReady = map => map.FlyToTeam("platform"),
};
````

### Custom hierarchy · Release launch map

Pass custom SemanticTeam trees to map any release train, portfolio, or architecture hierarchy.

````csharp
new SemanticZoom
{
    Title = "v3.0 Launch readiness map",
    Teams = launchTeams,
};
````

## Related

- [Activity terrain](https://awaui.com/arc/blocks/activity-terrain.md): A week of hourly activity as a 3D terrain: orbit and zoom it, hover an hour for its numbers, fly to a bar, press it flat into a heat map, and read the total, the peak hours and the busiest day beside it.
- [Revenue globe](https://awaui.com/arc/blocks/revenue-globe.md): A live payments map: arcs fly from every city to headquarters on a dotted globe, with a day timeline to replay or scrub and the revenue, regions and top cities beside it.
- [Customer galaxy](https://awaui.com/arc/blocks/customer-galaxy.md): Every customer as a dot sized by revenue and colored by health, turning as a galaxy; group them into clusters, fly in, and read the totals.
- [Layout morph](https://awaui.com/arc/blocks/layout-morph.md): One set of cards in six views, from a grid, masonry and list to a fanned stack, a 3D carousel and a helix, with every card flying to its new place.
- [Exploded view](https://awaui.com/arc/blocks/exploded-view.md): A screen that comes apart in 3D: its five layers tip back, separate with callout labels, take turns in focus with a caption each, and close into one screen again.

## Source and validation

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/SemanticZoom.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.1.9. Do not edit this file directly; update the generator or its curated metadata.
