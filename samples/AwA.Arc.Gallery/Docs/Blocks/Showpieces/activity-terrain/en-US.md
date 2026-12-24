---
title: "Activity terrain"
summary: "A week of hourly activity as a 3D terrain: orbit and zoom it, hover an hour for its numbers, fly to a bar, press it flat into a heat map, and read the total, the peak hours and the busiest day beside it."
---

<Demo name="Activity terrain" />

## When to use

`ActivityTerrain` renders a full 7×24 week (Monday `00:00` through Sunday `23:00`) as 168 extruded 3D bars standing on a gridded floor. Each bar's height and OKLab color intensity encode hourly volume, so weekly rhythms—morning ramps, midday dips, quiet weekends, and isolated outage spikes—read at a glance. Hovering a bar lifts it, projects crosshair bands and an X-ray top outline, and reveals a floating 24-hour mini histogram card; clicking a bar flies the camera directly to that hour, while the synchronized summary block tracks weekly totals, week-over-week deltas, top peak hours, and the busiest day.

- **Product analytics overviews**: visualize hourly visits, sign-ups, or search traffic across a full week to spot peak adoption windows and low-impact maintenance slots.
- **Engineering and CI telemetry**: compare hourly builds, deploys, and PR merges to see release cadence and whether Friday evenings stay quiet.
- **On-call and incident triage**: pair the `Danger` tone with `HigherIsBetter = false` so outage spikes stand out in red and rising week-over-week counts read clearly as a regression.
- **Support and operations staffing**: inspect peak hours and working-hours share in the summary strip to align shift schedules with real demand.

## When not to use

- **Multi-month or full-year daily calendars**: `ActivityTerrain` is fixed to 7 days × 24 hours; use [Activity heatmap](/arc/activity-heatmap) for a year of daily cells.
- **Exact side-by-side category comparisons**: perspective projection foreshortens distant bars; use [Bar chart](/arc/bar-chart) or [Table](/arc/table) when exact numeric comparison matters more than weekly shape.
- **Compact KPI tiles**: the 3D stage needs space to orbit and inspect; use [Metric card](/arc/metric-card) with [Sparkline](/arc/sparkline) for dense dashboards.
- **Arbitrary time-series metrics with negative values**: bar heights start at zero and represent non-negative hourly counts; use [Line chart](/arc/line-chart) for ratios or signed series.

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

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<ActivityTerrain Title="Weekly rhythm"
                 Subtitle="Hourly visits, builds and incidents for Mar 2 to 8, 2026, server time."
                 InitialViewMode="perspective"
                 InitialMetricId="visits"
                 PlayIntro="true" />
```

### C#

```csharp
using AwA.Arc.Blocks;

var terrain = new ActivityTerrain
{
    Title = "Support desk rhythm",
    Subtitle = "Hourly tickets and live chats across the week.",
    Metrics =
    [
        new ActivityTerrainMetric(
            Id: "tickets",
            Label: "Tickets",
            Unit: "tickets",
            Days: weekSeries,
            Tone: ActivityTerrainTone.Accent,
            HigherIsBetter: false,
            PreviousValues: lastWeekValues),
    ],
    InitialMetricId = "tickets",
    PlayIntro = true,
};
```

### Examples

#### Heat map

Start directly in Top view (`InitialViewMode="top"`) to flatten all 168 bars into a high-contrast 7×24 heat map with condensed day labels; switch back to `perspective` at any time via the segmented view toggle or `SetViewMode("perspective")`.

<Demo name="Heat map" />

#### Incidents

Configure a metric with `ActivityTerrainTone.Danger` and `HigherIsBetter: false` so elevated incident counts shift both the OKLab terrain ramp and the week-over-week delta badge to danger red.

<Demo name="Incidents" />

#### Live data

Replace `Metrics` (or `Days`) dynamically and call `RefreshData()` to morph all 168 bars in a diagonal wave across height and OKLab color.

<Demo name="Live data" />

#### Narrow container

Setting `CompactLayout = true` stacks the toolbar switches, shifts the rest yaw to 50°, reduces the stage height from `320px` to `280px`, and stacks the three summary blocks into a single column.

<Demo name="Narrow container" />

### Anatomy and states

1. **Header and toolbar**: Renders `Title`, `Subtitle`, an optional metric `SegmentedControl` (shown when `Metrics` has more than one entry and `Days` is not overriding it), and a `Perspective` / `Top view` `SegmentedControl`.
2. **3D stage (`DrawingSurface`)**: Projects the 7×24 grid using a pinhole perspective camera (`ShowpieceOrbitCamera`), depth-sorted painter's order, retained `DisplayList` caching while bars and camera are idle, crosshair floor bands, dashed X-ray top outline, and inverted axis pills.
3. **Floating hover card and Reset button**: Tracks the hovered or focused bar on a spring (`CardFollow`), showing the time range (`HH:00 to HH+1:00`), value, previous-week comparison, day share, and a 24-hour mini histogram. A `"↺ Reset view"` button appears in the top-right corner whenever the camera moves away from its rest pose or a bar is focused.
4. **Legend and gesture hint**: Displays a 6-swatch OKLab scale from `"Fewer"` to `"More"` beside `"Drag to orbit · Click a bar to fly in · ⌘/Ctrl + scroll to zoom"`.
5. **Summary strip**: Displays the weekly total with signed week-over-week delta, the top 3 clickable peak hour buttons (which call `SelectCell` to fly the camera in), and the busiest day with its working-hours share.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Intro swoop (`PlayIntro = true`)**: On mount under `ArcMotionLevel.Full`, the camera sweeps down from an elevated pitch while all 168 bars rise from zero in a diagonal wave (`Monday 00:00` to `Sunday 23:00`).
- **Metric & live data wave**: Switching metrics (`SetMetric`) or calling `RefreshData()` animates per-bar height and OKLab color channels on spring physics with a diagonal stagger; switching between `"perspective"` and `"top"` smoothly tilts the camera and flattens or extrudes bar heights.
- **Camera & hover physics**: Pointer drags orbit with release inertia and pitch rubber-banding between `10°` and `84°`; clicking a bar flies the camera target to that bar at `≥ 1.5×` zoom; hovering lifts the bar, dims non-crosshair cells, and glides the detail card smoothly across the stage.
- **Reduced & Off modes**: Respects `MotionLevel` and `ArcThemeManager.MotionLevel`. Under **Reduced** or **Off**, intro waves and camera flights are skipped and view/metric/highlight transitions snap cleanly to their target states.

## Accessibility and keyboard

- The `DrawingSurface` stage is keyboard-focusable (`tabindex="0"`) and tracks focus independently from pointer hover, while the toolbar `SegmentedControl`s, `"↺ Reset view"` button, and peak-hour summary rows are standard focusable controls.
- Updates to view mode, active metric, and camera reset populate `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) for assistive feedback.
- Values are never conveyed by color alone: every hovered or focused bar displays its numeric value, previous-week delta, and share in the detail card, and top peaks are listed explicitly in the summary strip.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | Moves the highlighted cell one hour earlier or later within the week. |
| `ArrowUp` / `ArrowDown` | Moves the highlighted cell to the previous or next day. |
| `Shift + ArrowLeft` / `ArrowRight` | Steps the camera orbit yaw horizontally. |
| `Shift + ArrowUp` / `ArrowDown` | Steps the camera pitch tilt vertically. |
| `Enter` / `Space` | Flies the camera to the currently highlighted bar (`SelectCell`). |
| `+` / `=` / `-` | Zooms the 3D terrain camera in or out. |
| `0` / `Home` | Resets camera yaw, pitch, zoom, and selection back to the rest pose. |
| `Escape` | Returns from a focused bar to the full week (`ShowWeek`), or resets the camera if already at week scope. |

## API reference

Public properties and methods on `ActivityTerrain` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Weekly rhythm"` | Primary title displayed at the top of the block. |
| `Subtitle` | `string` | `"Hourly visits, builds and incidents for Mar 2 to 8, 2026, server time."` | Descriptive subtitle displayed beneath `Title`. |
| `Days` | `IReadOnlyList<ActivityDaySeries>?` | `null` | Optional single custom 7×24 dataset; when provided, hides the multi-metric switcher. |
| `Metrics` | `IReadOnlyList<ActivityTerrainMetric>` | `DefaultMetrics (3)` | Weekly 7×24 metrics (`Visits`, `Builds`, `Incidents`) with OKLab tone and `HigherIsBetter` flag. |
| `InitialMetricId` | `string?` | `first metric` | Initial metric `Id` selected on mount when `Days` is not set. |
| `InitialViewMode` | `string` | `"perspective"` | Starting camera mode: `"perspective"` or `"top"`. |
| `PlayIntro` | `bool` | `false` | Plays the 3D camera swoop-in and diagonal bar rise animation on mount. |
| `CompactLayout` | `bool` | `false` | Enables compact stage height (`280px`), 50° rest yaw, and single-column summary grid. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides `ArcThemeManager.MotionLevel` for this component instance. |
| `OnReady` | `Action<ActivityTerrain>?` | `null` | Invoked once after mount so host code can capture a reference and call imperative methods. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveViewMode` | `string` | `"perspective"` | Read-only active view mode (`"perspective"` or `"top"`). |
| `ActiveMetricId` | `string` | `""` | Read-only active metric identifier. |
| `ActiveOrbitDeg` | `double` | rest yaw | Read-only current camera azimuth in degrees. |
| `ActiveDayIndex` | `int` | `2` | Read-only focused or highlighted day index (`0`–`6`), defaulting to `2` (Wednesday). |
| `ActiveHourIndex` | `int` | `14` | Read-only focused or highlighted hour index (`0`–`23`), defaulting to `14`. |

### Imperative methods

| Method | Signature | Description |
| --- | --- | --- |
| `SetOrbit` | `void SetOrbit(double degrees)` | Smoothly springs the 3D terrain camera azimuth to `degrees`. |
| `SetViewMode` | `void SetViewMode(string mode)` | Switches between `"perspective"` and `"top"` (also accepts `"3d"` / `"heatmap"`). |
| `SetMetric` | `void SetMetric(string metricId)` | Switches the active metric and triggers the diagonal wave bar morph. |
| `RefreshData` | `void RefreshData()` | Re-reads `Metrics` or `Days` and morphs all 168 bars to the updated dataset. |
| `ReplayIntro` | `void ReplayIntro()` | Replays the camera swoop-in and diagonal bar rise intro animation. |
| `SelectCell` | `void SelectCell(int day, int hour, bool flyTo = true)` | Highlights a day/hour cell and optionally flies the camera to focus on it. |
| `ShowWeek` | `void ShowWeek()` | Clears bar focus and smoothly returns the camera to the whole-week view. |
| `ResetView` | `void ResetView()` | Resets focus, highlight, yaw, pitch, and zoom to the active view mode's rest pose. |

## Supporting types

### `ActivityDaySeries` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Day` | `string` | `—` | Day name label (for example `"Monday"`). |
| `Hours` | `IReadOnlyList<double>` | `—` | 24 hourly activity values for hours `00:00` through `23:00`. |

### `ActivityTerrainMetric` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier used to select the metric via `InitialMetricId` or `SetMetric`. |
| `Label` | `string` | `—` | Display label shown in the toolbar `SegmentedControl` and weekly total header. |
| `Unit` | `string` | `—` | Unit label appended to values in the summary strip (for example `"visits"`). |
| `Days` | `IReadOnlyList<ActivityDaySeries>` | `—` | Seven-day series of 24 hourly buckets representing the current week. |
| `Tone` | `ActivityTerrainTone` | `ActivityTerrainTone.Accent` | OKLab ramp tone applied to the 3D bars and legend swatches. |
| `HigherIsBetter` | `bool` | `true` | Controls whether a positive week-over-week delta renders as success (`true`) or danger (`false`). |
| `PreviousValues` | `double[]?` | `null` | Optional flat 168-element array from the prior week used to compute deltas and hover comparisons. |

### `ActivityTerrainTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Accent` | `0` | Uses the active theme `--arc-accent` ramp for standard activity metrics. |
| `Neutral` | `1` | Uses a muted neutral ink ramp for secondary or baseline volume series. |
| `Success` | `2` | Uses the semantic success ramp for positive throughput or completions. |
| `Warning` | `3` | Uses the semantic warning ramp for elevated load or latency metrics. |
| `Danger` | `4` | Uses the semantic danger ramp for incidents, errors, and critical alerts. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, diagonal bar waves, and smooth camera transitions. |
| `Reduced` | `1` | Reduced motion: skips spatial intro waves and camera flights in favor of direct updates. |
| `Off` | `2` | Motion disabled: snaps all bar heights, colors, and camera poses immediately. |

## Related

- [Activity heatmap](/arc/activity-heatmap): A full-year calendar heat map for daily activity counts.
- [Revenue globe](/arc/revenue-globe): A live global payments globe with great-circle arcs and 24-hour UTC replay.
- [Customer galaxy](/arc/customer-galaxy): Interactive 2,400-account spiral and cluster explorer sized by MRR.
- [Semantic zoom](/arc/semantic-zoom): Continuous 1×–53× organization canvas from teams down to task checklists.
- [Layout morph](/arc/layout-morph): Multi-layout 3D card gallery morphing across Grid, Masonry, List, Stack, Carousel, and Helix.
- [Exploded view](/arc/exploded-view): Interactive 3D layer breakdown with continuous progress and story stops.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/ActivityTerrain.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
