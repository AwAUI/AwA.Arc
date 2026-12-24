---
title: "对比表格"
summary: "带有高亮主列、分类分组筛选以及桌面表格/堆叠卡片视图切换的我方与替代方案对比矩阵。"
---

<Demo name="Comparison table" />

## 何时使用

`ComparisonTable` 用于在定价页、架构对比页或替代方案页展示“我方与对比方案”的功能矩阵。它突出显示 `AwA.Arc` 列并对比 `Legacy Kit` 与 `Hand-rolled` 方案，按分类自动分组，并支持在紧凑的 **Table** 矩阵与 **Stacked** 卡片视图之间切换：

- **产品对比与替代方案页面。** 并排展示架构保证（如 `NativeAOT & IL trimming compatible`、`Compile-time Tailwind CSS v4 tokens`）、动效品质与无障碍完备度。
- **按分类筛选能力项。** 自动从 `Rows` 数据中提取唯一分类生成筛选胶囊（如 `All`、`Architecture`、`Craft & Motion`、`Accessibility`），帮助访问者聚焦重点领域。
- **兼顾宽屏矩阵与窄屏卡片。** 点击页头的 **Table** / **Stacked** 切换胶囊，即可在窄屏下把每一行转换为更易阅读的全宽对比卡片。

## 何时不用

- **对比自家产品的不同付费套餐。** 展示同一产品的 Starter、Pro、Enterprise 套餐差异时，请使用 [套餐对比](/arc/plan-comparison)。
- **需要随席位或用量滑块实时算价。** 请使用 [定价计算器](/arc/pricing-calculator)。
- **需要排序和服务端分页的大型数据集。** 请使用 [表格](/arc/table) 或 [数据网格](/arc/data-grid)。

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
    <ComparisonTable Heading="Why teams switch to AwA.Arc"
                     Subheading="Compare production readiness across architecture, motion, and accessibility."
                     Class="shadow-resting" />
</div>
```

### C# 用法

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class AlternativesPage : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-5xl p-6",
        Children =
        [
            new ComparisonTable
            {
                Heading = "Why teams standardize on AwA.Arc",
                Subheading = "Production guarantees compared across three implementation approaches.",
                Rows =
                [
                    new ComparisonRow("Architecture", "NativeAOT & IL trimming", ComparisonCellKind.Included, ComparisonCellKind.Missing, ComparisonCellKind.Partial, "Zero runtime reflection"),
                    new ComparisonRow("Craft & Motion", "Critically damped springs", ComparisonCellKind.Included, ComparisonCellKind.Partial, ComparisonCellKind.Missing),
                    new ComparisonRow("Accessibility", "ARIA roles & live announcer", ComparisonCellKind.Included, ComparisonCellKind.Missing, ComparisonCellKind.Missing),
                ],
                Class = "shadow-resting",
            },
        ],
    };
}
```

### 结构与视图模式

- **页头栏**：显示 `Table` 图标、`Heading`、`Subheading` 以及 **Table** / **Stacked** 视图切换按钮。
- **分类筛选栏**：自动从 `Rows` 中提取分类标签（当 `Rows` 为 `null` 或空时使用内置 7 行基准数据），并在最前方附加 `All` 胶囊。
- **Table 视图**：12 列网格（`Capability`、`AwA.Arc`、`Legacy Kit`、`Hand-rolled`），带大写分类分组条、特性名下方的可选 `Note` 说明、浅强调色高亮的 `AwA.Arc` 列，以及语义徽章单元格（`Yes`、`Partial`、`No`）。
- **Stacked 视图**：采用 `grid-cols-1 md:grid-cols-2` 响应式卡片网格，将每条 `ComparisonRow` 渲染为带分类 `Badge` 与三栏并排状态格的独立卡片。

### 组合与外壳属性

所有 AwA.Arc 控件均支持 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根外壳，`Rest` 将未匹配属性透传至渲染后的根元素。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **Table** / **Stacked** 视图切换以及分类筛选胶囊的选中过渡遵循 `ArcThemeManager.MotionLevel`：**Full** 启用标准过渡，**Reduced** 减弱动效，**Off** 立即切换。

## 无障碍与键盘

- 通过 OKLCH 主题令牌在浅色与深色外观下保持语义对比度，并展示清晰的键盘焦点环。
- 支持状态不单纯依赖颜色表达：每个单元格同时使用不同几何图标（`Check`、`Minus`、`X`）与清晰文字标签（`Yes`、`Partial`、`No`）。
- 键盘用户可通过 **Tab** 依次导航 **Table** / **Stacked** 切换按钮及各个分类筛选胶囊，按 **Enter** 或 **Space** 激活。

## API 参考

`ComparisonTable` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Why teams switch to AwA.Arc"` | 区块页头展示的主标题。 |
| `Subheading` | `string` | `"Compare production readiness across architecture, motion, and accessibility."` | 展示在主标题下方的副标题。 |
| `Rows` | `IReadOnlyList<ComparisonRow>?` | `null` | 自定义对比行数据；为 `null` 或空时渲染内置 7 行基准数据。 |
| `Class` | `string?` | `null` | 合并到组件根元素上的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获的未匹配属性，透传至渲染后的根元素。 |

## 配套类型

### `ComparisonCellKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Included` | `0` | 原生完整支持（显示 `Check` 图标与 `Yes` 徽章）。 |
| `Partial` | `1` | 部分支持或需要额外配置（显示 `Minus` 图标与 `Partial` 徽章）。 |
| `Missing` | `2` | 不支持该能力（显示 `X` 图标与 `No` 徽章）。 |

### `ComparisonRow` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Category` | `string` | `—` | 分类名称，同时用于表格分组标题与筛选胶囊。 |
| `Feature` | `string` | `—` | 所对比的功能特性或工程能力名称。 |
| `Arc` | `ComparisonCellKind` | `—` | 高亮主列 `AwA.Arc` 的支持程度。 |
| `LegacyKit` | `ComparisonCellKind` | `—` | `Legacy Kit` 对比列的支持程度。 |
| `HandRolled` | `ComparisonCellKind` | `—` | `Hand-rolled` 自研方案对比列的支持程度。 |
| `Note` | `string?` | `null` | 在 Table 视图中显示于特性名下方的可选补充说明。 |

## 相关组件

- [Scroll story](/arc/scroll-story)：随步骤切换的分步叙事区块，右侧固定预览舞台随当前章节同步更新。
- [Spotlight grid](/arc/spotlight-grid)：焦点聚光功能网格，悬停或点击卡片时点亮强调色边框并展开基准指标。
- [Feature bento](/arc/feature-bento)：非对称便当格功能网格，内置实时微可视化与交互式选中说明栏。
- [Zoom into UI](/arc/zoom-into-ui)：分层缩放导览区块，支持从工作区全览平滑深入到单个数据事件。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Features/ComparisonTable.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
