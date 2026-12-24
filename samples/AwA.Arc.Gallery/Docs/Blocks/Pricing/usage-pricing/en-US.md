---
title: "Usage pricing"
summary: "A pricing calculator that picks the plan for you: drag seats and monthly traffic and the plan name morphs, the estimate counts to the new total and the call to action follows."
---

<Demo name="Usage pricing" />

## When to use

`UsagePricing` — A pricing calculator that picks the plan for you: drag seats and monthly traffic and the plan name morphs, the estimate counts to the new total and the call to action follows.

- Use when you need a pricing calculator that picks the plan for you: drag seats and monthly traffic and the plan name morphs, the estimate counts to the new total and the call to action follows.
- **Rapid product scaffolding**: drop complete, theme-token-consistent sections into dashboards, marketing sites, or SaaS consoles.
- **Consistent interaction patterns**: reuse battle-tested headers, auth flows, billing views, and empty states across teams.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Blocks.Marketing` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- A pricing calculator that picks the plan for you: drag seats and monthly traffic and the plan name morphs, the estimate counts to the new total and the call to action follows.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `UsagePricing`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Heading` | `string` | `"We'll pick the right plan for your scale"` | Primary heading displayed by the component. |
| `Subheading` | `string` | `"Adjust seats and monthly request volume to calculate your best-fit tier."` | Secondary heading displayed beneath the primary heading. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Plan comparison](/arc/plan-comparison): Plan cards with a monthly or yearly switch that rolls every price to the new period, a highlighted plan, and a feature matrix that shows what each tier adds.
- [Pricing calculator](/arc/pricing-calculator): Plan cards priced by a seat slider and a billing switch: prices roll digit by digit as you drag, and the recommended badge glides to the plan that fits the team.
- [Cart drawer](/arc/cart-drawer): A product grid whose items fly into the cart button, a count that rolls, and a side drawer with quantity steppers, a free-shipping progress bar, a rolling subtotal and checkout.
- [Checkout summary](/arc/checkout-summary): An order summary where an accepted promo code turns into a removable chip, discount and tax lines slide in, totals roll to the new amount and the pay button walks through processing to paid.
- [Live checkout](/arc/checkout-live): A subscription checkout whose summary recalculates with every change to plan, billing period, add-ons and details, then moves to the centre and unfolds into a receipt.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Pricing/UsagePricing.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
