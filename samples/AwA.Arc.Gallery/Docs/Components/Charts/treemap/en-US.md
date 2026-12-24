---
title: "Treemap"
summary: "Squarified hierarchical treemap with single-spring affine zoom drill-down, breadcrumb trail, stepped OKLab shading, and in-place measure morphing."
---

<Demo name="Revenue by region" />

## When to use

`Treemap` displays hierarchical data as nested Bruls–Huizing–van Wijk squarified rectangles. Tile area represents each node's `Value`, an optional second measure (`ColorLabel` + `ColorValue`) drives stepped 5-swatch OKLab color shading, and clicking or pressing `Enter` drills smoothly into any top-level branch with an interactive breadcrumb bar back to the root.

- **Revenue by region, country, and plan**: visualize a 3-level tree sized by revenue or seats and shaded by YoY growth; toggling between `"Revenue ($K)"` and `"Seats"` morphs every tile in place when node `Id` values stay stable.
- **Storage consumption by folder**: render top-level media, docs, and apps folders as flat `Items` without `ColorLabel` (`"One-level flat items"`), or drill into nested subdirectories via `FocusedNodeId`.
- **Q2 quarterly finance review**: pair positive and negative growth (`-2%` to `+44%`) on a shared color domain (`ColorDomainMinimum` / `ColorDomainMaximum`) while keeping narrow tiles inspectable via the floating tabular tooltip.
- **Cloud cost or incident breakdowns**: organize dozens of services under 4 or fewer top-level branches so `Series1–4` branch hues remain cleanly distinct.

## When not to use

- **Exact comparison of values that are close in magnitude**: use [Bar chart](/arc/bar-chart), because human perception compares bar lengths more accurately than rectangle areas.
- **Two to six flat parts of one whole**: use [Donut chart](/arc/donut-chart) or [Split bar](/arc/split-bar).
- **Changes across a continuous timeline**: use [Line chart](/arc/line-chart) or [Streamgraph](/arc/streamgraph).
- **Standalone navigation path without a chart**: use [Breadcrumb](/arc/breadcrumb).
- **Line-by-line inspection of thousands of nodes**: use [Tree view](/arc/tree-view) or [Data grid](/arc/data-grid), since tiny treemap tiles omit inline labels.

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

<Treemap Label="Revenue ($K)"
         ColorLabel="YoY growth (%)"
         PlotHeight="360"
         Root="@_root"
         FocusedNodeId="@_focusedId.Value"
         ValueFormatter="@(v => $"${v:#,##0}K")"
         ColorFormatter="@(g => $"{(g >= 0 ? "+" : "")}{g:0}%")"
         OnFocusedNodeChanged="@((id, node) => _focusedId.Value = id == "all" ? null : id)" />

@code {
    readonly TreemapNode _root = TreemapDemo.BuildRevenueByRegionTree(seats: false);
    readonly State<string?> _focusedId = new(null);
}
```

### Programmatic C# usage

```csharp
var treemap = new Treemap
{
    Label = "Storage",
    PlotHeight = 300,
    Items =
    [
        new TreemapNode("video", "Video", 112),
        new TreemapNode("apps", "Applications", 64),
        new TreemapNode("photos", "Photos", 48),
        new TreemapNode("music", "Music", 26),
        new TreemapNode("docs", "Documents", 12),
    ],
};
```

## Examples

### One-level flat items

Without `ColorLabel`, every leaf renders at a uniform 34% OKLab mix into `Surface`. The first four items take `Series1–4` in order while a fifth and sixth stay neutral rather than reusing a hue.

<Demo name="One-level flat items" />

### Q2 2026 finance review

A two-level quarterly review sized by revenue (`$K`) and shaded by year-over-year growth (`%`). Negative growth (`United Kingdom, −2%`) reads cleanly at the light end of the scale, while narrow tiles hide their inline label and stay inspectable in the floating tabular tooltip.

<Demo name="Q2 2026 finance review" />

## Anatomy and states

`Treemap` renders onto a retained `DrawingSurface` with zero per-frame DOM rebuilds:

1. **Breadcrumb bar**: displays the path from the root (`Label` or `Root.Label`) to `FocusedNodeId` alongside a rolling total readout; clicking any crumb zooms smoothly back up to that level.
2. **Tile stage** (`PlotHeight` / `Height` 420 px, `StageRadius` 12 px): rounded-corner clipping container holding squarified nested tiles separated by 2 px gaps, with 22 px headers and 3 px insets for parent branches.
3. **Auto-contrasted labels**: each tile displays its label and formatted value only when bounds permit; smaller tiles omit inline text while keeping full hierarchy path, value, and parent share inside the floating tooltip.
4. **Stepped OKLab color scale** (`ColorLabel`, `ShowLegend`): displays the shading measure name and a 5-swatch stepped OKLab scale beneath the stage (`FigureGap` 12 px).

### Data inputs and tree semantics

Supply a full hierarchy via `Root` (`TreemapNode`), or supply inline top-level nodes via `Items` (wrapped under a synthetic root named by `Label`). Branch `Value` is always computed from the sum of positive leaf descendants, and branch `ColorValue` defaults to the size-weighted mean of its children. Keep `TreemapNode.Id` unique and stable across measure switches so tiles morph smoothly in place.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **First view**: when `AnimateReveal = true`, tiles reveal in a 0.9 s largest-first wave.
- **Drill-down & zoom out**: clicking a tile or pressing `Enter` performs a single-spring 0.62 s affine zoom into the branch while siblings fly out and children open cleanly inside.
- **Measure & data morphing**: switching metrics (such as Revenue to Seats) morphs every tile's position, size, and OKLab color in place while the breadcrumb total rolls smoothly.
- **Hover spotlight & tooltip**: hovering dims sibling tiles softly and glides the tabular tooltip on a snappy spring.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays waves, 0.62 s affine zooms, and springs; **Reduced** and **Off** jump immediately to resolved tile positions and breadcrumb state.

## Accessibility and keyboard

- The stage exposes `aria-live="polite"` and `aria-label` instructions (`"Arrow keys move between tiles, Enter zooms in, Escape zooms out"`), while the breadcrumb bar exposes a navigation landmark with `aria-current="page"` on the active level and `aria-hidden="true"` on separators.
- Tile shading is paired with formatted numeric values in both tooltips and live stage readings so color is never the sole indicator.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between the tile stage and the breadcrumb trail. |
| `ArrowUp` / `ArrowDown` / `ArrowLeft` / `ArrowRight` | On stage: moves focus to the nearest tile in that direction. On breadcrumbs: moves between crumbs. |
| `Home` / `End` | Jumps to the first or last tile (or root/current crumb). |
| `Enter` / `Space` | On stage: drills into the focused branch (`OnFocusedNodeChanged`). On breadcrumbs: zooms out to the focused crumb. |
| `Escape` / `Backspace` | Zooms out one hierarchy level (or clears tile focus at root). |

## Responsive and performance notes

- **Responsive**: leave `Width = 0` to fill container width; labels clip or hide gracefully inside narrow tiles while remaining readable in the tooltip and live accessible readout.
- **Performance**: Bruls–Huizing–van Wijk squarification runs only when `Root`/`Items`, `FocusedNodeId`, or container dimensions change, keeping affine zooms and hover dimming at 60 fps inside `DrawingSurface.PaintSurface` with zero DOM rebuilds.

## API reference

Public properties and callbacks on `Treemap`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AnimateReveal` | `bool` | `false` | When true, plays the 0.9 s largest-first wave reveal on initial mount. |
| `ColorDomainMaximum` | `double` | `NaN` | Optional upper bound for the shading domain (`NaN` derives from leaves). |
| `ColorDomainMinimum` | `double` | `NaN` | Optional lower bound for the shading domain (`NaN` derives from leaves). |
| `ColorLabel` | `string?` | `null` | Enables the 5-step OKLab shading channel and stepped swatch scale beneath the stage. |
| `Description` | `string?` | `null` | Optional subtitle rendered beneath `Title`. |
| `EmptyLabel` | `string` | `"No data yet"` | Centered prompt rendered when the tree has no positive leaf values. |
| `FigureGap` | `float` | `12` | Vertical spacing between breadcrumb bar, stage, and color scale in logical pixels. |
| `FocusedNodeId` | `string?` | `null` | `Id` of the branch currently filling the view (`null` = root). |
| `Height` | `float` | `420` | Alias for `PlotHeight`. |
| `Label` | `string?` | `null` | Measure name announced to assistive technology and used as the first breadcrumb with `Items`. |
| `PlotHeight` | `float` | `420` | Height of the tile stage in logical pixels. |
| `Root` | `TreemapNode?` | `null` | Root node of the hierarchy (wins over `RootNode` and `Items`). |
| `RootNode` | `TreemapNode?` | `null` | Backwards-compatible alias for `Root`. |
| `ShowFrame` | `bool?` | `null` | Whether to render an outer bordered panel card (defaults to `true` when `Title` or `Description` is set). |
| `ShowLegend` | `bool` | `true` | Shows the stepped 5-swatch OKLab color scale legend when `ColorLabel` is set. |
| `ShowTooltip` | `bool` | `true` | Shows the floating tabular tooltip when hovering or focusing tiles. |
| `StageRadius` | `float` | `12` | Corner radius of the tile stage in logical pixels. |
| `Title` | `string?` | `null` | Optional visible heading rendered above the breadcrumb bar. |
| `Width` | `float` | `0 (auto)` | Optional fixed stage width in logical pixels; `0` fills the container responsively. |
| `Items` | `IReadOnlyList<TreemapNode>?` | `null` | Inline top-level nodes wrapped in a synthetic root labeled by `Label` when `Root` is unset. |
| `ColorFormatter` | `Func<double, string>?` | `null` | Formats the shading measure in the tooltip and footer scale. |
| `FormatValue` | `Func<double, string>?` | `null` | Backwards-compatible alias for `ValueFormatter`. |
| `OnFocusedNodeChanged` | `Action<string, TreemapNode>?` | `null` | Invoked whenever drill-down or breadcrumb/keyboard zoom changes the node in view. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Formats tile values (falls back to `FormatValue`, then `en-US` grouped). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `TreemapNode` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique stable identifier preserving tile identity across updates and drill-downs. |
| `Label` | `string` | `—` | Display name shown on the tile, breadcrumb, and tooltip. |
| `Value` | `double?` | `—` | Positive numeric size for leaf nodes (branches sum their children automatically). |
| `ColorValue` | `double?` | `—` | Optional numeric value driving the 5-step OKLab shading scale when `ColorLabel` is set. |
| `Children` | `IReadOnlyList<TreemapNode>?` | `—` | Nested child nodes belonging to this branch. |
| `Color` | `Color?` | `—` | Optional explicit tile color overriding palette hues and OKLab shading. |

## Related

- [Bar chart](/arc/bar-chart): Compare values that are close in magnitude on a shared baseline.
- [Donut chart](/arc/donut-chart): Show two to six flat parts of a single whole.
- [Split bar](/arc/split-bar): Compact 44 px single-row 100% proportional composition bar.
- [Data grid](/arc/data-grid): Browse and sort exact values across hundreds of hierarchical rows.
- [Breadcrumb](/arc/breadcrumb): Standalone navigation trail outside a chart stage.

## Source

- `src/AwA.Arc.Charts/Charts/Treemap.cs`
- NuGet package: `AwAUI.Arc`
