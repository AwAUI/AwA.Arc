---
title: "Brush chart"
summary: "Focus + overview time-series chart with draggable brush window, event annotations, pixel-bucket decimation, and spring zoom."
---

<Demo name="Daily active users with density crossfade" />

## When to use

`BrushChart` pairs a detailed focus plot with an interactive overview minimap strip beneath it so readers can pan, resize, wheel-zoom, or select presets across hundreds or thousands of timestamped points without losing global context. When zoomed far out on dense single-series data with `EnableDensitySmoothing = true`, a 7-point moving average and low-to-high band crossfade smoothly over the raw line; zooming in reveals every individual spike and `ChartAnnotation`.

- **Daily active users on a SaaS analytics page**: review a full year of sessions, narrow the brush window around a product launch or pricing change, and keep the rest of the year visible in the overview strip.
- **Incident review timelines**: plot P99, P95, and P50 latency over months with `ChartAnnotation` markers for failovers and cache deployments so cause and effect read together.
- **High-frequency telemetry exploration**: inspect 10,000+ five-minute CPU or throughput observations with pixel-bucket min/max decimation that preserves every sharp burst at 60 fps.
- **Metered usage on a billing page**: switch quickly with `Presets` (`14D`, `30D`, `90D`, `All`) and listen to `OnRangeChanged` to sync adjacent summary tables.

## When not to use

- **Short series (a few weeks) or signed axes without zoom**: use [Line chart](/arc/line-chart), which supports explicit `YMinimum`/`YMaximum`, dashed comparison series, and interactive series toggles without an overview strip.
- **Compact trend inside a KPI card or table cell**: use [Sparkline](/arc/sparkline).
- **Stacked composition layers over time**: use [Streamgraph](/arc/streamgraph) when showing how parts sum to a changing total.
- **Discrete period comparisons**: use [Bar chart](/arc/bar-chart) for weekly or monthly totals.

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

<BrushChart Title="Daily active users"
            Unit="users"
            PlotHeight="240"
            OverviewHeight="52"
            Series="@_series"
            Annotations="@_annotations"
            Presets="@_presets"
            Range="@_range.Value"
            OnRangeChanged="@(r => _range.Value = r)" />

@code {
    readonly (BrushSeries[] Series, ChartAnnotation[] Annotations) _data = BrushChartDemo.BuildDailyActiveUsersData();
    BrushSeries[] _series => _data.Series;
    ChartAnnotation[] _annotations => _data.Annotations;
    readonly BrushTimePreset[] _presets = [BrushTimePreset.Days(14), BrushTimePreset.Days(30), BrushTimePreset.Days(90), BrushTimePreset.All()];
    readonly State<ChartTimeRange?> _range = new(null);
}
```

### Programmatic C# usage

```csharp
var chart = new BrushChart
{
    Title = "API Latency Percentiles",
    Unit = "ms",
    CurveMode = BrushCurveMode.Smooth,
    EnableDensitySmoothing = false,
    Series = latencySeries,
    Annotations = annotations,
    Presets = [BrushTimePreset.Days(14), BrushTimePreset.Days(30), BrushTimePreset.All()],
    OnRangeChanged = range => Console.WriteLine($"{range.Start:yyyy-MM-dd} -> {range.End:yyyy-MM-dd}"),
};
```

## Examples

### Multi-series latency percentiles & curve modes

Compare multiple correlated `BrushSeries` with Fritsch–Carlson monotone cubic (`BrushCurveMode.Smooth`) curves or crisp `BrushCurveMode.Linear` segments, dynamic spring-rescaling Y-axis nice ticks, and multi-row focus tooltips.

<Demo name="Multi-series latency percentiles & curve modes" />

### 10,000-point telemetry with pixel-bucket decimation

Pixel-bucket min/max decimation caps rendered vertices to at most 2× the plot width while preserving every burst and trough — dragging, handle resizing, and cursor-anchored wheel zooming stay locked at 60 fps with zero per-frame DOM rebuilds.

<Demo name="10,000-point telemetry with pixel-bucket decimation" />

## Anatomy and states

`BrushChart` renders both the focus plot and the overview minimap onto retained `DrawingSurface` canvases:

1. **Header, presets & Reset** (`Title`, `Presets`, `ShowResetButton`): displays optional title/description, quick `BrushTimePreset` range buttons, and a `Reset` action whenever `IsZoomed` is true.
2. **Focus plot** (`Height` / `PlotHeight` 240 px): draws curves (`Smooth` or `Linear`), optional gradient area washes (`ShowArea`), or the 7-point density average and low-to-high band when zoomed out.
3. **Value axis & gridlines** (`ShowGrid`, `TickFormatter`): 44 px right-hand gutter whose upper tick springs smoothly to the tallest point inside the visible window.
4. **Date axis & annotations** (`Annotations`): adaptive date ticks (`days`, `weeks`, `months`, `years`) plus hairline event markers with collision-skipped inline labels and hover/scrub callouts.
5. **Overview minimap & brush handles** (`ShowOverview`, `OverviewHeight` 52 px): displays the full history with dimmed outside regions, a draggable selection window, and raised left/right resize grips (`MinSpan` enforced, default 7 days or 4%).

### Gestures and direct manipulation

- Drag the active window in the overview strip to pan; drag the left or right handle to resize (enforcing `MinSpan`).
- Drag across empty track space to draw a new selection window, click empty track to recenter the current span, or double-click / click **Reset** to restore the full range.
- Scroll the mouse wheel over either canvas (when `EnableWheelZoom = true`) to zoom anchored at the cursor; hold `Shift+Wheel` or horizontal scroll to pan.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Pointer & drag**: window drags and handle resizes track the pointer 1:1 at every motion level.
- **Presets, `Range`, and resets**: changing `Range` programmatically or picking a preset glides the brush window and value axis top smoothly on analytical springs.
- **Crosshair & density crossfade**: scrubbing glides the crosshair and floating tooltip between observations while the 7-point smoothed band crossfades smoothly with zoom density.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays mount reveals (`AnimateReveal`), window springs, and axis springs; **Reduced** and **Off** jump window and axis bounds cleanly while preserving 1:1 pointer dragging. All animation steps on `UIClock`.

## Accessibility and keyboard

- Focus plot and overview strip expose separate `aria-label` descriptions with live scrub and window readouts (`Announcement`, `WindowText`, `Summary`).
- `Annotations` render both visual markers and descriptive text inside tooltips and screen-reader announcements so events are never conveyed by color alone.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between header presets/reset, the focus plot, and the overview brush strip. |
| `ArrowLeft` / `ArrowRight` | On focus plot: scrubs one point backward/forward. On overview: pans window 10% (`Shift` pans 50%). |
| `ArrowUp` / `ArrowDown` | On overview: pans window forward/backward. |
| `+` / `-` | On overview: zooms the brush window in or out around its center. |
| `PageUp` / `PageDown` | On focus plot: scrubs by ~1/8 of the visible points. On overview: pans by half the window. |
| `Home` / `End` | On focus plot: jumps to first/last visible point. On overview: jumps window to series start/end. |
| `Escape` / `0` | On focus plot: clears crosshair. On overview: resets brush window to the full range. |

## Responsive and performance notes

- **Responsive**: leave `Width = 0` to fill the container width; adaptive date ticks switch smoothly across day, week, month, and year intervals as width or zoom span changes.
- **Performance**: `Series` are sorted and indexed once on data change, the overview path is cached per width, and pixel-bucket min/max decimation bounds rendered vertices to at most 2× plot width so 10,000+ points scrub smoothly with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `BrushChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AnimateReveal` | `bool` | `false` | Plays a left-to-right clip reveal on mount when motion is `Full`. |
| `CurveMode` | `BrushCurveMode` | `Smooth` | Fritsch–Carlson monotone cubic Bezier curves (`Smooth`) or crisp `Linear` segments. |
| `Description` | `string?` | `null` | Optional subtitle displayed beneath `Title`. |
| `EmptyLabel` | `string` | `"No data yet"` | Empty state message shown when fewer than 2 points exist. |
| `EnableDensitySmoothing` | `bool` | `true` | Crossfades a 7-point moving average and low-to-high band when zoomed far out on dense single-series data. |
| `EnableWheelZoom` | `bool` | `true` | Enables cursor-anchored mouse-wheel zoom and `Shift+Wheel` / horizontal scroll panning. |
| `Height` | `float` | `240` | Focus plot height in logical pixels. |
| `InitialEndFraction` | `double` | `1` | Initial normalized end (`0..1`) of the brush window on mount when `Range` is null. |
| `InitialStartFraction` | `double` | `0` | Initial normalized start (`0..1`) of the brush window on mount when `Range` is null. |
| `Label` | `string?` | `null` | Accessible chart label announced to assistive technology (defaults to `Title` or `"Brush chart"`). |
| `MinSpan` | `TimeSpan?` | `Auto (7d / 4%)` | Smallest allowed window span during handle resize, wheel zoom, or keyboard narrowing. |
| `OverviewHeight` | `float` | `52` | Overview minimap strip height in logical pixels. |
| `PlotHeight` | `float` | `240` | Alias for `Height`. |
| `Range` | `ChartTimeRange?` | `null` | Optional controlled visible time range; updates glide smoothly on a spring. |
| `ShowArea` | `bool` | `true` | Draws vertical gradient area washes beneath series curves. |
| `ShowFrame` | `bool?` | `null` | Controls whether the outer panel frame (border + padding + resting shadow) is rendered (default `true`). |
| `ShowGrid` | `bool` | `true` | Draws horizontal nice-tick Y-axis gridlines behind the plot. |
| `ShowLegend` | `bool?` | `null` | Displays a compact series color legend above the focus plot (defaults to `true` when multiple series exist). |
| `ShowOverview` | `bool` | `true` | Shows the interactive overview minimap brush strip below the date axis. |
| `ShowResetButton` | `bool` | `true` | Displays the `Reset` zoom button in the chart header. |
| `Title` | `string?` | `null` | Primary heading displayed above the chart. |
| `Unit` | `string?` | `null` | Optional unit appended to tooltip values and screen-reader announcements. |
| `Width` | `float` | `0` | Optional fixed width in logical pixels; `0` fills container width responsively. |
| `Annotations` | `IReadOnlyList<ChartAnnotation>?` | `null` | Vertical event markers with collision-free inline labels and hover callout cards. |
| `Presets` | `IReadOnlyList<BrushTimePreset>?` | `null` | Optional quick time-range buttons (e.g. `14D`, `30D`, `90D`, `All`) in the header. |
| `Series` | `IReadOnlyList<BrushSeries>` | `[]` | One or more timestamped numeric series rendered in both focus and overview canvases. |
| `DateFormatter` | `Func<DateTimeOffset, string>?` | `null` | Optional formatter for tooltip and announcement dates (defaults to `"ddd, MMM d, yyyy"`). |
| `OnActiveIndexChanged` | `Action<int?>?` | `null` | Invoked when pointer or keyboard scrubbing changes the active point index. |
| `OnRangeChanged` | `Action<ChartTimeRange>?` | `null` | Invoked when the visible window changes via drag, resize, wheel, preset, reset, or keyboard. |
| `TickFormatter` | `Func<double, string>?` | `null` | Optional formatter for Y-axis value ticks (defaults to compact numbers like `1.2K`). |
| `ValueFormatter` | `Func<double, string>?` | `null` | Optional formatter for tooltip numeric values. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveIndex` | `int?` | `—` | Read-only active point index under the crosshair, or null at rest. |
| `Announcement` | `string` | `—` | Read-only accessible status sentence for the scrubbed point and event annotation. |
| `CurrentRange` | `ChartTimeRange` | `—` | Read-only resolved `ChartTimeRange` currently visible in the focus plot. |
| `IsEmptySeries` | `bool` | `—` | Read-only flag indicating fewer than 2 finite points exist across all series. |
| `IsMotionRunning` | `bool` | `—` | Read-only flag indicating whether window, axis, or tooltip springs are currently moving. |
| `IsZoomed` | `bool` | `—` | Read-only flag indicating whether the visible range is narrower than the full series span. |
| `Summary` | `string` | `—` | Read-only accessible summary sentence for the chart and visible range. |
| `VisibleRange` | `ChartTimeRange` | `—` | Read-only alias exposing the currently visible `ChartTimeRange`. |
| `WindowText` | `string` | `—` | Read-only formatted start-to-end date span string for the active brush window. |

## Supporting types

### `BrushCurveMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Smooth` | `0` | Fritsch–Carlson monotone cubic Bezier curves that never overshoot local extrema. |
| `Linear` | `1` | Crisp straight line segments between observations. |

### `BrushPoint` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Date` | `DateTimeOffset` | `—` | Timestamp of the observation. |
| `Value` | `double` | `—` | Numeric measurement value at that timestamp. |

### `BrushSeries` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display name shown in the legend and multi-series tooltips. |
| `Points` | `IReadOnlyList<BrushPoint>` | `—` | Timestamped observations plotted in both focus and overview canvases. |
| `Color` | `Color?` | `—` | Optional explicit series color overriding the theme palette. |

### `BrushTimePreset` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Button label shown in the preset strip (e.g. `"30D"`, `"All"`). |
| `Span` | `TimeSpan?` | `—` | Trailing duration from the latest point when selecting a time-based preset. |
| `StartFraction` | `double?` | `—` | Optional normalized start position (`0..1`) when defining a fractional preset. |
| `EndFraction` | `double?` | `—` | Optional normalized end position (`0..1`) when defining a fractional preset. |

### `ChartAnnotation` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Date` | `DateTimeOffset` | `—` | Timestamp where the vertical event marker is placed. |
| `Label` | `string` | `—` | Short inline marker label drawn along the plot when space allows. |
| `Description` | `string?` | `—` | Optional detailed explanation shown in the tooltip and screen-reader readout. |

### `ChartTimeRange` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Start` | `DateTimeOffset` | `—` | Inclusive start timestamp of the visible brush window. |
| `End` | `DateTimeOffset` | `—` | Inclusive end timestamp of the visible brush window. |
| `Span` | `TimeSpan` | `—` | Computed duration between `Start` and `End`. |

## Related

- [Line chart](/arc/line-chart): Multi-series trend chart for shorter ranges without an overview brush strip.
- [Sparkline](/arc/sparkline): Compact inline trend line for KPI tiles and table rows.
- [Streamgraph](/arc/streamgraph): Flowing stacked layers showing how a composition shifts over time.
- [Bar chart](/arc/bar-chart): Discrete period comparisons on a shared baseline.

## Source

- `src/AwA.Arc.Charts/Charts/BrushChart.cs`
- NuGet package: `AwAUI.Arc`
