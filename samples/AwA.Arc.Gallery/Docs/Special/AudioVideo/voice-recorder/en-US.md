---
title: "Voice recorder"
summary: "Interactive audio capture pill with live waveform, review playback, and send."
---

<Demo name="VoiceRecorder" />

## When to use

`VoiceRecorder` — Interactive audio capture pill with live waveform, review playback, and send.

- Use when you need interactive audio capture pill with live waveform, review playback, and send.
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

`VoiceRecorder` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Below it, the 48px mic stretches into a recording bar with a breathing rose REC dot, tabular `m:ss.d` timer, and live scrolling waveform; stop turns the bar into a review with a 40-bar flexible scrubbable waveform; send morphs the bubble up into the thread; trash or Escape folds the bar back into the mic.
- All frame-to-frame animations run via DrawingSurface + InvalidatePaint and style overrides with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `VoiceRecorder`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ContactName` | `string` | `"Tomas Novak"` | Header contact name (default "Tomas Novak"). |
| `Label` | `string` | `"Voice messages"` | Accessible label for the voice recorder. |
| `Labels` | `VoiceRecorderLabels` | `VoiceRecorderLabels` | Label and localization strings consumed by the component. |
| `MaxDuration` | `TimeSpan` | `TimeSpan` | Maximum allowed recording duration (default 60 seconds, coerced to at least 1 second). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (Full, Reduced, Off). |
| `SentMeta` | `string?` | `"Just now"` | The meta line under a bubble you send (default "Just now"). |
| `ShowHeader` | `bool` | `false` | When true (or when ContactName/Topic are customized without Header), renders the built-in contact header. |
| `Topic` | `string` | `"Garden fence"` | Header topic subtitle (default "Garden fence"). |
| `Variant` | `VoiceRecorderVariant` | `VoiceRecorderVariant.Card` | Framing variant (Card or Plain). |
| `Messages` | `IReadOnlyList<VoiceRecorderMessage>?` | `null` | Initial voice messages in the thread; when null defaults to Thread. |
| `Header` | `Node?` | `null` | Optional custom header node above the thread, separated by a 1px hairline. |
| `LevelSource` | `VoiceRecorderLevelSource?` | `null` | Supplies the 90ms input levels while recording; null uses deterministic simulated speech. |
| `OnCancelled` | `Action<VoiceRecorderMessage>?` | `null` | Invoked when a recording or review take is discarded. |
| `OnMessageSent` | `Action<VoiceRecorderMessage>?` | `null` | Invoked when a recorded take is sent. |
| `OnPhaseChanged` | `Action<VoiceRecorderPhase>?` | `null` | Invoked whenever Phase transitions. |
| `OnReady` | `Action<VoiceRecorder>?` | `null` | Invoked once mounted with this VoiceRecorder instance for imperative commands. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Optional inline CSS style merged onto the root container (e.g., max-width/height). |
| `Elapsed` | `TimeSpan` | `not extracted` | Read-only elapsed state exposed by the component. |
| `Phase` | `VoiceRecorderPhase` | `not extracted` | Read-only phase state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `VoiceRecorderLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Hint` | `string` | `—` | The hint next to the mic while nothing is recorded. |
| `Record` | `string` | `—` | Accessible name of the mic button. |
| `StopAt` | `Func<string, string>` | `—` | Accessible name of the stop button, with the time recorded so far (updated every second). |
| `Discard` | `string` | `—` | Accessible name of the trash button while recording or reviewing. |
| `Send` | `string` | `—` | Accessible name of the send button. |
| `PlayPreview` | `string` | `—` | Accessible name of the review's play button. |
| `PausePreview` | `string` | `—` | Accessible name of the review's play button while the take plays. |
| `PlayIncoming` | `Func<string, string, string>` | `—` | Accessible name of an incoming bubble's play button: the sender and the length. |
| `PauseIncoming` | `Func<string, string, string>` | `—` | Accessible name of an incoming bubble's play button while it plays. |
| `PlayOwn` | `Func<string, string>` | `—` | Accessible name of your own bubble's play button: the length. |
| `PauseOwn` | `Func<string, string>` | `—` | Accessible name of your own bubble's play button while it plays. |
| `MessagesList` | `string` | `—` | Accessible name of the message list. |
| `AnnounceRecording` | `string` | `—` | Said when recording starts. |
| `AnnounceRecorded` | `Func<string, string>` | `—` | Said when recording stops (by hand or at the time limit), with the take's length. |
| `AnnounceSent` | `string` | `—` | Said when a take is sent. |
| `AnnounceDiscarded` | `string` | `—` | Said when a take is discarded. |

### `VoiceRecorderMessage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Duration` | `TimeSpan` | `—` | Structured data supplied by the consuming application. |
| `Peaks` | `IReadOnlyList<double>` | `—` | Collection data supplied by the consuming application. |
| `From` | `string?` | `—` | Text data supplied by the consuming application. |
| `Meta` | `string?` | `—` | Text data supplied by the consuming application. |
| `Avatar` | `Bitmap?` | `—` | Optional sender picture, drawn in a 28px circle; null shows the initials of From. |
| `IsIncoming` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `VoiceRecorderPhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | The hint and the mic button. |
| `Recording` | `1` | Recording: discard, the live bar with its timer and waveform, and stop. |
| `Review` | `2` | Reviewing the take: discard, playback with a scrubbable waveform, and send. |

### `VoiceRecorderVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Card` | `0` | A bordered, rounded card on the surface color. |
| `Plain` | `1` | No border, corner or background, to sit inside a page or a phone-sized column. |

## Related

- [Now playing](/arc/now-playing): Animated album bar & live audio visualizer pill.
- [Voice orb](/arc/voice-orb): Reactive 5-harmonic fluid marble voice sphere with Listening/Thinking/Speaking states.

## Source

- `src/AwA.Arc.Special.Visuals/AudioVideo/VoiceRecorder.cs`
- NuGet package: `AwAUI.Arc.Special`
