---
title: "Research run"
summary: "Multi-stage deep-research workflow displaying a 5-stage Stepper, research plan checklist, interactive source cards with extracted notes, and a synthesized report with linked citations."
---

<Demo name="Research run" />

## When to use

`ResearchRun` visualizes a deep-research agent progressing from a multi-part question to a cited synthesis brief. A 5-stage `Stepper` (`Plan`, `Search`, `Read`, `Synthesize`, `Report`) coordinates the plan checklist and extracted notes on the left with a copyable report on the right whose numbered citation pills highlight their backing sources.

- **Deep-research and technical investigation portals**: display how an agent scopes queries, reads primary sources, extracts notes, and synthesizes findings.
- **Evidence-backed engineering or due-diligence briefs**: let reviewers click inline citation pills (`[1]`, `[2]`, `[3]`) in the report to spotlight the exact source card and extracted note.
- **Stage-by-stage walkthroughs and replays**: click any step in the `Stepper` or the header `"Stage: <Title>"` button to inspect how the plan checklist completes across stages.
- **Topic-scoped research dashboards**: customize `Topic` in the header subtitle while preserving the structured 5-stage research layout.

## When not to use

- **Quick single-question answers without a multi-stage plan**: use [AI answer](/arc/ai-answer), which focuses on source cards, reasoning summary, and a single cited response.
- **Tool-calling coding or terminal agents**: use [Agent run](/arc/agent-run) when the agent edits files, runs shell commands, or inspects tool inputs and results.
- **Coordinating multiple parallel agents**: use [Agent tasks](/arc/agent-tasks) or [Agent orchestrator](/arc/agent-orchestrator).
- **Plain keyword or semantic search results**: use [Search results](/arc/search-results).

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

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<div class="mx-auto w-full max-w-5xl">
    <ResearchRun Topic="Comparing NativeAOT cold-start latency and CSS compilation across .NET 11 portals" />
</div>
```

### Programmatic C# usage

```csharp
var research = new ResearchRun
{
    Topic = "Evaluating NativeAOT & compiled styling for full-stack .NET 11 design-system portals",
    Class = "mx-auto w-full max-w-5xl",
};
```

## Anatomy and states

### Workflow sections

`ResearchRun` wraps its content in `BlockParts.Shell` (`data-slot="arc-block-research-run"`) with a `BlockParts.HeaderBar` (`ArcIcons.BookOpen` icon tile, `"Research run"` title, `Topic` subtitle, and a secondary `"Stage: <Title>"` button that advances `_stageIndex`):

1. **5-stage `Stepper`**: renders `Plan` (`Scope queries`), `Search` (`Gather sources`), `Read` (`Extract facts`), `Synthesize` (`Cross-check`), and `Report` (`Cited brief`). Clicking any step sets `_stageIndex` directly via `OnStepClick`.
2. **Research plan checklist (`lg:col-span-2`, top)**: lists three investigative plan steps. Each row swaps between `ArcIcons.CircleCheck` (`text-success`) and `ArcIcons.Circle` (`text-muted`) depending on the active stage (`stage > i || stage == 4`).
3. **Sources & extracted notes (`lg:col-span-2`, bottom)**: renders interactive source buttons (`[1]`, `[2]`, `[3]`) showing the numbered badge, title, domain, `"Read"` `BadgeVariant.Success` status, and `"Note: ..."` summary. Clicking a source toggles `_focusedSource`.
4. **Synthesized research report (`lg:col-span-3`)**: displays a header noting `"Focused source [N]"` (or `"Click a citation to inspect source"`), a `CopyButton` (`"Copy brief"` / `"Copied"`), and report prose containing interactive `AiBlockParts.CitationPill` buttons (`1`, `2`, `3`) synchronized with `_focusedSource`.

### Cross-highlighting citations and sources

Clicking citation pill `1`, `2`, or `3` inside the report sets `_focusedSource` to that source number, lighting up both the citation pill (`bg-accent text-accent-foreground`) and the matching source card (`border-accent bg-accent-subtle/35 shadow-resting`). Clicking an already focused source card clears the focus.

### Composition and shell properties

`Class` merges Tailwind/Arc utility classes onto the outer `BlockParts.Shell` via `BlockParts.Cn`, and `Rest` forwards unmatched attributes to the root element.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-foreground`, `--arc-shadow-resting`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- Source cards apply `.arc-ai-card` (`160ms` `--ease-arc-standard` border, background, and shadow transitions) and citation pills apply `.arc-ai-cite` (`140ms` `--ease-arc-standard` color and border transitions) when focusing or hovering.
- Honors `ArcThemeManager.MotionLevel`: **Reduced** switches card transitions to `120ms` opacity-only changes, and **Off** disables `.arc-ai-card` and `.arc-ai-cite` transitions immediately.

## Accessibility and keyboard

- **Polite live announcements**: embeds a `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announcing stage switches (`"Viewing research stage: <Title>."`).
- **Semantic citation & source buttons**: both source cards and `AiBlockParts.CitationPill` controls render as `<button type="button">`, with citation pills exposing `aria-pressed="true|false"` for the focused source.
- **Keyboard flow**: `Tab` navigates the header stage button, `Stepper` steps, source cards, `CopyButton`, and inline citation pills; `Enter` or `Space` activates steps, toggles focused sources, or copies the synthesized brief.

## API reference

Public properties on `ResearchRun`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Topic` | `string` | `"Evaluating NativeAOT & compiled styling for full-stack .NET 11 design-system portals"` | Research question or investigation topic rendered as the header subtitle. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [AI answer](/arc/ai-answer): Single-question answer page with reasoning summary, source cards, and inline citations.
- [Agent run](/arc/agent-run): Execution trace for tool-calling agents editing files or running commands.
- [Agent tasks](/arc/agent-tasks): Multi-agent task board tracking parallel research or execution runs.
- [Source cards](/arc/source-cards): Standalone grid of cited web or document sources.
- [Stepper](/arc/stepper): Multi-step progress indicator primitive used at the top of `ResearchRun`.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/ResearchRun.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
