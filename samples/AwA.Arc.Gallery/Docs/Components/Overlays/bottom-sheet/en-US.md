---
title: "Bottom sheet"
summary: "Bottom-docked modal sheet with multi-detent snapping, rubber-band overscroll, flick physics, and backdrop dismissal."
---

<Demo name="Preview" />

## When to use

`BottomSheet` is a modal panel that rises from the bottom edge of the viewport and optionally rests at one or more height fractions called detents. It suits focused mobile-first or secondary workflows where users benefit from seeing an initial peek of the content and expanding the sheet only when they need more detail.

- **Delivery and pickup options at checkout**: show the primary delivery slot at a compact peek height and let shoppers drag upward to inspect the full carrier schedule.
- **Filters on a list or catalog**: surface active filters in a quick sheet over a product grid or order table without navigating to a separate screen.
- **Share and export menus**: offer quick actions such as copying a link or inviting collaborators in a short sheet that dismisses with a downward flick.
- **Map and media details**: keep a delivery map or preview visible behind the sheet while users drag the header up to read stop lists or track metadata.

## When not to use

- **Centered blocking decisions and destructive confirmations**: use [Dialog](/arc/dialog) so the consequence and primary/cancel actions remain centered and immediately visible.
- **Side panels on wide desktop layouts**: use [Drawer](/arc/drawer) with `DrawerSide.Right` or `DrawerSide.Left` so the underlying list stays visible beside the detail view.
- **Small non-modal content anchored to one control**: use [Popover](/arc/popover), which aligns directly to its trigger without dimming the page.
- **One-line hints for icon buttons**: use [Tooltip](/arc/tooltip) instead of a full modal sheet.
- **Command menus**: use [Dropdown menu](/arc/dropdown-menu) or [Context menu](/arc/context-menu) for arrow-key navigable action lists.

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

```xml
@using AwA.Arc

<BottomSheet Title="Weekend in Lisbon"
             Description="Drag the handle downward or click the scrim to dismiss."
             Detents="@(new[] { 0.45, 0.92 })"
             ShowCloseButton="true"
             Trigger="@openTrigger">
    <Button Variant="@ButtonVariant.Ghost">Copy share link</Button>
    <Button Variant="@ButtonVariant.Ghost">Invite teammates</Button>
</BottomSheet>

@code {
    Node openTrigger => new Button
    {
        Variant = ButtonVariant.Secondary,
        Children = ["Open bottom sheet"],
    };
}
```

### C# usage

```csharp
using AwA.Arc;

var sheet = new BottomSheet
{
    Title = "Delivery options",
    Description = "Order 4417 ships from Berlin.",
    Detents = [0.45, 0.92],
    DefaultDetentIndex = 0,
    ShowCloseButton = true,
    Trigger = new Button
    {
        Variant = ButtonVariant.Secondary,
        Children = ["Change delivery slot"],
    },
    Children =
    [
        new Button { Variant = ButtonVariant.Ghost, Children = ["Tomorrow, 08:00 – 12:00 (Free)"] },
        new Button { Variant = ButtonVariant.Ghost, Children = ["Tomorrow, 17:00 – 20:00 (4.90 EUR)"] },
    ],
};
```

### Anatomy and detents

1. **Grabber handle**: a `56 × 20 px` hit target (`data-slot="arc-bottom-sheet-handle"`) wrapping a `36 × 5 px` rounded pill (`bg-border-strong`). Supports pointer dragging and keyboard stepping.
2. **Header** (`Title`, `Description`): optional heading and secondary description rendered below the grabber (`data-slot="arc-bottom-sheet-header"`).
3. **Close button** (`ShowCloseButton`): optional `32 px` circular close button positioned in the top-right header area (`aria-label="Close sheet"`).
4. **Body** (`Children`): vertically scrollable flex column (`overflow-y-auto`) containing the sheet actions or form controls.
5. **Surface & extension skirt**: raised modal surface (`max-w-[576px]`, `max-h-[92vh]`, `rounded-t-surface`) with a `160 px` bottom extension skirt so upward rubber-band overscroll never reveals a gap at the bottom edge.
6. **Scrim backdrop**: full-viewport dimming overlay (`data-slot="arc-bottom-sheet-backdrop"`) whose opacity scales continuously with downward drag distance.

When `Detents` is omitted, the sheet sizes to its intrinsic content height. When `Detents` is provided (for example `[0.45, 0.92]`), each fraction is clamped between `0.15` and `0.95` of viewport height (`15vh`–`95vh`), and `ActiveDetentIndex` / `DefaultDetentIndex` controls which stop is active.

### Controlled open and detent state

Use `Open` with `OpenChanged` for controlled visibility, or `DefaultOpen` for uncontrolled disclosure. Similarly, pair `ActiveDetentIndex` with `ActiveDetentIndexChanged` to synchronize detent changes triggered by drag gestures or keyboard navigation.

### Drag physics and dismissal

- **Upward overscroll**: dragging above the tallest detent (or upward on a single-detent sheet) applies `RubberBand.Apply` with a `120 px` maximum stretch.
- **Velocity projection**: releasing the pointer projects velocity over `200 ms` via `MomentumProjector` and snaps to the nearest detent (with a `320 px/s` flick threshold).
- **Dismissal**: dragging down past `32%` of a single-detent sheet's height, flicking downward faster than `320 px/s`, pulling below `55%` of the lowest multi-detent height, clicking the scrim backdrop, clicking the close button, or pressing `Escape` closes the sheet.

### Best practices

- **Lead with the primary choice**: place the most common action or summary in the lower peek area so users do not have to expand the sheet to understand its purpose.
- **Always provide a `Title`**: screen readers announce the sheet dialog using its title.
- **Keep a visible close path**: enable `ShowCloseButton="true"` or include an explicit cancel/done button alongside drag dismissal for users on trackpads or assistive technology.
- **Avoid stacking sheets**: keep one modal surface open at a time so focus management and `Escape` dismissal stay predictable.

### Design tokens

Tokens referenced by this component and its stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** animates sheet entrance/exit and settles dragged offsets with `ArcSpring.Smooth` (and CSS `--ease-arc-settle` transitions across detents), **Reduced** degrades transitions to short opacity crossfades without spatial slides, and **Off** snaps immediately.
- Scrim opacity updates continuously in real time during downward drags (`1.0 - dragY / sheetHeight`) and restores smoothly if the drag is cancelled or snaps back.

## Accessibility and keyboard

- Focus moves into the modal sheet on open, stays trapped within the sheet while open, and returns to the `Trigger` element on close.
- **ARIA attributes**: `aria-label` on the grabber (`"Resize or dismiss sheet"` when `Detents` is set, `"Dismiss sheet"` otherwise), `aria-label="Close sheet"` on the optional close button, and `aria-hidden="true"` on decorative pill/skirt elements.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus through interactive controls inside the sheet within the modal focus scope. |
| `ArrowUp` | Moves the focused grabber up to the next taller detent (when multiple `Detents` are configured). |
| `ArrowDown` | Moves the focused grabber down to the previous detent, or dismisses the sheet from the lowest detent. |
| `Home` | Jumps the focused grabber to the lowest detent (`index 0`). |
| `End` | Jumps the focused grabber to the tallest detent. |
| `Enter` / `Space` | Cycles through detents on the grabber, or dismisses a single-detent sheet. |
| `Escape` | Closes the sheet and restores focus to the trigger. |

## API reference

Public properties and callbacks on `BottomSheet`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveDetentIndex` | `int?` | `null` | Controlled active detent index into `Detents`. |
| `DefaultDetentIndex` | `int` | `0` | Initial detent index when uncontrolled. |
| `DefaultOpen` | `bool` | `false` | Initial open state used before user interaction changes it. |
| `Description` | `string?` | `null` | Supporting copy rendered beneath the title. |
| `Detents` | `double[]?` | `null` | Optional ascending viewport height fractions (e.g. `[0.45, 0.92]`). Omit for intrinsic content height. |
| `Open` | `bool?` | `null` | Controlled open state; pair with `OpenChanged` to synchronize state. |
| `ShowCloseButton` | `bool` | `false` | Optional 32 px circular close button aligned with the header. |
| `Title` | `string?` | `null` | Accessible sheet heading rendered below the drag handle. |
| `Trigger` | `Node?` | `null` | Element that opens the sheet when clicked. |
| `ActiveDetentIndexChanged` | `Action<int>?` | `null` | Raised when the active detent changes via drag or keyboard. |
| `OpenChanged` | `Action<bool>?` | `null` | Invoked when the open state changes. |
| `Children` | `NodeList?` | `null` | Scrollable sheet body content. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the sheet surface. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root content element. |

## Related

- [Dialog](/arc/dialog): Centered modal surface with scrim backdrop, Arc surface radius, and spring entrance.
- [Drawer](/arc/drawer): Edge-docked sliding modal panel supporting Left, Right, Top, and Bottom sides.
- [Popover](/arc/popover): Anchored floating panel with collision flipping and directional popup animation.
- [Hover card](/arc/hover-card): Rich preview card triggered on hover/focus with configurable open and close delays.
- [Hover card profile](/arc/hover-card-profile): Rich user profile card with avatar, role badge, bio, stats, and follow toggle.

## Source

- `src/AwA.Arc.Primitives/Overlays/BottomSheet.cs`
- NuGet package: `AwAUI.Arc`
