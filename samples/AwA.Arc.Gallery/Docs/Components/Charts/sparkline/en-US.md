---
title: "Sparkline"
summary: "Compact inline vector trendline with monotone cubic/linear/step curves, gradient area wash, reference line, and interactive scrubbing."
---

<Demo name="Interactive KPI sparklines" />

## When to use

`Sparkline` pairs a compact axisless trend curve with an optional KPI header (`Label`, `Value`, and `Change`). It answers `"where is this metric heading?"` inside the footprint of a single metric block or table cell, letting readers inspect recent trajectory, extrema, or an SLA target without opening a full chart.

- **Revenue, churn, and queue cards on an executive overview**: combine `$48.2K` and `+4.1%` with `Tone = ChartTone.Success` (or `Danger` for churn / `Warning` for queue depth) so direction and semantic status read together.
- **SLA latency sparklines with reference targets**: plot `ReferenceValue` + `ReferenceLabel` (`"SLA 180 ms"`), `ShowMinMax = true`, and `ShowTooltip = true` without a caption header.
- **Dense monitoring tables and watchlists**: set `IsInteractive = false` and `ShowArea = false` in multi-row service tables to eliminate extra tab stops and pointer overhead while keeping cached `VectorPath` curves.
- **Interactive scrubbing inside detail tiles**: hover or use arrow keys to scrub `Values` and watch `Value` and `Change` roll smoothly to the active observation and its `PointLabels` date.

## When not to use

- **Discrete periods compared side-by-side**: use [Bar chart](/arc/bar-chart) when each bar requires its own value axis baseline.
- **A single current value with change and no time series**: use [Metric card](/arc/metric-card) or [Animated counter](/arc/animated-counter).
- **Multi-series trends requiring axes and a legend**: use [Line chart](/arc/line-chart).
- **Long dense histories requiring zoom and pan**: use [Brush chart](/arc/brush-chart).
- **A reading measured against a fixed capacity range**: use [Gauge](/arc/gauge).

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

<Sparkline Label="Revenue"
           Value="$48.2K"
           Change="+4.1%"
           Tone="ChartTone.Success"
           Curve="ChartCurve.Smooth"
           Values="@_values"
           PointLabels="@_labels"
           FormatValue="@(v => $"${v:0.0}K")"
           Width="0"
           Height="52"
           AnimateOnMount="true" />

@code {
    readonly (string[] Labels, double[] Values) _series = SparklineDemo.BuildSeries(14, 42.0, 9.5, seed: 101, drift: 0.45);
    string[] _labels => _series.Labels;
    double[] _values => _series.Values;
}
```

### Programmatic C# usage

```csharp
var sparkline = new Sparkline
{
    Values = latencyMs,
    PointLabels = hours,
    Tone = ChartTone.Warning,
    ReferenceValue = 180.0,
    ReferenceLabel = "SLA 180 ms",
    ShowMinMax = true,
    ShowTooltip = true,
    FormatValue = v => $"{v:0} ms",
    Width = 0f,
    Height = 56f,
};
```

## Examples

### Reference target, extrema & tooltip pill

Combine a dashed `ReferenceValue` line with `ShowMinMax` highlights and an inline floating `ShowTooltip` pill for SLA or latency sparklines without a caption header.

<Demo name="Reference target, extrema & tooltip pill" />

### Dense table sparklines

Set `IsInteractive = false` in dense tables and watchlists to drop tab stops and pointer overhead while keeping cached `VectorPath` curves and zero idle timers.

<Demo name="Dense table sparklines" />

## Anatomy and states

`Sparkline` renders onto a retained `DrawingSurface` with cached `VectorPath` curves and zero per-frame DOM rebuilds:

1. **Header row** (`Label`, `Value`, `Change`): displays the metric label on the left, resting `Value` in bold foreground, and `Change` in the semantic tone color (`Tone`). While scrubbing, `Value` and `Change` roll smoothly to the active sample's formatted value and `PointLabels` entry.
2. **Plot curve & area** (`Curve`, `StrokeWidth` 2.5 px, `ShowArea`): draws Fritsch–Carlson `Smooth`, `Linear`, or `Step` paths with an optional 9% vertical gradient wash and 1 px hairline baseline (`ShowBaseline`).
3. **Reference & extrema** (`ReferenceValue`, `ReferenceLabel`, `ShowMinMax`): draws an optional dashed horizontal target line and highlights minimum/maximum vertices along the curve.
4. **End dot & scrub cursor** (`ShowEndDot`, `ShowTooltip`): renders a glowing dot on the latest observation at rest that expands into the scrub handle while dimming the future trail ahead of the cursor.

### Tones and normalization

Choose `ChartTone` (`Accent`, `Success`, `Warning`, `Danger`) or override `StrokeColor` / `Color` directly. When comparing multiple sparklines on a shared metric scale, fix `YMinimum` and `YMaximum` so identical heights represent identical magnitudes.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **First view**: when `AnimateOnMount = true`, the curve draws in from left to right over 840 ms and the end dot fades in upon landing.
- **Data updates**: `Values` changes resample onto a shared 161-point grid so the curve morphs smoothly on a spring without redrawing from zero.
- **Scrubbing**: the cursor springs between observations, the trailing future segment dims, and the end dot expands cleanly.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays pen-stroke reveals, 161-point morphs, and springs; **Reduced** swaps curves and cursor positions without spring travel; **Off** snaps immediately. Idle timers stop automatically as soon as motion settles.

## Accessibility and keyboard

- Interactive sparklines expose `aria-label` (combining `Label`, resting `Value`, and `Change`) and live `aria-valuetext` readouts (`Announcement`) as the cursor moves.
- Non-interactive sparklines (`IsInteractive = false`) remove the tab stop and pointer listeners while preserving the accessible `aria-label` summary.
- Keep explicit `+`/`−` signs inside `Change` so trend direction never relies on `Tone` color alone.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus onto or off the sparkline plot (only when `IsInteractive = true`). |
| `ArrowLeft` / `ArrowDown` | Steps backward to the previous observation. |
| `ArrowRight` / `ArrowUp` | Steps forward to the next observation. |
| `PageUp` / `PageDown` | Jumps backward or forward by roughly one-sixth of `Values`. |
| `Home` / `End` | Jumps to the first or last observation. |
| `Escape` | Clears scrubbing and restores resting `Value` and `Change`. |

## Responsive and performance notes

- **Responsive**: set `Width = 0` inside responsive cards and grids so the plot fills available horizontal width cleanly while preserving `Height` (36 px default, 52 px typical in KPI cards).
- **Performance**: `VectorPath` geometry is cached and zero idle `UIClock` timers run at rest, making hundreds of `IsInteractive = false` sparklines fast inside dense tables.

## API reference

Public properties and callbacks on `Sparkline`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AnimateOnMount` | `bool` | `false` | Plays the 840 ms pen-stroke left-to-right draw-on reveal on mount under `Full` motion. |
| `Change` | `string?` | `null` | Optional aside at rest (e.g. `"+4.1%"`) in the tone color; rolls to the point label while scrubbing. |
| `Color` | `Color?` | `null` | Alias for `StrokeColor`. |
| `Curve` | `ChartCurve` | `Smooth` | Interpolation mode: `Smooth` (monotone cubic), `Linear`, or `Step`. |
| `Height` | `float` | `36` | Plot height in logical pixels. |
| `IsInteractive` | `bool` | `true` | Enables pointer and keyboard scrubbing; disable in dense tables to drop tab stops and pointer handling. |
| `Label` | `string?` | `null` | Optional caption label (e.g. `"Revenue"`) shown above the plot on the left. |
| `ReferenceColor` | `Color?` | `null` | Optional color override for the dashed reference line. |
| `ReferenceLabel` | `string?` | `null` | Optional compact label shown beside `ReferenceValue`. |
| `ReferenceValue` | `double?` | `null` | Optional horizontal dashed reference/target value plotted across the sparkline. |
| `ShowArea` | `bool` | `true` | Draws a translucent vertical gradient area wash beneath the curve. |
| `ShowBaseline` | `bool` | `true` | Draws the 1 px hairline baseline along the bottom of the plot. |
| `ShowEndDot` | `bool` | `true` | Draws a glowing end dot at the latest point (expands into the scrub handle while scrubbing). |
| `ShowMinMax` | `bool` | `false` | Highlights minimum and maximum extrema points along the curve. |
| `ShowTooltip` | `bool` | `false` | Shows a compact floating value pill above the scrub handle while scrubbing. |
| `StrokeColor` | `Color?` | `null` | Optional explicit stroke/accent override color; takes precedence over `Tone`. |
| `StrokeWidth` | `float` | `2.5` | Line stroke width in logical pixels. |
| `Tone` | `ChartTone` | `Accent` | Semantic tone (`Accent`, `Success`, `Warning`, `Danger`) for stroke, area wash, dot, and resting change. |
| `Value` | `string?` | `null` | Optional headline at rest (e.g. `"$48.2K"`); rolls to the scrubbed point value while scrubbing. |
| `Width` | `float` | `140` | Fixed width in logical pixels; set to `0` for responsive container width. |
| `YMaximum` | `double?` | `null` | Optional fixed maximum bound for vertical normalization. |
| `YMinimum` | `double?` | `null` | Optional fixed minimum bound for vertical normalization. |
| `PointLabels` | `IReadOnlyList<string>?` | `null` | Optional per-point labels (e.g. dates) shown in the aside or tooltip while scrubbing. |
| `Values` | `IReadOnlyList<double>` | `[]` | Ordered numeric points plotted along the horizontal axis. |
| `FormatValue` | `Func<double, string>?` | `null` | Custom numeric formatter for scrubbed values (defaults to `#,##0.###`). |
| `OnActiveIndexChanged` | `Action<int?>?` | `null` | Invoked when the active scrubbed point index changes (`null` when released). |
| `OnScrubChanged` | `Action<int?, double?>?` | `null` | Invoked with the active point index and numeric value during scrubbing (both `null` when released). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveIndex` | `int?` | `—` | Read-only index of the currently scrubbed observation, or null at rest. |
| `ActiveValue` | `double?` | `—` | Read-only numeric value of the currently scrubbed observation, or null at rest. |
| `Announcement` | `string` | `—` | Read-only accessible reading combining label, value, and point label. |
| `IsMotionRunning` | `bool` | `—` | Read-only flag indicating whether reveal, morph, or scrub springs are running. |

## Supporting types

### `ChartCurve` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Smooth` | `0` | Fritsch–Carlson monotone cubic curve that never overshoots local extrema (default). |
| `Linear` | `1` | Crisp straight polyline segments connecting consecutive observations. |
| `Step` | `2` | Horizontal-then-vertical step curve holding each value until the next index. |

### `ChartTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Accent` | `0` | Theme accent color for neutral trends without directional judgment (default). |
| `Success` | `1` | Positive or healthy semantic tone (e.g. rising revenue or uptime). |
| `Warning` | `2` | Cautionary semantic tone (e.g. rising queue depth or elevated latency). |
| `Danger` | `3` | Alert or negative semantic tone (e.g. rising error rate or churn). |

## Related

- [Line chart](/arc/line-chart): Multi-series chart with axes, legend toggles, and range morphing.
- [Metric card](/arc/metric-card): Structured KPI card combining headline value, delta, and trendline.
- [Bar chart](/arc/bar-chart): Discrete category or period comparison on a shared baseline.
- [Brush chart](/arc/brush-chart): Dense long-horizon time series with draggable overview zoom window.
- [Gauge](/arc/gauge): Radial dial for a single reading against threshold bands.

## Source

- `src/AwA.Arc.Charts/Charts/Sparkline.cs`
- NuGet package: `AwAUI.Arc`
