---
title: "Agent orchestrator"
summary: "A lead agent handing work to sub-agents, shown live: a delegation topology connecting lead and specialist nodes, a chronological message log, and a detail inspector showing each agent's task, current step, and latest output."
---

<Demo name="Agent orchestrator" />

## When to use

`AgentOrchestrator` visualizes a multi-agent run in which a lead planner delegates parallel work to specialist sub-agents (`Repo Analyst`, `Telemetry Scout`, `Release Scribe`). The interactive workspace combines a delegation topology graph on top, a chronological inter-agent message log below, and a selected-agent inspector on the right. Header controls let operators pause/resume or step through and replay the 4-tick orchestration lifecycle while inspecting each agent's assigned task, active step, and produced output.

- **Multi-agent run inspection**: Show which specialist sub-agent is waiting, streaming, coordinating, or completed during a complex goal such as launch readiness.
- **Step-by-step replay & debugging**: Walk forward tick by tick (`Step` / `Replay`) to inspect when each `Task` dispatch and `Result` message occurs.
- **Operator visibility**: Pair high-level topology nodes with a detailed inspector panel so users can click any node to read its current step and output.

## When not to use

- **Single-agent execution trace**: Use [Agent run](/arc/agent-run) when tracking one agent's thinking, tool I/O, and file edits rather than multi-agent delegation.
- **Single-assistant conversation**: Use [AI chat](/arc/ai-chat) or [AI answer](/arc/ai-answer) for direct user-to-assistant Q&A.
- **Cross-team task board**: Use [Agent tasks](/arc/agent-tasks) when managing independent tasks across Queued, Running, Needs you, and Done columns.
- **Freeform node-and-edge flow authoring**: Use [Workflow canvas](/arc/workflow-canvas) when users need to drag and wire arbitrary graph workflows.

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

<AgentOrchestrator Class="max-w-6xl" />
```

### C#

```csharp
using AwA.Arc.Blocks;

new AgentOrchestrator
{
    Class = "max-w-6xl",
}
```

### Anatomy and step lifecycle

- **Header bar**: Features the `Share2` icon, `"Agent orchestrator"` title, subtitle, and `Pause`/`Resume` plus `Step`/`Replay` buttons (`tick` cycles from `0` to `4`). When not paused and `tick < 4`, the run auto-advances every `650ms` under **Full** motion and announces `"Orchestration completed (step 4 of 4)."` upon finishing. Clicking `Replay` at step `4` restarts from `0` and unpauses; clicking `Resume` at step `4` restarts from `0` under **Full** motion (or snaps to `4` under **Reduced**/**Off** motion).
- **Delegation topology**: Displays the lead `Orchestrator` node (`Lead planner`) branching via a parallel delegation indicator to three specialist sub-agent cards in a responsive 3-column grid (`grid-cols-1 sm:grid-cols-3`). Each card displays a semantic status dot, name, status badge (`Waiting`, `Coordinating`, `Streaming`, `Completed`), role, and task summary.
- **Message log**: Chronologically lists visible `Task` and `Result` dispatches (`From -> To`, summary, and kind badge) filtered up to the current `_tick`.
- **Detail inspector**: Right-hand panel (`lg:col-span-1`) displaying the selected node's role, name, `Assigned task`, `Current step`, and `Latest output` (showing `"Pending dispatch from lead orchestrator..."` before the node's activation tick).

### Design tokens

Tokens referenced by this block and `AwAUI.Arc.Blocks.Ai`:

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-raised`, `--arc-warning`

## Motion

- Under `ArcMotionLevel.Full`, unpaused runs schedule `650ms` automatic step progression through tick `4`. Agent node cards use `.arc-ai-card` transitions (`160ms var(--ease-arc-standard)`) for border, background, and resting shadow highlights when selected or hovered.
- Stepping or replaying updates visible topology status dots, badges, and log events cleanly without layout flicker.
- Honors `ArcThemeManager.MotionLevel`: **Reduced** switches card transitions to `120ms` opacity fades, and **Off** snaps all updates immediately; in both **Reduced** and **Off** modes, the auto-tick timer is disabled and `Resume` settles immediately at step `4` (while manual `Step` and `Replay` remain available).

## Accessibility and keyboard

- Every agent node in the topology renders as a `button` (`type="button"`) with `:focus-visible` ring styling so keyboard users can select the lead or any sub-agent to populate the inspector.
- Agent status never relies on color alone: each node pairs a colored `ToneDotClass` dot with an explicit status badge (`Waiting`, `Coordinating`, `Streaming`, `Completed`), and each log entry pairs sender/receiver arrows with a `Task` or `Result` badge.
- A `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces pause, resume, and step transitions.

| Keys | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between `Pause`/`Resume`, `Step`/`Replay`, the lead node, and the three sub-agent cards. |
| `Enter` or `Space` | Pauses/resumes orchestration, advances or replays the step tick, or selects the focused agent node in the detail inspector. |

## API reference

Public properties on `AgentOrchestrator` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Agent run](/arc/agent-run): Inspect a single agent's thinking, tool I/O, and file edits in detail.
- [Agent tasks](/arc/agent-tasks): Track multiple independent agent tasks across Queued, Running, Needs you, and Done lanes.
- [Agent approvals](/arc/agent-approvals): Review and authorize high-risk actions requested by agents.
- [Workflow canvas](/arc/workflow-canvas): Author and inspect multi-node workflow graphs.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Agents/AgentOrchestrator.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
