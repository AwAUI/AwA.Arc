---
title: "数据指标带"
summary: "带动态计数数字、迷你趋势折线图与可点击查看的数据口径说明栏的核心指标展示带，支持细线网格与平铺卡片两种布局切换。"
---

<Demo name="Stats band" />

## 何时使用

`StatsBand` 将三到四项核心实证指标并排呈现，每个指标磁贴均由 `AnimatedCounter` 动态数字、`Badge` 增减徽章以及带填充区域与末端圆点的 `Sparkline` 迷你趋势图组成，并在底部配备交互式口径说明栏。用户可一键切换 `Hairline Grid`（细线网格分隔）或 `Plain`（留白平铺卡片）布局，并通过点击或悬停任意指标查看其 `ContextLine` 验证背景。

- **营销落地页实证区块**：在首屏或功能区下方展示可用性、启动速度或活跃规模（如 `99.99%`、`38 ms`、`18,400+`）。
- **关于我们与投资者关系页**：将关键里程碑数字与测量口径说明结合，增强数据可信度。
- **性能对比展示带**：利用 `Trend` 曲线与增减徽章直观呈现阶段性改善趋势。

## 何时不用

- **需要筛选与下钻的产品实时监控面板**：业务控制台请使用 [Metrics dashboard](/arc/metrics-dashboard) 或 [Metric card](/arc/metric-card)。
- **超过四个核心指标的明细榜单**：建议拆分为多组，或改用 [Data grid](/arc/data-grid) / [Table](/arc/table)。
- **仅需单个数字滚动计数**：请直接使用 [Animated counter](/arc/animated-counter) 原语组件。

## 用法

安装 `AwAUI.Arc.Blocks.Marketing`，并在应用启动时注册 Arc 主题令牌与营销区块控件：

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<StatsBand Heading="Proven at production scale"
           Subheading="Click any stat to inspect its methodology and sparkline trajectory." />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var statsBand = new StatsBand
{
    Heading = "Verified platform benchmarks",
    Subheading = "Click or hover any metric to read how the numbers were measured.",
    Stats =
    [
        new("s1", "Median response", 38, "N0", null, " ms", "-52% YoY", "Measured at the edge across 34 regions.", [82, 74, 65, 58, 49, 43, 38]),
        new("s2", "Production uptime", 99.99, "N2", null, "%", "0 Sev-1 incidents", "Audited trailing 12-month SLA.", [99.95, 99.97, 99.98, 99.98, 99.99, 99.99, 99.99]),
        new("s3", "Active teams", 18400, "N0", null, "+", "+24% YoY", "Verified across 42 countries with SSO enabled.", [112, 125, 138, 149, 162, 171, 184]),
    ],
};
```

### 结构与状态

1. **顶部标题栏**：左侧以 `ArcIcons.ChartBar` 搭配 `Heading` 和 `Subheading`，右侧提供 `Hairline Grid` 与 `Plain` 布局切换胶囊按钮。
2. **指标网格（`grid-cols-1 sm:grid-cols-2 lg:grid-cols-4`）**：
   - **细线网格模式（`Hairline Grid`）**：采用 `gap-px bg-border-subtle border-b border-border-subtle` 在 1 列、2×2 与 4 列布局下统一绘制清晰的 `1px` 行列细线；当前激活项呈 `bg-surface-muted` 底色，其余单元格为 `bg-surface hover:bg-surface-muted`。
   - **平铺模式（`Plain`）**：单元格保留 `gap-4` 留白间距，激活项带有 `border-accent bg-accent-subtle/20` 边框高亮。
3. **指标磁贴（`<button type="button">`）**：依次包含指标 `Label`、`BadgeVariant.Success` 趋势徽章、等宽对齐（`tabular-nums`）的 `AnimatedCounter`（`AnimateOnView = true`）以及装饰性 `Sparkline`（`140 × 30`，开启 `AnimateOnMount = true`、`IsInteractive = false` 与 `aria-hidden="true"`）。点击、悬停或键盘聚焦磁贴都会同步更新底部口径栏。
4. **底部口径说明栏**：固定于网格下方（`bg-surface-muted/35`），以 `ArcIcons.Info` 图标配合 `"{Label}: {ContextLine}"` 展示当前选中指标的统计口径。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`

## 动效

- 核心数值由 `AnimatedCounter`（`AnimateOnView = true`）驱动计数动画并配合 `tabular-nums` 避免计数过程中数字列抖动，同时 `Sparkline` 启用了 `AnimateOnMount = true`。
- 磁贴悬停与切换态通过 `transition-colors` 平滑过渡背景与边框色，全局遵循 `ArcThemeManager.MotionLevel`（**Full**、**Reduced** 或 **Off**）。

## 无障碍与键盘

- 每个指标磁贴均为原生 `<button type="button">`，设置 `aria-pressed="true" | "false"`、`focus-visible:ring-2` 内嵌焦点环，并在 `OnFocus`、`OnClick` 与 `OnPointerEnter` 时同步更新底部口径说明栏（可通过 `Tab` / `Shift+Tab` 与 `Enter` / `Space` 切换）；内部 `Sparkline` 设为 `IsInteractive = false` 与 `aria-hidden="true"`，避免干扰焦点遍历。
- 每项指标均同时提供格式化数字（`Prefix` + `Value` + `Suffix`）、文本 `Label`、对比 `Delta` 徽章以及底部完整 `ContextLine` 说明，不依赖颜色或迷你折线形状单独传递信息。
- `Hairline Grid` 与 `Plain` 切换按钮为标准可聚焦按钮，支持通过 `Tab` 导航并用 `Enter` 或 `Space` 切换布局。
- 若作为独立地标区域使用，可通过 `Rest` 添加描述性 `aria-label`。

## 响应式

- 网格列数随视口自动调整：超窄屏单列（`grid-cols-1`）、`sm` 屏两列（`sm:grid-cols-2`）、`lg` 屏四列（`lg:grid-cols-4`）。
- 在 `Hairline Grid` 模式下，基于 `bg-border-subtle` 的 `gap-px` 间隙可在单列、`sm` 两列（`2×2`）与 `lg` 四列布局间自动保持利落一致的 `1px` 分隔线。

## API 参考

`StatsBand` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Proven at production scale"` | 显示在区块顶部标题栏的主标题。 |
| `Subheading` | `string` | `"Click any stat to inspect its methodology and sparkline trajectory."` | 显示在主标题下方的副标题说明。 |
| `Stats` | `IReadOnlyList<StatBandItem>?` | `null` | 展示的指标磁贴集合；为空或 `null` 时使用内置 4 项生产级基准指标。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 配套类型

### `StatBandItem`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 指标唯一标识符，用于在底部口径说明栏中追踪激活项。 |
| `Label` | `string` | `—` | 显示在磁贴左上角与口径栏前缀的指标名称。 |
| `Value` | `double` | `—` | 交由 `AnimatedCounter` 计数展示的目标数值。 |
| `Format` | `string` | `—` | 传递给 `AnimatedCounter` 的标准 .NET 数字格式字符串（如 `"N0"`、`"N1"`、`"N2"`）。 |
| `Prefix` | `string?` | `—` | 可选的数值前缀（例如 `"$"`）。 |
| `Suffix` | `string?` | `—` | 可选的数值后缀（例如 `"+"`、`"% "`、`" ms"`、`"M"`）。 |
| `Delta` | `string` | `—` | 显示在 `BadgeVariant.Success` 徽章中的简短同比/环比说明（如 `"+24% YoY"`）。 |
| `ContextLine` | `string` | `—` | 选中或悬停该指标时展示在底部说明栏的数据口径与来源解释。 |
| `Trend` | `double[]` | `—` | 渲染在磁贴底部的 `Sparkline` 迷你趋势数据序列。 |

## 相关组件

- [Logo marquee](/arc/logo-marquee)：带暂停与速度控制的水平连续滚动客户标志带。
- [Logo field](/arc/logo-field)：可点击展开客户证言与指标卡片的标志墙。
- [Studio perspectives](/arc/studio-perspectives)：带星级评分与自动轮播控制的大号评价舞台。
- [Metric card](/arc/metric-card)：适合业务控制台的单个实时指标卡片。
- [Animated counter](/arc/animated-counter)：独立的滚动数字计数原语组件。
- [Metrics dashboard](/arc/metrics-dashboard)：包含多图表与实时指标的分析工作区。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/SocialProof/StatsBand.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
