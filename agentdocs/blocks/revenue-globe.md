# Revenue globe

> A live payments map: arcs fly from every city to headquarters on a dotted globe, with a day timeline to replay or scrub and the revenue, regions and top cities beside it.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Showpieces`
- Class: `AwA.Arc.Blocks.RevenueGlobe`
- Install package: `AwAUI.Arc.Blocks.Analytics`
- Gallery: https://awaui.com/arc/blocks/revenue-globe
- Canonical markdown: https://awaui.com/arc/blocks/revenue-globe.md
- Generated from AwA.Arc `0.1.9`

## Agent selection contract

### Use this when
- Use when you need a live payments map: arcs fly from every city to headquarters on a dotted globe, with a day timeline to replay or scrub and the revenue, regions and top cities beside it.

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

new RevenueGlobe
{
    Title = "Global live revenue globe",
    OnReady = globe => globe.SelectCity("Tokyo"),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides or selects the Arc motion intensity used by this component. |
| `Subtitle` | `string` | `"Live payment arcs streaming from customer cities to San Francisco HQ across 24 UTC hours."` | `set` | `configuration` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `"Global live revenue globe"` | `set` | `configuration` | Primary title displayed by the component. |
| `Cities` | `IReadOnlyList<RevenueCityFlow>` | `DefaultCities (12)` | `set` | `data` | Origin cities with lat/lon coordinates, region, and daily USD revenue. |
| `OnReady` | `Action<RevenueGlobe>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveCity` | `string?` | `not extracted` | `get` | `read-only` | Read-only active city state exposed by the component. |
| `ActiveHour` | `int` | `not extracted` | `get` | `read-only` | Read-only active hour state exposed by the component. |
| `ActiveRegion` | `string` | `not extracted` | `get` | `read-only` | Read-only active region state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only is playing state exposed by the component. |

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

### `RevenueCityFlow` (record)

One origin city streaming payments toward headquarters in RevenueGlobe.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `City` | `string` | `` | Text data supplied by the consuming application. |
| `Region` | `string` | `` | Text data supplied by the consuming application. |
| `LatDeg` | `double` | `` | Numeric value supplied by the consuming application. |
| `LonDeg` | `double` | `` | Numeric value supplied by the consuming application. |
| `DayUsd` | `double` | `` | Numeric value supplied by the consuming application. |
| `SharePct` | `double` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

Live global revenue globe (1:1 port of official `uiarc.dev/components/blocks/revenue-globe`): Renders an embedded Natural Earth 1:110m Fibonacci-dotted 3D globe on a retained DrawingSurface with lifted great-circle payment arcs streaming into San Francisco HQ, geodesic launch &amp; arrival rings, drag-to-orbit with inertia &amp; latitude rubber-banding, smooth camera fly-to, scrubbable 24-hour UTC replay timeline, live regional breakdown, and top origin cities with zero per-frame DOM rebuilds and zero idle timers.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Live global revenue globe (1:1 port of official `uiarc.dev/components/blocks/revenue-globe`): Renders an embedded Natural Earth 1:110m Fibonacci-dotted 3D globe on a retained DrawingSurface with lifted great-circle payment arcs streaming into San Francisco HQ, geodesic launch &amp; arrival rings, drag-to-orbit with inertia &amp; latitude rubber-banding, smooth camera fly-to, scrubbable 24-hour UTC replay timeline, live regional breakdown, and top origin cities with zero per-frame DOM rebuilds and zero idle timers.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Revenue globe

Natural Earth 1:110m Fibonacci-dotted 3D globe with live payment arcs flying to San Francisco HQ, geodesic launch & arrival rings, 24-hour UTC replay timeline, and interactive region & city drilldowns.

````csharp
using AwA.Arc.Blocks;

new RevenueGlobe
{
    Title = "Global live revenue globe",
    OnReady = globe => globe.SelectCity("Tokyo"),
};
````

### Custom cities · Enterprise EMEA & APAC corridor

Provide custom RevenueCityFlow coordinates and daily volume to focus on specific markets.

````csharp
new RevenueGlobe
{
    Title = "EMEA & APAC settlement corridor",
    Cities =
    [
        new("Zurich", "EMEA", 47.37, 8.54, 142_600, 24.0),
        new("Tokyo", "APAC", 35.68, 139.69, 128_900, 21.6),
    ],
};
````

## Related

- [Activity terrain](https://awaui.com/arc/blocks/activity-terrain.md): A week of hourly activity as a 3D terrain: orbit and zoom it, hover an hour for its numbers, fly to a bar, press it flat into a heat map, and read the total, the peak hours and the busiest day beside it.
- [Customer galaxy](https://awaui.com/arc/blocks/customer-galaxy.md): Every customer as a dot sized by revenue and colored by health, turning as a galaxy; group them into clusters, fly in, and read the totals.
- [Semantic zoom](https://awaui.com/arc/blocks/semantic-zoom.md): An organization map you zoom through from teams to projects to a single task, each level showing new detail, with breadcrumbs, a minimap, a guided tour and the numbers of whatever is in view.
- [Layout morph](https://awaui.com/arc/blocks/layout-morph.md): One set of cards in six views, from a grid, masonry and list to a fanned stack, a 3D carousel and a helix, with every card flying to its new place.
- [Exploded view](https://awaui.com/arc/blocks/exploded-view.md): A screen that comes apart in 3D: its five layers tip back, separate with callout labels, take turns in focus with a caption each, and close into one screen again.

## Source and validation

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/RevenueGlobe.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.1.9. Do not edit this file directly; update the generator or its curated metadata.
