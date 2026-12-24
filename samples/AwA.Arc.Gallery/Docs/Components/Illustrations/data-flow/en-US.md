---
title: "Data flow"
summary: "Sources feed hollow dots into a Transform core where they morph into solid accent squares and fan out to destinations."
---

<Demo name="Sources → Transform core → Destinations" />

## When to use

`DataFlow` explains how records move through an ingestion and transformation pipeline: from upstream producers on the left, through a central processing core with a rotating dashed ring and live processed counter, into downstream consumers on the right. It is a conceptual illustration rather than a live telemetry monitor, ideal for architecture overviews, onboarding flows, and empty states before real traffic arrives.

- **Onboarding for an analytics or ETL product**: a first-run screen showing where records originate (an app, a CDC database stream, webhook events) before the user connects their first source.
- **Data platform documentation**: an architecture walkthrough explaining how raw events are validated, deduplicated, and enriched in a central transform stage before routing to a warehouse, live metrics, and thinned alert channels.
- **Empty states in a pipeline console**: a "waiting for first events" state that communicates the topology is wired and ready without leaving the user staring at a blank table.
- **Explaining selective routing or alert thinning**: using per-destination `Share` values (such as `0.34` on Slack alerts) to show that full records land in the warehouse while only a filtered subset reaches incident channels.

## When not to use

- **Plotting real throughput or volume over time**: use [Line chart](/arc/line-chart) or [Bar chart](/arc/bar-chart) for real time-series measurements. The counters inside `DataFlow` are deterministic story readouts, not live metrics.
- **A user-driven multi-step workflow**: use [Stepper](/arc/stepper) when operators move forward and backward through fixed setup steps.
- **Reporting real job health or pipeline failures**: use [Alert](/arc/alert), [Badge](/arc/badge), or [Timeline](/arc/timeline) to reflect actual production status and incident history.
- **Multiple simultaneous animated diagrams on one screen**: each playing illustration redraws its canvas every frame; keep at most one or two active per view and set `MotionLevelOverride="ArcMotionLevel.Reduced"` on secondary diagrams.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and extra controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

Playback starts automatically when mounted (`DefaultPlaying = true`). Without any configuration, `DataFlow` renders the default three-source, three-destination pipeline (`App`, `Database`, `Events` → `Transform` → `Warehouse`, `Dashboard`, `Alerts`).

```xml
@using AwA.Arc

<DataFlow Title="Event ingestion pipeline"
          EventsPerSecond="18"
          Speed="1"
          Paused="false" />
```

```csharp
var flow = new DataFlow
{
    Sources =
    [
        new("Checkout", "Stripe", "Card charges and refunds", IllustrationBrandMark.Stripe),
        new("Postgres", "Supabase", "Row changes via CDC", IllustrationBrandMark.Supabase),
        new("Webhooks", "Partner API", "Signed HTTP deliveries", IllustrationBrandMark.Webhook),
    ],
    Core = new DataFlowCore("Enrich", "Validates, dedupes and enriches each record", "events", 48_210),
    Destinations =
    [
        new("Warehouse", "Every record", "Stored in full for analysis", 1.0, IllustrationBrandMark.Warehouse),
        new("Metrics", "Live KPIs", "Rolled up each minute", 1.0, IllustrationBrandMark.Dashboard),
        new("Incidents", "Slack", "Anomalies only", 0.34, IllustrationBrandMark.Slack),
    ],
};
```

### Anatomy

1. **Sources column** (`Sources`, left): one to four cards (`166 × 62` logical units) displaying an icon mark (`IllustrationBrandMark`), title (`Name`), optional subtitle (`Detail`), and an output port on the right edge. Defaults to `App`, `Database`, and `Events`.
2. **Incoming curved paths**: cubic Bézier curves carrying raw records as hollow dots with fading trails from each source into the central core.
3. **Transform core** (`Core`, center): an `86 × 86` rounded square featuring a rotating dashed ring (which speeds up whenever a record is transforming inside), a ripple pulse, a central square-morph mark, and the live processed counter (`ProcessedCount` / `RowsStored`) underneath.
4. **Outgoing curved paths**: cubic Bézier curves fanning out from the core to each destination. Processed records travel as solid accent squares (`AccentColor`).
5. **Destinations column** (`Destinations`, right): one to four consumer cards (`Warehouse`, `Dashboard`, `Alerts` by default). Each destination supports a `Share` fraction (`0`–`1`) that evenly thins outgoing packets (defaulting to `0.34` on `Alerts`).
6. **Hover detail tags**: hovering any source, the core, or any destination eases flow speed down via a critically damped spring, dims unrelated paths, highlights the hovered branch, and pops up its `HoverDetail` tag above the node.
7. **Caption and playback controls**: controlled via `IsCaptionVisible`, `IsPlaybackButtonVisible`, `ShowControls`, and `Label`.

### Customizing sources, core, and destinations

`Sources` and `Destinations` accept up to four entries each (lists exceeding four entries render the first four; empty or null lists fall back to `DefaultSources` and `DefaultDestinations`). `Core` configures the central processor's label, hover tooltip, count suffix (`CountLabel`), and starting value (`CountStart`).

<Demo name="Custom pipeline & reduced-motion poster" />

### Throughput, thinning, and playback

- `EventsPerSecond` (clamped to `1`–`60`, default `18`) scales the event emission pace around the 6.6-second seamless cycle.
- `FilterRatio` (`0`–`0.5`, default `0.14`) adjusts thinning on the default `Alerts` destination when custom `Destinations` are not supplied.
- `IsPlaying` / `Paused` and `Speed` (`0.25`–`4.0`) control playback declaratively; `Play()`, `Pause()`, `TogglePlay()`, `SetSpeed(double)`, and `Restart()` provide imperative control.
- `Step` (`0`–`2` across `StepCount = 3`: ingest, transform, fan-out) and `OnStepChanged` / `StepChanged` report stage transitions as the loop progresses.

### Reduced motion

When `ArcThemeManager.MotionLevel` is `Reduced` or `Off` (or `MotionLevelOverride` is set), `DataFlow` stops its clock immediately and renders a calm steady-state poster: every path stays lit with a hollow dot resting along each incoming curve and a solid accent square resting along each outgoing curve, while the caption displays `Labels.Summary`.

### Composition and shell properties

`DataFlow` inherits `Illustration` and supports `Class` (merged onto the outer surface), `Rest` (forwarded unmatched attributes), `Ref`, and `Labels` (`DataFlowLabels` for full localization).

### Design tokens

Tokens referenced by this component:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Cycle & morph**: over a `6.6s` loop at `1×` speed, records depart sources as hollow dots (`1.45s` incoming leg), morph inside the core (`0.55s` processing window that accelerates the dashed ring and emits a concentric ripple), and fan out as solid accent squares (`1.55s` outgoing leg).
- **Hover spring**: moving the pointer over any node smoothly decelerates `_rateScale` from `1.0` to `0.36` using a critically damped spring (`omega = 9.0`), returning to `1.0` on pointer leave.
- **Reduced / Off**: freezes into the static poster frame with zero active `UIClock` timers.

## Accessibility and keyboard

- Exposes `role="region"`, `tabindex="0"`, `aria-label` (via `Label`, defaulting to `"Data flow illustration from sources through Transform core to destinations"`), and `aria-description` synced to `CurrentCaption`.
- **Keyboard interaction**:

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus to or from the illustration container. |
| `Space` or `Enter` | Toggles playback (`Play` / `Pause`). |
| `R` | Restarts the pipeline loop and resets counters to `Core.CountStart`. |

## API reference

Public properties, callbacks, and methods on `DataFlow`:

| Property / Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Sources` | `IReadOnlyList<DataFlowSource>?` | `DefaultSources` | Left-column producers (1–4 items: `App`, `Database`, `Events` by default). |
| `Destinations` | `IReadOnlyList<DataFlowDestination>?` | `DefaultDestinations` | Right-column consumers (1–4 items: `Warehouse`, `Dashboard`, `Alerts` with `Share: 0.34` by default). |
| `Core` | `DataFlowCore` | `Transform / 12,480 processed` | Central processing core label, hover tag, count word, and starting count. |
| `EventsPerSecond` | `double` | `18` | Event rate multiplier hint clamped to `1`–`60` (`18` matches `1×` pace). |
| `FilterRatio` | `double` | `0.14` | Fraction thinned on the default `Alerts` destination when custom `Destinations` are not supplied (`0`–`0.5`). |
| `AccentColor` | `Color?` | `Theme Accent` | Color of processed accent squares, outgoing trails, and active highlights. |
| `Labels` | `DataFlowLabels` | `DataFlowLabels` | Localized labels, metric formatters, and step captions. |
| `Title` | `string?` | `null` | Optional title shown in the frame metadata. |
| `Badge` | `string?` | `null` | Optional badge text associated with the illustration. |
| `Caption` | `string?` | `null` | Optional static caption override replacing dynamic step captions. |
| `Label` | `string?` | `DefaultAccessibleLabel` | Accessible region name (`aria-label`) for screen readers. |
| `CanvasWidth` | `float` | `560` | Requested logical canvas width (stage scene scales from `880 × 340`). |
| `CanvasHeight` | `float` | `220` | Requested logical canvas height (auto-sized to `340` unless overridden). |
| `DefaultPlaying` | `bool` | `true` | Initial uncontrolled playback state. |
| `IsPlaying` | `bool?` | `null` | Controlled playback state. |
| `Paused` | `bool?` | `null` | Controlled pause alias (`true` pauses playback). |
| `Speed` | `double` | `1` | Playback speed multiplier (`0.25`–`4.0`). |
| `ShowControls` | `bool` | `true` | Shows playback controls when true. |
| `IsCaptionVisible` | `bool` | `true` | Shows or hides the caption text. |
| `IsPlaybackButtonVisible` | `bool` | `true` | Shows or hides the play/pause toggle button. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance override for `Full`, `Reduced`, or `Off` motion. |
| `IsPlayingChanged` | `Action<bool>?` | `null` | Invoked when playback pauses or resumes. |
| `OnStepChanged` | `Action<int, string>?` | `null` | Invoked when the active step (`0`–`2`) changes. |
| `StepChanged` | `event EventHandler<IllustrationStepChangedEventArgs>?` | `—` | Standard .NET event raised on step transitions. |
| `OnPaint` | `Action<DrawingContext, Rect, float, IllustrationPalette>?` | `null` | Base `Illustration` custom paint hook (unused when `DataFlow` renders its built-in stage). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Unmatched attributes forwarded to the rendered root element. |
| `ProcessedCount` | `long` | `read-only` | Live processed record count shown underneath the core. |
| `RowsStored` | `long` | `read-only` | Alias for `ProcessedCount` representing cumulative stored rows. |
| `EventsFiltered` | `long` | `read-only` | Cumulative records thinned out across partial destinations. |
| `DashboardUpdates` | `long` | `read-only` | Cumulative dashboard metric updates (`312 + updates`). |
| `Step` / `StepCount` | `int` | `0 / 3` | Current 0-based story step and total step count (`3`). |
| `CurrentCaption` | `string` | `read-only` | Active caption string (`Caption` override or current step caption). |
| `CurrentlyPlaying` / `IsAnimating` / `IsPoster` | `bool` | `read-only` | Effective playback, active timer, and poster-mode flags. |
| `HoveredNodeId` | `string?` | `read-only` | Active hovered node id (`source-0`, `core`, `dest-0`, etc.), or `null`. |
| `PacketCount` / `SceneNodeCount` / `BuildCount` / `PaintCount` | `int` | `read-only` | Live active packet count and diagnostic render/build counters. |
| `Play()` / `Pause()` / `TogglePlay()` / `Restart()` / `SetSpeed(double)` | `methods` | `—` | Imperative playback controls. |

## Supporting types

### `DataFlowSource` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Primary node title shown on the source card. |
| `Detail` | `string?` | `null` | Optional secondary line below `Name`. |
| `HoverDetail` | `string?` | `null` | Tooltip tag shown above the card on pointer hover. |
| `Mark` | `IllustrationBrandMark` | `None` | Icon/brand glyph rendered on the left of the card. |
| `Title` | `string` | `Name` | Alias for `Name`. |
| `Meta` | `string?` | `Detail` | Alias for `Detail`. |

### `DataFlowDestination` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Primary node title shown on the destination card. |
| `Meta` | `string?` | `null` | Optional secondary line below `Name`. |
| `HoverDetail` | `string?` | `null` | Tooltip tag shown above the card on pointer hover. |
| `Share` | `double` | `1.0` | Fraction of records (`0.0`–`1.0`) routed to this destination (`0.34` receives roughly every 3rd record). |
| `Mark` | `IllustrationBrandMark` | `None` | Icon/brand glyph rendered on the left of the card. |

### `DataFlowCore` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `"Transform"` | Label shown beneath the central core square. |
| `HoverDetail` | `string?` | `"Validates, dedupes and enriches each record"` | Tooltip tag shown above the core on pointer hover. |
| `CountLabel` | `string` | `"processed"` | Suffix word appended to the formatted counter below the core. |
| `CountStart` | `long` | `12480` | Starting value for `ProcessedCount` before live increments. |

### `DataFlowLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Stream` / `StreamDetail` | `string` | `"Event stream"` / `"buffered"` | Localized title and detail for the stream stage. |
| `Transform` / `TransformDetail` | `string` | `"Transform"` / `"Validates, dedupes and enriches each record"` | Default core label and hover description. |
| `Warehouse` / `WarehouseDetail` | `string` | `"Warehouse"` / `"Every record"` | Localized title and detail for the primary store destination. |
| `Realtime` / `RealtimeDetail` | `string` | `"Dashboard"` / `"Live metrics"` | Localized title and detail for the live metrics destination. |
| `ProcessedWord` | `string` | `"processed"` | Localized unit word for processed counts. |
| `EventsPerSecond` | `Func<int, string>` | `n => $"{n} events/s"` | Formatter for throughput readouts. |
| `Rows` / `Updates` | `Func<long, string>` | `"{0:N0} processed"` / `"{0:N0} updates"` | Formatters for cumulative row and update counters. |
| `Ingest` | `Func<int, string>` | `"Raw records leave {0} sources..."` | Formatter for step 0 caption given source count. |
| `TransformStep` | `string` | `"In the processing core..."` | Caption text for step 1. |
| `StoreStep` | `string` | `"Processed records fan out..."` | Caption text for step 2. |
| `Summary` | `string` | `"Raw records leave sources..."` | Static summary caption shown in poster/reduced-motion mode. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, packet motion, and transitions. |
| `Reduced` | `1` | Reduced motion: stops the clock and renders a static steady-state poster frame. |
| `Off` | `2` | Motion disabled: renders the static poster frame immediately without timers. |

### `IllustrationBrandMark` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Falls back to default positional glyph. |
| `AppWindow` | `1` | Application window icon. |
| `Supabase` | `2` | Supabase lightning mark. |
| `Stripe` | `3` | Stripe wordmark/badge glyph. |
| `Warehouse` | `4` | Data warehouse stack glyph. |
| `Dashboard` | `5` | Metrics dashboard glyph. |
| `Slack` | `6` | Slack hash/channel mark. |
| `Mastercard` | `7` | Mastercard overlapping circles mark. |
| `Bank` | `8` | Bank building glyph. |
| `Store` | `9` | Storefront glyph. |
| `NfcTap` | `10` | Contactless NFC tap waves glyph. |
| `Cloudflare` | `11` | Cloudflare cloud glyph. |
| `GitHub` | `12` | GitHub octocat mark. |
| `Notion` | `13` | Notion cube/page mark. |
| `Linear` | `14` | Linear diagonal mark. |
| `Database` | `15` | Cylinder database glyph. |
| `Webhook` | `16` | Webhook node glyph. |
| `Server` | `17` | Server rack glyph. |

## Related

- [Illustration](/arc/illustration): Reusable retained `DrawingSurface` host for custom animated Arc architectural diagrams.
- [Multi-region failover](/arc/multi-region-failover): 2.5D isometric global load balancer with 6-instance regions, health checks, and 6-step scrubber.
- [Payment flow](/arc/payment-flow): Two-rail card authorization and next-business-day settlement with live fee deduction.
- [Vector search](/arc/vector-search): Tilted 2.5D embedding plane with topic clusters, index graph hops, and Top-K retrieval.

## Source

- `src/AwA.Arc.Extras/Illustrations/DataFlow.cs`
- NuGet package: `AwAUI.Arc`
