---
title: "Cart fly"
summary: "Add-to-cart system that lifts a snapshot of a product photo off its card along a parabolic arc into a spring-catching shopping bag with rolling badge digits."
---

<Demo name="Shop grid" />

## When to use

`CartFly` is a coordinated component family—comprising the `CartFly` scope root, `CartFlyCart` bag destination, and `CartFlyButton` add triggers—that gives storefront and catalog grids tangible spatial feedback when adding items. Pressing `CartFlyButton` updates the real cart count and `CountChanged` callback immediately, while `CartFly` captures a snapshot of the product image, launches it along a cubic Bézier arc on a single pointer-transparent `DrawingSurface` portal, and lands it into `CartFlyCart` at `93%` flight progress with additive bag catch impulses and rolling odometer badge digits (`ArcRollingDigits`).

- **E-commerce product grids and curated shops**: let shoppers add multiple products rapidly while watching each card's thumbnail arc into a sticky header bag without blocking clicks or shifting card layout.
- **Bundles, upsells, and multi-quantity rows**: set `Quantity="2"` (or higher) on `CartFlyButton` so a single press adds the full bundle count and increments the rolling badge on arrival.
- **Interactive bag triggers that open a cart drawer**: supply `OnClick` on `CartFlyCart` to turn the bag into a focusable button that opens a [Cart drawer](/arc/cart-drawer) or inline bag summary popover.
- **Passive header counters in dense rows**: omit `OnClick` on `CartFlyCart` to render a `role="img"` bag indicator with an accessible `"Cart, {countLabel}"` summary.

## When not to use

- **General asynchronous commits outside shopping flows**: use [Action button](/arc/action-button), which shows inline loading, success checkmarks, and error states without spatial flight.
- **Playful celebration feedback with no cart destination**: use [Celebrate button](/arc/celebrate-button) when an action needs particle or burst delight without a target bag counter.
- **Toggling an item in and out of a saved list**: use [Action swap](/arc/action-swap) for reversible states such as "Save" / "Saved" or "Follow" / "Following".
- **Off-screen or headless cart updates**: `CartFly` still commits `CountChanged` and `OnAdd` immediately, but if no bag destination is visible in the viewport, a plain [Button](/arc/button) or [Action button](/arc/action-button) is simpler.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

Mark each product card with `data-cart-fly-item="true"` and its photo container with `data-cart-fly-source="true"` so `CartFlyButton` automatically discovers the visual snapshot source:

```xml
@using AwA.Arc

<CartFly Count="@_count.Value" CountChanged="c => _count.Value = c">
    <header class="flex items-center justify-between">
        <span>Storefront</span>
        <CartFlyCart LabelText="Bag" OnClick="_ => OpenCartDrawer()" />
    </header>

    <div data-cart-fly-item="true" class="flex flex-col gap-3 rounded-panel border border-border p-3">
        <div data-cart-fly-source="true" class="aspect-[4/3] overflow-hidden rounded-[14px]">
            <img src="/images/linen-throw.jpg" alt="Linen throw" />
        </div>
        <CartFlyButton Name="Linen throw"
                       Label="Add to cart"
                       AddedLabel="Added"
                       Variant="CartFlyButtonVariant.Primary" />
    </div>
</CartFly>

@code {
    readonly State<int> _count = new(0);
    void OpenCartDrawer() { }
}
```

### Programmatic C# usage

```csharp
var sourceRef = new Ref<Element>();

var cartFly = new CartFly
{
    DefaultCount = 0,
    CountChanged = total => SaveCartTotal(total),
    OnAdd = opts => AddOrderLine(opts.Name, opts.Quantity),
    Children =
    [
        new CartFlyCart { LabelText = "Bag", OnClick = _ => OpenBag() },
        new Div
        {
            Attributes = { ["data-cart-fly-item"] = "true" },
            Children =
            [
                new Div { Ref = sourceRef, Attributes = { ["data-cart-fly-source"] = "true" } },
                new CartFlyButton
                {
                    Name = "Stoneware carafe",
                    SourceRef = sourceRef,
                    Variant = CartFlyButtonVariant.Secondary,
                    Quantity = 1,
                },
            ],
        },
    ],
};
```

## Examples

### Dense grid & rapid catch

Quiet `CartFlyButtonVariant.Secondary` triggers in a dense product list feeding an icon-only `CartFlyCart` (`role="img"`). Rapid clicks stack consecutive catch impulses cleanly without restarting mid-animation, and crossing `9 → 10` smoothly widens the badge on `ArcSpringWidth` as `ArcRollingDigits` adds a tens column.

<Demo name="Dense grid & rapid catch" />

### Reduced motion

When `MotionLevelOverride` (or `ArcThemeManager.MotionLevel`) is `ArcMotionLevel.Reduced`, nothing launches airborne: the displayed count updates immediately, the badge fades cleanly, the bag stays stationary, and the button confirms with a plain fade.

<Demo name="Reduced motion" />

## Anatomy and states

### Component family roles

1. **`CartFly` (context root & portal)**: owns controlled/uncontrolled item count (`Count` / `DefaultCount`), tracks in-flight quantities so the visible badge stays synchronized with landed copies, announces additions in a hidden `aria-live="polite"` region immediately, and mounts a fixed `DrawingSurface` portal only while flights are active.
2. **`CartFlyCart` (bag destination)**: renders the bag icon (default `ArcIcons.ShoppingBag`), optional `Label` / `LabelText`, and an odometer-rolling badge (`ArcRollingDigits` inside `ArcSpringWidth`). Becomes an interactive `<button type="button">` when `OnClick` is set, or a `role="img"` container otherwise.
3. **`CartFlyButton` (trigger)**: resolves its launch element via `SourceRef`, `[data-cart-fly-source]` inside the closest `[data-cart-fly-item]`, or `data-cart-fly-source="{SourceKey}"` (falling back to the button itself), reserves a fixed width across `Label` and `AddedLabel` using a stacked CSS grid, and swaps to a self-drawing `ArcStrokeDraw` check for `ConfirmForMs` (`1600` ms default).

### Variants and source discovery

- **`CartFlyButtonVariant`**: `Primary` (high-contrast foreground fill) and `Secondary` (quiet bordered surface suited to dense lists).
- **Zero-shift confirmation**: re-pressing `CartFlyButton` while `AddedLabel` is visible increments the internal confirmation generation so the checkmark redraws and `ConfirmForMs` resets cleanly.
- **Per-instance motion override**: set `MotionLevelOverride` on `CartFly` to test or force `Full`, `Reduced`, or `Off` motion independently of global settings.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-md`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Parabolic trajectory & cropping**: launched snapshots lift `4.5%` off the card, crop smoothly to a square chip (`22px` target) along a cubic Bézier curve whose duration scales gently with distance (`580ms`–`860ms`), and drop into the bag opening from above.
- **Additive bag catch & source recoil**: the source card applies a subtle tactile recoil while each copy landing at `93%` flight progress adds velocity impulses into `CartFlyCart` (vertical dip, base-anchored squash/stretch, alternating rock, and badge pop) without cancelling in-progress springs.
- **Deterministic frame loop**: all flight and spring physics tick via `UIClock.ScheduleFrame`; under `Reduced` or `Off` motion (or when source/cart are off-screen), the count updates immediately without launching airborne copies.

## Accessibility and keyboard

- **`CartFly` live region**: updates a screen-reader-only `aria-live="polite"` `aria-atomic="true"` span immediately on press using `Announce` (default `"{name} added to cart. {countLabel} in cart."`) without waiting for the animation to land.
- **`CartFlyCart`**: sets `aria-label` to `AriaLabel` or `"Cart, {countLabel}"` (where `CountLabel` defaults to `"empty"`, `"1 item"`, `"{n} items"`). Interactive bags render `<button type="button">` with `focus-visible:ring-2`; passive bags render `role="img"`.
- **`CartFlyButton`**: keeps `aria-label` stable (`"{Label}, {Name}"` or `Label`) and hides the visual confirmation swap inside `aria-hidden="true"` so screen readers do not re-announce the button name mid-press.

## API reference

### `CartFly`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Count` | `int?` | `null` | Controlled total item count in the cart; pair with `CountChanged`. |
| `DefaultCount` | `int` | `0` | Initial item count when `Count` is uncontrolled. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance override for `ArcThemeManager.MotionLevel`. |
| `Announce` | `Func<string?, int, string>?` | `null` | Custom polite live-region announcement formatter. |
| `CountChanged` | `Action<int>?` | `null` | Invoked immediately on press with the updated real count before the copy lands. |
| `CountLabel` | `Func<int, string>?` | `null` | Custom spoken count formatter (defaults to `"empty"`, `"1 item"`, `"{n} items"`). |
| `OnAdd` | `Action<CartFlyAddOptions>?` | `null` | Invoked once per add with product name, image, source element, and quantity. |
| `Children` | `NodeList?` | `null` | Descendant tree containing one `CartFlyCart` and any number of `CartFlyButton` triggers. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the optional wrapper `div`. |
| `Style` | `string?` | `null` | Optional inline CSS styles applied to the wrapper `div`. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the wrapper `div` (renders a fragment when no wrapper props are supplied). |

### `CartFlyCart`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AriaLabel` | `string?` | `null` | Accessible name override (defaults to `"Cart, {countLabel}"`). |
| `Icon` | `SvgDocument?` | `null` | Bag glyph rendered at `20px` (defaults to `ArcIcons.ShoppingBag`). |
| `Label` | `Node?` | `null` | Optional visible label node beside the bag icon. |
| `LabelText` | `string?` | `null` | Convenience string label beside the bag icon when `Label` is omitted. |
| `OnClick` | `Action<PointerEvent>?` | `null` | Makes the cart an interactive `<button type="button">`; omit to render `role="img"`. |
| `Ref` | `Ref<Element>?` | `null` | Element reference exposing the cart button or container (for example to restore focus after closing a drawer). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the cart root. |
| `Style` | `string?` | `null` | Optional inline CSS styles applied to the cart root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the cart root. |

### `CartFlyButton`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AddedLabel` | `string` | `"Added"` | Confirmation label displayed with a self-drawing check after press. |
| `ConfirmForMs` | `int` | `1600` | Milliseconds `AddedLabel` stays visible before returning to `Label`. |
| `Disabled` | `bool` | `false` | Disables pointer and keyboard activation (for example when sold out). |
| `Image` | `string?` | `null` | Optional image URL metadata passed to `OnAdd` (falls back to `src` inside the source element). |
| `Label` | `string` | `"Add to cart"` | Resting button label. |
| `Name` | `string?` | `null` | Product name used in `aria-label` (`"{Label}, {Name}"`) and live announcements. |
| `Quantity` | `int` | `1` | Number of units added per press (clamped to at least `1`). |
| `SourceKey` | `string?` | `null` | Optional key matching `data-cart-fly-source="{SourceKey}"` when outside a `[data-cart-fly-item]` wrapper. |
| `SourceRef` | `Ref<Element>?` | `null` | Explicit source element reference from which the snapshot launches. |
| `Variant` | `CartFlyButtonVariant` | `CartFlyButtonVariant.Primary` | Visual style (`Primary` filled or `Secondary` bordered). |
| `OnAdd` | `Action?` | `null` | Per-button callback invoked immediately on press to update external cart line items. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the button root. |
| `Ref` | `Ref<Element>?` | `null` | Element reference exposing the rendered button element. |
| `Style` | `string?` | `null` | Optional inline CSS styles applied to the button root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the button root. |

## Supporting types

### `CartFlyButtonVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Primary` | `0` | High-contrast filled primary trigger for hero product cards. |
| `Secondary` | `1` | Quiet bordered button suited to dense grids and multi-item rows. |

### `CartFlyAddOptions` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string?` | `—` | Product name supplied by `CartFlyButton.Name`. |
| `Image` | `string?` | `—` | Resolved image URL from `CartFlyButton.Image` or the source element's `src` attribute. |
| `Source` | `Element?` | `—` | Resolved source DOM element captured for the flight snapshot. |
| `Quantity` | `int` | `1` | Number of units added in this press. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full airborne parabolic snapshot flight, source recoil, and additive bag catch physics. |
| `Reduced` | `1` | Immediate count updates with plain fade transitions and no airborne flight. |
| `Off` | `2` | Instant count and label updates with all animations disabled. |

## Related

- [Cart drawer](/arc/cart-drawer): Slide-over shopping bag drawer commonly opened from `CartFlyCart.OnClick`.
- [Button](/arc/button): General-purpose primary, secondary, ghost, danger, and text button.
- [Action button](/arc/action-button): Stateful async submit trigger with inline spinner and completion check.
- [Action swap](/arc/action-swap): Multi-state morphing pill for persistent toggles such as Save / Saved.
- [Celebrate button](/arc/celebrate-button): Tactile celebration trigger with burst particles.

## Source

- `src/AwA.Arc.Primitives/Buttons/CartFly.cs`
- NuGet package: `AwAUI.Arc`
