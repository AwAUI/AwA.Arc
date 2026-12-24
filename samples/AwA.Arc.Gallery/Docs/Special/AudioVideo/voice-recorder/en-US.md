---
title: "Voice recorder"
summary: "A voice note composer with a live scrolling waveform, review playback and scrubbing, and a bubble thread that morphs sent takes straight into the conversation."
---

<Demo name="VoiceRecorder" />

## When to use

`VoiceRecorder` pairs a scrollable thread of voice bubbles with a morphing composer bar at the bottom. A tap stretches the 48 px mic button into a recording capsule with a breathing rose REC dot, a tabular `m:ss.d` timer, and a live 90 ms scrolling waveform. Stopping transitions the capsule in place to a 40-bar scrubbable review player; sending morphs the capsule upward into the thread as your newest voice bubble, while trash or `Escape` folds it smoothly back into the mic button.

- **Asynchronous voice replies in a thread**: customer support chats, team discussions, or field updates between a client and contractor.
- **Hands-busy or mobile contexts**: typing long explanations is slow on a phone, at a counter, or on site.
- **Review-before-send workflows**: speakers preview and scrub their take before committing it to the conversation.
- **Mixed incoming and outgoing threads**: incoming messages align left with a 28 px avatar or initials, while your own takes align right.

## When not to use

- **Music, podcasts, or long-form media**: use [Now playing](/arc/now-playing) or [Audio player](/arc/audio-player) with full queue and playlist controls.
- **Live hands-free conversational AI**: use [Voice orb](/arc/voice-orb) for real-time turn-taking with live captions.
- **Confirming a destructive action by holding**: use [Hold to confirm](/arc/hold-to-confirm).
- **Live dictation directly into a text input**: use [Dictation button](/arc/dictation-button).
- **Reading a written reply aloud**: use [Speech player](/arc/speech-player).

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and Special Visuals controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Special

<VoiceRecorder Messages="@threadMessages"
               ShowHeader="true"
               ContactName="Tomas Novak"
               Topic="Garden fence"
               MaxDuration="@TimeSpan.FromSeconds(60)"
               Label="Voice messages with Tomas Novak"
               Style="max-width: 416px; height: 408px;" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Special;

var recorder = new VoiceRecorder
{
    Messages = VoiceRecorderSamples.Thread(),
    ShowHeader = true,
    ContactName = "Tomas Novak",
    Topic = "Garden fence",
    MaxDuration = TimeSpan.FromSeconds(60),
    SentMeta = "Just now",
    Variant = VoiceRecorderVariant.Card,
    Style = "max-width: 416px; height: 408px;",
    OnMessageSent = msg => store.Save(msg),
    OnCancelled = msg => logger.Info($"Discarded {msg.Duration}"),
};
```

### Messages and waveform peaks

A thread is an ordered `IReadOnlyList<VoiceRecorderMessage>` (oldest first). A message with `From` or `Avatar` is treated as incoming (`IsIncoming == true`): left-aligned with a 28 px circle (the `Avatar` bitmap, or initials from `From`) in a muted bubble with a foreground play button. Messages without either align right as your own bubble in foreground fill with a surface play button. `Meta` renders the 12 px caption beneath the bubble (`"10:12 AM"`, `"Just now"`).

```csharp
var message = new VoiceRecorderMessage(
    Id: "fence-1",
    Duration: TimeSpan.FromSeconds(14),
    Peaks: VoiceRecorderPeaks.Generate(seed: 1, seconds: 14),
    From: "Tomas Novak",
    Meta: "10:12 AM");
```

`Peaks` holds normalized bar heights from `0.12` (silence) to `0.98`. Bubbles render `14 + 1.3 × seconds` bars (clamped 18–36 via `VoiceRecorderPeaks.BarCount`), so longer messages naturally produce wider bubbles up to ~20 s. Use `VoiceRecorderPeaks.Resample` to convert raw audio level samples into bar peaks, or `VoiceRecorderPeaks.Generate` for deterministic simulated waveforms.

### Recording, review, and microphone input

- **Recording**: shows a rose dot breathing every 1.2 s, a `m:ss.d` timer, and a live waveform adding one bar every 90 ms as older bars glide left and fade at the left edge. `MaxDuration` (default 60 s, min 1 s) automatically stops recording and enters `Review`.
- **Review**: keeps the capsule footprint and crossfades to a play/pause button, a 40-bar scrubbable waveform, and total duration. Pressing anywhere on the waveform seeks without starting playback.
- **Audio capture**: supply `LevelSource` (`double (int take, int sample)`) to feed real 90 ms input levels (`0..1`) from your microphone pipeline; when `null`, `VoiceRecorderPeaks.Levels` generates a deterministic voice seeded by the take index.
- **Imperative control**: capture the component instance via `OnReady` to invoke `StartRecording()`, `StopRecording()`, `Send()`, `Discard()`, `ResetMessages(...)`, `PlayMessage(id)`, `PauseMessage(id)`, `SeekMessage(id, fraction)`, `ToggleReviewPlayback()`, or `SeekReview(fraction)`.

Only one audio clip plays at a time: starting a bubble pauses any other playing bubble or review preview, and starting a new recording pauses all playback.

## Anatomy and states

1. **Header** (optional): custom `Header` node or built-in avatar/contact/topic bar above a 1 px hairline (`ShowHeader="true"`).
2. **Thread**: bottom-aligned scrollable `role="list"` of voice bubbles with hidden scrollbar.
3. **Bubble**: 44 px pill with a 32 px play/pause button, dual-tone scrubbable waveform (played solid, unplayed at 28%), and formatted duration.
4. **Meta line**: 12 px muted timestamp or status caption under a bubble.
5. **Composer**: idle hint + 48 px mic button; trash + live/review capsule + stop/send button during `Recording` and `Review`.
6. **Live status region**: hidden polite live region announcing recording start, recorded length, send, and discard.

### Content guidelines

Keep the idle hint to a single short line describing what tapping does. Use concise times or relative labels in `Meta` (`"10:16 AM"`, `"Just now"`), and name the conversation participant in `Label` (`"Voice messages with Tomas Novak"`).

### Best practices

- Persist newly sent messages inside `OnMessageSent`; the control only appends them to its internal thread list.
- Give `VoiceRecorder` an explicit height (or flex-constrained parent) so the thread scrolls rather than growing the whole card.
- Use `VoiceRecorderVariant.Plain` inside panels, drawers, or phone-width columns that already provide their own frame.
- Keep `LevelSource` lightweight—it runs on the UI clock every 90 ms while recording.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Composer morph**: the 48 px mic button stretches into the recording capsule (and folds back on discard) on a critically damped spring preserving velocity on mid-flight reversal; trash and stop/send buttons pop in from 70% scale and fade out at 120 ms on exit.
- **Row crossfades & live bars**: hint, recording, and review rows crossfade with a 2 px blur (120 ms out, 240 ms in after 50 ms); live recording bars slide left at ~55 px/s and grow over ~110 ms.
- **Send fly-in**: sending morphs the capsule into the new bubble position on the morph spring while the thread glides to the bottom over ~130 ms and the mic returns from 80% scale.
- Honors `ArcThemeManager.MotionLevel` (and `MotionLevelOverride`): **Full** runs all springs, glides, and blur fades; **Reduced** skips capsule/bubble springs and steps live bars per 90 ms sample; **Off** snaps immediately and stills the breathing dot. Zero per-frame DOM rebuilds occur.

## Accessibility and keyboard

- The root region carries `Label` (`"Voice messages"`), the message thread carries `role="list"`, and every button exposes dynamic accessible labels (`"Record voice note"`, `"Stop recording at 0:04"`, `"Discard voice note"`, `"Send voice note"`, `"Play preview"`, and per-message play/pause labels).
- A polite live region announces recording start, recorded duration, sent, and discarded events; decorative waveforms, timers, and the REC dot use `aria-hidden="true"`.
- Focus follows the composer flow: mic hands focus to stop, stop to send, and send/discard back to the mic.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves through header controls, bubble play buttons, and active composer buttons (mic when idle; trash + stop while recording; trash + play preview + send while reviewing) |
| `Enter` / `Space` | Activates the focused button |
| `Escape` | While recording or reviewing anywhere inside `VoiceRecorder`, discards the take and returns focus to the mic button |

## API reference

Public properties and callbacks on `VoiceRecorder`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ContactName` | `string` | `"Tomas Novak"` | Built-in header contact name. |
| `Label` | `string` | `"Voice messages"` | Accessible label for the voice recorder region. |
| `Labels` | `VoiceRecorderLabels` | `VoiceRecorderLabels` | Localized visible and accessible copy. |
| `MaxDuration` | `TimeSpan` | `60s` | Maximum allowed recording duration (coerced to at least 1 second). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `SentMeta` | `string?` | `"Just now"` | Meta line rendered beneath newly sent bubbles. |
| `ShowHeader` | `bool` | `false` | Renders the built-in contact header when `true` (or when `ContactName`/`Topic` are customized without `Header`). |
| `Topic` | `string` | `"Garden fence"` | Built-in header topic subtitle. |
| `Variant` | `VoiceRecorderVariant` | `VoiceRecorderVariant.Card` | Framing variant (`Card` bordered surface or `Plain` frameless). |
| `Messages` | `IReadOnlyList<VoiceRecorderMessage>?` | `null` | Initial voice messages in the thread; `null` defaults to `VoiceRecorderSamples.Thread()`. |
| `Header` | `Node?` | `null` | Optional custom header node above the thread, separated by a 1 px hairline. |
| `LevelSource` | `VoiceRecorderLevelSource?` | `null` | Supplies 90 ms input levels (`0..1`) while recording; `null` uses deterministic simulated speech. |
| `OnCancelled` | `Action<VoiceRecorderMessage>?` | `null` | Invoked when a recording or review take is discarded. |
| `OnMessageSent` | `Action<VoiceRecorderMessage>?` | `null` | Invoked when a recorded take is sent. |
| `OnPhaseChanged` | `Action<VoiceRecorderPhase>?` | `null` | Invoked whenever `Phase` transitions. |
| `OnReady` | `Action<VoiceRecorder>?` | `null` | Invoked once mounted with this instance for imperative control. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Optional inline CSS style merged onto the root container (e.g., `max-width`/`height`). |
| `Elapsed` | `TimeSpan` | `read-only` | Duration of the active recording or review take (`TimeSpan.Zero` when idle). |
| `Phase` | `VoiceRecorderPhase` | `read-only` | Current composer phase (`Idle`, `Recording`, or `Review`). |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring morphs, live scrolling bars, blur crossfades, and bubble fly-in. |
| `Reduced` | `1` | Instant capsule transitions, fade-only buttons, and stepped waveform updates. |
| `Off` | `2` | All motion disabled; state changes snap immediately with a still REC dot. |

### `VoiceRecorderLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Hint` | `string` | `—` | Hint text next to the mic button when idle. |
| `Record` | `string` | `—` | Accessible name of the mic record button. |
| `StopAt` | `Func<string, string>` | `—` | Accessible name of the stop button including elapsed `m:ss` time. |
| `Discard` | `string` | `—` | Accessible name of the trash discard button. |
| `Send` | `string` | `—` | Accessible name of the send button. |
| `PlayPreview` | `string` | `—` | Accessible name of the review play button. |
| `PausePreview` | `string` | `—` | Accessible name of the review pause button. |
| `PlayIncoming` | `Func<string, string, string>` | `—` | Accessible name of an incoming bubble's play button (`sender`, `duration`). |
| `PauseIncoming` | `Func<string, string, string>` | `—` | Accessible name of an incoming bubble's pause button (`sender`, `duration`). |
| `PlayOwn` | `Func<string, string>` | `—` | Accessible name of your own bubble's play button (`duration`). |
| `PauseOwn` | `Func<string, string>` | `—` | Accessible name of your own bubble's pause button (`duration`). |
| `MessagesList` | `string` | `—` | Accessible name of the message thread list. |
| `AnnounceRecording` | `string` | `—` | Live announcement spoken when recording begins. |
| `AnnounceRecorded` | `Func<string, string>` | `—` | Live announcement spoken when recording stops (`duration`). |
| `AnnounceSent` | `string` | `—` | Live announcement spoken when a take is sent. |
| `AnnounceDiscarded` | `string` | `—` | Live announcement spoken when a take is discarded. |

### `VoiceRecorderMessage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier for the voice message. |
| `Duration` | `TimeSpan` | `—` | Recorded length of the voice message. |
| `Peaks` | `IReadOnlyList<double>` | `—` | Normalized bar heights (`0..1`) displayed along the bubble waveform. |
| `From` | `string?` | `null` | Sender name; setting a non-empty value marks the bubble as incoming. |
| `Meta` | `string?` | `null` | Caption rendered beneath the bubble (e.g. `"10:12 AM"` or `"Just now"`). |
| `Avatar` | `Bitmap?` | `null` | Optional 28 px circular sender avatar; `null` renders initials from `From`. |
| `IsIncoming` | `bool` | `computed` | `true` when `From` or `Avatar` is set (left-aligned muted bubble). |

### `VoiceRecorderPhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Resting composer displaying the hint and 48 px mic button. |
| `Recording` | `1` | Active capture showing discard, breathing REC dot, `m:ss.d` timer, live scrolling bars, and stop. |
| `Review` | `2` | Playback review showing discard, play/pause, 40-bar scrubbable waveform, and send. |

### `VoiceRecorderVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Card` | `0` | Bordered, rounded surface card suitable for standalone placement. |
| `Plain` | `1` | Frameless transparent container for embedding inside panels or narrow columns. |

## Related

- [Now playing](/arc/now-playing): Animated album bar & live audio visualizer pill.
- [Voice orb](/arc/voice-orb): Reactive 5-harmonic fluid marble voice sphere with Listening/Thinking/Speaking states.
- [Dictation button](/arc/dictation-button): Live speech-to-text trigger attached to an input field.
- [Speech player](/arc/speech-player): Read-aloud player for written assistant responses.

## Source

- `src/AwA.Arc.Special.Visuals/AudioVideo/VoiceRecorder.cs`
- NuGet package: `AwAUI.Arc.Special`
