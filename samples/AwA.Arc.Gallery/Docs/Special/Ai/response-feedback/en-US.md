---
title: "Response feedback"
summary: "An AI reply feedback card and standalone FeedbackActions bar: thumbs down expands an inline drawer of reason chips and a note, thumbs up asks what worked, and submitting reveals an animated thank-you tick before folding back into the row."
---

<Demo name="Interactive Playground" />

## When to use

`ResponseFeedback` packages a complete AI reply card—user prompt bubble, model mark and name, reply body, and an action bar with Copy → Check, optional Regenerate, optional Share, and thumbs up/down—while `FeedbackActions` exposes the bare action bar for message rows you already render. Pressing thumbs down springs open an inline panel with reason chips and an optional note field; pressing thumbs up fills the glyph and offers quick positive reason chips; submitting persists both stages (`Rating` and `Details`) and draws a thank-you checkmark before folding cleanly back into the row.

- **Thumbs up / down rating on AI answers** inside chat threads, copilots, or search summaries.
- **Structured evaluation triage** collecting tagged failure reasons (`Inaccurate`, `Unsafe`, `Too verbose`) and optional user commentary.
- **Unified reply action rows** pairing Copy → Check, Regenerate, Share, and feedback telemetry in one 36 px control strip.

## When not to use

- **Five-star or numeric product ratings**: use [Rating](/arc/rating).
- **Lightweight emoji reactions on social or team messages**: use [Reactions](/arc/reactions).
- **General feature requests or bug boards**: use [Feedback board](/arc/feedback-board).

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

Set `MessageId`, `PromptText`, `ReplyText` (and optional `CopyText`), and wire `FeedbackHandler` to persist both `FeedbackStage.Rating` (every thumb press) and `FeedbackStage.Details` (submitted chips and comment). Throwing inside `FeedbackHandler` keeps the drawer open with an inline error and switches Submit to `Try again`.

```xml
@using AwA.Arc.Special.Ai

<ResponseFeedback MessageId="msg_0192"
                  ModelName="Claude Sonnet 4"
                  PromptText="How do I rotate an API key without downtime?"
                  ReplyText="Create a secondary key, roll your services over to it, then revoke the original key."
                  AllowsRegenerate="true"
                  ShowCopyButton="true"
                  RequireSelectionToSubmit="true"
                  FeedbackHandler="@PersistFeedbackAsync"
                  OnRatingChanged="@(r => LogRating(r))" />
```

```csharp
var card = new ResponseFeedback
{
    MessageId = message.Id,
    ModelName = "Claude Sonnet 4",
    PromptText = message.Prompt,
    ReplyText = message.Reply,
    AllowsRegenerate = true,
    AllowsShare = true,
    AllowUndo = true,
    FeedbackHandler = async (submission, ct) =>
    {
        using var resp = await http.PostAsJsonAsync("/api/feedback", new
        {
            submission.MessageId,
            stage = submission.Stage.ToString(),
            rating = submission.Rating.ToString(),
            submission.Reasons,
            submission.Comment,
        }, ct);
        resp.EnsureSuccessStatusCode();
    },
    OnFeedbackSubmitted = (sub, simulated) => analytics.Track("ai_feedback", sub.Stage, simulated),
    OnRegenerate = () => RegenerateMessage(message.Id),
};
```

### Anatomy

1. **Prompt & reply**: optional right-aligned user prompt bubble (`PromptText`), 16 px `ModelMark` + `ModelName`, and wrapped `ReplyText`.
2. **Action row**: Copy → Check spring morph (`ShowCopyButton`), spinning Regenerate (`AllowsRegenerate`), optional Share (`AllowsShare`), vertical divider, `FeedbackActions` thumbs (two 36 px circular toggles), and optional `Trailing` slot.
3. **Inline reason drawer**: thumbs down opens `"What went wrong?"` with selectable reason chips (`NegativeReasons`), optional comment field (`AllowComment`, `CommentMaxLength = 1000`), quiet `PrivacyNote`, `Cancel`, and `Submit`; thumbs up opens `"What was good?"` (`PositiveReasons`) with `Skip` and `Send` (omitted when `PositiveReasons` is empty).
4. **Thank-you state**: animated 280 ms checkmark, `"Thanks for your feedback"` + `ThanksMessage` (or simulated note), and optional `Undo` (`AllowUndo`) holding for `ThanksDuration` (`1.6 s`) before folding away.

### Standalone FeedbackActions Bar

Render `FeedbackActions` directly inside your own chat bubble template with `Leading` controls, optional `Trailing` metadata (such as timestamps or token counts), and zero extra card chrome.

<Demo name="Standalone FeedbackActions Bar" />

### Async Persistence & Retry Recovery

`FeedbackHandler` receives `FeedbackSubmission` on both `FeedbackStage.Rating` and `FeedbackStage.Details` with a `CancellationToken` that cancels automatically if the drawer closes or the user flips their rating. If saving fails, an inline danger alert appears beside the actions and `Submit` / `Send` switches to `Try again` so users never lose selected chips or typed notes.

<Demo name="Async Persistence & Retry Recovery" />

### Streaming guard, localization, and design tokens

Set `IsRatingEnabled="false"` while an answer is still streaming so users only rate finished replies. Set `RequireSelectionToSubmit="true"` when Submit/Send should require at least one chip or non-empty comment. Replace `Labels` with a `ResponseFeedbackLabels` instance to localize every button, title, placeholder, and announcement.

`ResponseFeedback` honors `Class` and `Rest`, drawing its retained surfaces against `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, and `--arc-surface`.

## Motion

All thumb press springs, Copy → Check morphs, drawer height springs, and thank-you checkmark draws run on one `UIClock` loop with zero per-frame DOM rebuilds:

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Reason drawer open / close | 0.24 s bounce-free measured height spring + 160 ms fade | Height cuts, 160 ms fade | Instant snap |
| Form → Thank-you swap | Crossfade (100 ms out / 160 ms in + 2 px rise) + height spring | 120 ms crossfade, height cuts | Instant snap |
| Thumb fill & press | Filled glyph fades in over 160 ms; presses scale to `0.94` | Same fade, no scale | Instant snap |
| Thank-you checkmark | Draws once over 280 ms | Shown immediately | Shown immediately |

## Accessibility and keyboard

- **Toggle thumbs & chip groups**: thumbs expose `aria-label` (`"Good response"`, `"Bad response"`) and pressed state; reason chips sit in a group named by the panel heading and invert to solid fill when selected so state never relies on color.
- **Managed keyboard focus**: activating thumbs down via keyboard moves focus to the first reason chip; submitting via keyboard moves focus to the thank-you status and returns it to the thumb when the drawer folds away.
- **Polite live announcements**: `aria-live="polite"` announces rating changes, `"Sending"`, thank-you confirmation (noting simulated mode when `FeedbackHandler` is `null`), and errors.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Moves through Copy, Regenerate, Share, Thumbs Up, Thumbs Down, and into the open reason chips, note field, and footer actions. |
| `Enter` / `Space` | Toggles a thumb (pressing the active thumb clears it to `None`), toggles a reason chip, or activates `Submit`, `Send`, `Skip`, `Cancel`, `Undo`, or `Try again`. |
| `Cmd/Ctrl + Enter` | Submits the details form directly from inside the comment field. |
| `Escape` | Closes the open reason drawer without clearing the rating and returns focus to the triggering thumb. |

## API reference

Public properties and callbacks on `ResponseFeedback`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowComment` | `bool` | `true` | Shows the optional note field after thumbs down. |
| `AllowUndo` | `bool` | `true` | Shows an `Undo` button inside the thank-you state to clear feedback and fold away. |
| `AllowsRegenerate` | `bool` | `true` | Shows the Regenerate action button in the leading row. |
| `AllowsShare` | `bool` | `false` | Shows an optional Share action button in the leading row. |
| `CommentMaxLength` | `int` | `1000` | Maximum character length for the optional comment field. |
| `CommentPlaceholder` | `string` | `"Add details (optional)"` | Placeholder for the optional comment field. |
| `CopyText` | `string?` | `null` | Plain text copied by the Copy action; `null` falls back to `ReplyText`. |
| `InitialRating` | `FeedbackRating` | `None` | Initial rating loaded from storage (`None`, `Up`, `Down`). |
| `IsRatingEnabled` | `bool` | `true` | Enables or disables the rating thumbs (disable while reply is streaming). |
| `Labels` | `ResponseFeedbackLabels` | `Default` | Complete localization table for visible labels, placeholders, errors, and live announcements. |
| `MessageId` | `string?` | `"msg-42"` | Message identifier echoed on every `FeedbackSubmission` payload. |
| `ModelMark` | `SvgDocument?` | `null` | Model 24 × 24 stroked SVG mark drawn at 16 px; defaults to `Sparkles`. |
| `ModelName` | `string` | `"Arc Assistant"` | Model display name shown above the reply body. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance `Full` / `Reduced` / `Off` motion compliance override. |
| `PrivacyNote` | `string?` | `"Feedback is used to improve response quality."` | Quiet privacy line beside Submit (hidden below `400 px` width or when `null`). |
| `PromptText` | `string?` | `Sample prompt` | Optional user prompt bubble rendered above the assistant reply (`null` hides it). |
| `ReplyText` | `string` | `Sample reply` | Assistant reply text rendered inside the card. |
| `RequireSelectionToSubmit` | `bool` | `false` | When true, Submit/Send requires at least one selected chip or non-empty comment. |
| `ShowCopyButton` | `bool` | `true` | Shows the Copy → Check action button in the leading row. |
| `ThanksDuration` | `TimeSpan` | `1.6s` | How long the thank-you confirmation holds before folding back into the row. |
| `ThanksMessage` | `string?` | `null` | Optional override for the thank-you state's second line. |
| `NegativeReasons` | `IReadOnlyList<string>?` | `Default negative` | Reason chips offered after a thumbs down. |
| `PositiveReasons` | `IReadOnlyList<string>?` | `Default positive` | Reason chips offered after a thumbs up (empty list skips the follow-up row). |
| `Trailing` | `Node?` | `null` | Optional node pinned to the end of the action row (e.g., timestamp or token count). |
| `FeedbackHandler` | `Func<FeedbackSubmission, CancellationToken, Task>?` | `null` | Async persistence callback for both `FeedbackStage.Rating` and `FeedbackStage.Details` (`null` simulates sends). |
| `OnCopy` | `Action<string>?` | `null` | Invoked with copied text when Copy is clicked. |
| `OnFeedbackSubmitted` | `Action<FeedbackSubmission, bool>?` | `null` | Invoked for every submission (rating and details) with `(submission, isSimulated)`. |
| `OnRatingChanged` | `Action<FeedbackRating>?` | `null` | Invoked when a thumb press changes the rating (including clearing to `None`). |
| `OnReady` | `Action<ResponseFeedback>?` | `null` | Invoked once mounted with this component instance. |
| `OnRegenerate` | `Action?` | `null` | Invoked when the Regenerate button is clicked. |
| `OnShare` | `Action<string>?` | `null` | Invoked with `CopyText ?? ReplyText` when Share is clicked. |
| `OnSubmitFeedback` | `Action<FeedbackSubmission>?` | `null` | Invoked synchronously when details feedback is submitted. |
| `OnUndo` | `Action?` | `null` | Invoked when the user clicks `Undo` inside the thank-you state. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Actions` | `FeedbackActions?` | `null` | Read-only reference to the inner `FeedbackActions` component once mounted. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring drawer height, thumb press scale, Copy morph, and animated checkmark. |
| `Reduced` | `1` | Reduced motion: quick fades without scale or vertical rise. |
| `Off` | `2` | Motion disabled: drawers, thumbs, and thank-you confirmation snap immediately. |

### `FeedbackActions` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Leading` | `Node?` | `null` | Optional leading nodes rendered before the thumbs (such as Copy, Regenerate, Share). |
| `Trailing` | `Node?` | `null` | Optional trailing node pinned to the end of the row (timestamp or token count). |
| `MessageId` | `string?` | `null` | Message identifier echoed on every `FeedbackSubmission`. |
| `InitialRating` | `FeedbackRating` | `None` | Initial rating loaded from storage. |
| `FeedbackHandler` | `Func<FeedbackSubmission, CancellationToken, Task>?` | `null` | Async persistence callback for rating and details stages. |
| `NegativeReasons` | `IReadOnlyList<string>?` | `null` | Reason chips offered after a thumbs down. |
| `PositiveReasons` | `IReadOnlyList<string>?` | `null` | Reason chips offered after a thumbs up; empty skips the follow-up row. |
| `AllowComment` | `bool` | `true` | Shows the optional note field after a thumbs down. |
| `CommentPlaceholder` | `string` | `"Add details (optional)"` | Placeholder text inside the note field. |
| `CommentMaxLength` | `int` | `1000` | Maximum character count for the note field. |
| `PrivacyNote` | `string?` | `null` | Quiet privacy line beside Submit (hidden below `400 px` or when `null`). |
| `ThanksMessage` | `string?` | `null` | Optional override for the second line of the thank-you state. |
| `ThanksDuration` | `TimeSpan` | `1.6s` | Hold duration before folding the thank-you confirmation back into the row. |
| `IsRatingEnabled` | `bool` | `true` | Enables or disables the rating thumb buttons. |
| `RequireSelectionToSubmit` | `bool` | `false` | Requires at least one selected chip or non-empty comment to enable Submit/Send. |
| `AllowUndo` | `bool` | `true` | Shows an `Undo` button inside the thank-you state. |
| `Labels` | `ResponseFeedbackLabels` | `Default` | Complete localization table for visible copy and screen-reader announcements. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance `Full` / `Reduced` / `Off` motion override. |
| `OnRatingChanged` | `Action<FeedbackRating>?` | `null` | Invoked when a thumb press changes `Rating` (including clearing to `None`). |
| `OnSubmitFeedback` | `Action<FeedbackSubmission>?` | `null` | Invoked synchronously for details submissions. |

### `FeedbackRating` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Not rated, or cleared by pressing the active thumb again. |
| `Up` | `1` | Thumbs up: positive rating. |
| `Down` | `2` | Thumbs down: negative rating. |

### `FeedbackStage` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Rating` | `0` | Initial thumb press carrying `Rating` alone (`None` when cleared). |
| `Details` | `1` | Reason chips and optional comment submitted from the inline drawer. |

### `FeedbackSubmission` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `MessageId` | `string?` | `—` | Message ID associated with the rated response. |
| `Rating` | `FeedbackRating` | `—` | Active rating (`Up`, `Down`, or `None` when cleared). |
| `Reasons` | `IReadOnlyList<string>` | `—` | Selected reason chips for `Details` submissions (empty for `Rating`). |
| `Comment` | `string?` | `—` | Optional user note entered in the comment field. |
| `Stage` | `FeedbackStage` | `—` | Indicates whether the submission came from `Rating` or `Details`. |

### `ResponseFeedbackLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `GoodResponse` | `string` | `—` | Accessible name and tooltip of the thumbs up button. |
| `BadResponse` | `string` | `—` | Accessible name and tooltip of the thumbs down button. |
| `NegativeTitle` | `string` | `—` | Drawer heading and reasons group label after a thumbs down. |
| `PositiveTitle` | `string` | `—` | Follow-up row heading and reasons group label after a thumbs up. |
| `Other` | `string` | `—` | Reason label that focuses the note field and swaps its placeholder. |
| `OtherPlaceholder` | `string` | `—` | Note placeholder when `Other` is selected. |
| `Submit` | `string` | `—` | Submit button label in the negative feedback drawer. |
| `Send` | `string` | `—` | Send button label in the positive follow-up row. |
| `Skip` | `string` | `—` | Dismisses the positive follow-up row without sending details. |
| `Cancel` | `string` | `—` | Closes the negative feedback drawer without sending details. |
| `Close` | `string` | `—` | Accessible name and tooltip of the drawer's close button. |
| `TryAgain` | `string` | `—` | Retry button label replacing Submit/Send or rating retry after failure. |
| `Note` | `string` | `—` | Accessible name of the optional comment text field. |
| `Thanks` | `string` | `—` | First line of the thank-you confirmation state. |
| `ThanksMessage` | `string` | `—` | Second line of the thank-you state when persisted via `FeedbackHandler`. |
| `SimulatedThanks` | `string` | `—` | Second line of the thank-you state when simulated (`FeedbackHandler` is `null`). |
| `SendFailed` | `string` | `—` | Inline error text when `Details` submission fails. |
| `RatingFailed` | `string` | `—` | Inline error text when `Rating` persistence fails. |
| `Sending` | `string` | `—` | Polite live announcement while an async submission is in flight. |
| `RatedUp` | `string` | `—` | Polite live announcement after selecting thumbs up. |

## Related

- [Rating](/arc/rating): Star or numeric score input for overall product or session reviews.
- [Reactions](/arc/reactions): Lightweight emoji reaction pills for threads and comments.
- [Reasoning block](/arc/reasoning-block): Collapsible chain-of-thought block paired above an AI reply.
- [Tool call](/arc/tool-call): Expandable tool invocation card inside agent transcripts.
- [Copy button](/arc/copy-button): Standalone clipboard button with confirmation state.

## Source

- `src/AwA.Arc.Special.Ai.Writing/Ai/ResponseFeedback.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
