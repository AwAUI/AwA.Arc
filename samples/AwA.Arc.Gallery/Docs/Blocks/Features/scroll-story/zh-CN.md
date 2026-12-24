---
title: "滚动叙事"
summary: "分步交互叙事区块：左侧章节卡片与右侧预览舞台联动，点击章节或步进按钮即可同步更新指标读数、趋势迷你图与进度条。"
---

<Demo name="Scroll story" />

## 何时使用

`ScrollStory` 通过左侧可点击的章节卡片与右侧同步更新的预览舞台，按顺序讲解产品流程或技术演进。点击任意章节或使用 **Previous** / **Next step** 按钮，舞台上的徽章、步骤计数、指标数值、`Sparkline` 曲线和进度条会同步切换：

- **“工作原理”产品介绍区。** 引导访客按四个阶段（`01 · Capture` -> `02 · Model` -> `03 · Act` -> `04 · Scale`）了解端到端价值，每步配套直观的指标。
- **交互式架构或数据管道导览。** 为每个概念步骤搭配真实量级的遥测结果（如 `Events / sec: 48,200`、`Query p95: 42 ms`、`Conversion lift: +28.4%`、`Uptime SLA: 99.99%`）。
- **强调阅读先后顺序的故事页面。** 访客既可依次步进浏览，也可直接点击左侧卡片跳转到感兴趣的章节。

## 何时不用

- **所有功能权重相同且适合同时平铺对比。** 请使用 [特性便当格](/arc/feature-bento) 或 [聚光灯网格](/arc/spotlight-grid)。
- **应用内需要用户填写提交的多步流程。** 请使用 [步骤条](/arc/stepper) 或 [向导](/arc/wizard)。
- **纯长篇技术文档。** 无配套可视化舞台时请使用 [Markdown](/arc/markdown)。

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
    <ScrollStory Heading="From raw event to decisive action"
                 Subheading="Step through each chapter to watch the pinned preview stage adapt."
                 Class="shadow-resting" />
</div>
```

### C# 用法

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class PipelineStorySection : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-5xl p-6",
        Children =
        [
            new ScrollStory
            {
                Heading = "From raw event to decisive action",
                Subheading = "Step through each chapter to watch the pinned preview stage adapt.",
                Chapters =
                [
                    new ScrollStoryChapter("ingest", "01 · Capture", "Stream every product signal", "Normalize SDK events and billing updates in minutes.", "Events / sec", "48,200", [22, 28, 35, 42, 48]),
                    new ScrollStoryChapter("scale", "02 · Scale", "Deploy with deterministic audits", "Pin every transformation to Git and enforce workspace RBAC.", "Uptime SLA", "99.99%", [99.9, 99.95, 99.98, 99.99]),
                ],
                Class = "shadow-resting",
            },
        ],
    };
}
```

### 结构与双栏舞台

- **页头栏**：显示 `Layers` 图标、`Heading` 与 `Subheading`。
- **左侧章节列表**：将每个 `ScrollStoryChapter` 渲染为可点击卡片，包含 `Eyebrow`、`Title` 与 `Body`；当前选中章节带有强调色边框与浅底色，其余章节透明度柔和降为 `opacity-80`。
- **右侧预览舞台**：展示当前章节 `Eyebrow` 徽章、`Step X of Y` 计数、完整标题与说明、指标卡片（`MetricLabel`、`MetricValue`、`Sparkline` 与进度条），以及底部的 **Previous** / **Next step**（末步为 **Restart**）按钮。

### 组合与外壳属性

所有 AwA.Arc 控件均支持 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根外壳，`Rest` 将未匹配属性透传至渲染后的根元素。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 章节卡片选中态切换、底部进度条推进与舞台展示过渡均遵循 `ArcThemeManager.MotionLevel`：**Full** 启用标准过渡，**Reduced** 减弱空间移动，**Off** 立即切换。

## 无障碍与键盘

- 通过 OKLCH 主题令牌在浅色与深色外观下保持语义对比度，并展示清晰的键盘焦点环。
- 章节进度同时通过文本计数（如 `Step 1 of 4`）、进度条和 `Eyebrow` 徽章表达。
- 键盘用户可通过 **Tab** 聚焦舞台内的 **Previous** 与 **Next step** / **Restart** 按钮，按 **Enter** 或 **Space** 步进或重置。
- 若同一页面嵌入多个 `ScrollStory` 区块，可通过 `Rest` 传入描述性的 `aria-label`。

## API 参考

`ScrollStory` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Heading` | `string` | `"From raw event to decisive action"` | 区块页头展示的主标题。 |
| `Subheading` | `string` | `"Step through each chapter to watch the pinned preview stage adapt."` | 展示在主标题下方的副标题。 |
| `Chapters` | `IReadOnlyList<ScrollStoryChapter>?` | `null` | 自定义章节列表；为 `null` 或空时回退为内置的 4 个示例章节。 |
| `Class` | `string?` | `null` | 合并到组件根元素上的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获的未匹配属性，透传至渲染后的根元素。 |

## 配套类型

### `ScrollStoryChapter` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 章节步骤的唯一标识符。 |
| `Eyebrow` | `string` | `—` | 简短的步骤前缀标签（例如 `01 · Capture`）。 |
| `Title` | `string` | `—` | 在章节列表与舞台中显示的标题。 |
| `Body` | `string` | `—` | 说明该步骤内容的正文摘要。 |
| `MetricLabel` | `string` | `—` | 舞台遥测指标的标签名（例如 `Events / sec`）。 |
| `MetricValue` | `string` | `—` | 展示在 `MetricLabel` 旁的格式化指标值。 |
| `SparkValues` | `double[]` | `—` | 由舞台 `Sparkline` 绘制的趋势数值序列。 |

## 相关组件

- [Spotlight grid](/arc/spotlight-grid)：焦点聚光功能网格，悬停或点击卡片时点亮强调色边框并展开基准指标。
- [Feature bento](/arc/feature-bento)：非对称便当格功能网格，内置实时微可视化与交互式选中说明栏。
- [Comparison table](/arc/comparison-table)：对比矩阵，带高亮主列、分类筛选与桌面/堆叠视图切换。
- [Zoom into UI](/arc/zoom-into-ui)：分层缩放导览区块，支持从工作区全览平滑深入到单个数据事件。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Features/ScrollStory.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
