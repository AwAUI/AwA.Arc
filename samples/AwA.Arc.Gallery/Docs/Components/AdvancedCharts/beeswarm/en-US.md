---
title: "Beeswarm"
summary: "Deterministic collision-free dot distribution plot with linear/log scales, row grouping and drag brushing."
---

<Demo name="Customer accounts distribution" />

## When to use

`Beeswarm` — Deterministic collision-free dot distribution plot with linear/log scales, row grouping and drag brushing.

- Use when you need deterministic collision-free dot distribution plot with linear/log scales, row grouping and drag brushing.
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

### Grouped cohorts & target reference line

Split the swarm into ordered horizontal bands with GroupBy and GroupOrder while anchoring a dashed vertical target reference line across every cohort alongside per-row median markers.

<Demo name="Grouped cohorts & target reference line" />

### Area size encoding & logarithmic latency outliers

Combine BeeswarmScale.Log with BeeswarmItem.Size so dot area scales proportionally with payload volume while guaranteeing zero overlap across orders of magnitude.

<Demo name="Area size encoding & logarithmic latency outliers" />

## Anatomy and states

Use Beeswarm to reveal the true shape of a distribution—clusters, multimodal gaps, and individual outliers—without hiding records inside histogram bins. Pair multi-metric lenses with stable item Ids so switching measures or grouping cohorts animates every dot smoothly on springs.

`Beeswarm` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Switching the metric, grouping rows, or filtering categories sends every dot along its own interruptible spring in a left-to-right wave.
- All vector, typography, brush, tooltip, and spring rendering execute directly on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.
- Pair multi-metric lenses with stable item Ids so switching measures or grouping cohorts animates every dot smoothly on springs.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `group`.
- **ARIA attributes**: `aria-label`, `aria-live`, `aria-pressed`.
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

## Responsive and performance notes

- **Performance**: All vector, typography, brush, tooltip, and spring rendering execute directly on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `Beeswarm`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AxisHeight` | `float` | `28` | Height in pixels reserved below the plot for the x axis and tick labels (default 28). |
| `Brush` | `BeeswarmRange?` | `null` | Controlled horizontal brushed range in active metric units, or null when uncontrolled/cleared. |
| `BrushEnd` | `double?` | `null` | Controlled upper bound of the brushed range in active metric units. |
| `BrushHandleWidth` | `float` | `6` | Visual width in pixels of the left and right range brush resize grips (default 6). |
| `BrushStart` | `double?` | `null` | Controlled lower bound of the brushed range in active metric units. |
| `Description` | `string?` | `null` | Optional card subtitle rendered below Title. |
| `DotGap` | `float` | `1.5` | Minimum clearance in pixels between neighbouring packed dots (default 1.5). |
| `DotRadius` | `float` | `5` | Maximum dot radius in pixels; shrinks responsively until the densest row fits its band (default 5). |
| `EmptyLabel` | `string` | `"Nothing to show"` | Message shown when there are no visible items or every category is hidden (default "Nothing to show"). |
| `GroupBy` | `string?` | `null` | Attribute key in BeeswarmItem.Groups used to split the swarm into horizontal row bands. |
| `HeaderGap` | `float` | `10` | Space in pixels between the summary line and the plot, and between the axis and the legend (default 10). |
| `Height` | `float` | `240` | Plot height in pixels (legacy alias when PlotHeight is not explicitly set; default 240). |
| `HitRadius` | `float` | `24` | Maximum distance in pixels from the pointer to pick the nearest dot (default 24). |
| `IsLegendVisible` | `bool` | `true` | Official Arc alias for ShowLegend. |
| `IsSummaryVisible` | `bool` | `true` | Shows the live summary readout above the plot (default true). |
| `Label` | `string?` | `null` | Names the chart for assistive technology, such as "Customer accounts distribution". |
| `Metric` | `BeeswarmMetric?` | `null` | Active measure or metric key on the x axis. Accepts a BeeswarmMetric or a metric key string. |
| `MetricKey` | `string?` | `null` | Optional metric key string selecting from Metrics (takes precedence over Metric when set). |
| `MinDotRadius` | `float` | `1.4` | Smallest dot radius in pixels when packing dense populations (default 1.4). |
| `PlotHeight` | `double?` | `240` | Plot height in logical pixels shared across all rows (official Arc Preview uses 300). |
| `ReferenceLabel` | `string?` | `null` | Optional caption for the vertical reference line (defaults to "Median" when displaying the computed median, or "Ref" for explicit values). |
| `ReferenceValue` | `double?` | `null` | Explicit value for the vertical reference line in active metric units; null uses the median of visible items. |
| `RowGap` | `float` | `12` | Vertical space in pixels between grouped rows (default 12). |
| `Scale` | `BeeswarmScale` | `Linear` | Fallback horizontal scale (Linear or Log) when no active BeeswarmMetric overrides it. |
| `ShowLegend` | `bool` | `true` | Shows the interactive category legend toggles below the x axis (default true). |
| `ShowMedian` | `bool` | `true` | Shows overall median reference and per-row median ticks in grouped mode. |
| `ShowReferenceLine` | `bool` | `true` | Draws a vertical dashed reference line across the plot (default true: visible median unless ReferenceValue is set). |
| `Title` | `string?` | `null` | Optional card title rendered above the chart (legacy AwA.Arc convenience property). |
| `TooltipGap` | `float` | `12` | Space in pixels between the active dot and its floating tooltip (default 12). |
| `Unit` | `string` | `""` | Unit suffix appended when formatting values without a metric-specific formatter. |
| `Width` | `float` | `520` | Explicit chart width in pixels; when not explicitly set, the chart stretches responsively to its container width. |
| `Categories` | `IReadOnlyList<BeeswarmCategory>?` | `null` | Category definitions controlling legend order and Series1..4 dot colors. |
| `GroupOrder` | `IDictionary<string, IReadOnlyList<string>>?` | `null` | Preferred row ordering per GroupBy attribute; unlisted values follow in order of appearance. |
| `HiddenCategories` | `IReadOnlyList<string>?` | `null` | Controlled list of hidden category keys. |
| `Items` | `IReadOnlyList<BeeswarmItem>` | `[]` | Items plotted as collision-free dots; stable Id values let dots flow along springs across metric and grouping changes. |
| `Metrics` | `IReadOnlyList<BeeswarmMetric>?` | `null` | Named measures the x axis can display, each with its own Linear/Log scale and value/tick formatters. |
| `FormatValue` | `Func<double, string>?` | `null` | Legacy alias for ValueFormatter. |
| `OnActiveItemChanged` | `Action<BeeswarmItemEventArgs>?` | `null` | Raised when the hovered or keyboard-focused dot changes. |
| `OnBrushChanged` | `Action<BeeswarmRange?, IReadOnlyList<BeeswarmItem>>?` | `null` | Raised live while creating, resizing, moving, or clearing the horizontal range brush. |
| `OnHiddenCategoriesChanged` | `Action<IReadOnlyList<string>>?` | `null` | Raised when legend toggles hide or restore categories. |
| `OnItemInvoked` | `Action<BeeswarmItem>?` | `null` | Raised when a dot is invoked via click, Enter, or Space (legacy single-item signature). |
| `OnItemInvokedDetail` | `Action<BeeswarmItemEventArgs>?` | `null` | Raised when a dot is invoked via click, Enter, or Space with rich metadata (Item, Value, Category, Row). |
| `Summarize` | `Func<IReadOnlyList<BeeswarmItem>, bool, string>?` | `null` | Custom formatter for the live summary line above the plot. Receives the brushed items (or all visible items) and whether a brush is active. |
| `TickFormatter` | `Func<double, string>?` | `null` | Fallback formatter for x-axis tick labels when the active metric defines none. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Fallback formatter for tooltip, summary, and accessible values when the active metric defines none. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveBrush` | `BeeswarmRange?` | `not extracted` | Read-only active brush state exposed by the component. |
| `ActiveIndex` | `int` | `not extracted` | Read-only active index state exposed by the component. |
| `BrushedItems` | `IReadOnlyList<BeeswarmItem>` | `not extracted` | Currently brushed items in ascending value order, or an empty list when no brush is active. |
| `CurrentPlacement` | `BeeswarmPlacement?` | `not extracted` | Read-only current placement state exposed by the component. |
| `IsSpringAnimating` | `bool` | `not extracted` | Read-only is spring animating state exposed by the component. |
| `IsolatedCategory` | `string?` | `not extracted` | Read-only isolated category state exposed by the component. |
| `Summary` | `string` | `not extracted` | Live summary text shown above the plot and exposed to assistive technology. |

## Supporting types

### `BeeswarmCategory` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `Label` | `string` | `—` | Display name shown in the tooltip and announced to assistive technology. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |

### `BeeswarmDotPlacement` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `StableKey` | `string` | `—` | Text data supplied by the consuming application. |
| `Item` | `BeeswarmItem` | `—` | Structured data supplied by the consuming application. |
| `Value` | `double` | `—` | Direct measure value used when Metric is not specified or absent from Values. |
| `X` | `float` | `—` | Numeric value supplied by the consuming application. |
| `Y` | `float` | `—` | Numeric value supplied by the consuming application. |
| `OffsetY` | `float` | `—` | Numeric value supplied by the consuming application. |
| `Radius` | `float` | `—` | Numeric value supplied by the consuming application. |
| `CategoryIndex` | `int` | `—` | Numeric value supplied by the consuming application. |
| `RowIndex` | `int` | `—` | Numeric value supplied by the consuming application. |
| `OrderIndex` | `int` | `—` | Numeric value supplied by the consuming application. |

### `BeeswarmItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identity so dots flow along springs when the metric, grouping, or data change. |
| `Label` | `string` | `—` | Display name shown in the tooltip and announced to assistive technology. |
| `Category` | `string` | `—` | Category key matching Key. |
| `Value` | `double` | `—` | Direct measure value used when Metric is not specified or absent from Values. |
| `Size` | `double?` | `—` | Optional positive value encoding dot area; when present on any visible item, dot radii scale without overlap. |
| `Group` | `string?` | `—` | Direct row group name used when GroupBy is null. |
| `Values` | `IDictionary<string, double>` | `—` | Measure values keyed by Key. |
| `Groups` | `IDictionary<string, string>` | `—` | Row-grouping attributes keyed by GroupBy. |

### `BeeswarmItemEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Item` | `BeeswarmItem?` | `—` | Structured data supplied by the consuming application. |
| `Value` | `double` | `—` | Direct measure value used when Metric is not specified or absent from Values. |
| `Category` | `string?` | `—` | Category key matching Key. |
| `Row` | `string?` | `—` | Text data supplied by the consuming application. |

### `BeeswarmMetric` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `Label` | `string` | `—` | Display name shown in the tooltip and announced to assistive technology. |
| `Scale` | `BeeswarmScale` | `—` | Structured data supplied by the consuming application. |
| `Unit` | `string?` | `—` | Text data supplied by the consuming application. |
| `ValueFormatter` | `Func<double, string>?` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `TickFormatter` | `Func<double, string>?` | `—` | Optional custom formatter for x-axis tick labels; falls back to ValueFormatter or compact/grouped numbers. |

### `BeeswarmPlacement` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Dots` | `BeeswarmDotPlacement[]` | `—` | Collection data supplied by the consuming application. |
| `Rows` | `BeeswarmRowPlacement[]` | `—` | Collection data supplied by the consuming application. |
| `Categories` | `BeeswarmCategory[]` | `—` | Collection data supplied by the consuming application. |
| `ResolvedCategories` | `BeeswarmResolvedCategory[]` | `—` | Collection data supplied by the consuming application. |
| `Ticks` | `BeeswarmTick[]` | `—` | Collection data supplied by the consuming application. |
| `Scale` | `BeeswarmScale` | `—` | Structured data supplied by the consuming application. |
| `DomainMin` | `double` | `—` | Numeric value supplied by the consuming application. |
| `DomainMax` | `double` | `—` | Numeric value supplied by the consuming application. |
| `LogMin` | `double` | `—` | Numeric value supplied by the consuming application. |
| `LogMax` | `double` | `—` | Numeric value supplied by the consuming application. |
| `PlotLeft` | `float` | `—` | Numeric value supplied by the consuming application. |
| `PlotRight` | `float` | `—` | Numeric value supplied by the consuming application. |
| `PlotTop` | `float` | `—` | Numeric value supplied by the consuming application. |
| `PlotBottom` | `float` | `—` | Numeric value supplied by the consuming application. |
| `RowLabelWidth` | `float` | `—` | Numeric value supplied by the consuming application. |
| `CompactRowHeaders` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `BaseRadius` | `float` | `—` | Numeric value supplied by the consuming application. |
| `EffectiveGap` | `float` | `—` | Numeric value supplied by the consuming application. |
| `HasSizeEncoding` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Stats` | `BeeswarmStats` | `—` | Structured data supplied by the consuming application. |

### `BeeswarmRange` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Start` | `double` | `—` | Numeric value supplied by the consuming application. |
| `End` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Span` | `double` | `—` | Numeric value supplied by the consuming application. |

### `BeeswarmResolvedCategory` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `Label` | `string` | `—` | Display name shown in the tooltip and announced to assistive technology. |
| `FixedColor` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `PaletteIndex` | `int` | `—` | Numeric value supplied by the consuming application. |
| `TotalCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `VisibleCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `IsHidden` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `BeeswarmRowPlacement` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display name shown in the tooltip and announced to assistive technology. |
| `Index` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Top` | `float` | `—` | Numeric value supplied by the consuming application. |
| `Bottom` | `float` | `—` | Numeric value supplied by the consuming application. |
| `CenterY` | `float` | `—` | Numeric value supplied by the consuming application. |
| `Count` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Median` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `Mean` | `double` | `—` | Numeric value supplied by the consuming application. |
| `DotIndices` | `int[]` | `—` | Collection data supplied by the consuming application. |

### `BeeswarmScale` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Linear` | `0` | Linear spacing proportional to raw metric values. |
| `Log` | `1` | Base-10 logarithmic spacing for positive values spanning orders of magnitude. |

### `BeeswarmStats` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Count` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Sum` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Mean` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Median` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Min` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Max` | `double` | `—` | Numeric value supplied by the consuming application. |

### `BeeswarmTick` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `double` | `—` | Primary value carried by the model. |
| `X` | `float` | `—` | Numeric value supplied by the consuming application. |

## Related

- [Sunburst](/arc/sunburst-chart): Hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting.
- [Sankey flow](/arc/sankey-flow): Cubic Bézier flow ribbon diagram with interactive node path tracing and flow volume readout.
- [Funnel chart](/arc/funnel-chart): Multi-stage conversion funnel with step-to-step retention percentages and overall conversion readout.
- [Radar chart](/arc/radar-chart): Multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle.
- [Realtime stream](/arc/realtime-stream): Live UIClock-driven rolling telemetry area chart with play/pause control and current/avg/peak readouts.

## Source

- `src/AwA.Arc.AdvancedCharts/Beeswarm.cs`
- NuGet package: `AwAUI.Arc.AdvancedCharts`
