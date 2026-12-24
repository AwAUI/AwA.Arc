---
title: "Streamgraph"
summary: "Flowing stacked streamgraph supporting Wiggle, Silhouette and Zero baselines with interactive legend."
---

<Demo name="Support tickets by topic" />

## When to use

`Streamgraph` — Flowing stacked streamgraph supporting Wiggle, Silhouette and Zero baselines with interactive legend.

- Use when you need flowing stacked streamgraph supporting Wiggle, Silhouette and Zero baselines with interactive legend.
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

### Baseline stacking modes

Compare Byron & Wattenberg Wiggle (minimum slope variance, leveled), Silhouette (centered symmetry around the midpoint), and Zero (flat bottom stacked area in declaration order).

<Demo name="Baseline stacking modes" />

### Direct labels, custom formatting & reveal swell

Inline labels sit on each layer's thickest stretch with a crisp surface halo whenever room permits. Replay the 0.9 s hairline-center swell animation or format values with a custom lambda.

<Demo name="Direct labels, custom formatting & reveal swell" />

## Anatomy and states

Use Streamgraph when showing how parts of a total evolve over time — such as support tickets by topic, traffic by acquisition channel, or MRR by plan tier. Keep 3 to 8 non-negative series, keep series Keys stable across range changes so layers morph seamlessly, and pair with a clear Unit.

`Streamgraph` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Arc's flowing streamgraph: layers stacked inside-out on a Byron & Wattenberg wiggle, silhouette, or flat zero baseline, resampled onto a shared 161-point monotone cubic grid so ranges of any length morph smoothly on springs, hidden layers thin away while neighbors close over them, and hover/keyboard reading glides a crosshair and floating readout card with layer spotlighting and inline direct labels — all rendered on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.
- Keep 3 to 8 non-negative series, keep series Keys stable across range changes so layers morph seamlessly, and pair with a clear Unit.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Arc's flowing streamgraph: layers stacked inside-out on a Byron & Wattenberg wiggle, silhouette, or flat zero baseline, resampled onto a shared 161-point monotone cubic grid so ranges of any length morph smoothly on springs, hidden layers thin away while neighbors close over them, and hover/keyboard reading glides a crosshair and floating readout card with layer spotlighting and inline direct labels — all rendered on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.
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

- **Responsive**: Arc's flowing streamgraph: layers stacked inside-out on a Byron & Wattenberg wiggle, silhouette, or flat zero baseline, resampled onto a shared 161-point monotone cubic grid so ranges of any length morph smoothly on springs, hidden layers thin away while neighbors close over them, and hover/keyboard reading glides a crosshair and floating readout card with layer spotlighting and inline direct labels — all rendered on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.
- **Performance**: Arc's flowing streamgraph: layers stacked inside-out on a Byron & Wattenberg wiggle, silhouette, or flat zero baseline, resampled onto a shared 161-point monotone cubic grid so ranges of any length morph smoothly on springs, hidden layers thin away while neighbors close over them, and hover/keyboard reading glides a crosshair and floating readout card with layer spotlighting and inline direct labels — all rendered on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `Streamgraph`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AnimateReveal` | `bool` | `false` | When true, swells the stream out of a center hairline on mount (0.9 s spring). |
| `CategoryLabel` | `string?` | `null` | Optional category axis name (e.g. "Week"). |
| `Description` | `string?` | `null` | Optional subtitle displayed under Title. |
| `EmptyLabel` | `string` | `"No data"` | Message shown when the chart has no data (default "No data"). |
| `Height` | `float` | `260` | Height of the stream plot area in logical pixels (default 260, matching official Arc). |
| `Label` | `string?` | `null` | Accessible chart name announced to assistive technology. |
| `Offset` | `StreamOffset` | `Wiggle` | Stacking baseline solver: Wiggle (Byron & Wattenberg, leveled), Silhouette (centered), or Zero (flat bottom). |
| `PlotHeight` | `float` | `260` | Alias for Height matching official Arc's `PlotHeight`. |
| `ShowDirectLabels` | `bool` | `true` | Draws each layer's name with a surface halo at its thickest stretch when >= 19 px thick. |
| `ShowFrame` | `bool?` | `null` | Controls whether the outer panel frame (border + padding + resting shadow) is rendered. Defaults to null: wraps automatically when Title or Description is set, otherwise renders frameless on `bg-surface` like official Arc. |
| `ShowLegend` | `bool` | `true` | Displays interactive square-swatch layer toggles above the plot with hover preview and click hide/show. |
| `ShowXAxis` | `bool` | `true` | Shows non-overlapping category labels beneath the plot (26 px row, newest label always visible). |
| `Title` | `string?` | `null` | Optional heading displayed above the legend and plot. |
| `Unit` | `string?` | `null` | Optional unit appended in the floating tooltip and screen-reader announcements (e.g. "tickets"). |
| `Width` | `float` | `0 (auto)` | Optional fixed plot width in logical pixels; 0 fills the container width responsively. |
| `HiddenSeries` | `IReadOnlyList<string>?` | `null` | Optional controlled hidden layer keys; hidden layers thin smoothly to zero while neighbors close over them. |
| `Labels` | `IReadOnlyList<string>?` | `null` | Category / time axis labels aligned with each index in Series. |
| `Series` | `IReadOnlyList<StreamSeries>` | `[]` | Layered numeric series (Key, Name, Values, optional Color) stacked along the horizontal axis. |
| `FormatValue` | `Func<double, string>?` | `null` | Optional custom value formatter for tooltip rows and announcements. |
| `OnActiveIndexChanged` | `Action<int?, string>?` | `null` | Invoked when the scrubbed time index or isolated layer key changes. |
| `OnHiddenSeriesChanged` | `Action<IReadOnlyList<string>>?` | `null` | Invoked when legend toggles change the set of hidden series keys. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveIndex` | `int?` | `not extracted` | Read-only active index state exposed by the component. |
| `ActiveSeriesKey` | `string?` | `not extracted` | Read-only active series key state exposed by the component. |
| `Announcement` | `string` | `not extracted` | Read-only announcement state exposed by the component. |
| `IsMotionRunning` | `bool` | `not extracted` | Read-only is motion running state exposed by the component. |

## Supporting types

### `StreamOffset` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Wiggle` | `0` | Minimizes layer slopes for a flowing stream (Byron & Wattenberg), leveled so it never tilts. |
| `Silhouette` | `1` | Centers the stack symmetrically around the horizontal midpoint. |
| `Zero` | `2` | Stacks upwards from a flat zero baseline in declaration order. |

### `StreamSeries` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Values` | `IReadOnlyList<double>` | `—` | Collection data supplied by the consuming application. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |

## Related

- [Animated counter](/arc/animated-counter): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](/arc/sparkline): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](/arc/bar-chart): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](/arc/line-chart): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](/arc/donut-chart): Segmented circular ring chart with centered metric summary and legend.

## Source

- `src/AwA.Arc.Charts/Charts/Streamgraph.cs`
- NuGet package: `AwAUI.Arc`
