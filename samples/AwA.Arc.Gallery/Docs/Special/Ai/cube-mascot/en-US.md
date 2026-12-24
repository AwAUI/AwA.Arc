---
title: "Cube mascot"
summary: "An isometric 3D-projected cube mascot whose OKLab-shaded faces and painted expression show what the assistant is doing across Idle, Thinking, Writing, Done, and Error states."
---

<Demo name="Interactive states & 420ms pose blending" />

## When to use

`CubeMascot` is an assistant character computed from real 3D math: eight corners rotated through yaw, roll, pitch, and a fixed 32-degree orthographic camera, clipped to a rounded convex-hull silhouette, shaded across three faces (Top, Front, Side) in OKLab space, and paired with an expressive face projected through the active side's affine plane. Each status updates both its motion and its face.

- **Reply headers and inline composers**: pair a 24–40 px compact cube beside the assistant name to signal thinking, streaming, completion, or failure without shifting surrounding layout.
- **Geometric, technical brands**: provide a crisp architectural character where a soft blob or ghost silhouette would clash with the product's visual language.
- **Dedicated empty or thinking canvases**: use an 88–144 px cube with `ShowsGround="true"` so printed lines and a contact shadow ground the assistant while a workspace or image initializes.

## When not to use

- **A softer character or an explicit listening state**: use [Ghost mascot](/arc/ghost-mascot) when you want a rounded, floating silhouette or a dedicated `Listening` pose, or [Pixel mascot](/arc/pixel-mascot) for retro pixel art.
- **Steps, tool invocations, and elapsed timers**: use [Agent status](/arc/agent-status) or [Tool call](/arc/tool-call) when users need structured run details rather than ambient character state.
- **Determinate percentage completion**: use [Progress](/arc/progress); the cube conveys live activity, not progress toward a percentage.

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

<CubeMascot Size="32"
            Status="@_phase"
            AssistantName="Atlas"
            Announce="true" />
```

### Programmatic C# usage

```csharp
@using AwA.Arc.Special.Ai

var mascot = new CubeMascot
{
    Size = 96f,
    AssistantName = "Atlas",
    Status = CubeMascotStatus.Thinking,
    Announce = true,
    OnStatusChanged = next => Log($"Mascot entered {next}"),
};

// Advance as tokens stream in:
mascot.Status = CubeMascotStatus.Writing;
mascot.Status = CubeMascotStatus.Done;
```

Map your assistant's real lifecycle phases to `Status`: waiting for the first token is `Thinking`, streaming output is `Writing`, completion is `Done`, failure is `Error`, and standby is `Idle`. Leave `Status` unset (`null`) only for showcases—the cube then loops through all five states automatically, exposes the active state via `EffectiveStatus`, and invokes `OnStatusChanged` at each transition.

### Anatomy

1. **Rounded silhouette**: convex hull of the eight 3D-projected cube corners with smooth rounded corners and subtle top-ridge specular bevels.
2. **Three OKLab-shaded faces**: Top, Front, and Side faces shaded by their surface normals against an upper-left light source, so turning faces darken smoothly in perceptual OKLab space.
3. **Projected face**: eyes, worried brows, and mouth drawn through the active side's affine transform so expressions foreshorten realistically as the cube turns.
4. **Ground plane** (`56 px` and above when `ShowsGround` is `true`): a soft contact shadow and animated lines printed onto the floor in front of the cube during `Writing`.
5. **Sparkle**: a four-point star that grows, rotates into place, and twinkles gently when `Done`.

## Examples

### All five assistant states

| Status | Motion | Face |
| --- | --- | --- |
| `Idle` | Slow tilt, sway, float, and glance on non-repeating sines; blinks every 2.6–4.9 s | Open eyes with a gentle smile |
| `Thinking` | Holds 0.5 s, turns a quarter turn in 0.8 s, rising and leaning into the turn | Eyes up; leaving face fades out while arriving face fades in |
| `Writing` | Tips face down; slides a printed line out every 360 ms and nods every four lines | Eyes down, sweeping slowly |
| `Done` | Dips once without overshoot; sparkle grows, turns in, and twinkles | Happy squinting eyes |
| `Error` | Shakes 3.5 times in 560 ms under a decaying envelope and comes to rest | Worried brows and a frown |

<Demo name="All five assistant states" />

### Size scale & compact drawing (< 56px)

`Size` sets the square width and height in logical pixels (`96` by default) and never changes dimensions across states. Below `56 px`, compact drawing engages automatically: the cube fills more of the frame with bolder eyes while omitting the mouth, ground shadow, and printed lines so 24–32 px inline badges remain legible.

<Demo name="Size scale & compact drawing (< 56px)" />

### OKLab custom palettes & reduced motion

By default, `BodyColor` tracks the theme's `Accent` and `FaceColor` tracks `AccentForeground`. Setting `BodyColor` alone automatically derives `TopColor` and `SideColor` anchors in OKLab space, or you can override `TopColor`, `FrontColor`, `SideColor`, `LineColor`, `ShadowColor`, and `SparkleColor` individually. Under `Reduced` or `Off` motion, every state renders a crisp still pose with zero frame loop.

<Demo name="OKLab custom palettes & reduced motion" />

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`OnReady`, `OnStatusChanged`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

`CubeMascot` renders through a single retained `DrawingSurface` driven by `UIClock` and `InvalidatePaint` with zero per-frame DOM rebuilds. The loop pauses automatically when hidden or off-screen and resumes on the exact same frame; a settled `Error` pose stops looping completely. When `EnablePointerInteraction` is `true`, hovering steers subtle gaze/tilt tracking and tapping triggers a brief dip impulse (`TriggerTap()`).

| Transition | `Full` | `Reduced` / `Off` |
| --- | --- | --- |
| `Status` blend | Blends every pose parameter from the frame on screen over 420 ms (240 ms into `Error`) on ease-in-out; mid-turn switches finish forward | Switches still poses in place |
| `Thinking` turn | Holds 0.5 s, rotates 90° over 0.8 s with cubic ease-in-out | Still pose, eyes up |
| `Writing` lines | New line slides out every 360 ms for 1.44 s; eyes sweep and nod per 4 lines | Still pose with 3 printed lines |
| `Done` sparkle | Sparkle grows over 550 ms, turns in, and twinkles | Still squint and sparkle |
| `Error` shake | 3.5 shakes over 560 ms to zero velocity, then stops loop | Still worried brows and frown |

## Accessibility and keyboard

- Presents as an image whose accessible label (`SpokenName`) is formatted from `AssistantName` and `EffectiveStatus` using `CubeMascotLabels` (e.g. `"Atlas, thinking"`), or overridden directly with `AccessibleName`.
- Enable `Announce="true"` (`aria-live="polite"`) on at most one status-carrying mascot per view so screen readers announce transitions without duplicate chatter.
- Every state alters both geometry and facial expression alongside the accessible label, so state is never communicated by motion or color alone.
- The mascot is purely a status image and takes no keyboard focus; pair it with real interactive controls such as a Stop button when users need to act on what it shows.

## API reference

Public properties and callbacks on `CubeMascot`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccessibleName` | `string?` | `null` | Overrides the entire accessible label; `null` builds it from `AssistantName` and `EffectiveStatus`. |
| `Announce` | `bool` | `false` | Sets `aria-live="polite"` so status transitions announce to assistive technology. |
| `AssistantName` | `string` | `"Assistant"` | The assistant's name, used in the accessible label (`"Assistant, thinking"`). |
| `BodyColor` | `Color?` | `Theme Accent` | Base cube color; top and shaded side anchors mix automatically in OKLab. |
| `EnablePointerInteraction` | `bool` | `true` | Enables subtle pointer gaze/tilt tracking and tap dip impulse. |
| `FaceColor` | `Color?` | `Theme AccentForeground` | Color of eyes, worried brows, and mouth. |
| `FrontColor` | `Color?` | `null` | Overrides the front face's shading anchor; `null` uses `BodyColor` (shaded slightly in dark mode). |
| `IsPaused` | `bool` | `false` | Freezes the current frame and stops the `UIClock` loop until unpaused. |
| `Labels` | `CubeMascotLabels` | `English defaults` | Localizable status words and `LabelFormat` (`"{0}, {1}"`). |
| `LineColor` | `Color?` | `null` | Overrides the color of printed writing lines; `null` uses the theme's muted foreground. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null (theme)` | Optional per-instance motion override (`Full`, `Reduced`, `Off`). |
| `ShadowColor` | `Color?` | `null` | Overrides the contact shadow color; `null` uses the theme's calibrated shadow tone. |
| `ShowsGround` | `bool` | `true` | Shows the contact shadow and writing lines (`56 px` and up). |
| `SideColor` | `Color?` | `null` | Overrides the shaded side's anchor; `null` mixes `BodyColor` toward black. |
| `Size` | `float` | `96` | Square width and height in logical px (`24–160+`). Below `56 px` switches to compact drawing. |
| `SparkleColor` | `Color?` | `null` | Overrides the done sparkle color; `null` uses the theme's `Accent`. |
| `Status` | `CubeMascotStatus?` | `null (self-play)` | Assistant state (`Idle`, `Thinking`, `Writing`, `Done`, `Error`). `null` loops through all states. |
| `TopColor` | `Color?` | `null` | Overrides the top face's shading anchor; `null` mixes `BodyColor` toward white. |
| `OnReady` | `Action<CubeMascot>?` | `null` | Callback invoked once mounted so callers can inspect or drive the mascot imperatively. |
| `OnStatusChanged` | `Action<CubeMascotStatus>?` | `null` | Callback invoked when the self-playing loop (when `Status` is `null`) advances to the next status. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Additional inline CSS style declarations merged onto the root container. |
| `EffectiveStatus` | `CubeMascotStatus` | `Read-only` | Read-only effective status currently displayed by the mascot. |
| `SpokenName` | `string` | `Read-only` | Read-only resolved accessible label string. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full 3D rotation, pose blending, blinking, and writing animations. |
| `Reduced` | `1` | Reduced motion: static pose per state with instant in-place switching. |
| `Off` | `2` | Motion disabled: static pose per state with zero frame loop. |

### `CubeMascotLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Idle` | `string` | `—` | Status word announced while `Idle`. |
| `Thinking` | `string` | `—` | Status word announced while `Thinking`. |
| `Writing` | `string` | `—` | Status word announced while `Writing`. |
| `Done` | `string` | `—` | Status word announced once `Done`. |
| `Error` | `string` | `—` | Status word announced after an `Error`. |
| `LabelFormat` | `string` | `—` | Accessible label format pattern: `{0}` is `AssistantName`, `{1}` is the status word. |

### `CubeMascotStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Ready: the cube tilts, sways, and floats on slow sines, glances around, and blinks periodically. |
| `Thinking` | `1` | Thinking (waiting for the first token): eyes look up while the cube turns 90° in eased steps. |
| `Writing` | `2` | Writing (streaming): the face tips down and lines print onto the ground in front of it. |
| `Done` | `3` | Done: the cube dips once and settles with a happy squint and a twinkling sparkle. |
| `Error` | `4` | Failed: the cube shakes once and displays worried brows and a frown. |

## Related

- [Ghost mascot](/arc/ghost-mascot): Softer floating sheet mascot with a `Listening` state.
- [Pixel mascot](/arc/pixel-mascot): Retro pixel-grid assistant character.
- [Agent status](/arc/agent-status): Compact live agent activity status pill with steps and timing.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Mascots/Ai/CubeMascot.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
