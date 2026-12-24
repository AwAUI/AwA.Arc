---
title: "Radar chart"
summary: "Multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle."
---

<Demo name="Staff engineer panel scores" />

## When to use

`RadarChart` — Multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle.

- Use when you need multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle.
- **Complex relational analysis**: visualize flows, hierarchies, multilateral links, and multi-axis comparisons with interactive isolation.
- **Live operational monitoring**: stream rolling metrics or animate rank changes smoothly with play/pause and scrub controls.
- **High-density tabular analysis**: sort, filter, edit, and export large structured datasets directly inside analytics views.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.AdvancedCharts` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.AdvancedCharts
```

```csharp
ArcTheme.Register();
AwA.Arc.AdvancedCharts.ArcAdvancedChartsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Polygonal grid & stronger fills

Official Arc PolygonGrid demo: GridShape = RadarGridShape.Polygon draws concentric pentagons with corners on each axis, paired with 5 rings, FillOpacity = 0.32, Maximum = 10, and distinct solid/dashed line keys.

<Demo name="Polygonal grid & stronger fills" />

### Per-axis scales & custom units

Official Arc ProductCompare demo: each axis defines its own Maximum (30 h, 256 GB, 300 ppi, 100, 10) and ValueFormatter attaches the matching unit in the comparative tooltip across three profiles with solid, dashed, and dotted line keys.

<Demo name="Per-axis scales & custom units" />

### Compact & empty states

Below 360px wide, RadarChart automatically tightens its label gap to 6px and wraps exterior axis labels onto two lines. With fewer than three axes or no series, it centers EmptyLabel and hides the legend.

<Demo name="Compact & empty states" />

## Anatomy and states

Use RadarChart to compare 2–3 profiles across 5–8 independent measures (skill assessments, product comparisons, before/after reviews). For exact ranking on one measure use BarChart; for change over time use LineChart; for parts of a whole use DonutChart.

`RadarChart` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle.
- Official Arc Pro polar spider / radar chart: compares multiple profiles across concentric circular or polygonal rings and radial spokes with auto-aligned exterior axis labels, translucent filled polygons with distinct 2px line-key patterns and vertex dots, spring bloom entrance from center, gently bouncing profile morphs, active-axis spoke & gliding vertex markers, non-occluding multi-series floating tooltip, interactive legend hover isolation & series toggle, and full keyboard + motion-level compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Official Arc Pro polar spider / radar chart: compares multiple profiles across concentric circular or polygonal rings and radial spokes with auto-aligned exterior axis labels, translucent filled polygons with distinct 2px line-key patterns and vertex dots, spring bloom entrance from center, gently bouncing profile morphs, active-axis spoke & gliding vertex markers, non-occluding multi-series floating tooltip, interactive legend hover isolation & series toggle, and full keyboard + motion-level compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.
- **Semantic roles**: `group`.
- **ARIA attributes**: `aria-label`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: Official Arc Pro polar spider / radar chart: compares multiple profiles across concentric circular or polygonal rings and radial spokes with auto-aligned exterior axis labels, translucent filled polygons with distinct 2px line-key patterns and vertex dots, spring bloom entrance from center, gently bouncing profile morphs, active-axis spoke & gliding vertex markers, non-occluding multi-series floating tooltip, interactive legend hover isolation & series toggle, and full keyboard + motion-level compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.
- **Performance**: Official Arc Pro polar spider / radar chart: compares multiple profiles across concentric circular or polygonal rings and radial spokes with auto-aligned exterior axis labels, translucent filled polygons with distinct 2px line-key patterns and vertex dots, spring bloom entrance from center, gently bouncing profile morphs, active-axis spoke & gliding vertex markers, non-occluding multi-series floating tooltip, interactive legend hover isolation & series toggle, and full keyboard + motion-level compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `RadarChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveAxis` | `string?` | `null` | Controlled active axis key being read, or null. |
| `AnimateOnMount` | `bool` | `true` | Whether the web blooms from center on mount when motion is enabled (default true). |
| `CompactLabelGap` | `double` | `6` | Controls the compact label gap setting. |
| `CompactLabelWidth` | `double` | `68` | Controls the compact label width setting. |
| `Description` | `string?` | `null` | Optional subtitle/description rendered below Title. |
| `EmptyLabel` | `string` | `"No data"` | Message centered when fewer than 3 axes or no series are present. |
| `FillOpacity` | `double` | `0.18` | Fill opacity of each series polygon in [0, 1]. |
| `Frameless` | `bool` | `false` | Omits the outer card chrome for embedding inside custom containers. |
| `GridShape` | `RadarGridShape` | `Circle` | Concentric Circle rings (default) or Polygon rings with corners on each axis. |
| `IsLegendVisible` | `bool?` | `null` | Official Arc alias for ShowLegend. |
| `Label` | `string?` | `null` | Accessible chart title announced by assistive technology. |
| `LabelGap` | `double` | `12` | Controls the label gap setting. |
| `LabelWidth` | `double` | `112` | Controls the label width setting. |
| `LegendGap` | `double` | `14` | Controls the legend gap setting. |
| `LineKeyWidth` | `double` | `22` | Controls the line key width setting. |
| `MarkerRadius` | `double` | `4` | Controls the marker radius setting. |
| `MaxValue` | `double` | `100` | Outer ring maximum value (default 100). Overridden by Maximum and Maximum. |
| `Maximum` | `double?` | `null` | Official Arc alias for MaxValue (value at the outer ring when an axis has no Maximum). |
| `Rings` | `int` | `4` | Number of concentric rings in the web. |
| `ShowLegend` | `bool` | `true` | Shows the interactive legend with line keys below the web (default true). Overridden by IsLegendVisible when set. |
| `ShowTooltip` | `bool` | `true` | Shows the comparative floating multi-series tooltip when hovering or focusing axes (default true). |
| `Size` | `float` | `320` | Largest diameter of the web in logical pixels; automatically shrinks so exterior labels never clip. |
| `StrokeThickness` | `double` | `2` | Controls the stroke thickness setting. |
| `Title` | `string?` | `null` | Optional visible title rendered above the chart. |
| `TooltipGap` | `double` | `10` | Controls the tooltip gap setting. |
| `Axes` | `IReadOnlyList<string>` | `[]` | Simple axis label strings clockwise from top (legacy backwards-compatible API). When AxisDefinitions is set, AxisDefinitions takes precedence. |
| `AxisDefinitions` | `IReadOnlyList<RadarAxis>?` | `null` | Official Arc axis definitions with stable Key, display Label, and optional per-axis Maximum. |
| `Series` | `IReadOnlyList<RadarSeries>` | `[]` | Profiles in drawing, color, and line-key order. Replacing a slot morphs its vertices on a bouncing spring. |
| `ActiveAxisChanged` | `Action<RadarChartActiveAxisChangedEventArgs>?` | `null` | Raised when the axis being read changes (official Arc event signature). |
| `FormatValue` | `Func<double, string>?` | `null` | Simple value formatter (legacy API). Overridden by ValueFormatter when set. |
| `OnActiveAxisChanged` | `Action<string, RadarAxis>?` | `null` | Convenience callback raised when the active reading axis changes. |
| `ValueFormatter` | `Func<double, RadarAxis, string>?` | `null` | Official Arc axis-aware formatter receiving both the raw value and its RadarAxis. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveAxisIndex` | `int` | `not extracted` | Read-only active axis index state exposed by the component. |
| `AxisPositionValue` | `double` | `not extracted` | Read-only axis position value state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `CurrentActiveAxis` | `string?` | `not extracted` | Read-only current active axis state exposed by the component. |
| `CurrentLabelGap` | `double` | `not extracted` | Read-only current label gap state exposed by the component. |
| `DimValue` | `double` | `not extracted` | Read-only dim value state exposed by the component. |
| `ForwardSeriesKey` | `string?` | `not extracted` | Read-only forward series key state exposed by the component. |
| `IsCompact` | `bool` | `not extracted` | Read-only is compact state exposed by the component. |
| `IsEmpty` | `bool` | `not extracted` | Read-only is empty state exposed by the component. |
| `IsMorphing` | `bool` | `not extracted` | Read-only is morphing state exposed by the component. |
| `IsMotionRunning` | `bool` | `not extracted` | Read-only is motion running state exposed by the component. |
| `IsTooltipOpen` | `bool` | `not extracted` | Read-only is tooltip open state exposed by the component. |
| `MarkerFadeValue` | `double` | `not extracted` | Read-only marker fade value state exposed by the component. |
| `MorphValue` | `double` | `not extracted` | Read-only morph value state exposed by the component. |
| `Reading` | `string?` | `not extracted` | Accessible readout for the active axis, or null when no axis is active. |
| `RevealFadeValue` | `double` | `not extracted` | Read-only reveal fade value state exposed by the component. |
| `Summary` | `string` | `not extracted` | Accessible summary listing every profile's value on every axis. |
| `TooltipLines` | `IReadOnlyList<string>` | `not extracted` | Read-only tooltip lines state exposed by the component. |
| `TooltipPresence` | `double` | `not extracted` | Read-only tooltip presence state exposed by the component. |
| `TooltipRect` | `Rect` | `not extracted` | Read-only tooltip rect state exposed by the component. |
| `UnfoldValue` | `double` | `not extracted` | Read-only unfold value state exposed by the component. |
| `WebCenter` | `Point` | `not extracted` | Read-only web center state exposed by the component. |
| `WebRadius` | `double` | `not extracted` | Read-only web radius state exposed by the component. |
| `WebRect` | `Rect` | `not extracted` | Read-only web rect state exposed by the component. |

## Supporting types

### `RadarAxis` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Key of the axis being read, or null when the reading was cleared. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Maximum` | `double?` | `—` | Structured data supplied by the consuming application. |

### `RadarChartActiveAxisChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string?` | `—` | Key of the axis being read, or null when the reading was cleared. |
| `Axis` | `RadarAxis?` | `—` | The axis being read, or null. |
| `AxisIndex` | `int` | `—` | Zero-based index of the active axis, or -1 when cleared. |

### `RadarGridShape` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Circle` | `0` | Concentric circles (official Arc default). |
| `Polygon` | `1` | Concentric polygons with one corner on each axis. |

### `RadarSeries` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Values` | `IReadOnlyList<double>` | `—` | Raw values per axis (NaN when missing), used for tooltip and accessibility readings. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `AxisValues` | `IReadOnlyDictionary<string, double>?` | `—` | Optional axis-keyed values map (used when constructed from key-value pairs). |
| `Key` | `string` | `—` | Key of the axis being read, or null when the reading was cleared. |

## Related

- [Sunburst](/arc/sunburst-chart): Hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting.
- [Sankey flow](/arc/sankey-flow): Cubic Bézier flow ribbon diagram with interactive node path tracing and flow volume readout.
- [Funnel chart](/arc/funnel-chart): Multi-stage conversion funnel with step-to-step retention percentages and overall conversion readout.
- [Realtime stream](/arc/realtime-stream): Live UIClock-driven rolling telemetry area chart with play/pause control and current/avg/peak readouts.
- [Race bar chart](/arc/race-bar-chart): Animated leaderboard bar race with smooth spring rank reordering, play/pause and period scrubbers.

## Source

- `src/AwA.Arc.AdvancedCharts/RadarChart.cs`
- NuGet package: `AwAUI.Arc.AdvancedCharts`
