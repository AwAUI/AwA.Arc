---
title: "Card mirror form"
summary: "Payment form mirroring live onto a realistic card that flips to show the CVV on focus, with animated brand detection."
---

<Demo name="Test checkout" />

## When to use

`CardMirrorForm` — Payment form mirroring live onto a realistic card that flips to show the CVV on focus, with animated brand detection.

- Use when you need payment form mirroring live onto a realistic card that flips to show the CVV on focus, with animated brand detection.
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

`CardMirrorForm` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Payment form mirroring live onto a realistic card that flips to show the CVV on focus, with animated brand detection.
- Brand detection wipes a new material across the card from the logo corner (ink blue for Visa, warm black for Mastercard, brushed platinum for American Express, paper white for Discover) while the network logo springs in.
- A glass lens glides between the printed fields as focus moves, and the card flips to its back for the security code, or stays on the front and frames the four digit code for American Express.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Payment form mirroring live onto a realistic card that flips to show the CVV on focus, with animated brand detection.
- A glass lens glides between the printed fields as focus moves, and the card flips to its back for the security code, or stays on the front and frames the four digit code for American Express.
- Hover tilts the card toward the pointer, dragging spins it and lands on the nearer face, and tapping a printed field focuses its input.
- **Semantic roles**: `alert`, `form`, `heading`, `status`.
- **ARIA attributes**: `aria-atomic`, `aria-busy`, `aria-describedby`, `aria-hidden`, `aria-invalid`, `aria-label`, `aria-labelledby`, `aria-level`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Delete` | Removes the selected item or deletes the following character. |

## Responsive and performance notes

- **Responsive**: Hover tilts the card toward the pointer, dragging spins it and lands on the nearer face, and tapping a printed field focuses its input.

## API reference

Public properties and callbacks on `CardMirrorForm`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Accent` | `Color?` | `null` | Color of the lens around the focused field, mixed with the card ink so it reads on every material. Defaults to the theme accent. |
| `DefaultValues` | `CardMirrorValues?` | `null` | Initial values, applied once on first build. Spaces in the number are ignored; expiry takes MMYY digits or "MM / YY". |
| `Issuer` | `string` | `"Fieldnote"` | Printed top left on the front and bottom left on the back of the card (default `"Fieldnote"`). |
| `MaskNumber` | `bool` | `true` | Mask the number on the mirrored card. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to the theme motion level). |
| `NamePlaceholder` | `string` | `"Your name"` | Printed on the card until a name is typed (default `"Your name"`). |
| `PendingLabel` | `string` | `"Processing"` | Shown with a spinner and announced while the task returned from OnSubmit is pending (default `"Processing"`). |
| `Speed` | `double` | `1` | Typing speed multiplier for test cards (default 1). |
| `SubmitLabel` | `string` | `"Pay $48.00"` | Submit button text (default `"Pay $48.00"`). Put the amount in it. |
| `SuccessLabel` | `string` | `"Paid"` | Shown with a check and announced with the brand and last four digits once the payment succeeds (default `"Paid"`). |
| `Tilt` | `bool` | `true` | Follow pointer movement with the card. |
| `Title` | `string` | `"Pay with card"` | Heading above the fields (default `"Pay with card"`). Pass an empty string to leave it out; the form is then named "Card details". |
| `TestCards` | `IReadOnlyList<CardMirrorTestCard>?` | `null` | Offer sample cards for a test checkout. |
| `OnBrandChange` | `Action<CardBrand>?` | `null` | Observe changes to the detected network. |
| `OnSubmit` | `Func<CardMirrorSubmit, Task>?` | `null` | Handle validated details and signal completion. |
| `Class` | `string?` | `null` | Extra Tailwind classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Inline styles applied to the root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `CardBrand` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Unknown` | `0` |  |
| `Visa` | `1` |  |
| `Mastercard` | `2` |  |
| `Amex` | `3` |  |
| `Discover` | `4` |  |

### `CardMirrorSubmit` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Number` | `string` | `—` | Text data supplied by the consuming application. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Month` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Year` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Cvc` | `string` | `—` | Text data supplied by the consuming application. |
| `Brand` | `CardBrand` | `—` | Structured data supplied by the consuming application. |
| `Last4` | `string` | `—` | Text data supplied by the consuming application. |

### `CardMirrorTestCard` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Number` | `string` | `—` | Text data supplied by the consuming application. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Expiry` | `string` | `—` | Text data supplied by the consuming application. |
| `Cvc` | `string` | `—` | Text data supplied by the consuming application. |

### `CardMirrorValues` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Number` | `string` | `—` | Text data supplied by the consuming application. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Expiry` | `string` | `—` | Text data supplied by the consuming application. |
| `Cvc` | `string` | `—` | Text data supplied by the consuming application. |

## Related

- [Holo card](/arc/holo-card): Pointer-tilting 5:7 rainbow holographic foil collector pass with parallax glitter.
- [Card to article](/arc/card-to-article): Summary card expanding smoothly into a full editorial article.
- [Control center](/arc/control-center): Compact quick-settings tile grid inspired by OS control centers.
- [Link unfurl](/arc/link-unfurl): Rich URL preview unfurl card with metadata and favicon.
- [Sheet stack](/arc/sheet-stack): Layered depth-scaled stacked modal sheets.

## Source

- `src/AwA.Arc.Special.Surfaces/Surfaces/CardMirrorForm.cs`
- NuGet package: `AwAUI.Arc.Special`
