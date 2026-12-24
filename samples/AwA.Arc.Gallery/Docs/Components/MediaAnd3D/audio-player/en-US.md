---
title: "Audio player"
summary: "Native AVFoundation & PCM/WAV audio player with cover art, interactive waveform scrubbing, playlist controls, loop, volume and keyboard shortcuts."
---

<Demo name="Night Ferry Playlist — Audible AudioPlayer" />

## When to use

`AudioPlayer` — Native AVFoundation & PCM/WAV audio player with cover art, interactive waveform scrubbing, playlist controls, loop, volume and keyboard shortcuts.

- Use when you need native AVFoundation & PCM/WAV audio player with cover art, interactive waveform scrubbing, playlist controls, loop, volume and keyboard shortcuts.
- **Developer and ops consoles**: embed live terminal emulation, PDF inspection, or native media playback directly in desktop apps.
- **Interactive 3D product previews**: load glTF/GLB assets with orbit camera controls, raycast picking, and lighting presets.
- **Synchronized caption and waveform playback**: review audio or video assets with frame-accurate seeking and keyboard shortcuts.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Audio` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Audio
```

```csharp
ArcTheme.Register();
AwA.Arc.Audio.ArcAudioControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Compact Scrubber Bar

Minimal audio player with ShowWaveform = false and DefaultLoop = true for compact inline playback rows.

<Demo name="Compact Scrubber Bar" />

## Anatomy and states

`AudioPlayer` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Native AVFoundation & PCM/WAV audio player with cover art, interactive waveform scrubbing, playlist controls, loop, volume and keyboard shortcuts.
- Renders optional cover art, track title/subtitle, prev/next playlist navigation, play/pause, authentic PCM WAV peak waveform drag-scrubber, elapsed/duration readout, interactive volume bar, mute toggle, loop toggle, and keyboard shortcuts.
- **ARIA attributes**: `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |

## Responsive and performance notes

- **Performance**: Renders optional cover art, track title/subtitle, prev/next playlist navigation, play/pause, authentic PCM WAV peak waveform drag-scrubber, elapsed/duration readout, interactive volume bar, mute toggle, loop toggle, and keyboard shortcuts.

## API reference

Public properties and callbacks on `AudioPlayer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Cover` | `Bitmap?` | `null` | Controls the cover setting. |
| `DefaultLoop` | `bool` | `false` | Controls the default loop behavior or state. |
| `Player` | `IAudioPlayer?` | `null` | Controls the player setting. |
| `ShowWaveform` | `bool` | `true` | Renders real PCM WAV amplitude peak bars with drag-to-scrub support. |
| `Source` | `AudioSource?` | `null` | Audio source loaded from memory bytes, local file or URI. |
| `Subtitle` | `string?` | `null` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string?` | `null` | Primary title displayed by the component. |
| `Width` | `float` | `460` | Width of the component or drawing surface, in device-independent units. |
| `DrawCover` | `Action<DrawingContext, Rect>?` | `null` | Invoked when the draw cover event occurs; inspect the delegate signature for its event payload. |
| `OnNext` | `Action?` | `null` | Invoked when the next event occurs; inspect the delegate signature for its event payload. |
| `OnPrevious` | `Action?` | `null` | Invoked when the previous event occurs; inspect the delegate signature for its event payload. |
| `OnStateChanged` | `Action<AudioPlaybackState>?` | `null` | Invoked after state changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActivePlayer` | `IAudioPlayer` | `—` | Underlying playback engine (AVFoundation on macOS, SimulatedAudioBackend in CI). |

## Supporting types

### `AudioPlaybackState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` |  |
| `Loading` | `1` |  |
| `Paused` | `2` |  |
| `Playing` | `3` |  |
| `Ended` | `4` |  |
| `Failed` | `5` |  |

### `AudioSource` (class)

## Related

- [Terminal](/arc/terminal-view): High-performance VT100/xterm terminal emulator with TrueColor SGR, OSC hyperlinks, CJK wide glyphs, alternate screen, search, selection and row-cache painting.
- [PDF viewer](/arc/pdf-viewer): Full-featured PDF document viewer with page navigation, outline sidebar, text search, selection, zoom and safe link policy.
- [Video player](/arc/video-player): Zero-copy Metal/AVFoundation video surface and player with WebP posters, WebVTT/SRT captions, chapter markers, scrubbing, speed and keyboard shortcuts.
- [Graphics 3D](/arc/graphics-3d): GPU OpenGL & software PBR 3D scene graph, glTF/GLB loader with textures & animations, OrbitControls, Raycaster picking, Viewport3D and ModelViewer.

## Source

- `src/AwA.Arc.Audio/AudioPlayer.cs`
- NuGet package: `AwAUI.Arc.Audio`
