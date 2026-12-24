---
title: "Provider status"
summary: "Live inference endpoint latency and uptime status list."
---

<Demo name="Live upstream AI provider status" />

## When to use

`ProviderStatus` — Live inference endpoint latency and uptime status list.

- Use when you need live inference endpoint latency and uptime status list.
- **Agent observability and control**: visualize live reasoning traces, tool invocations, token budgets, handoffs, and execution plans.
- **AI-assisted authoring**: pair ghost text, code diffs, tone tuning, translation, and dictation seamlessly inside user workflows.
- **AI platform operations**: manage model comparisons, provider API keys, usage costs, latency health, and upgrade prompts.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special.Ai` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### 90-day uptime history & interactive refresh

Switch HistoryDays to 90 to inspect a full quarter of daily availability in a single retained DrawingSurface. Use Check now or trigger an error step to observe preserved results, error summary crossfade, and 10 s retry cap.

<Demo name="90-day uptime history & interactive refresh" />

### Narrow responsive card (< 560 px)

Below 560 px card width, rows automatically fold into a crisp two-line layout: mark, name with p50 latency underneath, right-aligned status and chevron on line 1; full-width uptime bar and percentage on line 2.

<Demo name="Narrow responsive card (< 560 px)" />

### Loading skeleton, error & empty states

Loading displays pulsing skeleton rows matching exact row geometry; errors preserve the last known provider rows under a Danger header with retry countdown; Simulation = null renders a clean empty summary.

<Demo name="Loading skeleton, error & empty states" />

## Anatomy and states

Use ProviderStatus to surface upstream model availability, p50 latency, 30/90-day uptime history, and active incident updates. Wire RefreshHandler to your backend health aggregator and leave Simulation as the built-in preview story during prototyping.

`ProviderStatus` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Loading** (`IsLoading`): indicates asynchronous progress and prevents duplicate triggers while active.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Responsive wide (single-line 7-column layout) and narrow (< 560 px, two-line layout) provider rows with mark/monogram, health icon + label, tabular median latency, 30/90-day segmented vector uptime bar with 240 ms OKLab recoloring, uptime %, and animated chevron.
- Expandable incident & region timeline drawer with bounce-free spring height animation, stage-colored rail dots, newest-first updates, and Status page link.
- Built-in 11-step ProviderStatusSimulation, custom RefreshHandler with cancellation and 10 s max retry cap, loading skeleton rows, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Shared floating inverted Arc day tooltip rendered on a pointer-events-none overlay surface with zero DOM rebuilds during pointer scrubbing or keyboard arrow navigation.
- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-atomic`, `aria-expanded`, `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` | Activates the focused control or confirms the current selection. |

## Responsive and performance notes

- **Responsive**: Responsive wide (single-line 7-column layout) and narrow (< 560 px, two-line layout) provider rows with mark/monogram, health icon + label, tabular median latency, 30/90-day segmented vector uptime bar with 240 ms OKLab recoloring, uptime %, and animated chevron.
- **Responsive**: Shared floating inverted Arc day tooltip rendered on a pointer-events-none overlay surface with zero DOM rebuilds during pointer scrubbing or keyboard arrow navigation.
- **Performance**: Shared floating inverted Arc day tooltip rendered on a pointer-events-none overlay surface with zero DOM rebuilds during pointer scrubbing or keyboard arrow navigation.

## API reference

Public properties and callbacks on `ProviderStatus`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | Whether the automatic refresh countdown advances automatically (default true). |
| `ErrorText` | `string?` | `null` | An explicit error message to show in the header (overrides transient refresh errors). |
| `ExpandedId` | `string?` | `null` | Provider id whose incident & region timeline drawer is currently expanded. |
| `Footnote` | `object?` | `null` | Quiet line under the list (string or Node). A playing simulation shows a sample data note. |
| `HistoryDays` | `int` | `30` | Number of daily ticks in the segmented uptime bar (supports 30 or 90 days). |
| `IsLoading` | `bool` | `false` | Shows pulsing skeleton rows with the exact same geometry, for initial load. |
| `Labels` | `ProviderStatusLabels` | `Default` | Complete localization table for statuses, column headers, countdowns, tooltips, and screen-reader announcements. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance. |
| `Notice` | `string?` | `null` | One-off screen-reader announcement; announced each time it changes. |
| `RefreshInterval` | `TimeSpan?` | `30s` | Automatic check cadence (8 s during Simulation). Set null to hide the countdown while keeping manual Check now. |
| `Simulation` | `ProviderStatusSimulation?` | `CreateDefault()` | Built-in 11-step, 6-provider status story; set explicitly to null for an empty No providers card. |
| `Title` | `string` | `"AI providers"` | Card heading rendered beside the pulsing overall health beacon. |
| `Providers` | `IReadOnlyList<ProviderStatusItem>?` | `null (simulated)` | Explicit list of upstream AI providers. Leave null with no RefreshHandler to play Simulation. |
| `OnExpandedChanged` | `Action<string>?` | `null` | Invoked when a provider incident drawer opens or closes. |
| `OnIncidentOpened` | `Action<ProviderStatusItem, ProviderStatusIncident>?` | `null` | Invoked when the Status page link of an expanded incident is clicked. |
| `OnReady` | `Action<ProviderStatus>?` | `null` | Optional callback fired once after mount with this mounted component instance. |
| `OnRefresh` | `Action?` | `null` | Invoked when the user triggers a refresh (clicking Refresh or via CheckNow). |
| `RefreshHandler` | `Func<CancellationToken, Task<IReadOnlyList<ProviderStatusItem>>>?` | `null` | Async status fetcher triggered by countdown or the refresh button; supersedes in-flight checks and caps retries at 10 s. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `IsChecking` | `bool` | `not extracted` | Read-only is checking state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ProviderStatusDay` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Date` | `DateOnly` | `—` | The day (UTC). When MinValue, falls back to sequential alignment using DateLabel. |
| `DateLabel` | `string?` | `—` | Optional preformatted date label (e.g. "Day 1" or "Oct 28"). |
| `Uptime` | `double?` | `—` | The day's uptime from 0 to 100, or null when there is no data for it. |
| `Health` | `ProviderStatusHealth?` | `—` | The day's health; null derives it from Uptime (below 99.9 degraded, below 99 outage). |
| `Note` | `string?` | `—` | A line for the day's tooltip, such as what happened. |
| `IncidentCount` | `int` | `—` | Number of recorded incidents on this day (shown in the hover tooltip when greater than 0). |
| `IncidentDuration` | `string?` | `—` | Optional human-readable incident duration for this day (e.g. "38 min", shown in the hover tooltip). |

### `ProviderStatusHealth` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Operational` | `0` | Working normally: a check in the success color. |
| `Degraded` | `1` | Working, but slower or with some errors: a triangle in the warning color. |
| `Outage` | `2` | Failing: a cross in the danger color. |

### `ProviderStatusIncident` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | A stable key for the incident. |
| `Title` | `string` | `—` | What is wrong, in a few words ("Elevated error rates"). |
| `Updates` | `IReadOnlyList<ProviderStatusUpdate>` | `—` | The updates in any order; the card shows them newest first. |
| `Url` | `Uri?` | `—` | The incident on the provider's status page; the Status page link opens it when nothing handles IncidentOpened. |
| `AffectedRegions` | `IReadOnlyList<string>?` | `—` | Optional list of affected inference regions (e.g. "us-east-1", "eu-west-1") shown in the expanded incident drawer. |

### `ProviderStatusItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | A stable key for the incident. |
| `Name` | `string` | `—` | The provider's name. |
| `Mark` | `SvgDocument?` | `—` | Optional 24 × 24 stroked SVG mark drawn at 16 px in the text or MarkColor color. Null shows the name's first letter in a tinted rounded square monogram. |
| `MarkColor` | `Color?` | `—` | Optional color for the mark or the monogram's tint; null uses Foreground (mark) or SurfaceMuted (monogram). |
| `Detail` | `string?` | `—` | A short line under the name, such as the models you call. |
| `Region` | `string?` | `—` | Optional primary inference region (e.g. "us-east-1", "eu-central-1") shown in expanded details. |
| `Health` | `ProviderStatusHealth` | `—` | The day's health; null derives it from Uptime (below 99.9 degraded, below 99 outage). |
| `LatencyMs` | `double?` | `—` | The median latency in milliseconds (shown as "412 ms" or "1.92 s"); null shows a dash. |
| `Days` | `IReadOnlyList<ProviderStatusDay>` | `—` | Daily history, oldest first. The bar shows the last 30 or 90 days and pads missing days as No data; the last day is Today. |
| `Incident` | `ProviderStatusIncident?` | `—` | An open or just resolved incident. Its row becomes a button that opens the updates. |

### `ProviderStatusLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Operational` | `string` | `—` | The health label of a working provider. |
| `Degraded` | `string` | `—` | The health label of a slow or partly failing provider. |
| `Outage` | `string` | `—` | The health label of a failing provider. |
| `NoData` | `string` | `—` | A day without data. |
| `Today` | `string` | `—` | The last day of the bar. |
| `Investigating` | `string` | `—` | The incident stage "Investigating". |
| `Identified` | `string` | `—` | The incident stage "Identified". |
| `Monitoring` | `string` | `—` | The incident stage "Monitoring". |
| `Resolved` | `string` | `—` | The incident stage "Resolved". |
| `ProviderColumn` | `string` | `—` | The column over the names (wide cards). |
| `StatusColumn` | `string` | `—` | The column over the health labels. |
| `LatencyColumn` | `string` | `—` | The column over the median latency. |
| `HistoryColumn` | `string` | `—` | The column over the uptime bars (default 30 days). |
| `HistoryColumnForDays` | `Func<int, string>?` | `—` | Formats the history column header for custom window lengths (e.g. 30 or 90 days). |
| `UptimeColumn` | `string` | `—` | The column over the uptime percentage. |
| `Summary` | `Func<int, int, int, string>` | `—` | The header's summary from the counts of operational, degraded and failing providers. |
| `NextCheck` | `Func<int, string>` | `—` | The countdown beside the ring, from the seconds left ("Next check in 6s"). |
| `NextCheckShort` | `Func<int, string>` | `—` | The countdown on narrow cards ("6s"). |
| `RetryIn` | `Func<int, string>` | `—` | The countdown after a failed check ("Retry in 6s"). |
| `Checking` | `string` | `—` | The label while a check runs. |

### `ProviderStatusSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Steps` | `IReadOnlyList<ProviderStatusSimulationStep>` | `—` | The story, one step per check; the first step is what the card shows before any check. |
| `Interval` | `TimeSpan` | `—` | How often the simulation checks again (8 seconds by default). |
| `CheckDelay` | `TimeSpan` | `—` | How long a simulated check takes (900ms by default). |
| `Check` | `int` | `—` | How many checks have run since the start. |
| `Current` | `IReadOnlyList<ProviderStatusItem>` | `—` | The providers of the last successful step (the first step's before any check). |

### `ProviderStatusSimulationStep` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Providers` | `IReadOnlyList<ProviderStatusItem>` | `—` | The providers the check returns. |
| `Fails` | `bool` | `—` | The check fails instead: the card shows its error state, keeps the last results and retries. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Ops/Ai/ProviderStatus.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
