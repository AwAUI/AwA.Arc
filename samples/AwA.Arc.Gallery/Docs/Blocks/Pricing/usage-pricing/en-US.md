---
title: "Usage pricing"
summary: "Dual-slider pricing recommendation block that maps team seats and monthly request traffic to the best-fit plan (Starter, Growth, or Enterprise), rolls the monthly estimate via AnimatedCounter, and updates the CTA."
---

<Demo name="Usage pricing" />

## When to use

`UsagePricing` helps buyers estimate hybrid seat-plus-traffic pricing without reading complex rate tables. Two `Slider` controls set team seats (`1` to `100`, default `12`) and monthly traffic (`0.5M` to `25.0M` requests in `0.5M` steps, default `2.5M`) alongside a `UsageMeter` tracking traffic capacity utilization. Whenever either slider moves, the block picks the first matching tier (`Starter` for `<= 5` seats and `<= 1.5M` traffic, `Growth` for `<= 30` seats and `<= 10.0M`, otherwise `Enterprise`), updates the tier name, description, included perks, rolling `AnimatedCounter` monthly estimate, and call-to-action button (`"Start Starter free"`, `"Start Growth trial"`, or `"Talk to Enterprise sales"`).

- **Hybrid seat + metered API/analytics pricing**: combine per-seat rates and request volume in a two-column estimator (`grid-cols-1 lg:grid-cols-2`).
- **Automatic tier routing**: instead of forcing visitors to compare three columns manually, highlight the single `"Best fit"` card matching their scale and show the active tier badge in the header.
- **Quote confirmation feedback**: clicking the recommendation card's primary button marks the quote as saved (`"{tierName} quote saved ✓"`) until either slider is adjusted again.

## When not to use

- **Side-by-side comparison of fixed plans**: use [Plan comparison](/arc/plan-comparison) when buyers want to inspect every tier and feature matrix row at once.
- **Pure per-seat estimation without traffic metering**: use [Pricing calculator](/arc/pricing-calculator) when only headcount and Monthly/Annual billing affect the price.
- **Current-period spend tracking for existing customers**: use [Usage billing](/arc/usage-billing) or [Usage forecast](/arc/usage-forecast).

## Usage

Install `AwAUI.Arc.Blocks.Marketing` and register Arc theme tokens and marketing block styles once during application startup:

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
@using AwA.Arc.Blocks

<UsagePricing Heading="We'll pick the right plan for your scale"
              Subheading="Adjust seats and monthly request volume to calculate your best-fit tier."
              Class="max-w-5xl mx-auto" />
```

### C# composition

```csharp
using AwA.Arc.Blocks;

var usagePricing = new UsagePricing
{
    Heading = "Estimate your scale pricing",
    Subheading = "Move seats and monthly requests to calculate your recommended plan.",
    Class = "max-w-5xl mx-auto",
};
```

### Anatomy

- **Header bar**: gauge icon, customizable `Heading` and `Subheading`, and an accent `Badge` displaying the active `tierName`.
- **Left column — Sliders & capacity meter**:
  - **Team seats**: labeled `Slider` (`Min = 1`, `Max = 100`, `Step = 1`) paired with an accent `Badge` (`"{seats} seats"`).
  - **Monthly traffic**: labeled `Slider` (`Min = 0.5`, `Max = 25.0`, `Step = 0.5`) paired with a secondary `Badge` (`"{trafficM}M requests"`).
  - **Capacity bar**: `UsageMeter` displaying `"Traffic capacity utilization"` out of `25.0M`.
- **Right column — Best-fit recommendation card**: accent-bordered card (`border-accent bg-accent-subtle/20 shadow-raised`) with `"Best fit"` dot `Badge`, `"Estimated monthly"` label, tier name and description, `AnimatedCounter` monthly estimate (`"/ month"`), checkmark feature list, and full-width CTA `Button`.

### Composition and shell properties

`UsagePricing` renders inside the shared `arc-block-card` shell. Use `Class` to constrain max width or alignment, and `Rest` to forward `id`, `data-*`, or `aria-*` attributes.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Rolling estimate and capacity meter**: dragging either `Slider` rolls the `AnimatedCounter` monthly total smoothly while `.arc-block-bar` transitions the `UsageMeter` fill width over 320 ms (`--ease-arc-smooth`).
- **Reduced and off modes**: governed by `ArcThemeManager.MotionLevel`. `ArcMotionLevel.Reduced` swaps spatial animations and bar width easing for brief opacity transitions; `ArcMotionLevel.Off` snaps the estimate, capacity bar, and tier transition immediately.

## Accessibility and keyboard

- **Keyboard controls**: `Tab` moves from the `"Team seats"` `Slider` to the `"Monthly traffic"` `Slider` and then to the recommendation card's CTA `Button`. On each `Slider`, `Left`/`Right` and `Up`/`Down` step by `1` seat or `0.5M` requests, and `Home`/`End` jump to the minimum and maximum bounds.
- **Readable visual hierarchy**: the active tier name appears both in the header `Badge` and as the `text-2xl` recommendation card heading, paired with OKLCH token contrast in Light and Dark appearances.

## API reference

Public properties on `UsagePricing`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Heading` | `string` | `"We'll pick the right plan for your scale"` | Primary heading displayed in the block header bar. |
| `Subheading` | `string` | `"Adjust seats and monthly request volume to calculate your best-fit tier."` | Secondary description displayed beneath `Heading`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Plan comparison](/arc/plan-comparison): Three-tier plan cards with an expandable capability comparison matrix.
- [Pricing calculator](/arc/pricing-calculator): Per-seat slider calculator across three visible tier cards.
- [Usage billing](/arc/usage-billing): Metered usage tracking and spend alerts for active accounts.
- [Usage forecast](/arc/usage-forecast): Projected usage trends for existing subscriptions.
- [Slider](/arc/slider): Range slider primitive driving seat and traffic inputs.
- [Usage meter](/arc/usage-meter): Capacity bar primitive tracking monthly traffic utilization.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Pricing/UsagePricing.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
