---
title: "Usage billing"
summary: "A metered billing period: spend so far, a projected total, daily spend, overage per meter and a spending limit."
---

<Demo name="Usage billing" />

## When to use

`UsageBilling` presents a metered billing period inside a `BlockParts.Shell` card (`arc-block-usage-billing`). It combines configurable `SpendSoFar` and `ProjectedTotal` KPIs with a hard spending cap editor, a `BarChart` of daily metered spend, and a per-meter `UsageMeter` breakdown so workspace owners can see what this cycle has cost so far, where it is projected to land, and which resources are driving overage.

- **API, compute, or storage usage-based billing pages**: show `SpendSoFar`, `ProjectedTotal`, and `"Hard spending cap"` side by side with a header badge (`"Within limit"` or `"Projected over limit"` when `ProjectedTotal` exceeds the cap).
- **Multi-unit resource breakdown**: track `"Edge API requests (+$18.40 overage)"` (`1,180,000 / 1,000,000 req`), `"Build minutes"` (`3,420 / 4,000 min`), and `"Managed bandwidth"` (`640 GB / 1 TB` formatted automatically via `FormatBytes = true`) in one card.
- **Inline hard spending cap management**: let admins click `"Edit limit ($900)"` above the daily spend `BarChart` to enter a new monthly cap (`>= $100`) and immediately re-evaluate whether the projected cycle is `"On budget"` or `"Above cap"`.

## When not to use

- **Fixed-seat plans, payment cards, and downloadable PDF invoices**: use [Billing overview](/arc/billing-overview).
- **Configurable multi-threshold budget alerts (50%, 80%, 100%)**: use [Spend alert](/arc/spend-alert).
- **Single quota progress without billing figures or daily charts**: use [Usage meter](/arc/usage-meter) or [Progress](/arc/progress) directly.
- **Multi-month trend analysis across billing cycles**: use [Bar chart](/arc/bar-chart) or [Line chart](/arc/line-chart) on its own.

## Usage

Install `AwAUI.Arc.Blocks.App` and register Arc theme tokens and app block styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` example

```xml
@using AwA.Arc.Blocks

<UsageBilling SpendSoFar="612.80"
              ProjectedTotal="945.00" />
```

### C# example

```csharp
using AwA.Arc.Blocks;

var usageBilling = new UsageBilling
{
    SpendSoFar = 612.80,
    ProjectedTotal = 945.00,
    Class = "max-w-5xl",
};
```

### Anatomy and interactive flow

1. **Header bar (`BlockParts.HeaderBar`)**: renders `ArcIcons.ChartBar`, `"Usage & metered billing"`, cycle subtitle `"Current cycle: May 1 – May 31, 2026 (Day 18 of 31)"`, and a dot `Badge` (`BadgeVariant.Success` `"Within limit"` or `BadgeVariant.Warning` `"Projected over limit"` when `ProjectedTotal > _spendLimit.Value`).
2. **KPI summary row (`grid-cols-1 sm:grid-cols-3`)**:
   - **Spend so far**: formatted `SpendSoFar` with two decimal places (`$522.40` default).
   - **Projected cycle**: formatted `ProjectedTotal` with two decimal places (`$784.00` default) and `"On budget"` / `"Above cap"` delta status.
   - **Hard spending cap**: formatted monthly cap (`$900` default).
3. **Daily metered spend panel (`BarChart`)**: displays `"Daily metered spend (USD)"`, the inline limit editor (`"Edit limit ($900)"` swapping to a `w-28` `Input` with `OnSubmit` support, `"Save"`, and `"Cancel"` buttons; inputs below `$100` or non-numeric stay in edit mode, mark the input `Invalid`, and display `"Enter a spending limit of at least $100."`), and an 8-bar `BarChart` (`Width = 460f`, `Height = 190f`, `ShowGrid = true`, `ShowLabels = true`).
4. **Per-meter breakdown panel (`UsageMeter`)**: stacks four `UsageMeter` rows—`"Cycle spend vs hard cap"` (`Used = SpendSoFar`, `Total = limit`, `Unit = "USD"`), `"Edge API requests (+$18.40 overage)"`, `"Build minutes"`, and `"Managed bandwidth"` (`FormatBytes = true`).
5. **Status strip & live announcer**: updating the spending cap displays a `text-success` confirmation strip (`"Updated monthly spending limit to ..."`) and announces it via `BlockAnnouncer`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`, `--arc-warning`

## Motion

- `UsageBilling` inherits `ArcThemeManager.MotionLevel` behavior from `BarChart`, `UsageMeter`, `Badge`, and `Button`: **Full** animates chart bars, meter fills, and card hover/border transitions; **Reduced** simplifies transitions to short opacity fades; **Off** updates values, bars, and charts immediately.

## Accessibility and keyboard

- **Live limit announcement**: saving a new monthly spending cap updates `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) with `"Updated monthly spending limit to {amount}"`, and announces inline validation errors (`"Enter a spending limit of at least $100."`) if an invalid cap is submitted.
- **Explicit textual status**: cap status is expressed in both badge tone and readable labels (`"Within limit"` / `"Projected over limit"`, `"On budget"` / `"Above cap"`), and all numbers use tabular alignment (`tabular-nums`).
- **Keyboard flow**: `Tab` / `Shift+Tab` moves to `"Edit limit ($900)"` (and the inline `Input`, `"Save"`, and `"Cancel"` buttons when editing) as well as the `BarChart`; `Enter` submits the limit `Input`, and `Enter` or `Space` activates the focused button.

## API reference

Public properties on `UsageBilling` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `SpendSoFar` | `double` | `522.40` | Current cycle spend rendered in the `"Spend so far"` KPI tile (formatted to 2 decimal places). |
| `ProjectedTotal` | `double` | `784.00` | Projected end-of-cycle spend rendered in `"Projected cycle"` and compared against the hard spending cap. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Billing overview](/arc/billing-overview): Subscription plan card, payment method editor, and downloadable invoice table.
- [Spend alert](/arc/spend-alert): Budget slider with customizable percentage threshold ticks and triggered warning banners.
- [Usage meter](/arc/usage-meter): Quota progress bar primitive used for each metered resource row.
- [Bar chart](/arc/bar-chart): Categorical bar chart primitive used for the daily metered spend plot.
- [Cancel flow](/arc/cancel-flow): Multi-step cancellation flow with tailored retention offers and `HoldToConfirm`.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Settings/UsageBilling.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
