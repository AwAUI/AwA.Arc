# Customer galaxy

> Every customer as a dot sized by revenue and colored by health, turning as a galaxy; group them into clusters, fly in, and read the totals.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Showpieces`
- Class: `AwA.Arc.Blocks.CustomerGalaxy`
- Install package: `AwAUI.Arc.Blocks.Analytics`
- Gallery: https://awaui.com/arc/blocks/customer-galaxy
- Canonical markdown: https://awaui.com/arc/blocks/customer-galaxy.md
- Generated from AwA.Arc `0.1.9`

## Agent selection contract

### Use this when
- Use when you need every customer as a dot sized by revenue and colored by health, turning as a galaxy; group them into clusters, fly in, and read the totals.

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

new CustomerGalaxy
{
    Title = "Customer ARR galaxy",
    OnReady = g => g.SetGroupMode("health"),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides or selects the Arc motion intensity used by this component. |
| `Subtitle` | `string` | `"Every customer plotted by ARR and health, spiraling into clusters by plan, region, or health."` | `set` | `configuration` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `"Customer ARR galaxy"` | `set` | `configuration` | Primary title displayed by the component. |
| `Customers` | `IReadOnlyList<GalaxyCustomer>` | `DefaultCustomers (480)` | `set` | `data` | Accounts with Tier, HealthBand, ArrUsd, Seats, and spiral coordinates. |
| `OnReady` | `Action<CustomerGalaxy>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveFocusBand` | `string` | `not extracted` | `get` | `read-only` | Read-only active focus band state exposed by the component. |
| `ActiveGroupMode` | `string` | `not extracted` | `get` | `read-only` | Read-only active group mode state exposed by the component. |
| `ActiveSelectedId` | `string` | `not extracted` | `get` | `read-only` | Read-only active selected id state exposed by the component. |
| `ActiveZoom` | `double` | `not extracted` | `get` | `read-only` | Read-only active zoom state exposed by the component. |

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

### `GalaxyCustomer` (record)

Customer account node rendered inside CustomerGalaxy.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Tier` | `string` | `` | Text data supplied by the consuming application. |
| `HealthBand` | `string` | `` | Text data supplied by the consuming application. |
| `ArrUsd` | `double` | `` | Numeric value supplied by the consuming application. |
| `Seats` | `int` | `` | Numeric value supplied by the consuming application. |
| `AngleRad` | `double` | `` | Numeric value supplied by the consuming application. |
| `Radius` | `double` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

Customer portfolio galaxy visualizer (1:1 port of official `uiarc.dev/components/blocks/customer-galaxy`): Renders hundreds of accounts as a luminous 3-arm spiral galaxy sized by ARR and colored by health band on a retained DrawingSurface. Smoothly spirals into labeled clusters by Health, Plan (Tier), or Region with 60Hz spring physics, interactive pan &amp; zoom, cluster fly-in from the synced totals panel, direct hover tooltips &amp; dot selection, and zero per-frame DOM rebuilds or idle timers.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Smoothly spirals into labeled clusters by Health, Plan (Tier), or Region with 60Hz spring physics, interactive pan &amp; zoom, cluster fly-in from the synced totals panel, direct hover tooltips &amp; dot selection, and zero per-frame DOM rebuilds or idle timers.

## Responsive and platform behavior

- Smoothly spirals into labeled clusters by Health, Plan (Tier), or Region with 60Hz spring physics, interactive pan &amp; zoom, cluster fly-in from the synced totals panel, direct hover tooltips &amp; dot selection, and zero per-frame DOM rebuilds or idle timers.

## Performance

- Customer portfolio galaxy visualizer (1:1 port of official `uiarc.dev/components/blocks/customer-galaxy`): Renders hundreds of accounts as a luminous 3-arm spiral galaxy sized by ARR and colored by health band on a retained DrawingSurface.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Customer galaxy

480-account luminous 3-arm spiral galaxy sized by ARR and colored by health, spiraling on 60Hz springs into labeled Plan, Region, or Health clusters with cluster fly-in and synced totals.

````csharp
using AwA.Arc.Blocks;

new CustomerGalaxy
{
    Title = "Customer ARR galaxy",
    OnReady = g => g.SetGroupMode("health"),
};
````

### Custom portfolio · Top strategic accounts

Bind a smaller named strategic book while keeping spring clustering, pan/zoom, and health filtering.

````csharp
new CustomerGalaxy
{
    Title = "Strategic accounts watch",
    Customers = strategicAccounts,
};
````

## Related

- [Activity terrain](https://awaui.com/arc/blocks/activity-terrain.md): A week of hourly activity as a 3D terrain: orbit and zoom it, hover an hour for its numbers, fly to a bar, press it flat into a heat map, and read the total, the peak hours and the busiest day beside it.
- [Revenue globe](https://awaui.com/arc/blocks/revenue-globe.md): A live payments map: arcs fly from every city to headquarters on a dotted globe, with a day timeline to replay or scrub and the revenue, regions and top cities beside it.
- [Semantic zoom](https://awaui.com/arc/blocks/semantic-zoom.md): An organization map you zoom through from teams to projects to a single task, each level showing new detail, with breadcrumbs, a minimap, a guided tour and the numbers of whatever is in view.
- [Layout morph](https://awaui.com/arc/blocks/layout-morph.md): One set of cards in six views, from a grid, masonry and list to a fanned stack, a 3D carousel and a helix, with every card flying to its new place.
- [Exploded view](https://awaui.com/arc/blocks/exploded-view.md): A screen that comes apart in 3D: its five layers tip back, separate with callout labels, take turns in focus with a caption each, and close into one screen again.

## Source and validation

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/CustomerGalaxy.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.1.9. Do not edit this file directly; update the generator or its curated metadata.
