---
title: "Zoom into UI"
summary: "A scroll section that flies smoothly into a live product dashboard from the whole workspace down to a single data point, with captions and callouts at every zoom level."
---

<Demo name="Zoom into UI" />

## When to use

`ZoomIntoUi` lets visitors inspect a live nested product hierarchy across four magnification depths without jumping between disconnected screenshots. Using either the depth pill buttons or the synchronized zoom `Slider`, readers step from the full workspace shell down to a specific customer expansion event while the active layer highlights and updates its caption banner:

- **Product feature deep-dives.** Guide prospects sequentially from `Workspace` (`1.0×`), to `Dashboard` (`1.6×`), to `Metric` (`2.4×`), and down to `Data Point` (`3.5×`) inside a single continuous frame.
- **Launch page showcases.** Replace multiple static screenshots with an interactive vector hierarchy containing live KPI tiles, a `Sparkline`, and a highlighted data callout.
- **Narrative hierarchy demos.** Show how high-level workspace KPIs (`Net Retention: 124%`, `Active Orgs: 1,482`, `Churn Rate: 0.8%`) connect directly to individual revenue events (`Oct 18 · Acme Corp (+42 seats)`, `+$3,780/mo`).

## When not to use

- **Several unrelated product screens.** Use [Scroll story](/arc/scroll-story) or [Carousel](/arc/carousel) when each step presents a completely separate view rather than nested magnification depths.
- **Peeling a UI apart into isometric layers.** Use [Exploded view](/arc/exploded-view) when inspecting structural z-axis layers side by side.
- **Features meant to be compared equally side by side.** Use [Feature bento](/arc/feature-bento) or [Spotlight grid](/arc/spotlight-grid).
- **Dense data entry inside the preview.** The nested frames are designed for guided inspection rather than interactive forms.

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
    <ZoomIntoUi Heading="Zoom into every layer of the product"
                Subheading="Move from the whole workspace down to a single revenue event."
                Class="shadow-resting" />
</div>
```

### C#

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class ProductZoomTour : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-5xl p-6",
        Children =
        [
            new ZoomIntoUi
            {
                Heading = "From full workspace to single signal",
                Subheading = "Step through each magnification level to isolate the breakout revenue event.",
                Class = "shadow-resting",
            },
        ],
    };
}
```

### Anatomy and depth layers

- **Header bar**: Displays the `ZoomIn` icon, `Heading`, `Subheading`, and an accent `Badge` showing the active level name (`Workspace`, `Dashboard`, `Metric`, or `Data Point`).
- **Control strip**: Pairs four depth pill buttons (`Workspace`, `Dashboard`, `Metric`, `Data Point`) with a stepped `Slider` (`Min = 0`, `Max = 3`, `Step = 1`) flanked by `ZoomOut` and `ZoomIn` icons.
- **Caption banner**: Renders the magnification factor and explanatory text for the active depth (e.g., `1.6× · Focused analytics canvas comparing Net Revenue Retention across enterprise cohorts.`).
- **Nested product frame**:
  - **Depth 1/4 (`Workspace`)**: Highlights the outer `Arc Cloud Workspace` shell with breadcrumb `/ Analytics / Workspace` and `Depth 1/4` badge.
  - **Depth 2/4 (`Dashboard`)**: Focuses the `Revenue & Retention Dashboard` container alongside three KPI tiles (`Net Retention`, `Active Orgs`, `Churn Rate`), which collapse when zooming deeper into `Metric` or `Data Point`.
  - **Depth 3/4 (`Metric`)**: Highlights the `Expansion MRR` card (`$86,400`, `+18.4% MoM`) and its `Sparkline` trend.
  - **Depth 4/4 (`Data Point`)**: Highlights the leaf event row (`Oct 18 · Acme Corp (+42 seats)` with `+$3,780/mo` badge).

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes onto the rendered root element.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Border highlights, surface elevation changes, and `Slider` thumb transitions use `transition-colors` and honor `ArcThemeManager.MotionLevel`: **Full** plays smooth transitions, **Reduced** minimizes motion while preserving depth clarity, and **Off** snaps immediately.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Depth is communicated explicitly via text badges (`Depth 1/4` through `Depth 4/4`), active pill state, and the magnification caption bar rather than relying on border colors alone.
- Keyboard users can **Tab** across the four depth pill buttons and the `Slider`, activating pills with **Enter** or **Space** and stepping the slider with **ArrowLeft** / **ArrowRight** or **Home** / **End**.

## API reference

Public properties on `ZoomIntoUi`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Zoom into every layer of the product"` | Primary heading displayed in the block header bar. |
| `Subheading` | `string` | `"Move from the whole workspace down to a single revenue event."` | Secondary heading displayed beneath the primary heading. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Scroll story](/arc/scroll-story): A story told as the page scrolls: steps of text pass a reading line while a pinned stage beside them changes its picture to the current step.
- [Spotlight grid](/arc/spotlight-grid): Feature cards lit by one soft light that follows the pointer or the keyboard focus across the grid, warming the faces and lighting the borders it passes.
- [Feature bento](/arc/feature-bento): A bento grid of features in cards of different sizes, each with a small live drawing that moves only while on screen.
- [Comparison table](/arc/comparison-table): An us versus them table with a pinned header, a highlighted column and a stacked phone view.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Features/ZoomIntoUi.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
