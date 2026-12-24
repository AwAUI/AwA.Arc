---
title: "Image reveal"
summary: "A progressive blur-to-sharp image generation canvas with a pre-baked mip chain sampled from the picture's own colors, monochrome film grain, feathered sharpening band, and floating progress pill."
---

<Demo name="Progressive latent-to-sharp reveal" />

## When to use

`ImageReveal` visualizes a single image generation pass the way modern diffusion studios do. As soon as a preview or final `Bitmap` is available in `Source`, a soft pre-baked mip chain (`6 → 12 → 24 → 48 px`) sampled from the picture's own colors fades in with subtle `24 fps` monochrome film grain. A feathered opacity-masked band then travels top to bottom: above the band the image is sharp, inside it a near-sharp copy blends smoothly, and below it the blurred latent preview gradually comes into focus. A translucent floating pill tracks the step count (`"18 / 30"`) with a spinner, progress ring, or completion checkmark.

- **Inline chat images and dedicated single-image canvases**: show a live diffusion pass inside a reply or preview pane.
- **Staggered variation grids**: combine multiple `ControlSize.Small` tiles with distinct `Seed` and `StartDelay` values to reveal batches cleanly.
- **Queued or estimated-duration jobs**: display a calm surface with a broad shimmer while `Queued`, or ease smoothly toward completion from `Duration` when your backend does not emit per-step progress.

## When not to use

- **A multi-tile studio with prompt composer, aspect chips, Upscale, and Vary**: use [Image generation](/arc/image-generation) for the full four-tile creation studio.
- **Plain image loading from disk or CDN**: use [Skeleton](/arc/skeleton) or a simple fade-in placeholder when no denoising progression is being communicated.
- **Text generation or determinate file uploads**: use [Text shimmer](/arc/text-shimmer), [Agent status](/arc/agent-status), or [Progress](/arc/progress).

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiMultimodalControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Special.Ai

<ImageReveal Source="@_previewBitmap"
             AltText="A calm alpine lake at golden hour"
             Status="@_status"
             Progress="@_progress"
             Steps="30"
             AspectRatio="0.8f"
             Size="ControlSize.Medium"
             OnCompleted="@HandleCompleted" />
```

### Programmatic C# usage

```csharp
@using AwA.Arc.Special.Ai

var reveal = new ImageReveal
{
    AltText = "A calm alpine lake at golden hour",
    Steps = 30,
    AspectRatio = 0.8f,
    Generator = async (progress, cancellationToken) =>
    {
        var job = await imageApi.StartAsync(prompt, cancellationToken);
        await foreach (var update in job.UpdatesAsync(cancellationToken))
        {
            progress.Report(new ImageRevealProgress(update.Step / 30.0, update.Preview));
        }
        return job.FinalBitmap;
    },
    OnStatusChanged = status => Log($"Reveal entered {status}"),
    OnCompleted = () => Log("Image fully resolved"),
};
```

Pass `Source` (or report `ImageRevealProgress.Image` from `Generator`) as soon as a preview exists so the `6 → 48 px` blur chain samples authentic colors; until then the canvas holds the calm queued shimmer. Coarse step updates smooth continuously via a `200 ms` exponential follow. With no `Status`, `Generator`, or `Simulation`, passing `Source` alone displays the image resting crisp and finished; passing nothing at all renders the plain `"No image"` surface.

### Anatomy

1. **Canvas**: fills its container up to `MaxWidth` (`560 px` default) while preserving `AspectRatio` (width / height), cover-cropping `Source` with corners sized to `ControlSize` (`12`, `18`, or `24 px`).
2. **Mip blur chain & film grain**: pre-baked `6`, `12`, `24`, and `48 px` copies crossfading along progress with `24 fps` monochrome grain and subtle drift.
3. **Feathered sharpening band**: soft-edged horizontal strip roughly one quarter of canvas height sweeping downward during `Generating`.
4. **Floating progress pill**: translucent top-left pill displaying a spinner, progress ring, or check mark, crossfading status word, and reserved-width tabular step counter (`"18 / 30"`).
5. **Error overlay**: blurs sharp layers back out, dims the preview, and centers an alert icon, `ErrorMessage`, and keyboard-focusable **Retry** button (`AllowsRetry`).

## Examples

### Staggered generation grid

Use `Size="ControlSize.Small"` in multi-image grids (`12 px` corners and a compact pill showing only the progress ring and tabular step count). Assign distinct `Seed` and `StartDelay` values to stagger grain, latent drift, and queue departure across tiles, and bind `RunKey` to restart cleanly—existing sharp layers blur back out (`500 ms`) before resetting.

<Demo name="Staggered generation grid" />

### Lifecycle states: Queued, Generating, Done & Error

| `ActualStatus` | Canvas | Floating pill |
| --- | --- | --- |
| `Idle` | Plain surface tone, no shimmer | Hidden |
| `Queued` | Calm surface with one broad `2.6 s` diagonal shimmer | Spinner and `QueueLabel` (or `"Queued"`) |
| `Generating` | Blurred mip chain sharpening behind feathered band | Progress ring, `"Generating"`, and `"18 / 30"` |
| `Complete` / `Done` | Crisp cover-cropped image with one `1.1 s` sheen sweep | Check mark and `"Done"`, then fades out (`240 ms`) |
| `Error` | Sharp layers blur out over dimmed preview | Hidden; centered alert, `ErrorMessage`, and Retry |

<Demo name="Lifecycle states: Queued, Generating, Done & Error" />

### Motion levels (Full, Reduced, Off)

Under `ArcMotionLevel.Full`, the feathered band, `24 fps` film grain, queued shimmer, and completion sheen run smoothly. Under `ArcMotionLevel.Reduced`, the travelling band is replaced by a calm Near→Sharp progress crossfade without shimmer, drift, or sheen; under `ArcMotionLevel.Off`, transitions jump immediately with zero active idle timers once settled.

<Demo name="Motion levels (Full, Reduced, Off)" />

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`OnCompleted`, `OnReady`, `OnRetry`, `OnStatusChanged`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

All layers render inside a single retained `DrawingSurface` driven by `UIClock` with zero per-frame DOM rebuilds; the frame loop pauses off-screen or when `IsPaused` is `true`, and stops completely once `Complete` or `Idle`:

| Change | `Full` | `Reduced` | `Off` |
| --- | --- | --- | --- |
| `Queued` shimmer | Broad soft shimmer sweeps every `2.6 s` | Plain surface tone | Plain surface tone |
| Preview fade-in | `420 ms` fade from `6 px` copy along blur chain | Same fade, no drift | Immediate |
| `Generating` band | Feathered sharpening band + `24 fps` grain + slow drift | Calm crossfade by progress, still grain | Progress crossfade, instant |
| Progress follow | `200 ms` exponential smoothing of coarse step reports | Same | Instant |
| Completion sheen & pill exit | `1.1 s` sheen sweep, then `240 ms` pill fade-out | No sheen | Immediate |
| Restart / error blur-out | `500 ms` blur-out before reset; `450 ms` snapshot crossfade on new image | Same | Immediate |

## Accessibility and keyboard

- Exposes the canvas as a labeled image (`"Generating image"` while active, `AltText` once resolved, or `"No image"` when empty).
- A polite live region (`aria-live="polite"`) announces `Queued`, `Generating image`, `Image ready`, and error messages (appending `Simulated` when playing a simulation) without announcing every individual denoising step.
- While generating, the floating pill exposes `aria-valuenow`, `aria-valuemin`, `aria-valuemax`, and spoken step progress (`"Step 18 of 30"`), and every state pairs icons with clear text rather than color alone.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Focuses the **Retry** button in `Error` state (or Pause/Replay controls when `ShowsControls="true"`). |
| `Enter` / `Space` | Activates **Retry** (calling `OnRetry` or restarting `Generator` / `Simulation`) or transport controls. |

## API reference

Public properties and callbacks on `ImageReveal`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowsRetry` | `bool` | `true` | Shows a keyboard-focusable Retry button in the `Error` state. |
| `AltText` | `string?` | `null` | Accessible name of the image once resolved (`"Generated image"` by default). |
| `AspectRatio` | `float` | `1` | Canvas width / height ratio (`1.0` default). |
| `AutoPlay` | `bool` | `true` | Automatically starts `Generator` or `Simulation` on mount. |
| `Duration` | `TimeSpan` | `5.2 s` | Estimated generation duration used when `Progress` is `null` (ramps to `94%`). |
| `ErrorMessage` | `string?` | `null` | Message displayed in the error overlay when `ActualStatus` is `Error`. |
| `HoldDuration` | `TimeSpan` | `2600 ms` | Simulation only: how long the resolved image holds before restarting when `IsLooping` is `true`. |
| `IsLooping` | `bool` | `true` | Simulation only: loops continuously after `HoldDuration`. |
| `IsPaused` | `bool` | `false` | Freezes simulation and canvas frame updates in place; resuming continues seamlessly. |
| `Labels` | `ImageRevealLabels` | `Default` | Full localization table for pill text, step formatters, and announcements. |
| `MaxWidth` | `float` | `560` | Maximum canvas width in logical pixels. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null (theme)` | Optional per-instance motion level override (`Full`, `Reduced`, `Off`). |
| `Progress` | `float?` | `null` | Controlled `0..1` progress smoothed via `200 ms` exponential follow; `null` estimates from `Duration`. |
| `QueueDuration` | `TimeSpan` | `900 ms` | Simulation only: duration each simulated run waits in `Queued`. |
| `QueueLabel` | `string?` | `null` | Custom chip label while `Queued` (e.g. `"Queued, 2 ahead"`); `null` uses `Labels.Queued`. |
| `RingColor` | `Color?` | `null` | Progress ring accent color override (defaults to theme `Accent`). |
| `RunKey` | `object?` | `null` | Changing this value blurs the current image back out and starts a fresh run. |
| `Seed` | `int` | `1` | Seeds film grain offsets, latent preview drift, and starting simulation scene. |
| `ShowsControls` | `bool` | `false` | Optional transport strip (Pause/Resume and Replay buttons) below the canvas. |
| `ShowsProgress` | `bool` | `true` | Shows the translucent floating progress pill (fades out after resolution). |
| `ShowsSheen` | `bool` | `true` | Sweeps a soft light sheen across the canvas upon completion (`Full` motion only). |
| `Simulation` | `ImageRevealSimulation?` | `null` | Looping demo playlist of `ImageRevealSimulationPicture` scenes. |
| `Size` | `ControlSize` | `Medium` | Corner radius and pill scale (`Small` `12 px`, `Medium` `18 px`, `Large` `24 px`). |
| `Source` | `Bitmap?` | `null` | Decoded image to reveal (cover-cropped to `AspectRatio`). Alone without `Status`/`Generator`, rests finished. |
| `StartDelay` | `TimeSpan` | `TimeSpan.Zero` | Simulation only: extra queue delay before each run for staggered multi-tile grids. |
| `Status` | `ImageRevealStatus?` | `null` | Explicit status (`Idle`, `Queued`, `Generating`, `Complete`/`Done`, `Error`), or `null` to auto-drive. |
| `Steps` | `int` | `30` | Total diffusion denoising steps displayed in the pill. |
| `Generator` | `ImageRevealGenerator?` | `null` | Async job delegate reporting `ImageRevealProgress(progress, preview?)` and returning final `Bitmap`. |
| `OnCompleted` | `Action?` | `null` | Invoked once per run when the image is fully resolved and crisp. |
| `OnReady` | `Action<ImageReveal>?` | `null` | Invoked on mount with this component instance. |
| `OnRetry` | `Action?` | `null` | Invoked when the user clicks Retry or Replay. |
| `OnStatusChanged` | `Action<ImageRevealStatus>?` | `null` | Invoked when `ActualStatus` transitions. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActualStatus` | `ImageRevealStatus` | `Read-only` | Read-only resolved status currently shown on the canvas. |
| `BuildCount` | `int` | `Read-only` | Read-only build counter (remains constant across animation frames). |
| `IsLoopActive` | `bool` | `Read-only` | Read-only flag indicating whether the `UIClock` animation timer is active. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full feathered band, `24 fps` grain, drift, queued shimmer, and completion sheen. |
| `Reduced` | `1` | Reduced motion: progress-driven Near→Sharp crossfade without band, shimmer, drift, or sheen. |
| `Off` | `2` | Motion disabled: progress crossfades and status transitions jump immediately. |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | `12 px` canvas corners and compact `24 px` pill showing only ring and step count. |
| `Medium` | `1` | `18 px` canvas corners and standard `28 px` pill with icon, status label, and step count (default). |
| `Large` | `2` | `24 px` canvas corners and `32 px` pill with icon, status label, and step count. |

### `ImageRevealLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Queued` | `string` | `—` | Default pill label while `Queued`. |
| `Generating` | `string` | `—` | Pill status label while `Generating` in `Medium` and `Large` sizes. |
| `Done` | `string` | `—` | Pill status label beside the checkmark once resolved. |
| `Failed` | `string` | `—` | Default error headline when `ErrorMessage` is unset. |
| `Retry` | `string` | `—` | Retry button label in the error overlay. |
| `Replay` | `string` | `—` | Replay button label when `ShowsControls` is `true`. |
| `Pause` | `string` | `—` | Pause button label when `ShowsControls` is `true`. |
| `Resume` | `string` | `—` | Resume button label when `ShowsControls` is `true`. |
| `GeneratedImage` | `string` | `—` | Default accessible image name once resolved when `AltText` is `null`. |
| `GeneratingImage` | `string` | `—` | Accessible canvas name and announcement while `Generating`. |
| `ImageReady` | `string` | `—` | Live-region announcement once the image finishes resolving. |
| `NoImage` | `string` | `—` | Accessible name when empty (no `Status`, `Generator`, `Source`, or `Simulation`). |
| `Idle` | `string` | `—` | Accessible name when explicitly in `Idle` status. |
| `Simulated` | `string` | `—` | Suffix appended to announcements while playing a `Simulation`. |
| `Count` | `Func<int, int, string>` | `—` | Formats the pill's tabular step counter (e.g. `"18 / 30"`). |
| `StepOf` | `Func<int, int, string>` | `—` | Formats the pill progress bar's spoken value (e.g. `"Step 18 of 30"`). |

### `ImageRevealSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Pictures` | `IReadOnlyList<ImageRevealSimulationPicture>` | `—` | Ordered scenes revealed across simulation cycles. |
| `Index` | `int` | `—` | Zero-based index in `Pictures` for the active simulated run. |
| `Current` | `ImageRevealSimulationPicture?` | `—` | Active `ImageRevealSimulationPicture` currently being revealed. |

### `ImageRevealSimulationPicture` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Image` | `Bitmap?` | `—` | Cover-cropped bitmap revealed by the run; `null` holds the calm queued surface. |
| `AltText` | `string?` | `—` | Accessible name assigned once finished; defaults to `"Generated image"`. |

### `ImageRevealStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Calm resting state with no active job or shimmer. |
| `Queued` | `1` | Waiting in queue: calm surface tone with broad soft shimmer and Queued chip. |
| `Generating` | `2` | Actively denoising: soft preview sharpens top to bottom behind a feathered band. |
| `Complete` | `3` | Fully resolved and crisp; pill fades out after completion sheen. |
| `Done` | `3` | Alias for `Complete`. |
| `Error` | `4` | Job failed: sharp layers blur back out and show alert, `ErrorMessage`, and Retry. |

## Related

- [Image generation](/arc/image-generation): Full four-tile diffusion studio with prompt composer, aspect chips, Upscale, and Vary.
- [Skeleton](/arc/skeleton): Shimmer placeholder for standard non-AI content loading.
- [Progress](/arc/progress): Linear determinate progress indicator.
- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Reasoning block](/arc/reasoning-block): Collapsible chain-of-thought reasoning disclosure block.

## Source

- `src/AwA.Arc.Special.Ai.Multimodal/Ai/ImageReveal.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
