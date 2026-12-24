---
title: "Wallet stack"
summary: "Interactive vertical stack of layered pass/payment cards."
---

<Demo name="WalletStack" />

## When to use

`WalletStack` — Interactive vertical stack of layered pass/payment cards.

- Use when you need interactive vertical stack of layered pass/payment cards.
- **Signature brand interactions**: add tactile glass, dock magnification, physics particles, or kinetic surfaces sparingly to hero flows.
- **High-craft product showcases**: elevate marketing pages, onboarding moments, or interactive explorers without breaking dark/light tokens.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`WalletStack` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Interactive digital wallet stack (Arc Wallet stack, design reference): brushed metal, guilloche black, frosted glass (with real compositor backdrop blur), and deep OKLCH color finishes; gold/silver EMV chip, contactless mark, embossed card number, orbit network mark, and pointer-tracked specular light.
- Zero DOM rebuilds occur during springs, hover, tilt, drags, count rolls, or activity transitions.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `button`, `group`, `region`.
- **ARIA attributes**: `aria-description`, `aria-expanded`, `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Interactive digital wallet stack (Arc Wallet stack, design reference): brushed metal, guilloche black, frosted glass (with real compositor backdrop blur), and deep OKLCH color finishes; gold/silver EMV chip, contactless mark, embossed card number, orbit network mark, and pointer-tracked specular light.
- **Responsive**: Hover to fan the deck and lift/tilt cards, drag vertically (1:1 with iOS rubber-banding and 0.2s momentum projection) or use arrow keys to cycle cards, and click/Enter to raise a card into its counting-up balance and staggered recent activity.
- **Responsive**: Zero DOM rebuilds occur during springs, hover, tilt, drags, count rolls, or activity transitions.

## API reference

Public properties and callbacks on `WalletStack`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Culture` | `CultureInfo?` | `null` | Culture used to format balances, activity amounts, and header integers (`en-US` when null). |
| `Currency` | `string` | `"USD"` | ISO 4217 currency code for balances and activity (default `"USD"`). |
| `CurrencySymbol` | `string` | `"$"` | Backwards-compatible currency symbol override when set to a value other than `"$"` with default Currency. |
| `IsFanEnabled` | `bool` | `true` | Whether hovering with a mouse fans the stack and lifts hovered cards (default true). |
| `IsTiltEnabled` | `bool` | `true` | Whether hovered cards tilt toward the mouse and shift their specular light (default true). |
| `Label` | `string` | `"Mira’s wallet"` | The heading above the stack, also its accessible name. |
| `Labels` | `WalletStackLabels?` | `null` | Optional localized labels override; when null, defaults resolve from the active localization catalogs. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to theme MotionLevel). |
| `Position` | `int?` | `null` | Optional initial/controlled index of the front card. |
| `SelectedCard` | `WalletStackCard?` | `null` | Optional initial/controlled open card. |
| `SelectedCardId` | `string?` | `null` | Optional initial/controlled open card id. |
| `Width` | `double?` | `null` | Optional explicit wallet width in px (defaults to max 296px; scales every cqw detail proportionally). |
| `Cards` | `IReadOnlyList<WalletStackCard>?` | `null` | Cards in stack order (index 0 in front). Defaults to Cards. |
| `OnCardSelectionChanged` | `Action<WalletStackCard, WalletStackCard>?` | `null` | Rich selection callback receiving `(oldCard, newCard)`. |
| `OnPositionChanged` | `Action<int, int, WalletStackCard>?` | `null` | Callback invoked when another card comes to the front: `(oldPosition, newPosition, frontCard)`. |
| `OnSelectedCardChanged` | `Action<WalletStackCard>?` | `null` | Backwards-compatible callback invoked when a card opens, switches, or returns to the stack. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentSelectedCard` | `WalletStackCard?` | `not extracted` | Read-only current selected card state exposed by the component. |
| `FrontIndex` | `int` | `not extracted` | Read-only front index state exposed by the component. |
| `IsOpen` | `bool` | `not extracted` | Read-only is open state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `WalletStackCard` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Issuer` | `string` | `—` | Text data supplied by the consuming application. |
| `Product` | `string` | `—` | Text data supplied by the consuming application. |
| `LastFour` | `string` | `—` | Text data supplied by the consuming application. |
| `Holder` | `string` | `—` | Text data supplied by the consuming application. |
| `Expires` | `string?` | `—` | Text data supplied by the consuming application. |
| `Material` | `WalletStackMaterial` | `—` | Structured data supplied by the consuming application. |
| `Balance` | `decimal` | `—` | Numeric value supplied by the consuming application. |
| `BalanceLabel` | `string` | `—` | Text data supplied by the consuming application. |
| `Transactions` | `IReadOnlyList<WalletStackTransaction>` | `—` | Collection data supplied by the consuming application. |
| `Tint` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `ShowNetwork` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `NetworkMark` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Artwork` | `Bitmap?` | `—` | Structured data supplied by the consuming application. |

### `WalletStackLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `CountBefore` | `Func<int, string>` | `—` | Text before the front card's number in the header count ("" in English). |
| `CountAfter` | `Func<int, string>` | `—` | Text after the front card's number in the header count, given total cards (" of 4"). |
| `AllCards` | `string` | `—` | The header pill button that returns the open card to the stack. |
| `ValidThru` | `string` | `—` | Small label printed above the expiry date on each card face. |
| `NetworkName` | `string` | `—` | Wordmark next to the built-in fictional network mark. |
| `KeyboardHint` | `string` | `—` | Keyboard hint describing the stack to screen readers. |
| `CardName` | `Func<WalletStackCard, int, int, string, string>` | `—` | Accessible name for one card given the card, its 1-based position, total count, and formatted balance. |
| `FrontAnnouncement` | `Func<WalletStackCard, int, int, string>` | `—` | Announcement when another card comes to the front. |
| `OpenAnnouncement` | `Func<WalletStackCard, string>` | `—` | Announcement when a card opens. |
| `ActivityName` | `Func<WalletStackCard, string>` | `—` | Accessible name of the open card's activity region. |
| `TransactionsName` | `Func<WalletStackCard, string>` | `—` | Accessible name of the open card's transaction list. |

### `WalletStackMaterial` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Metal` | `0` | Brushed metal: turned radial grain, fine horizontal brushing, and a soft glint. The default. |
| `Black` | `1` | A dark card with fine grain and an engraved guilloche rosette. |
| `Glass` | `2` | Frosted glass: cards and background behind show through, blurred and saturated. |
| `Color` | `3` | A deep solid color picked by Tint. |

### `WalletStackTransaction` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Merchant` | `string` | `—` | Text data supplied by the consuming application. |
| `Detail` | `string` | `—` | Text data supplied by the consuming application. |
| `Amount` | `decimal` | `—` | Numeric value supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Avatar` | `Bitmap?` | `—` | Structured data supplied by the consuming application. |
| `AvatarInitials` | `string?` | `—` | Text data supplied by the consuming application. |

## Related

- [Holo card](/arc/holo-card): Pointer-tilting 5:7 rainbow holographic foil collector pass with parallax glitter.
- [Card mirror form](/arc/card-mirror-form): Payment form mirroring live onto a realistic card that flips to show the CVV on focus, with animated brand detection.
- [Card to article](/arc/card-to-article): Summary card expanding smoothly into a full editorial article.
- [Control center](/arc/control-center): Compact quick-settings tile grid inspired by OS control centers.
- [Link unfurl](/arc/link-unfurl): Rich URL preview unfurl card with metadata and favicon.

## Source

- `src/AwA.Arc.Special.Surfaces/Surfaces/WalletStack.cs`
- NuGet package: `AwAUI.Arc.Special`
