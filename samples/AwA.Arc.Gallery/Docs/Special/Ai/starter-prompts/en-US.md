---
title: "Starter prompts"
summary: "Greeting and starter cards for the empty state of an AI app, with category tabs, a staggered crossfading shuffle, and a composer filled by picking a card."
---

<Demo name="Interactive Playground" />

## When to use

`StarterPrompts` renders the empty state of a chat, copilot, or agent workspace before the first message is sent. It pairs an optional greeting and quiet description with category filter tabs, a shuffle control, a fixed-slot card grid, and an integrated composer. Picking a card populates the composer with the full prompt instruction, focuses it, and fires `OnPromptSelected`; pressing Enter submits and invokes `OnSubmit` / `OnSubmitAsync`.

- **New chat or copilot empty state**: Give users concrete, verb-first starting points before the first turn of a conversation.
- **Showcasing connected integrations**: Pair cards with `StarterPromptApp` marks and names (mail, repository, docs, issues, calendar) to teach what the assistant can access.
- **Guided workspace onboarding**: Pre-populate a newly created workspace with categorized prompt templates grouped by workflow (`Write`, `Code`, `Analyze`, `Plan`).

## When not to use

- **Inside an active conversation**: Once messages are flowing, render follow-up suggestions inline inside [Chat thread](/arc/chat-thread) or [Ai composer](/arc/ai-composer) instead.
- **Searchable command launcher**: When users filter commands by typing keywords, use [Command palette](/arc/command-palette).
- **Single inline field completion**: For muted ahead-of-cursor suggestions inside an input, use [Ghost text](/arc/ghost-text).

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and writing controls once at application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiWritingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

With no custom `Prompts` or `Categories`, `StarterPrompts` displays the built-in preset catalog (`StarterPromptsPresets.DefaultPrompts`). Give it a `Greeting`, `Description`, `ModelName`, and `Prompts` / `Categories` tailored to your assistant:

```xml
@using AwA.Arc.Special.Ai

<StarterPrompts
    Greeting="Good morning, Maya"
    Description="Pick a starter below or write your own instruction."
    ModelName="Qwen3.8-Max"
    VisibleCount="4"
    Placeholder="Ask anything..." />
```

### Programmatic C# usage

Wire `OnSubmitAsync` and assign a `Task` to `ctx.Sending` to drive real async sending, cancellation, and error recovery:

```csharp
using AwA.Arc.Special.Ai;

var prompts = new StarterPrompts
{
    Greeting = "What would you like to work on?",
    ModelName = "Qwen3.8-Max",
    Categories =
    [
        new("write", "Write", ArcIcons.PenLine),
        new("code", "Code", ArcIcons.Code),
        new("analyze", "Analyze", ArcIcons.BarChart3),
    ],
    Prompts =
    [
        new("p-1", "write", "Draft release notes", "Summarize the merged PRs from v2.4 into customer-facing release notes.", "Turn merged PRs into a crisp changelog")
        {
            App = new StarterPromptApp("Repository", ArcIcons.GitBranch),
        },
        new("p-2", "analyze", "Triage unread mail", "Group my unread emails from today by urgency and draft short replies.", "Prioritize and draft quick responses")
        {
            App = new StarterPromptApp("Mail", ArcIcons.Mail),
        },
    ],
    OnPromptSelected = prompt => telemetry.Track("starter_picked", prompt.Id),
    OnSubmitAsync = ctx =>
    {
        ctx.Sending = chatService.SendAsync(ctx.Message, ctx.Prompt?.Id, ctx.CancellationToken);
    },
};
```

## Examples

### Cards-Only Deck (External Composer)

Set `ShowsComposer="false"` to hide the built-in composer and pair the category tabs, shuffle button, and fixed-slot starter cards with your own chat input. Clicking a card still updates `CurrentText` and invokes `OnPromptSelected`.

<Demo name="Cards-Only Deck (External Composer)" />

### Loading Skeleton Rhythm

Set `IsLoading="true"` (or toggle it imperatively via `SetLoading(bool)`) while starter suggestions load asynchronously. Placeholder cards keep the exact grid dimensions and breathe gently on a 1.6 s cycle under `Full` motion while disabling Shuffle and card clicks; once loading ends, real cards fade into the same slots.

<Demo name="Loading Skeleton Rhythm" />

## Anatomy and states

1. **Greeting & description**: Optional heading (`role="heading"`, `aria-level="2"`) and quiet single-line description above the toolbar. Setting `Greeting` or `Description` to `null` or empty hides that line.
2. **Category toolbar**: A `tablist` starting with an automatically prepended `All` tab (empty categories are hidden), backed by a retained `DrawingSurface` gliding selection pill, paired with the `Shuffle` button on the right.
3. **Fixed-slot card grid**: Renders `VisibleCount` (clamped 1–12, default 4; `Count` is an alias) fixed `112 px` card slots on retained `DrawingSurface` layers. Each card displays a title (single line, verb-first), two-line description, optional `StarterPromptApp` tinted mark square and name, and a top-right `ArrowUpRight` reveal on hover.
4. **Integrated composer**: Shown when `ShowsComposer` is `true`. Includes a multi-state `StarterPromptsComposerHost` input, optional `ModelMark` + `ModelName` chip, retained footer send status (`Sending`, `Sent`, `Stopped`, `Failed` with `Retry`), and a round send/stop morph button.

### Sending lifecycle

When `OnSubmitAsync` assigns `ctx.Sending`, the footer status transitions to `Sending`, the send button morphs into a Stop square, and `CancellationToken` stays live until completion. Completing clears the composer and displays `Sent` (`SentSimulated` if no `Sending` task was assigned). Throwing enters `Failed`, surfaces the exception message with an inline `Retry` button, and preserves the composer text. Pressing Stop or `Escape` cancels the token and transitions to `Stopped` while keeping the text.

### Connected apps

Attach a `StarterPromptApp(name, mark)` to any `StarterPrompt` to render a `24 × 24` stroked `SvgDocument` glyph inside a tinted square beside the app name. When `Mark` is `null`, the square displays the uppercase first letter of `Name`.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Callbacks use standard C# delegates (`Action`, `Action<T>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

All time-based animations run on a single shared `UIClock` loop with zero per-frame DOM rebuilds and respect `ArcThemeManager.MotionLevel` (or `MotionLevelOverride`):

| Interaction | Full | Reduced | Off |
| --- | --- | --- | --- |
| Category tab switch | Active pill glides on a `0.26 s` critically damped spring; cards swap in place | Snaps without glide | Immediate swap |
| Shuffle or tab card swap | Cards stagger `35 ms × slot`: `100 ms` fade-out then `160 ms` fade-in with `2 px` rise | Short opacity crossfade | Immediate swap |
| Loading skeleton | Placeholder cards breathe on a `1.6 s` cycle | Static placeholders | Static placeholders |
| Card pick into composer | Composer text fades in over `160 ms` | Immediate text update | Immediate text update |
| Footer send status & button | Crossfades `100 ms` out / `160 ms` in; send arrow morphs to stop square | Short `120 ms` fade | Immediate swap |

## Accessibility and keyboard

- The greeting renders with `role="heading"` and `aria-level="2"`; category tabs use `role="tablist"` and `role="tab"` with `aria-selected` and roving `tabindex`.
- Each starter card button computes an accessible label via `Labels.CardName(title, appName, categoryLabel)` so screen readers hear the title, connected app, and category together.
- A polite live region (`role="status"`, `aria-live="polite"`) announces picked cards, shuffled card counts, sending, sent (distinguishing simulated sends), stopped, and error messages.
- Every visible and spoken string can be customized through `StarterPromptsLabels`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between the active category tab, Shuffle button, card grid, and composer. |
| `ArrowLeft` / `ArrowRight` | Moves between category tabs or horizontally across card grid columns. |
| `ArrowUp` / `ArrowDown` | Moves vertically across card grid rows. |
| `Home` / `End` | Jumps to the first or last category tab or card slot. |
| `Enter` / `Space` | Activates a category tab, picks the focused starter card, or triggers Shuffle. |
| `Enter` | Inside the composer, submits the current non-empty prompt. |
| `Escape` | While sending, cancels the in-flight request (`StopSending()`) and preserves composer text. |

## Responsive and performance notes

- **Responsive breakpoints**: The card grid renders 2 columns at `≥ 560 px` and collapses to 1 column below. Under `480 px` (`Narrow`), padding, corner radius, and greeting typography step down cleanly. Under `440 px` (`Compact`), the Shuffle button collapses to an icon-only button while retaining its accessible `aria-label`.
- **Zero per-frame DOM rebuilds**: Cards, tabs pill, shuffle glyph, and footer status render on retained `DrawingSurface` layers while `StarterPromptsComposerHost` isolates input state updates so `BuildCount` remains constant across all interactions and frames.

## API reference

Public properties and callbacks on `StarterPrompts`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Count` | `int?` | `null` | Optional alias for `VisibleCount` (clamped to `1..12`). |
| `Description` | `string?` | `"Pick a starter below or write your own instruction."` | Quiet single line under the heading; `null` or empty hides it. |
| `Greeting` | `string?` | `"What would you like to work on?"` | Heading above the category tabs; `null` or empty hides it. |
| `IsLoading` | `bool` | `false` | Displays breathing skeleton cards and disables Shuffle and card clicks. |
| `Labels` | `StarterPromptsLabels` | `Default` | Localization table for visible labels, accessible card names, and live announcements. |
| `ModelMark` | `SvgDocument?` | `ArcIcons.Sparkles` | Optional `24 × 24` stroked model mark shown beside `ModelName`. |
| `ModelName` | `string?` | `null` | Optional model name chip shown in the composer footer. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance `Full` / `Reduced` / `Off` motion override; `null` follows `ArcThemeManager`. |
| `Placeholder` | `string?` | `"Ask anything..."` | Composer input placeholder text. |
| `SelectedCategory` | `string` | `"all"` | Initial active category id; `"all"` interleaves categories round-robin. |
| `ShowsComposer` | `bool` | `true` | Whether to render the built-in prompt composer below the card grid. |
| `SimulatedSendDuration` | `TimeSpan` | `550 ms` | Simulated send duration when no custom `Task` is assigned to `ctx.Sending`. |
| `Text` | `string?` | `null` | Initial composer text. |
| `VisibleCount` | `int` | `4` | Fixed number of card slots rendered at once (clamped `1..12`) to prevent layout jump. |
| `Categories` | `IReadOnlyList<StarterPromptCategory>?` | `null` | Ordered category filter tabs; `All` is prepended automatically and empty tabs are hidden. |
| `Prompts` | `IReadOnlyList<StarterPrompt>?` | `null` | Starter prompt pool. `null` uses `StarterPromptsPresets.DefaultPrompts`; empty shows no cards. |
| `OnCategoryChanged` | `Action<string>?` | `null` | Invoked when the active category tab changes. |
| `OnPromptSelected` | `Action<StarterPrompt>?` | `null` | Invoked when a starter card is picked. |
| `OnReady` | `Action<StarterPrompts>?` | `null` | Invoked once on mount with the live `StarterPrompts` instance. |
| `OnSendStatusChanged` | `Action<StarterPromptsSendStatus>?` | `null` | Invoked whenever `SendStatus` transitions. |
| `OnSubmit` | `Action<string>?` | `null` | Invoked when the composer submits a non-empty trimmed message. |
| `OnSubmitAsync` | `Action<StarterPromptsSubmitContext>?` | `null` | Async submit hook receiving `StarterPromptsSubmitContext`; assign `Sending` to track real requests. |
| `Class` | `string?` | `null` | Additional CSS utility classes merged onto the root surface. |
| `Rest` | `AttributeDictionary?` | `null` | Unmatched attributes forwarded to the rendered root element. |
| `ActiveCategory` | `string` | `—` | Read-only currently active category tab id. |
| `CurrentText` | `string` | `—` | Read-only current text in the composer. |
| `SendError` | `string?` | `—` | Read-only error message from the last failed send, or `null`. |
| `SendStatus` | `StarterPromptsSendStatus` | `Idle` | Read-only current send lifecycle status. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, staggered card crossfades, and skeleton breathing. |
| `Reduced` | `1` | Reduced motion: short opacity fades without spatial movement. |
| `Off` | `2` | Motion disabled: all state changes and swaps snap immediately. |

### `StarterPrompt` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier for the starter prompt. |
| `Category` | `string` | `—` | Category id matching a `StarterPromptCategory.Id`. |
| `Title` | `string` | `—` | Short verb-first card headline scanned by users. |
| `Prompt` | `string` | `—` | Full prompt instruction placed into the composer when picked. |
| `Description` | `string?` | `null` | Optional two-line clarifying copy shown below the card title. |
| `AppName` | `string?` | `null` | Optional legacy app name string when `App` is not supplied. |
| `App` | `StarterPromptApp?` | `null` | Connected app metadata (name and `24 × 24` stroked mark) rendered on the card. |

### `StarterPromptApp` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Human-readable app name (e.g. `"Mail"`) shown on the card and read by screen readers. |
| `Mark` | `SvgDocument?` | `null` | Optional `24 × 24` stroked glyph drawn in a tinted square; `null` renders the initial letter. |

### `StarterPromptCategory` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Category identifier referenced by `StarterPrompt.Category` and `SelectedCategory`. |
| `Label` | `string` | `—` | Visible label rendered inside the category filter tab. |
| `Icon` | `SvgDocument?` | `null` | Optional `24 × 24` stroked icon shown before the tab label. |

### `StarterPromptsLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `All` | `string` | `"All"` | Label of the automatically prepended first tab containing all prompts. |
| `Shuffle` | `string` | `"Shuffle"` | Visible label on the shuffle button. |
| `ShuffleName` | `string` | `"Shuffle starter prompts"` | Accessible name of the shuffle button (used when icon-only in compact width). |
| `Loading` | `string` | `"Loading starter prompts"` | Accessible group label applied while `IsLoading` is `true`. |
| `CardName` | `Func<string, string, string, string>` | `—` | Formats a card's accessible name from title, app name, and category label. |
| `Composer` | `string` | `"Message"` | Accessible `aria-label` of the composer text input. |
| `Send` | `string` | `"Send message"` | Accessible name of the send button when idle. |
| `StopSending` | `string` | `"Stop sending"` | Accessible name of the send button while a send is in flight. |
| `Sending` | `string` | `"Sending..."` | Footer status text while an async or simulated send is running. |
| `Sent` | `string` | `"Sent"` | Footer status text after a real async send completes. |
| `SentSimulated` | `string` | `"Sent (simulated)"` | Footer status text after a simulated send completes. |
| `Stopped` | `string` | `"Stopped"` | Footer status text after the user cancels an in-flight send. |
| `Failed` | `string` | `"Failed to send"` | Fallback footer status text when an exception has no message. |
| `Retry` | `string` | `"Retry"` | Label of the inline retry button shown on failure. |
| `ModelName` | `Func<string, string>` | `—` | Formats the accessible label of the model chip from `ModelName`. |
| `Picked` | `Func<string, string>` | `—` | Live-region announcement emitted when a starter card is picked. |
| `Shuffled` | `Func<int, string>` | `—` | Live-region announcement emitted after shuffling, given the visible card count. |
| `SendingAnnouncement` | `string` | `"Sending message"` | Live-region announcement emitted when sending starts. |
| `SentAnnouncement` | `string` | `"Message sent"` | Live-region announcement emitted when a real send completes. |
| `SentSimulatedAnnouncement` | `string` | `"Message sent (simulated)"` | Live-region announcement emitted when a simulated send completes. |

### `StarterPromptsSendStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | No message is currently being sent. |
| `Sending` | `1` | A send task or simulation is in flight; the button morphs into Stop. |
| `Sent` | `2` | The send completed, the composer cleared, and a check status is shown. |
| `Stopped` | `3` | The user cancelled the send; the composer text is preserved. |
| `Failed` | `4` | The send threw an error; an alert icon, error text, and Retry button appear. |

### `StarterPromptsSubmitContext` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Message` | `string` | `—` | Trimmed message text from the composer. |
| `Prompt` | `StarterPrompt?` | `null` | Source `StarterPrompt` when the text came from a picked card, or `null` if typed manually. |
| `CancellationToken` | `CancellationToken` | `—` | Cancelled when the user presses Stop or `Escape`, or when the control unmounts. |
| `Sending` | `Task?` | `null` | Assign your async send task here to drive `Sending` / `Sent` / `Failed`; leave `null` to simulate. |

## Related

- [Chat thread](/arc/chat-thread): Multi-turn conversation container for messages once a run begins.
- [Ai composer](/arc/ai-composer): Dedicated prompt input with attachments, model selector, and slash commands.
- [Agent status](/arc/agent-status): Compact live agent activity status pill once a task starts.
- [Command palette](/arc/command-palette): Searchable keyboard-first action and navigation launcher.
- [Empty state](/arc/empty-state): General-purpose blank-slate guidance with primary call to action.

## Source

- `src/AwA.Arc.Special.Ai.Writing/Ai/StarterPrompts.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
