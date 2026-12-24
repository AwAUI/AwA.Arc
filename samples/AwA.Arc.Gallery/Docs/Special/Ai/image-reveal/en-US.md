---
title: "Image reveal"
summary: "Progressive blur-to-sharp generated artwork reveal."
---

<Demo name="Progressive latent-to-sharp reveal" />

## When to use

`ImageReveal` — Progressive blur-to-sharp generated artwork reveal.

- Use when you need progressive blur-to-sharp generated artwork reveal.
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
AwA.Arc.Special.Ai.ArcSpecialAiMultimodalControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Staggered generation grid

ControlSize.Small trims the pill to ring + tabular step count with 12 px corners; distinct Seed and StartDelay values stagger grain, drift, and queue departure across a 2×2 batch.

<Demo name="Staggered generation grid" />

### Lifecycle states: Queued, Generating, Done & Error

Drive ImageReveal directly via Status and Progress. Queued sweeps a broad diagonal shimmer; Generating tracks coarse updates with a 200 ms exponential follow; Error blurs sharp layers back out, dims to 40%, and surfaces a keyboard-focusable Retry action.

<Demo name="Lifecycle states: Queued, Generating, Done & Error" />

### Motion levels (Full, Reduced, Off)

Full sweeps the feathered band, grain, shimmer, and completion sheen. Reduced replaces the travelling band with a calm Near→Sharp crossfade and drops shimmer/sheen. Off jumps transitions immediately with zero active idle timers.

<Demo name="Motion levels (Full, Reduced, Off)" />

## Anatomy and states

Use ImageReveal for diffusion or progressive image generation feeds. Pass Source as soon as a preview exists so the 6→48 px blur chain samples real palette colors, use ControlSize.Small with staggered StartDelay/Seed for multi-image grids, and bind RunKey to a Generate Again button to blur out smoothly before restarting.

`ImageReveal` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Variants and sizes

- **`ControlSize`**: `Small`, `Medium`, `Large`

### Interaction states

- **Error / Invalid**: surfaces semantic danger styling and validation feedback without shifting surrounding layout.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Progressive blur-to-sharp generated artwork reveal.
- Progressive AI image generation reveal canvas: a soft, heavily blurred pre-baked mip chain (6→12→24→48 px) sampled from the image's own colors, with 24 fps monochrome film grain, sharpens top to bottom behind a feathered opacity-masked band while the rest gently comes into focus; a floating translucent pill shows a spinner/progress ring/check, crossfading status label, and reserved-width tabular step counter on a bounce-free spring; queued and failed jobs show a calm surface with one soft shimmer, or an alert, error message, and keyboard-focusable Retry button.
- Pass Source as soon as a preview exists so the 6→48 px blur chain samples real palette colors, use ControlSize.Small with staggered StartDelay/Seed for multi-image grids, and bind RunKey to a Generate Again button to blur out smoothly before restarting.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Progressive AI image generation reveal canvas: a soft, heavily blurred pre-baked mip chain (6→12→24→48 px) sampled from the image's own colors, with 24 fps monochrome film grain, sharpens top to bottom behind a feathered opacity-masked band while the rest gently comes into focus; a floating translucent pill shows a spinner/progress ring/check, crossfading status label, and reserved-width tabular step counter on a bounce-free spring; queued and failed jobs show a calm surface with one soft shimmer, or an alert, error message, and keyboard-focusable Retry button.
- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-live`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: Progressive AI image generation reveal canvas: a soft, heavily blurred pre-baked mip chain (6→12→24→48 px) sampled from the image's own colors, with 24 fps monochrome film grain, sharpens top to bottom behind a feathered opacity-masked band while the rest gently comes into focus; a floating translucent pill shows a spinner/progress ring/check, crossfading status label, and reserved-width tabular step counter on a bounce-free spring; queued and failed jobs show a calm surface with one soft shimmer, or an alert, error message, and keyboard-focusable Retry button.

## API reference

Public properties and callbacks on `ImageReveal`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowsRetry` | `bool` | `true` | Shows a keyboard-focusable Retry button in the error state (default true). |
| `AltText` | `string?` | `null` | The image's accessible name once finished ("Generated image" by default). |
| `AspectRatio` | `float` | `1` | Canvas width / height ratio (default 1.0). |
| `AutoPlay` | `bool` | `true` | Simulation and generator: starts a run automatically on mount (default true). |
| `Duration` | `TimeSpan` | `TimeSpan` | How long one generation takes when progress is not given (default 5.2 s). |
| `ErrorMessage` | `string?` | `null` | Message shown when ActualStatus is Error. |
| `HoldDuration` | `TimeSpan` | `TimeSpan` | Simulation only: how long the finished image holds before looping (default 2600 ms). |
| `IsLooping` | `bool` | `true` | Simulation only: loops continuously after HoldDuration (default true). |
| `IsPaused` | `bool` | `false` | Freezes simulation & canvas frame updates in place; resuming continues seamlessly. |
| `Labels` | `ImageRevealLabels` | `Default` | Full localization table for visible copy, count formatters, and screen-reader announcements. |
| `MaxWidth` | `float` | `560` | Maximum canvas width in logical pixels (default 560). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to active MotionLevel). |
| `Progress` | `float?` | `null` | Controlled 0..1 progress smoothed via 200 ms exponential follow; null estimates from Duration up to 94%. |
| `QueueDuration` | `TimeSpan` | `TimeSpan` | Simulation only: how long each run waits in the queue (default 900 ms). |
| `QueueLabel` | `string?` | `null` | Custom chip label while queued (e.g. "Queued, 2 ahead"); null uses Queued. |
| `RingColor` | `Color?` | `null` | Progress ring accent color override (defaults to theme Accent). |
| `RunKey` | `object?` | `null` | Simulation and generator: changing this value blurs the current image back out and starts a fresh run. |
| `Seed` | `int` | `1` | Seeds the film grain offsets, soft preview drift, and starting simulation picture (default 1). |
| `ShowsControls` | `bool` | `false` | Optional transport strip (Pause/Resume and Replay buttons) below the canvas (default false to match official Arc). |
| `ShowsProgress` | `bool` | `true` | Shows the translucent floating progress pill (fades out after resolution). |
| `ShowsSheen` | `bool` | `true` | Sweeps a soft light sheen across the canvas upon completion (Full motion only). |
| `Simulation` | `ImageRevealSimulation?` | `null` | Looping demo playlist of ImageRevealSimulationPicture scenes (use ImageRevealSimulation.CreateDefault()). |
| `Size` | `ControlSize` | `Medium` | Small (12 px corners, compact ring+count pill), Medium (18 px), or Large (24 px). |
| `Source` | `Bitmap?` | `null` | Decoded image to reveal (cover-cropped to AspectRatio). Alone without Status/Generator it rests finished. |
| `StartDelay` | `TimeSpan` | `TimeSpan` | Simulation only: extra queue delay before each run (for staggered grids). |
| `Status` | `ImageRevealStatus?` | `null` | Idle, Queued, Generating, Complete (Done), Error, or null to run Generator/Source/Simulation. |
| `Steps` | `int` | `30` | Total diffusion denoising steps shown in the pill (default 30). |
| `Generator` | `ImageRevealGenerator?` | `null` | Async job delegate reporting ImageRevealProgress(progress, preview?) and returning the final Bitmap. |
| `OnCompleted` | `Action?` | `null` | Invoked once per run when the image is fully resolved and crisp. |
| `OnReady` | `Action<ImageReveal>?` | `null` | Invoked on mount with this component instance. |
| `OnRetry` | `Action?` | `null` | Invoked when the user clicks Retry (or Replay). |
| `OnStatusChanged` | `Action<ImageRevealStatus>?` | `null` | Invoked when the status on screen changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActualStatus` | `ImageRevealStatus` | `not extracted` | Read-only actual status state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `IsLoopActive` | `bool` | `not extracted` | Read-only is loop active state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

### `ImageRevealLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Queued` | `string` | `—` | The chip while queued. |
| `Generating` | `string` | `—` | The pill's label while generating (sizes Medium and Large). |
| `Done` | `string` | `—` | The pill's label once the image has resolved, beside the check. |
| `Failed` | `string` | `—` | The message of the error state when ErrorMessage is not set. |
| `Retry` | `string` | `—` | The Retry button in the error state. |
| `Replay` | `string` | `—` | The Replay button when optional transport controls are shown. |
| `Pause` | `string` | `—` | The Pause button when optional transport controls are shown. |
| `Resume` | `string` | `—` | The Resume button when optional transport controls are shown. |
| `GeneratedImage` | `string` | `—` | The image's name once done when AltText is not set. |
| `GeneratingImage` | `string` | `—` | The canvas name and the announcement while generating. |
| `ImageReady` | `string` | `—` | The announcement once the image has resolved. |
| `NoImage` | `string` | `—` | The canvas's name while it has nothing to show (no status, generator, image or simulation). |
| `Idle` | `string` | `—` | The canvas's name while explicitly idle. |
| `Simulated` | `string` | `—` | Appended to announcements while the control plays a Simulation. |
| `Count` | `Func<int, int, string>` | `—` | The step count in the pill, from the step and the total: "18 / 30". |
| `StepOf` | `Func<int, int, string>` | `—` | The progress bar's spoken value, from the step and the total: "Step 18 of 30". |

### `ImageRevealSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Pictures` | `IReadOnlyList<ImageRevealSimulationPicture>` | `—` | The pictures the runs reveal, in turn. |
| `Index` | `int` | `—` | The index in Pictures of the picture the current run reveals. |
| `Current` | `ImageRevealSimulationPicture?` | `—` | Structured data supplied by the consuming application. |

### `ImageRevealSimulationPicture` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Image` | `Bitmap?` | `—` | The image the run reveals (any Bitmap; it is cover-cropped to the canvas). Without one the run keeps the calm queued look. |
| `AltText` | `string?` | `—` | The image's name once it is done (the canvas's accessible name); "Generated image" when null. |

### `ImageRevealStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Calm idle resting state with no active job or shimmer. |
| `Queued` | `1` | Waiting to start: the calm surface tone with one broad, soft shimmer and a Queued chip. |
| `Generating` | `2` | The model is working: the soft preview sharpens top to bottom behind a soft-edged band. |
| `Complete` | `3` | The image is finished and crisp; the pill fades out after one soft sheen. |
| `Done` | `3` | Official Arc alias for Complete: the image is finished and crisp. |
| `Error` | `4` | The job failed: the sharp layers blur back out and an alert, the message and Retry show. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Multimodal/Ai/ImageReveal.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
