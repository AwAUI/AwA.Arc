---
title: "运行状态监控"
summary: "多服务可用性与 SLA 状态页区块：基于高性能保留画布绘制 90 天每日状态条（支持悬停高亮与点击定位日期），展示选中服务的 p50/p95 响应延迟 LineChart 与 SLA 目标线，并配有支持按周翻页的事故时间线。"
---

<Demo name="Uptime status" />

## 何时使用

`UptimeStatus` 将全局服务健康徽章、90 天每日可用率状态条、响应延迟分位数图表与事故历史时间线整合在同一区块中。点击任意服务卡片或状态条中的任意一天，即可同步选中该服务与日期，在下方对比查看该服务的 `p50` / `p95` 延迟曲线与 `TargetSlaMs` 阈值，并结合按周翻页的 `Timeline` 回溯历史故障。

- **面向客户或内部的系统状态页**：页眉状态徽章根据 `Services` 中每个服务最近一天的状态自动汇总显示 `All systems operational` 或 `Degraded performance`。
- **90 天每日可用率巡检**：每项服务的 90 根日状态柱全部绘制在单一保留画布 `DrawingSurface`（`560f × 32f`）上，避免创建数百个 DOM 按钮，保障悬停与滚动流畅度。
- **延迟 SLA 与事故关联排查**：在 `Core GraphQL & REST API`、`Telemetry Ingest Pipeline` 与 `SSO & Identity Gateway` 之间切换，对照 `p95 (ms)`、`p50 (ms)` 与 `SLA Target`，并在 `This week`、`Last week`、`2 weeks ago` 间翻阅事故时间线。

## 何时不用

- **需要毫秒/秒级高频滚动的实时监控流**：请使用 [实时流图表](/arc/realtime-stream)。
- **需要密集对比数十个微服务的每日基线偏离幅度**：请使用 [地平线图](/arc/horizon-chart)。
- **管理发布前检查清单与上线就绪门禁**：请使用 [发布就绪度](/arc/release-readiness)。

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

<UptimeStatus Title="生产环境 API 与边缘节点状态"
              Subtitle="展示 90 天每日可用性状态条、响应延迟分位数与按周翻页的事故记录。"
              Services="@_services" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var status = new UptimeStatus
{
    Title = "生产环境 API 与边缘节点状态",
    Subtitle = "展示 90 天每日可用性状态条、响应延迟分位数与按周翻页的事故记录。",
    Services =
    [
        new UptimeServiceModel(
            Id: "edge",
            Name: "Edge Routing API",
            Region: "Global Anycast",
            UptimePct: 99.97,
            TargetSlaMs: 140,
            DayStatus90: new int[90],
            P50LatencyMs: [32, 30, 31, 34, 38, 41, 44, 42, 39, 36, 34, 33],
            P95LatencyMs: [78, 74, 76, 84, 96, 108, 114, 105, 94, 88, 82, 79]),
    ],
};
```

## 结构与状态

### 服务状态条、延迟图表与事故时间线

1. **页眉栏**：显示 `Title`、`Subtitle` 以及右侧实时全局健康 `Badge`（所有服务最新一天状态码均为 `0` 时显示绿色 `All systems operational`，否则显示警告色 `Degraded performance`）。
2. **90 天服务卡片列表**：每条 `UptimeServiceModel` 包含可点击的服务标题按钮（状态点、`Name`、`Region` 及 `{UptimePct:0.00}% uptime`）、保留画布 `DrawingSurface` 状态条（`560f × 32f`、`data-slot="arc-uptime-strip"`、`aria-label="{Name} 90-day uptime history"`），以及显示 `"90 days ago"`、当前选中日状态（`"Selected: {89 - day}d ago · {StatusLabel}"`）与 `"Today"` 的页脚栏。
   - 状态码对应颜色：`0` = 正常运行（`--arc-success`）、`1` = 部分降级（`--arc-warning`）、`2` = 严重中断（`--arc-danger`）。
   - 指针滑过状态条时仅调用对应画布的 `InvalidatePaint()` 局部重绘悬停高亮，不触发整树重建；点击任意柱条即可选中对应服务与具体日期（`0–89`）。
3. **底部双栏分析区（`2xl:grid-cols-[minmax(0,1.35fr)_minmax(0,1fr)]`）**：
   - **响应延迟面板**：展示平均 `p50`、平均 `p95`、`SLA target < {TargetSlaMs} ms` 摘要与区域徽章，并使用 AwA.Arc `LineChart`（`480f × 200f`）绘制 `00:00`–`22:00` 共 12 个时段的延迟曲线。
   - **事故时间线面板**：内嵌 AwA.Arc `Timeline` 组件，配合 `←` / `→` 胶囊按钮在 `This week`、`Last week` 与 `2 weeks ago` 间翻页查看事故明细。

### 空数据集兜底

当 `Services` 为空集合时，`UptimeStatus` 仅安全渲染页眉栏与 `BlockParts.Shell` 容器，不会产生异常。

### 组合与通用属性

`UptimeStatus` 支持标准 AwA.Arc 组合属性：`Class` 会将 Tailwind/Arc 工具类合并至外层容器，`Rest` 通过 `[CaptureUnmatchedAttributes]` 将未匹配属性透传至根元素。

### 设计令牌

本区块及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-subtle`、`--arc-danger`、`--arc-focus-ring`、`--arc-foreground`、`--arc-series-1`、`--arc-success`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-text-muted`、`--arc-text-secondary`、`--arc-warning`

## 动效

- 服务卡片采用 `.arc-analytics-surface` 过渡类，而 90 天状态条上的悬停高亮直接在 `DrawingSurface` 中通过 `InvalidatePaint()` 局部重绘，确保列表在高频滚动时保持流畅帧率。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用卡片与 `Timeline` 过渡；**Reduced** 收敛为 `120ms` 淡入淡出；**Off** 立即完成状态切换。

## 无障碍与键盘

- 每条 90 天 `DrawingSurface` 状态条均设置 `aria-label="{Name} 90-day uptime history"` 与 `data-slot="arc-uptime-strip"`。
- 每张服务卡片顶部均配有可键盘聚焦的服务切换按钮，事故时间线标题栏提供可聚焦的 `←` / `→` 按周翻页按钮。
- 状态徽章、选中日期提示（`Operational (100%)`、`Partial degradation`、`Major outage`）与 `Timeline` 条目均通过清晰文本描述状态，不单独依靠色彩区分。
- 内置礼貌实时播报区域 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在切换服务或点击某一天状态条时播报服务名、天数偏移与状态文本。

## API 参考

`UptimeStatus` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"System uptime & SLA status"` | 页眉栏显示的主标题。 |
| `Subtitle` | `string` | `"90-day daily availability across core services, response latency percentiles, and incident history."` | 显示在主标题下方的辅助说明文本。 |
| `Services` | `IReadOnlyList<UptimeServiceModel>` | `3 items` | 渲染为 90 天可用性状态条与延迟分位数图表的服务模型列表。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `UptimeServiceModel` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 唯一标识，用于追踪当前选中的服务卡片。 |
| `Name` | `string` | `—` | 服务显示名称，同时呈现在卡片头部与延迟面板标题中。 |
| `Region` | `string` | `—` | 部署区域或集群标签（如 `"Global Edge"` 或 `"Multi-region"`）。 |
| `UptimePct` | `double` | `—` | 90 天可用率百分比，格式化保留两位小数（如 `99.98`）。 |
| `TargetSlaMs` | `double` | `—` | 目标 p95 延迟 SLA 上限（单位：毫秒），在延迟图中绘为参考线。 |
| `DayStatus90` | `IReadOnlyList<int>` | `—` | 90 天每日状态码列表（`0` = 正常、`1` = 部分降级、`2` = 严重中断）。 |
| `P50LatencyMs` | `IReadOnlyList<double>` | `—` | 对应 12 个图表面板时段的 `p50` 中位数延迟采样（毫秒）。 |
| `P95LatencyMs` | `IReadOnlyList<double>` | `—` | 对应 12 个图表面板时段的 `p95` 分位数延迟采样（毫秒）。 |

## 相关组件

- [时间线](/arc/timeline)：驱动周度事故历史面板的垂直事件流基础组件。
- [地平线图](/arc/horizon-chart)：带同步十字准线的多服务日度偏离堆叠色带图。
- [实时流图表](/arc/realtime-stream)：适合毫秒/秒级延迟与队列深度监控的流式图表。
- [指标探索器](/arc/metric-explorer)：支持时间窗口预设与上期对比的 KPI 卡片分析面板。

## 源码

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/UptimeStatus.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Analytics`
