---
title: "Dictation button"
summary: "Voice-to-text microphone dictation trigger with waveform."
---

<Demo name="Interactive voice composer with live word streaming" />

## When to use

`DictationButton` — Voice-to-text microphone dictation trigger with waveform.

- Use when you need voice-to-text microphone dictation trigger with waveform.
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
AwA.Arc.Special.Ai.ArcSpecialAiMultimodalControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Standalone DictationControl pill

Drop just the morphing 36→216 px dictation control into an existing input toolbar. Words stream via OnTranscriptChanged and finalize through OnCommitted.

<Demo name="Standalone DictationControl pill" />

### Blocked microphone & error recovery

When microphone permission is denied (DictationErrorCode.NotAllowed), the pill morphs into a Try again button with a mic-off glyph while the toolbar explains how to fix it. Press Escape to dismiss or click Try again.

<Demo name="Blocked microphone & error recovery" />

### Motion compliance (Reduced & Off)

Reduced motion keeps informative audio feedback by pulsing waveform bars in place along a centered hump profile without horizontal travel or pill spring overshoot. Motion Off renders still dots and instant face transitions.

<Demo name="Motion compliance (Reduced & Off)" />

## Anatomy and states

Use DictationButton as a drop-in AI chat composer with voice dictation, or embed DictationControl directly into your own custom input bar. Connect Recognizer to Whisper, Web Speech, or native OS speech APIs while keeping the 240 ms spring pill, 60 ms waveform ring buffer, and zero-rebuild rendering.

`DictationButton` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Error / Invalid**: surfaces semantic danger styling and validation feedback without shifting surrounding layout.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Voice-to-text chat composer card ported 1:1 from official `AwA.Arc.DictationButton` onto retained DrawingSurfaces driven by UIClock with zero per-frame DOM rebuilds: Integrated chrome-less multiline `DictationButtonField` (16/24 px, 1–6 lines, then scrolls) with seamless live-word streaming (settled words in `Foreground`, interim guesses in OKLab-mixed `InterimForeground`, 140 ms per-word fade-in, and selective refade of only corrected words).
- Morphing right-anchored recording pill (36 px ghost mic → 216 px `SurfaceMuted` pill via 240 ms critically damped spring) with pulsing recording ring, 60 ms traveling audio waveform ring buffer, tabular elapsed timer, Cancel, and Accent Insert/Transcribing spinner.
- Connect Recognizer to Whisper, Web Speech, or native OS speech APIs while keeping the 240 ms spring pill, 60 ms waveform ring buffer, and zero-rebuild rendering.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Responsive toolbar label with `Narrow` (<460 px), `Compact` (<400 px), and `Tiny` (≤360 px) breakpoints showing model mark, keyboard hints (`Enter to insert`, `Esc to cancel`), or error status.
- Full keyboard workflow (Space/Enter on mic, Enter anywhere while listening to insert, Esc to cancel/dismiss, Enter in field to send, Shift+Enter for newline), optional looping AutoPlay interrupted on first user interaction, Light/Dark OKLCH palette, and Full/Reduced/Off compliance.
- **ARIA attributes**: `aria-hidden`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Responsive toolbar label with `Narrow` (<460 px), `Compact` (<400 px), and `Tiny` (≤360 px) breakpoints showing model mark, keyboard hints (`Enter to insert`, `Esc to cancel`), or error status.
- **Performance**: Connect Recognizer to Whisper, Web Speech, or native OS speech APIs while keeping the 240 ms spring pill, 60 ms waveform ring buffer, and zero-rebuild rendering.

## API reference

Public properties and callbacks on `DictationButton`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `false` | Automatically starts a scripted dictation demo pass on mount (loops until first user interaction when LoopAutoPlay is true). |
| `ContainerWidthOverride` | `double?` | `null` | Optional explicit card width override (px) for deterministic responsive breakpoint verification. |
| `Disabled` | `bool` | `false` | Disables the field, mic, and send controls. |
| `IsPaused` | `bool` | `false` | Freezes all animations and simulation timers cleanly with zero active timers. |
| `Labels` | `DictationButtonLabels` | `Default` | Full localization table for tooltips, key hints, time formatter, error/short-error copy, and live-region announcements. |
| `LoopAutoPlay` | `bool` | `true` | When AutoPlay is true, loops listen → insert → send until pointer, key, or focus touches the card (default true). |
| `MaxDuration` | `double` | `120` | Alias for MaxDurationSeconds matching official `AwA.Arc.DictationButton.MaxDuration`. |
| `MaxDurationSeconds` | `double` | `120` | Maximum recording duration in seconds before auto-finalizing (0 or less disables the limit). |
| `Model` | `DictationModel?` | `null` | Rich model label (name + optional 24×24 SVG mark) at the start of the toolbar; overrides ModelName. |
| `ModelName` | `string?` | `"Whisper v3"` | Recognizer/assistant model name shown in the toolbar when Model is not explicitly set. Set both Model and ModelName to null/empty to hide the toolbar model label. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to active MotionLevel). |
| `Placeholder` | `string?` | `"Speak or type a message..."` | Placeholder shown when empty (set null to show none). |
| `Recognizer` | `IDictationRecognizer?` | `null` | Custom speech adapter supplying audio levels and cumulative transcripts. |
| `Simulation` | `SimulatedDictationRecognizer?` | `Built-in default` | Scripted offline speech simulation with interim guesses, self-corrections, and syllable levels. Set null explicitly to mark mic unavailable. |
| `Text` | `string?` | `null` | Initial or controlled text in the composer field. |
| `Phrases` | `IReadOnlyList<DictationPhrase>?` | `null` | Optional scripted phrases used by the built-in simulated recognizer. |
| `OnCancelled` | `Action?` | `null` | Invoked when an active dictation is cancelled. |
| `OnCommitted` | `Action<string>?` | `null` | Invoked when a dictation pass commits finalized text. |
| `OnDictationCommitted` | `Action<DictationCommittedEventArgs>?` | `null` | Invoked with rich DictationCommittedEventArgs when a dictation pass commits finalized text. |
| `OnDictationStatusChanged` | `Action<DictationStatusChangedEventArgs>?` | `null` | Invoked with rich DictationStatusChangedEventArgs (including error code) on status transitions. |
| `OnLiveTranscriptChanged` | `Action<DictationTranscriptEventArgs>?` | `null` | Invoked when live dictation interim/final transcript words update. |
| `OnReady` | `Action<DictationButton>?` | `null` | Invoked on mount with this component instance. |
| `OnSend` | `Action<string>?` | `null` | Invoked when the user sends the composed message. |
| `OnSendRequested` | `Action<DictationSendEventArgs>?` | `null` | Rich send handler supporting async Completion tasks with spinner state. |
| `OnSpeechEnded` | `Action?` | `null` | Invoked when the recognizer detects end of speech. |
| `OnStatusChanged` | `Action<DictationStatus>?` | `null` | Invoked when dictation status transitions. |
| `OnTranscriptChanged` | `Action<string>?` | `null` | Invoked whenever the composer text value changes (typing, commit, or clear after send). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `AutoPlays` | `bool` | `not extracted` | Read-only auto plays state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `Controller` | `DictationController` | `not extracted` | Read-only controller state exposed by the component. |
| `CurrentText` | `string` | `not extracted` | Read-only current text state exposed by the component. |
| `Elapsed` | `TimeSpan` | `not extracted` | Read-only elapsed state exposed by the component. |
| `Error` | `DictationErrorCode?` | `not extracted` | Read-only error state exposed by the component. |
| `IsAutoPlaying` | `bool` | `not extracted` | Read-only is auto playing state exposed by the component. |
| `IsLoopActive` | `bool` | `not extracted` | Read-only is loop active state exposed by the component. |
| `IsSending` | `bool` | `not extracted` | Read-only is sending state exposed by the component. |
| `LabelKind` | `string` | `not extracted` | Read-only label kind state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | Read-only last announcement state exposed by the component. |
| `Level` | `double` | `not extracted` | Read-only level state exposed by the component. |
| `Status` | `DictationStatus` | `not extracted` | Read-only status state exposed by the component. |
| `TimerText` | `string` | `not extracted` | Read-only timer text state exposed by the component. |
| `Transcript` | `DictationTranscript` | `not extracted` | Read-only transcript state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `DictationButtonLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Dictate` | `string` | `—` | Accessible name and tooltip of the mic. |
| `Cancel` | `string` | `—` | Accessible name and tooltip of the pill's cancel button. |
| `Insert` | `string` | `—` | Accessible name and tooltip of the pill's insert button. |
| `Transcribing` | `string` | `—` | Accessible name and tooltip of the insert button while the last words settle. |
| `TryAgain` | `string` | `—` | The button that retries after a denied or failed start. |
| `Send` | `string` | `—` | Accessible name and tooltip of the send button. |
| `Field` | `string` | `—` | Accessible name of the composer's field. |
| `Elapsed` | `string` | `—` | Accessible name of the elapsed time. |
| `InsertKey` | `string` | `—` | The key cap of the insert hint. |
| `InsertHint` | `string` | `—` | The words after the insert key cap. |
| `CancelKey` | `string` | `—` | The key cap of the cancel hint. |
| `CancelHint` | `string` | `—` | The words after the cancel key cap. |
| `Time` | `Func<TimeSpan, string>` | `—` | The elapsed time in the pill: "0:07", "1:05". |
| `Error` | `Func<DictationErrorCode, string>` | `—` | What an error says in the toolbar, with where to fix it. |
| `ErrorShort` | `Func<DictationErrorCode, string>` | `—` | The short form of an error, for a narrow composer (under 400px). |
| `ListeningAnnouncement` | `string` | `—` | Announced when listening starts. |
| `SimulatedAnnouncement` | `string` | `—` | Announced when listening starts with the simulated recognizer. |
| `TranscribingAnnouncement` | `string` | `—` | Announced while the last words settle. |
| `InsertedAnnouncement` | `Func<int, string>` | `—` | Announced after an insert, from the word count. |
| `CancelledAnnouncement` | `string` | `—` | Announced when the dictation is cancelled. |

### `DictationCommittedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | The final text, trimmed. |
| `WordCount` | `int` | `—` | Numeric value supplied by the consuming application. |

### `DictationController` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Recognizer` | `IDictationRecognizer?` | `—` | The speech source; null makes every start fail with Unsupported. |
| `MaxDuration` | `TimeSpan` | `—` | How long listening may run before it stops and inserts on its own; zero or less turns the limit off. |
| `Status` | `DictationStatus` | `—` | Where the dictation currently is. |
| `Transcript` | `DictationTranscript` | `—` | The live transcript of the current session (empty when idle). |
| `Error` | `DictationErrorCode?` | `—` | The error of a denied or failed dictation, otherwise null. |
| `Level` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Elapsed` | `TimeSpan` | `—` | How long the current session has listened; stops counting when listening stops. |
| `IsActive` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsSimulated` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `DictationErrorCode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `NotAllowed` | `0` | The person or the system blocked the microphone. The status becomes Denied. |
| `Unsupported` | `1` | Speech recognition is not available on this platform or in this app. |
| `NoSpeech` | `2` | The recognizer heard no speech. |
| `AudioCapture` | `3` | No microphone was found, or it could not be opened. |
| `Network` | `4` | The speech service could not be reached. |
| `Failed` | `5` | Any other failure. |

### `DictationModel` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | The model's name. |
| `Mark` | `SvgDocument?` | `—` | A 24 × 24 stroked glyph before the name; defaults to Sparkles when null. |

### `DictationPhrase` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | The final text, trimmed. |
| `Guess` | `string?` | `—` | Text data supplied by the consuming application. |

### `DictationSendEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | The final text, trimmed. |
| `Completion` | `Task?` | `—` | The sending task; the field clears when it completes without an exception. |
| `Handled` | `bool` | `—` | Set true if the handler completed synchronously without supplying a Completion task. |

### `DictationStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Nothing is recorded; the mic waits. |
| `Starting` | `1` | The recognizer is starting (asking for the microphone). |
| `Listening` | `2` | Audio flows: the pill shows the waveform and the timer, words stream in. |
| `Processing` | `3` | Listening stopped; the recognizer settles the last words before they are inserted. |
| `Finalizing` | `3` | Backward-compatible alias for Processing. |
| `Error` | `4` | The error code for Denied and Error, otherwise null. |
| `Denied` | `5` | The microphone is blocked (NotAllowed). |

### `DictationStatusChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Status` | `DictationStatus` | `—` | The current status. |
| `Error` | `DictationErrorCode?` | `—` | The error code for Denied and Error, otherwise null. |

### `DictationTranscript` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Final` | `string` | `—` | Text data supplied by the consuming application. |
| `Interim` | `string` | `—` | Text data supplied by the consuming application. |
| `IsEmpty` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |

### `DictationTranscriptEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Transcript` | `DictationTranscript` | `—` | The cumulative transcript so far. |
| `Final` | `string` | `—` | Text data supplied by the consuming application. |
| `Interim` | `string` | `—` | Text data supplied by the consuming application. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Multimodal/Ai/DictationButton.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
