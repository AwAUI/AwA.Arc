---
title: "账户健康度"
summary: "单张卡片呈现单个客户账户的健康全景：带健康等级与 12 周走势迷你图的径向仪表盘、续约倒计时、未关闭工单、按指标统计的使用量、风险标记，以及可勾选并实时预测分值回升的挽留建议行动。"
---

<Demo name="Account health" />

## 何时使用

`AccountHealth` 将客户续约或升级处理前所需的核心上下文整合在同一张结构化卡片中。顶部摘要区将径向 `Gauge` 仪表盘、12 周 `Sparkline` 走势图与三张运营磁贴（续约倒计时、未关闭工单与挽留计划进度）组合在一起；下方则依次列出各项资源用量进度条、按严重度着色的风险标记，以及可交互勾选并动态预测可挽回分值的推荐行动清单。

- **续约前复盘**：在与客户沟通前，集中核查近 12 周健康度变化、距离续约的剩余天数、P1 紧急工单以及高风险信号。
- **每周客户成功例会**：为所有企业客户账户提供一致的审视面板，统一展示席位或调用配额利用率、30 天环比变化与风险等级。
- **挽留方案推演**：勾选或取消推荐挽留行动，直观评估每项动作预计带来的健康分回升幅度，观察账户能否从 `At risk` 或 `Watch` 恢复至 `Healthy`。
- **高管升级汇报**：将 ARR 规模、套餐层级、关键人变动风险与带负责人和耗时预估的具体跟进动作一并呈现。

## 何时不用

- **同屏横向对比或排序大量客户账户**：请先使用 [数据表格](/arc/table) 或 [DataGrid](/arc/data-grid) 浏览全部客户列表，再点击进入单个账户的 `AccountHealth` 卡片。
- **查看产品全局 KPI 与多指标时间趋势**：请使用 [指标探索器](/arc/metric-explorer) 或 [指标仪表盘](/arc/metrics-dashboard) 跟踪整体业务指标，而非单一客户健康度。
- **分析多阶段收入拆解或队列留存表现**：请使用 [MRR 瀑布图](/arc/mrr-waterfall) 或 [队列留存](/arc/cohort-retention)。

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

<AccountHealth AccountName="Copperleaf Hotels"
               Tier="Scale · Annual"
               Arr="96000"
               BaseScore="68"
               RenewalDate="Dec 14, 2026"
               DaysToRenewal="54"
               OpenTickets="2"
               UrgentTickets="0"
               WeeklyScores="@_scores"
               UsageMetrics="@_usage"
               Risks="@_risks"
               Actions="@_actions" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var card = new AccountHealth
{
    AccountName = "Copperleaf Hotels",
    Tier = "Scale · Annual",
    Arr = 96_000,
    BaseScore = 68,
    RenewalDate = "Dec 14, 2026",
    DaysToRenewal = 54,
    OpenTickets = 2,
    UrgentTickets = 0,
    WeeklyScores = [78, 76, 75, 73, 72, 70, 69, 68, 68, 67, 68, 68],
    UsageMetrics =
    [
        new AccountUsageMetric("Active Seats", 88, 100, "seats", 6.2),
        new AccountUsageMetric("API Requests", 4.1, 5.0, "M / mo", -3.4),
    ],
    Risks =
    [
        new AccountRiskFlag("onboarding-stall", "EMEA 上线进度滞后", "6 家区域酒店中仅 2 家完成 SSO 配置。", BlockStatusTone.Warning),
    ],
    Actions =
    [
        new AccountRecommendedAction("sso-session", "开展区域 SSO 联调工作坊", "SE · Maya Patel", 12, "1h"),
    ],
};
```

## 结构与状态

### 健康分等级、仪表盘与回升预测

`AccountHealth` 会将 `BaseScore` 限制在 `0–100` 区间内，累加所有已勾选 `Actions` 的 `ProjectedLift`，并将计算得到的 `projectedScore` 同样钳制在 `0–100`。径向 `Gauge`（`Size = 148f`、`StrokeWidth = 12f`）与顶部健康等级 `Badge` 会即时联动更新：

| 预测分值 | 等级标签 | 状态色调 | 仪表盘与徽章配色 |
| --- | --- | --- | --- |
| `80 – 100` | `Healthy` | `BlockStatusTone.Success` | `--arc-success` |
| `60 – 79` | `Watch` | `BlockStatusTone.Warning` | `--arc-warning` |
| `0 – 59` | `At risk` | `BlockStatusTone.Danger` | `--arc-danger` |

未勾选任何挽留行动时，分值旁的走势读数显示 `WeeklyScores` 的 12 周净变化（`trend[^1] - trend[0]`）；一旦选中一项或多项行动，读数会切换为相对于 `BaseScore` 的预估提升（`from {BaseScore} (+{ProjectedLift} pts)`），并同步更新 `Recovery plan` 磁贴。

### 用量进度条与风险列表

- **用量指标（Usage by metric）**：每条 `AccountUsageMetric` 按 `Used / Limit` 计算占比（钳制在 `0–1`），利用率达到或超过 `85%` 时进度条显示警告色（`bg-warning`），30 天变化率 `DeltaPercent < -5` 时显示危险色（`bg-danger`），其余情况使用强调色（`bg-accent`）。
- **风险标记（Active risk flags）**：每条 `AccountRiskFlag` 根据 `Severity`（`BlockStatusTone`）渲染对应语义圆点、标题与详细说明，并在分组标题旁展示总风险计数徽章。
- **推荐挽留行动（Recommended recovery actions）**：每条 `AccountRecommendedAction` 渲染为可切换卡片按钮，显示负责人、预计耗时及 `+{ProjectedLift} pts` 预测加分徽章，右上角提供 `Select all` / `Clear plan` 一键切换按钮。

### 组合与通用属性

`AccountHealth` 支持标准 AwA.Arc 组合属性：`Class` 会将 Tailwind/Arc 工具类合并至外层卡片容器，`Rest` 通过 `[CaptureUnmatchedAttributes]` 将未匹配属性透传至根元素。

### 设计令牌

本区块及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-danger`、`--arc-focus-ring`、`--arc-foreground`、`--arc-success`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-text-muted`、`--arc-text-secondary`、`--arc-warning`

## 动效

- 行动卡片交互采用 `.arc-analytics-surface` 过渡类，在勾选或悬停时平滑过渡边框、背景与微交互位移。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放表面过渡与 `Gauge` / `Sparkline` 数值变化；**Reduced** 收敛为 `120ms` 透明度淡入淡出并禁用空间位移；**Off** 立即切换结果。

## 无障碍与键盘

- 每张推荐挽留行动卡片均渲染为原生 `<button type="button">`，带有实时更新的 `aria-pressed` 状态与清晰键盘焦点环（`focus-visible:ring-2 focus-visible:ring-focus-ring`）。
- 内置礼貌实时播报区域 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在勾选/取消单个行动或点击 `Select all` / `Clear plan` 时向屏幕阅读器播报当前操作与预计加分。
- 健康等级、紧急工单与续约紧迫度均同时通过文字标签（`Healthy`、`Watch`、`At risk`、`{N} P1 urgent`、`{N}d left`）与语义颜色表达，不依赖单一色彩区分。

## API 参考

`AccountHealth` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AccountName` | `string` | `"Northwind Logistics"` | 页眉显示的客户账户名称。 |
| `Tier` | `string` | `"Enterprise · Annual"` | 显示在账户名下方的套餐层级与付费周期副标题。 |
| `Arr` | `double` | `184000` | 年度经常性收入，格式化显示在页眉轮廓徽章中。 |
| `BaseScore` | `int` | `64` | 叠加挽留行动预测加分前的基准健康分（`0–100`）。 |
| `RenewalDate` | `string` | `"Nov 18, 2026"` | 续约日期文本，展示在 Renewal KPI 磁贴下方。 |
| `DaysToRenewal` | `int` | `42` | 距离续约的剩余天数；大于 `60` 天呈正向色，小于 `30` 天呈负向警告色。 |
| `OpenTickets` | `int` | `4` | 当前未关闭工单总数。 |
| `UrgentTickets` | `int` | `1` | 其中 P1 紧急工单数量，为 `0` 时显示无紧急问题。 |
| `WeeklyScores` | `IReadOnlyList<double>` | `12 items` | 12 周健康分历史序列，用于绘制 `Sparkline` 与计算 12 周分值差。 |
| `UsageMetrics` | `IReadOnlyList<AccountUsageMetric>` | `4 items` | 各项资源配额用量记录列表，用于绘制用量进度条与 30 天变化率。 |
| `Risks` | `IReadOnlyList<AccountRiskFlag>` | `3 items` | 当前活跃的客户风险信号列表。 |
| `Actions` | `IReadOnlyList<AccountRecommendedAction>` | `4 items` | 可勾选的推荐挽留行动列表，每项附带预测加分 `ProjectedLift`。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `AccountRecommendedAction` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 唯一标识，用于追踪挽留行动在选中集合中的状态。 |
| `Title` | `string` | `—` | 显示在行动卡片上的操作标题。 |
| `Owner` | `string` | `—` | 负责人或负责角色说明（如 `"CSM · Hannah Park"`）。 |
| `ProjectedLift` | `int` | `—` | 选中该行动后叠加到 `BaseScore` 上的预计加分值。 |
| `Effort` | `string` | `—` | 预计投入工作量或时间窗口（如 `"1h"` 或 `"Today"`）。 |

### `AccountRiskFlag` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 风险标记的稳定唯一标识。 |
| `Title` | `string` | `—` | 风险标题，紧随状态圆点显示。 |
| `Detail` | `string` | `—` | 风险具体背景与受影响范围的描述文本。 |
| `Severity` | `BlockStatusTone` | `—` | 控制风险指示圆点颜色的语义色调。 |

### `AccountUsageMetric` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 资源指标名称（如 `"Active Seats"`、`"API Requests"`）。 |
| `Used` | `double` | `—` | 当前已使用的数量。 |
| `Limit` | `double` | `—` | 套餐配额上限，用于计算利用率百分比。 |
| `Unit` | `string` | `—` | 显示在用量与配额数值后的单位字符串。 |
| `DeltaPercent` | `double` | `—` | 30 天用量变化百分比；低于 `-5` 时进度条以危险色高亮。 |

### `BlockStatusTone` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Neutral` | `0` | 中性默认状态，使用次级文本与柔和边框令牌。 |
| `Accent` | `1` | 强调提示状态，映射至主强调色令牌。 |
| `Success` | `2` | 健康或正向状态，映射至 `--arc-success`。 |
| `Warning` | `3` | 观察或预警状态，映射至 `--arc-warning`。 |
| `Danger` | `4` | 风险或严重告警状态，映射至 `--arc-danger`。 |

## 相关组件

- [KPI 下钻](/arc/kpi-drilldown)：带迷你趋势线和周期对比的 KPI 卡片，可展开趋势图与维度拆解。
- [指标探索器](/arc/metric-explorer)：可切换指标卡片、时间窗口预设与上一周期对比的指标分析视图。
- [收入探索器](/arc/revenue-explorer)：将月度经常性收入拆分为新增、扩展与流失三层的堆叠分析视图。
- [MRR 瀑布图](/arc/mrr-waterfall)：从期初到期末的经常性收入变动桥接图及背后贡献账户明细。
- [队列留存](/arc/cohort-retention)：带分段筛选、热力三角形与留存曲线视图转换的队列留存分析区块。

## 源码

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/AccountHealth.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Analytics`
