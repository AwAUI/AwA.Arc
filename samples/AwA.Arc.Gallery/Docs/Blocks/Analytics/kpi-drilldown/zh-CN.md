---
title: "KPI 下钻"
summary: "带迷你趋势线与周期变化徽章的可选 KPI 卡片组，点击任意卡片即可联动下方详情面板，查看趋势 LineChart、可开关的上一周期对比线、可步进的光标读数以及维度构成拆解。"
---

<Demo name="KPI drilldown" />

## 何时使用

`KpiDrilldown` 将顶部易于快速扫描的一排 KPI 卡片与下方即时联动的下钻分析区结合在一起。每张卡片呈现格式化核心指标、带符号周期变化徽章以及行内 `Sparkline`；点击任意卡片，下方详情面板便会切换为该指标的 12 期 `LineChart`、可选上一周期对比曲线、光标滑块与维度占比条。

- **财务与增长全景概览**：在顶部保持 `Net MRR`、`Weekly Active Teams`、`Trial → Paid` 与 `Gross Churn` 一览无余，同时在下方聚焦分析其中一项指标的走势与结构贡献。
- **同期对比检验**：切换 `Prior period` 开关可将 `PriorSeries` 叠加在 `CurrentSeries` 之上；直接在 `LineChart` 上悬停或点击数据点，或操作 `Cursor` 滑块与 `←` / `→` 按钮，均可同步读取精确点位差值（`{Period}: {Value} ({Delta} vs prior)`）。
- **维度归因拆解**：通过右侧 `Dimension breakdown` 面板的 `ProgressBar` 与同比变化，查看 `Enterprise`、`Mid-Market`、`Self-Serve Pro` 或各大区对当前指标的占比贡献。

## 何时不用

- **需要按 7D / 30D / 90D / 1Y 预设切换时间窗口**：请使用 [指标探索器](/arc/metric-explorer)。
- **仅需展示静态指标卡片而不需要图表与维度下钻**：请使用 [指标卡片](/arc/metric-card) 或 [指标仪表盘](/arc/metrics-dashboard)。
- **需要自由组合行、列维度与聚合函数**：请使用 [透视表构建器](/arc/pivot-builder)。

## 用法

安装 `AwAUI.Arc.Blocks.Analytics`，并在应用启动时注册 Arc 主题令牌与分析区块控件：

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Blocks

<KpiDrilldown Title="核心经营 KPI"
              Subtitle="选择任意核心指标卡片，查看 6 个月走势、上期对比与客户分层贡献。"
              Metrics="@_customMetrics" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var drilldown = new KpiDrilldown
{
    Title = "核心经营 KPI",
    Subtitle = "选择任意核心指标卡片，查看 6 个月走势、上期对比与客户分层贡献。",
    Metrics =
    [
        new KpiDrilldownMetric(
            Id: "nrr",
            Label: "净美元留存率 (NRR)",
            FormattedValue: "118.4%",
            DeltaPct: 4.2,
            UnitPrefix: "",
            UnitSuffix: "%",
            PeriodLabels: ["Feb", "Mar", "Apr", "May", "Jun", "Jul"],
            CurrentSeries: [113.8, 114.6, 115.9, 116.8, 117.6, 118.4],
            PriorSeries: [110.2, 110.8, 111.5, 112.1, 113.0, 113.6],
            Breakdown:
            [
                new KpiDimensionItem("Enterprise", 124.2, 0.56, 5.4),
                new KpiDimensionItem("Mid-Market", 114.8, 0.31, 3.1),
                new KpiDimensionItem("Self-Serve", 104.5, 0.13, 1.2),
            ]),
    ],
};
```

## 结构与状态

### KPI 卡片栏与详情面板

1. **KPI 卡片网格**：以最多四列布局（`grid-cols-1 sm:grid-cols-2 lg:grid-cols-4`）排列可选卡片按钮。每张卡片包含指标名称 `Label`、变化率 `Badge`、大号 `FormattedValue` 以及 `92f × 30f` 的 `Sparkline`（带面积填充和终点圆点）。常规指标以 `DeltaPct >= 0` 显示 `Success`（`--arc-series-1` 折线）；对于流失率类指标（`Id` 为 `"churn"` 或 `Label` 包含 `"churn"`），数值越低越好，`DeltaPct <= 0` 会显示为 `Success`。点击后当前卡片高亮为 `border-accent bg-accent-subtle/35 shadow-resting`，并将光标重置到最新一期。
2. **趋势图区**：显示 `{Label} trend` 标题、当前光标读数、控制是否以 `--arc-text-muted` 叠加 `PriorSeries` 的 `Prior period` 开关、AwA.Arc `LineChart`（`480f × 200f`，通过 `OnActiveIndexChanged` 与图表点位交互实时同步光标），以及底部的 `Cursor` 滑块与 `←` / `→` 按钮。
3. **维度拆解区**：展示每条 `KpiDimensionItem` 的名称、格式化数值（`UnitPrefix + Compact(Value) + UnitSuffix`）、带符号同比变化（流失率指标同样将负变化标记为 `text-success`），以及按 `ShareFraction` 绘制的 `ProgressBar`。

### 空数据集兜底

当 `Metrics` 为空集合时，`KpiDrilldown` 会安全渲染仅含页眉栏的 `BlockParts.Shell` 容器，不会抛出异常或留下空白图表占位。

### 组合与通用属性

`KpiDrilldown` 支持标准 AwA.Arc 组合属性：`Class` 会将 Tailwind/Arc 工具类合并至外层容器，`Rest` 通过 `[CaptureUnmatchedAttributes]` 将未匹配属性透传至根元素。

### 设计令牌

本区块及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-danger`、`--arc-focus-ring`、`--arc-foreground`、`--arc-series-1`、`--arc-series-2`、`--arc-shadow-resting`、`--arc-success`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-text-muted`、`--arc-text-secondary`

## 动效

- KPI 卡片按钮应用 `.arc-analytics-surface` 过渡类，在悬停或切换选中态时平滑过渡边框、底色与阴影；`LineChart` 与 `Sparkline` 会随数据更新平滑渲染。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用卡片表面与图表过渡；**Reduced** 收敛为 `120ms` 淡入淡出；**Off** 立即完成状态切换。

## 无障碍与键盘

- 每张 KPI 卡片均渲染为原生 `<button type="button">`，带有实时 `aria-pressed` 状态与 `focus-visible:ring-2 focus-visible:ring-focus-ring` 焦点环。
- `Prior period` 开关、`Cursor` 滑块与 `←` / `→` 步进按钮均支持完整键盘导航，不依赖指针精确定位即可逐期读取趋势数值。
- 内置礼貌实时播报区域 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在点击切换 KPI 卡片时播报 `"Expanded {Label} drilldown."`。

## API 参考

`KpiDrilldown` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"KPI drilldown"` | 页眉栏显示的主标题。 |
| `Subtitle` | `string` | `"Select any headline KPI to inspect its trend, prior-period overlay, and dimension breakdown."` | 显示在主标题下方的辅助说明文本。 |
| `Metrics` | `IReadOnlyList<KpiDrilldownMetric>` | `4 items` | 包含当前/上期序列与维度拆解明细的 KPI 指标集合。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `KpiDrilldownMetric` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 稳定唯一标识，用于记录当前选中的 KPI 卡片。 |
| `Label` | `string` | `—` | 显示在 KPI 卡片和详情区标题中的指标名称。 |
| `FormattedValue` | `string` | `—` | 显示在 KPI 卡片上的格式化核心数值（如 `"$418.2K"`）。 |
| `DeltaPct` | `double` | `—` | 卡片徽章上展示的带符号周期变化百分比。 |
| `UnitPrefix` | `string` | `—` | 拼接在光标读数与维度明细数值前的前缀（如 `"$"`）。 |
| `UnitSuffix` | `string` | `—` | 拼接在光标读数与维度明细数值后的后缀（如 `"K"` 或 `"%"`）。 |
| `PeriodLabels` | `IReadOnlyList<string>` | `—` | 与 `CurrentSeries`、`PriorSeries` 索引对应的横轴标签列表。 |
| `CurrentSeries` | `IReadOnlyList<double>` | `—` | 当前周期的时间序列数值，用于绘制卡片迷你图与主趋势线。 |
| `PriorSeries` | `IReadOnlyList<double>` | `—` | 开启 `Prior period` 时叠加绘制的上一周期对比序列。 |
| `Breakdown` | `IReadOnlyList<KpiDimensionItem>` | `—` | 渲染在右侧维度拆解面板中的分组占比条目列表。 |

### `KpiDimensionItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 维度分组名称（如 `"Enterprise"` 或 `"North America"`）。 |
| `Value` | `double` | `—` | 该分组的指标数值，将自动搭配父指标的 `UnitPrefix` 与 `UnitSuffix` 格式化。 |
| `ShareFraction` | `double` | `—` | 占总量的归一化比例（`0–1`），用于控制 `ProgressBar` 宽度。 |
| `DeltaPct` | `double` | `—` | 该维度分组的带符号同比变化百分比。 |

## 相关组件

- [指标探索器](/arc/metric-explorer)：支持 7D/30D/90D/1Y 窗口预设与逐日游标检视的 KPI 分析面板。
- [指标仪表盘](/arc/metrics-dashboard)：面向全局总览的多面板业务指标仪表盘布局。
- [收入探索器](/arc/revenue-explorer)：按新增、扩展与流失三层堆叠呈现月度经常性收入的分析区块。
- [账户健康度](/arc/account-health)：整合径向健康仪表盘、风险标记与挽留行动的客户健康卡片。

## 源码

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/KpiDrilldown.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Analytics`
