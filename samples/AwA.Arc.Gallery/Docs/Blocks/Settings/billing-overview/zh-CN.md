---
title: "账单概览"
summary: "在一页中展示当前套餐、下次扣款、付款方式和发票记录，并在每项旁提供对应操作。"
---

<Demo name="Billing overview" />

## 何时使用

`BillingOverview` 在 `BlockParts.Shell` 卡片（`arc-block-billing-overview`）中呈现账户或工作区的账单概览。它直接回答用户进入账单页面时最关心的三个问题——当前订购了什么套餐、下次何时扣款及金额多少、历史支付过哪些发票——并在每项信息旁提供就地交互操作：切换按年/按月计费、升级或切换套餐、内联编辑付款卡号以及从表格下载发票 PDF。

- **SaaS 工作区账单控制台**：工作区管理员打开账单设置，即可同屏查看当前套餐（`Pro` 或 `Enterprise`）、年付切换开关、预计下次扣款金额与席位数（`14 seats`）以及默认付款卡信息。
- **自助切换套餐与计费周期**：切换顶部栏的 `"Annual billing"` `Switch` 可在年付（Pro `$240/mo`、Enterprise `$599/mo`）与月付（Pro `$290/mo`、Enterprise `$699/mo`）之间实时切换；套餐卡片按钮可在 Pro 与 Enterprise 之间切换并播报提示。
- **内联更新付款卡**：点击 `"Update card"` 会在付款方式卡片内展开卡号/末四位 `Input`、卡组织 `Select`（`Visa`、`Mastercard`、`Amex`）、有效期 `Input`（`MM/YY`）、校验提示及 `"Save"` 按钮，无需跳出页面即可更新默认银行卡摘要。
- **财务发票下载**：内嵌的 `AwA.Arc.Table` 列出近期发票（`INV-2026-05`、`INV-2026-04`、`INV-2026-03`），包含右对齐等宽数字金额、`BadgeVariant.Success` `"Paid"` 徽章以及每行的 `"PDF"` 下载按钮。

## 何时不用

- **需要按用量计费明细、每日花费图表和消费上限**：请使用 [Usage billing](/arc/usage-billing)，它提供已花费总额、周期预测、柱状图与分项 `UsageMeter`。
- **包含挽留优惠与长按确认的退订流程**：请使用 [Cancel flow](/arc/cancel-flow) 承接取消订阅操作。
- **在定价页面横向对比多个可选套餐**：请使用 [Billing toggle](/arc/billing-toggle)、[Billing price](/arc/billing-price) 或 [Plan comparison](/arc/plan-comparison)。
- **需要分页、多条件筛选和全文检索的完整账单流水**：请直接使用 [Table](/arc/table) 或 [Data grid](/arc/data-grid) 构建完整表格视图。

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

<BillingOverview Class="max-w-4xl mx-auto" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var billing = new BillingOverview
{
    Class = "max-w-4xl",
};
```

### 结构与交互流程

1. **顶部标题栏（`BlockParts.HeaderBar`）**：展示 `ArcIcons.CreditCard` 图标、`"Billing overview"` 标题、`"Subscription plan, payment details, and invoice history"` 副标题，以及右侧 `"Annual billing"` `Switch`（默认开启）。
2. **三栏摘要卡片（`grid-cols-1 md:grid-cols-3 gap-3`）**：
   - **Current plan 卡片**：包含 `"Current plan"` 标签、`BadgeVariant.Success` 圆点徽章 `"Active"`、等宽数字计费单价（如年付开启时为 `"Pro · $240"` `/mo`），以及 `"Upgrade to Enterprise"` / `"Switch to Pro"` 切换按钮。
   - **Next invoice 卡片**：显示 `"Next invoice"`、格式化的下期金额（`BlockParts.FormatCurrency(monthlyPrice)`）与周期说明（`"Scheduled for Jun 1, 2026 · 14 seats"`）。
   - **Payment method 卡片**：显示 `"Payment method"`、当前卡摘要（`"{brand} ending in {last4} · Exp {MM/YY}"`，默认 `"Visa ending in 4242 · Exp 09/28"`）与 `"Update card"` / `"Cancel"` 幽灵按钮。点击 `"Update card"` 会用当前值预填并展开内联编辑器，包含：
     - 卡号 `Input`（占位 `"Last 4 digits or card number"`，忽略空格与连字符后支持输入 4 位尾号或 15–16 位完整卡号），
     - 发卡行/卡组织 `Select`（`"Visa"`、`"Mastercard"`、`"Amex"`；若输入 15–16 位完整卡号，保存时会自动根据前缀 `4`、`34`/`37`、`5`/`2` 识别品牌），
     - 有效期 `Input`（占位 `"MM/YY"`，校验月份为 `01`–`12`），以及
     - 主按钮 `"Save"`（在任一输入框内按 `Enter` 也可直接提交）。
     若卡号或有效期格式无效，编辑器保持打开并显示 `text-danger` 提示（`"Enter the last 4 digits (or a 15–16 digit card number)."` 或 `"Enter a valid expiry date in MM/YY format."`）；保存成功后更新卡片摘要并播报 `"Updated default payment card to {brand} ending in {last4}"`。
3. **发票历史表格（`AwA.Arc.Table`）**：包含 `Invoice`、`Date`、`Amount`（右对齐）、`Status`（不可排序）与 `PDF`（右对齐、不可排序）五列，渲染 `"Paid"` 成功徽章与带 `ArcIcons.Download` 图标的 `"PDF"` 下载按钮。
4. **状态提示条与无障碍播报**：每次切换年付/月付、变更套餐、保存卡片或点击下载 PDF 后，底部提示条（`text-success`）与 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`）都会同步输出反馈文案。

### 组合与外壳属性

`BillingOverview` 继承自 `AwAUI.UI.Component`，根容器由 `BlockParts.Shell` 渲染（`data-slot="arc-block-billing-overview"`）。可通过 `Class` 合并布局类名，通过 `Rest` 透传 `id`、`data-*` 或 ARIA 地标属性。

### 设计令牌

本区块及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## 动效

- `BillingOverview` 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用 `arc-blocks.css` 与基础原语的卡片边框/背景、开关滑块及按钮过渡；**Reduced** 退化为短促的不透明度淡入淡出并取消位移动效；**Off** 立即切换所有状态。

## 无障碍与键盘

- **礼貌实时播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`）在计费周期切换、套餐变更、付款卡保存及发票下载时播报结果。
- **语义表格与明确标签**：发票 `Table` 为 `Invoice`、`Date`、`Amount` 列提供可排序表头，`"Annual billing"` `Switch` 带有明确 `Label`，所有操作按钮均具备清晰可见文本。
- **键盘导航**：`Tab` / `Shift+Tab` 依次移动至 `"Annual billing"` 开关、套餐切换按钮、`"Update card"` 按钮（编辑时依次为卡号 `Input`、品牌 `Select`、有效期 `Input`、`"Save"` 与 `"Cancel"`）、可排序表头及每行的 `"PDF"` 按钮；`Space` 或 `Enter` 激活当前焦点控件，在卡编辑器任一 `Input` 中按 `Enter` 可直接提交保存。

## API 参考

`BillingOverview` 的公开属性（继承 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根容器外壳上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根渲染元素的未匹配特性集合。 |

## 相关组件

- [Settings page](/arc/settings-page)：包含账户卡、分区导航栏和未保存变更保存条的完整设置页。
- [Settings command](/arc/settings-command)：支持实时检索、原地切换开关和轮换选项的设置命令面板。
- [Security settings](/arc/security-settings)：集成了安全评分进度条、内联改密、两步验证开关和会话列表的安全设置面板。
- [Usage billing](/arc/usage-billing)：按量计费周期概览，包含每日消费柱状图、分项用量条和可编辑消费上限。
- [Cancel flow](/arc/cancel-flow)：四步退订挽留向导，包含原因收集、定制挽留方案、影响说明与长按确认。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Settings/BillingOverview.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
