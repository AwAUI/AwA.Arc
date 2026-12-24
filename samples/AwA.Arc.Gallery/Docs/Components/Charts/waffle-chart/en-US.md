---
title: "Waffle chart"
summary: "Proportional unit-grid waffle chart using largest-remainder allocation, color-free shape channels, and interactive legend isolation."
---

<Demo name="Electricity generation mix" />

## When to use

`WaffleChart` displays a whole as a grid of discrete, countable units so readers can see at a glance how many of the cells belong to each category. By default it uses a 10×10 grid where every cell represents one percent, allocated with the Hamilton largest-remainder method so counts always sum cleanly to the full grid, paired with an interactive legend that reports exact shares and supports hover/click isolation.

- **Invoice status on a billing summary**: Show the share of monthly invoices that are paid, pending, overdue, or failed on an account overview card. Readers count unit blocks faster than comparing narrow pie slices.
- **Support queue mix on an operations dashboard**: Track open tickets by priority or channel so small segments—such as 4% urgent escalations—remain clearly visible blocks instead of disappearing into thin slivers.
- **Energy or budget mix across periods**: Compare electricity generation by source or departmental budget allocation between years. Persistent cells belonging to the same `Key` stay anchored while changed cells travel to their new blocks.
- **Quota and seat usage in an admin console**: Configure a `5×20` or `10×50` grid so each cell maps to an exact seat, license, or credit rather than an abstract percentage.
- **Survey responses in a product study**: Visualize a compact yes/no/unsure split with `Decimals="1"` for precise share readouts in the legend without needing chart axes.

## When not to use

- **Shares that change over time**: Use [Line chart](/arc/line-chart) for trends or [Streamgraph](/arc/streamgraph) when multiple shares evolve across dates. A waffle grid captures a single snapshot.
- **Many categories requiring exact side-by-side comparison**: Use [Bar chart](/arc/bar-chart). Beyond six categories, smaller groups have too few cells to compare accurately and palette/shape channels begin to repeat.
- **Nested hierarchies with drill-down**: Use [Treemap](/arc/treemap) when parts break down further into subcategories.
- **A single proportional ring with a centered total**: Use [Donut chart](/arc/donut-chart) when a compact circular footprint and a central KPI summary work better.
- **Single-task progress or a single quota against a plan limit**: Use [Progress](/arc/progress) for task completion or [Usage meter](/arc/usage-meter) for a single resource limit.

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

<WaffleChart Label="Electricity generation, 2023"
             Title="Electricity generation"
             Description="Each unit tile represents 1% via Hamilton allocation"
             Unit="TWh"
             Categories="@_mix"
             AccentKey="coal"
             OnActiveChanged="@HandleActiveChanged" />
```

### Imperative C# usage

```csharp
var chart = new WaffleChart
{
    Label = "Browser share",
    Title = "Browser share",
    AccentKey = WaffleChart.NoAccent,
    Decimals = 1,
    Categories =
    [
        new("chrome", "Chrome", 65.4),
        new("safari", "Safari", 18.6),
        new("other", "Other", 16.0),
    ],
    OnActiveChanged = (key, category) =>
    {
        Console.WriteLine($"Pinned: {category?.Label ?? "none"}");
    },
};
```

`WaffleChart` renders its grid and interactive legend onto two retained AwAUI `DrawingSurface` layers (`arc-waffle-grid` and `arc-waffle-legend`) with transparent semantic `<button>` overlays for legend items, ensuring zero per-frame DOM rebuilds while preserving full keyboard and screen-reader support.

### Anatomy

1. **Optional card header** (`Title`, `Description`): Renders a bold `Title` and muted `Description` above the chart row. By default the outer container uses Arc's panel surface, border, and resting shadow; set `Frameless="true"` to embed the grid and legend directly inside an existing card.
2. **Grid** (`Rows` × `Columns`): Discrete unit cells sized by `CellSize` (default `20` px) with `CellGap` spacing (default `3` px). Default `10×10` yields 100 cells (1% per cell).
3. **Color-free shape channel** (`ShowShapeChannel`): When enabled (default `true`), the accent category uses `Square` (22% corner radius) while non-accent categories cycle through `Square`, `Round` (circular disc), and `Framed` (rounded square with an inner 0.75 px surface ring), keeping adjacent categories distinguishable even in grayscale.
4. **Interactive legend** (`ShowLegend` / `IsLegendVisible`): Displays each category with a 10 px shape-matched swatch, truncated label (full text preserved in tooltips and accessible labels), and tabular rolling percentage. Rows are at least `36` px tall with `2` px spacing and wrap below the grid when space is narrow.
5. **Cursor highlight ring**: A `2` px surface gap and `1.5` px foreground ring (at 55% opacity) around the hovered or keyboard-focused cell.
6. **Floating tooltip**: A spring-gliding card (`SurfaceRaised`, `Border`, soft drop shadow) showing the swatch, category label, and share on row 1, and the formatted raw value plus `Unit` on row 2. Anchors above the active cell (or flips below when near the top edge).
7. **Empty placeholder** (`EmptyLabel`): Centered muted text inside a `160` px tall grid area when no positive finite values are provided.

### Choosing the grid and allocation

The grid contains `Rows * Columns` discrete cells. `WaffleAllocator.Allocate` distributes whole cells proportionally using the Hamilton largest-remainder method (breaking exact remainder ties by original category order) so assigned cell counts always sum to `Rows * Columns`.

| Use case | Grid (`Rows` × `Columns`) | Why |
| --- | --- | --- |
| Share of a whole | `10` × `10` (default) | 100 cells, so each cell equals 1% and is immediately countable. |
| Compact dashboard KPI | `5` × `10` | 50 cells (2% per cell), reducing vertical height in dense cards. |
| Seats or license quota | `5` × `20` or `10` × `50` | Maps each cell directly to 1 seat or quota unit. |
| Close survey splits | `10` × `10` with `Decimals="1"` | Keeps 1% tiles while showing one decimal place in the legend and tooltip. |

Pass raw non-negative finite values (counts, TWh, currency) rather than pre-rounded percentages—`WaffleChart` computes shares from the sum of positive finite values and treats negative or non-finite values as zero.

### Accent spotlight vs. neutral shape channel

By default (`AccentKey = null`), the first category takes `Series1` (`Square`). Set `AccentKey` to spotlight any specific category—such as `"wind"` or `"overdue"`—while the next three non-accent categories use `Series2`–`Series4` and any subsequent categories step through OKLab foreground-in-surface neutral shades (`40%`, `20%`, `30%`, `14%`). Pass `WaffleChart.NoAccent` (`""`) to disable the `Series1` spotlight so peer categories start on `Series2`–`Series4` and cycle through the `Square` / `Round` / `Framed` shape channel. Any `WaffleCategory` with an explicit `Color` always keeps that color regardless of rank.

<Demo name="Accent spotlight vs. neutral shape channel" />

### Compact 5×10 strip grid

Combine `Columns`, `Rows`, `CellSize`, `CellGap`, and `FillOrientation` to build compact 50-unit strip grids for dense dashboard tiles. `FillOrientation` defaults to `WaffleFillOrientation.ColumnBottomUp` (filling column by column from the bottom-left corner), and can be switched to `RowBottomUp`, `RowTopDown`, or `ColumnTopDown`.

<Demo name="Compact 5×10 strip grid" />

### Datasets and pinning

Replace `Categories` with a new list that preserves stable `Key` strings across updates. Cells belonging to a retained key keep their assignment up to the new quota so only changed cells travel to their new blocks.

Clicking a grid cell or legend row pins or releases `ActiveKey` (two-way controllable via `ActiveKey` and `OnActiveChanged`), dimming non-focused categories to `0.26` opacity in the grid and reducing dimmed legend rows by `0.50` opacity. You can also control isolation imperatively via `Select(string? key)`, `SetPreview(string? key)`, and `PlayReveal()`.

### Empty state

When `Categories` is empty or contains no positive finite values, `WaffleChart` renders `EmptyLabel` centered inside a `160` px high grid area, hides the legend, removes `TabIndex` from the grid surface, and sets `data-empty="true"` on the root element.

<Demo name="Empty state" />

### Content guidelines and best practices

- **Keep categories to 2–6**: Beyond 8 categories, palette steps repeat and small slices hold too few cells to read reliably; group tail categories into `"Other"`.
- **Keep keys stable across updates**: Use `"coal"` rather than `"Coal (2023)"` as `Key` so persistent cells stay anchored during dataset transitions.
- **Set `Label` for assistive tech**: Always provide a concise, sentence-case `Label` (or `Title`) describing the whole dataset (e.g., `"Invoice status, March 2026"`).
- **Format locale-specific values**: Default numeric formatting uses `en-US` grouping (`#,0.#`). Supply `ValueFormatter` (receiving `(value, category)`) or `FormatValue` when you need custom currency or locale formatting.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action<string?, WaffleCategory?>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

`WaffleChart` drives all motion deterministically through AwAUI's `UIClock` (`~60 fps` frame interval, clamped `0.05 s` max step) with pre-allocated cell tracks and zero per-frame DOM rebuilds, honoring `ArcThemeManager.MotionLevel`:

| Transition | `Full` | `Reduced` | `Off` |
| --- | --- | --- | --- |
| Mount reveal (`AnimateOnMount`) | Staggered `320 ms` wave scaling cells up from `0.4` with `Snappy` spring and `Standard` opacity fade. | Uniform opacity fade without spatial scale bounce. | Rendered immediately at rest. |
| Dataset replacement | Retained cells stay put; reassigned cells glide on `Morph` spring with a `0.62 s` mid-flight scale dip to `0.62` (low point at `42%`) over a `320 ms` stagger. | Cells crossfade opacity and color in place. | Snaps immediately to new layout. |
| Legend shares | Numbers roll smoothly using `ArcMotionPresets.Smooth` critically damped spring. | Snaps to updated share text. | Snaps immediately. |
| Focus, hover, and pin dimming | Non-focused grid cells ease to `0.26` opacity (`Standard`); legend rows ease (`Fast`); active cells pop subtly. | Opacity fades cleanly without scale pops. | State updates immediately. |
| Floating tooltip | Anchors with `SpringSpec(520, 44)` glide and `0.96 → 1.0` presence scale. | Fades in/out at target anchor without spring glide. | Appears/disappears immediately. |

## Accessibility and keyboard

- **Semantic structure**: The grid surface exposes `role="grid"`, `aria-roledescription="waffle chart"`, and an `aria-label` describing the chart label, total cell count, and keyboard instructions. The legend container exposes `role="list"` with semantic `<button type="button">` rows carrying `aria-label` and `aria-pressed`.
- **Empty chart skipping**: When `IsEmpty` is `true`, `TabIndex` is omitted from the grid so keyboard users tab cleanly past empty charts.
- **Readable state & summaries**: `Reading` formats the focused cell as `"{Label}, {Share}, {FormattedValue}"` (e.g., `"Coal, 35%, 35 TWh"`), and `Summary` provides a complete spoken summary of all categories.

### Keyboard interaction

| Key | Scope | Action |
| --- | --- | --- |
| `Tab` / `Shift+Tab` | Chart | Moves focus onto the grid (starting cell reading at slot `0`), then through each legend row button. |
| `ArrowUp` / `ArrowDown` / `ArrowLeft` / `ArrowRight` | Grid | Moves the active cell cursor one cell in the corresponding visual direction. |
| `PageDown` / `PageUp` | Grid | Jumps to the first cell of the next or previous category block (`PageUp` from inside a block moves to that block's start). |
| `Home` / `End` | Grid | Jumps to the first cell (`0`) or the last filled cell. |
| `Enter` / `Space` | Grid or Legend | Pins or releases the currently focused or cursor-selected category (`OnActiveChanged`). |
| `ArrowDown` / `ArrowRight` / `ArrowUp` / `ArrowLeft` | Legend | Moves focus between legend rows with wraparound and previews that category on the grid. |
| `Home` / `End` | Legend | Moves focus to the first or last legend row. |
| `Escape` | Grid or Legend | Clears the active cell cursor or legend preview first; a second press releases the pinned `ActiveKey`. |

## API reference

Public properties, callbacks, constants, and inspection members on `WaffleChart`:

| Property / Member | Type | Default | Description |
| --- | --- | --- | --- |
| `NoAccent` | `const string` | `""` | Sentinel value for `AccentKey` that disables the `Series1` spotlight and keeps all categories on the secondary/neutral ramp. |
| `AccentKey` | `string?` | `null` | Category painted in `Series1` (`Square`); `null` spotlights the first category, and `WaffleChart.NoAccent` keeps all categories neutral/secondary. |
| `ActiveKey` | `string?` | `null` | Controlled or initial pinned category key; non-focused grid cells dim to `0.26` opacity. |
| `AnimateOnMount` | `bool` | `true` | Plays the staggered spring reveal wave on mount when `ArcThemeManager.MotionLevel` is `Full`. |
| `Categories` | `IReadOnlyList<WaffleCategory>` | `[]` | Named category values allocated into discrete cells via Hamilton largest-remainder rounding. |
| `CellGap` | `float` | `3` | Gap between adjacent cells in logical pixels (clamped `1`–`12`). |
| `CellSize` | `float` | `20` | Individual unit square size in logical pixels (clamped `6`–`40`). |
| `Columns` | `int` | `10` | Number of grid columns (clamped `1`–`30`). |
| `Decimals` | `int` | `0` | Decimal places shown in share percentages (clamped `0`–`4`). |
| `Description` | `string?` | `null` | Optional subtitle rendered beneath `Title`. |
| `EmptyLabel` | `string` | `"No data"` | Message centered inside the grid when there are no positive finite values. |
| `FillOrientation` | `WaffleFillOrientation` | `ColumnBottomUp` | Cell fill order across the grid (`ColumnBottomUp`, `RowBottomUp`, `RowTopDown`, or `ColumnTopDown`). |
| `FormatValue` | `Func<double, string>?` | `null` | Custom numeric value formatter for tooltips and accessible readings. |
| `Frameless` | `bool` | `false` | Omits the default outer card border, background, and resting shadow when `true`. |
| `IsLegendVisible` | `bool` | `true` | Alias for `ShowLegend`. |
| `Label` | `string?` | `null` | Accessible name of the chart (falls back to `Title`, then `"Waffle chart"`). |
| `OnActiveChanged` | `Action<string?, WaffleCategory?>?` | `null` | Callback invoked when pinning or releasing a category via click, keyboard activation, or `Select`. |
| `Rows` | `int` | `10` | Number of grid rows (clamped `1`–`30`; `Rows * Columns` cells make the whole). |
| `ShowLegend` | `bool` | `true` | Displays the interactive legend with rolling percentage shares. |
| `ShowShapeChannel` | `bool` | `true` | Enables the color-free `Square` / `Round` / `Framed` shape channel on cells and swatches. |
| `Title` | `string?` | `null` | Optional card header title rendered above the chart. |
| `Unit` | `string?` | `null` | Optional unit suffix appended after formatted raw values in tooltips and readings (e.g., `"TWh"`). |
| `ValueFormatter` | `Func<double, WaffleCategory, string>?` | `null` | Custom value formatter receiving both the raw value and `WaffleCategory` (takes precedence over `FormatValue`). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `read-only` | Number of times `Build` executed (stays constant across reveal, morph, hover, and pin interactions). |
| `CellCount` | `int` | `read-only` | Total cell count (`Rows * Columns`). |
| `CellCounts` | `IReadOnlyList<int>` | `read-only` | Whole cells allocated to each category via largest-remainder rounding. |
| `CurrentActiveKey` | `string?` | `read-only` | Currently pinned category key, or `null`. |
| `CurrentFocusKey` | `string?` | `read-only` | Active spotlight key resolved in priority order: pointer/keyboard cell → legend preview → pinned `ActiveKey`. |
| `IsAnimating` | `bool` | `read-only` | `true` while the animation clock or any cell, legend, or tooltip spring/tween channel is active. |
| `IsEmpty` | `bool` | `read-only` | `true` when `Categories` is empty or the total positive value is zero. |
| `IsTooltipOpen` | `bool` | `read-only` | `true` while the floating hover tooltip is open. |
| `LegendPaintCount` | `int` | `read-only` | Number of times the legend `DrawingSurface` painted. |
| `PaintCount` | `int` | `read-only` | Number of times the grid `DrawingSurface` painted. |
| `PointerKey` | `string?` | `read-only` | Category key currently under the pointer or keyboard cell cursor, or `null`. |
| `PointerSlot` | `int?` | `read-only` | Logical fill slot index under the pointer or keyboard cell cursor, or `null`. |
| `Reading` | `string?` | `read-only` | Accessible reading string for the current cursor cell, or `null`. |
| `Summary` | `string` | `read-only` | Full accessible summary of the chart label and all category shares. |
| `TooltipPosition` | `Point` | `read-only` | Current animated top-left coordinates of the floating tooltip in local grid coordinates. |
| `TooltipPresence` | `double` | `read-only` | Current animated presence (`0`–`1`) of the floating tooltip. |
| `Total` | `double` | `read-only` | Sum of all non-negative finite category values. |

## Supporting types

### `WaffleCategory` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `required` | Stable category identifier used to match persistent cells across dataset updates and track `ActiveKey` / `AccentKey`. |
| `Label` | `string` | `required` | Human-readable category name shown in the legend, tooltip, and accessible readings. |
| `Value` | `double` | `required` | Non-negative finite numeric magnitude used to compute share and integer cell allocation. |
| `Color` | `Color?` | `null` | Optional explicit fill color overriding the theme series/neutral palette assignment. |

### `WaffleFillOrientation` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `ColumnBottomUp` | `0` | Fills column by column starting from the bottom-left corner, like a glass filling up (default). |
| `RowBottomUp` | `1` | Fills row by row from the bottom-left corner upward. |
| `RowTopDown` | `2` | Fills row by row from the top-left corner downward. |
| `ColumnTopDown` | `3` | Fills column by column from the top-left corner rightward. |

### `WaffleSwatchShape` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Square` | `0` | Rounded square (`22%` cell corner radius; `3 px` radius on `10 px` legend swatches). |
| `Round` | `1` | Circular disc (`50%` corner radius). |
| `Framed` | `2` | Rounded square with a thin surface-colored inner frame ring. |

## Related

- [Donut chart](/arc/donut-chart): Segmented circular ring chart with centered metric summary and legend.
- [Bar chart](/arc/bar-chart): Self-drawn rounded-top bar chart with theme-reactive Series1–4 colors and hover callouts.
- [Line chart](/arc/line-chart): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Treemap](/arc/treemap): Hierarchical area-proportional chart for nested category breakdowns.
- [Progress](/arc/progress): Single-task completion indicator with determinate and indeterminate states.
- [Usage meter](/arc/usage-meter): Quota and resource consumption bar paired with a plan limit.

## Source

- `src/AwA.Arc.Charts/Charts/WaffleChart.cs`
- NuGet package: `AwAUI.Arc`
