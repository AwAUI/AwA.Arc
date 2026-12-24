---
title: "特性便当格"
summary: "非对称便当格功能展示区：不同跨度的卡片内嵌实时迷你可视化（折线图、状态行、指标徽章与计数动画），点击卡片即可高亮选中并切换底部的工程说明。"
---

<Demo name="Feature bento" />

## 何时使用

`FeatureBento` 将核心产品能力排布在非对称 3 列便当格（`md:grid-cols-3`）中：核心能力占据双列宽卡片，配套保障占据单列卡片。每张卡片顶部带有图标框、标题与精炼说明，底部内嵌主题自适应可视化组件（`Sparkline`、平台状态行、AOT 徽章或 `AnimatedCounter`），点击任意卡片都会激活选中态并更新底部的详细说明栏：

- **平台或产品能力全景展示。** 在同一网格中错落有致地呈现帧预算延迟、零反射 AOT 安全性、跨端一致性与设计令牌体系四大支柱。
- **无需静态截图的营销落地页。** 用随主题实时渲染的矢量 `Sparkline` 与状态标签代替容易过时的产品截图。
- **交互式架构细节探索。** 访问者点击任意便当卡片即可点亮 `Selected` 徽章，并在底部提示栏读取更深入的技术保障说明。

## 何时不用

- **所有功能权重完全相同。** 若希望每张卡片尺寸一致并在悬停或点击时高亮展开指标，请使用 [聚光灯网格](/arc/spotlight-grid)。
- **按步骤讲解连续工作流。** 请使用 [滚动叙事](/arc/scroll-story)。
- **展示真实生产监控数据。** 需绑定实时业务数据源时，请使用 [指标看板](/arc/metrics-dashboard) 或独立的 [迷你折线图](/arc/sparkline) / [折线图](/arc/line-chart)。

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
    <FeatureBento Heading="Built for teams who sweat the details"
                  Subheading="Click any bento card to inspect its live telemetry and architectural guarantees."
                  Class="shadow-resting" />
</div>
```

### C# 用法

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class LandingFeaturesSection : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-5xl p-6",
        Children =
        [
            new FeatureBento
            {
                Heading = "Engineered for predictable 120Hz UI",
                Subheading = "Inspect any card to see how AwA.Arc pairs NativeAOT safety with tokenized styling.",
                Class = "shadow-resting",
            },
        ],
    };
}
```

### 结构与网格布局

- **页头栏**：显示 `LayoutGrid` 图标、`Heading`、`Subheading` 与 `Bento Grid` 强调色徽章。
- **双列宽卡片（`md:col-span-2`）**：
  - **Sub-12ms frame budget**：展示 `p95 frame time`（`9.8 ms`、`-45% vs reflection UI`）与带面积填充和终点的 `Sparkline`。
  - **Semantic design tokens**：组合 `AnimatedCounter`（`145 blocks`、`+37 marketing`）与吞吐趋势 `Sparkline`。
- **单列卡片（`md:col-span-1`）**：
  - **Zero-reflection AOT**：展示 `IsAotCompatible`、`IsTrimmable` 与 `0 warnings` 徽章。
  - **Multi-region ready**：展示 `macOS arm64`、`Windows x64` 与 `Linux Wayland` 平台健康状态行。
- **底部说明栏**：带 `Info` 图标，随当前选中的卡片实时切换对应的架构解释。

### 组合与外壳属性

所有 AwA.Arc 控件均支持 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根外壳，`Rest` 将未匹配属性透传至渲染后的根元素。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- `AnimatedCounter` 数字滚动、卡片边框高亮过渡与迷你图渲染均遵循 `ArcThemeManager.MotionLevel`：**Full** 启用平滑过渡，**Reduced** 减弱空间移动，**Off** 立即切换。

## 无障碍与键盘

- 通过 OKLCH 主题令牌在浅色与深色外观下保持语义对比度，并展示清晰的键盘焦点环。
- 选中卡片会显示显式的 `Selected` `Badge` 与强调色边框，不单纯依赖颜色表达激活状态。
- 状态行与指标将具体数值和文本标签（`Healthy`、`9.8 ms`、`145 blocks`）与语义色结合。
- 若同一页面嵌入多个特性网格，可通过 `Rest` 提供描述性的 `aria-label`。

## API 参考

`FeatureBento` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Built for teams who sweat the details"` | 区块页头展示的主标题。 |
| `Subheading` | `string` | `"Click any bento card to inspect its live telemetry and architectural guarantees."` | 展示在主标题下方的副标题。 |
| `Class` | `string?` | `null` | 合并到组件根元素上的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获的未匹配属性，透传至渲染后的根元素。 |

## 相关组件

- [Scroll story](/arc/scroll-story)：随步骤切换的分步叙事区块，右侧固定预览舞台随当前章节同步更新。
- [Spotlight grid](/arc/spotlight-grid)：焦点聚光功能网格，悬停或点击卡片时点亮强调色边框并展开基准指标。
- [Comparison table](/arc/comparison-table)：对比矩阵，带高亮主列、分类筛选与桌面/堆叠视图切换。
- [Zoom into UI](/arc/zoom-into-ui)：分层缩放导览区块，支持从工作区全览平滑深入到单个数据事件。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Features/FeatureBento.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
