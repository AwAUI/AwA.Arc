---
title: "回到顶部"
summary: "当垂直滚动偏移超过阈值后浮现的返回顶部触发器，支持进度圆环与可打断弹簧回顶。"
---

<Demo name="Live scroll feed, progress ring & spring return" />

## 何时使用

`BackToTop` 直接监听 `ScrollController`（或手动传入的 `ScrollOffset`），在垂直滚动距离超过 `Threshold`（默认 `200` 逻辑像素）后于角落浮现触发按钮。点击后通过可打断的弹簧动画平滑滚回顶部（减弱动效下直接瞬时跳回），并在仅图标模式下可选绘制实时圆形滚动进度环。

- **长列表、日志流与活动动态**：让用户在深入浏览数十条记录后一键快速返回顶部。
- **较长的文档或设置页面**：将返回操作固定在角落，不占用页眉或工具栏空间。
- **提供阅读进度反馈**：配合 `ScrollController` 开启 `ShowProgress="true"`，以细腻的强调色圆环提示当前滚动位置。

## 何时不用

- **一两屏即可看完的短页面**：内容未超过阈值时按钮不会显示，无需额外挂载。
- **按章节跳转导航**：长文档的章节跳转请使用 [目录进度](/arc/toc-progress)。
- **始终停靠在底部最新消息的聊天窗口**：滚动方向相反，不适用返回顶部逻辑。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与基础控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时附加主题：
ArcTheme.Attach(root);
```

将 `BackToTop` 放置在 [滚动区域](/arc/scroll-area) 的定位父容器内（或设置 `Fixed="true"` 固定到视口），并传入同一份 `ScrollController`。直接观测 `ScrollController` 可确保滚动过程中零父组件重建，并以 60fps 刷新进度圆环。

```xml
@using AwA.Arc

<Div Class="relative h-80 overflow-hidden rounded-panel border border-border">
    <ScrollArea Controller="_scroller" Class="h-full p-4">
        @* 较长的可滚动内容 *@
    </ScrollArea>

    <BackToTop ScrollController="_scroller"
               Threshold="140"
               ShowProgress="true"
               SmoothScroll="true"
               Placement="BackToTopPlacement.BottomRight" />
</Div>
```

```csharp
var scroller = new ScrollController();

var trigger = new BackToTop
{
    ScrollController = scroller,
    Threshold = 140,
    ShowProgress = true,
    SmoothScroll = true,
    Placement = BackToTopPlacement.BottomRight,
    Size = ControlSize.Medium,
    OnScrollToTop = () => Console.WriteLine("已返回顶部"),
};
```

### 四角位置与尺寸变体

`Placement` 可将按钮锚定到 `BottomRight`（默认）、`BottomLeft`、`TopRight` 或 `TopLeft`（`z-30` 层级）。`Size` 控制仅图标圆形按钮尺寸（`32`、`40`、`44` px）或带文字胶囊按钮高度（`h-8`、`h-10`、`h-11`）。设置 `Label` 会将圆形按钮切换为带向上箭头与文字的胶囊样式（进度圆环仅在无 `Label` 的纯图标圆形按钮上绘制）。

<Demo name="Corner placements & sizes" />

### 手动偏移与显式可见性

- 未提供 `ScrollController` 时，可通过 `ScrollOffset` 手动同步滚动位置；当 `ScrollOffset >= Threshold` 时触发器显示。
- 可通过 `Visible="true"` 或 `Visible="false"` 显式覆盖滚动阈值判断（常用于静态预览或引导场景）。
- 设置 `Fixed="true"` 可切换为相对视口的 `position: fixed` 定位，而非相对父容器的 `position: absolute`。

### 组合与外壳属性

`BackToTop` 支持 `Class`（合并到按钮根元素）、`Rest`（透传未匹配属性）与 `Ref`。

### 设计令牌

本组件引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **显隐过渡**：在 `opacity-0 translate-y-2 scale-95`（`pointer-events-none`）与 `opacity-100 translate-y-0 scale-100`（`pointer-events-auto`）之间平滑过渡，并附带 `arc-press-96` 按压缩放反馈。
- **可打断弹簧回顶**：当 `SmoothScroll="true"` 且 `ArcThemeManager.MotionLevel == ArcMotionLevel.Full` 时，点击后使用 `ArcSpring.Smooth` 将 `ScrollController` 平滑驱动回 `0`。若用户在回顶途中通过滚轮、触摸或键盘反向滚动，一旦检测到位置偏差（`> 2.5` px），动画会立即停止并将控制权交还给用户。
- **减弱 / 关闭动效**：点击后直接调用 `scroller.JumpTo(scroller.OffsetX, 0.0)` 跳回顶部。

## 无障碍与键盘

- 渲染语义化的 `<button type="button">`，将 `aria-label` 设为 `Label`（未设置时默认为 `"Back to top"`）；隐藏时自动设置 `Disabled = true`，避免接收指针事件或进入 Tab 焦点顺序。
- 圆形进度画布 `DrawingSurface` 标记为 `aria-hidden="true"`，屏幕阅读器仅朗读按钮操作本身。
- **键盘交互**：

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在按钮可见时将焦点移入或移出按钮。 |
| `Enter` / `Space` | 激活按钮，将滚动容器返回顶部并触发 `OnScrollToTop`。 |

## API 参考

`BackToTop` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ScrollController` | `ScrollController?` | `null` | 直接观测的滚动控制器，滚动期间零父组件重建。 |
| `ScrollOffset` | `double` | `0` | 未传入 `ScrollController` 时使用的手动垂直滚动偏移量（逻辑像素）。 |
| `Threshold` | `double` | `200` | 触发按钮显示的垂直滚动阈值（逻辑像素）。 |
| `Visible` | `bool?` | `null` | 可选的显式可见性覆盖；为 `null` 时按偏移量与 `Threshold` 比较自动计算。 |
| `Placement` | `BackToTopPlacement` | `BottomRight` | 角落定位锚点（`BottomRight`、`BottomLeft`、`TopRight`、`TopLeft`）。 |
| `Fixed` | `bool` | `false` | 为 `true` 时使用视口 `fixed` 定位，否则为容器内 `absolute` 定位。 |
| `Label` | `string?` | `null` | 箭头旁显示的可选简短文字（设置后转为胶囊按钮）。 |
| `ShowProgress` | `bool` | `false` | 绑定 `ScrollController` 且无 `Label` 时，围绕圆形按钮绘制强调色滚动进度环。 |
| `SmoothScroll` | `bool` | `true` | 在 `Full` 动效下点击后是否启用可打断的 `ArcSpring.Smooth` 平滑滚回顶部。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 按钮尺寸规格（`Small`、`Medium`、`Large`）。 |
| `OnScrollToTop` | `Action?` | `null` | 点击触发回顶时调用的回调。 |
| `Class` | `string?` | `null` | 合并到按钮根元素的额外 Tailwind / Arc 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `BackToTopPlacement` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `BottomRight` | `0` | 锚定在右下角（`bottom-4 right-4`）。 |
| `BottomLeft` | `1` | 锚定在左下角（`bottom-4 left-4`）。 |
| `TopRight` | `2` | 锚定在右上角（`top-4 right-4`）。 |
| `TopLeft` | `3` | 锚定在左上角（`top-4 left-4`）。 |

### `ControlSize` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑规格：`32 × 32` px 圆形（带 `Label` 时高 `h-8`）。 |
| `Medium` | `1` | 标准规格：`40 × 40` px 圆形（带 `Label` 时高 `h-10`）。 |
| `Large` | `2` | 醒目规格：`44 × 44` px 圆形（带 `Label` 时高 `h-11`）。 |

## 相关组件

- [滚动区域](/arc/scroll-area)：提供可由 `BackToTop` 直接观测的 `ScrollController` 滚动容器。
- [目录进度](/arc/toc-progress)：面向长文档的阅读进度与章节锚点导航器。
- [吸顶](/arc/sticky)：支持自定义偏移、层级与吸顶阴影的边缘固定包装容器。
- [循环面板](/arc/cyclic-panel)：首尾无缝循环滑动的固定槽位容器。
- [全屏面板](/arc/full-screen-panel)：支持展开至全视口覆盖层并按 Escape 退出的布局容器。

## 源码

- `src/AwA.Arc.Primitives/Layout/BackToTop.cs`
- NuGet 包：`AwAUI.Arc`
