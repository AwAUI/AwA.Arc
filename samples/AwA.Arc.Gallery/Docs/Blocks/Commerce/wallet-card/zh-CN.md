---
title: "钱包卡片"
summary: "钱包中的单张支付卡：包含卡组织标识与磨砂冻结态的卡片正面、可用余额与月度限额进度、近期交易列表，以及显隐并复制卡号的操作。"
---

<Demo name="Wallet card" />

## 何时使用

`WalletCard` 以现代企业费用管理或数字钱包应用的方式呈现单张支付卡。左侧包含卡面（双圆环卡组织标识、掩码或完整卡号、持卡人、有效期与安全码）、冻结开关与详情显隐/复制控制栏，以及显示可用余额与月度限额占比的 `UsageMeter`；右侧列出近期消费与返现明细。

- **个人或企业银行卡详情页**：每次聚焦一张卡的额度、安全控制与近期流水。
- **虚拟卡线上支付场景**：方便团队成员临时显示完整卡号与 CVC 并一键复制至结账表单。
- **卡片挂失或风险管控流程**：持卡人可立即冻结卡片拦截新扣款，同时核对近期账单。

## 何时不用

- **在卡包堆叠视图中切换多张卡片**：请使用 [Wallet stack](/arc/wallet-stack)。
- **引导用户输入并绑定新银行卡**：请使用 [Card mirror form](/arc/card-mirror-form) 或 [Payment flow](/arc/payment-flow)。
- **需要分页、搜索与多条件筛选的完整对账单**：`WalletCard` 仅展示近期交易摘要，完整流水请使用 [Table](/arc/table) 或 [Data grid](/arc/data-grid)。

## 用法

安装 `AwAUI.Arc.Blocks.Marketing`，并在应用启动时注册 Arc 主题令牌与营销区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<WalletCard CardHolder="INES MOREAU"
            CardNumber="4929 1820 5531 4821"
            Expiry="08 / 29"
            Cvc="317"
            Balance="2481.56"
            MonthlySpend="1240.18"
            MonthlyLimit="3000" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var wallet = new WalletCard
{
    CardHolder = "INES MOREAU",
    CardNumber = "4929 1820 5531 4821",
    Expiry = "08 / 29",
    Cvc = "317",
    Balance = 2481.56,
    MonthlySpend = 1240.18,
    MonthlyLimit = 3000.0,
    Transactions =
    [
        new("Lantern Coffee", "Cafes", "Today · 8:45 AM", -6.40),
        new("Linear Technologies", "Software", "Yesterday · 4:10 PM", -48.00),
        new("Rebate Credit", "Cashback", "Oct 18 · 9:00 AM", 36.20),
    ],
};
```

### 结构与状态

1. **支付卡正面（`min-h-[196px]`）**：展示 `"ARC CORPORATE"` 标识、卡组织双圆环图形（冻结时替换为 `BadgeVariant.Warning` 的 `"Frozen"` 徽章）、掩码（`•••• •••• •••• 7742`）或明文 `CardNumber`、生效/冻结状态说明、持卡人 `CardHolder`、有效期 `Expiry` 及掩码（`•••`）或明文 `Cvc`。
2. **控制操作栏**：
   - **冻结 `Switch`**：在 `"Freeze card"` 与 `"Unfreeze card"` 间切换；开启冻结时卡面应用 `.arc-mkt-frosted`（`opacity: 0.72` 与浅灰表面），副标题提示 `"Card temporarily frozen — new charges declined"`。
   - **详情显隐按钮**：在 `"Reveal details"`（`ArcIcons.Eye`）与 `"Hide details"`（`ArcIcons.EyeOff`）间切换，展开或隐藏完整卡号与 CVC。
   - **`CopyButton`**：自动去除空格后复制 `CardNumber`，便于直接粘贴到支付输入框。
3. **余额与限额卡片**：以等宽数字格式化展示 `Balance`，下方嵌套 `UsageMeter` 对比 `MonthlySpend` 与 `MonthlyLimit`。
4. **近期交易面板**：显示交易条数徽章及每条 `WalletTransaction` 的商户、分类、时间与带符号金额（入账/返现显示 `text-success`，消费显示 `text-foreground`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-warning`

## 动效

- 切换冻结开关会添加或移除 `.arc-mkt-frosted` 类，在 `220ms var(--ease-arc-standard)` 内完成透明度与边框过渡。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放冻结淡化、开关滑块与 `UsageMeter` 进度条动画；**Reduced** 缩短过渡；**Off** 立即关闭 `.arc-mkt-frosted` 过渡。

## 无障碍与键盘

- **礼貌实时播报**：冻结/解冻卡片（`"Card frozen. Outgoing payments paused."` / `"Card active again."`）以及显隐卡号（`"Card number revealed."` / `"Card number hidden."`）均通过 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`）播报。
- **默认掩码与文字状态**：卡号与 CVC 默认以掩码显示，冻结状态同时通过 `"Frozen"` 徽章与文字说明表达，不依赖单一颜色。
- **键盘导航**：`Tab` / `Shift+Tab` 可在冻结 `Switch`、`"Reveal details"` 按钮与 `"Copy number"` 按钮间移动焦点，按 `Space` 或 `Enter` 激活或切换当前控件。

## API 参考

`WalletCard` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CardHolder` | `string` | `"CLAIRE HENDERSON"` | 显示在卡面左下角的持卡人姓名。 |
| `CardNumber` | `string` | `"4921 8402 3190 7742"` | 完整卡号；默认掩码显示末四位，展开后显示全号，复制时自动去除空格。 |
| `Expiry` | `string` | `"09 / 29"` | 显示在卡面上的卡片有效期文本。 |
| `Cvc` | `string` | `"842"` | 卡片安全码；未展开详情时掩码为 `•••`。 |
| `Balance` | `double` | `14820.65` | 显示在月度消费条上方的可用余额。 |
| `MonthlySpend` | `double` | `3240.0` | 当月累计消费金额，传递给 `UsageMeter.Used`。 |
| `MonthlyLimit` | `double` | `5000.0` | 当月消费限额，传递给 `UsageMeter.Total`。 |
| `Transactions` | `IReadOnlyList<WalletTransaction>?` | `null` | 近期交易列表；为 `null` 或空时展示内置 5 条示例交易。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 配套类型

### `WalletTransaction`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Merchant` | `string` | `—` | 显示在交易行主标题位置的商户或对方名称。 |
| `Category` | `string` | `—` | 与 `Timestamp` 组合展示在副标题行的消费类别。 |
| `Timestamp` | `string` | `—` | 格式化的交易日期与时间文本。 |
| `Amount` | `double` | `—` | 带符号交易金额（负数为支出，正数为退款或返现）。 |
| `Pending` | `bool` | `false` | 可选标记，指示该笔预授权交易是否仍在处理中。 |

## 相关组件

- [Wallet stack](/arc/wallet-stack)：用于浏览与切换多张银行卡的叠放式卡包。
- [Credit top-up](/arc/credit-topup)：使用已保存支付卡购买额度的充值流程区块。
- [Spend alert](/arc/spend-alert)：用于设置月度预算阈值与超额提醒的规则卡片。
- [Delivery tracker](/arc/delivery-tracker)：五阶段订单物流追踪卡片与扫描历史。
- [Seat map](/arc/seat-map)：交互式场馆选座图，带价格档位图例与费用明细。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Commerce/WalletCard.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
