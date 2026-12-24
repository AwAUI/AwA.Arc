---
title: "Agent builder"
summary: "Set up an AI agent beside a live test chat: name and description, instructions with a token count, the model, tools with switches, knowledge sources that index in place, a save bar with Discard, and Publish with a status badge."
---

<Demo name="Agent builder" />

## When to use

`AgentBuilder` combines an agent configuration workbench on the left with a live test sandbox on the right so builders can iterate on identity, system instructions, model choice, tool permissions, and knowledge sources without switching screens. Edits immediately mark the draft as modified, surface a bottom save bar with `Discard` and `Save draft`, and update the header status badge between `Published` and `Draft changes`. The live sandbox reflects the active model, enabled tool count, and knowledge count on every test prompt.

- **Agent and assistant studio editors**: Configure support, ops, or coding assistants in an AI platform console with immediate prompt testing.
- **Prompt, model, and tool iteration**: Toggle tools on or off, switch models from `AiModelCatalog.DefaultModels`, watch estimated token counts update live, and test the behavior right beside the form.
- **Knowledge-grounded agent setup**: Attach documentation files, finish in-place indexing steps, and confirm the sandbox reflects the updated knowledge base.

## When not to use

- **Testing one prompt across multiple regression cases**: Use [Eval suite](/arc/eval-suite) or [Prompt studio](/arc/prompt-studio) when comparing prompt versions side by side against fixed test cases.
- **Selecting only a model**: Use [Model picker](/arc/model-picker) or [Model menu](/arc/model-menu) for lightweight model selection.
- **End-user chat experience**: Use [AI chat](/arc/ai-chat) for customer-facing conversations rather than a configuration-and-sandbox workbench.
- **Multi-agent delegation or branching flows**: Use [Agent orchestrator](/arc/agent-orchestrator) or [Workflow canvas](/arc/workflow-canvas) when coordinating multiple agents or graph nodes.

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

<AgentBuilder Class="max-w-6xl" />
```

### C#

```csharp
using AwA.Arc.Blocks;

new AgentBuilder
{
    Class = "max-w-6xl",
}
```

### Anatomy

- **Header bar**: Shows the sliders icon, `"Agent builder"` title, status badge (`Published`, `Draft changes`, or `Unpublished`), and a `Publish` button that commits the current configuration and updates the saved snapshot.
- **Configuration pane (left)**:
  - **Identity & model**: `Agent name` `Input`, `Model` `Select` populated from `AiModelCatalog.DefaultModels` (showing provider and context window), and a one-line `Description` `Input`.
  - **System instructions**: Multi-line `Textarea` (`Rows = 4`) paired with a live `est. tokens` counter calculated via `AiModelCatalog.EstimateTokens`.
  - **Tools**: Two-column grid of tool rows (`Knowledge Search`, `Ticket Lookup`, `Status Page API`, `Refund Trigger`), each with a `Switch` and an active count heading (`3/4 enabled`).
  - **Knowledge sources**: File list showing chunk counts, `Indexed` / `Indexing` badges, an inline `Finish` action for pending items, and an `Add source` button to append new markdown sources.
- **Live test sandbox (right)**: Shows the selected model's short name, a `Reset chat` action, user/agent message bubbles, and a prompt `Input` with `OnSubmit` support plus a `Test` button.
- **Dirty save bar**: Appears at the bottom whenever edits deviate from the saved snapshot, offering `Discard` (restores name, description, and instructions) and `Save draft`.

### Design tokens

Tokens referenced by this block and `AwAUI.Arc.Blocks.Ai`:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-warning`

## Motion

- Configuration and message cards inherit `.arc-ai-card` color and border transitions (`160ms var(--ease-arc-standard)`), while embedded `Switch` and `Select` primitives follow theme motion springs.
- Editing fields smoothly reveals the conditional bottom save bar and updates the header status badge.
- Honors `ArcThemeManager.MotionLevel`: **Reduced** simplifies transitions to `120ms` opacity fades without transforms, and **Off** snaps all UI updates immediately.

## Accessibility and keyboard

- Every tool toggle uses an Arc `Switch` primitive with keyboard focus rings, and all buttons (`Publish`, `Add source`, `Finish`, `Reset chat`, `Test`, `Discard`, `Save draft`) remain reachable in logical DOM order.
- A `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces finished indexing, generated test replies, publishing, saving drafts, and discarding changes.
- Status badges pair semantic colors with a dot indicator and clear text (`Published`, `Draft changes`, `Indexed`, `Indexing`).

| Keys | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Navigates through `Publish`, name/model/description/instructions fields, tool switches, knowledge actions, sandbox prompt input, `Test`, and the dirty save bar. |
| `Space` | Toggles the focused tool `Switch` or activates the focused button. |
| `Enter` in the sandbox input | Submits the test prompt immediately via `OnSubmit`. |
| `ArrowUp` / `ArrowDown` in `Model` | Navigates options inside the Arc `Select` dropdown. |

## API reference

Public properties on `AgentBuilder` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Agent gallery](/arc/agent-gallery): A browsable gallery of ready-made agents with category filters, highlighted search, and installable detail views.
- [Prompt studio](/arc/prompt-studio): Prompt authoring and testing workspace for iterating on system prompts and variables.
- [Eval suite](/arc/eval-suite): Side-by-side and word-diff evaluation suite for comparing baseline and candidate prompt versions.
- [Knowledge base](/arc/knowledge-base): Manage uploaded documents, watch staged indexing, and preview retrieval matches.
- [Model picker](/arc/model-picker): Choose and compare AI models by context window, latency, and pricing.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Agents/AgentBuilder.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
