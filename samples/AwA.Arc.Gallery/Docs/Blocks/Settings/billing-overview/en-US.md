---
title: "Billing overview"
summary: "The current plan, next charge, payment method and invoice history on one page, with the actions next to each."
---

<Demo name="Billing overview" />

## When to use

`BillingOverview` presents an account or workspace billing summary inside a `BlockParts.Shell` card (`arc-block-billing-overview`). It answers the three core questions users bring to billing—what plan they are on, when and how much the next charge will be, and what they paid before—and places interactive actions right next to each fact: switching billing cadence or plan tier, editing the card on file inline, and downloading invoices from a sortable table.

- **SaaS workspace billing console**: an owner opens billing settings and sees the active plan (`Pro` or `Enterprise`), monthly vs. annual billing `Switch`, scheduled next invoice amount and seat count (`14 seats`), and the default card on file without switching pages.
- **Self-serve plan & cadence adjustments**: toggling the header `Switch` flips between annual and monthly pricing (`$240/mo` vs. `$290/mo` for Pro; `$599/mo` vs. `$699/mo` for Enterprise), while the plan card button toggles between Pro and Enterprise and announces the change.
- **Inline payment card updates**: clicking `"Update card"` opens an inline card editor with a card number / last-4 `Input`, a brand `Select` (`Visa`, `Mastercard`, `Amex`), an expiry `Input` (`MM/YY`), validation, and a `"Save"` button inside the payment card so users can update the card on file without leaving the overview.
- **Finance invoice retrieval**: the embedded `Table` lists recent invoices (`INV-2026-05`, `INV-2026-04`, `INV-2026-03`) with right-aligned tabular amounts, `Success` `"Paid"` badges, and per-row `"PDF"` download buttons.

## When not to use

- **Metered usage charges, daily spend charts, and spending caps**: use [Usage billing](/arc/usage-billing), which tracks spend so far, projected cycle totals, daily spend, and per-meter overage.
- **Guided cancellation with retention offers and hold confirmation**: use [Cancel flow](/arc/cancel-flow) when a user clicks cancel and needs a multi-step exit flow.
- **Side-by-side plan selection on a pricing page**: use [Billing toggle](/arc/billing-toggle) and [Billing price](/arc/billing-price) or [Plan comparison](/arc/plan-comparison) when customers are choosing a new plan rather than viewing an active subscription.
- **Full paginated and filterable financial ledgers**: use [Table](/arc/table) or [Data grid](/arc/data-grid) directly when finance teams need server-side search, filtering, and multi-page invoice exports.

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

<BillingOverview Class="max-w-4xl mx-auto" />
```

### C# example

```csharp
using AwA.Arc.Blocks;

var billing = new BillingOverview
{
    Class = "max-w-4xl",
};
```

### Anatomy and interactive flow

1. **Header bar (`BlockParts.HeaderBar`)**: displays `ArcIcons.CreditCard`, `"Billing overview"`, subtitle `"Subscription plan, payment details, and invoice history"`, and a trailing `"Annual billing"` `Switch` (defaults to `true`, switching between annual and monthly rates).
2. **Summary cards (`grid-cols-1 md:grid-cols-3 gap-3`)**:
   - **Current plan card**: shows `"Current plan"`, a `"Active"` dot `Badge` (`BadgeVariant.Success`), the plan name and monthly-equivalent rate in `tabular-nums` (`"Pro · $240"` `/mo` when annual is on), and a secondary button (`"Upgrade to Enterprise"` or `"Switch to Pro"`).
   - **Next invoice card**: shows `"Next invoice"`, the formatted upcoming total (`BlockParts.FormatCurrency(monthlyPrice)`), and schedule metadata (`"Scheduled for Jun 1, 2026 · 14 seats"`).
   - **Payment method card**: shows `"Payment method"`, the current card summary (`"{brand} ending in {last4} · Exp {MM/YY}"`, defaulting to `"Visa ending in 4242 · Exp 09/28"`), and an `"Update card"` / `"Cancel"` ghost button. Clicking `"Update card"` pre-populates and opens an inline editor with:
     - a card `Input` (`Placeholder = "Last 4 digits or card number"`, accepting either 4 digits or a 15–16 digit card number ignoring spaces and hyphens),
     - a brand `Select` (`"Visa"`, `"Mastercard"`, `"Amex"` — automatically inferred from card prefix `4`, `34`/`37`, or `5`/`2` when 15–16 digits are entered),
     - an expiry `Input` (`Placeholder = "MM/YY"`, validated for month `01`–`12`), and
     - a `"Save"` primary button (or pressing `Enter` in either input).
     Invalid card digits or expiry dates keep the editor open with an inline `text-danger` error (`"Enter the last 4 digits (or a 15–16 digit card number)."` or `"Enter a valid expiry date in MM/YY format."`); saving updates the summary and announces `"Updated default payment card to {brand} ending in {last4}"`.
3. **Invoice history table (`AwA.Arc.Table`)**: renders columns `Invoice`, `Date`, `Amount` (`AlignRight: true`), `Status` (`Sortable: false`), and `PDF` (`AlignRight: true, Sortable: false`), with `BadgeVariant.Success` `"Paid"` cells and per-row ghost `"PDF"` download buttons carrying `ArcIcons.Download`.
4. **Feedback strip & live announcer**: whenever a user toggles annual billing, switches plans, saves a card, or clicks a PDF download button, a status strip (`text-success`) and a `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) report the action.

### Composition and shell properties

`BillingOverview` inherits `AwAUI.UI.Component` and renders through `BlockParts.Shell` (`data-slot="arc-block-billing-overview"`). Pass `Class` to merge layout utilities onto the root card, and use `Rest` to forward extra attributes such as `id`, `data-*`, or ARIA landmarks.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- `BillingOverview` honors `ArcThemeManager.MotionLevel`: **Full** plays card hover and switch thumb/button transitions from `arc-blocks.css` and `AwAUI.Arc.Primitives`; **Reduced** collapses transitions to short opacity fades without spatial movement; **Off** snaps state changes immediately.

## Accessibility and keyboard

- **Live status feedback**: `BlockAnnouncer` renders a `role="status"` (`aria-live="polite"`, `aria-atomic="true"`) region that announces billing cadence changes, plan switches, card updates, and invoice download confirmations.
- **Accessible table & controls**: the invoice `Table` exposes sortable headers for `Invoice`, `Date`, and `Amount`, while the `"Annual billing"` `Switch` provides an explicit `Label` and every button uses visible text labels.
- **Keyboard navigation**: `Tab` / `Shift+Tab` moves sequentially through the `"Annual billing"` switch, plan switch button, `"Update card"` trigger (and inline card number `Input`, brand `Select`, expiry `Input`, `"Save"`, and `"Cancel"` when editing), sortable table headers, and row `"PDF"` buttons; `Space` or `Enter` activates focused controls, and `Enter` in either card editor `Input` submits `SaveCard`.

## API reference

Public properties on `BillingOverview` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Settings page](/arc/settings-page): Multi-section settings shell with account card, section navigation, and an unsaved-changes save bar.
- [Settings command](/arc/settings-command): Searchable settings command palette for filtering and adjusting preferences in place.
- [Security settings](/arc/security-settings): Account security checkup score, inline password update, 2FA toggle, and active sessions list.
- [Usage billing](/arc/usage-billing): Metered billing overview with daily spend `BarChart`, per-meter `UsageMeter` bars, and editable spending cap.
- [Cancel flow](/arc/cancel-flow): Empathetic four-step cancellation wizard with tailored retention offers and `HoldToConfirm`.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Settings/BillingOverview.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
