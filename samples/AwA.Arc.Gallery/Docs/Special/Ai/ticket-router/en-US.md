---
title: "Ticket router"
summary: "Live AI support triage card where inbound messages are classified by intent, sentiment, and confidence, traced along a connector pulse, and routed into team or review lanes."
---

<Demo name="AI support ticket triage & routing" />

## When to use

`TicketRouter` visualizes an AI classifier triaging inbound support messages from email, live chat, team messages, and help desk channels one at a time. Each ticket is labeled with intent, sentiment, and a confidence meter; a `240 ms` connector pulse traces from the stage to the resolved team lane, where a round-robin assignee picks it up. Low-confidence tickets below `ReviewThreshold` route into a dedicated review lane with a suggested destination that operators can confirm in one click.

- **Helpdesk and ops dashboards**: Embedded live triage card with human-in-the-loop review for uncertain classifications.
- **Explaining AI routing decisions**: Surface what the classifier detected, confidence percentage, and target team in one place.
- **Product onboarding and demos**: Run a self-contained `TicketRouterSimulation` inbox on a loop when no live classifier is wired.

## When not to use

- **Full searchable ticket inbox with bulk actions**: Use [Table](/arc/table) or [Data grid](/arc/data-grid) instead.
- **Single tool invocation inside an agent transcript**: Use [Tool call](/arc/tool-call).
- **Generic multi-step agent progress or execution plan**: Use [Agent status](/arc/agent-status) or [Agent plan](/arc/agent-plan).

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and ops controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

With no custom `Tickets` set, `TicketRouter` plays `Simulation` (`TicketRouterSimulation.CreateDefault()`). Customize the card title, model name, confidence threshold, or initial pause state in `.awaui` markup:

```xml
@using AwA.Arc.Special.Ai

<TicketRouter
    Title="Support triage"
    ModelName="Claude Haiku 4.5"
    ReviewThreshold="0.70"
    MaxVisible="3"
    AutoPlay="true" />
```

### Programmatic C# usage

Provide `Tickets`, `Lanes`, and an async `Classifier` delegate to classify live messages and persist assignments via `OnTicketRouted` and `OnReviewConfirmed`:

```csharp
using AwA.Arc.Special.Ai;

var router = new TicketRouter
{
    Title = "Ticket routing",
    Model = "Claude Haiku 4.5",
    ReviewThreshold = 0.70,
    Lanes =
    [
        new("billing", "Billing", Assignees: ["Andre Williams", "Maya Lin"]),
        new("engineering", "Engineering", Assignees: ["Devon Park"]),
        new("success", "Enterprise", Assignees: ["Elena Rostova"]),
        new("review", "Needs review", IsReview: true),
    ],
    Tickets = inboundTickets,
    Classifier = async (ticket, ct) =>
    {
        var result = await classifierClient.ClassifyAsync(ticket, ct);
        return new TicketClassification(result.Intent, result.Sentiment, result.Confidence);
    },
    OnTicketRouted = routed => helpdesk.Assign(routed.Ticket.Id, routed.LaneId, routed.Assignee),
    OnReviewConfirmed = (routed, destLaneId) => helpdesk.Assign(routed.Ticket.Id, destLaneId, routed.Assignee),
};
```

## Examples

### Enterprise support queue (manual stepping & review)

Starts paused (`AutoPlay="false"`) with pre-populated lanes for Billing, Engineering, Enterprise, and Needs review. Click any ticket in `Needs review` to confirm its suggested lane and assign the next team member round-robin, or click **Route next** to step through incoming messages manually.

<Demo name="Enterprise support queue (manual stepping & review)" />

### Narrow 2×2 layout & Reduced motion

Below `600 px` of content width, the four lanes fold into a 2×2 grid (capped at 2 visible rows per lane), the connector tree hides, and the route target stacks onto a second line. Under `Reduced` motion, connector pulses and upward rises are dropped while clean opacity fades remain.

<Demo name="Narrow 2×2 layout & Reduced motion" />

## Anatomy and states

1. **Header**: Tinted `28 × 28` sparkle mark tile (`ModelMark`), title, classifier `ModelName`, live status indicator (`Routing`, `Paused`, `CaughtUp`), Pause/Resume button, and **Route next** step button.
2. **Incoming ticket stage**: Fixed `88 px` card displaying the `24 × 24` channel tile (`Email`, `Chat`, `Messages`, `HelpDesk`), customer, company, arrival timestamp, truncated single-line subject, and preview text—or a centered `Empty` / `CaughtUp` notice.
3. **Classifier strip**: Shimmers `"Classifying with …"` while running, then fades in Intent, Sentiment, tabular Confidence bar + percentage, and Route target (or `"Needs review · Suggested …"`). If `Classifier` throws, displays an error overlay with **Retry** and **Send to review**.
4. **Connector tree**: Retained `24 px` stem, horizontal bus, and lane ticks rendered in `Wide` mode with a `240 ms` Accent pulse tracing to the destination lane.
5. **Team & review lanes**: Lane header with rolling tabular count and up to `MaxVisible` newest rows showing assignee initials avatar, subject, intent, and customer (or confidence and suggested lane arrow for clickable review rows).

### Routing and review rules

`TicketRouter.DefaultRoute` sends `Billing` and `Refund` intents to `billing`, `Bug` to `engineering`, and `Feature` and `Question` to `success`. Any ticket whose confidence falls below `ReviewThreshold` (default `0.70`) lands in the lane marked `IsReview = true` with `SuggestedLaneId` populated. Calling `ConfirmReview(ticket)` (or clicking the review row) moves it to that lane with the next round-robin assignee. `RoutedTickets` retains the newest 80 routed entries.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Callbacks use standard C# delegates (`Action<T>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

All flow timing and surface updates run on a single `UIClock` loop with zero idle timers and zero per-frame DOM rebuilds, respecting `ArcThemeManager.MotionLevel` (or `MotionLevelOverride`):

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Incoming ticket swap | `100 ms` fade-out, `160 ms` fade-in + `4 px` rise | Opacity fade, no rise | Immediate |
| Classifying & labels | Shimmering strip, staggered `50 ms` label chips fading in over `160 ms` | Static strip, opacity fade | Immediate |
| Connector pulse | `240 ms` cubic-standard Accent pulse tracing stem → bus → lane | Hidden | Hidden |
| Landing & row entry | Bounce-free `0.24 s` row height slide + `240 ms` hold / `900 ms` fade highlight | Appears in place | Immediate |
| Lane counts | Tabular digit roll inside fixed width | Immediate update | Immediate |

## Accessibility and keyboard

- Stage and lane regions expose descriptive `aria-label` values (including lane names and live ticket counts), while decorative `DrawingSurface` layers are marked `aria-hidden="true"`.
- Intent, sentiment, and review status always pair icons with text and numeric percentages rather than relying on color alone.
- A polite live region (`aria-live="polite"`, `aria-atomic="true"`) announces routed tickets, review placements, classifier failures, pause toggles, and simulated run notices.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between Pause/Resume, Route next, error Retry / Send to review buttons, and clickable review rows. |
| `Enter` / `Space` | Activates the focused Pause/Resume toggle, Route next button, error recovery button, or confirms a review ticket. |

## Responsive and performance notes

- **Responsive breakpoints**: `Wide` (`≥ 600 px`) renders 4-column lanes, the connector tree, and a single-row classifier strip. `Narrow` (`< 600 px`) folds lanes into a 2×2 grid (max 2 rows per lane), hides the connector tree, and stacks the route target onto a second row. `Compact` (`< 400 px`) further hides the confidence meter bar and header model name while keeping the percentage readout.
- **Zero per-frame DOM rebuilds**: All stage cards, connector pulses, lane headers, and row slots paint on retained `DrawingSurface` layers driven imperatively.

## API reference

Public properties and callbacks on `TicketRouter`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | Whether the router starts running automatically on mount. |
| `IsPaused` | `bool` | `false` | Pauses the flow and cancels any in-flight `Classifier` call when `true`. |
| `Labels` | `TicketRouterLabels` | `Default` | Localization table for lanes, intents, sentiments, buttons, and announcements. |
| `LayoutModeOverride` | `TicketRouterLayoutMode?` | `null` | Overrides responsive layout breakpoint (`Wide`, `Narrow`, `Compact`). |
| `Loop` | `bool?` | `null` | `null` loops `Simulation` and stops on `CaughtUp` for custom `Tickets`. |
| `MaxVisible` | `int` | `3` | Maximum rows shown per lane (`Narrow` and `Compact` cap at `2`). |
| `Model` | `string?` | `null` | Classifier model name; `null` uses the active simulation's model name. |
| `ModelMark` | `SvgDocument?` | `ArcIcons.Sparkles` | Optional `24 × 24` stroked SVG mark rendered in the header tile. |
| `ModelName` | `string` | `"Claude Haiku 4.5"` | Alias for `Model` displayed in the header and classifying strip. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance `Full` / `Reduced` / `Off` motion override; `null` follows `ArcThemeManager`. |
| `ReviewThreshold` | `double` | `0.70` | Confidence below this threshold routes tickets to the review lane with a suggestion. |
| `Simulation` | `TicketRouterSimulation?` | `CreateDefault()` | Built-in inbox played when `Tickets` is `null`; set explicitly to `null` for empty state. |
| `Speed` | `double` | `1.0` | Playback speed multiplier (~2 s per ticket at `1.0`). |
| `Title` | `string` | `"Ticket routing"` | Card title displayed in the header. |
| `InitialRouted` | `IReadOnlyList<RoutedTicket>?` | `null` | Tickets pre-populated in lanes on initial mount, newest first. |
| `Lanes` | `IReadOnlyList<TicketLane>?` | `null` | Team lanes left to right (plus optional review lane); `null` uses `Simulation` or 4 defaults. |
| `Tickets` | `IReadOnlyList<TicketMessage>?` | `null` | Incoming support messages processed in arrival order; `null` plays `Simulation`. |
| `Classifier` | `Func<TicketMessage, CancellationToken, Task<TicketClassification>>?` | `null` | Async classifier delegate; throwing enters `Failed` state with Retry and Send to review. |
| `OnClassificationFailed` | `Action<TicketMessage, Exception>?` | `null` | Invoked when `Classifier` throws an exception. |
| `OnPausedChanged` | `Action<bool>?` | `null` | Invoked when `IsPaused` changes. |
| `OnReady` | `Action<TicketRouter>?` | `null` | Invoked once on mount with the live `TicketRouter` instance. |
| `OnReviewApproved` | `Action<RoutedTicket>?` | `null` | Backward-compatible callback invoked when a review ticket is confirmed. |
| `OnReviewConfirmed` | `Action<RoutedTicket, string>?` | `null` | Invoked when a review ticket is confirmed with its destination lane id. |
| `OnTicketRouted` | `Action<RoutedTicket>?` | `null` | Invoked whenever a ticket lands in a lane. |
| `Route` | `Func<TicketMessage, TicketClassification, string>?` | `DefaultRoute` | Maps a classified ticket to a target team lane id. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root. |
| `Rest` | `AttributeDictionary?` | `null` | Unmatched attributes forwarded to the rendered root element. |
| `RoutedTickets` | `IReadOnlyList<RoutedTicket>` | `—` | Read-only history of routed tickets, newest first (capped at 80). |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full connector pulses, staggered chips, and spring row slides. |
| `Reduced` | `1` | Reduced motion: opacity fades without connector pulses or rises. |
| `Off` | `2` | Motion disabled: stage, strip, and lane transitions snap immediately. |

### `RoutedTicket` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Ticket` | `TicketMessage` | `—` | Original inbound message that was routed. |
| `LaneId` | `string` | `—` | Identifier of the lane where the ticket currently resides. |
| `NeedsReview` | `bool` | `false` | `true` when the ticket is waiting in a review lane. |
| `Message` | `TicketMessage` | `—` | Alias for `Ticket`. |
| `Classification` | `TicketClassification?` | `null` | Classifier result, or `null` when sent to review after a failure. |
| `Assignee` | `string?` | `null` | Round-robin assignee selected in the destination team lane, or `null` in review. |
| `SuggestedLaneId` | `string?` | `null` | Suggested team lane id for one-click confirmation while in review. |

### `TicketChannel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Email` | `0` | Inbound customer support email. |
| `Chat` | `1` | Live web or in-app chat message. |
| `Messages` | `2` | Message from a team messaging workspace. |
| `HelpDesk` | `3` | Ticket submitted through a help desk portal. |

### `TicketClassification` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Intent` | `TicketIntent` | `—` | Detected customer intent category. |
| `Sentiment` | `TicketSentiment` | `—` | Detected customer sentiment tone. |
| `Confidence` | `double` | `—` | Classifier confidence score between `0.0` and `1.0`. |

### `TicketIntent` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Billing` | `0` | Question about an invoice, plan, or charge. |
| `Refund` | `1` | Request for a refund or credit. |
| `Bug` | `2` | Product defect or broken behavior report. |
| `Feature` | `3` | Enhancement or missing capability request. |
| `Question` | `4` | General how-to question or inquiry. |

### `TicketLane` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable lane identifier referenced by `Route` and `RoutedTicket.LaneId`. |
| `Label` | `string` | `—` | Visible lane heading text. |
| `Assignee` | `string` | `""` | Default assignee when `Assignees` is not specified. |
| `IsReview` | `bool` | `false` | Marks this lane as the human review queue for low-confidence tickets. |
| `Assignees` | `IReadOnlyList<string>?` | `null` | Round-robin pool of assignees for this lane; leave empty on review lanes. |
| `Count` | `int` | `0` | Baseline ticket count added to the lane's live displayed count. |

### `TicketMessage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier for the support message. |
| `Channel` | `TicketChannel` | `—` | Origin channel glyph and label (`Email`, `Chat`, `Messages`, `HelpDesk`). |
| `Customer` | `string` | `—` | Customer display name shown on the stage card and lane rows. |
| `Company` | `string` | `—` | Customer organization name shown beside `Customer`. |
| `Subject` | `string` | `—` | Single-line ticket subject line. |
| `Preview` | `string` | `—` | Single-line message excerpt shown below the subject. |
| `Classification` | `TicketClassification?` | `null` | Optional pre-computed classification fallback. |
| `ReceivedAt` | `string?` | `null` | Optional arrival timestamp string (e.g. `"2m ago"`). |
| `Sample` | `TicketClassification?` | `null` | Simulated classification used when no `Classifier` delegate is wired. |

### `TicketRouterLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Routing` | `string` | `"Routing"` | Live header status label while tickets are actively flowing. |
| `Paused` | `string` | `"Paused"` | Header status label when paused. |
| `CaughtUp` | `string` | `"All caught up"` | Stage notice heading when a non-looping queue finishes. |
| `CaughtUpHint` | `string` | `—` | Secondary hint under `CaughtUp`. |
| `Empty` | `string` | `"No tickets yet"` | Stage notice heading when `Tickets` is empty and no simulation runs. |
| `EmptyHint` | `string` | `—` | Secondary hint under `Empty`. |
| `Pause` | `string` | `"Pause"` | Toggle button label while running. |
| `Resume` | `string` | `"Resume"` | Toggle button label while paused. |
| `RouteNext` | `string` | `"Route next"` | Step button label advancing the current ticket immediately. |
| `ClassifyingWith` | `Func<string, string>` | `—` | Formats the shimmering strip text with the active model name. |
| `BillingLane` | `string` | `"Billing"` | Default label for the built-in billing lane. |
| `EngineeringLane` | `string` | `"Engineering"` | Default label for the built-in engineering lane. |
| `SuccessLane` | `string` | `"Enterprise"` | Default label for the built-in customer success / enterprise lane. |
| `Classifying` | `string` | `"Classifying"` | Fallback label while classifying without a model name. |
| `Failed` | `string` | `"Couldn't classify"` | Error message shown when `Classifier` throws. |
| `Retry` | `string` | `"Retry"` | Retry button label on classifier failure. |
| `SendToReview` | `string` | `"Send to review"` | Action button sending a failed ticket directly to the review lane. |
| `NeedsReview` | `string` | `"Needs review"` | Default label for the human review lane. |
| `Suggested` | `Func<string, string>` | `—` | Formats the suggested destination label (e.g. `"Suggested Billing"`). |
| `Unclassified` | `string` | `"Unclassified"` | Label shown when a failed ticket enters review without classification. |

### `TicketRouterLayoutMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Wide` | `0` | `≥ 600 px`: 4-column lanes, visible connector tree, single-row classifier strip. |
| `Narrow` | `1` | `< 600 px`: 2×2 lanes grid (max 2 rows/lane), hidden connector, stacked 2-row strip. |
| `Compact` | `2` | `< 400 px`: inherits `Narrow` layout and hides the confidence meter bar and model name. |

### `TicketRouterSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Model` | `string?` | `null` | Classifier model name shown while the simulation plays. |
| `Lanes` | `IReadOnlyList<TicketLane>?` | `null` | Simulated lanes left to right; `null` uses the 4 default lanes. |
| `Tickets` | `IReadOnlyList<TicketMessage>?` | `null` | Simulated incoming messages in arrival order. |
| `Routed` | `IReadOnlyList<RoutedTicket>?` | `null` | Initial routed tickets pre-filled in lanes, newest first. |

### `TicketSentiment` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Positive` | `0` | Customer tone is happy or appreciative. |
| `Neutral` | `1` | Customer tone is factual or neutral. |
| `Negative` | `2` | Customer tone is upset or frustrated. |

## Related

- [Agent status](/arc/agent-status): Compact live activity pill for an active agent run.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments and result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent checklist.
- [Inbox triage](/arc/inbox-triage): Full-page multi-pane support and inbox triage workspace.
- [Table](/arc/table): Searchable tabular view for high-volume ticket queues.

## Source

- `src/AwA.Arc.Special.Ai.Ops/Ai/TicketRouter.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
