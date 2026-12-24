---
title: "Choropleth explorer"
summary: "A quantile-shaded regional map linked to a live ranked sidebar: switch between United States and Europe, swap between Revenue, YoY Growth, and Adoption metrics, hover to highlight regions and rows in lockstep, or click any region to drill into its sub-regions."
---

<Demo name="Choropleth explorer" />

## When to use

`ChoroplethExplorer` pairs a quantile-shaded geographic canvas with a synchronized ranked sidebar so users can spot regional highs and lows at a glance and immediately inspect exact values or drill down one level. Clicking a region on either the map or the ranked list switches the canvas into that region's sub-regions (counties or metro hubs) and re-ranks the sidebar around the finer breakdown.

- **Territory revenue and growth reviews**: Shade US or European regions by ARR (`$K`), year-over-year growth (`%`), or product adoption (`%`) to see both geographic clustering and top-to-bottom rankings together.
- **Regional drill-down workflows**: Click any macro region—such as `Pacific West`, `Northeast`, or `DACH`—to open its constituent metro areas and counties, complete with a breadcrumb button back to the overview map.
- **Linked map-and-list inspection**: Hover over either a polygon on the `DrawingSurface` or a row in the ranked sidebar to highlight both simultaneously without cluttering the map with permanent text tables.

## When not to use

- **Precise multi-column regional comparisons**: Color quantile bins group nearby values together; when exact differences across many metrics matter more than spatial layout, use [Table](/arc/table) or [Data grid](/arc/data-grid).
- **Non-geographic categories**: When items represent product lines, customer plans, or engineering teams rather than geography, use [Treemap](/arc/treemap) or [Bar chart](/arc/bar-chart).
- **3D global revenue visualizations or office marker pins**: Use [Revenue globe](/arc/revenue-globe) for global 3D views or [Geo map](/arc/geo-map) / [Offices map](/arc/offices-map) for point-based location data.

## Usage

Install `AwAUI.Arc.Blocks.Analytics` and register Arc theme tokens and analytics blocks once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<ChoroplethExplorer Title="EMEA & NA territory performance"
                    Subtitle="Switch between ARR, YoY growth, and adoption. Click any territory to inspect metro sub-regions."
                    Class="w-full" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var explorer = new ChoroplethExplorer
{
    Title = "EMEA & NA territory performance",
    Subtitle = "Switch between ARR, YoY growth, and adoption. Click any territory to inspect metro sub-regions.",
    Class = "w-full",
};
```

## Anatomy and states

### Header switches, map canvas, and ranked sidebar

1. **Header bar**: Displays `Title`, `Subtitle`, and two compact `SegmentedControl` switches: a market switcher (`United States` vs `Europe`) and a metric switcher (`Revenue`, `YoY Growth`, `Adoption`). Switching markets automatically exits any active sub-region drill-down and clears hover state.
2. **Retained map canvas (`DrawingSurface`)**: Renders `500f × 300f` geometry (`style="width: 100%; height: 300px;"`) inside a bordered container with floating region code badges at each polygon centroid (or sub-region name badges in drill-down mode).
3. **Quantile legend strip**: Renders five OKLab-interpolated color swatches from `0.16` to `1.0` intensity using `ArcColor.LerpOklab` between `--arc-surface` and the active metric's accent (`--arc-series-1` for Revenue, `--arc-success` for YoY Growth, `--arc-series-2` for Adoption), labeled with five evenly spaced values from `minVal` to `maxVal`.
4. **Linked ranked sidebar**: Lists every top-level region (or the active region's four sub-regions) sorted descending by the active metric, showing rank number, name, formatted value, and a proportional `ProgressBar`.

### Quantile bucketing and drill-down states

- **Quantile shading**: Each region's normalized position `(val - minVal) / (maxVal - minVal)` is mapped into five discrete quantile buckets (`0..4`), then interpolated in OKLab space so perceptual contrast stays even across Light and Dark themes.
- **Hover synchronization**: Pointer moves on the map hit-test polygons (falling back to nearest centroid within threshold), while pointer enter/leave on sidebar rows updates the same hovered code, stroking the active polygon with `--arc-foreground` (`2.4px`) and highlighting the corresponding sidebar button.
- **Drill-down mode**: Clicking a top-level region on the map or sidebar replaces the overview polygons with a 2×2 sub-region tile grid on the `DrawingSurface`, updates the ranked list to `{Region} counties`, and reveals a `"← All US/Europe regions"` pill button plus a sub-region count `Badge`.

### Composition and shell properties

`ChoroplethExplorer` supports standard AwA.Arc composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-series-1`, `--arc-series-2`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- Sidebar row cards use `.arc-analytics-surface` transitions for border and background hover feedback, while `DrawingSurface` repaints immediately when the market, metric, drill-down region, or hovered code changes (`PaintVersion`).
- Honors `ArcThemeManager.MotionLevel`: **Full** animates card surface and progress-bar transitions; **Reduced** limits CSS transitions to `120ms` opacity fades; **Off** snaps immediately.

## Accessibility and keyboard

- Every row in the ranked sidebar is a focusable `<button type="button">` with `focus-visible:ring-2 focus-visible:ring-focus-ring`, allowing keyboard users to explore values and press `Enter` or `Space` to drill down into any top-level region without requiring pointer hover on the map.
- Both header `SegmentedControl` switches support arrow-key navigation between markets and metrics, and the drill-down back button is keyboard-reachable above the map.
- A polite `BlockAnnouncer` live region (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces market switches, metric switches, drilled-in region names, and returns to the overview map.

## API reference

Public properties on `ChoroplethExplorer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Regional market choropleth"` | Primary title displayed in the header bar. |
| `Subtitle` | `string` | `"Quantile-shaded regions linked to a live rank list. Click any region to drill into sub-regions."` | Secondary descriptive text displayed beneath the title. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ChoroplethRegion` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Code` | `string` | `—` | Short region code rendered inside centroid map pills and used for hover/drill-down matching. |
| `Name` | `string` | `—` | Display name of the region shown in the ranked sidebar and drill-down badge. |
| `RevenueK` | `double` | `—` | Annual recurring revenue value in thousands of USD (`$K`). |
| `GrowthPct` | `double` | `—` | Signed year-over-year growth percentage. |
| `AdoptionPct` | `double` | `—` | Product adoption percentage (`0–100`). |
| `Polygon` | `IReadOnlyList<(float X, float Y)>` | `—` | Normalized (`0–1`) polygon coordinates rendered on the map `DrawingSurface`. |
| `SubRegions` | `IReadOnlyList<ChoroplethSubRegion>` | `—` | Child county or metro entries revealed when drilling into this region. |

### `ChoroplethSubRegion` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Code` | `string` | `—` | Short identifier for the sub-region tile. |
| `Name` | `string` | `—` | Display name of the county or metro area. |
| `RevenueK` | `double` | `—` | Sub-region ARR value in thousands of USD (`$K`). |
| `GrowthPct` | `double` | `—` | Sub-region signed year-over-year growth percentage. |
| `AdoptionPct` | `double` | `—` | Sub-region product adoption percentage. |

## Related

- [Revenue globe](/arc/revenue-globe): Interactive 3D globe visualizing geographic revenue clusters.
- [Geo map](/arc/geo-map): Regional choropleth and marker map primitive for custom geographic plots.
- [KPI drilldown](/arc/kpi-drilldown): Headline KPI cards that expand into trend charts and dimension breakdowns.
- [Metric explorer](/arc/metric-explorer): Multi-metric KPI strip with range windows and prior-period overlays.
- [Cohort retention](/arc/cohort-retention): Cohort heatmap and curve explorer with segment filtering.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/ChoroplethExplorer.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
