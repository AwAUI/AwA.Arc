---
title: "Agent memory"
summary: "A card that shows what an assistant remembers: filter by group, search, edit a sentence in place, forget with a few seconds to undo, file a just-noted memory and add one by hand."
---

<Demo name="Agent memory" />

## When to use

`AgentMemory` is the management card where users inspect, correct, and prune the persistent facts an assistant carries across sessions. It combines group filter pills with live item counts, keyword search with match highlighting, a "just noted from chat" capture banner that files new memories with one click, inline row editing, deletion with an undo banner, and a manual add bar.

- **Assistant personalization settings**: give users a transparent place to review the preferences, projects, people, and style rules that shape future replies.
- **Post-conversation trust check**: surface a newly captured memory at the top of the card so the user can explicitly file it into `Projects` or dismiss it before it persists.
- **Safe correction and pruning**: let users edit an inaccurate sentence in place or forget a memory without permanent accidental loss thanks to the immediate undo banner.
- **Curated workspace onboarding**: allow team leads to pre-seed project context, coding conventions, or stakeholder roles via the manual add form.

## When not to use

- **Full chronological activity logs**: a memory is a single concise fact; use [Timeline](/arc/timeline) or [Activity feed](/arc/activity-feed) for time-ordered event histories.
- **Long-form notes or multi-paragraph documentation**: use [Textarea](/arc/textarea) or [Rich text editor](/arc/rich-text-editor) when users author lengthy prose.
- **Non-memory workspace settings**: use [Switch](/arc/switch), [Select](/arc/select), or [Settings page](/arc/settings-page) for boolean preferences and configuration forms.
- **Multi-turn assistant conversations**: use [AI chat](/arc/ai-chat) when users need a full thread rather than a fact list.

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
    <AgentMemory Class="shadow-raised" />
</div>
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var memory = new AgentMemory
{
    Class = "max-w-3xl",
};

// Or instantiate AOT-safely via BlockRegistry:
var fromRegistry = BlockRegistry.Create("AgentMemory");
```

## Anatomy and states

### Built-in workflow and interactive state

- **Header bar**: displays the brain glyph, `"Agent memory"` title, subtitle, and a live badge tracking total stored memories.
- **Filter toolbar**: renders `BlockParts.PillButton` group filters (`All`, `Preferences`, `Projects`, `People`, `Style`) with per-group counts alongside a `SearchField` that filters both text and group names case-insensitively and highlights matching substrings.
- **Captured-memory banner**: shows a pending `"Just noted from chat"` banner with **File to Projects** and **Dismiss** actions; filing inserts the item at the top of the list and clears the banner.
- **Undo banner**: clicking the delete icon removes the memory from the active list and opens a warning-toned banner (`"Forgot memory: …"`) with an **Undo** button that restores the entry.
- **Memory rows and inline edit**: each row shows its group `Badge`, relative timestamp (`LearnedAt`), highlighted text, and **Edit** / **Delete** icon buttons; clicking edit switches the row into an `Input` draft with **Cancel** and **Save** actions.
- **Manual add bar**: pairs a group `Select` (`Preferences`, `Projects`, `People`, `Style`), a text `Input` supporting `Enter` submission, and a **Remember** primary `Button`.

### Composition and shell properties

`AgentMemory` wraps `BlockParts.Shell("arc-block-agent-memory", Class, Rest, ...)`: `Class` merges Tailwind/Arc utility classes onto the card root via `TailwindMerge.Cn`, and `Rest` forwards unmatched attributes (such as `aria-label` or `data-*`).

### Design tokens

Tokens referenced by this block and `AwA.Arc.Blocks.Ai`:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`, `--arc-warning`, `--arc-warning-subtle`

## Motion

- Filter pills apply `.arc-block-pill` transitions (`150ms` background, color, and border transitions) when switching between memory groups.
- The outer shell uses `.arc-block-card` transition tokens and responds to `ArcThemeManager.MotionLevel`: **Full** plays standard transitions, **Reduced** falls back to `120ms` opacity transitions without transforms, and **Off** disables transitions immediately.

## Accessibility and keyboard

- **Live status announcements**: renders `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) to announce filing (`"Filed new memory under Projects."`), updates (`"Updated memory."`), deletions (`"Memory forgotten. Undo available."`), restorations (`"Restored forgotten memory."`), and additions (`"Added new memory."`).
- **Pressed state and focus**: group filter pills set `type="button"` and `aria-pressed="true|false"` with `focus-visible:ring-2 focus-visible:ring-focus-ring`; decorative icons carry `aria-hidden="true"`.
- **Keyboard flow**: `Tab` moves across group filter pills, `SearchField`, captured-banner buttons, row edit/delete actions, and the manual add controls; `Enter` submits the add `Input`. Provide descriptive `aria-label` attributes on icon-only buttons if customizing row actions.

## Responsive behavior

- The header bar, filter pill strip + search field, captured banner actions, and manual add form all use `flex-wrap` so controls wrap cleanly in narrow columns or sidebars without horizontal overflow.
- Memory sentences wrap naturally (`leading-relaxed`) inside `min-w-0` containers so long text never clips the trailing edit/delete buttons.

## API reference

Public properties and callbacks on `AgentMemory`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [AI chat](/arc/ai-chat): Full multi-turn assistant surface with thread switching, model selector, reasoning, and message actions.
- [AI composer](/arc/ai-composer): Prompt composer with slash/mention token chips, attachment chips, tool toggles, and model effort picker.
- [AI answer](/arc/ai-answer): Article-style answer page with reasoning disclosure, interactive citation pills, and follow-up questions.
- [Model picker](/arc/model-picker): Compact model and reasoning effort selector with provider grouping and cost summary.
- [Timeline](/arc/timeline): Chronological activity stream when you need an audit trail rather than editable facts.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/AgentMemory.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
