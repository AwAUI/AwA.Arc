---
title: "Plan comparison"
summary: "Three-tier SaaS plan cards (Starter, Pro highlighted, Enterprise) with a Monthly/Annual BillingToggle, rolling per-seat AnimatedCounter prices, and a collapsible capability matrix."
---

<Demo name="Plan comparison" />

## When to use

`PlanComparison` places three subscription tiers (`Starter`, `Pro`, and `Enterprise`) side by side above an expandable feature comparison matrix. Toggling the header `BillingToggle` (`Monthly` vs. `Annual` with `"Save 20%"`) rolls every card's per-seat price smoothly via `AnimatedCounter`, clicking a card button marks the active selection (`"Selected · {Name}"`), and clicking `"Hide matrix"` / `"Expand matrix"` collapses or reveals the 12-column capability table underneath.

- **Marketing pricing pages with fixed tiers**: present `Starter` ($24/mo or $19/yr), `Pro` ($79/mo or $64/yr, highlighted with `"Most popular"`), and `Enterprise` ($240/mo or $192/yr) in a responsive 3-column grid (`grid-cols-1 md:grid-cols-3`).
- **Monthly vs. annual savings comparison**: switching `BillingPeriod` immediately updates every `AnimatedCounter` readout from monthly rates to discounted annual rates.
- **High-level highlights plus detailed matrix**: keep bullet points concise on each card while moving granular comparisons (`NativeAOT & trim-safe packages`, `Support SLA`, add-on bundles) into the collapsible matrix below.

## When not to use

- **Seat-count-driven pricing**: use [Pricing calculator](/arc/pricing-calculator) when visitors adjust a team seat slider to see total monthly cost and dynamic tier recommendations.
- **Multi-axis usage + seat recommendations**: use [Usage pricing](/arc/usage-pricing) when both seat count and monthly request volume drive the recommended tier.
- **Downgrade or cancellation retention**: use [Cancel flow](/arc/cancel-flow) when handling subscription cancellations.
- **Standalone billing period switch**: use [Billing toggle](/arc/billing-toggle) on its own when you only need the Monthly/Annual pill toggle.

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

<PlanComparison Heading="Simple, predictable pricing"
                Subheading="Switch between monthly and annual billing to compare per-seat savings."
                Class="max-w-5xl mx-auto" />
```

### C# composition

```csharp
using AwA.Arc.Blocks;

var plans = new PlanComparison
{
    Heading = "Choose your workspace tier",
    Subheading = "All plans include semantic OKLCH themes and keyboard accessibility.",
    Class = "max-w-5xl mx-auto",
};
```

### Anatomy

- **Header bar**: dollar sign icon, customizable `Heading` and `Subheading`, and a trailing `BillingToggle` (`SavingsBadge = "Save 20%"`).
- **Plan cards (`grid-cols-1 md:grid-cols-3`)**: three `.arc-mkt-card` tiers (`Starter`, `Pro`, `Enterprise`). `Pro` carries `border-accent`, `bg-accent-subtle/20`, `shadow-raised`, and an accent `"Most popular"` `Badge`. Each card lists an `AnimatedCounter` price (`"/ seat / mo"`), checkmark feature rows, and a full-width selection `Button`.
- **Matrix toggle bar**: `"Feature comparison"` section label paired with a ghost `"Hide matrix"` / `"Expand matrix"` `Button` with a directional chevron glyph.
- **Capability matrix**: 12-column grid (`col-span-6` capability name, `col-span-2` per tier) highlighting `Pro` values in `text-accent`.

### Composition and shell properties

`PlanComparison` renders inside the shared `arc-block-card` shell. Use `Class` to constrain max width or alignment, and `Rest` to forward `id`, `data-*`, or `aria-*` attributes.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Rolling prices and billing thumb**: switching between `Monthly` and `Annual` slides the `BillingToggle` pill thumb on Arc's spring curve and rolls each tier's `AnimatedCounter` smoothly to its new per-seat price. Card border and background transitions run over 180 ms via `.arc-mkt-card`.
- **Reduced and off modes**: governed by `ArcThemeManager.MotionLevel`. `ArcMotionLevel.Reduced` replaces spatial card motion with 120 ms opacity transitions; `ArcMotionLevel.Off` snaps price counters, pill position, and matrix expansion immediately.

## Accessibility and keyboard

- **Keyboard navigation**: `Tab` moves from the header `BillingToggle` (`Left`/`Right` arrows switch `Monthly` and `Annual`), across the three tier selection buttons (`Enter` or `Space` selects a plan), and down to the `"Hide matrix"` / `"Expand matrix"` toggle button.
- **Semantic contrast and decorative icons**: checkmark and chevron glyphs carry `aria-hidden="true"`, while highlighted `Pro` accents and standard text use OKLCH token pairs for contrast in Light and Dark appearances.

## API reference

Public properties on `PlanComparison`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Simple, predictable pricing"` | Primary heading displayed in the block header bar. |
| `Subheading` | `string` | `"Switch between monthly and annual billing to compare per-seat savings."` | Secondary description displayed beneath `Heading`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Pricing calculator](/arc/pricing-calculator): Per-seat team slider with live rolling totals and Recommended badge.
- [Usage pricing](/arc/usage-pricing): Automatic tier recommendation driven by seat count and monthly traffic sliders.
- [Cart drawer](/arc/cart-drawer): Storefront product grid with rolling cart drawer and shipping meter.
- [Checkout summary](/arc/checkout-summary): Order summary with promo codes, tax breakdown, and payment progression.
- [Live checkout](/arc/checkout-live): Full subscription checkout with plan picker, add-ons, and receipt view.
- [Billing toggle](/arc/billing-toggle): Monthly/Annual pill switcher primitive used in the header.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Pricing/PlanComparison.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
