---
title: "行情交易终端"
summary: "带可缩放与平移 K 线图、带迷你走势线与实时闪烁报价的自选股列表，以及支持市价单与限价单和挂单队列的完整交易工作台。"
---

<Demo name="Market terminal" />

## 何时使用

`MarketTerminal` 是一个面向单只标的行情分析与下单交易的整页 Kestrel 券商终端，集成了可交互 OHLC K 线图、可切换与重排的自选股侧边栏、带购买力与持仓校验的市价/限价买卖下单票，以及完整的账户资产页（`Trade`、`Positions`、`Orders`、`Activity`）。实时行情跳动会同步驱动头部报价、自选列表、图表现价蜡烛、均线及预估成交金额，且全程不触发根组件重建。

- **零售券商与投资工作台**：在 13 只内置股票（如 `NVDA`、`AAPL`、`MSFT`、`TSLA` 等）间切换，查看日内或跨月 K 线，并基于账户购买力与持仓提交市价或限价单。
- **模拟盘与金融教学产品**：在本地离线仿真中完整演示 `Individual` / `Roth IRA` 账户切换、限价挂单撮合、持仓明细与税务批次（Tax lots）抽屉以及订单/流水筛选。
- **行情研究看板**：通过鼠标或键盘十字光标逐根检查 OHLCV 数据，叠加 20/50 周期均线，并在 `1D`、`5D`、`1M`、`6M`、`1Y` 周期之间平滑缩放与平移。

## 何时不用

- **买卖盘口深度（Order Book / Level-2）**：本界面每个代码仅追踪单条实时成交价，不展示多档挂单深度。
- **业务或产品指标监控**：访客数、注册数、跳出率等无开高低收概念的指标请使用 [Metrics dashboard](/arc/metrics-dashboard)、[Line chart](/arc/line-chart) 或 [Bar chart](/arc/bar-chart)。
- **多只标的并排微型走势网格**：建议在 [Table](/arc/table) 或 [Data grid](/arc/data-grid) 单元格内组合 [Sparkline](/arc/sparkline)。

## 用法

安装 `AwAUI.Arc.Blocks.Screens`，并在应用启动时注册 Arc 主题令牌与 Workspace 屏幕控件样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensWorkspaceControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<MarketTerminal Title="Kestrel Terminal"
                DefaultTicker="NVDA"
                DefaultRange="6M"
                DefaultPage="trade" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var terminal = new MarketTerminal
{
    Title = "Equities Desk",
    DefaultTicker = "AAPL",
    DefaultRange = "1M",
    DefaultPage = "trade",
    OnReady = t =>
    {
        t.SelectAccount("roth");
        t.ToggleMovingAverage("ma50");
    },
};
```

### 结构与状态

1. **工作区侧边栏与账户切换**：支持在 `Individual` 与 `Roth IRA` 账户之间切换，导航 `Trade`、`Positions`、`Orders` 与 `Activity` 页面，并管理 `Tech leaders`、`Momentum`、`Dividend income` 或自定义自选股列表（含迷你走势线、涨跌幅与拖拽/上移下移重排）。
2. **顶部导航与行情头**：展示代码、品牌矢量标志、交易所、实时报价、日内涨跌、开盘/最高/最低/成交量读数、自选收藏星标以及 `Live` 实时行情暂停/恢复开关。
3. **图表工具栏与 `DrawingSurface` 画布**：支持切换 `1D`/`5D`/`1M`/`6M`/`1Y` 周期、开关 `MA 20` 与 `MA 50` 均线、缩放与视图重置。画布将静态网格与蜡烛/成交量图层缓存于 `DisplayList` 中，移动十字光标时零循环重绘。
4. **下单票与右侧栏**：支持 `Buy`/`Sell`、`Market`/`Limit` 模式切换，实时校验 `ActiveBuyingPower` 与可用股数，在图表中绘制限价参考虚线，并在下方展示当前活动委托队列。
5. **持仓与账户流水视图**：`Positions` 提供可排序持仓表与占比条，点击行可滑出持仓详情抽屉（含税务批次明细）；`Orders` 与 `Activity` 提供分段筛选器。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 图表缩放、平移以及实时报价拉动最新 K 线时，视口与价格刻度通过指数平滑（`SmoothTauSec = 0.085` 秒）在 60fps 帧循环中逼近目标，切换标的后平滑淡入。
- 遵循 `ArcThemeManager.MotionLevel`（或组件 `MotionLevel`）：**Full** 启用平滑缩放平移与价格过渡，**Reduced** 取消惯性滑移改为直接切换，**Off** 立即应用所有更改。

## 无障碍与键盘

- **角色与实时播报**：K 线画布具备 `Role.Image` 与代码语义标签（例如 `"NVDA interactive market chart"`），导航标签使用 `aria-current`，切换按钮使用 `aria-pressed`，切页、切账户与下单反馈通过 `role="status"`、`aria-live="polite"` 实时播报。
- **非纯色区分**：涨跌数值始终附带正负号或方向标识，订单状态（`Working`、`Filled`、`Canceled`）使用明确文本标签呈现。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | 将图表十字光标向左或向右移动 1 根 K 线（配合 `Shift` 步进 10 根）。 |
| `Home` / `End` | 跳至第一根或最新一根可见 K 线。 |
| `+` / `-` | 以当前视口为基准放大（`0.8×`）或缩小（`1.25×`）图表。 |
| `0` | 重置图表缩放比例与平移偏移。 |
| `Escape` | 清除当前的图表十字光标检视状态。 |

## API 参考

`MarketTerminal` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Market terminal"` | 主标题及工作区根标签。 |
| `DefaultTicker` | `string` | `"NVDA"` | 初始挂载时选中的股票代码。 |
| `DefaultRange` | `string` | `"6M"` | 初始图表时间范围（`"1D"`、`"5D"`、`"1M"`、`"6M"` 或 `"1Y"`）。 |
| `DefaultPage` | `string` | `"trade"` | 初始导航页面（`"trade"`、`"positions"`、`"orders"` 或 `"activity"`）。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的局部动效强度覆盖。 |
| `OnReady` | `Action<MarketTerminal>?` | `null` | 组件挂载完成后触发一次，用于编程控制或测试检查。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配特性集合。 |
| `ActiveAccountId` | `string` | `not extracted` | 只读当前激活的账户 ID（`"individual"` 或 `"roth"`）。 |
| `ActiveBarCount` | `int` | `not extracted` | 只读当前时间范围内的 OHLC K 线柱数量。 |
| `ActiveBuyingPower` | `double` | `not extracted` | 只读当前账户的可用购买力余额。 |
| `ActiveHoldingCount` | `int` | `not extracted` | 只读当前账户的持仓标的数量。 |
| `ActiveOrderCount` | `int` | `not extracted` | 只读当前账户下的订单总数。 |
| `ActivePage` | `string` | `not extracted` | 只读当前所在导航页 ID。 |
| `ActivePrice` | `double` | `not extracted` | 只读 `ActiveTicker` 的当前实时成交价。 |
| `ActiveRangeId` | `string` | `not extracted` | 只读当前图表周期 ID（`"1D"`–`"1Y"`）。 |
| `ActiveTicker` | `string` | `not extracted` | 只读当前正在看图与下单的股票代码。 |
| `ActiveWatchlistId` | `string` | `not extracted` | 只读当前激活的自选股分组 ID（`"tech"`、`"momentum"`、`"income"` 或自定义）。 |
| `InspectedPositionTicker` | `string?` | `not extracted` | 只读持仓详情抽屉中正在查看的代码，未打开时为 `null`。 |
| `IsLivePaused` | `bool` | `not extracted` | 只读标志，指示实时行情推演是否已暂停。 |
| `IsSignedOut` | `bool` | `not extracted` | 只读标志，指示是否处于退出登录遮罩状态。 |
| `OrderShares` | `int` | `not extracted` | 只读下单票中输入的目标股数。 |
| `OrderSide` | `string` | `not extracted` | 只读当前下单方向（`"buy"` 或 `"sell"`）。 |
| `OrderType` | `string` | `not extracted` | 只读当前委托类型（`"market"` 或 `"limit"`）。 |
| `ShowMa20` | `bool` | `not extracted` | 只读 20 周期均线叠加显示状态。 |
| `ShowMa50` | `bool` | `not extracted` | 只读 50 周期均线叠加显示状态。 |
| `VisibleSpan` | `double` | `not extracted` | 只读当前图表中可见的目标 K 线跨度。 |
| `WorkingOrderCount` | `int` | `not extracted` | 只读当前账户下挂单等待成交的委托数量。 |

## 配套类型

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理效果与平滑过渡动画。 |
| `Reduced` | `1` | 减弱动效：仅保留快速淡入淡出，取消缩放与拉伸弹簧。 |
| `Off` | `2` | 关闭所有动效，状态变更立即生效。 |

## 相关组件

- [Metrics dashboard](/arc/metrics-dashboard)：带样条面积图与多维度下钻的分析仪表盘。
- [Budget variance](/arc/budget-variance)：用于预算与实际支出对比的财务分析区块。
- [Sparkline](/arc/sparkline)：适合嵌入表格或自选行中的紧凑趋势微图。
- [Line chart](/arc/line-chart)：适用于非 K 线业务时间序列的多系列折线图。

## 源码

- `src/AwA.Arc.Blocks.Screens.Workspace/Screens/Dashboards/MarketTerminal.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Screens`
