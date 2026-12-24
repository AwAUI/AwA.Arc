---
title: "AI chat"
summary: "A full assistant chat surface with a thread switcher, model and reasoning-effort selector pill, collapsible reasoning, tool chips, numbered citations, message feedback/copy actions, and a bottom message input."
---

<Demo name="AI chat" />

## When to use

`AiChat` provides a complete multi-turn assistant surface in one block: a header with a `ModelPill` selector and **New chat** action, an inline `ModelMenu` drawer for switching models and reasoning effort, thread switcher pills across active conversations, a message stream featuring collapsible reasoning disclosures, tool badges, citation pills, copy/vote message actions, and a bottom message composer bar.

- **Primary product assistant**: embed a ready-to-use multi-turn workspace copilot inside a page, panel, or modal.
- **Multi-thread engineering or ops workflows**: let users switch cleanly between distinct conversations (for example `"AOT trim audit"` and `"Release notes v4.18"`) or spin up a fresh session with one click.
- **Transparent tool & reasoning inspection**: allow users to expand `"Thought for 1.8s"` reasoning blocks, see executed tool chips (`search_code`, `inspect_csproj`), and verify numbered citation badges (`[1] AwAUIJsonContext.cs:42`).
- **Response quality feedback**: capture inline thumbs-up / thumbs-down votes and one-click `CopyButton` copies per assistant message.

## When not to use

- **Standalone prompt input without a thread**: use [AI composer](/arc/ai-composer) when you only need the rich prompt box with slash/mention tokens and attachments.
- **Single-question article answer**: use [AI answer](/arc/ai-answer) when one deep question deserves source cards and claim-level citation highlighting rather than a chat thread.
- **Human-to-human messaging**: use [Chat thread](/arc/chat-thread) or [Support conversation](/arc/support-conversation) for team or customer-support chats.
- **Dedicated model selection settings**: use [Model picker](/arc/model-picker) on settings pages where users configure defaults outside a chat.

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
    <AiChat Class="shadow-raised" />
</div>
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var chat = new AiChat
{
    Class = "max-w-4xl",
};

// Or instantiate AOT-safely via BlockRegistry:
var fromRegistry = BlockRegistry.Create("AiChat");
```

## Anatomy and states

### Built-in workflow and interactive state

- **Header bar**: renders the message icon, `"AI chat"` title, dynamic subtitle (`"<Session Title> · <N> messages"`), a `ModelPill` showing the active model and `AiModelEffort`, and a **New chat** button.
- **Inline model menu**: toggling `ModelPill` opens `ModelMenu` directly beneath the header so users can switch between models in `AiModelCatalog.DefaultModels` and adjust `AiModelEffort` (`Low`, `Medium`, `High`).
- **Thread switcher**: lists `BlockParts.PillButton` tabs for each `ChatSession` and creates new sessions on **New chat**.
- **Message thread**: right-aligns user prompts in accent-subtle bubbles and renders assistant replies in raised cards containing an optional collapsible reasoning toggle (`"Thought for 1.8s"` / `"Hide reasoning"`), tool execution `Badge` chips, `whitespace-pre-wrap` response text, numbered citation badges, and an action row (`CopyButton`, thumbs up, thumbs down).
- **Bottom composer**: pairs a `SearchField`-free `Input` (`Placeholder="Message <Model>..."`, `OnSubmit` wired to send) with a **Send** primary `Button` that appends both the user turn and a grounded assistant reply referencing the active model and effort.

### Composition and shell properties

`AiChat` wraps `BlockParts.Shell("arc-block-ai-chat", Class, Rest, ...)`: `Class` merges Tailwind/Arc utility classes onto the card root, and `Rest` forwards unmatched attributes.

### Design tokens

Tokens referenced by this block and `AwA.Arc.Blocks.Ai`:

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- Thread pills and model selection pills inherit `.arc-block-pill` `150ms` color/background transitions; the block shell follows `.arc-block-card` transition tokens.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays standard transitions, **Reduced** falls back to `120ms` opacity fades without transforms, and **Off** disables transitions immediately.

## Accessibility and keyboard

- **Live status announcements**: renders `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) to announce thread creation (`"Created new chat thread."`), model switches (`"Switched chat model to ..."`), and new replies (`"Assistant replied."`).
- **Button semantics and pressed state**: thread pills expose `aria-pressed="true|false"` and `type="button"`; reasoning toggles use native `<button type="button">` elements; decorative glyphs carry `aria-hidden="true"`.
- **Keyboard flow**: `Tab` navigates the `ModelPill`, **New chat** button, thread pills, per-message reasoning toggles and action buttons, and the bottom message `Input` / **Send** button; pressing `Enter` in the input submits the message.

## Responsive behavior

- Top header controls, thread switcher pills, tool chips, and citation badges all use `flex-wrap` so narrow viewports wrap cleanly without horizontal clipping.
- User bubbles are capped at `max-w-[85%]` and assistant cards at `max-w-[92%]` inside a `min-h-[280px]` thread container.

## API reference

Public properties and callbacks on `AiChat`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [AI composer](/arc/ai-composer): Rich prompt input with slash commands, `@` mentions, attachment chips, tool toggles, and send/stop states.
- [AI answer](/arc/ai-answer): Single-question article layout with source cards and interactive claim-citation highlighting.
- [Model picker](/arc/model-picker): Standalone model and reasoning effort selector with provider breakdown and cost summary.
- [Chat thread](/arc/chat-thread): Human-to-human messaging thread without AI reasoning or model controls.
- [Agent memory](/arc/agent-memory): Manage persistent facts remembered across assistant sessions.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/AiChat.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
