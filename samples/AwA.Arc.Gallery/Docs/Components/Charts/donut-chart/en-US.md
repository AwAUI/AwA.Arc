---
title: "Donut chart"
summary: "Segmented circular ring chart with centered metric readout, automatic 'Other' grouping, and synchronized interactive legend."
---

<Demo name="Visits by source" />

## When to use

`DonutChart` shows how a single whole divides into two to six parts. The ring conveys relative proportions at a glance, the synchronized `DonutChartLegend` lists each category's exact value and share, and the center readout displays either the total at rest or the hovered/pinned slice.

- **Traffic sources on a marketing overview**: visualize where weekly visits came from (Search, Direct, Social, Email) while small slices below `GroupBelow` automatically fold into `Other` instead of forming unreadable slivers.
- **Spend by category on a finance page**: review monthly costs across Salaries, Cloud hosting, Marketing, and Software, using `LegendAction="DonutLegendAction.Select"` to pin a category in the center readout.
- **Storage consumption on an admin console**: compare project storage shares and let workspace owners toggle segments off (`DonutLegendAction.Toggle`) to inspect remaining capacity ratios.
- **Ticket status mix in a support dashboard**: switch datasets smoothly between current and previous periods so existing arcs morph directly to their new angles rather than remounting.

## When not to use

- **Many categories or precise rank comparison**: use [Bar chart](/arc/bar-chart) when comparing more than six parts or when exact bar lengths matter more than angular share.
- **A single reading against operational limits**: use [Gauge](/arc/gauge) for threshold bands on a radial scale, or [Usage meter](/arc/usage-meter) for billing quota consumption.
- **Composition changes over time**: use [Streamgraph](/arc/streamgraph) or [Line chart](/arc/line-chart) when tracking how shares evolve across periods.
- **Unit-counted grids out of 100**: use [Waffle chart](/arc/waffle-chart) when each percentage point reads better as discrete cells.
- **Deep nested hierarchies**: use [Treemap](/arc/treemap) when users need drill-down across parent and child groups.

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

<DonutChart Label="Visits by source"
            TotalLabel="Total"
            Unit="visits"
            Data="@_sources"
            HiddenKeys="@_hiddenKeys.Value"
            OnHiddenKeysChanged="@(keys => _hiddenKeys.Value = keys)" />

@code {
    readonly ChartDatum[] _sources = DonutChartDemo.VisitsBySource;
    readonly State<IReadOnlyList<string>> _hiddenKeys = new(Array.Empty<string>());
}
```

### Programmatic C# usage

```csharp
var donut = new DonutChart
{
    Label = "Spend by category",
    TotalLabel = "Total",
    Unit = "USD",
    LegendAction = DonutLegendAction.Select,
    ActiveKey = "cloud",
    ValueFormatter = v => $"${v:#,##0}",
    Data =
    [
        new ChartDatum("Salaries", 9800),
        new ChartDatum("Cloud hosting", 4120),
        new ChartDatum("Marketing", 2250),
        new ChartDatum("Software", 1350),
        new ChartDatum("Office", 640),
        new ChartDatum("Travel", 380),
    ],
    OnActiveKeyChanged = key => Console.WriteLine($"Pinned slice: {key}"),
};
```

## Examples

### Select mode (pinned slice)

Set `LegendAction` to `DonutLegendAction.Select` so clicking a legend row or ring segment pins `ActiveKey` while hovering other rows previews them smoothly without clearing the pin.

<Demo name="Select mode (pinned slice)" />

### Ring only

Hide the legend (`ShowLegend = false`) and override `CenterValue` / `CenterLabel` for compact quota rings; the ring itself remains directly keyboard-navigable with arrow keys, `Enter`, and `Escape`.

<Demo name="Ring only" />

### Empty state

When no positive values are present, `DonutChart` displays a calm muted track ring with the customizable `EmptyLabel` centered inside.

<Demo name="Empty state" />

## Anatomy and states

`DonutChart` renders onto retained `DrawingSurface` canvases with zero per-frame DOM rebuilds (`BuildCount` stays constant across reveal, hover, pop-out, and toggle reflows):

1. **Ring** (`Size` / `Diameter` 208 px, `Thickness` / `RingThickness` 24 px): parallel-gapped annular sectors with rounded corner fillets, scaling down automatically inside narrower containers.
2. **Center readout**: three fixed-height lines in the ring center — `TotalLabel`, formatted total (or `CenterValue` / `CenterLabel` override), and `Unit` at rest; swaps with a rolling-drum transition to the hovered or pinned slice's label, value, and percentage share (`"<1%"` for tiny positive shares).
3. **Synchronized legend** (`ShowLegend`): sits beside the ring at `>= 460 px` and stacks cleanly below at narrower widths; rows toggle visibility (`Toggle`) with last-visible-slice protection or pin selection (`Select`).
4. **Automatic "Other" grouping** (`GroupBelow` 0.04, `MaxSegments` 6, `OtherLabel` `"Other"`): folds small segments into `Other` whenever at least two qualify, listing grouped `Members` in tooltips and announcements.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **First view**: segments sweep out clockwise from 12 o'clock on staggered springs when `AnimateOnMount = true`.
- **Dataset & visibility updates**: existing arcs morph smoothly between start and end angles while newly added slices open and hidden slices close cleanly to zero.
- **Hover & focus pop-out**: active slices lift radially outward (+4 px lift and +2 px growth) while sibling slices dim softly; the center readout rolls smoothly to the active metric.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays sweeps, radial lifts, and rolling center text; **Reduced** and **Off** snap directly to the resolved angles and text. All timing runs on `UIClock`.

## Accessibility and keyboard

- When `ShowLegend = false`, the ring canvas exposes `role="group"`, `aria-roledescription="donut chart"`, and `aria-label` instructions for arrow-key exploration.
- When `ShowLegend = true`, each legend row acts as a keyboard stop with its label, formatted value, percentage share, and hidden/selected state, plus an accessible `Summary` and `DataTableText`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between legend rows (or onto the ring when `ShowLegend = false`). |
| `ArrowDown` / `ArrowRight` | Advances to the next visible legend row or ring segment (wrapping around). |
| `ArrowUp` / `ArrowLeft` | Moves to the previous visible legend row or ring segment (wrapping around). |
| `Home` / `End` | Jumps to the first or last visible segment. |
| `Enter` / `Space` | In `Toggle` mode: shows/hides the segment (refusing to hide the last visible slice). In `Select` mode: pins/unpins `ActiveKey`. |
| `Escape` | Clears preview focus and releases any pinned slice. |

## Responsive and performance notes

- **Responsive**: `DonutChart` measures its own width and switches automatically between side-by-side layout (`>= 460 px`) and stacked ring-above-legend layout (`< 460 px`), scaling down `Size` proportionally inside tight cards.
- **Performance**: polar annulus hit-testing and arc geometry execute directly inside `DrawingSurface.PaintSurface` with zero per-frame DOM rebuilds or allocations.

## API reference

Public properties and callbacks on `DonutChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveKey` | `string?` | `null` | Controlled or initial pinned segment key. |
| `AnimateOnMount` | `bool` | `true` | Plays the staggered spring sweep entrance animation on mount under `Full` motion. |
| `CenterLabel` | `string?` | `null` | Center label at rest (overrides `TotalLabel` when non-null). |
| `CenterValue` | `string?` | `null` | Optional override for the centered figure when no segment is active. |
| `Diameter` | `double` | `208` | Alias for `Size`. |
| `EmptyLabel` | `string` | `"No data yet"` | Center label shown when the chart has no positive values. |
| `Frameless` | `bool` | `false` | When true, omits the default card border, background, and shadow for seamless embedding. |
| `GroupBelow` | `double` | `0.04` | Segments below this share fold into `"Other"` when at least two qualify. |
| `Label` | `string?` | `null` | Accessible chart name used in ARIA labels and `Summary`. |
| `LegendAction` | `DonutLegendAction` | `Toggle` | Clicking a legend row toggles visibility (`Toggle`) or pins selection (`Select`). |
| `MaxSegments` | `int` | `6` | Maximum number of drawn segments, counting `"Other"`. |
| `OtherLabel` | `string` | `"Other"` | Label for the grouped small-parts segment. |
| `RingThickness` | `double` | `24` | Alias for `Thickness`. |
| `ShowLegend` | `bool` | `true` | Displays the synchronized interactive `DonutChartLegend`. |
| `ShowTooltip` | `bool` | `true` | Shows the live hover readout preview in the ring center when hovering slices. |
| `Size` | `float` | `208` | Outer ring diameter in logical pixels. |
| `Thickness` | `float` | `24` | Ring stroke band thickness in logical pixels. |
| `TotalLabel` | `string` | `"Total"` | Center label at rest above the total. |
| `Unit` | `string?` | `null` | Unit word shown beneath the resting total and in screen-reader announcements. |
| `Data` | `IReadOnlyList<ChartDatum>` | `[]` | Ring segments with labels, numeric values, and optional color overrides. |
| `HiddenKeys` | `IReadOnlyList<string>?` | `null` | Controlled or initial hidden segment keys. |
| `OnActiveKeyChanged` | `Action<string>?` | `null` | Raised when the pinned active segment key changes. |
| `OnHiddenKeysChanged` | `Action<IReadOnlyList<string>>?` | `null` | Raised when legend toggles show or hide a segment. |
| `OnSliceClick` | `Action<DonutChartSlice>?` | `null` | Raised when a slice is clicked on the ring. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Custom formatter for center and legend values (defaults to `en-US` grouped). |
| `Class` | `string?` | `null` | Additional Tailwind CSS classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Announcement` | `string?` | `—` | Read-only accessible status sentence for the active or toggled slice. |
| `BuildCount` | `int` | `—` | Diagnostic counter of `Build()` executions (constant across hover, pop-out, and reflow). |
| `CenterLabelText` | `string` | `—` | Read-only resolved top line currently shown inside the ring center. |
| `CenterMetaText` | `string` | `—` | Read-only resolved bottom metadata line (unit or share of total) inside the ring center. |
| `CenterValueText` | `string` | `—` | Read-only resolved center numeric string currently displayed. |
| `CurrentActiveKey` | `string?` | `—` | Read-only currently pinned or active segment key. |
| `CurrentHiddenKeys` | `IReadOnlyList<string>` | `—` | Read-only list of currently hidden segment keys. |
| `CurrentKey` | `string?` | `—` | Read-only currently hovered or focused segment key. |
| `DataTableText` | `string` | `—` | Read-only tab-separated breakdown of visible slices, values, and shares. |
| `IsAnimating` | `bool` | `—` | Read-only flag indicating whether arc or center readout springs are currently moving. |
| `LegendBuildCount` | `int` | `—` | Diagnostic counter of `DonutChartLegend` rebuilds. |
| `LegendPaintCount` | `int` | `—` | Diagnostic counter of `DonutChartLegend` paint passes. |
| `PaintCount` | `int` | `—` | Diagnostic counter of ring `DrawingSurface` paint passes. |
| `Slices` | `IReadOnlyList<DonutChartSlice>` | `—` | Read-only resolved visible slices after `"Other"` grouping and filtering. |
| `Summary` | `string` | `—` | Read-only accessible summary sentence listing total and slice shares. |
| `Total` | `double` | `—` | Read-only sum of visible positive slice values. |

## Supporting types

### `ChartDatum` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Segment name displayed in the legend, center readout, and tooltips. |
| `Value` | `double` | `—` | Positive numeric value for the segment (non-positive values are ignored). |
| `Color` | `Color?` | `—` | Optional explicit slice color overriding the theme palette. |

### `DonutChartSlice` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Stable key identifying the slice (used in `ActiveKey` and `HiddenKeys`). |
| `Label` | `string` | `—` | Display label shown in the legend and center readout. |
| `Value` | `double` | `—` | Aggregated positive value of the slice. |
| `Color` | `Color?` | `—` | Resolved or explicit color assigned to the slice. |
| `DataIndex` | `int` | `—` | Zero-based index in the source `Data` collection (`-1` for grouped `"Other"`). |
| `Members` | `IReadOnlyList<DonutSliceMember>?` | `—` | Underlying items folded into this slice when grouped as `"Other"`. |

### `DonutLegendAction` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Toggle` | `0` | Shows or hides the segment; the remaining slices redistribute smoothly around the ring. |
| `Select` | `1` | Pins or unpins the segment as the active selection (`ActiveKey`). |

### `DonutSliceMember` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Stable key of the folded child datum. |
| `Label` | `string` | `—` | Display label of the folded child datum. |
| `Value` | `double` | `—` | Numeric value of the folded child datum. |

## Related

- [Bar chart](/arc/bar-chart): Compare discrete categories along a shared baseline when there are more than six parts.
- [Split bar](/arc/split-bar): Compact 44 px single-row 100% proportional composition bar.
- [Waffle chart](/arc/waffle-chart): Cell-based 100-unit grid for countable share comparisons.
- [Treemap](/arc/treemap): Squarified hierarchical rectangles for nested category drill-down.
- [Gauge](/arc/gauge): Radial arc indicator for a single reading against operational thresholds.

## Source

- `src/AwA.Arc.Charts/Charts/DonutChart.cs`
- NuGet package: `AwAUI.Arc`
