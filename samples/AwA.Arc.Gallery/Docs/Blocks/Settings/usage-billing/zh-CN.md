---
title: "用量计费"
summary: "按量计费周期概览：展示当前已花费、预计周期总额、每日消费柱状图、各计量项超额与可编辑消费上限。"
---

<Demo name="Usage billing" />

## 何时使用

`UsageBilling` 在 `BlockParts.Shell` 卡片（`arc-block-usage-billing`）中呈现按量计费周期的费用全貌。它将可配置的 `SpendSoFar` 与 `ProjectedTotal` 指标卡、可编辑月度硬上限、每日消费 `BarChart` 柱状图以及分项 `UsageMeter` 用量条组合在一起，帮助工作区管理员直观掌握本周期已产生费用、预计总账单以及具体超额资源项。

- **API、算力或存储按量计费页面**：并排呈现 `SpendSoFar`、`ProjectedTotal` 与 `"Hard spending cap"`，并在标题栏通过状态徽章实时指示是否超出上限（`"Within limit"` 或 `"Projected over limit"`）。
- **多计量单位资源明细**：在同一卡片中跟踪 `"Edge API requests (+$18.40 overage)"`（`1,180,000 / 1,000,000 req`）、`"Build minutes"`（`3,420 / 4,000 min`）以及自动按字节格式化的 `"Managed bandwidth"`（`FormatBytes = true`）。
- **内联消费上限管理**：在每日消费图表右上角点击 `"Edit limit ($900)"` 即可内联输入新的月度硬上限（`>= $100`），保存后立即重算周期预测是否处于 `"On budget"` 或 `"Above cap"`。

## 何时不用

- **固定席位套餐、付款卡信息与 PDF 发票下载**：请使用 [Billing overview](/arc/billing-overview)。
- **支持 50% / 80% / 100% 多级百分比阈值的预算警报规则**：请使用 [Spend alert](/arc/spend-alert)。
- **无需费用汇总与每日柱状图的单项配额进度条**：请直接使用 [Usage meter](/arc/usage-meter) 或 [Progress](/arc/progress)。
- **跨多个账单周期的历史趋势对比**：请单独使用 [Bar chart](/arc/bar-chart) 或 [Line chart](/arc/line-chart)。

## 用法

安装 `AwAUI.Arc.Blocks.App`，并在应用启动时注册 Arc 主题令牌与应用区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<UsageBilling SpendSoFar="612.80"
              ProjectedTotal="945.00" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var usageBilling = new UsageBilling
{
    SpendSoFar = 612.80,
    ProjectedTotal = 945.00,
    Class = "max-w-5xl",
};
```

### 结构与交互流程

1. **顶部标题栏（`BlockParts.HeaderBar`）**：展示 `ArcIcons.ChartBar` 图标、`"Usage & metered billing"` 标题、周期副标题 `"Current cycle: May 1 – May 31, 2026 (Day 18 of 31)"`，以及状态圆点徽章（`ProjectedTotal > _spendLimit.Value` 时为 `BadgeVariant.Warning` `"Projected over limit"`，否则为 `BadgeVariant.Success` `"Within limit"`）。
2. **三栏指标卡（`grid-cols-1 sm:grid-cols-3`）**：
   - **Spend so far**：保留两位小数的当前已花费金额（默认 `$522.40`）。
   - **Projected cycle**：保留两位小数的预计周期总额（默认 `$784.00`）及 `"On budget"` / `"Above cap"` 状态差值。
   - **Hard spending cap**：当前月度硬上限金额（默认 `$900`）。
3. **每日消费柱状图面板（`BarChart`）**：包含 `"Daily metered spend (USD)"` 标题、内联上限编辑器（点击 `"Edit limit ($900)"` 切换为支持 `OnSubmit` 回车提交的 `w-28` `Input`、`"Save"` 与 `"Cancel"` 按钮；若输入非数字或低于 `$100`，保持编辑态并将输入框标记为 `Invalid`，同时显示 `"Enter a spending limit of at least $100."` 错误提示），以及 8 天采样数据的 `BarChart`（`Width = 460f`、`Height = 190f`、`ShowGrid = true`、`ShowLabels = true`）。
4. **分项计量明细面板（`UsageMeter`）**：依次堆叠四条 `UsageMeter` 用量条，分别为 `"Cycle spend vs hard cap"`（`Used = SpendSoFar`、`Total = limit`、`Unit = "USD"`）、`"Edge API requests (+$18.40 overage)"`、`"Build minutes"` 与 `"Managed bandwidth"`（`FormatBytes = true`）。
5. **底部提示条与无障碍播报**：保存新的消费上限后，底部显示 `text-success` 确认文案并通过 `BlockAnnouncer` 播报。

### 设计令牌

本区块及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`, `--arc-warning`

## 动效

- `UsageBilling` 通过内置 `BarChart`、`UsageMeter`、`Badge` 与 `Button` 响应 `ArcThemeManager.MotionLevel`：**Full** 播放柱状图绘制、用量条填充与卡片过渡；**Reduced** 退化为短促透明淡变；**Off** 立即渲染全部数值与图表状态。

## 无障碍与键盘

- **上限变更与校验播报**：保存新的月度消费上限时，`BlockAnnouncer`（`role="status"`、`aria-live="polite"`）会播报 `"Updated monthly spending limit to {amount}"`；若提交了无效上限，则优先播报校验错误 `"Enter a spending limit of at least $100."`。
- **清晰的文字与数值语义**：是否超出上限同时通过徽章色调与明确文案（`"Within limit"` / `"Projected over limit"`、`"On budget"` / `"Above cap"`）表达，金额统一采用等宽数字对齐（`tabular-nums`）。
- **键盘导航**：`Tab` / `Shift+Tab` 可顺序焦点移动至 `"Edit limit ($900)"` 按钮（编辑态下为上限 `Input`、`"Save"` 与 `"Cancel"` 按钮）及 `BarChart`；在上限 `Input` 中按 `Enter` 提交保存，`Enter` 或 `Space` 激活当前焦点按钮。

## API 参考

`UsageBilling` 的公开属性（继承 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `SpendSoFar` | `double` | `522.40` | 显示在 `"Spend so far"` 指标卡中的本周期当前已花费金额（保留两位小数）。 |
| `ProjectedTotal` | `double` | `784.00` | 显示在 `"Projected cycle"` 中并与消费硬上限对比的周期预计总额。 |
| `Class` | `string?` | `null` | 合并到组件根容器外壳上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根渲染元素的未匹配特性集合。 |

## 相关组件

- [Billing overview](/arc/billing-overview)：展示套餐卡片、付款方式编辑器与发票历史表格的账单概览。
- [Spend alert](/arc/spend-alert)：带可配置百分比阈值刻度和自动越线横幅的预算滑块面板。
- [Usage meter](/arc/usage-meter)：各计量资源行使用的配额进度条原语。
- [Bar chart](/arc/bar-chart)：每日按量消费图表所使用的柱状图原语。
- [Cancel flow](/arc/cancel-flow)：带定制挽留方案与 `HoldToConfirm` 的多步退订向导。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Settings/UsageBilling.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
