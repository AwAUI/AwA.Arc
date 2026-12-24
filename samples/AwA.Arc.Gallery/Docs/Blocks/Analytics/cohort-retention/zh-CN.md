---
title: "队列留存"
summary: "逐月呈现各注册队列活跃留存率的热力三角形与留存曲线双视图分析区块：内置全部账户、企业版、自助版与年付分段筛选胶囊，三项核心留存指标卡，以及可点击和步进的单元格读数栏。"
---

<Demo name="Cohort retention" />

## 何时使用

`CohortRetention` 回答各个注册月份的客户群在 `M0` 至 `M7` 各月的留存比例，以及较新队列相比早期队列是否有所改善。在 `Heatmap` 模式下，热力三角形通过 OKLab 色彩插值从 `--arc-surface-muted` 向 `--arc-series-1` 渐进着色；切换到 `Curves` 模式后，所有队列会同屏绘制在同一张 `LineChart` 中，方便横向对比留存曲线斜率与收敛平台。

- **增长与客户成功复盘**：借助顶部的三张 KPI 磁贴（`Month 1 avg retention`、`Newest vs oldest (M3)` 与 `Month 6 baseline`），第一时间判断首月激活与中长期留存趋势。
- **客户分段对比**：通过 `All accounts`、`Enterprise`、`Self-serve` 与 `Annual` 分段筛选按钮，原位重算各队列单元格数值、核心指标与留存曲线。
- **精确单元格读数**：点击热力图任意单元格（或使用读数栏的 `←` / `→` 按钮步进），即可查看精确留存百分比及留存账户数（`{retained} of {Size} accounts`）。

## 何时不用

- **仅需展示单一总体的留存率走势**：若无需按注册批次拆解队列，请使用 [折线图](/arc/line-chart) 或 [指标卡片](/arc/metric-card)。
- **展示用户按步骤依次转化的漏斗路径**：访问、注册与流失阶段流转应使用 [用户旅程流向](/arc/journey-flow) 或 [漏斗图](/arc/funnel-chart)。
- **需要大跨度可排序或可编辑的明细数据表**：请使用 [DataGrid](/arc/data-grid) 或 [数据表格](/arc/table)。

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

<CohortRetention Title="按注册月份统计的工作区留存"
                 Subtitle="对比不同套餐分段的月度留存表现，点击单元格查看实际留存账户数。"
                 Class="w-full" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var retention = new CohortRetention
{
    Title = "按注册月份统计的工作区留存",
    Subtitle = "对比不同套餐分段的月度留存表现，点击单元格查看实际留存账户数。",
    Class = "w-full",
};
```

## 结构与状态

### 页眉、分段筛选与核心指标

1. **页眉栏**：显示 `Title`、`Subtitle` 与右上角的 `SegmentedControl` 视图切换器（`Heatmap` 与 `Curves`）。
2. **分段筛选胶囊**：使用 `BlockParts.PillButton` 渲染 `All accounts`、`Enterprise`、`Self-serve` 与 `Annual` 四个筛选按钮，实时切换数据分段并维护 `aria-pressed` 状态。
3. **核心 KPI 磁贴行**：包含 3 张响应式指标卡片——全体队列首月平均留存（`Month 1 avg retention`）、最新具备 M3 数据队列相对 `Jan 2026` 的百分点差（`Newest vs oldest (M3)`），以及第 6 个月基准留存（`Month 6 baseline`，达到 `62%` 及以上标记为正向）。

### 热力三角形与留存曲线双视图

- **热力图模式（`heatmap`）**：渲染最小宽度 `560px` 的横向可滚动表格（`Cohort`、`Size` 及 `M0`–`M7` 列）。每个已测量单元格将留存率按 `(pct - 40) / 60` 归一化并钳制在 `0.05..1.0`，通过 `ArcColor.LerpOklab(tokens.SurfaceMuted, tokens.Series1, norm * 0.78)` 生成背景色；当 `norm > 0.55` 时自动切换文字为 `text-background` 以保证对比度。尚未到达的月份显示柔和占位格，选中单元格带有 `ring-2 ring-foreground` 外框。
- **曲线模式（`curves`）**：为每个队列构建独立的 `LineSeries`（配色来自 `BlockParts.SeriesColor(i)`），通过 AwA.Arc `LineChart`（`Width = 640f`、`Height = 250f`、`ShowDots = true`、`ShowLegend = true`）绘制 `M0`–`M7` 留存曲线；在折线图上悬停或划动月份索引时，会通过 `OnActiveIndexChanged` 将当前月份（钳制在所选队列已测月份范围内）同步到下方的光标读数栏。
- **光标读数栏**：展示当前选中单元格的 `{Cohort} · M{col}` 徽章、保留一位小数的留存率及具体账户数，并提供 `←` / `→` 按钮在当前队列行内逐月步进。

### 组合与通用属性

`CohortRetention` 支持标准 AwA.Arc 组合属性：`Class` 会将 Tailwind/Arc 工具类合并至外层容器，`Rest` 通过 `[CaptureUnmatchedAttributes]` 将未匹配属性透传至根元素。

### 设计令牌

本区块及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-subtle`、`--arc-focus-ring`、`--arc-foreground`、`--arc-series-1`、`--arc-series-2`、`--arc-series-3`、`--arc-series-4`、`--arc-success`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-text-muted`、`--arc-text-secondary`

## 动效

- 热力图单元格使用 `.arc-analytics-cell` 过渡类平滑变化背景色与轮廓阴影，分段胶囊与步进按钮应用 `.arc-block-pill` 样式过渡。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用单元格与曲线过渡；**Reduced** 将 `.arc-analytics-cell` 收敛为 `120ms` 透明度渐变并移除缩放位移；**Off** 立即完成切换。

## 无障碍与键盘

- 每个已测量热力图单元格均渲染为原生 `<button type="button">` 并带有 `focus-visible:ring-2 focus-visible:ring-focus-ring` 焦点环；分段筛选按钮维护 `aria-pressed` 状态。
- 页眉 `SegmentedControl` 支持左右方向键在 `Heatmap` 与 `Curves` 间切换；底部读数栏中的 `←` / `→` 按钮可通过键盘直接移动选中月份。
- 内置礼貌实时播报区域 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在切换视图、筛选分段或点击热力图单元格时播报对应状态（如 `"{Cohort} Month {col}: {pct}% retained."`）。

## API 参考

`CohortRetention` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Cohort retention"` | 页眉栏显示的主标题。 |
| `Subtitle` | `string` | `"Percentage of each signup cohort still active by month. Compare segments or switch to retention curves."` | 显示在主标题下方的辅助说明文本。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `CohortRow` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Cohort` | `string` | `—` | 队列起始月份标签（如 `"Jan 2026"`）。 |
| `Size` | `int` | `—` | 该队列在 `M0` 时的初始账户或用户规模。 |
| `Retention` | `IReadOnlyList<double>` | `—` | 按月份顺序（从 `M0` 到最新已测月份）排列的留存率百分比列表（`0–100`）。 |

## 相关组件

- [KPI 下钻](/arc/kpi-drilldown)：可展开趋势图与维度拆解的 KPI 卡片组。
- [指标探索器](/arc/metric-explorer)：支持指标切换、周期窗口调整与上期对比的分析视图。
- [收入探索器](/arc/revenue-explorer)：将月度经常性收入按新增、扩展与流失三层堆叠展示的探索器。
- [MRR 瀑布图](/arc/mrr-waterfall)：展示期初到期末收入变动及贡献账户列表的桥接图。
- [用量预测](/arc/usage-forecast)：结合实测用量、预测置信区间与可调预算上限的用量预测区块。

## 源码

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/CohortRetention.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Analytics`
