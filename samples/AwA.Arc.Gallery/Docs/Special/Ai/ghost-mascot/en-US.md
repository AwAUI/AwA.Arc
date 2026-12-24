---
title: "Ghost mascot"
summary: "A floating ghost mascot with a two-wave rippling hem, clipped OKLab form shade, and critically damped eyes that express Idle, Listening, Thinking, Writing, Done, Error, and Sleeping states."
---

<Demo name="Interactive Ghost Mascot" />

## When to use

`GhostMascot` gives an AI assistant a soft, approachable presence that communicates live state at a glance. A domed sheet floats over a rippling two-wave hem with an OKLab-derived form shade and expressive eyes on a critically damped spring. Because every state alters both the face and its accompanying marks (swirl, tiny writing pen, sparkles, or sleep Zs), the mascot stays unmistakable even at `24 px` inline beside chat replies.

- **Reply headers and composers**: place a `24–32 px` ghost beside the assistant's name while it listens, thinks, or streams text.
- **Generating image canvases**: float a `64 px` ghost over an active canvas with `ShowGround="false"` when the mascot is not resting on a surface.
- **Empty states and standby screens**: use a `96–160 px` ghost in `GhostMascotTone.Sheet` or `GhostMascotTone.Accent` to give an AI workspace an inviting focal anchor.

## When not to use

- **Geometric or architectural brand tones**: use [Cube mascot](/arc/cube-mascot) when a faceted 3D cube fits your visual identity better, or [Pixel mascot](/arc/pixel-mascot) for retro pixel art.
- **Structured step logs, tool calls, and elapsed timers**: use [Agent status](/arc/agent-status) or [Tool call](/arc/tool-call) when users need actionable run telemetry rather than ambient mood.
- **Known percentage progress**: use [Progress](/arc/progress) when you have a deterministic completion ratio.

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiMascotsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Special.Ai

<GhostMascot Size="120"
             Tone="GhostMascotTone.Accent"
             Status="@_phase"
             AssistantName="Atlas"
             Announce="true" />
```

### Programmatic C# usage

```csharp
@using AwA.Arc.Special.Ai

var ghost = new GhostMascot
{
    Size = 96f,
    Tone = GhostMascotTone.Sheet,
    AssistantName = "Atlas",
    Status = GhostMascotStatus.Thinking,
    Announce = true,
    OnStatusChanged = next => Log($"Ghost transitioned to {next}"),
};

// Advance as the assistant responds:
ghost.Status = GhostMascotStatus.Writing;
ghost.Status = GhostMascotStatus.Done;
```

Map your assistant's real lifecycle phases to `Status`: open microphone is `Listening`, waiting for the first token is `Thinking`, streaming output is `Writing`, finished is `Done`, failure is `Error`, standby is `Sleeping`, and ready is `Idle`. Leave `Status` unset (`null`) only for showcases—the ghost then cycles automatically through its showcase loop and reports transitions via `EffectiveStatus` and `OnStatusChanged`.

### Anatomy

1. **Sheet**: domed head, slightly flared sides, and a rounded hem shaped by two continuous traveling sine waves.
2. **Form shade**: a translucent darker OKLab tone clipped neatly to the lower-right silhouette.
3. **Expressive eyes & smile**: oval eyes on a critically damped spring that glance, blink, widen, follow the pointer (`FollowPointer`), track the pen tip, curve into happy arcs, or droop on error.
4. **Status marks**: the inward-curling `Thinking` swirl, the `Writing` pen and word-by-word line, twin four-point `Done` sparkles, and rising `Sleeping` Z marks.
5. **Ground shadow & status pill**: height-responsive floating drop shadow (`ShowGround`, `56 px` and up) and optional compact status caption (`ShowStatusLabel`).

## Examples

### All Assistant States

| `GhostMascotStatus` | Pose & expression | Accompanying marks |
| --- | --- | --- |
| `Idle` | Floats gently, blinks every `2.4–5.2 s`, and glances with saccades | None |
| `Listening` | Leans forward with wide attentive eyes and a slight head tilt | None |
| `Thinking` | Drifts up, turns translucent, and looks upward | Swirl drawing in from its outer end and erasing behind |
| `Writing` | Leans toward the line while eyes track the pen tip | Tiny pen writing word by word, then gliding back |
| `Done` | Lifts with happy arched eyes and a small smile | Four-point sparkles growing with a quarter turn and twinkling |
| `Error` | Wobbles once (`1.2 s` decay), sinks, and droops its eyes | None |
| `Sleeping` | Settles gently with peacefully closed eyes | Slow rising `Z` marks |

<Demo name="All Assistant States" />

### Tones & Custom OKLab Palette

`Tone` selects a calibrated theme treatment (`Accent`, `Sheet` with a `1 px` hairline border, `Ink`, `Neutral`, or `Muted`). Passing a custom `SheetColor` overrides `Tone` and automatically computes high-contrast OKLab eye and clipped shade colors unless `EyeColor`, `ShadeColor`, `MarkColor`, or `GroundColor` are explicitly provided.

<Demo name="Tones & Custom OKLab Palette" />

### Sizes & Compact Mode (< 56 px)

`Size` sets a fixed square canvas (`8..1024 px`, `96 px` default) that never reflows surrounding layout across states. Below `56 px`, compact mode engages automatically: `1.2×` zoom around `FramePivot`, `1.35×` larger eyes, `1.75×` heavier mark strokes, gentler float amplitude, and no ground shadow so `24 px` inline badges stay legible.

<Demo name="Sizes & Compact Mode (< 56 px)" />

### Motion Levels (Full / Reduced / Off)

Under `ArcMotionLevel.Reduced` or `ArcMotionLevel.Off` (or `MotionLevelOverride`), the ghost switches directly to crisp representative still poses (half-drawn swirl, half-written line, full sparkle) without floating, blinking, or wobbling, halting its frame clock completely when settled.

<Demo name="Motion Levels (Full / Reduced / Off)" />

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`OnReady`, `OnStatusChanged`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

`GhostMascot` updates a single retained `DrawingSurface` via `UIClock` and `InvalidatePaint` with zero per-frame DOM rebuilds. Every continuous loop advances a monotonic phase so rate transitions integrate smoothly without jumps, and `IsPaused` freezes the clock cleanly on the exact frame on screen.

| Change | `Full` | `Reduced` | `Off` |
| --- | --- | --- | --- |
| Float & hem waves | Continuous hover float with two trailing hem waves; stretches upward, flares downward | Still | Still |
| `Idle` | Blinks every `2.4–5.2 s` (`160 ms`) and glances with quick saccades | Still, centered eyes | Still |
| `Thinking` / `Writing` | Swirl draws/erases continuously; pen writes word by word and glides back | Half-drawn swirl / half-written line | Half-drawn swirl / half-written line |
| `Done` / `Error` | Sparkles grow in `320 ms` and twinkle; error wobbles once (`1.2 s` decay) | Still sparkle / droop pose | Still sparkle / droop pose |
| `Status` blend | Blends every pose value over `400 ms` on velocity-preserving cubic Hermite; tap triggers `TapBounce` | Switches still poses in place | Switches still poses in place |

## Accessibility and keyboard

- Exposes `SpokenName` built from `AssistantName` and `EffectiveStatus` via `GhostMascotLabels` (e.g. `"Atlas, thinking"`), or overridden via `AccessibleName`.
- Setting `Announce="true"` enables `aria-live="polite"` on the mascot; enable it on only one status-carrying mascot per view to prevent duplicate announcements.
- Every state pairs distinct facial expressions and marks with the updated accessible label, never relying on color or motion alone.
- `GhostMascot` is a status image and takes no keyboard focus; place interactive actions such as Stop beside it as real buttons.

## API reference

Public properties and callbacks on `GhostMascot`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccessibleName` | `string?` | `null` | Full accessible name override; `null` formats `AssistantName` and status. |
| `Announce` | `bool` | `false` | Sets `aria-live="polite"` so status transitions announce to assistive technology. |
| `AssistantName` | `string` | `"Assistant"` | Assistant name interpolated into `SpokenName` and `aria-label`. |
| `EyeColor` | `Color?` | `null` | Custom color for eyes, happy/sleepy arcs, and smile. |
| `FollowPointer` | `bool` | `true` | Subtly steers the critically damped eyes toward the pointer on hover. |
| `GroundColor` | `Color?` | `null` | Custom floating drop shadow color. |
| `IsPaused` | `bool` | `false` | Freezes the animation clock on the exact current frame and resumes cleanly. |
| `Labels` | `GhostMascotLabels` | `Default` | Localizable status words and `LabelFormat` string. |
| `MarkColor` | `Color?` | `null` | Custom color for thinking swirl, writing pen and line, done sparkles, and sleep Z marks. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null (theme)` | Optional per-instance motion level override (`Full`, `Reduced`, `Off`). |
| `ShadeColor` | `Color?` | `null` | Custom clipped form shade color. |
| `SheetColor` | `Color?` | `null` | Custom sheet fill overriding `Tone`; derives dark OKLab eyes unless `EyeColor` is set. |
| `ShowGround` | `bool` | `true` | Draws the height-responsive floating ground shadow at `56 px` and up. |
| `ShowStatusLabel` | `bool` | `true` | Shows the compact status caption pill beneath the mascot without DOM rebuilds. |
| `Size` | `float` | `96f` | Square canvas size in logical px (`8..1024`). Below `56 px` activates compact drawing. |
| `Status` | `GhostMascotStatus?` | `null` | Explicit pose (`Idle`, `Listening`, `Thinking`, `Writing`, `Done`, `Error`, `Sleeping`). `null` runs self-play. |
| `TapBounce` | `bool` | `true` | Triggers a volume-preserving squash-and-stretch hop when tapped (`Bounce()`). |
| `Tone` | `GhostMascotTone` | `Accent` | Theme palette (`Accent`, `Sheet`, `Ink`, `Neutral`, or `Muted`). |
| `OnReady` | `Action<GhostMascot>?` | `null` | Optional callback delivering the mounted component instance for imperative control. |
| `OnStatusChanged` | `Action<GhostMascotStatus>?` | `null` | Callback raised when self-play advances to a new state. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BlinkNow` | `double` | `Read-only` | Read-only normalized blink closure amount (`0..1`). |
| `BodyGeometry` | `VectorPath` | `Read-only` | Read-only current sheet silhouette `VectorPath`. |
| `BounceNow` | `ValueTuple<double, double, double>` | `Read-only` | Read-only current squash-and-stretch tap bounce telemetry. |
| `BuildCount` | `int` | `Read-only` | Read-only build counter (remains constant across animation frames). |
| `Clock` | `double` | `Read-only` | Read-only monotonic animation clock in seconds. |
| `EffectiveStatus` | `GhostMascotStatus` | `Read-only` | Read-only effective status currently displayed. |
| `FloatOffset` | `double` | `Read-only` | Read-only vertical float displacement in pixels. |
| `FloatPhase` | `double` | `Read-only` | Read-only float cycle phase. |
| `FloatVelocity` | `double` | `Read-only` | Read-only instantaneous vertical float velocity. |
| `Gaze` | `ValueTuple<double, double>` | `Read-only` | Read-only normalized `(x, y)` eye gaze offset. |
| `HasHairline` | `bool` | `Read-only` | Read-only flag indicating whether the active tone draws a `1 px` hairline outline. |
| `HemPhase` | `double` | `Read-only` | Read-only hem wave phase. |
| `IsBlending` | `bool` | `Read-only` | Read-only flag indicating whether a `400 ms` pose blend is active. |
| `IsCompact` | `bool` | `Read-only` | Read-only flag indicating whether compact framing (`Size < 56`) is active. |
| `IsLoopActive` | `bool` | `Read-only` | Read-only flag indicating whether the `UIClock` loop is currently running. |
| `IsSelfPlaying` | `bool` | `Read-only` | Read-only flag indicating whether `Status` is `null` and cycling automatically. |
| `IsStill` | `bool` | `Read-only` | Read-only flag indicating whether motion is reduced/off and settled still. |
| `Layout` | `GhostMascotLayout` | `Read-only` | Read-only resolved layout metrics (`Frame`, `EyeScale`, `Stroke`, mark coordinates). |
| `Pose` | `ReadOnlySpan<double>` | `Read-only` | Read-only blended pose parameter vector. |
| `ResolvedBodyColor` | `Color` | `Read-only` | Read-only resolved sheet fill color. |
| `ResolvedEyeColor` | `Color` | `Read-only` | Read-only resolved eye and smile color. |
| `ResolvedGroundColor` | `Color` | `Read-only` | Read-only resolved ground shadow color. |
| `ResolvedMarkColor` | `Color` | `Read-only` | Read-only resolved mark color. |
| `ResolvedShadeColor` | `Color` | `Read-only` | Read-only resolved clipped shade color. |
| `SparkleGrowNow` | `double` | `Read-only` | Read-only `Done` sparkle growth factor. |
| `SpokenName` | `string` | `Read-only` | Resolved accessible label (`AccessibleName` or formatted name and status). |
| `SwirlNow` | `ValueTuple<double, double>` | `Read-only` | Read-only `Thinking` swirl progress parameters. |
| `SwirlPhase` | `double` | `Read-only` | Read-only `Thinking` swirl cycle phase. |
| `WobbleNow` | `double` | `Read-only` | Read-only `Error` wobble angle. |
| `WritePhase` | `double` | `Read-only` | Read-only `Writing` pen cycle phase. |
| `WritingNow` | `ValueTuple<double, double, double>` | `Read-only` | Read-only `Writing` pen and line reveal telemetry. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full float, hem waves, spring eyes, swirl/pen marks, and `400 ms` pose blending. |
| `Reduced` | `1` | Reduced motion: crisp static poses switched in place with zero frame loop. |
| `Off` | `2` | Motion disabled: static poses switched in place with zero frame loop. |

### `GhostMascotLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Idle` | `string` | `—` | Status word announced while `Idle`. |
| `Listening` | `string` | `—` | Status word announced while `Listening`. |
| `Thinking` | `string` | `—` | Status word announced while `Thinking`. |
| `Writing` | `string` | `—` | Status word announced while `Writing`. |
| `Done` | `string` | `—` | Status word announced once `Done`. |
| `Error` | `string` | `—` | Status word announced after an `Error`. |
| `Sleeping` | `string` | `—` | Status word announced while `Sleeping`. |
| `LabelFormat` | `string` | `—` | Accessible label format pattern: `{0}` is `AssistantName`, `{1}` is the status word. |

### `GhostMascotLayout` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Frame` | `double` | `—` | Scale factor within the square frame (compact drawing zooms in around `FramePivot`). |
| `FramePivot` | `Point` | `—` | Pivot point used when zooming in for compact mode (`Size < 56`). |
| `EyeScale` | `double` | `—` | Eye scale multiplier relative to regular framing. |
| `Stroke` | `double` | `—` | Mark stroke multiplier relative to regular framing. |
| `Motion` | `double` | `—` | Amplitude multiplier for float, lift, and lean motion. |
| `SwirlCenter` | `Point` | `—` | Center coordinate of the `Thinking` swirl. |
| `SwirlRadius` | `double` | `—` | Outer radius of the `Thinking` swirl. |
| `SparkleCenter` | `Point` | `—` | Center coordinate of the `Done` sparkle. |
| `SparkleSize` | `double` | `—` | Half-size of the `Done` sparkle. |
| `LineY` | `double` | `—` | Vertical baseline coordinate of the `Writing` line. |
| `LineStart` | `double` | `—` | Starting horizontal coordinate of the `Writing` line. |
| `LineEnd` | `double` | `—` | Ending horizontal coordinate of the `Writing` line. |
| `PenLength` | `double` | `—` | Rendered length of the `Writing` pen. |
| `HasGround` | `bool` | `—` | Whether the canvas size supports drawing the floating ground shadow (`Size >= 56`). |

### `GhostMascotStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Ready: floats gently, blinks periodically, and glances around. |
| `Listening` | `1` | Listening (microphone active): leans forward with wide eyes and a slight head tilt. |
| `Thinking` | `2` | Thinking (awaiting first token): drifts upward, turns translucent, and looks up at a curling swirl. |
| `Writing` | `3` | Writing (streaming): leans toward a line written word by word with a tiny pen. |
| `Done` | `4` | Done: lifts with happy eyes, a small smile, and twinkling sparkles. |
| `Error` | `5` | Failed: wobbles once, sinks, and droops its eyes. |
| `Sleeping` | `6` | Standby: settles peacefully with closed eyes and slow floating `Z` marks. |

### `GhostMascotTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Neutral` | `0` | Foreground ink sheet with background-colored eyes (compatibility alias of `Ink`). |
| `Accent` | `1` | Accent fill with `AccentForeground` eyes (default). |
| `Muted` | `2` | Soft muted surface sheet with a hairline edge and foreground eyes (marks keep Accent). |
| `Sheet` | `3` | Classic pale ghost: raised surface with a `1 px` hairline edge and foreground eyes (marks keep Accent). |
| `Ink` | `4` | Foreground ink sheet with background-colored eyes. |

## Related

- [Cube mascot](/arc/cube-mascot): Isometric 3D-projected cube character for geometric brands.
- [Pixel mascot](/arc/pixel-mascot): Retro pixel-grid assistant character.
- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.

## Source

- `src/AwA.Arc.Special.Ai.Mascots/Ai/GhostMascot.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
