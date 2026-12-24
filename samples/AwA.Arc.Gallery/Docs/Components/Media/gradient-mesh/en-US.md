---
title: "Gradient mesh"
summary: "Interactive linear-light mesh gradient editor and ambient background renderer with draggable handles, 20-second Lissajous drift, film grain, OKLab slot morphing, and CSS/PNG export."
---

<Demo name="Preview" />

## When to use

`GradientMesh` combines a direct-manipulation multi-point mesh gradient editor with a zero-chrome ambient background renderer. Color points paint from bottom to top as smoothstep elliptical radial lobes blended in linear light over `BaseColor`, finished with deterministic triangular-PDF film grain and a seamless 20-second Lissajous drift orbit.

- **Creative tooling and theme studios**: let users sculpt bespoke gradients by dragging 44 px handles on the canvas, scrolling to adjust `Spread`, picking from curated `Palette` swatches or the HSV/Hex popover, randomizing harmonious schemes, and exporting production CSS or 24-bit RGB PNG images.
- **Hero banners and showcase cards**: switch `Mode="GradientMeshMode.Background"` to remove all handles, borders, and the floating frosted-glass inspector so the mesh fills its container edge-to-edge behind typography.
- **State-reactive atmospheres**: swap `Points`, `BaseColor`, or curated presets (`GradientMeshPreset`) in `Background` mode and watch color lobes morph smoothly in OKLab space.
- **Preset-driven brand builders**: expose the eight curated schemes (Warm Editorial, Aurora, Sunset, Ocean, Velvet, Botanical Silk, Kyoto Dawn, Cobalt Atelier) with deterministic PNG and CSS output.

## When not to use

- **Simple two-stop linear or radial CSS gradients**: a lightweight CSS gradient or utility class avoids creating a retained drawing surface.
- **Photographic backdrops or looping footage**: use [Illustration](/arc/illustration) or [Video player](/arc/video-player) when the asset is real footage or bitmap artwork.
- **Quantitative data visualization**: color meshes convey atmosphere rather than exact values; use a chart component such as [Bar chart](/arc/bar-chart) or [Heatmap](/arc/heatmap) for measurements.
- **Free-roaming photo boards**: use [Infinite moodboard](/arc/infinite-moodboard) for spatial collections of images and cards.

## Usage

Install `AwAUI.Arc.GradientMesh` and register Arc theme tokens and gradient mesh controls once during application startup:

```bash
dotnet add package AwAUI.Arc.GradientMesh
```

```csharp
ArcTheme.Register();
AwA.Arc.GradientMesh.ArcGradientMeshControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.GradientMesh

<GradientMesh Label="Hero gradient mesh"
              Mode="GradientMeshMode.Editor"
              Grain="0.3"
              IsAnimated="true"
              Speed="1"
              MaxPoints="8" />
```

### Programmatic C# and export

Bind or update `BaseColor`, `Points`, `Grain`, `IsAnimated`, `Speed`, `IsPaused`, and `SelectedPointIndex`, or call imperative helpers such as `AddPoint`, `RemovePoint`, `Randomize`, `ApplyPreset`, `GetSnapshot`, `ExportCss`, and `ExportPngBytes`:

```csharp
using AwA.Arc.GradientMesh;
using AwAUI.Graphics;

var mesh = new GradientMesh
{
    BaseColor = Color.Parse("#0B1026"),
    Grain = 0.28,
    Speed = 0.7,
    Points =
    [
        new GradientMeshPoint(Color.Parse("#1D4ED8"), 0.16, 0.22, 0.72, "Cobalt"),
        new GradientMeshPoint(Color.Parse("#14B8A6"), 0.84, 0.24, 0.68, "Teal"),
        new GradientMeshPoint(Color.Parse("#8B5CF6"), 0.78, 0.82, 0.62, "Violet"),
        new GradientMeshPoint(Color.Parse("#6EE7B7"), 0.20, 0.80, 0.56, "Mint"),
    ],
    OnChanged = snapshot => SaveDesign(snapshot),
    OnExported = (format, css, pngBytes) => LogExport(format, css, pngBytes),
};

string css = mesh.ExportCss();
byte[] png = mesh.ExportPngBytes(width: 2400, height: 1600);
```

## Examples

### Background mode

`Mode="GradientMeshMode.Background"` fills its container edge-to-edge with no handles, border, or floating inspector, ignores pointer hit-testing, hides from assistive technology, and morphs points smoothly in OKLab when you switch palettes.

<Demo name="Background mode" />

```xml
@using AwA.Arc.GradientMesh

<div class="relative h-80 overflow-hidden rounded-panel">
    <GradientMesh Mode="GradientMeshMode.Background"
                  Grain="0.28"
                  Speed="0.7" />
    <div class="relative z-10 flex h-full items-center justify-center p-8">
        <span class="text-2xl font-medium text-white">Atmosphere that moves with your layout.</span>
    </div>
</div>
```

### Curated presets & live export

Explore all eight curated schemes (Warm Editorial, Aurora, Sunset, Ocean, Velvet, Botanical Silk, Kyoto Dawn, Cobalt Atelier) with OKLab slot morphing, interactive handle sculpting, and live CSS & 24-bit RGB PNG export inspection.

<Demo name="Curated presets & live export" />

### Editing interactions

In `Mode="GradientMeshMode.Editor"` (the default):

- **Drag** any 44 px handle across the stage to reposition its lobe; its own drift eases still while held and resumes smoothly on release.
- **Double-click** empty canvas space to add a point at that coordinate (up to `MaxPoints`, clamped `2–8`); **single-click** empty canvas space to select `BaseColor` (`SelectedPointIndex = -1`).
- **Scroll** the mouse wheel over a point handle to expand or tighten `Spread`, previewed by a dashed reach ellipse.
- Use the **floating frosted-glass inspector** to switch between points and `BaseColor`, choose from `Palette` (9 default swatches) or the custom HSV/Hex picker, tune `Spread` and `Grain`, toggle `Drift` (`IsAnimated`), remove a point (minimum `2`), run `Randomize`, **Copy CSS**, or **Save PNG**.
- Set `Hint=""` to suppress the canvas onboarding pill.

### Anatomy and states

1. **Drawing surface**: retained linear-light radial lobe renderer with deterministic film grain (`Grain` `0–1`).
2. **Point handles**: `44 px` hit-target circular handles with an `AccentColor` ring on the active point and dashed reach ellipse on hover/drag.
3. **Floating frosted-glass inspector**: hosts target selector, `Palette` swatches, HSV/Hex picker popover, `Spread`/`Grain` sliders, `Drift` toggle, `Randomize`, **Copy CSS**, and **Save PNG**. Set `ReduceTransparency="true"` to switch the frosted bar to an opaque surface.

### Composition and shell properties

`GradientMesh` merges `Class` onto its root container and forwards unmatched attributes through `Rest`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Critically damped simulation & Lissajous drift**: a shared clock-driven simulation steps position, spread, bloom springs, OKLab color chases, and the 20-second seamless Lissajous drift (`20 / Speed` seconds per cycle) while invalidating only the `DrawingSurface` paint (`BuildCount` stays constant during animation).
- **Motion levels**: honors `ArcThemeManager.MotionLevel`; under `Reduced` or `Off`, `_sim.SnapAll()` stops drift and snaps all points, spreads, and colors immediately without spring interpolation.

## Accessibility and keyboard

- **Semantic roles & live announcements**: `Editor` mode exposes `img` and `radiogroup` swatch controls, `aria-checked`, `aria-valuemin`/`aria-valuemax`/`aria-valuenow` sliders, and `LastAnnouncement` messages; `Background` mode marks the surface `aria-hidden` and non-interactive so decorative backgrounds stay silent.
- **Keep `Points` readable**: supply descriptive `Name` values on custom `GradientMeshPoint` and `GradientMeshSwatch` entries.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown` | Nudges the selected point by `1%` (`Shift`: `10%`, `Alt`: `0.25%`). |
| `+` / `=` / `]` | Increases the selected point's `Spread` by `5%`. |
| `-` / `_` / `[` | Decreases the selected point's `Spread` by `5%`. |
| `Delete` / `Backspace` | Removes the selected point when more than two points remain. |
| `Escape` | Selects `BaseColor` (`SelectedPointIndex = -1`). |
| `Enter` / `Space` | Selects the first point when `BaseColor` is currently targeted. |
| `PageUp` / `PageDown` | Steps active slider controls by larger increments. |

## Responsive and performance notes

- **Zero-rebuild rendering**: drag, wheel-spread, hover, and drift updates invalidate only the `DrawingSurface` via `InvalidatePaint()`, keeping `BuildCount` flat during continuous 60 fps motion.
- **Compact breakpoint**: below `640 px` (`CompactBreakpoint`), the inspector docks cleanly below a `1:1` stage and wraps swatch controls so touch targets remain comfortable.

## API reference

Public properties and callbacks on `GradientMesh`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `Theme Accent` | Color used for the selection ring on active point handles and swatches. |
| `BaseColor` | `Color` | `#F8EFE4` | Base background color painted behind all radial lobes. |
| `Grain` | `double` | `0.3` | Deterministic triangular-PDF film grain intensity from `0` (none) to `1` (strongest). |
| `Height` | `float` | `0` | Explicit drawing surface height in device-independent units (`0` uses responsive aspect height). |
| `Hint` | `string` | `"Drag a point to move it. Double click to add one."` | Canvas onboarding hint pill text; set `""` to hide. |
| `IsAnimated` | `bool` | `true` | Enables the seamless 20-second Lissajous drift orbit. |
| `IsPaused` | `bool` | `false` | Temporarily pauses drift animation while preserving simulation state. |
| `Label` | `string` | `"Gradient mesh"` | Accessible name and group label for the mesh editor. |
| `MaxPoints` | `int` | `8` | Maximum number of points allowed in the mesh, clamped between `2` and `8`. |
| `Mode` | `GradientMeshMode` | `GradientMeshMode.Editor` | Interactive `Editor` with handles and inspector, or edge-to-edge `Background` mode. |
| `ReduceTransparency` | `bool` | `false` | Switches the floating frosted-glass inspector to an opaque surface. |
| `SelectedPointIndex` | `int?` | `0` | Controlled selected point index (`0..N-1`) or `-1` to target `BaseColor`. |
| `Speed` | `double` | `1` | Multiplier for the 20-second Lissajous drift speed (`20 / Speed` seconds per cycle). |
| `Width` | `float` | `0` | Explicit drawing surface width in device-independent units (`0` stretches to container width). |
| `Palette` | `IReadOnlyList<GradientMeshSwatch>?` | `9 default swatches` | Named color swatches offered in the inspector bar. |
| `Points` | `IReadOnlyList<GradientMeshPoint>?` | `5 default points` | Ordered bottom-to-top color lobes blended in linear light. |
| `OnChanged` | `Action<GradientMeshValue>?` | `null` | Invoked with an immutable `GradientMeshValue` snapshot after edits. |
| `OnExported` | `Action<GradientMeshExportFormat, string?, byte[]?>?` | `null` | Invoked when `ExportCss()` or `ExportPngBytes()` runs. |
| `SelectedPointIndexChanged` | `Action<int>?` | `null` | Invoked when the active point or `BaseColor` selection changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `0` | Read-only count of `Build()` invocations (remains constant during drift/drag frames). |
| `CurrentPhase` | `double` | `0` | Read-only normalized drift phase in `[0, 1)`. |
| `CurrentSelectedIndex` | `int` | `0` | Read-only active point index (`-1` when targeting `BaseColor`). |
| `HasEdited` | `bool` | `false` | Read-only flag indicating whether at least one edit has occurred. |
| `HoveredPointIndex` | `int` | `-1` | Read-only index of the currently hovered point handle, or `-1`. |
| `IsColorPickerOpen` | `bool` | `false` | Read-only flag indicating whether the HSV/Hex color picker popover is open. |
| `LastAnnouncement` | `string` | `""` | Most recent screen-reader announcement string emitted by the editor. |

## Supporting types

### `GradientMeshExportFormat` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Css` | `0` | Self-contained CSS layers, drift keyframes, and SVG turbulence film grain. |
| `Png` | `1` | Pure-managed 24-bit RGB PNG image bytes encoded at the requested dimensions. |

### `GradientMeshMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Editor` | `0` | Interactive editor with draggable point handles, floating frosted-glass inspector, canvas hint, and CSS/PNG export. |
| `Background` | `1` | Pure live ambient mesh gradient filling its surface edge-to-edge without handles, inspector, or chrome. |

### `GradientMeshPoint` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier assigned to the mesh point. |
| `Name` | `string?` | `—` | Human-readable color name announced to screen readers. |
| `Color` | `Color` | `—` | Lobe color blended in linear light. |
| `X` | `double` | `—` | Normalized horizontal coordinate (`0.0–1.0`). |
| `Y` | `double` | `—` | Normalized vertical coordinate (`0.0–1.0`). |
| `Spread` | `double` | `—` | Normalized radial lobe reach (`0.15–1.2`). |
| `Hex` | `string` | `—` | Hexadecimal CSS representation of `Color`. |

### `GradientMeshSwatch` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display name for the swatch button and accessible label. |
| `Color` | `Color` | `—` | Swatch color applied to the active point or `BaseColor`. |
| `Hex` | `string` | `—` | Hexadecimal CSS string of `Color`. |

### `GradientMeshValue` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `BaseColor` | `Color` | `—` | Snapshot base background color. |
| `BaseHex` | `string` | `—` | Hexadecimal representation of `BaseColor`. |
| `Grain` | `double` | `—` | Snapshot film grain intensity (`0.0–1.0`). |
| `IsAnimated` | `bool` | `—` | Snapshot drift animation flag. |
| `Points` | `IReadOnlyList<GradientMeshPoint>` | `—` | Immutable ordered copy of all mesh points in the snapshot. |

## Related

- [Glass card](/arc/glass-card): Frosted-glass surface card designed to sit over rich live backdrops like `GradientMesh`.
- [Video player](/arc/video-player): Looping video surface and player for photographic motion backgrounds.
- [Infinite moodboard](/arc/infinite-moodboard): Free-roaming spatial canvas for photo and reference curation.
- [Carousel](/arc/carousel): Slide deck viewport for browsing sequential visual panels.

## Source

- `src/AwA.Arc.GradientMesh/GradientMesh.cs`
- NuGet package: `AwAUI.Arc.GradientMesh`
