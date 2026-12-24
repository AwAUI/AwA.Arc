---
title: "Agent handoff"
summary: "An AI-to-human escalation support chat card with a left timeline rail, a collapsible handoff context summary, live transfer progress, and seamless specialist takeover."
---

<Demo name="Live AI-to-human escalation simulation" />

## When to use

`AgentHandoff` is a support conversation card where an AI assistant answers first and smoothly escalates to a human specialist when needed. During transfer, an inline handoff card displays the structured summary passed to the support team alongside the typical reply estimate; once a specialist joins, a 24 px left timeline rail marks each milestone—the assistant step, the handoff card, the specialist joining, and final resolution—so customers never have to repeat themselves.

- **In-app customer support widgets**: Let an AI assistant resolve routine questions first and escalate billing, refund, or account issues to a live specialist in the same thread.
- **Transparent context sharing**: Show users the exact issue summary and metadata fields (`Order`, `Invoice`, `Priority`) passed to the human team.
- **Backend-driven support tickets**: Bind `Stage`, `Messages`, `AgentMessages`, `Typing`, and `Summary` directly to live help-desk ticket events.
- **Interactive onboarding and product showcases**: Replay an end-to-end escalation or unavailable-queue scenario using `AgentHandoffSimulation`.

## When not to use

- **Single-assistant or peer chat without escalation**: Use [Chat thread](/arc/chat-thread) or [AI chat](/arc/ai-chat) when there is no handoff card or specialist transfer lifecycle.
- **Internal multi-agent step traces**: Use [Agent timeline](/arc/agent-timeline) or [Tool call](/arc/tool-call) when inspecting agent orchestration rather than customer-facing support.
- **Full agent-side help-desk inbox**: Build a dedicated multi-pane ticket workspace instead of a single 560 px support card.

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiAgentsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

In `.awaui` markup, mount `<AgentHandoff>` with header metadata, escalation capabilities, and event callbacks:

```xml
@using AwA.Arc.Special.Ai

<AgentHandoff
    Title="Billing Support"
    Subtitle="Northwind Labs · Pro"
    AssistantName="Arc Support AI"
    AssistantModel="claude-sonnet"
    AllowsRequestHuman="true"
    AllowsCancelTransfer="true"
    ShowsComposer="true"
    Stage="AgentHandoffStage.Assistant" />
```

In C#, wire `Stage`, `Summary`, `Agent`, `Messages`, `AgentMessages`, and callbacks (`OnSend`, `OnHumanRequested`, `OnCancelTransfer`, `OnRetry`) to your support backend:

```csharp
var handoff = new AgentHandoff
{
    Title = "Order NW-48213",
    Subtitle = "Northwind Home support",
    Summary = new AgentHandoffSummary(
        "Desk arrived with a cracked leg. Customer wants a full refund.",
        new AgentHandoffSummaryField("Order", "NW-48213"),
        new AgentHandoffSummaryField("Asks for", "Full refund")),
    Agent = new AgentHandoffAgent("Jordan Reyes", "Support specialist", JoinedAt: "14:05"),
    ShowsComposer = true,
    AllowsRequestHuman = true,
    OnSend = text => backend.Send(text),
    OnHumanRequested = () => backend.Escalate(),
    OnCancelTransfer = () => backend.CancelEscalate(),
    OnRetry = () => backend.RetryEscalate(),
    Stage = conversation.Stage,
};
```

Keep assistant-phase messages in `Messages` and post-handoff messages (waiting notes and the specialist conversation) in `AgentMessages`.

### Anatomy

1. **Header**: Crossfading 32×32 assistant mark or specialist initials avatar with a pulsing ring during transfer, title, optional muted `Subtitle`, and crossfading status pill (`AI assistant`, `Transferring`, `With Jordan`, `Resolved`, `No one available`).
2. **Thread (`role="log"`)**: Fixed-height (`CardHeight`, default 600 px) scrollable log auto-pinned to the newest message, paired with a 24 px left timeline rail connecting each milestone.
3. **Handoff card**: Displays transfer status, `ReplyEstimate` (`"Usually replies in < 1 min"`), `Cancel` / `Try again` actions, the connected specialist row, and a spring-animated collapsible `Summary` drawer (`IsSummaryExpanded`).
4. **Composer**: Bottom input field with stage-aware placeholder (`"Message Jordan"` once connected) and Send button, plus the `"Talk to a person"` quick-reply pill beneath the assistant's last completed message.

### Controlled stage switcher & interactive escalation

<Demo name="Controlled stage switcher & interactive escalation" />

Set `Stage` explicitly to drive every lifecycle transition from your backend, or leave `Stage` `null` to run uncontrolled or play an `AgentHandoffSimulation`:

| `Stage` | Header status | Handoff card |
| --- | --- | --- |
| `Assistant` | Sparkle icon and `"AI assistant"` | Hidden; `"Talk to a person"` pill may appear under the assistant's last answer |
| `Transferring` | Spinner and `"Transferring"` | `"Transferring you to a person"`, `ReplyEstimate`, and `Cancel` |
| `Connected` (alias `Human`) | Specialist icon and `"With {FirstName}"` | `"{Name} joined from {ProviderName}"`, specialist profile, and summary |
| `Resolved` | Check icon and `"Resolved"` | `"Resolved by {Name}"`; closes the timeline rail with a final milestone |
| `Unavailable` | Alert icon and `"No one available"` | `"No one is available right now"` and `Try again` |

Set `Typing` to `AgentHandoffTyping.Assistant` for a 1.8 s shimmering `"Thinking"` line, or `AgentHandoffTyping.Agent` for three staggered 6 px breathing typing dots. Appending text to a message with `IsStreaming = true` fades each incoming chunk in over 140 ms.

### Compact responsive card (< 400 px)

<Demo name="Compact responsive card (< 400 px)" />

`AgentHandoff` measures its own card width up to 560 px. Below 400 px (`IsCompact == true`), header, thread, and composer paddings tighten automatically and message bubbles widen from 80% (`BubbleFraction`) to 92% with zero DOM rebuilds, while keeping `CardHeight` fixed so the outer page never jumps.

### Composition and shell properties

`AgentHandoff` supports standard AwAUI composition hooks: `Class` merges utility classes onto the root, `Rest` forwards unmatched attributes, and `Ref` exposes the mounted `Element`. Imperative helpers `SendComposer()`, `ScrollToNewest()`, `RequestHuman()`, `CancelTransfer()`, `RetryTransfer()`, and `ToggleSummary()` allow host code to trigger actions directly.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Chunked streaming & typing**: Streamed message chunks fade in over 140 ms; `Typing = Assistant` renders a 1.8 s shimmering Thinking line and `Typing = Agent` renders 1.2 s staggered breathing typing dots.
- **Timeline travel & status crossfades**: During `Transferring`, a 1.6 s Accent dot travels along the timeline beam beside the handoff card; status titles crossfade (100 ms out / 160 ms in + 2 px rise) alongside a 450°/s header spinner.
- **Height & drawer springs**: The thread height and collapsible summary drawer animate on bounce-free critically damped springs (`0.24 s`).
- **Motion compliance**: Honors `ArcThemeManager.MotionLevel` (`Full`, `Reduced`, `Off`) and `MotionLevelOverride`, driven through AwAUI's `UIClock`.

## Accessibility and keyboard

- **Scrollable conversation log**: The thread carries `role="log"` and an accessible label (`"Conversation"`) so keyboard users can scroll independently without announcing every streamed chunk.
- **One-off live announcements**: Stage transitions and `Notice` values are announced once via a polite `aria-live="polite"` region (appending simulated context when `IsSimulated` is true).
- **Accessible toggles & non-color status**: The summary toggle exposes `aria-expanded`, every stage pairs an icon with a label, and typing dots carry a descriptive label (`"{Name} is typing"`).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves between the scrollable thread, `"Talk to a person"`, card actions (`Cancel` / `Try again`), summary toggle, and the message composer. |
| `ArrowUp` / `ArrowDown` | Scrolls the focused conversation thread up or down. |
| `PageUp` / `PageDown` | Scrolls the focused conversation thread by one page. |
| `Home` / `End` | Jumps to the top or bottom of the focused conversation thread. |
| `Enter` | Sends the composer draft or activates the focused button. |
| `Space` | Toggles the context summary drawer or activates the focused button. |

## API reference

Public properties and callbacks on `AgentHandoff`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Agent` | `AgentHandoffAgent?` | `null` | Specialist profile shown on the join step, handoff card, and header once connected. |
| `AllowsCancelTransfer` | `bool` | `true` | Shows the `Cancel` button on the handoff card while transferring. |
| `AllowsRequestHuman` | `bool` | `true` | Shows the `"Talk to a person"` quick-reply pill under the assistant's last answer. |
| `AllowsRetry` | `bool` | `true` | Shows the `Try again` button on the handoff card when `Unavailable`. |
| `AssistantMark` | `SvgDocument?` | `null` | Custom 24×24 SVG mark for the assistant (defaults to `ArcIcons.Sparkles`). |
| `AssistantMarkColor` | `Color?` | `null` | Optional custom color for the assistant mark (defaults to Accent). |
| `AssistantModel` | `string?` | `"claude-sonnet"` | Model name shown muted after `AssistantName`; `null` hides it. |
| `AssistantName` | `string` | `"Arc Support AI"` | Assistant name shown on the first timeline step. |
| `CardHeight` | `float` | `600` | Fixed height of the card in logical pixels. |
| `HumanAgentName` | `string` | `"Elena Park"` | Specialist name shorthand; overridden when `Agent` is set. |
| `HumanAgentRole` | `string` | `"Billing Specialist"` | Specialist role shorthand; overridden when `Agent` is set. |
| `IsSummaryExpanded` | `bool` | `true` | Whether the summary section inside the handoff card is expanded. |
| `Labels` | `AgentHandoffLabels` | `Default` | Localization table for all visible labels, placeholders, and announcements. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance `Full` / `Reduced` / `Off` motion override. |
| `Notice` | `string?` | `null` | One-off polite announcement spoken once each time its value changes. |
| `Placeholder` | `string?` | `null` | Custom composer placeholder; `null` follows the active stage dynamically. |
| `ProviderMark` | `SvgDocument?` | `null` | Custom 24×24 SVG mark for the help-desk provider row (defaults to Inbox). |
| `ProviderMarkColor` | `Color?` | `null` | Optional custom color for the provider mark. |
| `ProviderName` | `string` | `"Help desk"` | Help-desk or provider name the conversation escalates to. |
| `ReplyEstimate` | `string?` | `"Usually replies in < 1 min"` | Typical reply wait displayed on the handoff card while transferring. |
| `ShowsComposer` | `bool` | `true` | Shows the bottom message composer. |
| `Simulation` | `AgentHandoffSimulation?` | `null` | Scripted replay simulation with streaming chunks, transfer travel beam, and typing dots. |
| `Stage` | `AgentHandoffStage?` | `null` | Controlled lifecycle stage (`Assistant`, `Transferring`, `Connected`, `Resolved`, `Unavailable`). |
| `Subtitle` | `string?` | `null` | Optional muted subtitle line rendered under the header title. |
| `Summary` | `AgentHandoffSummary?` | `null` | Structured issue summary and metadata fields passed to the specialist. |
| `Title` | `string?` | `"Billing Support"` | Header title (`null` falls back to `Labels.Title`). |
| `Typing` | `AgentHandoffTyping` | `None` | Typing indicator mode (`None`, `Assistant` shimmer, or `Agent` breathing dots). |
| `AgentMessages` | `IReadOnlyList<AgentHandoffMessage>?` | `null` | Messages rendered after the handoff card (waiting notes and specialist chat). |
| `Messages` | `IReadOnlyList<AgentHandoffMessage>?` | `null` | Assistant conversation messages rendered before the handoff card. |
| `SummaryFields` | `IReadOnlyList<AgentHandoffSummaryField>?` | `null` | Shorthand key-value metadata rows for the collapsible handoff summary. |
| `OnCancelTransfer` | `Action?` | `null` | Invoked when the user cancels a pending transfer. |
| `OnHumanRequested` | `Action?` | `null` | Invoked when the user clicks `"Talk to a person"`. |
| `OnReady` | `Action<AgentHandoff>?` | `null` | Invoked once on mount with the mounted component instance. |
| `OnRetry` | `Action?` | `null` | Invoked when the user clicks `Try again` from `Unavailable`. |
| `OnSend` | `Action<string>?` | `null` | Invoked with the trimmed text when the user sends a composer message. |
| `OnStageChanged` | `Action<AgentHandoffStage>?` | `null` | Invoked when the displayed stage transitions. |
| `OnSummaryExpandedChanged` | `Action<bool>?` | `null` | Invoked when the summary drawer expands or collapses. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BubbleFraction` | `double` | `0.8` | Read-only current bubble width ratio (`0.8` normal, `0.92` compact). |
| `DisplayedAgent` | `AgentHandoffAgent?` | `computed` | Effective specialist profile currently displayed on screen. |
| `DisplayedPlaceholder` | `string` | `computed` | Read-only resolved composer placeholder for the current stage. |
| `DisplayedStage` | `AgentHandoffStage` | `Assistant` | Read-only active stage (`Stage`, simulation stage, or uncontrolled stage). |
| `DisplayedSummary` | `AgentHandoffSummary?` | `computed` | Effective handoff context summary displayed on screen. |
| `DisplayedTyping` | `AgentHandoffTyping` | `None` | Read-only active typing state. |
| `IsCompact` | `bool` | `false` | Read-only compact state (`true` below 400 px width). |
| `IsPinned` | `bool` | `true` | Read-only flag indicating whether the scroll viewport is pinned to the newest message. |
| `IsSimulated` | `bool` | `false` | Read-only flag indicating whether an active `Simulation` is driving the card. |

## Supporting types

### `AgentHandoffAgent` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Specialist's full name; initials are rendered unless `AvatarUrl` is set. |
| `Role` | `string?` | `null` | Specialist's role or title (e.g., `"Support specialist"`). |
| `AvatarUrl` | `string?` | `null` | Optional avatar image URL; `null` renders a deterministic OKLCH initials avatar. |
| `JoinedAt` | `string?` | `null` | Join timestamp displayed on the join timeline step (e.g., `"14:05"`). |
| `FirstName` | `string` | `—` | Extracted first name used in compact labels such as `"With Jordan"`. |
| `Initials` | `string` | `—` | Derived two-letter initials used in the avatar fallback. |

### `AgentHandoffLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Fallback header title when `Title` is `null`. |
| `AssistantStatus` | `string` | `—` | Header status label during `Assistant` stage. |
| `Transferring` | `string` | `—` | Header status label during `Transferring` stage. |
| `With` | `Func<string, string>` | `—` | Header status formatter once connected (e.g., `"With Jordan"`). |
| `Resolved` | `string` | `—` | Header status label during `Resolved` stage. |
| `Unavailable` | `string` | `—` | Header status label during `Unavailable` stage. |
| `TalkToPerson` | `string` | `—` | Quick-reply pill label under the assistant's last answer. |
| `Thinking` | `string` | `—` | Shimmering label shown when `Typing` is `Assistant`. |
| `IsTyping` | `Func<string, string>` | `—` | Accessible label formatter for specialist typing dots (`"Jordan is typing"`). |
| `CardTransferring` | `string` | `—` | Handoff card title while transferring. |
| `CardConnected` | `Func<string, string, string>` | `—` | Handoff card title formatter once joined (`"Jordan joined from Help desk"`). |
| `CardResolved` | `Func<string, string>` | `—` | Handoff card title formatter when resolved (`"Resolved by Jordan"`). |
| `CardUnavailable` | `string` | `—` | Handoff card title when no specialist is available. |
| `TypicalReply` | `Func<string, string>` | `—` | Subtitle formatter under the transferring card title. |
| `UnavailableHint` | `string` | `—` | Helper line under the unavailable card title. |
| `ViaProvider` | `Func<string, string>` | `—` | Provider line formatter once connected. |
| `Cancel` | `string` | `—` | Cancel transfer button label. |
| `TryAgain` | `string` | `—` | Retry button label on `Unavailable`. |
| `SummaryShared` | `string` | `—` | Summary toggle label when expanded. |
| `ShowSummary` | `string` | `—` | Accessible summary toggle label when collapsed. |

### `AgentHandoffMessage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable message identifier for incremental diffing and streaming. |
| `Sender` | `AgentHandoffSender` | `—` | Message sender (`Customer`/`User`, `Assistant`, `Agent`/`Human`, or `System`). |
| `Author` | `string` | `—` | Sender display name. |
| `Text` | `string` | `—` | Message body text. |
| `Timestamp` | `string` | `—` | Display timestamp shown alongside the bubble. |
| `From` | `AgentHandoffSender` | `—` | Sender alias matching `Sender`. |
| `Time` | `string?` | `null` | Optional display timestamp alias matching `Timestamp`. |
| `IsStreaming` | `bool` | `false` | Enables 140 ms per-chunk fade-in while new text is appended. |

### `AgentHandoffScenario` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Handoff` | `0` | Assistant answers, transfers to a human specialist, and resolves the issue. |
| `Unavailable` | `1` | Transfer times out with no specialist available, presenting `Try again`. |

### `AgentHandoffScript` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `CustomerOpening` | `string?` | `null` | Initial customer message starting the simulated chat. |
| `AssistantAnswer` | `string?` | `null` | Streamed assistant response before escalation. |
| `CustomerRequest` | `string?` | `null` | Customer message requesting a human specialist. |
| `AssistantHandoff` | `string?` | `null` | Streamed assistant message explaining the handoff. |
| `Summary` | `AgentHandoffSummary?` | `null` | Structured summary card shared with the human specialist. |
| `CustomerNote` | `string?` | `null` | Optional follow-up note added by the customer while waiting. |
| `Agent` | `AgentHandoffAgent?` | `null` | Specialist profile joining the simulated conversation. |
| `AgentGreeting` | `string?` | `null` | Specialist's opening message upon joining. |
| `AgentResolution` | `string?` | `null` | Specialist's resolution message. |
| `ResolutionNotice` | `string?` | `null` | Screen-reader notice announced upon resolution (e.g., `"Refund issued."`). |
| `CustomerThanks` | `string?` | `null` | Customer closing message. |
| `AgentClosing` | `string?` | `null` | Specialist closing message before `Resolved`. |
| `AssistantCancelled` | `string?` | `null` | Assistant reply when the customer cancels transfer. |
| `AssistantReply` | `string?` | `null` | Assistant fallback reply when the customer types in `Assistant` stage. |
| `AgentReply` | `string?` | `null` | Specialist fallback reply when the customer types in `Connected` stage. |

### `AgentHandoffSender` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `User` | `0` | Legacy alias for `Customer` (right-aligned bubble). |
| `Customer` | `0` | Customer message rendered as a right-aligned bubble. |
| `Assistant` | `1` | AI assistant message rendered on the left under the assistant step. |
| `Human` | `2` | Legacy alias for `Agent` (left-aligned specialist bubble). |
| `Agent` | `2` | Human specialist message rendered on the left after the join step. |
| `System` | `3` | Centered or muted system informational note. |

### `AgentHandoffSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Scenario` | `AgentHandoffScenario` | `Handoff` | Scripted scenario (`Handoff` or `Unavailable`). |
| `Script` | `AgentHandoffScript?` | `null` | Custom script lines; `null` uses default demo wording. |
| `IsReduced` | `bool` | `false` | Plays once with whole-reply reveals under reduced motion. |
| `Stage` | `AgentHandoffStage` | `Assistant` | Current stage driven by the simulation engine. |
| `Messages` | `IReadOnlyList<AgentHandoffMessage>` | `[]` | Current assistant-phase messages generated by the simulation. |
| `AgentMessages` | `IReadOnlyList<AgentHandoffMessage>` | `[]` | Current post-handoff messages generated by the simulation. |
| `Typing` | `AgentHandoffTyping` | `None` | Current typing indicator driven by the simulation. |
| `Summary` | `AgentHandoffSummary?` | `null` | Current handoff summary produced by the simulation. |
| `Agent` | `AgentHandoffAgent?` | `null` | Current specialist profile produced by the simulation. |
| `Notice` | `string?` | `null` | Latest simulation live-region notice. |
| `IsPlaying` | `bool` | `false` | Whether the simulation timeline is actively advancing. |
| `IsWaiting` | `bool` | `false` | Whether the simulation is paused waiting on user input. |

### `AgentHandoffStage` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Assistant` | `0` | AI assistant answers and may offer `"Talk to a person"`. |
| `Transferring` | `1` | Handoff card shows the summary, `ReplyEstimate`, and `Cancel`. |
| `Human` | `2` | Legacy alias for `Connected`. |
| `Connected` | `2` | Human specialist has accepted the transfer and joined the chat. |
| `Resolved` | `3` | Specialist has resolved the support conversation. |
| `Unavailable` | `4` | No specialist picked up the transfer; card can offer `Try again`. |

### `AgentHandoffSummary` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Issue` | `string` | `—` | One- or two-sentence summary of the customer's issue. |
| `Fields` | `List<AgentHandoffSummaryField>` | `—` | Key-value context rows displayed beneath the issue summary. |

### `AgentHandoffSummaryField` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Field label shown on the left (e.g., `"Invoice"`). |
| `Value` | `string` | `—` | Field value shown on the right (e.g., `"#INV-4821 · $240 duplicate"`). |

### `AgentHandoffTyping` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | No typing indicator is displayed. |
| `Assistant` | `1` | Renders the 1.8 s shimmering `"Thinking"` line. |
| `Agent` | `2` | Renders three staggered 6 px breathing typing dots for the specialist. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, chunk fades, and traveling timeline beam. |
| `Reduced` | `1` | Reduced motion: quick crossfades without spatial travel or spinning. |
| `Off` | `2` | Instant state transitions with no animations or active timers. |

## Related

- [Chat thread](/arc/chat-thread): Multi-turn conversation view without escalation cards.
- [Agent timeline](/arc/agent-timeline): Chronological trace of multi-agent steps, latency, and tokens.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments and result card.
- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Support conversation](/arc/support-conversation): Full customer support conversation layout.

## Source

- `src/AwA.Arc.Special.Ai.Agents/Ai/AgentHandoff.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
