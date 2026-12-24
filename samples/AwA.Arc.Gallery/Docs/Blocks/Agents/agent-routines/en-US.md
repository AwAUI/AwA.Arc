---
title: "Agent routines"
summary: "Scheduled agent routines: cron schedules in plain words with the next run, a strip of recent outcomes, a switch to pause or resume, Run now, and the instructions and run history on demand."
---

<Demo name="Agent routines" />

## When to use

`AgentRoutines` manages recurring autonomous workflows that run on a schedule—such as morning incident digests, stale PR nudges, or weekly churn scans. Each routine row surfaces its plain-English cadence alongside the next scheduled run time, an `Active` / `Paused` status badge, an 8-run outcome dot strip, an on-demand `Run now` button, and a pause/resume `Switch`. Expanding any row reveals the routine's instructions, its underlying cron expression, and a recent run history list with pass/fail indicators, summaries, and durations.

- **Scheduled agent operations**: Monitor daily briefings, recurring triage jobs, and periodic health scans in one list.
- **Immediate manual trigger & verification**: Click `Run now` to execute a routine on demand, append a fresh pass dot to the outcome strip, prepend the new entry to run history, and auto-expand the row.
- **Quick pause and resume**: Toggle a routine's `Switch` without deleting its instructions or losing past telemetry.

## When not to use

- **Ad-hoc or one-off delegated tasks**: Use [Agent tasks](/arc/agent-tasks) for a Kanban-style board of non-recurring agent work.
- **Live step-by-step trace of one run**: Use [Agent run](/arc/agent-run) when inspecting thinking steps, tool I/O, and file diffs for a single execution.
- **Approving sensitive one-time actions**: Use [Agent approvals](/arc/agent-approvals) when human confirmation is required before an agent acts.
- **Calendar scheduling for human events**: Use [Scheduler](/arc/scheduler) or [Calendar](/arc/calendar) for user appointments rather than automated agent cron routines.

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

<AgentRoutines Class="max-w-4xl" />
```

### C#

```csharp
using AwA.Arc.Blocks;

new AgentRoutines
{
    Class = "max-w-4xl",
}
```

### Anatomy and states

- **Header bar**: Displays the calendar-check icon, `"Agent routines"` title, subtitle, and a summary badge (`N of M active`) that updates live as switches are toggled.
- **Routine card header**:
  - **Expand trigger**: Chevron icon (`ChevronDown` / `ChevronRight`), routine name, `Active` / `Paused` status badge, and schedule text (`"{ScheduleWords} · Next: {NextRun}"` or `"Paused"` when disabled).
  - **Telemetry & controls**: An 8-dot outcome pill strip (`bg-success` / `bg-danger` dots for the latest 8 runs), a `Run now` button, and a `Switch` toggle.
- **Expanded detail section**: Shows the `Instructions` block paired with its cron expression (`30 8 * * 1-5`, `0 10 * * 2,4`, `0 18 * * 0`) and `Recent run history` showing up to 4 recorded runs with status dot, timestamp, summary, and duration.

### Design tokens

Tokens referenced by this block and `AwAUI.Arc.Blocks.Ai`:

`--arc-accent`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-danger`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`

## Motion

- Routine cards use `.arc-ai-card` transitions (`160ms var(--ease-arc-standard)`) for border and background feedback, while each pause/resume `Switch` uses Arc's native toggle spring.
- Expanding a routine swaps the chevron glyph and reveals instructions and run history cleanly in place.
- Honors `ArcThemeManager.MotionLevel`: **Reduced** collapses card transitions to `120ms` opacity fades, and **Off** snaps all updates immediately.

## Accessibility and keyboard

- Each routine's expand header, `Run now` button, and `Switch` are independently focusable in logical row order.
- Status never relies on color alone: active/paused state uses both a dot and text badge (`Active` / `Paused`), and run history entries pair outcome dots with descriptive summary text.
- A `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces manual triggers (`"Triggered ... manually."`) and pause/resume toggles.
- Decorative glyphs (`CalendarCheck`, `Play`, `ChevronDown`, `ChevronRight`) carry `aria-hidden="true"`.

| Keys | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves through each routine's expand header, `Run now` button, and pause/resume `Switch`. |
| `Enter` or `Space` | Expands or collapses the focused routine row, or triggers `Run now`. |
| `Space` on `Switch` | Pauses or resumes the routine's schedule. |

## API reference

Public properties on `AgentRoutines` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Agent tasks](/arc/agent-tasks): Four-column board of one-off delegated agent tasks.
- [Agent run](/arc/agent-run): Live step-by-step execution trace for a single agent run.
- [Agent approvals](/arc/agent-approvals): Human-in-the-loop review queue for sensitive agent actions.
- [Switch](/arc/switch): Toggle primitive used to pause and resume each routine.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Agents/AgentRoutines.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
