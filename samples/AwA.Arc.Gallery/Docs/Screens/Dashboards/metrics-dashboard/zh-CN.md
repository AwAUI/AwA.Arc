---
title: "指标分析仪表盘"
summary: "单屏站点分析工作台：提供日期范围切换、带计数动画的五大核心指标标签页、支持叠加上一周期虚线与拖拽框选缩放的样条面积图，以及多维度排名卡片与下钻明细抽屉。"
---

<Demo name="Metrics dashboard" />

## 何时使用

`MetricsDashboard` 是面向 Halden 多站点分析（`halden.io`、`docs.halden.io`、`status.halden.io`）的整页 Web 指标仪表盘。它将持久化侧边栏（主导航、自定义已保存视图与 30 柱实时 `Online now` 脉冲卡）与一块 60fps `DrawingSurface` 画布结合，用于呈现五个可切换 KPI 指标、单调三次样条面积图（支持上一周期虚线对比与拖拽刷选放大）、维度排名卡片，以及可排序的下钻表格和右侧详情抽屉。

- **产品与 SaaS 流量分析**：按预设周期（`7d`、`30d`、`90d`、`mtd`、`lastMonth`）或画布拖选区间监控访客数、浏览量、注册量、跳出率与访问时长。
- **多维度筛选与视图保存**：自由叠加 `page`、`source`、`campaign`、`country`、`device`、`browser`、`os` 筛选标签，将常用组合保存至侧边栏视图，并一键导出当前表格为 CSV。
- **零刷新下钻排查**：点击任意维度排名行或转化目标即可打开右侧详情抽屉，查看转化、跳出与时长详情并直接应用或移除过滤条件，全程保持根组件 `BuildCount` 为 1。

## 何时不用

- **金融 K 线行情与买卖下单**：开高低收蜡烛图与限价委托请改用 [Market terminal](/arc/market-terminal)。
- **同图并排对比多条业务曲线**：本图表每次展示一个主指标及其上一周期对比；多系列同图请使用 [Line chart](/arc/line-chart) 或 [Small multiples](/arc/small-multiples)。
- **只需单个指标钻取卡片**：可使用更轻量的 [KPI drilldown](/arc/kpi-drilldown) 或 [Metric explorer](/arc/metric-explorer)。

## 用法

安装 `AwAUI.Arc.Blocks.Screens`，并在应用启动时注册 Arc 主题令牌与 Workspace 屏幕控件样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensWorkspaceControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<MetricsDashboard Title="Halden Analytics"
                  DefaultSite="web"
                  DefaultRange="30d"
                  DefaultMetric="visitors" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var dashboard = new MetricsDashboard
{
    Title = "Product Analytics",
    DefaultSite = "docs",
    DefaultRange = "90d",
    DefaultMetric = "pageviews",
    OnReady = db =>
    {
        db.SetCompare(true);
        db.ToggleFilter("country", "DE");
    },
};
```

### 结构与状态

1. **工作区侧边栏**：支持切换站点（`halden.io`、`docs.halden.io`、`status.halden.io`），在 `Overview`、`Pages`、`Sources`、`Locations`、`Devices` 与 `Goals` 间导航，管理和新建已保存视图（`Launch week`、`Pricing page`、`Organic search`、`DACH visitors`），并实时展示 30 柱 `Online now` 在线人数脉冲。
2. **顶部筛选与导出栏**：提供日期范围下拉菜单、自定义缩放状态与 `Reset zoom` 复位按钮、可搜索的 `+ Filter` 维度弹层、活动筛选胶囊以及 CSV 导出（`LastExportedCsv`）。
3. **指标与图表 `DrawingSurface`**：渲染顶部 5 大 KPI 标签卡（`Visitors`、`Page views`、`Signups`、`Bounce rate`、`Visit duration`）、单调三次样条面积图与上一周期虚线对比（`ComparePrevious`）、悬停十字准线与提示卡、拖拽框选缩放，以及分栏排名卡片和可排序表格。
4. **右侧详情抽屉**：选中任意行或目标后滑出，显示完整指标表现并提供一键添加/移除对应过滤器的快捷操作。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 切换日期范围、筛选条件或指标时，5 个 KPI 数值（`_kpiCur`）、64 点样条曲线（`_curGridVal` / `_prevGridVal`）、上一周期透明度（`_compareAlpha`）及排名占比条（`_barSprings`）以 60fps 弹簧同步插值，收敛后自动停止帧循环。
- 遵循 `ArcThemeManager.MotionLevel`（或组件 `MotionLevel`）：**Full** 播放数字计数与曲线变形动画，**Reduced** 取消变形弹簧直接跳转目标值，**Off** 立即应用所有更改。

## 无障碍与键盘

- **实时播报与语义**：切换站点、页面、时间范围、筛选条件及导出 CSV 均会向 `role="status"`、`aria-live="polite"` 实时区域播报；当前激活导航标签具备 `aria-current`。
- **非纯色涨跌提示**：所有变化量均带正负号与方向箭头，其中 `Bounce rate` 标记 `LowerIsBetter = true`，数值下降即表示正向改善。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | 按天前后移动图表数据点检视游标；按住 `Shift` 时扩展画布缩放框选范围。 |
| `Home` / `End` | 跳至当前范围的第一天或最后一天；配合 `Shift` 可拉选区间。 |
| `Enter` | 当框选跨度不少于 2 天时，确认缩放到所选日期范围。 |
| `Escape` | 清除当前的框选范围与游标悬停，或关闭右侧详情抽屉。 |

## API 参考

`MetricsDashboard` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Metrics dashboard"` | 主标题及工作区根标签。 |
| `DefaultSite` | `string` | `"web"` | 初始挂载选中的站点 ID（`"web"`、`"docs"` 或 `"status"`）。 |
| `DefaultRange` | `string` | `"30d"` | 初始时间范围预设（`"7d"`、`"30d"`、`"90d"`、`"mtd"` 或 `"lastMonth"`）。 |
| `DefaultMetric` | `string` | `"visitors"` | 初始绘制在图表上的指标键（`"visitors"`、`"pageviews"`、`"signups"`、`"bounce"` 或 `"duration"`）。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的局部动效强度覆盖。 |
| `OnReady` | `Action<MetricsDashboard>?` | `null` | 组件挂载完成后触发一次，用于编程控制或测试检查。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配特性集合。 |
| `ActiveMetricKey` | `string` | `not extracted` | 只读当前展示在样条图上的指标键。 |
| `ActiveNavId` | `string` | `not extracted` | 只读当前激活的侧边栏导航项或已保存视图 ID。 |
| `ActivePage` | `string` | `not extracted` | 只读解析后的页面标识（`"overview"`、`"pages"`、`"sources"`、`"locations"`、`"devices"` 或 `"goals"`）。 |
| `ActiveRange` | `string` | `not extracted` | 只读当前范围键，缩放或自定义视图时为 `"custom"`。 |
| `ActiveSiteId` | `string` | `not extracted` | 只读当前激活的站点 ID。 |
| `ComparePrevious` | `bool` | `not extracted` | 只读标志，指示是否开启上一周期虚线叠加对比。 |
| `CurrentSpan` | `MetricsDateSpan` | `not extracted` | 只读当前展示的包含端点日索引区间。 |
| `ExcludeInternalTraffic` | `bool` | `not extracted` | 只读标志，指示是否过滤内部团队流量。 |
| `Filters` | `IReadOnlyList<MetricsFilter>` | `not extracted` | 只读当前生效的维度筛选列表。 |
| `HoveredPointIndex` | `int?` | `not extracted` | 只读图表上当前检视的数据点索引，未检视时为 `null`。 |
| `IsZoomed` | `bool` | `not extracted` | 只读标志，指示当前是否处于画布框选放大状态。 |
| `LastExportedCsv` | `string` | `not extracted` | 只读最近一次导出操作生成的 CSV 字符串。 |
| `PreviousSpan` | `MetricsDateSpan` | `not extracted` | 只读用于同比的上一周期日索引区间。 |
| `SavedViews` | `IReadOnlyList<MetricsSavedView>` | `not extracted` | 只读侧边栏已保存视图预设列表。 |
| `SelectedDetail` | `MetricsDetailSelection?` | `not extracted` | 只读详情抽屉中当前选中的行或目标，未打开时为 `null`。 |
| `SeriesPointCount` | `int` | `not extracted` | 只读当前序列包含的天数点位数量。 |
| `TableSearch` | `string` | `not extracted` | 只读用于筛选下钻表格行的搜索文本。 |
| `TableSortAscending` | `bool` | `not extracted` | 只读下钻表格当前的升/降序方向标志。 |
| `TableSortKey` | `string` | `not extracted` | 只读当前用于排序下钻表格的列键。 |
| `WeeklyEmailReport` | `bool` | `not extracted` | 只读标志，指示是否开启每周邮件摘要。 |

## 配套类型

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理效果与平滑过渡动画。 |
| `Reduced` | `1` | 减弱动效：仅保留快速淡入淡出，取消缩放与拉伸弹簧。 |
| `Off` | `2` | 关闭所有动效，状态变更立即生效。 |

### `MetricsDateSpan`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Start` | `int` | `—` | 200 天数据集内的起始日索引（`0..199`，含端点）。 |
| `End` | `int` | `—` | 200 天数据集内的结束日索引（`0..199`，含端点）。 |

### `MetricsDetailSelection`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Kind` | `string` | `—` | 选中类型（`"row"` 或 `"goal"`）。 |
| `Dim` | `string?` | `null` | 当 `Kind` 为 `"row"` 时的维度键（如 `"page"` 或 `"source"`）。 |
| `Id` | `string` | `—` | 选中条目或转化目标的 ID。 |

### `MetricsFilter`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Dim` | `string` | `—` | 可筛选维度键（`"page"`、`"source"`、`"campaign"`、`"country"`、`"device"`、`"browser"` 或 `"os"`）。 |
| `Id` | `string` | `—` | 该维度下目录项的唯一 ID。 |

### `MetricsSavedView`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 已保存视图预设的稳定唯一 ID。 |
| `Label` | `string` | `—` | 显示在侧边栏已保存视图列表中的名称。 |
| `Site` | `string` | `—` | 激活该预设时切换到的站点 ID。 |
| `Range` | `string` | `—` | 目标时间范围预设键或 `"custom"`。 |
| `Custom` | `MetricsDateSpan?` | `null` | 当 `Range` 为 `"custom"` 时使用的自定义日期区间。 |
| `Filters` | `IReadOnlyList<MetricsFilter>` | `—` | 激活该预设时自动应用的维度筛选列表。 |

## 相关组件

- [Market terminal](/arc/market-terminal)：带实时自选列表与市价/限价下单票的 K 线交易终端。
- [KPI drilldown](/arc/kpi-drilldown)：聚焦单一指标与分类钻取的分析卡片。
- [Metric explorer](/arc/metric-explorer)：支持交互式条件过滤的指标探索区块。
- [Small multiples](/arc/small-multiples)：用于并排对比多个时间序列的小图矩阵。

## 源码

- `src/AwA.Arc.Blocks.Screens.Workspace/Screens/Dashboards/MetricsDashboard.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Screens`
