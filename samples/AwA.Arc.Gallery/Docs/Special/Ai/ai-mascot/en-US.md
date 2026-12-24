---
title: "AI mascot"
summary: "An expressive animated AI assistant character that breathes when idle, leans in to listen, watches its companion dot orbit while thinking, reads along while writing, squints happily when done, and shakes once on error."
---

<Demo name="Overview" />

## When to use

`AiMascot` gives an AI assistant an approachable, readable presence across every assistant phase. Drawn on a retained `DrawingSurface` as a soft pebble with two pill eyes, a subtle form shade, and a companion dot, each of its six states runs as a continuous, seam-free kinematic loop while altering the silhouette and expression so status stays unmistakable even at 24 px.

- **Reply headers and composers**: Place a 24–32 px mascot next to the assistant name—thinking while awaiting the first token and reading along as the reply streams.
- **Assistant side panels**: Anchor the top header of a copilot drawer with a 40–64 px mascot.
- **Empty states and onboarding**: Use a 96–160 px mascot with `FollowPointer="AiMascotPointerFollow.Page"` that breathes, blinks, and tracks the user's pointer across the window.
- **Long-running canvas or media generation**: Provide a calm, expressive working presence instead of a generic spinner.

## When not to use

- **Detailed step progress, tools, and elapsed timers**: Use [Agent status](/arc/agent-status) or [Agent plan](/arc/agent-plan) when users need concrete tool labels and elapsed times rather than assistant mood.
- **High-density inline chrome**: Use [AiSpark](/arc/ai-spark) (`Inline` or `Mark`) or [Text shimmer](/arc/text-shimmer) when a character silhouette would feel too heavy.
- **Known percentage progress**: Use [Progress](/arc/progress) or [Progress ring](/arc/progress-ring) when exact completion percentage matters.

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

In `.awaui` markup, mount `<AiMascot>` with an explicit `Status`, size, and pointer-following mode:

```xml
@using AwA.Arc.Special.Ai

<AiMascot
    Status="AiMascotStatus.Thinking"
    Size="32"
    AssistantName="Atlas"
    Tone="AiMascotTone.Accent"
    FollowPointer="AiMascotPointerFollow.Never"
    Announce="true" />
```

In C#, map your assistant lifecycle directly to `Status` (`Listening` → `Thinking` → `Writing` → `Done` / `Error` → `Idle`). Leave `Status` unset (`null`) only for showcases where the built-in self-playing tour cycles through every state and raises `OnStatusChanged`:

```csharp
var mascot = new AiMascot
{
    AssistantName = "Atlas",
    Size = 48,
    Tone = AiMascotTone.Accent,
    Announce = true,
    Status = AiMascotStatus.Thinking,
    OnStatusChanged = next => LogState(next),
};

// Transition smoothly on first token, completion, or error:
mascot.Status = AiMascotStatus.Writing;
```

### Anatomy

1. **Pebble body**: Anchored at its bottom center to breathe, float, lean, and tilt smoothly with a lower-right form shade crescent.
2. **Pill eyes & error brows**: Blink, glance, widen while listening, track upward during `Thinking`, scan downward during `Writing`, curve into a happy squint on `Done`, and pair with worried brows on `Error`.
3. **Companion dot & sparkle**: Floats beside the head, pulses as a voice level, orbits behind and in front of the crown, writes a line beneath the body, droops on error, and morphs into a sparkle when done (`ShowCompanion`).
4. **Ground shadow & writing line**: Soft contact shadow and animated writing line rendered at `56 px` and above (`ShowGround`).

### All states

<Demo name="All states" />

Each state combines distinct body kinematics, eye expression, and companion dot motion with zero loop seams:

| `Status` | Eyes & brows | Body | Companion dot |
| --- | --- | --- | --- |
| `Idle` | Blinks every 2.4–5.2 s and glances around | Breathes and floats gently | Drifts calmly beside the head |
| `Listening` | Wider alert eyes | Leans forward attentively | Pulses like a live voice-level meter |
| `Thinking` | Looks upward tracking the dot | Tilts thoughtfully | Dual-layer orbit passing behind and in front |
| `Writing` | Scans downward along the line | Leans toward the pen | Writes a continuous line, lifts, and returns |
| `Done` | Happy curved squint | Lifts lightly | Shrinks while a sparkle blooms in its place |
| `Error` | Worried brows, smaller eyes | Single decaying shake | Droops and dims |

### Sizes & compact framing

<Demo name="Sizes & compact framing" />

`Size` sets a fixed square footprint in logical pixels (`>= 8`, default `96`) that never reflows its parent container. Below `56 px` (`IsCompact == true`), compact framing automatically takes over: tighter crop around the body, enlarged eyes, dot, and sparkle so expressions remain legible at `24 px`, and no ground shadow.

### Tones & custom colors

<Demo name="Tones & custom colors" />

Choose `Tone` (`Accent`, `Ink`, or `Soft`—muted surface with a 1 px hairline border), or pass `BodyColor` to automatically derive high-contrast OKLab dark-mixed eyes unless `EyeColor` is explicitly set. `DotColor` customizes the companion dot and done sparkle independently.

### Pointer gaze & reduced motion

<Demo name="Pointer gaze & reduced motion" />

`FollowPointer` controls eye tracking on a critically damped spring: `Hover` (default, follows while pointer is over the mascot), `Page` (tracks across the window for empty states), or `Never` (ignores pointer). Touch input is ignored, and `Thinking` and `Writing` keep their own focused gaze.

Under `ArcMotionLevel.Reduced` or `Off` (or `MotionLevelOverride`), each status settles onto its crisp, still representative pose without loops, blinks, or pointer gaze; calling `IsPaused = true` freezes any animation on the exact current frame and resumes cleanly without jumping. Imperative helpers `RestartTour()`, `AdvanceTour(seconds)`, `TriggerTap()`, `SetPointer(point)`, and `TrackClientPointer(point)` are also available.

### Composition and shell properties

`AiMascot` supports standard AwAUI composition hooks: `Class` merges utility classes onto the root container, `Rest` forwards unmatched attributes, and `Ref` exposes the mounted `Element`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Critically damped pose blending**: Status transitions blend smoothly over `BlendDuration` (default `420 ms`) on a critically damped spring—mid-blend changes preserve velocity from the current frame with zero snap.
- **Dual-layer dot orbit**: During `Thinking`, the companion dot passes behind and in front of the head and transitions toward the eye color while crossing the crown for contrast.
- **Zero-allocation render loop**: Driven by a single `UIClock` loop on a retained `DrawingSurface` with zero per-frame DOM rebuilds or heap allocations, pausing automatically off-screen.
- **Theme compliance**: Honors `ArcThemeManager.MotionLevel` (`Full`, `Reduced`, `Off`) and `MotionLevelOverride`.

## Accessibility and keyboard

- **Descriptive accessible label**: Exposes `AccessibleLabel` formatted from `AssistantName` and the active state (e.g., `"Atlas, thinking"`), or overridden directly via `Label`.
- **Polite live announcements**: Setting `Announce="true"` announces status changes through an `aria-live="polite"` (`aria-atomic="true"`) region. Enable `Announce` on at most one primary mascot per view to prevent duplicate announcements.
- **Non-interactive status visual**: `AiMascot` takes no keyboard focus; pair it with real interactive controls (such as Stop or Retry) when user action is required.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `None` | `AiMascot` is a status image (`img`) and does not enter the keyboard tab order. |

## API reference

Public properties and callbacks on `AiMascot`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Announce` | `bool` | `false` | Announces status transitions in a polite live region (`aria-live="polite"`). |
| `AssistantName` | `string?` | `null` | Assistant name included in `AccessibleLabel` (defaults to `Labels.DefaultName`). |
| `BlendDuration` | `TimeSpan?` | `420 ms` | Duration of the critically damped spring blend between statuses. |
| `BodyColor` | `Color?` | `null` | Custom body fill color; automatically derives dark OKLab-mixed eyes unless `EyeColor` is set. |
| `DotColor` | `Color?` | `null` | Custom color for the companion dot and done sparkle. |
| `EyeColor` | `Color?` | `null` | Custom color for pill eyes, happy squint arcs, and worried brows. |
| `FollowPointer` | `AiMascotPointerFollow` | `Hover` | Pointer eye-tracking scope (`Hover`, `Page`, or `Never`; ignored on touch and during `Thinking`/`Writing`). |
| `IsPaused` | `bool` | `false` | Freezes the mascot on the exact current frame and resumes without jumping. |
| `Label` | `string?` | `null` | Explicit override for the entire accessible label. |
| `Labels` | `AiMascotLabels` | `Default` | Localizable status words and accessible label formatter. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion override (`Full`, `Reduced`, or `Off`). |
| `ShowCompanion` | `bool` | `true` | Shows the companion dot and done sparkle. |
| `ShowGround` | `bool` | `true` | Shows the soft contact shadow and writing line at `56 px` and above. |
| `Size` | `float` | `96` | Fixed square width and height in logical pixels (`>= 8`; `< 56` uses compact framing). |
| `Status` | `AiMascotStatus?` | `null` | Current assistant state (`Idle`, `Listening`, `Thinking`, `Writing`, `Done`, `Error`); `null` runs the self-playing tour. |
| `Tone` | `AiMascotTone` | `Accent` | Body palette source (`Accent`, `Ink`, or `Soft`). |
| `OnReady` | `Action<AiMascot>?` | `null` | Invoked once on mount with the mounted `AiMascot` instance. |
| `OnStatusChanged` | `Action<AiMascotStatus>?` | `null` | Invoked when `DisplayedStatus` changes during the self-playing tour or explicit updates. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `AccessibleLabel` | `string` | `computed` | Read-only resolved accessible label (`Label` or formatted `AssistantName` + status). |
| `AnnouncementHistory` | `IReadOnlyList<string>` | `[]` | Read-only history of polite announcements emitted by this instance. |
| `DisplayedStatus` | `AiMascotStatus` | `Idle` | Read-only status currently rendered on screen. |
| `IsCompact` | `bool` | `false` | Read-only flag (`true` when `Size < 56 px`). |

## Supporting types

### `AiMascotLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultName` | `string` | `"Assistant"` | Fallback assistant name used when `AssistantName` is `null`. |
| `Idle` | `string` | `"idle"` | Status word for `AiMascotStatus.Idle`. |
| `Listening` | `string` | `"listening"` | Status word for `AiMascotStatus.Listening`. |
| `Thinking` | `string` | `"thinking"` | Status word for `AiMascotStatus.Thinking`. |
| `Writing` | `string` | `"writing"` | Status word for `AiMascotStatus.Writing`. |
| `Done` | `string` | `"done"` | Status word for `AiMascotStatus.Done`. |
| `Error` | `string` | `"error"` | Status word for `AiMascotStatus.Error`. |
| `Label` | `Func<string, string, string>` | `—` | Accessible label and announcement formatter combining name and status (`"Assistant, thinking"`). |

### `AiMascotPointerFollow` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Hover` | `0` | Eyes follow the pointer only while hovering over the mascot. |
| `Page` | `1` | Eyes follow the pointer anywhere inside the window (ideal for empty states). |
| `Never` | `2` | Disables pointer eye-tracking completely. |

### `AiMascotStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Breathes, floats, blinks, and glances around while the companion dot drifts nearby. |
| `Listening` | `1` | Leans in with wider eyes while the companion dot pulses like a voice level. |
| `Thinking` | `2` | Tilts head and looks upward while the companion dot orbits around the crown. |
| `Writing` | `3` | Looks down and reads along the line written by the companion dot. |
| `Done` | `4` | Smiles with a happy squint while the companion dot blooms into a sparkle. |
| `Error` | `5` | Performs a single decaying shake with worried brows and a drooping dot. |

### `AiMascotTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Accent` | `0` | Theme accent body fill with `AccentForeground` eyes. |
| `Ink` | `1` | High-contrast foreground body fill with background-colored eyes. |
| `Soft` | `2` | Muted surface fill with a 1 px hairline border and foreground eyes. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full continuous state loops, spring blends, blinks, and pointer tracking. |
| `Reduced` | `1` | Reduced motion: static representative pose per status with quick fades and no gaze loops. |
| `Off` | `2` | Instant state switches onto static poses with no animations or active timers. |

## Related

- [AiSpark](/arc/ai-spark): Animated AI sparkle mark, pill, avatar, button, and inline indicator.
- [Agent status](/arc/agent-status): Compact live status pill with steps, tools, and elapsed duration.
- [Cube mascot](/arc/cube-mascot): Geometric 3D-inspired animated assistant mascot.
- [Ghost mascot](/arc/ghost-mascot): Floating expressive assistant character variant.
- [Pixel mascot](/arc/pixel-mascot): Retro pixel-theme AI assistant mascot.

## Source

- `src/AwA.Arc.Special.Ai.Mascots/Ai/AiMascot.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
