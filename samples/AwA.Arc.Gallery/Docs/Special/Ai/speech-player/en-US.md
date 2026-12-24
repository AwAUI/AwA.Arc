---
title: "Speech player"
summary: "Text-to-speech playback strip with sentence highlight."
---

<Demo name="Read aloud with synchronized word highlight & waveform scrubber" />

## When to use

`SpeechPlayer` — Text-to-speech playback strip with sentence highlight.

- Use when you need text-to-speech playback strip with sentence highlight.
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

### Plain chat-column variant with minimal track scrubber

Use Variant = SpeechPlayerVariant.Plain and ScrubberStyle = SpeechScrubberStyle.Track to embed directly inside an AI conversation stream without double borders, keeping the 3→5 px hover-thickening track and 12 px thumb.

<Demo name="Plain chat-column variant with minimal track scrubber" />

### Failure & one-click retry recovery

When a custom Synthesize provider rejects, the timeline shows the alert glyph and error message while the circular play disc morphs into Retry. Pressing Retry re-invokes the provider cleanly.

<Demo name="Failure & one-click retry recovery" />

### Motion compliance (Reduced & Off)

Reduced motion disables same-line highlight gliding and alternating-voice simulation loops while keeping word-opacity fades. Motion Off snaps highlights, reading dims, and button icons instantaneously.

<Demo name="Motion compliance (Reduced & Off)" />

## Anatomy and states

Use SpeechPlayer to give AI replies synchronized read-aloud playback with zero per-frame DOM churn. Wire Synthesize to your TTS engine (returning ISpeechAudio and optional word alignments), or supply a SpeechSimulation for instant offline prototyping.

`SpeechPlayer` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Read-aloud speech player for an AI reply, ported 1:1 from official `AwA.Arc.SpeechPlayer` onto retained DrawingSurfaces driven by a single UIClock loop with zero per-frame DOM rebuilds: Multi-paragraph synchronized word-by-word transcript (SpeechPlayerParagraph, SpeechPlayerText) with cached word TextLayouts, 150 ms / rate same-line gliding `AccentSubtle` highlight pill, dimmed upcoming words (58% opacity), hover feedback, and click-any-word-to-seek.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Full keyboard support on scrubber (`ArrowLeft/Right/Up/Down` ±2 s, `PageUp/PageDown` ±10 s, `Home/End`, `Space/K`), Light/Dark OKLCH palette, responsive narrow layout (<440 px), and Full/Reduced/Off compliance.
- **ARIA attributes**: `aria-checked`, `aria-description`, `aria-disabled`, `aria-expanded`, `aria-haspopup`, `aria-hidden`, `aria-live`, `aria-pressed`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`, `aria-valuetext`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Read-aloud speech player for an AI reply, ported 1:1 from official `AwA.Arc.SpeechPlayer` onto retained DrawingSurfaces driven by a single UIClock loop with zero per-frame DOM rebuilds: Multi-paragraph synchronized word-by-word transcript (SpeechPlayerParagraph, SpeechPlayerText) with cached word TextLayouts, 150 ms / rate same-line gliding `AccentSubtle` highlight pill, dimmed upcoming words (58% opacity), hover feedback, and click-any-word-to-seek.
- **Responsive**: 32 px dock (36 px on touch) swapping between the Action Row (`Read aloud`, `Copy`, `Good response`, `Bad response` or custom Actions) and the Compact Player (`Play/Pause/Replay/Retry/Spinner`, skip ±5s, interactive waveform or minimal track scrubber with live hover timestamp preview and elapsed/total/remaining readout, `0.75×/1×/1.25×/1.5×/2×` speed cycle, popover voice picker with descriptions & simulated note, and `Stop reading`).
- **Responsive**: Full keyboard support on scrubber (`ArrowLeft/Right/Up/Down` ±2 s, `PageUp/PageDown` ±10 s, `Home/End`, `Space/K`), Light/Dark OKLCH palette, responsive narrow layout (<440 px), and Full/Reduced/Off compliance.
- **Performance**: Read-aloud speech player for an AI reply, ported 1:1 from official `AwA.Arc.SpeechPlayer` onto retained DrawingSurfaces driven by a single UIClock loop with zero per-frame DOM rebuilds: Multi-paragraph synchronized word-by-word transcript (SpeechPlayerParagraph, SpeechPlayerText) with cached word TextLayouts, 150 ms / rate same-line gliding `AccentSubtle` highlight pill, dimmed upcoming words (58% opacity), hover feedback, and click-any-word-to-seek.
- **Performance**: Cancellable Synthesize requests with per-voice audio cache, ISpeechAudio clock integration, and SpeechSimulation timed playback with alternating-voice auto-play loop.

## API reference

Public properties and callbacks on `SpeechPlayer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AuthorMark` | `SvgDocument?` | `SvgDocument` | Optional author mark SVG glyph (24×24 stroked, drawn at 16 px). Defaults to Sparkles; set null to hide. |
| `AuthorMarkColor` | `Color?` | `null` | Optional custom color for AuthorMark; defaults to theme `Accent`. |
| `AuthorName` | `string?` | `"Arc Assistant"` | Who wrote the reply, shown above it with a 16 px mark. Set null to hide the author line. |
| `AutoPlay` | `bool?` | `null` | Starts reading automatically on mount. Null: on while a Simulation plays, off when Text is set. |
| `ContainerWidthOverride` | `double?` | `null` | Optional container width override (px) for deterministic responsive narrow-breakpoint testing. |
| `DurationSeconds` | `double` | `9` | Explicit simulated duration override in seconds (backward-compatible property). When explicitly set, estimated timings are fitted to this duration. |
| `IsPaused` | `bool` | `false` | Freezes all playback timers and animations cleanly with zero active timers. |
| `IsSimulated` | `bool?` | `null` | Notes in the voice menu and announcements that no audio plays. Null: true when Synthesize is null. |
| `Labels` | `SpeechPlayerLabels` | `Default` | Full localization table for dock labels, error copy, speed text, and polite screen-reader announcements. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to active MotionLevel). |
| `ScrubberStyle` | `SpeechScrubberStyle` | `SpeechScrubberStyle.Waveform` | Visual style of the timeline scrubber: Waveform or minimal Track. |
| `SelectedVoiceId` | `string?` | `null` | The selected voice ID. Null or unknown picks the first available voice. Changing while open switches voices and resumes from the current word. |
| `ShowRemainingTime` | `bool` | `false` | Displays remaining countdown (-0:18) instead of total duration; clicking the right timestamp toggles it live. |
| `ShowsDefaultActions` | `bool` | `true` | Shows default Copy, Good response, and Bad response buttons when Actions is null (default true). |
| `ShowsSkipControls` | `bool` | `true` | Shows skip backward/forward (±SkipStepSeconds s) buttons in the player dock when wide enough (default true). |
| `Simulation` | `SpeechSimulation?` | `null` | Self-playing demo simulation shown while Text is not explicitly set (or explicitly null). |
| `SkipStepSeconds` | `double` | `5` | Skip step in seconds for the skip back/forward buttons (default 5 s). |
| `Speed` | `SpeechSpeed` | `SpeechSpeed.Normal` | Playback rate preset (`0.75×`, `1×`, `1.25×`, `1.5×`, `2×`). |
| `Text` | `string?` | `"Streaming audio synthesis pairs word-level alignment timings with a lightweight waveform scrubber so readers can jump directly to any phrase."` | The reply to read. Blank lines start new paragraphs; each whitespace-separated word is one highlight step. Null reads Simulation if set. |
| `Variant` | `SpeechPlayerVariant` | `SpeechPlayerVariant.Card` | Card (bordered surface with padding) or Plain (borderless, zero padding, for chat columns). |
| `SpeedPresets` | `IReadOnlyList<SpeechSpeed>?` | `null` | Speed presets cycled by the speed button (defaults to AllSpeedPresets: 0.75×, 1×, 1.25×, 1.5×, 2×). |
| `Voices` | `IReadOnlyList<SpeechVoice>?` | `null` | Voices offered in the voice picker. Null or empty uses Simulation's voices (or default voices in standalone mode). |
| `Actions` | `Node?` | `null` | Optional custom action buttons after Read aloud in the action row, replacing default Copy/Good/Bad buttons. |
| `OnCopy` | `Action<string>?` | `null` | Invoked when the user clicks Copy with the spoken reply text. |
| `OnReady` | `Action<SpeechPlayer>?` | `null` | Invoked on mount with this component instance. |
| `OnSpeedChanged` | `Action<SpeechSpeed>?` | `null` | Invoked whenever the playback speed changes. |
| `OnStateChanged` | `Action<SpeechPlayerState>?` | `null` | Invoked whenever State transitions. |
| `OnVoiceChanged` | `Action<SpeechVoice>?` | `null` | Invoked whenever the selected voice changes. |
| `OnWordChanged` | `Action<SpeechWordEventArgs>?` | `null` | Invoked whenever the active spoken word changes. |
| `Synthesize` | `Func<SpeechRequest, Task<SpeechAudio>>?` | `null` | Cancellable TTS provider returning ISpeechAudio, word timings, and/or duration. Null uses deterministic timed simulation. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Announcement` | `string?` | `not extracted` | Read-only announcement state exposed by the component. |
| `CurrentWordIndex` | `int` | `not extracted` | Read-only current word index state exposed by the component. |
| `Duration` | `TimeSpan` | `not extracted` | Read-only duration state exposed by the component. |
| `EffectiveVoice` | `SpeechVoice` | `not extracted` | The voice that reads: the selected one, or the first available (or default voice when none). |
| `IsOpen` | `bool` | `not extracted` | Read-only is open state exposed by the component. |
| `Position` | `TimeSpan` | `not extracted` | Read-only position state exposed by the component. |
| `State` | `SpeechPlayerState` | `not extracted` | Read-only state state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `SpeechAudio` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Audio` | `ISpeechAudio?` | `—` | The playback to drive, or null for a timed simulation that plays no sound. |
| `Timings` | `IReadOnlyList<SpeechWordTiming>?` | `—` | One start and end per whitespace-separated word of the text, from the provider's alignment data; or null. |
| `Duration` | `TimeSpan?` | `—` | The length of the speech on the 1× timeline, when known (the estimated timings are fitted to it). |

### `SpeechPlayerLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `ReadAloud` | `string` | `—` | The Read aloud button in the action row. |
| `Player` | `string` | `—` | The name of the player group. |
| `Play` | `string` | `—` | The play button while paused or ready. |
| `Pause` | `string` | `—` | The play button while playing. |
| `PlayAgain` | `string` | `—` | The play button once the reply has been read. |
| `Retry` | `string` | `—` | The play button after a failure. |
| `PreparingAudio` | `string` | `—` | The play button while speech is being prepared. |
| `PreparingVoice` | `Func<string, string>` | `—` | The shimmering label while a voice is prepared: "Preparing Ava's voice". |
| `SkipBack` | `string` | `—` | The skip backward button accessible name. |
| `SkipForward` | `string` | `—` | The skip forward button accessible name. |
| `Progress` | `string` | `—` | The name of the progress bar. |
| `PositionOf` | `Func<string, string, string>` | `—` | The progress bar's value text: "0:04 of 0:22". |
| `SpeedButton` | `Func<string, string>` | `—` | The speed button's name: "Playback speed, 1×". |
| `VoiceButton` | `Func<string, string>` | `—` | The voice button's name: "Voice, Ava". |
| `DefaultVoice` | `string` | `—` | The name of the one voice offered when the player has no voices (your service's default voice). |
| `SimulatedNote` | `string` | `—` | The note in the voice menu when no audio plays. |
| `StopReading` | `string` | `—` | The Stop reading button. |
| `Failed` | `string` | `—` | The headline of a failure, shown with an alert icon and the reason. |
| `Copy` | `string` | `—` | The default action buttons: Copy, Good response, and Bad response. |
| `Copied` | `string` | `—` | Announced when copy succeeds. |

### `SpeechPlayerState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | The action row with Read aloud shows; nothing is being read. |
| `Preparing` | `1` | The player is open and waiting for speech: a shimmering "Preparing Ava's voice". |
| `Playing` | `2` | The reply is being read; the highlight follows the spoken word. |
| `Paused` | `3` | Reading is paused at a word. |
| `Finished` | `4` | The last word was read; the play button reads Play again. |
| `Failed` | `5` | Speech could not be generated; the play button reads Retry and the reason shows. |

### `SpeechPlayerVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Card` | `0` | A bordered surface with padding. |
| `Plain` | `1` | No border and no padding, to sit inside a chat column. |

### `SpeechRequest` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | The text to speak, exactly as shown. |
| `Voice` | `SpeechVoice` | `—` | The voice picked. |
| `CancellationToken` | `CancellationToken` | `—` | Cancelled when the request is no longer wanted (a new voice, Stop reading, new text); abort the call. |

### `SpeechScrubberStyle` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Waveform` | `0` | Interactive speech-cadence audio waveform bars with hover timestamp preview. |
| `Track` | `1` | Minimal official Arc progress bar (3→5 px track + 12 px thumb) with hover timestamp preview. |

### `SpeechSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string?` | `—` | The reply the simulation reads. Blank lines start new paragraphs. |
| `AuthorName` | `string?` | `—` | Who wrote the reply, shown above it while the simulation plays (unless the player has its own AuthorName). |
| `Voices` | `IReadOnlyList<SpeechVoice>` | `—` | The voices the picker offers while the simulation plays (unless the player has its own Voices); the loop alternates the first two. |

### `SpeechSpeed` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Normal` | `0` | 1×. |
| `OneAndHalf` | `1` | 1.5×. |
| `Twice` | `2` | 2×. |
| `ThreeQuarter` | `3` | 0.75×. |
| `OneAndQuarter` | `4` | 1.25×. |

### `SpeechVoice` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |

### `SpeechWordEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Word` | `string` | `—` | The word now spoken, as written in the text. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Multimodal/Ai/SpeechPlayer.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
