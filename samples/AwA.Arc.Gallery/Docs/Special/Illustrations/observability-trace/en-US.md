---
title: "Observability trace"
summary: "Distributed trace waterfall that builds span by span under a sweeping playhead, highlighting the slow span and error badge while linked services light up in a mini service map."
---

<Demo name="Checkout request" />

## When to use

`ObservabilityTrace` animates how a single distributed request fans out across microservices. A playhead sweeps across the timeline (`4.6s` at `Speed = 1`) as each `TraceSpan` slides in at its start time, grows while running, and settles to neutral on completion while the total duration counts up in the header. Beside the waterfall, a layered service map lights up each `TraceService` node as request packets travel along cubic-Bézier call edges. Once the trace completes, the slowest span (either marked `Slow = true` or automatically picked by highest self-time) and its ancestor service path highlight in `--arc-accent`, while failed spans (`Error` or `Failed`) turn `--arc-danger` with an error badge and service-node indicator dot.

- **Observability and APM product pages**: Show prospective customers how distributed tracing connects waterfall latency bottlenecks to upstream and downstream services.
- **Incident postmortems and architecture docs**: Illustrate a checkout, auth, or search request trace—highlighting slow database queries or `503` downstream failures—without shipping static screenshots.
- **Microservice onboarding**: Help new engineers trace how a root gateway request fans out across services, child spans, and async calls.

## When not to use

- **Inspecting live production traces**: `ObservabilityTrace` loops an illustrative story on `UIClock`; use [Table](/arc/table), [Data grid](/arc/data-grid), or [Timeline](/arc/timeline) to browse searchable production span logs.
- **Multi-stage batch ETL pipelines**: When the focus is throughput or record transformation rather than request-level parent/child latency spans, use [Data flow](/arc/data-flow).
- **Regional availability and outage history**: Use [Uptime status](/arc/uptime-status) or [Multi-region failover](/arc/multi-region-failover) for service health dashboards.

## Usage

Install `AwAUI.Arc.Special` and register the theme and Special visuals controls once at startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

With no `Spans` provided, `ObservabilityTrace` plays the built-in 7-span checkout trace (`GET /checkout`, `842 ms` across `Gateway`, `Auth`, `Checkout`, `Inventory`, `Postgres`, `Payments`, and `Email`), highlighting `payments.charge` (`520 ms`) as the slow span and `email.send` (`503`) as failed.

```xml
@using AwA.Arc.Special

<ObservabilityTrace Title="POST /checkout"
                    Speed="1.2"
                    Caption="Follow the playhead through checkout." />
```

Pass custom `Spans` (`TraceSpan` with `StartMs`, `DurationMs`, and `ParentId`), `Services` (`TraceService` with optional SVG path/markup, image source, or `IconContent`), and display options in C#:

```csharp
using AwA.Arc.Special;

var trace = new ObservabilityTrace
{
    Title = "GET /search",
    Paused = false,
    Spans =
    [
        new("root", "GET /search", "api", 0, 180),
        new("auth", "session.check", "auth", 8, 22, ParentId: "root"),
        new("query", "index.lookup", "search", 32, 140, ParentId: "root", Slow: true),
        new("cache", "redis.get", "cache", 40, 18, ParentId: "query", Error: "TIMEOUT"),
    ],
    Services =
    [
        new("api", "API Gateway"),
        new("auth", "Auth"),
        new("search", "Search"),
        new("cache", "Redis"),
    ],
};
```

## Examples

### Compact waterfall

Set `HideMap = true` to give the waterfall the full card width and `Paused = true` to freeze on the completed, settled trace.

<Demo name="Compact waterfall" />

### Anatomy and service marks

1. **Header**: Shows `Title` (defaults to the root span's `Name`), span/service counts (`MetaText`), and a live tabular millisecond counter on the right.
2. **Waterfall stage**: Draws a 4-tick axis (`0 ms`, midpoint, total), tree-indented span rows with service dots, growing duration bars, trailing millisecond badges, a `"Slow <duration>"` pill on the bottleneck span, and a danger badge on failed spans.
3. **Service map**: Arranges `Services` into up to 5 depth columns (`HideMap = false`). A `TraceService` can render its initial letter, an SVG path/inline `<svg>`, an image URL, or any AwAUI `Node` via `IconContent`.
4. **Hover inspection (mouse only)**: Resting a mouse pointer on a span row or service node cross-highlights both, slows playback to `0.5×` via a spring, and displays a floating detail pill (`Service · Duration` or custom `TraceService.Detail`).

### Composition and design tokens

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Style` applies inline style declarations, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`.

Tokens referenced by this component: `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`.

## Responsive behavior

- **Wide (`≥ 640px`, `BreakpointWide`)**: The service map sits in a right-hand column (`32%` width, clamped `210px–300px`) beside the waterfall, with `30px` row height and an inline label column (`LabelColW`).
- **Narrow (`< 640px`)**: The service map moves beneath the waterfall, rows expand to `44px` with span names stacked above full-width bar tracks, and padding tightens from `20px` to `14px` below `480px`.

## Motion

- **Loop cadence (`9.5s` at `Speed = 1`)**: `4.6s` eased playhead sweep (`0.5s` packet flight along each service edge), `3.5s` settled hold highlighting slow and failed spans, and `1.4s` staggered top-to-bottom row exit before looping.
- **Smart loop scheduling**: Driven by `UIClock` onto a single `DrawingSurface` with zero per-frame DOM rebuilds; automatically pauses when `Paused = true`, `Speed = 0`, off screen, or when the host window is minimized/backgrounded.
- **Reduced motion**: Honors `ArcThemeManager.MotionLevel` and `MotionLevelOverride`. Under `Reduced` or `Off`, the trace opens immediately on the settled state with all spans, slow highlight, and error badges visible.

## Accessibility and keyboard

- The root element uses `role="figure"` and the diagram surface uses `role="img"` with a comprehensive auto-generated `aria-label` (overridable via `Label`) naming the request, total duration, services, slow span, and any failed spans.
- Because `ObservabilityTrace` is a non-interactive explanatory diagram without focusable buttons, ensure surrounding page headings or `Caption` provide context for keyboard users.
- Failed spans combine danger color with an explicit text badge (`Error` or `Labels.Error`) and a service-node dot; slow spans pair accent highlight with a `"Slow <duration>"` chip.

## API reference

Public properties and callbacks on `ObservabilityTrace`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Accent` | `Color?` | `null` | Color of the playhead, running spans, packets, and the slow span (defaults to `--arc-accent`). |
| `Caption` | `string?` | `null` | Optional visible text caption rendered beneath the diagram panel. |
| `HideMap` | `bool` | `false` | Hides the service map and expands the waterfall to full width. |
| `Label` | `string?` | `null` | Custom accessible `aria-label` for the diagram; auto-generated from spans when `null`. |
| `Labels` | `ObservabilityTraceLabels` | `ObservabilityTraceLabels` | Localization strings for slow badges, error fallbacks, and header counts. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (`Full`, `Reduced`, or `Off`). |
| `Paused` | `bool` | `false` | Holds playback still, easing smoothly to rest via spring physics. |
| `Speed` | `double` | `1` | Playback speed multiplier (`0..8`; `0` holds on the finished trace). |
| `Title` | `string?` | `null` | Request name shown in the card header (defaults to the root span's `Name`). |
| `Services` | `IReadOnlyList<TraceService>?` | `null` | Service descriptors for the service map; defaults to the 7 checkout services when `Spans` is `null`. |
| `Spans` | `IReadOnlyList<TraceSpan>?` | `null` | Trace spans with `StartMs` and `DurationMs`; defaults to a 7-span checkout trace. |
| `CaptionContent` | `Node?` | `null` | Optional rich AwAUI `Node` caption rendered instead of `Caption`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root figure. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Additional inline style declarations applied to the root figure. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full sweeping playhead, packet flight, and staggered loop animations. |
| `Reduced` | `1` | Reduced motion: displays the completed, settled trace without looping animation. |
| `Off` | `2` | Motion disabled: displays the completed trace statically. |

### `ObservabilityTraceLabels` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Slow` | `string` | `"Slow"` | Prefix text shown in the bottleneck chip before the duration. |
| `Error` | `string` | `"Error"` | Fallback badge text when `TraceSpan.Failed` is `true` without an `Error` string. |
| `Spans` | `string` | `"spans"` | Plural unit word following the span count in the header. |
| `Services` | `string` | `"services"` | Plural unit word following the service count in the header. |

### `TraceService` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Service identifier matched by `TraceSpan.Service`. |
| `Label` | `string` | `—` | Short display name rendered beneath the service node. |
| `Icon` | `string?` | `null` | SVG path data, inline `<svg>` markup, or image URL/resource for the node mark. |
| `Color` | `Color?` | `null` | Custom tint color for the service icon and waterfall dot. |
| `Detail` | `string?` | `null` | Custom hover pill text overriding the default span/duration summary. |
| `IconContent` | `Node?` | `null` | Arbitrary AwAUI `Node` rendered at `16×16` over the service node instead of `Icon`. |

### `TraceSpan` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique span identifier referenced by child spans' `ParentId`. |
| `Name` | `string` | `—` | Operation name displayed in the waterfall row (e.g., `"payments.charge"`). |
| `Service` | `string` | `—` | Identifier of the executing service (`TraceService.Id`). |
| `StartMs` | `double` | `—` | Start offset in milliseconds from the trace origin. |
| `DurationMs` | `double` | `—` | Execution duration in milliseconds. |
| `ParentId` | `string?` | `null` | Calling span's `Id`, or `null` for root spans. |
| `Error` | `string?` | `null` | Short error badge text (e.g., `"503"`); non-null marks the span as failed. |
| `Slow` | `bool` | `false` | Explicitly highlights this span as the bottleneck; otherwise highest self-time is chosen. |
| `Failed` | `bool` | `false` | Marks the span as failed using `Labels.Error` when `Error` is omitted. |
| `IsFailed` | `bool` | `—` | Computed property returning `true` when `Failed` is `true` or `Error` is non-null. |

## Related

- [Data flow](/arc/data-flow): Animated multi-stage data processing pipeline diagram.
- [Timeline](/arc/timeline): Chronological activity stream of real completed events.
- [Multi-region failover](/arc/multi-region-failover): Traffic shifting and regional recovery illustration.
- [Uptime status](/arc/uptime-status): Service health history bars and status indicators.
- [Agent loop](/arc/agent-loop): Iterative observe-act-verify agent execution loop.
- [DNS resolution](/arc/dns-resolution): Step-by-step recursive DNS packet flow diagram.

## Source

- `src/AwA.Arc.Special.Visuals/Illustrations/ObservabilityTrace.cs`
- NuGet package: `AwAUI.Arc.Special`
