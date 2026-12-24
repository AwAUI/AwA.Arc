---
title: "Dashboard host"
summary: "Draggable and resizable dashboard grid host with a shared global filter bus, per-widget refresh and stale tracking, isolated error boundaries, and AOT-safe JSON layout persistence."
---

<Demo name="Filter-linked dashboard canvas" />

## When to use

`DashboardHost` arranges arbitrary application widgets on a responsive multi-column grid canvas where operators can drag headers to reposition cards, resize spans from corner handles, broadcast shared filter state across widgets, and persist layouts as AOT-safe JSON. Each widget executes inside an isolated render/refresh error boundary with its own staleness timer and Retry action so one failing data source never tears down the surrounding workspace.

- **Executive & revenue operations cockpits**: bind top-level region, date range, or tenant controls to a shared `DashboardFilterBus` so KPI cards, SLA monitors, and alert feeds recalculate together.
- **Live telemetry & NOC monitoring boards**: configure per-widget `RefreshInterval` polling and `StaleAfter` thresholds so delayed feeds surface a `"Stale"` warning badge without blocking responsive widgets.
- **User-customizable analytics workspaces**: let analysts drag, resize, or close widgets, then save and restore `DashboardLayoutSnapshot` JSON across sessions via `SerializeLayoutJson()` and `ApplyLayoutJson()`.
- **Locked kiosk or embedded reporting views**: set `ReadOnly = true` to freeze positions, hide close/resize handles, and keep interactive widget content and refresh triggers active.

## When not to use

- **Static metrics overview with fixed cards**: use [Metrics dashboard](/arc/metrics-dashboard) when a curated multi-card layout does not require user drag-and-drop repositioning or layout serialization.
- **Split-pane IDE or tool-window docking**: use [Dock layout](/arc/dock-layout) or [Resizable panels](/arc/resizable-panels) when panes share splitter edges rather than a column-and-row widget grid.
- **Multi-dimension slicing and aggregation over tabular facts**: use [Pivot grid](/arc/pivot-grid) for row/column/value zone pivoting and cell drill-down.

## Usage

Install `AwAUI.Arc.Planning` and register Arc theme tokens and planning controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Planning
```

```csharp
ArcTheme.Register();
AwA.Arc.Planning.ArcPlanningControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Planning

<div class="flex flex-col gap-3">
    <div class="flex items-center gap-2">
        <Button Size="ControlSize.Small"
                Variant="ButtonVariant.Secondary"
                OnClick="@(_ => _filterBus.Set("region", "Global"))">
            Global
        </Button>
        <Button Size="ControlSize.Small"
                Variant="ButtonVariant.Secondary"
                OnClick="@(_ => _filterBus.Set("region", "APAC"))">
            APAC
        </Button>
    </div>

    <DashboardHost Widgets="@_widgets"
                   FilterBus="@_filterBus"
                   Columns="12"
                   RowHeight="96"
                   Gap="12"
                   OnLayoutChange="@HandleLayoutChange" />
</div>

@code {
    readonly DashboardFilterBus _filterBus = new();
    readonly DashboardWidget[] _widgets =
    [
        new("rev", "Quarterly Revenue",
            ctx => new Text($"Region: {ctx.GetFilter<string>("region") ?? "Global"} — $1.42M"),
            Col: 0, Row: 0, ColSpan: 6, RowSpan: 2, StaleAfter: TimeSpan.FromMinutes(5)),
        new("sla", "SLA Compliance",
            ctx => new Text($"99.94% ({ctx.GetFilter<string>("region") ?? "Global"})"),
            Col: 6, Row: 0, ColSpan: 6, RowSpan: 2),
    ];

    void HandleLayoutChange(DashboardLayoutSnapshot snapshot)
    {
        var json = DashboardLayoutSerializer.Serialize(snapshot);
        // Persist json to user preferences
    }
}
```

### Programmatic C# usage

```csharp
using AwA.Arc.Planning;
using AwAUI.UI;

var bus = new DashboardFilterBus();
var host = new DashboardHost
{
    Widgets =
    [
        new DashboardWidget(
            Id: "throughput",
            Title: "API Throughput",
            Render: ctx => new Text($"Env: {ctx.GetFilter<string>("env") ?? "prod"} · Refresh #{ctx.RefreshCount}"),
            Col: 0,
            Row: 0,
            ColSpan: 6,
            RowSpan: 2,
            MinColSpan: 3,
            MinRowSpan: 1,
            RefreshInterval: TimeSpan.FromSeconds(30),
            StaleAfter: TimeSpan.FromMinutes(2),
            RefreshAsync: async (ctx, ct) => await ReloadMetricsAsync(ctx.GetFilter<string>("env"), ct),
            Closable: true),
    ],
    FilterBus = bus,
    Columns = 12,
    RowHeight = 96.0,
    Gap = 12.0,
    OnWidgetError = err => Console.WriteLine($"Widget {err.WidgetId} failed in {err.Phase}: {err.Exception.Message}"),
};
```

## Anatomy and states

`DashboardHost` positions each visible `DashboardWidget` inside a percentage-width, pixel-height grid frame inside an `arc-dashboard-host` region:

1. **Widget frame (`[data-slot="arc-dashboard-widget"]`)**: renders the widget title bar, optional `"Stale"` warning `Badge` (`[data-slot="arc-dashboard-stale-badge"]`), manual refresh button (`[data-slot="arc-dashboard-widget-refresh"]`), optional close button (`Closable && !ReadOnly`), scrollable body, and corner resize handle (`Resizable && !ReadOnly`).
2. **Global filter bus (`DashboardFilterBus`)**: holds typed key/value filters (`Set`, `Get<T>`, `Remove`, `Clear`). Whenever a filter changes, `OnGlobalFilterChange` fires and every mounted widget re-renders with updated `DashboardWidgetContext.GlobalFilters`.
3. **Isolated error boundary (`[data-slot="arc-dashboard-widget-error"]`)**: exceptions thrown inside a widget's `Render` delegate or `RefreshAsync` task are caught per widget, reported via `OnWidgetError` with `Phase` (`"render"` or `"refresh"`), and replaced with an inline `role="alert"` card containing a **Retry** button (`[data-slot="arc-dashboard-widget-retry"]`).
4. **Collision resolution & persistence**: dragging, resizing, or calling `MoveWidget` / `ResizeWidget` automatically pushes overlapping widgets downward (`ResolveCollisions`) and emits a `DashboardLayoutSnapshot` via `OnLayoutChange`.

### Interaction states

- **Stale**: when `StaleAfter` is set and either the widget has never refreshed or `Now() - LastRefreshedAt >= StaleAfter`, `IsWidgetStale` returns `true` and the header shows a warning `Badge`.
- **Refreshing**: `RefreshWidgetAsync` disables the widget's refresh toolbar button while `RefreshAsync` runs and increments `RefreshCount` and `AttemptNumber` on completion.
- **Read-only (`ReadOnly`)**: disables pointer dragging, `Alt+Arrow` movement, resize handles, and close buttons while keeping refresh buttons and widget content interactive.
- **Hidden (`SetWidgetHidden`)**: hides closed widgets from the canvas while retaining their coordinates in `DashboardLayoutSnapshot`.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by `DashboardHost` and `AwAUI.Arc.Planning`:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-danger-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-raised`, `--arc-warning`

## Motion

- Widget frames transition `box-shadow` and `border-color` over `140ms var(--ease-arc-standard)` via `.arc-plan-widget` in `arc-planning.css`.
- Honors `ArcThemeManager.MotionLevel`: when **Reduced** or **Off** is active (`[data-arc-motion=reduced]` / `[data-arc-motion=off]`), CSS transitions on `.arc-plan-widget` are disabled so position and elevation updates apply immediately.

## Accessibility and keyboard

- **Semantic roles**: the outer canvas exposes `role="region"` with `aria-label` (`AriaLabel`, default `"Dashboard"`); each widget frame carries `role="article"`, `aria-label="{widget.Title}"`, and `TabIndex="0"`; isolated widget error cards expose `role="alert"`.
- **Live announcements**: widget moves announce `"Moved widget {id} to column {c}, row {r}"` through an internal `role="status"` polite live region (`[data-slot="arc-planning-announcer"]`).
- **Trigger labels**: refresh (`"Refresh {Title}"`), close (`"Close {Title}"`), and resize (`"Resize {Title}"`) controls include explicit `aria-label` attributes.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between widget frames and header/retry action buttons. |
| `Alt+ArrowLeft` / `Alt+ArrowRight` | Moves the focused widget one column left or right (clamped to `Columns`, unless `ReadOnly`). |
| `Alt+ArrowUp` / `Alt+ArrowDown` | Moves the focused widget one row up or down (unless `ReadOnly`). |
| `Enter` / `Space` | Activates the focused refresh, close, or error-boundary **Retry** button. |

## Responsive and performance notes

- **Responsive**: widget horizontal geometry uses percentage tracks (`left: calc(...%)`, `width: calc(...% - gap)`) computed from `Columns` (`12` by default) and `Gap`, while vertical height scales dynamically from the deepest visible `Row + RowSpan`, `RowHeight`, and `Gap`.
- **Performance**: `RefreshInterval` timers (`>= 250ms`) run per widget without tearing down sibling widgets, and `DashboardLayoutSerializer` uses `PlanningJsonContext` source generation for zero-reflection NativeAOT serialization.

## API reference

Public properties, commands, and callbacks on `DashboardHost`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Widgets` | `IReadOnlyList<DashboardWidget>?` | `null` | Catalog of widget descriptors hosted on the dashboard grid. |
| `FilterBus` | `DashboardFilterBus?` | `Internal` | Shared cross-widget filter bus; defaults to an internal instance when `null`. |
| `Columns` | `int` | `12` | Total number of responsive grid columns (`>= 1`). |
| `RowHeight` | `double` | `96` | Height in pixels of a single grid row (clamped to `>= 40`). |
| `Gap` | `double` | `12` | Spacing in pixels between adjacent widget cells. |
| `ReadOnly` | `bool` | `false` | Locks widget positions, spans, and close actions while keeping refresh and widget content interactive. |
| `Clock` | `Func<DateTimeOffset>?` | `null` | Optional time provider used when evaluating `StaleAfter` thresholds; defaults to `DateTimeOffset.UtcNow`. |
| `AriaLabel` | `string` | `"Dashboard"` | Accessible name exposed on the root `region` element. |
| `OnLayoutChange` | `Action<DashboardLayoutSnapshot>?` | `null` | Invoked when a widget is moved, resized, or hidden/shown. |
| `OnWidgetError` | `Action<DashboardWidgetErrorEvent>?` | `null` | Invoked when a widget throws during `"render"` or `"refresh"`. |
| `OnWidgetRefresh` | `Action<string>?` | `null` | Invoked with the widget ID after `RefreshWidgetAsync` succeeds. |
| `OnGlobalFilterChange` | `Action<string?, object?>?` | `null` | Invoked when a filter on `ActiveFilterBus` is updated, removed, or cleared (`null` key). |
| `ActiveFilterBus` | `DashboardFilterBus` | `—` | Read-only active filter bus instance bound to the host. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `DashboardFilterBus` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Changed` | `event Action<string?, object?>?` | `—` | Raised whenever a filter key is added, updated, removed, or cleared (`null` key). |
| `Snapshot()` | `IReadOnlyDictionary<string, object?>` | `—` | Returns a point-in-time copy of all active filter key/value pairs. |
| `Get(string)` | `object?` | `—` | Retrieves the untyped value for `key`, or `null` if absent. |
| `Get<T>(string, T?)` | `T?` | `default` | Retrieves a typed value for `key` if present and assignable to `T`, otherwise `fallback`. |
| `Set(string, object?)` | `void` | `—` | Sets or updates `key` and notifies subscribers when the value changed. |
| `Remove(string)` | `bool` | `—` | Removes `key` and raises `Changed(key, null)` if it existed. |
| `Clear()` | `void` | `—` | Clears all active filters and raises `Changed(null, null)`. |

### `DashboardWidget` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique widget identifier used for placements, timers, and snapshots. |
| `Title` | `string` | `—` | Header title displayed in the widget frame and `aria-label`. |
| `Render` | `Func<DashboardWidgetContext, Node>` | `—` | Delegate producing the widget body `Node` from the current `DashboardWidgetContext`. |
| `Col` | `int` | `0` | Initial zero-based starting column index. |
| `Row` | `int` | `0` | Initial zero-based starting row index. |
| `ColSpan` | `int` | `4` | Initial column span. |
| `RowSpan` | `int` | `2` | Initial row span. |
| `MinColSpan` | `int` | `2` | Minimum allowed column span during resize. |
| `MinRowSpan` | `int` | `1` | Minimum allowed row span during resize. |
| `RefreshInterval` | `TimeSpan?` | `null` | Optional background polling interval (`>= 250ms` to activate timer). |
| `StaleAfter` | `TimeSpan?` | `null` | Duration after which the widget displays a `"Stale"` badge if not refreshed. |
| `RefreshAsync` | `Func<DashboardWidgetContext, CancellationToken, Task>?` | `null` | Optional async data reload delegate invoked on polling or manual Refresh/Retry. |
| `Draggable` | `bool` | `true` | Allows dragging the widget header when `ReadOnly` is `false`. |
| `Resizable` | `bool` | `true` | Shows the bottom-right resize handle when `ReadOnly` is `false`. |
| `Closable` | `bool` | `false` | Shows a close button in the header that marks the widget `Hidden` in layout state. |
| `Category` | `string?` | `null` | Optional grouping label supplied by the host application. |

### `DashboardWidgetContext` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `WidgetId` | `string` | `—` | Identifier of the widget currently being rendered or refreshed. |
| `GlobalFilters` | `IReadOnlyDictionary<string, object?>` | `—` | Snapshot of all filters currently stored on the active `DashboardFilterBus`. |
| `LastRefreshedAt` | `DateTimeOffset?` | `—` | Timestamp of the most recent successful refresh, or `null` if never refreshed. |
| `IsStale` | `bool` | `—` | `true` when the widget has exceeded its `StaleAfter` threshold. |
| `RefreshCount` | `int` | `—` | Number of completed refreshes for this widget instance. |
| `AttemptNumber` | `int` | `—` | Total refresh/retry attempts started (including failed attempts). |

### `DashboardWidgetErrorEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `WidgetId` | `string` | `—` | Identifier of the widget that failed. |
| `Exception` | `Exception` | `—` | Caught exception instance. |
| `Phase` | `string` | `—` | Execution phase where the error occurred (`"render"` or `"refresh"`). |

### `DashboardLayoutSnapshot` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Version` | `int` | `1` | Schema version written by `DashboardLayoutSerializer` (`CurrentVersion = 1`). |
| `Columns` | `int` | `—` | Grid column count active when the snapshot was exported. |
| `Widgets` | `List<DashboardWidgetPlacementSnapshot>` | `—` | Ordered widget placement entries. |

### `DashboardWidgetPlacementSnapshot` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Widget identifier matching `DashboardWidget.Id`. |
| `Col` | `int` | `—` | Zero-based column index. |
| `Row` | `int` | `—` | Zero-based row index. |
| `ColSpan` | `int` | `—` | Column span width. |
| `RowSpan` | `int` | `—` | Row span height. |
| `Hidden` | `bool` | `false` | Whether the widget is hidden from the canvas. |

## Related

- [Metrics dashboard](/arc/metrics-dashboard): Pre-composed KPI, chart, and feed block for fixed executive overview layouts.
- [Pivot grid](/arc/pivot-grid): Multi-dimension pivot table with field zone configurator, subtotals/grand totals, Top N filter, and drill-down.
- [Gantt chart](/arc/gantt-chart): Virtualized WBS Gantt chart with zoom scales, dependencies, critical path, baselines, and working calendars.
- [Scheduler](/arc/scheduler): Six-view calendar scheduler with RRULE recurrence, conflict detection, and overlap clustering.
- [Kanban view](/arc/kanban-view): Swimlane Kanban board with soft/hard WIP limits and AOT-safe layout snapshots.

## Source

- `src/AwA.Arc.Planning/Dashboard/DashboardHost.cs`
- `src/AwA.Arc.Planning/Dashboard/DashboardModels.cs`
- NuGet package: `AwAUI.Arc.Planning`
