---
title: "充电会话"
summary: "实时充电状态卡片：能量包从拉丝金属充电桩沿线缆流入横向电池包，电量向可拖动的充电上限填充，同时实时更新功率、已充电量、剩余时间与费用。"
---

<Demo name="ChargeSession" />

## 何时使用

`ChargeSession` 实时展示一次完整的充电会话。一台拉丝金属充电桩通过 S 形线缆连接横向电池包，能量包从充电桩出发沿线缆穿过电芯落在填充前沿，每次抵达时前沿线微微亮起。电池电量向着可沿电池包或下方功率曲线拖动的充电上限持续增长，同时实时圆点沿渐降功率曲线移动，功率、已充电量、距上限时间与费用逐帧更新。

- **电动车与车队管理应用**：需要向驾驶员或调度员展示实时会话并允许调节目标充电上限。
- **运营监控台**：集中查看单个充电位或车辆的实时功率、已充电量、预计耗时与累计费用。
- **产品宣传页与落地页**：直观展示充电网络如何呈现降功率曲线、剩余时间与本地化计费。
- **任意可充电设备场景**（笔记本扩展坞、电动滑板车车位、便携储能站）：具备起始电量、目标上限与电价的会话展示。

## 何时不用

- **仅展示静态配额或单一百分比**：请使用 [进度条](/arc/progress) 或 [用量仪表](/arc/usage-meter)。
- **仅展示无会话过程模拟的单次实时读数**：请使用 [仪表盘](/arc/gauge) 或 [指标卡](/arc/metric-card)。
- **同时对比大量充电桩或车辆**：请使用 [表格](/arc/table)；每张 `ChargeSession` 卡片都会独立运行模拟循环。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与特殊动效控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

在默认配置下，卡片模拟一台快充桩（`"Bay 6 rapid point"`，`82` kWh 电池包，`180` kW 峰值功率），以 `$0.39/kWh` 从 `28%` 充向 `80%`。可通过 `Capacity`（或 `CapacityKwh`）、`MaxPower`（或 `MaxPowerKw`）、`StartCharge`、`Limit`、`Rate`（或 `RatePerKwh`）、`Currency` 与 `Locale` 定制参数。`LimitChanged` 会在拖动或按键结束稳定 `350 ms` 后触发，避免高频请求后端。

### 声明式 `.awaui`

```xml
@using AwA.Arc.Special

<ChargeSession Title="Bay 12, depot charger"
               Location="North yard, 350 kW"
               Capacity="98"
               MaxPower="350"
               StartCharge="22"
               Limit="85"
               Rate="0.38m"
               Currency="EUR"
               Locale="de-DE" />
```

### 编程式 C#

```csharp
using AwA.Arc.Special;

var sessionCard = new ChargeSession
{
    Title = "Bay 12, depot charger",
    Location = "North yard, 350 kW",
    Capacity = 98,
    MaxPower = 350,
    StartCharge = 22,
    Limit = 85,
    Rate = 0.38m,
    Currency = "EUR",
    Locale = "de-DE",
    LimitChanged = e => api.SetChargeLimit("bay-12", e.Limit),
    StateChanged = e =>
    {
        if (e.State == ChargeSessionState.Stopped)
        {
            api.StopSession("bay-12", e.Detail.EnergyAdded, e.Detail.Cost);
        }
    },
};
```

### 结构与状态

1. **页眉**：左侧为 `Title` 与可选 `Location`；右侧以大号等宽数字显示当前电量 `Charge`，下方配状态图标与状态文案。
2. **场景图**：带状态 LED 的充电桩、发光 S 形线缆、插头及 10 格电池包（含电量填充、上限超出着色区与流动能量包）。
3. **上限手柄**：带 `64 × 44` 触控热区的胶囊滑块与细杆，沿电池包对齐。
4. **功率曲线**：功率随电量（`0%..100%`）变化曲线，含满功率/半功率参考线、已充区域着色、实时圆点与虚线上限线。
5. **遥测数据格**：`2 × 2` 等宽数字网格（功率、已充电量、距上限时间、费用）。
6. **页脚**：操作提示与固定宽度的交叉淡变操作按钮（Stop charging / Resume charging / Start new session）。

| 状态 | 页眉 | 时间数据格 | 按钮 | 能量流 |
| --- | --- | --- | --- | --- |
| `Charging` | 强调色闪电 + `"Charging"` | 满功率估算分钟数（`"23 min"`、`"1 h 05 min"`、`"Under 1 min"`） | 描边按钮，Stop charging | 能量包流动，LED 与线芯发光 |
| `Stopped` | 方块 + `"Stopped"` | `"Paused"` | 实心按钮，Resume charging | 功率约 1 秒内回落，在途能量包落位，实时点降至基线 |
| `Complete` | 满电图标 + `"Limit reached"` | `"Done"` | 实心按钮，Start new session | 与停止态一致，电量保持在 `Limit` |

### 调节上限与控制模拟

在电池包或功率曲线任意位置按下即可跳转并 1:1 拖动上限（范围 `MinLimit..100%`，默认最小 `50%`）。充电期间把上限拉低至当前电量或以下会立即完成会话；完成后将上限拉高到当前电量之上会恢复充电；停止状态下拖动仅更新上限而保持停止。

卡片内部运行时间模拟（`Speed = 1` 时屏幕 1 秒对应 40 秒实际充电）：可将 `Speed` 设为 `0` 保持电量不动而仅让能量包流动，用 `IsPaused` 冻结当前帧，或调整 `TaperAt` 与自定义 `PowerCurve`（`Func<double, double>?`）。通过 `OnReady` 可在代码中调用 `Stop()`、`Resume()`、`StartNewSession()` 和 `SetLimit(double)`。

### 最佳实践

- 如实填写 `Capacity`、`MaxPower` 与 `TaperAt`，因为 `MinutesToLimit`、`EnergyAdded` 和 `Cost` 均基于它们积分计算。
- 使用防抖 350 ms 后的 `LimitChanged` 同步后端，不要在拖动过程中逐帧提交接口。
- 仅在匹配品牌能源色调时覆盖 `AccentColor`，保持浅色与深色令牌下的清晰对比度。

## 动效

- 由单一 `UIClock` 帧循环驱动模拟进度、沿线缆弧长行进的能量包、功率可用度爬升/回落（`0.38 s` 上升、`0.24 s` 回落）、手柄按住缩放（`1.08` 弹簧）以及按钮文案 `160 ms` 交叉淡变，全程零 DOM 重建。
- 满功率下约每 0.22 s 从充电桩发出一个能量包，接近填充前沿时减速并在抵达时点亮前沿线约 0.5 s。
- 遵循 `ArcThemeManager.MotionLevel`（或 `MotionLevel`）：**Full** 运行完整模拟、能量包流动与弹簧交互；**Reduced** 暂停模拟推进，将能量包均匀排列在路径上并在充电时以 `1.8 s` 周期呼吸透明度；**Off** 静态排列能量包且不呼吸。

## 无障碍与键盘

- 根节点暴露 `role="group"`，以 `AccessibleLabel ?? Title` 命名。
- 上限手柄暴露 `role="slider"`，同步 `aria-valuemin`（`MinLimit`）、`aria-valuemax`（`100`）、`aria-valuenow` 与 `aria-valuetext`（如 `"Charge limit 80%, about 23 minutes to go"`）。
- 状态切换与上限稳定后会在内部礼貌型通知列表（`Announcements`）记录播报文本；场景图与曲线画布标记为 `aria-hidden="true"`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在上限滑块与页脚操作按钮之间切换焦点。 |
| 滑块上的 `ArrowLeft` / `ArrowDown` | 将 `Limit` 降低 `1%`。 |
| 滑块上的 `ArrowRight` / `ArrowUp` | 将 `Limit` 提高 `1%`。 |
| `PageDown` / `PageUp`（或 `Shift` + 方向键） | 将 `Limit` 降低或提高 `10%`。 |
| `Home` / `End` | 将 `Limit` 设为 `MinLimit` 或 `100%`。 |
| 操作按钮上的 `Enter` / `Space` | 停止、恢复或开始新会话。 |

## 响应式与性能说明

- 根据卡片自身宽度（`Width` 或实测容器宽度）自动应用响应式断点：`>= 640 px` 为曲线与数据格并排，`640 px` 以下上下堆叠，`<= 420 px` 进入紧凑布局（`16 px` 内边距、按钮通栏）。
- 所有图形均通过 `DrawingSurface` 的 `InvalidatePaint()` 增量重绘，无每帧 DOM 重建。

## API 参考

`ChargeSession` 的公开属性、回调、方法与只读状态：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Bay 6 rapid point"` | 充电桩或设备名称，显示为卡片标题。 |
| `Location` | `string` | `"Lantern Quay depot, 180 kW"` | 标题下方的副标题；为空时隐藏。 |
| `AccessibleLabel` | `string?` | `null` | 卡片的无障碍名称；为 `null` 时使用 `Title`。 |
| `Capacity` | `double?` | `null` | 可用电池容量（kWh，设置时覆盖 `CapacityKwh`）。 |
| `CapacityKwh` | `double` | `82` | `Capacity` 未设置时的可用电池容量（kWh）。 |
| `MaxPower` | `double?` | `null` | 峰值充电功率（kW，设置时覆盖 `MaxPowerKw`）。 |
| `MaxPowerKw` | `double` | `180` | `MaxPower` 未设置时的峰值充电功率（kW）。 |
| `StartCharge` | `double` | `28` | 会话初始电量（%）以及 `StartNewSession()` 的重置起点。 |
| `Limit` | `double` | `80` | 目标充电上限百分比（`MinLimit..100`）。 |
| `MinLimit` | `double` | `50` | 允许设置的最低充电上限百分比。 |
| `TaperAt` | `double` | `55` | 功率开始向满电收窄的电量百分比阈值。 |
| `Rate` | `decimal?` | `null` | 每度电单价（设置时覆盖 `RatePerKwh`）。 |
| `RatePerKwh` | `decimal` | `0.39` | `Rate` 未设置时的每度电单价。 |
| `Currency` | `string` | `"USD"` | 用于格式化费用的 ISO 4217 货币代码。 |
| `CurrencySymbol` | `string` | `"$"` | 当设为非 `"$"` 且 `Currency` 为 `"USD"` 时的兼容货币符号覆盖。 |
| `Locale` | `string` | `"en-US"` | 数字与货币格式化区域设置（如 `"de-DE"`）。 |
| `Speed` | `double` | `1` | 模拟时间倍率（`1` 为 40 倍速；`0` 保持电量静止仅流动能量包）。 |
| `IsPaused` | `bool` | `false` | 冻结当前帧的模拟与能量流；上限手柄与操作按钮仍可用。 |
| `AccentColor` | `Color?` | `null` | 能量包、填充、LED、线缆与曲线的可选强调色；`null` 使用主题强调色。 |
| `PowerCurve` | `Func<double, double>?` | `null` | 自定义充电功率曲线，将电量比例（`0..1`）映射为功率比例（`0..1`）。 |
| `Labels` | `ChargeSessionLabels` | `ChargeSessionLabels` | 本地化文案与数字格式化函数集合。 |
| `Width` | `double?` | `null` | 可选固定卡片宽度（逻辑像素，如 `520` 堆叠或 `340` 紧凑）。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的实例级动效等级覆盖；`null` 时跟随 `ArcThemeManager`。 |
| `StateChanged` | `Action<ChargeSessionStateChangedEventArgs>?` | `null` | 停止、恢复、完成或开启新会话时触发，附带 `Detail` 快照。 |
| `OnStateChanged` | `Action<ChargeSessionState>?` | `null` | 简写状态回调，仅传入新的 `ChargeSessionState`。 |
| `LimitChanged` | `Action<ChargeSessionLimitChangedEventArgs>?` | `null` | 上限变更稳定 350 ms 后触发。 |
| `OnLimitChanged` | `Action<double>?` | `null` | 简写回调，传入稳定后的上限百分比。 |
| `OnReady` | `Action<ChargeSession>?` | `null` | 组件挂载时触发，便于调用 `Stop()`、`Resume()`、`StartNewSession()` 或 `SetLimit()`。 |
| `Class` | `string?` | `null` | 合并到根节点上的 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的其余未匹配属性。 |
| `State` | `ChargeSessionState` | `Charging` | 只读当前会话状态。 |
| `Charge` | `double` | `28` | 只读当前电量百分比（保留一位小数）。 |
| `Power` | `double` | `0` | 只读当前充电功率（整数 kW）。 |
| `EnergyAdded` | `double` | `0` | 只读本次会话已充电量（kWh，保留一位小数）。 |
| `Cost` | `decimal` | `0` | 只读当前累计费用（按币种精度舍入）。 |
| `MinutesToLimit` | `double?` | `—` | 只读距离 `Limit` 所需估算分钟数；停止或完成时为 `null`。 |
| `CurrentLimit` | `double` | `80` | 只读当前模拟模型生效的充电上限。 |

## 配套类型

### `ChargeSessionState`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Charging` | `0` | 充电中；能量包流动，功率沿曲线输出。 |
| `Stopped` | `1` | 已停止；功率回落，等待调用 `Resume()`。 |
| `Complete` | `2` | 已达充电上限；保持在 `Limit` 直到调高上限或开启新会话。 |
| `Tapering` | `3` | 历史兼容枚举成员（实时状态机不再产出）。 |
| `Paused` | `4` | 历史兼容枚举成员（等价于 `Stopped`）。 |

### `ChargeSessionDetail`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Charge` | `double` | `—` | 状态切换瞬间的电量百分比。 |
| `EnergyAdded` | `double` | `—` | 状态切换瞬间的已充电量（kWh）。 |
| `Cost` | `decimal` | `—` | 状态切换瞬间的累计费用。 |
| `Limit` | `double` | `—` | 状态切换瞬间的生效上限（%）。 |

### `ChargeSessionStateChangedEventArgs`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `State` | `ChargeSessionState` | `—` | 迁移后的新状态。 |
| `PreviousState` | `ChargeSessionState` | `—` | 迁移前的旧状态。 |
| `IsNewSession` | `bool` | `—` | 是否由 `StartNewSession()` 重置电量至 `StartCharge` 并清零能量与费用。 |
| `Detail` | `ChargeSessionDetail` | `—` | 状态迁移瞬间的遥测数据快照。 |

### `ChargeSessionLimitChangedEventArgs`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Limit` | `double` | `—` | 稳定后的充电上限百分比。 |

### `ChargeSessionLabels`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Charging` | `string` | `"Charging"` | 充电中页眉状态文案。 |
| `Stopped` | `string` | `"Stopped"` | 已停止页眉状态文案。 |
| `Complete` | `string` | `"Limit reached"` | 达到上限时页眉状态文案。 |
| `Stop` | `string` | `"Stop charging"` | 充电中操作按钮文案。 |
| `Resume` | `string` | `"Resume charging"` | 已停止时操作按钮文案。 |
| `NewSession` | `string` | `"Start new session"` | 完成后操作按钮文案。 |
| `CurveTitle` | `string` | `"Charge curve"` | 功率曲线区域标题。 |
| `CurveReading` | `Func<string, string, string>` | `"{0} at {1}"` | 格式化功率与电量读数（如 `"150 kW at 40%"`）。 |
| `Percent` | `Func<string, string>` | `"{0}%"` | 格式化百分比文本。 |
| `Power` | `Func<string, string>` | `"{0} kW"` | 格式化功率文本。 |
| `Energy` | `Func<string, string>` | `"{0} kWh"` | 格式化能量文本。 |
| `PowerStat` | `string` | `"Power"` | 功率数据格名称。 |
| `EnergyStat` | `string` | `"Energy added"` | 已充电量数据格名称。 |
| `TimeStat` | `Func<string, string>` | `"Time to {0}"` | 距上限时间数据格名称（如 `"Time to 80%"`）。 |
| `CostStat` | `string` | `"Cost"` | 费用数据格名称。 |
| `TimePaused` | `string` | `"Paused"` | 已停止时的时间数据格值。 |
| `TimeDone` | `string` | `"Done"` | 达到上限时的时间数据格值。 |
| `Time` | `Func<double, string>` | `—` | 格式化充电中剩余分钟数（如 `"Under 1 min"`、`"23 min"`、`"1 h 05 min"`）。 |
| `Remaining` | `Func<double, string>` | `—` | 为 `aria-valuetext` 与播报格式化剩余时间描述。 |
| `Hint` | `string` | `—` | 页脚操作提示，说明如何拖动调节上限。 |

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整模拟进度推进、能量包流动与弹簧交互动效。 |
| `Reduced` | `1` | 减弱动效：保持数值静止，充电时静态能量包周期呼吸透明度。 |
| `Off` | `2` | 关闭动效，静态展示能量包且不呼吸。 |

## 相关组件

- [进度条](/arc/progress)：用于静态百分比或已知完成比例的线性进度条。
- [仪表盘](/arc/gauge)：用于单一瞬时功率或利用率的径向仪表。
- [用量仪表](/arc/usage-meter)：用于不带实时会话模拟的资源配额消耗条。
- [点阵加载器](/arc/dot-matrix-loader)：支持不确定等待与确定进度填充的动画点阵加载器。

## 源码

- `src/AwA.Arc.Special.Motion/Loaders/ChargeSession.cs`
- NuGet 包：`AwAUI.Arc.Special`
