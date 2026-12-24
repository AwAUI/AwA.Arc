---
title: "用户旅程流向"
summary: "从获客、激活到最终转化的桑基图旅程分析区块：支持在全部用户、自然流量、付费广告与企业客户细分间切换，点击任意桑基节点或步骤胶囊即可查看上游来源与下游去向拆解。"
---

<Demo name="Journey flow" />

## 何时使用

`JourneyFlow` 将 AwA.Arc 的交互式 `SankeyFlow` 桑基图、用户细分切换器、三张汇总指标卡以及步骤流入/流出检查器整合在一起。使用者可以追踪 `Organic Search`、`Paid Ads`、`Partner Referral` 等获客渠道如何经由 `Workspace Signup` 或 `Guided Demo` 流向 `Paid Plan`、`Free Tier` 与 `Dropped Off`，并点击任意节点查看精确的用户量与占比。

- **多渠道漏斗归因分析**：在 `All Users`、`Organic`、`Paid` 与 `Enterprise` 之间切换，对比不同渠道的流量分配与端到端付费转化率。
- **单步骤流失与转化诊断**：在桑基图上直接点击节点，或点击下方的 `Inspect step:` 步骤胶囊，即可在双栏检查器中对照查看该步骤的上游来源与下游去向占比。
- **团队汇报与流向演示**：借助内置 `SankeyFlow` 的流量粒子开关（`Particles = true`、`ShowParticleToggle = true`），直观展示各条转化路径的体量权重。

## 何时不用

- **仅展示单路径逐级衰减百分比**：若不需要多渠道分支汇聚与多结局分流，请使用 [漏斗图](/arc/funnel-chart)。
- **需要完全自定义的任意桑基拓扑结构**：若需自定义列数、节点模型或脱离业务 KPI 与检查器面板使用，请直接使用 [桑基流图](/arc/sankey-flow)。
- **分析注册后的按月留存衰减**：请使用 [队列留存](/arc/cohort-retention)。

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

<JourneyFlow Title="试用转付费用户旅程"
             Subtitle="切换不同获客细分群体，点击任意节点查看上游来源与下游去向比例。"
             Class="w-full" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var journey = new JourneyFlow
{
    Title = "试用转付费用户旅程",
    Subtitle = "切换不同获客细分群体，点击任意节点查看上游来源与下游去向比例。",
    Class = "w-full",
};
```

## 结构与状态

### 分段切换器、桑基图与流向检查器

1. **页眉栏**：显示 `Title`、`Subtitle` 与右上角四档用户细分切换器 `SegmentedControl`（`All Users`、`Organic`、`Paid`、`Enterprise`）。
2. **摘要 KPI 行**：三张 `KpiTile` 实时计算当前细分数据：
   - `Cohort volume`：进入第 0 列（获客阶段）的总用户数。
   - `Converted to paid`：到达 `paid-plan` 节点的用户数及端到端转化率（`>= 18%` 时标记为正向）。
   - `Selected step`：当前选中步骤的名称与触达用户总量（`Math.Max(inTotal, outTotal)`）。
3. **交互式 `SankeyFlow` 画布**：固定划分 `Acquisition`、`Activation`、`Outcome` 三列，设置 `Unit = "users"`、`Height = 270f`、`Particles = true`、`ShowParticleToggle = true`，并通过 `OnNodeClick` 同步更新 `_selectedNodeId`。
4. **步骤胶囊与双栏检查器**：下方 `Inspect step:` 列出全部 8 个节点的胶囊按钮；选中节点后，检查器左侧列出 `Incoming to <Step>`，右侧列出 `Outgoing from <Step>`，每条连线配有紧凑数值、占比百分比及 `ProgressBar`（入口或终点节点则显示对应的空状态提示）。

### 组合与通用属性

`JourneyFlow` 支持标准 AwA.Arc 组合属性：`Class` 会将 Tailwind/Arc 工具类合并至外层容器，`Rest` 通过 `[CaptureUnmatchedAttributes]` 将未匹配属性透传至根元素。

### 设计令牌

本区块及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-subtle`、`--arc-danger`、`--arc-focus-ring`、`--arc-foreground`、`--arc-series-1`、`--arc-series-2`、`--arc-series-3`、`--arc-series-4`、`--arc-success`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-text-muted`、`--arc-text-secondary`

## 动效

- `SankeyFlow` 支持沿着丝带流向渲染动态粒子效果（可通过图内开关切换），并在切换用户细分时平滑更新流量宽度；检查器进度条与胶囊按钮遵循 `.arc-block-pill` 过渡。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用粒子动画与状态过渡；**Reduced** 收敛为 `120ms` 淡入淡出；**Off** 立即应用状态切换。

## 无障碍与键盘

- `Inspect step:` 下方的所有步骤胶囊按钮均为原生 `<button type="button">`，维护 `aria-pressed` 与 `focus-visible:ring-2 focus-visible:ring-focus-ring`，键盘用户无需在桑基图画布上进行指针点击即可检视任意步骤的流入/流出明细。
- 页眉 `SegmentedControl` 支持左右方向键在四个用户细分间快速切换。
- 内置礼貌实时播报区域 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在切换用户细分或选中新节点时播报变更通知。

## API 参考

`JourneyFlow` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"User journey flow"` | 页眉栏显示的主标题。 |
| `Subtitle` | `string` | `"Trace cohorts from acquisition through activation to revenue. Select any step to inspect incoming and outgoing flows."` | 显示在主标题下方的辅助说明文本。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 相关组件

- [桑基流图](/arc/sankey-flow)：支持自定义列、节点/连线模型与粒子开关的基础桑基图组件。
- [漏斗图](/arc/funnel-chart)：适合单一路径逐级转化分析的漏斗图表组件。
- [队列留存](/arc/cohort-retention)：对比不同细分批次按月留存表现的热力图与曲线区块。
- [KPI 下钻](/arc/kpi-drilldown)：可展开趋势图与维度拆解的核心 KPI 卡片组。

## 源码

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/JourneyFlow.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Analytics`
