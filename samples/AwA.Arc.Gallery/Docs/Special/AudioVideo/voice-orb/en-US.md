---
title: "Voice orb"
summary: "A reactive 5-harmonic fluid marble voice sphere that breathes at rest, ripples while listening, swirls while thinking, and pulses as it speaks."
---

<Demo name="VoiceOrb" />

## When to use

`VoiceOrb` is the visual focal point of a live voice conversation with an assistant. Its domain-warped fluid marble sphere communicates turn-taking at a glance: it breathes gently at rest (`Idle`), swells with input level and emits dual concentric ripples while `Listening` (or turns quiet and desaturated when muted), draws inward with a bright rotating rim band while `Thinking`, and grows organic 5-harmonic Catmull-Rom lobes pulsing with speech while `Speaking`. You can use it standalone with built-in controls and captions (`ShowControls="true"`, `ShowTranscript="true"`) or set both to `false` for a pure frameless orb paired with `VoiceTranscript`, `VoiceControls`, and `VoiceOrbSession`.

- **Hands-free assistant surfaces**: kitchen displays, automotive dashboards, kiosk help desks, or live voice-call views.
- **Voice mode inside a chat workspace**: tap to enter a spoken exchange where the orb replaces the text composer until the call ends.
- **Clear turn-taking and mute feedback**: distinct visual states confirm immediately when the assistant hears you, is processing, is speaking, or is muted.

## When not to use

- **Recording a voice note to review and send**: use [Voice recorder](/arc/voice-recorder), which captures a take with a live waveform and review step.
- **Streaming a written chat conversation**: use [Chat thread](/arc/chat-thread) or [AI answer](/arc/ai-answer); live captions only show the active turn.
- **A generic loading indicator**: use [Progress](/arc/progress) or [Skeleton](/arc/skeleton); the orb's thinking swirl signifies conversational turn processing.
- **Dictating text directly into an input box**: use [Dictation button](/arc/dictation-button).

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

<VoiceOrb State="@orbState"
          IsMuted="@isMuted"
          Size="200"
          ShowControls="true"
          ShowTranscript="true" />
```

### Programmatic C# usage (pure orb + `VoiceTranscript` + `VoiceControls`)

```csharp
using AwA.Arc.Special;

var state = new State<VoiceOrbState>(VoiceOrbState.Idle);
var muted = new State<bool>(false);
var active = new State<bool>(false);
var elapsed = new State<TimeSpan>(TimeSpan.Zero);

new Div
{
    Class = "flex flex-col items-center gap-3.5 max-w-[480px]",
    Children =
    [
        new VoiceOrb
        {
            State = state.Value,
            IsMuted = muted.Value,
            Size = 200f,
            ShowControls = false,
            ShowTranscript = false,
            OnReady = orb => orb.PulseOutput(0.8),
        },
        new VoiceTranscript
        {
            Turn = 1,
            Speaker = VoiceTranscriptSpeaker.Assistant,
            Text = "Sounds like a crisp weekend plan.",
            IsComplete = true,
        },
        new VoiceControls
        {
            IsActive = active.Value,
            IsMuted = muted.Value,
            Elapsed = elapsed.Value,
            OnStartRequested = () => { active.Value = true; state.Value = VoiceOrbState.Listening; },
            OnMuteChanged = next => muted.Value = next,
            OnEndRequested = () => { active.Value = false; state.Value = VoiceOrbState.Idle; },
        },
    ],
};
```

### States and visual cues

| State | Body | Halo & rim | Normalized radius (share of `Size`) |
| --- | --- | --- | --- |
| `Idle` | Slow domain-warped marble flow | Faint atmospheric halo; breathes every 5.03 s | `0.302 ± 0.0085` |
| `Listening` | Swells with `InputLevel` | Two concentric ripples expand from the rim; halo brightens | `0.31` up to `~0.34` when loud |
| `Listening` + `IsMuted` | Desaturated darker gray | No ripples, dim halo | `0.295` |
| `Thinking` | Draws inward; marble twists into a swirl | Luminous ~60° band orbits clockwise at 160°/s | `0.275` |
| `Speaking` | Lumpier 5-harmonic outline pulsing per word | Strongest halo | `0.31` up to `~0.34` |

### Audio levels and custom tints

`VoiceOrb` never opens a microphone or speaker directly. While `Listening` it reads `InputLevel` (0..1) every frame, and while `Speaking` it reads `OutputLevel` (0..1). When left `null`, it falls back to `LevelSource` (`IVoiceOrbLevelSource`) or `VoiceOrbSimulatedLevels.Default`. For TTS or streamed audio, you can also call `PulseOutput(strength)` per spoken word to trigger a sharp-attack, 1.5 s-decay swell.

`Tint` defaults to the theme accent and drives the marble body, halo, and acoustic ripples; `Tint2` overrides the lighter marble veins (or derives automatically in OKLCH via `VoiceOrb.DeriveTint2(Color)`—boosting lightness to ≥ 68%, 55% chroma, and shifting warm hues toward orange/gold).

## Anatomy and states

1. **Sphere body**: CPU-rendered domain-warped Perlin marble texture clipped to a 96-point closed Catmull-Rom cubic Bézier outline.
2. **Halo**: 25-stop exponential radial glow fading out by `0.47 × Size`.
3. **Ripples** (`Listening`): dual rings born 4 px outside the rim easing outward to 19 px; louder input increases spawn cadence.
4. **Thinking band** (`Thinking`): bright rim arc rotating clockwise at 160°/s with subtle edge glow spill.
5. **Standalone caption & controls** (when `ShowTranscript` / `ShowControls` are `true`): `VoiceTranscript` live caption region and pill control bar for cycling states and toggling mute.

### Content guidelines

Keep transcript sentences concise so they fit cleanly in two centered lines (`VoiceTranscript` wraps with balanced lines up to 480 px). Use system lines for brief call status notes ("Call ended after 1:07."), and keep mute controls clearly bound to your actual microphone capture stream—never gray out the orb without halting audio input.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- State transitions glide across 10 coupled shape springs (`k=55`, `c=17`), preserving velocity across rapid interruptions so fast cycles between `Listening`, `Thinking`, and `Speaking` never snap.
- Rendered via a reused CPU marble texture clipped inside `DrawingSurface` via `InvalidatePaint()` and driven by `UIClock` with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel` (and `MotionLevelOverride`): **Full** runs continuous breathing, ripples, swirl, and spring transitions; **Reduced** and **Off** snap to a crisp still pose per state and halt the frame loop.

## Accessibility and keyboard

- In pure orb mode (`ShowControls == false && ShowTranscript == false`), the root renders with `role="img"` and an `aria-label` reflecting the active state via `Labels` (or fixed `Label`).
- In standalone mode, the orb trigger and state/mute buttons render as native `<button type="button">` elements with `aria-label` and `aria-pressed` on the mute toggle.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves between the standalone orb trigger, state selector buttons, and mute toggle |
| `Enter` / `Space` | Cycles the orb state (on the orb trigger), selects a state, or toggles `IsMuted` |

## API reference

Public properties and callbacks on `VoiceOrb`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | Whether the ambient fluid animation runs automatically in `Full` motion. |
| `InputLevel` | `double?` | `null` | Optional explicit microphone input level (`0..1`); `null` uses `LevelSource` or simulated speech. |
| `IsMuted` | `bool?` | `null` | Optional controlled mute state (applies while listening). |
| `Label` | `string?` | `null` | Fixed accessible name override; when `null`, derives from `Labels` for the active state. |
| `Labels` | `VoiceOrbLabels` | `VoiceOrbLabels` | Per-state accessible name templates. |
| `LevelSource` | `IVoiceOrbLevelSource?` | `null` | Custom audio level source polled each frame when explicit levels are unset. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `OutputLevel` | `double?` | `null` | Optional explicit assistant speech output level (`0..1`); `null` uses `PulseOutput()`, `LevelSource`, or simulated speech. |
| `ShowControls` | `bool` | `true` | Renders state and mute buttons beneath the orb when `true`; set `false` with `ShowTranscript="false"` for the pure frameless orb. |
| `ShowTranscript` | `bool` | `true` | Renders the live `VoiceTranscript` caption beneath the orb when `true`. |
| `Size` | `float` | `208` | Diameter of the orb canvas in logical pixels (clamped 32–512; body fills ~60%, rest accommodates halo and ripples). |
| `State` | `VoiceOrbState?` | `null` | Optional controlled orb state (`Idle`, `Listening`, `Thinking`, `Speaking`). |
| `Tint` | `Color?` | `null` | Primary marble, halo, and ripple color; defaults to theme `Accent`. |
| `Tint2` | `Color?` | `null` | Secondary marble vein color; defaults to `DeriveTint2(Tint)`. |
| `Script` | `IReadOnlyList<VoiceOrbScriptTurn>?` | `null` | Optional script turns cycled by the standalone transcript caption. |
| `OnMuteChanged` | `Action<bool>?` | `null` | Invoked when the mute button is toggled. |
| `OnReady` | `Action<VoiceOrb>?` | `null` | Invoked once on mount so callers can invoke `PulseOutput()`. |
| `OnStateChanged` | `Action<VoiceOrbState>?` | `null` | Invoked when the orb state changes interactively. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full 10-spring physics, continuous marble flow, ripples, and swirl band. |
| `Reduced` | `1` | Holds one crisp still frame per state without continuous animation. |
| `Off` | `2` | All motion disabled; state changes snap to a still pose immediately. |

### `VoiceOrbLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Idle` | `string` | `—` | Accessible name while `Idle`. |
| `Listening` | `string` | `—` | Accessible name while `Listening`. |
| `Thinking` | `string` | `—` | Accessible name while `Thinking`. |
| `Speaking` | `string` | `—` | Accessible name while `Speaking`. |
| `Muted` | `string` | `—` | Accessible name while `Listening` with microphone muted. |

### `VoiceOrbScriptTurn` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `User` | `string` | `—` | User utterance displayed in secondary text color. |
| `Assistant` | `string` | `—` | Assistant reply displayed in foreground text color. |

### `VoiceOrbState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Resting state with slow marble flow and 5.03 s gentle breathing. |
| `Listening` | `1` | Active listening state swelling with `InputLevel` and emitting dual rim ripples. |
| `Thinking` | `2` | Processing state drawing inward with a rotating rim band. |
| `Speaking` | `3` | Output state growing 5-harmonic fluid lobes pulsing with `OutputLevel` or `PulseOutput()`. |

## Related

- [Now playing](/arc/now-playing): Animated album bar & live audio visualizer pill.
- [Voice recorder](/arc/voice-recorder): Interactive audio capture pill with live waveform, review playback, and send.
- [Dictation button](/arc/dictation-button): Live speech-to-text trigger attached to an input field.
- [Speech player](/arc/speech-player): Read-aloud player for written assistant responses.
- [AI mascot](/arc/ai-mascot): Character-based assistant presence instead of an abstract sphere.

## Source

- `src/AwA.Arc.Special.Visuals/AudioVideo/VoiceOrb.cs`
- NuGet package: `AwAUI.Arc.Special`
