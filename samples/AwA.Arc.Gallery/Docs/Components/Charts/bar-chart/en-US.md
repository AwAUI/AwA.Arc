---
title: "Bar chart"
summary: "Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts."
---

<Demo name="Active minutes & range zoom" />

## When to use

`BarChart` — Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.

- Use for comparing discrete categories or periods.
- **Executive and product dashboards**: track trends, category comparisons, and composition cleanly with theme-reactive series palettes.
- **Compact inline telemetry**: embed sparklines, animated counters, or gauges directly inside KPI cards and table cells.
- **Distribution and cohort exploration**: inspect densities, period-over-period shifts, and calendar activity interactively.

## When not to use

- Use line-chart for continuous trend shape, split-bar for proportional composition, and data-grid when exact values matter more than visual comparison.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcChartsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Multi-series grouped & stacked

Compare multiple series side-by-side or stacked cumulatively. Hover legend pills to spotlight a series, or click pills to collapse and rescale the axis smoothly on springs.

<Demo name="Multi-series grouped & stacked" />

### Horizontal bar chart

Flip to horizontal orientation for ranked category comparisons where longer labels read naturally along the left gutter, paired with right-end value labels and a vertical average reference line.

<Demo name="Horizontal bar chart" />

### Compact single-series card

Drop-in backward-compatible ChartDatum API with optional per-category Series1–4 palette cycling and gridless compact styling.

<Demo name="Compact single-series card" />

## Anatomy and states

Use BarChart to compare discrete quantities across categories or time periods. Use single-series mode with ShowHeadline and ShowAverage for daily/weekly metric tracking, multi-series Grouped or Stacked for tier breakdowns, and Horizontal orientation when category labels are long.

`BarChart` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- High-craft interactive bar chart (1:1 fidelity port of official `AwA.Arc.BarChart` + multi-series grouped/stacked and horizontal/vertical extensions): nice-number `1–2–5` value axis ticks, subtle solid or dashed gridlines, smart non-overlapping category axis labels, staggered spring entrance & data morphing, dashed average reference line with headline readout, interactive legend with series collapse/preview, smooth spring hover spotlight & floating readout card, full keyboard navigation, Light/Dark theme reactivity, and `Full`/`Reduced`/`Off` motion compliance — rendered on a retained DrawingSurface with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- High-craft interactive bar chart (1:1 fidelity port of official `AwA.Arc.BarChart` + multi-series grouped/stacked and horizontal/vertical extensions): nice-number `1–2–5` value axis ticks, subtle solid or dashed gridlines, smart non-overlapping category axis labels, staggered spring entrance & data morphing, dashed average reference line with headline readout, interactive legend with series collapse/preview, smooth spring hover spotlight & floating readout card, full keyboard navigation, Light/Dark theme reactivity, and `Full`/`Reduced`/`Off` motion compliance — rendered on a retained DrawingSurface with zero per-frame DOM rebuilds.
- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-pressed`.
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
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |

## Responsive and performance notes

- **Responsive**: Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- **Responsive**: High-craft interactive bar chart (1:1 fidelity port of official `AwA.Arc.BarChart` + multi-series grouped/stacked and horizontal/vertical extensions): nice-number `1–2–5` value axis ticks, subtle solid or dashed gridlines, smart non-overlapping category axis labels, staggered spring entrance & data morphing, dashed average reference line with headline readout, interactive legend with series collapse/preview, smooth spring hover spotlight & floating readout card, full keyboard navigation, Light/Dark theme reactivity, and `Full`/`Reduced`/`Off` motion compliance — rendered on a retained DrawingSurface with zero per-frame DOM rebuilds.
- **Performance**: High-craft interactive bar chart (1:1 fidelity port of official `AwA.Arc.BarChart` + multi-series grouped/stacked and horizontal/vertical extensions): nice-number `1–2–5` value axis ticks, subtle solid or dashed gridlines, smart non-overlapping category axis labels, staggered spring entrance & data morphing, dashed average reference line with headline readout, interactive legend with series collapse/preview, smooth spring hover spotlight & floating readout card, full keyboard navigation, Light/Dark theme reactivity, and `Full`/`Reduced`/`Off` motion compliance — rendered on a retained DrawingSurface with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `BarChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AnimateOnMount` | `bool` | `true` | Plays staggered left-to-right spring bar growth under Full motion. |
| `AverageLabel` | `string` | `"Daily average"` | Headline label at rest above the average (default "Daily average", matching AwA.Arc). |
| `CategoryLabel` | `string` | `"Day"` | Category axis noun used in summaries and data tables (default "Day", matching AwA.Arc). |
| `ColorByCategory` | `bool` | `false` | Cycles `Series1–4` across categories in single-series mode instead of using unified Accent (default false). |
| `CornerRadius` | `float` | `4` | Corner radius on the leading bar end in logical pixels (default 4, matching AwA.Arc). |
| `DashedGrid` | `bool` | `false` | Draws gridlines with a crisp 3px dash pattern instead of hairline solid strokes (default false). |
| `Description` | `string?` | `null` | Optional subtitle displayed under Title. |
| `EmptyLabel` | `string` | `"No data"` | Message shown when the chart has no data or all series are hidden (default "No data"). |
| `Height` | `float` | `220` | Plot surface height in logical pixels (default 220). |
| `Label` | `string?` | `null` | Accessible chart name (e.g. "Active minutes"). |
| `MaxBarWidth` | `float` | `28` | Maximum bar thickness in logical pixels (default 28, matching `BarChartToken.MaxBarWidth`). |
| `Mode` | `BarChartMode` | `Grouped` | Multi-series bar layout: Grouped (side-by-side) or Stacked (cumulative). |
| `Orientation` | `BarChartOrientation` | `Vertical` | Chart orientation: Vertical columns or Horizontal bars. |
| `Period` | `string?` | `null` | Time range label shown under the AwA.Arc headline (e.g. "Sep 15–21, 2026"). |
| `PlotHeight` | `float` | `220` | Alias for Height matching official `AwA.Arc.BarChart.PlotHeight`. |
| `ShowAverage` | `bool?` | `auto` | Draws dashed average reference line and "Avg ..." gutter label. |
| `ShowFrame` | `bool?` | `null` | Controls whether the outer panel frame (border, surface, shadow) wraps the chart (default true). |
| `ShowGrid` | `bool` | `true` | Draws subtle gridlines behind the bars (default true). |
| `ShowHeadline` | `bool?` | `null` | Shows the AwA.Arc headline readout (average at rest, scrubbed bar while exploring). Defaults to null: auto-shown when Period is non-empty. |
| `ShowLabels` | `bool` | `true` | Shows category axis labels (default true). Backward-compatible alias for ShowXAxis. |
| `ShowLegend` | `bool?` | `auto` | Shows interactive series toggle pills in multi-series mode. |
| `ShowTooltip` | `bool` | `true` | Shows the spring-gliding floating hover tooltip (default true). |
| `ShowValueLabels` | `bool` | `false` | Draws formatted numeric labels above vertical bars or beside horizontal bars. |
| `ShowXAxis` | `bool` | `true` | Shows category axis labels (alias for ShowLabels). |
| `ShowYAxis` | `bool` | `true` | Shows nice-number 1–2–5 value axis ticks. |
| `Title` | `string?` | `null` | Optional heading displayed above the chart. |
| `Unit` | `string?` | `null` | Measurement unit appended in the headline, tooltip, and announcements (e.g. "min", "ms"). |
| `ValueLabel` | `string` | `"Total"` | Headline label while a bar is scrubbed (default "Total", matching AwA.Arc). |
| `Width` | `float` | `0` | Optional fixed plot width in logical pixels. Leave 0 (default) to fill container width responsively. |
| `YMaximum` | `double?` | `null` | Fixes the top of the value axis; when null, picks the next nice `1–2–5` tick above the data. |
| `Data` | `IReadOnlyList<ChartDatum>` | `[]` | Single-series labeled numeric data (convenience mode). |
| `HiddenSeries` | `IReadOnlyList<string>?` | `null` | Optional controlled list of hidden series keys in multi-series mode. |
| `Keys` | `IReadOnlyList<string>?` | `null` | Optional stable category keys for range-morphing across period changes. |
| `Labels` | `IReadOnlyList<string>?` | `null` | Category labels aligned with Series indices. |
| `Series` | `IReadOnlyList<BarSeries>?` | `null` | Multi-series dataset (Key, Name, Values, optional Color). |
| `FormatValue` | `Func<double, string>?` | `null` | Optional custom numeric formatter for values, headlines, and tooltips. |
| `OnActiveChanged` | `Action<int?, string>?` | `null` | Invoked when pointer hover or keyboard navigation changes active bar. |
| `OnHiddenSeriesChanged` | `Action<IReadOnlyList<string>>?` | `null` | Invoked when legend clicks change the set of hidden series keys. |
| `TickFormatter` | `Func<double, string>?` | `null` | Optional custom formatter for value-axis ticks (defaults to FormatValue). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveIndex` | `int?` | `not extracted` | Read-only active index state exposed by the component. |
| `ActiveSeriesKey` | `string?` | `not extracted` | Currently active/previewed series key in multi-series mode, or null. |
| `Announcement` | `string` | `not extracted` | Read-only announcement state exposed by the component. |
| `Average` | `double` | `not extracted` | Read-only average state exposed by the component. |
| `DataTableText` | `string` | `not extracted` | Read-only data table text state exposed by the component. |
| `IsMotionRunning` | `bool` | `not extracted` | Read-only is motion running state exposed by the component. |
| `Summary` | `string` | `not extracted` | Read-only summary state exposed by the component. |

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
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Values` | `IReadOnlyList<double>` | `—` | Collection data supplied by the consuming application. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |

### `ChartDatum` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Accessible chart name (e.g. "Active minutes"). |
| `Value` | `double` | `—` | Primary value carried by the model. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |

## Related

- [Animated counter](/arc/animated-counter): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](/arc/sparkline): Compact inline vector polyline with translucent area wash and accent end dot.
- [Line chart](/arc/line-chart): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](/arc/donut-chart): Segmented circular ring chart with centered metric summary and legend.
- [Gauge](/arc/gauge): 220-degree radial arc gauge with smooth track and centered value readout.

## Source

- `src/AwA.Arc.Charts/Charts/BarChart.cs`
- NuGet package: `AwAUI.Arc`
