---
title: "Activity heatmap"
summary: "GitHub-style 7-row calendar contribution matrix with 5 intensity levels, legend filtering and day selection."
---

<Demo name="Contributions" />

## When to use

`ActivityHeatmap` — GitHub-style 7-row calendar contribution matrix with 5 intensity levels, legend filtering and day selection.

- Use when you need gitHub-style 7-row calendar contribution matrix with 5 intensity levels, legend filtering and day selection.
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

### Custom unit & fixed thresholds

Set UnitOne and UnitOther for singular/plural readouts, start weeks on Monday for a work/training calendar, and supply explicit Thresholds so intensity levels stay consistent across datasets.

<Demo name="Custom unit & fixed thresholds" />

### Custom palettes & deployment cadence

Override AccentColor or supply a 5-color Palette for emerald, violet, or amber intensity ramps calibrated in OKLab for both light and dark modes, paired with custom tooltip formatting.

<Demo name="Custom palettes & deployment cadence" />

## Anatomy and states

Use ActivityHeatmap to reveal weekly rhythm, streaks, and quiet spells across a season or year. Fix Thresholds when comparing two years or teams so the same color always represents the same daily volume.

`ActivityHeatmap` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- A contribution-style calendar heatmap faithfully ported 1:1 from AwA.Arc (`ActivityHeatmap`): 7-row ISO/custom weekday calendar matrix, collision-free gliding month headers, Mon/Wed/Fri labels, OKLab-calibrated 5-level intensity scale (customizable palettes + dark mode calibration), subtle cell inner borders, diagonal reveal & range-change recolor sweeps, hover highlight ring + inverted spring-gliding date/count tooltip, clickable & hoverable legend filtering with level dimming, gliding selection ring, horizontal scrolling with pinned weekday labels, keyboard arrow grid navigation, and summary readout — rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- A contribution-style calendar heatmap faithfully ported 1:1 from AwA.Arc (`ActivityHeatmap`): 7-row ISO/custom weekday calendar matrix, collision-free gliding month headers, Mon/Wed/Fri labels, OKLab-calibrated 5-level intensity scale (customizable palettes + dark mode calibration), subtle cell inner borders, diagonal reveal & range-change recolor sweeps, hover highlight ring + inverted spring-gliding date/count tooltip, clickable & hoverable legend filtering with level dimming, gliding selection ring, horizontal scrolling with pinned weekday labels, keyboard arrow grid navigation, and summary readout — rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.
- **Semantic roles**: `grid`.
- **ARIA attributes**: `aria-description`, `aria-label`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: A contribution-style calendar heatmap faithfully ported 1:1 from AwA.Arc (`ActivityHeatmap`): 7-row ISO/custom weekday calendar matrix, collision-free gliding month headers, Mon/Wed/Fri labels, OKLab-calibrated 5-level intensity scale (customizable palettes + dark mode calibration), subtle cell inner borders, diagonal reveal & range-change recolor sweeps, hover highlight ring + inverted spring-gliding date/count tooltip, clickable & hoverable legend filtering with level dimming, gliding selection ring, horizontal scrolling with pinned weekday labels, keyboard arrow grid navigation, and summary readout — rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.
- **Performance**: A contribution-style calendar heatmap faithfully ported 1:1 from AwA.Arc (`ActivityHeatmap`): 7-row ISO/custom weekday calendar matrix, collision-free gliding month headers, Mon/Wed/Fri labels, OKLab-calibrated 5-level intensity scale (customizable palettes + dark mode calibration), subtle cell inner borders, diagonal reveal & range-change recolor sweeps, hover highlight ring + inverted spring-gliding date/count tooltip, clickable & hoverable legend filtering with level dimming, gliding selection ring, horizontal scrolling with pinned weekday labels, keyboard arrow grid navigation, and summary readout — rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `ActivityHeatmap`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | Optional accent color override for the 5-level OKLab intensity ramp (default: theme Accent). |
| `CellGap` | `float` | `3` | Gap between adjacent day squares in logical pixels (default 3). |
| `CellMax` | `double` | `15` | Maximum responsive cell size (default 15). |
| `CellMin` | `double` | `9` | Minimum responsive cell size before the grid scrolls horizontally (default 9). |
| `CellSize` | `float` | `12.66` | Optional explicit square size in logical pixels. When unset, dynamically computes Arc's responsive size `clamp(CellMin, (width − weekdayColumn − 53 × gap) / 53, CellMax)` (9px–15px). |
| `Culture` | `CultureInfo?` | `en-US` | Formatting culture for abbreviated month/weekday labels, grouped counts, and tooltip dates. |
| `Description` | `string?` | `null` | Optional subtitle displayed beneath Title. |
| `FirstDayOfWeek` | `DayOfWeek` | `Monday` | First weekday row at the top of every column (Sunday for GitHub/official Arc contributions). |
| `Label` | `string?` | `null` | Accessible name of the calendar grid (e.g. "Contributions in 2025"). Falls back to Title or Summary. |
| `Period` | `string?` | `null` | Finishes the summary readout: "1,284 contributions in {Period}". Omitting hides "in". |
| `SelectedDate` | `DateOnly?` | `null` | Controlled selected day; a 1.5px ring glides smoothly to it on a CSS spring. |
| `ShowCard` | `bool` | `false` | Wraps the heatmap in an Arc surface panel even when Title and Description are empty. |
| `ShowHeader` | `bool` | `true` | Shows the summary/title header row above the grid (default true). |
| `ShowLegend` | `bool` | `true` | Shows the interactive 5-level intensity legend with hover preview & click pin filtering (default true). |
| `ShowMonths` | `bool` | `true` | Shows collision-free abbreviated month labels above the grid (default true). |
| `ShowTooltip` | `bool` | `true` | Shows the inverted spring-gliding hover/focus tooltip bubble (default true). |
| `ShowWeekdays` | `bool` | `true` | Shows Mon/Wed/Fri labels in the pinned left column (default true). |
| `Title` | `string?` | `null` | Optional card header title. When set along with or without Description, renders in a card panel. |
| `UnitOne` | `string` | `"contribution"` | Singular noun for the count (default "contribution"). |
| `UnitOther` | `string` | `"contributions"` | Plural noun for the count (default "contributions"). |
| `WeekdayColumn` | `double` | `30` | Width of the pinned weekday label column on the left (default 30). |
| `Days` | `IReadOnlyList<ActivityDay>` | `[]` | Calendar days plotted as 7 rows × N week columns. Missing days count as zero; duplicate dates sum. |
| `Palette` | `IReadOnlyList<Color>?` | `null` | Optional custom 5-color palette for levels 0..4 (wins over AccentColor when length >= 5). |
| `Thresholds` | `IReadOnlyList<double>?` | `Auto (quarters)` | Three upper bounds separating levels 1–3; above the third is level 4. Default: 25%/50%/75% of busiest day. |
| `Actions` | `Node?` | `null` | Optional controls placed right-aligned beside the summary readout (e.g. year switch buttons). |
| `FormatTooltip` | `Func<DateOnly, double, string>?` | `null` | Optional custom tooltip headline formatter receiving (date, count). |
| `OnDateSelected` | `Action<ActivityHeatmapSelection>?` | `null` | Raised when a user selects a day via click, Enter, or Space. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentSelectedDate` | `DateOnly?` | `not extracted` | Read-only current selected date state exposed by the component. |
| `EffectiveThresholds` | `IReadOnlyList<double>` | `not extracted` | Read-only effective thresholds state exposed by the component. |
| `HighlightedLevel` | `int?` | `not extracted` | Read-only highlighted level state exposed by the component. |
| `LegendDescription` | `string` | `not extracted` | Read-only legend description state exposed by the component. |
| `Model` | `ActivityHeatmapModel` | `not extracted` | Read-only model state exposed by the component. |
| `PinnedLevel` | `int?` | `not extracted` | Read-only pinned level state exposed by the component. |
| `Reading` | `string?` | `not extracted` | Read-only reading state exposed by the component. |
| `Summary` | `string` | `not extracted` | Read-only summary state exposed by the component. |
| `Total` | `double` | `not extracted` | Read-only total state exposed by the component. |

## Supporting types

### `ActivityDay` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Date` | `DateOnly` | `—` | Structured data supplied by the consuming application. |
| `Count` | `double` | `—` | Numeric value supplied by the consuming application. |

### `ActivityHeatmapModel` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Start` | `DateOnly` | `—` | Structured data supplied by the consuming application. |
| `Length` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Lead` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Weeks` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Total` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Counts` | `double[]` | `—` | Collection data supplied by the consuming application. |
| `Levels` | `int[]` | `—` | Collection data supplied by the consuming application. |
| `Thresholds` | `double[]` | `—` | Optional upper bounds for levels 1..3; counts above the third bound are level 4. Default: quarters of the busiest day. |
| `Months` | `IReadOnlyList<ValueTuple<int, int, string>>` | `—` | Collection data supplied by the consuming application. |
| `PerLevel` | `int[]` | `—` | Collection data supplied by the consuming application. |

### `ActivityHeatmapSelection` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Date` | `DateOnly` | `—` | Structured data supplied by the consuming application. |
| `Count` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Level` | `int` | `—` | Numeric value supplied by the consuming application. |

## Related

- [Animated counter](/arc/animated-counter): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](/arc/sparkline): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](/arc/bar-chart): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](/arc/line-chart): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](/arc/donut-chart): Segmented circular ring chart with centered metric summary and legend.

## Source

- `src/AwA.Arc.Charts/Charts/ActivityHeatmap.cs`
- NuGet package: `AwAUI.Arc`
