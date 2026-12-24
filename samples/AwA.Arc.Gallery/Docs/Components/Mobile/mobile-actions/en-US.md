---
title: "Touch actions"
summary: "44px-minimum mobile touch-target action controls with tactile press feedback, loading states, and haptics: Button and IconButton."
---

<Demo name="Touch Actions (2 controls)" />

## When to use

`AwA.Arc.Mobile` provides two touch-first action triggers engineered for mobile viewports, tablet surfaces, and desktop touch simulators: `Button` and `IconButton`. Both enforce a `44 px × 44 px` minimum touch target (`MinTouchTarget = 44`), stamp `data-touch-target="44"`, play tactile press scaling (`arc-mobile-press`), and trigger platform cues through `Haptics.Trigger(...)` on tap.

- **Primary and secondary mobile CTAs**: use `Button` with `ButtonVariant.Filled`, `ButtonVariant.Tinted`, or `ButtonVariant.Plain` inside form footers, onboarding cards, and bottom sheets.
- **Destructive mobile confirmations**: set `Destructive = true` on `Button` to apply danger colors and switch tap feedback from `HapticKind.Light` to `HapticKind.Warning`.
- **Async submit buttons**: toggle `IsLoading = true` to swap the optional `Icon` for an `ArcSpinner`, set `aria-busy="true"`, and suppress duplicate taps while awaiting a network call.
- **Navigation bars, toolbars, and floating actions**: use `IconButton` at `44 × 44` (`Plain`, `Tinted`, `Filled`) or `56 × 56` (`IconButtonVariant.Fab`) with a mandatory `AriaLabel` for icon-only actions.

## When not to use

- **Desktop-first compact buttons** (`32 px`–`36 px` heights with desktop hover density): use [Button](/arc/button) from `AwAUI.Arc`.
- **Segmented toggle bars or multi-button groups**: use [Button group](/arc/button-group) or [Mobile selection](/arc/mobile-selection) (`Segmented`).
- **Press-and-hold destructive confirmations** requiring a timed ring fill: use [Hold to confirm](/arc/hold-to-confirm).
- **Split primary + dropdown action triggers**: use [Split button](/arc/split-button).

## Usage

Install `AwAUI.Arc.Mobile` and register Arc theme tokens and mobile controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Mobile
```

```csharp
ArcTheme.Register();
AwA.Arc.Mobile.ArcMobileControls.Register();
// Optional native haptics bridge:
// Haptics.Platform = myPlatformHaptics;
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Mobile

<div class="flex flex-col gap-3">
    <Button Label="Continue"
            Variant="ButtonVariant.Filled"
            FullWidth="true"
            OnClick="_ => Submit()" />

    <Button Label="Delete draft"
            Variant="ButtonVariant.Tinted"
            Destructive="true"
            OnClick="_ => DeleteDraft()" />

    <IconButton Icon="@ArcIcons.Plus"
                AriaLabel="Create item"
                Variant="IconButtonVariant.Fab"
                OnClick="_ => CreateItem()" />
</div>
```

### Programmatic C# usage

```csharp
using AwA.Arc;
using AwA.Arc.Mobile;
using MobileButton = AwA.Arc.Mobile.Button;
using MobileButtonVariant = AwA.Arc.Mobile.ButtonVariant;

var primary = new MobileButton
{
    Label = "Continue",
    Variant = MobileButtonVariant.Filled,
    FullWidth = true,
    OnClick = _ => Submit(),
};

var fab = new IconButton
{
    Icon = ArcIcons.Plus,
    AriaLabel = "Add item",
    Variant = IconButtonVariant.Fab,
    OnClick = _ => AddItem(),
};
```

### Anatomy and variants

- **`Button` variants (`ButtonVariant`)**:
  - `Filled`: solid accent pill (`border-accent bg-accent text-accent-foreground`)—or solid danger pill when `Destructive = true`—for the screen's primary action.
  - `Tinted`: soft translucent tint (`bg-accent-subtle text-accent`, or `bg-danger-subtle text-danger`) for secondary actions.
  - `Plain`: borderless text trigger (`bg-transparent text-accent`, or `text-danger`) for navbars, toolbars, and low-emphasis actions.
- **`IconButton` variants (`IconButtonVariant`)**:
  - `Plain` (`44 × 44`), `Tinted` (`44 × 44`), `Filled` (`44 × 44`), and `Fab` (`56 × 56` floating action circle with `shadow-floating` and `24 px` icon).

### Haptics and loading states

- **Haptic cues**: `Button` triggers `HapticKind.Light` on normal clicks and `HapticKind.Warning` when `Destructive = true`. `IconButton` triggers `HapticKind.Light`. When `Haptics.Platform` is `null` or `Haptics.IsEnabled` is `false`, triggers are safe no-ops.
- **Loading guard**: while `Button.IsLoading` is `true`, clicks call `e.PreventDefault()` so `OnClick` is suppressed and `aria-busy="true"` is exposed.
- **Disabled state**: setting `Disabled = true` disables pointer activation, drops opacity to `45%`, and sets `data-disabled="true"`.

## Motion

- **Tactile press scaling**: both controls apply the `.arc-mobile-press` utility class for immediate touch-down feedback alongside `focus-visible:ring-2` rings.
- **Loading spinner**: `Button` swaps its leading `Icon` for `ArcSpinner` while `IsLoading = true` without altering button height (`min-h-[44px]`).
- Honors `ArcThemeManager.MotionLevel`: **Full** plays tactile press transitions, **Reduced** minimizes scale motion, and **Off** snaps states immediately.

## Accessibility and keyboard

- **Guaranteed hit area**: every button enforces `min-h-[44px] min-w-[44px]` (`56 × 56` on `IconButtonVariant.Fab`) and `data-touch-target="44"` to satisfy Apple HIG and WCAG 2.2 touch-target guidelines.
- **Accessible names for `IconButton`**: always set `AriaLabel` on `IconButton` because icons render with `aria-hidden="true"`; `AriaLabel` is forwarded directly to `aria-label`.
- **Busy & disabled states**: `Button` exposes `aria-busy="true"` while `IsLoading` is active; both controls use native `type="button"` semantics and keyboard focus rings (`focus-visible:ring-2 focus-visible:ring-focus-ring`).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between enabled `Button` and `IconButton` controls. |
| `Enter` / `Space` | Activates the focused control (suppressed when `Disabled` or `Button.IsLoading` is `true`). |

## API reference

### `AwA.Arc.Mobile.Button`

Touch-first mobile button (`MinTouchTarget = 44`).

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Variant` | `ButtonVariant` | `ButtonVariant.Filled` | Visual prominence variant (`Filled`, `Tinted`, or `Plain`). |
| `Label` | `string?` | `null` | Visible text label rendered inside the button. |
| `Icon` | `SvgDocument?` | `null` | Optional `18 px` leading icon (replaced by `ArcSpinner` while `IsLoading` is `true`). |
| `FullWidth` | `bool` | `false` | Expands the button to `w-full` to span its parent container. |
| `Destructive` | `bool` | `false` | Applies danger colors (`bg-danger` / `text-danger`) and `HapticKind.Warning` tap feedback. |
| `IsLoading` | `bool` | `false` | Displays `ArcSpinner`, sets `aria-busy="true"`, and suppresses `OnClick` activation. |
| `Disabled` | `bool` | `false` | Disables pointer and keyboard activation and applies `45%` opacity. |
| `OnClick` | `Action<PointerEvent>?` | `null` | Callback invoked when tapped or activated while enabled and not loading. |
| `Children` | `NodeList?` | `null` | Optional custom child nodes appended after `Label`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the button root. |
| `Ref` | `Ref<Element>?` | `null` | Element reference exposing the mounted `<button>` element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered button element. |

### `AwA.Arc.Mobile.IconButton`

Touch-first `44 × 44` (or `56 × 56` FAB) icon button (`MinTouchTarget = 44`).

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Icon` | `SvgDocument?` | `null` | Icon rendered inside the circular button (`20 px` standard, `24 px` for `Fab`). |
| `AriaLabel` | `string?` | `null` | Accessible `aria-label` exposed to assistive technology. |
| `Variant` | `IconButtonVariant` | `IconButtonVariant.Plain` | Visual style and size (`Plain`, `Tinted`, `Filled`, or `Fab`). |
| `Disabled` | `bool` | `false` | Disables pointer and keyboard activation and applies `45%` opacity. |
| `OnClick` | `Action<PointerEvent>?` | `null` | Callback invoked when tapped or activated while enabled. |
| `Children` | `NodeList?` | `null` | Optional custom child content rendered inside the button. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the button root. |
| `Ref` | `Ref<Element>?` | `null` | Element reference exposing the mounted `<button>` element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered button element. |

## Supporting types

### `ButtonVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Filled` | `0` | Solid accent (or danger) pill button for the screen's primary call to action. |
| `Tinted` | `1` | Soft accent-tinted (or danger-tinted) pill button for secondary actions. |
| `Plain` | `2` | Borderless accent (or danger) text button for navigation bars, toolbars, and low-emphasis actions. |

### `IconButtonVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Plain` | `0` | `44 × 44` borderless icon trigger for navbars and toolbars. |
| `Tinted` | `1` | `44 × 44` circular soft accent-tinted icon trigger for secondary actions. |
| `Filled` | `2` | `44 × 44` solid accent circle with high-contrast icon for primary compact triggers. |
| `Fab` | `3` | `56 × 56` floating action button with `shadow-floating` elevation and `24 px` icon. |

### `HapticKind` (enum) & `Haptics` (static bridge)

| Member | Value | Description |
| --- | --- | --- |
| `Selection` | `0` | Subtle tick for changing a toggle, segment, radio, or wheel picker value. |
| `Light` | `1` | Light impact triggered by standard `Button`, `IconButton`, and sheet detent snaps. |
| `Medium` | `2` | Medium impact triggered when crossing pull-to-refresh or full-swipe thresholds. |
| `Heavy` | `3` | Heavy impact for decisive physical snaps. |
| `Success` | `4` | Notification cue for completed actions (e.g., PIN completion or success banners). |
| `Warning` | `5` | Notification cue triggered by `Destructive` mobile buttons and warning banners. |
| `Error` | `6` | Notification cue for failed validation or error banners. |

## Related

- [Shell & navigation](/arc/mobile-shell): `Page`, `Navbar`, `Tabbar`, `Toolbar`, `NavigationStack`, and `SideDrawer` that host mobile action buttons.
- [Overlays & sheets](/arc/mobile-overlays): `Dialog`, `ActionSheet`, `Sheet`, and `ModalPage` presenting mobile action flows.
- [Button](/arc/button): Desktop/general-purpose `AwAUI.Arc` button primitive.

## Source

- `src/AwA.Arc.Mobile/Actions/Button.cs`
- `src/AwA.Arc.Mobile/Actions/IconButton.cs`
- `src/AwA.Arc.Mobile/_Shared/Haptics.cs`
- NuGet package: `AwAUI.Arc.Mobile`
