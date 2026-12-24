---
title: "Semantic zoom"
summary: "An organization map you zoom through from teams to projects to a single task, each level showing new detail, with breadcrumbs, a minimap, a guided tour and the numbers of whatever is in view."
---

<Demo name="Semantic zoom" />

## When to use

`SemanticZoom` — An organization map you zoom through from teams to projects to a single task, each level showing new detail, with breadcrumbs, a minimap, a guided tour and the numbers of whatever is in view.

- Use when you need an organization map you zoom through from teams to projects to a single task, each level showing new detail, with breadcrumbs, a minimap, a guided tour and the numbers of whatever is in view.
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

### Guided tour

Runs the 7-stop automated van Wijk camera tour from Operations down to individual task checklists and back out; any pan or click hands control back immediately.

<Demo name="Guided tour" />

### Side panel

Syncs a side inspector listing the current scope's children or interactive task checklist.

<Demo name="Side panel" />

### Your data · Release launch map

Pass any SemanticTeam hierarchy to map release trains, engineering portfolios, or architecture trees.

<Demo name="Your data · Release launch map" />

### Narrow container

Compact framing for smaller screens with responsive stage height.

<Demo name="Narrow container" />

## Anatomy and states

`SemanticZoom` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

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
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## API reference

Public properties and callbacks on `SemanticZoom`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoStartTour` | `bool` | `false` | Starts the 7-stop guided van Wijk tour automatically. |
| `CompactLayout` | `bool` | `false` | Controls the compact layout behavior or state. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides or selects the Arc motion intensity used by this component. |
| `SidePanel` | `bool` | `false` | Displays a synced scope & checklist inspector beside the map. |
| `Subtitle` | `string` | `"Zoom from the organization down to every team, project, task, and live checklist."` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `"Harbor Line Transit"` | Primary title displayed by the component. |
| `Teams` | `IReadOnlyList<SemanticTeam>` | `DefaultTeams (5)` | Harbor Line Transit: 5 teams, 22 projects, ~150 tasks. |
| `OnReady` | `Action<SemanticZoom>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `SemanticProject` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Owner` | `string` | `—` | Text data supplied by the consuming application. |
| `ProgressPct` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Tasks` | `IReadOnlyList<SemanticTask>` | `—` | Collection data supplied by the consuming application. |
| `Description` | `string` | `—` | Human-readable descriptive text. |

### `SemanticTeam` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Description` | `string` | `—` | Human-readable descriptive text. |
| `Headcount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `VelocityPts` | `int` | `—` | Numeric value supplied by the consuming application. |
| `ActiveAlerts` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Projects` | `IReadOnlyList<SemanticProject>` | `—` | Collection data supplied by the consuming application. |
| `Lead` | `string` | `—` | Text data supplied by the consuming application. |

## Related

- [Activity terrain](/arc/activity-terrain): A week of hourly activity as a 3D terrain: orbit and zoom it, hover an hour for its numbers, fly to a bar, press it flat into a heat map, and read the total, the peak hours and the busiest day beside it.
- [Revenue globe](/arc/revenue-globe): A live payments map: arcs fly from every city to headquarters on a dotted globe, with a day timeline to replay or scrub and the revenue, regions and top cities beside it.
- [Customer galaxy](/arc/customer-galaxy): Every customer as a dot sized by revenue and colored by health, turning as a galaxy; group them into clusters, fly in, and read the totals.
- [Layout morph](/arc/layout-morph): One set of cards in six views, from a grid, masonry and list to a fanned stack, a 3D carousel and a helix, with every card flying to its new place.
- [Exploded view](/arc/exploded-view): A screen that comes apart in 3D: its five layers tip back, separate with callout labels, take turns in focus with a caption each, and close into one screen again.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/SemanticZoom.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
