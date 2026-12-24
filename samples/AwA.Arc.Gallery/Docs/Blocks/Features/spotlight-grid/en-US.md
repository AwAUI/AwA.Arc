---
title: "Spotlight grid"
summary: "Feature cards lit by one soft light that follows the pointer or the keyboard focus across the grid, warming the faces and lighting the borders it passes."
---

<Demo name="Spotlight grid" />

## When to use

`SpotlightGrid` presents a responsive grid of equal-weight feature cards where hovering or clicking any card illuminates its accent spotlight border, fills its icon badge, and expands its benchmark metric footer (`MetricCaption` and `MetricValue`):

- **Product capability grids.** Showcase 3 to 9 equally weighted engineering pillars (`Compiled styling`, `Semantic theming`, `Accessible defaults`, `Vector data viz`, `NativeAOT ready`, `Composable slots`) in a balanced `1 / 2 / 3`-column grid.
- **Interactive benchmark reveals.** Keep cards clean and scannable at rest while spotlighting the active card's concrete metric (`0.4 ms`, `120 fps`, `< 40 ms`) on pointer enter or click.
- **Landing pages needing subtle tactile polish.** Provide clear visual focus across light and dark appearances without heavy media assets.

## When not to use

- **Features of unequal importance with embedded charts.** Use [Feature bento](/arc/feature-bento) when flagship capabilities need wider spans and embedded sparklines or status lists.
- **Navigation cards with explicit links or CTAs.** Use [Card](/arc/card) with a [Button](/arc/button) when each tile navigates to another route.
- **Dense tabular metrics.** Use [Table](/arc/table) or [Metrics dashboard](/arc/metrics-dashboard) when users need to compare every metric simultaneously without selecting one card at a time.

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
    <SpotlightGrid Heading="Crafted primitives, illuminated on focus"
                   Subheading="Hover or click any card to focus the spotlight and reveal its benchmark metric."
                   Class="shadow-resting" />
</div>
```

### C#

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class ArchitectureGridSection : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-5xl p-6",
        Children =
        [
            new SpotlightGrid
            {
                Heading = "Crafted primitives, illuminated on focus",
                Subheading = "Hover or click any card to focus the spotlight and reveal its benchmark metric.",
                Features =
                [
                    new SpotlightFeature("perf", "Compiled styling", "Static stylesheet resolution with zero runtime CSS parsing.", "0.4 ms", "Average style resolution", ArcIcons.Zap),
                    new SpotlightFeature("aot", "NativeAOT ready", "Trim-safe component trees shrink cold startup.", "< 40 ms", "Cold launch to first frame", ArcIcons.Cpu),
                    new SpotlightFeature("a11y", "Accessible defaults", "High-contrast tokens and live regions ship out of the box.", "WCAG AA", "Verified contrast ratios", ArcIcons.ShieldCheck),
                ],
                Class = "shadow-resting",
            },
        ],
    };
}
```

### Anatomy and responsive grid

- **Header bar**: Renders the `Sparkles` icon, `Heading`, and `Subheading`.
- **Responsive 3-column grid**: Uses `grid-cols-1 sm:grid-cols-2 lg:grid-cols-3`, adapting cleanly from phone to desktop without horizontal scrolling.
- **Spotlight card states**: Each `SpotlightFeature` card displays an icon tile, a top-right metric `Badge`, `Title`, and `Description`. The illuminated card switches to an accent border, `bg-accent-subtle/25` wash, `shadow-raised`, an accent-filled icon container, and an expanded bottom divider row showing `MetricCaption` alongside `MetricValue`.
- **Pointer and tap parity**: Both `OnPointerEnter` and `OnClick` update the illuminated card (`_litId`), ensuring touch users get the exact same metric expansion on tap.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes onto the rendered root element.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Card border, icon badge fill, and background tint transitions use `transition-colors` and honor `ArcThemeManager.MotionLevel`: **Full** plays smooth color transitions, **Reduced** minimizes motion while keeping focus clarity, and **Off** snaps immediately.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Every card shows its metric `Badge` in the header even when not lit, so information never hides behind pointer hover alone.
- Provide a descriptive `aria-label` via `Rest` when placing multiple spotlight grids on one page.

## API reference

Public properties on `SpotlightGrid`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Crafted primitives, illuminated on focus"` | Primary heading displayed in the block header bar. |
| `Subheading` | `string` | `"Hover or click any card to focus the spotlight and reveal its benchmark metric."` | Secondary heading displayed beneath the primary heading. |
| `Features` | `IReadOnlyList<SpotlightFeature>?` | `null` | Custom feature cards; renders the 6 built-in architecture features when null or empty. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `SpotlightFeature` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier used to track the currently spotlighted card. |
| `Title` | `string` | `—` | Feature heading displayed inside the card. |
| `Description` | `string` | `—` | Concise summary explaining the capability. |
| `MetricValue` | `string` | `—` | Benchmark metric value shown in the top badge and expanded footer (for example `0.4 ms`). |
| `MetricCaption` | `string` | `—` | Descriptive label paired with `MetricValue` when the card is illuminated. |
| `Icon` | `SvgDocument` | `—` | Vector icon rendered inside the card's top-left badge. |

## Related

- [Scroll story](/arc/scroll-story): A story told as the page scrolls: steps of text pass a reading line while a pinned stage beside them changes its picture to the current step.
- [Feature bento](/arc/feature-bento): A bento grid of features in cards of different sizes, each with a small live drawing that moves only while on screen.
- [Comparison table](/arc/comparison-table): An us versus them table with a pinned header, a highlighted column and a stacked phone view.
- [Zoom into UI](/arc/zoom-into-ui): A scroll section that flies smoothly into a live product dashboard from the whole workspace down to a single data point, with captions and callouts at every zoom level.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Features/SpotlightGrid.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
