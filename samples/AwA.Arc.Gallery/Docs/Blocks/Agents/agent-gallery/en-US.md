---
title: "Agent gallery"
summary: "A browsable gallery of ready-made agents: category pills, a search that marks its hits, a sort switch and a responsive grid of cards, each opening a detail view with abilities, the access it needs and prompts to try, where it installs with progress or uninstalls."
---

<Demo name="Agent gallery" />

## When to use

`AgentGallery` — A browsable gallery of ready-made agents: category pills, a search that marks its hits, a sort switch and a responsive grid of cards, each opening a detail view with abilities, the access it needs and prompts to try, where it installs with progress or uninstalls.

- Use when you need a browsable gallery of ready-made agents: category pills, a search that marks its hits, a sort switch and a responsive grid of cards, each opening a detail view with abilities, the access it needs and prompts to try, where it installs with progress or uninstalls.
- **Rapid product scaffolding**: drop complete, theme-token-consistent sections into dashboards, marketing sites, or SaaS consoles.
- **Consistent interaction patterns**: reuse battle-tested headers, auth flows, billing views, and empty states across teams.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Blocks.Ai` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAiControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: A browsable gallery of ready-made agents: category pills, a search that marks its hits, a sort switch and a responsive grid of cards, each opening a detail view with abilities, the access it needs and prompts to try, where it installs with progress or uninstalls.

## API reference

Public properties and callbacks on `AgentGallery`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Agent run](/arc/agent-run): One AI agent run shown live: the goal, a timeline of thinking, tool calls with their input and result, files touched and messages, the clock, cost and tokens, and Stop or Retry.
- [Agent tasks](/arc/agent-tasks): A board of tasks handed to AI agents: Queued, Running, Needs you and Done columns of cards with the owner agent, progress or question, an agent filter, and a press that opens the task's run.
- [Agent approvals](/arc/agent-approvals): A queue of actions agents want to take that need a person's yes: each request with the agent's reason, the facts, its risk and an optional note, approved or denied, with an extra check for risky ones.
- [Agent routines](/arc/agent-routines): Scheduled agent routines: cron schedules in plain words with the next run, a strip of recent outcomes, a switch to pause or resume, Run now, and the instructions and run history on demand.
- [Agent orchestrator](/arc/agent-orchestrator): A lead agent handing work to sub-agents, shown live: a graph where every task, question and result travels as a dot between the agents, a message log, and a detail panel with each agent's task, current step and result.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Agents/AgentGallery.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
