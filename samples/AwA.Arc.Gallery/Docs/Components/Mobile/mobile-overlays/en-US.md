---
title: "Overlays & sheets"
summary: "6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast."
---

<Demo name="Overlays, Sheets & Notifications (6 controls)" />

## When to use

`Mobile.Overlays` — 6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.

- Use this family overview to choose among the individual Overlays & sheets controls listed in Children items.
- **Touch-first mobile layouts**: build 44 px minimum tap-target flows framed cleanly for iOS and Android ergonomics.
- **Native mobile navigation**: combine navbars, tabbars, stacks, side drawers, sheets, and wheel pickers with smooth gestures.

## When not to use

- Do not instantiate this family overview as a component; choose one of its child mobile controls.

## Usage

Install `AwAUI.Arc.Mobile` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Mobile
```

```csharp
ArcTheme.Register();
AwA.Arc.Mobile.ArcMobileControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: 6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.

## API reference

This mobile showcase page documents the following touch-native controls in `AwAUI.Arc.Mobile`:

### `Mobile action sheet`

6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CancelLabel` | `string?` | `"Cancel"` | Text used for the cancel label. |
| `DefaultOpen` | `bool` | `false` | Initial open state used before user interaction changes it. |
| `DismissOnBackdrop` | `bool` | `true` | Controls the dismiss on backdrop behavior or state. |
| `Message` | `string?` | `null` | Message text rendered by the component. |
| `Open` | `bool?` | `null` | Controlled open state; combine with the corresponding change callback to keep state synchronized. |
| `Title` | `string?` | `null` | Primary title displayed by the component. |
| `Actions` | `IReadOnlyList<ActionSheetItem>?` | `null` | Collection or structured actions data consumed by the component. |
| `OnActionInvoked` | `Action<ActionSheetItem>?` | `null` | Invoked when the action invoked event occurs; inspect the delegate signature for its event payload. |
| `OpenChanged` | `Action<bool>?` | `null` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile banner notification`

6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActionLabel` | `string?` | `null` | Text used for the action label. |
| `DefaultOpen` | `bool` | `false` | Initial open state used before user interaction changes it. |
| `Dismissible` | `bool` | `true` | Controls the dismissible behavior or state. |
| `Icon` | `SvgDocument?` | `null` | Optional icon rendered by the control. |
| `Message` | `string?` | `null` | Message text rendered by the component. |
| `Open` | `bool?` | `null` | Controlled open state; combine with the corresponding change callback to keep state synchronized. |
| `Title` | `string?` | `null` | Primary title displayed by the component. |
| `Tone` | `BannerTone` | `BannerTone.Info` | Selects the tone mode or option. |
| `OnAction` | `Action?` | `null` | Invoked when the control's primary action is triggered. |
| `OnDismiss` | `Action?` | `null` | Invoked when the dismiss event occurs; inspect the delegate signature for its event payload. |
| `OpenChanged` | `Action<bool>?` | `null` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile dialog`

6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CloseOnAction` | `bool` | `true` | Controls the close on action behavior or state. |
| `DefaultOpen` | `bool` | `false` | Initial open state used before user interaction changes it. |
| `DismissOnBackdrop` | `bool` | `false` | Controls the dismiss on backdrop behavior or state. |
| `Message` | `string?` | `null` | Message text rendered by the component. |
| `Open` | `bool?` | `null` | Controlled open state; combine with the corresponding change callback to keep state synchronized. |
| `Title` | `string?` | `null` | Primary title displayed by the component. |
| `Actions` | `IReadOnlyList<DialogAction>?` | `null` | Collection or structured actions data consumed by the component. |
| `OpenChanged` | `Action<bool>?` | `null` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile modal page`

6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultOpen` | `bool` | `false` | Initial open state used before user interaction changes it. |
| `Dismissible` | `bool` | `true` | Controls the dismissible behavior or state. |
| `Open` | `bool?` | `null` | Controlled open state; combine with the corresponding change callback to keep state synchronized. |
| `Presentation` | `ModalPagePresentation` | `ModalPagePresentation.Sheet` | Selects the presentation mode or option. |
| `ShowCloseButton` | `bool` | `true` | Controls whether the close button is visible. |
| `Title` | `string?` | `null` | Primary title displayed by the component. |
| `Footer` | `Node?` | `null` | Content slot for footer. |
| `LeadingAction` | `Node?` | `null` | Content slot for leading action. |
| `TrailingAction` | `Node?` | `null` | Content slot for trailing action. |
| `OpenChanged` | `Action<bool>?` | `null` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile sheet`

6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveDetentIndex` | `int?` | `null` | Controls the active detent index setting. |
| `DefaultDetentIndex` | `int` | `0` | Controls the default detent index setting. |
| `DefaultOpen` | `bool` | `false` | Initial open state used before user interaction changes it. |
| `DismissOnBackdrop` | `bool` | `true` | Controls the dismiss on backdrop behavior or state. |
| `Open` | `bool?` | `null` | Controlled open state; combine with the corresponding change callback to keep state synchronized. |
| `ShowGrabber` | `bool` | `true` | Controls whether the grabber is visible. |
| `Title` | `string?` | `null` | Primary title displayed by the component. |
| `Detents` | `double[]?` | `null` | Collection or structured detents data consumed by the component. |
| `ActiveDetentIndexChanged` | `Action<int>?` | `null` | Invoked after active detent index changes; inspect the delegate signature for the updated value or event payload. |
| `OpenChanged` | `Action<bool>?` | `null` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile toast`

6 mobile modal & notification overlays inside a phone viewport: ActionSheet, BannerNotification, Dialog, ModalPage, Sheet and Toast.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActionLabel` | `string?` | `null` | Text used for the action label. |
| `DefaultOpen` | `bool` | `false` | Initial open state used before user interaction changes it. |
| `Dismissible` | `bool` | `true` | Controls the dismissible behavior or state. |
| `Icon` | `SvgDocument?` | `null` | Optional icon rendered by the control. |
| `Message` | `string?` | `null` | Message text rendered by the component. |
| `Open` | `bool?` | `null` | Controlled open state; combine with the corresponding change callback to keep state synchronized. |
| `Tone` | `ToastTone` | `ToastTone.Default` | Selects the tone mode or option. |
| `OnAction` | `Action?` | `null` | Invoked when the control's primary action is triggered. |
| `OnDismiss` | `Action?` | `null` | Invoked when the dismiss event occurs; inspect the delegate signature for its event payload. |
| `OpenChanged` | `Action<bool>?` | `null` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
