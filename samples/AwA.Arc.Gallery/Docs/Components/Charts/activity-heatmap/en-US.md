---
title: "Activity heatmap"
summary: "GitHub-style 7-row calendar contribution matrix with 5 intensity levels, legend filtering, and day selection."
---

<Demo name="Contributions" />

## When to use

`ActivityHeatmap` shows how a daily count is spread across a calendar period, one square per day, with weeks arranged as columns. It answers questions about rhythm, streaks, and continuity: whether a team ships every week, how long a quiet spell lasted, and which weekdays carry the heaviest load.

- **Deploy and release frequency in a developer console**: a platform team reviews production deploys per day over the last quarter or year. Streaks and gaps are the story, and a day with zero deploys reads clearly as an empty tint rather than missing data.
- **Engagement on a SaaS admin dashboard**: active users or completed onboarding steps per day for a workspace, paired with year-switcher `Actions` so the team sees whether usage grew across seasons.
- **Workouts, study time, or reading in a consumer app**: a profile card where each day is a square and consecutive streaks stand out immediately, with the five-level legend explaining intensity without a separate chart.
- **Incident or support volume in an operations tool**: tickets opened per day across a quarter. Busy weeks stand out immediately, and clicking a day triggers `OnDateSelected` to inspect the underlying ticket list.
- **Activity audit in an internal compliance tool**: sign-ins or approvals per day where a reviewer selects a date, reads its count in the gliding tooltip, and drills into the audit log.

## When not to use

- **Exact comparison between days or periods**: use [Bar chart](/arc/bar-chart), where bar heights on a shared baseline let readers compare exact quantities.
- **Choosing a date for form input**: use [Calendar](/arc/calendar) or [Date picker](/arc/date-picker) when a person picks a booking or due date rather than inspecting historical counts.
- **Continuous value trends over time**: use [Line chart](/arc/line-chart) when exact curve shape and multi-series comparison matter, or [Brush chart](/arc/brush-chart) when zooming across dense histories.
- **Compact trend beside a single KPI figure**: use [Sparkline](/arc/sparkline) inside a metric card or table cell.
- **Arbitrary X-by-Y category matrices**: use [Heatmap](/arc/heatmap) when rows and columns are services, regions, or cohorts rather than calendar weekdays and weeks.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and chart controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcChartsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<ActivityHeatmap Label="Contributions in 2025"
                 Period="2025"
                 FirstDayOfWeek="DayOfWeek.Sunday"
                 Days="@_days"
                 SelectedDate="@_selectedDate.Value"
                 OnDateSelected="@HandleSelected">
    <Actions>
        <div class="flex items-center gap-1">
            <Button Variant="ButtonVariant.Ghost" Size="ControlSize.Small" OnClick="@(_ => LoadYear(2024))">2024</Button>
            <Button Variant="ButtonVariant.Ghost" Size="ControlSize.Small" OnClick="@(_ => LoadYear(2025))">2025</Button>
        </div>
    </Actions>
</ActivityHeatmap>

@code {
    readonly State<DateOnly?> _selectedDate = new(null);
    IReadOnlyList<ActivityDay> _days = ActivityHeatmapDemo.Days2025;

    void HandleSelected(ActivityHeatmapSelection e)
    {
        _selectedDate.Value = e.Date;
    }
}
```

### Programmatic C# usage

```csharp
var heatmap = new ActivityHeatmap
{
    Label = "Production deploys",
    Period = "the last six months",
    UnitOne = "deploy",
    UnitOther = "deploys",
    FirstDayOfWeek = DayOfWeek.Monday,
    Thresholds = [2, 5, 10],
    Days = deploys,
    OnDateSelected = sel => Console.WriteLine($"{sel.Date:yyyy-MM-dd}: {sel.Count} (level {sel.Level})"),
};
```

## Examples

### Custom unit & fixed thresholds

Set `UnitOne` and `UnitOther` for singular/plural readouts, start weeks on `DayOfWeek.Monday` for a work or training calendar, and supply explicit `Thresholds` so intensity levels stay consistent across datasets or years.

<Demo name="Custom unit & fixed thresholds" />

### Custom palettes & deployment cadence

Override `AccentColor` or supply a 5-color `Palette` for emerald, violet, or amber intensity ramps calibrated in OKLab for both light and dark modes, paired with a custom `FormatTooltip` delegate.

<Demo name="Custom palettes & deployment cadence" />

## Anatomy and states

`ActivityHeatmap` renders custom geometry through AwAUI's retained `DrawingSurface` (`PaintSurface`), updating automatically when theme tokens, DPI, or data change with zero per-frame DOM rebuilds:

1. **Summary line**: animated total count, unit noun (`UnitOne` when total is exactly 1, otherwise `UnitOther`), and optional `"in {Period}"` phrase (`Period` omits `"in"` when null or empty).
2. **Actions** (`Actions`): optional right-aligned node slot beside the summary line (such as year switchers or export buttons); wraps onto its own row when horizontal space is tight.
3. **Weekday column** (`ShowWeekdays`, `WeekdayColumn`): a 30 px pinned left column showing localized weekday abbreviations (such as Mon/Wed/Fri) that stays stationary if the grid scrolls horizontally.
4. **Month headers** (`ShowMonths`): collision-free abbreviated month labels formatted with `Culture`; a partial leading month hides its label when the next month begins fewer than 3 weeks later.
5. **Day grid**: 7 weekday rows × N week columns (`CellGap` 3 px, responsive `CellSize` clamped between `CellMin` 9 px and `CellMax` 15 px). Missing calendar dates within the range count as 0; duplicate dates are summed; negative counts clamp to 0.
6. **Tooltip** (`ShowTooltip`): a single inverted, spring-gliding bubble displaying the date and formatted count (or custom `FormatTooltip` headline).
7. **Legend** (`ShowLegend`): displays the count of days at the highlighted or pinned level alongside `"Less"`, five interactive swatches (levels 0–4), and `"More"`. Hovering or focusing a swatch previews that level and dims others; clicking or pressing `Enter`/`Space` pins or unpins the filter.

### Thresholds and intensity scale

`Thresholds` holds three upper bounds separating levels 1–3; counts ≤ 0 map to level 0, counts up to `Thresholds[0]` map to level 1, up to `Thresholds[1]` to level 2, up to `Thresholds[2]` to level 3, and anything above to level 4. When `Thresholds` is null, `ActivityHeatmapModel` derives quarters of the busiest day (`max(1, ceil(0.25 * max))`, `max(2, ceil(0.50 * max))`, `max(3, ceil(0.75 * max))`). Supply explicit `Thresholds` whenever comparing two years or teams so the same shade always represents the same daily volume.

Without `Palette`, level 0 mixes `Foreground` into `Surface` at 6.5%, levels 1–3 mix `AccentColor` (or theme `Accent`) at 26%, 50%, and 76% in OKLab, and level 4 uses full `AccentColor`.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **First view**: cells reveal in a diagonal wave once on initial mount (capped total duration).
- **Range or dataset changes**: cells recolor in a column-staggered diagonal sweep while month headers glide into alignment and the summary total rolls smoothly.
- **Tooltip & selection ring**: the tooltip glides between hovered or focused cells on `ArcMotionPresets.Snappy` with `ArcMotionPresets.Morph` width adjustments, and the 1.5 px selection ring glides smoothly to `SelectedDate`.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays waves, sweeps, and springs; **Reduced** uses short 160 ms crossfades without spatial movement; **Off** snaps immediately. All timing runs on AwAUI's `UIClock`.

## Accessibility and keyboard

- The calendar grid exposes `role="grid"` with `aria-label` (from `Label`, `Title`, or `Summary`) and `aria-description` carrying the summary text; legend swatches expose `aria-pressed` when pinned.
- **Grid tab stop**: focuses the newest day by default and announces each day's count, weekday, and full date.
- **Legend tab stop**: lets users preview or pin any of the five intensity levels; the caption reports the day count at that level so intensity is never conveyed by color alone.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between the grid (starting on the newest day) and the 5-swatch legend. |
| `ArrowUp` / `ArrowDown` | Moves one calendar day earlier or later within the grid. |
| `ArrowLeft` / `ArrowRight` | On grid: moves one week earlier or later. On legend: moves between swatches 0–4 and previews the level. |
| `Home` / `End` | On grid: jumps to the first or last day. On legend: jumps to swatch 0 or 4. |
| `Enter` / `Space` | On grid: selects the focused day and invokes `OnDateSelected`. On legend: pins or unpins the focused level. |
| `Escape` | On grid: hides the active tooltip. On legend: clears level preview (keeps pinned filter). |

## Responsive and performance notes

- **Responsive sizing**: when `CellSize` is unset, cell width dynamically computes `clamp(CellMin, (width - WeekdayColumn - 53 * CellGap) / 53, CellMax)` (default 9 px to 15 px). Below the minimum size, the grid scrolls horizontally starting from the newest week while keeping the weekday column pinned on the left.
- **Compact legend**: at narrow widths (`<= 440 px`), the legend caption condenses to the day count so swatches never wrap awkwardly.
- **Rendering performance**: all ~370 cells of a year render on a single retained `DrawingSurface` with arithmetic hit testing and zero per-frame DOM allocations.

## API reference

Public properties and callbacks on `ActivityHeatmap`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | Optional accent color override for the 5-level OKLab intensity ramp (default: theme Accent). |
| `CellGap` | `float` | `3` | Gap between adjacent day squares in logical pixels (default 3). |
| `CellMax` | `double` | `15` | Maximum responsive cell size (default 15). |
| `CellMin` | `double` | `9` | Minimum responsive cell size before the grid scrolls horizontally (default 9). |
| `CellSize` | `float` | `12.66` | Optional explicit square size in logical pixels. When unset, dynamically computes responsive size between `CellMin` and `CellMax`. |
| `Culture` | `CultureInfo?` | `en-US` | Formatting culture for abbreviated month/weekday labels, grouped counts, and tooltip dates. |
| `Description` | `string?` | `null` | Optional subtitle displayed beneath `Title`. |
| `FirstDayOfWeek` | `DayOfWeek` | `Monday` | First weekday row at the top of every column (`Sunday` for GitHub-style contributions). |
| `Label` | `string?` | `null` | Accessible name of the calendar grid (e.g. `"Contributions in 2025"`). Falls back to `Title` or `Summary`. |
| `Period` | `string?` | `null` | Finishes the summary readout: `"1,284 contributions in {Period}"`. Omitting hides `"in"`. |
| `SelectedDate` | `DateOnly?` | `null` | Controlled selected day; a 1.5 px ring glides smoothly to it without raising `OnDateSelected`. |
| `ShowCard` | `bool` | `false` | Wraps the heatmap in an Arc surface panel even when `Title` and `Description` are empty. |
| `ShowHeader` | `bool` | `true` | Shows the summary/title header row above the grid. |
| `ShowLegend` | `bool` | `true` | Shows the interactive 5-level intensity legend with hover preview and click pin filtering. |
| `ShowMonths` | `bool` | `true` | Shows collision-free abbreviated month labels above the grid. |
| `ShowTooltip` | `bool` | `true` | Shows the inverted spring-gliding hover/focus tooltip bubble. |
| `ShowWeekdays` | `bool` | `true` | Shows weekday labels in the pinned left column. |
| `Title` | `string?` | `null` | Optional card header title. When set, wraps the heatmap in a card panel. |
| `UnitOne` | `string` | `"contribution"` | Singular noun for the count. |
| `UnitOther` | `string` | `"contributions"` | Plural noun for the count. |
| `WeekdayColumn` | `double` | `30` | Width of the pinned weekday label column on the left in logical pixels. |
| `Days` | `IReadOnlyList<ActivityDay>` | `[]` | Calendar days plotted as 7 rows × N week columns. Missing days count as zero; duplicate dates sum. |
| `Palette` | `IReadOnlyList<Color>?` | `null` | Optional custom 5-color palette for levels 0..4 (wins over `AccentColor` when length >= 5). |
| `Thresholds` | `IReadOnlyList<double>?` | `Auto (quarters)` | Three upper bounds separating levels 1–3; above the third is level 4. Default: 25%/50%/75% of busiest day. |
| `Actions` | `Node?` | `null` | Optional controls placed right-aligned beside the summary readout (e.g. year switch buttons). |
| `FormatTooltip` | `Func<DateOnly, double, string>?` | `null` | Optional custom tooltip headline formatter receiving `(date, count)`. |
| `OnDateSelected` | `Action<ActivityHeatmapSelection>?` | `null` | Raised when a user selects a day via click, `Enter`, or `Space`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentSelectedDate` | `DateOnly?` | `—` | Read-only currently selected date resolved by the component. |
| `EffectiveThresholds` | `IReadOnlyList<double>` | `—` | Read-only resolved three-bound threshold array currently in use. |
| `HighlightedLevel` | `int?` | `—` | Read-only legend level currently hovered or pinned (0..4, or null). |
| `LegendDescription` | `string` | `—` | Read-only legend caption describing the active level's day count and range. |
| `Model` | `ActivityHeatmapModel` | `—` | Read-only compiled calendar grid model. |
| `PinnedLevel` | `int?` | `—` | Read-only pinned legend level (0..4, or null). |
| `Reading` | `string?` | `—` | Read-only accessible reading string for the hovered or focused day. |
| `Summary` | `string` | `—` | Read-only summary sentence combining total, unit, and period. |
| `Total` | `double` | `—` | Read-only sum of non-negative counts across the calendar range. |

## Supporting types

### `ActivityDay` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Date` | `DateOnly` | `—` | Calendar date of the observation. |
| `Count` | `double` | `—` | Non-negative activity count for that date (duplicates sum; negatives clamp to 0). |

### `ActivityHeatmapModel` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Start` | `DateOnly` | `—` | Earliest calendar date in the normalized range. |
| `Length` | `int` | `—` | Total number of calendar days from `Start` through the latest date. |
| `Lead` | `int` | `—` | Leading empty weekday rows in the first week column before `Start`. |
| `Weeks` | `int` | `—` | Total number of week columns across the calendar grid. |
| `Total` | `double` | `—` | Sum of all non-negative daily counts in the range. |
| `Counts` | `double[]` | `—` | Dense per-day array of summed counts indexed from `Start`. |
| `Levels` | `int[]` | `—` | Dense per-day array of resolved intensity levels (`0..4`). |
| `Thresholds` | `double[]` | `—` | Three upper bounds separating levels 1..3; counts above the third bound are level 4. |
| `Months` | `IReadOnlyList<ValueTuple<int, int, string>>` | `—` | Collision-filtered `(MonthIndex, Column, Label)` tuples for month header placement. |
| `PerLevel` | `int[]` | `—` | Five-element array counting how many days fall into each level (`0..4`). |

### `ActivityHeatmapSelection` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Date` | `DateOnly` | `—` | Calendar date selected by the user. |
| `Count` | `double` | `—` | Aggregated count on the selected date. |
| `Level` | `int` | `—` | Resolved intensity level (`0..4`) on the selected date. |

## Related

- [Heatmap](/arc/heatmap): Generic 2D category matrix heatmap with sequential, diverging, and theme-palette scales.
- [Bar chart](/arc/bar-chart): Compare discrete daily, weekly, or categorical quantities on a shared baseline.
- [Line chart](/arc/line-chart): Multi-series polyline and area chart for continuous trends over time.
- [Sparkline](/arc/sparkline): Compact inline vector polyline with translucent area wash and accent end dot.
- [Calendar](/arc/calendar): Interactive date selector for picking dates rather than inspecting historical activity.

## Source

- `src/AwA.Arc.Charts/Charts/ActivityHeatmap.cs`
- NuGet package: `AwAUI.Arc`
