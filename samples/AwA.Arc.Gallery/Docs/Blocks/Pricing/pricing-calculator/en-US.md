---
title: "Pricing calculator"
summary: "Seat-based pricing calculator combining a 1–100 team Slider, Monthly/Annual BillingToggle, live AnimatedCounter monthly totals across three tiers, and a shifting Recommended badge."
---

<Demo name="Pricing calculator" />

## When to use

`PricingCalculator` prices seat-based plans live as visitors drag a team-size `Slider` (`1` to `100` seats, defaulting to `14`) and toggle `BillingPeriod` (`Monthly` or `Annual` with a 20% discount). As the seat count crosses tier thresholds (`1–8` seats recommends `Starter`, `9–30` recommends `Growth`, `31–100` recommends `Enterprise`), the `"Recommended"` accent badge and highlighted card styling (`border-accent bg-accent-subtle/25 shadow-raised`) move dynamically to the best-fit plan while every tier's `AnimatedCounter` rolls to the updated monthly total.

- **Per-seat SaaS pricing pages**: let prospective teams dial in their exact headcount and see live monthly totals (`Starter` at $18/seat, `Growth` at $29/seat, `Enterprise` at $42/seat before annual discount) rather than doing mental math.
- **Dynamic tier guidance and capacity guardrails**: show a `"Recommended"` dot badge beside the per-seat outline badge on the tier matching the team's size, while keeping per-seat pricing visible in outline badges on all three tiers. When `seats` exceeds a tier's `MaxRecommendedSeats` (`8` for `Starter`, `30` for `Growth`, `200` for `Enterprise`), that card dims (`opacity-70`), disables its button (`"{Tier} (max {N} seats)"`), and clears any prior selection of that tier.
- **Interactive plan selection**: clicking `"Choose {Tier}"` marks an eligible card as `"Selected ✓"` so teams can confirm their pick alongside the live estimate.

## When not to use

- **Static feature-by-feature tier comparison**: use [Plan comparison](/arc/plan-comparison) when visitors primarily compare capability matrices across fixed tiers.
- **Usage-metered pricing beyond seat count**: use [Usage pricing](/arc/usage-pricing) when monthly request traffic alongside seats determines the recommended tier and estimate.
- **Modifying seats on an active subscription**: use [Seat manager](/arc/seat-manager) for prorated mid-cycle seat adjustments and pending invitation tracking.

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

<PricingCalculator Heading="Estimate your team's investment"
                   Subheading="Slide your seat count to watch per-tier pricing and the recommended plan update live."
                   Class="max-w-5xl mx-auto" />
```

### C# composition

```csharp
using AwA.Arc.Blocks;

var calculator = new PricingCalculator
{
    Heading = "Estimate your workspace plan",
    Subheading = "Adjust team seats and billing cadence for real-time monthly pricing.",
    Class = "max-w-5xl mx-auto",
};
```

### Anatomy

- **Header bar**: sliders icon along with customizable `Heading` and `Subheading`.
- **Controls bar**: pairs the `"Team seats"` `Slider` (`Min = 1`, `Max = 100`, `Step = 1`) and live seat count `Badge` on the left with a `BillingToggle` (`SavingsBadge = "Save 20%"`) on the right.
- **Three plan cards (`grid-cols-1 md:grid-cols-3`)**: `.arc-mkt-card` tiles for `Starter` (max `8` seats), `Growth` (max `30` seats), and `Enterprise` (max `200` seats). Every card shows an outline per-seat rate badge (`"${perSeat}/seat"`), and the recommended tier adds a `"Recommended"` dot `Badge` (`BadgeVariant.Accent`) and primary button. Cards whose `MaxRecommendedSeats` is exceeded fade to `opacity-70` with a disabled `"{Name} (max {MaxRecommendedSeats} seats)"` button, and moving the slider past a selected tier's cap automatically clears the selection. Each card renders its monthly total via `AnimatedCounter` next to `"/ mo ({seats} seats)"`.

### Composition and shell properties

`PricingCalculator` wraps its content in the shared `arc-block-card` shell. Use `Class` to constrain max width or alignment, and `Rest` to forward `id`, `data-*`, or `aria-*` attributes.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Live rolling totals and card transitions**: dragging the `Slider` or toggling `BillingToggle` rolls all three `AnimatedCounter` totals simultaneously and transitions `.arc-mkt-card` border, background, and shadow over 180–220 ms as the `"Recommended"` tier shifts.
- **Reduced and off modes**: respects `ArcThemeManager.MotionLevel`. `ArcMotionLevel.Reduced` replaces spatial card transforms with 120 ms opacity fades; `ArcMotionLevel.Off` updates seat totals, badge placement, and billing toggle position instantaneously.

## Accessibility and keyboard

- **Keyboard controls**: `Tab` moves through the team seats `Slider`, the `BillingToggle` (`Left`/`Right` arrows switch `Monthly` and `Annual`), and each plan's `"Choose ..."` `Button`. On the `Slider`, `Left`/`Right` and `Up`/`Down` step by `1` seat, `PageUp`/`PageDown` jump larger increments, and `Home`/`End` jump to `1` and `100` seats.
- **Clear non-color recommendation cue**: the recommended tier pairs accent border/surface styling with an explicit `"Recommended"` `Badge` and primary button state, maintaining readable OKLCH contrast in Light and Dark themes.

## API reference

Public properties on `PricingCalculator`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Estimate your team's investment"` | Primary heading displayed in the block header bar. |
| `Subheading` | `string` | `"Slide your seat count to watch per-tier pricing and the recommended plan update live."` | Secondary description displayed beneath `Heading`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Plan comparison](/arc/plan-comparison): Three-tier plan cards with an expandable capability comparison matrix.
- [Usage pricing](/arc/usage-pricing): Automatic single-card tier recommendation from seat and monthly traffic sliders.
- [Seat manager](/arc/seat-manager): Existing workspace seat stepper with prorated today charge and pending invites.
- [Cart drawer](/arc/cart-drawer): Storefront product grid with rolling cart drawer and shipping meter.
- [Live checkout](/arc/checkout-live): Full subscription checkout with plan picker, add-ons, and receipt view.
- [Slider](/arc/slider): Range input primitive controlling the team seat count.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Pricing/PricingCalculator.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
