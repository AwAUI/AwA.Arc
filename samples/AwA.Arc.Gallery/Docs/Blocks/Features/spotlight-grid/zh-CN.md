---
title: "聚光灯网格"
summary: "响应式功能卡片网格：指针悬停或点击任意卡片时，点亮其强调色边框与图标徽章，并展开底部的基准指标说明栏。"
---

<Demo name="Spotlight grid" />

## 何时使用

`SpotlightGrid` 以均等规格的响应式网格呈现一组核心功能卡片。当指针移入或点击某张卡片时，该卡片会点亮强调色聚光边框、反色填充图标块，并在底部展开对应的基准指标说明（`MetricCaption` 与 `MetricValue`）：

- **均等权重的能力展示矩阵。** 在自动适配 `1 / 2 / 3` 列的网格中展示 3 到 9 项工程特性（如 `Compiled styling`、`Semantic theming`、`Accessible defaults`、`Vector data viz`、`NativeAOT ready`、`Composable slots`）。
- **克制且可交互的指标展开。** 卡片静置时保持视觉简洁，交互聚焦时展开具体量化的工程指标（如 `0.4 ms`、`120 fps`、`< 40 ms`）。
- **需要细腻交互光感的营销页面。** 无需图片或视频资源，即可在浅色与深色主题下提供一致的聚焦层次感。

## 何时不用

- **需要区分主次并内嵌图表的功能区。** 请使用 [特性便当格](/arc/feature-bento)，为重点能力分配双列宽度与内嵌迷你图。
- **需要明确跳转行动按钮的导航卡片。** 请使用 [卡片](/arc/card) 搭配 [按钮](/arc/button)。
- **需要同时横纵对比所有指标的数据表。** 请使用 [表格](/arc/table) 或 [指标看板](/arc/metrics-dashboard)。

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
    <SpotlightGrid Heading="Crafted primitives, illuminated on focus"
                   Subheading="Hover or click any card to focus the spotlight and reveal its benchmark metric."
                   Class="shadow-resting" />
</div>
```

### C# 用法

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class ArchitectureGridSection : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-5xl p-6",
        Children =
        [
            new SpotlightGrid
            {
                Heading = "Crafted primitives, illuminated on focus",
                Subheading = "Hover or click any card to focus the spotlight and reveal its benchmark metric.",
                Features =
                [
                    new SpotlightFeature("perf", "Compiled styling", "Static stylesheet resolution with zero runtime CSS parsing.", "0.4 ms", "Average style resolution", ArcIcons.Zap),
                    new SpotlightFeature("aot", "NativeAOT ready", "Trim-safe component trees shrink cold startup.", "< 40 ms", "Cold launch to first frame", ArcIcons.Cpu),
                    new SpotlightFeature("a11y", "Accessible defaults", "High-contrast tokens and live regions ship out of the box.", "WCAG AA", "Verified contrast ratios", ArcIcons.ShieldCheck),
                ],
                Class = "shadow-resting",
            },
        ],
    };
}
```

### 结构与响应式网格

- **页头栏**：显示 `Sparkles` 图标、`Heading` 与 `Subheading`。
- **响应式 3 列网格**：通过 `grid-cols-1 sm:grid-cols-2 lg:grid-cols-3` 在手机、平板与桌面端自适应列数，不产生横向溢出。
- **聚光卡片状态**：每张 `SpotlightFeature` 卡片包含图标块、右上角指标 `Badge`、`Title` 与 `Description`。被点亮的卡片会切换为强调色边框、`bg-accent-subtle/25` 底色、`shadow-raised` 阴影、强调色填充图标块，并在底部展开由分隔线隔开的 `MetricCaption` 与 `MetricValue` 行。
- **指针与触控一致**：同时监听 `OnPointerEnter` 与 `OnClick` 更新当前点亮卡片，保证触屏轻点与鼠标悬停体验一致。

### 组合与外壳属性

所有 AwA.Arc 控件均支持 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根外壳，`Rest` 将未匹配属性透传至渲染后的根元素。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 卡片边框、图标徽章背景与卡面底色的过渡由 `transition-colors` 驱动，并遵循 `ArcThemeManager.MotionLevel`：**Full** 启用平滑色彩过渡，**Reduced** 减弱过渡动效，**Off** 立即切换。

## 无障碍与键盘

- 通过 OKLCH 主题令牌在浅色与深色外观下保持语义对比度，并展示清晰的键盘焦点环。
- 每张卡片右上角始终展示指标 `Badge`，即使未悬停也不会丢失关键数值信息。
- 若同一页面放置多个聚光灯网格，可通过 `Rest` 补充描述性的 `aria-label`。

## API 参考

`SpotlightGrid` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Crafted primitives, illuminated on focus"` | 区块页头展示的主标题。 |
| `Subheading` | `string` | `"Hover or click any card to focus the spotlight and reveal its benchmark metric."` | 展示在主标题下方的副标题。 |
| `Features` | `IReadOnlyList<SpotlightFeature>?` | `null` | 自定义功能卡片集合；为 `null` 或空时渲染内置的 6 项架构特性。 |
| `Class` | `string?` | `null` | 合并到组件根元素上的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获的未匹配属性，透传至渲染后的根元素。 |

## 配套类型

### `SpotlightFeature` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于跟踪当前点亮卡片的唯一标识符。 |
| `Title` | `string` | `—` | 卡片内展示的功能标题。 |
| `Description` | `string` | `—` | 解释该能力价值的简明描述文本。 |
| `MetricValue` | `string` | `—` | 显示在卡片顶部徽章与展开底栏中的基准指标值（如 `0.4 ms`）。 |
| `MetricCaption` | `string` | `—` | 卡片点亮时与 `MetricValue` 配对展示的说明标签。 |
| `Icon` | `SvgDocument` | `—` | 渲染在卡片左上角方框中的矢量图标。 |

## 相关组件

- [Scroll story](/arc/scroll-story)：随步骤切换的分步叙事区块，右侧固定预览舞台随当前章节同步更新。
- [Feature bento](/arc/feature-bento)：非对称便当格功能网格，内置实时微可视化与交互式选中说明栏。
- [Comparison table](/arc/comparison-table)：对比矩阵，带高亮主列、分类筛选与桌面/堆叠视图切换。
- [Zoom into UI](/arc/zoom-into-ui)：分层缩放导览区块，支持从工作区全览平滑深入到单个数据事件。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Features/SpotlightGrid.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
