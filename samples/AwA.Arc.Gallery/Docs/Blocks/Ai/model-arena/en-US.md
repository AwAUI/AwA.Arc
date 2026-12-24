---
title: "Model arena"
summary: "Blind A/B model comparison block with side-by-side outputs, TTFT, throughput and cost metrics, vote-to-reveal identities, and live ELO standings."
---

<Demo name="Model arena" />

## When to use

`ModelArena` answers "which model produces the better answer for our workload?" using human preference rather than synthetic benchmarks. One prompt is evaluated by two anonymous candidates side by side with time-to-first-token (TTFT), generation speed, and per-response cost, and model identities stay hidden until the reviewer casts a vote.

- **Evaluating a new provider or checkpoint**: run real engineering, support, or SQL prompts side by side so reviewers judge output quality without brand bias.
- **Comparing speed and cost alongside answer quality**: inspect TTFT (`ms`), throughput (`tok/s`), and estimated cost (`$0.0000`) directly beneath each candidate response.
- **Tracking team-wide model preference**: each vote updates live win rates and ELO standings (`#1`–`#4`) across `Claude Sonnet 4.5`, `GPT-5.2`, `Claude Opus 4.5`, and `Gemini 2.5 Pro`.
- **Interactive product showcases and eval playgrounds**: cycle through built-in rounds or edit the prompt input inline to demonstrate blind A/B evaluation workflows.

## When not to use

- **Single-assistant multi-turn conversation**: use [AI chat](/arc/ai-chat), which manages a conversational thread, reasoning blocks, and follow-up turns.
- **Automated batch evaluation across large test suites**: use [Eval suite](/arc/eval-suite) when scoring many cases programmatically against assertions or rubrics.
- **Choosing a default model and effort tier in settings or toolbars**: use [Model picker](/arc/model-picker) or [Model menu](/arc/model-menu).
- **Iterating on a prompt template and comparing version diffs**: use [Prompt studio](/arc/prompt-studio), which focuses on `{{variable}}` templates, saved test cases, and version baselines.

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

<div class="mx-auto w-full max-w-4xl">
    <ModelArena Class="shadow-raised" />
</div>
```

### Programmatic C# usage

```csharp
var arena = new ModelArena
{
    Class = "mx-auto w-full max-w-4xl",
    Rest = new AttributeDictionary
    {
        ["aria-label"] = "Blind model comparison arena",
    },
};
```

## Anatomy and states

### Layout and battle workflow

1. **Header bar**: renders the `Trophy` icon tile, `"Model arena"` title, explanatory subtitle, and a `"Next battle"` secondary button (`RefreshCw` icon) that cycles built-in rounds, updates the prompt input, and restores any previously cast vote for that prompt (or clears reveal state for unvoted rounds).
2. **Prompt bar**: pairs a `ControlSize.Small` `Input` with a `"Run battle"` primary button. Submitting a new non-empty prompt pairs two models from the candidate pool (`Claude Sonnet 4.5`, `GPT-5.2`, `Gemini 2.5 Pro`, `Claude Opus 4.5`) and starts a fresh blind battle; re-submitting the already active prompt keeps the existing vote locked to prevent duplicate ELO adjustments.
3. **Dual competitor cards**: a `grid-cols-1 md:grid-cols-2` layout displays `Model A` and `Model B` side by side. Before a vote, cards show `"Model A"` / `"Model B"` and `"Anonymous"` badges; after a vote, the real model name, provider badge (`ShowDot = true`), and winning `border-success bg-success-subtle/20` highlight appear.
4. **Telemetry footer**: each competitor card ends with a tabular-nums footer showing `TTFT <ms> ms`, `<tok/s> tok/s`, and `$<cost>`.
5. **Vote strip**: offers four buttons—`"A is better"`, `"B is better"`, `"Tie"`, and `"Both bad"`—that disable once a vote is cast for the current round and update the live standings.
6. **Live ELO standings**: ranks competitors by `Elo` descending with `#rank`, model name, rounded win percentage, and `ELO` badge (`BadgeVariant.Secondary` for `#1`).

### Interaction states

- **Blind (pre-vote)**: model identities and provider badges are masked as `"Model A"`, `"Model B"`, and `"Anonymous"`; all four vote buttons are enabled.
- **Revealed (post-vote)**: casting any vote records the choice per prompt (`_votedByPrompt`), reveals both model names and provider badges, highlights the winning card (`A` or `B`) with `border-success`, increments match counts, adjusts ELO (`+8` / `-6` on decisive wins), and locks vote buttons for that prompt until a new prompt is run via `"Run battle"` or an unvoted round is selected via `"Next battle"`.

### Composition and shell properties

`ModelArena` wraps its content in `BlockParts.Shell` (`data-slot="arc-block-model-arena"`). `Class` merges Tailwind/Arc utility classes onto the root container via `BlockParts.Cn`, and `Rest` forwards unmatched attributes (such as `id`, `data-*`, or `aria-label`) to the root element.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-foreground`, `--arc-success`, `--arc-success-subtle`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- Competitor cards apply `.arc-ai-card`, transitioning `border-color`, `background-color`, and `box-shadow` over `160ms` using `--ease-arc-standard` when revealing a winning card.
- Honors `ArcThemeManager.MotionLevel`: **Full** animates card state transitions, **Reduced** falls back to `120ms` opacity-only transitions with spatial transforms removed (`[data-arc-motion=reduced]`), and **Off** disables transitions immediately (`[data-arc-motion=off]`).

## Accessibility and keyboard

- **Live status announcements**: embeds a `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) that announces vote outcomes with revealed model names and round transitions when clicking `"Next battle"`.
- **Keyboard navigation**: `Tab` moves sequentially through `"Next battle"`, the prompt `Input`, `"Run battle"`, and the four vote buttons; `Enter` or `Space` activates buttons with `focus-visible:ring-2` focus indicators.
- **Non-color state cues**: blind vs. revealed state, winning badges (`BadgeVariant.Success`), and `Disabled` vote buttons communicate state through explicit text labels in addition to border and surface tints.

## API reference

Public properties on `ModelArena`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Model picker](/arc/model-picker): Choose a model and its reasoning effort from a trigger pill, structured menu, and cost/latency summary.
- [Prompt studio](/arc/prompt-studio): Edit parameterized prompt templates with `{{variable}}` chips, run saved test cases, and compare version baselines.
- [Eval suite](/arc/eval-suite): Score prompts and models systematically across structured evaluation cases.
- [AI chat](/arc/ai-chat): Full multi-turn assistant chat interface with streamed responses, reasoning blocks, and citations.
- [Research run](/arc/research-run): Multi-stage deep-research workflow with plan checklist, source notes, and linked citations.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/ModelArena.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
