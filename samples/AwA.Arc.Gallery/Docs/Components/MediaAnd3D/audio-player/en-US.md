---
title: "Audio player"
summary: "Native AVFoundation and PCM/WAV audio player with cover art, interactive amplitude waveform scrubbing, playlist controls, loop, volume bar, mute toggle, and keyboard shortcuts."
---

<Demo name="Night Ferry Playlist — Audible AudioPlayer" />

## When to use

`AudioPlayer` provides a self-contained audio playback deck backed by `IAudioPlayer` (`ArcAudio.CreatePlayer()` uses AVFoundation on macOS and `SimulatedAudioBackend` in headless/CI environments). It combines optional album artwork (`Cover` bitmap or custom vector `DrawCover`), track title/subtitle metadata, previous/next playlist buttons, play/pause transport, an interactive PCM WAV peak waveform scrubber, volume slider, mute and loop toggles, and keyboard shortcuts.

- **Podcast, voiceover, and music playlists**: wire `OnPrevious` and `OnNext` to step through multi-track queues with custom vector or bitmap cover art.
- **Audio asset review and QA**: load uncompressed WAV byte buffers via `AudioSource.FromBytes` so `AudioPlayer` extracts authentic 48-bar amplitude peaks (`WavFile.ComputePeaks`) for visual drag-to-scrubbing.
- **Compact inline audio rows**: set `ShowWaveform="false"` and `DefaultLoop="true"` to collapse the waveform into a sleek 12 px progress scrubber bar inside cards, chat attachments, or inspectors.
- **Voice message and AI speech playback**: play generated audio clips with elapsed/duration readouts and zero-rebuild surface invalidation during playback ticks.

## When not to use

- **Video playback with synchronized captions and chapters**: use [Video player](/arc/video-player).
- **Recording microphone audio**: use [Voice recorder](/arc/voice-recorder).
- **Minimal music widget synced to an external streaming card**: use [Now playing](/arc/now-playing) or [Speech player](/arc/speech-player) for spoken narration controls.

## Usage

Install `AwAUI.Arc.Audio` and register Arc theme tokens and audio controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Audio
```

```csharp
ArcTheme.Register();
AwA.Arc.Audio.ArcAudioControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Audio

<AudioPlayer Title="Harbor lights"
             Subtitle="Low Static · Night ferry"
             Source="@_trackSource"
             ShowWaveform="true"
             DefaultLoop="false"
             Width="480"
             OnPrevious="@PrevTrack"
             OnNext="@NextTrack" />
```

### Programmatic C# usage

Create an `AudioSource` via `AudioSource.FromBytes`, `AudioSource.FromFile`, or `AudioSource.FromUri`, or pass a custom `IAudioPlayer` to `Player`:

```csharp
using AwA.Arc.Audio;

var player = new AudioPlayer
{
    Source = AudioSource.FromBytes(wavBytes),
    Title = "Harbor lights",
    Subtitle = "Low Static · Night ferry",
    DrawCover = (dc, bounds) => PaintAlbumArt(dc, bounds),
    OnPrevious = PrevTrack,
    OnNext = NextTrack,
    OnStateChanged = state => LogPlayback(state),
    Width = 580f,
};
```

## Examples

### Compact Scrubber Bar

Set `ShowWaveform="false"` and `DefaultLoop="true"` for a minimal inline playback row using a compact track scrubber bar instead of the 48-bar amplitude waveform.

<Demo name="Compact Scrubber Bar" />

```xml
@using AwA.Arc.Audio

<AudioPlayer Title="Slow orbit"
             Subtitle="Low Static · Compact bar"
             Source="@_loopSource"
             ShowWaveform="false"
             DefaultLoop="true"
             Width="520" />
```

### Anatomy and states

1. **Cover tile (optional)**: `48 × 48` rounded `DrawingSurface` rendered when `DrawCover` or `Cover` is provided.
2. **Transport & metadata**: optional previous/next playlist buttons (shown when `OnPrevious` / `OnNext` are assigned), accent circular play/pause toggle (`arc-audio-play`), and truncated `Title` / `Subtitle` labels.
3. **Time, volume & loop cluster**: monospace `MM:SS / MM:SS` elapsed and duration readout, mute/volume percentage toggle (`arc-audio-mute`), `54 px` drag-to-adjust volume bar (`arc-audio-volume`), and `Loop` toggle (`arc-audio-loop`).
4. **Waveform or scrubber surface (`arc-audio-waveform`)**: `40 px` tall 48-bar PCM peak visualizer when `ShowWaveform="true"`, or a `12 px` rounded track with circular thumb when `false`; supports pointer capture and continuous scrubbing.

### Composition and shell properties

`AudioPlayer` merges `Class` onto the root panel container (`rounded-panel`, `border-border`, `bg-surface`, `shadow-resting`) via `TailwindMerge.Cn` and forwards unmatched attributes through `Rest`. `data-state` reflects the lowercase `AudioPlaybackState`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

Playback progress redraws only the waveform/scrubber and volume `DrawingSurface` elements via `InvalidatePaint()`, avoiding full DOM rebuilds between second boundaries. Transport and toggle state changes snap cleanly across all `ArcThemeManager.MotionLevel` settings.

## Accessibility and keyboard

- **ARIA attributes**: the play/pause button exposes dynamic `aria-label="Play"` / `"Pause"`; use `Rest` to provide an `aria-label` on the player container when multiple players appear on one page.
- **Keyboard shortcuts**: focus the player root (`TabIndex="0"`) to toggle playback and seek in 5-second increments.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Space` | Toggles between Play and Pause when the player container has focus. |
| `ArrowLeft` | Seeks backward by `5` seconds. |
| `ArrowRight` | Seeks forward by `5` seconds. |
| `Tab` / `Shift+Tab` | Moves focus between transport, mute, and loop buttons. |

## Responsive and performance notes

- **Low-allocation playback ticks**: `OnPlayerTick` calls `InvalidateWaveSurface()` directly on the `DrawingSurfaceElement` and only increments `_revision` when whole-second elapsed/duration text changes.
- **Clamped width**: `Width` is clamped to `260–1200` logical pixels (`460` default).

## API reference

Public properties and callbacks on `AudioPlayer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Cover` | `Bitmap?` | `null` | Optional `48 × 48` cover bitmap rendered in the track header when `DrawCover` is `null`. |
| `DefaultLoop` | `bool` | `false` | Initializes `ActivePlayer.IsLooping` when the player first attaches. |
| `Player` | `IAudioPlayer?` | `null` | Optional external `IAudioPlayer` instance; if `null`, `AudioPlayer` creates and owns one via `ArcAudio.CreatePlayer()`. |
| `ShowWaveform` | `bool` | `true` | Renders 48-bar PCM WAV amplitude peak scrubbers (`40 px` tall) instead of a flat progress bar (`12 px`). |
| `Source` | `AudioSource?` | `null` | Audio media loaded from bytes, file path, or URI; automatically loads when changed. |
| `Subtitle` | `string?` | `null` | Secondary artist or status text shown beneath `Title` (defaults to `player.State`). |
| `Title` | `string?` | `null` | Track title displayed in the header (defaults to `"Audio Track"`). |
| `Width` | `float` | `460` | Outer player width in device-independent units (clamped `260–1200`). |
| `DrawCover` | `Action<DrawingContext, Rect>?` | `null` | Custom vector drawing callback for the `48 × 48` cover tile (takes precedence over `Cover`). |
| `OnNext` | `Action?` | `null` | Optional callback rendering and handling the next-track transport button. |
| `OnPrevious` | `Action?` | `null` | Optional callback rendering and handling the previous-track transport button. |
| `OnStateChanged` | `Action<AudioPlaybackState>?` | `null` | Invoked whenever the underlying player's `AudioPlaybackState` changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActivePlayer` | `IAudioPlayer` | `—` | Active playback engine (`Player` if provided, otherwise the component-owned `ArcAudio.CreatePlayer()` instance). |

## Supporting types

### `AudioPlaybackState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Player has been initialized with no active playback session. |
| `Loading` | `1` | Audio source is currently being opened or buffered. |
| `Paused` | `2` | Media is loaded and paused at the current position. |
| `Playing` | `3` | Audio is actively playing and advancing `Position`. |
| `Ended` | `4` | Playback reached the end of the track (when not looping). |
| `Failed` | `5` | Media loading or decoding encountered an error. |

### `AudioSource` (class)

Abstract media source descriptor created via `AudioSource.FromUri(Uri uri)`, `AudioSource.FromFile(string path)`, or `AudioSource.FromBytes(ReadOnlyMemory<byte> data, string mediaType = "audio/wav")`.

## Related

- [Video player](/arc/video-player): Zero-copy Metal/AVFoundation video surface and player with captions and chapters.
- [Now playing](/arc/now-playing): Compact media metadata and playback card.
- [Speech player](/arc/speech-player): Spoken audio playback card tailored for AI voice output.
- [Voice recorder](/arc/voice-recorder): Microphone audio capture with live waveform visualization.

## Source

- `src/AwA.Arc.Audio/AudioPlayer.cs`
- NuGet package: `AwAUI.Arc.Audio`
