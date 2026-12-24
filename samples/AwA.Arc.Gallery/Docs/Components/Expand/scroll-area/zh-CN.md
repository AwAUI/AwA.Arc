---
title: "滚动区域 (ScrollArea)"
summary: "支持纵向、横向或双向滚动的受限溢出视口，并带渐进式边缘遮罩。"
---

<Demo name="Vertical" />

## 何时使用

`ScrollArea` 为固定尺寸的区域提供独立滚动视口，底层由稳定的 `ScrollController` 驱动，并支持按溢出距离动态显隐的边缘渐隐遮罩。外层容器尺寸保持固定，而内部的列表、横向卡片条带或双向载荷可平滑滚动。

- **侧边栏与活动动态**：在固定高度的检查器中容纳客户活动时间线、变更日志或订单明细，同时保证外部页面布局不动。
- **横向卡片或标签条带**：设置 `Orientation="ScrollOrientation.Horizontal"` 展示溢出画廊、套餐卡片或筛选标签条，而不撑宽页面。
- **开发者工具载荷与日志**：配合 `MaxHeight` 与边缘渐隐提示上方或下方仍有更多内容。
- **代码驱动滚动**：传入外部 `ScrollController` 以编程方式滚动或监听 `Scrolled` 事件，且滚动期间零子组件重建。

## 何时不用

- **逐页切换幻灯片并展示页码指示**：请使用[轮播 (Carousel)](/arc/carousel)。
- **仅需在原位折叠单段长文本**：请使用[可展开文本](/arc/expandable-text)。
- **带列对齐、排序的大量数据行**：请使用[表格 (Table)](/arc/table)或[数据网格 (DataGrid)](/arc/data-grid)，避免在普通 `ScrollArea` 中直接渲染数千行未虚拟化节点。
- **带展开/收起与层级键盘导航的树形结构**：请使用[树视图 (TreeView)](/arc/tree-view)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与基础控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<ScrollArea MaxHeight="220px"
            Orientation="@ScrollOrientation.Vertical"
            FadeSizePx="24"
            class="w-full max-w-md border border-border bg-surface">
    <div class="flex flex-col divide-y divide-border-subtle">
        <div class="px-4 py-2.5 text-sm">v0.1.0 — 初始 Arc 组件套件</div>
        <div class="px-4 py-2.5 text-sm">v0.1.1 — OKLCH 强调色生成器与 8 套预设</div>
        <div class="px-4 py-2.5 text-sm">v0.1.2 — 弹簧按压缩放与 ElasticSlider</div>
        <div class="px-4 py-2.5 text-sm">v0.1.3 — ResizablePanels 与 ScrollArea 边缘渐隐</div>
    </div>
</ScrollArea>
```

### C# 代码用法

```csharp
using AwA.Arc;

var scrollController = new ScrollController();

new ScrollArea
{
    MaxHeight = "220px",
    Orientation = ScrollOrientation.Vertical,
    ScrollController = scrollController,
    ShowFadeMask = true,
    FadeSizePx = 24,
    Class = "w-full max-w-md border border-border bg-surface",
    Children =
    [
        new Div
        {
            Class = "flex flex-col divide-y divide-border-subtle",
            Children =
            [
                new Div { Class = "px-4 py-2.5 text-sm", Children = [new Text("10月20日 · 发票 INV-2026-0412 已支付")] },
                new Div { Class = "px-4 py-2.5 text-sm", Children = [new Text("10月18日 · 席位数从 40 增至 48")] },
                new Div { Class = "px-4 py-2.5 text-sm", Children = [new Text("10月16日 · Webhook 端点已更新")] },
            ],
        },
    ],
};
```

## 示例

### 横向条带

设置 `Orientation="ScrollOrientation.Horizontal"` 以容纳横向溢出的卡片行、图片条带或标签栏；左右渐隐遮罩仅在对应方向存在溢出内容时自动显现。

<Demo name="Horizontal Strip" />

## 结构与状态

### 结构组成

1. **根外框**（`arc-scroll-area`）：`relative overflow-hidden rounded-panel` 容器，设置 `MaxHeight` 时同时约束根节点与视口高度。
2. **滚动视口**（`data-slot="arc-scroll-area-viewport"`）：可聚焦（`tabindex="0"`）且绑定 `ScrollController` 的视口节点，按方向应用溢出类（`overflow-x-hidden overflow-y-auto`、`overflow-x-auto overflow-y-hidden` 或 `overflow-auto`）与 `focus-visible` 焦点环。
3. **边缘渐隐遮罩**（`arc-scroll-area-fade-top` / `-bottom` / `-left` / `-right`）：指针穿透且标记 `aria-hidden="true"` 的渐变蒙版（从 `var(--arc-surface)` 过渡到透明），深度由 `FadeSizePx`（限制在 `8..64 px`）决定，当 `ShowFadeMask` 为 `true` 时按启用轴向渲染。

### 最佳实践

- 务必通过 `MaxHeight` 或受限父容器给出明确尺寸边界；无高度限制的视口会随内容撑开而失去滚动效果。
- 开启 `ShowFadeMask="true"` 时，建议将其放置在 `--arc-surface` 背景表面上；若放在高对比度异色背景上，可设 `ShowFadeMask="false"`。
- 避免嵌套两个沿相同方向滚动的 `ScrollArea`，防止滚轮触底时发生意外跳跃。

### 组合与通用属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 边缘渐隐遮罩监听 `ScrollController.Scrolled` 与布局后回调，直接通过 `SetStyleOverride("opacity", ...)` 命令式更新透明度（零 VDOM 重建），在剩余偏移量小于 `FadeSizePx` 时按比例从 `0` 渐变为 `1`，并附带 `duration-150` CSS 过渡。

## 无障碍与键盘

- 滚动视口设置 `tabindex="0"` 与 `focus-visible` 焦点环，键盘用户可直接聚焦并通过方向键或翻页键滚动内容；装饰性渐隐遮罩标记 `aria-hidden="true"` 与 `pointer-events-none`。
- 若滚动区作为独立区域或信息流地标，建议通过 `Rest` 提供清晰的 `aria-label`。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 将焦点移入或移出滚动视口 |
| `ArrowUp` / `ArrowDown` | 滚动纵向或双向视口 |
| `ArrowLeft` / `ArrowRight` | 滚动横向或双向视口 |
| `PageUp` / `PageDown` / `Home` / `End` | 按整页步进滚动或跳至可滚动轴的起点/终点 |

## API 参考

`ScrollArea` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `FadeSizePx` | `int` | `24` | 边缘渐隐遮罩的逻辑像素深度（限制在 `8..64` 之间）。 |
| `MaxHeight` | `string?` | `null` | 应用于根节点与视口的可选 CSS `max-height` 约束。 |
| `Orientation` | `ScrollOrientation` | `ScrollOrientation.Vertical` | 滚动轴向配置（`Vertical`、`Horizontal` 或 `Both`）。 |
| `ScrollController` | `ScrollController?` | `null` | 可选的外部 `ScrollController`，用于编程控制滚动与监听偏移。 |
| `ShowFadeMask` | `bool` | `true` | 内容溢出时是否在可滚动边缘显示渐进式渐变遮罩。 |
| `Children` | `NodeList?` | `null` | 渲染在滚动视口内部的子节点内容。 |
| `Class` | `string?` | `null` | 合并到外层容器的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至根元素的未匹配属性字典。 |

## 配套类型

### `ScrollOrientation`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Vertical` | `0` | 仅允许纵向滚动（`overflow-y-auto overflow-x-hidden`）。 |
| `Horizontal` | `1` | 仅允许横向滚动（`overflow-x-auto overflow-y-hidden`）。 |
| `Both` | `2` | 允许纵向和横向双向滚动（`overflow-auto`）。 |

## 相关组件

- [可调整面板](/arc/resizable-panels)：可拖拽双窗格分栏布局，可在会溢出的窗格内配合 `ScrollArea` 使用。
- [可展开文本](/arc/expandable-text)：将单段文本截断为几行而非滚动展示。
- [可展开内容](/arc/expandable-content)：带渐隐遮罩与切换按钮的富内容行数限制容器（`ExpandableClamp`）。
- [轮播](/arc/carousel)：带指示器的逐项翻页幻灯片视图。
- [表格](/arc/table)：支持排序与行选择的列对齐表格数据展示。

## 源码

- `src/AwA.Arc.Primitives/Expand/ScrollArea.cs`
- NuGet 包：`AwAUI.Arc`
