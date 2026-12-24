---
title: "Radar chart"
summary: "Multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle."
---

<Demo name="Staff engineer panel scores" />

## When to use

`RadarChart` compares two or three profiles simultaneously across five to eight independent measures on one radial web. Each series draws a translucent filled polygon with a distinct 2 px line pattern (solid, dashed, dotted) and vertex dots, allowing viewers to spot strengths, spikes, and balance at a glance and sweep axes for exact comparative values.

- **Skill assessments and interview panels**: Compare candidate engineering scores (`Maya` vs. `Theo` / `Ines` / `Kofi`) across System design, Delivery, Debugging, Mentoring, Writing, and Product sense, morphing profiles on a bouncing spring.
- **Multi-attribute product comparisons**: Give each `RadarAxis` its own `Maximum` (30 h battery, 256 GB storage, 300 ppi display) and attach units dynamically via `ValueFormatter(value, axis)`.
- **Before-and-after architecture reviews**: Evaluate reliability, latency, cost, and developer velocity before and after a platform migration.
- **Balance and shape checks**: Highlight whether a capability profile is evenly rounded or specialized along specific spokes.

## When not to use

- **More than ~4 overlapping profiles**: Polygons begin to obscure each other; use grouped [Bar chart](/arc/bar-chart) or [Small multiples](/arc/small-multiples).
- **Exact ranking on a single measure**: Radial angles make fine length comparison difficult; use [Bar chart](/arc/bar-chart).
- **Trends across continuous time**: use [Line chart](/arc/line-chart).
- **Parts of one whole**: use [Donut chart](/arc/donut-chart) since radar axes are independent dimensions that do not sum to 100%.
- **Signed values or directional sequences**: Axes start at `0` in the center; use [Slope chart](/arc/slope-chart) or [Bar chart](/arc/bar-chart) for negative or two-period comparisons.

## Usage

Install `AwAUI.Arc.AdvancedCharts` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc.AdvancedCharts
```

```csharp
ArcTheme.Register();
AwA.Arc.AdvancedCharts.ArcAdvancedChartsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.AdvancedCharts

<RadarChart Label="Staff engineer panel scores"
            GridShape="RadarGridShape.Circle"
            Rings="4"
            FillOpacity="0.18"
            AxisDefinitions="@_axes"
            Series="@_series"
            ActiveAxis="@_activeAxis"
            ShowLegend="true"
            ShowTooltip="true"
            ActiveAxisChanged="@HandleAxisChanged" />
```

### Imperative C# usage

```csharp
var axes = new RadarAxis[]
{
    new("battery", "Battery life", 30),
    new("storage", "Storage", 256),
    new("screen", "Screen sharpness", 300),
    new("pen", "Pen response", 100),
    new("value", "Value for money", 10),
};

var chart = new RadarChart
{
    Label = "Tablet hardware comparison",
    GridShape = RadarGridShape.Polygon,
    Rings = 5,
    FillOpacity = 0.28,
    AxisDefinitions = axes,
    Series =
    [
        new RadarSeries("fernpad", "Fernpad 2", new Dictionary<string, double>
        {
            ["battery"] = 26, ["storage"] = 64, ["screen"] = 226, ["pen"] = 82, ["value"] = 8.1,
        }),
        new RadarSeries("quillbox", "Quillbox Air", new Dictionary<string, double>
        {
            ["battery"] = 14, ["storage"] = 128, ["screen"] = 264, ["pen"] = 94, ["value"] = 6.4,
        }),
    ],
    ValueFormatter = (val, axis) => axis.Key == "storage" ? $"{val:0} GB" : $"{val:0.#}",
};
```

## Examples

### Polygonal grid & stronger fills

Set `GridShape = RadarGridShape.Polygon` to draw concentric polygons with corners aligned on each spoke, combined with `Rings = 5`, `FillOpacity = 0.32`, and `Maximum = 10`.

<Demo name="Polygonal grid & stronger fills" />

### Per-axis scales & custom units

Define per-axis `Maximum` values on `RadarAxis` and pass an axis-aware `ValueFormatter(value, axis)` so the floating comparative tooltip renders exact heterogeneous units (`30 h`, `256 GB`, `300 ppi`).

<Demo name="Per-axis scales & custom units" />

### Compact & empty states

Below `360 px` wide, `RadarChart` automatically tightens its label gap to `CompactLabelGap` (`6 px`) and wraps exterior axis labels onto two lines. With fewer than 3 axes or zero series, it centers `EmptyLabel` and hides the legend.

<Demo name="Compact & empty states" />

## Anatomy and states

### Anatomy

1. **Concentric web (`Rings`, `GridShape`)**: Concentric circles (`RadarGridShape.Circle`) or polygons (`RadarGridShape.Polygon`) intersected by radial spokes—one spoke per axis, starting at 12 o'clock clockwise.
2. **Auto-aligned exterior axis labels**: Positioned beyond the outer ring (`LabelGap` / `CompactLabelGap`, `LabelWidth` / `CompactLabelWidth`) and wrapped automatically at narrow widths.
3. **Series polygons & line keys**: Translucent filled polygons (`FillOpacity`) outlined with distinct 2 px line patterns (solid, dashed, dotted) and vertex dots so series remain distinguishable without relying solely on color.
4. **Gliding spoke highlight & comparative tooltip**: Sweeping or focusing an axis illuminates the spoke with gliding vertex markers and opens a non-occluding multi-series tooltip (`ShowTooltip`).
5. **Interactive legend (`ShowLegend` / `IsLegendVisible`)**: Displays each series' line key and label; hovering isolates that profile (`ForwardSeriesKey`) while clicking toggles series visibility.

### Scales, missing values & SVG export

- Each axis scales from `0` at the center to `RadarAxis.Maximum` (falling back to `Maximum` / `MaxValue`, default `100`). Values above maximum clamp visually to the outer ring while tooltips still read the raw value; `NaN` or missing entries draw at the center and read as missing.
- Call `ExportSvg(width, height)` for a vector snapshot honoring current theme tokens, and inspect `Summary`, `Reading`, `Model` properties (`WebCenter`, `WebRadius`, `IsCompact`, `IsEmpty`, `IsMorphing`), and `BuildCount` as needed.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

### Best practices

- Limit comparisons to 2–3 series across 5–8 axes so polygon overlaps stay readable.
- Arrange related axes adjacently since neighboring spokes define the perceived shape of each polygon.
- Keep directional polarity consistent across axes (higher = better on every spoke) and supply `ValueFormatter` units whenever axes use heterogeneous scales.

## Motion

- **Spring bloom & profile morphing**: When `AnimateOnMount` is `true`, the web unfolds from the center on first reveal; swapping `Series` morphs vertices smoothly along a gently bouncing spring.
- **Gliding markers & tooltips**: Vertex markers travel along polygon outlines and the tooltip glides between axes directly on `DrawingSurface` via `UIClock` with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays bloom, morphs, and glides; **Reduced** uses quick crossfades without spatial movement; **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: The web surface exposes `role="group"` with `aria-label` combining `Label` and the active reading (`Reading`), backed by a complete `Summary` listing every profile's value on every axis.
- **Line-key legend toggles**: Each legend chip exposes `aria-pressed` and pairs color with line-key patterns and text labels so profiles are never distinguished by hue alone.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Focuses the radar web (reading the first axis), then moves through legend toggle buttons. |
| `ArrowRight` / `ArrowDown` | Steps clockwise to the next axis and updates `Reading`. |
| `ArrowLeft` / `ArrowUp` | Steps counter-clockwise to the previous axis. |
| `Home` / `End` | Jumps to the first or last axis. |
| `Enter` or `Space` | Toggles visibility of the focused legend series. |
| `Escape` | Clears the active axis reading and tooltip. |

## API reference

Public properties and callbacks on `RadarChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveAxis` | `string?` | `null` | Controlled active axis key being read, or `null`. |
| `AnimateOnMount` | `bool` | `true` | Unfolds the radar web from center on initial mount when motion is enabled. |
| `CompactLabelGap` | `double` | `6` | Radial gap in pixels between outer ring and axis labels below `360 px` width. |
| `CompactLabelWidth` | `double` | `68` | Maximum label width in pixels in compact layout mode. |
| `Description` | `string?` | `null` | Optional subtitle rendered below `Title`. |
| `EmptyLabel` | `string` | `"No data"` | Centered message shown when fewer than 3 axes or no series are present. |
| `FillOpacity` | `double` | `0.18` | Fill opacity of each series polygon in `[0, 1]`. |
| `Frameless` | `bool` | `false` | Omits the outer card chrome for embedding inside custom containers. |
| `GridShape` | `RadarGridShape` | `Circle` | `Circle` concentric rings (default) or `Polygon` rings with corners on each axis. |
| `IsLegendVisible` | `bool?` | `null` | Official Arc alias for `ShowLegend`. |
| `Label` | `string?` | `null` | Accessible chart title announced by assistive technology. |
| `LabelGap` | `double` | `12` | Radial gap in pixels between the outer ring and exterior axis labels. |
| `LabelWidth` | `double` | `112` | Maximum width in pixels reserved for exterior axis labels. |
| `LegendGap` | `double` | `14` | Vertical gap in pixels between the radar web and the legend. |
| `LineKeyWidth` | `double` | `22` | Width in pixels of each series' line-key swatch in the legend and tooltip. |
| `MarkerRadius` | `double` | `4` | Radius in pixels of vertex dots on the active axis. |
| `MaxValue` | `double` | `100` | Outer ring maximum value (overridden by `Maximum` or `RadarAxis.Maximum`). |
| `Maximum` | `double?` | `null` | Official Arc alias for `MaxValue` when an axis defines no per-axis `Maximum`. |
| `Rings` | `int` | `4` | Number of concentric web rings. |
| `ShowLegend` | `bool` | `true` | Shows the interactive legend with line keys below the web (overridden by `IsLegendVisible`). |
| `ShowTooltip` | `bool` | `true` | Shows the comparative multi-series tooltip when hovering or focusing axes. |
| `Size` | `float` | `320` | Largest diameter of the web in logical pixels; shrinks automatically so exterior labels never clip. |
| `StrokeThickness` | `double` | `2` | Stroke thickness in pixels for each series polygon outline. |
| `Title` | `string?` | `null` | Optional visible title rendered above the chart. |
| `TooltipGap` | `double` | `10` | Clearance in pixels between the hovered spoke/label and the floating tooltip. |
| `Axes` | `IReadOnlyList<string>` | `[]` | Simple axis label strings clockwise from top (`AxisDefinitions` takes precedence when set). |
| `AxisDefinitions` | `IReadOnlyList<RadarAxis>?` | `null` | Official axis definitions with stable `Key`, display `Label`, and optional per-axis `Maximum`. |
| `Series` | `IReadOnlyList<RadarSeries>` | `[]` | Profiles in drawing, color, and line-key order; replacing a slot morphs vertices on a spring. |
| `ActiveAxisChanged` | `Action<RadarChartActiveAxisChangedEventArgs>?` | `null` | Raised when the active axis being read changes. |
| `FormatValue` | `Func<double, string>?` | `null` | Simple value formatter (overridden by `ValueFormatter` when set). |
| `OnActiveAxisChanged` | `Action<string?, RadarAxis?>?` | `null` | Convenience callback raised with `(key, axis)` when the active axis changes. |
| `ValueFormatter` | `Func<double, RadarAxis, string>?` | `null` | Axis-aware formatter receiving both the raw value and its `RadarAxis`. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveAxisIndex` | `int` | `-1` | Read-only zero-based index of the currently active axis (`-1` when none). |
| `AxisPositionValue` | `double` | `0` | Read-only interpolated angle/index position of the active spoke marker. |
| `BuildCount` | `int` | `0` | Read-only count of `Build()` invocations for diagnostics. |
| `CurrentActiveAxis` | `string?` | `null` | Read-only key of the currently active axis, or `null`. |
| `CurrentLabelGap` | `double` | `12` | Read-only resolved label gap accounting for compact width mode. |
| `DimValue` | `double` | `0` | Read-only normalized dimming progress (`0..1`) when isolating a legend series. |
| `ForwardSeriesKey` | `string?` | `null` | Read-only key of the series currently brought forward via legend hover/focus. |
| `IsCompact` | `bool` | `false` | Read-only flag indicating whether compact narrow layout (`<360 px`) is active. |
| `IsEmpty` | `bool` | `true` | Read-only flag indicating fewer than 3 axes or zero series. |
| `IsMorphing` | `bool` | `false` | Read-only flag indicating whether series vertices or reveal springs are animating. |
| `IsMotionRunning` | `bool` | `false` | Read-only flag indicating whether the `UIClock` animation loop is active. |
| `IsTooltipOpen` | `bool` | `false` | Read-only flag indicating whether the comparative tooltip is currently open. |
| `MarkerFadeValue` | `double` | `0` | Read-only normalized opacity (`0..1`) of active-axis vertex markers. |
| `MorphValue` | `double` | `1` | Read-only normalized vertex morph progress (`0..1`). |
| `Reading` | `string?` | `null` | Read-only accessible readout for the active axis, or `null` when cleared. |
| `RevealFadeValue` | `double` | `1` | Read-only normalized fade progress during initial reveal. |
| `Summary` | `string` | `""` | Read-only accessible summary listing every profile's value on every axis. |
| `TooltipLines` | `IReadOnlyList<string>` | `[]` | Read-only formatted text lines currently displayed in the floating tooltip. |
| `TooltipPresence` | `double` | `0` | Read-only normalized tooltip fade/presence progress (`0..1`). |
| `TooltipRect` | `Rect` | `default` | Read-only bounding rectangle of the floating tooltip. |
| `UnfoldValue` | `double` | `1` | Read-only normalized center-outward web unfold progress (`0..1`). |
| `WebCenter` | `Point` | `default` | Read-only computed center point of the radar web. |
| `WebRadius` | `double` | `0` | Read-only computed outer radius of the radar web in logical pixels. |
| `WebRect` | `Rect` | `default` | Read-only bounding rectangle enclosing the radar web. |

## Supporting types

### `RadarAxis` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Stable axis identifier referenced by `ActiveAxis` and `RadarSeries.AxisValues`. |
| `Label` | `string` | `—` | Exterior axis label displayed at the tip of the spoke. |
| `Maximum` | `double?` | `null` | Optional per-axis maximum value at the outer ring (falls back to chart `Maximum`). |

### `RadarChartActiveAxisChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string?` | `null` | Key of the active axis being read, or `null` when cleared. |
| `Axis` | `RadarAxis?` | `null` | The `RadarAxis` being read, or `null` when cleared. |
| `AxisIndex` | `int` | `-1` | Zero-based index of the active axis, or `-1` when cleared. |

### `RadarGridShape` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Circle` | `0` | Concentric circular grid rings (default). |
| `Polygon` | `1` | Concentric polygonal rings with vertices aligned along each radial spoke. |

### `RadarSeries` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable series identifier preserving spring morphing across updates. |
| `Label` | `string` | `—` | Profile name displayed in the legend and comparative tooltip. |
| `Values` | `IReadOnlyList<double>` | `[]` | Raw numeric values ordered by axis (`NaN` represents a missing value). |
| `Color` | `Color?` | `null` | Optional explicit color overriding the default series palette slot. |
| `AxisValues` | `IReadOnlyDictionary<string, double>?` | `null` | Optional axis-keyed value map (populated when constructed from key-value pairs). |
| `Key` | `string` | `—` | Canonical series key matching `Id`. |

## Related

- [Bar chart](/arc/bar-chart): Exact value comparison and ranking on a single measure.
- [Line chart](/arc/line-chart): Time-series trend comparison across continuous intervals.
- [Slope chart](/arc/slope-chart): Before-and-after two-moment comparison across items.
- [Donut chart](/arc/donut-chart): Part-to-whole composition breakdown.
- [Chord diagram](/arc/chord-diagram): Bilateral relationships around a circular ring.

## Source

- `src/AwA.Arc.AdvancedCharts/RadarChart.cs`
- NuGet package: `AwAUI.Arc.AdvancedCharts`
