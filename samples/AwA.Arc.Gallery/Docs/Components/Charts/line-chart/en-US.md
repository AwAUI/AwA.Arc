---
title: "Line chart"
summary: "Multi-series polyline and area chart with monotone cubic, linear, or step curves, interactive legend toggles, and spring range morphing."
---

<Demo name="Signups over time" />

## When to use

`LineChart` plots one to four continuous series over ordered categories or timestamps and lets readers scrub any point for exact multi-series values. By keeping each `LineSeries.Key` stable across range changes (such as 7, 30, and 90 days), lines resample onto a shared 241-point grid and morph smoothly from their current shape while the Y value axis springs to fit the new domain.

- **Signups or revenue over a selectable time window**: pair `"This period"` with a dashed `"Previous"` comparison series (`IsDashed = true`) so current performance and prior baseline read together.
- **Latency or error rates over time**: use `ChartCurve.Linear` with `Unit="ms"` to keep sharp spikes at their true height without smooth-curve rounding.
- **SLA targets and configuration step changes**: use `ChartCurve.Step` alongside fixed `YMinimum` / `YMaximum` bounds so discrete thresholds hold level until the next change.
- **Multi-series channel comparisons**: hover any legend pill to spotlight its trajectory while dimming peers, or click pills to collapse a series smoothly to the baseline and rescale the Y axis.

## When not to use

- **Compact trend beside a single KPI number**: use [Sparkline](/arc/sparkline) for axisless inline trends inside metric tiles or table cells.
- **Discrete categories or non-sequential periods**: use [Bar chart](/arc/bar-chart) when bars stand independently without implying continuity between points.
- **Live rolling telemetry streams**: use [Realtime stream](/arc/realtime-stream) for high-frequency appending buffers.
- **Long histories needing overview window zoom and pan**: use [Brush chart](/arc/brush-chart) when hundreds or thousands of points require an overview brush strip.
- **Stacked layers summing to a changing total**: use [Streamgraph](/arc/streamgraph) when composition flow matters more than individual baselines.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and chart controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcChartsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<LineChart Label="Signups"
           Unit="users"
           CategoryLabel="Date"
           Curve="ChartCurve.Smooth"
           Labels="@_labels"
           Series="@_series"
           HiddenSeries="@_hidden.Value"
           OnHiddenSeriesChanged="@(keys => _hidden.Value = keys)" />

@code {
    readonly (string[] Labels, LineSeries[] Series) _data = LineChartDemo.BuildSignupsData(30);
    string[] _labels => _data.Labels;
    LineSeries[] _series => _data.Series;
    readonly State<IReadOnlyList<string>> _hidden = new(Array.Empty<string>());
}
```

### Programmatic C# usage

```csharp
var chart = new LineChart
{
    Label = "API Uptime",
    Curve = ChartCurve.Step,
    YMinimum = 98.5,
    YMaximum = 100.0,
    ShowDots = true,
    Labels = ["v1.0", "v1.2", "v1.4", "v2.0", "v2.4", "v3.0"],
    Series =
    [
        new LineSeries("Uptime %", [99.1, 99.1, 99.4, 99.6, 99.85, 99.95]) { Key = "uptime" },
        new LineSeries("SLA Target", [99.5, 99.5, 99.5, 99.5, 99.5, 99.5]) { Key = "sla", IsDashed = true, HasArea = false },
    ],
    TickFormatter = v => $"{v:0.0}%",
};
```

## Examples

### Multi-series comparison & legend spotlight

Hover or focus any legend pill to spotlight its trajectory while dimming peers with zero DOM rebuilds. Click any pill to flatten that series smoothly into the baseline while the value axis rescales.

<Demo name="Multi-series comparison & legend spotlight" />

### Curve modes & fixed domain

Switch between Fritsch–Carlson monotone `Smooth` curves (never overshoots local extrema), crisp `Linear` polylines, and horizontal-then-vertical `Step` trajectories with explicit `YMinimum` / `YMaximum` bounds and resting `ShowDots` vertices.

<Demo name="Curve modes & fixed domain" />

## Anatomy and states

`LineChart` renders onto a retained `DrawingSurface` with zero per-frame DOM rebuilds:

1. **Legend** (`ShowLegend`): interactive toggle pills above the plot with hover spotlighting (`HighlightedSeriesKey`) and click hide/show (`HiddenSeries` / `OnHiddenSeriesChanged`).
2. **Plot & curves** (`Height` / `PlotHeight` 220 px, `Curve`): draws `Smooth`, `Linear`, or `Step` paths (`2 px` solid strokes, `1.75 px` `4 5` dashed strokes for `IsDashed`) plus optional vertical gradient area fills (`ShowArea` / `HasArea`).
3. **Value axis & gridlines** (`ShowYAxis`, `ShowGrid`, `YMinimum`, `YMaximum`): nice-number ticks in a 48 px right-hand gutter (`TickFormatter`, defaulting to compact `1.2K` / `3.4M`).
4. **Category axis** (`ShowXAxis`): right-anchored non-overlapping category labels in a 26 px row beneath the plot.
5. **Crosshair, dots & tooltip** (`ShowDots`, `ShowTooltip`): vertical crosshair with glowing focus-ring dots on each visible line and a spring-gliding floating readout card.
6. **Loading & empty states** (`IsLoading`, `EmptyLabel`): dims and breathes existing lines while new data loads (or shows a breathing skeleton when empty), and displays `EmptyLabel` when no points exist.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **First view**: when `AnimateReveal = true`, lines draw in from left to right over 840 ms while vertical gradient areas reveal alongside the strokes.
- **Range updates**: series resample onto a shared 241-point grid and morph smoothly from their current shape as nice ticks and gridlines spring to fit the new domain.
- **Crosshair & loading**: the crosshair and floating tooltip glide on springs between indices; `IsLoading = true` runs a gentle breathing pulse that pauses when off-screen.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays pen-stroke reveals, morphs, and springs; **Reduced** skips draw-in/morph spatial motion and halts loading pulses; **Off** snaps immediately. All timing runs on `UIClock`.

## Accessibility and keyboard

- The plot host exposes `aria-label` instructions for arrow-key scrubbing (`ActiveIndex` starts at the latest point when focused via keyboard) and updates `Announcement` on every move.
- Legend toggle pills expose `aria-pressed` to communicate series visibility and mark decorative color swatches `aria-hidden="true"`, so series are identified by name and stroke style rather than color alone.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between legend pills and the plot surface (landing on the latest point). |
| `ArrowLeft` / `ArrowDown` | Steps backward to the previous data point. |
| `ArrowRight` / `ArrowUp` | Steps forward to the next data point. |
| `PageUp` / `PageDown` | Jumps backward or forward by roughly one-sixth of the visible points. |
| `Home` / `End` | Jumps to the first or last data point. |
| `Enter` / `Space` | On a legend pill: toggles visibility of that series. |
| `Escape` | Releases the active crosshair and hides the floating tooltip. |

## Responsive and performance notes

- **Responsive**: leave `Width = 0` to fill the container width automatically; right-anchored category labels thin automatically to avoid collisions across phone and desktop widths.
- **Performance**: 241-point resampling and path generation run on pre-allocated buffers inside `DrawingSurface.PaintSurface`, ensuring smooth 60 fps scrubbing and range morphing with zero DOM rebuilds.

## API reference

Public properties and callbacks on `LineChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AnimateReveal` | `bool` | `true` | Plays the 840 ms pen-stroke left-to-right reveal on mount under `Full` motion. |
| `CategoryLabel` | `string` | `"Date"` | Optional category axis noun used in announcements. |
| `Curve` | `ChartCurve` | `Smooth` | Interpolation mode: `Smooth` (monotone cubic), `Linear`, or `Step`. |
| `Description` | `string?` | `null` | Optional subtitle displayed under `Title`. |
| `EmptyLabel` | `string` | `"No data for this range"` | Message shown when the chart has no data. |
| `Height` | `float` | `220` | Plot height in logical pixels. |
| `IsLoading` | `bool` | `false` | Dims and breathes current lines (or renders a breathing skeleton when empty) while data loads. |
| `Label` | `string?` | `null` | Accessible chart name (defaults to `Title` or `"Line chart"`). |
| `PlotHeight` | `float` | `220` | Alias for `Height`. |
| `ShowArea` | `bool` | `true` | Fills a vertical gradient area wash beneath solid series (`IsDashed` series omit area by default). |
| `ShowDots` | `bool` | `false` | Draws subtle resting dots on data vertices in addition to hover dots. |
| `ShowFrame` | `bool?` | `null` | Wraps in a bordered surface panel when `Title` or `Description` is set (or explicitly `true`); `false` forces frameless. |
| `ShowGrid` | `bool` | `true` | Draws pixel-snapped horizontal gridlines aligned with nice value ticks. |
| `ShowLegend` | `bool` | `true` | Displays interactive series toggle pills above the plot. |
| `ShowTooltip` | `bool` | `true` | Shows the spring-gliding floating multi-series tooltip card on hover or focus. |
| `ShowXAxis` | `bool` | `true` | Shows right-anchored non-overlapping category labels beneath the plot. |
| `ShowYAxis` | `bool` | `true` | Shows compact numeric tick labels in the right-hand 48 px gutter. |
| `Title` | `string?` | `null` | Optional heading displayed above the legend and plot. |
| `Unit` | `string?` | `null` | Optional unit appended in tooltip rows and announcements (e.g. `"users"`, `"ms"`). |
| `Width` | `float` | `0 (auto)` | Optional fixed width in logical pixels; `0` fills container width responsively. |
| `YMaximum` | `double?` | `null` | Fixes the top of the Y value axis (default: next nice tick above data). |
| `YMinimum` | `double?` | `null` | Fixes the bottom of the Y value axis (default: zero, or data minimum when negative). |
| `HiddenSeries` | `IReadOnlyList<string>?` | `null` | Optional controlled list of hidden series keys. |
| `Labels` | `IReadOnlyList<string>?` | `null` | Category or date labels aligned with each point index. |
| `Series` | `IReadOnlyList<LineSeries>` | `[]` | Named numeric series (`Name`, `Values`, optional `Color`, `Key`, `IsDashed`, `HasArea`). |
| `FormatValue` | `Func<double, string>?` | `null` | Custom formatter for floating tooltip values and screen-reader announcements. |
| `OnActiveIndexChanged` | `Action<int?>?` | `null` | Invoked when pointer or keyboard scrubbing changes the active index (`null` on release). |
| `OnHiddenSeriesChanged` | `Action<IReadOnlyList<string>>?` | `null` | Invoked when legend toggles update the set of hidden series keys. |
| `TickFormatter` | `Func<double, string>?` | `null` | Custom formatter for value-axis tick labels (defaults to compact `1.2K` / `3.4M` notation). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveIndex` | `int?` | `—` | Read-only active point index while scrubbing, or null at rest. |
| `Announcement` | `string` | `—` | Read-only accessible status sentence listing the active label and visible series values. |
| `HighlightedSeriesKey` | `string?` | `—` | Read-only series key currently spotlighted by hovering or focusing a legend pill. |
| `IsMotionRunning` | `bool` | `—` | Read-only flag indicating whether reveal, morph, or crosshair springs are active. |

## Supporting types

### `ChartCurve` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Smooth` | `0` | Fritsch–Carlson monotone cubic curve that never overshoots data extrema (default). |
| `Linear` | `1` | Crisp straight polyline segments connecting consecutive observations. |
| `Step` | `2` | Horizontal-then-vertical step curve holding each value until the next index. |

### `LineSeries` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display name shown in the legend and floating tooltip. |
| `Values` | `IReadOnlyList<double>` | `—` | Numeric observations aligned with `Labels`. |
| `Color` | `Color?` | `—` | Optional explicit stroke/fill color overriding the theme palette. |
| `Key` | `string?` | `—` | Stable series identity across range updates (defaults to `Name`). |
| `IsDashed` | `bool` | `—` | Draws the series with a `4 5` dashed `1.75 px` comparison stroke and omits area fill by default. |
| `HasArea` | `bool?` | `—` | Overrides whether a vertical gradient area wash renders under this series (`null` follows `ShowArea`). |

## Related

- [Sparkline](/arc/sparkline): Compact inline trend curve without axes or legend.
- [Brush chart](/arc/brush-chart): Focus + overview time-series chart with draggable zoom window and annotations.
- [Realtime stream](/arc/realtime-stream): Live appending time-series monitor for streaming telemetry.
- [Bar chart](/arc/bar-chart): Discrete period and category comparisons on a shared baseline.
- [Streamgraph](/arc/streamgraph): Flowing stacked composition layers across a shared timeline.

## Source

- `src/AwA.Arc.Charts/Charts/LineChart.cs`
- NuGet package: `AwAUI.Arc`
