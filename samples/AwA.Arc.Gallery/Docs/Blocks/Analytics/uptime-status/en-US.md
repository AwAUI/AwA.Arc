---
title: "Uptime status"
summary: "Multi-service status and SLA page: retained 90-day daily availability strips with hover highlight and click-to-inspect days, a p50/p95 response latency LineChart against target SLA, and an incident Timeline with week-by-week paging."
---

<Demo name="Uptime status" />

## When to use

`UptimeStatus` brings a live service health overview, 90-day availability strips, response latency percentiles, and an incident timeline together on one block. Clicking a service card or any of its 90 daily bars selects both the service and the inspected day, plotting that service's `p50` and `p95` latency against its `TargetSlaMs` threshold alongside a week-paged `Timeline` of incidents.

- **Customer-facing and internal status pages**: Summarize overall fleet state in the header badge (`All systems operational` vs `Degraded performance`) derived from the latest day status of every service in `Services`.
- **90-day availability audits**: Render 90 daily status bars per service on retained `DrawingSurface` strips (`560f × 32f`) so scrolling and hover stay smooth without creating hundreds of DOM buttons.
- **Latency SLA & incident correlation**: Select `Core GraphQL & REST API`, `Telemetry Ingest Pipeline`, or `SSO & Identity Gateway` to compare `p95 (ms)` and `p50 (ms)` curves against `TargetSlaMs` while paging through `This week`, `Last week`, and `2 weeks ago` in the incident `Timeline`.

## When not to use

- **Sub-second live telemetry streaming**: Use [Realtime stream](/arc/realtime-stream) when plotting high-frequency rolling buffers of latency or queue depth.
- **Deviation-from-baseline across dozens of microservices**: Use [Horizon chart](/arc/horizon-chart) when comparing relative daily swings across many rows simultaneously.
- **Release checklists and deployment readiness gates**: Use [Release readiness](/arc/release-readiness) for pre-ship verification workflows.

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

<UptimeStatus Title="Production API & edge status"
              Subtitle="90-day availability strips, latency percentiles vs SLA target, and weekly incident history."
              Services="@_services" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var status = new UptimeStatus
{
    Title = "Production API & edge status",
    Subtitle = "90-day availability strips, latency percentiles vs SLA target, and weekly incident history.",
    Services =
    [
        new UptimeServiceModel(
            Id: "edge",
            Name: "Edge Routing API",
            Region: "Global Anycast",
            UptimePct: 99.97,
            TargetSlaMs: 140,
            DayStatus90: new int[90],
            P50LatencyMs: [32, 30, 31, 34, 38, 41, 44, 42, 39, 36, 34, 33],
            P95LatencyMs: [78, 74, 76, 84, 96, 108, 114, 105, 94, 88, 82, 79]),
    ],
};
```

## Anatomy and states

### Service strips, latency chart, and incident timeline

1. **Header bar**: Displays `Title`, `Subtitle`, and an overall status `Badge` (`Success` `"All systems operational"` when every service's latest day code is `0`, otherwise `Warning` `"Degraded performance"`).
2. **90-day service cards**: Each `UptimeServiceModel` renders a clickable header button (service dot, `Name`, `Region`, and `{UptimePct:0.00}% uptime`), a retained `DrawingSurface` bar strip (`560f × 32f`, `data-slot="arc-uptime-strip"`, `aria-label="{Name} 90-day uptime history"`), and a footer showing `"90 days ago"`, selected day status (`"Selected: {89 - day}d ago · {StatusLabel}"`), and `"Today"`.
   - Day status codes map to semantic colors: `0` = Operational (`--arc-success`), `1` = Partial degradation (`--arc-warning`), `2` = Major outage (`--arc-danger`).
   - Hovering over a strip invalidates only that strip's `DrawingSurface` (`InvalidatePaint()`) to highlight the hovered bar without rebuilding the full component tree; clicking any bar selects both the service and the clicked day (`0–89`).
3. **Bottom analytics grid (`2xl:grid-cols-[minmax(0,1.35fr)_minmax(0,1fr)]`)**:
   - **Response latency card**: Shows average `p50`, average `p95`, `SLA target < {TargetSlaMs} ms`, a region `Badge`, and an AwA.Arc `LineChart` (`480f × 200f`) across 12 two-hour buckets (`00:00`–`22:00`).
   - **Incident timeline card**: Renders AwA.Arc's `Timeline` component with `←` / `→` pill buttons paging across `This week`, `Last week`, and `2 weeks ago`.

### Empty services fallback

If `Services` is empty, `UptimeStatus` safely renders only the header bar inside `BlockParts.Shell`.

### Composition and shell properties

`UptimeStatus` supports standard AwA.Arc composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-subtle`, `--arc-danger`, `--arc-focus-ring`, `--arc-foreground`, `--arc-series-1`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`, `--arc-warning`

## Motion

- Service surface cards use `.arc-analytics-surface` transitions, while hover highlights on the 90-day strips repaint directly inside `DrawingSurface` via `InvalidatePaint()` for 120fps scrolling performance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays card and `Timeline` transitions; **Reduced** limits CSS transitions to `120ms` fades; **Off** snaps immediately.

## Accessibility and keyboard

- Each 90-day `DrawingSurface` strip carries `aria-label="{Name} 90-day uptime history"` and `data-slot="arc-uptime-strip"`.
- Every service row includes a keyboard-clickable service button to switch the latency chart, and the incident timeline header provides focusable `←` / `→` week-paging buttons.
- Status badges, selected day text (`Operational (100%)`, `Partial degradation`, `Major outage`), and `Timeline` entries express health state in clear text alongside semantic colors.
- A polite `BlockAnnouncer` live region (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces service selections and clicked uptime days.

## API reference

Public properties on `UptimeStatus`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"System uptime & SLA status"` | Primary title displayed in the header bar. |
| `Subtitle` | `string` | `"90-day daily availability across core services, response latency percentiles, and incident history."` | Secondary descriptive text displayed beneath the title. |
| `Services` | `IReadOnlyList<UptimeServiceModel>` | `3 items` | Service models rendered as 90-day uptime strips and latency percentile charts. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `UptimeServiceModel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier used to track the active service selection. |
| `Name` | `string` | `—` | Human-readable service name displayed in the card header and latency panel. |
| `Region` | `string` | `—` | Deployment region or cluster label (for example, `"Global Edge"` or `"Multi-region"`). |
| `UptimePct` | `double` | `—` | 90-day availability percentage formatted to two decimal places (for example, `99.98`). |
| `TargetSlaMs` | `double` | `—` | Target p95 latency SLA threshold in milliseconds plotted as a reference line. |
| `DayStatus90` | `IReadOnlyList<int>` | `—` | 90 daily status codes (`0` = Operational, `1` = Partial degradation, `2` = Major outage). |
| `P50LatencyMs` | `IReadOnlyList<double>` | `—` | Median (`p50`) response latency samples in milliseconds across the 12 chart intervals. |
| `P95LatencyMs` | `IReadOnlyList<double>` | `—` | 95th-percentile (`p95`) response latency samples in milliseconds across the 12 chart intervals. |

## Related

- [Timeline](/arc/timeline): Vertical event stream primitive powering the weekly incident history panel.
- [Horizon chart](/arc/horizon-chart): Compact multi-service daily deviation bands with a synchronized crosshair.
- [Realtime stream](/arc/realtime-stream): Live streaming telemetry chart for sub-second latency and queue depth monitoring.
- [Metric explorer](/arc/metric-explorer): Selectable KPI strip with range presets and prior-period overlays.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/UptimeStatus.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
