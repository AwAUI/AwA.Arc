---
title: "Ticket router"
summary: "AI support ticket triage and confidence routing card."
---

<Demo name="AI support ticket triage & routing" />

## When to use

`TicketRouter` — AI support ticket triage and confidence routing card.

- Use when you need AI support ticket triage and confidence routing card.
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

### Enterprise support queue (manual stepping & review)

Paused enterprise inbox with Billing, Engineering, Enterprise, and Needs review lanes. Click any ticket in Needs review to confirm its suggested lane and assign it round-robin, or click Route next to step manually.

<Demo name="Enterprise support queue (manual stepping & review)" />

### Narrow 2×2 layout & Reduced motion

Below 600 px of content width, the 4 lanes fold into a 2×2 grid (max 2 visible rows per lane), the connector tree hides, and the Route target chip stacks onto a second row. Under Reduced motion, connector pulses and upward rises are dropped while clean opacity fades remain.

<Demo name="Narrow 2×2 layout & Reduced motion" />

## Anatomy and states

`TicketRouter` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- 1:1 fidelity rebuild of official `AwA.Arc.TicketRouter` engineered for extreme performance (0 per-frame DOM rebuilds, 0 idle timers when paused/settled/unmounted, NativeAOT-safe): Header with tinted 28×28 sparkle mark tile, title, classifier model name, animated live status dot + text, Pause/Resume toggle, and Route next step control.
- Stage with fixed 88 px incoming ticket card (24×24 channel tile, customer, company, channel label, timestamp, subject, preview) or centered Empty/CaughtUp notice with smooth 100 ms/160 ms + 4 px rise crossfade.
- Retained 24 px connector tree with 240 ms cubic-standard Accent pulse tracing stem → bus → target lane (Full motion only, hidden in Narrow/Compact).
- Team & review lanes with rolling tabular counts, bounce-free entering rows, 240 ms hold + 900 ms fade landing highlight, assignee initials avatars, clickable review confirmation, and manual lane override.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-atomic`, `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: 1:1 fidelity rebuild of official `AwA.Arc.TicketRouter` engineered for extreme performance (0 per-frame DOM rebuilds, 0 idle timers when paused/settled/unmounted, NativeAOT-safe): Header with tinted 28×28 sparkle mark tile, title, classifier model name, animated live status dot + text, Pause/Resume toggle, and Route next step control.

## API reference

Public properties and callbacks on `TicketRouter`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | Whether the router starts running automatically on mount (default ). |
| `IsPaused` | `bool` | `false` | Whether the routing flow is currently paused. |
| `Labels` | `TicketRouterLabels` | `TicketRouterLabels` | Label and localization strings consumed by the component. |
| `LayoutModeOverride` | `TicketRouterLayoutMode?` | `null` | Overrides responsive layout breakpoint (Wide, Narrow, Compact). |
| `Loop` | `bool?` | `null` | Null loops Simulation and stops on CaughtUp for custom Tickets. |
| `MaxVisible` | `int` | `3` | Rows shown per lane (narrow/compact caps at 2). |
| `Model` | `string?` | `null` | Classifier model name; null uses the simulation's model while it plays. |
| `ModelMark` | `SvgDocument?` | `null` | Optional 24×24 stroked SVG mark before the title; defaults to Sparkles. |
| `ModelName` | `string` | `"Claude Haiku 4.5"` | Classifier model name in the header and classifying strip (alias for Model). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Overrides motion level (Full, Reduced, Off). |
| `ReviewThreshold` | `double` | `0.70` | Confidence below this routes tickets to the review lane with a suggested destination. |
| `Simulation` | `TicketRouterSimulation?` | `CreateDefault()` | Built-in inbox played when Tickets is null; set explicitly to null for empty state. |
| `Speed` | `double` | `1.0` | Playback speed multiplier (~2 s per ticket at 1.0). |
| `Title` | `string` | `"Ticket routing"` | Card title in the header. |
| `InitialRouted` | `IReadOnlyList<RoutedTicket>?` | `null` | Tickets already in lanes on first render, newest first. |
| `Lanes` | `IReadOnlyList<TicketLane>?` | `null` | Team lanes left to right (and optional review lane); null uses Simulation or 4 defaults. |
| `Tickets` | `IReadOnlyList<TicketMessage>?` | `null` | Incoming support messages processed in order; null plays Simulation. |
| `Classifier` | `Func<TicketMessage, CancellationToken, Task<TicketClassification>>?` | `null` | Async classifier delegate; throwing enters Failed state with Retry & Send to review. |
| `OnClassificationFailed` | `Action<TicketMessage, Exception>?` | `null` | Fired when Classifier throws. |
| `OnPausedChanged` | `Action<bool>?` | `null` | Invoked when IsPaused changes. |
| `OnReady` | `Action<TicketRouter>?` | `null` | Invoked once on initial mount with the live TicketRouter instance. |
| `OnReviewApproved` | `Action<RoutedTicket>?` | `null` | Invoked when a review ticket is approved/confirmed (backward-compatible callback). |
| `OnReviewConfirmed` | `Action<RoutedTicket, string>?` | `null` | Invoked when a review ticket is confirmed with the destination lane id. |
| `OnTicketRouted` | `Action<RoutedTicket>?` | `null` | Fired whenever a ticket lands in a lane. |
| `Route` | `Func<TicketMessage, TicketClassification, string>?` | `DefaultRoute` | Maps a classified ticket to a team lane id. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `RoutedTickets` | `IReadOnlyList<RoutedTicket>` | `not extracted` | Read-only routed tickets state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `RoutedTicket` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Ticket` | `TicketMessage` | `—` | Structured data supplied by the consuming application. |
| `LaneId` | `string` | `—` | Text data supplied by the consuming application. |
| `NeedsReview` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Message` | `TicketMessage` | `—` | Structured data supplied by the consuming application. |
| `Classification` | `TicketClassification?` | `—` | What the classifier read, or when classification failed and was sent to review. |
| `Assignee` | `string?` | `—` | Assignee selected round-robin in the destination lane, or in the review lane. |
| `SuggestedLaneId` | `string?` | `—` | In the review lane: the lane the classifier picked, which one click confirms. |

### `TicketChannel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Email` | `0` | An email to the support address. |
| `Chat` | `1` | A live chat on the website or in the app. |
| `Messages` | `2` | A message in a team messaging workspace. |
| `HelpDesk` | `3` | A ticket filed in the help desk. |

### `TicketClassification` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Intent` | `TicketIntent` | `—` | Structured data supplied by the consuming application. |
| `Sentiment` | `TicketSentiment` | `—` | Structured data supplied by the consuming application. |
| `Confidence` | `double` | `—` | Numeric value supplied by the consuming application. |

### `TicketIntent` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Billing` | `0` | A question about an invoice, a plan or a charge. |
| `Refund` | `1` | A request for money back. |
| `Bug` | `2` | Something is broken. |
| `Feature` | `3` | Something the product does not do yet. |
| `Question` | `4` | A how-to question or anything else. |

### `TicketLane` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Assignee` | `string` | `—` | Assignee selected round-robin in the destination lane, or in the review lane. |
| `IsReview` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Assignees` | `IReadOnlyList<string>?` | `—` | Round-robin assignees for this lane; empty for the review lane. |
| `Count` | `int` | `—` | Baseline count of earlier tickets not kept in history; added to the lane's displayed count. |

### `TicketMessage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Channel` | `TicketChannel` | `—` | Structured data supplied by the consuming application. |
| `Customer` | `string` | `—` | Text data supplied by the consuming application. |
| `Company` | `string` | `—` | Text data supplied by the consuming application. |
| `Subject` | `string` | `—` | Text data supplied by the consuming application. |
| `Preview` | `string` | `—` | Text data supplied by the consuming application. |
| `Classification` | `TicketClassification?` | `—` | What the classifier read, or when classification failed and was sent to review. |
| `ReceivedAt` | `string?` | `—` | Optional arrival timestamp label (e.g. `"2m ago"`), displayed as given. |
| `Sample` | `TicketClassification?` | `—` | Simulated classifier result used when no Classifier is configured. Falls back to Classification when unset. |

### `TicketRouterLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Routing` | `string` | `—` | The pulse draws along the connector to the target lane (240 ms). |
| `Paused` | `string` | `—` | Text data supplied by the consuming application. |
| `CaughtUp` | `string` | `—` | The queue ran out and does not loop. |
| `CaughtUpHint` | `string` | `—` | Text data supplied by the consuming application. |
| `Empty` | `string` | `—` | No tickets were given and the queue does not loop. |
| `EmptyHint` | `string` | `—` | Text data supplied by the consuming application. |
| `Pause` | `string` | `—` | Text data supplied by the consuming application. |
| `Resume` | `string` | `—` | Text data supplied by the consuming application. |
| `RouteNext` | `string` | `—` | Text data supplied by the consuming application. |
| `ClassifyingWith` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `BillingLane` | `string` | `—` | Text data supplied by the consuming application. |
| `EngineeringLane` | `string` | `—` | Text data supplied by the consuming application. |
| `SuccessLane` | `string` | `—` | Text data supplied by the consuming application. |
| `Classifying` | `string` | `—` | The classifier is reading the ticket. |
| `Failed` | `string` | `—` | The classifier threw: Retry or Send to review. |
| `Retry` | `string` | `—` | Text data supplied by the consuming application. |
| `SendToReview` | `string` | `—` | Text data supplied by the consuming application. |
| `NeedsReview` | `string` | `—` | Text data supplied by the consuming application. |
| `Suggested` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Unclassified` | `string` | `—` | Text data supplied by the consuming application. |

### `TicketRouterLayoutMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Wide` | `0` | 600 px and wider: 4-column lanes, visible connector tree, single-row classifier strip. |
| `Narrow` | `1` | Below 600 px: 2×2 lanes grid, hidden connector, stacked 2-row classifier strip, max 2 rows per lane. |
| `Compact` | `2` | Below 400 px: inherits Narrow layout and hides the confidence meter bar and model name. |

### `TicketRouterSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Model` | `string?` | `—` | Classifier model name displayed in the header and classifying strip. |
| `Lanes` | `IReadOnlyList<TicketLane>?` | `—` | Lanes left to right; null or empty uses the default 4 lanes. |
| `Tickets` | `IReadOnlyList<TicketMessage>?` | `—` | Incoming messages in arrival order. |
| `Routed` | `IReadOnlyList<RoutedTicket>?` | `—` | Tickets already in the lanes when the inbox opens, newest first. |

### `TicketSentiment` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Positive` | `0` | Happy or thankful. |
| `Neutral` | `1` | Matter of fact. |
| `Negative` | `2` | Upset or frustrated. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Ops/Ai/TicketRouter.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
