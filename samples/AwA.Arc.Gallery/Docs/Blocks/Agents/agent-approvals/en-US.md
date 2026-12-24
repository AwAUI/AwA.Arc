---
title: "Agent approvals"
summary: "A queue of actions agents want to take that need a person's yes: each request with the agent's reason, the facts, its risk and an optional note, approved or denied, with an extra check for risky ones."
---

<Demo name="Agent approvals" />

## When to use

`AgentApprovals` is the human-in-the-loop gate where reviewers approve or deny sensitive actions requested by autonomous agents before execution—such as promoting production releases, issuing billing credits, dropping database indexes, or opening repository pull requests. A filter bar at the top segments requests by status and risk while live counters track approved and denied decisions. Each card presents the requesting agent, target environment, relative timestamp, rationale, structured evidence facts, an optional audit note field, and contextual approval controls. High-risk requests require a two-step arm-and-hold confirmation (`HoldToConfirm`) so destructive operations cannot be triggered by an accidental click.

- **Production release and infrastructure gates**: Require explicit human sign-off before an agent promotes a build, modifies DNS, or alters database schemas.
- **Financial and billing guardrails**: Review prorated credits, refunds, or account adjustments above autonomous thresholds with the underlying ARR and ticket evidence in view.
- **Shared operations and security inboxes**: Triage pending requests across multiple agents, filter straight to high-risk items, and undo accidental decisions before dispatch.

## When not to use

- **Watching a single agent's execution steps**: Use [Agent run](/arc/agent-run) when you need a live trace of thinking, tool calls, and file edits rather than a decision queue.
- **Managing multi-stage delegated tasks**: Use [Agent tasks](/arc/agent-tasks) for a four-column board of queued, running, blocked, and completed agent work.
- **Confirming a single inline UI action**: Use [Dialog](/arc/dialog), [Confirm morph](/arc/confirm-morph), or [Hold to confirm](/arc/hold-to-confirm) when confirming an ordinary user action rather than an agent approval queue.

## Usage

Install `AwAUI.Arc.Blocks.Ai` and register Arc theme tokens and AI block styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAiControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<AgentApprovals Class="max-w-4xl" />
```

### C#

```csharp
using AwA.Arc.Blocks;

new AgentApprovals
{
    Class = "max-w-4xl",
}
```

### Anatomy and workflow

- **Header bar**: Displays the shield icon, title, subtitle, and a live badge showing either how many requests await review or `"All reviewed"`.
- **Filter bar**: Four pill buttons (`Pending`, `High risk`, `Resolved`, `All`) with per-filter counts alongside `approved` and `denied` summary badges.
- **Request cards**: Each card shows the agent name badge, a risk badge (`High risk`, `Medium risk`, or `Low risk`) with a status dot, target and timestamp metadata, action title, reason summary, and a 3-column grid of key-value evidence facts.
- **Decision controls**: Pending cards provide an optional audit note `Input`, a `Deny` button, and risk-tiered approval: low- and medium-risk items approve directly via `Approve`, while high-risk items first reveal a warning banner on `Review & Approve` and then require holding `Hold to approve` (`700 ms`) or backing out with `Cancel`.
- **Resolved state & undo**: Decided cards display an `Approved` or `Denied` badge, any recorded audit note, and an `Undo` button that reopens the request back into the pending queue.
- **Empty state**: When a filter has no matching items, the queue renders a dashed empty panel (`Queue is clear`).

### Design tokens

Tokens referenced by this block and `AwAUI.Arc.Blocks.Ai`:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-danger`, `--arc-danger-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-warning`

## Motion

- Approval cards use `.arc-ai-card` transitions (`160ms var(--ease-arc-standard)`) for border, background, and shadow changes when arming high-risk confirmations.
- Filter pills use `.arc-block-pill` transitions (`150ms`) across active and hover states.
- High-risk authorization embeds `HoldToConfirm` with a `700 ms` hold duration before firing confirmation.
- Honors `ArcThemeManager.MotionLevel`: **Reduced** collapses card transitions to `120ms` opacity fades without spatial transforms, and **Off** snaps all state changes immediately.

## Accessibility and keyboard

- Filter pills expose `type="button"` and `aria-pressed` reflecting the active filter.
- Risk tiers never rely on color alone: each badge combines a semantic tint, status dot, and explicit label (`High risk`, `Medium risk`, `Low risk`), and armed high-risk cards show a warning glyph and instructional text.
- A `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces high-risk arming, approval/denial decisions, and reopened requests to assistive technologies.
- All decorative icons are marked `aria-hidden="true"`, and interactive controls display `:focus-visible` rings via `--arc-focus-ring`.

| Keys | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves through filter pills, audit note inputs, `Deny`, `Review & Approve` / `Approve`, `Hold to approve`, `Cancel`, and `Undo`. |
| `Enter` or `Space` | Activates the focused filter pill, `Deny`, `Approve`, `Review & Approve`, `Cancel`, or `Undo` button. |
| Hold `Space` or `Enter` | Completes the `700 ms` `Hold to approve` confirmation on an armed high-risk request. |

## API reference

Public properties on `AgentApprovals` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Agent run](/arc/agent-run): One AI agent run shown live: the goal, a timeline of thinking, tool calls with their input and result, files touched and messages, the clock, cost and tokens, and Stop or Retry.
- [Agent tasks](/arc/agent-tasks): A board of tasks handed to AI agents: Queued, Running, Needs you and Done columns of cards with the owner agent, progress or question, an agent filter, and a press that opens the task's run.
- [Agent routines](/arc/agent-routines): Scheduled agent routines: cron schedules in plain words with the next run, a strip of recent outcomes, a switch to pause or resume, Run now, and the instructions and run history on demand.
- [Agent orchestrator](/arc/agent-orchestrator): A lead agent handing work to sub-agents, shown live: a graph where every task, question and result travels as a dot between the agents, a message log, and a detail panel with each agent's task, current step and result.
- [Hold to confirm](/arc/hold-to-confirm): Press-and-hold confirmation button used for high-risk authorization gates.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Agents/AgentApprovals.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
