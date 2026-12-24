---
title: "Now playing"
summary: "Animated album bar & live audio visualizer pill."
---

<Demo name="NowPlaying" />

## When to use

`NowPlaying` — Animated album bar & live audio visualizer pill.

- Use when you need animated album bar & live audio visualizer pill.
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
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`NowPlaying` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Animated album bar & live audio visualizer pill.
- Persistent "now playing" media player matching official Arc `NowPlaying` 1:1: a 336 × 64 px mini bar (cover thumbnail, title/artist, 3-bar dancing levels, play and next) that grows in place in one continuous spring morph (`Expand` ω=11.34 ζ=0.9 / `Collapse` ω=11.3 ζ=1) into the 410.8 px full player with a 192 px cover banner, 54-bar scrubbable waveform with continuous playhead cut and 1.18× firm-spring stretch, tabular elapsed/remaining timestamps, and previous/play/next controls.
- Shared artwork, play, and next elements fly between layouts while secondary parts stagger in and out with vertical rise and 2 px blur.
- All continuous animations (shell spring, shared-element flight, artwork slide/blur/crossfade, play/pause glyph morph, waveform cut/stretch, level bars, restart glide, pull-to-collapse) run via DrawingSurface + InvalidatePaint and imperative SetStyleOverride with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `img`, `slider`.
- **ARIA attributes**: `aria-expanded`, `aria-hidden`, `aria-label`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`, `aria-valuetext`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |

## Responsive and performance notes

- **Responsive**: Shared artwork, play, and next elements fly between layouts while secondary parts stagger in and out with vertical rise and 2 px blur.

## API reference

Public properties and callbacks on `NowPlaying`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CurrentTime` | `TimeSpan?` | `null` | Host-reported playback position (for wiring real audio). Each new value corrects the built-in clock, which continues smoothly between updates; ignored while the user is dragging the waveform. |
| `DefaultIndex` | `int` | `0` | Initial active track index when Index is uncontrolled (default 0). |
| `DefaultIsExpanded` | `bool` | `false` | Initial expanded state when IsExpanded is uncontrolled (default false). |
| `DefaultIsPlaying` | `bool` | `false` | Initial playing state when IsPlaying is uncontrolled (default false). |
| `Index` | `int?` | `null` | Optional controlled active track index. |
| `IsCompact` | `bool?` | `null` | Optional compact-mode override (drops mini next button); null follows the 360 px viewport breakpoint. |
| `IsExpanded` | `bool?` | `null` | Optional controlled expanded state (false shows the 336×64 mini bar; true shows the full player). |
| `IsPlaying` | `bool?` | `null` | Optional controlled playing state. |
| `Label` | `string` | `"Now playing"` | Accessible label for the player region ("Now playing"). |
| `Labels` | `NowPlayingLabels` | `NowPlayingLabels` | Label and localization strings consumed by the component. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (e.g., for Reduced Motion demos and tests). |
| `PeakCount` | `int` | `54` | Number of waveform bars rendered across the scrubber (default 54, clamped 8..240). |
| `RestartThreshold` | `TimeSpan` | `TimeSpan` | Elapsed time beyond which Previous restarts the current track instead of skipping back (default 3 s). |
| `SeekPageStep` | `TimeSpan` | `TimeSpan` | Page Up / Page Down seek step on the waveform slider (default 30 s). |
| `SeekStep` | `TimeSpan` | `TimeSpan` | Arrow-key seek step on the waveform slider (default 5 s). |
| `Width` | `float?` | `null` | Optional explicit shell width (clamped to max 336 px); null fills up to 336 px. |
| `Tracks` | `IReadOnlyList<NowPlayingTrack>?` | `null` | Queue of tracks; defaults to CreateTracks. |
| `OnExpandedChanged` | `Action<bool>?` | `null` | Invoked when expanded/mini mode toggles. |
| `OnExpandedChangedDetail` | `Action<NowPlayingExpandedChangedEventArgs>?` | `null` | Detailed expand/collapse callback. |
| `OnIndexChanged` | `Action<int>?` | `null` | Invoked when the active track index changes. |
| `OnIndexChangedDetail` | `Action<NowPlayingIndexChangedEventArgs>?` | `null` | Detailed track index change callback carrying direction and reason. |
| `OnPlayingChanged` | `Action<bool>?` | `null` | Invoked when playback starts or pauses. |
| `OnPlayingChangedDetail` | `Action<NowPlayingPlayingChangedEventArgs>?` | `null` | Detailed play/pause callback. |
| `OnReady` | `Action<NowPlaying>?` | `null` | Invoked once when the player mounts so hosts can call Play, Next, etc. |
| `OnSeek` | `Action<TimeSpan>?` | `null` | Invoked when the user scrubs, keyboard-seeks, restarts, or calls SeekTo. |
| `OnSeekRequested` | `Action<NowPlayingSeekEventArgs>?` | `null` | Detailed seek callback carrying the seek reason. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentTrack` | `NowPlayingTrack?` | `not extracted` | Read-only current track state exposed by the component. |
| `Position` | `TimeSpan` | `not extracted` | Read-only position state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `NowPlayingArtworkKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `LowOrbit` | `0` |  |
| `Saltwind` | `1` |  |
| `Lanterns` | `2` |  |
| `Facets` | `3` |  |
| `Riverglass` | `4` |  |

### `NowPlayingExpandedChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsExpanded` | `bool` | `—` | True when the full player opens, false when it folds back into the mini bar. |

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
| `ExpandButton` | `string` | `—` | The mini bar's main button, which opens the full player: `{0}` title, `{1}` artist. |
| `CollapseButton` | `string` | `—` | The round button on the artwork that folds the player back. |
| `PlayButton` | `string` | `—` | The play button while paused: `{0}` title. |
| `PauseButton` | `string` | `—` | The play button while playing: `{0}` title. |
| `NextButton` | `string` | `—` | The next button. |
| `PreviousButton` | `string` | `—` | The previous button. |
| `Position` | `string` | `—` | The requested playback position from the start of the track. |
| `PositionValue` | `string` | `—` | The waveform slider's spoken value: `{0}` elapsed, `{1}` length, both m:ss. |
| `Announcement` | `string` | `—` | What the live region announces on track change, play and pause: `{0}` title, `{1}` artist, `{2}` state. |
| `Playing` | `string` | `—` | The state word while playing. |
| `Paused` | `string` | `—` | The state word while paused. |
| `RemainingSign` | `string` | `—` | The sign before the remaining time at the right of the time row (U+2212 minus). |

### `NowPlayingPlayingChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsPlaying` | `bool` | `—` | True when playback started, false when it paused. |

### `NowPlayingSeekEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Position` | `TimeSpan` | `—` | The requested playback position from the start of the track. |
| `Reason` | `NowPlayingSeekReason` | `—` | Whether a skip or the end of a track caused the change. |

### `NowPlayingSeekReason` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Drag` | `0` | A press or drag on the waveform ended (the position where it was released). |
| `Keyboard` | `1` | An arrow, Page Up / Page Down, Home or End key on the waveform. |
| `Restart` | `2` | Previous restarted the track because more than the restart threshold had played (always zero). |
| `Method` | `3` | A call to SeekTo. |

### `NowPlayingSkipDirection` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Forward` | `0` | To the next track: the old cover leaves to the left and the new one comes in from the right. |
| `Backward` | `1` | To the previous track: the old cover leaves to the right and the new one comes in from the left. |

### `NowPlayingTrack` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Artist` | `string` | `—` | Text data supplied by the consuming application. |
| `Duration` | `TimeSpan` | `—` | Structured data supplied by the consuming application. |
| `Artwork` | `NowPlayingArtworkKind` | `—` | Structured data supplied by the consuming application. |
| `Peaks` | `IReadOnlyList<double>?` | `—` | Collection data supplied by the consuming application. |
| `ArtworkAlt` | `string?` | `—` | Optional description of the cover for assistive tech; null makes the cover decorative. |
| `ArtworkBitmap` | `Bitmap?` | `—` | Optional custom cover bitmap (square center-cropped); when null, renders Artwork. |

## Related

- [Voice orb](/arc/voice-orb): Reactive 5-harmonic fluid marble voice sphere with Listening/Thinking/Speaking states.
- [Voice recorder](/arc/voice-recorder): Interactive audio capture pill with live waveform, review playback, and send.

## Source

- `src/AwA.Arc.Special.Visuals/AudioVideo/NowPlaying.cs`
- NuGet package: `AwAUI.Arc.Special`
