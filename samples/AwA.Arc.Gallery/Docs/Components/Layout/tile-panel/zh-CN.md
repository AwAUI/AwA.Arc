---
title: "磁贴面板"
summary: "支持单个磁贴自定义跨列与跨行的 Bento 仪表盘网格布局容器。"
---

<Demo name="Dense bento dashboard with 2D FLIP spring reflow" />

## 何时使用

`TilePanel` 将大小不一的卡片编排进可配置列数的 CSS Grid 网格中，允许每个 `TileItem` 自由跨越多个列（`ColumnSpan`）与行（`RowSpan`）。开启 `Dense="true"`（`grid-auto-flow: dense`）后，较小的 `1×1` 磁贴会自动回填宽磁贴留下的空隙；当列数、跨度或磁贴顺序发生变化时，内置的 2D FLIP 弹簧动画引擎会零重建地平滑重排所有磁贴位置。

- **Bento 风格分析仪表盘**：将核心 KPI、实时图表或架构图放大为 `2×2` 或 `2×1` 主磁贴，周围环绕紧凑的 `1×1` 指标卡。
- **开始屏幕与命令启动器**：配合较小的 `RowHeight` 与 `Gap`，构建兼具单倍与双倍宽度的快捷操作网格。
- **特性展示与画廊墙**：让重点项目占据更大面积，其余条目自动紧致填满网格，无需手工计算坐标。

## 何时不用

- **内容高度自由变化且不需要跨列**：若卡片高度各不相同、需要按最短列紧凑堆叠，请使用 [瀑布流面板](/arc/waterfall-panel)。
- **首尾无缝循环滑动的条带**：请使用 [循环面板](/arc/cyclic-panel)。
- **需要排序、筛选或行内编辑的结构化数据表**：请使用 [表格](/arc/table) 或 [数据网格](/arc/data-grid)。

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

通过 `Tiles`（`IReadOnlyList<TileItem>`）传入带有稳定 `Id` 的磁贴（供 2D FLIP 动画追踪跨布局位移）、`ColumnSpan` 与 `RowSpan`。若 `Tiles` 为 `null`，`TilePanel` 会回退读取 `Children`，并将每个子节点视为 `1×1` 磁贴。

```xml
@using AwA.Arc

<TilePanel Columns="4"
           RowHeight="84"
           Gap="12"
           Dense="true"
           AnimateLayout="true"
           Tiles="_dashboardTiles" />
```

```csharp
var panel = new TilePanel
{
    Columns = 4,
    RowHeight = 76f,
    Gap = 12f,
    Dense = true,
    AnimateLayout = true,
    Tiles =
    [
        new("hero", heroCard, ColumnSpan: 2, RowSpan: 2),
        new("cpu", cpuCard),
        new("mem", memoryCard),
        new("net", networkCard, ColumnSpan: 2),
    ],
};
```

### 紧凑三列命令磁贴

调小 `Columns`、`RowHeight` 与 `Gap`，即可快速搭建启动器或命令面板风格的紧凑网格，并让重点入口横跨两列。

<Demo name="Compact 3-column command tiles" />

### 紧凑填充与跨度约束

- **跨度自动裁剪**：每个磁贴的 `ColumnSpan` 会自动限制在 `[1, Columns]` 区间内（`Math.Clamp(tile.ColumnSpan, 1, cols)`），在窄网格下绝不会横向溢出；`RowSpan` 至少为 `1`。
- **紧凑回填与严格行序**：`Dense="true"`（默认）启用 `grid-auto-flow: dense`，允许后续小磁贴填补前方空洞；设为 `Dense="false"` 则使用 `grid-auto-flow: row` 严格保持声明顺序。
- **自适应行高**：网格行使用 `grid-auto-rows: minmax({RowHeight}px, auto)`（`RowHeight >= 32` px），既保证了统一的基准行高，也允许内部文字换行时自然撑开。

### 组合与外壳属性

`TilePanel` 支持 `Class`（合并到网格容器）、`Rest`（透传未匹配属性）、`Ref`、`Tiles` 以及回退 `Children`。

### 设计令牌

本组件引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **2D FLIP 弹簧重排**：`LayoutFlipAnimator` 在每次布局更新前记录各磁贴坐标（`BeginBuild`），布局完成后测量新位置（`EndBuild`），通过二维弹簧平滑补间 X/Y 位移并让新入场项自然淡入——全程零逐帧 VDOM 重建。
- **减弱 / 关闭动效（或 `AnimateLayout="false"`）**：布局变化时直接落位到目标网格单元，不播放空间平移动画。

## 无障碍与键盘

- `TilePanel` 保持 `Tiles`（或 `Children`）的原始 DOM 顺序作为屏幕阅读器朗读顺序和 `Tab` 焦点遍历顺序；请确保磁贴内的交互控件具备清晰的无障碍标签。
- 启用 `Dense="true"` 时，视觉回填可能使少数磁贴的视觉位置提前于其 DOM 顺序；若需视觉顺序与 `Tab` 顺序严格一致，请设为 `Dense="false"`。
- **键盘交互**：

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 按 DOM 顺序在磁贴内部的可交互控件间移动焦点。 |
| `Enter` / `Space` | 激活当前聚焦在磁贴内的按钮或链接。 |

## API 参考

`TilePanel` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Columns` | `int` | `4` | 等宽网格总列数（`>= 1`）。 |
| `RowHeight` | `float` | `104` | 基准行最小高度（逻辑像素，`>= 32`）。 |
| `Gap` | `float` | `12` | 磁贴之间的横向与纵向间距（逻辑像素，`>= 0`）。 |
| `Dense` | `bool` | `true` | 为 `true` 时使用 `grid-auto-flow: dense` 自动填补空隙；为 `false` 时按 `row` 顺序排列。 |
| `AnimateLayout` | `bool` | `true` | 列数、跨度或磁贴变化时是否启用零重建 2D FLIP 弹簧重排。 |
| `Tiles` | `IReadOnlyList<TileItem>?` | `null` | 包含 `Id`、`Content`、`ColumnSpan` 与 `RowSpan` 的结构化磁贴列表。 |
| `Children` | `NodeList?` | `null` | 当 `Tiles` 为 `null` 时的回退子节点列表（每项作为 `1×1` 磁贴渲染）。 |
| `Class` | `string?` | `null` | 合并到网格容器的额外 Tailwind / Arc 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |

## 配套类型

### `TileItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 稳定的磁贴标识，供 2D FLIP 动画引擎在重排前后追踪同一磁贴。 |
| `Content` | `Node` | `—` | 磁贴单元格内渲染的 UI 节点（容器采用 `flex flex-col min-w-0 min-h-0`）。 |
| `ColumnSpan` | `int` | `1` | 横跨列数（自动限制在 `[1, Columns]` 范围内）。 |
| `RowSpan` | `int` | `1` | 纵跨行数（`>= 1`）。 |

## 相关组件

- [瀑布流面板](/arc/waterfall-panel)：按最短列贪心排布不等高卡片的多列瀑布流布局。
- [回到顶部](/arc/back-to-top)：滚动偏移超过阈值后浮现的返回顶部触发器。
- [循环面板](/arc/cyclic-panel)：首尾无缝循环滑动的固定槽位容器。
- [全屏面板](/arc/full-screen-panel)：支持展开至全视口覆盖层并按 Escape 退出的容器。
- [吸顶](/arc/sticky)：可配置偏移量、层级与吸顶阴影的边缘固定包装容器。

## 源码

- `src/AwA.Arc.Primitives/Layout/TilePanel.cs`
- NuGet 包：`AwAUI.Arc`
