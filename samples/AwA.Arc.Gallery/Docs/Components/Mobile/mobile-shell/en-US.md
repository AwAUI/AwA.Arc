---
title: "Shell & navigation"
summary: "Six touch-native mobile shell and navigation controls: Page, Navbar, Tabbar, Toolbar, NavigationStack, and SideDrawer."
---

<Demo name="Phone Shell & Navigation (6 controls)" />

## When to use

The `Mobile.Shell` family provides the structural chrome and hierarchical navigation stack for touch-first mobile apps: `Page` (safe areas, soft-keyboard inset, scrollable body, header/footer/overlay slots), `Navbar` (standard or iOS-style `LargeTitle` bar with `44 px` back button), `Tabbar` (bottom destination tabs with `SelectionGlider` and badges), `Toolbar` (compact `44 px+` action strip), `NavigationStack` (push/pop screen stack with left-edge swipe-back parallax), and `SideDrawer` (left/right slide-over navigation drawer).

- **Multi-screen push/pop flows**: mount a root `Page` inside `NavigationStack` and call `Push(...)`, `Pop()`, or `PopToRoot()` to drill into details while users swipe back from the `24 px` left edge (`EdgeWidth = 24`).
- **Top-level tabbed mobile apps**: place `Tabbar` inside `Page.Footer` with up to 5 `TabbarItem` destinations and live `BadgeCount` pills (`99+` cap).
- **Safe-area and keyboard avoidance**: bind `KeyboardInsetSource` to `Page.KeyboardSource` alongside `SafeAreaTop` / `SafeAreaBottom` so bottom footers and scrollable content stay clear of the on-screen keyboard.
- **Hamburger / workspace drawers**: wrap `NavigationStack` inside `SideDrawer` (`Edge = SideDrawerEdge.Left | Right`) with swipe-to-close gestures and `FocusScope` trapping.

## When not to use

- **Desktop window chrome or docked tool layouts**: use [Arc window](/arc/arc-window), [Dock layout](/arc/dock-layout), or [Sidebar](/arc/sidebar).
- **Horizontal page tabs within a single view**: use [Tabs](/arc/tabs) or [Fluid tab control](/arc/fluid-tab-control).
- **Temporary modal editors or multi-detent panels**: use [Mobile overlays](/arc/mobile-overlays) (`ModalPage`, `Sheet`, `ActionSheet`).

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

<SideDrawer Open="@_drawerOpen.Value"
            OpenChanged="v => _drawerOpen.Value = v"
            DrawerWidth="260">
    <Page Title="Workspace" SafeAreaTop="12" SafeAreaBottom="16">
        <Header>
            <Navbar Title="Workspace" LargeTitle="true" />
        </Header>
        <Footer>
            <Tabbar ActiveId="@_tab.Value"
                    ActiveIdChanged="id => _tab.Value = id"
                    Items="@_tabItems" />
        </Footer>
        <Toolbar Center="@(new Text("Ready"))" />
    </Page>
</SideDrawer>
```

### Programmatic C# usage

```csharp
using AwA.Arc;
using AwA.Arc.Mobile;
using AwAUI.UI;

NavigationStack? stack = null;

var homePage = new Page
{
    Title = "Home",
    Header = new Navbar { Title = "Home", LargeTitle = true },
    Footer = new Tabbar
    {
        DefaultActiveId = "home",
        Items =
        [
            new TabbarItem("home", "Home", ArcIcons.House),
            new TabbarItem("inbox", "Inbox", ArcIcons.Inbox, BadgeCount: 4),
            new TabbarItem("settings", "Settings", ArcIcons.Settings),
        ],
    },
    Children =
    [
        new Toolbar
        {
            Leading = new IconButton { Icon = ArcIcons.Menu, AriaLabel = "Menu" },
            Center = new Text("Workspace"),
            Trailing = new IconButton
            {
                Icon = ArcIcons.Plus,
                AriaLabel = "Push detail",
                OnClick = _ => stack?.Push(BuildDetailPage(stack)),
            },
        },
    ],
};

stack = new NavigationStack
{
    Root = homePage,
    OnNavigated = e => Console.WriteLine($"{e.Kind} -> stack depth {stack?.Depth}"),
};
```

### Anatomy and coordination

- **`Page`**: lays out `Header` (auto-creates a `Navbar` from `Title` if `Header` is null), `Scrollable` flex body, `Footer` (padded by `Math.Max(SafeAreaBottom, effectiveKeyboardInset)`), and `Overlay` (`pointer-events-none absolute inset-0 z-40`).
- **`Navbar`**: `52 px` top row with `Leading` (plus optional `44 px` `ShowBackButton` displaying `ChevronLeft` and `BackLabel`), centered `Title` / `Subtitle`, and `Trailing`; setting `LargeTitle = true` moves `Title` / `Subtitle` into a `28 px` bold header band beneath the top row.
- **`Tabbar`**: renders `48 px+` tab buttons inside `role="tablist"` with a gliding `SelectionGlider` highlight (`bg-accent-subtle/60`), `18 px` numeric badges (capping above `99` as `"99+"`), and `HapticKind.Selection` on switches.
- **`Toolbar`**: `44 px+` `role="toolbar"` strip arranging `Leading`, centered `Center`, and `Trailing` slots (plus optional `Children`).
- **`NavigationStack`**: maintains a page stack with `Push(Node)`, `Pop()`, `PopToRoot()`, `CanGoBack`, `Depth`, and `Top`. Interactive left-edge swipes (`EdgeWidth = 24 px`) reveal the underlying page at `ParallaxFraction = 0.3` with a dimming scrim and snap using `MomentumProjector` (`180 ms` linear projection) and `ArcSpring.Smooth`.
- **`SideDrawer`**: slides a `DrawerWidth` (`280 px` default, clamped `>= 180` and `max-w-[85vw]`) panel from `SideDrawerEdge.Left` or `Right` over `Children`, supports swipe-to-close (`>= Min(80, width * 0.35)`), scrim tap, and `Escape`.
- **`MobileBackNavigation`**: `NavigationStack` registers at `MobileBackPriority.Navigation` (`0`), while `SideDrawer` and modal overlays register at `MobileBackPriority.Overlay` (`1`) so `MobileBackNavigation.DispatchBack()` dismisses overlays before popping pages.

## Motion

- **Zero-rebuild swipe & spring physics**: `NavigationStack` updates `topLayer`, `underLayer`, and dimming scrim via `SetStyleOverride("transform", ...)` / `opacity` during drags and animates cancel snap-backs on `ArcSpring.Smooth` via `MotionValue`. `SideDrawer` updates panel `translateX` and scrim `opacity` directly via `SetStyleOverride`.
- **Gliding tab indicator**: `Tabbar` uses `SelectionGlider`, animating when `ArcThemeManager.MotionLevel == ArcMotionLevel.Full` and snapping immediately under Reduced or Off motion.

## Accessibility and keyboard

- **Roles & landmarks**: `Navbar` uses `role="banner"`, `Toolbar` uses `role="toolbar"`, `Tabbar` uses `role="tablist"` / `role="tab"` with `aria-selected`, and `SideDrawer` wraps its open panel in `FocusScope` (`Trapped = true`, `Loop = true`) with `role="dialog"`, `aria-modal="true"`, and `aria-labelledby` (or `"Navigation drawer"` fallback).
- **Accessible back & menu triggers**: `Navbar` back button sets `aria-label` to `BackLabel` (default `"Back"`). Always supply `AriaLabel` on `IconButton` triggers inside `Toolbar` or `Navbar`.

### Keyboard interaction

| Key | Control | Action |
| --- | --- | --- |
| `Tab` / `Shift+Tab` | All / `SideDrawer` | Moves focus across `Navbar`, `Toolbar`, `Page` body, and `Tabbar`; traps focus inside `SideDrawer` while open. |
| `Enter` / `Space` | `Navbar` back, `Tabbar` | Invokes `OnBack` or switches the active `Tabbar` tab. |
| `Escape` | `SideDrawer` | Closes the drawer when `DismissOnBackdrop` is `true`. |

## API reference

### `Page`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string?` | `null` | Screen title (`data-title`); auto-generates a `Navbar` when `Header` is `null`. |
| `Header` | `Node?` | `null` | Top header node padded by `SafeAreaTop`. |
| `Footer` | `Node?` | `null` | Bottom footer node padded by `Max(SafeAreaBottom, keyboardInset)`. |
| `Overlay` | `Node?` | `null` | Optional `z-40` overlay layer scoped inside the page bounds. |
| `SafeAreaTop` | `double` | `0` | Top safe-area inset in pixels. |
| `SafeAreaBottom` | `double` | `0` | Bottom safe-area inset in pixels. |
| `KeyboardInset` | `double` | `0` | Static bottom keyboard occlusion height in pixels. |
| `KeyboardSource` | `KeyboardInsetSource?` | `null` | Observable soft-keyboard height source merged with `KeyboardInset`. |
| `Scrollable` | `bool` | `true` | Enables vertical scrolling (`overflow-y-auto`) on the body region. |
| `Children` | `NodeList?` | `null` | Main screen body content. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the page root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Navbar`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string?` | `null` | Primary navigation title. |
| `Subtitle` | `string?` | `null` | Secondary subtitle shown beneath `Title`. |
| `LargeTitle` | `bool` | `false` | Renders `Title` / `Subtitle` as a `28 px` bold header row beneath the `52 px` bar. |
| `ShowBackButton` | `bool` | `false` | Displays a `44 px` back button (`ChevronLeft` + `BackLabel`) in the leading slot. |
| `BackLabel` | `string` | `"Back"` | Label and `aria-label` for the back button. |
| `OnBack` | `Action?` | `null` | Callback invoked when the back button is tapped. |
| `Leading` | `Node?` | `null` | Custom leading content rendered beside/after the back button. |
| `Trailing` | `Node?` | `null` | Custom trailing action slot. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the navbar root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Tabbar`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<TabbarItem>?` | `null` | Bottom destination tabs with icons and badge counts. |
| `ActiveId` | `string?` | `null` | Controlled active tab identifier. |
| `DefaultActiveId` | `string?` | `null` | Initial active tab identifier when uncontrolled (defaults to first item's `Id`). |
| `ActiveIdChanged` | `Action<string>?` | `null` | Callback invoked when the active tab changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the tabbar root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Toolbar`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Leading` | `Node?` | `null` | Leading action slot (`min-w-[44px]`). |
| `Center` | `Node?` | `null` | Centered title or status content slot. |
| `Trailing` | `Node?` | `null` | Trailing action slot (`min-w-[44px]`). |
| `Children` | `NodeList?` | `null` | Optional custom child nodes appended inside the toolbar. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the toolbar root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `NavigationStack`

| Property / Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Root` | `Node?` | `null` | Initial root screen node; replacing `Root` resets the stack to that page. |
| `IsSwipeBackEnabled` | `bool` | `true` | Enables interactive `24 px` left-edge swipe-back gesture with parallax preview. |
| `OnNavigated` | `Action<NavigationEventArgs>?` | `null` | Callback invoked after every `Push`, `Pop`, or `PopToRoot`. |
| `Navigated` | `event EventHandler<NavigationEventArgs>?` | `—` | CLR event raised alongside `OnNavigated`. |
| `CanGoBack` | `bool` | `false` | Read-only indicator that `Depth > 1`. |
| `Depth` | `int` | `0` | Read-only number of pages currently on the stack. |
| `Top` | `Node?` | `null` | Read-only currently visible top page, or `null` when empty. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the stack container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

Imperative methods: `Push(Node page)`, `Pop()` (returns `bool`), `PopToRoot()` (returns `bool`).

### `SideDrawer`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Open` | `bool?` | `null` | Controlled drawer open state. |
| `DefaultOpen` | `bool` | `false` | Initial open state when uncontrolled. |
| `OpenChanged` | `Action<bool>?` | `null` | Callback invoked when open state changes. |
| `Edge` | `SideDrawerEdge` | `SideDrawerEdge.Left` | Screen edge (`Left` or `Right`) from which the drawer enters. |
| `DrawerWidth` | `double` | `280` | Drawer panel width in pixels (clamped `>= 180`, capped at `85vw`). |
| `DismissOnBackdrop` | `bool` | `true` | Enables scrim tap, swipe-to-close, `Escape`, and `MobileBackNavigation` dismissal. |
| `Header` | `Node?` | `null` | Optional sticky top header inside the drawer panel (`aria-labelledby`). |
| `DrawerContent` | `Node?` | `null` | Scrollable navigation body rendered inside the drawer panel. |
| `Footer` | `Node?` | `null` | Optional sticky bottom footer inside the drawer panel. |
| `Children` | `NodeList?` | `null` | Main app content rendered behind the drawer overlay. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the drawer root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `TabbarItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique destination identifier matched against `Tabbar.ActiveId`. |
| `Label` | `string` | `—` | Short label rendered beneath the icon. |
| `Icon` | `SvgDocument?` | `null` | Optional `22 px` destination icon. |
| `BadgeCount` | `int` | `0` | Numeric notification badge (`> 0` visible; `> 99` displays `"99+"`). |
| `Disabled` | `bool` | `false` | Disables selecting this tab destination. |

### `KeyboardInsetSource` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `InsetHeight` | `double` | `0` | Current bottom keyboard occlusion height in pixels. |
| `InsetChanged` | `event Action<double>?` | `—` | Raised whenever `Set(double height)` updates `InsetHeight`. |
| `Set(double height)` | `void` | `—` | Updates `InsetHeight` (clamped `>= 0`) and notifies subscribed `Page` controls. |

### `NavigationKind` (enum) & `NavigationEventArgs` (class)

| Member | Type / Value | Description |
| --- | --- | --- |
| `NavigationKind.Push` | `0` | Indicates a new screen was pushed onto the stack. |
| `NavigationKind.Pop` | `1` | Indicates one or more screens were popped back toward root. |
| `NavigationEventArgs.Kind` | `NavigationKind` | Whether the navigation transition was `Push` or `Pop`. |
| `NavigationEventArgs.Page` | `Node` | The newly visible top `Node` after the transition. |

### `SideDrawerEdge` (enum) & `MobileBackPriority` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `SideDrawerEdge.Left` | `0` | Drawer anchors to and slides from the left edge. |
| `SideDrawerEdge.Right` | `1` | Drawer anchors to and slides from the right edge. |
| `MobileBackPriority.Navigation` | `0` | Lower back-navigation priority tier used by `NavigationStack`. |
| `MobileBackPriority.Overlay` | `1` | Higher back-navigation priority tier used by `SideDrawer`, `Sheet`, `Dialog`, `ActionSheet`, and `ModalPage`. |

## Related

- [Touch actions](/arc/mobile-actions): `Button` and `IconButton` controls placed in `Navbar`, `Toolbar`, and `Page` screens.
- [Overlays & sheets](/arc/mobile-overlays): Modal sheets and dialogs coordinating with `MobileBackNavigation`.
- [Lists & gestures](/arc/mobile-lists): `ListGroup`, `ListCell`, and `PullToRefresh` feeds hosted inside `Page`.
- [Dock layout](/arc/dock-layout): Desktop workspace shell layout primitive.

## Source

- `src/AwA.Arc.Mobile/Shell/Page.cs`
- `src/AwA.Arc.Mobile/Shell/Navbar.cs`
- `src/AwA.Arc.Mobile/Shell/Tabbar.cs`
- `src/AwA.Arc.Mobile/Shell/Toolbar.cs`
- `src/AwA.Arc.Mobile/Shell/NavigationStack.cs`
- `src/AwA.Arc.Mobile/Shell/SideDrawer.cs`
- `src/AwA.Arc.Mobile/_Shared/MobileBackNavigation.cs`
- NuGet package: `AwAUI.Arc.Mobile`
