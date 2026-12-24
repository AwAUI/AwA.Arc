---
title: "Agent tasks"
summary: "A board of tasks handed to AI agents: Queued, Running, Needs you and Done columns of cards with the owner agent, progress or question, an agent filter, and a bottom task inspector."
---

<Demo name="Agent tasks" />

## When to use

`AgentTasks` gives teams a bird's-eye operational board of delegated agent work across four lifecycle lanes: `Queued`, `Running`, `Needs you`, and `Done`. Owner filter pills at the top narrow the board to a single agent (`Billing Bot`, `Docs Curator`, `Repo Analyst`, `Release Copilot`) with live task counts. Each card surfaces the owner agent, elapsed time, task title, a live `ProgressBar` for running items, or a warning question callout for items awaiting human input. Selecting any card updates the bottom inspector where operators can reply to unblock a task, mark active items done, or re-queue completed work.

- **Multi-agent operations cockpit**: Monitor parallel work across specialized agents and immediately see how many items need human input (`N needs you` badge).
- **Human-in-the-loop unblocking**: Answer an agent's blocking question directly in the inspector (`Answer agent to unblock...` -> `Unblock & resume`) to move the card into `Running`.
- **Stage triage & re-runs**: Mark queued or running tasks complete (`Mark done`) or re-queue finished items (`Re-run`) without leaving the board.

## When not to use

- **Detailed step trace for one run**: Use [Agent run](/arc/agent-run) when inspecting thinking steps, tool JSON payloads, and touched files.
- **High-risk action authorization**: Use [Agent approvals](/arc/agent-approvals) when reviewers must audit evidence facts and hold-to-confirm sensitive actions.
- **Human-driven project planning with drag-and-drop**: Use [Kanban board](/arc/kanban-board) or [Project board](/arc/project-board) for team sprint boards.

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

<AgentTasks Class="max-w-6xl" />
```

### C#

```csharp
using AwA.Arc.Blocks;

new AgentTasks
{
    Class = "max-w-6xl",
}
```

### Anatomy and workflow

- **Header bar**: Displays the list-todo icon, `"Agent tasks"` title, subtitle, and a warning badge reporting how many tasks sit in `Needs you`.
- **Agent filter bar**: Dynamic `PillButton` filters for `All` plus every distinct owner agent, each showing its total task count.
- **Four-column board (`grid-cols-1 md:grid-cols-2 xl:grid-cols-4`)**:
  - `Queued`: Pending tasks with neutral status dot.
  - `Running`: Active tasks featuring a `BlockParts.ProgressBar` (`h-1.5`).
  - `Needs you`: Blocked tasks highlighting the agent's question inside a warning callout.
  - `Done`: Completed tasks ready for audit or re-run.
- **Bottom task inspector**: Displays the selected task's agent badge, title, latest step summary, and stage-specific actions (`Input` + `Unblock & resume` for `NeedsYou`, `Mark done` for `Queued`/`Running`, and `Re-run` for `Done`).

### Design tokens

Tokens referenced by this block and `AwAUI.Arc.Blocks.Ai`:

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-warning`, `--arc-warning-subtle`

## Motion

- Task cards transition border and background tints over `160ms var(--ease-arc-standard)` via `.arc-ai-card`.
- Progress bars inside `Running` cards animate width smoothly over `320ms var(--ease-arc-smooth)` via `.arc-block-bar`.
- Filter pills transition active and hover colors over `150ms` via `.arc-block-pill`.
- Honors `ArcThemeManager.MotionLevel`: **Reduced** switches transitions to `120ms` opacity fades without transforms, and **Off** snaps all updates immediately.

## Accessibility and keyboard

- Filter pills expose `type="button"` and `aria-pressed`, while each task card is a focusable `button` (`type="button"`) with `:focus-visible` ring styling.
- Column statuses pair colored dots with clear headings (`Queued`, `Running`, `Needs you`, `Done`) and per-column item counts, and blocking questions use both a warning border/tint and explicit text.
- A `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces when a task transitions between lanes.

| Keys | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Navigates through agent filter pills, task cards across the four columns, and the bottom inspector input and action button. |
| `Enter` or `Space` | Applies the focused agent filter pill, selects a task card into the inspector, or triggers `Unblock & resume`, `Mark done`, or `Re-run`. |

## API reference

Public properties on `AgentTasks` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Agent run](/arc/agent-run): Detailed timeline of thinking, tool calls, and files touched for one run.
- [Agent approvals](/arc/agent-approvals): Review queue for high-risk actions requiring explicit sign-off.
- [Agent routines](/arc/agent-routines): Scheduled cron routines with outcome strips and run history.
- [Kanban board](/arc/kanban-board): General-purpose Kanban board for human-managed team workflows.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Agents/AgentTasks.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
