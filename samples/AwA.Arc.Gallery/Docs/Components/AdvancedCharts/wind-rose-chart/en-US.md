---
title: "Wind rose chart"
summary: "Meteorological polar frequency rose with stacked speed-bin petals, calm disc and percent/count rings."
---

<Demo name="Harbour station, hourly wind in 2025" />

## When to use

`WindRoseChart` — Meteorological polar frequency rose with stacked speed-bin petals, calm disc and percent/count rings.

- Use when you need meteorological polar frequency rose with stacked speed-bin petals, calm disc and percent/count rings.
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

### Sector resolution (8 / 16 / 32 points)

Official Arc SectorCounts demo: re-bin the same 8,760 readings into 8, 16, or 32 compass directions. Each new petal springs from the old sector covering its direction, and direction labels thin automatically while preserving N/E/S/W.

<Demo name="Sector resolution (8 / 16 / 32 points)" />

### Percent vs Count radial axis

Official Arc CountAxis demo: switch between Percent of hours (calm included) and raw Hours on January's 744 observations — nice integer ring steps and petals spring smoothly to the new radial scale.

<Demo name="Percent vs Count radial axis" />

### Custom speed bins, knots & fixed rings

Official Arc CustomBins demo: define custom Beaufort-style knot bands with explicit palette colors, textual compass row directions (N..NW), and fixed RadialMaximum = 30 / RadialStep = 10.

<Demo name="Custom speed bins, knots & fixed rings" />

### Sector selection & directional readout

Official Arc Selection demo: set IsSelectionEnabled = true so clicking or pressing Enter outlines the chosen petal in 2px Foreground ink and reports its angular bounds, share, hours, and modal speed band.

<Demo name="Sector selection & directional readout" />

### Live month-by-month playback

Official Arc LiveUpdate demo: cycles through January–December so winter northerly gusts and summer south-westerly sea winds morph across all 16×6 petals on a single damped spring.

<Demo name="Live month-by-month playback" />

### Compact & empty states

Below 360px wide, WindRoseChart automatically tightens its label gap to 6px and thins labels cleanly; with no observations or calm amount, it centers EmptyLabel and hides the legend.

<Demo name="Compact & empty states" />

## Anatomy and states

Use WindRoseChart to show directional frequency coupled with a magnitude breakdown (wind speed, wave height, acoustic bearing, or directional traffic). Keep calm readings in the Calm disc rather than assigning them to North, and prefer 8 or 16 sectors unless you have thousands of observations.

`WindRoseChart` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Selected**: marks the active item with semantic accent/foreground tokens and keyboard focus tracking.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Official Arc Pro meteorological polar frequency rose: stacked directional petals across 4–72 sectors (with 4/8/16/32 compass point labels and automatic collision thinning), concentric nice-step Percent or Count frequency rings with surface-pill ring labels, central Calm disc with tabular readout, sequential OKLab speed ramp (or custom bin colors), hover sector & speed-bin spotlighting with 8-candidate non-occluding breakdown tooltip, interactive legend hover highlight & speed-bin filtering, spring bloom entrance & sector-reshape morphing, keyboard navigation, and Full/Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Official Arc Pro meteorological polar frequency rose: stacked directional petals across 4–72 sectors (with 4/8/16/32 compass point labels and automatic collision thinning), concentric nice-step Percent or Count frequency rings with surface-pill ring labels, central Calm disc with tabular readout, sequential OKLab speed ramp (or custom bin colors), hover sector & speed-bin spotlighting with 8-candidate non-occluding breakdown tooltip, interactive legend hover highlight & speed-bin filtering, spring bloom entrance & sector-reshape morphing, keyboard navigation, and Full/Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.
- **Semantic roles**: `group`.
- **ARIA attributes**: `aria-label`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Official Arc Pro meteorological polar frequency rose: stacked directional petals across 4–72 sectors (with 4/8/16/32 compass point labels and automatic collision thinning), concentric nice-step Percent or Count frequency rings with surface-pill ring labels, central Calm disc with tabular readout, sequential OKLab speed ramp (or custom bin colors), hover sector & speed-bin spotlighting with 8-candidate non-occluding breakdown tooltip, interactive legend hover highlight & speed-bin filtering, spring bloom entrance & sector-reshape morphing, keyboard navigation, and Full/Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.
- **Performance**: Official Arc Pro meteorological polar frequency rose: stacked directional petals across 4–72 sectors (with 4/8/16/32 compass point labels and automatic collision thinning), concentric nice-step Percent or Count frequency rings with surface-pill ring labels, central Calm disc with tabular readout, sequential OKLab speed ramp (or custom bin colors), hover sector & speed-bin spotlighting with 8-candidate non-occluding breakdown tooltip, interactive legend hover highlight & speed-bin filtering, spring bloom entrance & sector-reshape morphing, keyboard navigation, and Full/Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `WindRoseChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveIndex` | `int` | `-1` | Controlled index of the active reading sector, or -1. |
| `AnimateOnMount` | `bool` | `true` | Whether petals bloom smoothly outward from the calm disc on mount when motion is enabled (default true). |
| `Calm` | `double` | `0` | Calm observation count or percentage displayed inside the central Calm disc and included in the 100% percent denominator. |
| `CompactLabelGap` | `double` | `6` | Controls the compact label gap setting. |
| `Description` | `string?` | `null` | Optional subtitle/description rendered below Title. |
| `EmptyLabel` | `string` | `"No data"` | Message centered when no positive observations or calm readings exist. |
| `Frameless` | `bool` | `false` | Omits the outer card border/background/shadow for embedding inside custom surfaces. |
| `HoleRatio` | `double` | `0.18` | Controls the hole ratio setting. |
| `IsLegendVisible` | `bool?` | `null` | Official Arc alias for ShowLegend. |
| `IsSelectionEnabled` | `bool` | `false` | Enables click/tap/Enter sector selection with a 2px Foreground envelope outline. |
| `Label` | `string?` | `null` | Accessible name for the chart (falls back to Title or "Wind rose"). |
| `LabelGap` | `double` | `10` | Controls the label gap setting. |
| `LegendGap` | `double` | `14` | Controls the legend gap setting. |
| `RadialAxis` | `WindRoseRadialAxis` | `Percent` | Percent of all observations (calm included) or raw Count. |
| `RadialMaximum` | `double` | `NaN` | Fixed value at the outer ring; NaN (default) picks a nice multiple of the ring step. |
| `RadialStep` | `double` | `NaN` | Fixed step between rings; NaN (default) picks 1, 2, 2.5, or 5 × 10ⁿ for at most 5 rings. |
| `SectorCount` | `int` | `16` | Number of directional sectors (4..72). 4, 8, 16, and 32 automatically receive compass abbreviations; others use degrees. |
| `SectorFill` | `double` | `0.84` | Controls the sector fill setting. |
| `SegmentCorner` | `double` | `2` | Controls the segment corner setting. |
| `SegmentGap` | `double` | `2` | Controls the segment gap setting. |
| `SelectedIndex` | `int` | `-1` | Controlled index of the selected sector (drawn with a 2px Foreground envelope), or -1. |
| `ShowLegend` | `bool` | `true` | Shows the interactive speed-bin legend below the rose (default true). Overridden by IsLegendVisible when set. |
| `Size` | `float` | `320` | Maximum rose diameter in logical pixels; shrinks automatically so direction labels never clip. |
| `StartAngle` | `double` | `0` | Screen angle in degrees clockwise from 12 o'clock where sector 0 (north) is centred (default 0). |
| `SweepDirection` | `WindRoseSweepDirection` | `WindRoseSweepDirection.Clockwise` | Which way sectors sweep around the rose (default Clockwise). |
| `Title` | `string?` | `null` | Optional visible title rendered above the chart. |
| `TooltipGap` | `double` | `12` | Controls the tooltip gap setting. |
| `Unit` | `string` | `"m/s"` | Speed unit appended to auto-generated bin labels. |
| `Bins` | `IReadOnlyList<WindRoseBin>?` | `Default (0.5..10)` | Speed bins inner-to-outer with Minimum, optional Label, and optional explicit Color (otherwise OKLab sequential ramp). |
| `DirectionLabels` | `IReadOnlyList<string>?` | `null` | Optional custom labels per sector from sector 0. |
| `Records` | `IReadOnlyList<WindRoseRecord>?` | `null` | Optional long-form directional records (direction, bin index, amount); combined with Rows. |
| `Rows` | `IReadOnlyList<WindRoseRow>` | `[]` | Wide-form directional data rows: one row per direction with amounts per speed bin. |
| `OnActiveIndexChanged` | `Action<int, int, WindRoseSector>?` | `null` | Callback raised whenever pointer hover or keyboard navigation changes the active reading sector/bin. |
| `OnItemInvoked` | `Action<WindRoseItemInvokedEventArgs>?` | `null` | Official Arc callback raised whenever the user chooses a sector (click, tap, Enter, or Space), even if already selected. |
| `OnSectorSelected` | `Action<WindRoseSector>?` | `null` | Backwards-compatible callback raised when a sector is selected or cleared. |
| `OnSelectionChanged` | `Action<WindRoseSelectionChangedEventArgs>?` | `null` | Official Arc callback raised whenever CurrentSelectedIndex changes. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Formats displayed values in rings, calm center, tooltips, and accessible readings. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `AnimatedMaximum` | `double` | `not extracted` | Read-only animated maximum state exposed by the component. |
| `BinDimValue` | `double` | `not extracted` | Read-only bin dim value state exposed by the component. |
| `BinLabels` | `IReadOnlyList<string>` | `not extracted` | Labels of the resolved speed bins in inner-to-outer order. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `CalmRadius` | `double` | `not extracted` | Read-only calm radius state exposed by the component. |
| `CurrentActiveBin` | `int` | `not extracted` | Read-only current active bin state exposed by the component. |
| `CurrentActiveIndex` | `int` | `not extracted` | Read-only current active index state exposed by the component. |
| `CurrentSelectedIndex` | `int` | `not extracted` | Read-only current selected index state exposed by the component. |
| `DimValue` | `double` | `not extracted` | Read-only dim value state exposed by the component. |
| `HighlightedBin` | `int` | `not extracted` | Read-only highlighted bin state exposed by the component. |
| `IsCompact` | `bool` | `not extracted` | Read-only is compact state exposed by the component. |
| `IsEmpty` | `bool` | `not extracted` | Read-only is empty state exposed by the component. |
| `IsMorphing` | `bool` | `not extracted` | Read-only is morphing state exposed by the component. |
| `IsMotionRunning` | `bool` | `not extracted` | Read-only is motion running state exposed by the component. |
| `IsTooltipOpen` | `bool` | `not extracted` | Read-only is tooltip open state exposed by the component. |
| `LabelStep` | `int` | `not extracted` | Read-only label step state exposed by the component. |
| `Labels` | `IReadOnlyList<string>` | `not extracted` | Label and localization strings consumed by the component. |
| `Model` | `WindRoseModel` | `not extracted` | Read-only model state exposed by the component. |
| `Reading` | `string?` | `not extracted` | Accessible reading for the currently active sector, or null. |
| `RebuildCount` | `int` | `not extracted` | Read-only rebuild count state exposed by the component. |
| `RevealFadeValue` | `double` | `not extracted` | Read-only reveal fade value state exposed by the component. |
| `RingValues` | `IReadOnlyList<double>` | `not extracted` | Read-only ring values state exposed by the component. |
| `RoseCenter` | `Point` | `not extracted` | Read-only rose center state exposed by the component. |
| `RoseRadius` | `double` | `not extracted` | Read-only rose radius state exposed by the component. |
| `Sectors` | `IReadOnlyList<WindRoseSector>` | `not extracted` | Read-only sectors state exposed by the component. |
| `Summary` | `string` | `not extracted` | Accessible summary: the calm share and every sector's total. |
| `TooltipLines` | `IReadOnlyList<string>` | `not extracted` | Read-only tooltip lines state exposed by the component. |
| `TooltipPresence` | `double` | `not extracted` | Read-only tooltip presence state exposed by the component. |
| `TooltipRect` | `Rect` | `not extracted` | Read-only tooltip rect state exposed by the component. |

## Supporting types

### `WindRoseBin` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Minimum` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Label` | `string?` | `—` | Display label shown in the UI. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |

### `WindRoseItemInvokedEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Index` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Item` | `WindRoseSector` | `—` | Structured data supplied by the consuming application. |
| `Bin` | `int` | `—` | Numeric value supplied by the consuming application. |

### `WindRoseModel` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `SectorCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `BinCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Raw` | `double[]` | `—` | Collection data supplied by the consuming application. |
| `Display` | `double[]` | `—` | Collection data supplied by the consuming application. |
| `Top` | `double[]` | `—` | Collection data supplied by the consuming application. |
| `SectorTotals` | `double[]` | `—` | Collection data supplied by the consuming application. |
| `SectorStacks` | `double[]` | `—` | Collection data supplied by the consuming application. |
| `BinTotals` | `double[]` | `—` | Collection data supplied by the consuming application. |
| `UnfilteredBinTotals` | `double[]` | `—` | Collection data supplied by the consuming application. |
| `Calm` | `double` | `—` | Numeric value supplied by the consuming application. |
| `CalmDisplay` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Total` | `double` | `—` | Numeric value supplied by the consuming application. |
| `MaxStack` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Maximum` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Step` | `double` | `—` | Numeric value supplied by the consuming application. |
| `IsPercent` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsEmpty` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `WindRoseRadialAxis` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Percent` | `0` | Percent of all observations, calm included. |
| `Count` | `1` | The amounts as given, such as observation counts. |

### `WindRoseRecord` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Direction` | `object?` | `—` | Structured data supplied by the consuming application. |
| `Bin` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Value` | `double` | `—` | Primary value carried by the model. |

### `WindRoseRow` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Direction` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Values` | `IReadOnlyList<double>` | `—` | Collection data supplied by the consuming application. |
| `DirectionText` | `string?` | `—` | Optional textual direction (compass abbreviation such as `"NNE"` or `"SW"`, custom label, or degree string such as `"225°"`). When set, takes precedence over numeric Direction. |

### `WindRoseSector` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Index` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Direction` | `double` | `—` | Numeric value supplied by the consuming application. |
| `From` | `double` | `—` | Numeric value supplied by the consuming application. |
| `To` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Values` | `IReadOnlyList<double>` | `—` | Collection data supplied by the consuming application. |
| `Total` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Share` | `double` | `—` | Numeric value supplied by the consuming application. |

### `WindRoseSelectionChangedEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldIndex` | `int` | `—` | Numeric value supplied by the consuming application. |
| `NewIndex` | `int` | `—` | Numeric value supplied by the consuming application. |
| `OldItem` | `WindRoseSector?` | `—` | Structured data supplied by the consuming application. |
| `NewItem` | `WindRoseSector?` | `—` | Structured data supplied by the consuming application. |

### `WindRoseSweepDirection` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Clockwise` | `0` | Clockwise, matching a compass rose (default). |
| `CounterClockwise` | `1` | Counter-clockwise. |

## Related

- [Sunburst](/arc/sunburst-chart): Hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting.
- [Sankey flow](/arc/sankey-flow): Cubic Bézier flow ribbon diagram with interactive node path tracing and flow volume readout.
- [Funnel chart](/arc/funnel-chart): Multi-stage conversion funnel with step-to-step retention percentages and overall conversion readout.
- [Radar chart](/arc/radar-chart): Multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle.
- [Realtime stream](/arc/realtime-stream): Live UIClock-driven rolling telemetry area chart with play/pause control and current/avg/peak readouts.

## Source

- `src/AwA.Arc.AdvancedCharts/WindRoseChart.cs`
- NuGet package: `AwAUI.Arc.AdvancedCharts`
