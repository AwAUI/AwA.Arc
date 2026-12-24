---
title: "Scroll story"
summary: "A story told as the page scrolls: steps of text pass a reading line while a pinned stage beside them changes its picture to the current step."
---

<Demo name="Scroll story" />

## When to use

`ScrollStory` presents a sequential narrative walkthrough by pairing clickable chapter cards on the left with a live stage on the right. Selecting a chapter—or stepping forward and backward with **Previous** / **Next step**—updates the stage's eyebrow badge, step counter, metric readout, `Sparkline` trend, and progress bar:

- **"How it works" product sections.** Walk prospects through four stages (`01 · Capture` -> `02 · Model` -> `03 · Act` -> `04 · Scale`) with a matching live metric per step.
- **Interactive architecture or pipeline tours.** Pair each conceptual chapter with concrete telemetry (`Events / sec: 48,200`, `Query p95: 42 ms`, `Conversion lift: +28.4%`, `Uptime SLA: 99.99%`).
- **Guided storytelling where order matters.** Readers can jump directly to any chapter card or step sequentially through the stage controls.

## When not to use

- **Side-by-side comparison of equal features.** Use [Feature bento](/arc/feature-bento) or [Spotlight grid](/arc/spotlight-grid) when visitors should scan all items simultaneously rather than step through a sequence.
- **In-app multi-step user tasks.** Use [Stepper](/arc/stepper) or [Wizard](/arc/wizard) when the user is completing a form or setup flow rather than reading a narrative.
- **Long-form technical prose.** Use [Markdown](/arc/markdown) for continuous documentation articles without a paired visual stage.

## Usage

Install `AwAUI.Arc.Blocks.Marketing` and register Arc theme tokens and Marketing block controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc
@using AwA.Arc.Blocks

<div class="mx-auto max-w-5xl p-6">
    <ScrollStory Heading="From raw event to decisive action"
                 Subheading="Step through each chapter to watch the preview stage adapt."
                 Class="shadow-resting" />
</div>
```

### C#

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class PipelineStorySection : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-5xl p-6",
        Children =
        [
            new ScrollStory
            {
                Heading = "From raw event to decisive action",
                Subheading = "Step through each chapter to watch the pinned preview stage adapt.",
                Chapters =
                [
                    new ScrollStoryChapter("ingest", "01 · Capture", "Stream every product signal", "Normalize SDK events and billing updates in minutes.", "Events / sec", "48,200", [22, 28, 35, 42, 48]),
                    new ScrollStoryChapter("scale", "02 · Scale", "Deploy with deterministic audits", "Pin every transformation to Git and enforce workspace RBAC.", "Uptime SLA", "99.99%", [99.9, 99.95, 99.98, 99.99]),
                ],
                Class = "shadow-resting",
            },
        ],
    };
}
```

### Anatomy and two-column stage

- **Header bar**: Renders the `Layers` icon, `Heading`, and `Subheading`.
- **Chapter list (left column)**: Renders each `ScrollStoryChapter` as a clickable card with `Eyebrow`, `Title`, and `Body`. The active chapter highlights with an accent border and subtle surface tint while inactive chapters soften to `opacity-80`.
- **Preview stage (right column)**: Displays a `Badge` for the active chapter's `Eyebrow`, a `Step X of Y` counter, full title and body, a metric sub-panel (`MetricLabel`, `MetricValue`, `Sparkline`, and step progress bar), and **Previous** / **Next step** (`Restart` on the final step) navigation buttons.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes onto the rendered root element.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Chapter highlight switches, progress bar updates, and sparkline stage transitions follow `ArcThemeManager.MotionLevel`: **Full** plays standard transitions, **Reduced** minimizes spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Step progress is communicated both numerically (`Step 1 of 4`) and visually via the progress bar and `Eyebrow` badge.
- Keyboard users can **Tab** to the **Previous** and **Next step** / **Restart** buttons inside the stage and activate them with **Enter** or **Space**.
- Provide a descriptive `aria-label` via `Rest` if multiple `ScrollStory` sections appear on the same page.

## API reference

Public properties on `ScrollStory`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Heading` | `string` | `"From raw event to decisive action"` | Primary heading displayed in the block header bar. |
| `Subheading` | `string` | `"Step through each chapter to watch the pinned preview stage adapt."` | Secondary heading displayed beneath the primary heading. |
| `Chapters` | `IReadOnlyList<ScrollStoryChapter>?` | `null` | Custom chapter sequence; falls back to the 4 built-in chapters when null or empty. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ScrollStoryChapter` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for the chapter step. |
| `Eyebrow` | `string` | `—` | Short step prefix label (for example `01 · Capture`). |
| `Title` | `string` | `—` | Chapter heading rendered in both the chapter list and stage. |
| `Body` | `string` | `—` | Descriptive summary text explaining the chapter. |
| `MetricLabel` | `string` | `—` | Label for the stage telemetry readout (for example `Events / sec`). |
| `MetricValue` | `string` | `—` | Formatted metric value shown beside `MetricLabel`. |
| `SparkValues` | `double[]` | `—` | Numeric series plotted by the stage `Sparkline`. |

## Related

- [Spotlight grid](/arc/spotlight-grid): Feature cards lit by one soft light that follows the pointer or the keyboard focus across the grid, warming the faces and lighting the borders it passes.
- [Feature bento](/arc/feature-bento): A bento grid of features in cards of different sizes, each with a small live drawing that moves only while on screen.
- [Comparison table](/arc/comparison-table): An us versus them table with a pinned header, a highlighted column and a stacked phone view.
- [Zoom into UI](/arc/zoom-into-ui): A scroll section that flies smoothly into a live product dashboard from the whole workspace down to a single data point, with captions and callouts at every zoom level.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Features/ScrollStory.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
