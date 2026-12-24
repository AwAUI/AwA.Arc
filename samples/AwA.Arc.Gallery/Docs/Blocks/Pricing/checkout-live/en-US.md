---
title: "Live checkout"
summary: "Subscription checkout block with selectable plan cards, Monthly/Annual BillingToggle, optional add-on checkboxes, customer inputs, a live-recalculating summary with AnimatedCounter, and a receipt view."
---

<Demo name="Live checkout" />

## When to use

`LiveCheckout` combines subscription configuration and live order calculation in a two-column checkout layout (`lg:grid-cols-12`): the left column lets buyers pick between `Starter`, `Pro Studio`, and `Scale`, toggle `BillingPeriod` (`Monthly` or `Annual` with a 20% discount), check optional add-ons (`Enterprise SAML SSO`, `Priority Slack Support`), and fill in company and billing email inputs; the right column recalculates every line item and updates the `AnimatedCounter` total live, then transitions the whole block into a formatted receipt card when `"Complete purchase"` is pressed.

- **Self-serve SaaS sign-up or plan upgrade**: let teams select a plan tier, compare monthly vs. annual billing in place, and see the exact amount due today before completing checkout.
- **Optional add-on bundling**: toggling SAML SSO (`+$25/mo`) or Priority Slack Support (`+$40/mo`) immediately adds or removes the corresponding row in the summary and updates the billed total (`perMonth * 12` for annual billing, `perMonth` for monthly).
- **End-to-end receipt preview**: clicking `"Complete purchase"` switches into a centered receipt card (`Receipt #ARC-9042`) displaying company name, billing email, itemized breakdown, total paid, and a `"Modify subscription"` button to return to editing.

## When not to use

- **Physical products or variable item quantities**: use [Cart drawer](/arc/cart-drawer) for multi-item carts and free-shipping thresholds.
- **Standalone order summary next to a custom payment form**: use [Checkout summary](/arc/checkout-summary) when plan selection happens earlier and you only need promo codes, tax calculation, and a Pay button.
- **Side-by-side feature matrix before checkout**: use [Plan comparison](/arc/plan-comparison) or [Pricing calculator](/arc/pricing-calculator) to help visitors choose a tier first.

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

<LiveCheckout Class="max-w-5xl mx-auto" />
```

### C# composition

```csharp
using AwA.Arc.Blocks;

var checkout = new LiveCheckout
{
    Class = "max-w-5xl mx-auto",
};
checkout.Rest = new()
{
    ["aria-label"] = "Subscription checkout",
};
```

### Anatomy

- **Header bar**: credit card icon (switching to a check badge in receipt mode), `"Live subscription checkout"` title, and subtitle.
- **Step 1 — Plan & billing (`lg:col-span-7`)**: `"1. Choose plan"` heading beside a `BillingToggle` (`SavingsBadge = "Save 20%"`), followed by native `<button type="button">` `.arc-mkt-card` cards (`aria-pressed`) for `Starter` ($29/mo), `Pro Studio` ($79/mo), and `Scale` ($199/mo), showing discounted per-month prices under `BillingPeriod.Annual`.
- **Step 2 — Add-ons & billing details**: checkboxes for `Enterprise SAML SSO (+$25/mo)` and `Priority Slack Support (+$40/mo)`, plus a 2-column grid of `Input` fields for `Company name` and `Billing email` (both supporting `Enter` submission and clearing validation errors on input).
- **Live summary (`lg:col-span-5`)**: shows the active `BillingPeriod` badge, plan monthly line, any checked add-on lines, the `"Billed annually today"` / `"Billed monthly today"` `AnimatedCounter` (`Format = "N2"`), an inline danger banner when company name or email validation fails, and the primary `"Complete purchase"` button.
- **Receipt view**: centered `max-w-md` card with `BadgeVariant.Success` (`ShowDot = true`), welcome heading, trimmed `"Billed to {company} ({email})"`, itemized summary lines (only rendering selected add-ons), `"Total paid"`, and `"Modify subscription"` button.

### Composition and shell properties

`LiveCheckout` renders inside the shared `arc-block-card` shell. Use `Class` to constrain max width or alignment, and `Rest` to forward `id`, `data-*`, or `aria-*` attributes to the root container.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Live summary recalculation and card states**: `BillingToggle` glides its active pill on Arc's smooth spring, `AnimatedCounter` rolls the total due whenever the plan, billing period, or add-ons change, and `.arc-mkt-card` transitions border and background colors over 180 ms.
- **Reduced and off modes**: governed by `ArcThemeManager.MotionLevel`. `ArcMotionLevel.Reduced` swaps card transforms and slides for brief opacity fades; `ArcMotionLevel.Off` updates totals, card highlights, and receipt transitions immediately.

## Accessibility and keyboard

- **Live purchase and validation announcements**: failing customer validation (`Company name` blank or invalid `Billing email`) marks the offending `Input` `Invalid`, displays a danger banner above `"Complete purchase"`, and announces the error via `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`); completing checkout announces the formatted total paid.
- **Keyboard navigation**: `Tab` moves through the `BillingToggle`, each plan selector button (`type="button"`, `aria-pressed`, `focus-visible:ring-2`), add-on `Checkbox` controls (`Space` toggles), `Company name` and `Billing email` `Input` fields (`Enter` attempts purchase), and `"Complete purchase"` (or `"Modify subscription"` on the receipt).
- **Semantic contrast and decorative icons**: lock and checkmark glyphs inside headers and buttons use `aria-hidden="true"`, and all text uses OKLCH foreground/secondary tokens across Light and Dark themes.

## API reference

Public properties on `LiveCheckout`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Plan comparison](/arc/plan-comparison): Compare tiers and capabilities side by side before entering checkout.
- [Pricing calculator](/arc/pricing-calculator): Estimate team cost by seat count and billing period.
- [Usage pricing](/arc/usage-pricing): Calculate monthly pricing from seat count and request volume.
- [Cart drawer](/arc/cart-drawer): Storefront product grid with rolling cart drawer and shipping meter.
- [Checkout summary](/arc/checkout-summary): Focused order summary card with promo code chip, tax line, and pay progression.
- [Billing toggle](/arc/billing-toggle): Monthly/Annual pill toggle primitive embedded in the plan selector.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Pricing/LiveCheckout.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
