---
title: "AI answer"
summary: "A page that answers one question like an article: collapsible reasoning, interactive source cards, structured claims with numbered citations that highlight supporting sources, code snippets, helpfulness actions, related questions, and a follow-up box."
---

<Demo name="AI answer" />

## When to use

`AiAnswer` presents a single-question response as a structured, verifiable article rather than a chat bubble. It opens with the question title and a collapsible reasoning summary, displays numbered source cards, renders sectioned claims with inline citation pills that cross-highlight the corresponding source card, includes a copyable `CodeBlock`, and closes with helpfulness feedback, clickable related questions, and a follow-up input bar.

- **Research and documentation search**: turn a complex technical question into a grounded summary with numbered source cards users can inspect side by side.
- **Knowledge base and help center Q&A**: give each question a clear heading, structured findings, and code examples that read like a reference page.
- **Verifiable engineering answers**: click any inline citation pill `[1]` or source card to highlight both the card and the claim it supports.
- **Guided exploration**: let readers pivot immediately via clickable related-question chips or submit a custom follow-up question in place.

## When not to use

- **Back-and-forth multi-turn dialogue**: use [AI chat](/arc/ai-chat) when users need thread history, branch switching, and message-by-message replies.
- **Prompt input only**: use [AI composer](/arc/ai-composer) when you only need a rich prompt box.
- **Static Markdown rendering without citations or feedback**: use [Markdown](/arc/markdown) or [Rich text viewer](/arc/rich-text-viewer).
- **Search box above classic link results**: use [AI search bar](/arc/ai-search-bar) when an overview sits above traditional search hits.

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

<div class="mx-auto max-w-4xl">
    <AiAnswer Class="shadow-raised" />
</div>
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var answer = new AiAnswer
{
    Class = "max-w-4xl",
};

// Or instantiate AOT-safely via BlockRegistry:
var fromRegistry = BlockRegistry.Create("AiAnswer");
```

## Anatomy and states

### Built-in workflow and interactive state

- **Header bar**: shows the book glyph, `"AI answer"` title, subtitle, and a dynamic citation count badge (`"3 citations"` for built-in topics, `"2 citations"` for custom follow-ups).
- **Question and reasoning toggle**: renders the active question as a prominent headline above a full-width toggle button (`aria-expanded="true|false"`, e.g. `"Reasoned for 2.4s across 3 verified sources"`) that expands or collapses the topic's numbered reasoning steps.
- **Source cards grid**: displays numbered source cards (title, domain, and excerpt) in a responsive 1-to-3 column grid (`grid-cols-1 md:grid-cols-3`); clicking a card toggles its active citation highlight. Built-in topics cover Tailwind build-time compilation (`AwAUIJsonContext.cs`), custom AOT Tailwind themes (`CustomTheme.csproj`), Minimal API trimming (`EnvelopeFilter.cs`), and `.NET 10` vs `.NET 11` startup latency (`BenchmarkSummary.txt`), while arbitrary follow-up questions synthesize a 2-source response (`FollowUpNote.cs`).
- **Claims and citation pills**: renders structured headings and sentences paired with `AiBlockParts.CitationPill` buttons (`[1]`, `[2]`, `[3]`); activating a pill highlights both the supporting claim container and its matching source card.
- **Code block and action bar**: embeds the active payload's `CodeBlock`, a `CopyButton` (`"Copy answer"`), **Helpful** / thumbs-down feedback buttons with exclusive toggle state, and dynamic model attribution (`"Sonnet 4.5 · Grounded in N sources"`).
- **Related questions and follow-up bar**: lists clickable follow-up chips that load the corresponding answer, reset citation focus to `[1]`, and clear prior feedback, plus a bottom `Input` (`OnSubmit`) paired with an **Ask** button.

### Composition and shell properties

`AiAnswer` wraps `BlockParts.Shell("arc-block-ai-answer", Class, Rest, ...)`: `Class` merges Tailwind/Arc utility classes onto the card root, and `Rest` forwards unmatched attributes.

### Design tokens

Tokens referenced by this block and `AwA.Arc.Blocks.Ai`:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-shadow-resting`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- Source cards use `.arc-ai-card` (`160ms` border, background, and shadow transitions) and citation pills use `.arc-ai-cite` (`140ms` background, text, and border transitions).
- Claim rows smoothly transition border and background highlights (`transition-colors`) when a citation is toggled.
- Honors `ArcThemeManager.MotionLevel` (**Full**, **Reduced**, **Off**), snapping or reducing transitions when reduced motion is requested.

## Accessibility and keyboard

- **Live status announcements**: uses `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) to announce feedback selection (`"Marked answer helpful."`, `"Marked answer needs work."`) and question updates (`"Loaded follow-up question."`, `"Updated answer for follow-up question."`).
- **Expanded & pressed states**: the reasoning toggle exposes `type="button"` and `aria-expanded="true|false"`, and citation pills expose `type="button"` and `aria-pressed="true|false"` so screen readers know which panels and sources are active.
- **Keyboard flow**: `Tab` moves through the reasoning toggle, source cards, citation pills, copy/feedback buttons, related-question chips, and the follow-up `Input` / **Ask** button; `Enter` submits the follow-up input.

## Responsive behavior

- Source cards adapt from a single-column stack on narrow screens to a 3-column grid at medium widths (`grid-cols-1 md:grid-cols-3`).
- The action bar uses `flex-wrap` so copy/feedback controls and model attribution stack cleanly on compact viewports without clipping.

## API reference

Public properties and callbacks on `AiAnswer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [AI chat](/arc/ai-chat): Full multi-turn conversation block with thread switcher, model picker, tool chips, and message actions.
- [AI search bar](/arc/ai-search-bar): Search input that places a cited plain-language overview above classic search results.
- [AI composer](/arc/ai-composer): Prompt box with slash commands, mentions, attachments, and send/stop toggle.
- [Research run](/arc/research-run): Multi-stage deep-research progress view from plan and sources to final cited report.
- [Markdown](/arc/markdown): Plain Markdown renderer when you do not need source cards or citation highlighting.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/AiAnswer.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
