---
title: "Metrics dashboard"
summary: "A one-screen analytics overview with a range switch, metric tabs that count to their totals, an inspectable area chart that can overlay the previous period, and two ranked lists."
---

<Demo name="Metrics dashboard" />

## When to use

`MetricsDashboard` is a full-page web analytics workspace for Halden properties (`halden.io`, `docs.halden.io`, `status.halden.io`). It pairs a persistent sidebar (primary navigation, custom saved views, and a live 30-bar `Online now` pulse card) with a single retained 60fps `DrawingSurface` that draws five interactive KPI tabs, a monotone cubic spline area chart with optional previous-period comparison and drag-to-zoom brushing, ranked breakdown cards, and sortable drilldown tables backed by a floating detail drawer.

- **Product and SaaS web analytics**: monitor visitors, page views, signups, bounce rate, and visit duration across properties with date range presets (`7d`, `30d`, `90d`, `mtd`, `lastMonth`) and brush-selected custom spans.
- **Multi-dimension filtering and saved reports**: stack dimension filter chips (`page`, `source`, `campaign`, `country`, `device`, `browser`, `os`), save custom filter/range presets in the sidebar, and export the active breakdown to CSV.
- **Drilldown inspection without page reloads**: click any breakdown row or conversion goal to open the floating right detail drawer while keeping root `BuildCount` at 1.

## When not to use

- **Financial OHLC candlesticks and live order entry**: use [Market terminal](/arc/market-terminal) for price bars, moving averages, and buy/sell tickets.
- **Multi-series side-by-side comparison on one plot**: use [Line chart](/arc/line-chart) or [Small multiples](/arc/small-multiples) when comparing more than a single metric and its prior period.
- **Compact single-KPI drilldowns**: use [KPI drilldown](/arc/kpi-drilldown) or [Metric explorer](/arc/metric-explorer) when you only need one card rather than a multi-page analytics shell.

## Usage

Install `AwAUI.Arc.Blocks.Screens` and register Arc theme tokens and workspace screen styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensWorkspaceControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<MetricsDashboard Title="Halden Analytics"
                  DefaultSite="web"
                  DefaultRange="30d"
                  DefaultMetric="visitors" />
```

### C#

```csharp
using AwA.Arc.Blocks;

var dashboard = new MetricsDashboard
{
    Title = "Product Analytics",
    DefaultSite = "docs",
    DefaultRange = "90d",
    DefaultMetric = "pageviews",
    OnReady = db =>
    {
        db.SetCompare(true);
        db.ToggleFilter("country", "DE");
    },
};
```

### Anatomy and states

1. **Workspace sidebar**: Switches sites (`halden.io`, `docs.halden.io`, `status.halden.io`), navigates across `Overview`, `Pages`, `Sources`, `Locations`, `Devices`, and `Goals`, selects or creates saved views (`Launch week`, `Pricing page`, `Organic search`, `DACH visitors`), and shows a 30-bar `Online now` visitor pulse indicator.
2. **Header and filter toolbar**: Houses date range presets, custom zoomed span indicator with `Reset zoom`, searchable dimension filter popover (`+ Filter`), removable active filter chips, and CSV export (`LastExportedCsv`).
3. **Retained analytics `DrawingSurface`**: Renders the 5-KPI hero selector (`Visitors`, `Page views`, `Signups`, `Bounce rate`, `Visit duration`) with spring-counted totals, the monotone cubic spline area chart with dashed previous-period overlay (`ComparePrevious`), hover crosshair + floating tooltip, drag-to-zoom brush selection, and ranked breakdown cards or full sortable tables.
4. **Floating detail drawer**: Opens on row or goal selection to inspect segment conversion, bounce, duration, and filter/remove actions.

### Design tokens

Tokens referenced by this screen and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Switching date ranges, filters, or metrics drives 60fps spring interpolation across the five KPI values (`_kpiCur`), the 64-point morphing area spline (`_curGridVal` / `_prevGridVal`), the previous-period comparison alpha (`_compareAlpha`), and breakdown bar lengths (`_barSprings`), stopping the frame loop cleanly once settled.
- Honors `ArcThemeManager.MotionLevel` (or the local `MotionLevel` override): **Full** animates KPI counters and spline morphs, **Reduced** falls back to immediate target updates without morphing springs, and **Off** snaps every visual update at once.

## Accessibility and keyboard

- **Live announcements and semantics**: Site switches, navigation changes, range selections, filter toggles, and exports announce updates through a polite `status` live region (`aria-live="polite"`, `aria-atomic="true"`), while active navigation tabs expose `aria-current`.
- **Non-color delta cues**: Positive and negative KPI changes render signed percentages and directional arrows; `Bounce rate` marks `LowerIsBetter = true` so declines indicate improvement.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | Steps the chart inspection point one day backward or forward (`Shift` extends a brush zoom selection). |
| `Home` / `End` | Jumps chart inspection to the first or last day of the active span (`Shift` extends brush selection). |
| `Enter` | Zooms the dashboard into the active brush selection when at least 2 days are spanned. |
| `Escape` | Clears the active brush selection and hover point, or closes the floating detail drawer. |

## API reference

Public properties and callbacks on `MetricsDashboard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Metrics dashboard"` | Primary title and root workspace label. |
| `DefaultSite` | `string` | `"web"` | Initial site ID (`"web"`, `"docs"`, or `"status"`). |
| `DefaultRange` | `string` | `"30d"` | Initial date range preset (`"7d"`, `"30d"`, `"90d"`, `"mtd"`, or `"lastMonth"`). |
| `DefaultMetric` | `string` | `"visitors"` | Initial KPI metric key (`"visitors"`, `"pageviews"`, `"signups"`, `"bounce"`, or `"duration"`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override for testing or local control. |
| `OnReady` | `Action<MetricsDashboard>?` | `null` | Invoked once when mounted for programmatic control or test inspection. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveMetricKey` | `string` | `not extracted` | Read-only active KPI metric key plotted on the spline chart. |
| `ActiveNavId` | `string` | `not extracted` | Read-only active sidebar navigation item or saved view ID. |
| `ActivePage` | `string` | `not extracted` | Read-only resolved page ID (`"overview"`, `"pages"`, `"sources"`, `"locations"`, `"devices"`, or `"goals"`). |
| `ActiveRange` | `string` | `not extracted` | Read-only active range key or `"custom"` when zoomed/saved. |
| `ActiveSiteId` | `string` | `not extracted` | Read-only active site property ID. |
| `ComparePrevious` | `bool` | `not extracted` | Read-only flag indicating whether the dashed previous-period overlay is enabled. |
| `CurrentSpan` | `MetricsDateSpan` | `not extracted` | Read-only inclusive day-index span currently displayed. |
| `ExcludeInternalTraffic` | `bool` | `not extracted` | Read-only flag indicating whether internal team traffic is excluded. |
| `Filters` | `IReadOnlyList<MetricsFilter>` | `not extracted` | Read-only list of active dimension filters. |
| `HoveredPointIndex` | `int?` | `not extracted` | Read-only index of the currently inspected point on the chart, or `null`. |
| `IsZoomed` | `bool` | `not extracted` | Read-only flag indicating whether a custom brush zoom span is active. |
| `LastExportedCsv` | `string` | `not extracted` | Read-only CSV payload produced by the most recent export action. |
| `PreviousSpan` | `MetricsDateSpan` | `not extracted` | Read-only inclusive day-index span used for previous-period comparison. |
| `SavedViews` | `IReadOnlyList<MetricsSavedView>` | `not extracted` | Read-only list of sidebar saved view presets. |
| `SelectedDetail` | `MetricsDetailSelection?` | `not extracted` | Read-only row or goal open in the detail drawer, or `null`. |
| `SeriesPointCount` | `int` | `not extracted` | Read-only number of daily points in the active series. |
| `TableSearch` | `string` | `not extracted` | Read-only search query filtering drilldown table rows. |
| `TableSortAscending` | `bool` | `not extracted` | Read-only sort direction flag for the active drilldown table. |
| `TableSortKey` | `string` | `not extracted` | Read-only column key currently sorting the drilldown table. |
| `WeeklyEmailReport` | `bool` | `not extracted` | Read-only flag indicating whether weekly summary emails are enabled. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` | Disables motion and applies all visual updates immediately. |

### `MetricsDateSpan` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Start` | `int` | `—` | Inclusive starting day index (`0..199`) within the 200-day dataset. |
| `End` | `int` | `—` | Inclusive ending day index (`0..199`) within the 200-day dataset. |

### `MetricsDetailSelection` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `string` | `—` | Selection category (`"row"` or `"goal"`). |
| `Dim` | `string?` | `null` | Dimension identifier when `Kind` is `"row"` (for example `"page"` or `"source"`). |
| `Id` | `string` | `—` | Identifier of the selected row item or conversion goal. |

### `MetricsFilter` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Dim` | `string` | `—` | Filterable dimension key (`"page"`, `"source"`, `"campaign"`, `"country"`, `"device"`, `"browser"`, or `"os"`). |
| `Id` | `string` | `—` | Catalog item identifier within that dimension. |

### `MetricsSavedView` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier for the saved view preset. |
| `Label` | `string` | `—` | Display label shown in the sidebar saved views list. |
| `Site` | `string` | `—` | Target site ID activated when selecting this preset. |
| `Range` | `string` | `—` | Target range preset key or `"custom"`. |
| `Custom` | `MetricsDateSpan?` | `null` | Optional custom day span when `Range` is `"custom"`. |
| `Filters` | `IReadOnlyList<MetricsFilter>` | `—` | Dimension filters applied when activating this preset. |

## Related

- [Market terminal](/arc/market-terminal): OHLC candlestick trading terminal with live watchlist and order ticket.
- [KPI drilldown](/arc/kpi-drilldown): Focused KPI card with category breakdown and chart drilldown.
- [Metric explorer](/arc/metric-explorer): Exploratory metric breakdown block with interactive filtering.
- [Small multiples](/arc/small-multiples): Synchronized grid of charts for comparing many series side by side.

## Source

- `src/AwA.Arc.Blocks.Screens.Workspace/Screens/Dashboards/MetricsDashboard.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
