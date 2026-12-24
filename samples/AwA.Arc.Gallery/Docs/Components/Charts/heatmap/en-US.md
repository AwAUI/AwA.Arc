---
title: "Heatmap"
summary: "Generic 2D category matrix heatmap with dense/sparse data, sequential/diverging/OKLCH scales, legend band filtering and SVG/PNG export."
---

<Demo name="Service latency matrix" />

## When to use

`Heatmap` — Generic 2D category matrix heatmap with dense/sparse data, sequential/diverging/OKLCH scales, legend band filtering and SVG/PNG export.

- Use when you need generic 2D category matrix heatmap with dense/sparse data, sequential/diverging/OKLCH scales, legend band filtering and SVG/PNG export.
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

### Diverging variance scale

Highlight positive and negative variance symmetrically around CenterValue = 0.

<Demo name="Diverging variance scale" />

## Anatomy and states

`Heatmap` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Generic 2D category matrix Heatmap supporting arbitrary X×Y labels, dense or sparse numeric values with explicit missing-value handling, sequential / diverging / OKLCH theme color scales, contrast-aware optional cell value labels, interactive color-scale legend band filtering, hover/focus tooltip (FormatTooltip), selection callbacks, full keyboard grid navigation, WAI-ARIA semantics, Light/Dark reactivity, and standalone SVG / pure-C# PNG export via IChartExportable.
- **Semantic roles**: `grid`, `group`.
- **ARIA attributes**: `aria-colcount`, `aria-description`, `aria-label`, `aria-pressed`, `aria-rowcount`.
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
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |

## Responsive and performance notes

- **Responsive**: Generic 2D category matrix Heatmap supporting arbitrary X×Y labels, dense or sparse numeric values with explicit missing-value handling, sequential / diverging / OKLCH theme color scales, contrast-aware optional cell value labels, interactive color-scale legend band filtering, hover/focus tooltip (FormatTooltip), selection callbacks, full keyboard grid navigation, WAI-ARIA semantics, Light/Dark reactivity, and standalone SVG / pure-C# PNG export via IChartExportable.

## API reference

Public properties and callbacks on `Heatmap`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CellGap` | `float` | `2` | Spacing between adjacent cells in logical pixels (default 2). |
| `CellHeight` | `float` | `36` | Target height of each matrix cell in logical pixels (default 36). |
| `CellRadius` | `float` | `4` | Corner radius of matrix cells in logical pixels (default 4). |
| `CenterValue` | `double?` | `null` | Optional midpoint value for Diverging. |
| `ColorScale` | `HeatmapColorScale` | `Sequential` | Sequential, Diverging, or OKLCH ThemePalette. |
| `Description` | `string?` | `null` | Optional subtitle rendered beneath Title. |
| `EmptyLabel` | `string` | `"No data"` | Text displayed when a matrix has no rows or columns. |
| `HighColor` | `Color?` | `null` | Optional high-end color override. |
| `Label` | `string?` | `null` | Accessible name for the grid (falls back to Title or "Heatmap"). |
| `LowColor` | `Color?` | `null` | Optional low-end color override. |
| `MaxValue` | `double?` | `null` | Optional explicit upper bound for the color domain. |
| `MidColor` | `Color?` | `null` | Optional midpoint color override (used by Diverging). |
| `MinValue` | `double?` | `null` | Optional explicit lower bound for the color domain. |
| `MissingColor` | `Color?` | `null` | Optional fill color for missing (null/NaN) cells. |
| `MissingValueLabel` | `string` | `"No data"` | Label shown for missing (null/NaN) cells in tooltips and announcements. |
| `SelectedCell` | `ValueTuple<int, int>?` | `null` | Controls the selected cell setting. |
| `ShowCard` | `bool?` | `null` | Optional card frame wrapper; defaults to true when Title or Description is set. |
| `ShowCellValues` | `bool` | `false` | Draws formatted values inside cells with contrast-aware ink. |
| `ShowColumnLabels` | `bool` | `true` | Shows X-axis column labels above the matrix (default true). |
| `ShowLegend` | `bool` | `true` | Shows the interactive color-scale legend range bar below the matrix (default true). |
| `ShowRowLabels` | `bool` | `true` | Shows Y-axis row labels left of the matrix (default true). |
| `ShowTooltip` | `bool` | `true` | Shows the hover/focus tooltip readout card (default true). |
| `Title` | `string?` | `null` | Optional card heading rendered above the heatmap. |
| `Width` | `float` | `0` | Optional fixed width in logical pixels (0 fills container width). |
| `Cells` | `IReadOnlyList<HeatmapCell>?` | `null` | Sparse cell overrides. |
| `Palette` | `IReadOnlyList<Color>?` | `null` | Optional custom color stops (length >= 2 overrides the preset scale stops). |
| `Values` | `IReadOnlyList<IReadOnlyList<double?>>?` | `null` | Dense 2D matrix values (null/NaN render as missing). |
| `XLabels` | `IReadOnlyList<string>` | `[]` | Column (X-axis) category labels. |
| `YLabels` | `IReadOnlyList<string>` | `[]` | Row (Y-axis) category labels. |
| `FormatTooltip` | `Func<HeatmapCellInfo, string>?` | `null` | Optional custom tooltip formatter receiving HeatmapCellInfo. |
| `FormatValue` | `Func<double, string>?` | `null` | Optional custom numeric formatter for cell labels and legend ticks. |
| `OnCellHovered` | `Action<HeatmapCellInfo>?` | `null` | Raised when the hovered/focused cell changes (null when cleared). |
| `OnCellSelected` | `Action<HeatmapCellInfo>?` | `null` | Raised when a user selects a cell via click, Enter, or Space. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentSelectedCell` | `ValueTuple<int, int>?` | `not extracted` | Read-only current selected cell state exposed by the component. |
| `FocusedCell` | `ValueTuple<int, int>?` | `not extracted` | Read-only focused cell state exposed by the component. |
| `HighlightedBand` | `int?` | `not extracted` | Read-only highlighted band state exposed by the component. |
| `HoveredCell` | `ValueTuple<int, int>?` | `not extracted` | Read-only hovered cell state exposed by the component. |
| `IsTooltipOpen` | `bool` | `not extracted` | Read-only is tooltip open state exposed by the component. |
| `Model` | `HeatmapModel` | `not extracted` | Read-only model state exposed by the component. |
| `PinnedBand` | `int?` | `not extracted` | Read-only pinned band state exposed by the component. |
| `Reading` | `string?` | `not extracted` | Read-only reading state exposed by the component. |
| `TooltipPrimary` | `string?` | `not extracted` | Read-only tooltip primary state exposed by the component. |
| `TooltipSecondary` | `string?` | `not extracted` | Read-only tooltip secondary state exposed by the component. |

## Supporting types

### `HeatmapCell` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Row` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Column` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Value` | `double?` | `—` | Primary value carried by the model. |
| `Label` | `string?` | `—` | Display label shown in the UI. |

### `HeatmapCellInfo` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Row` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Column` | `int` | `—` | Numeric value supplied by the consuming application. |
| `RowLabel` | `string` | `—` | Text data supplied by the consuming application. |
| `ColumnLabel` | `string` | `—` | Text data supplied by the consuming application. |
| `Value` | `double?` | `—` | Primary value carried by the model. |
| `Normalized` | `double?` | `—` | Structured data supplied by the consuming application. |
| `CustomLabel` | `string?` | `—` | Text data supplied by the consuming application. |

### `HeatmapColorScale` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Sequential` | `0` | Perceptually uniform single-direction OKLab ramp from low neutral/tint to high accent. |
| `Diverging` | `1` | Three-stop OKLab diverging ramp centered on CenterValue (or 0 when domain spans zero). |
| `ThemePalette` | `2` | Multi-stop OKLab ramp across the active theme's `Series1..Series4` palette (or Palette). |

### `HeatmapModel` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `XLabels` | `IReadOnlyList<string>` | `—` | Collection data supplied by the consuming application. |
| `YLabels` | `IReadOnlyList<string>` | `—` | Collection data supplied by the consuming application. |
| `Columns` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Rows` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Min` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Max` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Center` | `double` | `—` | Numeric value supplied by the consuming application. |
| `HasValues` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Scale` | `HeatmapColorScale` | `—` | Structured data supplied by the consuming application. |

## Related

- [Animated counter](/arc/animated-counter): Spring-driven numeric readout powered by MotionValue and ArcFormatting.
- [Sparkline](/arc/sparkline): Compact inline vector polyline with translucent area wash and accent end dot.
- [Bar chart](/arc/bar-chart): Self-drawn rounded-top bar chart with theme-reactive Series1-4 colors and hover callouts.
- [Line chart](/arc/line-chart): Multi-series polyline and area chart with interactive legend toggles and hover readout.
- [Donut chart](/arc/donut-chart): Segmented circular ring chart with centered metric summary and legend.

## Source

- `src/AwA.Arc.Charts/Charts/Heatmap.cs`
- NuGet package: `AwAUI.Arc`
