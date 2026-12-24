---
title: "瀑布流面板"
summary: "多列瀑布流布局容器，根据预估高度将不等高卡片依次放入当前最短的列。"
---

<Demo name="Shortest-column masonry with 2D FLIP spring reflow" />

## 何时使用

`WaterfallPanel` 基于贪心最短列算法（利用 `WaterfallItem.EstimatedHeight`）将高度各异的卡片分配到等宽列中，消除常规网格行间留白。设置 `MinColumnWidth` 后，面板会通过 `ArcLayoutWatch` 自动监听容器宽度变化并在 `1` 到 `Columns` 之间自适应调整列数；布局变化时，内置的 2D FLIP 弹簧引擎会零重建地将卡片平滑重排到新列位置。

- **发布说明、用户评价与设计笔记**：把长短不一的文字卡片紧凑地排布在多列中，阅读视野饱满无空洞。
- **图片墙与灵感画板**：让每张图片或媒体卡片保持自身宽高比，在 2–4 列响应式视图中自然流淌。
- **异构资源浏览器**：混合展示摘要、预览图与指标卡，并在筛选或插入新卡片时流畅重排。

## 何时不用

- **需要跨越多列或固定行高的 Bento 磁贴**：请使用 [磁贴面板](/arc/tile-panel)。
- **严格要求从左到右按行阅读的列表**：瀑布流沿每一列从上到下排列；若阅读顺序必须横向逐行对齐，请使用常规网格或 [表格](/arc/table)。
- **首尾无缝循环滑动的展示条**：请使用 [循环面板](/arc/cyclic-panel)。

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

通过 `Items`（`IReadOnlyList<WaterfallItem>`）传入带有稳定 `Id` 与 `EstimatedHeight` 预估高度的条目，以便准确平衡各列高度并支持 2D FLIP 动画追踪。若 `Items` 为 `null`，`WaterfallPanel` 会按 `i % colCount` 轮询分配 `Children`。

```xml
@using AwA.Arc

<WaterfallPanel Columns="3"
                MinColumnWidth="220"
                Gap="12"
                AnimateLayout="true"
                Items="_masonryCards" />
```

```csharp
var masonry = new WaterfallPanel
{
    Columns = 3,
    MinColumnWidth = 220f,
    Gap = 12f,
    AnimateLayout = true,
    Items =
    [
        new("n1", MakeNoteCard("弹簧令牌", "由 RK4 阻尼振子预烘焙的 CSS linear() 曲线。"), 118),
        new("n2", MakeNoteCard("零反射", "全部组件均可通过 .NET NativeAOT 编译。"), 84),
        new("n3", MakeNoteCard("无障碍支持", "内置漫游 tabindex、ARIA 角色与高对比焦点环。"), 126),
        new("n4", MakeNoteCard("主题色阶", "感知均匀的 OKLCH 亮度梯度。"), 86),
    ],
};
```

### 紧凑双列笔记墙

设置 `Columns="2"` 与更紧凑的 `Gap`（`10f`），非常适合展示更新日志、短评或文档要点卡片。

<Demo name="Compact 2-column editorial notes" />

### 最短列均衡算法与响应式自适应列数

- **贪心最短列分配**：遍历 `WaterfallItem` 时，`ShortestColumn(heights)` 总是选取当前累计高度最小的列（`heights[col] += Math.Max(24.0, item.EstimatedHeight) + Gap`），高度相同时优先左侧列。
- **响应式 `MinColumnWidth`**：当 `MinColumnWidth` 为正数时，`WaterfallPanel` 在容器宽度变化（`> 1` px）时自动按 `Math.Clamp((int)MathF.Floor((width + gap) / (minColWidth + gap)), 1, Columns)` 计算列数，窄屏下自动收敛为 1–2 列，宽屏下扩展至 `Columns`。
- **稳定的追踪键**：每项包裹容器使用 `Key = item.Id` 并注册到 `LayoutFlipAnimator`，即便执行筛选、乱序或增删操作也能平滑过渡。

### 组合与外壳属性

`WaterfallPanel` 支持 `Class`（合并到根 Flex 容器）、`Rest`（透传未匹配属性）、`Ref`、`Items` 以及回退 `Children`。

### 设计令牌

本组件引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **2D FLIP 弹簧重排**：当 `Columns`、`Gap`、`Items` 或响应式列数变化时，`LayoutFlipAnimator`（`BeginBuild` / `EndBuild`）驱动既有卡片沿二维弹簧曲线滑向新位置，同时让新增卡片柔和淡入，不重建子节点状态。
- **减弱 / 关闭动效（或 `AnimateLayout="false"`）**：直接落位到目标列，不播放空间位移过渡。

## 无障碍与键盘

- 卡片按列组织在纵向列容器（`data-slot="arc-waterfall-column"`）中，屏幕阅读器与 `Tab` 焦点遍历将从左列到右列、每列从上到下依次移动。请为卡片内的按钮与链接提供清晰的无障碍名称。
- 根元素暴露 `data-columns`，每个卡片包装层暴露 `data-column` 与 `data-item-id` 属性。
- **键盘交互**：

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 沿各列自上而下依次在卡片内的可交互控件间移动焦点。 |
| `Enter` / `Space` | 激活当前聚焦在卡片内的按钮或链接。 |

## API 参考

`WaterfallPanel` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Columns` | `int` | `3` | 最大列数（未设置 `MinColumnWidth` 时为固定列数，至少为 `1`）。 |
| `MinColumnWidth` | `float?` | `null` | 可选最小列宽（逻辑像素）；为正数时根据容器宽度自动调整列数，上限为 `Columns`。 |
| `Gap` | `float` | `12` | 列间距与列内卡片垂直间距（逻辑像素，`>= 0`）。 |
| `AnimateLayout` | `bool` | `true` | 列数、间距或数据项变化时是否启用零重建 2D FLIP 弹簧重排。 |
| `Items` | `IReadOnlyList<WaterfallItem>?` | `null` | 包含 `Id`、`Content` 与 `EstimatedHeight` 预估高度的结构化条目列表。 |
| `Children` | `NodeList?` | `null` | `Items` 为 `null` 时的回退子节点列表（按轮询方式分配到各列）。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind / Arc 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |

## 配套类型

### `WaterfallItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 稳定的条目键，用于键值调和与 2D FLIP 弹簧位置追踪。 |
| `Content` | `Node` | `—` | 渲染在瀑布流列内的卡片节点（容器使用 `w-full min-w-0`）。 |
| `EstimatedHeight` | `double` | `140.0` | 供最短列分配算法参考的预估高度（逻辑像素，有效下限 `24.0`）。 |

## 相关组件

- [磁贴面板](/arc/tile-panel)：支持跨行跨列的 Bento 仪表盘网格布局。
- [回到顶部](/arc/back-to-top)：滚动偏移超过阈值后浮现的返回顶部触发器。
- [循环面板](/arc/cyclic-panel)：首尾无缝循环滑动的固定槽位容器。
- [全屏面板](/arc/full-screen-panel)：支持展开至全视口覆盖层并按 Escape 退出的容器。
- [吸顶](/arc/sticky)：可配置偏移量、层级与吸顶阴影的边缘固定包装容器。

## 源码

- `src/AwA.Arc.Primitives/Layout/WaterfallPanel.cs`
- NuGet 包：`AwAUI.Arc`
