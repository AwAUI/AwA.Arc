# Exploded view

> A screen that comes apart in 3D: its five layers tip back, separate with callout labels, take turns in focus with a caption each, and close into one screen again.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Showpieces`
- Class: `AwA.Arc.Blocks.ExplodedView`
- Install package: `AwAUI.Arc.Blocks.Analytics`
- Gallery: https://awaui.com/arc/blocks/exploded-view
- Canonical markdown: https://awaui.com/arc/blocks/exploded-view.md
- Generated from AwA.Arc `0.1.9`

## Agent selection contract

### Use this when
- Use when you need a screen that comes apart in 3D: its five layers tip back, separate with callout labels, take turns in focus with a caption each, and close into one screen again.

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

new ExplodedView
{
    Title = "Built in layers",
    OnStopChange = stop => Console.WriteLine($"Stop {stop}"),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides or selects the Arc motion intensity used by this component. |
| `Subtitle` | `string` | `"Take the Tally home screen apart. Five 3D layers separate with callout labels, take turns in focus, and close into one calm surface."` | `set` | `configuration` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `"Built in layers"` | `set` | `configuration` | Primary title displayed by the component. |
| `Layers` | `IReadOnlyList<ExplodedLayer>` | `DefaultLayers (5)` | `set` | `data` | Five layers bottom-to-top: Surface, Layout Grid, Content, Controls, Floating. |
| `OnReady` | `Action<ExplodedView>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnStopChange` | `Action<int>?` | `null` | `set` | `callback` | Callback fired whenever the focused story stop changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveExplodePercent` | `double` | `not extracted` | `get` | `read-only` | Read-only active explode percent state exposed by the component. |
| `ActiveLayerId` | `string` | `not extracted` | `get` | `read-only` | Read-only active layer id state exposed by the component. |
| `ActiveStopIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only active stop index state exposed by the component. |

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

### `ExplodedLayer` (record)

One stratum in the 3D layered UI stack rendered by ExplodedView.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Role` | `string` | `` | Text data supplied by the consuming application. |
| `Description` | `string` | `` | Human-readable descriptive text. |
| `ColorIndex` | `int` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

Layered 3D exploded UI product view (1:1 port of official `uiarc.dev/components/blocks/exploded-view`): Renders a live 5-layer Tally budgeting phone screen (`Surface`, `Layout Grid`, `Content`, `Controls`, `Floating Overlay`) in true 3D perspective projection on a retained DrawingSurface. As the stack explodes, the phone screen tilts back, all five strata separate cleanly with realistic 3D UI artwork and drop shadows, flat-space callout labels with leader lines follow each layer, and 7 story stops (Assembled → 5 layers → Reassembled) take each layer into focus with zero per-frame DOM rebuilds and zero idle timers.

## Accessibility and interaction

- A screen that comes apart in 3D: its five layers tip back, separate with callout labels, take turns in focus with a caption each, and close into one screen again.
- As the stack explodes, the phone screen tilts back, all five strata separate cleanly with realistic 3D UI artwork and drop shadows, flat-space callout labels with leader lines follow each layer, and 7 story stops (Assembled → 5 layers → Reassembled) take each layer into focus with zero per-frame DOM rebuilds and zero idle timers.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Layered 3D exploded UI product view (1:1 port of official `uiarc.dev/components/blocks/exploded-view`): Renders a live 5-layer Tally budgeting phone screen (`Surface`, `Layout Grid`, `Content`, `Controls`, `Floating Overlay`) in true 3D perspective projection on a retained DrawingSurface.

## Performance

- Layered 3D exploded UI product view (1:1 port of official `uiarc.dev/components/blocks/exploded-view`): Renders a live 5-layer Tally budgeting phone screen (`Surface`, `Layout Grid`, `Content`, `Controls`, `Floating Overlay`) in true 3D perspective projection on a retained DrawingSurface.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Exploded view

Live 5-layer Tally phone screen built in 3D perspective: layers tip back, separate with flat-space callout labels & leader lines, take turns in focus across 7 story stops, and reassemble into one calm surface.

````csharp
using AwA.Arc.Blocks;

new ExplodedView
{
    Title = "Built in layers",
    OnStopChange = stop => Console.WriteLine($"Stop {stop}"),
};
````

### Custom stack · Platform architecture layers

Supply custom ExplodedLayer metadata to explain system architecture, design tokens, or hardware strata.

````csharp
new ExplodedView
{
    Title = "Runtime architecture stack",
    Layers = architectureLayers,
};
````

## Related

- [Activity terrain](https://awaui.com/arc/blocks/activity-terrain.md): A week of hourly activity as a 3D terrain: orbit and zoom it, hover an hour for its numbers, fly to a bar, press it flat into a heat map, and read the total, the peak hours and the busiest day beside it.
- [Revenue globe](https://awaui.com/arc/blocks/revenue-globe.md): A live payments map: arcs fly from every city to headquarters on a dotted globe, with a day timeline to replay or scrub and the revenue, regions and top cities beside it.
- [Customer galaxy](https://awaui.com/arc/blocks/customer-galaxy.md): Every customer as a dot sized by revenue and colored by health, turning as a galaxy; group them into clusters, fly in, and read the totals.
- [Semantic zoom](https://awaui.com/arc/blocks/semantic-zoom.md): An organization map you zoom through from teams to projects to a single task, each level showing new detail, with breadcrumbs, a minimap, a guided tour and the numbers of whatever is in view.
- [Layout morph](https://awaui.com/arc/blocks/layout-morph.md): One set of cards in six views, from a grid, masonry and list to a fanned stack, a 3D carousel and a helix, with every card flying to its new place.

## Source and validation

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/ExplodedView.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.1.9. Do not edit this file directly; update the generator or its curated metadata.
