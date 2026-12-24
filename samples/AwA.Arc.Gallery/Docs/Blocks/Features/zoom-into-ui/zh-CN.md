---
title: "界面缩放导览"
summary: "分层产品界面导览区块：通过层级胶囊或缩放滑块从完整工作区逐步聚焦到仪表盘、核心指标卡与单条营收事件，每层同步更新说明条与高亮边框。"
---

<Demo name="Zoom into UI" />

## 何时使用

`ZoomIntoUi` 让读者在一个连续的嵌套产品画框内逐级下钻四个观察层级，而无需在多张割裂的截图间跳转。通过点击层级胶囊或拖动同步的缩放 `Slider`，画框会从整体工作台依次聚焦到单个客户增购事件，并实时更新放大倍率说明：

- **产品特性深度讲解。** 引导访客依次浏览 `Workspace`（`1.0×`）、`Dashboard`（`1.6×`）、`Metric`（`2.4×`）与 `Data Point`（`3.5×`）。
- **发布页产品展示。** 用一套主题自适应的矢量界面（包含 KPI 瓷贴、`Sparkline` 与事件标注行）替代多张静态截图。
- **宏观指标到微观事件的关联演示。** 展示顶层工作区指标（`Net Retention: 124%`、`Active Orgs: 1,482`、`Churn Rate: 0.8%`）如何层层下钻到具体交易（`Oct 18 · Acme Corp (+42 seats)`、`+$3,780/mo`）。

## 何时不用

- **展示多个互不相关的独立页面。** 当每一步对应完全不同的界面视图时，请使用 [滚动叙事](/arc/scroll-story) 或 [轮播](/arc/carousel)。
- **将界面拆解为 Z 轴透视叠层。** 请使用 [爆炸视图](/arc/exploded-view)。
- **同时并排对比多项能力。** 请使用 [特性便当格](/arc/feature-bento) 或 [聚光灯网格](/arc/spotlight-grid)。
- **在展示舞台内填写复杂表单。** 嵌套画框专用于导览与聚焦展示，不适合承载数据录入交互。

## 用法

安装 `AwAUI.Arc.Blocks.Marketing`，并在应用启动时注册 Arc 主题令牌与 Marketing 区块控件：

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// 在挂载 UIRoot 时：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc
@using AwA.Arc.Blocks

<div class="mx-auto max-w-5xl p-6">
    <ZoomIntoUi Heading="Zoom into every layer of the product"
                Subheading="Move from the whole workspace down to a single revenue event."
                Class="shadow-resting" />
</div>
```

### C# 用法

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class ProductZoomTour : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-5xl p-6",
        Children =
        [
            new ZoomIntoUi
            {
                Heading = "From full workspace to single signal",
                Subheading = "Step through each magnification level to isolate the breakout revenue event.",
                Class = "shadow-resting",
            },
        ],
    };
}
```

### 结构与缩放层级

- **页头栏**：显示 `ZoomIn` 图标、`Heading`、`Subheading` 与展示当前层级名称（`Workspace`、`Dashboard`、`Metric` 或 `Data Point`）的强调色 `Badge`。
- **控制栏**：将四个层级胶囊按钮与步进 `Slider`（`Min = 0`、`Max = 3`、`Step = 1`，两侧带 `ZoomOut` 与 `ZoomIn` 图标）组合在同一工具条内。
- **说明横幅**：显示当前层级的放大倍率与解说文字（例如 `1.6× · Focused analytics canvas comparing Net Revenue Retention across enterprise cohorts.`）。
- **嵌套产品画框**：
  - **Depth 1/4（`Workspace`）**：高亮外层 `Arc Cloud Workspace` 外壳、面包屑 `/ Analytics / Workspace` 与 `Depth 1/4` 徽章。
  - **Depth 2/4（`Dashboard`）**：高亮 `Revenue & Retention Dashboard` 容器及三张 KPI 卡片（`Net Retention`、`Active Orgs`、`Churn Rate`）；继续放大至 `Metric` 或 `Data Point` 时自动收起 KPI 行以突出焦点。
  - **Depth 3/4（`Metric`）**：高亮 `Expansion MRR` 卡片（`$86,400`、`+18.4% MoM`）及 `Sparkline` 趋势线。
  - **Depth 4/4（`Data Point`）**：高亮最内层的单条事件（`Oct 18 · Acme Corp (+42 seats)` 与 `+$3,780/mo` 徽章）。

### 组合与外壳属性

所有 AwA.Arc 控件均支持 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根外壳，`Rest` 将未匹配属性透传至渲染后的根元素。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 各层边框高亮、阴影层级与 `Slider` 滑块过渡遵循 `ArcThemeManager.MotionLevel`：**Full** 启用平滑过渡，**Reduced** 减弱动效同时保持清晰层级反馈，**Off** 立即切换。

## 无障碍与键盘

- 通过 OKLCH 主题令牌在浅色与深色外观下保持语义对比度，并展示清晰的键盘焦点环。
- 当前缩放深度同时通过 `Depth 1/4`–`Depth 4/4` 文本徽章、胶囊选中态和顶部倍率说明栏清晰传达，不单纯依赖边框颜色。
- 键盘用户可通过 **Tab** 依次聚焦四个层级胶囊与缩放 `Slider`，按 **Enter** / **Space** 激活胶囊，或在滑块上使用 **ArrowLeft** / **ArrowRight** 与 **Home** / **End** 调整层级。

## API 参考

`ZoomIntoUi` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Zoom into every layer of the product"` | 区块页头展示的主标题。 |
| `Subheading` | `string` | `"Move from the whole workspace down to a single revenue event."` | 展示在主标题下方的副标题。 |
| `Class` | `string?` | `null` | 合并到组件根元素上的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获的未匹配属性，透传至渲染后的根元素。 |

## 相关组件

- [Scroll story](/arc/scroll-story)：随步骤切换的分步叙事区块，右侧固定预览舞台随当前章节同步更新。
- [Spotlight grid](/arc/spotlight-grid)：焦点聚光功能网格，悬停或点击卡片时点亮强调色边框并展开基准指标。
- [Feature bento](/arc/feature-bento)：非对称便当格功能网格，内置实时微可视化与交互式选中说明栏。
- [Comparison table](/arc/comparison-table)：对比矩阵，带高亮主列、分类筛选与桌面/堆叠视图切换。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Features/ZoomIntoUi.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
