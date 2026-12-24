---
title: "AI 洞察卡片"
summary: "嵌入仪表盘的 AI 指标归因卡片：展示核心指标与 Sparkline / LineChart 趋势图、按贡献度排序的可选可能原因，以及随选中原因联动更新的建议下一步行动。"
---

<Demo name="AI insight card" />

## 何时使用

`AiInsightCard` 用于紧邻业务指标展示，帮助团队快速看清“指标为何波动、归因权重如何、下一步该做什么”。它将滚动 KPI 摘要卡片与内嵌 `Sparkline`、通栏 `LineChart` 趋势图、按贡献度百分比排列的可选原因卡片，以及根据所选原因动态切换的 **Suggested next step** 行动栏融为一体。

- **仪表盘异常归因**：当 MRR 突然加速或活跃用户下滑时，直接把告警变成带趋势图和证据的归因说明。
- **周会与业务复盘**：将 10 天走势曲线与量化贡献度拆解（`+48%`、`+34%`、`+18%`）放在同一视图中对齐结论。
- **人机协同处置闭环**：点击任意可能原因查看其具体证据后，直接触发对应的处理动作（如发送增购回访、置顶年付优惠或准备 QBR 简报）。

## 何时不用

- **无需归因说明的纯数字卡片**：请使用 [指标卡片](/arc/metric-card) 或 [迷你折线图](/arc/sparkline)。
- **多维度下钻分析**：请使用 [KPI 下钻](/arc/kpi-drilldown) 或 [指标仪表盘](/arc/metrics-dashboard)。
- **围绕数据集的自由多轮提问**：请使用 [数据问答](/arc/ask-your-data) 或 [AI 对话](/arc/ai-chat)。

## 用法

安装 `AwAUI.Arc.Blocks.Ai`，并在应用启动时注册 Arc 主题令牌与 AI 区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAiControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Blocks

<div class="mx-auto max-w-3xl">
    <AiInsightCard Class="shadow-raised" />
</div>
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var insightCard = new AiInsightCard
{
    Class = "max-w-3xl",
};

// 也可通过 AOT 安全的 BlockRegistry 创建：
var fromRegistry = BlockRegistry.Create("AiInsightCard");
```

## 结构与状态

### 内置交互流程与状态

- **顶部栏**：显示上升趋势图标、`"AI insight · Net new MRR"` 标题、异常摘要副标题以及 `"+36.3% anomaly"` 成功徽标。
- **KPI 与趋势摘要**：左侧展示滚动 10 日 MRR（`"$289,000"`）、环比增量（`"+$77K vs prior window"`）与高亮区间说明，右侧配有 `Sparkline`（含面积填充与终点圆点）。
- **通栏 `LineChart`**：绘制从 `Mon` 到 `Today` 的 `Net MRR ($K)` 走势折线与面积图。
- **可能原因列表**：渲染三张可点击的归因卡片，展示标题、等宽贡献百分比、`BlockParts.ProgressBar` 占比条以及具体证据描述；切换选中的原因会更新底部建议动作并重置执行状态。
- **建议下一步栏**：展示当前原因对应的行动详情与主按钮，点击后按钮变为 **Secondary** 样式的 `"Queued"` 状态。

### 组合与外壳属性

`AiInsightCard` 使用 `BlockParts.Shell("arc-block-ai-insight-card", Class, Rest, ...)` 包裹：`Class` 合并工具类至根容器，`Rest` 透传未匹配属性。

### 设计令牌

本区块及 `AwA.Arc.Blocks.Ai` 样式表引用的核心令牌：

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## 动效

- 原因卡片应用 `.arc-ai-card` 的 `160ms` 边框、背景与阴影过渡；贡献度进度条使用 `.arc-block-bar`（`320ms` 平滑宽度过渡）。
- 响应 `ArcThemeManager.MotionLevel`：**Full** 启用标准过渡，**Reduced** 退化为 `120ms` 淡入淡出并取消位移，**Off** 立即更新无动画。

## 无障碍与键盘

- **实时状态播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在触发建议动作时播报 `"Triggered action: ..."`。
- **焦点环与按钮语义**：每个归因卡片均为原生 `<button type="button">`，并带 `focus-visible:ring-2 focus-visible:ring-focus-ring` 焦点环；全部数值使用 `tabular-nums` 保持对齐。
- **键盘导航**：`Tab` 依次移动至各原因卡片与底部建议操作按钮；按 `Enter` 或 `Space` 选中原因或将建议操作加入队列。

## 响应式

- KPI 摘要区与建议下一步横幅均使用 `flex-wrap`，在窄容器下让 `Sparkline` 与操作按钮自动换行。
- `LineChart` 通过 `Class = "w-full"` 适配不同宽度列。

## API 参考

`AiInsightCard` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配属性并透传至渲染后的根元素。 |

## 相关组件

- [KPI 下钻](/arc/kpi-drilldown)：可从指标卡片展开多维度趋势对比的分析区块。
- [指标仪表盘](/arc/metrics-dashboard)：组合多个指标卡片与图表的完整分析屏幕。
- [指标卡片](/arc/metric-card)：无需 AI 归因解释的紧凑型单指标卡片。
- [折线图](/arc/line-chart)：独立的时间序列折线与面积图原语。
- [数据问答](/arc/ask-your-data)：面向数据表与图表的自然语言提问组件。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/AiInsightCard.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
