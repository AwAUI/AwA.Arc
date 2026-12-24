---
title: "Reply draft"
summary: "An AI reply drafter beneath an incoming email or message: quick-reply chips steer a fresh streaming draft, gliding tone and length groups rewrite it in place, and users can edit before inserting."
---

<Demo name="Interactive Playground" />

## When to use

`ReplyDraft` pairs an incoming email or support message with an AI-composed draft directly below it. Quick-reply intent chips steer a fresh streaming draft in softly fading 3–8 word chunks, gliding `Tone` (`Friendly`, `Concise`, `Formal`) and `Length` (`Short`, `Medium`, `Long`) radio strips rewrite the finished draft in place with a dimmed crossfade, and the draft box becomes an editable plain-text field before `Insert` hands the final text (preserving user edits) to your composer.

- **Email, ticket, or CRM reply drafting** where a human reviews and refines AI text before sending.
- **Controlled tone and length rewriting** over a received message without leaving the thread.
- **Interactive AI writing showcases** demonstrating quick intents, streaming deltas, and one-click insertion.

## When not to use

- **Open-ended multi-turn chat**: use [AI chat](/arc/ai-chat) or [Chat thread](/arc/chat-thread); `ReplyDraft` answers one incoming message.
- **Inline caret autocomplete while typing**: use [Ghost text](/arc/ghost-text) inside the composer itself.
- **Plain multiline editing without AI drafting**: use [Textarea](/arc/textarea).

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

Supply `Message`, `Suggestions`, and an async streaming `Generator` (or synchronous `DraftBuilder`), plus `InsertHandler` to hand off the edited draft. Every new chip selection, tone/length change, or Regenerate click cancels the previous request's `CancellationToken` automatically.

```xml
@using AwA.Arc.Special.Ai

<ReplyDraft Message="@_incomingEmail"
            Suggestions="@_quickReplies"
            Model="@(new ReplyDraftModel("Claude Sonnet 4"))"
            AutoPlay="false"
            Generator="@StreamReplyAsync"
            InsertHandler="@InsertIntoComposerAsync"
            OnDraftCompleted="@(e => TrackDraft(e.Tone, e.Length))" />
```

```csharp
var draft = new ReplyDraft
{
    Message = new ReplyDraftMessage(
        FromName: email.FromName,
        Subject: email.Subject,
        Body: email.PlainText,
        FromEmail: email.FromEmail,
        ReceivedAt: email.ReceivedAt),
    Suggestions =
    [
        new ReplyDraftSuggestion("yes", "Sounds good"),
        new ReplyDraftSuggestion("later", "Propose Friday"),
    ],
    Model = new ReplyDraftModel("Claude Sonnet 4"),
    AutoPlay = false,
    Generator = request => replyApi.StreamAsync(
        email.Id,
        request.Tone,
        request.Length,
        request.Suggestion?.Id,
        request.Mode,
        request.Previous,
        request.CancellationToken),
    InsertHandler = async args => await composer.InsertAsync(args.Draft),
    OnDraftCompleted = args => telemetry.Log("reply_draft.ready", args.Tone, args.Length),
};
```

### Anatomy and states

1. **Incoming email header & body**: source mail mark (`SourceMark`), subject, timestamp (`ReceivedLabel` or `ReceivedAt`), sender avatar initials, email address, recipient (`To` / `Labels.ToMe`), and multi-paragraph body indented beneath the avatar (collapses indent below `480 px`).
2. **Reply heading & status**: model mark + `"Reply with ..."` alongside a retained status glyph and word (`No draft yet`, `Drafting`, `Rewriting`, `Ready to edit`, `Inserting`, `Inserted`, `Couldn't draft`).
3. **Quick-reply chips**: toggle pills above the draft box; choosing one triggers a fresh `ReplyDraftMode.Draft`.
4. **Draft box**: streams `"Reading Maya's email"` shimmer and 3–8 word chunks, dims during `Rewriting`, renders an editable plain-text field when `Ready`, or displays an error alert with `Try again` on failure.
5. **Tone & length strips**: gliding `Friendly`/`Concise`/`Formal` and `Short`/`Medium`/`Long` pill tracks (`0.26 s` spring pill, stacking below `460 px`).
6. **Footer**: platform shortcut hint (`⌘ Enter` / `Ctrl Enter`), `Regenerate`, optional Copy → Check morph button (`ShowCopyButton`), and `Insert`.

### Scripted AutoPlay Tour

When `Simulation` is active and `AutoPlay` is `true` (or `null` during a simulation), the card streams the opening reply and continuously tours `Concise`, `Formal`, `Short`, a second quick-reply chip, `Insert`, and reset until the user clicks, focuses, or types inside the card. Leave `AutoPlay="false"` in production UI.

<Demo name="Scripted AutoPlay Tour" />

### Manual Start (AutoStart = false)

Set `AutoStart="false"` to keep the card in `Idle` with an empty prompt and a `Draft reply` button so the model only runs after the user explicitly opts in. You can also trigger generation imperatively with `StartDraft()` or `Regenerate()`.

<Demo name="Manual Start (AutoStart = false)" />

### Rewriting, Copy, and Insert

Changing `Tone` or `Length` once a draft is `Ready` triggers `ReplyDraftMode.Rewrite` with `request.Previous` set to the current text (including any edits the user already made). Pressing `Insert`—or `Cmd/Ctrl + Enter` anywhere inside the card—raises `OnInsertRequested` and awaits `InsertHandler` (if provided). Setting `e.Handled = true` inside `OnInsertRequested` marks the insert as handled so it does not announce as simulated.

### Composition and design tokens

`ReplyDraft` honors `Class` and `Rest` and draws its retained layers against `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, and `--arc-surface`.

## Motion

All streaming word chunks, rewrite crossfades, box height springs, gliding tone/length pills, and Copy → Check morphs run on one `UIClock` loop with zero per-frame DOM rebuilds:

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Streaming draft | 3–8 word chunks every 34 ms, each fading in over 140 ms | Appears whole | Appears whole |
| Tone or length rewrite | Old draft dims, 100 ms fade out / 160 ms fade in + 2 px rise | Instant swap | Instant swap |
| Draft box height & option pills | 0.26 s critically damped settle spring (no bounce) | Instant snap | Instant snap |
| Status glyph & label | 100 ms out / 160 ms in crossfade; working words shimmer | Crossfade without shimmer | Instant swap |
| Chip / option press | Scales to `0.97` | No scale | No scale |

## Accessibility and keyboard

- **Semantic structure**: the card is named by the sender (`"Email from Maya Chen"`), quick replies expose `aria-pressed`, and `Tone` / `Length` form `role="radiogroup"` strips with `role="radio"` and roving `tabindex` (`aria-checked`).
- **Editable draft box**: the finished draft exposes `"Draft reply"` (`Labels.DraftText`) so assistive technology users can review and edit text before inserting.
- **Polite status announcements**: `aria-live="polite"` announces `Drafting`, `Rewriting`, `Ready`, `Inserted`, Copy, and failures (staying silent while an unattended tour loops).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Moves through quick-reply chips, the editable draft box, the active Tone radio, the active Length radio, `Regenerate`, `Copy`, and `Insert`. |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown` | Moves selection inside `Tone` or `Length` radio groups and triggers a rewrite. |
| `Home` / `End` | Jumps to the first or last option inside `Tone` or `Length`. |
| `Enter` / `Space` | Activates a quick-reply chip, radio option, or footer button. |
| `Cmd/Ctrl + Enter` | Triggers `Insert` from anywhere inside the card once a draft is ready. |

## API reference

Public properties and callbacks on `ReplyDraft`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool?` | `null` | Tours `Concise` → `Formal` → `Short` → second quick reply → `Insert` → reset on a loop; `null` enables only while a `Simulation` plays. |
| `AutoStart` | `bool` | `true` | Starts the first draft automatically on mount when using `Simulation` or `Generator`. |
| `ContainerWidthOverride` | `double?` | `null` | Optional container width override (px) for deterministic responsive layout testing. |
| `IsSimulated` | `bool?` | `null` | Appends `"Simulated, nothing was sent"` to announcements and errors when true. |
| `Labels` | `ReplyDraftLabels` | `Default` | Full localization table for every visible string, shortcut hint, and polite announcement. |
| `Length` | `ReplyDraftLength` | `Medium` | Length target (`Short`, `Medium`, `Long`); changing it rewrites a finished draft. |
| `Message` | `ReplyDraftMessage?` | `Default / Simulation` | Incoming email with sender, subject, multi-paragraph body, email address, recipient, and timestamp. |
| `Model` | `ReplyDraftModel?` | `null` | Model credit (name, optional mark glyph, and color). |
| `ModelName` | `string` | `"Arc Writer"` | Model name credited on the reply (string shortcut for `Model`). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance `Full` / `Reduced` / `Off` motion compliance override. |
| `SelectedSuggestionId` | `string?` | `First suggestion` | Currently active quick-reply suggestion ID. |
| `ShowCopyButton` | `bool` | `true` | Whether the Copy → Check button appears alongside `Regenerate` and `Insert`. |
| `Simulation` | `ReplyDraftSimulation?` | `null` | Self-contained email, suggestions, model credit, and pre-written replies for offline previews. |
| `SourceMark` | `SvgDocument?` | `null` | Optional custom mail/source mark glyph shown before the subject. |
| `Tone` | `ReplyDraftTone` | `Friendly` | Voice tone (`Friendly`, `Concise`, `Formal`); changing it rewrites a finished draft. |
| `Suggestions` | `IReadOnlyList<ReplyDraftSuggestion>?` | `3 default chips` | Quick-reply intent chips shown above the draft box; selecting one streams a fresh draft. |
| `DraftBuilder` | `Func<string, ReplyDraftTone, ReplyDraftLength, string>?` | `null` | Synchronous draft composer fallback for deterministic custom replies. |
| `Generator` | `ReplyDraftGenerator?` | `null` | Async streaming generator returning `IAsyncEnumerable<string>` deltas (honors `CancellationToken`). |
| `InsertHandler` | `ReplyDraftInsertHandler?` | `null` | Async insert handler showing `Inserting` status while running. |
| `OnCopy` | `Action<string>?` | `null` | Invoked when Copy is clicked with the current draft string. |
| `OnDraftCompleted` | `Action<ReplyDraftEventArgs>?` | `null` | Invoked each time a draft or rewrite finishes. |
| `OnInsert` | `Action<string>?` | `null` | Invoked when Insert is clicked with the current draft string. |
| `OnInsertRequested` | `Action<ReplyDraftEventArgs>?` | `null` | Invoked when Insert is triggered (click or `Cmd/Ctrl+Enter`) before `InsertHandler` runs. |
| `OnLengthChanged` | `Action<ReplyDraftLength>?` | `null` | Invoked when the reader picks a new `Length`. |
| `OnReady` | `Action<ReplyDraft>?` | `null` | Invoked once mounted for imperative control or testing. |
| `OnSuggestionSelected` | `Action<ReplyDraftSuggestion>?` | `null` | Invoked when the reader selects a quick-reply chip. |
| `OnToneChanged` | `Action<ReplyDraftTone>?` | `null` | Invoked when the reader picks a new `Tone`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Draft` | `string` | `""` | Read-only current draft text (including user edits). |
| `IsRunning` | `bool` | `false` | Read-only flag indicating whether `Drafting`, `Rewriting`, or `Inserting` is active. |
| `Status` | `ReplyDraftStatus` | `Ready` | Read-only current lifecycle status. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full streaming chunks, spring pill glides, height springs, and crossfades. |
| `Reduced` | `1` | Reduced motion: crossfades without shimmer, scale, or spring travel. |
| `Off` | `2` | Motion disabled: drafts, option pills, and status changes snap immediately. |

### `ReplyDraftEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Draft` | `string` | `—` | Draft text including any edits made in the text area. |
| `Tone` | `ReplyDraftTone` | `—` | Active `Tone` used for this draft. |
| `Length` | `ReplyDraftLength` | `—` | Active `Length` used for this draft. |
| `Suggestion` | `ReplyDraftSuggestion?` | `—` | Selected quick-reply chip steering the draft, or `null`. |
| `Mode` | `ReplyDraftMode` | `—` | Whether this run was a fresh `Draft` or a `Rewrite`. |
| `Handled` | `bool` | `—` | Set `true` in `OnInsertRequested` to mark insertion handled without a simulated announcement. |

### `ReplyDraftLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Article` | `Func<string, string>` | `—` | Accessible card name formatter from sender name (`"Email from Maya Chen"`). |
| `ToMe` | `string` | `—` | Recipient label shown when `Message.To` is `null`. |
| `ReceivedAt` | `Func<DateTimeOffset, string>` | `—` | Formatter for `Message.ReceivedAt` timestamp in the email header. |
| `ReplySection` | `string` | `—` | Accessible name of the reply section. |
| `ReplyWith` | `Func<string, string>` | `—` | Reply heading formatter from model name (`"Reply with Arc Writer"`). |
| `QuickReplies` | `string` | `—` | Accessible name of the quick-reply chip row. |
| `DraftText` | `string` | `—` | Accessible name of the editable draft text area. |
| `Tone` | `string` | `—` | Label of the Tone radio group. |
| `Length` | `string` | `—` | Label of the Length radio group. |
| `Friendly` | `string` | `—` | Label for `ReplyDraftTone.Friendly`. |
| `Concise` | `string` | `—` | Label for `ReplyDraftTone.Concise`. |
| `Formal` | `string` | `—` | Label for `ReplyDraftTone.Formal`. |
| `Short` | `string` | `—` | Label for `ReplyDraftLength.Short`. |
| `Medium` | `string` | `—` | Label for `ReplyDraftLength.Medium`. |
| `Long` | `string` | `—` | Label for `ReplyDraftLength.Long`. |
| `EmptyPrompt` | `Func<string, string>` | `—` | Empty/Idle prompt line when waiting for manual start (`AutoStart = false`). |
| `DraftReply` | `string` | `—` | Button label shown in the Idle prompt (`"Draft reply"`). |
| `Reading` | `Func<string, string>` | `—` | Shimmering line inside the draft box while reading (`"Reading Maya's email"`). |
| `Drafting` | `string` | `—` | Status text while streaming a fresh draft. |
| `Rewriting` | `string` | `—` | Status text while rewriting tone or length. |

### `ReplyDraftLength` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Short` | `0` | Concise one- or two-sentence reply. |
| `Medium` | `1` | Balanced short-paragraph reply (default). |
| `Long` | `2` | Fuller reply spelling out supporting details. |

### `ReplyDraftMessage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `FromName` | `string` | `—` | Sender display name. |
| `Subject` | `string` | `—` | Email or message subject line. |
| `Body` | `string` | `—` | Plain-text body (blank lines split paragraphs). |
| `FromEmail` | `string?` | `—` | Optional sender email address shown in the header. |
| `ReceivedLabel` | `string?` | `—` | Optional preformatted arrival label overriding `ReceivedAt`. |
| `To` | `string?` | `—` | Recipient name (`"me"`, `"Design team"`); `null` uses `Labels.ToMe`. |
| `ReceivedAt` | `DateTimeOffset?` | `—` | Arrival timestamp formatted via `Labels.ReceivedAt` when `ReceivedLabel` is `null`. |
| `Paragraphs` | `IReadOnlyList<string>` | `—` | Non-empty trimmed paragraphs split from `Body`. |

### `ReplyDraftMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Draft` | `0` | Generates a fresh reply from the message and selected suggestion. |
| `Rewrite` | `1` | Restyles `Previous` (current text with reader edits) for a new tone or length. |

### `ReplyDraftModel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Model display name credited in the reply header. |
| `Mark` | `SvgDocument?` | `—` | Optional 24 × 24 stroked SVG mark glyph; defaults to `Sparkles`. |
| `MarkColor` | `Color?` | `—` | Optional custom mark tint color. |

### `ReplyDraftSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Message` | `ReplyDraftMessage?` | `—` | Incoming email displayed by the simulation. |
| `Suggestions` | `IReadOnlyList<ReplyDraftSuggestion>?` | `—` | Quick-reply chips shown above the draft (`null` or empty hides the row). |
| `Model` | `ReplyDraftModel?` | `—` | Model credited on simulated replies when `ReplyDraft.Model` is unset. |
| `Replies` | `IReadOnlyList<ReplyDraftVersion>?` | `—` | Pre-written reply variants keyed by suggestion, tone, and length. |

### `ReplyDraftStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | No draft yet: waiting to start or showing `Draft reply`. |
| `Drafting` | `1` | Streaming a fresh reply into the draft box. |
| `Streaming` | `1` | Backward-compatible alias for `Drafting`. |
| `Rewriting` | `2` | Rewriting tone or length while dimming the previous draft. |
| `Ready` | `3` | Draft is complete and editable inside the plain-text field. |
| `Inserting` | `4` | `InsertHandler` is running with a spinner on `Insert`. |
| `Inserted` | `5` | Draft was handed off via `Insert` or simulated. |
| `Failed` | `6` | `Generator` or `InsertHandler` failed; displays inline `Try again`. |

### `ReplyDraftSuggestion` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Identifier passed to `Generator` / `DraftBuilder` when selected. |
| `Label` | `string` | `—` | Short 2–3 word pill label shown above the draft box. |

### `ReplyDraftTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Friendly` | `0` | Warm and conversational (default). |
| `Concise` | `1` | Direct and to the point without extra pleasantries. |
| `Formal` | `2` | Polite and businesslike register. |

### `ReplyDraftVersion` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `SuggestionId` | `string?` | `—` | Target suggestion ID matched during simulation lookup. |
| `Tone` | `ReplyDraftTone` | `—` | Target tone for this simulated reply. |
| `Length` | `ReplyDraftLength` | `—` | Target length for this simulated reply. |
| `Text` | `string` | `—` | Pre-written plain-text reply streamed by the simulation. |

## Related

- [Ghost text](/arc/ghost-text): Inline caret autocomplete suggestions while typing directly in a field.
- [Textarea](/arc/textarea): Plain multiline input field for manual composition.
- [AI chat](/arc/ai-chat): Full multi-turn conversational assistant surface.
- [Segmented control](/arc/segmented-control): Standalone gliding segmented switcher.
- [Agent status](/arc/agent-status): Compact live agent activity status pill.

## Source

- `src/AwA.Arc.Special.Ai.Writing/Ai/ReplyDraft.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
