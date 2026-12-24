---
title: "Sketch to image"
summary: "An image-generation canvas that paints like an artist: pencil lines sketch stroke by stroke with a travelling pen tip, a round brush blocks flat color back to front, film grain and warm light refine it, and it resolves into the finished image."
---

<Demo name="Overview" />

## When to use

`SketchToImage` turns image-generation wait time into a calm, legible visual narrative instead of a generic spinner. Pencil lines sketch the scene stroke by stroke as a pen tip lifts and travels between strokes, a wide round brush sweeps flat color regions in back to front, two pre-blurred detail passes, film grain, and warm light refine the surface, and the render crossfades cleanly into the finished picture. Beneath the 3:2 canvas sit a hairline progress bar, shimmering stage label, one-line prompt, fixed-width tabular percentage, and Replay action.

- **Image generation canvases** while the first result is being rendered.
- **Chat replies returning generated artwork**: occupy the image slot with artist-paced progress until `Image` arrives.
- **Landing or onboarding sections** explaining text-to-image or sketch-to-image synthesis.

## When not to use

- **Text or code streaming**: use [Text shimmer](/arc/text-shimmer) or a streaming reply block.
- **Batch image queues** generating dozens of thumbnails at once: use an image grid with per-tile [Progress](/arc/progress) indicators.
- **Showing real intermediate diffusion steps** emitted by your model: display the live frames directly, or use [Image generation](/arc/image-generation).
- **Exact backend percentage readouts**: progress follows `Duration` rather than true denoising steps unless you drive `Progress` explicitly.

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and multimodal controls once at application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiMultimodalControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

Provide a `Scene` (`SketchToImageScene`) and `Prompt`. Leave `Status` `null` to play and loop the full artist pass automatically (`IsLooping="true"`), or bind `Status` (`Idle`, `Sketching`, `Blocking`, `Refining`, `Done`) and/or `Progress` (`0..1`) to mirror a live backend job. Set `Image` to your finished `Bitmap` so the soft refining passes resolve directly into your real render. Setting `Scene="null"` with no `Image` shows the empty blank-paper state at `0%`.

```xml
@using AwA.Arc.Special.Ai

<SketchToImage Scene="@_scene"
               Prompt="Layered alpine ridges at golden hour, warm haze"
               Size="ControlSize.Medium"
               Tone="SketchToImageTone.Accent"
               ShowsReplay="true"
               InteractiveScrub="true"
               OnCompleted="@(() => ShowFinalActions())" />
```

```csharp
var canvas = new SketchToImage
{
    Scene = myScene,
    Prompt = "Layered alpine ridges at golden hour, warm haze",
    Status = SketchToImageStatus.Blocking,
    Size = ControlSize.Medium,
    OnStageChanged = stage => Log($"Stage -> {stage}"),
    OnCompleted = () => EnableDownloadButton(),
    OnReplay = () => RegenerateImage(),
};

// When your backend render finishes:
canvas.Image = renderedBitmap;
canvas.Status = SketchToImageStatus.Done;
```

### Anatomy

1. **3:2 Canvas**: blank paper surface layering pencil SVG paths, round-brush regions, two blurred detail passes, static film grain, warm light, and the final sharp `Image`.
2. **Hairline progress line (`2 px`)**: interactive scrubbable track (`InteractiveScrub`) in the active `Tone` color.
3. **Stage label**: icon (`Pen`, `Brush`, `Sparkles`, `Check`) paired with a crossfading label that shimmers while busy.
4. **Prompt line**: single-line muted prompt beneath the stage label (truncates with ellipsis and full-text tooltip).
5. **Percent & Replay**: fixed-width tabular percentage beside Replay (plus optional Play/Pause toggle when `ShowsPlayToggle="true"`).

### Controlled stages & progress

Bind `Status` (`Idle`, `Sketching`, `Blocking`, `Refining`, `Done`) or `Progress` (`0..1` overriding stage targets `0.38`, `0.62`, `0.88`, `1.0`) to follow a live generation pipeline. Each stage paints smoothly to its target and holds with a shimmering label until the next update arrives; moving backward fades gently to blank paper over `520 ms` before repainting.

<Demo name="Controlled stages & progress" />

### Before / after compare & freehand sketch

Set `CompareSplit` (`0..1`) to turn the canvas into a draggable split curtain comparing the wireframe sketch on the left against the finished render on the right (`OnCompareSplitChanged`), or enable `AllowFreehandSketch="true"` so users can draw custom vector ink strokes directly onto the paper.

<Demo name="Before / after compare & freehand sketch" />

### Sizes, neutral tone & motion levels

`Size` caps maximum card width (`Small` `340 px`, `Medium` `520 px`, `Large` `720 px`) and scales pencil stroke weight (`1.25` / `1.5` / `1.75 px`). `Small` cards and containers narrower than `400 px` collapse Replay to an icon-only pill. `Tone="SketchToImageTone.Neutral"` renders pencil ink, pen tip, stage glyph, and progress line in `Foreground` instead of `Accent`.

<Demo name="Sizes, neutral tone & motion levels" />

### Composition and design tokens

`SketchToImage` supports `Class` and `Rest`, rendering on retained `DrawingSurface` layers with `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, and `--arc-surface`.

## Motion

One `UIClock` loop drives the normalized `0 → 1` timeline across cached geometry and opacity layers with zero per-frame DOM rebuilds and zero steady-state paint allocations:

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| `Sketching` (`38%`), `Blocking` (`24%`), `Refining` (`26%`), `Done` (`12%`) | Stroke-by-stroke pencil, travelling pen tip, round brush sweeps, grain/light, and sharp resolve | Holds end state of current stage | Holds end state |
| Loop cycle & Replay | Holds 2 s, fades to blank paper in 520 ms while draining progress, then repaints | 160 ms fade between end states | Instant snap |
| Stage label | 100 ms out / 160 ms in + 2 px rise with shimmer while active | 120 ms crossfade, no shimmer | Instant snap |

## Accessibility and keyboard

- **Named canvas & hidden drawing layers**: the canvas exposes `role="img"` named dynamically by stage and scene (`"Sketching: Layered alpine ridges..."`), while internal painting layers stay hidden from assistive technology.
- **Progress bar & live announcements**: the hairline track exposes `aria-valuemin="0"`, `aria-valuemax="100"`, and `aria-valuenow`, while an `aria-live="polite"` region announces controlled stage transitions once per stage (looping previews announce once and stay quiet).
- **Non-color stage cues**: every stage pairs a distinct icon (`Pen`, `Brush`, `Sparkles`, `Check`) with its localized word.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Moves through the scrubbable progress bar, optional Play/Pause toggle, and Replay button. |
| `Enter` / `Space` | Activates Replay (fades to paper and repaints) or Play/Pause. |

## API reference

Public properties and callbacks on `SketchToImage`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowFreehandSketch` | `bool` | `false` | Allows dragging on the canvas to sketch custom freehand vector ink strokes. |
| `AutoPlay` | `bool` | `true` | Controls automatic playback on mount (`false` pauses playback). |
| `CanvasHeight` | `float` | `329` | Optional explicit canvas height override in px (defaults to 3:2 ratio of `CanvasWidth`). |
| `CanvasWidth` | `float` | `494` | Optional explicit canvas width override in px (defaults to responsive 3:2 within `Size` max width). |
| `CompareSplit` | `double?` | `null` | When set in `[0, 1]`, displays a draggable wireframe-sketch vs. finished-render split curtain. |
| `Duration` | `TimeSpan` | `9s` | Duration of one full `0 → 1` artist pass. |
| `Image` | `Bitmap?` | `null` | Optional finished `Bitmap` stretched uniform-to-fill over the canvas, overriding `Scene.Image`. |
| `InteractiveScrub` | `bool` | `true` | Allows clicking or dragging the progress bar to scrub the timeline directly. |
| `IsLooping` | `bool` | `true` | When playing uncontrolled, holds the finished picture 2 s, fades to blank paper, and repaints. |
| `IsPaused` | `bool` | `false` | Freezes playback on the exact current frame and resumes without jumping. |
| `Labels` | `SketchToImageLabels` | `Default` | Localizable stage labels, button names, percentage formatter, and screen-reader announcements. |
| `Loop` | `bool` | `true` | Backward-compatible alias for `IsLooping`. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance `Full` / `Reduced` / `Off` motion compliance override. |
| `Progress` | `double?` | `null` | Explicit target progress in `[0, 1]` overriding `Status` stage ends (`0.38` / `0.62` / `0.88` / `1.0`). |
| `Prompt` | `string?` | `AlpinePrompt` | One-line muted prompt beneath the stage label with full-text tooltip; `null` or empty hides it. |
| `Scene` | `SketchToImageScene?` | `Alpine` | 600 × 400 vector lines, color-blocking regions, warm light position, and optional finished `Bitmap`. |
| `ShowsPlayToggle` | `bool` | `false` | Shows an optional Play/Pause toggle button beside Replay. |
| `ShowsReplay` | `bool` | `true` | Shows the Replay pill button (drops to icon-only below `400 px` or in `Small` size). |
| `Size` | `ControlSize` | `Medium` | Caps max card width (`Small` `340 px`, `Medium` `520 px`, `Large` `720 px`) and scales pencil weight. |
| `Status` | `SketchToImageStatus?` | `null` | Controlled generation stage (`Idle`, `Sketching`, `Blocking`, `Refining`, `Done`); `null` loops automatically. |
| `Tone` | `SketchToImageTone` | `Accent` | Color of pencil strokes, pen tip, brush outline, stage glyph, and progress line (`Accent` or `Neutral`). |
| `OnCompareSplitChanged` | `Action<double>?` | `null` | Invoked when the user drags the before/after compare divider. |
| `OnCompleted` | `Action?` | `null` | Invoked each time the finished picture is fully revealed. |
| `OnReady` | `Action<SketchToImage>?` | `null` | Invoked on mount so callers can inspect or drive the canvas programmatically. |
| `OnReplay` | `Action?` | `null` | Invoked when Replay is pressed or `Replay()` is called. |
| `OnStageChanged` | `Action<SketchToImageStatus>?` | `null` | Invoked once each time `Stage` changes, never per frame. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root card. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `AnnouncementHistory` | `IReadOnlyList<string>` | `Empty` | Read-only history of polite `aria-live` announcements emitted so far. |
| `BuildCount` | `int` | `0` | Read-only count of `Build` executions (stays constant across animation frames). |
| `CanvasFade` | `double` | `1.0` | Read-only canvas opacity factor (dips to `0` while fading to blank paper). |
| `FreehandStrokeCount` | `int` | `0` | Read-only count of user-drawn freehand ink strokes currently on the canvas. |
| `IsBusy` | `bool` | `false` | Read-only flag indicating whether `Stage` is `Sketching`, `Blocking`, or `Refining`. |
| `IsCompact` | `bool` | `false` | Read-only flag indicating whether Replay is icon-only (`Small` or `< 400 px`). |
| `IsEmpty` | `bool` | `false` | Read-only flag indicating whether both `Scene` and `Image` are `null`. |
| `IsLoopActive` | `bool` | `false` | Read-only flag indicating whether the `UIClock` animation timer is active. |
| `IsStageShimmering` | `bool` | `false` | Read-only flag indicating whether the stage label is currently shimmering. |
| `LastAnnouncement` | `string?` | `null` | Read-only most recent polite live-region announcement. |
| `PercentText` | `string` | `"0%"` | Read-only formatted percentage shown beside Replay. |
| `Position` | `double` | `0.0` | Read-only normalized timeline position (`0` blank paper to `1` finished image). |
| `Stage` | `SketchToImageStatus` | `Idle` | Read-only stage currently visible on screen. |
| `StageText` | `string` | `""` | Read-only active stage label text beneath the progress bar. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full stroke-by-stroke sketching, brush sweeps, grain/light passes, and label shimmer. |
| `Reduced` | `1` | Reduced motion: 160 ms crossfades between stage end states without stroke travel or shimmer. |
| `Off` | `2` | Motion disabled: stages and end states snap immediately with zero animation timers. |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Caps card width at `340 px`, uses `1.25 px` pencil weight, and collapses Replay to icon-only. |
| `Medium` | `1` | Default `520 px` max card width with `1.5 px` pencil weight. |
| `Large` | `2` | Wide `720 px` max card width with `1.75 px` pencil weight. |

### `SketchToImageLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Idle` | `string` | `—` | Stage label before painting starts. |
| `Sketching` | `string` | `—` | Stage label while pencil strokes draw the scene. |
| `Blocking` | `string` | `—` | Stage label while the round brush blocks in flat color regions. |
| `Refining` | `string` | `—` | Stage label while detail passes, film grain, and warm light refine the image. |
| `Done` | `string` | `—` | Stage label once the finished picture is shown. |
| `Replay` | `string` | `—` | Visible Replay pill text (hidden in `Small` size and below `400 px`). |
| `ReplayName` | `string` | `—` | Accessible name of the Replay button. |
| `PlayName` | `string` | `—` | Accessible name of the Play toggle button when paused. |
| `PauseName` | `string` | `—` | Accessible name of the Pause toggle button while playing. |
| `Progress` | `string` | `—` | Accessible name of the scrubbable progress bar. |
| `Percent` | `Func<int, string>` | `—` | Percentage formatter from `0` to `100` (`"62%"`). |
| `CanvasName` | `Func<string, string, string>` | `—` | Accessible canvas name combining stage label and scene `Alt` (`"Sketching: …"`). |
| `StageAnnouncement` | `Func<string, string>` | `—` | Polite live announcement formatter when a controlled stage begins. |
| `LoopingAnnouncement` | `string` | `—` | One-time announcement emitted when an uncontrolled preview loops automatically. |

### `SketchToImageRegion` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Shapes` | `IReadOnlyList<SketchToImageShape>` | `—` | Vector shapes within the region, painted in order. |
| `Brush` | `Rect` | `—` | Bounding rectangle swept back and forth by the round brush across the region. |
| `Tip` | `Color?` | `—` | Optional brush tip color; `null` uses the first shape's flat color. |

### `SketchToImageScene` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Alt` | `string` | `—` | Descriptive scene text naming the canvas for assistive technology. |
| `Lines` | `IReadOnlyList<string>` | `—` | Ordered SVG path strings drawn during `Sketching`. |
| `Regions` | `IReadOnlyList<SketchToImageRegion>` | `—` | Color-blocking regions painted back to front during `Blocking`. |
| `Light` | `Point?` | `—` | Warm light origin on the 600 × 400 canvas during `Refining` (`null` places it upper-right). |
| `Image` | `Bitmap?` | `—` | Optional finished `Bitmap` stretched uniform-to-fill over the canvas; `null` paints region `Finish` brushes. |

### `SketchToImageStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Blank paper waiting before generation begins. |
| `Sketching` | `1` | Pencil lines sketch the scene with a travelling pen tip (`0`–`38%`). |
| `Blocking` | `2` | Round brush sweeps flat color regions back to front over dimmed lines (`38%`–`62%`). |
| `Refining` | `3` | Blurred passes, film grain, and warm light refine the image (`62%`–`88%`). |
| `Done` | `4` | Finished picture crossfades cleanly into place (`88%`–`100%`). |

### `SketchToImageTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Accent` | `0` | Uses theme Accent color for pencil strokes, pen tip, stage glyph, and progress bar. |
| `Neutral` | `1` | Uses theme Foreground ink for monochrome pencil, glyph, and progress bar. |

## Related

- [Image generation](/arc/image-generation): Prompt-to-image gallery/workbench displaying live generated image frames.
- [Image compare](/arc/image-compare): Standalone interactive before/after image comparison slider.
- [Tool call](/arc/tool-call): Expandable tool invocation card for image tool calls inside agent threads.
- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Text shimmer](/arc/text-shimmer): Lightweight shimmering label for text-only generation states.

## Source

- `src/AwA.Arc.Special.Ai.Multimodal/Ai/SketchToImage.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
