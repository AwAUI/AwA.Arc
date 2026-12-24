---
title: "Pixel mascot"
summary: "Retro pixel-art AI sprite mascot with idle animation."
---

<Demo name="Interactive Pixel Mascot" />

## When to use

`PixelMascot` — Retro pixel-art AI sprite mascot with idle animation.

- Use when you need retro pixel-art AI sprite mascot with idle animation.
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

### All Five States & Accent Palettes

Every status has a distinct resting silhouette and frame-stepped animation: Idle (2s bob, 8s blink & glance), Thinking (1.12s thought-bubble dots), Writing (1.6s 8-stroke chest bar + alternating hands), Done (jump curve + corner sparkles), and Error (crossed danger eyes + screen tint + shake).

<Demo name="All Five States & Accent Palettes" />

### Crisp Integer Scales & Shared Loop

Each sprite pixel snaps to whole device pixels from Scale 1 (24px) to Scale 8 (192px). Pass a single PixelMascotLoop to keep multiple mascots synchronized on one boundary timer with zero per-frame loop overhead.

<Demo name="Crisp Integer Scales & Shared Loop" />

### Motion Compliance & Localization

Full motion plays the 40ms step machine; Reduced motion holds clear resting poses while uncontrolled loops still step at state boundaries; Off motion stops all timers completely. Replace PixelMascotLabels for localized accessible names.

<Demo name="Motion Compliance & Localization" />

## Anatomy and states

Use PixelMascot as an expressive, ultra-lightweight AI presence indicator beside chat headers, agent status cards, or empty states. Because it renders a single 24×24 nearest-neighbor bitmap on a retained DrawingSurface with zero per-frame DOM rebuilds, dozens of mascots can animate smoothly side by side.

`PixelMascot` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Retro pixel-art AI sprite mascot with idle animation.
- It idles, thinks, writes, celebrates and errors in frame-stepped sprite animations on a fixed 40ms clock, and status changes morph from the current pose one pixel at a time.
- Because it renders a single 24×24 nearest-neighbor bitmap on a retained DrawingSurface with zero per-frame DOM rebuilds, dozens of mascots can animate smoothly side by side.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `img`.
- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: Every sprite pixel is Scale device-independent pixels, snapped to whole device pixels, rendered via a reusable 24 × 24 Bitmap with nearest-neighbor sampling on a retained DrawingSurface for zero per-frame DOM rebuilds and zero per-frame paint allocations.
- **Performance**: Because it renders a single 24×24 nearest-neighbor bitmap on a retained DrawingSurface with zero per-frame DOM rebuilds, dozens of mascots can animate smoothly side by side.

## API reference

Public properties and callbacks on `PixelMascot`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | Optional accent override for the antenna light, chest light/bar, sparkles, and OKLCH-lifted eye glow (defaults to theme Accent). |
| `Announce` | `bool?` | `null` | Controls aria-live polite announcements (null = polite when Status is set, off for built-in loop). |
| `AssistantName` | `string` | `"Assistant"` | Assistant name interpolated into PixelMascotLabels for aria-label announcements. |
| `DangerColor` | `Color?` | `null` | Optional danger ink override for crossed error eyes, screen tint, and error antenna (defaults to theme danger). |
| `IsPaused` | `bool` | `false` | Freezes animation on the exact current frame without resetting pose or tick count. |
| `Label` | `string?` | `null` | Overrides the generated accessible label when non-null. |
| `Labels` | `PixelMascotLabels` | `Default` | Templates for each status's accessible description ({0} = AssistantName). |
| `Loop` | `PixelMascotLoop?` | `null` | Optional shared boundary-clock loop to keep multiple uncontrolled mascots strictly synchronized. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional Full / Reduced / Off motion override. |
| `OutlineColor` | `Color?` | `null` | Optional outline ink override (defaults to theme-derived neutral). |
| `Scale` | `int` | `4` | Logical pixel size of each sprite pixel, clamped to 1..8 (24px to 192px) and snapped to whole device pixels. |
| `ScreenColor` | `Color?` | `null` | Optional face screen ink override (defaults to dark theme-derived screen color). |
| `ShadeColor` | `Color?` | `null` | Optional shaded underside ink override (defaults to theme-derived neutral). |
| `ShadowColor` | `Color?` | `null` | Optional floor shadow ink override (defaults to theme border color). |
| `ShellColor` | `Color?` | `null` | Optional shell ink override (defaults to theme-derived neutral). |
| `ShowStatusLabel` | `bool` | `true` | Displays a zero-allocation retained status pill beneath the sprite. |
| `Status` | `PixelMascotStatus?` | `null` | Explicit assistant status (Idle, Thinking, Writing/Typing, Done, Error). Leave null to play the built-in 7-step loop or follow Loop. |
| `OnReady` | `Action<PixelMascot>?` | `null` | Callback raised once mounted so demos and tests can inspect or drive the mascot imperatively. |
| `OnShownStatusChanged` | `Action<PixelMascotStatusChangedEventArgs>?` | `null` | Invoked when ShownStatus changes with both old and new status. |
| `OnStatusChanged` | `Action<PixelMascotStatus>?` | `null` | Invoked when the displayed status changes (backward-compatible callback). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Additional inline CSS style declarations merged onto the root container. |
| `AccessibleLabel` | `string` | `not extracted` | Read-only accessible label state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Number of times Build has executed (verifies 0 per-frame DOM rebuilds). |
| `CurrentPose` | `PixelMascotPose` | `not extracted` | Read-only current pose state exposed by the component. |
| `EdgesX` | `ReadOnlySpan<double>` | `not extracted` | Read-only edges x state exposed by the component. |
| `EdgesY` | `ReadOnlySpan<double>` | `not extracted` | Read-only edges y state exposed by the component. |
| `EffectiveMotionLevel` | `ArcMotionLevel` | `not extracted` | Read-only effective motion level state exposed by the component. |
| `IsHovered` | `bool` | `not extracted` | Read-only is hovered state exposed by the component. |
| `IsLivePolite` | `bool` | `not extracted` | Read-only is live polite state exposed by the component. |
| `IsTimerActive` | `bool` | `not extracted` | Read-only is timer active state exposed by the component. |
| `ShownStatus` | `PixelMascotStatus` | `Idle` | Read-only currently displayed status (explicit Status, shared Loop, or built-in loop step). |
| `TickCount` | `int` | `not extracted` | Read-only tick count state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `PixelMascotLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Idle` | `string` | `—` | The label while idle ("Assistant is idle"). |
| `Thinking` | `string` | `—` | The label while thinking ("Assistant is thinking"). |
| `Writing` | `string` | `—` | The label while writing ("Assistant is writing"). |
| `Done` | `string` | `—` | The label once done ("Assistant is done"). |
| `Error` | `string` | `—` | The label after a failure ("Assistant ran into an error"). |

### `PixelMascotLoop` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Status` | `PixelMascotStatus` | `—` | The status the loop is on. Reading starts the timer when a clock is attached and IsEnabled is true. |
| `IsEnabled` | `bool` | `—` | Whether the loop moves on. False holds the current status and cancels any pending timer. |
| `StepIndex` | `int` | `—` | Numeric value supplied by the consuming application. |
| `IsTimerActive` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `PixelMascotPose` (struct)

### `PixelMascotStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Waiting: the robot bobs, blinks and glances now and then. |
| `Thinking` | `1` | Working on an answer: a thought bubble cycles three dots while the eyes look up at it. |
| `Writing` | `2` | Writing the answer: a keyboard steps in, the hands type and a bar on the chest fills stroke by stroke. |
| `Typing` | `2` | Backward-compatible alias for Writing. |
| `Done` | `3` | Finished: the robot jumps with its arms up, happy eyes and a sparkle. |
| `Error` | `4` | Something failed: crossed eyes on a tinted screen and one shake. |

### `PixelMascotStatusChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldStatus` | `PixelMascotStatus` | `—` | The status the mascot showed before. |
| `NewStatus` | `PixelMascotStatus` | `—` | The status the mascot shows now. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Mascots/Ai/PixelMascot.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
