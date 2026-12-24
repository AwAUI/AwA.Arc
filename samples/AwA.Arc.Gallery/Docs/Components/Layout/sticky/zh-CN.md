---
title: "吸顶"
summary: "边缘吸顶与吸底固定包装容器，支持自定义偏移量、z-index 与吸顶毛玻璃浮层效果。"
---

<Demo name="Live scrollable pinned section headers" />

## 何时使用

`Sticky` 是一个轻量的布局包装容器，可将 `Children` 按指定的 `Offset` 与 `ZIndex` 固定在滚动祖先容器的顶部或底部边缘（`position: sticky`）。它支持自动发现最近的祖先 `ScrollController`（或直接绑定显式 `ScrollController`），在未跨越吸顶阈值期间零组件重建；一旦进入吸顶状态且开启 `ElevateWhenStuck`，便自动应用毛玻璃背景模糊与阴影提升效果。

- **分组滚动列表的固定分组标题**：在发布日志、通讯录或分类列表滚动时，将当前分组标题吸顶，直到下一分组标题将其顶出。
- **长页面的工具栏与筛选条**：通过 `Offset="0"`（或在顶部栏下方留出偏移）让筛选与搜索控件在长仪表盘滚动期间始终触手可及。
- **底部固定的保存操作栏**：使用 `Edge="StickyEdge.Bottom"` 将表单的“保存修改/放弃”操作栏固定在视口底部。

## 何时不用

- **完全不应随内容滚动的常驻栏**：请将静态页眉或工具栏直接放在 [滚动区域](/arc/scroll-area) 外部的布局骨架中。
- **横向滚动时的表格冻结列**：`Sticky` 仅针对 `Top` 或 `Bottom` 垂直边缘检测吸顶状态；表格的冻结列与表头请使用 [表格](/arc/table) 或 [数据网格](/arc/data-grid)。
- **长文章的目录与阅读进度导航**：需要随正文自动高亮当前章节时，请使用 [目录进度](/arc/toc-progress)。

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

在可滚动容器内使用 `Sticky` 包裹需要固定的标题或工具栏。默认情况下（`AutoObserveScroll="true"`），`Sticky` 会沿父链自动查找最近的 `ScrollController`；也可以直接传入 `ScrollController` 以获得确定性的绑定。

```xml
@using AwA.Arc

<ScrollArea Controller="_scroller" Class="h-80 rounded-panel border border-border">
    <Sticky Edge="StickyEdge.Top"
            Offset="0"
            ScrollController="_scroller"
            ElevateWhenStuck="true">
        <Div Class="px-4 py-2 text-xs font-semibold text-foreground">
            Release v2.5.0
        </Div>
    </Sticky>
    @* 可滚动的分组内容 *@
</ScrollArea>
```

```csharp
var header = new Sticky
{
    Edge = StickyEdge.Top,
    Offset = 0f,
    ZIndex = 20,
    ScrollController = scroller,
    ElevateWhenStuck = true,
    StuckChanged = stuck => Console.WriteLine($"吸顶状态：{stuck}"),
    Children = [headerBar],
};
```

### 底部吸底保存栏

设置 `Edge="StickyEdge.Bottom"` 可在长设置表单底部固定保存操作栏；也可以通过设置 `IsStuck="true"` 显式触发吸顶悬浮样式（与自动滚动检测结果按逻辑或合并）。

<Demo name="Bottom sticky save bar" />

### 滚动检测、偏移量与浮层提升

- **自动滚动监听**：当 `Enabled="true"` 时，`Sticky` 监听 `ScrollController.Scrolled`，按 `BoundingRect.Top <= containerRect.Top + Offset + 1.5f`（`Top` 模式）或 `BoundingRect.Bottom >= containerRect.Bottom - Offset - 1.5f`（`Bottom` 模式）判断是否进入吸顶状态。仅在状态翻转时更新并触发 `StuckChanged`，滚动过程零重建。
- **吸顶毛玻璃效果**：当实际吸顶状态与 `ElevateWhenStuck` 均为 `true` 时，容器自动应用 `backdrop-filter: blur(10px)`、`bg-surface/92`、`shadow-raised` 以及贴合边缘的细边框（`border-b` 或 `border-t`）。
- **临时禁用**：设置 `Enabled="false"` 即可关闭 `position: sticky` 并取消浮层样式，无需卸载内部子节点。

### 组合与外壳属性

`Sticky` 支持 `Class`（合并到外层包装 `Div`）、`Rest`（透传未匹配属性）、`Ref` 与 `Children`。

### 设计令牌

本组件引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **贴合原生滚动**：吸顶定位直接跟随滚动偏移量，零延迟贴合边缘。
- **浮层过渡**：跨过吸顶阈值时，`box-shadow`、`background-color` 与 `border-color` 在 `240ms` 内平滑过渡（`transition-[box-shadow,background-color,border-color] duration-[240ms]`）。

## 无障碍与键盘

- `Sticky` 完全保留 `Children` 在 DOM 中的原有顺序，阅读顺序与 `Tab` 焦点顺序在吸顶前后保持不变。
- 根元素暴露了 `data-sticky`、`data-stuck`、`data-edge` 与 `data-offset` 属性，便于检查与样式定制。
- 当吸顶栏内包含可交互按钮时，请为下方滚动区域留出适当的 `Offset` 或内边距，避免键盘焦点滚动到吸顶元素下方时被遮挡。

## API 参考

`Sticky` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Edge` | `StickyEdge` | `Top` | 贴附的滚动容器边缘（`Top` 吸顶或 `Bottom` 吸底）。 |
| `Offset` | `float` | `0` | 距离容器或视口边缘的固定偏移量（逻辑像素）。 |
| `ZIndex` | `int` | `20` | `Enabled` 为 `true` 时应用的层叠 `z-index`。 |
| `Enabled` | `bool` | `true` | 是否启用吸顶定位；设为 `false` 可临时停用。 |
| `IsStuck` | `bool` | `false` | 外部吸顶覆盖标记（与自动滚动检测按逻辑或合并，控制悬浮样式）。 |
| `ElevateWhenStuck` | `bool` | `true` | 吸顶时是否应用 `10px` 背景模糊、`bg-surface/92`、`shadow-raised` 与边线。 |
| `ScrollController` | `ScrollController?` | `null` | 可选的直接观测滚动控制器，用于自动检测吸顶状态。 |
| `AutoObserveScroll` | `bool` | `true` | 当 `ScrollController` 为 `null` 时自动向上查找并监听最近的祖先 `ScrollController`。 |
| `StuckChanged` | `Action<bool>?` | `null` | 自动滚动检测到的吸顶状态翻转时触发的回调。 |
| `Children` | `NodeList?` | `null` | 渲染在吸顶包装容器内部的子节点列表。 |
| `Class` | `string?` | `null` | 合并到包装容器根元素的额外 Tailwind / Arc 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |

## 配套类型

### `StickyEdge` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Top` | `0` | 贴附到滚动容器顶部边缘（`position: sticky; top: ...`）。 |
| `Bottom` | `1` | 贴附到滚动容器底部边缘（`position: sticky; bottom: ...`）。 |

## 相关组件

- [滚动区域](/arc/scroll-area)：提供可被 `Sticky` 自动或显式观测的 `ScrollController` 滚动容器。
- [回到顶部](/arc/back-to-top)：滚动偏移超过阈值后浮现的返回顶部触发器。
- [循环面板](/arc/cyclic-panel)：首尾无缝循环滑动的固定槽位容器。
- [全屏面板](/arc/full-screen-panel)：支持展开至全视口覆盖层并按 Escape 退出的容器。
- [磁贴面板](/arc/tile-panel)：支持跨行跨列的 Bento 仪表盘网格布局。
- [瀑布流面板](/arc/waterfall-panel)：按最短列均衡排布不等高卡片的多列瀑布流布局。

## 源码

- `src/AwA.Arc.Primitives/Layout/Sticky.cs`
- NuGet 包：`AwAUI.Arc`
