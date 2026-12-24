---
title: "Referral card"
summary: "Credit referral invite card with copyable link."
---

<Demo name="Interactive Playground" />

## When to use

`ReferralCard` — Credit referral invite card with copyable link.

- Use when you need credit referral invite card with copyable link.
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
AwA.Arc.Special.Ai.ArcSpecialGrowthControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Live Simulation Beats

Pass ReferralCardSimulation.CreateDefault(includeBeats: true) to watch invited friends sign up and subscribe in place while the earned odometer rolls up and the segmented milestone bar fills smoothly.

<Demo name="Live Simulation Beats" />

### Async InviteHandler with Failure Recovery

Wire InviteHandler to your backend endpoint. The Send button displays a rotating spinner while awaiting; if the first request fails, staged email chips stay intact with an inline danger alert so the user can retry.

<Demo name="Async InviteHandler with Failure Recovery" />

## Anatomy and states

`ReferralCard` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-busy`, `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Backspace` | Deletes the preceding character, token, or chip. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Tab` / `Shift+Tab` | Moves keyboard focus forward or backward through focusable controls. |

## Responsive and performance notes

- **Performance**: SaaS give-and-get referral reward card.

## API reference

Public properties and callbacks on `ReferralCard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Currency` | `string` | `"USD"` | ISO 4217 currency code used to format Reward and earned totals (default "USD"). |
| `Description` | `string?` | `null` | Subtitle under the heading. When null, computed from Reward and Labels. |
| `EmailSubject` | `string?` | `null` | Optional email subject when sharing via Email. |
| `InviteLink` | `string` | `"https://arc.app/r/maya-84k2"` | Shareable invite URL. The domain renders muted and the code in full foreground color. |
| `Labels` | `ReferralCardLabels` | `Default` | Complete localization table for visible copy, hints, errors, and polite live announcements. |
| `Link` | `string` | `"https://arc.app/r/maya-84k2"` | Alias for InviteLink matching official `AwA.Arc.ReferralCard.Link`. |
| `MaxInvites` | `int` | `10` | Maximum email chips allowed in a single invite batch. |
| `Milestone` | `ReferralMilestone?` | `null` | Bonus milestone unlocked after reaching a target count of earned referrals. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance. |
| `NetworkShareUrlFormat` | `string?` | `null` | URL template for Network supporting `{url}` and `{text}`. |
| `PostShareUrlFormat` | `string?` | `null` | URL template for Post supporting `{url}` and `{text}`. |
| `Reward` | `int` | `20` | Credit each side earns in whole currency units (default 20 → "$20"). Set 0 to omit amounts. |
| `ShareMessage` | `string?` | `null` | Optional message accompanying the link in share channels. |
| `ShowMilestone` | `bool` | `true` | Shows or hides the milestone bar section (default true). |
| `Simulate` | `bool?` | `null` | Whether to play simulation beats and advance simulated sends through funnel stages. Null defaults to true when using Simulation. |
| `Simulation` | `ReferralCardSimulation?` | `ReferralCardSimulation` | Simulation program shown while Referrals is null. Set explicitly to null for an empty card. |
| `Title` | `string?` | `null` | Heading text. When null, computed from Reward and Labels ("Give $20, get $20"). |
| `Referrals` | `IReadOnlyList<ReferralEntry>?` | `null (uses Simulation)` | Explicit list of referrals (newest first) driving funnel counts, milestone, and list. |
| `InviteHandler` | `Func<IReadOnlyList<string>, CancellationToken, Task>?` | `null (simulated)` | Async send callback with spinner state, cancellation on unmount, and inline error recovery. |
| `OnCopyLink` | `Action<string>?` | `null` | Invoked when the user copies the invite link. |
| `OnInvite` | `Action<string>?` | `null` | Invoked for each email address sent via the invite composer. |
| `OnInvitesSent` | `Action<ReferralInvitesEventArgs>?` | `null` | Raised after an invite batch is sent (or simulated). |
| `OnMilestoneReached` | `Action<ReferralMilestone>?` | `null` | Invoked once when earned referrals cross the milestone goal. |
| `OnReady` | `Action<ReferralCard>?` | `null` | Invoked once mounted with this component instance. |
| `OnShare` | `Action<ReferralShareChannel, string>?` | `null` | Invoked when a share channel button is clicked. |
| `OnShareRequested` | `Action<ReferralShareEventArgs>?` | `null` | Raised when a share button is clicked with a ready URL; set Handled to mark as handled. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ReferralCardLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `Func<string, string>` | `—` | Display title shown in the UI. |
| `Description` | `Func<string, string>` | `—` | Human-readable descriptive text. |
| `TitleWithoutReward` | `string` | `—` | Text data supplied by the consuming application. |
| `DescriptionWithoutReward` | `string` | `—` | Text data supplied by the consuming application. |
| `LinkLabel` | `string` | `—` | Text data supplied by the consuming application. |
| `Copy` | `string` | `—` | Text data supplied by the consuming application. |
| `Copied` | `string` | `—` | Text data supplied by the consuming application. |
| `CopyLink` | `string` | `—` | Text data supplied by the consuming application. |
| `LinkCopied` | `string` | `—` | Text data supplied by the consuming application. |
| `SharePost` | `string` | `—` | Text data supplied by the consuming application. |
| `ShareNetwork` | `string` | `—` | Text data supplied by the consuming application. |
| `ShareEmail` | `string` | `—` | Text data supplied by the consuming application. |
| `Shared` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `ShareSimulated` | `string` | `—` | Text data supplied by the consuming application. |
| `EmailLabel` | `string` | `—` | Text data supplied by the consuming application. |
| `EmailPlaceholder` | `string` | `—` | Text data supplied by the consuming application. |
| `Send` | `string` | `—` | Text data supplied by the consuming application. |
| `RemoveChip` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `NotValid` | `string` | `—` | Text data supplied by the consuming application. |
| `HintIdle` | `string` | `—` | Text data supplied by the consuming application. |

### `ReferralCardSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Referrals` | `IReadOnlyList<ReferralEntry>` | `—` | Everyone invited when the program starts, newest first. |
| `Beats` | `IReadOnlyList<ReferralCardSimulationBeat>` | `—` | Ordered beats that advance referrals through stages. |

### `ReferralCardSimulationBeat` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Delay` | `TimeSpan` | `—` | Pause before this beat at full motion (halved under reduced motion). |
| `Id` | `string` | `—` | The referral id to update. |
| `Stage` | `ReferralStage` | `—` | The target stage for this beat. |
| `Name` | `string?` | `—` | Optional friend name assigned when the referral does not yet have one. |

### `ReferralEntry` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | The referral id to update. |
| `Email` | `string` | `—` | An email from the user's own mail app (mail glyph and `mailto:` link). |
| `Stage` | `ReferralStage` | `—` | The target stage for this beat. |
| `Name` | `string?` | `—` | Optional friend name assigned when the referral does not yet have one. |
| `InvitedLabel` | `string?` | `—` | Text data supplied by the consuming application. |
| `InvitedAt` | `DateTimeOffset?` | `—` | Optional timestamp for when the invite was sent; formatted via Date when InvitedLabel is null. |

### `ReferralInvitesEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Emails` | `IReadOnlyList<string>` | `—` | The email addresses that were sent, in order. |
| `IsSimulated` | `bool` | `—` | True when no InviteHandler was configured and the send was simulated. |

### `ReferralMilestone` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Goal` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Reward` | `string` | `—` | Text data supplied by the consuming application. |
| `Detail` | `string?` | `—` | Text data supplied by the consuming application. |

### `ReferralShareChannel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Post` | `0` | A public post on a social network (send glyph). |
| `Network` | `1` | A share to a professional network or group (people glyph). |
| `Email` | `2` | An email from the user's own mail app (mail glyph and `mailto:` link). |

### `ReferralShareEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Channel` | `ReferralShareChannel` | `—` | The share channel button that was pressed. |
| `Url` | `string` | `—` | A ready share URL built via BuildShareUrl. |
| `Link` | `string` | `—` | The full invite link. |
| `Message` | `string?` | `—` | The optional message accompanying the link. |
| `Handled` | `bool` | `—` | Set to true by a listener that handled opening Url. |

### `ReferralStage` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Invited` | `0` | The invite went out; the friend has not signed up yet. |
| `SignedUp` | `1` | The friend created an account but has not paid yet. |
| `Earned` | `2` | The friend subscribed, so both sides earned the reward. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Growth/Ai/ReferralCard.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
