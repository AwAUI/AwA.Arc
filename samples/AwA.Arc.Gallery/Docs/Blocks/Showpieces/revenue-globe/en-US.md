---
title: "Revenue globe"
summary: "A live payments map: arcs fly from every city to headquarters on a dotted globe, with a day timeline to replay or scrub and the revenue, regions and top cities beside it."
---

<Demo name="Revenue globe" />

## When to use

`RevenueGlobe` — A live payments map: arcs fly from every city to headquarters on a dotted globe, with a day timeline to replay or scrub and the revenue, regions and top cities beside it.

- Use when you need a live payments map: arcs fly from every city to headquarters on a dotted globe, with a day timeline to replay or scrub and the revenue, regions and top cities beside it.
- **Rapid product scaffolding**: drop complete, theme-token-consistent sections into dashboards, marketing sites, or SaaS consoles.
- **Consistent interaction patterns**: reuse battle-tested headers, auth flows, billing views, and empty states across teams.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Blocks.Analytics` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Playback & replay

24-hour UTC timeline replay running at 1500× speed with continuous payment arcs, arrival rings, and cumulative regional forecasts.

<Demo name="Playback & replay" />

### Selection & region focus

Selecting a region flies along a great circle to its revenue-weighted centroid, dims other regions, and labels the top three cities with haloed rings.

<Demo name="Selection & region focus" />

### Live feed

Push live orders directly into the globe via AddPayment(city, amount) to launch arcs and increment today's totals.

<Demo name="Live feed" />

### Reduced motion

Under Reduced motion, drift and flying arcs give way to calm static still arcs.

<Demo name="Reduced motion" />

### Narrow container

Stacks the globe and regional breakdown vertically for narrow viewports.

<Demo name="Narrow container" />

## Anatomy and states

`RevenueGlobe` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## API reference

Public properties and callbacks on `RevenueGlobe`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoDrift` | `bool` | `false` | Enables idle ±43° back-and-forth yaw drift (4°/s) and ambient payment arcs. |
| `AutoPlay` | `bool` | `false` | Starts 24-hour UTC replay automatically. |
| `CompactLayout` | `bool` | `false` | Controls the compact layout behavior or state. |
| `CurrencySymbol` | `string` | `"$"` | Text value controlling the component's currency symbol content. |
| `HeadquartersLat` | `double` | `39.74` | Controls the headquarters lat setting. |
| `HeadquartersLon` | `double` | `-104.99` | Controls the headquarters lon setting. |
| `HeadquartersName` | `string` | `"Denver"` | Text value controlling the component's headquarters name content. |
| `InitialHour` | `double` | `14.5` | Controls the initial hour setting. |
| `InitialSelectedCity` | `string?` | `null` | Text value controlling the component's initial selected city content. |
| `InitialSelectedRegion` | `string?` | `null` | Text value controlling the component's initial selected region content. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides or selects the Arc motion intensity used by this component. |
| `Subtitle` | `string` | `"Global payment arcs settling into Denver HQ across 24 UTC hours."` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `"Live revenue"` | Primary title displayed by the component. |
| `Cities` | `IReadOnlyList<RevenueCityFlow>` | `DefaultCities (41)` | Global cities with coordinates, region, and daily volume. |
| `OnReady` | `Action<RevenueGlobe>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveCity` | `string?` | `not extracted` | Read-only active city state exposed by the component. |
| `ActiveHour` | `int` | `not extracted` | Read-only active hour state exposed by the component. |
| `ActiveRegion` | `string` | `not extracted` | Read-only active region state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | Read-only is playing state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `RevenueCityFlow` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `City` | `string` | `—` | Text data supplied by the consuming application. |
| `Region` | `string` | `—` | Text data supplied by the consuming application. |
| `LatDeg` | `double` | `—` | Numeric value supplied by the consuming application. |
| `LonDeg` | `double` | `—` | Numeric value supplied by the consuming application. |
| `DayUsd` | `double` | `—` | Numeric value supplied by the consuming application. |
| `SharePct` | `double` | `—` | Numeric value supplied by the consuming application. |

## Related

- [Activity terrain](/arc/activity-terrain): A week of hourly activity as a 3D terrain: orbit and zoom it, hover an hour for its numbers, fly to a bar, press it flat into a heat map, and read the total, the peak hours and the busiest day beside it.
- [Customer galaxy](/arc/customer-galaxy): Every customer as a dot sized by revenue and colored by health, turning as a galaxy; group them into clusters, fly in, and read the totals.
- [Semantic zoom](/arc/semantic-zoom): An organization map you zoom through from teams to projects to a single task, each level showing new detail, with breadcrumbs, a minimap, a guided tour and the numbers of whatever is in view.
- [Layout morph](/arc/layout-morph): One set of cards in six views, from a grid, masonry and list to a fanned stack, a 3D carousel and a helix, with every card flying to its new place.
- [Exploded view](/arc/exploded-view): A screen that comes apart in 3D: its five layers tip back, separate with callout labels, take turns in focus with a caption each, and close into one screen again.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/RevenueGlobe.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
