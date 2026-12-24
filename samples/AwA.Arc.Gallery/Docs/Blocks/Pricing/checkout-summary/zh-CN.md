---
title: "结账摘要"
summary: "订单摘要卡片区块，支持优惠码校验（SAVE20 / ARC10）并生成可移除折扣标签、动态折扣与税费明细、AnimatedCounter 滚动总计，以及从 Processing 到 Paid 的支付状态流转。"
---

<Demo name="Checkout summary" />

## 何时使用

`CheckoutSummary` 是面向最终支付确认环节的紧凑订单摘要卡片。它展示商品明细行，支持输入优惠码（`SAVE20` 享 8 折、`ARC10` 享 9 折）并生成可移除的绿色折扣标签，实时重算折扣与预估税费（`TaxRate`），通过 `AnimatedCounter` 滚动更新应付总额，并驱动主付款按钮依次经历 `CheckoutPayState.Ready`、`CheckoutPayState.Processing`（通过 `Root.Clock` 调度 900 ms 加载态）和带重置入口的 `CheckoutPayState.Paid` 状态。

- **单笔订单支付确认卡**：在一个自包含栏位中集中展示基础小计（`BaseSubtotal`）、预估税费（`TaxRate`）与加密支付按钮。
- **交互式优惠码核销**：输入 `SAVE20` 或 `ARC10`（不区分大小写）后自动应用折扣，在输入框下方生成带折扣比例的可移除标签，并联动更新税费与应付总额；无效优惠码会显示红色提示（`"Unrecognized code. Try SAVE20 or ARC10."`），并在下次输入时自动清除。
- **搭配自定义结账表单**：当你的页面已有自定义收货地址或银行卡表单时，可将该摘要卡嵌入一侧负责金额汇总与提交支付。

## 何时不用

- **包含套餐选择与附加项的完整订阅结账**：需要用户在同页挑选套餐、计费周期与附加项时，请使用 [实时结账](/arc/checkout-live)。
- **支持多商品加购与数量步进**：需要商品目录与增减件数操作时，请使用 [购物车抽屉](/arc/cart-drawer)。
- **查看已有订阅的账单与支付方式**：历史发票与订阅账单管理请使用 [账单概览](/arc/billing-overview)。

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

<CheckoutSummary BaseSubtotal="240"
                 TaxRate="0.085"
                 Class="max-w-lg mx-auto" />
```

### C# 组合用法

```csharp
using AwA.Arc.Blocks;

var summary = new CheckoutSummary
{
    BaseSubtotal = 320.0,
    TaxRate = 0.08,
    Class = "max-w-lg mx-auto",
};
```

### 结构

- **页头栏**：信用卡图标、`"Order summary"` 标题、提示支持优惠码的副标题，以及 `"Encrypted"` 描边 `Badge`。
- **商品明细**：分隔线上方的订单条目列表（`AwA.Arc Pro Annual Seat × 2` 占 `BaseSubtotal` 的 `75%`，`GradientMesh Studio Add-on` 占其余 `25%`）。
- **优惠码区域**：包含 `Input`（占位文本 `"Try SAVE20 or ARC10"`，处于就绪态时支持按 `Enter` 提交）与次要 `"Apply"` 按钮。应用有效优惠码后渲染带标签图标与关闭按钮（`aria-label="Remove promo code {code}"`）的绿色折扣标签；无效优惠码则在下方显示 `text-danger` 错误提示。
- **金额明细**：依次展示 `Subtotal`、激活时出现的绿色 `Promo discount ({code})` 行、根据 `TaxRate` 动态格式化百分比的 `Estimated tax ({taxPct}%)`，以及由 `AnimatedCounter`（`Prefix = "$"`、`Format = "N2"`）驱动的 `Total due` 总计行。
- **支付按钮与确认状态**：全宽主按钮（`"Pay $..."`）在 `CheckoutPayState.Processing` 时显示 `IsLoading = true`（`"Processing payment..."`），随后在 `CheckoutPayState.Paid` 切换为带 `"Reset"` 按钮的绿色 `"Payment confirmed · $..."` 横幅。

### 组合与外壳属性

`CheckoutSummary` 使用共享的 `arc-block-card` 外壳包裹内容，内部主体限制为 `max-w-lg`。通过 `Class` 调整外部尺寸，通过 `Rest` 转发 `id` 或 `aria-*` 属性。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **滚动总计与支付加载状态**：应用或移除优惠码时，`AnimatedCounter` 会逐位滚动至新金额；支付按钮在 `Root.Clock` 调度的 900 ms `Processing` 期间显示加载旋转图标（并在 `OnUnmount` 中自动清理定时器）。
- **减弱与关闭模式**：遵循 `ArcThemeManager.MotionLevel`。`ArcMotionLevel.Reduced` 保留简短透明度过渡并取消位移动效；`ArcMotionLevel.Off` 立即应用所有金额与支付状态变化。

## 无障碍与键盘

- **实时状态播报**：应用或移除优惠码、开始处理支付以及支付完成均会通过 `BlockAnnouncer` 播报（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`）。
- **支付期间锁定输入**：处于 `CheckoutPayState.Processing` 与 `CheckoutPayState.Paid` 状态时，优惠码 `Input`、`"Apply"` 按钮、已应用优惠码标签的移除按钮以及（处理中的）支付按钮均处于禁用状态，防止交易过程中金额发生变动。
- **键盘导航**：按 `Tab` 可依次聚焦优惠码 `Input`（就绪态按 `Enter` 可直接应用）、`"Apply"` 按钮、已应用优惠码标签的移除按钮（`type="button"`、`aria-label="Remove promo code {code}"`），以及 `"Pay"`（或支付完成后的 `"Reset"`）按钮。

## API 参考

`CheckoutSummary` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `BaseSubtotal` | `double` | `240` | 折扣前订单小计，用于计算优惠折扣、应税金额与应付总额。 |
| `TaxRate` | `double` | `0.085` | 应用于 `(BaseSubtotal - discount)` 的税率系数，用于计算预估税费。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `CheckoutPayState` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Ready` | `0` | 初始就绪状态，允许编辑优惠码并点击支付。 |
| `Processing` | `1` | 支付处理中状态，显示加载指示并在 900 ms 内禁用交互。 |
| `Paid` | `2` | 已完成支付状态，展示绿色确认横幅与重置按钮。 |

## 相关组件

- [套餐对比](/arc/plan-comparison)：带月付/年付切换的多档位套餐对比卡片。
- [定价计算器](/arc/pricing-calculator)：按席位滑块实时滚动总价的定价卡片。
- [用量定价](/arc/usage-pricing)：根据席位与请求量滑块自动推荐最佳方案的计算器。
- [购物车抽屉](/arc/cart-drawer)：带侧边抽屉与免运费进度条的多商品购物网格。
- [实时结账](/arc/checkout-live)：包含套餐选择、附加项与收据视图的订阅结账页。
- [动态计数器](/arc/animated-counter)：驱动 `Total due` 总额滚动显示的基础计数器组件。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Pricing/CheckoutSummary.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
