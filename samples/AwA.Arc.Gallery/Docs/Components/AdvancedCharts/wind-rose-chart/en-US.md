---
title: "Wind rose chart"
summary: "Meteorological polar frequency rose with stacked speed-bin petals, calm disc and percent/count rings."
---

<Demo name="Harbour station, hourly wind in 2025" />

## When to use

`WindRoseChart` visualizes directional frequency paired with stacked magnitude bands around a compass rose. Each directional sector renders as a petal whose total length encodes how often observations came from that bearing, segmented from inner to outer by speed bins (`WindRoseBin`), while directionless calm observations sit in the central Calm disc.

- **Meteorological and site wind studies**: Analyze a station's hourly wind over a year, season, or month for runway orientation, wind turbines, harbour approaches, or building ventilation (`WindRoseBinning.Bin` bins raw `(Direction, Speed)` observations directly).
- **Environmental dispersal and safety**: Show where smoke, odour, noise, or plumes travel most often and at what speeds.
- **Wave, marine, and directional traffic roses**: Compare ocean swell directions by wave height or traffic heading by speed class across 4 to 72 sectors (`SectorCount`).
- **Seasonal comparison & sector drill-down**: Animate monthly roses on a single damped spring (`Live month-by-month playback`) or enable `IsSelectionEnabled` to inspect exact sector bounds, share, and modal speed bands.

## When not to use

- **One scalar value per axis without stacked magnitude bins**: use [Radar chart](/arc/radar-chart).
- **Continuous wind speed or direction over time**: use [Line chart](/arc/line-chart) or [Realtime stream](/arc/realtime-stream).
- **Exact side-by-side comparison of discrete totals**: radial petals at different angles are harder to compare precisely than bars; use [Bar chart](/arc/bar-chart).
- **Non-cyclic categories** (where the last category does not wrap cleanly beside the first): use [Bar chart](/arc/bar-chart) or [Sunburst](/arc/sunburst-chart).
- **Two cyclic dimensions** (such as hour of day by weekday): use [Activity heatmap](/arc/activity-heatmap).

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

<WindRoseChart Label="Harbour station, hourly wind in 2025"
               SectorCount="16"
               RadialAxis="WindRoseRadialAxis.Percent"
               Rows="@_windRows"
               Calm="@_calmCount"
               IsSelectionEnabled="true"
               ShowLegend="true"
               OnSelectionChanged="@HandleSectorSelected" />
```

### Imperative C# usage

```csharp
// Bin raw (directionDegrees, speedMps) observations into 16 compass sectors:
var binned = WindRoseBinning.Bin(observations, sectorCount: 16);

var chart = new WindRoseChart
{
    Label = "Harbour station, hourly wind in 2025",
    SectorCount = 16,
    RadialAxis = WindRoseRadialAxis.Percent,
    Rows = binned.Rows,
    Calm = binned.Calm,
    Unit = "m/s",
    IsSelectionEnabled = true,
    OnSelectionChanged = e => UpdateSectorPanel(e.NewItem),
};
```

## Examples

### Sector resolution (8 / 16 / 32 points)

Re-bin the same 8,760 hourly observations into 8, 16, or 32 compass sectors (`SectorCount`). Each new petal springs smoothly from the prior sector covering its direction while exterior compass labels thin automatically to avoid collisions.

<Demo name="Sector resolution (8 / 16 / 32 points)" />

### Percent vs Count radial axis

Toggle `RadialAxis` between `WindRoseRadialAxis.Percent` (percentage of all observations including `Calm`) and `WindRoseRadialAxis.Count` (raw hours) so ring steps and petals rescale smoothly.

<Demo name="Percent vs Count radial axis" />

### Custom speed bins, knots & fixed rings

Supply custom `Bins` (`WindRoseBin`) with explicit `Color` values, textual `WindRoseRow` compass directions (`"N"`..`"NW"`), `Unit = "kn"`, and fixed `RadialMaximum = 30` / `RadialStep = 10`.

<Demo name="Custom speed bins, knots & fixed rings" />

### Sector selection & directional readout

Set `IsSelectionEnabled = true` so clicking, tapping, or pressing `Enter` outlines the selected petal in 2 px foreground ink (`SelectedIndex` / `OnSelectionChanged`) and reports angular bounds, share, hours, and modal speed band.

<Demo name="Sector selection & directional readout" />

### Live month-by-month playback

Cycle `Rows` and `Calm` across January–December to watch winter northerly gusts and summer south-westerly sea breezes morph across all petals on a single damped spring.

<Demo name="Live month-by-month playback" />

### Compact & empty states

Below `360 px` wide, `WindRoseChart` tightens its label gap to `CompactLabelGap` (`6 px`) and thins exterior direction labels cleanly; when `Rows`, `Records`, and `Calm` are empty, it centers `EmptyLabel` and hides the legend.

<Demo name="Compact & empty states" />

## Anatomy and states

### Anatomy

1. **Directional petals**: `SectorCount` (4–72) sectors arranged clockwise (`SweepDirection.Clockwise` from `StartAngle = 0°` north) or counter-clockwise, stacked radially from center outward by speed bin.
2. **Concentric frequency rings**: Auto-scaled nice steps (`1, 2, 2.5, or 5 × 10ⁿ` up to 5 rings) or fixed `RadialMaximum` / `RadialStep`, labeled with surface pills along the sector boundary.
3. **Calm disc (`HoleRatio`, `Calm`)**: Displays the calm share or count at the center (included in the 100% denominator when `RadialAxis` is `Percent`).
4. **Compass or degree labels**: Automatic localized compass abbreviations for `4`, `8`, `16`, and `32` sectors, degree labels for other counts, or custom `DirectionLabels`, with automatic collision thinning.
5. **Interactive speed-bin legend (`ShowLegend` / `IsLegendVisible`)**: Sequential OKLab lightness ramp (or custom `WindRoseBin.Color`), supporting hover bin highlighting and speed-bin filtering.
6. **Non-occluding 8-candidate tooltip**: Displays sector bearing, total share/count, and speed-bin breakdown without obscuring the active petal.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

### Best practices

- Prefer `8` or `16` sectors with `4` to `7` ascending speed bins so petals and legends remain readable at a glance.
- Keep calm readings in `Calm` rather than folding them into North, and use `WindRoseBinning.Bin` directly on raw observations when changing `SectorCount` so half-way bearings (like `NNE`) assign accurately.
- Fix `RadialMaximum` and `RadialStep` when comparing multiple wind roses side by side across seasons or stations.

## Motion

- **Spring bloom & sector-reshape morphing**: Petals bloom outward from the calm disc when `AnimateOnMount` is `true` and morph smoothly whenever `Rows`, `RadialAxis`, or `SectorCount` changes—even matching old sectors to new sectors across resolution changes.
- **Spotlight & gliding tooltip**: Hovering or stepping with arrow keys fades non-active petals and glides the tooltip smoothly on `UIClock`-driven `DrawingSurface` paints with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays bloom, morphs, and glides; **Reduced** jumps geometry with a short reveal fade; **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: The rose surface exposes `role="group"` with `aria-label` combining `Label` and active sector/bin readings (`Reading`), plus a complete `Summary` listing calm share and every sector total.
- **Non-color cues**: Speed bins carry explicit range labels in the legend, tooltip, and readings alongside lightness-ordered colors, and legend toggles expose `aria-pressed`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Focuses the rose (reading the selected or first sector), then moves through speed-bin legend items. |
| `ArrowRight` / `ArrowDown` | Reads the next directional sector clockwise on screen. |
| `ArrowLeft` / `ArrowUp` | Reads the next directional sector counter-clockwise on screen. |
| `Home` / `End` | Jumps to the first or last directional sector. |
| `Enter` or `Space` | Invokes `OnItemInvoked` (and toggles `SelectedIndex` when `IsSelectionEnabled` is `true`), or toggles a focused legend bin. |
| `Escape` | Clears the active sector reading; if none is active, clears `SelectedIndex`. |

## API reference

Public properties and callbacks on `WindRoseChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveIndex` | `int` | `-1` | Controlled index of the active reading sector, or `-1`. |
| `AnimateOnMount` | `bool` | `true` | Blooms petals smoothly outward from the calm disc on mount when motion is enabled. |
| `Calm` | `double` | `0` | Calm observation count or percentage shown in the central Calm disc and included in the 100% denominator. |
| `CompactLabelGap` | `double` | `6` | Radial gap in pixels between the outer ring and direction labels below `360 px` width. |
| `Description` | `string?` | `null` | Optional subtitle rendered below `Title`. |
| `EmptyLabel` | `string` | `"No data"` | Centered message shown when no positive observations or calm readings exist. |
| `Frameless` | `bool` | `false` | Omits the outer card border, background, and shadow for seamless embedding. |
| `HoleRatio` | `double` | `0.18` | Central calm disc radius as a fraction of the outer rose radius. |
| `IsLegendVisible` | `bool?` | `null` | Official Arc alias for `ShowLegend`. |
| `IsSelectionEnabled` | `bool` | `false` | Enables click/tap/`Enter` sector selection with a 2 px foreground envelope outline. |
| `Label` | `string?` | `null` | Accessible name for the chart (falls back to `Title` or `"Wind rose"`). |
| `LabelGap` | `double` | `10` | Radial gap in pixels between the outer ring and exterior direction labels. |
| `LegendGap` | `double` | `14` | Vertical gap in pixels between the wind rose and the legend. |
| `RadialAxis` | `WindRoseRadialAxis` | `Percent` | `Percent` of all observations (calm included) or raw `Count`. |
| `RadialMaximum` | `double` | `NaN` | Fixed outer ring value (`NaN` auto-picks a nice multiple of `RadialStep`). |
| `RadialStep` | `double` | `NaN` | Fixed step between rings (`NaN` auto-picks `1, 2, 2.5, or 5 × 10ⁿ` for at most 5 rings). |
| `SectorCount` | `int` | `16` | Number of directional sectors (`4..72`); `4`, `8`, `16`, and `32` receive compass abbreviations. |
| `SectorFill` | `double` | `0.84` | Angular fill fraction (`0..1`) of each sector petal within its slot. |
| `SegmentCorner` | `double` | `2` | Corner fillet radius in pixels for stacked speed-bin petal bands. |
| `SegmentGap` | `double` | `2` | Radial gap in pixels between stacked speed-bin bands inside a petal. |
| `SelectedIndex` | `int` | `-1` | Controlled index of the selected sector (`-1` when none). |
| `ShowLegend` | `bool` | `true` | Shows the interactive speed-bin legend below the rose (overridden by `IsLegendVisible`). |
| `Size` | `float` | `320` | Maximum rose diameter in logical pixels; shrinks automatically so direction labels never clip. |
| `StartAngle` | `double` | `0` | Screen angle in degrees clockwise from 12 o'clock where sector 0 (north) is centered. |
| `SweepDirection` | `WindRoseSweepDirection` | `Clockwise` | Direction sectors sweep around the rose (`Clockwise` or `CounterClockwise`). |
| `Title` | `string?` | `null` | Optional visible title rendered above the chart. |
| `TooltipGap` | `double` | `12` | Clearance in pixels between the hovered petal and its floating tooltip. |
| `Unit` | `string` | `"m/s"` | Speed unit appended to auto-generated bin labels. |
| `Bins` | `IReadOnlyList<WindRoseBin>?` | `Default (0.5..10)` | Speed bins inner-to-outer with `Minimum`, optional `Label`, and optional `Color`. |
| `DirectionLabels` | `IReadOnlyList<string>?` | `null` | Optional custom direction labels per sector starting from sector 0. |
| `Records` | `IReadOnlyList<WindRoseRecord>?` | `null` | Optional long-form directional records `(Direction, Bin, Value)` combined with `Rows`. |
| `Rows` | `IReadOnlyList<WindRoseRow>` | `[]` | Wide-form directional rows: one row per direction with amounts per speed bin. |
| `OnActiveIndexChanged` | `Action<int, int, WindRoseSector>?` | `null` | Raised whenever hover or keyboard navigation changes `(sectorIndex, binIndex, sector)`. |
| `OnItemInvoked` | `Action<WindRoseItemInvokedEventArgs>?` | `null` | Raised whenever the user activates a sector via click, tap, `Enter`, or `Space`. |
| `OnSectorSelected` | `Action<WindRoseSector>?` | `null` | Legacy callback raised when a sector is selected or cleared. |
| `OnSelectionChanged` | `Action<WindRoseSelectionChangedEventArgs>?` | `null` | Raised whenever `CurrentSelectedIndex` changes. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Formats values displayed in rings, calm center, tooltips, and accessible readings. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `AnimatedMaximum` | `double` | `0` | Read-only currently interpolated outer ring maximum value. |
| `BinDimValue` | `double` | `0` | Read-only normalized dimming progress (`0..1`) when highlighting a speed bin. |
| `BinLabels` | `IReadOnlyList<string>` | `[]` | Read-only formatted labels of the resolved speed bins in inner-to-outer order. |
| `BuildCount` | `int` | `0` | Read-only count of `Build()` invocations for diagnostics. |
| `CalmRadius` | `double` | `0` | Read-only computed radius of the central Calm disc in logical pixels. |
| `CurrentActiveBin` | `int` | `-1` | Read-only index of the currently hovered speed bin (`-1` when none or via keyboard). |
| `CurrentActiveIndex` | `int` | `-1` | Read-only index of the currently active reading sector (`-1` when none). |
| `CurrentSelectedIndex` | `int` | `-1` | Read-only index of the currently selected sector (`-1` when none). |
| `DimValue` | `double` | `0` | Read-only normalized dimming progress (`0..1`) for non-active sectors. |
| `HighlightedBin` | `int` | `-1` | Read-only speed-bin index currently spotlighted via legend hover/focus. |
| `IsCompact` | `bool` | `false` | Read-only flag indicating whether compact width mode (`<360 px`) is active. |
| `IsEmpty` | `bool` | `true` | Read-only flag indicating whether total observations and calm amount are zero. |
| `IsMorphing` | `bool` | `false` | Read-only flag indicating whether petal or ring springs are animating. |
| `IsMotionRunning` | `bool` | `false` | Read-only flag indicating whether the `UIClock` animation loop is active. |
| `IsTooltipOpen` | `bool` | `false` | Read-only flag indicating whether the floating breakdown tooltip is open. |
| `LabelStep` | `int` | `1` | Read-only directional label stride (`1`, `2`, `4`, or `8`) after collision thinning. |
| `Labels` | `IReadOnlyList<string>` | `[]` | Read-only resolved directional labels around the rose. |
| `Model` | `WindRoseModel` | `—` | Read-only computed bin and sector aggregation model. |
| `Reading` | `string?` | `null` | Read-only accessible reading for the active sector, or `null`. |
| `RebuildCount` | `int` | `0` | Read-only count of rose geometry/model rebuilds. |
| `RevealFadeValue` | `double` | `1` | Read-only normalized reveal fade progress (`0..1`). |
| `RingValues` | `IReadOnlyList<double>` | `[]` | Read-only array of concentric ring scale values. |
| `RoseCenter` | `Point` | `default` | Read-only center coordinate of the wind rose in logical pixels. |
| `RoseRadius` | `double` | `0` | Read-only outer radius of the wind rose in logical pixels. |
| `Sectors` | `IReadOnlyList<WindRoseSector>` | `[]` | Read-only resolved sector descriptors with totals, shares, and angular bounds. |
| `Summary` | `string` | `""` | Read-only accessible summary containing calm share and every sector total. |
| `TooltipLines` | `IReadOnlyList<string>` | `[]` | Read-only formatted text lines displayed in the floating tooltip. |
| `TooltipPresence` | `double` | `0` | Read-only normalized tooltip fade/presence progress (`0..1`). |
| `TooltipRect` | `Rect` | `default` | Read-only bounding rectangle of the floating tooltip. |

## Supporting types

### `WindRoseBin` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Minimum` | `double` | `0` | Inclusive lower speed threshold of this bin (the next bin's `Minimum` is its upper bound). |
| `Label` | `string?` | `null` | Custom display label shown in the legend and tooltip (auto-generated with `Unit` when `null`). |
| `Color` | `Color?` | `null` | Optional explicit color overriding the sequential OKLab speed ramp. |

### `WindRoseItemInvokedEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Index` | `int` | `0` | Zero-based index of the invoked directional sector. |
| `Item` | `WindRoseSector` | `—` | Resolved `WindRoseSector` descriptor for the invoked direction. |
| `Bin` | `int` | `-1` | Zero-based speed-bin index under the pointer (`-1` when invoked via keyboard). |

### `WindRoseModel` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `SectorCount` | `int` | `0` | Number of directional sectors in the model. |
| `BinCount` | `int` | `0` | Number of speed bins in the model. |
| `Raw` | `double[]` | `[]` | Flattened `[sector * BinCount + bin]` raw counts or amounts. |
| `Display` | `double[]` | `[]` | Flattened values converted to percent or count according to `RadialAxis`. |
| `Top` | `double[]` | `[]` | Cumulative stacked outer radii values per `[sector, bin]`. |
| `SectorTotals` | `double[]` | `[]` | Raw total observation count/amount per sector. |
| `SectorStacks` | `double[]` | `[]` | Visible stacked petal height per sector after legend bin filtering. |
| `BinTotals` | `double[]` | `[]` | Total amount per speed bin across visible bins. |
| `UnfilteredBinTotals` | `double[]` | `[]` | Total amount per speed bin before legend filtering. |
| `Calm` | `double` | `0` | Raw calm value. |
| `CalmDisplay` | `double` | `0` | Calm value expressed in active `RadialAxis` units (percent or count). |
| `Total` | `double` | `0` | Grand total across all sectors plus `Calm`. |
| `MaxStack` | `double` | `0` | Largest visible petal stack height across all sectors. |
| `Maximum` | `double` | `0` | Resolved outer ring scale maximum. |
| `Step` | `double` | `0` | Resolved interval between concentric frequency rings. |
| `IsPercent` | `bool` | `true` | `true` when `RadialAxis` is `Percent`. |
| `IsEmpty` | `bool` | `true` | `true` when total observations and calm amount are zero. |

### `WindRoseRadialAxis` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Percent` | `0` | Percentage of all observations including `Calm` (default). |
| `Count` | `1` | Raw observation counts or amounts as supplied. |

### `WindRoseRecord` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Direction` | `object?` | `null` | Numeric compass degrees or textual direction name (e.g. `"SW"`). |
| `Bin` | `int` | `0` | Zero-based speed-bin index into `Bins`. |
| `Value` | `double` | `0` | Observation count or amount contributed to that direction and bin. |

### `WindRoseRow` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Direction` | `double` | `0` | Compass bearing in degrees clockwise from north (`0..360`). |
| `Values` | `IReadOnlyList<double>` | `[]` | Amounts per speed bin ordered inner to outer (also constructible via `params double[]`). |
| `DirectionText` | `string?` | `null` | Optional textual direction (`"NNE"`, `"SW"`, custom label, or `"225°"`); takes precedence over `Direction`. |

### `WindRoseSector` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Index` | `int` | `0` | Zero-based sector index clockwise from sector 0. |
| `Label` | `string` | `—` | Localized compass abbreviation or degree label for this sector. |
| `Direction` | `double` | `0` | Center bearing of this sector in degrees. |
| `From` | `double` | `0` | Lower angular boundary of this sector in degrees. |
| `To` | `double` | `0` | Upper angular boundary of this sector in degrees. |
| `Values` | `IReadOnlyList<double>` | `[]` | Display values per speed bin within this sector. |
| `Total` | `double` | `0` | Total frequency or count in this sector. |
| `Share` | `double` | `0` | Fraction of total observations (`0..1`) falling in this sector. |

### `WindRoseSelectionChangedEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldIndex` | `int` | `-1` | Previously selected sector index (`-1` if none). |
| `NewIndex` | `int` | `-1` | Newly selected sector index (`-1` if cleared). |
| `OldItem` | `WindRoseSector?` | `null` | Previously selected `WindRoseSector`, or `null`. |
| `NewItem` | `WindRoseSector?` | `null` | Newly selected `WindRoseSector`, or `null`. |

### `WindRoseSweepDirection` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Clockwise` | `0` | Sectors sweep clockwise around the compass rose (default). |
| `CounterClockwise` | `1` | Sectors sweep counter-clockwise around the center. |

## Related

- [Radar chart](/arc/radar-chart): Multi-series polygonal web for single-value comparisons per axis.
- [Bar chart](/arc/bar-chart): Linear comparison when categories lack a circular bearing order.
- [Sunburst](/arc/sunburst-chart): Nested hierarchical proportions arranged in concentric rings.
- [Realtime stream](/arc/realtime-stream): Live rolling telemetry over continuous time.
- [Activity heatmap](/arc/activity-heatmap): Two-dimensional cyclic distribution grid (such as hour of day by weekday).

## Source

- `src/AwA.Arc.AdvancedCharts/WindRoseChart.cs`
- NuGet package: `AwAUI.Arc.AdvancedCharts`
