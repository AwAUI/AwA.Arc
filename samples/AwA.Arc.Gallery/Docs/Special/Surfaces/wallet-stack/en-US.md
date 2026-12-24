---
title: "Wallet stack"
summary: "Interactive vertical deck of real-material payment cards that fans on hover, cycles on vertical drag, and lifts a card into its counting balance and recent activity."
---

<Demo name="WalletStack" />

## When to use

`WalletStack` displays a compact deck of payment cards, passes, or memberships the way a mobile wallet does. Every card renders in a distinct physical material (`Metal`, `Black`, `Glass` with real compositor backdrop blur, or `Color`) complete with EMV chip, contactless icon, embossed number, expiry, and pointer-tracked specular sheen. Hovering fans the stack upward and tilts the hovered card; dragging vertically cycles smoothly through cards with iOS rubber-band resistance; selecting a card lifts it to the top at `88%` scale while tucking remaining cards into a bottom pocket and revealing its counting-up balance and staggered recent transactions underneath.

- **Digital wallets and banking dashboards**: showcase 2–5 cards with realistic finishes and instant balance/activity drill-down.
- **Pass and membership pickers**: let users flip through passes or corporate cards where the open card updates `SelectedCard` / `SelectedCardId`.
- **Single-account quick inspection**: keep one card accessible at a time without cluttering the screen with parallel tables.

## When not to use

- **Large lists of accounts or cards**: past five or six cards a vertical pocket hides too many entries; use [Data grid](/arc/data-grid) or [Table](/arc/table).
- **Generic swipeable content cards**: when items are content slides rather than payment/pass cards, use [Card stack](/arc/card-stack).
- **Side-by-side balance comparison**: a stack inspects one card at a time; use [Metric card](/arc/metric-card) or [Wallet card](/arc/wallet-card).

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and Special Surfaces controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<WalletStack Label="Mira’s wallet"
             Currency="USD"
             Cards="@_cards"
             SelectedCardId="@_selectedId"
             OnCardSelectionChanged="@HandleCardSelection" />
```

### C#

```csharp
using AwA.Arc.Special;

var wallet = new WalletStack
{
    Label = "Mira’s wallet",
    Currency = "USD",
    Cards =
    [
        new WalletStackCard(
            Id: "current",
            Issuer: "Larkspur",
            Product: "Current account",
            LastFour: "5306",
            Holder: "Mira Castell",
            Expires: "08/29",
            Material: WalletStackMaterial.Metal,
            Balance: 2914.35m,
            BalanceLabel: "Available",
            Transactions:
            [
                new WalletStackTransaction("t1", "Pinecrest Power", "Electricity · This morning", -96.40m),
                new WalletStackTransaction("t2", "Harbor Roasters", "Coffee · Yesterday", -5.80m),
            ]),
    ],
    OnPositionChanged = (oldPos, newPos, card) => frontIndex.Value = newPos,
    OnSelectedCardChanged = card => openCard.Value = card,
};
```

### Materials, gestures, and localization

- **Card finishes (`WalletStackMaterial`)**: `Metal` (turned radial grain and soft glint), `Black` (fine grain and engraved guilloche rosette), `Glass` (frosted backdrop blur over cards behind it), and `Color` (directional shade from `Tint`). Supply custom `Artwork` (`Bitmap`) under the finish or override `NetworkMark` (`SvgDocument`), or hide the network mark with `ShowNetwork = false`.
- **Gestures & imperative control**: hover fans the stack and tilts cards up to `5°` (`IsFanEnabled`, `IsTiltEnabled`); vertical drag past `8px` cycles cards with `0.2s` momentum projection; clicking any visible card opens it, and pulling an open card downward closes it. Drive from code via `Next()`, `Previous()`, `GoTo(index)`, `Open(card/index)`, and `Close()`, or control via `Position`, `SelectedCard`, and `SelectedCardId`.
- **Currency & localization**: format money via `Currency` (ISO 4217 code), `Culture`, or `CurrencySymbol`, and customize all spoken and header copy via `WalletStackLabels`.
- **Proportional sizing**: scales up to `296px` wide (`Width` overrides), scaling every card detail proportionally down to narrow columns while preserving ID-1 proportions.

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Unified smooth spring**: fanning, hover lift (`8px`), pointer tilt, card cycling, and opening/closing all animate on `ArcMotionPresets.Smooth` (~`0.4s` visual duration without overshoot), preserving momentum across mid-flight interruptions.
- **Counting balance & staggered activity**: opening a card lifts it to `88%` scale while tucking remaining cards into the bottom pocket, counting up `Balance` and fading in the 3 latest transactions staggered at `80ms`, `136ms`, and `192ms`. Header counts roll `6px` vertically and swap smoothly with `"All cards"`.
- **Motion levels**: honors `MotionLevel` or `ArcThemeManager.MotionLevel`. Under **Reduced**, cards stay flat without tilt/light tracking, balances snap to their final amount, and activity rows crossfade; under **Off**, all transitions snap immediately.

## Accessibility and keyboard

- The deck exposes `role="group"` named by `Label` and described by `Labels.KeyboardHint`; only the front or open card stays in the `Tab` order, named with issuer, product, last four digits, position, and formatted balance (`aria-expanded`).
- Opening a card reveals the activity `region` (`Labels.ActivityName` and `Labels.TransactionsName`), and polite announcements report front-card changes and open cards. Keyboard focus draws a `2px` tilted ring around the active card.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Focuses the front card (or `"All cards"` pill then the open card when expanded). |
| `ArrowDown` / `ArrowRight` | Brings the next card forward (or opens the next card while one is open). |
| `ArrowUp` / `ArrowLeft` | Brings the previous card forward (or opens the previous card while one is open). |
| `Home` / `End` | Jumps to the first or last card in the deck. |
| `Enter` / `Space` | Opens the front card, or returns the open card to the stack. |
| `Escape` | Returns the open card to the stack while keeping focus on it. |

## API reference

Public properties and callbacks on `WalletStack`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Culture` | `CultureInfo?` | `null` | Culture used to format balances, transaction amounts, and counts (`en-US` when `null`). |
| `Currency` | `string` | `"USD"` | ISO 4217 currency code applied to balances and recent activity. |
| `CurrencySymbol` | `string` | `"$"` | Backwards-compatible currency symbol override when set to a value other than `"$"`. |
| `IsFanEnabled` | `bool` | `true` | Enables mouse hover fanning and `8px` card lift. |
| `IsTiltEnabled` | `bool` | `true` | Enables mouse hover 3D tilt and specular light tracking. |
| `Label` | `string` | `"Mira’s wallet"` | Heading above the wallet and accessible name of the card stack group. |
| `Labels` | `WalletStackLabels?` | `null` | Optional localization override (defaults resolve from active localization catalogs). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to `ArcThemeManager.MotionLevel`). |
| `Position` | `int?` | `null` | Initial or controlled index of the front card in the stack. |
| `SelectedCard` | `WalletStackCard?` | `null` | Initial or controlled open `WalletStackCard`. |
| `SelectedCardId` | `string?` | `null` | Initial or controlled open card `Id`. |
| `Width` | `double?` | `null` | Optional explicit wallet width in logical pixels (defaults to max `296px`). |
| `Cards` | `IReadOnlyList<WalletStackCard>?` | `null` | Cards ordered front to back (defaults to built-in sample deck). |
| `OnCardSelectionChanged` | `Action<WalletStackCard?, WalletStackCard?>?` | `null` | Selection callback passing `(oldCard, newCard)`. |
| `OnPositionChanged` | `Action<int, int, WalletStackCard?>?` | `null` | Raised when the front card changes: `(oldPosition, newPosition, frontCard)`. |
| `OnSelectedCardChanged` | `Action<WalletStackCard?>?` | `null` | Raised when a card opens, switches, or closes (`null` when returned to stack). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentSelectedCard` | `WalletStackCard?` | `null` | Read-only currently open `WalletStackCard`, or `null` when closed. |
| `FrontIndex` | `int` | `0` | Read-only index of the current front or open card. |
| `IsOpen` | `bool` | `false` | Read-only indicator that a card is currently lifted open. |

Public methods: `Next()`, `Previous()`, `GoTo(int index)`, `Open(WalletStackCard card)`, `Open(int index)`, `Close()`.

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full smooth deck springs, hover fan/tilt/light, balance count-up, and staggered transaction reveals. |
| `Reduced` | `1` | Reduced motion: keeps cards flat without tilt/light, snaps balance totals, and crossfades activity rows. |
| `Off` | `2` | Disables all motion and switches cards and open details immediately. |

### `WalletStackMaterial` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Metal` | `0` | Brushed metallic finish with turned radial grain and soft specular glint (default). |
| `Black` | `1` | Dark textured card finish with engraved guilloche rosette pattern. |
| `Glass` | `2` | Frosted translucent glass finish with real backdrop blur over cards behind it. |
| `Color` | `3` | Deep solid tinted finish shaded from `WalletStackCard.Tint`. |

### `WalletStackCard` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique stable card identifier used by `SelectedCardId` and selection tracking. |
| `Issuer` | `string` | `—` | Bank or issuer name printed on the card face and activity header. |
| `Product` | `string` | `—` | Card tier or account product subtitle. |
| `LastFour` | `string` | `—` | Last four digits displayed after masked PAN groups. |
| `Holder` | `string` | `—` | Cardholder name printed along the bottom edge. |
| `Expires` | `string?` | `null` | Optional expiry label (such as `"08/29"`). |
| `Material` | `WalletStackMaterial` | `Metal` | Card surface finish (`Metal`, `Black`, `Glass`, or `Color`). |
| `Balance` | `decimal` | `—` | Monetary balance formatted and counted up when the card opens. |
| `BalanceLabel` | `string` | `—` | Descriptive label paired with `Balance` (e.g. `"Available"`). |
| `Transactions` | `IReadOnlyList<WalletStackTransaction>` | `[]` | Recent transactions rendered beneath the open card (top 3 shown). |
| `Tint` | `Color?` | `null` | Base color used when `Material` is `WalletStackMaterial.Color`. |
| `ShowNetwork` | `bool` | `true` | Whether to render the card network mark in the bottom-right corner. |
| `NetworkMark` | `SvgDocument?` | `null` | Optional custom SVG network emblem replacing the built-in orbit mark. |
| `Artwork` | `Bitmap?` | `null` | Optional custom background image composited beneath the card finish. |

### `WalletStackTransaction` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable transaction row identifier. |
| `Merchant` | `string` | `—` | Merchant or counterparty name. |
| `Detail` | `string` | `—` | Secondary category and timestamp string (e.g. `"Coffee · This morning"`). |
| `Amount` | `decimal` | `—` | Signed transaction amount (positive credits render with `+`; negative charges with `−`). |
| `Icon` | `SvgDocument?` | `null` | Optional circular icon drawn on the left of the transaction row. |
| `Avatar` | `Bitmap?` | `null` | Optional avatar bitmap for peer-to-peer transactions. |
| `AvatarInitials` | `string?` | `null` | Optional fallback initials displayed inside the transaction badge. |

### `WalletStackLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `CountBefore` | `Func<int, string>` | `—` | Text prefix before the active card index in the header counter. |
| `CountAfter` | `Func<int, string>` | `—` | Text suffix after the active card index given total cards (e.g. `" of 4"`). |
| `AllCards` | `string` | `"All cards"` | Header pill label that returns the open card back to the stack. |
| `ValidThru` | `string` | `"Valid thru"` | Micro label printed above the expiry date on each card face. |
| `NetworkName` | `string` | `—` | Wordmark shown beside the built-in fictional network mark. |
| `KeyboardHint` | `string` | `—` | Keyboard instruction string bound as the stack's accessible description. |
| `CardName` | `Func<WalletStackCard, int, int, string, string>` | `—` | Formats a card's accessible name from card data, 1-based index, total count, and formatted balance. |
| `FrontAnnouncement` | `Func<WalletStackCard, int, int, string>` | `—` | Live announcement format when another card cycles to the front. |
| `OpenAnnouncement` | `Func<WalletStackCard, string>` | `—` | Live announcement format when a card is lifted open. |
| `ActivityName` | `Func<WalletStackCard, string>` | `—` | Accessible region label for the open card's activity panel. |
| `TransactionsName` | `Func<WalletStackCard, string>` | `—` | Accessible list label for the open card's recent transactions. |

## Related

- [Wallet card](/arc/wallet-card): Detailed single-card layout with freeze toggle and monthly spend meter.
- [Holo card](/arc/holo-card): Single 5:7 perspective holographic foil pass with 180° flip.
- [Card mirror form](/arc/card-mirror-form): Interactive payment card form with live brand detection and CVV flip.
- [Card stack](/arc/card-stack): Swipeable deck for general content cards rather than payment wallets.
- [Data grid](/arc/data-grid): Tabular multi-column grid when comparing many accounts at once.

## Source

- `src/AwA.Arc.Special.Surfaces/Surfaces/WalletStack.cs`
- NuGet package: `AwAUI.Arc.Special`
