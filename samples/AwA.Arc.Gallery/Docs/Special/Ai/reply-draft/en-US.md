---
title: "Reply draft"
summary: "Suggested AI email/chat reply draft with quick insert."
---

<Demo name="Interactive Playground" />

## When to use

`ReplyDraft` — Suggested AI email/chat reply draft with quick insert.

- Use when you need suggested AI email/chat reply draft with quick insert.
- **Agent observability and control**: visualize live reasoning traces, tool invocations, token budgets, handoffs, and execution plans.
- **AI-assisted authoring**: pair ghost text, code diffs, tone tuning, translation, and dictation seamlessly inside user workflows.
- **AI platform operations**: manage model comparisons, provider API keys, usage costs, latency health, and upgrade prompts.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special.Ai` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiWritingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Scripted AutoPlay Tour

Streams the initial reply and then tours Concise, Formal, Short, a second quick reply, Insert, and a fresh reset on a loop. Any pointer or keyboard interaction stops the tour immediately.

<Demo name="Scripted AutoPlay Tour" />

### Manual Start (AutoStart = false)

Starts in Idle with an empty prompt and a Draft reply button so the user explicitly opts in before invoking the model.

<Demo name="Manual Start (AutoStart = false)" />

## Anatomy and states

`ReplyDraft` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Retained streaming draft surface with shimmering "Reading Maya's email" line, 3–8 word chunks fading in over 140 ms via `ParagraphBuilder.BuildOrUpdateInPlace`, dimmed rewrite crossfade (100 ms out / 160 ms in + 2 px rise), critically damped 0.26 s settle-spring height box, empty prompt, error alert with Try again, and editable plain-text editor.
- Gliding Tone (Friendly/Concise/Formal) and Length (Short/Medium/Long) option groups on muted pill tracks with 0.26 s settle-spring pill, roving tabindex, arrow/Home/End keyboard navigation, and responsive Narrow stacking (< 460 px).
- Footer with platform shortcut hint (`⌘ Enter` / `Ctrl Enter`), Regenerate, Copy → Check spring-morph button, and Insert button (with async InsertHandler support and Cmd/Ctrl+Enter shortcut).
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Gliding Tone (Friendly/Concise/Formal) and Length (Short/Medium/Long) option groups on muted pill tracks with 0.26 s settle-spring pill, roving tabindex, arrow/Home/End keyboard navigation, and responsive Narrow stacking (< 460 px).
- **Semantic roles**: `radio`, `radiogroup`.
- **ARIA attributes**: `aria-atomic`, `aria-busy`, `aria-checked`, `aria-disabled`, `aria-hidden`, `aria-label`, `aria-live`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: Gliding Tone (Friendly/Concise/Formal) and Length (Short/Medium/Long) option groups on muted pill tracks with 0.26 s settle-spring pill, roving tabindex, arrow/Home/End keyboard navigation, and responsive Narrow stacking (< 460 px).

## API reference

Public properties and callbacks on `ReplyDraft`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool?` | `null` | Tours Concise -> Formal -> Short -> 2nd quick reply -> Insert -> reset on a loop; stops on first pointer or key interaction. Null turns it on only while a Simulation plays. |
| `AutoStart` | `bool` | `true` | Starts the first draft automatically on mount when using Simulation or Generator. |
| `ContainerWidthOverride` | `double?` | `null` | Optional container width override for deterministic responsive testing. |
| `IsSimulated` | `bool?` | `null` | Adds "Simulated, nothing was sent" to announcements and errors. |
| `Labels` | `ReplyDraftLabels` | `Default` | Full localization table for every visible string, shortcut hint, and polite announcement. |
| `Length` | `ReplyDraftLength` | `Medium` | Length target (Short, Medium, Long). Changing it rewrites a finished draft with a dimmed crossfade. |
| `Message` | `ReplyDraftMessage?` | `Default / Simulation` | Incoming email with sender, subject, multi-paragraph body, email address, recipient, and timestamp. |
| `Model` | `ReplyDraftModel?` | `null` | Model credit (name, optional mark glyph and color). |
| `ModelName` | `string` | `"Arc Writer"` | Model name credited on the reply (backward-compatible string shortcut for Model). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance. |
| `SelectedSuggestionId` | `string?` | `First suggestion` | Currently active quick-reply suggestion id. |
| `ShowCopyButton` | `bool` | `true` | Whether the Copy button is shown alongside Regenerate and Insert (default true for backward compatibility). |
| `Simulation` | `ReplyDraftSimulation?` | `null` | Self-contained email, suggestions, model credit, and pre-written replies for offline previews. |
| `SourceMark` | `SvgDocument?` | `null` | Optional custom mail/source mark glyph shown before the subject. |
| `Tone` | `ReplyDraftTone` | `Friendly` | Voice tone (Friendly, Concise, Formal). Changing it rewrites a finished draft with a dimmed crossfade. |
| `Suggestions` | `IReadOnlyList<ReplyDraftSuggestion>?` | `3 default chips` | Quick-reply intent chips shown above the draft box; selecting one streams a fresh draft. |
| `DraftBuilder` | `Func<string, ReplyDraftTone, ReplyDraftLength, string>?` | `null` | Synchronous draft composer fallback for custom deterministic replies. |
| `Generator` | `ReplyDraftGenerator?` | `null` | Async streaming generator returning IAsyncEnumerable<string> deltas (honors CancellationToken). |
| `InsertHandler` | `ReplyDraftInsertHandler?` | `null` | Async insert handler showing Inserting status while running. |
| `OnCopy` | `Action<string>?` | `null` | Invoked when Copy is clicked with the current draft string (backward compatible). |
| `OnDraftCompleted` | `Action<ReplyDraftEventArgs>?` | `null` | Invoked each time a draft or rewrite finishes. |
| `OnInsert` | `Action<string>?` | `null` | Invoked when Insert is clicked with the current draft string (backward compatible). |
| `OnInsertRequested` | `Action<ReplyDraftEventArgs>?` | `null` | Invoked when Insert is triggered (click or Cmd/Ctrl+Enter) before InsertHandler runs. |
| `OnLengthChanged` | `Action<ReplyDraftLength>?` | `null` | Invoked when the reader picks a new length. |
| `OnReady` | `Action<ReplyDraft>?` | `null` | Invoked once mounted (useful for tests & imperative controllers). |
| `OnSuggestionSelected` | `Action<ReplyDraftSuggestion>?` | `null` | Invoked when the reader selects a quick-reply chip. |
| `OnToneChanged` | `Action<ReplyDraftTone>?` | `null` | Invoked when the reader picks a new tone. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Draft` | `string` | `not extracted` | Read-only draft state exposed by the component. |
| `IsRunning` | `bool` | `not extracted` | Read-only is running state exposed by the component. |
| `Status` | `ReplyDraftStatus` | `not extracted` | Read-only status state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ReplyDraftEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Draft` | `string` | `—` | The reply text, including the reader's edits. |
| `Tone` | `ReplyDraftTone` | `—` | The tone to write in. |
| `Length` | `ReplyDraftLength` | `—` | The length to aim for. |
| `Suggestion` | `ReplyDraftSuggestion?` | `—` | The quick reply steering the draft, or null when there are none. |
| `Mode` | `ReplyDraftMode` | `—` | A fresh draft, or a rewrite of Previous. |
| `Handled` | `bool` | `—` | Mark handled inside OnInsertRequested so the card does not announce it as simulated. |

### `ReplyDraftLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Article` | `Func<string, string>` | `—` | The card's accessible name, from the sender ("Email from" and the name, or "Email" without one). |
| `ToMe` | `string` | `—` | The recipient line when the message has no To. |
| `ReceivedAt` | `Func<DateTimeOffset, string>` | `—` | The time the email arrived, as shown in its header. |
| `ReplySection` | `string` | `—` | The reply area's accessible name. |
| `ReplyWith` | `Func<string, string>` | `—` | The reply area's heading, from the model's name ("Reply with" and the name, or "Reply" without one). |
| `QuickReplies` | `string` | `—` | The quick replies row's accessible name. |
| `DraftText` | `string` | `—` | The draft text's accessible name. |
| `Tone` | `string` | `—` | The tone group's label. |
| `Length` | `string` | `—` | The length group's label. |
| `Friendly` | `string` | `—` | The tone option names. |
| `Concise` | `string` | `—` | Text data supplied by the consuming application. |
| `Formal` | `string` | `—` | Text data supplied by the consuming application. |
| `Short` | `string` | `—` | The length option names. |
| `Medium` | `string` | `—` | Text data supplied by the consuming application. |
| `Long` | `string` | `—` | Text data supplied by the consuming application. |
| `EmptyPrompt` | `Func<string, string>` | `—` | The empty state's line, from the model's name, when the card does not start by itself or has nothing to draft from. |
| `DraftReply` | `string` | `—` | The empty state's button. |
| `Reading` | `Func<string, string>` | `—` | The line in the draft box while the model reads, from the sender's first name ("Reading Maya's email"). |
| `Drafting` | `string` | `—` | The status while a fresh draft is written. |
| `Rewriting` | `string` | `—` | The status while a tone or length rewrite runs. |

### `ReplyDraftLength` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Short` | `0` | One or two sentences. |
| `Medium` | `1` | A short paragraph (the default). |
| `Long` | `2` | A fuller reply with the details spelled out. |

### `ReplyDraftMessage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `FromName` | `string` | `—` | Text data supplied by the consuming application. |
| `Subject` | `string` | `—` | Text data supplied by the consuming application. |
| `Body` | `string` | `—` | Text data supplied by the consuming application. |
| `FromEmail` | `string?` | `—` | Text data supplied by the consuming application. |
| `ReceivedLabel` | `string?` | `—` | Text data supplied by the consuming application. |
| `To` | `string?` | `—` | Who the message was sent to ("me", "Design team"); null shows ToMe. |
| `ReceivedAt` | `DateTimeOffset?` | `—` | When the message arrived; takes precedence when ReceivedLabel is null. |
| `Paragraphs` | `IReadOnlyList<string>` | `—` | The body's paragraphs: split on blank lines, trimmed, empty ones dropped. |

### `ReplyDraftMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Draft` | `0` | The reply text, including the reader's edits. |
| `Rewrite` | `1` | Restyle Previous (the current text, with the reader's edits) for a new tone or length. The card collects the whole text and swaps it in with one crossfade. |

### `ReplyDraftModel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Mark` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `MarkColor` | `Color?` | `—` | Structured data supplied by the consuming application. |

### `ReplyDraftSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Message` | `ReplyDraftMessage?` | `—` | The received email. |
| `Suggestions` | `IReadOnlyList<ReplyDraftSuggestion>?` | `—` | The quick replies shown as chips; null or empty hides the row. |
| `Model` | `ReplyDraftModel?` | `—` | The model credited on the reply when the card has no Model. |
| `Replies` | `IReadOnlyList<ReplyDraftVersion>?` | `—` | The replies, one per quick reply, tone and length. A request takes the reply for its quick reply, tone and length; else one for its tone and length with no quick reply; else the first for its tone and length. |

### `ReplyDraftStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | No draft yet: waiting to start, or showing Draft reply. |
| `Drafting` | `1` | A fresh draft is being written and streams into the draft box. |
| `Streaming` | `1` | Legacy alias for Drafting. |
| `Rewriting` | `2` | A tone or length rewrite runs; the old draft is dimmed until the new one crossfades in. |
| `Ready` | `3` | The draft is finished and editable. |
| `Inserting` | `4` | The insert handler runs; Insert shows a spinner. |
| `Inserted` | `5` | The draft was inserted (or, without a handler, the insert was simulated). |
| `Failed` | `6` | The generator failed; the draft box offers Try again. |

### `ReplyDraftSuggestion` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |

### `ReplyDraftTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Friendly` | `0` | Warm and personal (the default). |
| `Concise` | `1` | Straight to the point, no pleasantries. |
| `Formal` | `2` | Polite and businesslike. |

### `ReplyDraftVersion` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `SuggestionId` | `string?` | `—` | Text data supplied by the consuming application. |
| `Tone` | `ReplyDraftTone` | `—` | Structured data supplied by the consuming application. |
| `Length` | `ReplyDraftLength` | `—` | Structured data supplied by the consuming application. |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Writing/Ai/ReplyDraft.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
