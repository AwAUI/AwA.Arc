---
title: "Ghost mascot"
summary: "Playful floating ghost assistant with reactive eyes."
---

<Demo name="Interactive Ghost Mascot" />

## When to use

`GhostMascot` — Playful floating ghost assistant with reactive eyes.

- Use when you need playful floating ghost assistant with reactive eyes.
- **Agent observability and control**: visualize live reasoning traces, tool invocations, token budgets, handoffs, and execution plans.
- **AI-assisted authoring**: pair ghost text, code diffs, tone tuning, translation, and dictation seamlessly inside user workflows.
- **AI platform operations**: manage model comparisons, provider API keys, usage costs, latency health, and upgrade prompts.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special.Ai` and make sure Arc theme tokens and controls are registered once during application startup:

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

<GhostMascot Size="120" Tone="GhostMascotTone.Accent" AssistantName="Atlas" />
```

## Examples

### All Assistant States

Idle floats and glances, Listening leans forward with wide eyes, Thinking drifts translucent toward an inward spiral swirl, Writing tracks a tiny pen word by word, Done smiles with twin four-point sparkles, Error wobbles once and droops, and Sleeping rests with rising Z marks.

<Demo name="All Assistant States" />

### Tones & Custom OKLab Palette

Choose Accent, classic pale Sheet (with 1px hairline border), Ink, or Muted — or pass any custom SheetColor and let OKLab automatically derive high-contrast eyes and clipped form shade.

<Demo name="Tones & Custom OKLab Palette" />

### Sizes & Compact Mode (< 56 px)

Below 56 px, GhostMascot switches to its compact framing: 1.2x zoom around the head, 1.35x eye scale, 1.75x mark strokes, gentler motion, and no ground shadow so 24 px inline badges stay crisp.

<Demo name="Sizes & Compact Mode (< 56 px)" />

### Motion Levels (Full / Reduced / Off)

Under Reduced or Off motion, the mascot switches directly to crisp representative poses (half-drawn swirl, half-written line, full sparkle) without floating, blinking, or wobbling, stopping its clock when idle.

<Demo name="Motion Levels (Full / Reduced / Off)" />

## Anatomy and states

`GhostMascot` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- A floating ghost mascot that shows what an assistant is doing: a soft sheet whose two-wave hem ripples while it hovers, a quiet form shade clipped to the sheet, two expressive eyes on a critically damped spring, pointer follow, playful tap bounce, and per-status poses (Idle, Listening, Thinking, Writing, Done, Error, Sleeping).
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: A floating ghost mascot that shows what an assistant is doing: a soft sheet whose two-wave hem ripples while it hovers, a quiet form shade clipped to the sheet, two expressive eyes on a critically damped spring, pointer follow, playful tap bounce, and per-status poses (Idle, Listening, Thinking, Writing, Done, Error, Sleeping).
- **Performance**: Rendered on a retained DrawingSurface driven by UIClock -> InvalidatePaint with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `GhostMascot`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccessibleName` | `string?` | `null` | Full accessible name override. |
| `Announce` | `bool` | `false` | Sets aria-live="polite" when true. |
| `AssistantName` | `string` | `"Assistant"` | Name interpolated into SpokenName / aria-label. |
| `EyeColor` | `Color?` | `null` | Custom color for eyes, happy/sleepy arcs, and smile. |
| `FollowPointer` | `bool` | `true` | Subtly steers the critically damped eyes toward the cursor on hover. |
| `GroundColor` | `Color?` | `null` | Custom floating drop shadow color. |
| `IsPaused` | `bool` | `false` | Freezes the animation clock on the exact current frame and resumes cleanly. |
| `Labels` | `GhostMascotLabels` | `new()` | Localizable status words and LabelFormat string. |
| `MarkColor` | `Color?` | `null` | Custom color for thinking swirl, writing pen & line, done sparkle, and sleep Z marks. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to MotionLevel). |
| `ShadeColor` | `Color?` | `null` | Custom clipped form shade color. |
| `SheetColor` | `Color?` | `null` | Custom sheet fill overriding Tone; automatically derives dark OKLab eyes unless EyeColor is set. |
| `ShowGround` | `bool` | `true` | Draws the height-responsive floating ground shadow at 56 px and up. |
| `ShowStatusLabel` | `bool` | `true` | Shows the compact status pill beneath the mascot (updated via fine-grained text binding with 0 DOM rebuilds). |
| `Size` | `float` | `96f` | Square canvas size in logical px (8..1024). Below 56 px activates the compact drawing. |
| `Status` | `GhostMascotStatus?` | `null` | Explicit pose (Idle, Listening, Thinking, Writing, Done, Error, Sleeping). Null runs the 6-state self-play showcase. |
| `TapBounce` | `bool` | `true` | Triggers a volume-preserving squash-and-stretch hop when tapped. |
| `Tone` | `GhostMascotTone` | `Accent` | Theme palette: Accent, Sheet (raised + hairline), Ink, Neutral, or Muted. |
| `OnReady` | `Action<GhostMascot>?` | `null` | Optional callback delivering the mounted component instance for imperative control or testing. |
| `OnStatusChanged` | `Action<GhostMascotStatus>?` | `null` | Callback raised when self-play advances to a new state. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BlinkNow` | `double` | `not extracted` | Read-only blink now state exposed by the component. |
| `BodyGeometry` | `VectorPath` | `not extracted` | Read-only body geometry state exposed by the component. |
| `BounceNow` | `ValueTuple<double, double, double>` | `not extracted` | Read-only bounce now state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `Clock` | `double` | `not extracted` | Read-only clock state exposed by the component. |
| `EffectiveStatus` | `GhostMascotStatus` | `not extracted` | Read-only effective status state exposed by the component. |
| `FloatOffset` | `double` | `not extracted` | Read-only float offset state exposed by the component. |
| `FloatPhase` | `double` | `not extracted` | Read-only float phase state exposed by the component. |
| `FloatVelocity` | `double` | `not extracted` | Read-only float velocity state exposed by the component. |
| `Gaze` | `ValueTuple<double, double>` | `not extracted` | Read-only gaze state exposed by the component. |
| `HasHairline` | `bool` | `not extracted` | Read-only has hairline state exposed by the component. |
| `HemPhase` | `double` | `not extracted` | Read-only hem phase state exposed by the component. |
| `IsBlending` | `bool` | `not extracted` | Read-only is blending state exposed by the component. |
| `IsCompact` | `bool` | `not extracted` | Read-only is compact state exposed by the component. |
| `IsLoopActive` | `bool` | `not extracted` | Read-only is loop active state exposed by the component. |
| `IsSelfPlaying` | `bool` | `not extracted` | Read-only is self playing state exposed by the component. |
| `IsStill` | `bool` | `not extracted` | Read-only is still state exposed by the component. |
| `Layout` | `GhostMascotLayout` | `not extracted` | Read-only layout state exposed by the component. |
| `Pose` | `ReadOnlySpan<double>` | `not extracted` | Read-only pose state exposed by the component. |
| `ResolvedBodyColor` | `Color` | `not extracted` | Read-only resolved body color state exposed by the component. |
| `ResolvedEyeColor` | `Color` | `not extracted` | Read-only resolved eye color state exposed by the component. |
| `ResolvedGroundColor` | `Color` | `not extracted` | Read-only resolved ground color state exposed by the component. |
| `ResolvedMarkColor` | `Color` | `not extracted` | Read-only resolved mark color state exposed by the component. |
| `ResolvedShadeColor` | `Color` | `not extracted` | Read-only resolved shade color state exposed by the component. |
| `SparkleGrowNow` | `double` | `not extracted` | Read-only sparkle grow now state exposed by the component. |
| `SpokenName` | `string` | `not extracted` | The accessible label now: AccessibleName, or the formatted assistant name and status word. |
| `SwirlNow` | `ValueTuple<double, double>` | `not extracted` | Read-only swirl now state exposed by the component. |
| `SwirlPhase` | `double` | `not extracted` | Read-only swirl phase state exposed by the component. |
| `WobbleNow` | `double` | `not extracted` | Read-only wobble now state exposed by the component. |
| `WritePhase` | `double` | `not extracted` | Read-only write phase state exposed by the component. |
| `WritingNow` | `ValueTuple<double, double, double>` | `not extracted` | Read-only writing now state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `GhostMascotLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Idle` | `string` | `—` | The status word while idle. |
| `Listening` | `string` | `—` | The status word while listening. |
| `Thinking` | `string` | `—` | The status word while thinking. |
| `Writing` | `string` | `—` | The status word while writing. |
| `Done` | `string` | `—` | The status word once done. |
| `Error` | `string` | `—` | The status word after an error. |
| `Sleeping` | `string` | `—` | The status word while sleeping. |
| `LabelFormat` | `string` | `—` | The accessible label pattern: `{0}` is the assistant's name, `{1}` the status word. |

### `GhostMascotLayout` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Frame` | `double` | `—` | The ghost's scale within the square (the compact drawing zooms in around FramePivot). |
| `FramePivot` | `Point` | `—` | The point the compact framing zooms around. |
| `EyeScale` | `double` | `—` | The eyes' size relative to the regular drawing. |
| `Stroke` | `double` | `—` | The marks' stroke weight relative to the regular drawing. |
| `Motion` | `double` | `—` | How far the ghost moves (float, lift, lean) relative to the regular drawing. |
| `SwirlCenter` | `Point` | `—` | The center of the thinking swirl. |
| `SwirlRadius` | `double` | `—` | The outer radius of the swirl. |
| `SparkleCenter` | `Point` | `—` | The center of the done sparkle. |
| `SparkleSize` | `double` | `—` | The sparkle's half size. |
| `LineY` | `double` | `—` | The writing line's height. |
| `LineStart` | `double` | `—` | Where the writing line starts. |
| `LineEnd` | `double` | `—` | Where the writing line ends. |
| `PenLength` | `double` | `—` | The pen's length. |
| `HasGround` | `bool` | `—` | Whether the floating ground shadow can be drawn. |

### `GhostMascotStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Ready: the ghost floats, blinks now and then and glances around. |
| `Listening` | `1` | Listening (a microphone is open): it comes forward with wide eyes and a small head tilt. |
| `Thinking` | `2` | Thinking (waiting for the first token): it drifts up, turns translucent and looks up at a swirl that curls in and out. |
| `Writing` | `3` | Writing (streaming): it leans toward a line it writes with a tiny pen, eyes on the tip. |
| `Done` | `4` | Done: it lifts with happy eyes, a small smile and a sparkle. |
| `Error` | `5` | Failed: it wobbles once, sinks and droops its eyes. |
| `Sleeping` | `6` | Sleeping (standby): settles gently with peacefully closed eyes and slow floating Z marks. |

### `GhostMascotTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Neutral` | `0` | Foreground ink sheet with background-colored eyes (legacy alias of Ink). |
| `Accent` | `1` | The accent color with accent-foreground eyes (default). |
| `Muted` | `2` | Soft muted surface sheet with a hairline edge and foreground eyes (marks keep the accent). |
| `Sheet` | `3` | The classic pale ghost: a raised surface with a hairline edge and foreground eyes; the marks keep the accent. |
| `Ink` | `4` | The foreground ink with background-colored eyes. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Mascots/Ai/GhostMascot.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
