---
title: "列表与手势"
summary: "七个移动端原生列表与手势控件：ListGroup、ListCell、ListItem、SwipeableRow、PullToRefresh、InfiniteScroll 与 CarouselPager。"
---

<Demo name="Lists, Swipe & Paging (7 controls)" />

## 何时使用

`Mobile.Lists` 涵盖移动端分组设置列表、双行信息流条目、左右滑动操作行、下拉刷新容器、分页加载列表与横向吸附轮播。所有交互行与指示点均保证 `44 px` 最小触控热区（`data-touch-target="44"`），并将橡皮筋拖拽物理反馈与 `Haptics` 触感紧密结合。

- **移动端设置与偏好页**：组合 `ListGroup`（`Inset = true`，带 `Header` 与 `Footer` 说明）和键值对 `ListCell`（`Title`、`Value`、`ShowChevron`）。
- **消息与通知列表**：使用 `ListItem`（支持 `Title`、`Description`、`Selected` 勾选与 `ShowChevron`），并外包 `SwipeableRow` 实现左滑删除、右滑置顶等快捷操作。
- **动态信息流加载**：在列表外层包裹 `PullToRefresh`（`OnRefreshAsync`、`PullThreshold = 64`），并在底部接入 `InfiniteScroll`（`OnLoadMoreAsync`、`HasMore`、`HasError` 重试），形成完整的刷新与分页体验。
- **引导卡片与横向分页图集**：使用 `CarouselPager`（`Loop`、`ShowIndicators`、`GoTo(index)`）实现手势滑动翻页、可点击 `44 × 44` 圆点指示器及方向键切换。

## 何时不用

- **桌面端多列数据表或可排序网格**：请使用[表格](/arc/table)或[数据网格](/arc/data-grid)。
- **桌面或通用页面中的滑动操作与弹性刷新**：请使用[滑动操作](/arc/swipe-actions)或[弹性刷新](/arc/stretch-refresh)。
- **宽屏展示型媒体轮播**：请使用[轮播](/arc/carousel)。
- **单项选择或滚轮挑选**：请使用[移动端选择控件](/arc/mobile-selection)中的 `Radio`、`RadioCards`、`Picker` 或 `WheelPicker`。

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

<PullToRefresh OnRefreshAsync="RefreshFeedAsync">
    <ListGroup Header="Connectivity" Footer="Grouped 44px touch rows">
        <ListCell Title="Wi-Fi" Value="ArcNet-5G" ShowChevron="true" OnClick="_ => OpenWifi()" />
        <ListItem Title="Notifications"
                  Description="Banners, badges &amp; haptics"
                  ShowChevron="true"
                  OnClick="_ => OpenNotifications()" />
    </ListGroup>
</PullToRefresh>
```

### 编程式 C# 用法

```csharp
using AwA.Arc;
using AwA.Arc.Mobile;

var row = new SwipeableRow
{
    LeadingActions = [new SwipeRowAction("Pin", ArcIcons.Pin, Primary: true)],
    TrailingActions = [new SwipeRowAction("Delete", ArcIcons.Trash2, Destructive: true)],
    OnActionInvoked = (action, side) => HandleSwipeAction(action, side),
    Children = [new ListItem { Title = "Design Review", Description = "Swipe left or right" }],
};

var pager = new CarouselPager
{
    Loop = true,
    Items = [slide1, slide2, slide3],
};
```

### 结构与手势物理机制

- **`ListGroup`**：渲染可选的大写组标题 `Header`、内缩圆角卡片（`Inset = true` 为带阴影圆角卡片，`false` 为通栏上下边框卡片，内部子项间自动插入 `ml-4` 细分割线）以及可选底部 `Footer`。
- **`ListCell` 与 `ListItem`**：`ListCell` 适合“标题/副标题 + 右侧数值 `Value` + 箭头”的设置项；`ListItem` 适合“标题 + 描述 + `Selected` 选中对勾”的列表项。两者均保障 `44 px` 以上点击高度并在点击时触发 `HapticKind.Selection`。
- **`SwipeableRow`**：越过 `8 px` 拖动阈值后横向拉出 `LeadingActions` 或 `TrailingActions`（每个动作按钮最小宽度 `44 px`，默认 `ActionWidth = 76`），超出托盘宽度时应用 `RubberBand` 阻尼；开启 `AllowFullSwipe = true` 且超过 `48 px` 额外行程时触发 `HapticKind.Medium` 并在松手后自动执行首个可用动作。
- **`PullToRefresh`**：当祖先容器纵向滚动条位于顶部（`OffsetY <= 0.5`）时响应下拉手势，通过 `RubberBand` 计算拉伸距离，同步旋转 `ArcIcons.ArrowDown` 至 `180°`，越过 `PullThreshold`（`64 px`）触发 `HapticKind.Medium`，刷新期间显示 `ArcSpinner`。
- **`InfiniteScroll`**：在 `Children` 底部渲染至少 `44 px` 高的哨兵页脚，根据 `IsLoading`、`HasError` 与 `HasMore` 在 `"idle"`（加载更多按钮）、`"loading"`（`ArcSpinner`）、`"error"`（点击重试按钮）与 `"finished"`（到底文案）间自动切换。
- **`CarouselPager`**：通过 `translateX(-N * 100%)` 切换幻灯片，横向拖动超过 `40 px` 提交翻页，内置 `Next()` / `Previous()` / `GoTo(int)` 方法及 `44 × 44` 可点击圆点指示器。

## 动效

- **手势期间零重建**：`SwipeableRow`、`PullToRefresh` 与 `CarouselPager` 在指针拖动过程中通过 `SetStyleOverrides` 直接更新 `transform`、`opacity` 与 `height`，避免高频重建组件树，松手后恢复平滑过渡。
- **减弱动效支持**：当 `ArcThemeManager.MotionLevel != ArcMotionLevel.Full`（`MobileParts.IsReducedMotion`）时，`CarouselPager` 与 `SwipeableRow` 会省略过渡时长并立即吸附到位。

## 无障碍与键盘

- **列表语义**：`ListGroup` 卡片具备 `role="list"`，`ListItem` 暴露 `role="listitem"` 与 `aria-selected`。
- **实时状态播报**：`PullToRefresh` 顶部提示区与 `InfiniteScroll` 加载页脚均具备 `role="status"` 与 `aria-live="polite"`，便于读屏器即时播报刷新与加载状态。
- **轮播区域导航**：`CarouselPager` 根元素标注 `role="region"` 与 `aria-roledescription="carousel"`，非当前页设置 `aria-hidden="true"`，圆点指示器提供 `"Go to page N"` 与 `aria-current="true"`，视口支持键盘聚焦切换。

### 键盘交互

| 按键 | 适用控件 | 操作 |
| --- | --- | --- |
| `Tab` / `Shift+Tab` | 全部 | 在可交互的 `ListCell`、`ListItem`、滑动动作按钮、`InfiniteScroll` 加载/重试按钮及 `CarouselPager` 视口与指示点间移动焦点。 |
| `ArrowLeft` / `ArrowRight` | `CarouselPager` | 切换到上一张或下一张幻灯片（遵循 `Loop` 设置）。 |
| `Home` / `End` | `CarouselPager` | 跳转至第一张或最后一张幻灯片。 |
| `Enter` / `Space` | 列表行 / 页脚 | 激活当前聚焦的列表项、滑动动作或加载/重试按钮。 |

## API 参考

### `ListGroup`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Header` | `string?` | `null` | 显示在分组卡片上方的大写标题文本。 |
| `Footer` | `string?` | `null` | 显示在分组卡片下方的辅助说明文本。 |
| `Inset` | `bool` | `true` | 为 `true` 时显示带水平外边距的圆角卡片，为 `false` 时通栏铺满。 |
| `Children` | `NodeList?` | `null` | 列表行子节点，相邻项之间自动插入左缩进 `1 px` 分割线。 |
| `Class` | `string?` | `null` | 合并到分组根容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

### `ListCell`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string?` | `null` | 单元格主标题文本。 |
| `Subtitle` | `string?` | `null` | 显示在主标题下方的副标题文本。 |
| `Value` | `string?` | `null` | 显示在右侧配件与箭头前的当前值文本。 |
| `Icon` | `SvgDocument?` | `null` | 当 `Leading` 为空时渲染在 `32 × 32` 图标底板内的 `18 px` 图标。 |
| `Leading` | `Node?` | `null` | 自定义前置内容插槽（优先级高于 `Icon`）。 |
| `Trailing` | `Node?` | `null` | 自定义后置配件节点（如开关或徽标）。 |
| `ShowChevron` | `bool` | `false` | 是否在最右侧显示右向箭头提示可下钻导航。 |
| `Disabled` | `bool` | `false` | 禁用点击交互并将不透明度降至 `45%`。 |
| `OnClick` | `Action<PointerEvent>?` | `null` | 设置后将单元格渲染为可点击 `<button>` 并在点击时触发 `HapticKind.Selection`。 |
| `Children` | `NodeList?` | `null` | 位于单元格中部的可选自定义内容。 |
| `Class` | `string?` | `null` | 合并到单元格根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

### `ListItem`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string?` | `null` | 列表项主标题。 |
| `Description` | `string?` | `null` | 显示在标题下方的描述文案。 |
| `Icon` | `SvgDocument?` | `null` | 当 `Leading` 为空时渲染在 `32 × 32` 图标底板内的 `18 px` 图标。 |
| `Leading` | `Node?` | `null` | 自定义前置内容插槽（优先级高于 `Icon`）。 |
| `Trailing` | `Node?` | `null` | 显示在选中对勾与箭头前的自定义后置节点。 |
| `Selected` | `bool` | `false` | 应用浅强调色背景、显示 `ArcIcons.Check` 对勾并设置 `aria-selected="true"`。 |
| `ShowChevron` | `bool` | `false` | 是否在最右侧显示右向箭头。 |
| `Disabled` | `bool` | `false` | 禁用点击交互并应用 `45%` 不透明度。 |
| `OnClick` | `Action<PointerEvent>?` | `null` | 点击列表项时触发的回调（附带 `HapticKind.Selection`）。 |
| `Children` | `NodeList?` | `null` | 位于列表项中部的可选自定义内容。 |
| `Class` | `string?` | `null` | 合并到列表项按钮上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到按钮元素的未匹配属性。 |

### `SwipeableRow`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `LeadingActions` | `IReadOnlyList<SwipeRowAction>?` | `null` | 向右滑动时在左侧展示的操作列表（`SwipeRowSide.Leading`）。 |
| `TrailingActions` | `IReadOnlyList<SwipeRowAction>?` | `null` | 向左滑动时在右侧展示的操作列表（`SwipeRowSide.Trailing`）。 |
| `AllowFullSwipe` | `bool` | `true` | 超出操作托盘宽度 `48 px` 后自动触发首个可用动作。 |
| `ActionWidth` | `double` | `76` | 单个动作按钮宽度（px，最小钳制为 `44`）。 |
| `Disabled` | `bool` | `false` | 禁用横向滑动手势。 |
| `OnActionInvoked` | `Action<SwipeRowAction, SwipeRowSide>?` | `null` | 任意滑动动作通过点击或全划触发时调用的回调。 |
| `Children` | `NodeList?` | `null` | 覆盖在操作托盘之上的前景行内容。 |
| `Class` | `string?` | `null` | 合并到根容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |
| `RevealedSide` | `SwipeRowSide` | `SwipeRowSide.None` | 只读状态，返回当前展开的操作托盘方向（`None`、`Leading` 或 `Trailing`）。 |
| `SwipeOffset` | `double` | `0` | 只读状态，返回当前内容层的水平位移像素值。 |

命令式方法：`OpenLeading()`、`OpenTrailing()`、`Close()`。

### `PullToRefresh`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `IsRefreshing` | `bool?` | `null` | 受控模式下的刷新中状态。 |
| `DefaultIsRefreshing` | `bool` | `false` | 非受控模式下的初始刷新状态。 |
| `IsRefreshingChanged` | `Action<bool>?` | `null` | 刷新状态变化时触发的回调。 |
| `PullThreshold` | `double` | `64` | 触发释放刷新的下拉距离阈值（px）。 |
| `OnRefresh` | `Action?` | `null` | 开始刷新时触发的同步回调。 |
| `OnRefreshAsync` | `Func<Task>?` | `null` | 异步刷新处理器；完成后自动重置非受控 `IsRefreshing` 状态。 |
| `PullingText` | `string` | `"Pull to refresh"` | 下拉距离未达到阈值时显示的提示文案。 |
| `ReadyText` | `string` | `"Release to refresh"` | 下拉距离达到阈值后显示的松手提示文案。 |
| `RefreshingText` | `string` | `"Refreshing…"` | 正在刷新时伴随 `ArcSpinner` 显示的文案。 |
| `Disabled` | `bool` | `false` | 禁用下拉手势与 `TriggerRefresh()` 方法。 |
| `Children` | `NodeList?` | `null` | 被下拉刷新包裹的可滚动列表内容。 |
| `Class` | `string?` | `null` | 合并到根容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |
| `PullDistance` | `double` | `0` | 只读状态，返回当前活跃下拉距离（px）。 |
| `State` | `PullToRefreshState` | `Idle` | 只读状态，返回当前刷新生命周期阶段（`Idle`、`Pulling`、`Ready`、`Refreshing`）。 |

命令式方法：`TriggerRefresh()`。

### `InfiniteScroll`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `IsLoading` | `bool?` | `null` | 受控加载状态；为 `true` 时阻止重复触发 `TryLoadMore()`。 |
| `DefaultIsLoading` | `bool` | `false` | 非受控初始加载状态。 |
| `IsLoadingChanged` | `Action<bool>?` | `null` | 加载状态变更时触发的回调。 |
| `HasMore` | `bool` | `true` | 是否仍有下一页数据（为 `false` 时显示 `EndText`）。 |
| `HasError` | `bool` | `false` | 非加载状态下显示带 `ErrorText` 的红色重试按钮。 |
| `LoadingText` | `string` | `"Loading more…"` | 加载中与 `ArcSpinner` 并排显示的提示文本。 |
| `EndText` | `string` | `"No more items"` | `HasMore` 为 `false` 时显示的到底提示文本。 |
| `LoadMoreText` | `string` | `"Load more"` | 空闲且有更多数据时显示的加载更多按钮文案。 |
| `ErrorText` | `string` | `"Failed to load. Tap to retry."` | `HasError` 为 `true` 时显示的重试按钮文案。 |
| `OnLoadMore` | `Action?` | `null` | 开始加载下一页时触发的同步回调。 |
| `OnLoadMoreAsync` | `Func<Task>?` | `null` | 异步分页加载处理器；完成后自动重置非受控 `IsLoading`。 |
| `Disabled` | `bool` | `false` | 禁用加载更多与重试按钮。 |
| `Children` | `NodeList?` | `null` | 渲染在底部加载页脚上方的数据条目内容。 |
| `Class` | `string?` | `null` | 合并到根容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

命令式方法：`TryLoadMore()`（返回 `bool` 表示是否成功启动加载）。

### `CarouselPager`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `SelectedIndex` | `int?` | `null` | 受控模式下从 0 开始的当前页索引。 |
| `DefaultSelectedIndex` | `int` | `0` | 非受控模式下的初始页索引。 |
| `SelectedIndexChanged` | `Action<int>?` | `null` | 当前页索引变更时触发的回调。 |
| `ShowIndicators` | `bool` | `true` | 多页时是否在视口下方显示 `44 × 44` 可点击圆点指示器。 |
| `Loop` | `bool` | `false` | 是否允许在首尾页之间循环翻页。 |
| `Items` | `IReadOnlyList<Node>?` | `null` | 轮播页面节点列表（设置时优先于 `Children`）。 |
| `Children` | `NodeList?` | `null` | 当 `Items` 为空时使用的页面节点集合。 |
| `Class` | `string?` | `null` | 合并到轮播根容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |
| `PageCount` | `int` | `0` | 只读状态，返回当前可用的总页数。 |

命令式方法：`Next()`、`Previous()`、`GoTo(int index)`。

## 配套类型

### `SwipeRowAction`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 显示在滑动动作按钮图标下方的简短标签。 |
| `Icon` | `SvgDocument?` | `null` | 显示在标签上方的可选 `20 px` 图标。 |
| `Destructive` | `bool` | `false` | 应用 `bg-danger` 危险样式并在触发时发出 `HapticKind.Warning`。 |
| `OnInvoke` | `Action?` | `null` | 点击按钮或全划触发该动作时执行的回调。 |
| `Primary` | `bool` | `false` | 为 `true` 时使用 `bg-accent` 突出显示非破坏性主动作。 |
| `ClosesOnInvoke` | `bool` | `true` | 执行动作后是否自动收起 `SwipeableRow`。 |
| `Disabled` | `bool` | `false` | 禁用该动作按钮并跳过全划自动触发。 |

### `SwipeRowSide`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 未展开任何动作托盘，行处于静止状态（`0 px`）。 |
| `Leading` | `1` | 通过右滑展开左侧 `LeadingActions` 动作托盘。 |
| `Trailing` | `2` | 通过左滑展开右侧 `TrailingActions` 动作托盘。 |

### `PullToRefreshState`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 静止状态，顶部下拉指示器折叠隐藏（`height: 0px`）。 |
| `Pulling` | `1` | 正在向下拖拽，但尚未达到 `PullThreshold` 阈值。 |
| `Ready` | `2` | 已达到或超过 `PullThreshold` 阈值，松手即可触发刷新。 |
| `Refreshing` | `3` | 刷新进行中，展示 `ArcSpinner` 与 `RefreshingText`。 |

## 相关组件

- [壳层与导航](/arc/mobile-shell)：承载列表页面的 `Page`、`Navbar`、`Tabbar` 与 `NavigationStack`。
- [选择与滚轮](/arc/mobile-selection)：常作为 `ListCell` 右侧配件或下钻表单的 `Switch`、`Radio` 与 `Picker`。
- [滑动操作](/arc/swipe-actions)：`AwAUI.Arc.Special` 中的通用滑动操作行组件。
- [弹性刷新](/arc/stretch-refresh)：适用于桌面与网页端视口的弹性下拉刷新组件。

## 源码

- `src/AwA.Arc.Mobile/Lists/ListGroup.cs`
- `src/AwA.Arc.Mobile/Lists/ListCell.cs`
- `src/AwA.Arc.Mobile/Lists/ListItem.cs`
- `src/AwA.Arc.Mobile/Lists/SwipeableRow.cs`
- `src/AwA.Arc.Mobile/Lists/PullToRefresh.cs`
- `src/AwA.Arc.Mobile/Lists/InfiniteScroll.cs`
- `src/AwA.Arc.Mobile/Lists/CarouselPager.cs`
- NuGet 包：`AwAUI.Arc.Mobile`
