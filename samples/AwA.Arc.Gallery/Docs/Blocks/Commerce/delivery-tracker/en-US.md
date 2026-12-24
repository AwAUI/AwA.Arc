---
title: "Delivery tracker"
summary: "Where an order is: the estimated arrival, five status steps from ordered to delivered, a drawn route with the van on it, and the history of scans, newest first."
---

<Demo name="Delivery tracker" />

## When to use

`DeliveryTracker` — Where an order is: the estimated arrival, five status steps from ordered to delivered, a drawn route with the van on it, and the history of scans, newest first.

- Use when you need where an order is: the estimated arrival, five status steps from ordered to delivered, a drawn route with the van on it, and the history of scans, newest first.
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

`DeliveryTracker` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `DeliveryTracker`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Carrier` | `string` | `"Arc Express · Priority Air"` | Text value controlling the component's carrier content. |
| `Destination` | `string` | `"742 Valencia St, San Francisco, CA"` | Text value controlling the component's destination content. |
| `InitialStage` | `int` | `3` | Controls the initial stage setting. |
| `OrderId` | `string` | `"ARC-48291"` | Text value controlling the component's order id content. |
| `TrackingCode` | `string` | `"1Z999AA10123456784"` | Text value controlling the component's tracking code content. |
| `Scans` | `IReadOnlyList<DeliveryScanEvent>?` | `null` | Collection or structured scans data consumed by the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `DeliveryScanEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Location` | `string` | `—` | Text data supplied by the consuming application. |
| `Timestamp` | `string` | `—` | Text data supplied by the consuming application. |
| `StageIndex` | `int` | `—` | Numeric value supplied by the consuming application. |
| `IsMilestone` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Wallet card](/arc/wallet-card): A payment card as it sits in a wallet: a drawn card face with an invented network mark, the balance and the month's spending against its limit, recent transactions, a freeze that frosts the card and details that reveal and copy the number.
- [Seat map](/arc/seat-map): Choose seats on a map of a venue or a cabin: sections colored by price tier, taken seats, a legend with prices, keyboard and pointer picking up to a limit, and a summary with fees and a total.
- [Turntable viewer](/arc/turntable-viewer): A product card for a glass speaker on a machined aluminium base: drag, swipe or use the arrow keys to turn a 48-frame turntable with fractional blending and crossfading glass finishes.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Commerce/DeliveryTracker.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
