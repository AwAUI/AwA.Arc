---
title: "Video player"
summary: "Zero-copy Metal/AVFoundation video surface and player with WebP poster support, WebVTT/SRT captions, chapter markers, scrubbable timeline, playback speed, and keyboard shortcuts."
---

<Demo name="Aurora — VideoPlayer with Captions & Chapters" />

## When to use

`VideoPlayer` pairs AwA.Arc's hardware-accelerated `VideoSurface` (zero-copy Metal/IOSurface compositing on macOS) with a poster image, `VideoCaptionLayer`, chapter markers (`VideoChapters`), a drag-scrubbable seek timeline, volume bar, playback speed selector (`0.5×–2.0×`), mute/loop/caption controls, click-to-toggle stage, and standard media keyboard shortcuts.

- **Product tours, release demos, and tutorials**: embed crisp H.264/MP4 clips with a still `Poster` frame before playback starts and an optional top-left `Title` badge.
- **Multilingual training and accessibility-compliant video**: load multiple WebVTT or SRT `TextTracks` (`Captions`, `Subtitles`, `Descriptions`) and tune `CaptionFontScale` (`0.7–2.0`) and `CaptionBackgroundOpacity` (`0–1`).
- **Long-form talks or chaptered walkthroughs**: attach a `VideoTextTrackKind.Chapters` track to render chapter markers on the seek bar and jump between segments via `NextChapter()` and `PreviousChapter()`.
- **Custom player chrome or ambient video surfaces**: drop down to `VideoSurface` directly with a shared `IVideoPlayer` when you want custom transport controls or a borderless looping video stage.

## When not to use

- **Audio-only music, voiceovers, or podcasts**: use [Audio player](/arc/audio-player) for PCM waveform scrubbing and compact audio rows.
- **Interactive 3D models users orbit and inspect**: use [Graphics 3D](/arc/graphics-3d) (`ModelViewer`).
- **Procedural multi-point animated gradients**: use [Gradient mesh](/arc/gradient-mesh) in `Background` mode.

## Usage

Install `AwAUI.Arc.Video` and register Arc theme tokens and video controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Video
```

```csharp
ArcTheme.Register();
AwA.Arc.Video.ArcVideoControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Video

<VideoPlayer Title="Aurora"
             Source="@_videoSource"
             Poster="@_posterBitmap"
             TextTracks="@_tracks"
             Stretch="VideoStretchMode.Contain"
             CaptionFontScale="1.15"
             CaptionBackgroundOpacity="0.8"
             ShowControls="true"
             IsLooping="false"
             Width="700"
             Height="394"
             OnStateChanged="@(state => HandlePlaybackState(state))" />
```

### Programmatic C# usage

Use `VideoSource.FromUri`, `VideoSource.FromFile`, or `VideoSource.FromBytes`, attach parsed WebVTT/SRT `VideoTextTrack` entries, and drive playback via `Play()`, `Pause()`, `Seek()`, `NextChapter()`, `PreviousChapter()`, and `SelectCaptionTrack(index)`:

```csharp
using AwA.Arc.Video;

var player = new VideoPlayer
{
    Title = "Aurora",
    Source = VideoSource.FromUri(new Uri("https://example.com/aurora.mp4")),
    Poster = posterBitmap,
    TextTracks = [captionEn, captionZhCn, chapterTrack],
    Width = 700f,
    Height = 394f,
    OnStateChanged = state => Console.WriteLine($"Video state: {state}"),
};
```

## Examples

### Real Animated Films — Sintel & Big Buck Bunny

Switch `Source` and `Poster` cleanly on the same `VideoPlayer` instance to play different open movie clips with synchronized audio and zero leaked resources.

<Demo name="Real Animated Films — Sintel & Big Buck Bunny" />

### Caption Styling — Text Size & Box Opacity

Bind `CaptionFontScale` (`0.7–2.0`) and `CaptionBackgroundOpacity` (`0–1`) to adjust caption legibility dynamically over bright or dark scenes.

<Demo name="Caption Styling — Text Size & Box Opacity" />

```xml
@using AwA.Arc.Video

<VideoPlayer Title="Aurora"
             Source="@_auroraSource"
             Poster="@_auroraPoster"
             TextTracks="@_tracks"
             CaptionFontScale="1.15"
             CaptionBackgroundOpacity="0.8" />
```

### Direct VideoSurface & Custom Chrome

Render a bare `VideoSurface` bound directly to an `IVideoPlayer` when building bespoke transport bars or diagnostic render-path overlays:

<Demo name="Direct VideoSurface & Custom Chrome" />

```csharp
using AwA.Arc.Video;

var surface = new VideoSurface
{
    Player = player,
    Poster = posterBitmap,
    Stretch = VideoStretchMode.Contain,
    Width = 600f,
    Height = 338f,
};
```

### Anatomy and states

1. **Video stage**: stacks `VideoSurface` (poster before first decoded frame, then hardware/bitmap video frames), `VideoCaptionLayer`, an optional top-left `Title` badge, and a centered play icon badge whenever `State != Playing`. Clicking the stage toggles play/pause.
2. **Seek & chapter bar (`arc-video-seek`)**: pointer-captured `DrawingSurface` showing playback progress and tick markers for every cue in `Chapters`.
3. **Control bar (`ShowControls`)**: hosts Play/Pause, `-10s` / `+10s` skip buttons, current chapter readout, `MM:SS / MM:SS` time display, speed selector (`0.5×`, `1×`, `1.25×`, `1.5×`, `2×`), caption track cycler, mute toggle, `54 px` drag-to-adjust volume bar, and loop toggle.

### Composition and shell properties

`VideoPlayer` merges `Class` onto the outer container and forwards unmatched attributes through `Rest`. Read-only properties (`ActivePlayer`, `ActiveCaptionTrack`, `Chapters`, `CurrentChapter`, `State`) expose live playback and track status.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

`VideoPlayer` avoids continuous full-tree rebuilds during playback: `OnPlayerPositionChanged` invalidates only the seek `DrawingSurface` (`InvalidateSeekSurface()`) and triggers a component update only when whole-second timestamps, active chapter text, or active caption cue text change. Playback speed and state transitions update crisply across all `ArcThemeManager.MotionLevel` settings.

## Accessibility and keyboard

- **Descriptive captions & volume**: `VideoCaptionLayer` supports configurable text scaling (`CaptionFontScale`) and dark backdrop opacity (`CaptionBackgroundOpacity`) so subtitles stay readable over any frame.
- **Keyboard transport**: focus the stage/player container to control playback, seek by 5 s or 10 s, mute, and cycle captions without leaving the keyboard.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Space` / `K` | Toggles between Play and Pause. |
| `ArrowLeft` / `ArrowRight` | Seeks backward or forward by `5` seconds. |
| `J` / `L` | Seeks backward or forward by `10` seconds. |
| `M` | Toggles mute (`IsMuted`). |
| `C` | Cycles through available caption/subtitle tracks and Off. |
| `Tab` / `Shift+Tab` | Navigates across transport, speed, caption, mute, and loop controls. |

## Responsive and performance notes

- **Zero-copy presentation**: on macOS, `VideoSurface` composites decoded CVPixelBuffer/IOSurface frames directly through Metal with zero CPU pixel copy when supported, falling back cleanly elsewhere.
- **Clamped bounds**: `Width` is clamped to `240–2560` px and `Height` to `140–1440` px.

## API reference

Public properties and callbacks on `VideoPlayer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CaptionBackgroundOpacity` | `double` | `0.78` | Opacity of the dark backdrop box behind rendered captions (`0–1`). |
| `CaptionFontScale` | `double` | `1.0` | Multiplier for caption text size (`0.7–2.0`). |
| `Height` | `float` | `382` | Video stage height in device-independent units (clamped `140–1440`). |
| `IsLooping` | `bool` | `false` | Initializes continuous looping playback on `ActivePlayer`. |
| `Player` | `IVideoPlayer?` | `null` | Optional external `IVideoPlayer` instance; created internally via `ArcVideo.CreatePlayer()` when `null`. |
| `Poster` | `Bitmap?` | `null` | Still poster frame shown before the first decoded video frame arrives. |
| `ShowControls` | `bool` | `true` | Shows or hides the bottom seek and transport control bar. |
| `Source` | `VideoSource?` | `null` | Video media source (file, URI, or bytes) loaded automatically when assigned. |
| `Stretch` | `VideoStretchMode` | `VideoStretchMode.Contain` | Aspect-ratio fitting mode inside the stage (`Contain`, `Cover`, or `Fill`). |
| `Title` | `string?` | `null` | Optional title badge overlaid in the top-left corner of the stage. |
| `Width` | `float` | `680` | Video stage width in device-independent units (clamped `240–2560`). |
| `TextTracks` | `IReadOnlyList<VideoTextTrack>?` | `null` | WebVTT/SRT captions, subtitles, descriptions, and chapter tracks. |
| `OnStateChanged` | `Action<VideoPlaybackState>?` | `null` | Invoked whenever `ActivePlayer.State` transitions. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveCaptionTrack` | `VideoTextTrack?` | `null` | Read-only currently selected caption or subtitle track, or `null` when captions are off. |
| `ActivePlayer` | `IVideoPlayer` | `—` | Read-only active video engine (`Player` or component-owned `ArcVideo.CreatePlayer()`). |
| `Chapters` | `IReadOnlyList<VideoCue>` | `[]` | Read-only chapter cues extracted from any `VideoTextTrackKind.Chapters` track. |
| `CurrentChapter` | `VideoCue?` | `null` | Read-only chapter cue active at `ActivePlayer.Position`. |
| `State` | `VideoPlaybackState` | `Idle` | Read-only current `VideoPlaybackState` of `ActivePlayer`. |

## Supporting types

### `VideoCue` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string?` | `—` | Optional cue identifier from the WebVTT/SRT source. |
| `Start` | `TimeSpan` | `—` | Start timestamp when the cue becomes active. |
| `End` | `TimeSpan` | `—` | End timestamp when the cue hides. |
| `Text` | `string` | `—` | Plain text content of the caption or chapter marker. |
| `Runs` | `IReadOnlyList<VideoCueRun>` | `—` | Formatted inline text runs parsed from WebVTT tags. |
| `Line` | `double?` | `—` | Optional WebVTT vertical line placement setting. |
| `LineIsPercent` | `bool` | `—` | True when `Line` represents a viewport percentage rather than a line index. |
| `Position` | `double?` | `—` | Optional WebVTT horizontal cue position percentage. |
| `Size` | `double` | `—` | Maximum cue box width percentage (`0–100`). |
| `Align` | `VideoCueAlign` | `—` | Horizontal text alignment within the cue box. |

### `VideoPlaybackState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Player is initialized with no active media loaded. |
| `Loading` | `1` | Opening and preparing the `VideoSource` stream or asset. |
| `Paused` | `2` | Video is ready and paused at the current timestamp. |
| `Playing` | `3` | Video and audio are actively playing. |
| `Buffering` | `4` | Playback temporarily stalled waiting for network or decoder frames. |
| `Ended` | `5` | Playback reached the end of the media (when not looping). |
| `Failed` | `6` | Media opening or decoding encountered an error. |

### `VideoSource` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `DisplayName` | `string?` | `—` | Optional human-readable label identifying the media source. |

### `VideoStretchMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Contain` | `0` | Scales video proportionally to fit completely inside the stage with letterboxing if needed (default). |
| `Cover` | `1` | Scales video proportionally to fill the entire stage, cropping overflow edges. |
| `Fill` | `2` | Stretches video non-uniformly to match the exact stage width and height. |

### `VideoTextTrack` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsEmbedded` | `bool` | `—` | True when extracted from inside the media container rather than added externally. |
| `Kind` | `VideoTextTrackKind` | `—` | Track purpose (`Captions`, `Subtitles`, `Chapters`, or `Descriptions`). |
| `Language` | `string?` | `—` | BCP-47 language code (for example `"en"`, `"zh-CN"`, `"zh-TW"`). |
| `Label` | `string?` | `—` | Display label shown in the caption selector. |
| `Source` | `Uri?` | `—` | Optional external WebVTT/SRT URI source. |
| `IsDefault` | `bool` | `—` | Automatically selects this track on load when `true`. |
| `Text` | `string?` | `—` | Optional raw WebVTT/SRT text payload. |
| `Cues` | `IReadOnlyList<VideoCue>` | `—` | Parsed timed cues belonging to this track. |
| `Warnings` | `IReadOnlyList<string>` | `—` | Non-fatal parser warnings encountered while reading the track. |
| `DisplayLabel` | `string` | `—` | Resolved user-facing track label falling back from `Label` to `Language`. |

### `VideoTextTrackKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Captions` | `0` | Closed captions including dialogue and non-speech audio cues. |
| `Subtitles` | `1` | Translated dialogue subtitles. |
| `Chapters` | `2` | Named timeline chapter markers rendered on the seek bar. |
| `Descriptions` | `3` | Timed audio-description cue text. |

## Related

- [Audio player](/arc/audio-player): Native audio deck with PCM WAV waveform scrubbing and playlist navigation.
- [Graphics 3D](/arc/graphics-3d): Interactive glTF/GLB 3D `ModelViewer` and `Viewport3D`.
- [Carousel](/arc/carousel): Horizontal slide deck for browsing image or card sequences.
- [PDF viewer](/arc/pdf-viewer): Multi-page PDF viewer with thumbnails, outline, and search.

## Source

- `src/AwA.Arc.Video/Controls/VideoPlayer.cs`
- NuGet package: `AwAUI.Arc.Video`
