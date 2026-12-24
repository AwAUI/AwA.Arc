---
title: "Wallet card"
summary: "A payment card as it sits in a wallet: a drawn card face with an invented network mark, the balance and the month's spending against its limit, recent transactions, a freeze that frosts the card and details that reveal and copy the number."
---

<Demo name="Wallet card" />

## When to use

`WalletCard` — A payment card as it sits in a wallet: a drawn card face with an invented network mark, the balance and the month's spending against its limit, recent transactions, a freeze that frosts the card and details that reveal and copy the number.

- Use when you need a payment card as it sits in a wallet: a drawn card face with an invented network mark, the balance and the month's spending against its limit, recent transactions, a freeze that frosts the card and details that reveal and copy the number.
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

Public properties and callbacks on `WalletCard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Balance` | `double` | `14820.65` | Controls the balance setting. |
| `CardHolder` | `string` | `"CLAIRE HENDERSON"` | Text value controlling the component's card holder content. |
| `CardNumber` | `string` | `"4921 8402 3190 7742"` | Text value controlling the component's card number content. |
| `Cvc` | `string` | `"842"` | Text value controlling the component's cvc content. |
| `Expiry` | `string` | `"09 / 29"` | Text value controlling the component's expiry content. |
| `MonthlyLimit` | `double` | `5000` | Controls the monthly limit setting. |
| `MonthlySpend` | `double` | `3240` | Controls the monthly spend setting. |
| `Transactions` | `IReadOnlyList<WalletTransaction>?` | `null` | Collection or structured transactions data consumed by the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `WalletTransaction` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Merchant` | `string` | `—` | Text data supplied by the consuming application. |
| `Category` | `string` | `—` | Text data supplied by the consuming application. |
| `Timestamp` | `string` | `—` | Text data supplied by the consuming application. |
| `Amount` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Pending` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Delivery tracker](/arc/delivery-tracker): Where an order is: the estimated arrival, five status steps from ordered to delivered, a drawn route with the van on it, and the history of scans, newest first.
- [Seat map](/arc/seat-map): Choose seats on a map of a venue or a cabin: sections colored by price tier, taken seats, a legend with prices, keyboard and pointer picking up to a limit, and a summary with fees and a total.
- [Turntable viewer](/arc/turntable-viewer): A product card for a glass speaker on a machined aluminium base: drag, swipe or use the arrow keys to turn a 48-frame turntable with fractional blending and crossfading glass finishes.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Commerce/WalletCard.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
