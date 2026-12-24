---
title: "指标卡"
summary: "KPI 指标展示卡片，支持粗体等宽数字、带方向的涨跌趋势胶囊、可选角标图标以及带分割线的底部插槽。"
---

<Demo name="Default" />

## 何时使用

`MetricCard` 是仪表盘与运营概览页的核心 KPI 展示磁贴。它在顶部以柔和标签和可选角标图标点明指标名称，在中部以醒目的 `tabular-nums` 等宽数字搭配彩色涨跌趋势胶囊与对比说明，并支持通过带细分割线的 `Footer` 插槽嵌入 [迷你折线图（Sparkline）](/arc/sparkline)。将三到四张 `MetricCard` 排成响应式网格行，即可让用户在打开复杂图表或表格前快速掌握关键业务状态。

- **SaaS 与营收概览行**：展示 `"$48,210"`、`"1,204"` 或 `"99.98%"` 等核心指标，并通过 `Subtext` 注明统计周期（如 `"vs last month"`、`"Last 30 days"`）。
- **服务健康与延迟监控**：将可用率或 `p95 latency` 读数与 `Delta` 趋势胶囊、`ArcIcons.Activity` / `ArcIcons.Clock` 角标图标组合展示。
- **附带近期趋势走向**：在 `Footer` 中嵌入紧凑的 [Sparkline](/arc/sparkline)，在不占满一整张图表卡片的情况下呈现近期波动形状。
- **用量与账单摘要**：在等宽列中并排呈现本月累计用量、活跃席位或转化率。

## 何时不用

- **更关注完整时间序列形态而非单一最新数值**：请使用 [Sparkline](/arc/sparkline) 或 [折线图（Line chart）](/arc/line-chart) 来呈现坐标轴、多序列对比或精确悬停提示。
- **正文或标题中的独立滚动数字**：请使用 [动态计数器（Animated counter）](/arc/animated-counter)，避免多余的卡片外框。
- **对照固定配额或上限展示进度**：请使用 [用量仪表（Usage meter）](/arc/usage-meter) 直观绘制已用比例。
- **单行横向滚动的实时遥测条**：请使用 [指标行情条（Metric ticker）](/arc/metric-ticker)，适合多指标紧凑排布、点击下钻与定时轮播。
- **包含头部、长文案与底部操作按钮的普通内容卡**：请使用 [卡片（Card）](/arc/card)；需要按多列属性对比大量记录时请使用 [表格（Table）](/arc/table)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件样式：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<div class="grid w-full grid-cols-1 gap-4 md:grid-cols-3">
    <MetricCard Label="Uptime"
                Value="99.98%"
                Delta="+0.02%"
                DeltaPositive="true"
                Subtext="Last 30 days"
                Icon="@ArcIcons.Activity" />
    <MetricCard Label="Orders"
                Value="1,204"
                Delta="+12%"
                DeltaPositive="true"
                Subtext="vs last week"
                Icon="@ArcIcons.DollarSign"
                Footer="@ordersSparkline" />
    <MetricCard Label="p95 latency"
                Value="182 ms"
                Delta="-8%"
                DeltaPositive="false"
                Subtext="vs yesterday"
                Icon="@ArcIcons.Clock" />
</div>

@code {
    Node ordersSparkline => new Sparkline
    {
        Values = [820, 910, 870, 990, 1040, 1010, 1204],
        Width = 180f,
        Height = 30f,
    };
}
```

### C# 组件用法

```csharp
using AwA.Arc;

var ordersCard = new MetricCard
{
    Label = "Orders",
    Value = "1,204",
    Delta = "+12%",
    DeltaPositive = true,
    Subtext = "vs last week",
    Icon = ArcIcons.DollarSign,
    Footer = new Sparkline
    {
        Values = [820, 910, 870, 990, 1040, 1010, 1204],
        Width = 180f,
        Height = 30f,
    },
};
```

### 结构组成

`MetricCard` 渲染一个圆角表面容器（`flex flex-col gap-3 rounded-panel border border-border bg-surface p-5 shadow-resting`），带有 `data-slot="arc-metric-card"`：

1. **顶部行（`Label` 与 `Icon`）**：`Label` 以 `text-sm font-medium text-secondary` 呈现；传入 `Icon` 时，在右上角渲染一个 `size-9`（36 px）的 `bg-surface-muted` 圆角图标徽章。
2. **数值行（`Value` 与 `Delta`）**：`Value` 使用 `text-3xl font-bold leading-none tracking-tight text-foreground tabular-nums`，并与 `Delta` 趋势胶囊（`data-slot="arc-metric-delta"`）按基线对齐。
3. **趋势胶囊（`Delta` 与 `DeltaPositive`）**：胶囊标签（`rounded-pill px-2.5 py-0.5 text-xs font-semibold`），根据 `DeltaPositive` 渲染趋势箭头（`ArcIcons.TrendingUp` 或 `ArcIcons.TrendingDown`）和 `tabular-nums` 变化文本。
4. **对比说明（`Subtext`）**：位于数值行下方的辅助文字（`text-xs leading-relaxed text-muted`）。
5. **底部插槽（`Footer`）**：由浅色顶部边框分隔（`mt-1 border-t border-border-subtle pt-3 text-xs text-secondary`），常用于放置 [Sparkline](/arc/sparkline) 或摘要说明。

### 涨跌语义（`DeltaPositive`）

`DeltaPositive` 独立控制趋势胶囊的语义配色与箭头图标，不强制耦合 `Delta` 文本格式：

| `DeltaPositive` | 胶囊样式 | 趋势图标 | 典型场景 |
| --- | --- | --- | --- |
| `true` | `bg-success-subtle text-success` | `ArcIcons.TrendingUp` | 正向增长（如营收、可用率提升 `+12%`） |
| `false` | `bg-danger-subtle text-danger` | `ArcIcons.TrendingDown` | 下降或负面波动（如 `-8%`） |
| `null` | `bg-surface-muted text-secondary` | 无图标 | 中性信息或持平对比（如 `"0.0%"`、`"Stable"`） |

由于 `Value` 与 `Delta` 均为预格式化字符串，业务层可自由控制货币符号、单位后缀（如 `" ms"`、`"%"`）、小数精度与正负号展示。

### 文案建议

- **Label**：保持简短名词短语（如 `"Uptime"`、`"Orders"`、`"p95 latency"`）；当 `Value` 已自带单位时，不要在 `Label` 中重复书写单位。
- **Subtext**：始终写明统计时间窗口或对比基准（如 `"Last 30 days"`、`"vs last week"`），避免数字脱离上下文产生歧义。
- **行内一致性**：同一行建议放置 3–4 张卡片，并在同类指标之间保持一致的小数位数。

## 设计令牌

`MetricCard` 引用的主要令牌：

`--arc-background`、`--arc-surface`、`--arc-surface-muted`、`--arc-foreground`、`--arc-secondary`、`--arc-muted`、`--arc-border`、`--arc-border-subtle`、`--arc-success`、`--arc-success-subtle`、`--arc-danger`、`--arc-danger-subtle`、`--arc-shadow-resting`、`--arc-radius-panel`、`--arc-radius-control`、`--arc-radius-pill`

## 动效

- `MetricCard` 本身采用静止表面布局，确保数据刷新时整行 KPI 保持稳定对齐、易于扫视。
- 当在 `Footer` 中嵌入 [Sparkline](/arc/sparkline) 或结合 [动态计数器（Animated counter）](/arc/animated-counter) 时，子组件会各自遵循 `ArcThemeManager.MotionLevel`（`Full`、`Reduced` 或 `Off`）的全局动效级别。

## 无障碍与键盘

- `MetricCard` 为纯展示型容器，不接收键盘焦点，`Tab` 会顺畅跳过指标行并落到后续筛选器、按钮或表格上。
- 角标 `Icon` 与趋势箭头（`ArcIcons.TrendingUp` / `ArcIcons.TrendingDown`）均带有 `aria-hidden="true"` 与 `pointer-events-none`。建议在 `Delta` 字符串中保留明确的正负号（`"+"` / `"-"`），使变化方向不单纯依赖颜色或箭头图形区分。
- `Value` 与 `Delta` 均启用 `tabular-nums` 等宽数字，结合 OKLCH 令牌在浅色、深色与高对比度外观下保证清晰可读性。

## API 参考

`MetricCard` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string?` | `null` | 卡片顶部以弱化次级字体显示的指标标题。 |
| `Value` | `string?` | `null` | 经过格式化的核心指标数值，以粗体 `tabular-nums` 呈现。 |
| `Delta` | `string?` | `null` | 可选的趋势变化文本（如 `"+12%"` 或 `"-8%"`），渲染在 `Value` 旁的圆角胶囊中。 |
| `DeltaPositive` | `bool?` | `null` | 控制趋势胶囊语义与图标：`true` 为成功色 + `TrendingUp`，`false` 为危险色 + `TrendingDown`，`null` 为中性色且不带图标。 |
| `Subtext` | `string?` | `null` | 数值行下方的补充对比说明。 |
| `Icon` | `SvgDocument?` | `null` | 可选的 Lucide SVG 图标，渲染于右上角 `36 px` 柔和背景徽章中。 |
| `Footer` | `Node?` | `null` | 可选底部插槽，通过细分割线与上方内容隔开（常用于放置 `Sparkline`）。 |
| `Class` | `string?` | `null` | 合并到卡片根容器上的附加 Tailwind 类名。 |

## 相关组件

- [卡片（Card）](/arc/card)：带 `CardHeader`、`CardTitle`、`CardDescription`、`CardContent` 与 `CardFooter` 插槽的通用表面容器。
- [指标行情条（Metric ticker）](/arc/metric-ticker)：支持单元格点击与 `UIClock` 自动轮播的横向 KPI 实时行情带。
- [迷你折线图（Sparkline）](/arc/sparkline)：常嵌入 `MetricCard.Footer` 的紧凑型内联趋势线。
- [动态计数器（Animated counter）](/arc/animated-counter)：不带卡片边框的独立滚动数字计数器。
- [指标仪表盘（Metrics dashboard）](/arc/metrics-dashboard)：将 KPI 卡片行与图表、筛选区组合的完整仪表盘块。

## 源码

- `src/AwA.Arc.Primitives/Cards/MetricCard.cs`
- NuGet 包：`AwAUI.Arc`
