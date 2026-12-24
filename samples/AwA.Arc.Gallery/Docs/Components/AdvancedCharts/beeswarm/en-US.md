---
title: "Beeswarm"
summary: "Deterministic collision-free dot distribution plot with linear/log scales, row grouping and drag brushing."
---

<Demo name="Customer accounts distribution" />

## When to use

`Beeswarm` reveals the true shape of a numeric distribution without hiding individual records inside histogram bins or summary boxes. Each item sits at its exact horizontal coordinate and packs symmetrically around its row's centerline so no two dots overlap. Clusters, multimodal gaps, and outliers stay visible, and every dot can be hovered, focused, clicked, or brushed.

- **Customer and account portfolios**: Plot 30 to 400 accounts by MRR (on a logarithmic scale), active seats, or health score, switching `Metric` lenses on the fly while every dot flows along an interruptible spring.
- **Latency, duration, or score distributions across cohorts**: Split the swarm into horizontal bands via `GroupBy` and `GroupOrder` (region, tier, or environment) so medians and spreads compare cleanly along a shared x axis.
- **Interactive range brushing**: Drag horizontally across the plot to brush a value interval, read live brushed count and median in the summary bar, and inspect or filter matching records downstream.
- **Endpoint or SLA outlier inspection**: Combine `BeeswarmScale.Log` with `BeeswarmItem.Size` so dot area encodes traffic volume alongside a vertical target `ReferenceValue` line.

## When not to use

- **Thousands of dense records**: Once dot radii shrink toward `MinDotRadius` and rows saturate, individual dot inspection loses clarity; use [Range histogram slider](/arc/range-histogram-slider) or [Bar chart](/arc/bar-chart) instead.
- **Continuous trends over time**: use [Line chart](/arc/line-chart) or [Streamgraph](/arc/streamgraph).
- **Two continuous numeric variables** (x vs. y correlation): a beeswarm's y offset is collision-free packing jitter, not a second numeric axis.
- **Hierarchical parts of a whole**: use [Donut chart](/arc/donut-chart), [Sunburst](/arc/sunburst-chart), or [Treemap](/arc/treemap).
- **Exact multi-column attribute inspection and sorting**: pair `Beeswarm` with [Data grid](/arc/data-grid), or use `Data grid` directly when tabular cells matter most.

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

<Beeswarm Label="Customer accounts distribution"
          PlotHeight="300"
          Categories="@_categories"
          Metrics="@_metrics"
          MetricKey="@_activeMetric"
          GroupBy="@_activeGroup"
          GroupOrder="@_groupOrder"
          Items="@_accounts"
          ShowReferenceLine="true"
          ShowMedian="true"
          IsLegendVisible="true"
          OnBrushChanged="@HandleBrushChanged"
          OnItemInvokedDetail="@HandleDotInvoked" />
```

### Imperative C# usage

```csharp
var chart = new Beeswarm
{
    Label = "Customer accounts distribution",
    PlotHeight = 300,
    Categories =
    [
        new BeeswarmCategory("enterprise", "Enterprise"),
        new BeeswarmCategory("growth", "Growth"),
        new BeeswarmCategory("starter", "Starter"),
    ],
    Metrics =
    [
        new BeeswarmMetric("mrr", "Monthly recurring revenue", BeeswarmScale.Log, v => $"${v:N0}"),
        new BeeswarmMetric("seats", "Active seats", BeeswarmScale.Linear, v => $"{v:N0} seats"),
    ],
    MetricKey = "mrr",
    GroupBy = "region",
    ReferenceValue = 5_000,
    ReferenceLabel = "Target",
    Items = accounts,
    OnBrushChanged = (range, items) => UpdateFilteredCohort(range, items),
};
```

## Examples

### Grouped cohorts & target reference line

Split the swarm into ordered horizontal bands with `GroupBy` and `GroupOrder` while anchoring a dashed vertical target reference line (`ReferenceValue` and `ReferenceLabel`) across every cohort alongside per-row median markers.

<Demo name="Grouped cohorts & target reference line" />

### Area size encoding & logarithmic latency outliers

Combine `BeeswarmScale.Log` with `BeeswarmItem.Size` so dot area scales proportionally with payload volume while guaranteeing zero overlap across orders of magnitude.

<Demo name="Area size encoding & logarithmic latency outliers" />

## Anatomy and states

### Anatomy

1. **Live summary line (`IsSummaryVisible`)**: Displays the visible item count and median at rest, or the brushed count, interval, share, and a clickable `Clear` pill while a brush is active. Customize via `Summarize`.
2. **Packed dot rows**: Each visible item sits at its exact horizontal coordinate packed symmetrically around the row centerline, colored in category order (`Series1..4` unless `BeeswarmCategory.Color` is set). Dot radii automatically scale down from `DotRadius` (`5 px`) toward `MinDotRadius` (`1.4 px`) when rows are dense.
3. **Reference line (`ShowReferenceLine`)**: A dashed vertical guide across all rows—showing the visible median by default, or an explicit `ReferenceValue` with `ReferenceLabel`.
4. **Range brush overlay**: A tinted horizontal selection band with left and right resize grips (`BrushHandleWidth`) created by dragging horizontally across the plot.
5. **X axis and ticks**: Linear (`BeeswarmScale.Linear`) or base-10 logarithmic (`BeeswarmScale.Log`) ticks formatted via the active metric's `TickFormatter` or the chart's `TickFormatter` / `ValueFormatter`.
6. **Interactive category legend (`IsLegendVisible` / `ShowLegend`)**: Toggle chips below the x axis that isolate a category on hover/focus (`IsolateCategory`) and hide or restore it on click (`ToggleCategory`).

### Multi-metric lenses, brushing & imperative control

- Give each `BeeswarmItem` a stable `Id`, a `Values` dictionary keyed by metric key, and a `Groups` dictionary keyed by `GroupBy` attribute. Switching `Metric` / `MetricKey` or `GroupBy` animates every matching dot along its own spring, and automatically clears any active brush because the x-axis units changed.
- Control brushing externally with `Brush` (or `BrushStart` / `BrushEnd`), or call `SetBrush(range)` and `ClearBrush()` imperatively. Read `BrushedItems`, `ActiveBrush`, `CurrentPlacement`, `Summary`, `ActiveIndex`, `IsolatedCategory`, and `IsSpringAnimating` at any time.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

### Best practices

- Assign stable `Id` values to every `BeeswarmItem` so changing `Metric`, `GroupBy`, or `HiddenCategories` smoothly transitions existing dots rather than snapping.
- Use `BeeswarmScale.Log` when positive values span multiple orders of magnitude (such as MRR or tail latencies).
- Keep `GroupBy` cardinalities concise (2–6 bands) and set `GroupOrder` so cohorts appear in a predictable business order.
- Set `Label` to describe the distribution for screen readers (for example `"Customer accounts distribution"`).

## Motion

- On initial reveal and whenever `Metric`, `GroupBy`, or `HiddenCategories` changes, dots flow along interruptible springs (`s_flowSpring`, `0.44 s`) in a left-to-right wave (`0.16 s`), while hidden dots shrink away cleanly in place.
- Floating tooltips glide smoothly across dots on `ArcMotionPresets.Snappy`.
- All vector, typography, brush, tooltip, and spring rendering execute directly on `DrawingSurface` via `InvalidatePaint` driven by AwAUI's `UIClock` with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring waves, **Reduced** snaps dot positions with brief fades, and **Off** updates immediately.

## Accessibility and keyboard

- **Semantic roles**: The plot surface exposes `role="group"` with `aria-label` set from `Label` (or `Title`) and `aria-live="polite"` announcements for active dots and summary counts.
- **Interactive legend**: Each category toggle button exposes `aria-pressed` and updates `HiddenCategories` cleanly; brushing dims unselected dots while rendering crisp border handles so selection never relies on color alone.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Focuses the plot on the active/lowest-value dot, then moves through the category legend toggles. |
| `ArrowLeft` / `ArrowRight` | Steps to the previous or next dot in ascending x-value order. |
| `ArrowUp` / `ArrowDown` | Moves to the nearest dot at a similar x coordinate in the adjacent row (or vertically when ungrouped). |
| `Shift` + `ArrowLeft` / `ArrowRight` / `Home` / `End` | Creates or extends a horizontal range brush from the anchor dot. |
| `Home` / `End` | Jumps to the lowest or highest visible dot. |
| `Enter` or `Space` | Invokes the active dot (`OnItemInvoked` / `OnItemInvokedDetail`), or toggles a focused category legend chip. |
| `Escape` | Clears the active dot highlight and any active horizontal range brush. |

## API reference

Public properties and callbacks on `Beeswarm`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AxisHeight` | `float` | `28` | Height in pixels reserved below the plot for the x axis and tick labels. |
| `Brush` | `BeeswarmRange?` | `null` | Controlled horizontal brushed range in active metric units, or `null` when uncontrolled/cleared. |
| `BrushEnd` | `double?` | `null` | Controlled upper bound of the brushed range in active metric units. |
| `BrushHandleWidth` | `float` | `6` | Visual width in pixels of the left and right range brush resize grips. |
| `BrushStart` | `double?` | `null` | Controlled lower bound of the brushed range in active metric units. |
| `Description` | `string?` | `null` | Optional card subtitle rendered below `Title`. |
| `DotGap` | `float` | `1.5` | Minimum clearance in pixels between neighbouring packed dots. |
| `DotRadius` | `float` | `5` | Maximum dot radius in pixels; shrinks responsively until the densest row fits its band. |
| `EmptyLabel` | `string` | `"Nothing to show"` | Message shown when there are no visible items or every category is hidden. |
| `GroupBy` | `string?` | `null` | Attribute key in `BeeswarmItem.Groups` used to split the swarm into horizontal row bands. |
| `HeaderGap` | `float` | `10` | Space in pixels between the summary line and the plot, and between the axis and the legend. |
| `Height` | `float` | `240` | Plot height in pixels (legacy alias when `PlotHeight` is not explicitly set). |
| `HitRadius` | `float` | `24` | Maximum distance in pixels from the pointer to pick the nearest dot. |
| `IsLegendVisible` | `bool` | `true` | Official Arc alias for `ShowLegend`. |
| `IsSummaryVisible` | `bool` | `true` | Shows the live summary readout above the plot. |
| `Label` | `string?` | `null` | Names the chart for assistive technology, such as `"Customer accounts distribution"`. |
| `Metric` | `BeeswarmMetric?` | `null` | Active measure on the x axis. |
| `MetricKey` | `string?` | `null` | Optional metric key string selecting from `Metrics` (takes precedence over `Metric` when set). |
| `MinDotRadius` | `float` | `1.4` | Smallest dot radius in pixels when packing dense populations. |
| `PlotHeight` | `double?` | `240` | Plot height in logical pixels shared across all rows. |
| `ReferenceLabel` | `string?` | `null` | Optional caption for the vertical reference line (defaults to `"Median"` or `"Ref"`). |
| `ReferenceValue` | `double?` | `null` | Explicit value for the vertical reference line in active metric units; `null` uses the visible median. |
| `RowGap` | `float` | `12` | Vertical space in pixels between grouped rows. |
| `Scale` | `BeeswarmScale` | `Linear` | Fallback horizontal scale (`Linear` or `Log`) when no active `BeeswarmMetric` overrides it. |
| `ShowLegend` | `bool` | `true` | Shows the interactive category legend toggles below the x axis. |
| `ShowMedian` | `bool` | `true` | Shows overall median reference and per-row median ticks in grouped mode. |
| `ShowReferenceLine` | `bool` | `true` | Draws a vertical dashed reference line across the plot. |
| `Title` | `string?` | `null` | Optional card title rendered above the chart. |
| `TooltipGap` | `float` | `12` | Space in pixels between the active dot and its floating tooltip. |
| `Unit` | `string` | `""` | Unit suffix appended when formatting values without a metric-specific formatter. |
| `Width` | `float` | `520` | Explicit chart width in pixels; stretches responsively to the container when unset. |
| `Categories` | `IReadOnlyList<BeeswarmCategory>?` | `null` | Category definitions controlling legend order and `Series1..4` dot colors. |
| `GroupOrder` | `IDictionary<string, IReadOnlyList<string>>?` | `null` | Preferred row ordering per `GroupBy` attribute; unlisted values follow in order of appearance. |
| `HiddenCategories` | `IReadOnlyList<string>?` | `null` | Controlled list of hidden category keys. |
| `Items` | `IReadOnlyList<BeeswarmItem>` | `[]` | Items plotted as collision-free dots; stable `Id` values let dots flow along springs across layout changes. |
| `Metrics` | `IReadOnlyList<BeeswarmMetric>?` | `null` | Named measures the x axis can display, each with its own `Linear`/`Log` scale and formatters. |
| `FormatValue` | `Func<double, string>?` | `null` | Legacy alias for `ValueFormatter`. |
| `OnActiveItemChanged` | `Action<BeeswarmItemEventArgs>?` | `null` | Raised when the hovered or keyboard-focused dot changes or clears. |
| `OnBrushChanged` | `Action<BeeswarmRange?, IReadOnlyList<BeeswarmItem>>?` | `null` | Raised live while creating, resizing, moving, or clearing the horizontal range brush. |
| `OnHiddenCategoriesChanged` | `Action<IReadOnlyList<string>>?` | `null` | Raised when legend toggles or `ToggleCategory` hide or restore categories. |
| `OnItemInvoked` | `Action<BeeswarmItem?>?` | `null` | Raised when a dot is invoked via click, `Enter`, or `Space` (single-item callback). |
| `OnItemInvokedDetail` | `Action<BeeswarmItemEventArgs>?` | `null` | Raised when a dot is invoked with rich metadata (`Item`, `Value`, `Category`, `Row`). |
| `Summarize` | `Func<IReadOnlyList<BeeswarmItem>, bool, string>?` | `null` | Custom formatter for the live summary line above the plot. |
| `TickFormatter` | `Func<double, string>?` | `null` | Fallback formatter for x-axis tick labels when the active metric defines none. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Fallback formatter for tooltip, summary, and accessible values when the active metric defines none. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveBrush` | `BeeswarmRange?` | `null` | Read-only active brushed range in metric units, or `null`. |
| `ActiveIndex` | `int` | `-1` | Read-only index of the currently hovered or focused dot in ascending value order (`-1` when none). |
| `BrushedItems` | `IReadOnlyList<BeeswarmItem>` | `[]` | Read-only list of currently brushed items in ascending value order. |
| `CurrentPlacement` | `BeeswarmPlacement?` | `null` | Read-only deterministic placement snapshot (`null` before first layout). |
| `IsSpringAnimating` | `bool` | `false` | Read-only flag indicating whether dot or tooltip springs are actively ticking. |
| `IsolatedCategory` | `string?` | `null` | Read-only category key currently isolated via legend hover or focus. |
| `Summary` | `string` | `""` | Read-only live summary text shown above the plot and exposed to assistive technology. |

## Supporting types

### `BeeswarmCategory` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Category identifier matched against `BeeswarmItem.Category`. |
| `Label` | `string` | `—` | Display name shown in the legend, tooltip, and assistive announcements. |
| `Color` | `Color?` | `null` | Optional explicit dot color overriding the default `Series1..4` palette. |

### `BeeswarmDotPlacement` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `StableKey` | `string` | `—` | Unique key used to track dot identity across metric and grouping springs. |
| `Item` | `BeeswarmItem` | `—` | Source `BeeswarmItem` represented by this dot. |
| `Value` | `double` | `0` | Resolved numeric value plotted on the x axis. |
| `X` | `float` | `0` | Computed horizontal center coordinate in logical pixels. |
| `Y` | `float` | `0` | Computed vertical center coordinate in logical pixels. |
| `OffsetY` | `float` | `0` | Symmetric vertical packing offset from the row centerline. |
| `Radius` | `float` | `0` | Effective packed dot radius in logical pixels. |
| `CategoryIndex` | `int` | `0` | Resolved palette/category index for this dot. |
| `RowIndex` | `int` | `0` | Zero-based grouped row index (`0` when ungrouped). |
| `OrderIndex` | `int` | `0` | Zero-based index of this dot in ascending x-value order. |

### `BeeswarmItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identity so dots flow along springs when the metric, grouping, or data change. |
| `Label` | `string` | `—` | Display name shown in the tooltip and announced to assistive technology. |
| `Category` | `string` | `—` | Category key matching `BeeswarmCategory.Key`. |
| `Value` | `double` | `0` | Direct measure value used when `Metric` is not specified or absent from `Values`. |
| `Size` | `double?` | `null` | Optional positive value encoding dot area; when present on any visible item, dot radii scale without overlap. |
| `Group` | `string?` | `null` | Direct row group name used when `GroupBy` is `null`. |
| `Values` | `IDictionary<string, double>` | `{}` | Measure values keyed by `BeeswarmMetric.Key`. |
| `Groups` | `IDictionary<string, string>` | `{}` | Row-grouping attributes keyed by `GroupBy`. |

### `BeeswarmItemEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Item` | `BeeswarmItem?` | `null` | Active or invoked item (`null` when selection clears). |
| `Value` | `double` | `0` | Resolved numeric value for the active metric. |
| `Category` | `string?` | `null` | Category key of the active item. |
| `Row` | `string?` | `null` | Row group label when grouped, or `null`. |

### `BeeswarmMetric` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Unique measure key matched against `BeeswarmItem.Values` and `MetricKey`. |
| `Label` | `string` | `—` | Display label shown in tooltips and metric pickers. |
| `Scale` | `BeeswarmScale` | `Linear` | Horizontal axis scale (`Linear` or `Log`). |
| `Unit` | `string?` | `null` | Optional unit suffix when no `ValueFormatter` is provided. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Formatter for tooltip, summary, and accessible value strings. |
| `TickFormatter` | `Func<double, string>?` | `null` | Optional custom formatter for x-axis tick labels; falls back to `ValueFormatter` or compact numbers. |

### `BeeswarmPlacement` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Dots` | `BeeswarmDotPlacement[]` | `[]` | Computed collision-free dot coordinates in ascending x order. |
| `Rows` | `BeeswarmRowPlacement[]` | `[]` | Computed horizontal row bands and per-row statistics. |
| `Categories` | `BeeswarmCategory[]` | `[]` | Configured categories in legend order. |
| `ResolvedCategories` | `BeeswarmResolvedCategory[]` | `[]` | Resolved categories with counts, hidden state, and palette indices. |
| `Ticks` | `BeeswarmTick[]` | `[]` | Computed x-axis tick positions and values. |
| `Scale` | `BeeswarmScale` | `Linear` | Effective axis scale used for this placement. |
| `DomainMin` | `double` | `0` | Minimum numeric domain value plotted on the x axis. |
| `DomainMax` | `double` | `0` | Maximum numeric domain value plotted on the x axis. |
| `LogMin` | `double` | `0` | Base-10 log lower domain bound when `Scale` is `Log`. |
| `LogMax` | `double` | `0` | Base-10 log upper domain bound when `Scale` is `Log`. |
| `PlotLeft` | `float` | `0` | Left pixel boundary of the plot area. |
| `PlotRight` | `float` | `0` | Right pixel boundary of the plot area. |
| `PlotTop` | `float` | `0` | Top pixel boundary of the plot area. |
| `PlotBottom` | `float` | `0` | Bottom pixel boundary of the plot area. |
| `RowLabelWidth` | `float` | `0` | Computed gutter width reserved for row labels (`0` in compact header mode). |
| `CompactRowHeaders` | `bool` | `false` | `true` when width is below `420 px` and row labels sit above each band. |
| `BaseRadius` | `float` | `5` | Effective base dot radius after fitting the densest row. |
| `EffectiveGap` | `float` | `1.5` | Effective inter-dot gap in logical pixels. |
| `HasSizeEncoding` | `bool` | `false` | `true` when at least one visible item provides `BeeswarmItem.Size`. |
| `Stats` | `BeeswarmStats` | `default` | Aggregate summary statistics across all visible dots. |

### `BeeswarmRange` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Start` | `double` | `0` | Lower bound of the brushed interval in active metric units. |
| `End` | `double` | `0` | Upper bound of the brushed interval in active metric units. |
| `Span` | `double` | `0` | Computed width (`End - Start`) of the brushed interval. |

### `BeeswarmResolvedCategory` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Category identifier key. |
| `Label` | `string` | `—` | Display label shown on the legend chip. |
| `FixedColor` | `Color?` | `null` | Explicit override color if specified on `BeeswarmCategory`. |
| `PaletteIndex` | `int` | `0` | Palette slot index (`0..3` for `Series1..4`). |
| `TotalCount` | `int` | `0` | Total items belonging to this category. |
| `VisibleCount` | `int` | `0` | Currently visible items in this category. |
| `IsHidden` | `bool` | `false` | `true` when toggled off in `HiddenCategories`. |

### `BeeswarmRowPlacement` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label for the grouped row band. |
| `Index` | `int` | `0` | Zero-based row band index. |
| `Top` | `float` | `0` | Top pixel coordinate of the row band. |
| `Bottom` | `float` | `0` | Bottom pixel coordinate of the row band. |
| `CenterY` | `float` | `0` | Vertical centerline coordinate around which dots pack. |
| `Count` | `int` | `0` | Number of visible dots inside this row. |
| `Median` | `double` | `0` | Median metric value of dots inside this row. |
| `Key` | `string` | `—` | Raw grouping attribute value for this row. |
| `Mean` | `double` | `0` | Arithmetic mean metric value of dots inside this row. |
| `DotIndices` | `int[]` | `[]` | Indices into `BeeswarmPlacement.Dots` belonging to this row. |

### `BeeswarmScale` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Linear` | `0` | Linear spacing proportional to raw metric values. |
| `Log` | `1` | Base-10 logarithmic spacing for positive values spanning orders of magnitude. |

### `BeeswarmStats` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Count` | `int` | `0` | Total number of visible items. |
| `Sum` | `double` | `0` | Sum of visible item values. |
| `Mean` | `double` | `0` | Arithmetic mean of visible item values. |
| `Median` | `double` | `0` | Median of visible item values. |
| `Min` | `double` | `0` | Minimum visible item value. |
| `Max` | `double` | `0` | Maximum visible item value. |

### `BeeswarmTick` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | Numeric tick value in active metric units. |
| `X` | `float` | `0` | Horizontal pixel position of the tick mark. |

## Related

- [Range histogram slider](/arc/range-histogram-slider): Aggregated histogram bar filter for high-volume distributions.
- [Ridgeline](/arc/ridgeline): Stacked smooth density curves for comparing distributions across cohorts.
- [Chord diagram](/arc/chord-diagram): Bilateral matrix flows around a ring with interactive isolation.
- [Data grid](/arc/data-grid): Virtualized spreadsheet table for inspecting, filtering, and sorting exact item attributes.

## Source

- `src/AwA.Arc.AdvancedCharts/Beeswarm.cs`
- NuGet package: `AwAUI.Arc.AdvancedCharts`
