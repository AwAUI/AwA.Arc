---
title: "Streamgraph"
summary: "Flowing stacked streamgraph supporting Wiggle, Silhouette, and Zero baselines, 161-point range morphing, direct labels, and layer isolation."
---

<Demo name="Support tickets by topic" />

## When to use

`Streamgraph` visualizes how a total's composition shifts over time as flowing stacked layers. Each `StreamSeries` forms a continuous band along a shared category or time axis, allowing readers to spot seasonal swells, mix shifts, and surging topics while hovering or pressing arrow keys isolates individual layers for exact week-by-week inspection.

- **Support tickets by topic in an operations review**: stack `Billing`, `Login`, `Performance`, `Integrations`, and `Mobile` over 12, 26, or 52 weeks so a post-release surge in performance tickets stands out immediately.
- **Traffic by acquisition channel**: follow organic search, social, email, referral, and direct visits across campaigns and toggle noisy layers off via the interactive legend.
- **MRR by plan tier in a SaaS finance review**: visualize upgrades across Starter, Growth, and Enterprise tiers on `StreamOffset.Silhouette` or `StreamOffset.Zero`.
- **Seasonal demand across product categories**: use `ShowDirectLabels = true` so thick layers label themselves directly with crisp surface halos.

## When not to use

- **Exact comparisons between individual series on a shared baseline**: use [Line chart](/arc/line-chart) when comparing slopes or crossing values directly matters more than stacked flow.
- **Data containing negative values**: use [Line chart](/arc/line-chart), because stacked layers require non-negative quantities.
- **A few discrete periods or categories**: use [Bar chart](/arc/bar-chart) for quarterly or regional column comparisons.
- **Composition at a single snapshot in time**: use [Donut chart](/arc/donut-chart) or [Split bar](/arc/split-bar).
- **Observation distributions across groups**: use [Ridgeline](/arc/ridgeline) for kernel density curves rather than stacked time totals.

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

<Streamgraph Label="Support tickets by topic"
             Unit="tickets"
             CategoryLabel="Week"
             Offset="StreamOffset.Wiggle"
             ShowDirectLabels="true"
             Labels="@_labels"
             Series="@_series"
             HiddenSeries="@_hidden.Value"
             OnHiddenSeriesChanged="@(keys => _hidden.Value = keys)" />

@code {
    readonly (string[] Labels, StreamSeries[] Series) _data = StreamgraphDemo.BuildTopicsData(26);
    string[] _labels => _data.Labels;
    StreamSeries[] _series => _data.Series;
    readonly State<IReadOnlyList<string>> _hidden = new(Array.Empty<string>());
}
```

### Programmatic C# usage

```csharp
var stream = new Streamgraph
{
    Title = "MRR by plan tier ($K)",
    Unit = "k",
    Offset = StreamOffset.Silhouette,
    AnimateReveal = true,
    FormatValue = v => $"${v:0}K",
    Labels = ["Jan", "Feb", "Mar", "Apr", "May", "Jun"],
    Series =
    [
        new StreamSeries("enterprise", "Enterprise", [42, 46, 51, 56, 62, 68]),
        new StreamSeries("growth", "Growth", [34, 38, 41, 44, 48, 52]),
        new StreamSeries("starter", "Starter", [26, 28, 30, 29, 32, 34]),
    ],
};
```

## Examples

### Baseline stacking modes

Compare Byron & Wattenberg `StreamOffset.Wiggle` (minimum slope variance, leveled), `StreamOffset.Silhouette` (centered symmetry around the horizontal midpoint), and `StreamOffset.Zero` (flat-bottom stacked area in declaration order).

<Demo name="Baseline stacking modes" />

### Direct labels, custom formatting & reveal swell

Inline labels sit on each layer's thickest stretch with a crisp surface halo whenever thickness reaches `>= 19 px`. Enable `AnimateReveal = true` for the 0.9 s hairline-center swell animation and pass `FormatValue` for custom units.

<Demo name="Direct labels, custom formatting & reveal swell" />

## Anatomy and states

`Streamgraph` renders onto a retained `DrawingSurface` with zero per-frame DOM rebuilds:

1. **Legend** (`ShowLegend`): square-swatch toggle pills above the plot supporting hover preview (`ActiveSeriesKey`) and click hide/show (`HiddenSeries` / `OnHiddenSeriesChanged`).
2. **Stacked layers** (`Height` / `PlotHeight` 260 px, `Offset`): 3 to 8 non-negative `StreamSeries` separated by crisp 2 px surface-colored gaps and ordered inside-out (`Wiggle` / `Silhouette`) or bottom-up (`Zero`).
3. **Direct labels** (`ShowDirectLabels`): renders each layer's `Name` with a surface halo at its thickest point (`>= 19 px` vertical clearance).
4. **Crosshair & floating tooltip**: scrubbing glides a 1 px crosshair and multi-row tooltip highlighting the isolated layer alongside the visible total.
5. **Category axis** (`ShowXAxis`): non-overlapping labels in a 26 px row beneath the stream, keeping the newest label visible.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **First view**: when `AnimateReveal = true`, the stream swells outward from a horizontal center hairline on a 0.9 s overshoot-free spring.
- **Range & layer updates**: datasets of any length resample onto a shared 161-point monotone cubic grid so layers morph smoothly while hidden layers thin cleanly to zero and neighbors close over them.
- **Isolation & scrubbing**: hovering or navigating dims non-active layers softly while the crosshair and tooltip glide on springs.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays the center swell, 161-point morphs, and springs; **Reduced** jumps layer paths while retaining fast fade transitions; **Off** snaps immediately. All timing runs on `UIClock`.

## Accessibility and keyboard

- The plot host exposes `aria-label` instructions (`"Use left and right arrows to move through time, up and down to change layer"`) and updates `Announcement` with the active label, isolated layer value, visible layer count, and total.
- Legend toggle buttons expose `aria-pressed` and mark decorative swatches `aria-hidden="true"`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between legend layer toggles and the stream plot surface. |
| `ArrowLeft` / `ArrowRight` | Moves the scrub cursor backward or forward by one time step (`ArrowRight` from rest starts at the latest point). |
| `ArrowUp` / `ArrowDown` | Cycles layer isolation across visible series at the current time step. |
| `PageUp` / `PageDown` | Jumps backward or forward by roughly one-sixth of the range. |
| `Home` / `End` | Jumps to the first or last category in the stream. |
| `Enter` / `Space` | On a legend toggle: shows or hides that layer. |
| `Escape` | Clears the active scrub cursor and layer isolation. |

## Responsive and performance notes

- **Responsive**: leave `Width = 0` to fill container width; direct labels automatically hide on thin layers (`< 19 px`) while legend pills and tooltip rows remain complete.
- **Performance**: 161-point monotone cubic resampling occurs once per data change, keeping 3 to 8 layers smooth at 60 fps inside `DrawingSurface.PaintSurface` with zero DOM rebuilds.

## API reference

Public properties and callbacks on `Streamgraph`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AnimateReveal` | `bool` | `false` | When true, swells the stream out of a center hairline on mount (`0.9 s` spring). |
| `CategoryLabel` | `string?` | `null` | Optional category axis name (e.g. `"Week"`). |
| `Description` | `string?` | `null` | Optional subtitle displayed under `Title`. |
| `EmptyLabel` | `string` | `"No data"` | Message shown when the chart has no data. |
| `Height` | `float` | `260` | Height of the stream plot area in logical pixels. |
| `Label` | `string?` | `null` | Accessible chart name announced to assistive technology. |
| `Offset` | `StreamOffset` | `Wiggle` | Stacking baseline solver: `Wiggle` (Byron & Wattenberg, leveled), `Silhouette` (centered), or `Zero` (flat bottom). |
| `PlotHeight` | `float` | `260` | Alias for `Height`. |
| `ShowDirectLabels` | `bool` | `true` | Draws each layer's name with a surface halo at its thickest stretch when `>= 19 px` thick. |
| `ShowFrame` | `bool?` | `null` | Wraps in a bordered card when `Title` or `Description` is set (or explicitly `true`); `false` renders frameless. |
| `ShowLegend` | `bool` | `true` | Displays interactive square-swatch layer toggles above the plot. |
| `ShowXAxis` | `bool` | `true` | Shows non-overlapping category labels beneath the plot (26 px row). |
| `Title` | `string?` | `null` | Optional heading displayed above the legend and plot. |
| `Unit` | `string?` | `null` | Optional unit appended in the floating tooltip and screen-reader announcements (e.g. `"tickets"`). |
| `Width` | `float` | `0 (auto)` | Optional fixed plot width in logical pixels; `0` fills container width responsively. |
| `HiddenSeries` | `IReadOnlyList<string>?` | `null` | Optional controlled hidden layer keys; hidden layers thin smoothly to zero. |
| `Labels` | `IReadOnlyList<string>?` | `null` | Category / time axis labels aligned with each index in `Series`. |
| `Series` | `IReadOnlyList<StreamSeries>` | `[]` | Layered numeric series (`Key`, `Name`, `Values`, optional `Color`) stacked along the horizontal axis. |
| `FormatValue` | `Func<double, string>?` | `null` | Optional custom value formatter for tooltip rows and announcements. |
| `OnActiveIndexChanged` | `Action<int?, string>?` | `null` | Invoked when the scrubbed time index or isolated layer key changes. |
| `OnHiddenSeriesChanged` | `Action<IReadOnlyList<string>>?` | `null` | Invoked when legend toggles change the set of hidden series keys. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveIndex` | `int?` | `—` | Read-only active category index while scrubbing, or null at rest. |
| `ActiveSeriesKey` | `string?` | `—` | Read-only `Key` of the currently isolated or previewed layer, or null. |
| `Announcement` | `string` | `—` | Read-only accessible reading describing the scrubbed week, isolated layer, and visible total. |
| `IsMotionRunning` | `bool` | `—` | Read-only flag indicating whether swell, morph, or crosshair springs are running. |

## Supporting types

### `StreamOffset` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Wiggle` | `0` | Minimizes layer slopes for a flowing stream (Byron & Wattenberg), leveled so it never tilts. |
| `Silhouette` | `1` | Centers the stack symmetrically around the horizontal midpoint. |
| `Zero` | `2` | Stacks layers upwards from a flat zero baseline in declaration order. |

### `StreamSeries` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Stable identifier preserving layer identity across dataset updates and `HiddenSeries`. |
| `Name` | `string` | `—` | Display name shown in the legend, direct labels, and tooltips. |
| `Values` | `IReadOnlyList<double>` | `—` | Non-negative numeric observations aligned with `Labels`. |
| `Color` | `Color?` | `—` | Optional explicit layer color overriding the theme palette. |

## Related

- [Line chart](/arc/line-chart): Compare individual trajectories on a common zero baseline or plot signed data.
- [Bar chart](/arc/bar-chart): Compare discrete categories or a small number of periods.
- [Ridgeline](/arc/ridgeline): Compare overlapping observation distributions across groups.
- [Donut chart](/arc/donut-chart): Show proportional parts of a single snapshot total.

## Source

- `src/AwA.Arc.Charts/Charts/Streamgraph.cs`
- NuGet package: `AwAUI.Arc`
