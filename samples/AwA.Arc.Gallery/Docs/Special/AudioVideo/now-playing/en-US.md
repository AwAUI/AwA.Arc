---
title: "Now playing"
summary: "A mini player bar that grows into a full player in one continuous morph, with a waveform scrubber and artwork that slides the way you skip."
---

<Demo name="NowPlaying" />

## When to use

`NowPlaying` is a persistent audio player that stays put while people browse or work. At rest it is a 336 × 64 px mini bar containing a 44 px cover thumbnail, single-line title and artist, three dancing level bars (`NowPlayingLevels`), play/pause, and next. One press grows the same bar in place—along a continuous spring morph—into the ~411 px full player with a 192 px square-cropped cover banner, display title, 54-bar scrubbable waveform, tabular elapsed and remaining timestamps, and previous/play/next controls. Shared artwork, play, and next elements fly between layouts while secondary parts stagger in and out with vertical rise and 2 px blur.

- **Audio that keeps playing while people browse**: music, a podcast, an audio lesson, or a recorded meeting docked in a sidebar, footer, or corner of a window.
- **A compact bar that occasionally needs precision**: most of the time play, pause, and skip are enough; expanding gives access to waveform scrubbing and restarting without navigating away.
- **Queue playback**: previous and next step through `Tracks` and wrap cleanly at both ends while the cover slides in from the direction of the skip.
- **Touch-friendly layouts**: pulling the full cover down past 70 px (or flicking down at ≥ 600 px/s) folds the player back into the mini bar.

## When not to use

- **A one-off panel that is not a media player**: use [Dialog](/arc/dialog) or [Bottom sheet](/arc/bottom-sheet).
- **Recording and reviewing short voice notes**: use [Voice recorder](/arc/voice-recorder).
- **A standalone seek bar without player chrome**: use [Slider](/arc/slider).
- **Video playback**: use [Video player](/arc/video-player); `NowPlaying` displays still cover artwork.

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

<NowPlaying Tracks="@tracks"
            DefaultIndex="0"
            DefaultIsExpanded="false"
            Label="Now playing" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Special;

var player = new NowPlaying
{
    Tracks =
    [
        new NowPlayingTrack("ep-41", "Ep. 41 · Quiet machines", "Field Notes Radio", TimeSpan.FromSeconds(2292), NowPlayingArtworkKind.LowOrbit)
        {
            ArtworkAlt = "Warm concentric rings against a deep dusk sky",
        },
        new NowPlayingTrack("ep-42", "Saltwind harbour", "Mara Quell", TimeSpan.FromSeconds(231), NowPlayingArtworkKind.Saltwind),
    ],
    DefaultIsExpanded = false,
    OnPlayingChanged = playing => audioEngine.SetPlaying(playing),
    OnIndexChangedDetail = e => audioEngine.LoadTrack(e.NewIndex),
    OnSeekRequested = e => audioEngine.Seek(e.Position),
};
```

### The full player and scrubbing

`IsExpanded` can be controlled externally (`IsExpanded` + `OnExpandedChanged`) or managed internally via `DefaultIsExpanded`. Pressing the mini bar text area, pressing `Enter`/`Space` on it, clicking the cover collapse chevron, pressing `Escape`, or pulling the full cover downward toggles between mini and full layouts. You can also call `Expand()`, `Collapse()`, or `ToggleExpanded()` via `OnReady`.

Pressing anywhere on the 54-bar waveform jumps the playhead there; dragging tracks the pointer 1:1 while the entire waveform stretches to `1.18×` height on a firm spring (`WaveStretch`). The built-in clock holds steady until release and then resumes playback. With the waveform focused, `ArrowLeft`/`ArrowDown` and `ArrowRight`/`ArrowUp` seek 5 s (`SeekStep`), `PageUp`/`PageDown` seek 30 s (`SeekPageStep`), and `Home`/`End` jump to the start or 1 s before the end.

Pressing **Previous** when `Position` exceeds `RestartThreshold` (3 s by default) glides the playhead smoothly back to `0:00` and fires `OnSeek` / `OnSeekRequested` with `NowPlayingSeekReason.Restart`; within the threshold it skips to the previous track. When a track plays to the end, the player advances to the next track automatically with `NowPlayingIndexChangeReason.Ended`.

### Playback and host-driven audio

`NowPlaying` runs an internal 1-second-per-second clock whenever `IsPlaying` is true, so prototypes and demos work with no audio backend attached. To wire real audio:

- Use `IsPlaying` / `OnPlayingChanged` (or `OnPlayingChangedDetail`) to play or pause your audio engine, and `Index` / `OnIndexChangedDetail` to load the selected track (`Direction` indicates forward/backward slide; `Reason` indicates `Skip` vs. `Ended`).
- Push playback updates into `CurrentTime` (or call `ReportCurrentTime(TimeSpan)`). Each update corrects the internal clock while keeping the waveform playhead advancing smoothly between ticks; updates are ignored while the user is scrubbing.
- Handle `OnSeek` or `OnSeekRequested` to seek your audio stream whenever dragging ends, a keyboard seek occurs, Previous restarts, or `SeekTo(TimeSpan)` is called.

```csharp
var playing = new State<bool>(false);
var trackIndex = new State<int>(0);
var position = new State<TimeSpan?>(null);

new NowPlaying
{
    Tracks = queue,
    Index = trackIndex.Value,
    IsPlaying = playing.Value,
    CurrentTime = position.Value,
    OnPlayingChanged = isPlaying =>
    {
        playing.Value = isPlaying;
        if (isPlaying) audio.Play(); else audio.Pause();
    },
    OnIndexChangedDetail = e =>
    {
        trackIndex.Value = e.NewIndex;
        audio.Load(queue[e.NewIndex]);
    },
    OnSeekRequested = e => audio.Seek(e.Position),
};
```

### Standalone level bars

`NowPlayingLevels` is also exported as a standalone component—place it next to the active row in a track list and bind `IsPlaying`:

```xml
@using AwA.Arc.Special

<NowPlayingLevels IsPlaying="@isCurrentTrack" />
```

## Anatomy and states

### Anatomy

1. **Shell**: up to 336 px wide (filling narrower containers), 64 px tall with 22 px radius in mini mode and ~410.8 px tall with 30 px radius in full mode, rendered on a raised surface with a 1 px border and floating shadow.
2. **Cover**: 44 px square in the mini bar, expanding to full width × 192 px tall in the full player; renders `ArtworkBitmap` center-cropped or one of five built-in `NowPlayingArtworkKind` vector presets (`LowOrbit`, `Saltwind`, `Lanterns`, `Facets`, `Riverglass`).
3. **Mini text**: 14 px medium title over 12 px secondary artist, single-line ellipsized; acts as the expand button (`aria-expanded`).
4. **Level bars**: three 3 × 14 px bars (`NowPlayingLevels`) separated by 2 px gaps that animate while playing.
5. **Play button**: 40 px muted circle in the mini bar morphing into a 52 px foreground-filled circle with inverted glyph in the full player.
6. **Next and previous**: 40 px (mini) and 44 px (full) circular icon buttons.
7. **Collapse button**: 34 px dark-glass circle with a chevron in the top-right corner of the expanded artwork.
8. **Track info**: 18 px display title over 14 px secondary artist.
9. **Waveform**: `PeakCount` bars (default 54, clamped 8–240) with 2 px spacing; played bars render in foreground color and unplayed bars at 16% opacity with a continuous sub-bar cut.
10. **Timestamps**: tabular elapsed time (`1:02`) on the left and minus-prefixed remaining time (`−2:24`) on the right.

### Gestures and narrow containers

- **Pull down on the expanded cover**: shell follows at 60% of pointer travel; releasing past 70 px (~117 px pointer movement) or flicking at ≥ 600 px/s collapses back to the mini bar, while pulling upward applies rubber-band resistance and springs back.
- **Compact breakpoint**: below 360 px viewport width (or when `IsCompact="true"`), the mini bar drops its next button to preserve room for the title while the full player retains all transport buttons.

### Content guidelines

Keep track titles and artist names concise; `NowPlaying` truncates single lines with an ellipsis rather than wrapping. Set `ArtworkAlt` to describe the visual cover art ("Layered dunes under a pale sky") or leave it `null` when the cover is purely decorative.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Expand / collapse**: shell height and corner radius morph in place on continuous springs (`Expand` ω=11.34, ζ=0.9; `Collapse` ω=11.3, ζ=1.0) while cover, play, and next fly between positions; bar parts fade out in 100 ms while full-player parts stagger in over 240 ms with vertical rise and 2 px blur. Mid-flight reversals preserve velocity.
- **Track skip**: outgoing cover slides 24% in the skip direction, scales down slightly, and blurs while the incoming cover enters from the opposite side and crossfades over 240 ms; title/artist swap vertically over 6 px.
- **Waveform & levels**: holding the waveform stretches bars to `1.18×`; level bars oscillate at 900 / 640 / 1100 ms periods when playing and settle to `[0.30, 0.60, 0.42]` at 55% opacity over 240 ms when paused.
- Honors `ArcThemeManager.MotionLevel` (and `MotionLevelOverride`): **Full** runs all springs and shared-element flights; **Reduced** uses a 160 ms height tween, crossfades covers in place without sliding, and holds level bars still; **Off** snaps immediately. All continuous animations run via `DrawingSurface` + `InvalidatePaint` and imperative `SetStyleOverride` through `UIClock` with zero per-frame DOM rebuilds.

## Accessibility and keyboard

- **Semantic roles & live announcements**: the root region uses `Label` (`"Now playing"`), the mini text area and collapse chevron expose `aria-expanded`, the waveform acts as `role="slider"` (`aria-valuemin`, `aria-valuemax`, `aria-valuenow`, `aria-valuetext`), and a polite live region announces track changes and play/pause state.
- **Focus management**: opening moves focus to the collapse button; collapsing returns focus to the mini expand button. Decorative level bars, timestamps, and covers with `ArtworkAlt == null` use `aria-hidden="true"`.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves through mini expand, play, and next (mini) or collapse, waveform, previous, play, and next (full) |
| `Enter` / `Space` | Expands from the mini text button or activates the focused transport button |
| `ArrowLeft` / `ArrowDown` | Seeks backward 5 s (`SeekStep`) on the focused waveform slider |
| `ArrowRight` / `ArrowUp` | Seeks forward 5 s (`SeekStep`) on the focused waveform slider |
| `PageDown` / `PageUp` | Seeks backward / forward 30 s (`SeekPageStep`) on the focused waveform slider |
| `Home` / `End` | Jumps to track start or 1 s before track end on the focused waveform slider |
| `Escape` | Folds the expanded player back into the mini bar |

## API reference

Public properties and callbacks on `NowPlaying`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CurrentTime` | `TimeSpan?` | `null` | Host-reported playback position (for wiring real audio). Corrects the internal clock smoothly between updates; ignored while dragging the waveform. |
| `DefaultIndex` | `int` | `0` | Initial active track index when `Index` is uncontrolled. |
| `DefaultIsExpanded` | `bool` | `false` | Initial expanded state when `IsExpanded` is uncontrolled. |
| `DefaultIsPlaying` | `bool` | `false` | Initial playing state when `IsPlaying` is uncontrolled. |
| `Index` | `int?` | `null` | Optional controlled active track index. |
| `IsCompact` | `bool?` | `null` | Optional compact-mode override (drops the mini next button); `null` follows the 360 px viewport breakpoint. |
| `IsExpanded` | `bool?` | `null` | Optional controlled expanded state (`false` shows the 336×64 mini bar; `true` shows the full player). |
| `IsPlaying` | `bool?` | `null` | Optional controlled playing state. |
| `Label` | `string` | `"Now playing"` | Accessible label for the player region. |
| `Labels` | `NowPlayingLabels` | `NowPlayingLabels` | Label and localization strings consumed by the component. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `PeakCount` | `int` | `54` | Number of waveform bars rendered across the scrubber (clamped 8–240). |
| `RestartThreshold` | `TimeSpan` | `3s` | Elapsed time beyond which Previous restarts the current track instead of skipping back. |
| `SeekPageStep` | `TimeSpan` | `30s` | Page Up / Page Down seek step on the waveform slider. |
| `SeekStep` | `TimeSpan` | `5s` | Arrow-key seek step on the waveform slider. |
| `Width` | `float?` | `null` | Optional explicit shell width (clamped to max 336 px); `null` fills up to 336 px. |
| `Tracks` | `IReadOnlyList<NowPlayingTrack>?` | `null` | Queue of tracks; defaults to `NowPlayingSamples.CreateTracks()`. |
| `OnExpandedChanged` | `Action<bool>?` | `null` | Invoked when expanded/mini mode toggles. |
| `OnExpandedChangedDetail` | `Action<NowPlayingExpandedChangedEventArgs>?` | `null` | Detailed expand/collapse callback. |
| `OnIndexChanged` | `Action<int>?` | `null` | Invoked when the active track index changes. |
| `OnIndexChangedDetail` | `Action<NowPlayingIndexChangedEventArgs>?` | `null` | Detailed track index change callback carrying direction and reason. |
| `OnPlayingChanged` | `Action<bool>?` | `null` | Invoked when playback starts or pauses. |
| `OnPlayingChangedDetail` | `Action<NowPlayingPlayingChangedEventArgs>?` | `null` | Detailed play/pause callback. |
| `OnReady` | `Action<NowPlaying>?` | `null` | Invoked once when mounted so hosts can call `Play()`, `Pause()`, `Next()`, `Previous()`, `Expand()`, `Collapse()`, `ToggleExpanded()`, `SeekTo()`, or `ReportCurrentTime()`. |
| `OnSeek` | `Action<TimeSpan>?` | `null` | Invoked when the user scrubs, keyboard-seeks, restarts, or calls `SeekTo()`. |
| `OnSeekRequested` | `Action<NowPlayingSeekEventArgs>?` | `null` | Detailed seek callback carrying the seek reason. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentTrack` | `NowPlayingTrack?` | `read-only` | Currently active track, or `null` when the queue is empty. |
| `Position` | `TimeSpan` | `read-only` | Current playback position in the active track. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, shared-element flights, and transitions. |
| `Reduced` | `1` | Reduced motion: 160 ms height tween, crossfades in place, still level bars. |
| `Off` | `2` | All motion disabled; state and layout changes snap immediately. |

### `NowPlayingArtworkKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `LowOrbit` | `0` | Concentric warm orbital ring vector cover preset. |
| `Saltwind` | `1` | Coastal horizon and layered wave vector cover preset. |
| `Lanterns` | `2` | Warm glowing lantern bokeh vector cover preset. |
| `Facets` | `3` | Geometric prism facets vector cover preset. |
| `Riverglass` | `4` | Flowing translucent teal-and-glass vector cover preset. |

### `NowPlayingExpandedChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsExpanded` | `bool` | `—` | `true` when the full player opens, `false` when it folds back into the mini bar. |

### `NowPlayingIndexChangeReason` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Skip` | `0` | Next or Previous (a button, a key, or a method call). |
| `Ended` | `1` | The track played to its end and the next one started. |

### `NowPlayingIndexChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldIndex` | `int` | `—` | The index before the change. |
| `NewIndex` | `int` | `—` | The index of the track that is now current. |
| `Direction` | `NowPlayingSkipDirection` | `—` | Which way the queue moved (wrapping at both ends). |
| `Reason` | `NowPlayingIndexChangeReason` | `—` | Whether a skip or the end of a track caused the change. |

### `NowPlayingLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `ExpandButton` | `string` | `—` | Accessible name of the mini bar expand button (`{0}` title, `{1}` artist). |
| `CollapseButton` | `string` | `—` | Accessible name of the round collapse button on the artwork. |
| `PlayButton` | `string` | `—` | Accessible name of the play button while paused (`{0}` title). |
| `PauseButton` | `string` | `—` | Accessible name of the play button while playing (`{0}` title). |
| `NextButton` | `string` | `—` | Accessible name of the next track button. |
| `PreviousButton` | `string` | `—` | Accessible name of the previous track button. |
| `Position` | `string` | `—` | Accessible name of the waveform position slider. |
| `PositionValue` | `string` | `—` | Spoken value format for the waveform slider (`{0}` elapsed, `{1}` duration). |
| `Announcement` | `string` | `—` | Live region announcement format on track change, play, and pause (`{0}` title, `{1}` artist, `{2}` state). |
| `Playing` | `string` | `—` | State word spoken while playing. |
| `Paused` | `string` | `—` | State word spoken while paused. |
| `RemainingSign` | `string` | `—` | Sign prefixed to remaining time (`U+2212` minus). |

### `NowPlayingPlayingChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsPlaying` | `bool` | `—` | `true` when playback started, `false` when it paused. |

### `NowPlayingSeekEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Position` | `TimeSpan` | `—` | The requested playback position from the start of the track. |
| `Reason` | `NowPlayingSeekReason` | `—` | Whether drag, keyboard, restart, or `SeekTo()` requested the seek. |

### `NowPlayingSeekReason` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Drag` | `0` | A press or drag on the waveform ended at the released position. |
| `Keyboard` | `1` | An arrow, Page Up / Page Down, Home, or End key on the waveform. |
| `Restart` | `2` | Previous restarted the track because elapsed time exceeded `RestartThreshold` (position is zero). |
| `Method` | `3` | A call to `SeekTo()`. |

### `NowPlayingSkipDirection` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Forward` | `0` | To the next track: the old cover leaves left and the new one enters from the right. |
| `Backward` | `1` | To the previous track: the old cover leaves right and the new one enters from the left. |

### `NowPlayingTrack` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier used to seed fallback waveform shapes. |
| `Title` | `string` | `—` | Track title displayed in the bar and full player. |
| `Artist` | `string` | `—` | Artist or subtitle displayed below the title. |
| `Duration` | `TimeSpan` | `—` | Total length of the track used for timestamps and end-of-track advance. |
| `Artwork` | `NowPlayingArtworkKind` | `LowOrbit` | Built-in vector cover preset rendered when `ArtworkBitmap` is `null`. |
| `Peaks` | `IReadOnlyList<double>?` | `null` | Optional normalized waveform peaks (0..1) resampled to `PeakCount` bars. |
| `ArtworkAlt` | `string?` | `null` | Optional cover description for assistive technology; `null` marks the cover decorative. |
| `ArtworkBitmap` | `Bitmap?` | `null` | Optional custom cover bitmap (square center-cropped); overrides `Artwork` when set. |

## Related

- [Voice orb](/arc/voice-orb): Reactive 5-harmonic fluid marble voice sphere with Listening/Thinking/Speaking states.
- [Voice recorder](/arc/voice-recorder): Interactive audio capture pill with live waveform, review playback, and send.
- [Audio player](/arc/audio-player): Compact inline audio player bar with play/pause and time scrubber.
- [Slider](/arc/slider): Plain value slider without surrounding media transport chrome.

## Source

- `src/AwA.Arc.Special.Visuals/AudioVideo/NowPlaying.cs`
- NuGet package: `AwAUI.Arc.Special`
