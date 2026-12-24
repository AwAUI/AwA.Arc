---
title: "Seat manager"
summary: "A team seats card with an avatar row and a seat meter for members, invites and open seats, a stepper that rolls today's prorated charge and the new monthly total, a confirm step before any charge, invites you can resend or revoke with undo, and a full-team state that offers another seat."
---

<Demo name="Seat manager" />

## When to use

`SeatManager` — A team seats card with an avatar row and a seat meter for members, invites and open seats, a stepper that rolls today's prorated charge and the new monthly total, a confirm step before any charge, invites you can resend or revoke with undo, and a full-team state that offers another seat.

- Use when you need a team seats card with an avatar row and a seat meter for members, invites and open seats, a stepper that rolls today's prorated charge and the new monthly total, a confirm step before any charge, invites you can resend or revoke with undo, and a full-team state that offers another seat.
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

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `SeatManager`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `PricePerSeatMonthly` | `double` | `29` | Controls the price per seat monthly setting. |
| `ProrationFraction` | `double` | `0.45` | Controls the proration fraction setting. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Plan comparison](/arc/plan-comparison): Plan cards with a monthly or yearly switch that rolls every price to the new period, a highlighted plan, and a feature matrix that shows what each tier adds.
- [Pricing calculator](/arc/pricing-calculator): Plan cards priced by a seat slider and a billing switch: prices roll digit by digit as you drag, and the recommended badge glides to the plan that fits the team.
- [Usage pricing](/arc/usage-pricing): A pricing calculator that picks the plan for you: drag seats and monthly traffic and the plan name morphs, the estimate counts to the new total and the call to action follows.
- [Cart drawer](/arc/cart-drawer): A product grid whose items fly into the cart button, a count that rolls, and a side drawer with quantity steppers, a free-shipping progress bar, a rolling subtotal and checkout.
- [Checkout summary](/arc/checkout-summary): An order summary where an accepted promo code turns into a removable chip, discount and tax lines slide in, totals roll to the new amount and the pay button walks through processing to paid.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Pricing/SeatManager.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
