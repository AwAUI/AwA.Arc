---
title: "Agent handoff"
summary: "Visual handoff card between specialized agents."
---

<Demo name="Live AI-to-human escalation simulation" />

## When to use

`AgentHandoff` — Visual handoff card between specialized agents.

- Use when you need visual handoff card between specialized agents.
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
AwA.Arc.Special.Ai.ArcSpecialAiAgentsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Controlled stage switcher & interactive escalation

Drive every stage from your support backend by setting Stage explicitly. Switch stages below or interact with Talk to a person, Cancel, Try again, summary collapse, and composer send.

<Demo name="Controlled stage switcher & interactive escalation" />

### Compact responsive card (< 400 px)

Below 400 px card width, header/thread/composer paddings tighten automatically and message bubbles widen from 80% to 92% with zero DOM rebuilds.

<Demo name="Compact responsive card (< 400 px)" />

## Anatomy and states

Use AgentHandoff whenever an AI support assistant needs to smoothly escalate a conversation to a human specialist while preserving full conversation history, structured context summary, live transfer progress, and seamless specialist takeover.

`AgentHandoff` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Wrapped message bubbles with 140 ms per-chunk streaming fade-in on DrawingSurface, 1.8 s shimmering Thinking line, and 1.2 s staggered breathing typing dots.
- Handoff card with crossfading status title, Cancel / Try again actions, connected specialist row, and spring-animated collapsible context summary drawer.
- Built-in AgentHandoffSimulation scripted replay, responsive < 400 px compact mode, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Fixed-height scrollable thread (`role="log"`) with keyboard scrolling (Arrows, PageUp/PageDown, Home/End) and smart auto-pinning to the newest message.
- **Semantic roles**: `log`.
- **ARIA attributes**: `aria-atomic`, `aria-expanded`, `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |

## Responsive and performance notes

- **Responsive**: Built-in AgentHandoffSimulation scripted replay, responsive < 400 px compact mode, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

## API reference

Public properties and callbacks on `AgentHandoff`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Agent` | `AgentHandoffAgent?` | `null` | Structured specialist profile shown on the join step, handoff card, and header once connected. |
| `AllowsCancelTransfer` | `bool` | `true` | Shows the Cancel button on the handoff card while transferring. |
| `AllowsRequestHuman` | `bool` | `true` | Shows the "Talk to a person" quick-reply pill under the assistant's last finished answer. |
| `AllowsRetry` | `bool` | `true` | Shows the Try again button on the handoff card when unavailable. |
| `AssistantMark` | `SvgDocument?` | `null` | Custom SVG mark for the assistant (defaults to Sparkles). |
| `AssistantMarkColor` | `Color?` | `null` | Optional custom color for the assistant mark (defaults to Accent). |
| `AssistantModel` | `string?` | `"claude-sonnet"` | Model name shown muted after AssistantName; null hides it. |
| `AssistantName` | `string` | `"Arc Support AI"` | Assistant name on the first timeline step. |
| `CardHeight` | `float` | `600` | Fixed height of the card in logical pixels (defaults to 600 px, matching official Arc). |
| `HumanAgentName` | `string` | `"Elena Park"` | Human specialist name (legacy shorthand; overridden when Agent is set). |
| `HumanAgentRole` | `string` | `"Billing Specialist"` | Human specialist role (legacy shorthand; overridden when Agent is set). |
| `IsSummaryExpanded` | `bool` | `true` | Whether the summary section inside the handoff card is expanded. |
| `Labels` | `AgentHandoffLabels` | `Default` | Complete localization table for all visible labels, placeholders, card text, and screen-reader announcements. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance. |
| `Notice` | `string?` | `null` | One-off screen-reader notice announced once each time its value changes. |
| `Placeholder` | `string?` | `null` | Custom composer placeholder; null follows the current stage dynamically. |
| `ProviderMark` | `SvgDocument?` | `null` | Custom SVG mark for the provider on the handoff card's timeline row (defaults to Inbox). |
| `ProviderMarkColor` | `Color?` | `null` | Optional custom color for the provider mark. |
| `ProviderName` | `string` | `"Help desk"` | Help desk or provider name the conversation escalates to. |
| `ReplyEstimate` | `string?` | `"Usually replies in < 1 min"` | Typical reply wait shown on the handoff card while transferring. |
| `ShowsComposer` | `bool` | `true` | Shows the bottom message composer. |
| `Simulation` | `AgentHandoffSimulation?` | `null` | Scripted replay simulation with 3–8 word chunked streaming, Thinking shimmer, Transferring travel beam, breathing typing dots, and Unavailable/Retry. |
| `Stage` | `AgentHandoffStage?` | `null` | Lifecycle stage: Assistant, Transferring, Connected (Human), Resolved, or Unavailable. Leave null to run uncontrolled or play Simulation. |
| `Subtitle` | `string?` | `null` | Optional muted subtitle line rendered under the header title. |
| `Summary` | `AgentHandoffSummary?` | `null` | Structured summary passed from the assistant to the specialist (issue + facts). |
| `Title` | `string?` | `"Billing Support"` | Header title (defaults to `"Billing Support"`; setting null falls back to Title). |
| `Typing` | `AgentHandoffTyping` | `None` | Assistant renders the 1.8 s shimmering Thinking line; Agent renders 3 breathing 6 px typing dots. |
| `AgentMessages` | `IReadOnlyList<AgentHandoffMessage>?` | `null` | Messages after the handoff card (waiting notes and conversation with the human specialist). |
| `Messages` | `IReadOnlyList<AgentHandoffMessage>?` | `null` | Assistant conversation messages before the handoff card. |
| `SummaryFields` | `IReadOnlyList<AgentHandoffSummaryField>?` | `null` | Key-value metadata rows for the collapsible handoff summary (legacy & shorthand API). |
| `OnCancelTransfer` | `Action?` | `null` | Invoked when the cancel transfer event occurs; inspect the delegate signature for its event payload. |
| `OnHumanRequested` | `Action?` | `null` | Invoked when the human requested event occurs; inspect the delegate signature for its event payload. |
| `OnReady` | `Action<AgentHandoff>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnRetry` | `Action?` | `null` | Invoked when the user requests a retry. |
| `OnSend` | `Action<string>?` | `null` | Invoked when the send event occurs; inspect the delegate signature for its event payload. |
| `OnStageChanged` | `Action<AgentHandoffStage>?` | `null` | Invoked after stage changes; inspect the delegate signature for the updated value or event payload. |
| `OnSummaryExpandedChanged` | `Action<bool>?` | `null` | Invoked after summary expanded changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BubbleFraction` | `double` | `not extracted` | Read-only bubble fraction state exposed by the component. |
| `DisplayedAgent` | `AgentHandoffAgent?` | `not extracted` | Effective specialist profile on screen. |
| `DisplayedPlaceholder` | `string` | `not extracted` | Read-only displayed placeholder state exposed by the component. |
| `DisplayedStage` | `AgentHandoffStage` | `not extracted` | Read-only displayed stage state exposed by the component. |
| `DisplayedSummary` | `AgentHandoffSummary?` | `not extracted` | Effective summary on screen. |
| `DisplayedTyping` | `AgentHandoffTyping` | `not extracted` | Read-only displayed typing state exposed by the component. |
| `IsCompact` | `bool` | `not extracted` | Read-only is compact state exposed by the component. |
| `IsPinned` | `bool` | `not extracted` | Read-only is pinned state exposed by the component. |
| `IsSimulated` | `bool` | `not extracted` | Read-only is simulated state exposed by the component. |

## Supporting types

### `AgentHandoffAgent` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | The person's name; the avatar shows its initials unless AvatarUrl is set. |
| `Role` | `string?` | `—` | The person's role, such as "Support specialist". |
| `AvatarUrl` | `string?` | `—` | Optional avatar URL; null renders deterministic OKLCH initials avatar. |
| `JoinedAt` | `string?` | `—` | When the person joined, such as "14:05"; shown on the join step. |
| `FirstName` | `string` | `—` | The first name, used in short labels such as "With Jordan". |
| `Initials` | `string` | `—` | Text data supplied by the consuming application. |

### `AgentHandoffLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | The header title when none is set. |
| `AssistantStatus` | `string` | `—` | The status while the assistant answers. |
| `Transferring` | `string` | `—` | The status while transferring. |
| `With` | `Func<string, string>` | `—` | The status once a person has joined: "With Jordan". |
| `Resolved` | `string` | `—` | The status once resolved. |
| `Unavailable` | `string` | `—` | The status when nobody picked the transfer up. |
| `TalkToPerson` | `string` | `—` | The quick reply under the assistant's last answer. |
| `Thinking` | `string` | `—` | The Thinking line while the assistant is typing. |
| `IsTyping` | `Func<string, string>` | `—` | The name of the typing dots: "Jordan is typing". |
| `CardTransferring` | `string` | `—` | The handoff card's title while transferring. |
| `CardConnected` | `Func<string, string, string>` | `—` | The handoff card's title once a person has joined: "Jordan joined from Help desk". |
| `CardResolved` | `Func<string, string>` | `—` | The handoff card's title when resolved: "Resolved by Jordan". |
| `CardUnavailable` | `string` | `—` | The handoff card's title when nobody picked the transfer up. |
| `TypicalReply` | `Func<string, string>` | `—` | The line under the card's title while transferring: "Typical reply 2 min". |
| `UnavailableHint` | `string` | `—` | The line under the card's title when nobody picked the transfer up. |
| `ViaProvider` | `Func<string, string>` | `—` | The line under the card's title once a person has joined: the provider it moved to. |
| `Cancel` | `string` | `—` | The Cancel button on the card while transferring. |
| `TryAgain` | `string` | `—` | The Try again button on the card when nobody is available. |
| `SummaryShared` | `string` | `—` | The summary toggle. |
| `ShowSummary` | `string` | `—` | The name of the summary toggle when it is closed. |

### `AgentHandoffMessage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Sender` | `AgentHandoffSender` | `—` | Structured data supplied by the consuming application. |
| `Author` | `string` | `—` | Text data supplied by the consuming application. |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |
| `Timestamp` | `string` | `—` | Text data supplied by the consuming application. |
| `From` | `AgentHandoffSender` | `—` | Structured data supplied by the consuming application. |
| `Time` | `string?` | `—` | Text data supplied by the consuming application. |
| `IsStreaming` | `bool` | `—` | Whether the message text is actively streaming in; newly appended chunks fade in over 140 ms at Full motion. |

### `AgentHandoffScenario` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Handoff` | `0` | The assistant hands off, a person joins, resolves the issue and the chat. |
| `Unavailable` | `1` | Nobody picked the transfer up: the card says so and can offer Try again. |

### `AgentHandoffScript` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `CustomerOpening` | `string?` | `—` | The customer's first message. |
| `AssistantAnswer` | `string?` | `—` | The assistant's answer, streamed in chunks. |
| `CustomerRequest` | `string?` | `—` | The customer asking for a person. |
| `AssistantHandoff` | `string?` | `—` | The assistant's message as it hands off, streamed in chunks. |
| `Summary` | `AgentHandoffSummary?` | `—` | What the assistant passes to the person, shown in the handoff card. |
| `CustomerNote` | `string?` | `—` | A note the customer adds while the transfer waits. |
| `Agent` | `AgentHandoffAgent?` | `—` | The person who joins. |
| `AgentGreeting` | `string?` | `—` | The person's first message. |
| `AgentResolution` | `string?` | `—` | The person's message that resolves the issue. |
| `ResolutionNotice` | `string?` | `—` | Said to screen readers with the resolution, such as "Refund issued.". |
| `CustomerThanks` | `string?` | `—` | The customer's thanks. |
| `AgentClosing` | `string?` | `—` | The person's closing message, before the chat is resolved. |
| `AssistantCancelled` | `string?` | `—` | The assistant's reply when the customer cancels the transfer. |
| `AssistantReply` | `string?` | `—` | The assistant's reply to a message the customer types. |
| `AgentReply` | `string?` | `—` | The person's reply to a message the customer types. |

### `AgentHandoffSender` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `User` | `0` | The customer: a bubble on the right (legacy alias for Customer). |
| `Customer` | `0` | The customer: a bubble on the right. |
| `Assistant` | `1` | The AI assistant answers; Talk to a person can be offered under its last answer. |
| `Human` | `2` | A person has accepted the transfer and takes over (legacy alias for Connected). |
| `Agent` | `2` | The person who took over: a bubble on the left. |
| `System` | `3` | System-level informational note. |

### `AgentHandoffSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Scenario` | `AgentHandoffScenario` | `—` | Which story to play: a handoff a person picks up, or one nobody picks up. Changing while playing restarts. |
| `Script` | `AgentHandoffScript?` | `—` | The words of the chat; null plays an empty chat that still moves through the stages. |
| `IsReduced` | `bool` | `—` | Whether replies appear whole and the story plays once (set from motion level). |
| `Stage` | `AgentHandoffStage` | `—` | Structured data supplied by the consuming application. |
| `Messages` | `IReadOnlyList<AgentHandoffMessage>` | `—` | Collection data supplied by the consuming application. |
| `AgentMessages` | `IReadOnlyList<AgentHandoffMessage>` | `—` | Collection data supplied by the consuming application. |
| `Typing` | `AgentHandoffTyping` | `—` | Structured data supplied by the consuming application. |
| `Summary` | `AgentHandoffSummary?` | `—` | Structured data supplied by the consuming application. |
| `Agent` | `AgentHandoffAgent?` | `—` | Structured data supplied by the consuming application. |
| `Notice` | `string?` | `—` | Text data supplied by the consuming application. |
| `IsPlaying` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsWaiting` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `AgentHandoffStage` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Assistant` | `0` | The AI assistant answers; Talk to a person can be offered under its last answer. |
| `Transferring` | `1` | The assistant has handed off: the handoff card shows the summary and the typical wait. |
| `Human` | `2` | A person has accepted the transfer and takes over (legacy alias for Connected). |
| `Connected` | `2` | A person has accepted the transfer and takes over. |
| `Resolved` | `3` | The person has resolved the conversation. |
| `Unavailable` | `4` | Nobody picked the transfer up: the card says so and can offer Try again. |

### `AgentHandoffSummary` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Issue` | `string` | `—` | The issue in a sentence or two. |
| `Fields` | `List<AgentHandoffSummaryField>` | `—` | Facts shown as label and value rows under the issue. |

### `AgentHandoffSummaryField` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Value` | `string` | `—` | Primary value carried by the model. |

### `AgentHandoffTyping` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Nobody. |
| `Assistant` | `1` | The AI assistant answers; Talk to a person can be offered under its last answer. |
| `Agent` | `2` | The person who took over: a bubble on the left. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Agents/Ai/AgentHandoff.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
