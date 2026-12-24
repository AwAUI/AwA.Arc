---
title: "Metrics dashboard"
summary: "A one-screen analytics overview with a range switch, metric tabs that count to their totals, an inspectable area chart that can overlay the previous period, and two ranked lists."
---

<Demo name="Metrics dashboard" />

## When to use

`MetricsDashboard` — A one-screen analytics overview with a range switch, metric tabs that count to their totals, an inspectable area chart that can overlay the previous period, and two ranked lists.

- Use when you need a one-screen analytics overview with a range switch, metric tabs that count to their totals, an inspectable area chart that can overlay the previous period, and two ranked lists.
- **Complete workspace templates**: assemble full-page CRM, calendar, inbox, commerce, or project views wired to Arc tokens.
- **Interactive product prototypes**: demonstrate realistic multi-panel workflows with keyboard navigation and live state.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Blocks.Screens` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensWorkspaceControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`MetricsDashboard` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-atomic`, `aria-current`, `aria-hidden`, `aria-live`.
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

- **Responsive**: Full-page Web Analytics Metrics Dashboard screen (1:1 port of official `uiarc.dev/components/screens/metrics-dashboard`): Features Halden multi-site analytics (`halden.io`, `docs.halden.io`, `status.halden.io`), primary nav (`Overview`, `Pages`, `Sources`, `Locations`, `Devices`, `Goals`), saved views (`Launch week`, `Pricing page`, `Organic search`, `DACH visitors`) with save-view creation, realtime `Online now` 30-bar pulse card, date range dropdown & CSV export, interactive filter chips & searchable filter popover, a single retained 60fps DrawingSurface rendering the 5-KPI hero card, monotone cubic spline area chart with previous-period dashed overlay, hover crosshair + tooltip, drag-to-zoom brush selection, breakdown cards, sortable drilldown tables, and an isolated floating right detail drawer — all with 0 root VDOM rebuilds and 0 idle timers.
- **Performance**: Full-page Web Analytics Metrics Dashboard screen (1:1 port of official `uiarc.dev/components/screens/metrics-dashboard`): Features Halden multi-site analytics (`halden.io`, `docs.halden.io`, `status.halden.io`), primary nav (`Overview`, `Pages`, `Sources`, `Locations`, `Devices`, `Goals`), saved views (`Launch week`, `Pricing page`, `Organic search`, `DACH visitors`) with save-view creation, realtime `Online now` 30-bar pulse card, date range dropdown & CSV export, interactive filter chips & searchable filter popover, a single retained 60fps DrawingSurface rendering the 5-KPI hero card, monotone cubic spline area chart with previous-period dashed overlay, hover crosshair + tooltip, drag-to-zoom brush selection, breakdown cards, sortable drilldown tables, and an isolated floating right detail drawer — all with 0 root VDOM rebuilds and 0 idle timers.

## API reference

Public properties and callbacks on `MetricsDashboard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultMetric` | `string` | `"visitors"` | Text value controlling the component's default metric content. |
| `DefaultRange` | `string` | `"30d"` | Text value controlling the component's default range content. |
| `DefaultSite` | `string` | `"web"` | Text value controlling the component's default site content. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides or selects the Arc motion intensity used by this component. |
| `Title` | `string` | `"Metrics dashboard"` | Primary title displayed by the component. |
| `OnReady` | `Action<MetricsDashboard>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveMetricKey` | `string` | `not extracted` | Read-only active metric key state exposed by the component. |
| `ActiveNavId` | `string` | `not extracted` | Read-only active nav id state exposed by the component. |
| `ActivePage` | `string` | `not extracted` | Read-only active page state exposed by the component. |
| `ActiveRange` | `string` | `not extracted` | Read-only active range state exposed by the component. |
| `ActiveSiteId` | `string` | `not extracted` | Read-only active site id state exposed by the component. |
| `ComparePrevious` | `bool` | `not extracted` | Read-only compare previous state exposed by the component. |
| `CurrentSpan` | `MetricsDateSpan` | `not extracted` | Read-only current span state exposed by the component. |
| `ExcludeInternalTraffic` | `bool` | `not extracted` | Read-only exclude internal traffic state exposed by the component. |
| `Filters` | `IReadOnlyList<MetricsFilter>` | `not extracted` | Read-only filters state exposed by the component. |
| `HoveredPointIndex` | `int?` | `not extracted` | Read-only hovered point index state exposed by the component. |
| `IsZoomed` | `bool` | `not extracted` | Read-only is zoomed state exposed by the component. |
| `LastExportedCsv` | `string` | `not extracted` | Read-only last exported csv state exposed by the component. |
| `PreviousSpan` | `MetricsDateSpan` | `not extracted` | Read-only previous span state exposed by the component. |
| `SavedViews` | `IReadOnlyList<MetricsSavedView>` | `not extracted` | Read-only saved views state exposed by the component. |
| `SelectedDetail` | `MetricsDetailSelection?` | `not extracted` | Read-only selected detail state exposed by the component. |
| `SeriesPointCount` | `int` | `not extracted` | Read-only series point count state exposed by the component. |
| `TableSearch` | `string` | `not extracted` | Read-only table search state exposed by the component. |
| `TableSortAscending` | `bool` | `not extracted` | Read-only table sort ascending state exposed by the component. |
| `TableSortKey` | `string` | `not extracted` | Read-only table sort key state exposed by the component. |
| `WeeklyEmailReport` | `bool` | `not extracted` | Read-only weekly email report state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `MetricsDateSpan` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Start` | `int` | `—` | Numeric value supplied by the consuming application. |
| `End` | `int` | `—` | Numeric value supplied by the consuming application. |

### `MetricsDetailSelection` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `string` | `—` | Text data supplied by the consuming application. |
| `Dim` | `string?` | `—` | Text data supplied by the consuming application. |
| `Id` | `string` | `—` | Stable identifier for the model instance. |

### `MetricsFilter` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Dim` | `string` | `—` | Text data supplied by the consuming application. |
| `Id` | `string` | `—` | Stable identifier for the model instance. |

### `MetricsSavedView` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Site` | `string` | `—` | Text data supplied by the consuming application. |
| `Range` | `string` | `—` | Text data supplied by the consuming application. |
| `Custom` | `MetricsDateSpan?` | `—` | Structured data supplied by the consuming application. |
| `Filters` | `IReadOnlyList<MetricsFilter>` | `—` | Collection data supplied by the consuming application. |

## Related

- [Market terminal](/arc/market-terminal): A trading screen with a candlestick chart you zoom and pan, a live watchlist with sparklines and flashing prices, and a market and limit order ticket with its order list.

## Source

- `src/AwA.Arc.Blocks.Screens.Workspace/Screens/Dashboards/MetricsDashboard.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
