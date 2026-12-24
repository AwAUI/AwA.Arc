---
title: "Feedback morph"
summary: "Button morphing seamlessly into thumbs/rating feedback pill."
---

<Demo name="FeedbackMorph" />

## When to use

`FeedbackMorph` — Button morphing seamlessly into thumbs/rating feedback pill.

- Use when you need button morphing seamlessly into thumbs/rating feedback pill.
- **Signature brand interactions**: add tactile glass, dock magnification, physics particles, or kinetic surfaces sparingly to hero flows.
- **High-craft product showcases**: elevate marketing pages, onboarding moments, or interactive explorers without breaking dark/light tokens.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`FeedbackMorph` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Error / Invalid**: surfaces semantic danger styling and validation feedback without shifting surrounding layout.
- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Button morphing seamlessly into thumbs/rating feedback pill.
- A feedback button that becomes a small form and then a thank-you pill, all in one morphing shape, achieving 1:1 visual, algorithmic, and interaction fidelity with official Arc `FeedbackMorph`.
- The trigger pill springs open on a critically damped 0.36 s spring into a 352 px panel with staggered rows, five 24-unit stroked mood faces fanned from the center outward over a gliding 48 px circular highlight, blur-swapped captions and per-mood note prompts, rolling remaining-character digits, an empty-send horizontal nudge spring, an async busy spinner swap with error recovery, and a thank-you confirmation pill whose ring and checkmark draw themselves while the thank-you words rise one by one.
- All continuous animations run via DrawingSurface + SetStyleOverride with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `dialog`, `radio`, `radiogroup`.
- **ARIA attributes**: `aria-checked`, `aria-hidden`, `aria-label`, `aria-live`, `aria-pressed`.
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
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## API reference

Public properties and callbacks on `FeedbackMorph`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Align` | `FeedbackMorphAlign` | `FeedbackMorphAlign.Center` | Which horizontal point of the button the panel stays anchored to (Center by default). |
| `CaptionHint` | `string` | `"Tap the face closest to how you feel"` | The caption under the faces until one is hovered or picked. |
| `CloseLabel` | `string` | `"Close feedback form"` | The close button's accessible name. |
| `CloseOnOutsideClick` | `bool` | `true` | Whether pressing outside the open panel folds it (default true). |
| `EmptyHint` | `string` | `"Tap a face or add a few words"` | Shown beside the send button and announced when there is nothing to send yet. |
| `ErrorMessage` | `string` | `"Not sent. Please try once more."` | Shown beside the send button and announced when a send failed. |
| `IsOpen` | `bool?` | `null` | Optional controlled/initial open state. |
| `Label` | `string` | `"Give feedback"` | The trigger button's text and accessible name. |
| `MaxLength` | `int` | `500` | The note's character limit (the status line counts down to it). |
| `Message` | `string?` | `null` | Optional initial/controlled note text. |
| `MoodsLabel` | `string` | `"Mood"` | The accessible name of the row of faces. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to ArcThemeManager). |
| `Placeholder` | `string` | `"Share what's on your mind"` | The note's prompt while no face is picked (a picked face shows its own Prompt). |
| `RemainingLabel` | `string` | `"left"` | The word after the remaining-characters count in the status line ("480 left"). |
| `ResetAfter` | `TimeSpan?` | `null` | How long the thank-you pill stays before folding back into the button (defaults to ResetAfterMs / 3200 ms). |
| `ResetAfterMs` | `int` | `3200` | Milliseconds version of ResetAfter for backwards compatibility (default 3200). |
| `SelectedMood` | `FeedbackMood?` | `null` | Optional initial/controlled picked mood. |
| `SendLabel` | `string` | `"Send"` | The send button's text. |
| `SendingLabel` | `string` | `"Sending"` | The send button's text while SubmitHandler runs, also announced. |
| `Side` | `FeedbackMorphSide` | `FeedbackMorphSide.Bottom` | Whether the panel grows down from the button (Bottom) or up (Top). |
| `SuccessLabel` | `string` | `"Got it, thank you for writing"` | The words of the thank-you pill, also announced after a successful send. |
| `Title` | `string` | `"How are we doing?"` | The question at the top of the panel; also the panel's accessible name. |
| `Moods` | `IReadOnlyList<FeedbackMood>?` | `null` | The mood scale, from unhappy to happy; null uses the five built-in faces. |
| `OnMessageChanged` | `Action<string>?` | `null` | Invoked when the note text changes. |
| `OnOpenChanged` | `Action<bool>?` | `null` | Invoked when open state toggles. |
| `OnReady` | `Action<FeedbackMorph>?` | `null` | Invoked on mount with this component instance so parent code can call Open, Close, Submit, or ClearDraft. |
| `OnSelectionChanged` | `Action<FeedbackMood, FeedbackMood>?` | `null` | Invoked when the selected mood changes with (oldMood, newMood). |
| `OnStateChanged` | `Action<FeedbackMorphState>?` | `null` | Invoked whenever State changes. |
| `OnStateTransition` | `Action<FeedbackMorphState, FeedbackMorphState, Exception>?` | `null` | Invoked whenever State changes with (oldState, newState, error). |
| `OnSubmit` | `Action<FeedbackMood, string>?` | `null` | Backwards-compatible submit callback invoked with (mood, note) on accepted submission. |
| `OnSubmitted` | `Action<FeedbackMorphSubmission>?` | `null` | Official submission callback invoked with full FeedbackMorphSubmission (even when only a note was entered). |
| `SubmitHandler` | `Func<FeedbackMorphSubmission, CancellationToken, Task>?` | `null` | Async submission handler. While its task runs, the send button spins and the note is read-only; on completion the thank-you pill shows; on exception the panel stays open with ErrorMessage and the draft. Null accepts every submission immediately. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentMessage` | `string` | `not extracted` | Read-only current message state exposed by the component. |
| `CurrentMood` | `FeedbackMood?` | `not extracted` | Read-only current mood state exposed by the component. |
| `HasContent` | `bool` | `not extracted` | Read-only has content state exposed by the component. |
| `LastError` | `Exception?` | `not extracted` | Read-only last error state exposed by the component. |
| `State` | `FeedbackMorphState` | `not extracted` | Read-only state state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `FeedbackFace` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Upset` | `0` | Lowered brows and a deep frown. |
| `Sad` | `1` | A gentle frown. |
| `Neutral` | `2` | A straight mouth. |
| `Happy` | `3` | A soft smile. |
| `Delighted` | `4` | Smiling eyes and an open grin. |

### `FeedbackMood` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Identifier carried in Mood (e.g. "happy"). |
| `Label` | `string` | `—` | The face's name: shown in the caption under the faces and used as the button's accessible name. |
| `Value` | `int` | `—` | Numeric face index (0..4 matching FeedbackFace). |
| `Face` | `FeedbackFace` | `—` | The built-in drawing of the face. |
| `Prompt` | `string?` | `—` | Replaces the note's placeholder while this face is picked; null keeps Placeholder. |
| `GlyphPath` | `string?` | `—` | Optional custom 24 × 24 SVG stroke path data instead of Face; null draws the built-in face. |
| `Tag` | `object?` | `—` | Arbitrary user data attached to this mood. |

### `FeedbackMorphAlign` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Start` | `0` | The left edge: the panel grows to the right. |
| `Center` | `1` | The centre: the panel grows to both sides. |
| `End` | `2` | The right edge: the panel grows to the left. |

### `FeedbackMorphSide` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Bottom` | `0` | The panel grows downward; the button's top edge stays where it is. |
| `Top` | `1` | The panel grows upward; the button's bottom edge stays where it is (a button near the bottom of a page). |

### `FeedbackMorphState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Closed` | `0` |  |
| `Open` | `1` |  |
| `Sending` | `2` |  |
| `Submitting` | `2` |  |
| `Sent` | `3` |  |
| `Submitted` | `3` |  |

### `FeedbackMorphSubmission` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Mood` | `string?` | `—` | Text data supplied by the consuming application. |
| `MoodItem` | `FeedbackMood?` | `—` | The picked mood, or null when no face was picked. |
| `Message` | `string` | `—` | The note with surrounding white space removed (may be empty when a face was picked). |

## Related

- [Black hole](/arc/black-hole): Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.
- [Shatter button](/arc/shatter-button): Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.
- [Arming switch](/arc/arming-switch): Guarded two-step safety arming switch for critical actions.
- [Celebrate button](/arc/celebrate-button): Confetti-bursting milestone confirmation button.
- [Charge session](/arc/charge-session): EV/battery charging progress session readout with pulse.

## Source

- `src/AwA.Arc.Special.Motion/Loaders/FeedbackMorph.cs`
- NuGet package: `AwAUI.Arc.Special`
