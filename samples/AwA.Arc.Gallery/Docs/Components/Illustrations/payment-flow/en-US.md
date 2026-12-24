---
title: "Payment flow"
summary: "Two-rail card authorization and next-business-day settlement with chips slipping under cards and live fee deduction."
---

<Demo name="Authorization & next-business-day settlement" />

## When to use

`PaymentFlow` illustrates the complete lifecycle of a card payment across two rails: real-time authorization along the top rail (`Checkout → Stripe → Mastercard → Bank`, returning with an `✓ Approved` or `Declined` chip), followed by next-business-day settlement along the bottom rail where processor fees are deducted (`Amount − Fee`) before crediting `Your balance`. Use it on checkout help pages, payment integration guides, and merchant onboarding views.

- **Checkout help for declined cards**: show customers that the issuing bank approves or declines each transaction, clarifying when to contact their bank or retry with another card.
- **Payment provider integration docs**: visualize the configured charge `Amount`, `Currency`, processor `Fee`, and `AuthorizationMs` alongside tokenization, risk checks, and routing stages.
- **Merchant onboarding for payout timing**: explain why authorization finishes in roughly a second while net funds arrive in `Your balance` on the next business day after deducting fees.
- **Pricing and billing overview pages**: highlight end-to-end card processing and transparent fee deduction right next to pricing tiers.

## When not to use

- **Collecting a real payment amount or card details**: use [Money input](/arc/money-input) and standard form controls for user input. `PaymentFlow` is a non-editable illustration.
- **Plotting revenue, volume, or decline trends over time**: use [Bar chart](/arc/bar-chart) or [Line chart](/arc/line-chart) for real ledger data.
- **Reporting live status of an individual payment**: use [Alert](/arc/alert), [Badge](/arc/badge), or [Timeline](/arc/timeline) to show real transaction events and errors.
- **Searching or auditing past transactions**: use [Data grid](/arc/data-grid) or [Table](/arc/table) when users need sortable, filterable payment history.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and extra controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

Without extra configuration, `PaymentFlow` loops continuously every 15 seconds with `$42.50` gross charge, `$1.53` fee (`$40.97` net payout), and `$1,284.10` starting merchant balance.

```xml
@using AwA.Arc

<PaymentFlow Amount="42.50m"
             Fee="1.53m"
             InitialBalance="1284.10m"
             Currency="USD"
             HideSteps="false" />
```

```csharp
var flow = new PaymentFlow
{
    Amount = 128.50m,
    Fee = 3.98m,
    InitialBalance = 4820.00m,
    Currency = "EUR",
    MerchantName = "Atelier balance",
    DeclineEvery = 0,
    OnPaymentCompleted = (outcome, balance) =>
        Console.WriteLine($"{outcome}: balance {balance:N2}"),
};
```

### Anatomy

1. **Four top authorization cards**: `Checkout` (tap to pay), `Stripe` (processor checking risk), `Mastercard` (card network routing to issuer), and `Bank` (issuing bank checking funds and placing the hold), connected along the top wire (`TopWireY = 58`).
2. **Top authorization chip**: glides smoothly from `Checkout → Bank`, slipping underneath each card as its status badge updates, then returns right-to-left with an `✓ Approved` (emerald green) or `Declined` (danger red) pill repainting the wire.
3. **Bottom settlement rail**: drops vertically from `Bank`, rounds a 90° bend, passes through dashed vertical waypoints under `Mastercard` (`Cleared`) and `Stripe` (`Fee $1.53` — crossfading the chip from gross `Amount` to `NetAmount`), and enters `Your balance` (`MerchantName`).
4. **Merchant payout card** (`Your balance`): displays the live formatted `Balance` (`InitialBalance` rolling up smoothly as each approved settlement arrives).
5. **Bottom progress step row** (hidden when `HideSteps="true"`): tracks `Authorization` (`1.34s` / `AuthorizationMs`) on the left and `Settlement` (`Next business day`) on the right.

### Amount, currency, fee, and settlement frame

- `Currency` accepts ISO codes (`USD`, `EUR`, `GBP`, `JPY`, `CNY`, `KRW`, etc.) or single-character symbols. `JPY` and `KRW` format with zero decimals; other currencies format with two decimals via `FormatAmount(decimal)`.
- `NetAmount` is computed automatically as `Math.Max(0m, Amount - Fee)`.
- Set `DeclineEvery > 0` (e.g., `4`) to demonstrate periodic issuer declines; declined loops paint the return chip in danger tone, skip the settlement rail, and leave `Balance` unchanged. `DeclineEvery = 0` (default) approves and settles every cycle.

<Demo name="EUR settlement (reduced-motion still frame)" />

### Reacting to decisions and playback

- Subscribe to `OnPaymentCompleted` (`Action<PaymentOutcome, decimal>`) or `PaymentCompleted` (`EventHandler<PaymentCompletedEventArgs>`) to observe each decision as the issuer responds (`t >= 4.2s`).
- `Step` (`0`–`5` across `StepCount = 6`) and `OnStepChanged` / `StepChanged` report stage changes; `Play()`, `Pause()`, `TogglePlay()`, `SetSpeed(double)`, and `Restart()` provide imperative playback control.

### Reduced motion

Under `Reduced` or `Off` motion, `PaymentFlow` stops its timer immediately and renders the settled post-fee frame (`t = 10.85s` in the cycle), showing the net payout chip heading into `Your balance` alongside the static summary caption.

### Composition and shell properties

`PaymentFlow` inherits `Illustration` and supports `Class`, `Rest`, `Ref`, `Labels` (`PaymentFlowLabels`), `IsCaptionVisible`, `IsPlaybackButtonVisible`, and `MotionLevelOverride`.

### Design tokens

Tokens referenced by this component:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **15s two-rail cycle**: outbound authorization glides across the top rail (`0.55s`–`4.15s`), the approval/decline chip returns right-to-left (`4.30s`–`6.55s`), settlement drops down and crosses the fee waypoint (`7.35s`–`12.1s`), and the balance counter rolls up cleanly (`11.85s`–`12.85s`) with an ease-out curve.
- **Hover spring**: hovering any of the 5 cards smoothly slows the flow via a critically damped spring (`omega = 9.0`, target `0.35×`) and displays its hover detail tag.
- **Reduced / Off**: freezes immediately onto the post-fee settlement frame (`IsPoster = true`) with zero active timers.

## Accessibility and keyboard

- Exposes `role="region"`, `tabindex="0"`, `aria-label` (via `Label`, defaulting to `"Animated card payment flow showing authorization, approval, fee deduction, and merchant settlement"`), and `aria-description` synced to `CurrentCaption`.
- Outcome status is always reinforced with explicit text (`Approved` / `Declined`, `Cleared`, `Settled`) in addition to color.
- **Keyboard interaction**:

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus to or from the illustration container. |
| `Space` or `Enter` | Toggles playback (`Play` / `Pause`). |
| `R` | Restarts from step `0` and resets `Balance` to `InitialBalance`. |

## API reference

Public properties, events, and methods on `PaymentFlow`:

| Property / Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Amount` | `decimal` | `42.50` | Gross payment charge (`> 0`). |
| `Fee` | `decimal` | `1.53` | Processor fee deducted at settlement (`>= 0`). |
| `InitialBalance` | `decimal` | `1284.10` | Starting merchant balance before payouts accumulate. |
| `Currency` | `string` | `"USD"` | ISO currency code or symbol used by `FormatAmount`. |
| `MerchantName` | `string` | `"Your balance"` | Title rendered on the bottom-left payout card. |
| `CardLast4` | `string` | `"4242"` | Last four digits of the payment card. |
| `AuthorizationMs` | `int` | `1340` | Authorization duration shown in the bottom step row (`100`–`9990` ms). |
| `DeclineEvery` | `int` | `0` | Declines every N-th payment when `> 0`; `0` approves every loop. |
| `HideSteps` | `bool` | `false` | Hides the bottom Authorization / Settlement progress row when `true`. |
| `Labels` | `PaymentFlowLabels` | `PaymentFlowLabels` | Localized node titles, status strings, and fee formatters. |
| `AccentColor` | `Color?` | `Theme Accent` | Optional accent color override. |
| `Title` / `Badge` / `Caption` | `string?` | `null` | Optional title, badge, and static caption override. |
| `Label` | `string?` | `DefaultAccessibleLabel` | Accessible region name (`aria-label`). |
| `CanvasWidth` / `CanvasHeight` | `float` | `560 / 220` | Requested logical dimensions (stage scales from `880 × 282`, or `232` when `HideSteps = true`). |
| `DefaultPlaying` / `IsPlaying` / `Paused` | `bool / bool?` | `true / null / null` | Uncontrolled default and controlled playback state. |
| `Speed` | `double` | `1` | Playback speed multiplier (`0.25`–`4.0`). |
| `ShowControls` / `IsCaptionVisible` / `IsPlaybackButtonVisible` | `bool` | `true` | Toggles chrome visibility. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance override (`Full`, `Reduced`, or `Off`). |
| `OnPaymentCompleted` | `Action<PaymentOutcome, decimal>?` | `null` | Invoked when the issuer decides a payment `(outcome, projectedBalance)`. |
| `PaymentCompleted` | `event EventHandler<PaymentCompletedEventArgs>?` | `—` | Raised when the issuer decides a payment. |
| `IsPlayingChanged` | `Action<bool>?` | `null` | Invoked when playback pauses or resumes. |
| `OnStepChanged` / `StepChanged` | `Action / event` | `null` | Invoked when the active step (`0`–`5`) changes. |
| `OnPaint` | `Action<DrawingContext, Rect, float, IllustrationPalette>?` | `null` | Base `Illustration` custom paint callback. |
| `Class` / `Rest` | `string? / AttributeDictionary?` | `null` | Additional utility classes and forwarded attributes. |
| `NetAmount` | `decimal` | `read-only` | Net payout per approved payment (`Math.Max(0m, Amount - Fee)`). |
| `Balance` | `decimal` | `read-only` | Current accumulated merchant balance. |
| `PaymentCount` | `int` | `read-only` | Number of payments decided since start/restart. |
| `Step` / `StepCount` | `int` | `0 / 6` | Current stage (`0`–`5`) and total stage count (`6`). |
| `CurrentCaption` | `string` | `read-only` | Active caption string. |
| `CurrentlyPlaying` / `IsAnimating` / `IsPoster` | `bool` | `read-only` | Playback, timer, and poster state flags. |
| `HoveredNodeId` | `string?` | `read-only` | Active hovered card (`"checkout"`, `"processor"`, `"network"`, `"issuer"`, `"merchant"`), or `null`. |
| `PacketCount` / `SceneNodeCount` / `BuildCount` / `PaintCount` | `int` | `read-only` | Active packet count and diagnostic counters. |
| `FormatAmount(decimal)` | `string` | `—` | Formats any decimal amount with the configured `Currency` symbol or prefix. |

## Supporting types

### `PaymentOutcome` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Approved` | `0` | Issuer approved the authorization; funds settle along the bottom rail into `Your balance`. |
| `Declined` | `1` | Issuer declined the authorization; return chip signals failure and settlement is skipped. |

### `PaymentCompletedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Approved` | `bool` | `—` | True when the issuing bank approved the payment. |
| `Amount` | `decimal` | `—` | Gross `Amount` of the decided payment. |

### `PaymentFlowLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Terminal` / `TerminalMeta` / `TerminalHover` | `string` | `"Checkout"` / `"Tap to pay"` / `"A card or phone..."` | Checkout card title, initial status, and hover tag. |
| `Processor` / `ProcessorMeta` / `ProcessorHover` | `string` | `"Stripe"` / `"Processor"` / `"Checks risk..."` | Processor card title, initial status, and hover tag. |
| `Network` / `NetworkMeta` / `NetworkHover` | `string` | `"Mastercard"` / `"Card network"` / `"Routes it to the bank..."` | Card network card title, initial status, and hover tag. |
| `Issuer` / `IssuerMeta` / `IssuerHover` | `string` | `"Bank"` / `"Card issuer"` / `"Checks the balance..."` | Issuing bank card title, initial status, and hover tag. |
| `Merchant` / `MerchantHover` | `string` | `"Your balance"` / `"Receives the payout..."` | Merchant payout card title and hover tag. |
| `Authorizing` / `CheckingRisk` / `RiskChecked` / `RoutedToBank` / `FundsHeld` | `string` | `"Authorizing"` … `"Funds held"` | Live card status labels shown during outbound authorization. |
| `Approved` / `Declined` / `Cleared` / `Settled` | `string` | `"Approved"` … `"Settled"` | Decision and settlement waypoint status labels. |
| `AuthorizationPhase` / `SettlementPhase` / `SettlementTime` | `string` | `"Authorization"` / `"Settlement"` / `"Next business day"` | Labels for the bottom two-phase progress row. |
| `FeeText` | `Func<string, string>` | `fee => $"Fee {fee}"` | Formatter for the fee waypoint label (receives formatted fee string). |
| `Summary` | `string` | `"Approved in about a second..."` | Static summary caption shown under reduced motion. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full two-rail chip motion, fee crossfade, and balance roll-up. |
| `Reduced` | `1` | Reduced motion: renders the settled post-fee still frame without timers. |
| `Off` | `2` | Motion disabled: displays the static settlement snapshot immediately. |

## Related

- [Illustration](/arc/illustration): Reusable retained `DrawingSurface` host for animated Arc architectural illustrations.
- [Data flow](/arc/data-flow): Sources feed hollow dots into a Transform core where they morph into solid accent squares and fan out to destinations.
- [Multi-region failover](/arc/multi-region-failover): 2.5D isometric global load balancer with 6-instance regions, parabolic request arcs, health checks, and 6-step scrubber.
- [Vector search](/arc/vector-search): Tilted 2.5D embedding plane where documents cluster by topic, link neighbors, hop graph paths, and rank Top-K matches.

## Source

- `src/AwA.Arc.Extras/Illustrations/PaymentFlow.cs`
- NuGet package: `AwAUI.Arc`
