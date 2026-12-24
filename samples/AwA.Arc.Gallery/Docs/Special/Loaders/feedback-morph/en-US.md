---
title: "Feedback morph"
summary: "A feedback button that springs open into a compact mood-rating and note form, then folds into a self-drawing thank-you pill, all inside one continuous shape."
---

<Demo name="FeedbackMorph" />

## When to use

`FeedbackMorph` collects inline feedback right where users are without taking them out of context. A compact speech-bubble pill sits near your content. Clicking it springs the pill open into a 352 px panel: a question, five mood faces fanned from center outward over a gliding highlight, a note field with per-mood prompts and rolling remaining-character digits, and a send button. Submitting spins the button while your async handler runs, then folds the panel into a thank-you pill whose ring and checkmark draw themselves before folding back into the trigger pill.

- **Contextual feedback on pages or features** such as release notes, new workflows, or documentation articles.
- **Mood plus an optional note**, where a quick face selection already carries signal and written comments are optional.
- **Lightweight post-task check-ins** that feel softer and faster than launching a modal survey.

## When not to use

- **Structured forms requiring contact details, attachments, or required validation**: open a [Dialog](/arc/dialog).
- **A standalone numeric or star score**: use [Rating](/arc/rating).
- **Arbitrary anchored popovers or menus**: use [Popover](/arc/popover) or [Action morph](/arc/action-morph).

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and special motion controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

Set `Title` and assign `SubmitHandler` (`Func<FeedbackMorphSubmission, CancellationToken, Task>?`). While `SubmitHandler` runs, the send button displays a spinner and `SendingLabel` while the note becomes read-only. Completion transitions to the thank-you pill (`Sent`), whereas throwing keeps the panel open with `ErrorMessage` and preserves the user's draft. Closing the panel mid-request cancels the `CancellationToken`.

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<FeedbackMorph Label="Rate this page"
               Title="How do release notes read?"
               Side="FeedbackMorphSide.Bottom"
               Align="FeedbackMorphAlign.Center"
               SubmitHandler="@SendFeedbackAsync" />
```

### Programmatic C#

```csharp
using AwA.Arc.Special;

var feedback = new FeedbackMorph
{
    Label = "Rate this page",
    Title = "Did this article help?",
    Side = FeedbackMorphSide.Bottom,
    Align = FeedbackMorphAlign.Start,
    Moods =
    [
        new("no", "Not really", 1, "What were you looking for?", FeedbackFace.Sad),
        new("some", "Somewhat", 2, "What was missing?", FeedbackFace.Neutral),
        new("yes", "Yes", 3, "Anything we should add?", FeedbackFace.Happy),
    ],
    SubmitHandler = async (submission, ct) =>
    {
        var body = JsonContent.Create(new { mood = submission.Mood, message = submission.Message });
        var response = await http.PostAsync("/api/feedback", body, ct);
        response.EnsureSuccessStatusCode();
    },
};
```

### Anchor direction, custom moods, and states

Control panel growth direction with `Side` (`Bottom` keeps the button's top edge anchored and grows down; `Top` anchors the bottom edge and grows up) and horizontal anchor with `Align` (`Start`, `Center`, or `End`). The root takes only the trigger pill's space in normal flow while the expanded surface overflows cleanly around it.

Without `Moods`, `FeedbackMorph` renders five built-in `FeedbackFace` icons (`Upset` to `Delighted`). Provide a custom `IReadOnlyList<FeedbackMood>` to customize ids, labels, per-mood note `Prompt`s, or custom 24 × 24 `GlyphPath` strokes.

| State | What shows |
| --- | --- |
| `Closed` | Trigger pill with speech bubble and `Label` |
| `Open` | Panel with `Title`, mood radio row, caption, note field, remaining-character counter, and send button |
| `Sending` | Send button spins with `SendingLabel`; note is read-only and mood faces dim |
| `Sent` | Self-drawing check pill with `SuccessLabel` for `ResetAfter` (`3200 ms`), then folds back to `Closed` |

Submitting with neither a selected face nor non-whitespace text nudges the mood row sideways and announces `EmptyHint`. Closing preserves the draft (`CurrentMood` and `CurrentMessage`); successful submission clears it. Drive the lifecycle imperatively via `Open()`, `Close()`, `Submit()`, and `ClearDraft()`.

### Content guidelines

- **Label**: two- or three-word invitation — `"Give feedback"`, `"Rate this page"`.
- **Title**: concise question directly tied to adjacent content — `"How do release notes read?"`.
- **Mood prompts**: specific follow-up prompts tuned to each sentiment (`"What went wrong?"` → `"What should we keep doing?"`).
- **SuccessLabel**: brief, warm single-line acknowledgement (`"Got it, thank you for writing"`).

## Motion

- One continuous surface springs between trigger pill, 352 px panel, and thank-you pill on a critically damped 0.36 s spring with constant 20 px corner radius.
- Opening exits the trigger in 100 ms, sharpens the panel from a 4 px blur and `0.92` scale, staggers rows 50 ms apart, and fans mood faces outward from center at 35 ms intervals over a gliding 48 px circular highlight.
- Selecting or hovering a mood scales the active face to `1.14` (others `0.92`) and blur-swaps the caption and prompt; typing rolls the remaining-character reel digits.
- Success draws the check ring over 280 ms, then strokes the tick while `SuccessLabel` words rise 40 ms apart.
- Honors `ArcThemeManager.MotionLevel` (or `MotionLevelOverride`): **Full** runs full springs, blur swaps, stagger, and self-drawing check; **Reduced** swaps faces with crisp 150 ms crossfades and no bounce, blur, stagger, or nudge; **Off** snaps immediately.

## Accessibility and keyboard

- Trigger is a `<button>` named by `Label`; while open, the trigger leaves the tab order and the panel exposes `role="dialog"` named by `Title`.
- Mood faces form a `role="radiogroup"` (`aria-label` = `MoodsLabel`) of `role="radio"` items with `aria-checked` and roving focus.
- Note `<textarea>` uses `Placeholder` / selected `FeedbackMood.Prompt` and supports `Ctrl+Enter` (`⌘+Enter`) submission.
- A polite `aria-live="polite"` status node announces `SendingLabel`, `EmptyHint`, `ErrorMessage`, and `SuccessLabel`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` / `Space` on trigger | Opens the feedback panel and moves focus to the selected or first mood face. |
| `ArrowRight` / `ArrowDown` / `ArrowLeft` / `ArrowUp` | Moves selection across mood faces (wraps at ends). |
| `Home` / `End` | Selects the first or last mood face. |
| `Tab` / `Shift+Tab` | Moves between the mood group, note field, close button, and send button. |
| `Ctrl+Enter` / `⌘+Enter` in note | Submits the feedback. |
| `Escape` | Folds the panel back into the trigger button while keeping the draft. |

## Responsive and performance notes

- Panel defaults to 352 px wide (clamped within narrow viewports with 16 px side margin), and all mood faces provide 44 px hit targets.
- Shape resizing, shadow interpolation, mood highlight glide, spinner rotation, and check stroke-draw execute directly via `DrawingSurface` + `SetStyleOverride` with zero per-frame DOM rebuilds.

## API reference

Public properties, callbacks, methods, and read-only state on `FeedbackMorph`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `"Give feedback"` | Trigger button label and accessible name. |
| `Title` | `string` | `"How are we doing?"` | Heading inside the panel and `aria-label` of the dialog. |
| `Moods` | `IReadOnlyList<FeedbackMood>?` | `null` | Custom mood scale; `null` uses the 5 built-in faces (`Upset`..`Delighted`). |
| `SelectedMood` | `FeedbackMood?` | `null` | Optional controlled or initial selected mood. |
| `Message` | `string?` | `null` | Optional controlled or initial draft note text. |
| `Placeholder` | `string` | `"Share what's on your mind"` | Note placeholder when no face overrides `Prompt`. |
| `MaxLength` | `int` | `500` | Maximum note length counted down by the rolling digit reel. |
| `SuccessLabel` | `string` | `"Got it, thank you for writing"` | Thank-you pill text and polite announcement after success. |
| `ResetAfter` | `TimeSpan?` | `null` | Duration the thank-you pill remains before folding (`null` uses `ResetAfterMs`). |
| `ResetAfterMs` | `int` | `3200` | Milliseconds thank-you pill stays visible when `ResetAfter` is `null`. |
| `Side` | `FeedbackMorphSide` | `FeedbackMorphSide.Bottom` | Expansion direction (`Bottom` or `Top`). |
| `Align` | `FeedbackMorphAlign` | `FeedbackMorphAlign.Center` | Horizontal anchor relative to the trigger (`Start`, `Center`, `End`). |
| `IsOpen` | `bool?` | `null` | Optional controlled or initial open state. |
| `CloseLabel` | `string` | `"Close feedback form"` | Accessible name of the close button. |
| `SendLabel` | `string` | `"Send"` | Send button label. |
| `SendingLabel` | `string` | `"Sending"` | Send button label while `SubmitHandler` runs (also announced). |
| `CaptionHint` | `string` | `"Tap the face closest to how you feel"` | Caption shown under the faces before one is hovered or picked. |
| `EmptyHint` | `string` | `"Tap a face or add a few words"` | Warning shown and announced when submitting empty content. |
| `ErrorMessage` | `string` | `"Not sent. Please try once more."` | Error text shown and announced when `SubmitHandler` fails. |
| `RemainingLabel` | `string` | `"left"` | Suffix after the remaining character count (e.g. `"480 left"`). |
| `MoodsLabel` | `string` | `"Mood"` | Accessible name of the mood radio group. |
| `CloseOnOutsideClick` | `bool` | `true` | Closes the open panel when clicking outside. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `SubmitHandler` | `Func<FeedbackMorphSubmission, CancellationToken, Task>?` | `null` | Async submission callback; `null` accepts immediately. |
| `OnSubmitted` | `Action<FeedbackMorphSubmission>?` | `null` | Invoked on accepted submission with mood and trimmed message. |
| `OnSubmit` | `Action<FeedbackMood, string>?` | `null` | Legacy submit callback receiving `(mood, note)`. |
| `OnStateChanged` | `Action<FeedbackMorphState>?` | `null` | Invoked whenever `State` changes. |
| `OnStateTransition` | `Action<FeedbackMorphState, FeedbackMorphState, Exception?>?` | `null` | Invoked on transitions with old state, new state, and any error. |
| `OnSelectionChanged` | `Action<FeedbackMood?, FeedbackMood?>?` | `null` | Invoked when selected mood changes with `(oldMood, newMood)`. |
| `OnMessageChanged` | `Action<string>?` | `null` | Invoked when the draft note text changes. |
| `OnOpenChanged` | `Action<bool>?` | `null` | Invoked when open state toggles. |
| `OnReady` | `Action<FeedbackMorph>?` | `null` | Invoked on mount so callers can invoke `Open()`, `Close()`, `Submit()`, or `ClearDraft()`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `State` | `FeedbackMorphState` | `Closed` | Read-only current lifecycle state. |
| `CurrentMood` | `FeedbackMood?` | `null` | Read-only currently selected mood. |
| `CurrentMessage` | `string` | `""` | Read-only current draft note text. |
| `HasContent` | `bool` | `false` | Read-only flag indicating whether a mood is picked or note has non-whitespace text. |
| `LastError` | `Exception?` | `null` | Read-only exception from the latest failed `SubmitHandler`. |

## Supporting types

### `FeedbackMorphState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Closed` | `0` | Collapsed trigger pill showing speech bubble and `Label`. |
| `Open` | `1` | Expanded form panel awaiting mood/note input or retry after error. |
| `Sending` | `2` | Async `SubmitHandler` is in flight; send button spins and note is read-only. |
| `Submitting` | `2` | Alias for `Sending`. |
| `Sent` | `3` | Thank-you pill showing self-drawn checkmark and `SuccessLabel` before folding back. |
| `Submitted` | `3` | Alias for `Sent`. |

### `FeedbackFace` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Upset` | `0` | Lowered brows and a deep frown. |
| `Sad` | `1` | A gentle frown. |
| `Neutral` | `2` | A straight mouth. |
| `Happy` | `3` | A soft smile. |
| `Delighted` | `4` | Smiling eyes and an open grin. |

### `FeedbackMorphSide` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Bottom` | `0` | Panel grows downward from the trigger's top edge. |
| `Top` | `1` | Panel grows upward from the trigger's bottom edge (ideal near page footers). |

### `FeedbackMorphAlign` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Start` | `0` | Anchored to the trigger's left edge; panel expands rightward. |
| `Center` | `1` | Anchored to the trigger's center; panel expands symmetrically. |
| `End` | `2` | Anchored to the trigger's right edge; panel expands leftward. |

### `FeedbackMood` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Identifier carried in `FeedbackMorphSubmission.Mood` (e.g. `"happy"`). |
| `Label` | `string` | `—` | Face caption and radio button `aria-label`. |
| `Value` | `int` | `—` | Numeric mood index (`0..4` matching `FeedbackFace`). |
| `Face` | `FeedbackFace` | `—` | Built-in face expression drawn when `GlyphPath` is `null`. |
| `Prompt` | `string?` | `null` | Note placeholder override when this mood is picked. |
| `GlyphPath` | `string?` | `null` | Optional custom 24 × 24 SVG stroke path replacing `Face`. |
| `Tag` | `object?` | `null` | Optional consumer metadata attached to the mood. |

### `FeedbackMorphSubmission` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Mood` | `string?` | `—` | Selected `FeedbackMood.Id`, or `null` if only a note was sent. |
| `MoodItem` | `FeedbackMood?` | `—` | Selected `FeedbackMood` record, or `null` if none was picked. |
| `Message` | `string` | `—` | Trimmed note text (may be empty if a mood was picked). |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring morphing, blur swaps, stagger, and self-drawing checkmark. |
| `Reduced` | `1` | Reduced motion: 150 ms crossfades without bounce, blur, stagger, or nudge. |
| `Off` | `2` | Disables motion and snaps between trigger, panel, and thank-you pill immediately. |

## Related

- [Action morph](/arc/action-morph): Floating action button morphing into a menu of quick actions and inline forms.
- [Rating](/arc/rating): Standalone star rating input without an expanding note panel.
- [Popover](/arc/popover): General-purpose anchored overlay for arbitrary content.
- [Celebrate button](/arc/celebrate-button): Milestone confirmation capsule with confetti burst.

## Source

- `src/AwA.Arc.Special.Motion/Loaders/FeedbackMorph.cs`
- NuGet package: `AwAUI.Arc.Special`
