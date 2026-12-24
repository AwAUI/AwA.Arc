---
title: "实时结账"
summary: "订阅结账区块，提供套餐卡片选择、月付/年付 BillingToggle 切换、可选附加项复选框、客户信息输入、随选择实时重算的 AnimatedCounter 摘要，以及支付后的收据视图。"
---

<Demo name="Live checkout" />

## 何时使用

`LiveCheckout` 在双栏结账布局（`lg:grid-cols-12`）中结合了订阅配置与实时金额计算：左侧栏供用户选择 `Starter`、`Pro Studio` 或 `Scale` 套餐，通过 `BillingToggle` 切换 `BillingPeriod`（月付或享 8 折的年付），勾选可选附加项（`Enterprise SAML SSO`、`Priority Slack Support`），并填写公司名与账单邮箱；右侧摘要随每一次变更实时更新明细与 `AnimatedCounter` 合计，点击 `"Complete purchase"` 后切换为居中的格式化收据卡片。

- **自助 SaaS 注册或套餐升级**：让团队自行挑选套餐档位、就地比较月付与年付差异，并在确认付款前清楚看到当日应付总额。
- **可选附加项组合计费**：勾选 SAML SSO（`+$25/mo`）或优先 Slack 支持（`+$40/mo`）时，摘要会立即增减对应条目，并重新计算当日账单金额（年付为 `perMonth * 12`，月付为 `perMonth`）。
- **端到端收据预览**：点击 `"Complete purchase"` 后过渡到居中的收据卡片（`Receipt #ARC-9042`），显示公司名、账单邮箱、逐项明细、实付总额及返回修改按钮 `"Modify subscription"`。

## 何时不用

- **涉及实物商品或可变商品数量**：多商品加购与免运费门槛场景请使用 [购物车抽屉](/arc/cart-drawer)。
- **仅需在自定义表单旁放置订单摘要**：套餐已提前选定、只需优惠码与税费拆解时，请使用 [结账摘要](/arc/checkout-summary)。
- **结账前的多方案功能横评**：需要并排对比各档位功能矩阵时，请先使用 [套餐对比](/arc/plan-comparison) 或 [定价计算器](/arc/pricing-calculator)。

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

<LiveCheckout Class="max-w-5xl mx-auto" />
```

### C# 组合用法

```csharp
using AwA.Arc.Blocks;

var checkout = new LiveCheckout
{
    Class = "max-w-5xl mx-auto",
};
checkout.Rest = new()
{
    ["aria-label"] = "订阅结账表单",
};
```

### 结构

- **页头栏**：信用卡图标（收据模式下切换为对勾圆标）、`"Live subscription checkout"` 标题及副标题。
- **第 1 步 —— 套餐与计费周期（`lg:col-span-7`）**：`"1. Choose plan"` 标题旁放置 `BillingToggle`（`SavingsBadge = "Save 20%"`），下方为使用原生 `<button type="button">`（带 `aria-pressed`）的 `.arc-mkt-card` 套餐卡片（`Starter` $29/月、`Pro Studio` $79/月、`Scale` $199/月），在 `BillingPeriod.Annual` 下自动显示折后月均价格。
- **第 2 步 —— 附加项与账单信息**：提供 `Enterprise SAML SSO (+$25/mo)` 与 `Priority Slack Support (+$40/mo)` 复选框，以及两列排布的 `Company name` 与 `Billing email` `Input` 输入框（均支持按 `Enter` 提交并在输入时清除错误状态）。
- **实时摘要栏（`lg:col-span-5`）**：展示当前 `BillingPeriod` 徽标、套餐折算行、已勾选的附加项、`"Billed annually today"` / `"Billed monthly today"` 合计 `AnimatedCounter`（`Format = "N2"`），校验失败时在主按钮上方渲染错误横幅，以及主按钮 `"Complete purchase"`。
- **收据视图**：居中展示的 `max-w-md` 卡片，包含 `BadgeVariant.Success`（`ShowDot = true`）、欢迎标题、去除首尾空格的 `"Billed to {company} ({email})"`、仅包含已选项目的明细行、`"Total paid"` 以及 `"Modify subscription"` 按钮。

### 组合与外壳属性

`LiveCheckout` 使用共享的 `arc-block-card` 外壳。通过 `Class` 限制最大宽度或对齐方式，通过 `Rest` 向根容器转发 `id`、`data-*` 或 `aria-*` 属性。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **实时摘要重算与卡片状态**：`BillingToggle` 滑块沿 Arc 平滑弹簧滑动，`AnimatedCounter` 在切换套餐、计费周期或附加项时滚动更新总额，`.arc-mkt-card` 在 180 ms 内过渡边框与选中底色。
- **减弱与关闭模式**：受 `ArcThemeManager.MotionLevel` 控制。`ArcMotionLevel.Reduced` 将卡片位移与弹簧收敛为简短透明度渐变；`ArcMotionLevel.Off` 立即应用所有金额、选中态及收据视图切换。

## 无障碍与键盘

- **实时结账与校验播报**：当公司名称为空或账单邮箱格式无效时，对应 `Input` 会标记为 `Invalid`，按钮上方出现错误提示框并通过 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`）播报原因；完成购买后则播报实付金额。
- **键盘导航**：按 `Tab` 可依次聚焦 `BillingToggle`、各套餐卡片按钮（`type="button"`、`aria-pressed`、`focus-visible:ring-2`）、附加项 `Checkbox`（按 `Space` 切换）、`Company name` 与 `Billing email` `Input` 输入框（按 `Enter` 尝试完成购买），以及 `"Complete purchase"`（或在收据视图中聚焦 `"Modify subscription"`）。
- **语义对比度与装饰图标**：页头与按钮中的锁图标和对勾图标均通过 `aria-hidden="true"` 隐藏，文字通过 OKLCH 语义令牌在浅色与深色主题下保持清晰对比度。

## API 参考

`LiveCheckout` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 相关组件

- [套餐对比](/arc/plan-comparison)：在进入结账前并排比较各档位套餐与功能差异。
- [定价计算器](/arc/pricing-calculator)：根据席位数与计费周期估算团队费用。
- [用量定价](/arc/usage-pricing)：按席位与月请求量自动计算推荐方案与月度费用。
- [购物车抽屉](/arc/cart-drawer)：带滚动购物车抽屉与免运费进度条的商品目录组件。
- [结账摘要](/arc/checkout-summary)：支持优惠码标签、税费明细与付款状态流转的订单摘要卡片。
- [计费周期切换](/arc/billing-toggle)：嵌入在套餐选择器中的月付/年付胶囊开关基础组件。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Pricing/LiveCheckout.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
