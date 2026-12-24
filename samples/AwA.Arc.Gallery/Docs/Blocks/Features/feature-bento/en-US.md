---
title: "Feature bento"
summary: "A bento grid of features in cards of different sizes, each with a small live drawing that moves only while on screen."
---

<Demo name="Feature bento" />

## When to use

`FeatureBento` arranges product capabilities into an asymmetric 3-column bento grid (`md:grid-cols-3`) where flagship features span two columns and supporting guarantees occupy single-column tiles. Every tile pairs an icon badge, title, and concise sentence with an embedded visual (`Sparkline`, status rows, AOT badges, or `AnimatedCounter`), and clicking any tile selects it and updates the bottom architectural caption bar:

- **Platform or product overview sections.** Highlight four unequal-weight pillars—frame budget latency, zero-reflection AOT safety, multi-region parity, and tokenized theming—in one scannable grid.
- **Marketing landing pages without heavy screenshots.** Replace static product screenshots with crisp, theme-aware vector telemetry (`Sparkline` with area fill and end dot) and live status chips.
- **Interactive feature inspection.** Let visitors click any bento card to focus its `Selected` badge and read the deeper engineering guarantee in the footer caption strip.

## When not to use

- **Features of equal weight.** Use [Spotlight grid](/arc/spotlight-grid) when every card should share uniform sizing and reveal a focused benchmark footer on hover or click.
- **Step-by-step product walkthroughs.** Use [Scroll story](/arc/scroll-story) when explaining a sequential workflow from capture to scale.
- **Real operational telemetry dashboards.** Use [Metrics dashboard](/arc/metrics-dashboard) or dedicated [Sparkline](/arc/sparkline) / [Line chart](/arc/line-chart) blocks when binding live production data streams.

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
    <FeatureBento Heading="Built for teams who sweat the details"
                  Subheading="Click any bento card to inspect its live telemetry and architectural guarantees."
                  Class="shadow-resting" />
</div>
```

### C#

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class LandingFeaturesSection : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-5xl p-6",
        Children =
        [
            new FeatureBento
            {
                Heading = "Engineered for predictable 120Hz UI",
                Subheading = "Inspect any card to see how AwA.Arc pairs NativeAOT safety with tokenized styling.",
                Class = "shadow-resting",
            },
        ],
    };
}
```

### Anatomy and grid layout

- **Header bar**: Displays the `LayoutGrid` icon, `Heading`, `Subheading`, and a `Bento Grid` accent `Badge`.
- **Wide tiles (`md:col-span-2`)**:
  - **Sub-12ms frame budget**: Shows `p95 frame time` (`9.8 ms`, `-45% vs reflection UI`) alongside a `Sparkline` (`ShowArea = true`, `ShowEndDot = true`).
  - **Semantic design tokens**: Pairs an `AnimatedCounter` (`145 blocks`, `+37 marketing`) with a throughput `Sparkline`.
- **Compact tiles (`md:col-span-1`)**:
  - **Zero-reflection AOT**: Displays `IsAotCompatible`, `IsTrimmable`, and `0 warnings` badges.
  - **Multi-region ready**: Lists `macOS arm64`, `Windows x64`, and `Linux Wayland` status rows.
- **Detail caption strip**: Sits beneath the grid with an `Info` icon and updates dynamically based on whichever bento card is selected.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes onto the rendered root element.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- `AnimatedCounter` roll-up, card border highlight transitions, and sparkline rendering honor `ArcThemeManager.MotionLevel`: **Full** animates counters and borders smoothly, **Reduced** simplifies transitions while preserving clarity, and **Off** snaps immediately.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Selected cards expose an explicit `Selected` `Badge` alongside accent border styling so active selection never relies on color alone.
- Status rows and metrics pair numeric values and text labels (`Healthy`, `9.8 ms`, `145 blocks`) with semantic colors.
- Provide a descriptive `aria-label` via `Rest` when embedding multiple feature grids on the same landing page.

## API reference

Public properties on `FeatureBento`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Built for teams who sweat the details"` | Primary heading displayed in the block header bar. |
| `Subheading` | `string` | `"Click any bento card to inspect its live telemetry and architectural guarantees."` | Secondary heading displayed beneath the primary heading. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Scroll story](/arc/scroll-story): A story told as the page scrolls: steps of text pass a reading line while a pinned stage beside them changes its picture to the current step.
- [Spotlight grid](/arc/spotlight-grid): Feature cards lit by one soft light that follows the pointer or the keyboard focus across the grid, warming the faces and lighting the borders it passes.
- [Comparison table](/arc/comparison-table): An us versus them table with a pinned header, a highlighted column and a stacked phone view.
- [Zoom into UI](/arc/zoom-into-ui): A scroll section that flies smoothly into a live product dashboard from the whole workspace down to a single data point, with captions and callouts at every zoom level.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Features/FeatureBento.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
