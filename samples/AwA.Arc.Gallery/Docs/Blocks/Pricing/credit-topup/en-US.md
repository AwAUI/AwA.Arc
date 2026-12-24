---
title: "Credit top-up"
summary: "Prepaid compute credits card with an AnimatedCounter balance, estimated days remaining, 14-day usage BarChart, preset bonus packs, custom Slider amount, and auto top-up threshold controls."
---

<Demo name="Credit top-up" />

## When to use

`CreditTopUp` is a two-column prepaid credits workspace block that surfaces current usage context alongside instant top-up controls. On the left, an `AnimatedCounter` displays the available credit balance (`4,200` by default) next to a `"~N days left"` health `Badge` (`BadgeVariant.Success` or `BadgeVariant.Warning` below 7 days) and a 14-day `BarChart` (`Avg 260 / day`). On the right, buyers can pick a preset pack (`2,500`, `10,000` with `+10% bonus`, or `25,000` with `+25% bonus`), drag a custom `Slider` (`1,000` to `50,000` in steps of `1,000`), configure an auto top-up `Switch` with threshold `Slider` (`500` to `5,000`), and click `"Add ... credits"` to roll the balance upward.

- **Prepaid API, AI token, or compute credit billing**: show remaining balance, burn-rate history, and refill packs in a single billing panel.
- **Volume bonus incentives**: clicking preset packs highlights the active `.arc-mkt-card` with `border-accent` and switches out of custom slider mode, while dragging the custom slider automatically switches pricing to `$0.009` per credit (`_useCustom = true`).
- **Low-balance protection**: let users enable auto top-up and tune the trigger threshold (`500`–`5,000`) directly above the purchase button.

## When not to use

- **Seat-based subscription upgrades or plan switching**: use [Plan comparison](/arc/plan-comparison), [Pricing calculator](/arc/pricing-calculator), or [Live checkout](/arc/checkout-live) for recurring tier billing.
- **Read-only metered usage reports**: use [Usage billing](/arc/usage-billing) or [Usage forecast](/arc/usage-forecast) when users are inspecting spend rather than buying prepaid credits.
- **One-time order checkout with promo codes**: use [Checkout summary](/arc/checkout-summary).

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

<CreditTopUp Class="max-w-5xl mx-auto" />
```

### C# composition

```csharp
using AwA.Arc.Blocks;

var topUp = new CreditTopUp
{
    Class = "max-w-5xl mx-auto",
};
topUp.Rest = new()
{
    ["aria-label"] = "Prepaid credits top-up",
};
```

### Anatomy

- **Header bar**: zap icon, `"Credit top-up"` title, and `"Prepaid compute credits with 14-day burn rate and auto-reload"` subtitle.
- **Left column — Balance & burn chart**:
  - **Balance card**: `"Available credits"` label, `AnimatedCounter` (`Format = "N0"`), and a `"~N days left"` dot `Badge` (`BadgeVariant.Warning` when `daysLeft < 7`, otherwise `BadgeVariant.Success`).
  - **14-day credit burn card**: header displaying `"14-day credit burn"` and `"Avg 260 / day"`, above a `BarChart` (`Width = 360f`, `Height = 150f`, `ShowGrid = true`, `ShowLabels = false`).
- **Right column — Top-up & auto-reload**:
  - **Preset packs (`grid-cols-1 sm:grid-cols-3`)**: three selectable `.arc-mkt-card` tiles (`2,500` for `$25`, `10,000` for `$90` with `+10% bonus`, `25,000` for `$200` with `+25% bonus`).
  - **Custom amount slider**: `Slider` (`Min = 1000`, `Max = 50000`, `Step = 1000`) with live monospace readout.
  - **Auto top-up panel**: `Switch` toggling the auto-reload threshold `Slider` (`Min = 500`, `Max = 5000`, `Step = 500`).
  - **Confirm button**: primary `Button` showing `"Add {credits} credits · {charge}"`, rolling `balance` upward and updating `BlockAnnouncer`.

### Composition and shell properties

`CreditTopUp` uses the shared `arc-block-card` shell. Use `Class` to constrain max width or alignment, and `Rest` to forward `id`, `data-*`, or `aria-*` attributes.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Balance roll, pack highlight, and chart bars**: `AnimatedCounter` rolls the balance upward after each purchase, `.arc-mkt-card` transitions border and shadow over 180–220 ms when switching preset packs, and the `Slider` thumb tracks drags smoothly.
- **Reduced and off modes**: governed by `ArcThemeManager.MotionLevel`. `ArcMotionLevel.Reduced` disables card transforms and counter animations in favor of brief opacity transitions; `ArcMotionLevel.Off` applies balance updates and pack selections immediately.

## Accessibility and keyboard

- **Live purchase announcements**: clicking `"Add ... credits"` updates `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) with the added credit count and charge amount.
- **Keyboard navigation**: `Tab` moves across the custom `Slider`, the auto top-up `Switch` (`Space` toggles), the threshold `Slider` (when enabled), and the confirm `Button`. On each `Slider`, `Left`/`Right` and `Up`/`Down` adjust the value by one step (`1,000` credits or `500` threshold).
- **Clear non-color indicators**: the days-remaining `Badge` pairs semantic color with explicit numeric text (`"~16 days left"`).

## API reference

Public properties on `CreditTopUp`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Plan comparison](/arc/plan-comparison): Multi-tier plan comparison with monthly/annual pricing switch.
- [Pricing calculator](/arc/pricing-calculator): Per-seat team pricing calculator with live totals.
- [Usage pricing](/arc/usage-pricing): Automatic tier recommendation driven by seats and traffic volume.
- [Usage billing](/arc/usage-billing): Metered spend and quota tracking for active subscriptions.
- [Bar chart](/arc/bar-chart): Chart primitive rendering the 14-day credit burn history.
- [Slider](/arc/slider): Range input primitive used for custom credit amount and auto top-up threshold.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Pricing/CreditTopUp.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
