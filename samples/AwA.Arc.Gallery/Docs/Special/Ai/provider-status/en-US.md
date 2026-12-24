---
title: "Provider status"
summary: "A live upstream AI provider health card showing status icon and label, median p50 latency, 30- or 90-day segmented uptime bars with day tooltips, expandable incident timelines, and a draining refresh countdown ring."
---

<Demo name="Live upstream AI provider status" />

## When to use

`ProviderStatus` surfaces the real-time health of the upstream AI inference providers your product routes to. Each row pairs the provider's mark or monogram with an icon-plus-label health status, tabular median (`p50`) latency, and a segmented 30- or 90-day uptime bar where scrubbing or keyboard arrows move a shared floating day tooltip. Rows with active or recently resolved incidents expand into a newest-first timeline drawer with affected regions and a Status page link, while the header summarizes overall health alongside a visible countdown ring.

- **Workspace settings and ops dashboards**: show live availability and latency across OpenAI, Anthropic, Google, and fallback inference gateways.
- **Explaining degraded AI features**: give users or support engineers in-place incident updates without leaving the app.
- **Routing and failover configuration**: help operators verify which providers are operational before adjusting model routing rules.

## When not to use

- **Full multi-service public status portals** with subscriber notifications and component hierarchies: build a dedicated status page; `ProviderStatus` is a focused card.
- **A single run's live status inside a chat header**: use [Agent status](/arc/agent-status) or [Status dot](/arc/status-dot).
- **Detailed continuous latency time-series charts**: use [Line chart](/arc/line-chart) when analyzing p50/p95/p99 curves over time.

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and AI ops controls once at application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

Supply your initial `Providers` list and a `RefreshHandler` that queries your own backend health aggregator (avoid polling upstream status pages directly from client devices). Returning a new list updates rows in place by `Id`; throwing from `RefreshHandler` preserves the last known rows, displays the error in the header, and caps automatic retries at `MaxRetryDelay` (`10 s`).

```xml
@using AwA.Arc.Special.Ai

<ProviderStatus Title="AI providers"
                HistoryDays="30"
                Providers="@_providers"
                RefreshHandler="@FetchProviderStatusAsync"
                Footnote="Median latency over the last 5 minutes."
                OnIncidentOpened="@((_, incident) => OpenStatusUrl(incident.Url))" />
```

```csharp
var statusCard = new ProviderStatus
{
    Title = "AI providers",
    HistoryDays = 30,
    RefreshInterval = TimeSpan.FromSeconds(30),
    Providers = await statusApi.GetProvidersAsync(),
    RefreshHandler = async ct =>
    {
        using var response = await http.GetAsync("/api/provider-status", ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<ProviderStatusItem>>(ct);
    },
    OnExpandedChanged = id => Log($"Expanded incident: {id}"),
    OnIncidentOpened = (item, incident) => OpenBrowser(incident.Url),
};
```

### 90-day uptime history & interactive refresh

Set `HistoryDays="90"` (clamped between `7` and `180`) to inspect a full quarter of daily availability inside a single retained `DrawingSurface`. Clicking the refresh button (or calling `CheckNow()`) cancels any stale in-flight request via its `CancellationToken`; when a check fails, last known rows remain visible while the countdown switches to `"Retry in Xs"` (capped at 10 s).

<Demo name="90-day uptime history & interactive refresh" />

### Narrow responsive card (< 560 px)

`ProviderStatus` reads its own width rather than the viewport. Below `NarrowWidth` (`560 px`), each row folds cleanly into two lines: mark, provider name with `p50` latency underneath, and right-aligned status and chevron on line 1; full-width segmented uptime bar and percentage on line 2. Long names and `Detail` lines truncate with an ellipsis down to `360 px`.

<Demo name="Narrow responsive card (< 560 px)" />

### Loading skeleton, error & empty states

Set `IsLoading="true"` during initial fetch to show pulsing skeleton rows matching exact row geometry. Set `ErrorText` for explicit header errors, or set `Providers="null"`, `RefreshHandler="null"`, and `Simulation="null"` to render the clean `"No providers"` empty state.

<Demo name="Loading skeleton, error & empty states" />

### Incident drawers and simulation

When a `ProviderStatusItem` carries an `Incident`, its entire row header becomes an expandable button revealing stage-colored timeline updates (newest first), optional `AffectedRegions`, and a Status page link. For offline prototyping, leave `Providers` and `RefreshHandler` unset to play the built-in 11-step `ProviderStatusSimulation` (which can include failing check steps via `Fails = true`). Customize all copy and formatters (`Summary`, `NextCheck`, `RetryIn`, `HistoryColumnForDays`) via `Labels`.

### Composition and design tokens

`ProviderStatus` honors `Class` and `Rest` and draws its retained layers against `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, and `--arc-surface`.

## Motion

`ProviderStatus` drives all countdown rings, crossfades, OKLab tick recoloring, incident drawer springs, and day tooltips through one `UIClock` loop with zero per-frame DOM rebuilds:

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Health, latency, uptime, and summary updates | Crossfade in reserved slots (100 ms out / 160 ms in + 2 px rise) | Crossfade without rise | Instant swap |
| Incident timeline drawer | 0.24 s bounce-free height spring + chevron rotation + content fade | Instant swap | Instant swap |
| Daily tick health transition | 240 ms OKLab color interpolation | 240 ms color transition | Instant swap |
| Refresh countdown ring | Linear drain with 1 s second-tick updates | Same | Same |
| Checking indicator & loading skeleton | Spinner + shimmering `"Checking"` / pulsing skeleton | Static label & static skeleton | Static label & static skeleton |

## Accessibility and keyboard

- **List and row naming**: the card exposes a labelled region, each provider row announces name and health, and incident rows act as full-width toggle buttons exposing `aria-expanded` and incident title.
- **Single-stop uptime bars**: each 30/90-day uptime bar is one tab stop named with its summary rather than flooding tab order with dozens of tick stops; arrow keys scrub day by day and update the shared `aria-live="polite"` region.
- **Non-color health cues**: every health state pairs an icon and text label (`Operational`, `Degraded`, `Outage`), and each day tooltip includes date, health, uptime percentage, and incident notes.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Moves through the manual Check now / Refresh button, each expandable incident row, and each uptime bar. |
| `Enter` / `Space` | Activates Refresh, or toggles the expanded incident timeline drawer on an incident row. |
| `ArrowLeft` / `ArrowRight` | On a focused uptime bar, moves the day tooltip one day backward or forward. |
| `Home` / `End` | On a focused uptime bar, jumps to the oldest day in the window or `Today`. |
| `Escape` | Hides the active floating day tooltip. |

## API reference

Public properties and callbacks on `ProviderStatus`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | Whether the automatic refresh countdown advances automatically (default `true`). |
| `ErrorText` | `string?` | `null` | Explicit error message shown in the header (overrides transient refresh errors). |
| `ExpandedId` | `string?` | `null` | Provider ID whose incident and region timeline drawer is currently expanded. |
| `Footnote` | `object?` | `null` | Quiet line under the list (`string` or `Node`). Active simulations show a sample data note when unset. |
| `HistoryDays` | `int` | `30` | Number of daily ticks in the segmented uptime bar (`30` or `90`, clamped `7..180`). |
| `IsLoading` | `bool` | `false` | Shows pulsing skeleton rows with exact row geometry during initial load. |
| `Labels` | `ProviderStatusLabels` | `Default` | Complete localization table for statuses, column headers, countdowns, tooltips, and announcements. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance `Full` / `Reduced` / `Off` motion compliance override. |
| `Notice` | `string?` | `null` | One-off screen-reader announcement triggered each time the value changes. |
| `RefreshInterval` | `TimeSpan?` | `30s` | Automatic check cadence (`8s` during `Simulation`); set `null` to hide countdown while keeping manual refresh. |
| `Simulation` | `ProviderStatusSimulation?` | `CreateDefault()` | Built-in 11-step, 6-provider status story; set explicitly to `null` for an empty `"No providers"` card. |
| `Title` | `string` | `"AI providers"` | Card heading rendered beside the overall health beacon. |
| `Providers` | `IReadOnlyList<ProviderStatusItem>?` | `null (simulated)` | Explicit list of upstream AI providers; leave `null` with no `RefreshHandler` to play `Simulation`. |
| `OnExpandedChanged` | `Action<string?>?` | `null` | Invoked when a provider incident drawer opens or closes. |
| `OnIncidentOpened` | `Action<ProviderStatusItem, ProviderStatusIncident>?` | `null` | Invoked when the Status page link of an expanded incident is clicked. |
| `OnReady` | `Action<ProviderStatus>?` | `null` | Optional callback fired once after mount with this mounted component instance. |
| `OnRefresh` | `Action?` | `null` | Invoked when the user triggers a refresh (clicking Refresh or calling `CheckNow()`). |
| `RefreshHandler` | `Func<CancellationToken, Task<IReadOnlyList<ProviderStatusItem>?>>?` | `null` | Async status fetcher triggered by countdown or manual refresh; supersedes in-flight checks and caps retries at `10 s`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `IsChecking` | `bool` | `false` | Read-only flag indicating whether a refresh check is currently in flight. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring drawers, 240 ms OKLab tick recoloring, shimmer, and crossfades. |
| `Reduced` | `1` | Reduced motion: crossfades without vertical rise, static shimmer/skeleton. |
| `Off` | `2` | Motion disabled: drawers, colors, and values snap immediately. |

### `ProviderStatusDay` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Date` | `DateOnly` | `—` | Calendar day (UTC); `DateOnly.MinValue` falls back to sequential alignment via `DateLabel`. |
| `DateLabel` | `string?` | `—` | Optional preformatted date label (such as `"Day 1"` or `"Oct 28"`). |
| `Uptime` | `double?` | `—` | Day availability percentage (`0` to `100`), or `null` when no data was recorded. |
| `Health` | `ProviderStatusHealth?` | `—` | Day health; `null` derives it from `Uptime` (`< 99.9` degraded, `< 99` outage). |
| `Note` | `string?` | `—` | Optional summary shown inside the day hover/focus tooltip. |
| `IncidentCount` | `int` | `—` | Number of recorded incidents on this day (shown in tooltip when `> 0`). |
| `IncidentDuration` | `string?` | `—` | Optional human-readable incident duration for this day (such as `"38 min"`). |

### `ProviderStatusHealth` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Operational` | `0` | Operating normally: success check icon and label. |
| `Degraded` | `1` | Elevated latency or partial errors: warning triangle icon and label. |
| `Outage` | `2` | Service disruption: danger cross icon and label. |

### `ProviderStatusIncident` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable key identifying the incident. |
| `Title` | `string` | `—` | Short incident headline (such as `"Elevated error rates"`). |
| `Updates` | `IReadOnlyList<ProviderStatusUpdate>` | `—` | Incident timeline updates (displayed newest first). |
| `Url` | `Uri?` | `—` | External status page URL opened when `OnIncidentOpened` does not override handling. |
| `AffectedRegions` | `IReadOnlyList<string>?` | `—` | Optional list of affected inference regions (such as `"us-east-1"`) shown in the drawer. |

### `ProviderStatusItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable key used to match and reuse provider rows across refreshes. |
| `Name` | `string` | `—` | Provider display name. |
| `Mark` | `SvgDocument?` | `—` | Optional 24 × 24 stroked SVG mark; `null` renders a first-letter monogram in a tinted square. |
| `MarkColor` | `Color?` | `—` | Optional mark or monogram tint color. |
| `Detail` | `string?` | `—` | Short subtitle beneath the name (such as active models). |
| `Region` | `string?` | `—` | Optional primary inference region displayed in expanded details. |
| `Health` | `ProviderStatusHealth` | `—` | Current overall provider health state. |
| `LatencyMs` | `double?` | `—` | Median latency in milliseconds (`412 ms` or `1.92 s`); `null` displays a dash. |
| `Days` | `IReadOnlyList<ProviderStatusDay>` | `—` | Daily history oldest first; shows the trailing `HistoryDays` window ending on Today. |
| `Incident` | `ProviderStatusIncident?` | `—` | Active or recently resolved incident making the row expandable. |

### `ProviderStatusLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Operational` | `string` | `—` | Label for `ProviderStatusHealth.Operational`. |
| `Degraded` | `string` | `—` | Label for `ProviderStatusHealth.Degraded`. |
| `Outage` | `string` | `—` | Label for `ProviderStatusHealth.Outage`. |
| `NoData` | `string` | `—` | Tooltip label for days with `null` uptime. |
| `Today` | `string` | `—` | Label for the final day in the uptime window. |
| `Investigating` | `string` | `—` | Incident update stage label for Investigating. |
| `Identified` | `string` | `—` | Incident update stage label for Identified. |
| `Monitoring` | `string` | `—` | Incident update stage label for Monitoring. |
| `Resolved` | `string` | `—` | Incident update stage label for Resolved. |
| `ProviderColumn` | `string` | `—` | Wide-layout header for the provider name column. |
| `StatusColumn` | `string` | `—` | Wide-layout header for the health status column. |
| `LatencyColumn` | `string` | `—` | Wide-layout header for the median latency column. |
| `HistoryColumn` | `string` | `—` | Wide-layout header for the default 30-day uptime bar. |
| `HistoryColumnForDays` | `Func<int, string>?` | `—` | Formatter for custom `HistoryDays` column headers (such as `"90-day uptime"`). |
| `UptimeColumn` | `string` | `—` | Wide-layout header for the average uptime percentage column. |
| `Summary` | `Func<int, int, int, string>` | `—` | Header summary formatter receiving operational, degraded, and outage counts. |
| `NextCheck` | `Func<int, string>` | `—` | Wide countdown formatter (`"Next check in 6s"`). |
| `NextCheckShort` | `Func<int, string>` | `—` | Compact narrow countdown formatter (`"6s"`). |
| `RetryIn` | `Func<int, string>` | `—` | Countdown formatter after a failed refresh (`"Retry in 6s"`). |
| `Checking` | `string` | `—` | Label displayed while a refresh check is in flight. |

### `ProviderStatusSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Steps` | `IReadOnlyList<ProviderStatusSimulationStep>` | `—` | Ordered steps played across simulated checks (`Steps[0]` renders immediately). |
| `Interval` | `TimeSpan` | `—` | Cadence between simulated checks (default `8 s`). |
| `CheckDelay` | `TimeSpan` | `—` | Simulated network latency per check (default `900 ms`). |
| `Check` | `int` | `—` | Count of simulated checks completed since start. |
| `Current` | `IReadOnlyList<ProviderStatusItem>` | `—` | Providers from the latest successful simulation step. |

### `ProviderStatusSimulationStep` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Providers` | `IReadOnlyList<ProviderStatusItem>` | `—` | Provider items returned when this step succeeds. |
| `Fails` | `bool` | `—` | When true, simulates a failed check while keeping prior results visible. |

## Related

- [Agent status](/arc/agent-status): Compact live status pill for an individual agent run.
- [Uptime status](/arc/uptime-status): General-purpose service uptime status strip.
- [Provider keys](/arc/provider-keys): BYOK API key management vault for upstream AI providers.
- [Tool call](/arc/tool-call): Expandable tool invocation arguments and output card.
- [Tooltip](/arc/tooltip): Floating contextual explanation overlay.

## Source

- `src/AwA.Arc.Special.Ai.Ops/Ai/ProviderStatus.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
