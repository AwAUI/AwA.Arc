---
title: "Race bar chart"
summary: "Animated leaderboard bar race with smooth spring rank reordering, play/pause and period scrubbers."
---

<Demo name="Rooftop solar installations by district" />

## When to use

`RaceBarChart` tells the story of who pulled ahead and when across ordered time periods. Each period computes a fresh ranking, interpolating bar lengths continuously while overtaking rows glide past each other on under-damped springs—turning a sequence of static tables into an immediate narrative with play/pause, speed controls, and a continuous period scrubber.

- **Cumulative regional adoption or sales totals**: Track which districts or markets pull ahead over 6–12 months (`HighlightId` can emphasize a focal item in bold foreground ink).
- **Rising and falling leaderboards**: Follow non-cumulative weekly metrics (such as radio show listeners or active contributors) as competitors enter and exit the top `BarCount` cutoff.
- **Product or repository milestones**: Pair `Groups` (up to 4 colored categories in a legend) with continuous-time playback or external `FrameIndex` buttons (`First` / `Previous` / `Next` / `Last`).
- **Editorial data stories and annual reviews**: Let readers watch a race play through or scrub manually across discrete quarters.

## When not to use

- **A single snapshot ranking at one point in time**: use [Bar chart](/arc/bar-chart) so viewers compare values without waiting.
- **Exact multi-column lookups**: use [Table](/arc/table) or [Data grid](/arc/data-grid) when users need static numbers across every period at once.
- **Simultaneous full trajectories for every competitor**: use [Line chart](/arc/line-chart) when comparing slopes across all periods matters more than rank changes.
- **Parts of one whole evolving over time**: use [Streamgraph](/arc/streamgraph).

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

<RaceBarChart Label="Rooftop solar installations by district, cumulative"
              BarCount="8"
              HighlightId="larkfield"
              IsAutoPlay="true"
              IsLooping="true"
              ShowSpeedControl="true"
              Groups="@_groups"
              Items="@_items"
              Frames="@_frames"
              FrameChanged="@HandleFrameChanged" />
```

### Imperative C# usage

```csharp
var chart = new RaceBarChart
{
    Label = "Rooftop solar installations by district, cumulative",
    BarCount = 8,
    HighlightId = "larkfield",
    IsAutoPlay = false,
    IsLooping = true,
    FrameDuration = TimeSpan.FromMilliseconds(1200),
    ShowSpeedControl = true,
    Groups =
    [
        new RaceBarGroup("north", "North coast"),
        new RaceBarGroup("inland", "Inland"),
    ],
    Items =
    [
        new RaceBarItem("larkfield", "Larkfield", "inland"),
        new RaceBarItem("marrow", "Marrow Bay", "north"),
    ],
    Frames =
    [
        new RaceBarFrame("Jan", new Dictionary<string, double> { ["larkfield"] = 20, ["marrow"] = 120 }),
        new RaceBarFrame("Feb", new Dictionary<string, double> { ["larkfield"] = 50, ["marrow"] = 260 }),
    ],
    ValueFormatter = v => v.ToString("N0"),
    FrameChanged = e => UpdateLeaderBadge(e.Period, e.Leader),
};
```

## Examples

### Rising and falling values

Frames do not have to be cumulative: raw weekly values let items climb and fall freely through the top-`BarCount` cutoff while looping continuously. Without `Groups`, every bar uses `Series1`.

<Demo name="Rising and falling values" />

### Controlled timeline

Drive `FrameIndex` externally from First / Previous / Next / Last buttons while listening to `FrameChanged` to track the period leader, paired with custom `ValueFormatter` and `TickFormatter`.

<Demo name="Controlled timeline" />

### Narrow layout & empty state

Below `NarrowWidth` (`400 px`), item labels automatically move inside the bars with luminance-checked dark/white contrast (stepping past short bars), the period watermark shrinks one type step, and timeline endpoints hide. When `Items` or `Frames` are empty, `EmptyLabel` centers cleanly in the stage.

<Demo name="Narrow layout & empty state" />

## Anatomy and states

### Anatomy

1. **Category legend**: Appears above the axis when `Groups` is provided (first 4 groups map to `Series1..4`).
2. **Value axis & dynamic nice ticks**: Critically damped domain scaling with crossfading gridlines and ticks spaced roughly every `TickSpacing` (`84 px`).
3. **Spring-ranked bars**: `BarHeight` (`28 px`) rows separated by `BarGap` (`6 px`), showing item labels and tabular animated value counters; `HighlightId` emphasizes the focal competitor in bold foreground ink.
4. **Rolling period watermark**: Large muted period label positioned behind the lower-right bars.
5. **Playback & timeline scrubber**: Self-drawn continuous period scrubber (`TimelineHeight = 36 px`) paired with a Play/Pause/Replay button and optional `ShowSpeedControl` pill (`0.5×` / `1×` / `1.5×` / `2×`).
6. **Spotlight tooltip**: Hovering or stepping through rows dims non-active bars and floats a 3-row tooltip showing item name, period, formatted value, and rank.

### Imperative playback & data rules

- Use `Play()`, `Pause()`, and `Replay()` for imperative playback control, or bind `FrameIndex` and `IsPlaying`.
- Equal values preserve the order of `Items` so ties never flicker and scrubbing backward reproduces the exact same ranking. Non-finite values count as `0`, and negative values draw an empty bar.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

### Best practices

- Keep `BarCount` (`MaxBars`) between 5 and 12 bars so viewers can follow rank swaps without visual overload.
- Use short, uniform `Period` / `PeriodLabel` strings (such as `"Mar"` or `"Q2 2026"`) because they render as a large background watermark.
- Keep `FrameDuration` (`StepIntervalMs`) at or above `600–1000 ms` so tabular counters and rank overtakes stay readable.

## Motion

- **Per-bar spring overtakes**: Bar lengths interpolate continuously between periods while vertical rank changes animate on under-damped springs, preserving velocity when `FrameIndex` changes mid-flight.
- **Critically damped domain & scrubber**: The x-axis domain, tick crossfades, and scrubber thumb glide smoothly on `UIClock`-driven `DrawingSurface` paints with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays continuous interpolation and spring overtakes; **Reduced** steps period-by-period without continuous autoplay on reveal; **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: The chart surface exposes `role="group"` with `aria-label` (`AccessibleName`), `aria-description`, and live text updates (`LiveText`).
- **Timeline slider**: The scrubber exposes `aria-roledescription`, `aria-valuemin`, `aria-valuemax`, `aria-valuenow`, and `aria-valuetext` (`TimelineValueText`).
- Every bar prints both its name and formatted value, ensuring rank and magnitude never rely on color alone.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between the chart plot, playback button, speed control (when enabled), and timeline scrubber. |
| `Space` or `Enter` | Plays or pauses playback (replays from frame `0` when on the last period). |
| `ArrowLeft` / `ArrowRight` | Steps backward or forward by one period and pauses active playback. |
| `ArrowUp` / `ArrowDown` | Moves the reading spotlight up or down through ranked bars and opens the tooltip. |
| `Home` / `End` | Jumps to the first or last period frame. |
| `Escape` | Clears the active bar spotlight and tooltip. |

## API reference

Public properties and callbacks on `RaceBarChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `false` | Legacy alias for `IsAutoPlay`. |
| `AxisHeight` | `double` | `26` | Reserved height in pixels for the top value axis and tick labels. |
| `BarCount` | `int?` | `null` | Maximum number of ranked bars displayed (takes precedence over `MaxBars`). |
| `BarGap` | `double` | `6` | Vertical gap in pixels between neighbouring bars. |
| `BarHeight` | `double` | `28` | Height in pixels of each ranked bar. |
| `BarRadius` | `double` | `6` | Corner radius in pixels of each bar. |
| `DefaultFrameIndex` | `int` | `0` | Initial period index for uncontrolled usage. |
| `Description` | `string?` | `null` | Optional subtitle rendered below `Title`. |
| `EmptyLabel` | `string` | `"No data yet"` | Centered placeholder message shown when `Items` or `Frames` are empty. |
| `FrameDuration` | `TimeSpan?` | `null` | Duration of one period during playback (takes precedence over `StepIntervalMs`). |
| `FrameIndex` | `int?` | `null` | Controlled period index; updating it glides smoothly through intermediate values. |
| `Frameless` | `bool` | `false` | Omits the default card surface, border, and padding for seamless embedding. |
| `HighlightId` | `string?` | `null` | Item id whose label and value are emphasized in bold foreground ink. |
| `IsAutoPlay` | `bool?` | `null` | Starts playback automatically under `Full` motion (takes precedence over `AutoPlay`). |
| `IsLooping` | `bool?` | `null` | Restarts from the first period after reaching the last (takes precedence over `Loop`). |
| `IsPlaying` | `bool?` | `null` | Controlled playback flag; starting on the last period replays from the first. |
| `Label` | `string?` | `null` | Accessible chart name describing what is being ranked. |
| `Loop` | `bool` | `false` | Legacy alias for `IsLooping`. |
| `MaxBars` | `int` | `8` | Legacy alias for `BarCount`. |
| `NameColumnWidth` | `double` | `132` | Reserved width in pixels for left-aligned item labels in wide layouts. |
| `NarrowWidth` | `double` | `400` | Width threshold in pixels below which inside-bar labels and compact chrome activate. |
| `ShowSpeedControl` | `bool` | `false` | Displays a compact playback speed pill (`0.5×` / `1×` / `1.5×` / `2×`) beside the timeline. |
| `SpeedMultiplier` | `double` | `1` | Playback speed multiplier (clamped to `[0.25, 4.0]`). |
| `StepIntervalMs` | `int` | `1400` | Milliseconds per period while playing (legacy alias for `FrameDuration`). |
| `TickSpacing` | `double` | `84` | Target horizontal pixel spacing between nice axis ticks. |
| `TimelineHeight` | `double` | `36` | Height in pixels of the interactive scrubber timeline band. |
| `Title` | `string?` | `null` | Optional visible title rendered above the chart. |
| `Unit` | `string?` | `null` | Optional unit suffix appended when no custom formatter is set. |
| `Frames` | `IReadOnlyList<RaceBarFrame>` | `[]` | Ordered periods with `Period` / `PeriodLabel` and values per item id. |
| `Groups` | `IReadOnlyList<RaceBarGroup>?` | `null` | Optional categories: first 4 map to `Series1..4` hues and render a legend. |
| `Items` | `IReadOnlyList<RaceBarItem>?` | `null` | Competitors (one per bar); auto-derived from `Frames` when `null`. |
| `FormatTick` | `Func<double, string>?` | `null` | Legacy alias for `TickFormatter`. |
| `FormatValue` | `Func<double, string>?` | `null` | Legacy alias for `ValueFormatter`. |
| `FrameChanged` | `Action<RaceBarFrameChangedEventArgs>?` | `null` | Raised whenever the period changes via playback, stepping, scrubbing, or `FrameIndex`. |
| `OnFrameIndexChanged` | `Action<int>?` | `null` | Convenience callback raised with the new period index. |
| `OnPlayingChanged` | `Action<bool>?` | `null` | Convenience callback raised with the new playing state. |
| `PlayingChanged` | `Action<RaceBarPlayingChangedEventArgs>?` | `null` | Raised when playback starts or stops. |
| `TickFormatter` | `Func<double, string>?` | `null` | Formats x-axis ticks (falls back to `ValueFormatter`). |
| `ValueFormatter` | `Func<double, string>?` | `null` | Formats bar values and tooltip readouts (defaults to compact numbers). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `AccessibleName` | `string` | `""` | Read-only resolved accessible name for the chart region. |
| `BuildCount` | `int` | `0` | Read-only count of `Build()` invocations for diagnostics. |
| `CurrentDomain` | `double` | `0` | Read-only current interpolated upper x-axis domain value. |
| `CurrentFrameIndex` | `int` | `0` | Read-only index of the currently active period frame. |
| `CurrentIsPlaying` | `bool` | `false` | Read-only effective playing state. |
| `CurrentPeriod` | `string` | `""` | Read-only period label currently displayed. |
| `CurrentPosition` | `double` | `0` | Read-only continuous fractional frame position during playback or scrubbing. |
| `CurrentThumb` | `double` | `0` | Read-only spring-smoothed scrubber thumb position (`0..1`). |
| `CurrentTickStep` | `double` | `0` | Read-only active nice-tick step interval along the x axis. |
| `IsAnimating` | `bool` | `false` | Read-only flag indicating whether the `UIClock` animation loop is active. |
| `IsNarrow` | `bool` | `false` | Read-only flag indicating whether width is at or below `NarrowWidth`. |
| `IsSettled` | `bool` | `true` | Read-only flag indicating whether all bar springs and playback have settled. |
| `IsTooltipOpen` | `bool` | `false` | Read-only flag indicating whether the row spotlight tooltip is visible. |
| `LegendCount` | `int` | `0` | Read-only count of legend items rendered when `Groups` is set. |
| `LiveText` | `string` | `""` | Read-only live-region announcement text for period and spotlight updates. |
| `ReadingItemId` | `string?` | `null` | Read-only id of the currently hovered or keyboard-focused bar, or `null`. |
| `TickValues` | `IReadOnlyList<double>` | `[]` | Read-only array of currently displayed nice-tick axis values. |
| `TimelineValueText` | `string` | `""` | Read-only accessible `aria-valuetext` string for the timeline scrubber. |
| `TooltipLines` | `IReadOnlyList<string>` | `[]` | Read-only text lines currently displayed in the floating tooltip. |
| `TooltipPresence` | `double` | `0` | Read-only normalized tooltip fade/presence progress (`0..1`). |

## Supporting types

### `RaceBarEntry` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable competitor identifier matched across frames. |
| `Label` | `string` | `—` | Display name drawn beside or inside the bar. |
| `Value` | `double` | `0` | Value in this period (negative values draw an empty bar; non-finite values count as `0`). |
| `Color` | `Color?` | `null` | Optional explicit color override for this entry. |
| `Group` | `string?` | `null` | Optional `RaceBarGroup.Id` determining bar color and legend membership. |

### `RaceBarFrame` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PeriodLabel` | `string` | `—` | Display name of the time period (e.g. `"Mar"` or `"Q2 2026"`). |
| `Entries` | `IReadOnlyList<RaceBarEntry>` | `[]` | Competitor values for this period (also constructible from `IDictionary<string, double>`). |
| `Period` | `string` | `—` | Canonical period label alias matching `PeriodLabel`. |

### `RaceBarFrameChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PreviousIndex` | `int` | `0` | Zero-based index of the period shown before this change. |
| `Index` | `int` | `0` | Zero-based index of the period now shown. |
| `Period` | `string` | `—` | Label of the period now shown. |
| `Leader` | `RaceBarItem?` | `null` | Competitor ranked first in the current period, or `null` when empty. |

### `RaceBarGroup` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique group identifier referenced by `RaceBarItem.Group`. |
| `Label` | `string` | `—` | Display label shown in the chart legend. |
| `Color` | `Color?` | `null` | Optional explicit color overriding the default `Series1..4` palette. |

### `RaceBarItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable competitor identity matched against entry ids in every frame. |
| `Label` | `string` | `—` | Display name drawn beside or inside the bar. |
| `Group` | `string?` | `null` | Optional `RaceBarGroup.Id` determining bar hue, or `null`. |
| `Color` | `Color?` | `null` | Optional explicit override color for this competitor. |

### `RaceBarPlayingChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsPlaying` | `bool` | `false` | `true` when playback started; `false` when paused or completed. |
| `Index` | `int` | `0` | Period index at the moment playback state changed. |

## Related

- [Bar chart](/arc/bar-chart): Static ranking comparison at a single point in time.
- [Line chart](/arc/line-chart): Simultaneous multi-series trajectories across continuous periods.
- [Streamgraph](/arc/streamgraph): Stacked area volumes evolving across time.
- [Data grid](/arc/data-grid): Exact tabular inspection of every period and competitor value.

## Source

- `src/AwA.Arc.AdvancedCharts/RaceBarChart.cs`
- NuGet package: `AwAUI.Arc.AdvancedCharts`
