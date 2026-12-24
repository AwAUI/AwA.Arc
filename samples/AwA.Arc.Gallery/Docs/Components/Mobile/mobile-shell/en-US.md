---
title: "Shell & navigation"
summary: "6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer."
---

<Demo name="Phone Shell & Navigation (6 controls)" />

## When to use

`Mobile.Shell` — 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.

- Use the family when building touch-native mobile navigation, page structure, tab bars, toolbars, or drawers.
- **Touch-first mobile layouts**: build 44 px minimum tap-target flows framed cleanly for iOS and Android ergonomics.
- **Native mobile navigation**: combine navbars, tabbars, stacks, side drawers, sheets, and wheel pickers with smooth gestures.

## When not to use

- Do not treat the family page as one component; choose the individual mobile-* component document for the control being composed.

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

- **Responsive**: 6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.

## API reference

This mobile showcase page documents the following touch-native controls in `AwAUI.Arc.Mobile`:

### `Mobile page`

6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `KeyboardInset` | `double` | `0` | Controls the keyboard inset setting. |
| `KeyboardSource` | `KeyboardInsetSource?` | `null` | Controls the keyboard source setting. |
| `SafeAreaBottom` | `double` | `0` | Controls the safe area bottom setting. |
| `SafeAreaTop` | `double` | `0` | Controls the safe area top setting. |
| `Scrollable` | `bool` | `true` | Controls the scrollable behavior or state. |
| `Title` | `string?` | `null` | Primary title displayed by the component. |
| `Footer` | `Node?` | `null` | Content slot for footer. |
| `Header` | `Node?` | `null` | Content slot for header. |
| `Overlay` | `Node?` | `null` | Content slot for overlay. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile navbar`

6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `BackLabel` | `string` | `"Back"` | Text used for the back label. |
| `LargeTitle` | `bool` | `false` | Controls the large title behavior or state. |
| `ShowBackButton` | `bool` | `false` | Controls whether the back button is visible. |
| `Subtitle` | `string?` | `null` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string?` | `null` | Primary title displayed by the component. |
| `Leading` | `Node?` | `null` | Content slot for leading. |
| `Trailing` | `Node?` | `null` | Content slot for trailing. |
| `OnBack` | `Action?` | `null` | Invoked when the back event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile tabbar`

6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveId` | `string?` | `null` | Text value controlling the component's active id content. |
| `DefaultActiveId` | `string?` | `null` | Text value controlling the component's default active id content. |
| `Items` | `IReadOnlyList<TabbarItem>?` | `null` | Items rendered or managed by the component. |
| `ActiveIdChanged` | `Action<string>?` | `null` | Invoked after active id changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile toolbar`

6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Center` | `Node?` | `null` | Content slot for center. |
| `Leading` | `Node?` | `null` | Content slot for leading. |
| `Trailing` | `Node?` | `null` | Content slot for trailing. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile navigation stack`

6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `IsSwipeBackEnabled` | `bool` | `true` | Controls whether the component is in the swipe back enabled state. |
| `Root` | `Node?` | `null` | Content slot for root. |
| `OnNavigated` | `Action<NavigationEventArgs>?` | `null` | Invoked when the navigated event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CanGoBack` | `bool` | `not extracted` | Read-only can go back state exposed by the component. |
| `Depth` | `int` | `not extracted` | Read-only depth state exposed by the component. |
| `Top` | `Node?` | `not extracted` | The currently visible top page, or null if the stack is empty. |

### `Mobile side drawer`

6 touch-native mobile shell controls inside a phone preview frame: Page, Navbar, Tabbar, Toolbar, NavigationStack and SideDrawer.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultOpen` | `bool` | `false` | Initial open state used before user interaction changes it. |
| `DismissOnBackdrop` | `bool` | `true` | Controls the dismiss on backdrop behavior or state. |
| `DrawerWidth` | `double` | `280` | Controls the drawer width setting. |
| `Edge` | `SideDrawerEdge` | `SideDrawerEdge.Left` | Selects the edge mode or option. |
| `Open` | `bool?` | `null` | Controlled open state; combine with the corresponding change callback to keep state synchronized. |
| `DrawerContent` | `Node?` | `null` | Content slot for drawer content. |
| `Footer` | `Node?` | `null` | Content slot for footer. |
| `Header` | `Node?` | `null` | Content slot for header. |
| `OpenChanged` | `Action<bool>?` | `null` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
