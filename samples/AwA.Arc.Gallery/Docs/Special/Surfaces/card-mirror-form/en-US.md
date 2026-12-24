---
title: "Card mirror form"
summary: "Payment card form mirrored live onto a realistic ID-1 card that detects brands, wipes materials, tracks focus with a glass lens, and flips for CVV."
---

<Demo name="Test checkout" />

## When to use

`CardMirrorForm` pairs a validated payment form with a live 3D-tilting ID-1 card preview rendered on a retained `DrawingSurface`. Every digit drops into its embossed slot as the user types and regroups automatically by network (`4 4 4 4` for Visa, Mastercard, and Discover; `4 6 5` for American Express). Brand detection wipes the matching material across the card from the logo corner while the network emblem springs in, a frosted glass lens glides between fields as focus moves, and focusing the security code flips the card to its signature strip—or keeps American Express on the front while framing the 4-digit CID.

- **Checkout and subscription upgrade forms**: make card entry immediate and tactile while surfacing Luhn, expiry, and CVC validation clearly.
- **Test-mode and sandbox demos**: pass `TestCards` pills to auto-type realistic Visa, Mastercard, or Amex numbers field by field so reviewers can verify checkout flows quickly.
- **Interactive billing onboarding**: help customers locate the 3-digit back CVC versus the 4-digit front Amex CID visually.

## When not to use

- **Saved payment method selection**: when users pick from previously stored cards rather than typing new details, use [Wallet stack](/arc/wallet-stack) or [Wallet card](/arc/wallet-card).
- **Multi-step order review and shipping checkout**: embed or pair with [Checkout summary](/arc/checkout-summary) or [Payment flow](/arc/payment-flow) when collecting addresses, tax, and line items.
- **Single-line non-card inputs**: use [Input](/arc/input) or [Form field](/arc/form-field) for generic form fields.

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

<CardMirrorForm Title="Pay with card"
                Issuer="Fieldnote"
                SubmitLabel="Pay $48.00"
                OnBrandChange="@HandleBrandChanged"
                OnSubmit="@HandleSubmitAsync" />
```

### C#

```csharp
using AwA.Arc.Special;

var form = new CardMirrorForm
{
    Title = "Pay with card",
    Issuer = "Northwind",
    SubmitLabel = "Pay $48.00",
    DefaultValues = new CardMirrorValues(Name: "Emma Collins"),
    TestCards =
    [
        new("Visa", "4242424242424242", "Emma Collins", "1234", "123"),
        new("Mastercard", "5555555555554444", "Alex Chen", "1134", "123"),
        new("Amex", "378282246310005", "Maya Patel", "1034", "1234"),
    ],
    OnBrandChange = brand => activeBrand.Value = brand,
    OnSubmit = async payload =>
    {
        await paymentsApi.ChargeAsync(payload.Number, payload.Month, payload.Year, payload.Cvc);
    },
};
```

### Anatomy and card materials

1. **ID-1 card stage (`1.586:1` aspect)**: responsive from `280px` to `440px` wide; sits above the fields below `@min-[720px]` container width and beside the fields (`52%` column) at `720px` and wider.
2. **Network materials**: `Visa` wipes ink blue, `Mastercard` wipes warm black, `Amex` wipes brushed platinum, `Discover` wipes paper white, and `Unknown` rests in neutral graphite.
3. **Interactive card shortcuts**: tapping a printed field on the card focuses its corresponding `<Input>` (`cc-number`, `cc-name`, `cc-exp`, `cc-csc`). Dragging the card spins it freely and snaps to the nearer face; leaving focus on the number field rolls middle digits into masked dots when `MaskNumber` is `true`.
4. **Validation & submit states**: validates Luhn checksum, non-empty cardholder name, non-expired `MM / YY`, and 3- or 4-digit CVC on blur or submit. Returning a `Task` from `OnSubmit` drives `PendingLabel` (spinner), `SuccessLabel` (check + live announcement), or inline `role="alert"` error feedback when faulted.

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Digit drop & field lens**: digits drop and roll into their printed slots on damped springs (`s_dropSpring`, `s_rollSpring`), while a glass lens (`ArcMotionPresets.Morph`) glides smoothly to frame the active field.
- **Brand wipe & 3D flip**: brand changes sweep a material wipe from the logo corner while the badge springs in; focusing `Security code` flips the card `180°` (except `Amex`, which stays on front to frame the 4-digit CID).
- **Motion levels**: honors `MotionLevelOverride` or `ArcThemeManager.MotionLevel`. Under **Reduced** and **Off**, pointer tilt and light tracking disable and flips, digits, and lens positions settle without spatial bounce.

## Accessibility and keyboard

- The root container exposes `role="form"` named by `Title` (or `"Card details"` when `Title` is empty), while the mirrored `DrawingSurface` card is marked `aria-hidden="true"` so screen readers read only the real inputs.
- Inputs attach semantic `autocomplete` tokens (`cc-number`, `cc-name`, `cc-exp`, `cc-csc`), `aria-invalid` and `aria-describedby` error links, and a polite `aria-live="polite"` `role="status"` region announcing payment progress and completion.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves across card number, cardholder name, expiry, security code, test card pills, and submit button. |
| `Enter` | Submits and validates the card form from any input or the submit button. |
| `Backspace` / `Delete` | Deletes digits cleanly across auto-inserted spaces and expiry slashes without trapping the caret. |

## API reference

Public properties and callbacks on `CardMirrorForm`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Accent` | `Color?` | `null` | Color of the glass focus lens mixed with card ink (defaults to theme `--arc-accent`). |
| `DefaultValues` | `CardMirrorValues?` | `null` | Initial form values applied once on first build (`Expiry` accepts `MMYY` or `"MM / YY"`). |
| `Issuer` | `string` | `"Fieldnote"` | Issuer label printed top-left on the front and bottom-left on the back of the card. |
| `MaskNumber` | `bool` | `true` | Rolls middle card digits into dots when the card number input loses focus. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to `ArcThemeManager.MotionLevel`). |
| `NamePlaceholder` | `string` | `"Your name"` | Placeholder printed on the card until a cardholder name is entered. |
| `PendingLabel` | `string` | `"Processing"` | Button label and live status shown while the `OnSubmit` task is running. |
| `Speed` | `double` | `1` | Typing speed multiplier when auto-filling `TestCards` pills. |
| `SubmitLabel` | `string` | `"Pay $48.00"` | Submit button text. |
| `SuccessLabel` | `string` | `"Paid"` | Button label and live announcement shown when `OnSubmit` completes successfully. |
| `Tilt` | `bool` | `true` | Tilts the card toward the pointer and shifts specular light (disabled under reduced motion). |
| `Title` | `string` | `"Pay with card"` | Heading above the inputs; pass `""` to omit the visible heading and name the form `"Card details"`. |
| `TestCards` | `IReadOnlyList<CardMirrorTestCard>?` | `null` | Optional sample card pills rendered below the inputs for interactive testing and demos. |
| `OnBrandChange` | `Action<CardBrand>?` | `null` | Invoked whenever the detected `CardBrand` changes. |
| `OnSubmit` | `Func<CardMirrorSubmit, Task?>?` | `null` | Async validation handler receiving `CardMirrorSubmit`; faulted tasks show their error message below the button. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Optional inline CSS styles applied to the root element. |

Static helpers: `CardMirrorForm.DetectBrand(string digits)`, `CardMirrorForm.FormatCardNumber(string digits, CardBrand brand)`.

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full 3D flip, pointer tilt, material wipe, digit drop, and gliding glass lens springs. |
| `Reduced` | `1` | Reduced motion: disables pointer tilt and light tracking, settling card state cleanly without bounce. |
| `Off` | `2` | Disables all motion and snaps card states immediately. |

### `CardBrand` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Unknown` | `0` | Unrecognized or incomplete prefix rendered in neutral graphite with 4-4-4-4 grouping. |
| `Visa` | `1` | Visa network (`4...`) rendered in ink blue with 4-4-4-4 grouping and 3-digit back CVC. |
| `Mastercard` | `2` | Mastercard network (`51–55`, `2221–2720`) rendered in warm black with 4-4-4-4 grouping. |
| `Amex` | `3` | American Express (`34`, `37`) rendered in brushed platinum with 4-6-5 grouping and 4-digit front CID. |
| `Discover` | `4` | Discover network (`6011`, `65`, `644–649`) rendered in paper white with 4-4-4-4 grouping. |

### `CardMirrorSubmit` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Number` | `string` | `—` | Unformatted card number digits without spaces. |
| `Name` | `string` | `—` | Trimmed cardholder name string. |
| `Month` | `int` | `—` | Validated expiry month (`1..12`). |
| `Year` | `int` | `—` | Validated four-digit expiry year (`2000 + YY`). |
| `Cvc` | `string` | `—` | Validated 3- or 4-digit security code. |
| `Brand` | `CardBrand` | `—` | Detected payment card network. |
| `Last4` | `string` | `—` | Last four digits of the submitted card number. |

### `CardMirrorTestCard` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Pill button label shown below the form fields. |
| `Number` | `string` | `—` | Card number digits (spaces ignored) typed automatically into the number field. |
| `Name` | `string` | `""` | Cardholder name typed after the card number. |
| `Expiry` | `string` | `""` | Expiry digits (`MMYY` or `"MM / YY"`). |
| `Cvc` | `string` | `""` | Security code typed into the CVC/CID field. |

### `CardMirrorValues` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Number` | `string` | `""` | Initial card number (spaces ignored). |
| `Name` | `string` | `""` | Initial cardholder name. |
| `Expiry` | `string` | `""` | Initial expiry (`MMYY` or `"MM / YY"`). |
| `Cvc` | `string` | `""` | Initial security code digits. |

## Related

- [Holo card](/arc/holo-card): Pointer-tilting 5:7 rainbow holographic foil collector pass with parallax glitter.
- [Wallet stack](/arc/wallet-stack): Interactive vertical stack of layered pass and payment cards.
- [Wallet card](/arc/wallet-card): Single payment card summary with freeze toggle, spend meter, and transaction list.
- [Checkout summary](/arc/checkout-summary): Order line-item breakdown and totals card for full checkout screens.
- [Payment flow](/arc/payment-flow): Multi-method payment step block with card, invoice, and confirmation states.

## Source

- `src/AwA.Arc.Special.Surfaces/Surfaces/CardMirrorForm.cs`
- NuGet package: `AwAUI.Arc.Special`
