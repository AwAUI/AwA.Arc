---
title: "Sparkline"
summary: "Compact inline vector polyline with translucent area wash and accent end dot."
---

<Demo name="Interactive KPI sparklines" />

## When to use

`Sparkline` — Compact inline vector polyline with translucent area wash and accent end dot.

- Use when you need compact inline vector polyline with translucent area wash and accent end dot.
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

### Reference target, extrema & tooltip pill

Combine a dashed reference threshold with Min/Max highlights and an inline floating scrub tooltip for SLA or latency sparklines without a caption header.

<Demo name="Reference target, extrema & tooltip pill" />

### Dense table sparklines

Turn off IsInteractive in dense tables and watchlists to drop tab stops and pointer overhead while keeping cached VectorPath curves and zero idle timers.

<Demo name="Dense table sparklines" />

## Anatomy and states

Place a Sparkline beside its current KPI reading so direction and magnitude read at a glance. Use Label/Value/Change for interactive KPI cards, add ReferenceValue and ShowMinMax for SLA telemetry, and disable IsInteractive in high-density data tables.

`Sparkline` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Features Fritsch–Carlson monotone-cubic / linear / step interpolation, translucent vertical gradient area wash, crisp baseline and optional dashed reference line, optional min/max highlights, glowing end-dot / scrub handle, 840 ms pen-stroke mount reveal, 161-point shared-grid spring morphing on data updates, interactive pointer & keyboard scrubbing with dimmed future trail, optional rolling caption / floating tooltip pill, Light/Dark OKLCH tokens, and full ArcMotionLevel compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Features Fritsch–Carlson monotone-cubic / linear / step interpolation, translucent vertical gradient area wash, crisp baseline and optional dashed reference line, optional min/max highlights, glowing end-dot / scrub handle, 840 ms pen-stroke mount reveal, 161-point shared-grid spring morphing on data updates, interactive pointer & keyboard scrubbing with dimmed future trail, optional rolling caption / floating tooltip pill, Light/Dark OKLCH tokens, and full ArcMotionLevel compliance.
- **ARIA attributes**: `aria-label`, `aria-valuetext`.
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

- **Responsive**: Features Fritsch–Carlson monotone-cubic / linear / step interpolation, translucent vertical gradient area wash, crisp baseline and optional dashed reference line, optional min/max highlights, glowing end-dot / scrub handle, 840 ms pen-stroke mount reveal, 161-point shared-grid spring morphing on data updates, interactive pointer & keyboard scrubbing with dimmed future trail, optional rolling caption / floating tooltip pill, Light/Dark OKLCH tokens, and full ArcMotionLevel compliance.
- **Performance**: Arc's sparkline: a compact inline trend chart for KPI cards, metric blocks, and table rows, reproducing AwA.Arc's `Sparkline` 1:1 on a retained DrawingSurface with zero per-frame DOM rebuilds and cached VectorPath curves/areas.

## API reference

Public properties and callbacks on `Sparkline`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AnimateOnMount` | `bool` | `false` | Plays the 840 ms pen-stroke left-to-right draw-on reveal on mount under Full motion. |
| `Change` | `string?` | `null` | Optional aside at rest (e.g. "+4.1%") in the tone color; rolls to the point label while scrubbing. |
| `Color` | `Color?` | `null` | Alias for StrokeColor for ergonomic inline styling. |
| `Curve` | `ChartCurve` | `Smooth` | Interpolation mode: Smooth (Fritsch–Carlson monotone cubic), Linear, or Step. |
| `Height` | `float` | `36` | Plot height in logical pixels (official Arc card sparkline uses 52). |
| `IsInteractive` | `bool` | `true` | Enables pointer and keyboard scrubbing; disable in dense tables to remove tab stop and pointer handling. |
| `Label` | `string?` | `null` | Optional caption label (e.g. "Revenue") shown above the plot on the left. |
| `ReferenceColor` | `Color?` | `null` | Optional color override for the dashed reference line. |
| `ReferenceLabel` | `string?` | `null` | Optional compact label shown beside ReferenceValue. |
| `ReferenceValue` | `double?` | `null` | Optional horizontal dashed reference / target value plotted across the sparkline. |
| `ShowArea` | `bool` | `true` | Draws a translucent vertical gradient area wash beneath the curve. |
| `ShowBaseline` | `bool` | `true` | Draws the 1 px hairline baseline along the bottom of the plot. |
| `ShowEndDot` | `bool` | `true` | Draws a crisp glowing end dot at the latest point (expands into the scrub handle while scrubbing). |
| `ShowMinMax` | `bool` | `false` | Highlights minimum and maximum extrema points along the curve. |
| `ShowTooltip` | `bool` | `false` | Shows a compact floating value pill above the scrub handle while scrubbing. |
| `StrokeColor` | `Color?` | `null` | Optional explicit stroke/accent override color; takes precedence over Tone. |
| `StrokeWidth` | `float` | `2.5` | Line stroke width in logical pixels. |
| `Tone` | `ChartTone` | `Accent` | Semantic tone (Accent, Success, Warning, Danger) for the stroke, area wash, dot, and resting change. |
| `Value` | `string?` | `null` | Optional headline at rest (e.g. "$48.2K"); rolls to the scrubbed point value while scrubbing. |
| `Width` | `float` | `140` | Fixed width in logical pixels; set to 0 for responsive container width. |
| `YMaximum` | `double?` | `null` | Optional fixed maximum bound for vertical normalization. |
| `YMinimum` | `double?` | `null` | Optional fixed minimum bound for vertical normalization. |
| `PointLabels` | `IReadOnlyList<string>?` | `null` | Optional per-point labels (e.g. dates) shown in the aside or tooltip while scrubbing. |
| `Values` | `IReadOnlyList<double>` | `[]` | Ordered numeric points plotted along the horizontal axis. |
| `FormatValue` | `Func<double, string>?` | `null` | Custom numeric formatter for scrubbed values (defaults to #,##0.###). |
| `OnActiveIndexChanged` | `Action<int?>?` | `null` | Invoked when the active scrubbed point index changes (null when released). |
| `OnScrubChanged` | `Action<int?, double?>?` | `null` | Invoked with the active point index and numeric value during scrubbing (both null when released). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveIndex` | `int?` | `not extracted` | Read-only active index state exposed by the component. |
| `ActiveValue` | `double?` | `not extracted` | Read-only active value state exposed by the component. |
| `Announcement` | `string` | `not extracted` | Read-only announcement state exposed by the component. |
| `IsMotionRunning` | `bool` | `not extracted` | Read-only is motion running state exposed by the component. |

## Supporting types

### `ChartCurve` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Smooth` | `0` | Smooth Fritsch–Carlson monotone cubic curve that never overshoots data extrema (Arc default). |
| `Linear` | `1` | Crisp straight polyline segments connecting consecutive points. |
| `Step` | `2` | Horizontal-then-vertical step curve holding each value until the next index. |

### `ChartTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Accent` | `0` | Theme accent color (default). |
| `Success` | `1` | Positive / healthy semantic tone (Success). |
| `Warning` | `2` | Caution / elevated semantic tone (Warning). |
| `Danger` | `3` | Alert / negative semantic tone (Danger). |

## Related

- [Animated counter](/arc/animated-counter): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Bar chart](/arc/bar-chart): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](/arc/line-chart): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](/arc/donut-chart): Segmented circular ring chart with centered metric summary and legend.
- [Gauge](/arc/gauge): 220-degree radial arc gauge with smooth track and centered value readout.

## Source

- `src/AwA.Arc.Charts/Charts/Sparkline.cs`
- NuGet package: `AwAUI.Arc`
