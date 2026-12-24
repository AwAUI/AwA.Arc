---
title: "Customer galaxy"
summary: "Every customer as a dot sized by revenue and colored by health, turning as a galaxy; group them into clusters, fly in, and read the totals."
---

<Demo name="Customer galaxy" />

## When to use

`CustomerGalaxy` — Every customer as a dot sized by revenue and colored by health, turning as a galaxy; group them into clusters, fly in, and read the totals.

- Use when you need every customer as a dot sized by revenue and colored by health, turning as a galaxy; group them into clusters, fly in, and read the totals.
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

### Clusters

Grouped by Plan with non-overlapping sunflower discs and floating two-line cluster headers.

<Demo name="Clusters" />

### Focused cluster

Zoomed smoothly into a single cluster while siblings dim to 16% and totals update to match.

<Demo name="Focused cluster" />

### Side panel

Places the totals, breakdown, and largest accounts beside the galaxy stage.

<Demo name="Side panel" />

### Your data · Strategic accounts

Pass any custom GalaxyCustomer collection while keeping spiral packing, swirl morphing, and pan/zoom.

<Demo name="Your data · Strategic accounts" />

### Narrow container

Responsive single-column stacking below 620px.

<Demo name="Narrow container" />

## Anatomy and states

`CustomerGalaxy` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- 2,400-account interactive Customer Galaxy matching official `uiarc.dev/components/blocks/customer-galaxy`: tilted 2-armed spiral disc (0.677 squash, 0.028 rad/s slow rotation easing to 0 on hover) morphing on staggered wander + clockwise swirl springs (ω 8.3, ζ 0.85, swirl 0.35) into sunflower-packed Plan, Region, Health, and Industry clusters with ShowpieceCamera2D (1×–9× pointer-anchored zoom, pan with rubber-band, spring cluster fly-in, dimming, hovered dot 1.84× growth + 3px ring + detail card, and synced totals & top accounts).
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: 2,400-account interactive Customer Galaxy matching official `uiarc.dev/components/blocks/customer-galaxy`: tilted 2-armed spiral disc (0.677 squash, 0.028 rad/s slow rotation easing to 0 on hover) morphing on staggered wander + clockwise swirl springs (ω 8.3, ζ 0.85, swirl 0.35) into sunflower-packed Plan, Region, Health, and Industry clusters with ShowpieceCamera2D (1×–9× pointer-anchored zoom, pan with rubber-band, spring cluster fly-in, dimming, hovered dot 1.84× growth + 3px ring + detail card, and synced totals & top accounts).

## API reference

Public properties and callbacks on `CustomerGalaxy`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoRotate` | `bool` | `false` | Enables gentle 0.028 rad/s rotation that pauses smoothly when hovering. |
| `CompactLayout` | `bool` | `false` | Controls the compact layout behavior or state. |
| `InitialFocusCluster` | `string?` | `null` | Text value controlling the component's initial focus cluster content. |
| `InitialGroupMode` | `string` | `"all"` | "all", "plan", "region", "health", or "industry". |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides or selects the Arc motion intensity used by this component. |
| `SidePanel` | `bool` | `false` | Places totals and breakdown in a side column beside the stage. |
| `Subtitle` | `string` | `"2,400 accounts sized by monthly revenue and colored by health."` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `"Customer galaxy"` | Primary title displayed by the component. |
| `Customers` | `IReadOnlyList<GalaxyCustomer>` | `DefaultCustomers (2,400)` | Seeded 2,400-account dataset (~$6M MRR). |
| `OnReady` | `Action<CustomerGalaxy>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveGroupMode` | `string` | `not extracted` | Read-only active group mode state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `GalaxyCustomer` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Tier` | `string` | `—` | Text data supplied by the consuming application. |
| `HealthBand` | `string` | `—` | Text data supplied by the consuming application. |
| `ArrUsd` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Seats` | `int` | `—` | Numeric value supplied by the consuming application. |
| `AngleRad` | `double` | `—` | Numeric value supplied by the consuming application. |
| `RadiusNorm` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Region` | `string` | `—` | Text data supplied by the consuming application. |
| `Industry` | `string` | `—` | Text data supplied by the consuming application. |
| `Owner` | `string` | `—` | Text data supplied by the consuming application. |
| `Note` | `string` | `—` | Text data supplied by the consuming application. |
| `MrrUsd` | `double` | `—` | Numeric value supplied by the consuming application. |

## Related

- [Activity terrain](/arc/activity-terrain): A week of hourly activity as a 3D terrain: orbit and zoom it, hover an hour for its numbers, fly to a bar, press it flat into a heat map, and read the total, the peak hours and the busiest day beside it.
- [Revenue globe](/arc/revenue-globe): A live payments map: arcs fly from every city to headquarters on a dotted globe, with a day timeline to replay or scrub and the revenue, regions and top cities beside it.
- [Semantic zoom](/arc/semantic-zoom): An organization map you zoom through from teams to projects to a single task, each level showing new detail, with breadcrumbs, a minimap, a guided tour and the numbers of whatever is in view.
- [Layout morph](/arc/layout-morph): One set of cards in six views, from a grid, masonry and list to a fanned stack, a 3D carousel and a helix, with every card flying to its new place.
- [Exploded view](/arc/exploded-view): A screen that comes apart in 3D: its five layers tip back, separate with callout labels, take turns in focus with a caption each, and close into one screen again.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/CustomerGalaxy.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
