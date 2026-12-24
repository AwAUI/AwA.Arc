---
title: "Waffle chart"
summary: "Proportional unit-grid waffle chart using largest-remainder allocation and interactive legend isolation."
---

<Demo name="Electricity generation mix" />

## When to use

`WaffleChart` — Proportional unit-grid waffle chart using largest-remainder allocation and interactive legend isolation.

- Use when you need proportional unit-grid waffle chart using largest-remainder allocation and interactive legend isolation.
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

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<WaffleChart Label="Electricity generation, 2023"
             Title="Electricity generation"
             Unit="TWh"
             Categories="@_mix" />
```

## Examples

### Accent spotlight vs. neutral shape channel

Pin AccentKey to spotlight a single category in Series1 (Square) while non-accent categories cycle through Square, Round, and Framed shapes as a color-free second channel. Pass WaffleChart.NoAccent to keep every category on the secondary/neutral ramp.

<Demo name="Accent spotlight vs. neutral shape channel" />

### Compact 5×10 strip grid

Adjust Columns, Rows, and FillOrientation for compact 50-unit cards (2% per cell) in executive dashboards.

<Demo name="Compact 5×10 strip grid" />

### Empty state

When no positive values are present, WaffleChart displays EmptyLabel centered inside the grid and disables keyboard focus.

<Demo name="Empty state" />

## Anatomy and states

Use WaffleChart to communicate parts-of-a-whole as countable discrete units (10×10 = 1% per cell). Keep category counts to 2–6 and use AccentKey to spotlight the primary story while the Square/Round/Framed shape channel preserves legibility without relying on hue alone.

`WaffleChart` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Features exact largest-remainder (Hamilton) cell allocation (default 10×10 = 100 cells, configurable rows/columns and fill orientation), color-free second shape channel (Square / Round / Framed), staggered spring reveal entrance, persistent cell reassignment with staggered travel-and-dip morphs, hover/click spotlighting across both grid cells and interactive legend items (with rolling Smooth-spring percentages, subtle active scale pop, and 0.26 sibling dimming), spring-gliding floating hover tooltip, full keyboard navigation, Light/Dark OKLCH tokens, Full/Reduced/Off motion compliance, and retained DrawingSurface rendering with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Features exact largest-remainder (Hamilton) cell allocation (default 10×10 = 100 cells, configurable rows/columns and fill orientation), color-free second shape channel (Square / Round / Framed), staggered spring reveal entrance, persistent cell reassignment with staggered travel-and-dip morphs, hover/click spotlighting across both grid cells and interactive legend items (with rolling Smooth-spring percentages, subtle active scale pop, and 0.26 sibling dimming), spring-gliding floating hover tooltip, full keyboard navigation, Light/Dark OKLCH tokens, Full/Reduced/Off motion compliance, and retained DrawingSurface rendering with zero per-frame DOM rebuilds.
- **Semantic roles**: `grid`, `list`.
- **ARIA attributes**: `aria-label`, `aria-pressed`, `aria-roledescription`.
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

- **Responsive**: Features exact largest-remainder (Hamilton) cell allocation (default 10×10 = 100 cells, configurable rows/columns and fill orientation), color-free second shape channel (Square / Round / Framed), staggered spring reveal entrance, persistent cell reassignment with staggered travel-and-dip morphs, hover/click spotlighting across both grid cells and interactive legend items (with rolling Smooth-spring percentages, subtle active scale pop, and 0.26 sibling dimming), spring-gliding floating hover tooltip, full keyboard navigation, Light/Dark OKLCH tokens, Full/Reduced/Off motion compliance, and retained DrawingSurface rendering with zero per-frame DOM rebuilds.
- **Performance**: Proportional unit-grid waffle chart using largest-remainder allocation and interactive legend isolation.
- **Performance**: Features exact largest-remainder (Hamilton) cell allocation (default 10×10 = 100 cells, configurable rows/columns and fill orientation), color-free second shape channel (Square / Round / Framed), staggered spring reveal entrance, persistent cell reassignment with staggered travel-and-dip morphs, hover/click spotlighting across both grid cells and interactive legend items (with rolling Smooth-spring percentages, subtle active scale pop, and 0.26 sibling dimming), spring-gliding floating hover tooltip, full keyboard navigation, Light/Dark OKLCH tokens, Full/Reduced/Off motion compliance, and retained DrawingSurface rendering with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `WaffleChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentKey` | `string?` | `null` | Category painted in Series1 (null = first category; WaffleChart.NoAccent keeps all neutral). |
| `ActiveKey` | `string?` | `null` | Controlled/initial pinned category key; others dim to 0.26 opacity. |
| `AnimateOnMount` | `bool` | `true` | When true (default), plays the staggered spring reveal wave on mount under Full motion. |
| `CellGap` | `float` | `3` | Gap between adjacent cells in logical pixels (default 3, matching AwA.Arc). |
| `CellSize` | `float` | `20` | Individual unit square size in logical pixels (default 20). |
| `Columns` | `int` | `10` | Grid columns (default 10). |
| `Decimals` | `int` | `0` | Decimal places for share percentages (default 0). |
| `Description` | `string?` | `null` | Optional subtitle shown beneath Title. |
| `EmptyLabel` | `string` | `"No data"` | Message shown when there is no positive data to draw (default "No data"). |
| `FillOrientation` | `WaffleFillOrientation` | `ColumnBottomUp` | Cell fill order: ColumnBottomUp (default), RowBottomUp, RowTopDown, or ColumnTopDown. |
| `Frameless` | `bool` | `false` | When true, omits the default outer panel card border/background/shadow. |
| `IsLegendVisible` | `bool` | `true` | Alias for ShowLegend matching official `AwA.Arc.WaffleChart.IsLegendVisible`. |
| `Label` | `string?` | `null` | Accessible name of the chart (falls back to Title or "Waffle chart"). |
| `Rows` | `int` | `10` | Grid rows (default 10; rows × columns cells make the whole). |
| `ShowLegend` | `bool` | `true` | Shows the interactive legend with rolling shares beside or below the grid (default true). |
| `ShowShapeChannel` | `bool` | `true` | Enables Square / Round / Framed color-free second visual channel. |
| `Title` | `string?` | `null` | Optional card header title. |
| `Unit` | `string?` | `null` | Optional unit word appended after raw values in tooltips and readings (e.g. "TWh"). |
| `Categories` | `IReadOnlyList<WaffleCategory>` | `[]` | Named category values allocated via Hamilton largest-remainder rounding. |
| `FormatValue` | `Func<double, string>?` | `null` | Custom numeric value formatter (backward-compatible overload). |
| `OnActiveChanged` | `Action<string, WaffleCategory>?` | `null` | Raised when isolating or releasing a category. |
| `ValueFormatter` | `Func<double, WaffleCategory, string>?` | `null` | Custom value formatter receiving the raw value and category (matches official AwA.Arc). |
| `Class` | `string?` | `null` | Additional Tailwind CSS classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | Number of times Build executed (stays strictly constant across reveal, morph, hover, and pin). |
| `CellCount` | `int` | `not extracted` | Read-only cell count state exposed by the component. |
| `CellCounts` | `IReadOnlyList<int>` | `not extracted` | Read-only cell counts state exposed by the component. |
| `CurrentActiveKey` | `string?` | `not extracted` | Read-only current active key state exposed by the component. |
| `CurrentFocusKey` | `string?` | `not extracted` | Read-only current focus key state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | Read-only is animating state exposed by the component. |
| `IsEmpty` | `bool` | `not extracted` | Read-only is empty state exposed by the component. |
| `IsTooltipOpen` | `bool` | `not extracted` | Read-only is tooltip open state exposed by the component. |
| `LegendPaintCount` | `int` | `not extracted` | Number of times the legend DrawingSurface painted. |
| `PaintCount` | `int` | `not extracted` | Number of times the grid DrawingSurface painted. |
| `PointerKey` | `string?` | `not extracted` | Read-only pointer key state exposed by the component. |
| `PointerSlot` | `int?` | `not extracted` | Read-only pointer slot state exposed by the component. |
| `Reading` | `string?` | `not extracted` | Read-only reading state exposed by the component. |
| `Summary` | `string` | `not extracted` | Read-only summary state exposed by the component. |
| `TooltipPosition` | `Point` | `not extracted` | Read-only tooltip position state exposed by the component. |
| `TooltipPresence` | `double` | `not extracted` | Read-only tooltip presence state exposed by the component. |
| `Total` | `double` | `not extracted` | Read-only total state exposed by the component. |

## Supporting types

### `WaffleCategory` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `Label` | `string` | `—` | Accessible name of the chart (falls back to Title or "Waffle chart"). |
| `Value` | `double` | `—` | Primary value carried by the model. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |

### `WaffleFillOrientation` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `ColumnBottomUp` | `0` | Column by column from the bottom-left corner, like a glass filling up (AwA.Arc default). |
| `RowBottomUp` | `1` | Row by row from the bottom-left corner upward. |
| `RowTopDown` | `2` | Row by row from the top-left corner downward. |
| `ColumnTopDown` | `3` | Column by column from the top-left corner rightward. |

## Related

- [Animated counter](/arc/animated-counter): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](/arc/sparkline): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](/arc/bar-chart): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](/arc/line-chart): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](/arc/donut-chart): Segmented circular ring chart with centered metric summary and legend.

## Source

- `src/AwA.Arc.Charts/Charts/WaffleChart.cs`
- NuGet package: `AwAUI.Arc`
