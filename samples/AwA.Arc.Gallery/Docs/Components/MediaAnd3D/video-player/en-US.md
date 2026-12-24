---
title: "Video player"
summary: "Zero-copy Metal/AVFoundation video surface and player with WebP posters, WebVTT/SRT captions, chapter markers, scrubbing, speed and keyboard shortcuts."
---

<Demo name="Aurora — VideoPlayer with Captions & Chapters" />

## When to use

`VideoPlayer` — Zero-copy Metal/AVFoundation video surface and player with WebP posters, WebVTT/SRT captions, chapter markers, scrubbing, speed and keyboard shortcuts.

- Use when you need zero-copy Metal/AVFoundation video surface and player with WebP posters, WebVTT/SRT captions, chapter markers, scrubbing, speed and keyboard shortcuts.
- **Developer and ops consoles**: embed live terminal emulation, PDF inspection, or native media playback directly in desktop apps.
- **Interactive 3D product previews**: load glTF/GLB assets with orbit camera controls, raycast picking, and lighting presets.
- **Synchronized caption and waveform playback**: review audio or video assets with frame-accurate seeking and keyboard shortcuts.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Video` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Video
```

```csharp
ArcTheme.Register();
AwA.Arc.Video.ArcVideoControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Real Animated Films — Sintel & Big Buck Bunny

Switch between two Blender Foundation open movie trailers (CC BY 3.0) with real sound, posters, and seamless source switching.

<Demo name="Real Animated Films — Sintel & Big Buck Bunny" />

### Caption Styling — Text Size & Box Opacity

English captions enabled by default with live sliders controlling CaptionFontScale (0.75x–2.0x) and CaptionBackgroundOpacity (0–1).

<Demo name="Caption Styling — Text Size & Box Opacity" />

### Direct VideoSurface & Custom Chrome

Bare VideoSurface driven directly by IVideoPlayer with custom transport buttons and live playback backend / render-path diagnostics.

<Demo name="Direct VideoSurface & Custom Chrome" />

## Anatomy and states

`VideoPlayer` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Zero-copy Metal/AVFoundation video surface and player with WebP posters, WebVTT/SRT captions, chapter markers, scrubbing, speed and keyboard shortcuts.
- Full video player component combining VideoSurface, poster image, VideoCaptionLayer, chapter markers and navigation (VideoChapters), drag-scrubbable timeline, volume bar, speed/mute/loop/caption controls, click-to-toggle stage, and keyboard shortcuts (Space/K, J/L, ←/→, M, C).
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |

## API reference

Public properties and callbacks on `VideoPlayer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CaptionBackgroundOpacity` | `double` | `0.78` | Opacity of the dark backdrop box behind rendered captions (0–1). |
| `CaptionFontScale` | `double` | `1.0` | Multiplier for caption text size (0.7–2.0). |
| `Height` | `float` | `382` | Height of the component or drawing surface, in device-independent units. |
| `IsLooping` | `bool` | `false` | Controls whether the component is in the looping state. |
| `Player` | `IVideoPlayer?` | `null` | Controls the player setting. |
| `Poster` | `Bitmap?` | `null` | Still frame shown before the first decoded video frame arrives. |
| `ShowControls` | `bool` | `true` | Controls whether the controls is visible. |
| `Source` | `VideoSource?` | `null` | Video media source (file, URI or bytes) loaded automatically when set. |
| `Stretch` | `VideoStretchMode` | `Contain` | Aspect ratio fitting mode: Contain, Cover or Fill. |
| `Title` | `string?` | `null` | Optional title badge overlaid in the top-left corner of the video stage. |
| `Width` | `float` | `680` | Width of the component or drawing surface, in device-independent units. |
| `TextTracks` | `IReadOnlyList<VideoTextTrack>?` | `null` | WebVTT/SRT captions, subtitles and chapter tracks. |
| `OnStateChanged` | `Action<VideoPlaybackState>?` | `null` | Invoked after state changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveCaptionTrack` | `VideoTextTrack?` | `not extracted` | Read-only active caption track state exposed by the component. |
| `ActivePlayer` | `IVideoPlayer` | `not extracted` | Read-only active player state exposed by the component. |
| `Chapters` | `IReadOnlyList<VideoCue>` | `not extracted` | Read-only chapters state exposed by the component. |
| `CurrentChapter` | `VideoCue?` | `not extracted` | Read-only current chapter state exposed by the component. |
| `State` | `VideoPlaybackState` | `not extracted` | Read-only state state exposed by the component. |

## Supporting types

### `VideoCue` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string?` | `—` | Stable identifier for the model instance. |
| `Start` | `TimeSpan` | `—` | Structured data supplied by the consuming application. |
| `End` | `TimeSpan` | `—` | Structured data supplied by the consuming application. |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |
| `Runs` | `IReadOnlyList<VideoCueRun>` | `—` | Collection data supplied by the consuming application. |
| `Line` | `double?` | `—` | Structured data supplied by the consuming application. |
| `LineIsPercent` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Position` | `double?` | `—` | Structured data supplied by the consuming application. |
| `Size` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Align` | `VideoCueAlign` | `—` | Structured data supplied by the consuming application. |

### `VideoPlaybackState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` |  |
| `Loading` | `1` |  |
| `Paused` | `2` |  |
| `Playing` | `3` |  |
| `Buffering` | `4` |  |
| `Ended` | `5` |  |
| `Failed` | `6` |  |

### `VideoSource` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `DisplayName` | `string?` | `—` | Text data supplied by the consuming application. |

### `VideoStretchMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Contain` | `0` |  |
| `Cover` | `1` |  |
| `Fill` | `2` |  |

### `VideoTextTrack` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsEmbedded` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Kind` | `VideoTextTrackKind` | `—` | Structured data supplied by the consuming application. |
| `Language` | `string?` | `—` | Text data supplied by the consuming application. |
| `Label` | `string?` | `—` | Display label shown in the UI. |
| `Source` | `Uri?` | `—` | Structured data supplied by the consuming application. |
| `IsDefault` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Text` | `string?` | `—` | Text data supplied by the consuming application. |
| `Cues` | `IReadOnlyList<VideoCue>` | `—` | Collection data supplied by the consuming application. |
| `Warnings` | `IReadOnlyList<string>` | `—` | Collection data supplied by the consuming application. |
| `DisplayLabel` | `string` | `—` | Text data supplied by the consuming application. |

### `VideoTextTrackKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Captions` | `0` |  |
| `Subtitles` | `1` |  |
| `Chapters` | `2` |  |
| `Descriptions` | `3` |  |

## Related

- [Terminal](/arc/terminal-view): High-performance VT100/xterm terminal emulator with TrueColor SGR, OSC hyperlinks, CJK wide glyphs, alternate screen, search, selection and row-cache painting.
- [PDF viewer](/arc/pdf-viewer): Full-featured PDF document viewer with page navigation, outline sidebar, text search, selection, zoom and safe link policy.
- [Audio player](/arc/audio-player): Native AVFoundation & PCM/WAV audio player with cover art, interactive waveform scrubbing, playlist controls, loop, volume and keyboard shortcuts.
- [Graphics 3D](/arc/graphics-3d): GPU OpenGL & software PBR 3D scene graph, glTF/GLB loader with textures & animations, OrbitControls, Raycaster picking, Viewport3D and ModelViewer.

## Source

- `src/AwA.Arc.Video/Controls/VideoPlayer.cs`
- NuGet package: `AwAUI.Arc.Video`
