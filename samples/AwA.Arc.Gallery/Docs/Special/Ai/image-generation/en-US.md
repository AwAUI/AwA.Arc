---
title: "Image generation"
summary: "Diffusion denoising progress preview and prompt bar."
---

<Demo name="Interactive 4-tile diffusion studio" />

## When to use

`ImageGeneration` — Diffusion denoising progress preview and prompt bar.

- Use when you need diffusion denoising progress preview and prompt bar.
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

### Empty state & starter suggestions

Before the first batch runs, the quiet 2×2 coarse placeholder grid centers curated prompt suggestion pills. Choosing any aspect ratio chip springs the empty grid smoothly to preview the framing.

<Demo name="Empty state & starter suggestions" />

### Widescreen 16:9 aspect framing

Aspect ratio chips show a proportional 12 px shape glyph and configure pixel dimensions (1344×756 for 16:9). Tall grids cap height at 420 px and stay horizontally centered.

<Demo name="Widescreen 16:9 aspect framing" />

### Motion compliance (Reduced & Off)

Reduced preserves the informative stepped mosaic progression and ring telemetry while suppressing the continuous diagonal shimmer and hover/press scaling. Off switches immediately with zero active timers once settled.

<Demo name="Motion compliance (Reduced & Off)" />

## Anatomy and states

Use ImageGeneration for interactive multi-variation diffusion workflows. Wire Generator and Upscaler to real image APIs while keeping the 5-level pixel mosaic, expand-and-sweep upscaling, and zero-rebuild DrawingSurface rendering out of the box.

`ImageGeneration` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Selected**: marks the active item with semantic accent/foreground tokens and keyboard focus tracking.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- AI image generation studio card ported 1:1 from official `AwA.Arc.ImageGeneration` onto retained DrawingSurfaces driven by UIClock with zero per-frame DOM rebuilds: prompt composer (`min-height: 85px`, Cmd/Ctrl+Enter to generate), collapsing model chips with SVG mark or monogram and roving arrow-key navigation, aspect-ratio shape chips, width-locked stacked `Generate/Stop` button, a 2 × 2 retained mosaic grid (5-level true-average pixel mosaic, center-first coarse fade-in, diagonal stepped shimmer, progress ring pill, 1.02× hover zoom, 0.985× press scale, bounce-free 240 ms expand spring, and left-to-right 2× upscale crispness sweep), empty-grid prompt suggestions, and a crossfading footer with `Upscale`, `Vary`, and `Download`.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Use ImageGeneration for interactive multi-variation diffusion workflows.
- **ARIA attributes**: `aria-checked`, `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: AI image generation studio card ported 1:1 from official `AwA.Arc.ImageGeneration` onto retained DrawingSurfaces driven by UIClock with zero per-frame DOM rebuilds: prompt composer (`min-height: 85px`, Cmd/Ctrl+Enter to generate), collapsing model chips with SVG mark or monogram and roving arrow-key navigation, aspect-ratio shape chips, width-locked stacked `Generate/Stop` button, a 2 × 2 retained mosaic grid (5-level true-average pixel mosaic, center-first coarse fade-in, diagonal stepped shimmer, progress ring pill, 1.02× hover zoom, 0.985× press scale, bounce-free 240 ms expand spring, and left-to-right 2× upscale crispness sweep), empty-grid prompt suggestions, and a crossfading footer with `Upscale`, `Vary`, and `Download`.
- **Performance**: Wire Generator and Upscaler to real image APIs while keeping the 5-level pixel mosaic, expand-and-sweep upscaling, and zero-rebuild DrawingSurface rendering out of the box.

## API reference

Public properties and callbacks on `ImageGeneration`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoGenerate` | `bool` | `false` | Automatically runs an initial batch on mount and picks Image 1 when finished if untouched. |
| `IsPaused` | `bool` | `false` | Freezes all animations and simulation ticks cleanly with zero active timers. |
| `Labels` | `ImageGenerationLabels` | `Default` | Complete localization table for buttons, tile states, footer status, and live announcements. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance. |
| `Placeholder` | `string` | `"Describe the image you want"` | Prompt textarea placeholder; defaults to Placeholder. |
| `Prompt` | `string?` | `null` | Initial or controlled prompt text. When , starts with the simulation's prompt if any. |
| `SelectedAspectId` | `string?` | `null` | Initial or controlled selected aspect ratio id. |
| `SelectedModelId` | `string?` | `null` | Initial or controlled selected model id. |
| `Simulation` | `ImageGenerationSimulation?` | `CreateDefault()` | Built-in deterministic OKLCH painter & diffusion curve played when Generator is null. |
| `AspectRatios` | `IReadOnlyList<ImageGenerationAspect>?` | `null` | Available aspect ratios offered as chips; defaults to 1:1, 4:5, and 16:9. |
| `Models` | `IReadOnlyList<ImageGenerationModel>?` | `null` | Available models offered as chips; falls back to the simulation's models. |
| `Suggestions` | `IReadOnlyList<string>?` | `3 built-in prompts` | Clickable starter prompt pills centered over the empty 2×2 placeholder grid. |
| `Generator` | `Func<ImageGenerationRequest, ImageGenerationContext, Task<ImageGenerationImage>>?` | `null` | External per-tile image generator called once per tile in parallel for Generate, Vary, and Retry. Report progress through ImageGenerationContext; throw to mark the tile failed. |
| `OnAspectChanged` | `Action<string>?` | `null` | Invoked when the user selects an aspect ratio chip. |
| `OnDownload` | `Action<ImageGenerationDownloadEventArgs>?` | `null` | Invoked when the user clicks Download with the tile index and generated PNG file name. |
| `OnDownloadRequested` | `Action<ImageGenerationImage>?` | `null` | Invoked when the user clicks Download. |
| `OnGenerated` | `Action<ImageGenerationImage>?` | `null` | Invoked when a batch completes (or a tile finishes in a batch) with the first finished image. |
| `OnModelChanged` | `Action<string>?` | `null` | Invoked when the user selects a model chip. |
| `OnPromptChanged` | `Action<string>?` | `null` | Invoked when the user edits or picks a prompt. |
| `OnReady` | `Action<ImageGeneration>?` | `null` | Invoked on mount with this component instance. |
| `OnSelection` | `Action<ImageGenerationSelectionChangedEventArgs>?` | `null` | Invoked on every selection change including clearing selection (`Index == -1`, `Image == null`). |
| `OnSelectionChanged` | `Action<ImageGenerationImage>?` | `null` | Invoked when the user selects a finished tile (or after an upscale completes on the selected tile). |
| `Upscaler` | `Func<ImageGenerationImage, ImageGenerationContext, Task<ImageGenerationImage>>?` | `null` | External upscaler invoked when the user clicks Upscale on the selected image. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `CanGenerate` | `bool` | `not extracted` | Read-only can generate state exposed by the component. |
| `CurrentPrompt` | `string` | `not extracted` | Read-only current prompt state exposed by the component. |
| `EffectiveAspect` | `ImageGenerationAspect` | `not extracted` | Read-only effective aspect state exposed by the component. |
| `EffectiveAspects` | `IReadOnlyList<ImageGenerationAspect>` | `not extracted` | Read-only effective aspects state exposed by the component. |
| `EffectiveLabels` | `ImageGenerationLabels` | `not extracted` | Read-only effective labels state exposed by the component. |
| `EffectiveModel` | `ImageGenerationModel` | `not extracted` | Read-only effective model state exposed by the component. |
| `EffectiveModels` | `IReadOnlyList<ImageGenerationModel>` | `not extracted` | Read-only effective models state exposed by the component. |
| `EffectiveSuggestions` | `IReadOnlyList<string>` | `not extracted` | Read-only effective suggestions state exposed by the component. |
| `IsExpanded` | `bool` | `not extracted` | Read-only is expanded state exposed by the component. |
| `IsGenerating` | `bool` | `not extracted` | Read-only is generating state exposed by the component. |
| `IsLoopActive` | `bool` | `not extracted` | Read-only is loop active state exposed by the component. |
| `IsSaved` | `bool` | `not extracted` | Read-only is saved state exposed by the component. |
| `IsUpscaling` | `bool` | `not extracted` | Read-only is upscaling state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | Read-only last announcement state exposed by the component. |
| `SelectedImage` | `ImageGenerationImage?` | `not extracted` | Read-only selected image state exposed by the component. |
| `SelectedIndex` | `int` | `not extracted` | Read-only selected index state exposed by the component. |
| `StatusText` | `string` | `not extracted` | Read-only status text state exposed by the component. |
| `UsesSimulation` | `bool` | `not extracted` | Read-only uses simulation state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ImageGenerationAspect` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Ratio` | `float` | `—` | Numeric value supplied by the consuming application. |
| `Width` | `int` | `—` | Explicit pixel width a generation returns. When 0 or less, derived from Ratio. |
| `Height` | `int` | `—` | Explicit pixel height a generation returns. When 0 or less, derived from Ratio. |
| `EffectiveWidth` | `int` | `—` | Numeric value supplied by the consuming application. |
| `EffectiveHeight` | `int` | `—` | Numeric value supplied by the consuming application. |
| `HeightOverWidth` | `double` | `—` | Height divided by width (matches official `AwA.Arc.ImageGenerationGrid` ratio convention). |

### `ImageGenerationContext` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `CancellationToken` | `CancellationToken` | `—` | Cancelled when the user presses Stop, closes the expanded image, or starts a new batch. |

### `ImageGenerationDownloadEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Image` | `ImageGenerationImage` | `—` | Structured data supplied by the consuming application. |
| `Index` | `int` | `—` | The tile index, 0 to 3. |
| `FileName` | `string` | `—` | Text data supplied by the consuming application. |

### `ImageGenerationImage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Prompt` | `string` | `—` | The trimmed prompt text. |
| `ModelName` | `string` | `—` | Text data supplied by the consuming application. |
| `AspectLabel` | `string` | `—` | Text data supplied by the consuming application. |
| `Seed` | `int` | `—` | Numeric value supplied by the consuming application. |
| `IsUpscaled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Source` | `Bitmap?` | `—` | The rasterized bitmap drawn cropped-to-cover inside the tile (optional for custom metadata-only images). |
| `Description` | `string?` | `—` | Accessible description of what the image depicts; defaults to Prompt. |
| `Width` | `int` | `—` | Explicit pixel width a generation returns. When 0 or less, derived from Ratio. |
| `Height` | `int` | `—` | Explicit pixel height a generation returns. When 0 or less, derived from Ratio. |
| `EffectiveDescription` | `string` | `—` | Text data supplied by the consuming application. |

### `ImageGenerationLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Placeholder` | `string` | `—` | The prompt field's placeholder. |
| `Prompt` | `string` | `—` | The prompt field's accessible name. |
| `Models` | `string` | `—` | The accessible name of the model chips. |
| `AspectRatios` | `string` | `—` | The accessible name of the aspect chips. |
| `Generate` | `string` | `—` | The Generate button. |
| `Stop` | `string` | `—` | The Generate button while images are being made. |
| `Upscale` | `string` | `—` | The Upscale button. |
| `Upscaling` | `string` | `—` | The Upscale button while the image is upscaled. |
| `Upscaled` | `string` | `—` | The Upscale button once the image is upscaled. |
| `Vary` | `string` | `—` | The Vary button. |
| `Download` | `string` | `—` | The Download button. |
| `Saved` | `string` | `—` | The Download button for a moment after a download. |
| `Close` | `string` | `—` | The button that closes the expanded image. |
| `Suggestions` | `string` | `—` | The line above the suggestions in the empty grid. |
| `Failed` | `string` | `—` | A tile that failed. |
| `Stopped` | `string` | `—` | A tile that was stopped. |
| `Retry` | `string` | `—` | The hint under a failed or stopped tile (pressing it tries again). |
| `Simulated` | `string` | `—` | Added to announcements while the built-in simulation makes the images. |
| `Image` | `Func<int, string, string>` | `—` | A finished tile's name, from its number and the image's description. |
| `ImageRunning` | `Func<int, string>` | `—` | A running tile's name, from its number. |

### `ImageGenerationModel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Detail` | `string?` | `—` | Text data supplied by the consuming application. |
| `Mark` | `SvgDocument?` | `—` | Optional 16 px SVG mark (24 × 24 stroked glyph). When , the chip draws the first letter of Name as a monogram. |

### `ImageGenerationRequest` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Prompt` | `string` | `—` | The trimmed prompt text. |
| `Model` | `ImageGenerationModel` | `—` | The selected model. |
| `Aspect` | `ImageGenerationAspect` | `—` | The selected aspect ratio. |
| `Index` | `int` | `—` | The tile index, 0 to 3. |
| `VariationOf` | `ImageGenerationImage?` | `—` | The reference image Vary started from, or for Generate. |

### `ImageGenerationSelectionChangedEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Image` | `ImageGenerationImage?` | `—` | Structured data supplied by the consuming application. |
| `Index` | `int` | `—` | The tile index, 0 to 3. |

### `ImageGenerationSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Prompt` | `string?` | `—` | The prompt the card starts with while its own Prompt is null. |
| `Models` | `IReadOnlyList<ImageGenerationModel>?` | `—` | The models on offer (the card's own Models take precedence). |
| `Suggestions` | `IReadOnlyList<string>?` | `—` | The suggestions offered in the empty grid (the card's own Suggestions take precedence). |
| `Painter` | `ImageGenerationPainter?` | `—` | Paints the pictures; null produces images without a bitmap preview. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Multimodal/Ai/ImageGeneration.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
