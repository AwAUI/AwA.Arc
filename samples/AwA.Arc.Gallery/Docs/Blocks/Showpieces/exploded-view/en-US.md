---
title: "Exploded view"
summary: "A screen that comes apart in 3D: its five layers tip back, separate with callout labels, take turns in focus with a caption each, and close into one screen again."
---

<Demo name="Exploded view" />

## When to use

`ExplodedView` turns an architectural or UI breakdown into an interactive 3D perspective stage. Starting as a flat, unified screen (`Stop 0`), continuous progress tips the stack back (`rotateX 60°·tilt`, `rotateZ −40°·tilt` under `perspective 2400`), separates the layers along depth (`136px·spread`), draws flat-space leader lines and callout tags bottom-up, spotlights each layer one at a time while dimming siblings to `32%`, and folds cleanly back into a reassembled screen at the final stop. Users can scroll over the 3D stage, drag or click presets in the optional progress bar, click projected layers or callout tags directly, or step through the sidebar story stops.

- **Design system and token showcases**: explain how a base plate, layout grid, data layer, interactive controls, and floating overlays compose one interface without visual clutter.
- **Product launch storytelling**: walk readers layer by layer through a redesigned mobile or desktop workflow, letting tilt lead separation on open and separation lead tilt on close.
- **Software and hardware architecture**: supply custom `ExplodedLayer` strata (storage, transport edge, reactive graph, motion signals, UI chrome) to visualize multi-tier systems.
- **Interactive case studies**: replace static annotated screenshots with a stage readers can scrub, wheel-scroll, or click to isolate any layer.

## When not to use

- **Interactive form controls inside the layers**: the 3D stage is a retained canvas presentation (`DrawingSurface`)—clickable only to focus layers—so place real inputs on the page instead. Use [Card](/arc/card) or live screens for active editing.
- **Sequential user workflows**: use [Stepper](/arc/stepper) when someone must complete steps in order.
- **Browsing photos or slide decks**: use [Carousel](/arc/carousel) when showing one slide at a time with pagination.
- **More than eight layers**: callout tags and story stops grow tall quickly; split deeper breakdowns across separate sections or use [Tree view](/arc/tree-view).

## Usage

Install `AwAUI.Arc.Blocks.Analytics` and register Arc theme tokens and analytics block controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<ExplodedView Title="Made of layers"
              Subtitle="Lift the training screen apart. Every layer does one job, and together they stay quiet."
              InitialStop="3"
              ShowSlider="true" />
```

### C#

```csharp
using AwA.Arc.Blocks;

var exploded = new ExplodedView
{
    Title = "Runtime architecture stack",
    Subtitle = "Inspect how storage, transport, data, motion, and chrome stack together.",
    Layers =
    [
        new("storage", "Storage & Cache", "Indexed local store", "WAL-backed snapshots and deterministic replay logs.", 0),
        new("edge", "API Edge", "Low-latency gateway", "Typed transport with source-generated serializers.", 1),
        new("graph", "Data Graph", "Typed projections", "Incremental reactive selectors with zero reflection.", 2),
        new("motion", "State & Motion", "Signals & springs", "Fine-grained signals paired with spring visual overrides.", 3),
        new("chrome", "UI Chrome", "Design tokens & shells", "OKLCH semantic surfaces and GPU display lists.", 4),
    ],
    InitialStop = 2,
    OnStopChange = stop => Console.WriteLine($"Active stop: {stop}"),
};
```

### Examples

#### Slider progress

Set `ShowSlider="true"` to replace the stop counter footer with a continuous `0–100%` progress bar and quick stop presets (`0%`, `28%`, `54%`, `78%`, `100%`).

<Demo name="Slider progress" />

#### Custom layers · Architecture stack

Pass your own `IReadOnlyList<ExplodedLayer>` to `Layers` to render custom schematic strata with `LAYER 01`–`LAYER 08` badges, titles, subsystem blocks, and synchronized story stops.

<Demo name="Custom layers · Architecture stack" />

#### Reduced motion

Under `ArcMotionLevel.Reduced` (or `Off`), intermediate tilts and spreads discretize: stops `0` and `N+1` render flat, while every layer stop snaps cleanly to the fully separated pose.

<Demo name="Reduced motion" />

#### Narrow container

Set `CompactLayout="true"` (or render in a narrow column) to use a `380px` tall stage with a steeper tall composition (`rotateX 62°`, `rotateZ −20°`, `150px` gap) and stack the story stops beneath the stage.

<Demo name="Narrow container" />

### Anatomy and states

1. **Header**: Displays `Title` and `Subtitle` across the top of the card.
2. **3D stage (`DrawingSurface`)**: Projects each layer (`280 × 620` logical plane) through genuine 3D projective matrices (`PushPerspectiveLayer` with density-quantized offscreen layers when tilted, and a zero-offscreen 2D affine fast path when flat at stops `0` and `N+1`). Static layer internals are cached per theme in retained `DisplayList`s.
3. **Bottom-up callouts**: As spread passes the label threshold, circular anchor pins, horizontal leader lines, titles, and badges draw in from the bottom layer upward. Clicking any callout tag or projected layer calls `SetStop(i + 1)`.
4. **Footer progress / stop readout**: Shows `"Stop X / Y · Z%"` with a scroll hint by default, or the `Progress · Z%` bar and quick percentage presets when `ShowSlider = true`.
5. **Story stops sidebar**: Lists `0` (`"A single screen"`), `1..N` (`"0i · Title"` + `Description`), and `N+1` (`"Together again"`). Clicking any stop springs smoothly to that progress point.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Overdamped `ScrollFollow` spring (`k=330, c=60`)**: Continuous progress `0..1` (driven by wheel deltas, `SetStop`, `SetExplodePercent`, or `SelectLayer`) settles smoothly with zero overshoot.
- **Choreographed open and close**: On open, tilt leads depth separation so the stack tips back before parting; on close, layers reunite before standing upright.
- **Layer spotlighting & callouts**: Non-focused layers dim to `0.32` opacity while the active layer highlights with an accent border, thicker leader dot, and accent callout title.
- **Reduced & Off modes**: Respects `MotionLevel` and `ArcThemeManager.MotionLevel`, snapping discrete flat/separated poses immediately without frame-loop interpolation.

## Accessibility and keyboard

- The 3D `DrawingSurface` is focusable (`tabindex="0"`), and every story stop in the sidebar and preset button in the slider footer is a standard `<button type="button">`.
- Interactive callout tags and projected layers can be activated via pointer click, while keyboard users can step through every stop directly from the stage or via `Tab` across the stop list.
- Each layer's role is always paired with readable text in the story stops sidebar (`Title` + `Description`), ensuring no information is trapped inside the canvas.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` / `ArrowRight` | Advances to the next story stop (`SetStop(cur + 1)`). |
| `ArrowUp` / `ArrowLeft` | Steps back to the previous story stop (`SetStop(cur - 1)`). |
| `Home` | Jumps to stop `0` (`"A single screen"`, assembled flat). |
| `End` | Jumps to the final stop (`"Together again"`, reassembled). |
| `Tab` / `Enter` / `Space` | Navigates and activates sidebar story stops and slider percentage presets. |

## API reference

Public properties and methods on `ExplodedView` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Made of layers"` | Primary heading displayed at the top of the block. |
| `Subtitle` | `string` | `"Lift the training screen apart. Every layer does one job, and together they stay quiet."` | Descriptive subtitle displayed beneath `Title`. |
| `Layers` | `IReadOnlyList<ExplodedLayer>` | `DefaultLayers (5)` | Ordered list of layers (`Base`, `Grid`, `Data`, `Controls`, `Overlay` by default). |
| `InitialStop` | `int` | `3` | Starting story stop (`0` Assembled, `1..N` focused layer, `N+1` Reassembled). |
| `ShowSlider` | `bool` | `false` | Replaces the stop readout footer with a continuous `0–100%` progress bar and preset buttons. |
| `CompactLayout` | `bool` | `false` | Uses a `380px` tall-composition stage and stacks story stops below the canvas. |
| `OnStopChange` | `Action<int>?` | `null` | Callback invoked with the new stop index whenever the stop changes. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides `ArcThemeManager.MotionLevel` for this component instance. |
| `OnReady` | `Action<ExplodedView>?` | `null` | Invoked once after mount so host code can inspect state or call imperative methods. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveStop` | `int` | `3` | Read-only current story stop index (`0..N+1`). |
| `ActiveExplodePercent` | `int` | `54` | Read-only rounded explosion progress percentage (`0..100`). |
| `ActiveLayerId` | `string?` | `"data"` | Read-only `Id` of the focused layer, or `null` at the assembled/reassembled end stops. |

### Imperative methods

| Method | Signature | Description |
| --- | --- | --- |
| `SetStop` | `void SetStop(int stop)` | Springs progress smoothly to story stop `stop` (`0` through `Layers.Count + 1`). |
| `SetExplodePercent` | `void SetExplodePercent(int percent)` | Springs continuous progress to `0..100%` on the `ScrollFollow` spring and syncs `ActiveStop`. |
| `SelectLayer` | `void SelectLayer(string id)` | Focuses the layer matching `id` and expands to `75%` if currently collapsed below `28%`. |

## Supporting types

### `ExplodedLayer` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier used by `SelectLayer` and `ActiveLayerId`. |
| `Title` | `string` | `—` | Layer title shown on the callout tag, custom stratum header, and sidebar stop. |
| `Badge` | `string` | `—` | Short secondary label displayed beneath the callout title and inside custom strata. |
| `Description` | `string` | `—` | Explanatory caption displayed in the story stop row when inspecting this layer. |
| `Index` | `int` | `—` | Zero-based layer order index from bottom (`0`) to top. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Continuous `ScrollFollow` spring physics, smooth tilt/spread choreography, and animated callouts. |
| `Reduced` | `1` | Discretizes the pose so end stops stay flat and layer stops snap directly to separated states. |
| `Off` | `2` | Motion disabled: all stop and progress updates jump immediately with no interpolation. |

## Related

- [Activity terrain](/arc/activity-terrain): Weekly 7×24 hourly activity as an interactive 3D bar terrain and heat map.
- [Revenue globe](/arc/revenue-globe): Live global payments map with great-circle arcs and 24-hour UTC replay.
- [Customer galaxy](/arc/customer-galaxy): 2,400-account interactive spiral and cluster explorer sized by MRR.
- [Semantic zoom](/arc/semantic-zoom): Continuous 1×–53× organization map from teams to task checklists.
- [Layout morph](/arc/layout-morph): Multi-layout card showcase morphing across Grid, Masonry, List, Stack, Carousel, and Helix.
- [Stepper](/arc/stepper): Linear step-by-step progress indicator for multi-stage tasks.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/ExplodedView.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
