---
title: "Overlays & sheets"
summary: "Six touch-native mobile modal overlays and notifications: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet, and Toast."
---

<Demo name="Overlays, Sheets & Notifications (6 controls)" />

## When to use

The `Mobile.Overlays` family provides six touch-native overlays and transient notifications designed for `390 px` mobile viewports and desktop phone frames: `Sheet`, `ActionSheet`, `Dialog`, `ModalPage`, `BannerNotification`, and `Toast`. Modal controls (`Sheet`, `ActionSheet`, `Dialog`, `ModalPage`) trap keyboard focus inside `FocusScope`, integrate with `MobileBackNavigation` at `MobileBackPriority.Overlay`, and support gesture dismissal with haptic feedback.

- **Multi-step height filters & details**: use `Sheet` with normalized `Detents` (for example `[0.45, 0.85]`) so users can drag the `44 px` grabber between compact and expanded stops or dismiss downward.
- **Contextual command menus**: use `ActionSheet` (`Actions`, `CancelLabel`, `Destructive` rows) to present `52 px` tall grouped action choices anchored to the bottom edge.
- **Blocking alerts and destructive confirmations**: use `Dialog` (`role="alertdialog"`) with 2 side-by-side or N stacked `Button` actions (`DialogAction`).
- **Full-height mobile editors or creation flows**: use `ModalPage` (`ModalPagePresentation.Sheet` or `FullScreen`) with header `LeadingAction` / `TrailingAction`, `Footer`, and pull-down dismissal.
- **Transient status notifications**: anchor `BannerNotification` at the top (`BannerTone.Info | Success | Warning | Danger`, swipe-up dismiss) and `Toast` at the bottom (`ToastTone.Default | Success | Warning | Danger`, horizontal swipe dismiss).

## When not to use

- **Desktop modal dialogs, drawers, or popovers**: use [Dialog](/arc/dialog), [Drawer](/arc/drawer), [Bottom sheet](/arc/bottom-sheet), [Popover](/arc/popover), or [Toast](/arc/toast) from `AwAUI.Arc`.
- **Stacked multi-card sheet navigation**: use [Sheet stack](/arc/sheet-stack).
- **Root mobile screen navigation drawers**: use [Mobile shell](/arc/mobile-shell) (`SideDrawer` and `NavigationStack`).

## Usage

Install `AwAUI.Arc.Mobile` and register Arc theme tokens and mobile controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Mobile
```

```csharp
ArcTheme.Register();
AwA.Arc.Mobile.ArcMobileControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Mobile

<Sheet Open="@_sheetOpen.Value"
       OpenChanged="v => _sheetOpen.Value = v"
       Title="Filter options"
       Detents="@(new[] { 0.45, 0.85 })">
    <Switch Label="Show archived items" DefaultChecked="false" />
    <Button Label="Apply Filters"
            Variant="ButtonVariant.Filled"
            OnClick="_ => _sheetOpen.Value = false" />
</Sheet>

<BannerNotification Open="@_bannerOpen.Value"
                    OpenChanged="v => _bannerOpen.Value = v"
                    Title="Synced"
                    Message="All drafts backed up"
                    Tone="BannerTone.Success"
                    ActionLabel="View" />
```

### Programmatic C# usage

```csharp
using AwA.Arc;
using AwA.Arc.Mobile;
using MobileDialog = AwA.Arc.Mobile.Dialog;
using MobileToast = AwA.Arc.Mobile.Toast;
using MobileToastTone = AwA.Arc.Mobile.ToastTone;
using MobileButtonVariant = AwA.Arc.Mobile.ButtonVariant;

var actionSheet = new ActionSheet
{
    Open = _actionSheetOpen.Value,
    OpenChanged = v => _actionSheetOpen.Value = v,
    Title = "Share document",
    Actions =
    [
        new ActionSheetItem("Copy link", ArcIcons.Copy),
        new ActionSheetItem("Export PDF", ArcIcons.FileText),
        new ActionSheetItem("Delete", ArcIcons.Trash2, Destructive: true),
    ],
};

var dialog = new MobileDialog
{
    Open = _dialogOpen.Value,
    OpenChanged = v => _dialogOpen.Value = v,
    Title = "Archive project?",
    Message = "You can restore archived projects from settings at any time.",
    Actions =
    [
        new DialogAction("Cancel", MobileButtonVariant.Plain),
        new DialogAction("Archive", MobileButtonVariant.Filled, Destructive: true),
    ],
};

var toast = new MobileToast
{
    Open = true,
    Message = "Saved to mobile collection",
    Tone = MobileToastTone.Success,
};
```

### Anatomy and gesture interactions

- **`Sheet`**: clamps `Detents` stops between `0.15` and `0.96` (`vh` heights), exposes `SnapTo(int)`, `Expand()`, and `Collapse()`, supports upward rubber-band overscroll (`RubberStretch = 72`), snaps between stops at `±48 px` drag, dismisses at `84 px` below the lowest detent when `DismissOnBackdrop = true`, and binds `ArrowUp` / `ArrowDown` / `Escape` on the `44 px` grabber.
- **`ActionSheet`**: groups `52 px` action rows inside a rounded card (`rounded-[18px]`) with a separated `CancelLabel` pill beneath. Tapping any enabled action invokes its `OnClick`, `OnActionInvoked`, triggers `HapticKind.Light` (or `Warning` when `Destructive = true`), and closes the sheet.
- **`Dialog`**: renders centered `max-w-[340px]` alert card (`role="alertdialog"`); 2 actions lay out side-by-side (`grid-cols-2`), while 1 or 3+ actions stack vertically. `DismissOnBackdrop` defaults to `false` to prevent accidental dismissal of confirmations.
- **`ModalPage`**: renders a `Sheet` (`mt-4 rounded-t-[24px]`) with drag-to-dismiss grabber (`>= 100 px` downward drag) or edge-to-edge `FullScreen`, a `52 px` header (`LeadingAction`, `Title`, `TrailingAction` or `44 × 44` close button), scrollable body, and optional `Footer`.
- **`BannerNotification`**: top-anchored `role="status"` card (`aria-live="polite"`) with tone-matched icon (`CircleCheck`, `TriangleAlert`, `CircleAlert`, `Info`) and `Haptics` cue on open; vertical upward drag `<= -32 px` dismisses when `Dismissible = true`.
- **`Toast`**: bottom-anchored `role="status"` pill (`min-h-[48px]`) with optional tone icon, `ActionLabel` button, and horizontal swipe dismissal (`Math.Abs(offset) >= 64 px`).

### Framing inside a phone viewport

All six overlays default to `fixed inset-0` (or `fixed inset-x-0 top-0/bottom-0`) for full-viewport presentation. When embedding inside a phone preview frame (such as `MobilePhoneFrame`), override positioning via `Class="absolute inset-0 z-30"` (or `absolute inset-x-0 top-0 z-20`) so backdrops and sheets clip cleanly inside the device screen.

## Motion

- **Zero-rebuild gesture tracking**: `Sheet`, `ModalPage`, `BannerNotification`, and `Toast` apply live drag offsets and scrim fade opacities directly via `SetStyleOverrides` (`transform`, `opacity`) without rebuilding child trees during drags.
- **Entry styling**: modal panels, banners, and toast pills apply `.arc-mobile-sheet` transitions matching `ArcThemeManager.MotionLevel`.

## Accessibility and keyboard

- **Focus trapping & back navigation**: `ActionSheet`, `Dialog`, `ModalPage`, and `Sheet` wrap their roots in `<FocusScope Active="true" Loop="true" Trapped="true" />` and register with `MobileBackNavigation` at `MobileBackPriority.Overlay` so system/hardware back dismisses the topmost overlay before popping `NavigationStack`.
- **Dialog & status roles**: `Dialog` exposes `role="alertdialog"` with `aria-modal="true"`, `aria-labelledby`, and `aria-describedby`; `ActionSheet`, `ModalPage`, and `Sheet` expose `role="dialog"` and `aria-modal="true"`; `BannerNotification` and `Toast` expose `role="status"` and `aria-live="polite"`.
- **Labeled icon controls**: dismiss and grabber controls include explicit `aria-label` values (`"Dismiss notification"`, `"Close"`, `"Resize or dismiss sheet"`, `"Dismiss modal page"`).

### Keyboard interaction

| Key | Control | Action |
| --- | --- | --- |
| `Tab` / `Shift+Tab` | `ActionSheet`, `Dialog`, `ModalPage`, `Sheet` | Cycles focus strictly inside the active modal `FocusScope`. |
| `Escape` | `ActionSheet`, `Dialog`, `ModalPage`, `Sheet` | Closes the active overlay when `DismissOnBackdrop` / `Dismissible` is `true`. |
| `ArrowUp` / `ArrowDown` | `Sheet` grabber | Steps up to the next taller detent or down to the lower detent (dismisses at index `0` if `DismissOnBackdrop` is `true`). |

## API reference

### `ActionSheet`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Open` | `bool?` | `null` | Controlled open state. |
| `DefaultOpen` | `bool` | `false` | Initial open state when uncontrolled. |
| `OpenChanged` | `Action<bool>?` | `null` | Callback invoked when open state changes. |
| `Title` | `string?` | `null` | Optional small centered header title above the action rows. |
| `Message` | `string?` | `null` | Optional descriptive subtitle beneath `Title`. |
| `Actions` | `IReadOnlyList<ActionSheetItem>?` | `null` | Action rows displayed in the grouped card. |
| `CancelLabel` | `string?` | `"Cancel"` | Label for the separated bottom cancel pill (omit/null to hide). |
| `DismissOnBackdrop` | `bool` | `true` | Allows dismissing via scrim tap, `Escape`, or `MobileBackNavigation`. |
| `OnActionInvoked` | `Action<ActionSheetItem>?` | `null` | Callback invoked when an enabled action row is tapped. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the overlay root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `BannerNotification`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Open` | `bool?` | `null` | Controlled visibility state. |
| `DefaultOpen` | `bool` | `false` | Initial visibility state when uncontrolled. |
| `OpenChanged` | `Action<bool>?` | `null` | Callback invoked when visibility changes. |
| `Title` | `string?` | `null` | Bold banner heading. |
| `Message` | `string?` | `null` | Secondary body message beneath `Title`. |
| `Tone` | `BannerTone` | `BannerTone.Info` | Semantic tone (`Info`, `Success`, `Warning`, `Danger`) controlling icon, border, and haptics. |
| `Icon` | `SvgDocument?` | `null` | Custom icon overriding the default tone glyph. |
| `ActionLabel` | `string?` | `null` | Optional inline pill action button label. |
| `OnAction` | `Action?` | `null` | Callback invoked when the inline action button is tapped (also dismisses the banner). |
| `Dismissible` | `bool` | `true` | Enables swipe-up dismissal and renders the `44 × 44` close button. |
| `OnDismiss` | `Action?` | `null` | Callback invoked after user dismissal. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the overlay root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `AwA.Arc.Mobile.Dialog`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Open` | `bool?` | `null` | Controlled open state. |
| `DefaultOpen` | `bool` | `false` | Initial open state when uncontrolled. |
| `OpenChanged` | `Action<bool>?` | `null` | Callback invoked when open state changes. |
| `Title` | `string?` | `null` | Centered dialog title (`aria-labelledby`). |
| `Message` | `string?` | `null` | Centered dialog body copy (`aria-describedby`). |
| `Actions` | `IReadOnlyList<DialogAction>?` | `null` | Action buttons (2 render side-by-side; 1 or 3+ stack vertically). |
| `Children` | `NodeList?` | `null` | Custom body nodes inserted between `Message` and `Actions`. |
| `DismissOnBackdrop` | `bool` | `false` | Enables backdrop tap, `Escape`, and system-back dismissal (open dialog absorbs back regardless). |
| `CloseOnAction` | `bool` | `true` | Automatically closes the dialog after any `DialogAction` is clicked. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the overlay root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `ModalPage`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Open` | `bool?` | `null` | Controlled open state. |
| `DefaultOpen` | `bool` | `false` | Initial open state when uncontrolled. |
| `OpenChanged` | `Action<bool>?` | `null` | Callback invoked when open state changes. |
| `Title` | `string?` | `null` | Centered title in the `52 px` header bar. |
| `Presentation` | `ModalPagePresentation` | `ModalPagePresentation.Sheet` | `Sheet` (rounded top sheet with drag grabber) or `FullScreen`. |
| `LeadingAction` | `Node?` | `null` | Optional left header slot (e.g., Cancel button). |
| `TrailingAction` | `Node?` | `null` | Optional right header slot (replaces default close `IconButton`). |
| `Footer` | `Node?` | `null` | Optional sticky bottom footer slot. |
| `Dismissible` | `bool` | `true` | Enables grabber drag-down dismissal, backdrop tap (in `Sheet`), `Escape`, and back nav. |
| `ShowCloseButton` | `bool` | `true` | Renders a `44 × 44` close `IconButton` when `TrailingAction` is null. |
| `Children` | `NodeList?` | `null` | Scrollable page body content. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the overlay root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Sheet`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Open` | `bool?` | `null` | Controlled open state. |
| `DefaultOpen` | `bool` | `false` | Initial open state when uncontrolled. |
| `OpenChanged` | `Action<bool>?` | `null` | Callback invoked when open state changes. |
| `Title` | `string?` | `null` | Optional sheet header title. |
| `Detents` | `double[]?` | `null` | Normalized height stops (`0.15`–`0.96` fraction of `vh`, sorted ascending). |
| `ActiveDetentIndex` | `int?` | `null` | Controlled index into `Detents`. |
| `DefaultDetentIndex` | `int` | `0` | Initial detent index when uncontrolled. |
| `ActiveDetentIndexChanged` | `Action<int>?` | `null` | Callback invoked when the active detent index changes. |
| `ShowGrabber` | `bool` | `true` | Renders the `44 px` interactive drag/keyboard grabber handle. |
| `DismissOnBackdrop` | `bool` | `true` | Enables scrim tap, drag-down dismissal, `Escape`, and back navigation. |
| `Children` | `NodeList?` | `null` | Scrollable sheet body content. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the overlay root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

Imperative methods: `SnapTo(int index)`, `Expand()`, `Collapse()`.

### `AwA.Arc.Mobile.Toast`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Open` | `bool?` | `null` | Controlled visibility state. |
| `DefaultOpen` | `bool` | `false` | Initial visibility state when uncontrolled. |
| `OpenChanged` | `Action<bool>?` | `null` | Callback invoked when visibility changes. |
| `Message` | `string?` | `null` | Status message text rendered inside the pill. |
| `Tone` | `ToastTone` | `ToastTone.Default` | Visual tone (`Default`, `Success`, `Warning`, `Danger`) controlling the default status icon. |
| `Icon` | `SvgDocument?` | `null` | Custom icon overriding the tone glyph. |
| `ActionLabel` | `string?` | `null` | Optional trailing inline action label (e.g., `"Undo"`). |
| `OnAction` | `Action?` | `null` | Callback invoked when `ActionLabel` is tapped (also dismisses the toast). |
| `OnDismiss` | `Action?` | `null` | Callback invoked after user dismissal. |
| `Dismissible` | `bool` | `true` | Enables horizontal swipe-to-dismiss (`>= 64 px`). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the overlay root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ActionSheetItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Centered row label inside the action sheet card. |
| `Icon` | `SvgDocument?` | `null` | Optional `20 px` leading icon beside `Label`. |
| `Destructive` | `bool` | `false` | Styles the row with `text-danger` and triggers `HapticKind.Warning`. |
| `Disabled` | `bool` | `false` | Disables tapping and lowers opacity to `45%`. |
| `OnClick` | `Action?` | `null` | Callback invoked when this action row is selected. |

### `DialogAction` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Button text rendered in the dialog action bar. |
| `Variant` | `ButtonVariant` | `ButtonVariant.Filled` | Button prominence (`Filled`, `Tinted`, or `Plain`). |
| `Destructive` | `bool` | `false` | Applies destructive danger styling and warning haptic feedback. |
| `Disabled` | `bool` | `false` | Disables the button inside the dialog action bar. |
| `OnClick` | `Action?` | `null` | Callback invoked when this dialog button is tapped. |

### `BannerTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Info` | `0` | Neutral accent info banner with `ArcIcons.Info` and `HapticKind.Light`. |
| `Success` | `1` | Positive confirmation banner with `ArcIcons.CircleCheck` and `HapticKind.Success`. |
| `Warning` | `2` | Cautionary banner with `ArcIcons.TriangleAlert` and `HapticKind.Warning`. |
| `Danger` | `3` | Error/critical alert banner with `ArcIcons.CircleAlert` and `HapticKind.Error`. |

### `ModalPagePresentation` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Sheet` | `0` | Rounded top modal card (`mt-4`) with drag-down grabber and scrim tap dismissal. |
| `FullScreen` | `1` | Edge-to-edge full-height page without grabber or scrim tap dismissal. |

### `ToastTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Default` | `0` | Standard neutral toast pill (no default icon unless `Icon` is supplied). |
| `Success` | `1` | Success toast pill displaying `ArcIcons.CircleCheck` in success color. |
| `Warning` | `2` | Warning toast pill displaying `ArcIcons.TriangleAlert` in warning color. |
| `Danger` | `3` | Error toast pill displaying `ArcIcons.CircleAlert` in danger color. |

## Related

- [Shell & navigation](/arc/mobile-shell): `NavigationStack`, `SideDrawer`, and `MobileBackNavigation` coordination.
- [Touch actions](/arc/mobile-actions): `Button` and `IconButton` primitives used inside dialogs and sheets.
- [Selection & wheels](/arc/mobile-selection): `Picker` composes `Sheet` + `WheelPicker` for bottom-sheet option selection.
- [Bottom sheet](/arc/bottom-sheet): General `AwAUI.Arc` bottom sheet for non-mobile apps.
- [Dialog](/arc/dialog): General `AwAUI.Arc` modal dialog primitive.

## Source

- `src/AwA.Arc.Mobile/Overlays/ActionSheet.cs`
- `src/AwA.Arc.Mobile/Overlays/BannerNotification.cs`
- `src/AwA.Arc.Mobile/Overlays/Dialog.cs`
- `src/AwA.Arc.Mobile/Overlays/ModalPage.cs`
- `src/AwA.Arc.Mobile/Overlays/Sheet.cs`
- `src/AwA.Arc.Mobile/Overlays/Toast.cs`
- `src/AwA.Arc.Mobile/_Shared/MobileBackNavigation.cs`
- NuGet package: `AwAUI.Arc.Mobile`
