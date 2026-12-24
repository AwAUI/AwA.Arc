---
title: "发票工作室"
summary: "带实时打印预览的多发票计费工作台：支持客户与账期配置、可增删重排的明细行与税费折扣实时重算、应收账款与回款趋势画布、支付方式开关，以及校验发送流程。"
---

<Demo name="Invoice studio" />

## 何时使用

`InvoiceStudio` 是面向自由职业者、设计工作室与 B2B 团队的整页 Northstar Studio 发票与应收账款工作台。它集成左侧多状态导航与客户应收账款台账、基于 60fps `DrawingSurface` 的应收与回款趋势图、按状态分组的发票列表、支持编辑/预览模式切换的活体发票纸张、右侧细节配置面板（账期、税率、折扣、支付方式与活动时间线）以及带校验的发送弹窗。

- **多发票日常开票与编辑**：直接在模拟发票纸张上新增、修改、重排或删除明细行（`InvoiceStudioLine`）及底部备注，小计、百分比折扣、销售税与总计随每次编辑即时重算。
- **应收账款与催收管理**：按 `All invoices`、`Drafts`、`Open`、`Overdue`、`Paid` 或单个客户过滤发票，发送催款提醒、登记收款（附带 Undo 撤销提示）、复制或删除发票，并一键导出 CSV（`LastExportedCsv`）。
- **收款渠道与自动提醒配置**：为每张发票单独启用 `Card`（Stripe）、`ApplePay`、`GooglePay` 与 `Bank`（ACH）收款方式，开启自动到期提醒并复制付款链接。

## 何时不用

- **SaaS 订阅套餐升级与账户计费概览**：请使用 [Billing overview](/arc/billing-overview)。
- **电商购物车结算摘要与在线付款页**：请使用 [Checkout summary](/arc/checkout-summary) 或 [Checkout live](/arc/checkout-live)。
- **仅需单张简单表单页的开票录入**：可自行组合 [Input](/arc/input)、[Number field](/arc/number-field)、[Select](/arc/select) 与 [Textarea](/arc/textarea)。

## 用法

安装 `AwAUI.Arc.Blocks.Screens`，并在应用启动时注册 Arc 主题令牌与 Commerce 屏幕控件样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensCommerceControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<InvoiceStudio Title="Invoice studio"
               SenderName="Northstar Studio"
               SenderAddress="44 Hudson Street, New York, NY 10013"
               SenderEmail="billing@northstar.studio"
               SenderBank="Chase, routing 021000021, account ending 4821"
               Today="@(new DateOnly(2026, 11, 12))" />
```

### C# 示例

```csharp
using System;
using AwA.Arc.Blocks;

var studio = new InvoiceStudio
{
    SenderName = "Northstar Studio",
    SenderEmail = "billing@northstar.studio",
    Today = new DateOnly(2026, 11, 12),
    OnReady = s =>
    {
        s.SetView("open");
        s.SelectInvoice("ns-1049");
    },
};
```

### 结构与状态

1. **工作区侧边栏**：切换 `All invoices`、`Drafts`、`Open`、`Overdue` 与 `Paid`，按客户查看应收金额（`client:<id>`），并展示十一月累计回款统计（`CollectedNovemberTotal`）。
2. **应收与现金流 `DrawingSurface`**：以 60fps 弹簧绘制各状态金额比例条与近 3 个月（`Sep`–`Nov`）回款趋势折线微图，支持悬停检视。
3. **分组发票列表与搜索**：按计算状态（`Overdue`、`Open`、`Draft`、`Paid`）分组呈现发票，支持实时关键字过滤、CSV 导出及 `+ New invoice` 新建草稿。
4. **内联可编辑发票纸张**：支持在编辑态（增删重排明细、编辑备注）与干净打印预览态（`IsPreviewMode`）之间切换，并在存在空白或无效行时更新 `SaveState` 校验提示。
5. **右侧停靠详情面板与发送弹窗**：用于切换客户、账期（`On receipt`、`Net 15`、`Net 30`、`Net 45`）、税率与折扣、在线/银行支付方式、自动提醒、复制付款链接，以及校验后弹出 `IsSendDialogOpen` 发送确认对话框。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 当发票金额、状态或列表发生变化时，顶部统计画布 `DrawingSurface` 的状态比例条（`_animFractions`）通过 60fps 弹簧平滑过渡，静止后自动停止帧循环。
- 遵循 `ArcThemeManager.MotionLevel`（或组件 `MotionLevel`）：**Full** 播放比例条弹簧、发送弹窗缩放与撤销提示动画，**Reduced** 退化为温和淡入淡出，**Off** 立即应用所有更改。

## 无障碍与键盘

- **角色与实时播报**：发送发票弹窗具备 `dialog` 语义（`aria-modal`、`aria-labelledby`、`aria-describedby`），导航项与标签页使用 `aria-current` 和 `aria-selected`，新建、登记收款、发送催款与表单校验错误均通过 `role="status"`、`aria-live="polite"` 播报。
- **非纯色状态提示**：发票状态（`Draft`、`Open`、`Overdue`、`Paid`）与逾期/到期倒计时均同时配有明确文字说明（如 `"3 days overdue"`、`"Due tomorrow"`）。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `/` | 当焦点不在文本输入框内时聚焦发票搜索框。 |
| `N` | 新建一张草稿发票并自动选中进入编辑。 |
| `Escape` | 关闭发送发票弹窗、收起窄屏详情/列表/侧边栏抽屉，或关闭提示条。 |

## API 参考

`InvoiceStudio` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Invoice studio"` | 主标题及工作区根标签。 |
| `SenderName` | `string` | `"Northstar Studio"` | 打印在发票纸张上的开票方名称。 |
| `SenderAddress` | `string` | `"44 Hudson Street, New York, NY 10013"` | 打印在发票纸张上的开票方地址。 |
| `SenderEmail` | `string` | `"billing@northstar.studio"` | 开票方账单联系邮箱。 |
| `SenderBank` | `string` | `"Chase, routing 021000021, account ending 4821"` | 发票纸张底部展示的银行汇款账户信息。 |
| `Today` | `DateOnly?` | `null` | 可选的“今天”基准日期，用于判断发票是否逾期（默认 `2026-11-12`）。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的局部动效强度覆盖。 |
| `OnReady` | `Action<InvoiceStudio>?` | `null` | 组件挂载完成后触发一次，用于编程控制或测试检查。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配特性集合。 |
| `ActiveView` | `string` | `not extracted` | 只读当前侧边栏视图筛选条件（`"all"`、`"drafts"`、`"open"`、`"overdue"`、`"paid"` 或 `"client:<id>"`）。 |
| `Clients` | `IReadOnlyList<InvoiceStudioClient>` | `not extracted` | 只读工作区内可选客户列表。 |
| `CollectedNovemberCount` | `int` | `not extracted` | 只读十一月已收款发票张数。 |
| `CollectedNovemberTotal` | `double` | `not extracted` | 只读十一月累计已收款金额。 |
| `CurrentToday` | `DateOnly` | `not extracted` | 只读当前用于逾期计算的生效基准日期。 |
| `DraftsTotal` | `double` | `not extracted` | 只读所有草稿发票的汇总金额。 |
| `HasUndoToast` | `bool` | `not extracted` | 只读标志，指示当前提示条是否带有撤销操作。 |
| `Invoices` | `IReadOnlyList<InvoiceRecord>` | `not extracted` | 只读工作区全部发票列表。 |
| `IsDetailsPanelOpen` | `bool` | `not extracted` | 只读标志，指示右侧发票详情面板是否处于打开状态。 |
| `IsPaymentLinkCopied` | `bool` | `not extracted` | 只读标志，指示付款链接是否处于已复制提示态。 |
| `IsPreviewMode` | `bool` | `not extracted` | 只读标志，指示当前是否处于干净打印预览模式。 |
| `IsReminderSentForSelected` | `bool` | `not extracted` | 只读标志，指示当前选中发票是否已发送过催款提醒。 |
| `IsSendDialogOpen` | `bool` | `not extracted` | 只读标志，指示发送发票弹窗是否打开。 |
| `LastExportedCsv` | `string` | `not extracted` | 只读最近一次导出生成的 CSV 字符串。 |
| `OpenTotal` | `double` | `not extracted` | 只读未逾期未付发票（`Open`）的汇总金额。 |
| `OverdueTotal` | `double` | `not extracted` | 只读已逾期发票（`Overdue`）的汇总金额。 |
| `SaveState` | `string` | `not extracted` | 只读当前发票的保存/校验状态（`"saved"` 或 `"invalid"`）。 |
| `SearchQuery` | `string` | `not extracted` | 只读当前搜索筛选关键字。 |
| `SelectedInvoice` | `InvoiceRecord` | `not extracted` | 只读当前选中的 `InvoiceRecord` 记录对象。 |
| `SelectedInvoiceId` | `string` | `not extracted` | 只读当前选中发票的 ID。 |
| `ToastMessage` | `string?` | `not extracted` | 只读当前提示条消息文本，无提示时为 `null`。 |
| `ToastTone` | `string?` | `not extracted` | 只读当前提示条语义色调，无提示时为 `null`。 |

## 配套类型

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理效果与平滑过渡动画。 |
| `Reduced` | `1` | 减弱动效：仅保留快速淡入淡出，取消缩放与拉伸弹簧。 |
| `Off` | `2` | 关闭所有动效，状态变更立即生效。 |

### `InvoiceActivityEvent`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 发票时间线事件稳定唯一 ID。 |
| `Text` | `string` | `—` | 显示在详情面板时间线中的活动描述。 |
| `When` | `string` | `—` | 格式化的相对或日期时间文案。 |
| `AvatarInitials` | `string?` | `null` | 可选的经办人双字母缩写。 |
| `AvatarTone` | `string?` | `null` | 可选的经办人头像色调键。 |

### `InvoicePaymentMethods`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Card` | `bool` | `—` | 是否允许通过 Stripe 银行卡支付。 |
| `ApplePay` | `bool` | `—` | 是否允许 Apple Pay 快捷支付。 |
| `GooglePay` | `bool` | `—` | 是否允许 Google Pay 快捷支付。 |
| `Bank` | `bool` | `—` | 是否允许 ACH 银行转账支付。 |

### `InvoiceRecord`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 发票稳定唯一标识符。 |
| `Number` | `string` | `—` | 格式化发票编号（例如 `"NS-1049"`）。 |
| `ClientId` | `string` | `—` | 关联 `InvoiceStudioClient` 的客户 ID。 |
| `Status` | `InvoiceStatus` | `—` | 持久化生命周期状态（`Draft`、`Sent` 或 `Paid`）。 |
| `Issued` | `DateOnly` | `—` | 开票日期，与 `TermsDays` 共同决定到期日。 |
| `TermsDays` | `int` | `—` | 付款账期天数（`0` 为即付，`15`、`30` 或 `45`）。 |
| `TaxRatePercent` | `double` | `—` | 扣除折扣后适用的销售税率百分比。 |
| `Items` | `IReadOnlyList<InvoiceStudioLine>` | `—` | 发票内包含的收费明细行集合。 |
| `Notes` | `string` | `—` | 显示在发票底部的付款说明与致谢备注。 |
| `Methods` | `InvoicePaymentMethods` | `—` | 该发票允许的收款方式配置。 |
| `Reminders` | `bool` | `—` | 是否开启自动到期提醒。 |
| `Activity` | `IReadOnlyList<InvoiceActivityEvent>` | `—` | 显示在右侧详情面板中的操作审计记录列表。 |
| `PaidOn` | `DateOnly?` | `null` | 已付款发票的实际结清日期。 |
| `PaidWith` | `string?` | `null` | 已付款发票的收款方式说明。 |
| `DiscountPercent` | `double` | `0` | 可选的税前整单折扣百分比（`0`–`100`）。 |

### `InvoiceStatus`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Draft` | `0` | 尚未发出的发票草稿。 |
| `Sent` | `1` | 已发出给客户；依据到期日自动计算展示为 `Open` 或 `Overdue`。 |
| `Paid` | `2` | 已全额结清并记录收款日期与方式。 |

### `InvoiceStudioClient`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 客户稳定唯一 ID。 |
| `Name` | `string` | `—` | 客户公司名称。 |
| `Email` | `string` | `—` | 客户账单接收邮箱。 |
| `Address` | `string` | `—` | 客户主要街道地址行。 |
| `Contact` | `string` | `""` | 客户财务对接人姓名。 |
| `Tone` | `string` | `"sky"` | 客户徽章使用的语义色调键。 |
| `Mark` | `string` | `"lens"` | 侧边栏台账中展示的客户矢量标志键。 |
| `AddressLine2` | `string?` | `null` | 可选的城市、州与邮编第二行地址。 |

### `InvoiceStudioLine`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 明细行稳定唯一 ID。 |
| `Description` | `string` | `—` | 服务或交付物说明文本。 |
| `Quantity` | `int` | `—` | 计费数量。 |
| `UnitPrice` | `double` | `—` | 税前及折前单价（美元）。 |
| `TaxRatePercent` | `double` | `0` | 可选的单行税率百分比。 |

## 相关组件

- [Billing overview](/arc/billing-overview)：面向 SaaS 订阅方案与支付方式管理的计费概览区块。
- [Checkout summary](/arc/checkout-summary)：面向电商结算订单汇总与支付确认的区块。
- [Product listing](/arc/product-listing)：商户商品目录列表与批量管理工作台。
- [Product detail](/arc/product-detail)：集成商户后台管理与前台商店预览的商品详情页。

## 源码

- `src/AwA.Arc.Blocks.Screens.Commerce/Screens/Commerce/InvoiceStudio.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Screens`
