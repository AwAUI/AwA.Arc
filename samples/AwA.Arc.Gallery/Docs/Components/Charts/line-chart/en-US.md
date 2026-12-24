---
title: "Line chart"
summary: "Multi-series polyline and area chart with interactive legend toggles and hover readout."
---

<Demo name="Signups over time" />

## When to use

`LineChart` — Multi-series polyline and area chart with interactive legend toggles and hover readout.

- Use for one or more continuous series over ordered x values, especially trends over time.
- **Executive and product dashboards**: track trends, category comparisons, and composition cleanly with theme-reactive series palettes.
- **Compact inline telemetry**: embed sparklines, animated counters, or gauges directly inside KPI cards and table cells.
- **Distribution and cohort exploration**: inspect densities, period-over-period shifts, and calendar activity interactively.

## When not to use

- Use bar-chart for discrete categorical comparison, sparkline for compact inline trends, realtime-stream for live rolling telemetry, and brush-chart when range selection is central.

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

### Multi-series comparison & legend spotlight

Hover or focus any legend pill to spotlight its trajectory while dimming peers with zero DOM rebuilds. Click any pill to smoothly flatten that series into the baseline while the value axis rescales.

<Demo name="Multi-series comparison & legend spotlight" />

### Curve modes & fixed domain

Switch between Fritsch–Carlson monotone Smooth curves (zero overshoot), crisp Linear polylines, and horizontal-then-vertical Step trajectories with explicit YMinimum/YMaximum bounds and resting vertex dots.

<Demo name="Curve modes & fixed domain" />

## Anatomy and states

Use LineChart to show how 1 to 4 continuous measures evolve over time. Pair the primary metric with a dashed previous-period comparison series, keep series Keys stable across range switches so lines spring-morph seamlessly, and choose Step curves for discrete SLA targets or configuration changes.

`LineChart` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Loading** (`IsLoading`): indicates asynchronous progress and prevents duplicate triggers while active.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Arc's multi-series line & area chart: Fritsch–Carlson monotone cubic, linear, or step curves with vertical gradient area washes, nice-tick springing Y value axis & right-anchored X category axis, 840 ms pen-stroke mount reveal, 241-point shared-grid spring morphing across ranges, interactive legend toggling & hover spotlighting, gliding crosshair with glowing focus-ring dots, spring-gliding floating multi-series tooltip card, full keyboard scrubbing, and loading breath — rendered on a retained DrawingSurface with zero per-frame DOM rebuilds.
- Pair the primary metric with a dashed previous-period comparison series, keep series Keys stable across range switches so lines spring-morph seamlessly, and choose Step curves for discrete SLA targets or configuration changes.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Arc's multi-series line & area chart: Fritsch–Carlson monotone cubic, linear, or step curves with vertical gradient area washes, nice-tick springing Y value axis & right-anchored X category axis, 840 ms pen-stroke mount reveal, 241-point shared-grid spring morphing across ranges, interactive legend toggling & hover spotlighting, gliding crosshair with glowing focus-ring dots, spring-gliding floating multi-series tooltip card, full keyboard scrubbing, and loading breath — rendered on a retained DrawingSurface with zero per-frame DOM rebuilds.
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

- **Responsive**: Multi-series polyline and area chart with interactive legend toggles and hover readout.
- **Responsive**: Arc's multi-series line & area chart: Fritsch–Carlson monotone cubic, linear, or step curves with vertical gradient area washes, nice-tick springing Y value axis & right-anchored X category axis, 840 ms pen-stroke mount reveal, 241-point shared-grid spring morphing across ranges, interactive legend toggling & hover spotlighting, gliding crosshair with glowing focus-ring dots, spring-gliding floating multi-series tooltip card, full keyboard scrubbing, and loading breath — rendered on a retained DrawingSurface with zero per-frame DOM rebuilds.
- **Performance**: Arc's multi-series line & area chart: Fritsch–Carlson monotone cubic, linear, or step curves with vertical gradient area washes, nice-tick springing Y value axis & right-anchored X category axis, 840 ms pen-stroke mount reveal, 241-point shared-grid spring morphing across ranges, interactive legend toggling & hover spotlighting, gliding crosshair with glowing focus-ring dots, spring-gliding floating multi-series tooltip card, full keyboard scrubbing, and loading breath — rendered on a retained DrawingSurface with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `LineChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AnimateReveal` | `bool` | `true` | Plays the 840 ms pen-stroke left-to-right reveal on mount under Full motion. |
| `CategoryLabel` | `string` | `"Date"` | Optional category axis name (default "Date"). |
| `Curve` | `ChartCurve` | `Smooth` | Interpolation mode: Smooth (Fritsch–Carlson monotone cubic), Linear, or Step. |
| `Description` | `string?` | `null` | Optional subtitle displayed under Title. |
| `EmptyLabel` | `string` | `"No data for this range"` | Message shown when the chart has no data (default "No data for this range"). |
| `Height` | `float` | `220` | Plot height in logical pixels (default 220, matching official Arc). |
| `IsLoading` | `bool` | `false` | Dims and breathes current lines (or renders a breathing skeleton when empty) while data loads. |
| `Label` | `string?` | `null` | Accessible chart name (defaults to Title or "Line chart"). |
| `PlotHeight` | `float` | `220` | Alias for Height matching official Arc's `PlotHeight`. |
| `ShowArea` | `bool` | `true` | Fills a vertical gradient area wash beneath solid series (dashed comparison series omit area by default). |
| `ShowDots` | `bool` | `false` | Draws subtle resting dots on data vertices in addition to glowing crosshair hover dots. |
| `ShowFrame` | `bool?` | `null` | Controls whether the outer panel frame (border + padding + resting shadow) is rendered. Defaults to null: wraps automatically when Title or Description is set, otherwise renders clean and frameless on `bg-surface` like official Arc. |
| `ShowGrid` | `bool` | `true` | Draws pixel-snapped horizontal gridlines aligned with nice value ticks. |
| `ShowLegend` | `bool` | `true` | Displays interactive series toggle pills above the plot with hover spotlighting and click hide/show. |
| `ShowTooltip` | `bool` | `true` | Shows the spring-gliding floating multi-series tooltip card on hover or focus (default true). |
| `ShowXAxis` | `bool` | `true` | Shows right-anchored non-overlapping category labels beneath the plot (26 px row). |
| `ShowYAxis` | `bool` | `true` | Shows compact numeric tick labels in the right-hand 48 px gutter. |
| `Title` | `string?` | `null` | Optional heading displayed above the legend and plot. |
| `Unit` | `string?` | `null` | Optional unit appended in tooltip rows and announcements (e.g. "users", "ms"). |
| `Width` | `float` | `0 (auto)` | Optional fixed width in logical pixels; 0 fills container width responsively. |
| `YMaximum` | `double?` | `null` | Fixes the top of the Y value axis (default: next nice tick above data). |
| `YMinimum` | `double?` | `null` | Fixes the bottom of the Y value axis (default: zero, or data minimum when negative). |
| `HiddenSeries` | `IReadOnlyList<string>?` | `null` | Optional controlled list of hidden series keys; hidden series flatten smoothly to the baseline. |
| `Labels` | `IReadOnlyList<string>?` | `null` | Category or date labels aligned with each point index. |
| `Series` | `IReadOnlyList<LineSeries>` | `[]` | Named numeric series (Name, Values, optional Color, Key, IsDashed, HasArea). |
| `FormatValue` | `Func<double, string>?` | `null` | Custom formatter for floating tooltip values and screen-reader announcements. |
| `OnActiveIndexChanged` | `Action<int?>?` | `null` | Invoked when pointer or keyboard scrubbing changes the active index (null on release). |
| `OnHiddenSeriesChanged` | `Action<IReadOnlyList<string>>?` | `null` | Invoked when legend toggles update the set of hidden series keys. |
| `TickFormatter` | `Func<double, string>?` | `null` | Custom formatter for value-axis tick labels (defaults to compact 1.2K / 3.4M notation). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveIndex` | `int?` | `not extracted` | Read-only active index state exposed by the component. |
| `Announcement` | `string` | `not extracted` | Read-only announcement state exposed by the component. |
| `HighlightedSeriesKey` | `string?` | `not extracted` | Read-only highlighted series key state exposed by the component. |
| `IsMotionRunning` | `bool` | `not extracted` | Read-only is motion running state exposed by the component. |

## Supporting types

### `ChartCurve` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Smooth` | `0` | Smooth Fritsch–Carlson monotone cubic curve that never overshoots data extrema (Arc default). |
| `Linear` | `1` | Crisp straight polyline segments connecting consecutive points. |
| `Step` | `2` | Horizontal-then-vertical step curve holding each value until the next index. |

### `LineSeries` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Values` | `IReadOnlyList<double>` | `—` | Collection data supplied by the consuming application. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `Key` | `string?` | `—` | Stable identity across range and data updates (defaults to Name). |
| `IsDashed` | `bool` | `—` | Draws the series with Arc's dashed comparison style (4 5 dash, 1.75 px stroke) and omits the default area wash. |
| `HasArea` | `bool?` | `—` | Overrides whether a vertical gradient area wash renders under this series; null follows ShowArea. |

## Related

- [Animated counter](/arc/animated-counter): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](/arc/sparkline): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](/arc/bar-chart): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Donut chart](/arc/donut-chart): Segmented circular ring chart with centered metric summary and legend.
- [Gauge](/arc/gauge): 220-degree radial arc gauge with smooth track and centered value readout.

## Source

- `src/AwA.Arc.Charts/Charts/LineChart.cs`
- NuGet package: `AwAUI.Arc`
