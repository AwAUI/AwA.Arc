---
title: "AI search bar"
summary: "A search field that places a synthesized plain-language overview with interactive numbered citations and source cards above classic workspace search results."
---

<Demo name="AI search bar" />

## When to use

`AiSearchBar` augments traditional document search with an instant AI overview at the top. Users type a query in `SearchField` or click a suggested question pill, read a concise synthesized answer containing clickable `[1]` and `[2]` citation pills linked to source cards, explore follow-up questions, and scan the filtered **Classic results** list below.

- **Internal handbooks and help centers**: answer policy or technical how-to questions immediately in plain language while keeping the underlying docs one click away.
- **Workspace & runbook search**: surface exact retry, SLA, or serialization guidance above matching Markdown files and API docs.
- **Source-linked search experiences**: let users click either a citation pill in the overview or a source card beneath it to inspect where a claim originates.

## When not to use

- **Multi-turn back-and-forth conversations**: use [AI chat](/arc/ai-chat) when follow-up turns need full conversational history.
- **Deep single-question article responses**: use [AI answer](/arc/ai-answer) when you want collapsible reasoning, code blocks, and claim-by-claim sections without a classic search result list.
- **Plain keyword or filter-only search**: use [Search field](/arc/search-field), [Expanding search](/arc/expanding-search), or [Search results](/arc/search-results) when no AI overview is needed.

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

<div class="mx-auto max-w-3xl">
    <AiSearchBar Class="shadow-raised" />
</div>
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var searchBar = new AiSearchBar
{
    Class = "max-w-3xl",
};

// Or instantiate AOT-safely via BlockRegistry:
var fromRegistry = BlockRegistry.Create("AiSearchBar");
```

## Anatomy and states

### Built-in workflow and interactive state

- **Header bar**: renders the search glyph, `"AI search bar"` title, and subtitle.
- **`SearchField` & suggestion pills**: provides a search input with `ShortcutHint = "⌘K"` and three quick-query pills (for example `"How do webhook retries handle 503 responses?"`, `"What is the enterprise SLA credit threshold?"`, `"How do I register AOT JSON envelopes?"`).
- **AI overview panel**: dynamically resolves the synthesized lead/tail sentence, clickable `AiBlockParts.CitationPill` buttons (`1`, `2`), source cards (up to 2 in a 2-column grid whose active state stays synchronized with the citation pills), and context-specific follow-up question pills across built-in topics (webhook retries, signature verification, dead-letter replay, SLA credits, and AOT JSON envelopes) or top matched classic results for custom queries. Selecting a suggestion or follow-up resets the active citation focus to `1`.
- **Classic results list**: filters `ClassicResult` rows by matching query terms of 3+ characters against titles and snippets (falling back to all results when no narrow match is found), highlighting matched query terms inline with `AiBlockParts.HighlightMatches`. Each row is a selectable button displaying title, monospace path, snippet, and category `Badge`; clicking a row displays a `"Viewing: <Title> (<Path>)"` banner above the list.

### Composition and shell properties

`AiSearchBar` wraps `BlockParts.Shell("arc-block-ai-search-bar", Class, Rest, ...)`: `Class` merges Tailwind/Arc utility classes onto the card root, and `Rest` forwards unmatched attributes.

### Design tokens

Tokens referenced by this block and `AwA.Arc.Blocks.Ai`:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-foreground`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- Source cards use `.arc-ai-card` (`160ms` border, background, and shadow transitions); citation pills use `.arc-ai-cite` (`140ms` background, color, and border transitions); suggestion and follow-up pills use `.arc-block-pill` (`150ms`).
- Honors `ArcThemeManager.MotionLevel`: **Full** plays standard transitions, **Reduced** falls back to `120ms` opacity fades without transforms, and **Off** snaps immediately.

## Accessibility and keyboard

- **Live status announcements**: renders `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) to announce selected suggestion queries (`"Searched: ..."`), follow-up selections (`"Asked follow-up: ..."`), and opened classic result rows (`"Opened <Title> (<Path>)."`).
- **Pressed state**: suggestion pills, follow-up pills, `AiBlockParts.CitationPill` triggers, and classic result rows expose `type="button"` and `aria-pressed="true|false"`; decorative glyphs carry `aria-hidden="true"`.
- **Keyboard flow**: `Tab` moves across `SearchField`, suggestion pills, inline citation pills, source cards, follow-up pills, and classic result rows; `Enter` or `Space` activates any focused pill, source card, or result row.

## Responsive behavior

- Source cards switch from a single column to a 2-column grid at `640px` (`grid-cols-1 sm:grid-cols-2`).
- Suggestion pills, follow-up pills, and classic result rows wrap cleanly using `flex-wrap` and `truncate` on long source titles and paths.

## API reference

Public properties and callbacks on `AiSearchBar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [AI answer](/arc/ai-answer): Full article-style single-question answer with collapsible reasoning and code blocks.
- [Search field](/arc/search-field): Standalone search input primitive without AI answer synthesis.
- [Expanding search](/arc/expanding-search): Compact toolbar search button that expands on activation.
- [Search results](/arc/search-results): Traditional search results layout with filters and result cards.
- [AI chat](/arc/ai-chat): Multi-turn assistant thread when follow-ups require a full conversation.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/AiSearchBar.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
