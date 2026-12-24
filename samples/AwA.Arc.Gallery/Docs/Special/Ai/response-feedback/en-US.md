---
title: "Response feedback"
summary: "Compact thumbs-up/down and reason tag rating bar."
---

<Demo name="Interactive Playground" />

## When to use

`ResponseFeedback` — Compact thumbs-up/down and reason tag rating bar.

- Use when you need compact thumbs-up/down and reason tag rating bar.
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

### Standalone FeedbackActions Bar

Use FeedbackActions directly inside your own chat bubble layout with optional Trailing metadata (timestamps, token counts) and zero extra chrome.

<Demo name="Standalone FeedbackActions Bar" />

### Async Persistence & Retry Recovery

Wire FeedbackHandler to persist both Rating and Details stages. If the first details request fails, the drawer stays open with an inline alert and switches Submit to Try again.

<Demo name="Async Persistence & Retry Recovery" />

## Anatomy and states

`ResponseFeedback` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- AI response card with copy → check spring morph, regenerate, optional share, thumbs up/down rating, spring-expanding reason chips & optional comment drawer, animated thank-you tick confirmation & undo.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `ResponseFeedback`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowComment` | `bool` | `true` | Controls the allow comment behavior or state. |
| `AllowUndo` | `bool` | `true` | Shows an Undo button inside the thank-you state. |
| `AllowsRegenerate` | `bool` | `true` | Controls the allows regenerate behavior or state. |
| `AllowsShare` | `bool` | `false` | Shows an optional Share action button in the leading row. |
| `CommentMaxLength` | `int` | `1000` | Maximum character length for the optional comment field. |
| `CommentPlaceholder` | `string` | `"Add details (optional)"` | Placeholder for the optional comment field. |
| `CopyText` | `string?` | `null` | Plain text for the copy action; when null, falls back to ReplyText. |
| `InitialRating` | `FeedbackRating` | `FeedbackRating.None` | Initial rating loaded from storage. |
| `IsRatingEnabled` | `bool` | `true` | Whether the rating thumbs are enabled (disable while reply is streaming). |
| `Labels` | `ResponseFeedbackLabels` | `Default` | Complete localization table for visible labels, placeholders, errors, and polite live announcements. |
| `MessageId` | `string?` | `"msg-42"` | Message identifier echoed on every FeedbackSubmission payload. |
| `ModelMark` | `SvgDocument?` | `null` | The model's 24×24 mark glyph drawn at 16 px; defaults to Sparkles. |
| `ModelName` | `string` | `"Arc Assistant"` | Text value controlling the component's model name content. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance. |
| `PrivacyNote` | `string?` | `"Feedback is used to improve response quality."` | Text value controlling the component's privacy note content. |
| `PromptText` | `string?` | `"How can we cut cold-start latency on our edge worker without sacrificing streaming?"` | Text value controlling the component's prompt text content. |
| `ReplyText` | `string` | `"Keep the entry bundle under 40 KB by lazy-loading parser plugins, enable HTTP/2 chunked flushes before tool calls finish, and pre-warm DNS + TLS pools at boot."` | Text value controlling the component's reply text content. |
| `RequireSelectionToSubmit` | `bool` | `false` | When true, Submit/Send requires a selected chip or note (strict AwA.Arc mode). |
| `ShowCopyButton` | `bool` | `true` | Shows the Copy → Check action button in the leading row. |
| `ThanksDuration` | `TimeSpan` | `TimeSpan` | How long the thank-you confirmation holds before folding back into the row. |
| `ThanksMessage` | `string?` | `null` | Optional override for the thank-you state's second line. |
| `NegativeReasons` | `IReadOnlyList<string>?` | `null` | Collection or structured negative reasons data consumed by the component. |
| `PositiveReasons` | `IReadOnlyList<string>?` | `null` | Collection or structured positive reasons data consumed by the component. |
| `Trailing` | `Node?` | `null` | Optional content pinned to the end of the action row (e.g., timestamp or token count). |
| `FeedbackHandler` | `Func<FeedbackSubmission, CancellationToken, Task>?` | `null (simulated)` | Async persistence callback for both FeedbackStage.Rating and FeedbackStage.Details with cancellation & inline retry. |
| `OnCopy` | `Action<string>?` | `null` | Invoked when the copy event occurs; inspect the delegate signature for its event payload. |
| `OnFeedbackSubmitted` | `Action<FeedbackSubmission, bool>?` | `null` | Invoked for every submission (both rating and details stages) with simulated flag. |
| `OnRatingChanged` | `Action<FeedbackRating>?` | `null` | Invoked after rating changes; inspect the delegate signature for the updated value or event payload. |
| `OnReady` | `Action<ResponseFeedback>?` | `null` | Invoked once mounted with this instance. |
| `OnRegenerate` | `Action?` | `null` | Invoked when the regenerate event occurs; inspect the delegate signature for its event payload. |
| `OnShare` | `Action<string>?` | `null` | Invoked when the Share button is clicked. |
| `OnSubmitFeedback` | `Action<FeedbackSubmission>?` | `null` | Invoked when the submit feedback event occurs; inspect the delegate signature for its event payload. |
| `OnUndo` | `Action?` | `null` | Invoked when the user clicks Undo inside the thank-you state. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Actions` | `FeedbackActions?` | `not extracted` | Read-only actions state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `FeedbackActions` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Leading` | `Node?` | `—` | Optional leading nodes rendered before the thumbs (e.g. Copy, Regenerate, Share). |
| `Trailing` | `Node?` | `—` | Optional trailing node pinned to the end of the row (e.g. timestamp or token count). |
| `MessageId` | `string?` | `—` | Passed back on every submission so feedback can be stored against a message. |
| `InitialRating` | `FeedbackRating` | `—` | Initial rating (e.g. loaded from a database). |
| `FeedbackHandler` | `Func<FeedbackSubmission, CancellationToken, Task>?` | `—` | Optional async handler to persist feedback. Called with Rating on every thumb press and Details when reasons/note are submitted. Throw to show inline error + Try again. Null simulates sends. |
| `NegativeReasons` | `IReadOnlyList<string>?` | `—` | Reason chips offered after a thumbs down. |
| `PositiveReasons` | `IReadOnlyList<string>?` | `—` | Reason chips offered after a thumbs up. An empty list skips the follow-up panel. |
| `AllowComment` | `bool` | `—` | Shows the optional note field after a thumbs down. |
| `CommentPlaceholder` | `string` | `—` | Placeholder for the optional note field. |
| `CommentMaxLength` | `int` | `—` | Maximum character length of the note field. |
| `PrivacyNote` | `string?` | `—` | Quiet privacy line next to Submit. Hidden below 400 px width; null hides it. |
| `ThanksMessage` | `string?` | `—` | Optional override for the second line of the thank-you state. |
| `ThanksDuration` | `TimeSpan` | `—` | How long the thank-you state holds before folding back into the row. |
| `IsRatingEnabled` | `bool` | `—` | Whether the thumbs can be pressed (disable while the reply is still streaming). |
| `RequireSelectionToSubmit` | `bool` | `—` | When true, Submit/Send requires at least one selected chip or non-empty comment (strict AwA.Arc mode). Defaults to false so quick one-click submit remains backward compatible. |
| `AllowUndo` | `bool` | `—` | Shows an Undo button inside the thank-you state to clear feedback and fold away. |
| `Labels` | `ResponseFeedbackLabels` | `—` | Structured data supplied by the consuming application. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `—` | Optional per-instance motion level override (defaults to Current). |
| `OnRatingChanged` | `Action<FeedbackRating>?` | `—` | Invoked when a thumb press changes the rating (including clearing it to None). |
| `OnSubmitFeedback` | `Action<FeedbackSubmission>?` | `—` | Invoked synchronously for every details submission (and rating submissions when EmitRatingSubmissionsToCallback is true). |

### `FeedbackRating` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Not rated (or cleared by pressing the active thumb again). |
| `Up` | `1` | Thumbs up: a good response. |
| `Down` | `2` | Thumbs down: a bad response. |

### `FeedbackStage` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Rating` | `0` | A thumb press: the rating alone (None when cleared). |
| `Details` | `1` | The reasons and optional note submitted from the panel, with the rating they belong to. |

### `FeedbackSubmission` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `MessageId` | `string?` | `—` | Text data supplied by the consuming application. |
| `Rating` | `FeedbackRating` | `—` | A thumb press: the rating alone (None when cleared). |
| `Reasons` | `IReadOnlyList<string>` | `—` | Collection data supplied by the consuming application. |
| `Comment` | `string?` | `—` | Text data supplied by the consuming application. |
| `Stage` | `FeedbackStage` | `—` | Whether this submission came from a thumb press or the details panel. |

### `ResponseFeedbackLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `GoodResponse` | `string` | `—` | The thumbs up button's accessible name and tooltip. |
| `BadResponse` | `string` | `—` | The thumbs down button's accessible name and tooltip. |
| `NegativeTitle` | `string` | `—` | The panel's title after a thumbs down; it also names the reasons group. |
| `PositiveTitle` | `string` | `—` | The follow-up row's title after a thumbs up; it also names the reasons group. |
| `Other` | `string` | `—` | The reason that moves focus to the note and changes its placeholder. |
| `OtherPlaceholder` | `string` | `—` | The note's placeholder while Other is selected. |
| `Submit` | `string` | `—` | Sends the reasons and the note after a thumbs down. |
| `Send` | `string` | `—` | Sends the chips of the follow-up row after a thumbs up. |
| `Skip` | `string` | `—` | Closes the follow-up row after a thumbs up without sending. |
| `Cancel` | `string` | `—` | Closes the panel without sending. |
| `Close` | `string` | `—` | The accessible name and tooltip of the panel's close button. |
| `TryAgain` | `string` | `—` | Takes the place of Submit or Send after a failed send, and retries a failed rating in the row. |
| `Note` | `string` | `—` | The note field's accessible name. |
| `Thanks` | `string` | `—` | The first line of the thank-you state. |
| `ThanksMessage` | `string` | `—` | The second line of the thank-you state when the feedback was sent. |
| `SimulatedThanks` | `string` | `—` | The second line of the thank-you state when the send was simulated (no handler). |
| `SendFailed` | `string` | `—` | The error next to the actions when the details could not be sent. |
| `RatingFailed` | `string` | `—` | The error in the row when the rating could not be saved. |
| `Sending` | `string` | `—` | Announced while a send is in flight. |
| `RatedUp` | `string` | `—` | Announced after a thumbs up. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Writing/Ai/ResponseFeedback.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
