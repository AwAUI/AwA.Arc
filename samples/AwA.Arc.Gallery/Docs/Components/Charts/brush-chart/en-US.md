---
title: "Brush chart"
summary: "Focus + overview time-series chart with draggable range brush window, event annotations and zoom reset."
---

<Demo name="Daily active users with density crossfade" />

## When to use

`BrushChart` — Focus + overview time-series chart with draggable range brush window, event annotations and zoom reset.

- Use when you need focus + overview time-series chart with draggable range brush window, event annotations and zoom reset.
- **Executive and product dashboards**: track trends, category comparisons, and composition cleanly with theme-reactive series palettes.
- **Compact inline telemetry**: embed sparklines, animated counters, or gauges directly inside KPI cards and table cells.
- **Distribution and cohort exploration**: inspect densities, period-over-period shifts, and calendar activity interactively.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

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

### Multi-series latency percentiles & curve modes

Compare multiple correlated series with monotone cubic Hermite curves or crisp linear segments, dynamic spring-rescaling Y-axis nice ticks, and multi-row focus tooltips.

<Demo name="Multi-series latency percentiles & curve modes" />

### 10,000-point telemetry with pixel-bucket decimation

Pixel-bucket min/max decimation caps rendered vertices to at most 2× plot width while preserving every burst and trough — dragging, handle resizing, and wheel zooming stay locked at 60 fps with zero per-frame DOM rebuilds.

<Demo name="10,000-point telemetry with pixel-bucket decimation" />

## Anatomy and states

Use BrushChart for dense time series spanning weeks, months, or thousands of telemetry points where users need both global context and local detail. Pair with quick Presets for common lookbacks and Annotations to explain step changes or incidents.

`BrushChart` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Focus + overview time-series chart with draggable range brush window, event annotations and zoom reset.
- Interactive time-series focus + overview brush chart (1:1 fidelity with AwA.Arc `BrushChart`): drag the overview brush window to pan, drag raised left/right handles to resize, drag empty track to draw a new window, click empty track to recenter, scroll to zoom anchored at the cursor, double-click or click Reset to restore full range, scrub the focus plot for exact multi-series readouts and event callouts, and navigate by keyboard — all rendered on retained DrawingSurface canvases with pixel-bucket min/max decimation and zero per-frame DOM rebuilds.
- **ARIA attributes**: `aria-hidden`, `aria-label`.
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

- **Responsive**: Interactive time-series focus + overview brush chart (1:1 fidelity with AwA.Arc `BrushChart`): drag the overview brush window to pan, drag raised left/right handles to resize, drag empty track to draw a new window, click empty track to recenter, scroll to zoom anchored at the cursor, double-click or click Reset to restore full range, scrub the focus plot for exact multi-series readouts and event callouts, and navigate by keyboard — all rendered on retained DrawingSurface canvases with pixel-bucket min/max decimation and zero per-frame DOM rebuilds.
- **Performance**: Interactive time-series focus + overview brush chart (1:1 fidelity with AwA.Arc `BrushChart`): drag the overview brush window to pan, drag raised left/right handles to resize, drag empty track to draw a new window, click empty track to recenter, scroll to zoom anchored at the cursor, double-click or click Reset to restore full range, scrub the focus plot for exact multi-series readouts and event callouts, and navigate by keyboard — all rendered on retained DrawingSurface canvases with pixel-bucket min/max decimation and zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `BrushChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AnimateReveal` | `bool` | `false` | Plays a left-to-right clip reveal on mount when motion is Full (default false). |
| `CurveMode` | `BrushCurveMode` | `Smooth` | Monotone cubic Bezier curves (never overshoots) or crisp Linear segments. |
| `Description` | `string?` | `null` | Descriptive text explaining the content, state, or purpose of the component. |
| `EmptyLabel` | `string` | `"No data yet"` | Empty state message shown when fewer than 2 points exist (default "No data yet", matching AwA.Arc). |
| `EnableDensitySmoothing` | `bool` | `true` | Crossfades a 7-point average and low-to-high band when zoomed far out on dense single-series data. |
| `EnableWheelZoom` | `bool` | `true` | Enables cursor-anchored mouse-wheel zoom and Shift+Wheel / horizontal scroll panning. |
| `Height` | `float` | `240` | Focus plot height in logical pixels (default 240, matching official AwA.Arc). |
| `InitialEndFraction` | `double` | `1` | Controls the initial end fraction setting. |
| `InitialStartFraction` | `double` | `0` | Controls the initial start fraction setting. |
| `Label` | `string?` | `null` | Accessible chart label announced to assistive technology (defaults to Title or "Brush chart"). |
| `MinSpan` | `TimeSpan?` | `Auto (7d / 4%)` | Smallest allowed window span during handle resize, wheel zoom, or keyboard narrowing. |
| `OverviewHeight` | `float` | `52` | Overview minimap strip height in logical pixels. |
| `PlotHeight` | `float` | `240` | Alias for Height matching official AwA.Arc's `PlotHeight`. |
| `Range` | `ChartTimeRange?` | `null` | Optional controlled visible time range; updates glide smoothly on a spring. |
| `ShowArea` | `bool` | `true` | Draws vertical gradient area washes beneath series curves. |
| `ShowFrame` | `bool?` | `null` | Controls whether the outer panel frame (border + padding + resting shadow) is rendered. Defaults to true so existing framed layouts match seamlessly; set false for frameless embedding. |
| `ShowGrid` | `bool` | `true` | Draws horizontal nice-tick Y-axis gridlines behind the plot. |
| `ShowLegend` | `bool?` | `null` | Displays a compact series color legend above the focus plot (defaults to true when multiple series exist). |
| `ShowOverview` | `bool` | `true` | Shows the interactive overview minimap brush strip below the date axis. |
| `ShowResetButton` | `bool` | `true` | Displays the Reset zoom button in the chart header (default true). |
| `Title` | `string?` | `null` | Primary title displayed by the component. |
| `Unit` | `string?` | `null` | Optional unit appended to tooltip values and screen-reader announcements. |
| `Width` | `float` | `0` | Optional fixed width in logical pixels; leave 0 (default) to fill container width responsively. |
| `Annotations` | `IReadOnlyList<ChartAnnotation>?` | `null` | Vertical event markers with collision-free inline labels and hover callout cards. |
| `Presets` | `IReadOnlyList<BrushTimePreset>?` | `null` | Optional quick time-range buttons (e.g. 14D, 30D, 90D, All) in the header. |
| `Series` | `IReadOnlyList<BrushSeries>` | `[]` | One or more timestamped numeric series rendered in both focus and overview canvases. |
| `DateFormatter` | `Func<DateTimeOffset, string>?` | `null` | Optional formatter for tooltip and announcement dates (defaults to "ddd, MMM d, yyyy"). |
| `OnActiveIndexChanged` | `Action<int?>?` | `null` | Invoked after active index changes; inspect the delegate signature for the updated value or event payload. |
| `OnRangeChanged` | `Action<ChartTimeRange>?` | `null` | Invoked when the visible window changes via drag, resize, wheel, preset, reset, or keyboard. |
| `TickFormatter` | `Func<double, string>?` | `null` | Optional formatter for Y-axis value ticks (defaults to compact numbers like 1.2K). |
| `ValueFormatter` | `Func<double, string>?` | `null` | Optional formatter for tooltip numeric values. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveIndex` | `int?` | `not extracted` | Read-only active index state exposed by the component. |
| `Announcement` | `string` | `not extracted` | Read-only announcement state exposed by the component. |
| `CurrentRange` | `ChartTimeRange` | `not extracted` | Read-only current range state exposed by the component. |
| `IsEmptySeries` | `bool` | `not extracted` | Read-only is empty series state exposed by the component. |
| `IsMotionRunning` | `bool` | `not extracted` | Read-only is motion running state exposed by the component. |
| `IsZoomed` | `bool` | `not extracted` | Read-only is zoomed state exposed by the component. |
| `Summary` | `string` | `not extracted` | Accessible summary sentence matching AwA.Arc `BuildSummary()`. |
| `VisibleRange` | `ChartTimeRange` | `not extracted` | Read-only visible range state exposed by the component. |
| `WindowText` | `string` | `not extracted` | Read-only window text state exposed by the component. |

## Supporting types

### `BrushCurveMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Smooth` | `0` | Fritsch–Carlson monotone cubic Bezier curves that never overshoot local extrema. |
| `Linear` | `1` | Crisp straight segments between observations. |

### `BrushPoint` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Date` | `DateTimeOffset` | `—` | Structured data supplied by the consuming application. |
| `Value` | `double` | `—` | Primary value carried by the model. |

### `BrushSeries` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Points` | `IReadOnlyList<BrushPoint>` | `—` | Collection data supplied by the consuming application. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |

### `BrushTimePreset` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Span` | `TimeSpan?` | `—` | Structured data supplied by the consuming application. |
| `StartFraction` | `double?` | `—` | Structured data supplied by the consuming application. |
| `EndFraction` | `double?` | `—` | Structured data supplied by the consuming application. |

### `ChartAnnotation` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Date` | `DateTimeOffset` | `—` | Structured data supplied by the consuming application. |
| `Label` | `string` | `—` | Accessible chart label announced to assistive technology (defaults to Title or "Brush chart"). |
| `Description` | `string?` | `—` | Human-readable descriptive text. |

### `ChartTimeRange` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Start` | `DateTimeOffset` | `—` | Structured data supplied by the consuming application. |
| `End` | `DateTimeOffset` | `—` | Structured data supplied by the consuming application. |
| `Span` | `TimeSpan` | `—` | Structured data supplied by the consuming application. |

## Related

- [Animated counter](/arc/animated-counter): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](/arc/sparkline): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](/arc/bar-chart): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](/arc/line-chart): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](/arc/donut-chart): Segmented circular ring chart with centered metric summary and legend.

## Source

- `src/AwA.Arc.Charts/Charts/BrushChart.cs`
- NuGet package: `AwAUI.Arc`
