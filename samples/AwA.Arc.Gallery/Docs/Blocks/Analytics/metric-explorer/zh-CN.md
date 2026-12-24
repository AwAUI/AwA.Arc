---
title: "指标探索器"
summary: "由一排可点击 KPI 卡片、指标标签页、7D / 30D / 90D / 1Y 时间窗口预设、LineChart 上期对比开关与点位游标读数栏组成的综合指标分析区块。"
---

<Demo name="Metric explorer" />

## 何时使用

`MetricExplorer` 将 `Sessions`、`Signups`、`Revenue` 与 `p95 Latency` 四项核心产品及性能指标放在同一个共享的交互式 `LineChart` 分析工作区上方。点击任意 KPI 卡片或指标标签页即可切换图表，切换右上角的时间窗口（`7D`、`30D`、`90D`、`1Y`）会同步重算所有卡片汇总与图表横轴，开启 `Compare previous period` 则以 `--arc-series-3` 叠加展示上一周期的对比曲线。

- **产品增长与服务性能联合排查**：在单一时间窗口控制下，同时跟踪流量（`Sessions`）、注册转化（`Signups`）、营收（`Revenue`）与延迟（`p95 Latency`，其中延迟下降自动呈正向绿色）。
- **多周期窗口联动对比**：在 `7D`、`30D`、`90D` 与 `1Y` 之间切换，既能观察短期波动，也能检视年度增长趋势，并与上一等长周期逐点对照。
- **逐点游标精确读数**：拖动图表下方的 `Slider`，或直接在 `LineChart` 上悬停与滑动指针，即可同步读取任意日期、周次或月份的当前值、上期对照值以及变化百分比。

## 何时不用

- **需要搭配套餐、地区或渠道维度拆分明细**：请使用 [KPI 下钻](/arc/kpi-drilldown)。
- **需要按新增、扩展与流失三层堆叠分析月度经常性收入**：请使用 [收入探索器](/arc/revenue-explorer)。
- **需要同屏展示多张独立图表而非单图聚焦切换**：请使用 [指标仪表盘](/arc/metrics-dashboard)。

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

<MetricExplorer Title="业务增长与服务延迟探索器"
                Subtitle="点击顶部指标卡片或切换时间范围窗口，与上一周期逐点对比。"
                Class="w-full" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var explorer = new MetricExplorer
{
    Title = "业务增长与服务延迟探索器",
    Subtitle = "点击顶部指标卡片或切换时间范围窗口，与上一周期逐点对比。",
    Class = "w-full",
};
```

## 结构与状态

### 范围预设、KPI 卡片栏与图表面板

1. **页眉栏**：显示 `Title`、`Subtitle` 与右上角四档时间窗口 `SegmentedControl`（`7D`、`30D`、`90D`、`1Y`）。切换窗口后，四张卡片的汇总值与同比变化会同步更新，游标索引重置到新窗口末尾。
2. **可选 KPI 卡片栏**：四张原生 `<button type="button">` KPI 卡片（`Sessions`、`Signups`、`Revenue`、`p95 Latency`）展示各自指标在所选周期内的核心数值及变化率，维护 `aria-pressed` 并将选中卡片高亮为 `border-accent bg-accent-subtle/40`。其中 `p95 Latency` 设置了 `positiveGood = false`，延迟降低会标记为 `--arc-success`。
3. **图表工具栏**：左侧为与卡片双向同步的指标切换 `SegmentedControl`，右侧为 `Compare previous period` 对比开关 `Switch`（默认开启）。
4. **趋势 `LineChart` 与游标栏**：通过 AwA.Arc `LineChart`（`640f × 230f`、`ShowArea = true`、`ShowDots = true`、`ShowLegend = true`）绘制当前系列（`--arc-series-1`）与可选上期对比系列（`--arc-series-3`），并通过 `OnActiveIndexChanged` 将图表上的直接点位交互同步至游标；下方游标栏显示当前点位标签 `Badge`、实测值、上期值（`prior {val} ({diff})`）以及可拖动 `Slider`。

### 组合与通用属性

`MetricExplorer` 支持标准 AwA.Arc 组合属性：`Class` 会将 Tailwind/Arc 工具类合并至外层容器，`Rest` 通过 `[CaptureUnmatchedAttributes]` 将未匹配属性透传至根元素。

### 设计令牌

本区块及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-danger`、`--arc-focus-ring`、`--arc-foreground`、`--arc-series-1`、`--arc-series-3`、`--arc-success`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-text-muted`、`--arc-text-secondary`

## 动效

- KPI 卡片边框与底色在悬停和切换选中时平滑过渡；`LineChart` 在切换指标与时间范围时流畅重绘折线与面积阴影。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用过渡与图表更新动画；**Reduced** 收敛为简短透明度淡入淡出，禁用空间位移；**Off** 立即完成更新。

## 无障碍与键盘

- 四张 KPI 卡片均渲染为原生 `<button type="button">` 按钮，带有 `aria-pressed="true" | "false"` 与 `focus-visible:ring-2 focus-visible:ring-focus-ring` 焦点环；页眉范围预设与工具栏指标切换两个 `SegmentedControl` 均支持方向键选择，`Compare previous period` 开关支持 `Space` 或 `Enter` 切换。
- 游标 `Slider`（`Min = 0`、`Max = maxIdx`、`Step = 1`）支持键盘方向键逐点检视当前周期内的每一个数据点。
- 内置礼貌实时播报区域 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在切换时间范围窗口或聚焦不同指标时向屏幕阅读器播报变更通知。

## API 参考

`MetricExplorer` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Metric explorer"` | 页眉栏显示的主标题。 |
| `Subtitle` | `string` | `"Switch metrics, move the range window, and compare against the preceding period."` | 显示在主标题下方的辅助说明文本。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 相关组件

- [KPI 下钻](/arc/kpi-drilldown)：可展开趋势图与维度占比明细的核心 KPI 卡片组。
- [收入探索器](/arc/revenue-explorer)：将月度经常性收入按新增、扩展与流失三层堆叠呈现的分析区块。
- [指标仪表盘](/arc/metrics-dashboard)：面向全局总览的多面板业务指标仪表盘。
- [队列留存](/arc/cohort-retention)：带分段筛选与热力/曲线双视图切换的留存分析区块。

## 源码

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/MetricExplorer.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Analytics`
