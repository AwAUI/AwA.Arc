---
title: "Media player"
summary: "An audio player with album art badge, playlist, seek slider, wrapping previous and next controls, volume with mute toggle, and active-track equalizer bars."
---

<Demo name="Media player" />

## When to use

`MediaPlayer` presents a self-contained audio player card and interactive playlist in one block. The upper player card shows the current track's album art badge, title, `AccentBadge` (`FLAC`, `24-bit`, `Spatial`, `Hi-Res`), `Artist · Album` metadata, `Playing` / `Paused` status pill, seek `Slider` with `m:ss` elapsed/duration readout, wrapping previous/next transport buttons, and a mute toggle with volume `Slider`. Below it, clicking any playlist row jumps straight to that track while the active playing track displays a three-bar equalizer indicator.

- **Podcast episodes, course audio, or sample previews**: Group a short sequence of tracks beside product documentation or release notes.
- **Soundtracks, mixes, and ambient focus loops**: Let users scrub, skip with wrap-around, adjust volume or mute, and see live playback progress advance second by second.
- **Voice notes and recorded call playlists**: Review a curated list of tracks inside a dashboard or drawer without building custom transport state.

## When not to use

- **A large searchable or virtualized music library**: `MediaPlayer` renders every `MediaTrack` in a flat playlist stack; use [Data grid](/arc/data-grid) or [Table](/arc/table) for large catalogs and pass only the active queue to `MediaPlayer`.
- **Video playback with captions and chapters**: Use [Video player](/arc/video-player).
- **A compact single-clip voice player**: Use [Audio player](/arc/audio-player) or [Speech player](/arc/speech-player).

## Usage

Install `AwAUI.Arc.Blocks.Marketing` and register Arc theme tokens and marketing block controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<MediaPlayer Tracks="@_sessionTracks" />
```

### Imperative C# usage

```csharp
var player = new MediaPlayer
{
    Tracks =
    [
        new MediaTrack("t1", "Midnight Compiler", "Arc Ambient Sessions", "Deep Focus Vol. 2", 214, "FLAC"),
        new MediaTrack("t2", "Critically Damped", "Sora & The Springs", "Motion Studies", 186, "24-bit"),
        new MediaTrack("t3", "Northern Aurora", "Kestrel Collective", "Linear Light", 242, "Spatial"),
    ],
};
```

## Anatomy and states

### Anatomy

1. **Header bar (`BlockParts.HeaderBar`)**: Displays `"Media player"` and `"Playlist transport with wrapping skip, seek bar, and volume controls"`.
2. **Now-playing card**:
   - **Track identity**: `64 × 64` accent album art tile (`ArcIcons.Music`), track `Title`, `AccentBadge` (`BadgeVariant.Accent`), `Artist · Album` subtitle, and a live `Playing` (`BadgeVariant.Success` with dot) or `Paused` (`BadgeVariant.Outline`) badge.
   - **Seek bar & clock**: Continuous `Slider` (`0` to `current.DurationSeconds`, `Step = 1`) above `tabular-nums` monospace `m:ss` elapsed and total timestamps.
   - **Transport & volume**: Previous (`ChevronLeft`), Play/Pause primary `Button`, and Next (`ChevronRight`) buttons alongside a mute toggle (`BellOff` / `Volume2`) and `0–100` volume `Slider` (`Step = 2`, initial `78%`).
3. **Interactive playlist**: Lists every `MediaTrack` with either its 1-based track index or three vertical equalizer bars (when `active && playing`), track title and artist, and formatted `m:ss` duration.
4. **Live region (`BlockAnnouncer`)**: Announces `"Playing {Title}"`, `"Paused {Title}"`, `"Track: {Title}"`, and `"Selected track {Title}"`.

### Playback, wrapping skip, and mute behavior

- **Timer & auto-advance**: When playing, `Root.Clock` ticks once per second to increment playback position (`_positionSeconds`) and wraps automatically to `(idx + 1) % tracks.Count` at `0:00` when a track reaches `DurationSeconds`.
- **Wrapping skip**: Previous and Next wrap modulo `tracks.Count`, resetting position to `0:00` while preserving the current playing or paused state.
- **Volume & mute**: Dragging the volume `Slider` to `<= 0.1` sets muted state automatically; toggling mute preserves the prior volume value so unmuting restores it.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the `BlockParts.Shell` container (`arc-block-media-player`), and `Rest` forwards unmatched attributes to the rendered root element.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Clock-driven playback progress**: A 1-second `Root.Clock` timer updates the elapsed `m:ss` readout and seek `Slider` smoothly while playing and disposes cleanly on pause or unmount.
- **Playlist selection feedback**: Switching tracks or toggling play/pause immediately swaps active row border highlights, accent typography, and the three-bar playing indicator.

## Accessibility and keyboard

- **Live announcements**: `BlockAnnouncer` announces play/pause toggles, previous/next track skips, and playlist row selections to screen readers.
- **Explicit status & numeric readouts**: `Playing` / `Paused` status is presented both by badge text and dot indicator, and timestamps use `tabular-nums` monospace formatting (`m:ss`).
- **Note on icon-only transport controls**: Previous, Next, and Mute buttons render icon glyphs (`ChevronLeft`, `ChevronRight`, `Volume2` / `BellOff`). Add `aria-label` via host wrappers or inspect focus order cleanly around the Play/Pause button.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus across the seek `Slider`, Previous, Play/Pause, Next, mute toggle, and volume `Slider`. |
| `Left` / `Right` (on seek or volume `Slider`) | Scrubs track position by `1` second or adjusts volume by `2%` per step. |
| `Enter` / `Space` | Activates Previous, Play/Pause, Next, or the mute toggle button. |

## API reference

Public properties on `MediaPlayer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Tracks` | `IReadOnlyList<MediaTrack>?` | `null` | Playlist tracks rendered by the player; falls back to 4 built-in `DefaultTracks` when `null` or empty. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `MediaTrack` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for the track record. |
| `Title` | `string` | `—` | Primary track title shown in the now-playing card and playlist row. |
| `Artist` | `string` | `—` | Artist name displayed alongside `Album` in the card and beneath `Title` in the playlist. |
| `Album` | `string` | `—` | Album or collection name appended after `Artist ·` in the now-playing card. |
| `DurationSeconds` | `int` | `—` | Total track duration in seconds used for the seek `Slider` maximum and `m:ss` labels. |
| `AccentBadge` | `string` | `—` | Short format or quality label shown in the accent `Badge` beside `Title` (e.g. `"FLAC"`, `"Spatial"`). |

## Related

- [File upload](/arc/file-upload): Validated asset upload dropzone and queue with per-file progress bars and retry actions.
- [Audio player](/arc/audio-player): Compact inline audio player control for single-track playback.
- [Video player](/arc/video-player): Full video playback block with poster, captions, and chapters.
- [Slider](/arc/slider): Range slider primitive powering the seek and volume controls.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Media/MediaPlayer.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
