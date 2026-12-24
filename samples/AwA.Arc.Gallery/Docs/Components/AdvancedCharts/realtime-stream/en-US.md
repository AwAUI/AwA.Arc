---
title: "Realtime stream"
summary: "Live UIClock-driven rolling telemetry area chart with play/pause control and current/avg/peak readouts."
---

<Demo name="Service latency" />

## When to use

`RealtimeStream` renders continuously arriving telemetry as readings stream in. The newest sample enters from the right, the curve scrolls smoothly left trailing one `Interval` behind the latest timestamp, and operators can pause at any moment—or simply hover or focus—to inspect exact timestamps and flagged anomalies while incoming points continue buffering in the background.

- **Service latency and health**: Monitor checkout API p95 latency, error rate, or throughput alongside deploys and retry bursts flagged with `RealtimeStreamPoint.Anomaly`.
- **Job queues and worker pools**: Track current queue depth on a fixed `Minimum` / `Maximum` scale with a horizontal `Threshold` alert line (`"Backlog 420"`) so vertical height carries consistent meaning all day.
- **Sensor and telemetry streams**: Plot temperature, pressure, or moisture readings arriving every second with a live `Current` / `Average` / `Peak` readout strip (`ShowStats`).
- **Multi-stream SLA comparison**: Layer secondary `ExtraSeries` behind the primary line and highlight a healthy target zone with `ThresholdBandMin` / `ThresholdBandMax`.

## When not to use

- **Completed historical datasets to explore and compare**: use [Line chart](/arc/line-chart).
- **Long dense series requiring range brushing and zoom**: use [Brush chart](/arc/brush-chart).
- **Compact inline trends inside a table cell or metric card**: use [Sparkline](/arc/sparkline).
- **A single current scalar without a time trajectory**: use [Gauge](/arc/gauge) or [Animated counter](/arc/animated-counter).

## Usage

Install `AwAUI.Arc.AdvancedCharts` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc.AdvancedCharts
```

```csharp
ArcTheme.Register();
AwA.Arc.AdvancedCharts.ArcAdvancedChartsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.AdvancedCharts

<RealtimeStream Label="Larkspur checkout API, p95 latency"
                Unit=" ms"
                WindowDuration="@_window"
                Interval="@_interval"
                Threshold="250"
                ThresholdLabel="SLA 250 ms"
                Points="@_points"
                IsPaused="@_isPaused"
                IsPausedChanged="@HandlePausedChanged"
                ShowStats="true" />
```

### Imperative C# usage

```csharp
var stream = new RealtimeStream
{
    Label = "Thumbnail render queue",
    Unit = " jobs",
    Minimum = 0,
    Maximum = 500,
    Threshold = 420,
    ThresholdLabel = "Backlog 420",
    WindowDuration = TimeSpan.FromSeconds(60),
    Interval = TimeSpan.FromMilliseconds(500),
    PlotHeight = 160,
    Points = queuePoints,
    OnPausedChanged = e => LogHoldState(e.IsPaused, e.Reason),
};

// Push individual readings without allocating collections:
stream.Append(DateTimeOffset.UtcNow, 184);
stream.Append(DateTimeOffset.UtcNow.AddMilliseconds(500), 438, "Retry burst");
```

## Examples

### Queue depth with fixed scale

Back `Points` with an `ObservableCollection<RealtimeStreamPoint>` updating every 500 ms over a 60-second window, with fixed `Minimum = 0`, `Maximum = 500`, and a `Threshold` at `420` jobs.

<Demo name="Queue depth with fixed scale" />

### Controlled pause & hover behavior

Set `IsPauseOnHover = false` when the plot sits under a working cursor or wall display, and bind `IsPaused` / `IsPausedChanged` two-way to a [Switch](/arc/switch) while observing `OnPausedChanged` (`Request`, `Pointer`, or `Keyboard`).

<Demo name="Controlled pause & hover behavior" />

### Multi-series SLA band & empty state

Compare primary and secondary `ExtraSeries` streams against a translucent `ThresholdBandMin` / `ThresholdBandMax` SLA region, or set `UseBuiltInFeed = false` to display a calm `EmptyLabel` (`"Waiting for data"`) until the first reading arrives.

<Demo name="Multi-series SLA band & empty state" />

## Anatomy and states

### Anatomy

1. **Header & live readout**: Displays `Label`, the leading value in rolling digits (or formatted text when `ValueFormatter` is set) plus `Unit`, and the live status toggle button (`LiveLabel` / `PausedLabel`).
2. **Plot area & area fill**: Renders either a Fritsch-Carlson monotone cubic spline (`SmoothCurve = true`, preventing spike overshoot) or a min-max decimated polyline, plus optional `ExtraSeries`, `ThresholdBandMin`/`Max`, and `Threshold` reference line.
3. **Time & value axes**: Dynamic or fixed (`Minimum` / `Maximum`) y-axis gridlines and scrolling `TimeFormatter` labels (`HH:mm:ss` by default) that thin automatically at narrow widths.
4. **Anomaly markers & tooltip**: Readings with a non-empty `Anomaly` string draw a diamond marker and non-overlapping pill chip; hovering or keyboard-stepping opens a crosshair tooltip with exact timestamp, value, and anomaly note.
5. **Stats strip (`ShowStats`)**: Displays compact `Current`, `Average`, and `Peak` tabular readouts beneath the plot.

### Feeding data & holding state

- Call `Append(DateTimeOffset time, double value, string? anomaly = null)` for zero-allocation updates, or bind `Points` to an `ObservableCollection<RealtimeStreamPoint>`. Readings older than the newest sample or non-finite values are ignored; history beyond two windows is pruned automatically at live steady state.
- Set `UseBuiltInFeed = false` when waiting on real network telemetry so the chart renders `EmptyLabel` instead of the built-in demo wave.
- Hovering (`IsPauseOnHover = true`), touching, focusing with the keyboard, or setting `IsPaused = true` holds the viewport steady (`IsHeld = true`) while continuing to record arriving points.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

### Best practices

- Set `Interval` close to your actual telemetry cadence so the leading dot advances continuously rather than stalling between samples.
- Fix `Minimum` and `Maximum` when absolute capacity matters (such as `0..100%` or queue depth); leave them `null` when relative waveform shape matters more.
- Reserve `Anomaly` tags for actionable incidents—too many overlapping chips defeat visual scannability.

## Motion

- **Continuous 60 fps scroll**: `UIClock` translates cached geometry smoothly at display refresh while easing y-axis range changes and rolling header digits—executing directly on `DrawingSurface` with zero per-frame DOM rebuilds.
- **Resuming to live**: Releasing hover, focus, or `IsPaused` glides the viewport smoothly back to the live edge.
- Honors `ArcThemeManager.MotionLevel`: **Full** scrolls continuously with easing and overshoot markers; **Reduced** and **Off** redraw in place as each new reading arrives.

## Accessibility and keyboard

- **Semantic roles**: The plot exposes `role="group"` with `aria-label` set from `Label` and `Summary`; the Live/Paused control exposes `aria-pressed` and its current action label.
- **Announcements**: Newly arriving `Anomaly` readings announce once politely via `Spoken` / `SpokenSink`; non-color cues pair diamond markers and text pills with the status dot/pause icon.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Focuses the plot (holding the stream and reading the newest visible point) or moves to the Live/Paused toggle button. |
| `ArrowLeft` / `ArrowRight` | Steps to the previous or next recorded sample in the viewport. |
| `PageUp` / `PageDown` | Jumps ten samples backward or forward. |
| `Home` / `End` | Jumps to the oldest or newest visible sample. |
| `Space` or `Enter` | Toggles pause/resume on the stream or status button. |
| `Escape` | Clears the cursor reading and resumes live tracking. |

## API reference

Public properties and callbacks on `RealtimeStream`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoStart` | `bool` | `true` | Legacy auto-start flag; setting `false` starts paused. |
| `Capacity` | `int` | `36` | Legacy initial sample count for built-in simulation. |
| `Description` | `string?` | `null` | Optional subtitle rendered below `Title`. |
| `EmptyLabel` | `string` | `"Waiting for data"` | Centered message shown before the first reading arrives. |
| `Frameless` | `bool` | `false` | Removes outer card frame and padding for seamless embedding. |
| `Gutter` | `double` | `44` | Left y-axis label gutter width in wide layouts. |
| `Height` | `float?` | `null` | Legacy plot height in logical pixels; overrides `PlotHeight` when `> 0`. |
| `Interval` | `TimeSpan` | `1 s` | Expected time between readings; the viewport trails the newest reading by this duration. |
| `IntervalMs` | `int?` | `null` | Legacy interval in milliseconds; overrides `Interval` when `> 0`. |
| `IsPauseOnHover` | `bool` | `true` | Holds the viewport steady while the pointer rests over the plot. |
| `IsPaused` | `bool` | `false` | Holds the viewport steady while new readings continue buffering. |
| `Label` | `string?` | `null` | Measure name displayed above the readout and announced to assistive technology. |
| `LineThickness` | `double` | `2` | Stroke thickness in pixels for the primary telemetry curve. |
| `LiveLabel` | `string` | `"Live"` | Text shown on the status button while following the live stream. |
| `MarkerRadius` | `double` | `6` | Radius in pixels of anomaly diamond markers. |
| `Maximum` | `double?` | `null` | Fixed upper bound of the value axis (`null` tracks visible data). |
| `Minimum` | `double?` | `null` | Fixed lower bound of the value axis (`null` tracks visible data). |
| `NarrowGutter` | `double` | `32` | Left y-axis gutter width in narrow (`<420 px`) layouts. |
| `PauseOnHover` | `bool` | `true` | Legacy alias for `IsPauseOnHover`. |
| `PausedLabel` | `string` | `"Paused"` | Text shown on the status button while held still. |
| `PlotHeight` | `double` | `200` | Height of the plot area in logical pixels excluding the 26 px time axis. |
| `ShowStats` | `bool` | `true` | Shows the compact `Current` / `Average` / `Peak` readout strip beneath the plot. |
| `SmoothCurve` | `bool` | `true` | Draws a Fritsch-Carlson monotone cubic spline (`true`) or crisp decimated polyline (`false`). |
| `StrokeColor` | `Color?` | `null` | Optional explicit primary line color (defaults to `Series1`). |
| `Threshold` | `double?` | `null` | Optional horizontal alert threshold line; breaches tint the leading dot in danger hue. |
| `ThresholdBandMax` | `double?` | `null` | Optional upper bound of a translucent target/healthy reference band. |
| `ThresholdBandMin` | `double?` | `null` | Optional lower bound of a translucent target/healthy reference band. |
| `ThresholdLabel` | `string?` | `null` | Optional pill label shown next to `Threshold` (e.g. `"SLA 250 ms"`). |
| `TimeAxisHeight` | `double` | `26` | Height in pixels reserved below the plot for scrolling time ticks. |
| `TimeLabelGap` | `double` | `28` | Minimum horizontal spacing in pixels between time-axis labels. |
| `Title` | `string?` | `null` | Legacy title alias used when `Label` is not set. |
| `Unit` | `string` | `""` | Unit suffix appended after values, such as `" ms"` or `"%"`. |
| `UseBuiltInFeed` | `bool?` | `null` | Enables built-in simulation when `Points` is `null` and nothing has been appended; set `false` to wait empty. |
| `WindowDuration` | `TimeSpan` | `30 s` | Time span visible across the horizontal plot window. |
| `WindowMs` | `int?` | `null` | Legacy window duration in milliseconds; overrides `WindowDuration` when `> 0`. |
| `ExtraSeries` | `IReadOnlyList<RealtimeStreamSeries>?` | `null` | Optional secondary streams plotted behind the primary series and shown in tooltips. |
| `InitialSamples` | `IReadOnlyList<double>?` | `null` | Legacy initial sample list for built-in simulation. |
| `Points` | `IEnumerable<RealtimeStreamPoint>?` | `null` | Readings in ascending time; watches `INotifyCollectionChanged` to append new items incrementally. |
| `Clock` | `Func<long>?` | `null` | Optional deterministic clock override (in ticks) for unit tests. |
| `IsPausedChanged` | `Action<bool>?` | `null` | Callback invoked when `IsPaused` changes via the status button or keyboard. |
| `OnPausedChanged` | `Action<RealtimeStreamPausedChangedEventArgs>?` | `null` | Raised whenever hold state changes with `(IsPaused, Reason)`. |
| `SampleGenerator` | `Func<int, double>?` | `null` | Legacy custom sample generator for built-in simulation. |
| `SpokenSink` | `Action<string>?` | `null` | Optional sink receiving assistive technology live-region strings. |
| `TimeFormatter` | `Func<DateTimeOffset, string>?` | `null` | Custom time-axis formatter (defaults to `HH:mm:ss`). |
| `ValueFormatter` | `Func<double, string>?` | `null` | Custom value formatter (disables rolling digits in favor of formatted text). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `AxisHigh` | `double` | `0` | Read-only current eased upper y-axis bound. |
| `AxisLow` | `double` | `0` | Read-only current eased lower y-axis bound. |
| `BuildCount` | `int` | `0` | Read-only count of `Build()` invocations for diagnostics. |
| `CursorIndex` | `int` | `-1` | Read-only index of the sample under the crosshair/keyboard cursor (`-1` when none). |
| `DroppedCount` | `long` | `0` | Read-only count of out-of-order or non-finite samples ignored. |
| `GeometryBuilds` | `int` | `0` | Read-only count of curve geometry rebuilds. |
| `HeadTicks` | `long` | `0` | Read-only current viewport right-edge timestamp in ticks. |
| `IsEmpty` | `bool` | `true` | Read-only flag indicating whether zero samples have arrived. |
| `IsGliding` | `bool` | `false` | Read-only flag indicating whether the viewport is gliding back to live after resume. |
| `IsHeld` | `bool` | `false` | Read-only flag indicating whether the viewport is paused by request, pointer, or keyboard. |
| `IsLoopRunning` | `bool` | `false` | Read-only flag indicating whether the `UIClock` scroll loop is active. |
| `LastTicks` | `long` | `0` | Read-only timestamp in ticks of the newest recorded sample. |
| `LeadingValue` | `double` | `0` | Read-only interpolated value at the leading right edge of the curve. |
| `MarkerCount` | `int` | `0` | Read-only number of anomaly markers currently inside the visible window. |
| `OffsetTicks` | `long` | `0` | Read-only lag offset in ticks when held behind the live edge. |
| `PointCount` | `int` | `0` | Read-only count of retained samples in the stream buffer. |
| `Spoken` | `string?` | `null` | Read-only latest live-region announcement text. |
| `Summary` | `string` | `""` | Read-only accessible summary of the stream and visible stats. |
| `TargetHigh` | `double` | `0` | Read-only target upper y-axis bound before easing. |
| `TargetLow` | `double` | `0` | Read-only target lower y-axis bound before easing. |
| `TimeStepSeconds` | `double` | `0` | Read-only computed time-axis tick interval in seconds. |
| `TooltipOpacity` | `double` | `0` | Read-only normalized tooltip fade progress (`0..1`). |
| `VisibleRange` | `(int, int)` | `(0, 0)` | Read-only inclusive/exclusive sample index slice currently visible in the window. |
| `WindowTicks` | `long` | `0` | Read-only visible time window duration in ticks. |

## Supporting types

### `RealtimeStreamHoldReason` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Request` | `0` | `IsPaused` changed via the status button, `Space`/`Enter`, or code. |
| `Pointer` | `1` | The pointer entered or left the plot (`IsPauseOnHover`), or a touch started/ended. |
| `Keyboard` | `2` | Keyboard focus entered or left the plot, or `Escape` resumed live tracking. |

### `RealtimeStreamPausedChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsPaused` | `bool` | `false` | `true` when the viewport is held still; `false` when following the live feed. |
| `Reason` | `RealtimeStreamHoldReason` | `Request` | Source trigger that caused the hold state change. |

### `RealtimeStreamPoint` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Time` | `DateTimeOffset` | `—` | Timestamp when the reading was recorded (arriving in ascending order). |
| `Value` | `double` | `0` | Measured numeric value. |
| `Anomaly` | `string?` | `null` | Optional anomaly label flagged by your system; draws a diamond marker and pill chip. |

### `RealtimeStreamSeries` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Unique series identifier for secondary streams. |
| `Label` | `string` | `—` | Display name shown in comparative tooltips. |
| `Points` | `IEnumerable<RealtimeStreamPoint>?` | `null` | Time-ordered readings for this secondary stream. |
| `Color` | `Color?` | `null` | Optional explicit stroke color overriding the default secondary series hue. |

## Related

- [Line chart](/arc/line-chart): Complete historical time-series comparison across multiple curves.
- [Brush chart](/arc/brush-chart): Dense historical series with interactive range zoom scrubbing.
- [Sparkline](/arc/sparkline): Minimal inline trend line for tables and KPI cards.
- [Gauge](/arc/gauge): Single current scalar value relative to min/max thresholds.
- [Animated counter](/arc/animated-counter): Rolling numeric readout without a chart axis.

## Source

- `src/AwA.Arc.AdvancedCharts/RealtimeStream.cs`
- NuGet package: `AwAUI.Arc.AdvancedCharts`
