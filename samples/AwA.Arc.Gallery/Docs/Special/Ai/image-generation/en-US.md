---
title: "Image generation"
summary: "A four-tile diffusion studio card where images resolve progressively through a 5-level pixel mosaic with per-tile progress rings, selection, expand-and-sweep upscaling, variations, and download."
---

<Demo name="Interactive 4-tile diffusion studio" />

## When to use

`ImageGeneration` is a complete text-to-image studio card. Users enter a prompt, pick a model chip and an aspect ratio chip, and watch four variations resolve side by side through a 5-level pixel mosaic (`4 → 8 → 16 → 32 → 64` columns) under a diagonal shimmer band before crossfading into crisp bitmaps—each with its own glass progress-ring pill. Selecting any finished tile enables **Upscale** (expanding the tile to fill the grid with a left-to-right `2×` crispness sweep), **Vary** (generating four new variations seeded from the pick), and **Download** (delivering the image and formatted PNG filename to the host).

- **In-product text-to-image creation**: marketing visuals, product shots, slide illustrations, and concept art directly inside an application workflow.
- **Multi-candidate exploration**: workflows where users compare four candidates at once, pick the strongest composition, and upscale or vary it.
- **Backend-free prototyping**: attach `ImageGenerationSimulation` with a custom or built-in `ImageGenerationPainter` to preview full diffusion curves and mosaic steps deterministically without network calls.

## When not to use

- **A single-image progressive canvas without prompt controls**: use [Image reveal](/arc/image-reveal) when you only need to reveal one generated image inside a feed or chat reply.
- **Full layer-based canvas editing, masks, and inpainting**: build a dedicated canvas editor over `DrawingSurface`.
- **Historical asset galleries**: `ImageGeneration` holds only the active four-tile batch; pair it with your own asset browser to persist past generations.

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

<ImageGeneration Prompt="A quiet mountain lake at golden hour"
                 SelectedAspectId="1:1"
                 Generator="@GenerateTileAsync"
                 Upscaler="@UpscaleTileAsync"
                 OnSelection="@HandleSelection"
                 OnDownload="@HandleDownload" />
```

### Programmatic C# usage

```csharp
@using AwA.Arc.Special.Ai

var studio = new ImageGeneration
{
    Models =
    [
        new ImageGenerationModel("flux-pro", "Flux 1.1 Pro", "Fast") { Mark = ArcIcons.Sparkles },
        new ImageGenerationModel("gpt-image", "GPT Image 1", "Photoreal") { Mark = ArcIcons.Palette },
    ],
    AspectRatios =
    [
        ImageGenerationAspect.FromSize("1:1", "1:1", 1024, 1024),
        ImageGenerationAspect.FromSize("4:5", "4:5", 896, 1120),
        ImageGenerationAspect.FromSize("16:9", "16:9", 1344, 756),
    ],
    Generator = async (request, context) =>
    {
        var job = await imageService.CreateAsync(
            request.Prompt,
            request.Model.Id,
            request.Aspect.EffectiveWidth,
            request.Aspect.EffectiveHeight,
            seedFrom: request.VariationOf?.Id,
            context.CancellationToken);

        await foreach (var step in job.ProgressAsync(context.CancellationToken))
        {
            context.ReportProgress(step.Fraction, step.Preview);
        }

        return new ImageGenerationImage(
            Id: job.Id,
            Prompt: request.Prompt,
            ModelName: request.Model.Name,
            AspectLabel: request.Aspect.Label,
            Seed: job.Seed,
            IsUpscaled: false)
        {
            Source = await job.DownloadBitmapAsync(context.CancellationToken),
            Description = request.Prompt,
            Width = request.Aspect.EffectiveWidth,
            Height = request.Aspect.EffectiveHeight,
        };
    },
    OnDownload = e => SavePngFile(e.FileName, e.Image.Source),
};
```

When `Generator` is `null` and `Simulation` is left at its default (`ImageGenerationSimulation.CreateDefault()`), the studio runs a deterministic OKLCH painter and diffusion curve completely offline; setting `Simulation = null` without a `Generator` keeps **Generate** disabled. Report progress values between `0` and `1` with an optional preview `Bitmap` so the 5-level mosaic resolves from real palette colors; throw an exception from `Generator` to mark an individual tile as failed and expose click-to-retry.

### Anatomy

1. **Prompt composer**: multiline prompt input (`min-height: 85 px`) supporting `Cmd/Ctrl + Enter` to trigger **Generate**.
2. **Controls row**: collapsing model chips (selected chip displays its full name; unselected chips collapse to `16 px` marks or monograms with tooltips and roving arrow navigation), aspect-ratio shape chips, and the width-locked **Generate** / **Stop** action button.
3. **2 × 2 mosaic grid**: capped at `420 px` maximum height and horizontally centered. Running tiles show a glass pill with progress ring and percentage; picked tiles display an accent ring and check badge; failed or stopped tiles show an alert or square badge with **Retry**.
4. **Footer**: crossfading status bar paired with **Upscale**, **Vary**, and **Download** (which briefly morphs to **Saved** for `1.6 s`).

## Examples

### Empty state & starter suggestions

Before the first batch runs, the quiet `2 × 2` placeholder grid centers clickable starter prompt pills (`Suggestions`). Selecting any aspect-ratio chip springs the empty grid smoothly to preview the framing before generating.

<Demo name="Empty state & starter suggestions" />

### Widescreen 16:9 aspect framing

Each `ImageGenerationAspect` displays a proportional `12 px` outline glyph and configures explicit pixel dimensions (such as `1344 × 756` for `16:9` or `896 × 1120` for `4:5`). Tall portrait batches automatically clamp grid height to `420 px` and center horizontally so the card stays compact.

<Demo name="Widescreen 16:9 aspect framing" />

### Motion compliance (Reduced & Off)

Below `420 px` card width, aspect chips wrap cleanly to a second row; below `520 px`, the footer stacks the status line above three equal-width action buttons. Under `ArcMotionLevel.Reduced`, stepped mosaic progression and progress rings remain informative while suppressing the diagonal shimmer sweep, hover zoom, and expand travel; under `ArcMotionLevel.Off`, all transitions snap immediately with zero active idle timers.

<Demo name="Motion compliance (Reduced & Off)" />

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`OnAspectChanged`, `OnDownload`, `OnDownloadRequested`, `OnGenerated`, `OnModelChanged`, `OnPromptChanged`, `OnReady`, `OnSelection`, `OnSelectionChanged`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

All retained `DrawingSurface` layers update on a single `UIClock` frame loop with zero per-frame DOM rebuilds and pause when off-screen or `IsPaused`:

| Change | `Full` | `Reduced` | `Off` |
| --- | --- | --- | --- |
| Mosaic resolution | Center-first `4 → 8 → 16 → 32 → 64` block mosaic driven by progress, then bitmap crossfade | Same stepped mosaic driven by progress | Same stepped mosaic |
| Diagonal shimmer | Soft light band sweeps diagonally (`1.6 s` cycle) while resolving | None | None |
| Hover & press | `1.02×` hover zoom and `0.985×` press scale on finished tiles | None | None |
| Upscale expand | Selected tile springs to full grid (`240 ms`, no bounce) with left-to-right `2×` crispness sweep | Expands immediately, no sweep | Immediate |
| Aspect reshape & chips | Grid and active model chip spring smoothly to measured size | Immediate | Immediate |
| Button & status crossfade | `100 ms` out / `160 ms` in (with `2 px` rise on status line) | Short crossfade | Immediate |

## Accessibility and keyboard

- Model chips and aspect-ratio chips act as radio groups with roving arrow-key navigation; collapsed model chips retain tooltips and accessible names.
- Every tile is a toggle button (`aria-checked`) reporting its tile number and `EffectiveDescription` (or `Generating`, `Failed`, or `Stopped`), while expanded upscales keep background tiles out of pointer and tab order.
- A polite live region (`aria-live="polite"`) announces batch starts, completion, failures, upscales, downloads, and simulated runs without relying on color alone.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Cmd+Enter` / `Ctrl+Enter` | Starts generation from the prompt textarea. |
| `Arrow` keys | Moves between model chips, aspect-ratio chips, or tiles in the `2 × 2` grid. |
| `Enter` / `Space` | Picks or unpicks the focused finished tile, or retries a failed/stopped tile. |
| `Escape` | Closes an expanded upscaled tile and returns to the `2 × 2` grid. |
| `Tab` / `Shift+Tab` | Moves across prompt, model group, aspect group, Generate/Stop, active grid tile, and Upscale/Vary/Download. |

## API reference

Public properties and callbacks on `ImageGeneration`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoGenerate` | `bool` | `false` | Automatically runs an initial batch on mount and picks tile `1` when finished if untouched. |
| `IsPaused` | `bool` | `false` | Freezes all animations and simulation ticks cleanly with zero active timers. |
| `Labels` | `ImageGenerationLabels` | `Default` | Complete localization table for buttons, tile states, footer status, and live announcements. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null (theme)` | Per-instance `Full` / `Reduced` / `Off` motion compliance override. |
| `Placeholder` | `string` | `"Describe the image you want"` | Prompt textarea placeholder text. |
| `Prompt` | `string?` | `null` | Initial or controlled prompt text; `null` starts with `Simulation.Prompt` when available. |
| `SelectedAspectId` | `string?` | `null` | Initial or controlled selected aspect-ratio id. |
| `SelectedModelId` | `string?` | `null` | Initial or controlled selected model id. |
| `Simulation` | `ImageGenerationSimulation?` | `CreateDefault()` | Built-in deterministic OKLCH painter and diffusion curve played when `Generator` is `null`. |
| `AspectRatios` | `IReadOnlyList<ImageGenerationAspect>?` | `1:1, 4:5, 16:9` | Available aspect ratios offered as shape chips. |
| `Models` | `IReadOnlyList<ImageGenerationModel>?` | `Simulation models` | Available models offered as chips; falls back to `Simulation.Models`. |
| `Suggestions` | `IReadOnlyList<string>?` | `3 built-in prompts` | Clickable starter prompt pills centered over the empty `2 × 2` placeholder grid. |
| `Generator` | `Func<ImageGenerationRequest, ImageGenerationContext, Task<ImageGenerationImage>>?` | `null` | External per-tile async generator invoked in parallel for Generate, Vary, and Retry. |
| `OnAspectChanged` | `Action<string>?` | `null` | Invoked when the user selects an aspect-ratio chip. |
| `OnDownload` | `Action<ImageGenerationDownloadEventArgs>?` | `null` | Invoked when the user clicks Download with tile index and generated PNG filename. |
| `OnDownloadRequested` | `Action<ImageGenerationImage>?` | `null` | Invoked when the user clicks Download with the selected `ImageGenerationImage`. |
| `OnGenerated` | `Action<ImageGenerationImage>?` | `null` | Invoked when a batch completes with the first finished image. |
| `OnModelChanged` | `Action<string>?` | `null` | Invoked when the user selects a model chip. |
| `OnPromptChanged` | `Action<string>?` | `null` | Invoked when the user edits or picks a prompt. |
| `OnReady` | `Action<ImageGeneration>?` | `null` | Invoked on mount with this component instance. |
| `OnSelection` | `Action<ImageGenerationSelectionChangedEventArgs>?` | `null` | Invoked on every selection change including clearing selection (`Index == -1`, `Image == null`). |
| `OnSelectionChanged` | `Action<ImageGenerationImage>?` | `null` | Invoked when the user selects a finished tile or after an upscale completes. |
| `Upscaler` | `Func<ImageGenerationImage, ImageGenerationContext, Task<ImageGenerationImage>>?` | `null` | External async upscaler invoked when the user clicks Upscale on the selected image. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `Read-only` | Read-only build counter (remains constant across animation frames). |
| `CanGenerate` | `bool` | `Read-only` | Read-only flag indicating whether `Generator` or `Simulation` is available. |
| `CurrentPrompt` | `string` | `Read-only` | Read-only current prompt text in the editor. |
| `EffectiveAspect` | `ImageGenerationAspect` | `Read-only` | Read-only currently selected aspect ratio option. |
| `EffectiveAspects` | `IReadOnlyList<ImageGenerationAspect>` | `Read-only` | Read-only resolved list of aspect ratio options. |
| `EffectiveLabels` | `ImageGenerationLabels` | `Read-only` | Read-only resolved localization labels table. |
| `EffectiveModel` | `ImageGenerationModel` | `Read-only` | Read-only currently selected model option. |
| `EffectiveModels` | `IReadOnlyList<ImageGenerationModel>` | `Read-only` | Read-only resolved list of model options. |
| `EffectiveSuggestions` | `IReadOnlyList<string>` | `Read-only` | Read-only resolved list of starter prompt suggestions. |
| `IsExpanded` | `bool` | `Read-only` | Read-only flag indicating whether an upscaled tile fills the grid. |
| `IsGenerating` | `bool` | `Read-only` | Read-only flag indicating whether a batch or tile retry is running. |
| `IsLoopActive` | `bool` | `Read-only` | Read-only flag indicating whether the `UIClock` loop is active. |
| `IsSaved` | `bool` | `Read-only` | Read-only flag active during the `1.6 s` `"Saved"` confirmation after Download. |
| `IsUpscaling` | `bool` | `Read-only` | Read-only flag indicating whether an upscale pass is active. |
| `LastAnnouncement` | `string` | `Read-only` | Read-only most recent live-region announcement text. |
| `SelectedImage` | `ImageGenerationImage?` | `Read-only` | Read-only currently selected (or upscaled) `ImageGenerationImage`. |
| `SelectedIndex` | `int` | `Read-only` | Read-only index (`0..3`) of the selected tile, or `-1` when none is selected. |
| `StatusText` | `string` | `Read-only` | Read-only current composed footer status text. |
| `UsesSimulation` | `bool` | `Read-only` | Read-only flag indicating whether built-in simulation handles generation. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full stepped mosaic, diagonal shimmer, hover zoom, and bounce-free expand springs. |
| `Reduced` | `1` | Reduced motion: stepped mosaic and crossfades without shimmer, zoom, or expand travel. |
| `Off` | `2` | Motion disabled: stepped progress updates and instant layout/state transitions. |

### `ImageGenerationAspect` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the aspect ratio option (`"1:1"`, `"16:9"`). |
| `Label` | `string` | `—` | Short ratio label displayed inside the chip. |
| `Ratio` | `float` | `—` | Width-over-height ratio driving grid aspect framing. |
| `Width` | `int` | `—` | Explicit pixel width returned by generations; `<= 0` derives from `Ratio`. |
| `Height` | `int` | `—` | Explicit pixel height returned by generations; `<= 0` derives from `Ratio`. |
| `EffectiveWidth` | `int` | `—` | Resolved output pixel width. |
| `EffectiveHeight` | `int` | `—` | Resolved output pixel height. |
| `HeightOverWidth` | `double` | `—` | Height divided by width used by the grid layout engine. |

### `ImageGenerationContext` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `CancellationToken` | `CancellationToken` | `—` | Cancelled when the user presses Stop, closes an expanded image, or starts a new batch. |

### `ImageGenerationDownloadEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Image` | `ImageGenerationImage` | `—` | Selected (or upscaled) image payload being downloaded. |
| `Index` | `int` | `—` | Tile index (`0..3`) of the downloaded image. |
| `FileName` | `string` | `—` | Suggested sanitized PNG filename built from prompt, index, and dimensions. |

### `ImageGenerationImage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for the generated image. |
| `Prompt` | `string` | `—` | Trimmed prompt text used to generate this image. |
| `ModelName` | `string` | `—` | Name of the model that produced the image. |
| `AspectLabel` | `string` | `—` | Aspect label (`"1:1"`, `"16:9"`) associated with the image. |
| `Seed` | `int` | `—` | Generation seed associated with the image. |
| `IsUpscaled` | `bool` | `—` | Whether this image has already passed through `Upscaler`. |
| `Source` | `Bitmap?` | `—` | Rasterized bitmap drawn cover-cropped inside the tile. |
| `Description` | `string?` | `—` | Accessible image description announced on the tile; defaults to `Prompt`. |
| `Width` | `int` | `—` | Pixel width of the generated image. |
| `Height` | `int` | `—` | Pixel height of the generated image. |
| `EffectiveDescription` | `string` | `—` | Resolved accessible description (`Description` or `Prompt`). |

### `ImageGenerationLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Placeholder` | `string` | `—` | Default prompt textarea placeholder. |
| `Prompt` | `string` | `—` | Accessible name of the prompt textarea. |
| `Models` | `string` | `—` | Accessible name of the model chip radio group. |
| `AspectRatios` | `string` | `—` | Accessible name of the aspect-ratio chip radio group. |
| `Generate` | `string` | `—` | Label for the Generate button when idle. |
| `Stop` | `string` | `—` | Label for the Generate button while a batch is active. |
| `Upscale` | `string` | `—` | Label for the Upscale footer button. |
| `Upscaling` | `string` | `—` | Label for the Upscale button while an upscale pass runs. |
| `Upscaled` | `string` | `—` | Label for the Upscale button once the selected image is upscaled. |
| `Vary` | `string` | `—` | Label for the Vary footer button. |
| `Download` | `string` | `—` | Label for the Download footer button. |
| `Saved` | `string` | `—` | Temporary label displayed for `1.6 s` after Download is clicked. |
| `Close` | `string` | `—` | Accessible name of the close button on an expanded upscaled tile. |
| `Suggestions` | `string` | `—` | Heading shown above starter suggestion pills in the empty grid. |
| `Failed` | `string` | `—` | Status label drawn on a failed tile. |
| `Stopped` | `string` | `—` | Status label drawn on a stopped tile. |
| `Retry` | `string` | `—` | Action hint drawn beneath Failed or Stopped tiles. |
| `Simulated` | `string` | `—` | Suffix appended to announcements during built-in simulation runs. |
| `Image` | `Func<int, string, string>` | `—` | Formats a finished tile's accessible name from tile number and description. |
| `ImageRunning` | `Func<int, string>` | `—` | Formats a running tile's accessible name from tile number. |

### `ImageGenerationModel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model option. |
| `Name` | `string` | `—` | Display name shown when selected and in tooltips when collapsed. |
| `Detail` | `string?` | `—` | Optional short descriptor such as speed or style tier. |
| `Mark` | `SvgDocument?` | `—` | Optional `16 px` SVG mark (`24 × 24` stroked); `null` draws a first-letter monogram. |

### `ImageGenerationRequest` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Prompt` | `string` | `—` | Trimmed prompt text submitted by the user. |
| `Model` | `ImageGenerationModel` | `—` | Currently selected `ImageGenerationModel`. |
| `Aspect` | `ImageGenerationAspect` | `—` | Currently selected `ImageGenerationAspect`. |
| `Index` | `int` | `—` | Zero-based tile index (`0..3`) within the batch. |
| `VariationOf` | `ImageGenerationImage?` | `—` | Reference image when invoked via **Vary**, or `null` for **Generate**. |

### `ImageGenerationSelectionChangedEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Image` | `ImageGenerationImage?` | `—` | Selected (or upscaled) image, or `null` when selection is cleared. |
| `Index` | `int` | `—` | Selected tile index (`0..3`), or `-1` when cleared. |

### `ImageGenerationSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Prompt` | `string?` | `—` | Initial prompt used when `Prompt` is `null`. |
| `Models` | `IReadOnlyList<ImageGenerationModel>?` | `—` | Default model chips offered when `Models` is `null`. |
| `Suggestions` | `IReadOnlyList<string>?` | `—` | Default starter prompt suggestions when `Suggestions` is `null`. |
| `Painter` | `ImageGenerationPainter?` | `—` | Procedural BGRA painter delegate; `null` produces metadata-only images without bitmaps. |

## Related

- [Image reveal](/arc/image-reveal): Standalone progressive blur-to-sharp canvas for a single generated image.
- [Context window](/arc/context-window): 200-cell budget breakdown of a session's context window.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent status](/arc/agent-status): Compact live agent activity status pill.

## Source

- `src/AwA.Arc.Special.Ai.Multimodal/Ai/ImageGeneration.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
