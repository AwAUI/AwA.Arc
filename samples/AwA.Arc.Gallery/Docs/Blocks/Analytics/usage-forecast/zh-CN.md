---
title: "用量预测"
summary: "面向计费周期的实测用量与预测置信区间分析区块：支持在计算小时、AI Tokens (M) 与出站流量 (GB) 间切换，拖动预算 Slider 或按 ±5% 步进调节预算上限，实时重算预计超支费用、超限日期、红色超支区与 75% / 90% / 100% 告警徽章状态。"
---

<Demo name="Usage forecast" />

## 何时使用

`UsageForecast` 帮助账单管理员与工程团队评估当前计费周期的资源消耗是否会突破预算上限，以及预计将在第几天发生超限。图表将截至今日（`Day 18/30`）的实测累计用量绘为实线与填充面积，随后延伸出带置信区间（`--arc-series-2`）的虚线预测曲线，并与可交互调节的水平预算上限线联动。

- **账单与配额预算推演**：拖动底部的 `Cycle budget` 滑块或点击 `−5%` / `+5%` 按钮，即时测试不同预算上限对预计超支金额（`+$cost`）、超限日期与剩余安全余量的影响。
- **多计量维度统一度量**：通过页眉 `SegmentedControl` 在 `Compute hrs`、`AI tokens (M)` 与 `Egress GB` 间切换，自动应用各自独立的数值刻度、单位与超额单价。
- **多级告警阈值预演**：实时观察 `75%`、`90%` 与 `100%` 三档预算告警徽章如何随预算线移动在 `Safe`（`Success`）、`Will trigger`（`Warning`）与 `Triggered`（`Danger`）之间切换。

## 何时不用

- **展示不含预测置信区间的历史趋势或 MRR 构成**：请使用 [指标探索器](/arc/metric-explorer) 或 [收入探索器](/arc/revenue-explorer)。
- **在侧栏或卡片中仅展示紧凑的配额进度条**：请使用 [仪表盘](/arc/gauge) 或 [用量计](/arc/usage-meter)。
- **横向比较数十个微服务的每日基线偏离**：请使用 [地平线图](/arc/horizon-chart)。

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

<UsageForecast Title="月度算力与 Token 用量预测"
               Subtitle="拖动预算滑块或按 ±5% 步进，实时预览超支金额、超限日期与告警触发状态。"
               Class="w-full" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var forecast = new UsageForecast
{
    Title = "月度算力与 Token 用量预测",
    Subtitle = "拖动预算滑块或按 ±5% 步进，实时预览超支金额、超限日期与告警触发状态。",
    Class = "w-full",
};
```

## 结构与状态

### 计量切换、预测画布与预算控制条

1. **页眉栏**：显示 `Title`、`Subtitle` 以及右上角三档计量切换器 `SegmentedControl`（`Compute hrs`、`AI tokens (M)`、`Egress GB`）。
2. **摘要 KPI 行**：三张 `KpiTile` 根据当前预算实时计算核心指标：
   - `Measured (Day 18/30)`：当前已消耗总量及预算使用率（低于 `85%` 呈正向绿色）。
   - `Projected cycle end`：周期末预测总量，并标明 `"Crosses budget on Day N"` 或 `"Stays within budget"`。
   - `Projected overage`：预计超支费用（`overage * costPerUnit`）及超出额度，若未超支则显示 `$0` 与剩余安全余量。
3. **告警徽章与保留绘图画布（`DrawingSurface`）**（`640f × 240f`，`style="width: 100%; height: 240px;"`）：
   - **告警阈值徽章**：分别按预算的 `75%`、`90%` 与 `100%` 对比当前用量与期末预测，动态显示 `Triggered`、`Will trigger` 或 `Safe`。
   - **图表图层**：依次绘制水平网格线、超支时位于预算线上方的红色警示填充区（`--arc-danger`、`0.09` 不透明度）、预测置信区间带（`--arc-series-2`、`0.18` 不透明度）、实测面积与实线（`--arc-series-1`）、虚线预测线（超支时变为 `--arc-danger`）、今日垂直分割线与圆点，以及水平虚线预算上限。
4. **预算调节栏**：包含 `−5%` 与 `+5%` 步进胶囊按钮、在默认上限 `0.45×` 至 `1.15×` 区间内连续调节的 `Slider`（`0–100`），以及实时显示当前预算值与单位的 `Badge`。

### 组合与通用属性

`UsageForecast` 支持标准 AwA.Arc 组合属性：`Class` 会将 Tailwind/Arc 工具类合并至外层容器，`Rest` 通过 `[CaptureUnmatchedAttributes]` 将未匹配属性透传至根元素。

### 设计令牌

本区块及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-danger`、`--arc-focus-ring`、`--arc-foreground`、`--arc-series-1`、`--arc-series-2`、`--arc-success`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-text-secondary`、`--arc-warning`

## 动效

- 步进胶囊按钮与 KPI 磁贴在交互时平滑过渡；调节预算或切换计量时，`DrawingSurface` 通过 `PaintVersion`（组合 `budget`、`overage > 0`、`totalDays` 与 `maxY`）即时重绘预测线颜色、红色超支区与水平预算线。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用按钮与磁贴过渡；**Reduced** 收敛为简短透明度淡入淡出；**Off** 立即完成状态更新。

## 无障碍与键盘

- 页眉 `SegmentedControl` 支持左右方向键在 `Compute hrs`、`AI tokens (M)` 与 `Egress GB` 间切换。
- 预算调节栏的 `−5%` / `+5%` 按钮与 `0–100` `Slider` 均可完整通过键盘聚焦与调整。
- 超支状态与告警状态始终配有明确文字说明（如 `"Crosses budget on Day {N}"`、`"Stays within budget"`、`"Triggered"`、`"Will trigger"`、`"Safe"`），不依赖颜色单独传达信息。
- 内置礼貌实时播报区域 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在切换计量维度或步进调整预算上限时向屏幕阅读器播报当前操作。

## API 参考

`UsageForecast` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Usage & budget forecast"` | 页眉栏显示的主标题。 |
| `Subtitle` | `string` | `"Measured cycle usage plus dashed forecast band. Adjust the budget ceiling to test overage alerts."` | 显示在主标题下方的辅助说明文本。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 相关组件

- [用量计](/arc/usage-meter)：用于账单卡片或侧边栏的紧凑型单指标配额进度条与阈值徽章。
- [收入探索器](/arc/revenue-explorer)：带时间范围预设与十字准线游标的月度经常性收入堆叠图。
- [指标探索器](/arc/metric-explorer)：支持时间窗口预设与上期对比的 KPI 卡片分析面板。
- [KPI 下钻](/arc/kpi-drilldown)：可展开趋势图与维度拆解的核心 KPI 卡片组。

## 源码

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/UsageForecast.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Analytics`
