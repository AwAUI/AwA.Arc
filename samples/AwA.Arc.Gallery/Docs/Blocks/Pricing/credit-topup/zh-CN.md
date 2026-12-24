---
title: "额度充值"
summary: "预付计算额度充值卡片区块，包含 AnimatedCounter 滚动余额、剩余可用天数徽标、14 日消耗 BarChart 柱状图、带赠送标签的预设档位、自定义额度 Slider 与自动充值阈值开关。"
---

<Demo name="Credit top-up" />

## 何时使用

`CreditTopUp` 是一个双栏布局的预付额度充值区块，将当前消耗态势与即时购买控件集中于同一面板。左侧通过 `AnimatedCounter` 展示当前可用额度（默认 `4,200`）、预计可用天数 `Badge`（低于 7 天自动切换为 `BadgeVariant.Warning`）以及 14 日消耗 `BarChart`（`Avg 260 / day`）；右侧提供三档预设额度包（`2,500`、`10,000` 赠 `+10% bonus`、`25,000` 赠 `+25% bonus`）、自定义额度 `Slider`（`1,000`–`50,000`，步长 `1,000`）、自动充值 `Switch` 与阈值 `Slider`（`500`–`5,000`），点击确认按钮后余额会实时向上滚动累加。

- **AI Token、API 调用或算力预付计费**：在同一个计费区块中同时解答剩余额度、近期日均消耗与单次充值价格。
- **阶梯赠送促销**：点选预设额度包会以 `border-accent` 高亮对应 `.arc-mkt-card` 并切回预设模式；拖动自定义滑块则自动切至自定义模式（`_useCustom = true`），按每额度 `$0.009` 实时计算应付金额。
- **防断流自动充值配置**：用户可在确认按钮上方一键开启自动充值，并调整触发自动充值的最低余额阈值（`500`–`5,000`）。

## 何时不用

- **按席位计费的订阅变更或套餐升级**：周期性订阅档位选择请使用 [套餐对比](/arc/plan-comparison)、[定价计算器](/arc/pricing-calculator) 或 [实时结账](/arc/checkout-live)。
- **只读的计量账单与用量报表**：查看当前计费周期用量与费用预估请使用 [用量账单](/arc/usage-billing) 或 [用量预测](/arc/usage-forecast)。
- **带优惠码的单笔订单结账**：请使用 [结账摘要](/arc/checkout-summary)。

## 用法

安装 `AwAUI.Arc.Blocks.Marketing`，并在应用启动时注册 Arc 主题令牌与营销区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc.Blocks

<CreditTopUp Class="max-w-5xl mx-auto" />
```

### C# 组合用法

```csharp
using AwA.Arc.Blocks;

var topUp = new CreditTopUp
{
    Class = "max-w-5xl mx-auto",
};
topUp.Rest = new()
{
    ["aria-label"] = "预付额度充值面板",
};
```

### 结构

- **页头栏**：闪电图标、`"Credit top-up"` 标题以及 `"Prepaid compute credits with 14-day burn rate and auto-reload"` 副标题。
- **左栏 —— 余额与消耗图**：
  - **余额卡片**：`"Available credits"` 标签、`AnimatedCounter`（`Format = "N0"`），以及 `"~N days left"` 状态圆点 `Badge`（`daysLeft < 7` 时为 `BadgeVariant.Warning`，否则为 `BadgeVariant.Success`）。
  - **14 日消耗柱状图卡片**：标题栏显示 `"14-day credit burn"` 与 `"Avg 260 / day"`，下方渲染 `BarChart`（`Width = 360f`、`Height = 150f`、`ShowGrid = true`、`ShowLabels = false`）。
- **右栏 —— 充值档位与自动充值**：
  - **预设档位（`grid-cols-1 sm:grid-cols-3`）**：三张可选 `.arc-mkt-card` 卡片（`2,500` / `$25`、`10,000` / `$90` 附 `+10% bonus`、`25,000` / `$200` 附 `+25% bonus`）。
  - **自定义金额滑块**：`Slider`（`Min = 1000`、`Max = 50000`、`Step = 1000`）搭配等宽字体实时读数。
  - **自动充值面板**：`Switch` 开关控制阈值 `Slider`（`Min = 500`、`Max = 5000`、`Step = 500`）的显示与启用。
  - **确认按钮**：主按钮显示 `"Add {credits} credits · {charge}"`，点击后向上滚动更新 `balance` 并触发 `BlockAnnouncer` 播报。

### 组合与外壳属性

`CreditTopUp` 使用共享的 `arc-block-card` 外壳。通过 `Class` 限制最大宽度或居中对齐，通过 `Rest` 转发 `id`、`data-*` 或 `aria-*` 属性。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **余额滚动、档位高亮与滑块交互**：每次确认充值后，`AnimatedCounter` 会将可用余额向上滚动到新数值；切换预设档位时 `.arc-mkt-card` 在 180–220 ms 内过渡边框与阴影；自定义滑块拇指顺滑跟随拖拽。
- **减弱与关闭模式**：受 `ArcThemeManager.MotionLevel` 控制。`ArcMotionLevel.Reduced` 取消卡片缩放并收敛为短暂透明度过渡；`ArcMotionLevel.Off` 立即应用所有数值、档位选中与开关变化。

## 无障碍与键盘

- **实时购买播报**：点击 `"Add ... credits"` 会向 `BlockAnnouncer` 发送包含新增额度与扣款金额的通知（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`）。
- **键盘导航**：按 `Tab` 可依次聚焦自定义金额 `Slider`、自动充值 `Switch`（按 `Space` 切换）、阈值 `Slider`（开启时）以及确认购买按钮；在 `Slider` 上按 `Left`/`Right` 或 `Up`/`Down` 按步长增减（`1,000` 额度或 `500` 阈值）。
- **非纯颜色状态提示**：剩余可用天数 `Badge` 将语义颜色与明确的文字读数（`"~16 days left"`）结合展示。

## API 参考

`CreditTopUp` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 相关组件

- [套餐对比](/arc/plan-comparison)：带月付/年付切换的多档位套餐对比卡片。
- [定价计算器](/arc/pricing-calculator)：根据团队席位数实时计算价格的卡片组合。
- [用量定价](/arc/usage-pricing)：由席位与流量滑块自动匹配推荐方案的计算器。
- [用量账单](/arc/usage-billing)：展示当前订阅周期计量消耗与配额情况的账单区块。
- [柱状图](/arc/bar-chart)：用于渲染 14 日额度消耗历史的基础图表组件。
- [滑块](/arc/slider)：用于调节自定义充值额度与自动充值阈值的基础输入组件。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Pricing/CreditTopUp.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
