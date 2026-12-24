---
title: "Realtime stream"
summary: "Live UIClock-driven rolling telemetry area chart with play/pause control and current/avg/peak readouts."
---

<Demo name="Service latency" />

## When to use

`RealtimeStream` — Live UIClock-driven rolling telemetry area chart with play/pause control and current/avg/peak readouts.

- Use when you need live UIClock-driven rolling telemetry area chart with play/pause control and current/avg/peak readouts.
- **Complex relational analysis**: visualize flows, hierarchies, multilateral links, and multi-axis comparisons with interactive isolation.
- **Live operational monitoring**: stream rolling metrics or animate rank changes smoothly with play/pause and scrub controls.
- **High-density tabular analysis**: sort, filter, edit, and export large structured datasets directly inside analytics views.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.AdvancedCharts` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.AdvancedCharts
```

```csharp
ArcTheme.Register();
AwA.Arc.AdvancedCharts.ArcAdvancedChartsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Queue depth with fixed scale

Official Arc QueueDepth demo: backed by an ObservableCollection<RealtimeStreamPoint> updating every 500 ms over a 60-second window with fixed Minimum = 0, Maximum = 500, backlog threshold at 420 jobs, and self-trimming collection history.

<Demo name="Queue depth with fixed scale" />

### Controlled pause & hover behavior

Official Arc ControlledPause demo: disables hover-pause (IsPauseOnHover = false) and binds IsPaused two-way to a Switch for incident review, logging every PausedChanged reason (Request, Keyboard) below the chart.

<Demo name="Controlled pause & hover behavior" />

### Multi-series SLA band & empty state

Compares p95 and p50 latency streams on a shared time axis with a target SLA band and alert threshold, alongside the resting empty state shown before the first reading arrives.

<Demo name="Multi-series SLA band & empty state" />

## Anatomy and states

Use RealtimeStream for continuously arriving telemetry (latency, queue depth, throughput, sensor streams) where operators need to watch motion at a glance, spot flagged anomalies, and freeze a window on hover or keyboard focus to inspect exact timestamps.

`RealtimeStream` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Official Arc Pro live scrolling telemetry chart: trails the newest reading by one interval so points slide smoothly in at 60fps via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds, eases its Y-axis smoothly, pops diamond overshoot markers & non-overlapping pill chips on anomalies, holds still under pointer/touch/keyboard to inspect exact readings while new ones queue, glides back to live on resume, and complies with Reduced/Off motion.
- Use RealtimeStream for continuously arriving telemetry (latency, queue depth, throughput, sensor streams) where operators need to watch motion at a glance, spot flagged anomalies, and freeze a window on hover or keyboard focus to inspect exact timestamps.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Official Arc Pro live scrolling telemetry chart: trails the newest reading by one interval so points slide smoothly in at 60fps via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds, eases its Y-axis smoothly, pops diamond overshoot markers & non-overlapping pill chips on anomalies, holds still under pointer/touch/keyboard to inspect exact readings while new ones queue, glides back to live on resume, and complies with Reduced/Off motion.
- Use RealtimeStream for continuously arriving telemetry (latency, queue depth, throughput, sensor streams) where operators need to watch motion at a glance, spot flagged anomalies, and freeze a window on hover or keyboard focus to inspect exact timestamps.
- **Semantic roles**: `group`.
- **ARIA attributes**: `aria-label`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |
| `Space` | Activates the focused control, toggles selection, or opens the menu. |

## Responsive and performance notes

- **Responsive**: Official Arc Pro live scrolling telemetry chart: trails the newest reading by one interval so points slide smoothly in at 60fps via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds, eases its Y-axis smoothly, pops diamond overshoot markers & non-overlapping pill chips on anomalies, holds still under pointer/touch/keyboard to inspect exact readings while new ones queue, glides back to live on resume, and complies with Reduced/Off motion.
- **Responsive**: Use RealtimeStream for continuously arriving telemetry (latency, queue depth, throughput, sensor streams) where operators need to watch motion at a glance, spot flagged anomalies, and freeze a window on hover or keyboard focus to inspect exact timestamps.
- **Performance**: Official Arc Pro live scrolling telemetry chart: trails the newest reading by one interval so points slide smoothly in at 60fps via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds, eases its Y-axis smoothly, pops diamond overshoot markers & non-overlapping pill chips on anomalies, holds still under pointer/touch/keyboard to inspect exact readings while new ones queue, glides back to live on resume, and complies with Reduced/Off motion.

## API reference

Public properties and callbacks on `RealtimeStream`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoStart` | `bool` | `true` | Legacy auto-start flag (default true). Setting false starts paused. |
| `Capacity` | `int` | `36` | Legacy initial sample count for built-in simulation. |
| `Description` | `string?` | `null` | Optional subtitle shown below Title. |
| `EmptyLabel` | `string` | `"Waiting for data"` | Message shown before the first reading. |
| `Frameless` | `bool` | `false` | Removes the outer card frame/padding for seamless embedding inside custom layouts (default false). |
| `Gutter` | `double` | `44` | Controls the gutter setting. |
| `Height` | `float?` | `null` | Legacy plot height in logical pixels; overrides PlotHeight when explicitly set (> 0). |
| `Interval` | `TimeSpan` | `TimeSpan` | The usual time between readings (default 1 second). The view trails the newest reading by this. |
| `IntervalMs` | `int?` | `null` | Legacy interval in milliseconds; overrides Interval when explicitly set (> 0). |
| `IsPauseOnHover` | `bool` | `true` | Holds the view still while the pointer is over the plot (default true). |
| `IsPaused` | `bool` | `false` | Holds the view still; readings that arrive meanwhile are kept (controllable two-way with IsPausedChanged). |
| `Label` | `string?` | `null` | What is measured, such as "Checkout latency"; shown above the value and names the chart for assistive technology. |
| `LineThickness` | `double` | `2` | Controls the line thickness setting. |
| `LiveLabel` | `string` | `"Live"` | Text of the status button while the view follows the feed. |
| `MarkerRadius` | `double` | `6` | Controls the marker radius setting. |
| `Maximum` | `double?` | `null` | Fixed upper end of the value axis (null: follow the data in view). |
| `Minimum` | `double?` | `null` | Fixed lower end of the value axis (null: follow the data in view). |
| `NarrowGutter` | `double` | `32` | Controls the narrow gutter setting. |
| `PauseOnHover` | `bool` | `true` | Legacy alias for IsPauseOnHover. |
| `PausedLabel` | `string` | `"Paused"` | Text of the status button while the view holds still. |
| `PlotHeight` | `double` | `200` | Height of the plot area in logical pixels excluding the 26px time axis. |
| `ShowStats` | `bool` | `true` | Shows the compact live Current / Average / Peak tabular readout strip beneath the plot (default true). |
| `SmoothCurve` | `bool` | `true` | Draws a Fritsch-Carlson monotone cubic spline (zero spike overshoot) or crisp straight polyline with min-max decimation. |
| `StrokeColor` | `Color?` | `null` | Optional explicit primary line color (defaults to `tokens.Series1`). |
| `Threshold` | `double?` | `null` | Optional horizontal alert threshold line; breaches tint the leading head dot in danger hue. |
| `ThresholdBandMax` | `double?` | `null` | Optional upper bound of a translucent target/healthy reference band. |
| `ThresholdBandMin` | `double?` | `null` | Optional lower bound of a translucent target/healthy reference band. |
| `ThresholdLabel` | `string?` | `null` | Optional pill label shown next to Threshold (e.g. "SLA 250 ms"). |
| `TimeAxisHeight` | `double` | `26` | Controls the time axis height setting. |
| `TimeLabelGap` | `double` | `28` | Controls the time label gap setting. |
| `Title` | `string?` | `null` | Legacy title alias (used when Label is not set). |
| `Unit` | `string` | `""` | Unit after each value, such as " ms" or "%". |
| `UseBuiltInFeed` | `bool?` | `null` | Controls the built-in simulated telemetry generator. Null (default) auto-enables simulation only when Points is null and no readings have been pushed via Append(DateTimeOffset, double, string?). Set to `false` to start empty ("Waiting for data") until readings arrive. |
| `WindowDuration` | `TimeSpan` | `TimeSpan` | How much time the plot shows (default 30 seconds). |
| `WindowMs` | `int?` | `null` | Legacy window duration in milliseconds; overrides WindowDuration when explicitly set (> 0). |
| `ExtraSeries` | `IReadOnlyList<RealtimeStreamSeries>?` | `null` | Optional secondary streams plotted behind the primary series and included in hover/keyboard tooltips. |
| `InitialSamples` | `IReadOnlyList<double>?` | `null` | Legacy initial sample list for built-in simulation. |
| `Points` | `IEnumerable<RealtimeStreamPoint>?` | `null` | Readings in ascending time. Watches INotifyCollectionChanged (e.g. ObservableCollection) and appends new items without reloading. |
| `Clock` | `Func<long>?` | `null` | Optional deterministic clock override (in ticks) for unit tests. |
| `IsPausedChanged` | `Action<bool>?` | `null` | Callback invoked when IsPaused changes via the status button or keyboard. |
| `OnPausedChanged` | `Action<RealtimeStreamPausedChangedEventArgs>?` | `null` | Optional delegate alias for PausedChanged for declarative object-initializer usage. |
| `SampleGenerator` | `Func<int, double>?` | `null` | Legacy custom sample generator for built-in simulation. |
| `SpokenSink` | `Action<string>?` | `null` | Sink for assistive technology announcements. |
| `TimeFormatter` | `Func<DateTimeOffset, string>?` | `null` | Formats times (default: HH:mm:ss, in the offset the readings carry). |
| `ValueFormatter` | `Func<double, string>?` | `null` | Formats values (default: grouped, one decimal at most, true minus sign, then Unit). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `AxisHigh` | `double` | `not extracted` | Read-only axis high state exposed by the component. |
| `AxisLow` | `double` | `not extracted` | Read-only axis low state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `CursorIndex` | `int` | `not extracted` | Index of the reading currently under the crosshair/keyboard cursor, or -1. |
| `DroppedCount` | `long` | `not extracted` | Read-only dropped count state exposed by the component. |
| `GeometryBuilds` | `int` | `not extracted` | Read-only geometry builds state exposed by the component. |
| `HeadTicks` | `long` | `not extracted` | Read-only head ticks state exposed by the component. |
| `IsEmpty` | `bool` | `not extracted` | Read-only is empty state exposed by the component. |
| `IsGliding` | `bool` | `not extracted` | Read-only is gliding state exposed by the component. |
| `IsHeld` | `bool` | `not extracted` | Read-only is held state exposed by the component. |
| `IsLoopRunning` | `bool` | `not extracted` | Read-only is loop running state exposed by the component. |
| `LastTicks` | `long` | `not extracted` | Read-only last ticks state exposed by the component. |
| `LeadingValue` | `double` | `not extracted` | The interpolated value of the line at the right edge of the plot. |
| `MarkerCount` | `int` | `not extracted` | Read-only marker count state exposed by the component. |
| `OffsetTicks` | `long` | `not extracted` | Read-only offset ticks state exposed by the component. |
| `PointCount` | `int` | `not extracted` | Read-only point count state exposed by the component. |
| `Spoken` | `string?` | `not extracted` | Read-only spoken state exposed by the component. |
| `Summary` | `string` | `not extracted` | The whole chart in words for assistive technology. |
| `TargetHigh` | `double` | `not extracted` | Read-only target high state exposed by the component. |
| `TargetLow` | `double` | `not extracted` | Read-only target low state exposed by the component. |
| `TimeStepSeconds` | `double` | `not extracted` | Read-only time step seconds state exposed by the component. |
| `TooltipOpacity` | `double` | `not extracted` | Read-only tooltip opacity state exposed by the component. |
| `VisibleRange` | `ValueTuple<int, int>` | `not extracted` | Read-only visible range state exposed by the component. |
| `WindowTicks` | `long` | `not extracted` | Read-only window ticks state exposed by the component. |

## Supporting types

### `RealtimeStreamHoldReason` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Request` | `0` | IsPaused changed: the status button, Space or Enter, or your own code. |
| `Pointer` | `1` | The pointer entered or left the plot, or a touch started or ended. |
| `Keyboard` | `2` | The keyboard moved into or out of the plot, or Escape was pressed. |

### `RealtimeStreamPausedChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsPaused` | `bool` | `—` | True when the view now holds still, for whatever reason; false when it follows the feed again. |
| `Reason` | `RealtimeStreamHoldReason` | `—` | What caused this change. |

### `RealtimeStreamPoint` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Time` | `DateTimeOffset` | `—` | When the reading was taken. Readings arrive in ascending time. |
| `Value` | `double` | `—` | The measured value. |
| `Anomaly` | `string?` | `—` | Set when your system flagged this reading: the text of its marker. The chart does not detect anomalies itself. |

### `RealtimeStreamSeries` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Points` | `IEnumerable<RealtimeStreamPoint>?` | `—` | Collection data supplied by the consuming application. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |

## Related

- [Sunburst](/arc/sunburst-chart): Hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting.
- [Sankey flow](/arc/sankey-flow): Cubic Bézier flow ribbon diagram with interactive node path tracing and flow volume readout.
- [Funnel chart](/arc/funnel-chart): Multi-stage conversion funnel with step-to-step retention percentages and overall conversion readout.
- [Radar chart](/arc/radar-chart): Multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle.
- [Race bar chart](/arc/race-bar-chart): Animated leaderboard bar race with smooth spring rank reordering, play/pause and period scrubbers.

## Source

- `src/AwA.Arc.AdvancedCharts/RealtimeStream.cs`
- NuGet package: `AwAUI.Arc.AdvancedCharts`
