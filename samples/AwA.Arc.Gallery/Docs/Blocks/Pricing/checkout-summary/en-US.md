---
title: "Checkout summary"
summary: "Order summary card with promo code validation (SAVE20 / ARC10) turning into a removable discount chip, animated discount and tax breakdown, rolling AnimatedCounter total, and Processing to Paid payment progression."
---

<Demo name="Checkout summary" />

## When to use

`CheckoutSummary` is a compact order confirmation card designed for the final payment step. It lists purchased line items, validates promo codes (`SAVE20` for 20% off or `ARC10` for 10% off) into a removable green chip, recalculates discount and estimated tax (`TaxRate`) dynamically, rolls the total due via `AnimatedCounter`, and steps the primary Pay button through `CheckoutPayState.Ready`, `CheckoutPayState.Processing` (900 ms loading state on `Root.Clock`), and `CheckoutPayState.Paid` with a reset option.

- **Single-order payment card**: display a fixed subtotal (`BaseSubtotal`), estimated tax (`TaxRate`), and encrypted pay button in one self-contained column.
- **Interactive promo code redemption**: entering `SAVE20` or `ARC10` (case-insensitive) applies the discount, displays a removable chip with the discount percentage, and updates the tax and total due; unrecognized codes show an inline danger message (`"Unrecognized code. Try SAVE20 or ARC10."`) that clears on the next keystroke.
- **Embedded summary beside a custom form**: pair this block next to your own address or payment-method fields when you do not need the full multi-step subscription configurator.

## When not to use

- **Full subscription configuration with plan picker and add-ons**: use [Live checkout](/arc/checkout-live) when buyers pick plans, billing periods, and add-ons on the same page.
- **Multi-product cart with quantity steppers**: use [Cart drawer](/arc/cart-drawer) when shoppers add, increment, or remove catalog products.
- **Existing subscription invoices and payment methods**: use [Billing overview](/arc/billing-overview) for past invoices and active billing history.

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

<CheckoutSummary BaseSubtotal="240"
                 TaxRate="0.085"
                 Class="max-w-lg mx-auto" />
```

### C# composition

```csharp
using AwA.Arc.Blocks;

var summary = new CheckoutSummary
{
    BaseSubtotal = 320.0,
    TaxRate = 0.08,
    Class = "max-w-lg mx-auto",
};
```

### Anatomy

- **Header bar**: credit card icon, `"Order summary"` title, promo hint subtitle, and an `"Encrypted"` outline `Badge`.
- **Line items**: itemized list above a hairline divider (`AwA.Arc Pro Annual Seat × 2` at `75%` of `BaseSubtotal` and `GradientMesh Studio Add-on` at the remaining `25%`).
- **Promo section**: `Input` (`Placeholder = "Try SAVE20 or ARC10"`, `OnSubmit` applies the code when `Ready`) paired with an `"Apply"` secondary `Button`. Applying a valid code renders a green removable chip with a tag icon and close button (`aria-label="Remove promo code {code}"`); invalid codes show a `text-danger` message underneath.
- **Totals breakdown**: displays `Subtotal`, an optional green `Promo discount ({code})` line when active, `Estimated tax ({taxPct}%)` formatted dynamically from `TaxRate`, and the `Total due` row driven by `AnimatedCounter` (`Prefix = "$"`, `Format = "N2"`).
- **Pay action & confirmation**: a full-width primary `Button` (`"Pay $..."`) that enters `IsLoading = true` (`"Processing payment..."`) during `CheckoutPayState.Processing`, then switches to a green confirmation banner (`"Payment confirmed · $..."`) with a `"Reset"` button in `CheckoutPayState.Paid`.

### Composition and shell properties

`CheckoutSummary` wraps its content in the shared `arc-block-card` shell and constrains its inner stack to `max-w-lg`. Use `Class` to adjust outer sizing and `Rest` to forward `id` or `aria-*` attributes.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Rolling total and button spinner**: `AnimatedCounter` rolls digit by digit when a promo code is applied or removed, and the Pay `Button` renders its loading spinner during the 900 ms `Processing` window scheduled on `Root.Clock` (cancelled cleanly in `OnUnmount`).
- **Reduced and off modes**: governed by `ArcThemeManager.MotionLevel`. `ArcMotionLevel.Reduced` keeps brief opacity transitions without spatial movement; `ArcMotionLevel.Off` snaps totals and payment states immediately.

## Accessibility and keyboard

- **Live status announcements**: applying or removing a promo code, starting payment processing, and completing payment announce updates via `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`).
- **Input locking during payment**: during `CheckoutPayState.Processing` and `CheckoutPayState.Paid`, the promo `Input`, `"Apply"` `Button`, applied promo chip remove button, and `"Pay"` `Button` (while processing) are disabled so discounts and totals cannot drift mid-transaction.
- **Keyboard navigation**: `Tab` moves sequentially through the promo `Input` (`Enter` submits `Apply` when `Ready`), `"Apply"` button, optional chip remove button (`type="button"`, `aria-label="Remove promo code {code}"`), and `"Pay"` (or `"Reset"` once paid).

## API reference

Public properties on `CheckoutSummary`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `BaseSubtotal` | `double` | `240` | Pre-discount order subtotal used to compute promo discounts, taxable amount, and total due. |
| `TaxRate` | `double` | `0.085` | Tax multiplier applied to `(BaseSubtotal - discount)` when calculating estimated tax. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `CheckoutPayState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Ready` | `0` | Initial state where promo inputs are enabled and the Pay button is ready to submit. |
| `Processing` | `1` | Active payment transition displaying a loading spinner and disabling edits for 900 ms. |
| `Paid` | `2` | Completed state showing the green payment confirmation banner and a Reset button. |

## Related

- [Plan comparison](/arc/plan-comparison): Side-by-side plan tiers with monthly/annual billing switch.
- [Pricing calculator](/arc/pricing-calculator): Seat-based pricing calculator with live rolling totals.
- [Usage pricing](/arc/usage-pricing): Automatic tier recommendation from seat and traffic sliders.
- [Cart drawer](/arc/cart-drawer): Multi-item product grid with cart drawer and free-shipping progress bar.
- [Live checkout](/arc/checkout-live): Full subscription checkout with plan picker, add-ons, and receipt view.
- [Animated counter](/arc/animated-counter): Rolling numeric counter driving the `Total due` readout.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Pricing/CheckoutSummary.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
