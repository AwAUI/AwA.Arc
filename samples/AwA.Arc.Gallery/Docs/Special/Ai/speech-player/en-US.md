---
title: "Speech player"
summary: "A read-aloud player for AI replies: Read aloud morphs into a compact playback dock with synchronized karaoke-style word highlighting, waveform or track scrubbing, playback speed cycling, and a voice picker."
---

<Demo name="Read aloud with synchronized word highlight & waveform scrubber" />

## When to use

`SpeechPlayer` reads an AI reply aloud with synchronized word-by-word highlighting. The reply sits above a compact `32 px` dock (`36 px` on touch) that swaps seamlessly between an action row (`Read aloud`, Copy, Good/Bad response or custom `Actions`) and a full playback bar with Play/Pause/Retry, skip `±5 s`, an interactive waveform or minimal track scrubber with hover timestamp preview, elapsed/total/remaining readout, `0.75×`–`2×` speed cycling, a voice picker popover, and `Stop reading`. Spoken words sit inside a gliding `AccentSubtle` highlight pill while upcoming words stay dimmed—and clicking any word seeks directly to it.

- **Chat and answer surfaces** where users want replies read aloud with visual word tracking.
- **Hands-free accessibility** for long briefings, summaries, or documentation responses.
- **Text-to-speech voice and rate previews** against real product copy.

## When not to use

- **Voice-to-text dictation inside a composer**: use [Dictation button](/arc/dictation-button) or [Voice recorder](/arc/voice-recorder).
- **Music, podcasts, or raw audio files** without word-highlighted transcripts: use [Audio player](/arc/audio-player).
- **Unstripped Markdown or code syntax**: strip non-spoken formatting before passing `Text`, because every whitespace-separated word maps 1:1 to a highlight step.

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and multimodal controls once at application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiMultimodalControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

Set `Text` to the spoken reply (blank lines start new paragraphs) and wire `Synthesize` to return a `SpeechAudio` containing your `ISpeechAudio` adapter, optional `Timings` (`SpeechWordTiming`), and/or `Duration`. If `Timings` is omitted, `SpeechPlayer` estimates word alignments automatically via `SpeechSimulation.EstimateTimings` and fits them to audio length via `SpeechSimulation.FitTimings`. Leave `Synthesize` `null` to run the built-in timed simulation with no audio output.

```xml
@using AwA.Arc.Special.Ai

<SpeechPlayer Text="@_replyText"
              AuthorName="Claude Sonnet 4"
              ScrubberStyle="SpeechScrubberStyle.Waveform"
              Variant="SpeechPlayerVariant.Card"
              Voices="@_voices"
              Synthesize="@SynthesizeSpeechAsync"
              OnWordChanged="@(e => UpdateCaption(e.Word))"
              OnStateChanged="@(s => LogState(s))" />
```

```csharp
var player = new SpeechPlayer
{
    Text = message.PlainText,
    AuthorName = "Claude Sonnet 4",
    Voices =
    [
        new SpeechVoice("ava", "Ava", "Warm and conversational"),
        new SpeechVoice("leo", "Leo", "Calm, lower register"),
    ],
    Synthesize = async request =>
    {
        var speech = await ttsClient.SpeakAsync(
            request.Text,
            request.Voice.Id,
            request.CancellationToken);

        return new SpeechAudio
        {
            Audio = new AppAudioAdapter(speech.Stream),
            Timings = speech.Words
                .Select(w => new SpeechWordTiming(w.Start, w.End))
                .ToList(),
        };
    },
    OnWordChanged = e => captionLabel.Text = e.Word,
    OnVoiceChanged = voice => SavePreferredVoice(voice.Id),
};
```

### Anatomy and states

1. **Author line**: optional 16 px `AuthorMark` + `AuthorName` above the reply (hidden when `AuthorName` is `null`).
2. **Synchronized transcript**: multi-paragraph retained surface where spoken words sit at full foreground opacity, the active word glides on an `AccentSubtle` pill, and upcoming words stay at `58%` opacity; clicking any word seeks directly.
3. **32 px Action / Player dock**: swaps in place between the action row (`Read aloud`, Copy, Good/Bad response or custom `Actions`) and the compact player (`Play`/`Pause`/`Replay`/`Retry`/spinner, optional `±SkipStepSeconds` buttons, waveform or track scrubber, elapsed/total or remaining countdown, speed cycle, voice picker popover, and `Stop reading`).
4. **States (`SpeechPlayerState`)**: `Idle` (action row), `Preparing` (spinner + shimmering `"Preparing Ava's voice"`), `Playing`, `Paused`, `Finished` (`Play again`), and `Failed` (`Retry` + inline alert message). Switching voices mid-playback cancels the stale request, synthesizes the new voice (using per-voice cache when revisited), and resumes from the current word.

### Plain chat-column variant with minimal track scrubber

Use `Variant="SpeechPlayerVariant.Plain"` and `ScrubberStyle="SpeechScrubberStyle.Track"` to embed directly inside a chat transcript bubble without double borders, pairing the minimal 3→5 px hover-thickening track and 12 px thumb with custom or default row actions.

<Demo name="Plain chat-column variant with minimal track scrubber" />

### Failure & one-click retry recovery

When `Synthesize` throws an exception, the dock shows the Danger alert glyph and exception message while the circular play disc morphs into `Retry`. Pressing `Retry` (or calling `Retry()`) re-invokes synthesis cleanly without rebuilding the DOM.

<Demo name="Failure & one-click retry recovery" />

### Motion compliance (Reduced & Off)

Under `Reduced` motion, same-line highlight gliding and alternating-voice simulation loops disable while keeping subtle word-opacity fades; under `Off`, highlights, dimmed upcoming words, and dock icon swaps snap instantaneously. Replace `Labels` with a custom `SpeechPlayerLabels` instance to localize every button, voice prompt, and status announcement.

<Demo name="Motion compliance (Reduced & Off)" />

### Composition and design tokens

`SpeechPlayer` honors `Class` and `Rest` and draws its retained layers against `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, and `--arc-surface`.

## Motion

All transcript highlights, scrubber bars, play/pause/spinner morphs, and dock row swaps run on one `UIClock` loop with zero per-frame DOM rebuilds:

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Dock row swap (`Read aloud` ↔ player) | `100 ms` fade out, `160 ms` fade in + `2 px` rise in fixed `32 px` dock | `120 ms` crossfade | Instant snap |
| Same-line highlight pill glide | `150 ms` at `1×`, `100 ms` at `1.5×`, `75 ms` at `2×` (cuts cleanly across line breaks) | Moves at once | Instant snap |
| Word opacity & reading dim | Fades from `58%` to `100%` as highlight lands; `160 ms` dim fade on start/stop | Fades | Instant snap |
| Scrubber hover / drag & play disc | `160 ms` track thickening & `0.26 s` bounce-free play/pause/retry morph | `120 ms` fade | Instant snap |
| `SpeechSimulation` playback | Alternates first two voices after `1.6 s` pause until user interaction | Reads once | Reads once |

## Accessibility and keyboard

- **State-aware play button & slider**: the play button dynamically updates its accessible name (`Play`, `Pause`, `Play again`, `Retry`, `Preparing audio`), and the scrubber exposes `aria-valuemin`, `aria-valuemax`, `aria-valuenow`, and `aria-valuetext` (`"0:04 of 0:22"` updated once per second).
- **Polite live announcements**: `aria-live="polite"` announces voice start (`"Reading with Ava at 1×"` plus simulated notice when `IsSimulated`), pause position, voice switches, completion, speed changes, and errors.
- **Clean focus management**: activating `Read aloud` moves focus to Play; activating `Stop reading` returns focus to `Read aloud`; faded-out dock controls leave the focus order.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Moves through `Read aloud` and actions when idle, or Play/Pause, skip buttons, scrubber, speed, voice picker, and `Stop reading` while open. |
| `Enter` / `Space` | Opens player from `Read aloud`, toggles Play/Pause, cycles speed, opens the voice menu, or closes player from `Stop reading`. |
| `ArrowLeft` / `ArrowRight` | On the focused scrubber, seeks backward or forward by `2 s`. |
| `PageUp` / `PageDown` | On the focused scrubber, seeks forward or backward by `10 s`. |
| `Home` / `End` | Jumps to the beginning or end of the spoken reply. |
| `Space` / `K` | Toggles Play/Pause directly from the focused scrubber. |
| `ArrowUp` / `ArrowDown` | Navigates voices inside the voice picker popover (`Enter` selects, `Escape` closes). |

## API reference

Public properties and callbacks on `SpeechPlayer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AuthorMark` | `SvgDocument?` | `Sparkles` | Optional 24 × 24 stroked author mark glyph drawn at `16 px`; `null` hides the mark. |
| `AuthorMarkColor` | `Color?` | `null` | Optional custom color for `AuthorMark`; defaults to theme `Accent`. |
| `AuthorName` | `string?` | `"Arc Assistant"` | Author name rendered above the reply (`null` hides the author line). |
| `AutoPlay` | `bool?` | `null` | Starts reading automatically on mount (`null`: on while `Simulation` plays, off when `Text` is set). |
| `ContainerWidthOverride` | `double?` | `null` | Optional container width override (px) for deterministic narrow-breakpoint testing (`< 440 px`). |
| `DurationSeconds` | `double` | `9` | Explicit simulated duration override in seconds; fits estimated timings to this length. |
| `IsPaused` | `bool` | `false` | Freezes all playback timers and animations cleanly with zero active timers. |
| `IsSimulated` | `bool?` | `null` | Notes in the voice menu and announcements that no audio plays (`null`: true when `Synthesize` is `null`). |
| `Labels` | `SpeechPlayerLabels` | `Default` | Complete localization table for dock labels, error copy, speed text, and announcements. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance `Full` / `Reduced` / `Off` motion compliance override. |
| `ScrubberStyle` | `SpeechScrubberStyle` | `Waveform` | Visual style of the timeline scrubber (`Waveform` bars or minimal `Track`). |
| `SelectedVoiceId` | `string?` | `null` | Selected voice ID (`null` picks first available); changing mid-playback switches voices and resumes at the current word. |
| `ShowRemainingTime` | `bool` | `false` | Shows remaining countdown (`-0:18`) instead of total duration; clicking the right timestamp toggles it live. |
| `ShowsDefaultActions` | `bool` | `true` | Shows default `Copy`, `Good response`, and `Bad response` buttons when `Actions` is `null`. |
| `ShowsSkipControls` | `bool` | `true` | Shows `±SkipStepSeconds` skip buttons in the player dock when wide enough. |
| `Simulation` | `SpeechSimulation?` | `null` | Self-playing demo simulation shown while `Text` is unset. |
| `SkipStepSeconds` | `double` | `5` | Skip step in seconds for skip back/forward buttons. |
| `Speed` | `SpeechSpeed` | `Normal` | Active playback rate preset (`0.75×`, `1×`, `1.25×`, `1.5×`, `2×`). |
| `Text` | `string?` | `DefaultReplyText` | Spoken reply text (blank lines start paragraphs; whitespace-separated words map to highlight steps). |
| `Variant` | `SpeechPlayerVariant` | `Card` | `Card` (bordered surface with padding) or `Plain` (borderless, zero padding for chat columns). |
| `SpeedPresets` | `IReadOnlyList<SpeechSpeed>?` | `AllSpeedPresets` | Speed presets cycled by the speed button (`0.75×`, `1×`, `1.25×`, `1.5×`, `2×`). |
| `Voices` | `IReadOnlyList<SpeechVoice>?` | `null` | Voices offered in the voice picker (`null` uses `Simulation.Voices` or default voice). |
| `Actions` | `Node?` | `null` | Optional custom action nodes placed after `Read aloud`, replacing default Copy/Good/Bad buttons. |
| `OnCopy` | `Action<string>?` | `null` | Invoked with the spoken reply text when Copy is activated. |
| `OnReady` | `Action<SpeechPlayer>?` | `null` | Invoked on mount with this component instance. |
| `OnSpeedChanged` | `Action<SpeechSpeed>?` | `null` | Invoked whenever playback `Speed` changes. |
| `OnStateChanged` | `Action<SpeechPlayerState>?` | `null` | Invoked whenever `State` transitions. |
| `OnVoiceChanged` | `Action<SpeechVoice>?` | `null` | Invoked whenever `EffectiveVoice` changes. |
| `OnWordChanged` | `Action<SpeechWordEventArgs>?` | `null` | Invoked whenever the active spoken word index changes. |
| `Synthesize` | `Func<SpeechRequest, Task<SpeechAudio>>?` | `null` | Cancellable TTS provider returning `ISpeechAudio`, word timings, and/or duration (`null` runs timed simulation). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Announcement` | `string?` | `null` | Read-only latest polite live-region announcement. |
| `CurrentWordIndex` | `int` | `-1` | Read-only zero-based index of the currently highlighted spoken word. |
| `Duration` | `TimeSpan` | `0s` | Read-only total duration on the 1× timeline. |
| `EffectiveVoice` | `SpeechVoice` | `First voice` | Read-only active voice (`SelectedVoiceId`, first available, or default voice). |
| `IsOpen` | `bool` | `false` | Read-only flag indicating whether the compact player dock is open. |
| `Position` | `TimeSpan` | `0s` | Read-only current playback position on the 1× timeline. |
| `State` | `SpeechPlayerState` | `Idle` | Read-only playback lifecycle state. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full same-line highlight glide, dock crossfades, morphing play disc, and alternating-voice simulation loop. |
| `Reduced` | `1` | Reduced motion: keeps word-opacity fades while disabling highlight glide and alternating-voice loop. |
| `Off` | `2` | Motion disabled: highlights, reading dims, and dock icon swaps snap instantaneously. |

### `SpeechAudio` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Audio` | `ISpeechAudio?` | `—` | Playback adapter implementing `ISpeechAudio`, or `null` for silent timed playback. |
| `Timings` | `IReadOnlyList<SpeechWordTiming>?` | `—` | Word-level start/end alignments matching whitespace-separated words in `Text`, or `null` to auto-estimate. |
| `Duration` | `TimeSpan?` | `—` | Total audio duration on the 1× timeline used to fit estimated timings when `Timings` is `null`. |

### `SpeechPlayerLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `ReadAloud` | `string` | `—` | Label of the `Read aloud` trigger button in the action row. |
| `Player` | `string` | `—` | Accessible group name of the compact player dock. |
| `Play` | `string` | `—` | Accessible name of the Play button while paused or ready. |
| `Pause` | `string` | `—` | Accessible name of the Pause button while playing. |
| `PlayAgain` | `string` | `—` | Accessible name of the Play again button once finished. |
| `Retry` | `string` | `—` | Accessible name of the Retry button after synthesis fails. |
| `PreparingAudio` | `string` | `—` | Accessible name of the play button while audio is loading. |
| `PreparingVoice` | `Func<string, string>` | `—` | Shimmering status formatter while preparing a voice (`"Preparing Ava's voice"`). |
| `SkipBack` | `string` | `—` | Accessible name of the skip backward button. |
| `SkipForward` | `string` | `—` | Accessible name of the skip forward button. |
| `Progress` | `string` | `—` | Accessible name of the timeline scrubber slider. |
| `PositionOf` | `Func<string, string, string>` | `—` | Scrubber `aria-valuetext` formatter (`"0:04 of 0:22"`). |
| `SpeedButton` | `Func<string, string>` | `—` | Accessible name formatter for the speed cycle button (`"Playback speed, 1×"`). |
| `VoiceButton` | `Func<string, string>` | `—` | Accessible name formatter for the voice picker button (`"Voice, Ava"`). |
| `DefaultVoice` | `string` | `—` | Display name of the fallback voice when `Voices` is empty. |
| `SimulatedNote` | `string` | `—` | Note displayed in the voice menu when `IsSimulated` is true. |
| `StopReading` | `string` | `—` | Accessible name and tooltip of the `Stop reading` button. |
| `Failed` | `string` | `—` | Failure headline rendered beside the alert glyph and error detail. |
| `Copy` | `string` | `—` | Label of the default Copy action button. |
| `Copied` | `string` | `—` | Announcement and confirmation text when Copy succeeds. |

### `SpeechPlayerState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Action row visible (`Read aloud`); playback is closed. |
| `Preparing` | `1` | Player open and awaiting `Synthesize` with spinner and shimmering `"Preparing..."`. |
| `Playing` | `2` | Audio/clock advancing; word highlight tracks spoken word. |
| `Paused` | `3` | Playback paused in place with highlight resting on the current word. |
| `Finished` | `4` | Reached the end of the reply; play disc offers `Play again`. |
| `Failed` | `5` | `Synthesize` threw; play disc offers `Retry` alongside the error detail. |

### `SpeechPlayerVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Card` | `0` | Bordered surface container with padding. |
| `Plain` | `1` | Borderless with zero padding for embedding inside chat message columns. |

### `SpeechRequest` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | Spoken text matching the rendered transcript words. |
| `Voice` | `SpeechVoice` | `—` | Selected `SpeechVoice` requested by the user. |
| `CancellationToken` | `CancellationToken` | `—` | Cancelled if the user switches voices, stops reading, or updates `Text`. |

### `SpeechScrubberStyle` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Waveform` | `0` | Interactive speech-cadence audio waveform bars with hover timestamp preview. |
| `Track` | `1` | Minimal `3→5 px` hover-thickening progress track with `12 px` thumb and timestamp preview. |

### `SpeechSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string?` | `—` | Simulated reply text spoken by the demo (blank lines start paragraphs). |
| `AuthorName` | `string?` | `—` | Optional author name shown above the reply when `SpeechPlayer.AuthorName` is unset. |
| `Voices` | `IReadOnlyList<SpeechVoice>` | `—` | Voices offered in the picker during simulation; autoplay alternates the first two voices. |

### `SpeechSpeed` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Normal` | `0` | Standard `1×` playback rate. |
| `OneAndHalf` | `1` | Accelerated `1.5×` playback rate. |
| `Twice` | `2` | Double `2×` playback rate. |
| `ThreeQuarter` | `3` | Slower `0.75×` playback rate. |
| `OneAndQuarter` | `4` | Brisk `1.25×` playback rate. |

### `SpeechVoice` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique voice identifier passed in `SpeechRequest.Voice`. |
| `Name` | `string` | `—` | Human-readable voice name shown in the dock and picker. |
| `Description` | `string?` | `—` | Short one-line voice timbre description inside the picker popover. |

### `SpeechWordEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Word` | `string` | `—` | Word currently highlighted as spoken. |

## Related

- [Audio player](/arc/audio-player): General-purpose audio file player without word-aligned transcript highlighting.
- [Dictation button](/arc/dictation-button): Speech-to-text microphone trigger for user input.
- [Voice recorder](/arc/voice-recorder): Interactive audio capture pill with review playback.
- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Copy button](/arc/copy-button): Standalone clipboard button with confirmation state.

## Source

- `src/AwA.Arc.Special.Ai.Multimodal/Ai/SpeechPlayer.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
