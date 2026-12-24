---
title: "Voice orb"
summary: "Reactive 5-harmonic fluid marble voice sphere with Listening/Thinking/Speaking states."
---

<Demo name="VoiceOrb" />

## When to use

`VoiceOrb` — Reactive 5-harmonic fluid marble voice sphere with Listening/Thinking/Speaking states.

- Use when you need reactive 5-harmonic fluid marble voice sphere with Listening/Thinking/Speaking states.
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

`VoiceOrb` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Every state change glides on 10 coupled springs (k=55, c=17, preserving velocity on interruption).
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: The sphere body is rendered from a reused CPU domain-warped Perlin marble texture clipped to a 96-point closed Catmull-Rom cubic Bézier outline inside DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.
- **Performance**: When ShowControls and ShowTranscript are both , renders the pure frameless `Size × Size` orb suitable for composing with VoiceTranscript and VoiceControls.

## API reference

Public properties and callbacks on `VoiceOrb`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | Whether the ambient fluid animation runs automatically in Full motion (default true). |
| `InputLevel` | `double?` | `null` | Optional explicit microphone input level (0..1); null uses LevelSource or simulated speech. |
| `IsMuted` | `bool?` | `null` | Optional controlled mute state (applies while listening). |
| `Label` | `string?` | `null` | Fixed accessible name override; when null or default in pure mode, derives from Labels. |
| `Labels` | `VoiceOrbLabels` | `VoiceOrbLabels` | Label and localization strings consumed by the component. |
| `LevelSource` | `IVoiceOrbLevelSource?` | `null` | Optional custom audio level source used when explicit levels are not set. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (e.g. for Reduced Motion demos). |
| `OutputLevel` | `double?` | `null` | Optional explicit assistant speech output level (0..1); null uses PulseOutput, LevelSource, or simulated speech. |
| `ShowControls` | `bool` | `true` | Whether to render the state and mute controls beneath the orb (default true for standalone mode; set false for pure orb). |
| `ShowTranscript` | `bool` | `true` | Whether to show the live caption beneath the orb (default true for standalone mode; set false for pure orb). |
| `Size` | `float` | `208` | Diameter of the orb canvas in logical pixels (default 208; body is ~60 %, rest is halo and ripples). |
| `State` | `VoiceOrbState?` | `null` | Optional controlled orb state. |
| `Tint` | `Color?` | `null` | Primary tint color; defaults to the theme accent. |
| `Tint2` | `Color?` | `null` | Secondary tint color for marble veins; defaults to DeriveTint2 of the primary tint. |
| `Script` | `IReadOnlyList<VoiceOrbScriptTurn>?` | `null` | Optional script turns shown in the standalone transcript caption. |
| `OnMuteChanged` | `Action<bool>?` | `null` | Invoked when mute is toggled. |
| `OnReady` | `Action<VoiceOrb>?` | `null` | Invoked when the component mounts so callers can call PulseOutput. |
| `OnStateChanged` | `Action<VoiceOrbState>?` | `null` | Invoked when the orb state changes interactively. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `VoiceOrbLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Idle` | `string` | `—` | The name while idle. |
| `Listening` | `string` | `—` | The name while listening. |
| `Thinking` | `string` | `—` | The name while thinking. |
| `Speaking` | `string` | `—` | The name while speaking. |
| `Muted` | `string` | `—` | The name while listening with the microphone muted. |

### `VoiceOrbScriptTurn` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `User` | `string` | `—` | The user's words: base size in the secondary text color. |
| `Assistant` | `string` | `—` | The assistant's words: base size in the foreground color. |

### `VoiceOrbState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | The name while idle. |
| `Listening` | `1` | The name while listening. |
| `Thinking` | `2` | The name while thinking. |
| `Speaking` | `3` | The name while speaking. |

## Related

- [Now playing](/arc/now-playing): Animated album bar & live audio visualizer pill.
- [Voice recorder](/arc/voice-recorder): Interactive audio capture pill with live waveform, review playback, and send.

## Source

- `src/AwA.Arc.Special.Visuals/AudioVideo/VoiceOrb.cs`
- NuGet package: `AwAUI.Arc.Special`
