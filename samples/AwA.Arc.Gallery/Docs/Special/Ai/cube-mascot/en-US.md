---
title: "Cube mascot"
summary: "Geometric isometric cube companion with mood states."
---

<Demo name="Interactive states & 420ms pose blending" />

## When to use

`CubeMascot` — Geometric isometric cube companion with mood states.

- Use when you need geometric isometric cube companion with mood states.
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

### All five assistant states

Every state is computed from real orthographic 3D rotation, convex-hull silhouette clipping, OKLab three-anchor shading (Top, Front, Side), and a face projected through the active side's affine frame.

<Demo name="All five assistant states" />

### Size scale & compact drawing (< 56px)

From 24px inline beside a chat message up to 144px empty states. Below 56px the compact drawing takes over automatically: a larger cube in the frame, bolder eyes, and no mouth, shadow, or printed lines.

<Demo name="Size scale & compact drawing (< 56px)" />

### OKLab custom palettes & reduced motion

Set BodyColor alone and top/side shading anchors derive automatically in OKLab space. Under Reduced or Off motion every state renders its crisp still pose with zero animation loop.

<Demo name="OKLab custom palettes & reduced motion" />

## Anatomy and states

Use Size = 24–40 for compact inline presence beside assistant replies, and Size = 88–128 with ShowsGround = true for dedicated empty or thinking states. Enable Announce on at most one status-carrying mascot per view.

`CubeMascot` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Idle tilts, floats, glances and blinks; thinking turns the cube a quarter turn in eased steps while the face fades onto the arriving side; writing tips the face down while lines print onto the ground in front of it; done dips once and settles with a happy squint and a twinkling sparkle; error shakes once and stops the loop once settled.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: Rendered via a retained DrawingSurface driven by UIClock and InvalidatePaint with strictly zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `CubeMascot`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccessibleName` | `string?` | `null` | Overrides the entire accessible label; null builds it from AssistantName and EffectiveStatus. |
| `Announce` | `bool` | `false` | Sets aria-live="polite" so status transitions announce to assistive tech. |
| `AssistantName` | `string` | `"Assistant"` | The assistant's name, used in the accessible label ("Assistant, thinking"). |
| `BodyColor` | `Color?` | `Theme Accent` | Base cube color; top and shaded side anchors mix automatically in OKLab. |
| `EnablePointerInteraction` | `bool` | `true` | Enables smooth pointer gaze/tilt tracking and tap dip impulse. |
| `FaceColor` | `Color?` | `Theme AccentForeground` | Color of eyes, worried brows, and mouth. |
| `FrontColor` | `Color?` | `null` | Overrides the front face's shading anchor; null uses BodyColor (shaded slightly in dark mode). |
| `IsPaused` | `bool` | `false` | Freezes the current frame and stops the UIClock loop. |
| `Labels` | `CubeMascotLabels` | `English defaults` | Localizable status words and LabelFormat ("{0}, {1}"). |
| `LineColor` | `Color?` | `null` | Overrides the color of printed writing lines; null uses the theme's `TextMuted`. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null (theme)` | Optional per-instance motion override (Full, Reduced, Off). |
| `ShadowColor` | `Color?` | `null` | Overrides the contact shadow color; null uses the theme's calibrated shadow tone. |
| `ShowsGround` | `bool` | `true` | Shows the contact shadow and writing lines (56px and up). |
| `SideColor` | `Color?` | `null` | Overrides the shaded side's anchor; null mixes BodyColor toward black. |
| `Size` | `float` | `96` | Square width and height in px (24–160+). Below 56px switches to compact mode. |
| `SparkleColor` | `Color?` | `null` | Overrides the done sparkle color; null uses the theme's `Accent`. |
| `Status` | `CubeMascotStatus?` | `null (self-play)` | Assistant state (Idle, Thinking, Writing, Done, Error). Null loops through all states. |
| `TopColor` | `Color?` | `null` | Overrides the top face's shading anchor; null mixes BodyColor toward white. |
| `OnReady` | `Action<CubeMascot>?` | `null` | Callback invoked once mounted so demos and tests can inspect or drive the mascot imperatively. |
| `OnStatusChanged` | `Action<CubeMascotStatus>?` | `null` | Callback invoked when the self-playing loop (when Status is null) advances to the next status. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Additional inline CSS style declarations merged onto the root container. |
| `EffectiveStatus` | `CubeMascotStatus` | `not extracted` | Read-only effective status state exposed by the component. |
| `SpokenName` | `string` | `not extracted` | Read-only spoken name state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `CubeMascotLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Idle` | `string` | `—` | The status word while idle. |
| `Thinking` | `string` | `—` | The status word while thinking. |
| `Writing` | `string` | `—` | The status word while writing. |
| `Done` | `string` | `—` | The status word once done. |
| `Error` | `string` | `—` | The status word after an error. |
| `LabelFormat` | `string` | `—` | The accessible label pattern: {0} is the assistant's name, {1} the status word. |

### `CubeMascotStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Ready: the cube tilts, sways and floats on slow sines, glances around and blinks now and then. |
| `Thinking` | `1` | Thinking (waiting for the first token): eyes up, the cube turns a quarter turn in eased steps. |
| `Writing` | `2` | Writing (streaming): the face tips down and lines print onto the ground in front of it. |
| `Done` | `3` | Done: the cube dips once and settles with a happy squint and a sparkle. |
| `Error` | `4` | Failed: the cube shakes once and shows worried brows and a frown. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Mascots/Ai/CubeMascot.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
