---
title: "Activity terrain"
summary: "A week of hourly activity as a 3D terrain: orbit and zoom it, hover an hour for its numbers, fly to a bar, press it flat into a heat map, and read the total, the peak hours and the busiest day beside it."
---

<Demo name="Activity terrain" />

## When to use

`ActivityTerrain` — A week of hourly activity as a 3D terrain: orbit and zoom it, hover an hour for its numbers, fly to a bar, press it flat into a heat map, and read the total, the peak hours and the busiest day beside it.

- Use when you need a week of hourly activity as a 3D terrain: orbit and zoom it, hover an hour for its numbers, fly to a bar, press it flat into a heat map, and read the total, the peak hours and the busiest day beside it.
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

### Heat map

Start directly in Top view to compare the full 7×24 week as a flat, high-contrast heat map; switch back to Perspective at any time.

<Demo name="Heat map" />

### Incidents

Danger tone with HigherIsBetter = false so rising incident counts turn red in both the terrain scale and the week-over-week delta.

<Demo name="Incidents" />

### Live data

Swap the 7×24 dataset on the fly and watch all 168 bars morph in a diagonal wave across height and OKLab color.

<Demo name="Live data" />

### Narrow container

Under 560px the toolbar stacks, the rest yaw shifts to 50°, and the summary blocks stack cleanly.

<Demo name="Narrow container" />

## Anatomy and states

`ActivityTerrain` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Interactive 7×24 hourly 3D activity terrain matching official `uiarc.dev/components/blocks/activity-terrain`: pinhole perspective projection, 168 per-bar OKLab color and height springs with diagonal metric/intro waves, drag-to-orbit with inertia & pitch rubber-banding, Ctrl/⌘+wheel zoom, click-to-fly focus, smooth perspective ↔ top-view flattening, crosshair bands + guide lines + X-ray dashed top outline + inverted axis pills, spring-following hover detail card with 24-hour mini histogram, and synced weekly summary stats.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Interactive 7×24 hourly 3D activity terrain matching official `uiarc.dev/components/blocks/activity-terrain`: pinhole perspective projection, 168 per-bar OKLab color and height springs with diagonal metric/intro waves, drag-to-orbit with inertia & pitch rubber-banding, Ctrl/⌘+wheel zoom, click-to-fly focus, smooth perspective ↔ top-view flattening, crosshair bands + guide lines + X-ray dashed top outline + inverted axis pills, spring-following hover detail card with 24-hour mini histogram, and synced weekly summary stats.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: A week of hourly activity as a 3D terrain: orbit and zoom it, hover an hour for its numbers, fly to a bar, press it flat into a heat map, and read the total, the peak hours and the busiest day beside it.
- **Responsive**: Interactive 7×24 hourly 3D activity terrain matching official `uiarc.dev/components/blocks/activity-terrain`: pinhole perspective projection, 168 per-bar OKLab color and height springs with diagonal metric/intro waves, drag-to-orbit with inertia & pitch rubber-banding, Ctrl/⌘+wheel zoom, click-to-fly focus, smooth perspective ↔ top-view flattening, crosshair bands + guide lines + X-ray dashed top outline + inverted axis pills, spring-following hover detail card with 24-hour mini histogram, and synced weekly summary stats.

## API reference

Public properties and callbacks on `ActivityTerrain`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CompactLayout` | `bool` | `false` | Controls the compact layout behavior or state. |
| `InitialMetricId` | `string?` | `first metric` | Initial metric key selected on mount. |
| `InitialViewMode` | `string` | `"perspective"` | Starting camera mode: "perspective" or "top". |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides or selects the Arc motion intensity used by this component. |
| `PlayIntro` | `bool` | `false` | Plays the official 3D swoop-in & diagonal bar rise intro on mount. |
| `Subtitle` | `string` | `"Hourly visits, builds and incidents for Mar 2 to 8, 2026, server time."` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `"Weekly rhythm"` | Primary title displayed by the component. |
| `Days` | `IReadOnlyList<ActivityDaySeries>?` | `null` | Optional single custom 7×24 dataset. |
| `Metrics` | `IReadOnlyList<ActivityTerrainMetric>` | `DefaultMetrics (3)` | Visits, Builds, and Incidents (7×24 weekly metrics with OKLab tone & HigherIsBetter). |
| `OnReady` | `Action<ActivityTerrain>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveDayIndex` | `int` | `not extracted` | Read-only active day index state exposed by the component. |
| `ActiveHourIndex` | `int` | `not extracted` | Read-only active hour index state exposed by the component. |
| `ActiveMetricId` | `string` | `not extracted` | Read-only active metric id state exposed by the component. |
| `ActiveOrbitDeg` | `double` | `not extracted` | Read-only active orbit deg state exposed by the component. |
| `ActiveViewMode` | `string` | `not extracted` | Read-only active view mode state exposed by the component. |

## Supporting types

### `ActivityDaySeries` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Day` | `string` | `—` | Text data supplied by the consuming application. |
| `Hours` | `IReadOnlyList<double>` | `—` | Collection data supplied by the consuming application. |

### `ActivityTerrainMetric` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Unit` | `string` | `—` | Text data supplied by the consuming application. |
| `Days` | `IReadOnlyList<ActivityDaySeries>` | `—` | Collection data supplied by the consuming application. |
| `Tone` | `ActivityTerrainTone` | `—` | Structured data supplied by the consuming application. |
| `HigherIsBetter` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `PreviousValues` | `double[]?` | `—` | Collection data supplied by the consuming application. |

### `ActivityTerrainTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Accent` | `0` |  |
| `Neutral` | `1` |  |
| `Success` | `2` |  |
| `Warning` | `3` |  |
| `Danger` | `4` |  |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

## Related

- [Revenue globe](/arc/revenue-globe): A live payments map: arcs fly from every city to headquarters on a dotted globe, with a day timeline to replay or scrub and the revenue, regions and top cities beside it.
- [Customer galaxy](/arc/customer-galaxy): Every customer as a dot sized by revenue and colored by health, turning as a galaxy; group them into clusters, fly in, and read the totals.
- [Semantic zoom](/arc/semantic-zoom): An organization map you zoom through from teams to projects to a single task, each level showing new detail, with breadcrumbs, a minimap, a guided tour and the numbers of whatever is in view.
- [Layout morph](/arc/layout-morph): One set of cards in six views, from a grid, masonry and list to a fanned stack, a 3D carousel and a helix, with every card flying to its new place.
- [Exploded view](/arc/exploded-view): A screen that comes apart in 3D: its five layers tip back, separate with callout labels, take turns in focus with a caption each, and close into one screen again.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/ActivityTerrain.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
