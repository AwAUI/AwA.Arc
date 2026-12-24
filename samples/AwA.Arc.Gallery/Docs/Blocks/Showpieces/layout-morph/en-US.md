---
title: "Layout morph"
summary: "One set of cards in six views, from a grid, masonry and list to a fanned stack, a 3D carousel and a helix, with every card flying to its new place."
---

<Demo name="Layout morph" />

## When to use

`LayoutMorph` — One set of cards in six views, from a grid, masonry and list to a fanned stack, a 3D carousel and a helix, with every card flying to its new place.

- Use when you need one set of cards in six views, from a grid, masonry and list to a fanned stack, a 3D carousel and a helix, with every card flying to its new place.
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

### Catalogue · Carousel

The 14 desk pieces starting in the 3D cylindrical Carousel view—drag or scroll to spin and snap with velocity.

<Demo name="Catalogue · Carousel" />

### Team · Stack fan

The 10 designers fanned in a curved Stack deck—hover any card to pull it up and forward along its rotated axes.

<Demo name="Team · Stack fan" />

### Helix & flat framing

Unframed (Framed = false) starting in the 3D vertical Helix spiral (10 cards per turn, −0.24 rad camera tilt).

<Demo name="Helix & flat framing" />

### Narrow container

Adapts card counts, padding, and stacked detail sheet geometry below 720px / 520px.

<Demo name="Narrow container" />

## Anatomy and states

`LayoutMorph` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Multi-layout 3D spatial gallery matching official `uiarc.dev/components/blocks/layout-morph`: 24 cards flying on staggered 3D perspective springs (`MorphProgress k=100, c=20`, distance stagger 330ms, flight arc lift `0.1·D` + lateral tilt `6.2e-5 rad/px`) across Grid, Masonry, List, Fan (Stack), Carousel, and 3D Helix layouts using GPU perspective layers (PushPerspectiveLayer), drag-to-spin Carousel & Helix with velocity-projected snap (`MorphSnap k=110, c=19.5`), hover lift/pull (`MorphLift k=500, c=49`), and smooth open-to-detail card morphing (`MorphOpen k=130, c=26`).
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

## Responsive and performance notes

- **Responsive**: Multi-layout 3D spatial gallery matching official `uiarc.dev/components/blocks/layout-morph`: 24 cards flying on staggered 3D perspective springs (`MorphProgress k=100, c=20`, distance stagger 330ms, flight arc lift `0.1·D` + lateral tilt `6.2e-5 rad/px`) across Grid, Masonry, List, Fan (Stack), Carousel, and 3D Helix layouts using GPU perspective layers (PushPerspectiveLayer), drag-to-spin Carousel & Helix with velocity-projected snap (`MorphSnap k=110, c=19.5`), hover lift/pull (`MorphLift k=500, c=49`), and smooth open-to-detail card morphing (`MorphOpen k=130, c=26`).

## API reference

Public properties and callbacks on `LayoutMorph`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CompactLayout` | `bool` | `false` | Controls the compact layout behavior or state. |
| `Framed` | `bool` | `true` | Renders with or without the outer card border frame. |
| `InitialMode` | `string` | `"grid"` | "grid", "masonry", "list", "stack", "carousel", or "helix". |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides or selects the Arc motion intensity used by this component. |
| `Subtitle` | `string` | `"The Harbor Lane spring edit: 14 desk pieces from 10 designers. Choose a view and every card glides to its new spot."` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `"One shelf, six ways to look"` | Primary title displayed by the component. |
| `Items` | `IReadOnlyList<MorphCardItem>` | `DefaultItems (24)` | Harbor Lane spring edit (14 desk pieces + 10 designers). |
| `OnReady` | `Action<LayoutMorph>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveMode` | `string` | `not extracted` | Read-only active mode state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `MorphCardItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Category` | `string` | `—` | Text data supplied by the consuming application. |
| `Metric` | `string` | `—` | Text data supplied by the consuming application. |
| `Detail` | `string` | `—` | Text data supplied by the consuming application. |
| `PaletteIndex` | `int` | `—` | Numeric value supplied by the consuming application. |
| `AspectRatio` | `double` | `—` | Numeric value supplied by the consuming application. |
| `VisualKind` | `string` | `—` | Text data supplied by the consuming application. |
| `ActionText` | `string` | `—` | Text data supplied by the consuming application. |

## Related

- [Activity terrain](/arc/activity-terrain): A week of hourly activity as a 3D terrain: orbit and zoom it, hover an hour for its numbers, fly to a bar, press it flat into a heat map, and read the total, the peak hours and the busiest day beside it.
- [Revenue globe](/arc/revenue-globe): A live payments map: arcs fly from every city to headquarters on a dotted globe, with a day timeline to replay or scrub and the revenue, regions and top cities beside it.
- [Customer galaxy](/arc/customer-galaxy): Every customer as a dot sized by revenue and colored by health, turning as a galaxy; group them into clusters, fly in, and read the totals.
- [Semantic zoom](/arc/semantic-zoom): An organization map you zoom through from teams to projects to a single task, each level showing new detail, with breadcrumbs, a minimap, a guided tour and the numbers of whatever is in view.
- [Exploded view](/arc/exploded-view): A screen that comes apart in 3D: its five layers tip back, separate with callout labels, take turns in focus with a caption each, and close into one screen again.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/LayoutMorph.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
