---
title: "Ink fluid"
summary: "A real-time 2D stable-fluids watercolor and ink simulation behind foreground content: pointer strokes stir tinted curls that fade to neutral while an ambient drift keeps the surface alive."
---

<Demo name="InkFluid" />

## When to use

`InkFluid` runs a CPU-based 2D Eulerian stable-fluids simulation underneath arbitrary foreground `Children` or `Child`. Moving the pointer stirs soft ink tinted with `AccentInkColor` (defaulting to theme `Accent`) and neutral `InkColor` (defaulting to theme `Foreground`); ink curls through vorticity confinement, shifts gradually from accent toward neutral as it spreads, and fades after a couple of seconds. After 1.2 s of pointer inactivity (`IsAmbient="true"`), a slow Lissajous ambient plume keeps subtle motion drifting across the canvas.

- **Landing heroes and sign-in screens**: provide an organic, living backdrop without heavy video assets.
- **Empty states and waiting rooms**: create a calm, subtly interactive surface (`Tint="0"`, low `Intensity`, `Quality="Low"`) while nothing else demands attention.

## When not to use

- **Dense tables, forms, or analytics dashboards**: organic motion behind dense numbers distracts readers.
- **Multiple instances on the same page**: each `InkFluid` runs its own independent fluid solver.
- **Small low-contrast text directly over deep ink**: keep `Intensity` moderate so foreground copy maintains clear legibility.

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and Special Motion controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Special

<InkFluid MinHeight="440" Intensity="0.5" Tint="0.8" Force="0.5" Class="w-full">
    <div class="flex flex-col items-center gap-2 text-center px-6">
        <text class="text-2xl font-semibold text-foreground">Calm until you move</text>
        <text class="text-sm text-secondary">Sweep the pointer to stir soft accent and neutral ink.</text>
    </div>
</InkFluid>
```

### Programmatic C# usage and tuning

```csharp
using AwA.Arc.Special;
using AwAUI.UI;

var fluid = new InkFluid
{
    Label = "Hero ink backdrop",
    MinHeight = 320f,
    Intensity = 0.65,
    Tint = 0.9,
    Force = 0.7,
    Quality = InkFluidQuality.Medium,
    IsAmbient = true,
    IsInteractive = true,
    Class = "w-full",
    Child = new Text("Quiet surface") { Class = "text-xl font-medium text-foreground" },
};
```

### Tuning ink, quality, and ambient drift

- **Ink appearance (`Intensity`, `Tint`, `Force`)**: all three range from `0` to `1`. `Intensity` (0.5 default) caps maximum opacity (~34% light theme, ~42% dark theme at `1.0`) so overlaid text keeps readable contrast; `Tint` (0.8 default) controls how much fresh ink takes `AccentInkColor` before shifting toward `InkColor`; `Force` (0.5 default) scales pointer velocity push.
- **Grid resolution (`Quality`)**: `Low` (96 velocity / 192 ink cells on the short side), `Medium` (128 / 256, default), and `High` (192 / 384). Aspect ratios wider or taller than 2.5:1 automatically bound short-side cell count so banners never exceed a 2.5:1 card's CPU budget.
- **Ambient & interactive toggles**: `IsAmbient` (default `true`) starts a slow Lissajous stir 1.2 s after the last pointer move; `IsInteractive` (default `true`) lets pointer strokes stir the fluid.

## Anatomy and states

1. **Fluid canvas** (`DrawingSurface`): non-hit-testable (`pointer-events-none`, `aria-hidden="true"`) surface rendering the double-buffered premultiplied `BGRA8888` fluid bitmap scaled smoothly via linear sampling.
2. **Foreground overlay** (`Children` / `Child` / `Content`): centered above the fluid (`z-10`) with full pointer and keyboard interactivity intact.
3. **Root container**: listens with capture pointer handlers so interactive controls inside never block pointer trails; resizes are debounced by 120 ms before rebuilding solver grids.

### Content guidelines

Keep overlaid content centered and concise so open margins allow the fluid curls to breathe. Avoid placing `InkFluid` inside continuously resizing animated panels, since every settled resize rebuilds the solver grid.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Eulerian stable-fluids solver**: semi-Lagrangian advection, vorticity confinement for crisp small curls, and a 20-step pressure solve run cleanly on the CPU with slope-based soft lighting; on touch screens, fingers stir only while pressed so page scrolling stays undisturbed.
- **Adaptive pacing & automatic idle stop**: when `IsAmbient` is `false`, the simulation loop halts automatically once residual ink dissipates (`TotalInk <= 0.5`).
- Honors `ArcThemeManager.MotionLevel`: **Full** runs live fluid simulation; **Reduced** and **Off** compose and cache a single deterministic 140-step still frame (when `IsAmbient` is `true`) and halt the frame loop. Zero per-frame DOM rebuilds occur.

## Accessibility and keyboard

- The fluid bitmap canvas carries `aria-hidden="true"`, takes no focus, and intercepts no pointer hits; foreground `Children` keep their normal focus order, labels, and contrast.
- The outer container sets `role="group"` with `aria-label` from `Label` (or omits `aria-label` if `Label` is blank).

## API reference

Public properties on `InkFluid`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentInkColor` | `Color?` | `null` | Accent ink color; defaults to theme `Accent`. |
| `Force` | `double` | `0.5` | How strongly pointer velocity stirs the fluid (`0..1`). |
| `Height` | `float?` | `null` | Optional fixed height in logical pixels; `null` sizes via `MinHeight` and content. |
| `InkColor` | `Color?` | `null` | Neutral ink color; defaults to theme `Foreground`. |
| `Intensity` | `double` | `0.5` | Maximum ink density/darkness (`0..1`), capped softly to preserve text contrast. |
| `IsAmbient` | `bool` | `true` | Enables a slow Lissajous ambient stir 1.2 s after pointer activity stops. |
| `IsInteractive` | `bool` | `true` | Allows pointer movement and drags to stir the fluid. |
| `Label` | `string` | `"Ink fluid"` | Accessible group name on the root container. |
| `MaxWidth` | `float?` | `null` | Optional maximum width in logical pixels. |
| `MinHeight` | `float?` | `240` | Minimum height in logical pixels. |
| `Quality` | `InkFluidQuality` | `InkFluidQuality.Medium` | Velocity and ink grid resolution preset (`Low`, `Medium`, `High`). |
| `Tint` | `double` | `0.8` | Fraction of fresh ink tinted with `AccentInkColor` (`0..1`) before shifting neutral. |
| `Width` | `float?` | `null` | Optional fixed width in logical pixels; `null` fills available width. |
| `Child` | `Node?` | `null` | Single foreground overlay child rendered when `Children` is empty. |
| `Content` | `Node?` | `null` | Alias for `Child`. |
| `Children` | `NodeList?` | `null` | Foreground overlay children rendered above the ink fluid (`z-10`). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Optional inline CSS style appended to the root container. |

## Supporting types

### `InkFluidQuality` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Low` | `0` | 96 velocity cells and 192 ink cells on the short side (lightweight for small areas and lower-power devices). |
| `Medium` | `1` | 128 velocity cells and 256 ink cells on the short side (default balanced preset). |
| `High` | `2` | 192 velocity cells and 384 ink cells on the short side for finer fluid curls. |

## Related

- [Dot grid](/arc/dot-grid): Lighter geometric dot lattice reacting to pointer movement and clicks.
- [Gravity well](/arc/gravity-well): Grid of square tiles that bend and ripple around the pointer.
- [Image trail](/arc/image-trail): Kinetic stack of preview frames trailing behind cursor movement.
- [Cursor trail draw](/arc/cursor-trail-draw): Freehand whiteboard with velocity/pressure ink and shape snapping.

## Source

- `src/AwA.Arc.Special.Motion/Cursor/InkFluid.cs`
- NuGet package: `AwAUI.Arc.Special`
