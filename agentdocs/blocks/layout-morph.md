# Layout morph

> One set of cards in six views, from a grid, masonry and list to a fanned stack, a 3D carousel and a helix, with every card flying to its new place.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Showpieces`
- Class: `AwA.Arc.Blocks.LayoutMorph`
- Install package: `AwAUI.Arc.Blocks.Analytics`
- Gallery: https://awaui.com/arc/blocks/layout-morph
- Canonical markdown: https://awaui.com/arc/blocks/layout-morph.md
- Generated from AwA.Arc `0.1.9`

## Agent selection contract

### Use this when
- Use when you need one set of cards in six views, from a grid, masonry and list to a fanned stack, a 3D carousel and a helix, with every card flying to its new place.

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

new LayoutMorph
{
    Title = "Multi-layout gallery morph",
    OnReady = morph => morph.SetMode("helix"),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides or selects the Arc motion intensity used by this component. |
| `Subtitle` | `string` | `"24 cards flying on springs between Grid, Masonry, List, Fan, Carousel, and a 3D Helix."` | `set` | `configuration` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `"Multi-layout gallery morph"` | `set` | `configuration` | Primary title displayed by the component. |
| `Items` | `IReadOnlyList<MorphCardItem>` | `DefaultItems (24)` | `set` | `data` | Cards rendered with procedural artwork, category, metric, and detail. |
| `OnReady` | `Action<LayoutMorph>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveCardId` | `string` | `not extracted` | `get` | `read-only` | Read-only active card id state exposed by the component. |
| `ActiveMode` | `string` | `not extracted` | `get` | `read-only` | Read-only active mode state exposed by the component. |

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

### `MorphCardItem` (record)

Morphable card item displayed across the six spatial layouts in LayoutMorph.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Category` | `string` | `` | Text data supplied by the consuming application. |
| `Metric` | `string` | `` | Text data supplied by the consuming application. |
| `Detail` | `string` | `` | Text data supplied by the consuming application. |
| `ColorIndex` | `int` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

Spatial multi-layout gallery (1:1 port of official `uiarc.dev/components/blocks/layout-morph`): Renders a curated 24-card gallery on a retained DrawingSurface where every card smoothly flies along staggered 60Hz spring trajectories between Grid, Masonry, List, Fan, Carousel, and 3D Helix views—complete with procedural cover artwork, drag-to-spin / scrub physics in spatial modes, an expandable open-card detail view with bookmarking, and zero per-frame DOM rebuilds or idle timers.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Spatial multi-layout gallery (1:1 port of official `uiarc.dev/components/blocks/layout-morph`): Renders a curated 24-card gallery on a retained DrawingSurface where every card smoothly flies along staggered 60Hz spring trajectories between Grid, Masonry, List, Fan, Carousel, and 3D Helix views—complete with procedural cover artwork, drag-to-spin / scrub physics in spatial modes, an expandable open-card detail view with bookmarking, and zero per-frame DOM rebuilds or idle timers.

## Responsive and platform behavior

- Spatial multi-layout gallery (1:1 port of official `uiarc.dev/components/blocks/layout-morph`): Renders a curated 24-card gallery on a retained DrawingSurface where every card smoothly flies along staggered 60Hz spring trajectories between Grid, Masonry, List, Fan, Carousel, and 3D Helix views—complete with procedural cover artwork, drag-to-spin / scrub physics in spatial modes, an expandable open-card detail view with bookmarking, and zero per-frame DOM rebuilds or idle timers.

## Performance

- Spatial multi-layout gallery (1:1 port of official `uiarc.dev/components/blocks/layout-morph`): Renders a curated 24-card gallery on a retained DrawingSurface where every card smoothly flies along staggered 60Hz spring trajectories between Grid, Masonry, List, Fan, Carousel, and 3D Helix views—complete with procedural cover artwork, drag-to-spin / scrub physics in spatial modes, an expandable open-card detail view with bookmarking, and zero per-frame DOM rebuilds or idle timers.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Layout morph

24 curated cards flying on staggered 60Hz springs across Grid, Masonry, List, Fan, Carousel, and 3D Helix views—complete with drag-to-spin physics and an open-card detail view.

````csharp
using AwA.Arc.Blocks;

new LayoutMorph
{
    Title = "Multi-layout gallery morph",
    OnReady = morph => morph.SetMode("helix"),
};
````

### Custom collection · Design tokens & primitives

Reuse LayoutMorph with any MorphCardItem set for product catalogs, team rosters, or media galleries.

````csharp
new LayoutMorph
{
    Title = "Arc design system modules",
    Items = designModules,
};
````

## Related

- [Activity terrain](https://awaui.com/arc/blocks/activity-terrain.md): A week of hourly activity as a 3D terrain: orbit and zoom it, hover an hour for its numbers, fly to a bar, press it flat into a heat map, and read the total, the peak hours and the busiest day beside it.
- [Revenue globe](https://awaui.com/arc/blocks/revenue-globe.md): A live payments map: arcs fly from every city to headquarters on a dotted globe, with a day timeline to replay or scrub and the revenue, regions and top cities beside it.
- [Customer galaxy](https://awaui.com/arc/blocks/customer-galaxy.md): Every customer as a dot sized by revenue and colored by health, turning as a galaxy; group them into clusters, fly in, and read the totals.
- [Semantic zoom](https://awaui.com/arc/blocks/semantic-zoom.md): An organization map you zoom through from teams to projects to a single task, each level showing new detail, with breadcrumbs, a minimap, a guided tour and the numbers of whatever is in view.
- [Exploded view](https://awaui.com/arc/blocks/exploded-view.md): A screen that comes apart in 3D: its five layers tip back, separate with callout labels, take turns in focus with a caption each, and close into one screen again.

## Source and validation

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/LayoutMorph.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.1.9. Do not edit this file directly; update the generator or its curated metadata.
