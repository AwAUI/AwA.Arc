---
title: "Treemap"
summary: "Squarified hierarchical treemap with drill-down navigation, breadcrumb trail and proportional tiles."
---

<Demo name="Revenue by region" />

## When to use

`Treemap` — Squarified hierarchical treemap with drill-down navigation, breadcrumb trail and proportional tiles.

- Use when you need squarified hierarchical treemap with drill-down navigation, breadcrumb trail and proportional tiles.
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

### One-level flat items

Without ColorLabel, every leaf renders at a uniform 34% OKLab mix into Surface. The first four items take Series 1–4 in order while a fifth and sixth stay neutral rather than reusing a hue.

<Demo name="One-level flat items" />

### Q2 2026 finance review

A two-level quarterly review sized by revenue ($K) and shaded by year-over-year growth (%). Negative growth (United Kingdom, −2%) reads cleanly at the light end of the scale, while narrow tiles hide their inline label and stay inspectable in the floating tabular tooltip.

<Demo name="Q2 2026 finance review" />

## Anatomy and states

Use Treemap to show how a whole divides across a 2–3 level hierarchy where many leaves would overwhelm a bar chart, and optionally pair tile area with a directional second measure (such as YoY growth) via ColorLabel. Keep top-level branches to 4 or fewer so Series 1–4 hues stay distinct, and preserve stable node IDs across data updates so tiles morph smoothly in place.

`Treemap` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Squarified hierarchical treemap (Arc "Treemap") implementing Bruls–Huizing–van Wijk squarification, single-spring affine zoom drill-down (0.62 s), interactive breadcrumb trail with rolling total, stepped 5-swatch OKLab color shading, auto-contrasted clipped/ellipsized tile labels, hover highlight ring with sibling dimming and floating tabular tooltip, keyboard navigation, and Reduced/Off motion compliance — rendered on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.
- Keep top-level branches to 4 or fewer so Series 1–4 hues stay distinct, and preserve stable node IDs across data updates so tiles morph smoothly in place.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Squarified hierarchical treemap (Arc "Treemap") implementing Bruls–Huizing–van Wijk squarification, single-spring affine zoom drill-down (0.62 s), interactive breadcrumb trail with rolling total, stepped 5-swatch OKLab color shading, auto-contrasted clipped/ellipsized tile labels, hover highlight ring with sibling dimming and floating tabular tooltip, keyboard navigation, and Reduced/Off motion compliance — rendered on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.
- **ARIA attributes**: `aria-current`, `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Backspace` | Deletes the preceding character, token, or chip. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: Squarified hierarchical treemap (Arc "Treemap") implementing Bruls–Huizing–van Wijk squarification, single-spring affine zoom drill-down (0.62 s), interactive breadcrumb trail with rolling total, stepped 5-swatch OKLab color shading, auto-contrasted clipped/ellipsized tile labels, hover highlight ring with sibling dimming and floating tabular tooltip, keyboard navigation, and Reduced/Off motion compliance — rendered on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.
- **Performance**: Squarified hierarchical treemap (Arc "Treemap") implementing Bruls–Huizing–van Wijk squarification, single-spring affine zoom drill-down (0.62 s), interactive breadcrumb trail with rolling total, stepped 5-swatch OKLab color shading, auto-contrasted clipped/ellipsized tile labels, hover highlight ring with sibling dimming and floating tabular tooltip, keyboard navigation, and Reduced/Off motion compliance — rendered on DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `Treemap`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AnimateReveal` | `bool` | `false` | When true, plays the 0.9 s largest-first wave reveal on initial mount. |
| `ColorDomainMaximum` | `double` | `NaN` | Optional upper bound for the shading domain (NaN derives from leaves). |
| `ColorDomainMinimum` | `double` | `NaN` | Optional lower bound for the shading domain (NaN derives from leaves). |
| `ColorLabel` | `string?` | `null` | Enables the 5-step OKLab shading channel and stepped swatch scale beneath the stage. |
| `Description` | `string?` | `null` | Optional subtitle rendered beneath Title. |
| `EmptyLabel` | `string` | `"No data yet"` | Centered prompt rendered when the tree has no positive leaf values. |
| `FigureGap` | `float` | `12` | Vertical spacing between breadcrumb bar, stage, and color scale (default 12). |
| `FocusedNodeId` | `string?` | `null` | Id of the branch currently filling the view (null = root). |
| `Height` | `float` | `420` | Backwards-compatible alias for PlotHeight. |
| `Label` | `string?` | `null` | Measure name announced to assistive technology and used as the first breadcrumb with Items. |
| `PlotHeight` | `float` | `420` | Height of the tile stage in logical pixels (default 420, matching AwA.Arc). |
| `Root` | `TreemapNode?` | `null` | The root node of the hierarchy (AwA.Arc canonical name; wins over RootNode and Items). |
| `RootNode` | `TreemapNode?` | `null` | Backwards-compatible alias for Root. |
| `ShowFrame` | `bool?` | `null` | Whether to render an outer bordered panel card (defaults to true when Title/Description is set). |
| `ShowLegend` | `bool` | `true` | Shows the stepped 5-swatch OKLab color scale legend when color shading is enabled (default true). |
| `ShowTooltip` | `bool` | `true` | Shows the floating tabular tooltip when hovering or focusing tiles (default true). |
| `StageRadius` | `float` | `12` | Corner radius of the tile stage (default 12). |
| `Title` | `string?` | `null` | Optional visible heading rendered above the breadcrumb bar. |
| `Width` | `float` | `0 (auto)` | Optional fixed stage width in logical pixels; 0 fills the container responsively. |
| `Items` | `IReadOnlyList<TreemapNode>?` | `null` | Inline top-level nodes wrapped in a synthetic root labeled by Label when Root is unset. |
| `ColorFormatter` | `Func<double, string>?` | `null` | Formats the shading measure in the tooltip and footer scale. |
| `FormatValue` | `Func<double, string>?` | `null` | Backwards-compatible alias for ValueFormatter. |
| `OnFocusedNodeChanged` | `Action<string, TreemapNode>?` | `null` | Invoked whenever drill-down or breadcrumb/keyboard zoom changes the node in view. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Formats tile values (AwA.Arc canonical name; falls back to FormatValue then en-US grouped). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `TreemapNode` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Chart name & first breadcrumb when using Items. |
| `Value` | `double?` | `—` | Primary value carried by the model. |
| `ColorValue` | `double?` | `—` | Structured data supplied by the consuming application. |
| `Children` | `IReadOnlyList<TreemapNode>?` | `—` | Collection data supplied by the consuming application. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |

## Related

- [Animated counter](/arc/animated-counter): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](/arc/sparkline): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](/arc/bar-chart): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](/arc/line-chart): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](/arc/donut-chart): Segmented circular ring chart with centered metric summary and legend.

## Source

- `src/AwA.Arc.Charts/Charts/Treemap.cs`
- NuGet package: `AwAUI.Arc`
