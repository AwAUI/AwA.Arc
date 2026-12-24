---
title: "Bar chart"
summary: "Self-drawn rounded-top bar chart supporting single-series headlines, grouped/stacked multi-series, horizontal bars, and spring range morphing."
---

<Demo name="Active minutes & range zoom" />

## When to use

`BarChart` compares discrete quantities across days, weeks, categories, or tiers on a shared baseline. In single-series headline mode (`ShowHeadline` with `Period`), the resting header displays the average across the range alongside a dashed reference line, then swaps smoothly to the scrubbed bar's exact value on hover or keyboard navigation. In multi-series mode (`Series`), it arranges bars side-by-side (`Grouped`) or cumulatively (`Stacked`) with interactive legend pills.

- **Daily active minutes or activity in product analytics**: compare daily engagement over 7, 14, or 30 days against the dashed average line and scrub any bar to read the exact total.
- **Multi-series revenue or tier breakdowns**: compare Enterprise, Growth, and Self-serve monthly revenue side-by-side or stacked, and click legend pills to collapse or spotlight individual series.
- **Ranked endpoint latency or horizontal comparisons**: flip `Orientation` to `BarChartOrientation.Horizontal` when category labels are long endpoint or feature names and pair with `ShowValueLabels`.
- **Deploys or support tickets per sprint**: each discrete period stands on its own baseline without implying continuous interpolation between periods.
- **Compact single-series KPI cards**: drop in `Data` (`IReadOnlyList<ChartDatum>`) with `ColorByCategory = true` and `ShowGrid = false` for compact category summaries.

## When not to use

- **Continuous trends over many points**: use [Line chart](/arc/line-chart) when smooth or linear trajectories between ordered timestamps matter.
- **Long histories needing overview zoom and pan**: use [Brush chart](/arc/brush-chart) for hundreds or thousands of time-series points with a draggable overview strip.
- **A compact trend beside a single KPI number**: use [Sparkline](/arc/sparkline) inside table rows or metric cards.
- **A full calendar year of daily intensity**: use [Activity heatmap](/arc/activity-heatmap) to highlight weekly rhythms and streaks across ~370 days.
- **Parts of a single whole**: use [Donut chart](/arc/donut-chart) or [Split bar](/arc/split-bar) when proportional share of 100% is the primary question.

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

<BarChart Label="Active minutes"
          Period="@_period"
          Unit="min"
          CategoryLabel="Day"
          ShowHeadline="true"
          ShowAverage="true"
          Keys="@_keys"
          Data="@_weekData"
          OnActiveChanged="@HandleBarScrub" />

@code {
    readonly (string Period, string[] Keys, ChartDatum[] Data) _model = BarChartDemo.BuildActiveMinutesData(7);
    string _period => _model.Period;
    string[] _keys => _model.Keys;
    ChartDatum[] _weekData => _model.Data;

    void HandleBarScrub(int? index, string label) { }
}
```

### Programmatic C# usage

```csharp
var chart = new BarChart
{
    Title = "Monthly revenue by tier ($K)",
    Unit = "k",
    Mode = BarChartMode.Grouped,
    Labels = ["Jan", "Feb", "Mar", "Apr", "May", "Jun"],
    Series =
    [
        new BarSeries("enterprise", "Enterprise", [68, 74, 82, 91, 98, 112]),
        new BarSeries("growth", "Growth", [44, 52, 56, 61, 67, 74]),
        new BarSeries("self-serve", "Self-serve", [28, 31, 34, 38, 41, 46]),
    ],
};
```

## Examples

### Multi-series grouped & stacked

Compare multiple `BarSeries` side-by-side (`BarChartMode.Grouped`) or stacked cumulatively (`BarChartMode.Stacked`). Hover legend pills to spotlight a series, or click pills to collapse a series and rescale the value axis smoothly on springs.

<Demo name="Multi-series grouped & stacked" />

### Horizontal bar chart

Set `Orientation = BarChartOrientation.Horizontal` for ranked category comparisons where longer labels read naturally along the left gutter, paired with right-end value labels (`ShowValueLabels = true`) and a vertical average reference line.

<Demo name="Horizontal bar chart" />

### Compact single-series card

Use the concise `Data` (`ChartDatum`) API with `ColorByCategory = true` for `Series1–4` palette cycling and gridless compact cards.

<Demo name="Compact single-series card" />

## Anatomy and states

`BarChart` renders through AwAUI's retained `DrawingSurface` (`PaintSurface`) with zero per-frame DOM rebuilds:

1. **Headline readout** (`ShowHeadline`): optional header showing `AverageLabel` (`"Daily average"`) and the animated mean at rest, swapping to `ValueLabel` (`"Total"`) and the active bar's value while scrubbed, with `Period` or the bar's label underneath. Auto-enabled when `Period` is non-empty unless explicitly set.
2. **Plot & bars**: rounded leading corners (`CornerRadius` 4 px) capped at `MaxBarWidth` (28 px) so wide containers expand inter-bar spacing rather than bloating bar thickness.
3. **Average line** (`ShowAverage`): dashed reference line drawn across the plot at the dataset mean, with an `"Avg ..."` gutter label that avoids colliding with nearby axis ticks.
4. **Value axis & gridlines** (`ShowYAxis`, `ShowGrid`, `DashedGrid`): nice-number `1–2–5` ticks with optional `YMaximum` and `TickFormatter`.
5. **Category axis** (`ShowXAxis` / `ShowLabels`): non-overlapping category labels aligned to each bar or group.
6. **Legend & tooltip** (`ShowLegend`, `ShowTooltip`): interactive series pills in multi-series mode plus a spring-gliding floating readout card on hover or keyboard focus.

### Range morphing with stable keys

Pass `Keys` alongside `Data` (or stable `BarSeries.Key` values) when switching between ranges such as 7, 14, and 30 days. Bars sharing a key morph smoothly to their new height and horizontal slot while entering bars grow from the baseline and departing bars shrink away.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **First view**: bars grow in with a staggered left-to-right spring wave when `AnimateOnMount = true`.
- **Range & legend updates**: kept bars, axis bounds, average line, and presence tracks morph smoothly on springs while hidden series collapse cleanly to the baseline.
- **Scrubbing & tooltip**: crosshair position and the floating tooltip card track the active bar on smooth springs with zero DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays staggered entrances and springs; **Reduced** snaps bar geometry and swaps readouts with short crossfades; **Off** snaps immediately. All timing runs on `UIClock`.

## Accessibility and keyboard

- Exposes `aria-label` (from `Label`, `Title`, or `"Bar chart"`), a generated `Summary` sentence naming the average, peak, and trough, and a tab-separated `DataTableText` summary.
- Legend toggle pills expose `aria-pressed` to reflect visible/hidden state in multi-series mode, and decorative swatches carry `aria-hidden="true"`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between legend pills (when visible) and the plot surface (starting on the latest bar). |
| `ArrowLeft` / `ArrowUp` | Moves scrub cursor to the previous bar (from rest, starts at the latest bar). |
| `ArrowRight` / `ArrowDown` | Moves scrub cursor to the next bar (from rest, starts at the latest bar). |
| `PageUp` / `PageDown` | Steps backward or forward by multiple bars across the range. |
| `Home` / `End` | Jumps to the first or last bar in the chart. |
| `Escape` | Clears active scrubbing and returns the headline readout to the resting average. |

## Responsive and performance notes

- **Responsive**: leave `Width = 0` to fill the container width automatically; bars stay capped at `MaxBarWidth` (28 px) and category labels thin automatically to avoid overlap.
- **Performance**: normalized buffers, spring arrays, and `TextLayout` caches are pre-allocated and painted in a single `DrawingSurface` pass per frame with zero DOM rebuilds.

## API reference

Public properties and callbacks on `BarChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AnimateOnMount` | `bool` | `true` | Plays staggered left-to-right spring bar growth under `Full` motion. |
| `AverageLabel` | `string` | `"Daily average"` | Headline label at rest above the average. |
| `CategoryLabel` | `string` | `"Day"` | Category axis noun used in summaries and data tables. |
| `ColorByCategory` | `bool` | `false` | Cycles `Series1–4` across categories in single-series mode instead of using unified `Accent`. |
| `CornerRadius` | `float` | `4` | Corner radius on the leading bar end in logical pixels. |
| `DashedGrid` | `bool` | `false` | Draws gridlines with a crisp 3 px dash pattern instead of hairline solid strokes. |
| `Description` | `string?` | `null` | Optional subtitle displayed under `Title`. |
| `EmptyLabel` | `string` | `"No data"` | Message shown when the chart has no data or all series are hidden. |
| `Height` | `float` | `220` | Plot surface height in logical pixels. |
| `Label` | `string?` | `null` | Accessible chart name (e.g. `"Active minutes"`). |
| `MaxBarWidth` | `float` | `28` | Maximum bar thickness in logical pixels. |
| `Mode` | `BarChartMode` | `Grouped` | Multi-series bar layout: `Grouped` (side-by-side) or `Stacked` (cumulative). |
| `Orientation` | `BarChartOrientation` | `Vertical` | Chart orientation: `Vertical` columns or `Horizontal` bars. |
| `Period` | `string?` | `null` | Time range label shown under the headline (e.g. `"Sep 15–21, 2026"`). |
| `PlotHeight` | `float` | `220` | Alias for `Height`. |
| `ShowAverage` | `bool?` | `auto` | Draws dashed average reference line and `"Avg ..."` gutter label. |
| `ShowFrame` | `bool?` | `null` | Controls whether the outer panel frame (border, surface, shadow) wraps the chart (default `true`). |
| `ShowGrid` | `bool` | `true` | Draws subtle gridlines behind the bars. |
| `ShowHeadline` | `bool?` | `null` | Shows the headline readout (average at rest, scrubbed bar while exploring). Defaults to `null` (auto-shown when `Period` is non-empty). |
| `ShowLabels` | `bool` | `true` | Shows category axis labels (alias for `ShowXAxis`). |
| `ShowLegend` | `bool?` | `auto` | Shows interactive series toggle pills in multi-series mode. |
| `ShowTooltip` | `bool` | `true` | Shows the spring-gliding floating hover tooltip. |
| `ShowValueLabels` | `bool` | `false` | Draws formatted numeric labels above vertical bars or beside horizontal bars. |
| `ShowXAxis` | `bool` | `true` | Shows category axis labels (alias for `ShowLabels`). |
| `ShowYAxis` | `bool` | `true` | Shows nice-number `1–2–5` value axis ticks. |
| `Title` | `string?` | `null` | Optional heading displayed above the chart. |
| `Unit` | `string?` | `null` | Measurement unit appended in the headline, tooltip, and announcements (e.g. `"min"`, `"ms"`). |
| `ValueLabel` | `string` | `"Total"` | Headline label while a bar is scrubbed. |
| `Width` | `float` | `0` | Optional fixed plot width in logical pixels. Leave `0` to fill container width responsively. |
| `YMaximum` | `double?` | `null` | Fixes the top of the value axis; when null, picks the next nice `1–2–5` tick above the data. |
| `Data` | `IReadOnlyList<ChartDatum>` | `[]` | Single-series labeled numeric data (convenience mode). |
| `HiddenSeries` | `IReadOnlyList<string>?` | `null` | Optional controlled list of hidden series keys in multi-series mode. |
| `Keys` | `IReadOnlyList<string>?` | `null` | Optional stable category keys for range-morphing across period changes. |
| `Labels` | `IReadOnlyList<string>?` | `null` | Category labels aligned with `Series` indices. |
| `Series` | `IReadOnlyList<BarSeries>?` | `null` | Multi-series dataset (`Key`, `Name`, `Values`, optional `Color`). |
| `FormatValue` | `Func<double, string>?` | `null` | Optional custom numeric formatter for values, headlines, and tooltips. |
| `OnActiveChanged` | `Action<int?, string>?` | `null` | Invoked when pointer hover or keyboard navigation changes the active bar. |
| `OnHiddenSeriesChanged` | `Action<IReadOnlyList<string>>?` | `null` | Invoked when legend clicks change the set of hidden series keys. |
| `TickFormatter` | `Func<double, string>?` | `null` | Optional custom formatter for value-axis ticks (defaults to `FormatValue`). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveIndex` | `int?` | `—` | Read-only active category index while scrubbing, or null at rest. |
| `ActiveSeriesKey` | `string?` | `—` | Read-only active or previewed series key in multi-series mode, or null. |
| `Announcement` | `string` | `—` | Read-only accessible status sentence for the currently active bar. |
| `Average` | `double` | `—` | Read-only arithmetic mean of visible values across the range. |
| `DataTableText` | `string` | `—` | Read-only tab-separated representation of all categories and values. |
| `IsMotionRunning` | `bool` | `—` | Read-only flag indicating whether bar or axis springs are currently animating. |
| `Summary` | `string` | `—` | Read-only accessible summary describing average, peak, and trough. |

## Supporting types

### `BarChartMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Grouped` | `0` | Places series bars side-by-side within each category slot. |
| `Stacked` | `1` | Stacks series bars cumulatively along the value axis. |

### `BarChartOrientation` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Vertical` | `0` | Categories run horizontally; bars grow vertically from the bottom baseline. |
| `Horizontal` | `1` | Categories run vertically; bars grow horizontally from the left baseline. |

### `BarSeries` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Stable series identifier preserved across updates and `HiddenSeries`. |
| `Name` | `string` | `—` | Human-readable series name rendered in the legend and tooltips. |
| `Values` | `IReadOnlyList<double>` | `—` | Numeric values aligned with `Labels` or category indices. |
| `Color` | `Color?` | `—` | Optional explicit series color overriding the theme palette. |

### `ChartDatum` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Category label shown on the axis and in tooltips. |
| `Value` | `double` | `—` | Numeric magnitude plotted for this category. |
| `Color` | `Color?` | `—` | Optional explicit bar color overriding theme accent or `Series1–4`. |

## Related

- [Line chart](/arc/line-chart): Continuous multi-series polyline and area chart over ordered time points.
- [Sparkline](/arc/sparkline): Compact inline trend curve with translucent area wash for cards and table cells.
- [Activity heatmap](/arc/activity-heatmap): GitHub-style 7-row calendar matrix for daily cadence over months or a year.
- [Donut chart](/arc/donut-chart): Segmented circular ring chart showing parts of a single whole.
- [Split bar](/arc/split-bar): Single horizontal 100% proportional composition bar with hover widening.

## Source

- `src/AwA.Arc.Charts/Charts/BarChart.cs`
- NuGet package: `AwAUI.Arc`
