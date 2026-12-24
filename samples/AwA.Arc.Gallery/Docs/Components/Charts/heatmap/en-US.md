---
title: "Heatmap"
summary: "Generic 2D category matrix heatmap with dense or sparse data, sequential/diverging/OKLCH scales, legend band filtering, and SVG/PNG export."
---

<Demo name="Service latency matrix" />

## When to use

`Heatmap` visualizes a two-dimensional matrix across arbitrary row (`YLabels`) and column (`XLabels`) categories, mapping cell magnitudes to perceptually uniform OKLab color ramps with optional contrast-aware cell labels, missing-cell placeholders, interactive legend band filtering, and standalone SVG/PNG export via `IChartExportable`.

- **Service latency or error-rate matrices**: plot core microservices (`API`, `Auth`, `Billing`, `Search`) across weekdays to spotlight peak-day bottlenecks and clearly distinguish unmeasured cells (`null` / `NaN`) with `MissingValueLabel`.
- **Budget and forecast variance tables**: use `HeatmapColorScale.Diverging` centered on `CenterValue = 0` to highlight positive and negative percentage swings symmetrically across departments and quarters.
- **Cohort retention or correlation grids**: display dense `Values` matrices or sparse `Cells` overrides with `ShowCellValues = true` so ink automatically flips for readable contrast on dark and light tiles.
- **Interactive band inspection**: let analysts hover or click legend swatches to isolate intensity bands and inspect exact `(RowLabel, ColumnLabel, Value)` payloads via `OnCellSelected` or `FormatTooltip`.

## When not to use

- **Calendar contribution streaks across 52 weeks**: use [Activity heatmap](/arc/activity-heatmap) for GitHub-style 7-row weekday × week matrices with automatic month headers.
- **Precise bar length comparisons across a few categories**: use [Bar chart](/arc/bar-chart) when comparing exact magnitudes on a shared baseline matters more than scanning a 2D grid.
- **Dense tabular records with sorting, filtering, and multi-type columns**: use [Data grid](/arc/data-grid) or [Table](/arc/table).
- **Continuous trends across time series**: use [Line chart](/arc/line-chart) or [Brush chart](/arc/brush-chart).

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

<Heatmap Title="P95 Latency (ms)"
         Description="Weekly distribution across core services"
         XLabels="@_days"
         YLabels="@_services"
         Values="@_latency"
         ColorScale="HeatmapColorScale.Sequential"
         ShowCellValues="true"
         FormatValue="@(v => $"{v:0}")"
         OnCellSelected="@HandleCellSelected" />

@code {
    readonly string[] _days = ["Mon", "Tue", "Wed", "Thu", "Fri"];
    readonly string[] _services = ["API", "Auth", "Billing"];
    readonly IReadOnlyList<double?>[] _latency =
    [
        [42.0, 48.0, 55.0, 61.0, 58.0],
        [18.0, 19.0, 21.0, 24.0, 22.0],
        [74.0, 88.0, 92.0, 110.0, null],
    ];

    void HandleCellSelected(HeatmapCellInfo info) { }
}
```

### Programmatic C# usage

```csharp
var heatmap = new Heatmap
{
    Title = "Budget Variance (%)",
    XLabels = ["Q1", "Q2", "Q3", "Q4"],
    YLabels = ["R&D", "Cloud", "Sales"],
    Values =
    [
        [-6.2, 2.4, 4.1, -1.5],
        [8.5, 5.0, -3.2, -7.4],
        [1.2, -4.8, 3.6, 6.9],
    ],
    ColorScale = HeatmapColorScale.Diverging,
    CenterValue = 0.0,
    ShowCellValues = true,
    FormatValue = v => $"{v:+0.0;-0.0;0}%",
};
```

## Examples

### Diverging variance scale

Use `HeatmapColorScale.Diverging` with `CenterValue = 0` to highlight positive and negative variance symmetrically around neutral zero, with custom `LowColor`, `MidColor`, or `HighColor` overrides if desired.

<Demo name="Diverging variance scale" />

## Anatomy and states

`Heatmap` renders its matrix, axes, legend, and tooltip through AwAUI's retained `DrawingSurface` (`PaintSurface`):

1. **Header & card frame** (`Title`, `Description`, `ShowCard`): optional card wrapper (auto-enabled whenever `Title` or `Description` is set).
2. **Column & row labels** (`ShowColumnLabels`, `ShowRowLabels`): `XLabels` rendered along the top and `YLabels` along the left gutter.
3. **Matrix cells** (`CellHeight`, `CellGap`, `CellRadius`): colored in OKLab via `Sequential`, `Diverging`, `ThemePalette` (`Series1..Series4`), or custom `Palette` stops (`>= 2` colors). Missing (`null` / `NaN`) cells use `MissingColor` and announce `MissingValueLabel`.
4. **Cell value ink** (`ShowCellValues`, `FormatValue`): optional formatted values drawn inside each cell with automatic light/dark contrast selection.
5. **Interactive legend & tooltip** (`ShowLegend`, `ShowTooltip`, `FormatTooltip`): segmented color-scale range bar supporting hover preview and click-to-pin band filtering, plus a floating hover/focus readout card.

### Dense vs. sparse data

Supply `Values` (`Values[row][col]`) for dense matrices, `Cells` (`IReadOnlyList<HeatmapCell>`) for sparse entries or custom `Label` overrides, or both together (`Cells` overlays matching coordinates in `Values`).

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Hovering cells, navigating with keyboard arrows, and clicking legend bands update surface state immediately via `InvalidatePaint` with zero DOM rebuilds.
- Colors calibrate in OKLab for perceptual uniformity across light and dark themes.

## Accessibility and keyboard

- The matrix surface exposes `role="grid"` with `aria-label` (from `Label`, `Title`, or `"Heatmap"`), `aria-rowcount`, `aria-colcount`, and `aria-description`; legend band buttons expose `aria-pressed` when pinned.
- Missing cells announce `MissingValueLabel` (`"No data"`) so empty observations are never confused with zero.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between the matrix grid and interactive legend band swatches. |
| `ArrowUp` / `ArrowDown` | Moves focus one row up or down within the matrix. |
| `ArrowLeft` / `ArrowRight` | Moves focus one column left or right within the matrix. |
| `PageUp` / `PageDown` | Jumps up or down by 5 rows. |
| `Home` / `End` | Jumps to the first or last column in the current row (`Ctrl`/`Cmd+Home` or `End` jumps to `(0, 0)` or the bottom-right cell). |
| `Enter` / `Space` | Selects the focused cell and invokes `OnCellSelected` (or pins/unpins a legend band). |
| `Escape` | Closes the active tooltip and clears any pinned or hovered legend band filter. |

## Responsive and performance notes

- **Responsive**: leave `Width = 0` so column widths stretch to fill the container width automatically while keeping `CellHeight` (36 px default) and `CellGap` (2 px default) crisp.
- **Performance**: layout geometry (`MatrixLayout`) and color stops compute once per data/resize change, and `IChartExportable` generates standalone SVG and pure-C# PNG exports directly from the resolved model.

## API reference

Public properties and callbacks on `Heatmap`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CellGap` | `float` | `2` | Spacing between adjacent cells in logical pixels. |
| `CellHeight` | `float` | `36` | Target height of each matrix cell in logical pixels. |
| `CellRadius` | `float` | `4` | Corner radius of matrix cells in logical pixels. |
| `CenterValue` | `double?` | `null` | Optional midpoint value for `Diverging` scale (defaults to `0` when domain spans zero). |
| `ColorScale` | `HeatmapColorScale` | `Sequential` | Scale mode: `Sequential`, `Diverging`, or `ThemePalette`. |
| `Description` | `string?` | `null` | Optional subtitle rendered beneath `Title`. |
| `EmptyLabel` | `string` | `"No data"` | Text displayed when a matrix has no rows or columns. |
| `HighColor` | `Color?` | `null` | Optional high-end color override. |
| `Label` | `string?` | `null` | Accessible name for the grid (falls back to `Title` or `"Heatmap"`). |
| `LowColor` | `Color?` | `null` | Optional low-end color override. |
| `MaxValue` | `double?` | `null` | Optional explicit upper bound for the color domain. |
| `MidColor` | `Color?` | `null` | Optional midpoint color override (used by `Diverging`). |
| `MinValue` | `double?` | `null` | Optional explicit lower bound for the color domain. |
| `MissingColor` | `Color?` | `null` | Optional fill color for missing (`null` / `NaN`) cells. |
| `MissingValueLabel` | `string` | `"No data"` | Label shown for missing (`null` / `NaN`) cells in tooltips and announcements. |
| `SelectedCell` | `ValueTuple<int, int>?` | `null` | Controlled selected `(Row, Column)` cell coordinate. |
| `ShowCard` | `bool?` | `null` | Optional card frame wrapper; defaults to `true` when `Title` or `Description` is set. |
| `ShowCellValues` | `bool` | `false` | Draws formatted values inside cells with contrast-aware ink. |
| `ShowColumnLabels` | `bool` | `true` | Shows X-axis column labels above the matrix. |
| `ShowLegend` | `bool` | `true` | Shows the interactive color-scale legend range bar below the matrix. |
| `ShowRowLabels` | `bool` | `true` | Shows Y-axis row labels left of the matrix. |
| `ShowTooltip` | `bool` | `true` | Shows the hover/focus tooltip readout card. |
| `Title` | `string?` | `null` | Optional card heading rendered above the heatmap. |
| `Width` | `float` | `0` | Optional fixed width in logical pixels (`0` fills container width). |
| `Cells` | `IReadOnlyList<HeatmapCell>?` | `null` | Sparse cell entries and optional per-cell label overrides. |
| `Palette` | `IReadOnlyList<Color>?` | `null` | Optional custom color stops (length >= 2 overrides the preset scale stops). |
| `Values` | `IReadOnlyList<IReadOnlyList<double?>>?` | `null` | Dense 2D matrix values (`Values[row][col]`; `null`/`NaN` render as missing). |
| `XLabels` | `IReadOnlyList<string>` | `[]` | Column (X-axis) category labels. |
| `YLabels` | `IReadOnlyList<string>` | `[]` | Row (Y-axis) category labels. |
| `FormatTooltip` | `Func<HeatmapCellInfo, string>?` | `null` | Optional custom tooltip formatter receiving `HeatmapCellInfo`. |
| `FormatValue` | `Func<double, string>?` | `null` | Optional custom numeric formatter for cell labels and legend ticks. |
| `OnCellHovered` | `Action<HeatmapCellInfo?>?` | `null` | Raised when the hovered/focused cell changes (`null` when cleared). |
| `OnCellSelected` | `Action<HeatmapCellInfo>?` | `null` | Raised when a user selects a cell via click, `Enter`, or `Space`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentSelectedCell` | `ValueTuple<int, int>?` | `—` | Read-only current selected `(Row, Column)` coordinate. |
| `FocusedCell` | `ValueTuple<int, int>?` | `—` | Read-only keyboard-focused `(Row, Column)` coordinate. |
| `HighlightedBand` | `int?` | `—` | Read-only legend color band index currently hovered or pinned. |
| `HoveredCell` | `ValueTuple<int, int>?` | `—` | Read-only pointer-hovered `(Row, Column)` coordinate. |
| `IsTooltipOpen` | `bool` | `—` | Read-only flag indicating whether the cell tooltip is currently open. |
| `Model` | `HeatmapModel` | `—` | Read-only compiled 2D matrix model. |
| `PinnedBand` | `int?` | `—` | Read-only pinned legend color band index, or null. |
| `Reading` | `string?` | `—` | Read-only accessible reading string for the active cell. |
| `TooltipPrimary` | `string?` | `—` | Read-only primary headline text currently displayed in the tooltip. |
| `TooltipSecondary` | `string?` | `—` | Read-only secondary coordinate text currently displayed in the tooltip. |

## Supporting types

### `HeatmapCell` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Row` | `int` | `—` | Zero-based row index in `YLabels`. |
| `Column` | `int` | `—` | Zero-based column index in `XLabels`. |
| `Value` | `double?` | `—` | Numeric value for the cell (`null` renders as missing). |
| `Label` | `string?` | `—` | Optional custom label overriding formatted numeric text inside the cell. |

### `HeatmapCellInfo` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Row` | `int` | `—` | Zero-based row index of the inspected cell. |
| `Column` | `int` | `—` | Zero-based column index of the inspected cell. |
| `RowLabel` | `string` | `—` | Resolved `YLabels[Row]` category name. |
| `ColumnLabel` | `string` | `—` | Resolved `XLabels[Column]` category name. |
| `Value` | `double?` | `—` | Cell numeric value, or null when missing. |
| `Normalized` | `double?` | `—` | Normalized position (`0..1`) within the color domain, or null when missing. |
| `CustomLabel` | `string?` | `—` | Optional custom label supplied via `HeatmapCell.Label`. |

### `HeatmapColorScale` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Sequential` | `0` | Perceptually uniform single-direction OKLab ramp from low neutral/tint to high accent. |
| `Diverging` | `1` | Three-stop OKLab diverging ramp centered on `CenterValue` (or `0` when the domain spans zero). |
| `ThemePalette` | `2` | Multi-stop OKLab ramp across the active theme's `Series1..Series4` palette (or `Palette`). |

### `HeatmapModel` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `XLabels` | `IReadOnlyList<string>` | `—` | Normalized column category labels. |
| `YLabels` | `IReadOnlyList<string>` | `—` | Normalized row category labels. |
| `Columns` | `int` | `—` | Total number of matrix columns. |
| `Rows` | `int` | `—` | Total number of matrix rows. |
| `Min` | `double` | `—` | Resolved lower bound of the active color domain. |
| `Max` | `double` | `—` | Resolved upper bound of the active color domain. |
| `Center` | `double` | `—` | Resolved midpoint value used for `Diverging` color interpolation. |
| `HasValues` | `bool` | `—` | True when at least one finite numeric value exists in the matrix. |
| `Scale` | `HeatmapColorScale` | `—` | Active color scale mode resolved for the model. |

## Related

- [Activity heatmap](/arc/activity-heatmap): GitHub-style 7-row calendar matrix for daily counts across weeks and months.
- [Bar chart](/arc/bar-chart): Compare discrete quantities along a shared numeric baseline.
- [Data grid](/arc/data-grid): Interactive multi-column table with sorting, filtering, and cell formatting.
- [Line chart](/arc/line-chart): Multi-series continuous time trends with legend toggles.

## Source

- `src/AwA.Arc.Charts/Charts/Heatmap.cs`
- NuGet package: `AwAUI.Arc`
