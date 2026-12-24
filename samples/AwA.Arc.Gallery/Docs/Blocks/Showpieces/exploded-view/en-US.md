---
title: "Exploded view"
summary: "A screen that comes apart in 3D: its five layers tip back, separate with callout labels, take turns in focus with a caption each, and close into one screen again."
---

<Demo name="Exploded view" />

## When to use

`ExplodedView` — A screen that comes apart in 3D: its five layers tip back, separate with callout labels, take turns in focus with a caption each, and close into one screen again.

- Use when you need a screen that comes apart in 3D: its five layers tip back, separate with callout labels, take turns in focus with a caption each, and close into one screen again.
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

### Slider progress

Scrub continuous 0–100% progress with quick stop presets to see tilt lead separation on open and separation lead tilt on close.

<Demo name="Slider progress" />

### Custom layers · Architecture stack

Supply your own ExplodedLayer strata to explain software runtimes, token systems, or hardware stacks.

<Demo name="Custom layers · Architecture stack" />

### Reduced motion

Discretizes the pose: flat at the two end stops and fully separated at every layer stop with no intermediate motion.

<Demo name="Reduced motion" />

### Narrow container

Tall composition (rotateX 62°, rotateZ −20°, 150px gap) with stacked story stops below the stage.

<Demo name="Narrow container" />

## Anatomy and states

`ExplodedView` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- 3D perspective exploded UI layer story matching official `uiarc.dev/components/blocks/exploded-view`: a 5-layer live mobile screen ("Stride Ledger": Base, Grid, Data, Controls, Overlay) or custom stack rendered through genuine 3D projective matrices (`perspective 2400`, `rotateX 60°·tilt`, `rotateZ −40°·tilt`, `136px·spread` gap) on GPU perspective layers (PushPerspectiveLayer), driven by continuous progress `0..1` smoothed on the overdamped `ScrollFollow` spring (`k=330, c=60`), with tilt leading separation on open and separation leading tilt on close, animated bottom-up flat-space callout tags & leader lines, wheel/slider scrubbing, and 7 interactive story stops.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- A screen that comes apart in 3D: its five layers tip back, separate with callout labels, take turns in focus with a caption each, and close into one screen again.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: 3D perspective exploded UI layer story matching official `uiarc.dev/components/blocks/exploded-view`: a 5-layer live mobile screen ("Stride Ledger": Base, Grid, Data, Controls, Overlay) or custom stack rendered through genuine 3D projective matrices (`perspective 2400`, `rotateX 60°·tilt`, `rotateZ −40°·tilt`, `136px·spread` gap) on GPU perspective layers (PushPerspectiveLayer), driven by continuous progress `0..1` smoothed on the overdamped `ScrollFollow` spring (`k=330, c=60`), with tilt leading separation on open and separation leading tilt on close, animated bottom-up flat-space callout tags & leader lines, wheel/slider scrubbing, and 7 interactive story stops.
- **Performance**: 3D perspective exploded UI layer story matching official `uiarc.dev/components/blocks/exploded-view`: a 5-layer live mobile screen ("Stride Ledger": Base, Grid, Data, Controls, Overlay) or custom stack rendered through genuine 3D projective matrices (`perspective 2400`, `rotateX 60°·tilt`, `rotateZ −40°·tilt`, `136px·spread` gap) on GPU perspective layers (PushPerspectiveLayer), driven by continuous progress `0..1` smoothed on the overdamped `ScrollFollow` spring (`k=330, c=60`), with tilt leading separation on open and separation leading tilt on close, animated bottom-up flat-space callout tags & leader lines, wheel/slider scrubbing, and 7 interactive story stops.

## API reference

Public properties and callbacks on `ExplodedView`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CompactLayout` | `bool` | `false` | Controls the compact layout behavior or state. |
| `InitialStop` | `int` | `3` | Starting story stop (0 Assembled, 1..5 layer focus, 6 Reassembled). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides or selects the Arc motion intensity used by this component. |
| `ShowSlider` | `bool` | `false` | Shows continuous 0–100% progress bar and quick percentage presets. |
| `Subtitle` | `string` | `"Lift the training screen apart. Every layer does one job, and together they stay quiet."` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `"Made of layers"` | Primary title displayed by the component. |
| `Layers` | `IReadOnlyList<ExplodedLayer>` | `DefaultLayers (5)` | Stride Ledger: Base, Grid, Data, Controls, Overlay. |
| `OnReady` | `Action<ExplodedView>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnStopChange` | `Action<int>?` | `null` | Invoked after stop changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveExplodePercent` | `int` | `not extracted` | Read-only active explode percent state exposed by the component. |
| `ActiveLayerId` | `string?` | `not extracted` | Read-only active layer id state exposed by the component. |
| `ActiveStop` | `int` | `not extracted` | Read-only active stop state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ExplodedLayer` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Badge` | `string` | `—` | Text data supplied by the consuming application. |
| `Description` | `string` | `—` | Human-readable descriptive text. |
| `Index` | `int` | `—` | Numeric value supplied by the consuming application. |

## Related

- [Activity terrain](/arc/activity-terrain): A week of hourly activity as a 3D terrain: orbit and zoom it, hover an hour for its numbers, fly to a bar, press it flat into a heat map, and read the total, the peak hours and the busiest day beside it.
- [Revenue globe](/arc/revenue-globe): A live payments map: arcs fly from every city to headquarters on a dotted globe, with a day timeline to replay or scrub and the revenue, regions and top cities beside it.
- [Customer galaxy](/arc/customer-galaxy): Every customer as a dot sized by revenue and colored by health, turning as a galaxy; group them into clusters, fly in, and read the totals.
- [Semantic zoom](/arc/semantic-zoom): An organization map you zoom through from teams to projects to a single task, each level showing new detail, with breadcrumbs, a minimap, a guided tour and the numbers of whatever is in view.
- [Layout morph](/arc/layout-morph): One set of cards in six views, from a grid, masonry and list to a fanned stack, a 3D carousel and a helix, with every card flying to its new place.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/ExplodedView.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
