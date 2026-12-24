---
title: "Dictation button"
summary: "A voice-to-text chat composer where the microphone springs into a recording pill with a live waveform, elapsed timer, Cancel, and Insert while words stream in muted until settled."
---

<Demo name="Interactive voice composer with live word streaming" />

## When to use

`DictationButton` pairs a multiline composer field with an in-place voice dictation control. Pressing the microphone button springs it leftward into a `216 px` recording pill containing Cancel, a live traveling audio waveform, a tabular elapsed timer, and Insert—which occupies the mic's exact anchor so the next tap sits right under the pointer. Spoken words stream directly into the field in real time, showing interim guesses in an OKLab-mixed muted tone before settling into full foreground ink.

- **Chat and agent composers**: streamline long prompts, mobile or touch entry, and accessibility-first workflows where speaking is faster than typing.
- **Notes, comments, and support replies**: let users dictate a draft, review or edit interim corrections, and press Enter to send.
- **Existing input bars**: embed the standalone `DictationControl` pill directly inside your own toolbar while keeping the `240 ms` critically damped spring and waveform ring buffer.

## When not to use

- **Full-duplex voice conversations**: use [Voice orb](/arc/voice-orb) with call controls when the assistant replies with live audio rather than text insertion.
- **Saving raw audio recordings**: use [Voice recorder](/arc/voice-recorder); dictation transcribes into text and discards the audio stream.
- **Full prompt boxes with file attachments and tool toggles**: use [AI composer](/arc/ai-composer) when users need attachments, prompt tools, and a model switcher in the same bar.

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiMultimodalControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Special.Ai

<DictationButton Placeholder="Speak or type a message..."
                MaxDuration="60"
                ModelName="Whisper v3"
                OnSendRequested="@HandleSend"
                OnCommitted="@HandleCommitted" />
```

### Programmatic C# usage

```csharp
@using AwA.Arc.Special.Ai

var composer = new DictationButton
{
    Placeholder = "Message...",
    MaxDuration = 60,
    Model = new DictationModel("Whisper v3"),
    Recognizer = new MyPlatformRecognizer(),
    OnSendRequested = e =>
    {
        // The send button spins until Completion finishes; the field clears on success.
        e.Completion = chatService.SendAsync(e.Text);
    },
    OnDictationCommitted = e => Analytics.Track("dictation_committed", e.WordCount),
};
```

`Text` and `CurrentText` stay synchronized across typing, dictated insertions, and clearing after send. When `Recognizer` is `null` and `Simulation` is explicitly set to `null`, pressing the mic reports `DictationErrorCode.Unsupported`. Leaving `Simulation` at its default plays scripted speech phrases with simulated interim guesses and self-corrections for previews and prototyping—never sending audio anywhere.

### Anatomy

1. **Card**: a bordered `Surface` composer card that stretches to fill its container width.
2. **Field**: integrated chrome-less multiline editor (`16/24 px`, growing from `1` to `6` lines before scrolling) with settled text in foreground ink and interim recognizer guesses in OKLab-mixed `InterimForeground`.
3. **Toolbar (`36 px`)**: left-aligned status label (displaying `Model`, live keyboard hints during listening, or error guidance), the morphing dictation slot, and the accent Send button.
4. **Recording pill (`216 × 36 px`)**: `28 px` Cancel button, `60 ms` traveling waveform bar meter, tabular elapsed timer, and `28 px` accent Insert button (which morphs into a transcribing spinner while finalizing).

### States

| `Status` | Dictation slot | Toolbar label |
| --- | --- | --- |
| `Idle` | `36 px` ghost microphone button | `Model` / `ModelName` |
| `Starting` | `216 px` pill with resting waveform dots | Keyboard hints (`Enter` to insert, `Esc` to cancel) |
| `Listening` | `216 px` pill with live waveform and elapsed timer | Keyboard hints |
| `Processing` | `216 px` pill with spinning Transcribing indicator | `Model` / `ModelName` |
| `Denied` | `Try again` pill with mic-off glyph | `"Microphone blocked in system settings"` |
| `Error` | `Try again` pill with alert glyph | Short actionable error message |

### Custom speech recognizers and simulation

Implement `IDictationRecognizer` to bridge Whisper, Web Speech, or native OS dictation APIs: `StartAsync` resolves once audio flows (or throws `DictationException` with `DictationErrorCode.NotAllowed` when blocked), streams levels and cumulative transcripts via `DictationHandlers`, and returns the final text from `StopAsync`.

```csharp
public sealed class MyPlatformRecognizer : IDictationRecognizer
{
    public async Task<IDictationSession> StartAsync(DictationHandlers handlers, CancellationToken cancellationToken)
    {
        var engine = await SpeechEngine.OpenAsync(cancellationToken)
            ?? throw new DictationException(DictationErrorCode.NotAllowed);
        engine.Result += (final, interim) => handlers.OnTranscript(final, interim);
        engine.Level += level => handlers.OnLevel(level);
        engine.UtteranceEnded += () => handlers.OnSpeechEnd();
        engine.Failed += code => handlers.OnError(code);
        cancellationToken.Register(engine.Dispose);
        return engine;
    }
}
```

## Examples

### Standalone DictationControl pill

Embed `DictationControl` directly inside any custom composer toolbar when you already own the input field. It shares the same `DictationController` state machine, streaming updates via `OnTranscriptChanged`, finalized inserts via `OnCommitted`, and cancellations via `OnCancelled`.

<Demo name="Standalone DictationControl pill" />

### Blocked microphone & error recovery

When the recognizer raises `DictationErrorCode.NotAllowed` (or `SimulatedDictationRecognizer.Deny` is `true`), the slot morphs to **Try again** with a mic-off icon while the toolbar explains where to grant access. Pressing `Escape` dismisses the error state cleanly back to `Idle`.

<Demo name="Blocked microphone & error recovery" />

### Motion compliance (Reduced & Off)

Responsive breakpoints follow card width: keyboard hints hide below `460 px`, error copy shortens below `400 px`, and at `<= 360 px` the toolbar label yields so the `216 px` recording pill never reflows mid-utterance. Under `ArcMotionLevel.Reduced`, waveform bars pulse in place along a centered profile without horizontal travel or pill spring overshoot; under `ArcMotionLevel.Off`, bars rest as static dots and all faces snap immediately.

<Demo name="Motion compliance (Reduced & Off)" />

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`OnCancelled`, `OnCommitted`, `OnDictationCommitted`, `OnDictationStatusChanged`, `OnLiveTranscriptChanged`, `OnReady`, `OnSend`, `OnSendRequested`, `OnSpeechEnded`, `OnStatusChanged`, `OnTranscriptChanged`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

All retained `DrawingSurface` layers run on a single `UIClock` frame loop with zero per-frame DOM rebuilds and stop cleanly when settled or paused (`IsPaused`):

| Change | `Full` | `Reduced` | `Off` |
| --- | --- | --- | --- |
| Mic to recording pill | Width springs leftward (`36 → 216 px`, `240 ms` critically damped, no bounce) | Snaps immediately | Snaps immediately |
| Pill to `Try again` | Width springs smoothly to measured button label width | Snaps immediately | Snaps immediately |
| Slot face swap & toolbar label | Crossfades (`100 ms` out, `160 ms` in with `2 px` rise on label) | Short crossfade | Snaps immediately |
| Word arrival & correction | New words fade in over `140 ms`; corrected guesses refade only changed words | Appears immediately | Appears immediately |
| Waveform meter | `60 ms` ring buffer travels right-to-left and settles to dots on stop | Bars pulse in place | Resting dots |

## Accessibility and keyboard

- A polite live region (`aria-live="polite"`) announces listening start (and simulated status), transcribing, inserted word count, cancellation, sending, and errors without flooding screen readers with per-word updates.
- Every state pairs icons with visible text or `aria-label` tooltips (`Dictate`, `Cancel`, `Insert`, `Transcribing`, `Send`), and the decorative waveform sets `aria-hidden="true"`.
- Focus moves logically with the workflow: activating the mic moves focus to Insert, inserting returns focus to the end of the text field, cancelling returns focus to the mic, and denied/failed starts focus `Try again`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` / `Space` (on Mic) | Starts dictation and moves focus to Insert. |
| `Enter` (while Listening) | Stops listening and inserts the transcript from anywhere inside the card. |
| `Escape` | Cancels an active dictation and discards interim words, or dismisses the error state on `Try again`. |
| `Enter` / `Shift+Enter` (in Field) | `Enter` sends the composed message; `Shift+Enter` inserts a newline. |
| `Tab` / `Shift+Tab` | Moves through Cancel, Insert, and Send while skipping hidden faces of the dictation slot. |

## API reference

Public properties and callbacks on `DictationButton`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `false` | Automatically starts a scripted dictation demo pass on mount. |
| `ContainerWidthOverride` | `double?` | `null` | Optional explicit card width override (px) for deterministic responsive testing. |
| `Disabled` | `bool` | `false` | Disables the field, mic, and send controls. |
| `IsPaused` | `bool` | `false` | Freezes all animations and simulation timers cleanly with zero active timers. |
| `Labels` | `DictationButtonLabels` | `Default` | Full localization table for tooltips, key hints, time formatter, error copy, and announcements. |
| `LoopAutoPlay` | `bool` | `true` | Loops listen → insert → send while `AutoPlay` is `true` until first user interaction. |
| `MaxDuration` | `double` | `120` | Alias for `MaxDurationSeconds`. |
| `MaxDurationSeconds` | `double` | `120` | Maximum recording duration in seconds before auto-finalizing (`<= 0` disables the limit). |
| `Model` | `DictationModel?` | `null` | Rich model label (name + optional 24 × 24 SVG mark) at the start of the toolbar; overrides `ModelName`. |
| `ModelName` | `string?` | `"Whisper v3"` | Recognizer or assistant model name shown in the toolbar when `Model` is `null`. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (`Full`, `Reduced`, `Off`). |
| `Placeholder` | `string?` | `"Speak or type a message..."` | Placeholder shown when the field is empty. |
| `Recognizer` | `IDictationRecognizer?` | `null` | Custom speech recognizer supplying audio levels and cumulative transcripts. |
| `Simulation` | `SimulatedDictationRecognizer?` | `Built-in default` | Scripted offline speech simulation; set explicitly to `null` to report `Unsupported` without a recognizer. |
| `Text` | `string?` | `null` | Initial or controlled text in the composer field. |
| `Phrases` | `IReadOnlyList<DictationPhrase>?` | `null` | Optional scripted phrases used by the built-in simulated recognizer. |
| `OnCancelled` | `Action?` | `null` | Invoked when an active dictation is cancelled. |
| `OnCommitted` | `Action<string>?` | `null` | Invoked when a dictation pass commits finalized text. |
| `OnDictationCommitted` | `Action<DictationCommittedEventArgs>?` | `null` | Invoked with `DictationCommittedEventArgs` (trimmed text and word count) on commit. |
| `OnDictationStatusChanged` | `Action<DictationStatusChangedEventArgs>?` | `null` | Invoked with `DictationStatusChangedEventArgs` (including `DictationErrorCode`) on status transitions. |
| `OnLiveTranscriptChanged` | `Action<DictationTranscriptEventArgs>?` | `null` | Invoked when live interim/final transcript words update. |
| `OnReady` | `Action<DictationButton>?` | `null` | Invoked on mount with this component instance. |
| `OnSend` | `Action<string>?` | `null` | Invoked when the user sends the composed message. |
| `OnSendRequested` | `Action<DictationSendEventArgs>?` | `null` | Rich send handler supporting async `Completion` tasks with send-button spinner state. |
| `OnSpeechEnded` | `Action?` | `null` | Invoked when the recognizer detects end of speech. |
| `OnStatusChanged` | `Action<DictationStatus>?` | `null` | Invoked when dictation status transitions. |
| `OnTranscriptChanged` | `Action<string>?` | `null` | Invoked whenever the composer text value changes (typing, commit, or clear after send). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `AutoPlays` | `bool` | `Read-only` | Read-only flag indicating whether `AutoPlay` is eligible to run. |
| `BuildCount` | `int` | `Read-only` | Read-only build count telemetry (stays constant across listening frames). |
| `Controller` | `DictationController` | `Read-only` | Read-only underlying headless dictation state machine. |
| `CurrentText` | `string` | `Read-only` | Read-only committed text currently in the composer field. |
| `Elapsed` | `TimeSpan` | `Read-only` | Read-only elapsed recording duration of the active session. |
| `Error` | `DictationErrorCode?` | `Read-only` | Read-only error code when in `Denied` or `Error` status. |
| `IsAutoPlaying` | `bool` | `Read-only` | Read-only flag indicating whether an autoplay demo pass is currently running. |
| `IsLoopActive` | `bool` | `Read-only` | Read-only flag indicating whether the internal `UIClock` frame loop is active. |
| `IsSending` | `bool` | `Read-only` | Read-only flag indicating whether a send operation is in progress. |
| `LabelKind` | `string` | `Read-only` | Read-only active toolbar label kind (`"model"`, `"hints"`, `"error"`, or `"none"`). |
| `LastAnnouncement` | `string` | `Read-only` | Read-only most recent live-region announcement string. |
| `Level` | `double` | `Read-only` | Read-only instantaneous normalized audio level (`0..1`). |
| `Status` | `DictationStatus` | `Read-only` | Read-only current dictation lifecycle status. |
| `TimerText` | `string` | `Read-only` | Read-only formatted elapsed timer string shown in the pill. |
| `Transcript` | `DictationTranscript` | `Read-only` | Read-only live cumulative transcript (`Final` and `Interim`). |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring pill morphing, traveling waveform, and per-word fade-ins. |
| `Reduced` | `1` | Reduced motion: instant size changes and in-place pulsing waveform bars. |
| `Off` | `2` | Motion disabled: static resting dots and instant state transitions. |

### `DictationButtonLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Dictate` | `string` | `—` | Accessible name and tooltip of the microphone trigger button. |
| `Cancel` | `string` | `—` | Accessible name and tooltip of the pill's cancel button. |
| `Insert` | `string` | `—` | Accessible name and tooltip of the pill's insert button. |
| `Transcribing` | `string` | `—` | Accessible name and tooltip of the insert button while finalizing trailing words. |
| `TryAgain` | `string` | `—` | Button label shown to retry after a denied or failed start. |
| `Send` | `string` | `—` | Accessible name and tooltip of the send button. |
| `Field` | `string` | `—` | Accessible name of the composer text field. |
| `Elapsed` | `string` | `—` | Accessible name of the elapsed recording timer. |
| `InsertKey` | `string` | `—` | Key cap label shown in the insert hint (`"Enter"`). |
| `InsertHint` | `string` | `—` | Hint text following `InsertKey` (`"to insert"`). |
| `CancelKey` | `string` | `—` | Key cap label shown in the cancel hint (`"Esc"`). |
| `CancelHint` | `string` | `—` | Hint text following `CancelKey` (`"to cancel"`). |
| `Time` | `Func<TimeSpan, string>` | `—` | Formats the pill's elapsed recording time (`"0:07"`, `"1:05"`). |
| `Error` | `Func<DictationErrorCode, string>` | `—` | Full toolbar error message including recovery guidance. |
| `ErrorShort` | `Func<DictationErrorCode, string>` | `—` | Shortened error message used below `400 px` width. |
| `ListeningAnnouncement` | `string` | `—` | Live-region announcement spoken when listening starts. |
| `SimulatedAnnouncement` | `string` | `—` | Live-region announcement spoken when listening starts with simulation. |
| `TranscribingAnnouncement` | `string` | `—` | Live-region announcement spoken while settling trailing words. |
| `InsertedAnnouncement` | `Func<int, string>` | `—` | Live-region announcement spoken after insert from the inserted word count. |
| `CancelledAnnouncement` | `string` | `—` | Live-region announcement spoken when dictation is cancelled. |

### `DictationCommittedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | Final committed transcript text, trimmed. |
| `WordCount` | `int` | `—` | Number of words inserted in this dictation pass. |

### `DictationController` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Recognizer` | `IDictationRecognizer?` | `—` | Active speech source; `null` makes starts fail with `Unsupported`. |
| `MaxDuration` | `TimeSpan` | `—` | Maximum listening duration before auto-inserting; zero or negative disables the cap. |
| `Status` | `DictationStatus` | `—` | Current lifecycle status of the dictation session. |
| `Transcript` | `DictationTranscript` | `—` | Live cumulative transcript of the current session (empty when idle). |
| `Error` | `DictationErrorCode?` | `—` | Error code for `Denied` or `Error` states, otherwise `null`. |
| `Level` | `double` | `—` | Normalized audio input level (`0..1`) driving the waveform. |
| `Elapsed` | `TimeSpan` | `—` | Elapsed listening duration; freezes once listening stops. |
| `IsActive` | `bool` | `—` | Whether a dictation session is currently starting, listening, or processing. |
| `IsSimulated` | `bool` | `—` | Whether the active session is driven by a `SimulatedDictationRecognizer`. |

### `DictationErrorCode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `NotAllowed` | `0` | Microphone permission denied by user or system; transitions status to `Denied`. |
| `Unsupported` | `1` | Speech recognition is unavailable on this platform or no recognizer was supplied. |
| `NoSpeech` | `2` | Recognizer detected no spoken input. |
| `AudioCapture` | `3` | No microphone hardware found or audio stream failed to open. |
| `Network` | `4` | Speech recognition service could not be reached. |
| `Failed` | `5` | Uncategorized recognition failure. |

### `DictationModel` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display name shown in the toolbar. |
| `Mark` | `SvgDocument?` | `—` | Optional 24 × 24 stroked glyph preceding the name; defaults to Sparkles when `null`. |

### `DictationPhrase` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | Settled phrase text emitted after interim guessing. |
| `Guess` | `string?` | `—` | Optional misheard interim text streamed first before self-correcting to `Text`. |

### `DictationSendEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | Trimmed message text submitted from the composer. |
| `Completion` | `Task?` | `—` | Optional async send task; displays a spinner and clears the field when it resolves cleanly. |
| `Handled` | `bool` | `—` | Set `true` if the send was handled synchronously without assigning `Completion`. |

### `DictationStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Resting state; microphone button waits for activation. |
| `Starting` | `1` | Recognizer is opening the microphone stream. |
| `Listening` | `2` | Audio is streaming; pill displays live waveform, timer, and words appear in the field. |
| `Processing` | `3` | Listening stopped; recognizer finalizes trailing words before insertion. |
| `Finalizing` | `3` | Backward-compatible alias for `Processing`. |
| `Error` | `4` | Recognition failed with a non-permission `DictationErrorCode`. |
| `Denied` | `5` | Microphone access was blocked (`NotAllowed`). |

### `DictationStatusChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Status` | `DictationStatus` | `—` | New dictation lifecycle status. |
| `Error` | `DictationErrorCode?` | `—` | Associated `DictationErrorCode` when `Status` is `Denied` or `Error`. |

### `DictationTranscript` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Final` | `string` | `—` | Settled words confirmed by the recognizer. |
| `Interim` | `string` | `—` | Unsettled live guess words subject to revision. |
| `IsEmpty` | `bool` | `—` | Whether both `Final` and `Interim` are empty. |
| `Text` | `string` | `—` | Combined `Final` and `Interim` transcript text. |

### `DictationTranscriptEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Transcript` | `DictationTranscript` | `—` | Cumulative live transcript snapshot. |
| `Final` | `string` | `—` | Settled portion of the transcript. |
| `Interim` | `string` | `—` | Current interim guess portion of the transcript. |

## Related

- [AI composer](/arc/ai-composer): Full prompt composer with attachments, tools, and model menu.
- [Voice orb](/arc/voice-orb): Full-duplex conversational voice assistant visualizer.
- [Voice recorder](/arc/voice-recorder): Audio capture control for keeping recorded voice memos.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent status](/arc/agent-status): Compact live agent activity status pill.

## Source

- `src/AwA.Arc.Special.Ai.Multimodal/Ai/DictationButton.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
