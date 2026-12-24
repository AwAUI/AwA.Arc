---
title: "循环面板"
summary: "首尾无缝衔接的循环槽位容器，在固定视口槽位间以弹簧物理平滑轮转列表项。"
---

<Demo name="Seamless wrap-around spring carousel with swipe" />

## 何时使用

`CyclicPanel` 将视口划分为固定数量的等分槽位（`VisibleItemCount`），并将 `Items` 首尾相连无缝循环——滑过最后一项后会自然衔接回到第一项，无需复制任何业务数据。组件在轨道首尾内置了离屏缓冲槽位，配合零 DOM 重建的弹簧物理滑动、指针拖拽惯性吸附、可选滚轮步进以及方向键导航，在滑动瞬间绝不出现边缘空白。

- **横向功能亮点与快捷入口条**：在紧凑的横向区域内流畅轮转展示特性卡片、快捷命令或媒体摘要。
- **纵向循环日程或通知滚轮**：切换为 `Orientation="CyclicOrientation.Vertical"`，用于连续轮转的日程表、排班或状态条带。
- **首尾相连的分类或周期选择器**：适合小时、星期、主题等天然具有首尾循环语义的条目集合。

## 何时不用

- **具有明确起点和终点的常规列表**：当用户应在顶部或底部停下时，请使用 [滚动区域](/arc/scroll-area)。
- **带分页圆点与自动轮播的宣传幻灯片**：请使用 [轮播](/arc/carousel)。
- **包含数百或数千条数据的长列表**：`CyclicPanel` 会构建 `Items` 中的全部节点（不进行虚拟化），大数据集请使用 [表格](/arc/table) 或 [数据网格](/arc/data-grid)。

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

建议在 `Items` 中提供至少 `VisibleItemCount + 1` 个节点，以确保弹簧滑动期间首尾缓冲槽位始终有内容可呈现。支持通过 `DefaultOffset` 非受控使用，或通过 `Offset` + `OffsetChanged` 受控管理。

```xml
@using AwA.Arc

<CyclicPanel VisibleItemCount="3"
             Spacing="8"
             EnableSwipe="true"
             AnimateTransitions="true"
             ShowControls="true"
             Items="_featureTiles" />
```

```csharp
int offset = 0;

var panel = new CyclicPanel
{
    VisibleItemCount = 3,
    Spacing = 8f,
    EnableSwipe = true,
    EnableWheel = false,
    AnimateTransitions = true,
    Offset = offset,
    OffsetChanged = next => offset = next,
    Items =
    [
        MakeCard("01 · Tokens", "OKLCH 感知均匀色阶"),
        MakeCard("02 · Springs", "RK4 阻尼弹簧物理"),
        MakeCard("03 · NativeAOT", "零反射运行时"),
        MakeCard("04 · Retained", "双层 DrawingSurface"),
    ],
};
```

### 纵向循环槽位条

设置 `Orientation="CyclicOrientation.Vertical"` 可将等分槽位改为纵向堆叠，并自动切换为上下箭头按钮与纵向指针拖拽。

<Demo name="Vertical cyclic slot strip" />

### 拖拽手势、滚轮与索引回绕

- **指针拖拽与甩动（`EnableSwipe="true"`）**：在视口内拖拽时通过 `SetVisualOverride` 直接平移轨道（零 DOM 重建），最大拖拽偏移限制在 `1.15×` 槽位步距内；松手时若位移超过槽位步距的 `24%` 或速度超过 `300 px/s`，则顺势切换到上一项或下一项，否则回弹归零。
- **鼠标滚轮（`EnableWheel="true"`）**：水平模式响应 `DeltaX` / `DeltaY`，垂直模式响应 `DeltaY`，按格步进切换项目。
- **安全回绕工具**：静态方法 `CyclicPanel.WrapIndex(index, count)` 可将任意正负整数索引规范化到 `[0, count)`。

### 组合与外壳属性

`CyclicPanel` 支持 `Class`（合并到根容器）、`Rest`（透传未匹配属性）与 `Ref`。

### 设计令牌

本组件引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **零重建弹簧滑动**：`Offset` 变化时自动选取圆环上的最短路径方向，并通过单个 `MotionValue`（`ArcSpring.Smooth`）驱动轨道的 `TranslateX` / `TranslateY` 视觉覆盖，同时首尾隐藏缓冲槽位（`buf-lead-*`、`buf-trail-*`）无缝填补进出边缘。
- **拖拽速度继承**：指针释放瞬间的速度会作为 `initialVelocity` 直接传入 `AnimateTo`，实现跟手连贯的惯性过渡。
- **减弱 / 关闭动效（或 `AnimateTransitions="false"`）**：立即归零定位，不播放空间平移动画。

## 无障碍与键盘

- 根容器设置了 `role="region"`、`tabindex="0"`、`aria-label="Cyclic panel"`，以及 `data-offset`、`data-orientation` 状态属性。
- 上一项/下一项切换按钮分别带有 `"Previous item"` 与 `"Next item"` 无障碍标签；用于视觉过渡的离屏缓冲槽位标记为 `aria-hidden="true"`，防止屏幕阅读器重复朗读。
- **键盘交互**：

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在面板区域与前/后控制按钮之间移动焦点。 |
| `ArrowRight` / `ArrowLeft` | 在 `Horizontal` 模式下向后或向前步进一项。 |
| `ArrowDown` / `ArrowUp` | 在 `Vertical` 模式下向下或向上步进一项。 |

## API 参考

`CyclicPanel` 的公开属性与静态方法：

| 属性 / 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<Node>` | `[]` | 在固定槽位之间首尾无缝循环的子节点列表。 |
| `Orientation` | `CyclicOrientation` | `Horizontal` | 排列与滑动轴向（`Horizontal` 或 `Vertical`）。 |
| `VisibleItemCount` | `int` | `3` | 视口内同时展示的等分槽位数量（`>= 1`）。 |
| `Spacing` | `float` | `8` | 相邻槽位之间的间距（逻辑像素，`>= 0`）。 |
| `Offset` | `int?` | `null` | 受控的首项索引（自动回绕到 `[0, Items.Count)`）。 |
| `DefaultOffset` | `int` | `0` | 非受控模式下的初始首项索引。 |
| `OffsetChanged` | `Action<int>?` | `null` | 回绕后的首项索引变更时触发的回调。 |
| `ShowControls` | `bool` | `true` | 当 `Items.Count > 1` 时是否在视口两侧显示前/后切换按钮。 |
| `EnableSwipe` | `bool` | `true` | 是否启用零重建指针拖拽/轻扫手势及惯性吸附。 |
| `EnableWheel` | `bool` | `false` | 是否允许在轨道视口上使用鼠标滚轮步进。 |
| `AnimateTransitions` | `bool` | `true` | 在 `Full` 动效下是否启用 `ArcSpring.Smooth` 滑动过渡。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind / Arc 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `WrapIndex(int index, int count)` | `static int` | `—` | 将任意整数索引安全回绕到 `[0, count)` 区间。 |

## 配套类型

### `CyclicOrientation` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Horizontal` | `0` | 从左到右排列槽位，启用左右按钮与水平拖拽。 |
| `Vertical` | `1` | 从上到下堆叠槽位，启用上下按钮与垂直拖拽。 |

## 相关组件

- [回到顶部](/arc/back-to-top)：滚动偏移超过阈值后浮现的返回顶部触发器。
- [全屏面板](/arc/full-screen-panel)：可展开为全视口覆盖层并支持 Escape 退出的容器。
- [吸顶](/arc/sticky)：可配置偏移量、层级与吸顶阴影的边缘固定包装容器。
- [磁贴面板](/arc/tile-panel)：支持跨行跨列的 Bento 仪表盘网格布局。
- [瀑布流面板](/arc/waterfall-panel)：按最短列均衡排布不等高卡片的多列瀑布流布局。

## 源码

- `src/AwA.Arc.Primitives/Layout/CyclicPanel.cs`
- NuGet 包：`AwAUI.Arc`
