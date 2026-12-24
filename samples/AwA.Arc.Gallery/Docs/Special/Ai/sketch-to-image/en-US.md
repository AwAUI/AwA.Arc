---
title: "Sketch to image"
summary: "Live rough-sketch-to-rendered-image transformation card."
---

<Demo name="Overview" />

## When to use

`SketchToImage` — Live rough-sketch-to-rendered-image transformation card.

- Use when you need live rough-sketch-to-rendered-image transformation card.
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

### Controlled stages & progress

Bind Status (Idle, Sketching, Blocking, Refining, Done) or Progress (0..1) to mirror a live generation pipeline. Each stage paints smoothly to its end and holds with a shimmering label until the next stage arrives; moving backward fades gently to blank paper in 520 ms before repainting.

<Demo name="Controlled stages & progress" />

### Before / after compare & freehand sketch

Pass CompareSplit (0..1) to turn the canvas into a draggable wireframe-vs-render split curtain, or enable AllowFreehandSketch to draw custom vector ink strokes directly onto the paper.

<Demo name="Before / after compare & freehand sketch" />

### Sizes, neutral tone & motion levels

Small (340 px) and narrow cards (< 400 px) automatically drop Replay to an icon-only pill. Neutral tone draws pencil lines, stage glyph, and progress bar in Foreground ink. Under Reduced motion, stage transitions crossfade cleanly in 160 ms without stroke motion.

<Demo name="Sizes, neutral tone & motion levels" />

## Anatomy and states

Use SketchToImage to preview image generation pipelines with calm, legible artist pacing instead of generic spinners. Bind Status to real backend job phases so the canvas naturally holds with a shimmering label while waiting for the next phase, and supply a custom Image Bitmap once your real render finishes.

`SketchToImage` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Variants and sizes

- **`ControlSize`**: `Small`, `Medium`, `Large`

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- An image generation visual that paints the way an artist does: pencil lines sketch the scene stroke by stroke with a pen tip that lifts and travels between strokes, a round brush sweeps flat color blocks in region by region from back to front, two soft blurred detail passes, a luminous diffusion scan sweep, static film grain, and warm light refine it, and it resolves into the finished picture.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-atomic`, `aria-hidden`, `aria-label`, `aria-live`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Under the canvas, a hairline progress bar, crossfading & shimmering stage label with icon, one-line prompt, fixed-width tabular percent, and Replay button keep layout rock-steady.
- **Performance**: Live rough-sketch-to-rendered-image transformation card.
- **Performance**: Powered by retained DrawingSurfaces and a single UIClock loop with zero per-frame DOM rebuilds (BuildCount strictly constant across frames), zero idle timers once settled/paused/unmounted, and 0 B steady-state per-frame allocations.
- **Performance**: Bind Status to real backend job phases so the canvas naturally holds with a shimmering label while waiting for the next phase, and supply a custom Image Bitmap once your real render finishes.

## API reference

Public properties and callbacks on `SketchToImage`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowFreehandSketch` | `bool` | `false` | Allows dragging on the canvas to sketch freehand vector ink strokes. |
| `AutoPlay` | `bool` | `true` | Backward-compatible autoplay flag; setting pauses automatic playback. |
| `CanvasHeight` | `float` | `329` | Optional explicit canvas height override in px (defaults to exact 3:2 ratio of CanvasWidth). |
| `CanvasWidth` | `float` | `494` | Optional explicit canvas width override in px (defaults to responsive 3:2 within Size max width). |
| `CompareSplit` | `double?` | `null` | When set in [0, 1], displays a draggable before (wireframe sketch) / after (finished render) split curtain. |
| `Duration` | `TimeSpan` | `9 s` | Duration of one full 0 → 1 artist pass. |
| `Image` | `Bitmap?` | `null` | Optional finished Bitmap stretched uniform-to-fill over the canvas, overriding Scene.Image. |
| `InteractiveScrub` | `bool` | `true` | Allows clicking or dragging the progress bar to scrub the timeline directly. |
| `IsLooping` | `bool` | `true` | When it plays on its own, holds the picture for two seconds, fades back to blank paper and paints again. |
| `IsPaused` | `bool` | `false` | Freezes playback on the current frame and resumes cleanly without jumping. |
| `Labels` | `SketchToImageLabels` | `Default` | Localizable stage labels, Replay/Progress names, percent formatter, and screen-reader announcements. |
| `Loop` | `bool` | `true` | Backward-compatible alias for IsLooping. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion override (Full, Reduced, Off). |
| `Progress` | `double?` | `null` | Explicit target progress in [0, 1] overriding Status stage ends (0.38 / 0.62 / 0.88 / 1.0). |
| `Prompt` | `string?` | `AlpinePrompt` | One-line muted prompt beneath the stage label with full-text tooltip; null or empty hides it. |
| `Scene` | `SketchToImageScene?` | `Alpine` | 600 × 400 vector lines, color-blocking regions, warm light position, and optional finished Bitmap. Set null explicitly for blank paper. |
| `ShowsPlayToggle` | `bool` | `false` | Shows an optional Play/Pause toggle button beside Replay. |
| `ShowsReplay` | `bool` | `true` | Shows the Replay pill button (drops to icon-only below 400 px or in Small size). |
| `Size` | `ControlSize` | `Medium` | Caps max card width (Small 340 px, Medium 520 px, Large 720 px) and scales pencil weight (1.25 / 1.5 / 1.75 px). |
| `Status` | `SketchToImageStatus?` | `null` | Controlled generation stage (Idle, Sketching, Blocking, Refining, Done); null plays the full pass and loops. |
| `Tone` | `SketchToImageTone` | `Accent` | Color of pencil strokes, pen tip, brush outline, stage glyph, and progress line (Accent or Neutral foreground). |
| `OnCompareSplitChanged` | `Action<double>?` | `null` | Invoked when the user drags the before/after compare divider. |
| `OnCompleted` | `Action?` | `null` | Invoked each time the finished picture is fully revealed. |
| `OnReady` | `Action<SketchToImage>?` | `null` | Invoked when the component mounts so callers can inspect or drive it programmatically. |
| `OnReplay` | `Action?` | `null` | Invoked when Replay is pressed or Replay is called. |
| `OnStageChanged` | `Action<SketchToImageStatus>?` | `null` | Invoked once each time the stage on screen changes, never per frame. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root card. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `AnnouncementHistory` | `IReadOnlyList<string>` | `not extracted` | Read-only announcement history state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Number of times Build has executed (strictly constant across animation frames). |
| `CanvasFade` | `double` | `not extracted` | Read-only canvas fade state exposed by the component. |
| `FreehandStrokeCount` | `int` | `not extracted` | Read-only freehand stroke count state exposed by the component. |
| `IsBusy` | `bool` | `not extracted` | Read-only is busy state exposed by the component. |
| `IsCompact` | `bool` | `not extracted` | Read-only is compact state exposed by the component. |
| `IsEmpty` | `bool` | `not extracted` | Read-only is empty state exposed by the component. |
| `IsLoopActive` | `bool` | `not extracted` | Read-only is loop active state exposed by the component. |
| `IsStageShimmering` | `bool` | `not extracted` | Read-only is stage shimmering state exposed by the component. |
| `LastAnnouncement` | `string?` | `not extracted` | Read-only last announcement state exposed by the component. |
| `PercentText` | `string` | `not extracted` | Read-only percent text state exposed by the component. |
| `Position` | `double` | `not extracted` | Read-only position state exposed by the component. |
| `Stage` | `SketchToImageStatus` | `not extracted` | Read-only stage state exposed by the component. |
| `StageText` | `string` | `not extracted` | Read-only stage text state exposed by the component. |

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

### `SketchToImageLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Idle` | `string` | `—` | The stage label before anything has started. |
| `Sketching` | `string` | `—` | The stage label while pencil strokes sketch the scene. |
| `Blocking` | `string` | `—` | The stage label while the brush blocks in color. |
| `Refining` | `string` | `—` | The stage label while detail, grain and light refine the picture. |
| `Done` | `string` | `—` | The stage label once the picture is finished. |
| `Replay` | `string` | `—` | The Replay button's text (hidden at the small size and below 400 px, where only its icon shows). |
| `ReplayName` | `string` | `—` | The Replay button's accessible name. |
| `PlayName` | `string` | `—` | The Play toggle button's accessible name when paused. |
| `PauseName` | `string` | `—` | The Pause toggle button's accessible name when playing. |
| `Progress` | `string` | `—` | The progress line's accessible name. |
| `Percent` | `Func<int, string>` | `—` | The percent beside the progress line, from 0 to 100. |
| `CanvasName` | `Func<string, string, string>` | `—` | The canvas's accessible name while it paints, from the stage label and the scene's description ("Sketching: …"). |
| `StageAnnouncement` | `Func<string, string>` | `—` | What the status region says when a controlled stage begins, from its label. |
| `LoopingAnnouncement` | `string` | `—` | What the status region says once when the card loops on its own. |

### `SketchToImageRegion` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Shapes` | `IReadOnlyList<SketchToImageShape>` | `—` | The shapes, drawn in order. |
| `Brush` | `Rect` | `—` | The rectangle the round brush sweeps back and forth through, on the canvas. Cover every visible part of the shapes. |
| `Tip` | `Color?` | `—` | The color of the brush tip; null uses the first shape's flat color. |

### `SketchToImageScene` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Alt` | `string` | `—` | Describes the picture; it names the canvas for assistive technology. |
| `Lines` | `IReadOnlyList<string>` | `—` | The pencil strokes as SVG path data, drawn in this order. Each should be one open or closed figure. |
| `Regions` | `IReadOnlyList<SketchToImageRegion>` | `—` | The regions the brush blocks in, back to front. |
| `Light` | `Point?` | `—` | Where the warm light of the refining pass comes from, on the canvas; null puts it at the upper right. |
| `Image` | `Bitmap?` | `—` | The finished picture, stretched (uniform-to-fill) to cover the canvas. Null paints the regions' Finish brushes instead. |

### `SketchToImageStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Blank paper: nothing has started (a queued request). |
| `Sketching` | `1` | Pencil strokes sketch the scene, a pen tip travelling between them. |
| `Blocking` | `2` | A round brush blocks in flat colors region by region, back to front, over the dimmed sketch. |
| `Refining` | `3` | Soft detail passes, film grain and warm light refine the picture. |
| `Done` | `4` | The finished picture. |

### `SketchToImageTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Accent` | `0` | The accent color. |
| `Neutral` | `1` | The foreground color. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Multimodal/Ai/SketchToImage.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
