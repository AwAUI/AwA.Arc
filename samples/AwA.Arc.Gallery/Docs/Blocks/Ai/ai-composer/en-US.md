---
title: "AI composer"
summary: "The prompt box of an AI app: quick slash-command and @-mention token chips, attachment upload chips, tool toggles, a model and reasoning-effort menu, a character counter, and a send button that turns into a stop button."
---

<Demo name="AI composer" />

## When to use

`AiComposer` is the rich prompt surface for AI applications. It pairs a multi-line `Textarea` with quick-insert `/command` and `@mention` token pills, removable active token chips, file attachment chips with animated upload completion and removal controls, tool toggles (`Web`, `Code`, `Files`), an inline `ModelPill` + `ModelMenu` picker for model and `AiModelEffort`, a live character counter bounded by `MaxCharacters`, and a **Send** / **Stop** action toggle that invokes `OnSend` and `OnSendWithTools`.

- **Chat and assistant footers**: drop a complete prompt composer below a thread or standalone workspace, wired to `OnSend` (prompt text) or `OnSendWithTools` (prompt text plus enabled tool names).
- **Structured command & context workflows**: let users toggle `/summarize`, `/code`, `/cite`, `@runbooks`, and `@metrics` tokens alongside freeform text.
- **Attachment-aware prompts**: display uploaded and in-progress file chips with inline **Finish** and remove buttons before sending.
- **Model & tool tuning inline**: expose tool toggles and reasoning effort (`Low`, `Medium`, `High`) right inside the prompt toolbar without navigating to settings.

## When not to use

- **Single-line text input or search**: use [Input](/arc/input) or [Search field](/arc/search-field) when multi-line editing, tokens, and tools are unnecessary.
- **Inline `@people` / `#channel` comment box**: use [Mention input](/arc/mention-input) for social or issue comment workflows.
- **Low-level tokenized text editor**: use [Token text editor](/arc/token-text-editor) when you need a bare tokenized editor rather than a full composer card.
- **Full conversation with message history**: use [AI chat](/arc/ai-chat) when you want both the message thread and the prompt box together.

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
    <AiComposer MaxCharacters="2000"
                OnSend="@HandlePromptSubmit"
                OnSendWithTools="@HandlePromptWithTools" />
</div>
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var composer = new AiComposer
{
    MaxCharacters = 4000,
    OnSend = prompt => Console.WriteLine($"Prompt submitted: {prompt}"),
    OnSendWithTools = (prompt, tools) =>
        Console.WriteLine($"Prompt: {prompt} | Tools: {string.Join(", ", tools)}"),
    Class = "max-w-3xl",
};

// Or instantiate AOT-safely via BlockRegistry:
var fromRegistry = BlockRegistry.Create("AiComposer");
```

## Anatomy and states

### Built-in workflow and interactive state

- **Quick tokens and active chips**: displays quick-insert pills (`/summarize`, `/code`, `/cite`, `@runbooks`, `@metrics`) and active removable token chips styled differently for slash commands (accent-subtle) versus `@` context mentions (muted surface).
- **Attachment chips**: renders uploaded files with file icons and sizes, plus in-progress files (`canary-latency.csv`, starting at `Uploading 64%`) whose upload timer advances `+18%` every `450ms` under **Full** motion (or completes immediately under **Reduced**/**Off** motion), with a manual **Finish** action and an **X** remove button; clicking **Attach** appends a new markdown attachment chip.
- **Prompt `Textarea`**: 3-row multi-line input constrained by `MaxLength = MaxCharacters` (`4000` by default).
- **Toolbar**: pairs `Web`, `Code`, `Files` pill toggles and an **Attach** ghost button on the left with `ModelPill`, a tabular-numeral character counter (`"<len> / <MaxCharacters>"`), and the **Send** / **Stop** toggle on the right.
- **Send / Stop & status banner**: clicking **Send** (disabled when the prompt is empty or whitespace) joins active tokens with the prompt (`text`), invokes `OnSend?.Invoke(text)` and `OnSendWithTools?.Invoke(text, enabledTools)`, and updates the demo status strip. Under **Full** motion, the button switches to a danger **Stop** button while stepping `"Streaming response (1/3..3/3) for: ..."` every `350ms` until settling on `[<ModelShortName>] Drafted response for: ...` with a **Ready** badge (`"Response ready."`). Clicking **Stop** cancels the timer and shows `"Generation stopped by user."`; under **Reduced** or **Off** motion, submission completes directly into the **Ready** response preview without a timer loop.
- **Inline `ModelMenu`**: clicking `ModelPill` reveals the model and `AiModelEffort` selector below the toolbar.

### Composition and shell properties

`AiComposer` wraps `BlockParts.Shell("arc-block-ai-composer", Class, Rest, ...)`: `Class` merges Tailwind/Arc utility classes onto the card root, and `Rest` forwards unmatched attributes.

### Design tokens

Tokens referenced by this block and `AwA.Arc.Blocks.Ai`:

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`, `--arc-warning`

## Motion

- Quick-insert pills and tool toggles use `.arc-block-pill` `150ms` transitions; pending uploads (`450ms` ticks) and simulated 3-step streaming (`350ms` ticks) run automatically under **Full** motion.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays standard transitions and timed upload/streaming loops, **Reduced** falls back to `120ms` opacity fades without transforms and completes upload/send states immediately without timer loops, and **Off** disables transitions and timers immediately.

## Accessibility and keyboard

- **Live status announcements**: uses `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) to announce submission (`"Prompt submitted."`) and interruption (`"Stopped generation."`).
- **Button and counter semantics**: quick tokens and tool toggles set `type="button"` and `aria-pressed="true|false"`; the character counter uses `tabular-nums` so numbers never jitter while typing.
- **Keyboard flow**: `Tab` moves across quick-insert pills, active token removal chips, attachment actions, the `Textarea`, tool toggles, **Attach**, `ModelPill`, and **Send** / **Stop**; **Send** disables automatically when the prompt is blank. Provide `aria-label` via `Rest` or button attributes for icon-only remove triggers when customizing.

## Responsive behavior

- Quick-token rows, active token chips, attachment chips, and both sides of the bottom toolbar use `flex-wrap` so the composer shrinks smoothly inside side panels or narrow viewports.
- The `Textarea` spans full card width and updates the character counter live as text grows.

## API reference

Public properties and callbacks on `AiComposer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `MaxCharacters` | `int` | `4000` | Maximum character count enforced on the prompt `Textarea` and displayed in the counter. |
| `OnSend` | `Action<string>?` | `null` | Callback invoked with the combined active tokens and prompt text when the user clicks **Send**. |
| `OnSendWithTools` | `Action<string, IReadOnlyList<string>>?` | `null` | Callback invoked on **Send** with the prompt text and the list of currently enabled tools (`"Web"`, `"Code"`, `"Files"`). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [AI chat](/arc/ai-chat): Full multi-turn conversation surface combining thread switching, model selection, and message history.
- [Model picker](/arc/model-picker): Dedicated model and reasoning effort selector for settings pages.
- [Token text editor](/arc/token-text-editor): Lower-level tokenized text area when you need a custom composer shell.
- [Mention input](/arc/mention-input): Comment input with `@people` and `#channel` autocomplete.
- [Agent memory](/arc/agent-memory): Manage facts remembered by the assistant across sessions.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/AiComposer.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
