---
title: "Line replay"
summary: "Watch a day of data unfold: the line draws itself as a clock runs, events you mark pop up on the chart when it reaches them, and you can pause, drag to any moment, or change the speed."
---

<Demo name="Line replay" />

## When to use

`LineReplay` is designed for time-ordered metrics where the sequence of events is the story. As playback advances across `Values` and `TimeLabels`, the line and filled area draw progressively up to the playhead over a dashed full-day ghost silhouette, and each `ReplayMilestone` card transitions from locked (`"Upcoming"`) to `"Revealed"` the moment the playhead crosses its `PointIndex`.

- **Post-launch traffic reviews**: Replay a 24-hour launch day to show how a homepage announcement or blog post drove a throughput surge and triggered auto-scaling.
- **Incident postmortems**: Walk a team step by step through traffic or error rates from alert through mitigation and recovery.
- **Interactive data storytelling**: Let readers play, pause, scrub to any hour with the `Slider`, switch playback speeds (`1×`, `2×`, `4×`), or click milestone cards to jump straight to key moments.

## When not to use

- **Comparing multiple series side by side at once**: Use [Small multiples](/arc/small-multiples) or [Line chart](/arc/line-chart) when viewers should inspect every series simultaneously without waiting for playback.
- **Compact inline trend indicators inside a table or KPI tile**: Use [Sparkline](/arc/sparkline).
- **Spreadsheet-style exact tabular lookup**: Use [Table](/arc/table) or [Data grid](/arc/data-grid) when readers need exact cell comparisons across all timestamps.

## Usage

Install `AwAUI.Arc.Blocks.Analytics` and register Arc theme tokens and analytics block controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<LineReplay Title="Launch day traffic replay"
            Subtitle="Watch 24 hours of live requests unfold. Milestones reveal automatically as the playhead crosses them."
            Values="@_hourlyRequests"
            TimeLabels="@_hourLabels"
            Milestones="@_launchMilestones" />
```

### Imperative C# usage

```csharp
var replay = new LineReplay
{
    Title = "Incident #412 traffic replay",
    Subtitle = "Request throughput from initial spike through edge failover.",
    Values = [1200, 1450, 2900, 4800, 5100, 3400, 2100, 1950],
    TimeLabels = ["08:00", "09:00", "10:00", "11:00", "12:00", "13:00", "14:00", "15:00"],
    Milestones =
    [
        new ReplayMilestone(2, "10:00", "Traffic spike detected", "Ingress doubled within 12 minutes.", BlockStatusTone.Warning),
        new ReplayMilestone(4, "12:00", "Failover activated", "Secondary region absorbed 60% of load.", BlockStatusTone.Accent),
        new ReplayMilestone(6, "14:00", "Latency stabilized", "Error rate returned below 0.05%.", BlockStatusTone.Success),
    ],
};
```

## Anatomy and states

### Anatomy

1. **Header bar (`BlockParts.HeaderBar`)**: Displays `Title`, `Subtitle`, a live clock `Badge` (`"{currentTime} UTC"`, highlighted with an active dot while playing), and a `1×` / `2×` / `4×` `SegmentedControl` speed selector.
2. **KPI summary row**: Three `BlockParts.KpiTile` cards displaying `Current throughput` (in `req/s` at the playhead time), `Peak so far` (maximum value from index `0` up to the playhead, with elapsed count), and `Milestones reached` (`"N / M"`).
3. **Chart canvas (`DrawingSurface`)**: Renders four horizontal gridlines, a dashed ghost preview of the full `Values` curve, the translucent area fill and `2.5 px` solid line drawn up to the current playhead, dashed vertical stems and colored dots for revealed milestones (`Success`, `Warning`, `Danger`, or `Accent`), and the foreground playhead hairline + glowing dot.
4. **Transport bar**: Contains `"Play"` / `"Pause"` and `"Restart"` pill buttons, a continuous `Slider` scrubber (`Min = 0`, `Max = Values.Count - 1`, `Step = 1`), and a `tabular-nums` throughput readout.
5. **Milestone cards**: Renders a responsive grid of `ReplayMilestone` cards. Milestones with `PointIndex <= playhead` appear elevated with their `Title`, `Detail`, `TimeLabel` badge, and `"Revealed"` status; future milestones appear dashed and dimmed (`"Milestone locked"`, `"Scrub or play past {TimeLabel} to reveal."`). Clicking any card pauses playback and jumps the playhead directly to that milestone.

### Playback speeds and scrubbing

- Clicking `"Play"` when the playhead is already at the final index rewinds automatically to `0` before starting playback.
- `1×`, `2×`, and `4×` speeds advance the playhead every `420 ms`, `220 ms`, and `110 ms` respectively via `Root.Clock`.
- Dragging the `Slider` or clicking `"Restart"` or any milestone card pauses active playback and updates the chart, KPI tiles, and unlocked milestones immediately.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the `BlockParts.Shell` container (`arc-block-line-replay`), and `Rest` forwards unmatched attributes to the rendered root element.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Clock-driven replay**: When playing, `Root.Clock` schedules one step per `420 ms` (`1×`), `220 ms` (`2×`), or `110 ms` (`4×`), incrementing `PaintVersion` so `DrawingSurface` repaints the extended line, playhead, and any newly crossed milestone markers cleanly.
- **Scrubbing and jumping**: Moving the `Slider` or clicking a milestone card jumps immediately without waiting for timer ticks, and unmounting disposes any active timer cleanly.

## Accessibility and keyboard

- **Live region announcements**: A `BlockAnnouncer` announces speed changes (`"Playback speed set to 2x"`), resets (`"Reset replay to 00:00."`), and milestone jumps (`"Jumped to milestone ..."`).
- **Textual equivalents**: Every value drawn on the `DrawingSurface` is mirrored in the KPI summary tiles, transport `req/s` readout, and milestone cards so screen reader and touch users never rely on hover inspection.
- **Semantic milestone tones**: Revealed milestones combine `BlockStatusTone` badge colors with explicit `"Revealed"` / `"Upcoming"` labels and timestamps.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between the speed `SegmentedControl`, `"Play"` / `"Pause"`, `"Restart"`, and the timeline `Slider`. |
| `Left` / `Right` (on `Slider` or speed `SegmentedControl`) | Steps the playhead backward or forward by one sample, or switches playback speed between `1×`, `2×`, and `4×`. |
| `Enter` / `Space` | Toggles `"Play"` / `"Pause"` or activates `"Restart"`. |

## API reference

Public properties on `LineReplay`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Launch day traffic replay"` | Primary heading displayed in the block header bar. |
| `Subtitle` | `string` | `"Watch 24 hours of live requests unfold. Milestones reveal automatically as the playhead crosses them."` | Secondary descriptive copy displayed beneath `Title`. |
| `Values` | `IReadOnlyList<double>` | `DefaultValues` (24 items) | Numeric time-series samples plotted across the replay chart. |
| `TimeLabels` | `IReadOnlyList<string>` | `DefaultLabels` (24 items) | Timestamp labels paired by index with `Values` (falls back to `"{index}:00"` when omitted). |
| `Milestones` | `IReadOnlyList<ReplayMilestone>` | `DefaultMilestones` (4 items) | Annotated events placed at specific `PointIndex` positions that unlock when the playhead reaches them. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `BlockStatusTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Neutral` | `0` | Neutral slate styling mapped to default/accent marker tones. |
| `Accent` | `1` | Brand accent styling for informational milestones such as traffic ramps. |
| `Success` | `2` | Green positive styling for launches, recoveries, or steady-state milestones. |
| `Warning` | `3` | Amber caution styling for scaling events or threshold warnings. |
| `Danger` | `4` | Red alert styling for incidents, outages, or SLA breaches. |

### `ReplayMilestone` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PointIndex` | `int` | `—` | Zero-based index into `Values` where the milestone marker sits and unlocks. |
| `TimeLabel` | `string` | `—` | Formatted timestamp string shown on the milestone badge and locked prompt. |
| `Title` | `string` | `—` | Headline revealed in the milestone card once the playhead reaches `PointIndex`. |
| `Detail` | `string` | `—` | Short explanation revealed inside the milestone card once unlocked. |
| `Tone` | `BlockStatusTone` | `—` | Semantic tone controlling the milestone marker dot and badge variant. |

## Related

- [Small multiples](/arc/small-multiples): Synchronized grid of small line chart panels with shared/independent Y scales, sorting, and crosshair scrubbing.
- [Line chart](/arc/line-chart): Multi-series line chart primitive for direct side-by-side comparison.
- [Sparkline](/arc/sparkline): Compact inline trend chart for KPI cards and table rows.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/LineCharts/LineReplay.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
