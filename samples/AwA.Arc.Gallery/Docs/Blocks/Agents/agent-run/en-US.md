---
title: "Agent run"
summary: "One AI agent run shown live: the goal, a timeline of thinking, tool calls with their input and result, files touched and messages, the clock, cost and tokens, and Stop or Retry."
---

<Demo name="Agent run" />

## When to use

`AgentRun` renders a detailed execution trace for a single autonomous agent run. The header states the `Goal` alongside a live status badge (`Completed`, `Running`, or `Stopped`) and `Stop`, `Retry`, and `Next step` controls. Beneath the header, a four-tile telemetry strip summarizes `Elapsed`, `Tokens`, `Est. cost`, and `Steps`, followed by a chronological timeline of `Thinking`, `Tool call`, `File touched`, and `Message` cards. Tool-call cards provide an expandable `Inspect I/O` / `Hide I/O` toggle that reveals side-by-side JSON `CodeBlock` panels for `Tool input` and `Tool result`.

- **Coding, migration, and ops run inspectors**: Watch an agent plan changes, search code, edit files, and run verification test suites step by step.
- **Task drill-down detail**: Open a focused execution view from an overview board such as [Agent tasks](/arc/agent-tasks).
- **Post-run audit & replay**: Review completed or stopped runs with full tool payloads, modified file line diffs (`+28 -9`), token totals, and estimated cost.

## When not to use

- **Conversational Q&A with inline tool pills**: Use [AI chat](/arc/ai-chat) or [AI answer](/arc/ai-answer) when tool calls belong inside a dialogue thread.
- **Managing many concurrent runs**: Use [Agent tasks](/arc/agent-tasks) for a four-column overview of queued, running, blocked, and finished work.
- **Multi-agent delegation graphs**: Use [Agent orchestrator](/arc/agent-orchestrator) when visualizing a lead agent dispatching tasks to sub-agents.
- **Deep source-reading research reports**: Use [Research run](/arc/research-run) when the run centers on browsing web sources and synthesizing citations.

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

<AgentRun Goal="Migrate webhook signature verification to HMAC-SHA256 with zero-downtime key rotation"
          Class="max-w-4xl" />
```

### C#

```csharp
using AwA.Arc.Blocks;

new AgentRun
{
    Goal = "Migrate webhook signature verification to HMAC-SHA256 with zero-downtime key rotation",
    Class = "max-w-4xl",
}
```

### Anatomy and step types

- **Header bar**: Displays the activity icon, `"Agent run"` title, `Goal` subtitle, status badge (`Completed`, `Running`, or `Stopped`), and contextual action buttons (`Stop` while running, `Retry` when idle/stopped, and `Next step` while stepping through a retried run).
- **Telemetry strip**: Four `KpiTile` cells (`grid-cols-2 sm:grid-cols-4`) displaying `Elapsed` seconds, compact `Tokens` (`BlockParts.FormatCompact`), `Est. cost` (`BlockParts.FormatCurrency`), and `Steps` (`count / total`).
- **Execution timeline**: Renders each step card with its semantic icon (`Brain`, `Terminal`, `FileCode`, `MessageSquare`), title, kind badge (`Thinking`, `Tool call`, `File touched`, `Message`), optional monospace file diff path, summary, and step duration.
- **Expandable Tool I/O**: Steps with JSON payloads (`search_code`, `run_tests`) expose an `Inspect I/O` / `Hide I/O` button that toggles a two-column grid of read-only `CodeBlock` (`Language = "json"`) panels for `Tool input` and `Tool result`.

### Design tokens

Tokens referenced by this block and `AwAUI.Arc.Blocks.Ai`:

`--arc-accent`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-danger`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`

## Motion

- Step cards use `.arc-ai-card` transitions (`160ms var(--ease-arc-standard)`) for border and background feedback, while `KpiTile` cells transition colors smoothly.
- Expanding `Inspect I/O` reveals the `Tool input` and `Tool result` `CodeBlock` panels directly below the step header.
- Honors `ArcThemeManager.MotionLevel`: **Reduced** narrows transitions to `120ms` opacity fades, and **Off** snaps all state changes immediately.

## Accessibility and keyboard

- Every step's `Inspect I/O` / `Hide I/O` trigger and the header's `Stop`, `Retry`, and `Next step` buttons are keyboard-focusable with clear focus rings.
- Step categories and run state never rely on color alone: each step pairs a distinct glyph (`Brain`, `Terminal`, `FileCode`, `MessageSquare`) with a text badge (`Thinking`, `Tool call`, `File touched`, `Message`), and the header pairs a status dot with `Completed`, `Running`, or `Stopped`.
- A `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces when a run is stopped, retried, or advances to the next step.

| Keys | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Navigates across `Stop` / `Retry`, `Next step`, and each tool step's `Inspect I/O` / `Hide I/O` toggle. |
| `Enter` or `Space` | Activates the focused run control or expands/collapses the focused step's JSON input and result panels. |

## API reference

Public properties on `AgentRun` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Goal` | `string` | `"Migrate webhook signature verification to HMAC-SHA256 with zero-downtime key rotation"` | Goal headline rendered in the block header bar. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Agent tasks](/arc/agent-tasks): Four-column board of delegated tasks that link into individual runs.
- [Agent approvals](/arc/agent-approvals): Human-in-the-loop approval queue for sensitive agent actions.
- [Agent routines](/arc/agent-routines): Scheduled cron agent routines with outcome strips and run history.
- [Agent orchestrator](/arc/agent-orchestrator): Multi-agent delegation topology and inter-agent message log.
- [Research run](/arc/research-run): Live source-gathering and citation-synthesis trace for research agents.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Agents/AgentRun.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
