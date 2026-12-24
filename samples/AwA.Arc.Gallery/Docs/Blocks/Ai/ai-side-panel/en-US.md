---
title: "AI side panel"
summary: "A split document reader beside an AI assistant side panel: select paragraphs for context, ask page questions, review proposed edits as word diffs, and apply, discard, or undo changes."
---

<Demo name="AI side panel" />

## When to use

`AiSidePanel` pairs a multi-paragraph document reader on the left with a tabbed AI assistant panel on the right (`Proposed edits` and `Ask page`). Readers click any paragraph to set context, ask questions scoped to that selection, review proposed word-level rewrites rendered via `AiBlockParts.RenderWordDiffInline`, and explicitly **Apply**, **Discard**, or **Undo** edits with a confirmation pill beneath the document.

- **Specification and policy review**: read a security or product document alongside AI-suggested clarity edits and apply changes only after inspecting the word diff.
- **Contextual passage Q&A**: click any paragraph (`Paragraph 1`–`Paragraph 3`) to focus questions on that section via the `Ask page` tab.
- **Reversible human-controlled editing**: keep an inline **Undo** pill directly beneath the document and in the edit card after applying a rewrite so every change stays reversible.

## When not to use

- **Standalone multi-turn chat without a document**: use [AI chat](/arc/ai-chat) when there is no document pane beside the assistant.
- **Single-paragraph inline rewriting**: use [AI inline edit](/arc/ai-inline-edit) when edits happen directly inside one passage without a separate side panel.
- **Prompt template engineering and version testing**: use [Prompt studio](/arc/prompt-studio) when authoring and testing prompt variables rather than editing a document.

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

<div class="mx-auto max-w-5xl">
    <AiSidePanel Class="shadow-raised" />
</div>
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var sidePanel = new AiSidePanel
{
    Class = "max-w-5xl",
};

// Or instantiate AOT-safely via BlockRegistry:
var fromRegistry = BlockRegistry.Create("AiSidePanel");
```

## Anatomy and states

### Built-in workflow and interactive state

- **Header bar**: displays the panel-right glyph, `"AI side panel"` title, and subtitle.
- **Document reader pane (`lg:col-span-3`)**: renders the document heading (`"Security & Data Residency Overview"`) and selectable paragraph buttons (`Paragraph 1`, `Paragraph 2`, `Paragraph 3`) showing `Selected` or `Updated` status badges, plus an inline green **Undo** pill whenever an edit has been applied.
- **Assistant side panel (`lg:col-span-2`)**: organizes two `Tabs` views:
  - **`Proposed edits`**: displays a proposal card (`"Clarify region migration (P2)"`) with `AiBlockParts.RenderWordDiffInline` highlighting deletions (`.arc-ai-diff-del`) and insertions (`.arc-ai-diff-ins`), **Discard** / **Apply** buttons, an **Undo** state after applying, and a **Restore suggestion** fallback when discarded.
  - **`Ask page`**: shows the assistant's grounded reply card and an `Input` (`Placeholder="Ask about Paragraph <N>..."`, `OnSubmit`) paired with an **Ask** button.

### Composition and shell properties

`AiSidePanel` wraps `BlockParts.Shell("arc-block-ai-side-panel", Class, Rest, ...)`: `Class` merges Tailwind/Arc utility classes onto the card root, and `Rest` forwards unmatched attributes.

### Design tokens

Tokens referenced by this block and `AwA.Arc.Blocks.Ai`:

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-danger`, `--arc-danger-subtle`, `--arc-foreground`, `--arc-success`, `--arc-success-subtle`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- Paragraph cards use `.arc-ai-card` (`160ms` border, background, and shadow transitions); word-diff deletions and insertions stay visually distinct via strike-through and font weight.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays standard transitions, **Reduced** falls back to `120ms` opacity fades without transforms, and **Off** snaps immediately.

## Accessibility and keyboard

- **Live status announcements**: renders `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) to announce applied edits (`"Applied edit to Paragraph 2."`), undo (`"Undid change to Paragraph 2."`), discards (`"Discarded proposed edit."`), and Q&A replies (`"Assistant answered document question."`).
- **Semantic controls**: paragraph selectors use `<button type="button">` elements; `Tabs` handles tab selection with `aria-selected`; decorative icons carry `aria-hidden="true"`.
- **Keyboard flow**: `Tab` moves across document paragraphs, the **Undo** pill, `TabsTrigger` headers, **Discard** / **Apply** buttons, and the `Ask page` input; `Enter` submits questions in the `Input`.

## Responsive behavior

- Uses a `grid-cols-1 lg:grid-cols-5` split layout: below `1024px` (`lg`), the document reader stacks cleanly above the assistant side panel with a horizontal divider; at `lg` and wider, they sit side by side (`3:2` column split).

## API reference

Public properties and callbacks on `AiSidePanel`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [AI inline edit](/arc/ai-inline-edit): Rewrite a single passage in place with per-hunk word-diff accept/reject buttons.
- [AI chat](/arc/ai-chat): Full multi-turn conversation surface without a side-by-side document reader.
- [AI composer](/arc/ai-composer): Standalone prompt box with slash tokens, mentions, and attachments.
- [Prompt studio](/arc/prompt-studio): Side-by-side prompt template editor with version diffing and variable test runs.
- [Document extraction](/arc/document-extraction): Side-by-side document span inspector paired with a typed extraction form.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/AiSidePanel.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
