---
title: "地平线图"
summary: "将多条服务按基线偏差绘制并折叠为紧凑的 36px 堆叠色带行：支持 1–4 级折带切换，按峰值、最新值或名称排序，并通过一条同步十字准线跨所有行读取同一天的偏离读数。"
---

<Demo name="Horizon chart" />

## 何时使用

`HorizonChart` 将多组高密度日度偏差序列压缩进高度仅 `36px` 的折叠色带行中，让团队在同一屏幕上同时扫描多个服务在数十天内的波动情况。高于基线的正向偏离自底向上以 `--arc-series-1` 叠加，低于基线的负向偏离自顶向下以 `--arc-danger` 叠加，底部的同步十字准线可一次读出所有服务在选定日期的精确带符号读数。

- **多服务集群异常排查**：同屏对比 `Checkout API`、`Auth Edge`、`Search Index`、`Webhook Queue`、`Billing Worker` 与 `Realtime Sync` 的基线偏离，通过色带深浅快速定位异常服务与发生日期。
- **通过折带数调节视觉分辨力**：在 `1` 至 `4` 档折带间切换——折带层数越多，微小波动越容易通过叠加后的深色层凸显出来，同时行高始终保持紧凑。
- **关联跨服务共同事件**：拖动底部日期 `Slider` 或点击 `←` / `→` 按钮，让垂直十字准线在所有已排序行上同步移动，对比同一天各服务的偏差徽章。

## 何时不用

- **仅展示两三条需要精确纵轴刻度的曲线**：请使用 [折线图](/arc/line-chart) 或 [刷选图表](/arc/brush-chart)。
- **需要高频实时流式刷新的监控缓冲**：请使用 [实时流图表](/arc/realtime-stream)。
- **需要 90 天可用率条、p50/p95 延迟曲线与事故时间线**：请使用 [运行状态监控](/arc/uptime-status)。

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

<HorizonChart Title="核心服务基线偏离度"
              Subtitle="展示各服务每日相对 30 天滚动基线的百分比偏离，支持 1–4 档色带折叠。"
              Series="@_serviceSeries" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var horizon = new HorizonChart
{
    Title = "核心服务基线偏离度",
    Subtitle = "展示各服务每日相对 30 天滚动基线的百分比偏离，支持 1–4 档色带折叠。",
    Series =
    [
        new HorizonSeries("Checkout API", "%", [-4, -2, 3, 8, 12, 19, 24, 15, 7, 2]),
        new HorizonSeries("Auth Edge", "%", [2, 5, 4, 1, -3, -8, -14, -19, -12, -5]),
    ],
};
```

## 结构与状态

### 色带折叠、排序与同步十字线

1. **页眉控制栏**：提供两组 `SegmentedControl`——折带档位开关（`1 band`、`2 bands`、`3 bands`、`4 bands`，默认 `3`）与排序方式开关（`Peak`、`Latest`、`Name`，默认 `Peak`）。
2. **地平线行结构**：每行采用响应式三列网格（`grid-cols-1 md:grid-cols-[150px_1fr_92px]`）：
   - **服务信息列**：展示服务名称 `Name` 以及该序列的最大绝对偏离 `Peak ±{peakVal}{Unit}`。
   - **折叠绘图区（`DrawingSurface`）**（`420f × 36f`，`style="width: 100%; height: 36px;"`）：基于全序列最大绝对值计算每档跨度 `bandSize = maxAbs / bands`，分别从底边向上绘制正向折叠层（`--arc-series-1`）和从顶边向下绘制负向折叠层（`--arc-danger`），透明度逐层递增（`0.22f + 0.22f * b`），并叠加当日垂直十字准线（`--arc-foreground`，`1.5f`）。
   - **当日读数徽章**：展示 `_dayIndex` 对应日期的带符号偏离值；正值使用 `Secondary`，低于 `-10` 使用 `Danger`，其余使用 `Default`。
3. **底部日期滑块栏**：显示 `"Day {dayIdx + 1} of {dayCount}"`、连续 `Slider` 以及 `←` / `→` 步进按钮。

### 组合与通用属性

`HorizonChart` 支持标准 AwA.Arc 组合属性：`Class` 会将 Tailwind/Arc 工具类合并至外层容器，`Rest` 通过 `[CaptureUnmatchedAttributes]` 将未匹配属性透传至根元素。

### 设计令牌

本区块及其样式表引用以下设计令牌：

`--arc-border`、`--arc-border-subtle`、`--arc-danger`、`--arc-focus-ring`、`--arc-foreground`、`--arc-series-1`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-text-muted`、`--arc-text-secondary`

## 动效

- 切换折带数、重新排序、更新序列或拖动日期十字线时，每条带 `Key` 的 `DrawingSurface` 通过 `PaintVersion = HashCode.Combine(s.Name, sortBy, dayIdx, bands, s.Deviations.Count)` 即时重绘，步进胶囊按钮应用 `.arc-block-pill` 过渡。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用控件交互过渡；**Reduced** 收敛为 `120ms` 淡入淡出；**Off** 立即完成更新。

## 无障碍与键盘

- 页眉折带档位与排序方式两个 `SegmentedControl` 均支持方向键快捷切换。
- 底部滑块栏提供可键盘聚焦的 `Slider`（`Min = 0`、`Max = dayCount - 1`、`Step = 1`）与 `←` / `→` 步进按钮，无需指针悬停即可逐天检视全表。
- 每一行都在右侧 `Badge` 中以带正负号的文字数值（如 `+18%`、`-14%`）和峰值副标题明确表达偏差方向，不依赖色带颜色单独区分正负。
- 内置礼貌实时播报区域 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在变更折带数或排序方式时向屏幕阅读器播报当前状态。

## API 参考

`HorizonChart` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Horizon telemetry bands"` | 页眉栏显示的主标题。 |
| `Subtitle` | `string` | `"Daily deviation from baseline across services folded into compact stacked bands."` | 显示在主标题下方的辅助说明文本。 |
| `Series` | `IReadOnlyList<HorizonSeries>` | `6 items` | 渲染为折叠地平线色带的服务偏差序列集合。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `HorizonSeries` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 显示在行左侧的服务或序列名称。 |
| `Unit` | `string` | `—` | 附加在峰值及当日徽章读数后的单位后缀（如 `"%"` 或 `" ms"`）。 |
| `Deviations` | `IReadOnlyList<double>` | `—` | 相对基线的带符号每日偏离值序列；正值向上折叠，负值向下折叠。 |

## 相关组件

- [指标探索器](/arc/metric-explorer)：支持时间窗口切换与上期对比的 KPI 卡片分析视图。
- [收入探索器](/arc/revenue-explorer)：带时间范围预设与十字准线读数的月度经常性收入堆叠图。
- [运行状态监控](/arc/uptime-status)：展示 90 天每日可用率条、p50/p95 延迟曲线与事故时间线的监控区块。
- [队列留存](/arc/cohort-retention)：跨月份对比各批次留存率的高密度矩阵与曲线分析区块。

## 源码

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/HorizonChart.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Analytics`
