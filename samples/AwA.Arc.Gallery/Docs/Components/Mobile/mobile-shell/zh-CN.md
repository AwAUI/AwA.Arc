---
title: "壳层与导航"
summary: "六个移动端原生页面壳层与导航控件：Page、Navbar、Tabbar、Toolbar、NavigationStack 与 SideDrawer。"
---

<Demo name="Phone Shell & Navigation (6 controls)" />

## 何时使用

`Mobile.Shell` 为触屏优先的移动应用提供完整页面骨架与层级导航体系：`Page`（安全区域、软键盘避让、可滚动主体及页眉/页脚/浮层插槽）、`Navbar`（标准或 iOS 风格 `LargeTitle` 大标题栏与 `44 px` 返回按钮）、`Tabbar`（带 `SelectionGlider` 滑动高亮与数字徽标的底部标签栏）、`Toolbar`（紧凑 `44 px+` 操作工具条）、`NavigationStack`（支持推入/弹出与左边缘视差侧滑返回的页面栈）以及 `SideDrawer`（左右侧滑抽屉）。

- **多层级推入/弹出导航**：将根 `Page` 放入 `NavigationStack`，通过 `Push(...)`、`Pop()` 或 `PopToRoot()` 推进或回退页面，同时支持从左侧 `24 px` 边缘（`EdgeWidth = 24`）手势侧滑返回。
- **底部主标签栏应用结构**：在 `Page.Footer` 中放置 `Tabbar`，配置不超过 5 个 `TabbarItem` 目标页及实时 `BadgeCount`（超过 `99` 自动显示 `"99+"`）。
- **刘海屏安全区与软键盘避让**：将 `KeyboardInsetSource` 绑定到 `Page.KeyboardSource`，并搭配 `SafeAreaTop` / `SafeAreaBottom`，自动抬升底部栏避免内容被屏幕键盘遮挡。
- **侧边抽屉菜单**：使用 `SideDrawer`（`Edge = SideDrawerEdge.Left | Right`）包裹 `NavigationStack`，提供侧滑关闭、遮罩点击关闭与焦点锁定。

## 何时不用

- **桌面端窗口标题栏或停靠工作区布局**：请使用[窗口](/arc/arc-window)、[停靠布局](/arc/dock-layout)或[侧边栏](/arc/sidebar)。
- **同一页面内的横向标签页切换**：请使用[标签页](/arc/tabs)或[流式标签页](/arc/fluid-tab-control)。
- **临时模态表单或多档位底部弹层**：请使用[移动端弹层与通知](/arc/mobile-overlays)中的 `ModalPage`、`Sheet` 与 `ActionSheet`。

## 用法

安装 `AwAUI.Arc.Mobile` 并在应用启动时注册一次 Arc 主题令牌与移动端控件：

```bash
dotnet add package AwAUI.Arc.Mobile
```

```csharp
ArcTheme.Register();
AwA.Arc.Mobile.ArcMobileControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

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

### 编程式 C# 用法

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

### 结构与联动机制

- **`Page`**：依次排布 `Header`（若 `Header` 为空但设置了 `Title`，会自动生成对应 `Navbar`）、可滚动主体（`Scrollable`）、`Footer`（自动应用 `Max(SafeAreaBottom, keyboardInset)` 底部内边距）以及 `Overlay` 浮层插槽（`pointer-events-none absolute inset-0 z-40`）。
- **`Navbar`**：顶部 `52 px` 导航栏，左侧为 `Leading` 与可选 `44 px` 返回按钮（`ShowBackButton` + `ChevronLeft` + `BackLabel`），中间为 `Title` / `Subtitle`，右侧为 `Trailing`；开启 `LargeTitle = true` 时会将标题移至下方 `28 px` 粗体大标题区。
- **`Tabbar`**：在 `role="tablist"` 内排布 `48 px+` 标签按钮，底部带有由 `SelectionGlider` 驱动的浅强调色滑块（`bg-accent-subtle/60`）与上限为 `"99+"` 的红色数字徽标，切换时触发 `HapticKind.Selection`。
- **`Toolbar`**：最小高度 `44 px` 的 `role="toolbar"` 工具条，包含左、中、右三个对齐槽位及可选 `Children`。
- **`NavigationStack`**：维护页面栈并提供 `Push(Node)`、`Pop()`、`PopToRoot()`、`CanGoBack`、`Depth` 与 `Top`。开启 `IsSwipeBackEnabled` 时，从左侧 `24 px` 边缘向右滑动会以 `ParallaxFraction = 0.3` 露出下层页面与暗色遮罩，松手后通过 `MomentumProjector`（`180 ms` 线性预测）判断弹出或以 `ArcSpring.Smooth` 弹回。
- **`SideDrawer`**：从 `SideDrawerEdge.Left` 或 `Right` 滑出宽度为 `DrawerWidth`（默认 `280 px`，最小 `180 px`，最大 `85vw`）的导航抽屉，支持拖拽关闭（达到 `Min(80, width * 0.35)` 提交）、点击遮罩关闭与 `Escape` 关闭。
- **`MobileBackNavigation`**：`NavigationStack` 注册在 `MobileBackPriority.Navigation`（`0`），`SideDrawer` 与模态弹层注册在 `MobileBackPriority.Overlay`（`1`），因此调用 `MobileBackNavigation.DispatchBack()` 时会优先关闭顶层抽屉或弹窗，再回退页面栈。

## 动效

- **无重建手势与弹簧动画**：`NavigationStack` 在侧滑返回期间直接通过 `SetStyleOverride` 更新顶层、底层视差页与遮罩透明度，取消返回时由 `MotionValue` 驱动 `ArcSpring.Smooth` 平滑复位；`SideDrawer` 同样在拖拽中直接更新 `translateX` 与遮罩透明度。
- **底部标签滑块**：`Tabbar` 借助 `SelectionGlider` 在 `ArcThemeManager.MotionLevel == ArcMotionLevel.Full` 时播放平滑切换，减弱或关闭动效时立即吸附到位。

## 无障碍与键盘

- **语义角色与地标**：`Navbar` 具备 `role="banner"`，`Toolbar` 具备 `role="toolbar"`，`Tabbar` 具备 `role="tablist"` / `role="tab"` 与 `aria-selected`，`SideDrawer` 在打开时通过 `FocusScope`（`Trapped = true`、`Loop = true`）锁定焦点并暴露 `role="dialog"`、`aria-modal="true"` 及 `aria-labelledby`（未提供 `Header` 时回退为 `"Navigation drawer"`）。
- **按钮可读名称**：`Navbar` 返回按钮自动将 `BackLabel`（默认 `"Back"`）设为 `aria-label`；置于 `Toolbar` 或 `Navbar` 中的 `IconButton` 也应始终设置清晰的 `AriaLabel`。

### 键盘交互

| 按键 | 适用控件 | 操作 |
| --- | --- | --- |
| `Tab` / `Shift+Tab` | 全部 / `SideDrawer` | 在 `Navbar`、`Toolbar`、`Page` 主体与 `Tabbar` 间移动焦点；`SideDrawer` 打开时焦点锁定在抽屉内部循环。 |
| `Enter` / `Space` | `Navbar` 返回、`Tabbar` | 触发 `OnBack` 返回回调或切换选中的 `Tabbar` 页面。 |
| `Escape` | `SideDrawer` | 当 `DismissOnBackdrop` 为 `true` 时关闭侧边抽屉。 |

## API 参考

### `Page`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string?` | `null` | 页面标题（写入 `data-title`；当 `Header` 为空时自动创建对应 `Navbar`）。 |
| `Header` | `Node?` | `null` | 顶部页眉节点，自动应用 `SafeAreaTop` 顶部安全区边距。 |
| `Footer` | `Node?` | `null` | 底部页脚节点，自动应用 `Max(SafeAreaBottom, keyboardInset)` 底部边距。 |
| `Overlay` | `Node?` | `null` | 限定在页面边界内的可选 `z-40` 浮层插槽。 |
| `SafeAreaTop` | `double` | `0` | 顶部安全区留白高度（px）。 |
| `SafeAreaBottom` | `double` | `0` | 底部安全区留白高度（px）。 |
| `KeyboardInset` | `double` | `0` | 静态底部软键盘遮挡高度（px）。 |
| `KeyboardSource` | `KeyboardInsetSource?` | `null` | 可观察软键盘高度数据源，与 `KeyboardInset` 取最大值生效。 |
| `Scrollable` | `bool` | `true` | 是否允许页面主体区域纵向滚动（`overflow-y-auto`）。 |
| `Children` | `NodeList?` | `null` | 页面主体内容节点。 |
| `Class` | `string?` | `null` | 合并到页面根容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

### `Navbar`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string?` | `null` | 导航栏主标题。 |
| `Subtitle` | `string?` | `null` | 显示在主标题下方的副标题。 |
| `LargeTitle` | `bool` | `false` | 为 `true` 时在 `52 px` 顶栏下方展开 `28 px` 粗体大标题区域。 |
| `ShowBackButton` | `bool` | `false` | 是否在左侧插槽显示带 `ChevronLeft` 与 `BackLabel` 的 `44 px` 返回按钮。 |
| `BackLabel` | `string` | `"Back"` | 返回按钮文本及其 `aria-label`。 |
| `OnBack` | `Action?` | `null` | 点击返回按钮时触发的回调。 |
| `Leading` | `Node?` | `null` | 位于返回按钮旁的自定义左侧内容插槽。 |
| `Trailing` | `Node?` | `null` | 自定义右侧操作插槽。 |
| `Class` | `string?` | `null` | 合并到导航栏根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

### `Tabbar`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<TabbarItem>?` | `null` | 底部导航目标标签集合（支持图标与角标数字）。 |
| `ActiveId` | `string?` | `null` | 受控模式下的当前激活标签 ID。 |
| `DefaultActiveId` | `string?` | `null` | 非受控模式下的初始激活标签 ID（默认回退至第一项）。 |
| `ActiveIdChanged` | `Action<string>?` | `null` | 切换底部标签时触发的回调。 |
| `Class` | `string?` | `null` | 合并到根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

### `Toolbar`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Leading` | `Node?` | `null` | 左侧操作插槽（`min-w-[44px]`）。 |
| `Center` | `Node?` | `null` | 居中标题或状态插槽。 |
| `Trailing` | `Node?` | `null` | 右侧操作插槽（`min-w-[44px]`）。 |
| `Children` | `NodeList?` | `null` | 追加到工具条中的可选自定义子节点。 |
| `Class` | `string?` | `null` | 合并到工具条根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

### `NavigationStack`

| 属性 / 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Root` | `Node?` | `null` | 根页面节点；替换 `Root` 引用会重置页面栈为该页。 |
| `IsSwipeBackEnabled` | `bool` | `true` | 是否启用左侧 `24 px` 边缘视差侧滑返回手势。 |
| `OnNavigated` | `Action<NavigationEventArgs>?` | `null` | 每次 `Push`、`Pop` 或 `PopToRoot` 后触发的回调。 |
| `Navigated` | `event EventHandler<NavigationEventArgs>?` | `—` | 与 `OnNavigated` 同步触发的标准 CLR 事件。 |
| `CanGoBack` | `bool` | `false` | 只读状态，当 `Depth > 1` 时为 `true`。 |
| `Depth` | `int` | `0` | 只读状态，返回当前栈内页面数量。 |
| `Top` | `Node?` | `null` | 只读状态，返回当前栈顶可见页面，栈空时为 `null`。 |
| `Class` | `string?` | `null` | 合并到栈容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

命令式方法：`Push(Node page)`、`Pop()`（返回 `bool`）、`PopToRoot()`（返回 `bool`）。

### `SideDrawer`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Open` | `bool?` | `null` | 受控抽屉展开状态。 |
| `DefaultOpen` | `bool` | `false` | 非受控初始展开状态。 |
| `OpenChanged` | `Action<bool>?` | `null` | 抽屉开关状态变更时触发的回调。 |
| `Edge` | `SideDrawerEdge` | `SideDrawerEdge.Left` | 抽屉滑出的屏幕边缘（`Left` 左侧或 `Right` 右侧）。 |
| `DrawerWidth` | `double` | `280` | 抽屉面板宽度（px，最小 `180`，最大 `85vw`）。 |
| `DismissOnBackdrop` | `bool` | `true` | 是否允许点击遮罩、侧滑、`Escape` 及系统返回关闭抽屉。 |
| `Header` | `Node?` | `null` | 抽屉面板顶部固定页眉插槽（自动绑定 `aria-labelledby`）。 |
| `DrawerContent` | `Node?` | `null` | 抽屉面板内部可滚动导航内容区。 |
| `Footer` | `Node?` | `null` | 抽屉面板底部固定页脚插槽。 |
| `Children` | `NodeList?` | `null` | 位于抽屉浮层下方的主应用页面内容。 |
| `Class` | `string?` | `null` | 合并到根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

## 配套类型

### `TabbarItem`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 与 `Tabbar.ActiveId` 匹配的唯一目标页标识符。 |
| `Label` | `string` | `—` | 显示在图标下方的简短标签文本。 |
| `Icon` | `SvgDocument?` | `null` | 可选 `22 px` 导航图标。 |
| `BadgeCount` | `int` | `0` | 数字提醒角标（`> 0` 时显示，超过 `99` 显示 `"99+"`）。 |
| `Disabled` | `bool` | `false` | 禁用点击切换至该目标标签。 |

### `KeyboardInsetSource`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `InsetHeight` | `double` | `0` | 当前底部软键盘遮挡高度（px）。 |
| `InsetChanged` | `event Action<double>?` | `—` | 调用 `Set(double height)` 更新高度时触发的事件。 |
| `Set(double height)` | `void` | `—` | 更新 `InsetHeight`（钳制 `>= 0`）并通知所有订阅的 `Page` 实例。 |

### `NavigationKind`（enum）与 `NavigationEventArgs`（class）

| 成员 | 类型 / 值 | 说明 |
| --- | --- | --- |
| `NavigationKind.Push` | `0` | 表示向导航栈推入了新页面。 |
| `NavigationKind.Pop` | `1` | 表示从导航栈弹出了一个或多个页面。 |
| `NavigationEventArgs.Kind` | `NavigationKind` | 导航转场类型（`Push` 或 `Pop`）。 |
| `NavigationEventArgs.Page` | `Node` | 转场完成后当前栈顶可见的 `Node`。 |

### `SideDrawerEdge`（enum）与 `MobileBackPriority`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `SideDrawerEdge.Left` | `0` | 抽屉锚定并从屏幕左侧边缘滑入。 |
| `SideDrawerEdge.Right` | `1` | 抽屉锚定并从屏幕右侧边缘滑入。 |
| `MobileBackPriority.Navigation` | `0` | 较低的返回优先级，供 `NavigationStack` 页面出栈使用。 |
| `MobileBackPriority.Overlay` | `1` | 较高的返回优先级，供 `SideDrawer`、`Sheet`、`Dialog`、`ActionSheet` 与 `ModalPage` 优先拦截关闭。 |

## 相关组件

- [触控操作按钮](/arc/mobile-actions)：放置于 `Navbar`、`Toolbar` 与 `Page` 中的 `Button` 与 `IconButton`。
- [弹层与通知](/arc/mobile-overlays)：与 `MobileBackNavigation` 协同工作的模态面板与弹窗。
- [列表与手势](/arc/mobile-lists)：托管在 `Page` 中的 `ListGroup`、`ListCell` 与 `PullToRefresh` 信息流。
- [停靠布局](/arc/dock-layout)：桌面端工作区壳层布局容器。

## 源码

- `src/AwA.Arc.Mobile/Shell/Page.cs`
- `src/AwA.Arc.Mobile/Shell/Navbar.cs`
- `src/AwA.Arc.Mobile/Shell/Tabbar.cs`
- `src/AwA.Arc.Mobile/Shell/Toolbar.cs`
- `src/AwA.Arc.Mobile/Shell/NavigationStack.cs`
- `src/AwA.Arc.Mobile/Shell/SideDrawer.cs`
- `src/AwA.Arc.Mobile/_Shared/MobileBackNavigation.cs`
- NuGet 包：`AwAUI.Arc.Mobile`
