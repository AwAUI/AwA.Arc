---
title: "支付流程"
summary: "双轨银行卡授权与次日结算示意图，包含金额芯片穿行卡片与实时手续费扣除演示。"
---

<Demo name="Authorization & next-business-day settlement" />

## 何时使用

`PaymentFlow` 通过双轨拓扑完整呈现一笔银行卡付款的生命周期：上方轨道展示实时授权流程（`Checkout → Stripe → Mastercard → Bank`，随后携带 `✓ Approved` 或 `Declined` 胶囊沿原路返回），下方轨道展示次日结算流程，并在途经支付网关节点时自动扣除手续费（`Amount − Fee`）并滚入 `Your balance`。适合用于结账帮助页面、支付集成文档和商户入驻指南。

- **拒付原因自助帮助**：让客户直观看到批准或拒绝的决定来自发卡行（`Bank`），从而引导客户联系银行或更换银行卡。
- **支付接口集成文档**：结合自定义 `Amount`、`Currency`、`Fee` 与 `AuthorizationMs`，清晰说明风险检查、卡组织路由与授权耗时。
- **商户入驻结算说明**：解释为何“授权只需约 1 秒”，而“扣除手续费后的净收益会在下一个工作日进入余额账户”。
- **定价与账单介绍页**：配合费率说明展示透明的费前/费后金额渐变过程。

## 何时不用

- **采集真实付款金额或银行卡表单**：用户输入金额请使用 [金额输入](/arc/money-input) 与表单控件，`PaymentFlow` 为只读演示组件。
- **绘制真实营收、交易量或拒付率走势**：请使用 [柱状图](/arc/bar-chart) 或 [折线图](/arc/line-chart) 展示账本统计数据。
- **报告单笔真实交易的实时状态**：请使用 [提示框](/arc/alert)、[徽标](/arc/badge) 或 [时间轴](/arc/timeline) 展示实际交易事件。
- **检索与核对历史付款流水**：需要排序、筛选或导出流水明细时，请使用 [数据网格](/arc/data-grid) 或 [表格](/arc/table)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与扩展控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// 在 UIRoot 挂载时附加主题：
ArcTheme.Attach(root);
```

未做额外配置时，`PaymentFlow` 默认以 15 秒为周期循环演示：总金额 `$42.50`、手续费 `$1.53`（净结算 `$40.97`），起始商户余额 `$1,284.10`。

```xml
@using AwA.Arc

<PaymentFlow Amount="42.50m"
             Fee="1.53m"
             InitialBalance="1284.10m"
             Currency="USD"
             HideSteps="false" />
```

```csharp
var flow = new PaymentFlow
{
    Amount = 128.50m,
    Fee = 3.98m,
    InitialBalance = 4820.00m,
    Currency = "EUR",
    MerchantName = "Atelier balance",
    DeclineEvery = 0,
    OnPaymentCompleted = (outcome, balance) =>
        Console.WriteLine($"{outcome}：当前余额 {balance:N2}"),
};
```

### 结构

1. **顶部四张授权节点卡片**：依次为 `Checkout`（刷卡/轻触支付）、`Stripe`（风险检查与网关转发）、`Mastercard`（卡组织路由）与 `Bank`（发卡行校验资金并冻结额度），沿顶部导线（`TopWireY = 58`）相连。
2. **顶部授权金额胶囊**：从 `Checkout → Bank` 平滑滑动，并在经过每张卡片时穿行于卡片下方同时刷新卡片状态；随后从右向左返回，带有 `✓ Approved`（翠绿色）或 `Declined`（危险红）标记重新点亮连线。
3. **底部结算轨道**：从 `Bank` 底部引出经 90° 圆角折线向左推进，途经 `Mastercard` 下方虚线路径点（`Cleared`）与 `Stripe` 下方费用路径点（`Fee $1.53`——金额胶囊从总额渐变过渡为扣除手续费后的 `NetAmount`），最终汇入 `Your balance`（`MerchantName`）。
4. **商户余额卡片**（`Your balance`）：在每笔获批结算抵达时，以等宽数字平滑滚动累加 `Balance`。
5. **底部双阶段进度行**（`HideSteps="true"` 时隐藏）：左侧跟踪 `Authorization`（按 `AuthorizationMs` 读秒，默认 `1.34s`），右侧跟踪 `Settlement`（`Next business day`）。

### 金额、币种、手续费与静态结算帧

- `Currency` 支持 ISO 货币代码（如 `USD`、`EUR`、`GBP`、`JPY`、`CNY`、`KRW`）或单字符货币符号；`JPY` 和 `KRW` 自动采用零位小数格式，其余币种保留两位小数（通过 `FormatAmount(decimal)` 输出）。
- `NetAmount` 自动计算为 `Math.Max(0m, Amount - Fee)`。
- 设置 `DeclineEvery > 0`（如 `4`）可演示周期性发卡行拒付：拒付循环会以危险色返回拒绝胶囊，跳过底部结算轨道且不增加 `Balance`；默认 `DeclineEvery = 0` 表示每次循环均批准并结算。

<Demo name="EUR settlement (reduced-motion still frame)" />

### 监听决策结果与播放控制

- 订阅 `OnPaymentCompleted`（`Action<PaymentOutcome, decimal>`）或 `PaymentCompleted`（`EventHandler<PaymentCompletedEventArgs>`），可在发卡行作出决定（`t >= 4.2s`）时获取结果与预期余额。
- `Step`（`0`–`5`，`StepCount = 6`）与 `OnStepChanged` / `StepChanged` 用于监听生命周期阶段变化；`Play()`、`Pause()`、`TogglePlay()`、`SetSpeed(double)` 与 `Restart()` 提供命令式控制。

### 减弱动效

在 `Reduced` 或 `Off` 动效模式下，`PaymentFlow` 会立即停止计时器，并停留在手续费刚扣除完毕后的结算静态帧（周期内 `t = 10.85s`），清晰展示进入 `Your balance` 的净金额与总结性说明文字。

### 组合与外壳属性

`PaymentFlow` 继承自 `Illustration`，支持 `Class`、`Rest`、`Ref`、`Labels`（`PaymentFlowLabels`）、`IsCaptionVisible`、`IsPlaybackButtonVisible` 与 `MotionLevelOverride`。

### 设计令牌

本组件引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **15 秒双轨周期**：去程授权在 `0.55s`–`4.15s` 沿顶部轨道推进，回程批准/拒绝胶囊在 `4.30s`–`6.55s` 返回，结算芯片在 `7.35s`–`12.1s` 沿底部轨道穿过清分与扣费节点，余额读数在 `11.85s`–`12.85s` 使用缓出曲线平滑滚动增加。
- **悬停阻尼减速**：指针悬停任一卡片时，通过临界阻尼弹簧（`omega = 9.0`）将播放速率放缓至 `0.35×`，并在卡片上方显示详情标签。
- **减弱 / 关闭动效**：立即冻结到扣费后结算静态帧（`IsPoster = true`），不保留活动定时器。

## 无障碍与键盘

- 根容器设置了 `role="region"`、`tabindex="0"`、`aria-label`（由 `Label` 控制）以及与 `CurrentCaption` 同步的 `aria-description`。
- 所有授权与结算状态不仅通过颜色区分，还配有明确的文本状态标签（`Approved` / `Declined`、`Cleared`、`Settled`）。
- **键盘交互**：

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 将焦点移入或移出插图容器。 |
| `Space` 或 `Enter` | 切换播放/暂停（`Play` / `Pause`）。 |
| `R` | 重置到第 `0` 步，并将 `Balance` 恢复为 `InitialBalance`。 |

## API 参考

`PaymentFlow` 的公开属性、事件与方法：

| 属性 / 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Amount` | `decimal` | `42.50` | 交易总金额（需大于 `0`）。 |
| `Fee` | `decimal` | `1.53` | 结算阶段扣除的处理手续费（`>= 0`）。 |
| `InitialBalance` | `decimal` | `1284.10` | 累计结算前的商户初始余额。 |
| `Currency` | `string` | `"USD"` | 用于 `FormatAmount` 格式化金额的 ISO 币种代码或符号。 |
| `MerchantName` | `string` | `"Your balance"` | 左下角商户收款卡片的标题文字。 |
| `CardLast4` | `string` | `"4242"` | 银行卡后四位数字。 |
| `AuthorizationMs` | `int` | `1340` | 底部进度行显示的授权延迟毫秒数（`100`–`9990` ms）。 |
| `DeclineEvery` | `int` | `0` | 大于 `0` 时每隔 N 笔拒绝一次；`0` 表示每轮均批准并结算。 |
| `HideSteps` | `bool` | `false` | 为 `true` 时隐藏底部的授权/结算进度条行。 |
| `Labels` | `PaymentFlowLabels` | `PaymentFlowLabels` | 节点名称、状态词与费率格式化的本地化配置。 |
| `AccentColor` | `Color?` | `主题强调色` | 可选强调色覆盖。 |
| `Title` / `Badge` / `Caption` | `string?` | `null` | 可选标题、徽标与静态说明文字覆盖。 |
| `Label` | `string?` | `DefaultAccessibleLabel` | 面向屏幕阅读器的 `aria-label` 描述。 |
| `CanvasWidth` / `CanvasHeight` | `float` | `560 / 220` | 请求的逻辑画布尺寸（舞台按 `880 × 282` 缩放，`HideSteps = true` 时高度为 `232`）。 |
| `DefaultPlaying` / `IsPlaying` / `Paused` | `bool / bool?` | `true / null / null` | 非受控默认播放状态及受控播放/暂停属性。 |
| `Speed` | `double` | `1` | 播放速度倍率（`0.25`–`4.0`）。 |
| `ShowControls` / `IsCaptionVisible` / `IsPlaybackButtonVisible` | `bool` | `true` | 控制说明行及控制条显示状态。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 实例级动效等级覆盖（`Full`、`Reduced`、`Off`）。 |
| `OnPaymentCompleted` | `Action<PaymentOutcome, decimal>?` | `null` | 发卡行作出决策时触发的回调，传入 `(outcome, projectedBalance)`。 |
| `PaymentCompleted` | `event EventHandler<PaymentCompletedEventArgs>?` | `—` | 发卡行作出决策时触发的标准事件。 |
| `IsPlayingChanged` | `Action<bool>?` | `null` | 播放状态切换时触发。 |
| `OnStepChanged` / `StepChanged` | `Action / event` | `null` | 当前阶段（`0`–`5`）变更时触发。 |
| `OnPaint` | `Action<DrawingContext, Rect, float, IllustrationPalette>?` | `null` | 基类 `Illustration` 自定义绘制回调。 |
| `Class` / `Rest` | `string? / AttributeDictionary?` | `null` | 额外工具类与透传属性字典。 |
| `NetAmount` | `decimal` | `只读` | 单笔获批付款扣除手续费后的净收入（`Math.Max(0m, Amount - Fee)`）。 |
| `Balance` | `decimal` | `只读` | 当前累计商户余额。 |
| `PaymentCount` | `int` | `只读` | 自启动或重置以来已完成的付款决策次数。 |
| `Step` / `StepCount` | `int` | `0 / 6` | 当前阶段索引（`0`–`5`）与总阶段数（`6`）。 |
| `CurrentCaption` | `string` | `只读` | 当前显示的说明文案。 |
| `CurrentlyPlaying` / `IsAnimating` / `IsPoster` | `bool` | `只读` | 播放状态、定时器状态与静态海报模式标记。 |
| `HoveredNodeId` | `string?` | `只读` | 当前悬停卡片标识（`"checkout"`、`"processor"`、`"network"`、`"issuer"`、`"merchant"`），未悬停为 `null`。 |
| `PacketCount` / `SceneNodeCount` / `BuildCount` / `PaintCount` | `int` | `只读` | 活跃数据包数与构建/绘制诊断计数。 |
| `FormatAmount(decimal)` | `string` | `—` | 使用当前 `Currency` 格式化任意金额。 |

## 配套类型

### `PaymentOutcome` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Approved` | `0` | 发卡行批准授权，资金随后沿底部轨道结算至 `Your balance`。 |
| `Declined` | `1` | 发卡行拒绝授权，返回失败胶囊并跳过底部结算阶段。 |

### `PaymentCompletedEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Approved` | `bool` | `—` | 发卡行是否批准该笔付款。 |
| `Amount` | `decimal` | `—` | 作出决策时的交易总金额 `Amount`。 |

### `PaymentFlowLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Terminal` / `TerminalMeta` / `TerminalHover` | `string` | `"Checkout"` / `"Tap to pay"` / `"A card or phone..."` | 结账终端卡片的标题、初始状态与悬停说明。 |
| `Processor` / `ProcessorMeta` / `ProcessorHover` | `string` | `"Stripe"` / `"Processor"` / `"Checks risk..."` | 支付处理商卡片的标题、初始状态与悬停说明。 |
| `Network` / `NetworkMeta` / `NetworkHover` | `string` | `"Mastercard"` / `"Card network"` / `"Routes it to the bank..."` | 卡组织网络卡片的标题、初始状态与悬停说明。 |
| `Issuer` / `IssuerMeta` / `IssuerHover` | `string` | `"Bank"` / `"Card issuer"` / `"Checks the balance..."` | 发卡行卡片的标题、初始状态与悬停说明。 |
| `Merchant` / `MerchantHover` | `string` | `"Your balance"` / `"Receives the payout..."` | 商户余额卡片的标题与悬停说明。 |
| `Authorizing` / `CheckingRisk` / `RiskChecked` / `RoutedToBank` / `FundsHeld` | `string` | `"Authorizing"` … `"Funds held"` | 授权去程中各卡片显示的实时状态文案。 |
| `Approved` / `Declined` / `Cleared` / `Settled` | `string` | `"Approved"` … `"Settled"` | 授权结果与结算路径节点的状态文案。 |
| `AuthorizationPhase` / `SettlementPhase` / `SettlementTime` | `string` | `"Authorization"` / `"Settlement"` / `"Next business day"` | 底部双阶段进度行标签。 |
| `FeeText` | `Func<string, string>` | `fee => $"Fee {fee}"` | 手续费路径点标签格式化回调（接收已格式化的手续费字符串）。 |
| `Summary` | `string` | `"Approved in about a second..."` | 减弱动效模式下显示的汇总说明文案。 |

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整双轨胶囊流动、扣费渐变与余额滚动累加动画。 |
| `Reduced` | `1` | 减弱动效：停留在扣费后静态结算帧，不启动帧定时器。 |
| `Off` | `2` | 关闭动效：立即展示静态结算快照。 |

## 相关组件

- [插图宿主](/arc/illustration)：用于自定义 Arc 动态架构图的可复用保留模式 `DrawingSurface` 宿主。
- [数据流](/arc/data-flow)：事件源沿曲线发出空心圆点进入 Transform 核心并扇出到目标端。
- [多区域故障转移](/arc/multi-region-failover)：带 6 实例区域平台、抛物线请求弧线、健康检查与 6 步进度条的 2.5D 等距全局负载均衡演示。
- [向量搜索](/arc/vector-search)：倾斜 2.5D 嵌入空间平面、主题聚类、图索引跳转与 Top-K 检索排行演示。

## 源码

- `src/AwA.Arc.Extras/Illustrations/PaymentFlow.cs`
- NuGet 包：`AwAUI.Arc`
