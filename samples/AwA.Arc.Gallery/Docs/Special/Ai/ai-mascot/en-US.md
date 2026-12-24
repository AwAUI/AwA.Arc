---
title: "AI mascot"
summary: "Expressive animated Arc AI assistant character."
---

<Demo name="Overview" />

## When to use

`AiMascot` — Expressive animated Arc AI assistant character.

- Use when you need expressive animated Arc AI assistant character.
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

## Examples

### All states

Each assistant phase has its own continuous kinematics: Idle breathing & glances, Listening voice-level pulse, Thinking dual-layer orbit, seamless Writing pen cycle, Done happy squint & sparkle, and Error decaying shake with worried brows.

<Demo name="All states" />

### Sizes & compact framing

The mascot is a fixed square of Size px that never reflows its parent. Below 56 px the compact framing takes over: tighter crop around the body, enlarged eyes/dot/sparkle, and no ground shadow.

<Demo name="Sizes & compact framing" />

### Tones & custom colors

Choose Accent, Ink, or Soft (muted surface with a 1 px hairline border), or pass BodyColor to automatically derive high-contrast OKLab dark-mixed eyes.

<Demo name="Tones & custom colors" />

### Pointer gaze & reduced motion

Eyes follow the pointer on a critically damped spring (except during Thinking and Writing, which keep their own focus). Under Reduced motion, each state snaps in place to its crisp still representative pose.

<Demo name="Pointer gaze & reduced motion" />

## Anatomy and states

Use AiMascot to communicate live AI assistant phases without cluttering the layout. Keep Announce enabled only on the primary status-bearing mascot, and prefer compact sizes (< 56 px) inline next to chat messages.

`AiMascot` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Expressive animated Arc AI assistant character.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-atomic`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Use AiMascot to communicate live AI assistant phases without cluttering the layout.
- **Performance**: Powered by a retained DrawingSurface and a single UIClock loop with zero per-frame DOM rebuilds and zero per-frame heap allocations.

## API reference

Public properties and callbacks on `AiMascot`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Announce` | `bool` | `false` | Announces status transitions in a polite live region. |
| `AssistantName` | `string?` | `null` | Assistant name used in AccessibleLabel (defaults to Labels.DefaultName = "Assistant"). |
| `BlendDuration` | `TimeSpan?` | `420 ms` | Duration of the critically damped spring blend between statuses. |
| `BodyColor` | `Color?` | `null` | Custom body color; automatically derives dark OKLab-mixed eyes unless EyeColor is set. |
| `DotColor` | `Color?` | `null` | Custom color for the companion dot and done sparkle. |
| `EyeColor` | `Color?` | `null` | Custom color for pill eyes, happy squint arcs, and worried brows. |
| `FollowPointer` | `AiMascotPointerFollow` | `Hover` | When eyes follow the pointer: Hover, Page, or Never (touch ignored; Thinking/Writing keep their own gaze). |
| `IsPaused` | `bool` | `false` | Freezes the mascot on the current frame and resumes without a jump. |
| `Label` | `string?` | `null` | Overrides the entire accessible label. |
| `Labels` | `AiMascotLabels` | `Default` | Localizable status words and accessible label formatter. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (Full, Reduced, Off). |
| `ShowCompanion` | `bool` | `true` | Shows the companion dot / done sparkle. |
| `ShowGround` | `bool` | `true` | Shows the soft contact shadow and writing line at 56 px and up. |
| `Size` | `float` | `96` | Fixed square width & height in logical px (>= 8). Below 56 px compact framing takes over. |
| `Status` | `AiMascotStatus?` | `null` | Current assistant state (Idle, Listening, Thinking, Writing, Done, Error); null plays the self-playing tour. |
| `Tone` | `AiMascotTone` | `Accent` | Body palette source: Accent, Ink, or Soft (muted fill with 1 px border). |
| `OnReady` | `Action<AiMascot>?` | `null` | Invoked when the component mounts so callers can inspect or drive it programmatically. |
| `OnStatusChanged` | `Action<AiMascotStatus>?` | `null` | Callback invoked when the self-playing tour moves to the next state. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `AccessibleLabel` | `string` | `not extracted` | Read-only accessible label state exposed by the component. |
| `AnnouncementHistory` | `IReadOnlyList<string>` | `not extracted` | Read-only announcement history state exposed by the component. |
| `DisplayedStatus` | `AiMascotStatus` | `not extracted` | Read-only displayed status state exposed by the component. |
| `IsCompact` | `bool` | `not extracted` | Read-only is compact state exposed by the component. |

## Supporting types

### `AiMascotLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultName` | `string` | `—` | The assistant's name when AssistantName is not set. |
| `Idle` | `string` | `—` | The idle state's word. |
| `Listening` | `string` | `—` | The listening state's word. |
| `Thinking` | `string` | `—` | The thinking state's word. |
| `Writing` | `string` | `—` | The writing state's word. |
| `Done` | `string` | `—` | The done state's word. |
| `Error` | `string` | `—` | The error state's word. |
| `Label` | `Func<string, string, string>` | `—` | The accessible label and the announcement: the name and the state's word, "Assistant, thinking". |

### `AiMascotPointerFollow` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Hover` | `0` | While the pointer is over the mascot. |
| `Page` | `1` | Anywhere in the window (good for an empty state). |
| `Never` | `2` | Never. |

### `AiMascotStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Waiting: it breathes, floats, blinks and glances around while the dot drifts beside it. |
| `Listening` | `1` | The microphone is open: it leans in with wider eyes while the dot pulses like a voice level. |
| `Thinking` | `2` | Waiting for the first token: the head tilts, the eyes look up and the dot orbits the head. |
| `Writing` | `3` | Streaming: it looks down and reads along the line the dot writes under it. |
| `Done` | `4` | Finished: a happy squint while the dot turns into a sparkle. |
| `Error` | `5` | Failed: one shake that dies down, worried brows and a drooping dot. |

### `AiMascotTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Accent` | `0` | The accent with accent-foreground eyes. |
| `Ink` | `1` | The foreground ink with background eyes. |
| `Soft` | `2` | A muted surface with a hairline border and foreground eyes. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Mascots/Ai/AiMascot.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
