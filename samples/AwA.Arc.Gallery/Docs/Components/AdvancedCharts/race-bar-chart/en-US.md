---
title: "Race bar chart"
summary: "Animated leaderboard bar race with smooth spring rank reordering, play/pause and period scrubbers."
---

<Demo name="Rooftop solar installations by district" />

## When to use

`RaceBarChart` — Animated leaderboard bar race with smooth spring rank reordering, play/pause and period scrubbers.

- Use when you need animated leaderboard bar race with smooth spring rank reordering, play/pause and period scrubbers.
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

### Rising and falling values

Official Arc RisingAndFalling demo: non-cumulative weekly radio show listeners across 10 weeks. Shows climb and fall freely through the top 6 cutoff while looping continuously; without Groups, every bar uses Series1.

<Demo name="Rising and falling values" />

### Controlled timeline

Official Arc ControlledTimeline demo: drive FrameIndex from external First / Previous / Next / Last quarter buttons while listening to FrameChanged to track the leader, with exact N0 bar values and compact axis ticks.

<Demo name="Controlled timeline" />

### Narrow layout & empty state

Below NarrowWidth (400 px), item labels automatically move inside the bars with luminance-checked dark/white contrast (and step past short bars), the period watermark shrinks one type step, and timeline endpoints hide. When items or frames are empty, EmptyLabel centers cleanly in the stage.

<Demo name="Narrow layout & empty state" />

## Anatomy and states

Use RaceBarChart when the story is who pulled ahead and when across 4 to 20 ordered periods (cumulative regional totals, rising/falling rankings, product leaderboards). Use BarChart for a single snapshot, LineChart to compare full trajectories simultaneously, Streamgraph for parts of a total over time, and DataGrid for exact lookup.

`RaceBarChart` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Animated leaderboard bar race with smooth spring rank reordering, play/pause and period scrubbers.
- Official Arc animated leaderboard bar chart race (`AwA.Arc.RaceBarChart` 1:1 port): continuous-time playback between periods, per-bar under-damped spring rank overtakes, smooth entering/exiting past the top-N cutoff, critically damped X-axis domain & crossfading nice ticks, large faded rolling period watermark behind the bars, crisp tabular value counters & category color legend, responsive narrow inside-bar labels with automatic luminance contrast, hover/keyboard row spotlight & floating 3-row tooltip, play/pause/replay/speed controls, self-drawn continuous period scrubber timeline, full keyboard navigation, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with ZERO per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Official Arc animated leaderboard bar chart race (`AwA.Arc.RaceBarChart` 1:1 port): continuous-time playback between periods, per-bar under-damped spring rank overtakes, smooth entering/exiting past the top-N cutoff, critically damped X-axis domain & crossfading nice ticks, large faded rolling period watermark behind the bars, crisp tabular value counters & category color legend, responsive narrow inside-bar labels with automatic luminance contrast, hover/keyboard row spotlight & floating 3-row tooltip, play/pause/replay/speed controls, self-drawn continuous period scrubber timeline, full keyboard navigation, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with ZERO per-frame DOM rebuilds.
- **Semantic roles**: `group`.
- **ARIA attributes**: `aria-description`, `aria-label`, `aria-roledescription`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`, `aria-valuetext`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `Space` | Activates the focused control, toggles selection, or opens the menu. |

## Responsive and performance notes

- **Responsive**: Official Arc animated leaderboard bar chart race (`AwA.Arc.RaceBarChart` 1:1 port): continuous-time playback between periods, per-bar under-damped spring rank overtakes, smooth entering/exiting past the top-N cutoff, critically damped X-axis domain & crossfading nice ticks, large faded rolling period watermark behind the bars, crisp tabular value counters & category color legend, responsive narrow inside-bar labels with automatic luminance contrast, hover/keyboard row spotlight & floating 3-row tooltip, play/pause/replay/speed controls, self-drawn continuous period scrubber timeline, full keyboard navigation, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with ZERO per-frame DOM rebuilds.
- **Performance**: Official Arc animated leaderboard bar chart race (`AwA.Arc.RaceBarChart` 1:1 port): continuous-time playback between periods, per-bar under-damped spring rank overtakes, smooth entering/exiting past the top-N cutoff, critically damped X-axis domain & crossfading nice ticks, large faded rolling period watermark behind the bars, crisp tabular value counters & category color legend, responsive narrow inside-bar labels with automatic luminance contrast, hover/keyboard row spotlight & floating 3-row tooltip, play/pause/replay/speed controls, self-drawn continuous period scrubber timeline, full keyboard navigation, and Reduced/Off motion compliance — rendered natively on AwAUI's DrawingSurface with ZERO per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `RaceBarChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `false` | Starts playing automatically under Full motion (legacy alias for IsAutoPlay). |
| `AxisHeight` | `double` | `26` | Controls the axis height setting. |
| `BarCount` | `int?` | `null` | How many bars are shown (official Arc property; wins over MaxBars when set). |
| `BarGap` | `double` | `6` | Controls the bar gap setting. |
| `BarHeight` | `double` | `28` | Controls the bar height setting. |
| `BarRadius` | `double` | `6` | Controls the bar radius setting. |
| `DefaultFrameIndex` | `int` | `0` | Initial period index for uncontrolled usage (default 0). |
| `Description` | `string?` | `null` | Optional subtitle/description rendered below Title. |
| `EmptyLabel` | `string` | `"No data yet"` | Centered placeholder message shown when Items or Frames are empty. |
| `FrameDuration` | `TimeSpan?` | `null` | Duration of one period while playing (official Arc property; wins over StepIntervalMs when set). |
| `FrameIndex` | `int?` | `null` | Controlled period index; changing it glides smoothly through intermediate values. |
| `Frameless` | `bool` | `false` | When true, omits the default card surface/border/padding frame for seamless embedding. |
| `HighlightId` | `string?` | `null` | Item id whose name and value are emphasized in bold foreground ink. |
| `IsAutoPlay` | `bool?` | `null` | Official Arc alias for AutoPlay; wins over AutoPlay when set. |
| `IsLooping` | `bool?` | `null` | Official Arc alias for Loop; wins over Loop when set. |
| `IsPlaying` | `bool?` | `null` | Controlled playback flag; starting on the last period replays from the first. |
| `Label` | `string?` | `null` | Accessible chart name describing what is being ranked. |
| `Loop` | `bool` | `false` | Restarts from the first period after a brief hold on the last (legacy alias for IsLooping). |
| `MaxBars` | `int` | `8` | How many bars are shown (legacy alias for BarCount, default 8). |
| `NameColumnWidth` | `double` | `132` | Controls the name column width setting. |
| `NarrowWidth` | `double` | `400` | Controls the narrow width setting. |
| `ShowSpeedControl` | `bool` | `false` | When true, displays a compact playback speed pill (0.5× / 1× / 1.5× / 2×) beside the timeline. |
| `SpeedMultiplier` | `double` | `1` | Playback speed multiplier (default 1.0; clamped to [0.25, 4.0]). |
| `StepIntervalMs` | `int` | `1400` | Milliseconds per period while playing (legacy alias for FrameDuration, default 1400). |
| `TickSpacing` | `double` | `84` | Controls the tick spacing setting. |
| `TimelineHeight` | `double` | `36` | Controls the timeline height setting. |
| `Title` | `string?` | `null` | Optional visible title rendered above the chart. |
| `Unit` | `string?` | `null` | Optional unit suffix appended when no custom formatter is set. |
| `Frames` | `IReadOnlyList<RaceBarFrame>` | `[]` | Ordered periods with PeriodLabel and values per item id. |
| `Groups` | `IReadOnlyList<RaceBarGroup>?` | `null` | Optional categories: first 4 take Series1..Series4 hues and show a legend. |
| `Items` | `IReadOnlyList<RaceBarItem>?` | `null` | Competitors (one per bar). When null, derived from Frames entries. |
| `FormatTick` | `Func<double, string>?` | `null` | Formats X-axis ticks (legacy alias for TickFormatter). |
| `FormatValue` | `Func<double, string>?` | `null` | Formats bar values and tooltip readouts (legacy alias for ValueFormatter). |
| `FrameChanged` | `Action<RaceBarFrameChangedEventArgs>?` | `null` | Raised whenever the period changes via playback, stepping, scrubbing, or controlled FrameIndex. |
| `OnFrameIndexChanged` | `Action<int>?` | `null` | Convenience callback raised with the new period index. |
| `OnPlayingChanged` | `Action<bool>?` | `null` | Convenience callback raised with the new playing state. |
| `PlayingChanged` | `Action<RaceBarPlayingChangedEventArgs>?` | `null` | Raised when playback starts or stops. |
| `TickFormatter` | `Func<double, string>?` | `null` | Formats X-axis ticks (official Arc property; falls back to value formatter). |
| `ValueFormatter` | `Func<double, string>?` | `null` | Formats bar values and tooltip readouts (official Arc property; default compact numbers). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `AccessibleName` | `string` | `not extracted` | Read-only accessible name state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `CurrentDomain` | `double` | `not extracted` | Read-only current domain state exposed by the component. |
| `CurrentFrameIndex` | `int` | `not extracted` | Read-only current frame index state exposed by the component. |
| `CurrentIsPlaying` | `bool` | `not extracted` | Read-only current is playing state exposed by the component. |
| `CurrentPeriod` | `string` | `not extracted` | Read-only current period state exposed by the component. |
| `CurrentPosition` | `double` | `not extracted` | Read-only current position state exposed by the component. |
| `CurrentThumb` | `double` | `not extracted` | Read-only current thumb state exposed by the component. |
| `CurrentTickStep` | `double` | `not extracted` | Read-only current tick step state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | Read-only is animating state exposed by the component. |
| `IsNarrow` | `bool` | `not extracted` | Read-only is narrow state exposed by the component. |
| `IsSettled` | `bool` | `not extracted` | Read-only is settled state exposed by the component. |
| `IsTooltipOpen` | `bool` | `not extracted` | Read-only is tooltip open state exposed by the component. |
| `LegendCount` | `int` | `not extracted` | Read-only legend count state exposed by the component. |
| `LiveText` | `string` | `not extracted` | Read-only live text state exposed by the component. |
| `ReadingItemId` | `string?` | `not extracted` | Read-only reading item id state exposed by the component. |
| `TickValues` | `IReadOnlyList<double>` | `not extracted` | Read-only tick values state exposed by the component. |
| `TimelineValueText` | `string` | `not extracted` | Read-only timeline value text state exposed by the component. |
| `TooltipLines` | `IReadOnlyList<string>` | `not extracted` | Read-only tooltip lines state exposed by the component. |
| `TooltipPresence` | `double` | `not extracted` | Read-only tooltip presence state exposed by the component. |

## Supporting types

### `RaceBarEntry` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identity, matched against entry/value ids in every frame. |
| `Label` | `string` | `—` | The name drawn beside or inside the bar. |
| `Value` | `double` | `—` | The value in this period. Negative values draw an empty bar; values that are not finite count as zero. |
| `Color` | `Color?` | `—` | Optional explicit override color for this competitor. |
| `Group` | `string?` | `—` | Id of the RaceBarGroup whose hue the bar takes, or null. |

### `RaceBarFrame` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PeriodLabel` | `string` | `—` | Text data supplied by the consuming application. |
| `Entries` | `IReadOnlyList<RaceBarEntry>` | `—` | Collection data supplied by the consuming application. |
| `Period` | `string` | `—` | The name of the period now shown. |

### `RaceBarFrameChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PreviousIndex` | `int` | `—` | The period shown before this change. |
| `Index` | `int` | `—` | The period now shown. |
| `Period` | `string` | `—` | The name of the period now shown. |
| `Leader` | `RaceBarItem?` | `—` | The item ranked first in that period, or null without items. |

### `RaceBarGroup` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identity, matched against entry/value ids in every frame. |
| `Label` | `string` | `—` | The name drawn beside or inside the bar. |
| `Color` | `Color?` | `—` | Optional explicit override color for this competitor. |

### `RaceBarItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identity, matched against entry/value ids in every frame. |
| `Label` | `string` | `—` | The name drawn beside or inside the bar. |
| `Group` | `string?` | `—` | Id of the RaceBarGroup whose hue the bar takes, or null. |
| `Color` | `Color?` | `—` | Optional explicit override color for this competitor. |

### `RaceBarPlayingChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsPlaying` | `bool` | `—` | Whether the timeline is now playing. |
| `Index` | `int` | `—` | The period now shown. |

## Related

- [Sunburst](/arc/sunburst-chart): Hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting.
- [Sankey flow](/arc/sankey-flow): Cubic Bézier flow ribbon diagram with interactive node path tracing and flow volume readout.
- [Funnel chart](/arc/funnel-chart): Multi-stage conversion funnel with step-to-step retention percentages and overall conversion readout.
- [Radar chart](/arc/radar-chart): Multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle.
- [Realtime stream](/arc/realtime-stream): Live UIClock-driven rolling telemetry area chart with play/pause control and current/avg/peak readouts.

## Source

- `src/AwA.Arc.AdvancedCharts/RaceBarChart.cs`
- NuGet package: `AwAUI.Arc.AdvancedCharts`
