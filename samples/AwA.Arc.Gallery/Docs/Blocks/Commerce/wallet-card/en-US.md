---
title: "Wallet card"
summary: "A payment card as it sits in a wallet: a drawn card face with an invented network mark, the balance and the month's spending against its limit, recent transactions, a freeze that frosts the card and details that reveal and copy the number."
---

<Demo name="Wallet card" />

## When to use

`WalletCard` presents a single corporate or personal payment card the way a modern banking or expense wallet does. On the left sit the styled card face (with an invented two-disc network mark, masked or full PAN, cardholder, expiry, and CVC), quick actions to freeze the card or reveal/copy its details, and a balance plus `UsageMeter` tracking monthly spend against `MonthlyLimit`. On the right sits the list of recent transactions.

- **Individual card detail screens** in a corporate spend, neobank, or wallet application.
- **Virtual card workflows** where team members reveal and copy the card number and CVC into an online checkout.
- **Lost or compromised card triage** letting cardholders freeze outgoing charges immediately while reviewing recent activity.

## When not to use

- **Switching among multiple cards in a stacked deck**: use [Wallet stack](/arc/wallet-stack) when users browse and select from several cards at once.
- **Interactive new-card enrollment**: use [Card mirror form](/arc/card-mirror-form) or [Payment flow](/arc/payment-flow) when users are typing in card details.
- **Full filterable account statements**: `WalletCard` summarizes the latest transactions; use [Table](/arc/table) or [Data grid](/arc/data-grid) for paginated, searchable ledgers.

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

<WalletCard CardHolder="INES MOREAU"
            CardNumber="4929 1820 5531 4821"
            Expiry="08 / 29"
            Cvc="317"
            Balance="2481.56"
            MonthlySpend="1240.18"
            MonthlyLimit="3000" />
```

### C#

```csharp
using AwA.Arc.Blocks;

var wallet = new WalletCard
{
    CardHolder = "INES MOREAU",
    CardNumber = "4929 1820 5531 4821",
    Expiry = "08 / 29",
    Cvc = "317",
    Balance = 2481.56,
    MonthlySpend = 1240.18,
    MonthlyLimit = 3000.0,
    Transactions =
    [
        new("Lantern Coffee", "Cafes", "Today · 8:45 AM", -6.40),
        new("Linear Technologies", "Software", "Yesterday · 4:10 PM", -48.00),
        new("Rebate Credit", "Cashback", "Oct 18 · 9:00 AM", 36.20),
    ],
};
```

### Anatomy and states

1. **Card face (`min-h-[196px]`)**: Displays `"ARC CORPORATE"` with a credit-card glyph, either the two-disc network mark or a `BadgeVariant.Warning` `"Frozen"` dot badge, masked (`•••• •••• •••• 7742`) or revealed `CardNumber`, active/frozen status subtitle, `CardHolder`, `Expiry`, and masked (`•••`) or revealed `Cvc`.
2. **Freeze & reveal controls bar**:
   - **Freeze `Switch`**: Toggles between `"Freeze card"` and `"Unfreeze card"`, switching the card face to `.arc-mkt-frosted` (`opacity: 0.72`, muted background) and updating the subtitle to `"Card temporarily frozen — new charges declined"`.
   - **Reveal button**: Toggles between `"Reveal details"` (`ArcIcons.Eye`) and `"Hide details"` (`ArcIcons.EyeOff`), unmasking `CardNumber` and `Cvc`.
   - **`CopyButton`**: Copies `CardNumber` with spaces stripped for direct paste into checkout fields.
3. **Balance & spend meter**: Formats `Balance` in USD (`tabular-nums`) above a `UsageMeter` comparing `MonthlySpend` against `MonthlyLimit`.
4. **Recent transactions panel**: Shows the item count badge and each `WalletTransaction` with merchant, category, timestamp, and signed amount (`text-success` for credits, `text-foreground` for charges).

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-warning`

## Motion

- Toggling the freeze switch applies `.arc-mkt-frosted`, transitioning opacity and border color over `220ms var(--ease-arc-standard)`.
- Under `ArcThemeManager.MotionLevel`: **Full** plays the frost fade, switch thumb slide, and `UsageMeter` bar transitions; **Reduced** shortens transitions; **Off** disables `.arc-mkt-frosted` transitions immediately.

## Accessibility and keyboard

- **Polite status announcements**: Freezing/unfreezing the card (`"Card frozen. Outgoing payments paused."` / `"Card active again."`) and revealing/hiding card details (`"Card number revealed."` / `"Card number hidden."`) are announced through `BlockAnnouncer` (`role="status"`, `aria-live="polite"`).
- **Masked defaults & explicit status text**: Sensitive digits (`CardNumber` and `Cvc`) default to masked bullets until explicitly revealed, and the frozen state is spelled out in both a badge and descriptive status text rather than color alone.
- **Keyboard flow**: `Tab` / `Shift+Tab` moves between the freeze `Switch`, `"Reveal details"` button, and `"Copy number"` `CopyButton`; `Space` or `Enter` toggles or activates the focused control.

## API reference

Public properties on `WalletCard` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CardHolder` | `string` | `"CLAIRE HENDERSON"` | Embossed cardholder name rendered at the bottom-left of the card face. |
| `CardNumber` | `string` | `"4921 8402 3190 7742"` | Full card number; masked to the last four digits until revealed, and copied without spaces. |
| `Expiry` | `string` | `"09 / 29"` | Expiration date string shown on the card face. |
| `Cvc` | `string` | `"842"` | Security code; masked as `•••` until details are revealed. |
| `Balance` | `double` | `14820.65` | Available balance displayed above the monthly spend meter. |
| `MonthlySpend` | `double` | `3240.0` | Current month's spending passed to `UsageMeter.Used`. |
| `MonthlyLimit` | `double` | `5000.0` | Monthly spending cap passed to `UsageMeter.Total`. |
| `Transactions` | `IReadOnlyList<WalletTransaction>?` | `null` | Recent transaction rows; falls back to five sample transactions when `null` or empty. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `WalletTransaction` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Merchant` | `string` | `—` | Merchant or counterparty name displayed on the row's primary line. |
| `Category` | `string` | `—` | Spend category label paired with `Timestamp` on the secondary line. |
| `Timestamp` | `string` | `—` | Formatted date and time string for the transaction. |
| `Amount` | `double` | `—` | Signed transaction amount (negative for charges, positive for credits/rebates). |
| `Pending` | `bool` | `false` | Optional flag indicating whether the authorization is still pending settlement. |

## Related

- [Wallet stack](/arc/wallet-stack): Stacked multi-card wallet selector when users manage several cards.
- [Credit top-up](/arc/credit-topup): Top-up purchase flow using a saved payment method.
- [Spend alert](/arc/spend-alert): Budget threshold and spend notification configuration block.
- [Delivery tracker](/arc/delivery-tracker): Five-stage order tracking card with route diagram and scan history.
- [Seat map](/arc/seat-map): Interactive venue seat picker with price-tier legend and fee summary.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Commerce/WalletCard.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
