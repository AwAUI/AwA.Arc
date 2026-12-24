---
title: "AI inline edit"
summary: "Edit a passage with AI in place: enter an instruction or pick a preset, inspect word-level deletions and insertions inline via WordDiff, and accept or reject changes individually or all at once."
---

<Demo name="AI inline edit" />

## When to use

`AiInlineEdit` keeps writers in their paragraph while refining wording with AI. Users enter a custom rewrite instruction or choose a quick preset (`Shorter`, `Clearer`, `Formal`), inspect the proposed rewrite rendered inline as struck-through deletions and tinted insertions powered by `WordDiff`, and decide each hunk individually or apply/reject the entire edit at once.

- **Docs, emails, and release notes**: let authors tighten, clarify, or formalize prose without losing sight of the surrounding context.
- **Human-in-the-loop editorial review**: require explicit approval on every changed phrase before committing a rewrite to the base passage.
- **Before/after diff inspection**: visualize exact word-level additions and removals rather than silently overwriting text.

## When not to use

- **Drafting new prompts from scratch**: use [AI composer](/arc/ai-composer) or [AI chat](/arc/ai-chat) when there is no existing passage to diff against.
- **Multi-paragraph document review alongside Q&A**: use [AI side panel](/arc/ai-side-panel) when an assistant reads a full multi-section page and proposes edits beside it.
- **Non-AI single-field inline renaming**: use [Inline edit](/arc/inline-edit) for simple click-to-edit labels or titles.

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
    <AiInlineEdit Class="shadow-raised" />
</div>
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var inlineEdit = new AiInlineEdit
{
    Class = "max-w-3xl",
};

// Or instantiate AOT-safely via BlockRegistry:
var fromRegistry = BlockRegistry.Create("AiInlineEdit");
```

## Anatomy and states

### Built-in workflow and interactive state

- **Header bar**: displays the pen-line glyph, `"AI inline edit"` title, subtitle, and a live diff badge (`"+<N> / -<M> words"`) that switches to a success variant once zero pending hunks remain.
- **Instruction input and presets**: pairs an `Input` (`Placeholder="Describe how to edit this passage..."`) and **Rewrite** button (which synthesizes an instruction-aware rewrite for `bullet`/`list`, `short`/`concise`/`brief`, `formal`/`executive`, `casual`/`friendly`, or custom wording) with three quick presets (`Shorter`, `Clearer`, `Formal`). If any hunks have already been reviewed, applying a preset or **Rewrite** carries accepted edits into the base passage (while keeping rejected or undecided hunks at their original text) before computing the new diff and clearing hunk decisions.
- **Inline `WordDiff` passage**: groups consecutive delete/insert segments from `WordDiff.Compute(before, after)` into reviewable hunks, styling deletions with `.arc-ai-diff-del` (danger-subtle + line-through) and insertions with `.arc-ai-diff-ins` (success-subtle + medium weight). Accepted hunks resolve to their inserted text; rejected hunks revert inline to the original text.
- **Bulk and per-hunk controls**: shows a `"Changes · <pending> pending of <total>"` section header with **Reject all** and **Accept all** buttons that apply only to remaining undecided hunks (preserving explicit per-hunk choices already made), followed by individual hunk rows showing deleted → inserted fragments and **Reject** / **Accept** buttons (replaced by an **Accepted** / **Rejected** `Badge` once decided).

### Composition and shell properties

`AiInlineEdit` wraps `BlockParts.Shell("arc-block-ai-inline-edit", Class, Rest, ...)`: `Class` merges Tailwind/Arc utility classes onto the card root, and `Rest` forwards unmatched attributes.

### Design tokens

Tokens referenced by this block and `AwA.Arc.Blocks.Ai`:

`--arc-accent`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-danger`, `--arc-danger-subtle`, `--arc-foreground`, `--arc-success`, `--arc-success-subtle`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- Preset pills use `.arc-block-pill` `150ms` transitions; `.arc-ai-diff-del` applies `text-decoration: line-through` cleanly so removals never rely on color alone.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays standard transitions, **Reduced** uses `120ms` opacity fades without transforms, and **Off** snaps immediately.

## Accessibility and keyboard

- **Live status announcements**: renders `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) to announce generated preset rewrites (`"Generated “…” rewrite."`), **Reject all** (`"Rejected remaining edits."`), and **Accept all** (`"Accepted remaining inline edits."`) updates.
- **Non-color diff distinction**: deleted words carry both `line-through` styling and danger-subtle backgrounds; inserted words carry `font-medium` and success-subtle backgrounds, plus explicit **Accepted** / **Rejected** text badges per hunk.
- **Keyboard flow**: `Tab` moves through the instruction `Input`, **Rewrite**, preset pills (`aria-pressed="true|false"`), **Reject all**, **Accept all**, and each hunk's **Reject** / **Accept** buttons.

## Responsive behavior

- The instruction bar, preset pills, bulk action header, and individual hunk diff rows all use `flex-wrap` so long phrases and action buttons wrap gracefully on narrow viewports.
- The inline passage card sets `whitespace-pre-wrap` so paragraphs flow naturally across any column width.

## API reference

Public properties and callbacks on `AiInlineEdit`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [AI side panel](/arc/ai-side-panel): Assistant docked beside a multi-paragraph document with page Q&A and apply/undo edit cards.
- [AI composer](/arc/ai-composer): Prompt input box for authoring new requests with tokens, attachments, and model controls.
- [Prompt studio](/arc/prompt-studio): Side-by-side prompt version comparison using word-level diffs and test runs.
- [Inline edit](/arc/inline-edit): Lightweight click-to-edit primitive for single titles or table values without AI diffs.
- [Diff editor](/arc/diff-editor): Dedicated code/text side-by-side diff viewer.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/AiInlineEdit.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
