---
title: "升级提示卡"
summary: "固定高度的上下文升级提示卡片：内置用量进度条、支持月付/年付切换的滚动价格里程表、三项核心解锁权益以及异步 UpgradeHandler 结账流。"
---

<Demo name="Interactive Playground" />

## 何时使用

`UpgradePrompt` 在 AI 产品中用户触及套餐配额或功能上限的瞬间触发。卡片在最大宽度 `440 px` 的固定高度重叠网格内平滑切换状态，周围布局绝不抖动：顶部通过裁剪胶囊条展示当前配额占用，中部提供带“按月 / 按年（自动计算省幅徽章）”切换的滚动等宽价格数字表，下方列出三项具体解锁权益，并通过 **Maybe later** 平滑退入克制的 `Reminder` 重置提醒。

- **AI 操作被额度拦截时**：当点数、生成次数或席位耗尽时，放在锚定对话框、弹出层或直接替换被拦截的结果区域。
- **单一目标档位付费墙**：明确主推下一级订阅方案，同时提供按月与按年计费对比及年付优惠提示。
- **克制且尊重用户的转化引导**：点击 **Maybe later** 后转为安静的重置日期提醒并保留 **See Pro again** 返回入口，不重复弹窗打扰。

## 何时不用

- **多档位套餐横向对比**：需要同时对比三个以上方案时，请使用 [Plan comparison](/arc/plan-comparison)。
- **不升级套餐、仅充值预付点数**：请使用 [Credit topup](/arc/credit-topup)。
- **账单设置页的纯被动用量展示**：请使用 [Usage meter](/arc/usage-meter) 或 [Progress](/arc/progress)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与增长类控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialGrowthControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

未传入 `Plan` 时，`UpgradePrompt` 默认展示内置 Pro 方案（`$24/月` 或按年付费 `$19/月`，含 `2,000` AI 点数）。显式将 `Plan` 设为 `null` 可展示 `"No plan to offer"` 空状态，也可以在 `.awaui` 中配置当前用量与重置日期：

```xml
@using AwA.Arc.Special.Ai

<UpgradePrompt
    Used="480"
    Limit="500"
    Unit="AI credits"
    ResetsOn="Nov 1"
    Interval="UpgradePromptInterval.Yearly" />
```

### C# 代码与异步升级接入

传入自定义 `UpgradePromptPlan` 并接入异步 `UpgradeHandler`。升级成功后自动进入 `UpgradePromptState.Success`，进度条以成功绿色落位到新套餐上限并展示 `Limits`；抛出异常则进入 `Error` 状态并在预留计费说明槽位显示 **Try again**：

```csharp
using AwA.Arc.Special.Ai;

var prompt = new UpgradePrompt
{
    Used = 50,
    Limit = 50,
    Unit = "AI credits",
    ResetsOn = "Nov 1",
    Plan = new UpgradePromptPlan(
        Name: "Pro",
        MonthlyPrice: 20m,
        YearlyPrice: 16m,
        NewLimit: 2000,
        Features:
        [
            new("f-1", "2,000 AI credits every month", ArcIcons.Zap),
            new("f-2", "Frontier reasoning models", ArcIcons.Sparkles),
            new("f-3", "Priority execution queue", ArcIcons.Gauge),
        ],
        CurrencySymbol: "$",
        Limits:
        [
            new("AI credits", "2,000 / month"),
            new("Reasoning models", "Frontier"),
            new("Queue", "Priority"),
        ]),
    KeepSuccessOnContinue = true,
    UpgradeHandler = async (selection, ct) =>
    {
        await billingApi.UpgradeAsync(selection.Plan.Name, selection.Interval, ct);
    },
    OnUpgraded = selection => workspace.RefreshPlan(),
    OnDismiss = () => nudges.Snooze("upgrade"),
    OnContinue = () => dialog.CloseAndRetryBlockedAction(),
};
```

## 示例

### 异步 UpgradeHandler 与错误恢复

打开模拟支付失败开关，可观察到 `Danger` 色 `CircleAlert` 错误提示原地出现在预留的计费说明槽位中而不引起卡片高度跳动，同时保持 **Try again** 按钮焦点不丢失，重试后平滑完成升级。

<Demo name="Async UpgradeHandler & Error Recovery" />

## 结构与状态

1. **头部区**：保留式 `36 px` 浅底徽章（`Offer` 态为闪电、`Success` 态为对勾、`Reminder` 态为时钟）、`18/24 px` 半粗标题与两行 `14/20 px` 说明文本原地交叉淡化。
2. **用量进度条**：基于 `FillSpring (0.5 s, bounce 0)` 驱动的裁剪式 `8 px` 胶囊进度条（圆角端永不拉伸），配合用量数字（`"480 / 500"`）、语义图标状态（`"20 AI credits left"` 或 `"Limit reached"`）以及重置日期/新套餐上限。
3. **价格与计费周期切换**：等宽数字 `PriceRoll` 垂直滚轮里程表（`0.28 s` 弹簧）搭配滑动 **Monthly / Yearly** 切换器与自动 `"Save N%"` 徽章，下方预留计费说明或错误提示槽位。
4. **解锁权益 / 新额度 / 提醒主体**：在同一 CSS 网格单元内重叠切换三项 `UpgradePromptFeature` 解锁列表（`Offer`）、三项 `UpgradePromptLimit` 新额度列表（`Success`）与重置日期提醒（`Reminder`），确保整体卡片高度始终恒定。
5. **页脚操作栏**：依次呈现 **Maybe later** + **Upgrade**（`Offer`）、加载中旋转圈（`Processing`）、**Try again**（`Error`）、**Continue**（`Success`）以及 **See Pro again**（`Reminder`）。

### 五种生命周期状态

| 状态 | 主体与用量条 | 页脚按钮 |
| --- | --- | --- |
| `Offer` | 当前用量条、滚动价格 + 周期切换以及 3 项解锁权益 | **Maybe later**、**Upgrade to Pro** |
| `Processing` | 计费切换锁定禁用；计费说明槽保持不变 | **Maybe later**（禁用）、带旋转圈的 **Upgrading…** |
| `Error` | 在预留计费说明槽显示 Danger 错误消息 | **Maybe later**、**Try again** |
| `Success` | 用量条以成功绿色落至 `Plan.NewLimit`；展示新的 `Limits` | **Continue** |
| `Reminder` | 安静提示配额将于 `ResetsOn` 重置 | **See Pro again** |

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。回调均采用标准 C# 委托（`Action`、`Action<T>`）。

### 设计令牌

本组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

所有动画运行在单个 `UIClock` 循环上，空闲时零计时器、零逐帧 DOM 重建，并遵循 `ArcThemeManager.MotionLevel`（或 `MotionLevelOverride`）：

| 变化 | 完整 (`Full`) | 减弱 (`Reduced`) | 关闭 (`Off`) |
| --- | --- | --- | --- |
| 用量进度条填充 | `0.5 s` 无回弹弹簧填充（平移裁剪，胶囊圆角不变形） | 直接跳至目标值 | 立即完成 |
| 价格里程表 | 逐位数字在 `0.28 s` 无回弹弹簧上垂直滚动 | 直接跳至目标价格 | 立即完成 |
| 计费周期滑块 | 选中滑块沿弹簧滑动；Yearly 激活时 `"Save N%"` 切换强调色 | 直接跳至选中项 | 立即完成 |
| 文案与面板切换 | `100 ms` 淡出后 `160 ms` 淡入，伴随 `2 px`（文字）或 `4 px`（面板）上升 | 透明度淡入淡出 | 立即替换 |

## 无障碍与键盘

- 用量条声明 `role="progressbar"` 与 `aria-valuemin`、`aria-valuemax`、`aria-valuenow` 及可读状态文本；价格区通过纯文本 `aria-label`（如 `"$19 per month, $228 billed yearly"`）完整播报，同时对读屏器隐藏动画数字滚轮。
- 非激活状态的重叠面板会标记 `aria-hidden="true"` 与 `pointer-events: none`；处于 `Processing` 时升级按钮保持可聚焦并设置 `aria-busy="true"`。
- 礼貌实时区域（`role="status"`、`aria-live="polite"`）播报升级进行中、模拟升级说明、升级成功、报错及稍后提醒。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在 **Monthly** / **Yearly** 切换按钮、**Maybe later**、**Upgrade** / **Try again**、**Continue** 或 **See Pro again** 之间移动焦点。 |
| `Enter` / `Space` | 切换当前计费周期或激活聚焦的页脚操作按钮。 |

## 响应式与性能说明

- **响应式断点**：卡片最大宽度为 `440 px` 并向内自适应拉伸。低于 `420 px`（`IsNarrow`，可通过 `ContainerWidthOverride` 测试）时，内边距自动收敛；当价格与周期切换无法并排时，切换器换至价格下方；单行权益描述自动省略号截断，页脚操作按钮始终保持并排。
- **恒定高度与零重建**：五种生命周期状态共用同一网格单元（`grid-column: 1; grid-row: 1`），切换状态时外部页面毫不抖动，所有动画帧由保留式 `DrawingSurface` 驱动并保持 `BuildCount == 1`。

## API 参考

`UpgradePrompt` 的公共属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ContainerWidthOverride` | `double?` | `null` | 用于测试 `< 420 px` 窄屏断点的显式宽度覆盖（px）。 |
| `Description` | `string?` | `null` | 覆盖两行报价说明；为 `null` 时根据 `Plan` 与 `ResetsOn` 自动生成。 |
| `Interval` | `UpgradePromptInterval` | `Yearly` | 当前计费周期（`Monthly` 或 `Yearly`），驱动周期滑块与价格里程表。 |
| `KeepSuccessOnContinue` | `bool` | `false` | 为 `true` 时点击 **Continue** 仅触发 `OnContinue` 而不重置回 `Offer`。 |
| `Labels` | `UpgradePromptLabels` | `Default` | 标题、用量条文案、价格后缀、按钮与实时播报的本地化表。 |
| `Limit` | `double` | `500` | 当前套餐额度上限；达到或超过时显示 `LimitReached`。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 单实例动效覆盖（`Full` / `Reduced` / `Off`）；为 `null` 时跟随 `ArcThemeManager`。 |
| `Plan` | `UpgradePromptPlan?` | `默认 Pro 方案` | 推荐升级的套餐配置；显式设为 `null` 可展示空卡片状态。 |
| `ResetsOn` | `string` | `"Nov 1"` | 在说明与 `Reminder` 状态中展示的额度重置日期。 |
| `SimulatedDuration` | `TimeSpan` | `1100 ms` | 未提供 `UpgradeHandler` 时内置模拟升级的持续时长。 |
| `Title` | `string?` | `null` | 覆盖报价标题；为 `null` 时根据 `Used` 与 `Limit` 自动生成。 |
| `Unit` | `string` | `"AI credits"` | 复数形式的计量单位（如 `"AI credits"`、`"seats"`、`"generations"`）。 |
| `Used` | `double` | `480` | 当前已使用的配额数量。 |
| `OnContinue` | `Action?` | `null` | 在 `Success` 状态点击 **Continue** 时触发。 |
| `OnDismiss` | `Action?` | `null` | 点击 **Maybe later** 进入 `Reminder` 状态时触发。 |
| `OnIntervalChanged` | `Action<UpgradePromptInterval>?` | `null` | 用户切换 `Monthly` 与 `Yearly` 计费周期时触发。 |
| `OnReady` | `Action<UpgradePrompt>?` | `null` | 组件挂载完成后触发一次，传出当前 `UpgradePrompt` 实例。 |
| `OnUpgrade` | `Action<UpgradePromptPlan, UpgradePromptInterval>?` | `null` | 向后兼容回调：发起升级时触发。 |
| `OnUpgradeFailed` | `Action<UpgradePromptSelection, Exception>?` | `null` | `UpgradeHandler` 抛出异常时触发。 |
| `OnUpgraded` | `Action<UpgradePromptSelection>?` | `null` | 升级成功并进入 `Success` 状态后触发。 |
| `UpgradeHandler` | `Func<UpgradePromptSelection, CancellationToken, Task>?` | `null` | 异步升级处理器；抛出异常时在预留计费槽位显示错误信息与 **Try again**。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至渲染根节点的未匹配属性集合。 |
| `CurrentSelection` | `UpgradePromptSelection` | `—` | 只读属性，返回当前选中的套餐、计费周期、应付金额与 ISO 货币代码。 |
| `ErrorMessage` | `string?` | `null` | 只读属性，在 `Error` 状态下返回最近一次失败的异常消息。 |
| `IsEmpty` | `bool` | `false` | 只读属性，表示 `Plan` 是否被显式设为 `null`。 |
| `IsNarrow` | `bool` | `false` | 只读属性，表示当前是否处于 `< 420 px` 窄屏布局模式。 |
| `ShownPlan` | `UpgradePromptPlan` | `—` | 只读属性，返回当前屏幕上实际渲染的套餐方案。 |
| `State` | `UpgradePromptState` | `Offer` | 只读属性，返回当前生命周期状态（`Offer`、`Processing`、`Error`、`Success`、`Reminder`）。 |

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整 `0.5 s` 进度条弹簧、`0.28 s` 滚动价格与 `2/4 px` 上升交叉淡化。 |
| `Reduced` | `1` | 减弱动效：保留透明度淡化，取消滚轮与弹簧位移。 |
| `Off` | `2` | 关闭动效：进度条、价格与状态面板立即切换到位。 |

### `UpgradePromptFeature`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 解锁权益条目的稳定标识符。 |
| `Label` | `string` | `—` | `Offer` 解锁列表中展示的单行权益文案。 |
| `Mark` | `SvgDocument?` | `null` | 绘制在浅底小方块中的可选 `24 × 24` 描边图标；为 `null` 时使用对勾。 |
| `MarkColor` | `Color?` | `null` | 可选图标显式着色覆盖。 |

### `UpgradePromptInterval`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Monthly` | `0` | 按月计费（以 `Plan.MonthlyPrice` 结算）。 |
| `Yearly` | `1` | 按年计费（`Plan.YearlyPrice * 12`），自动显示节省比例徽章。 |

### `UpgradePromptLabels`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Region` | `Func<string, string>` | `—` | 根据 `Plan.Name` 格式化无障碍区域名称。 |
| `TitleAtLimit` | `Func<string, string, string>` | `—` | `Used >= Limit` 时结合上限与 `Unit` 生成的报价标题。 |
| `TitleBelowLimit` | `Func<string, string, string>` | `—` | 未达上限时结合剩余额度与 `Unit` 生成的报价标题。 |
| `Description` | `Func<string, string, string, string, string>` | `—` | 结合套餐名、新上限、`Unit` 与 `ResetsOn` 生成的报价副标题。 |
| `EmptyTitle` | `string` | `"No plan to offer"` | `Plan` 显式为 `null` 时头部显示的空状态标题。 |
| `EmptyUpgrade` | `string` | `"Upgrade"` | 空状态下禁用主按钮显示的文案。 |
| `SuccessTitle` | `Func<string, string>` | `—` | 升级成功后的头部标题（如 `"You're on Pro"`）。 |
| `SuccessDescription` | `string` | `—` | `Success` 状态下的头部说明文本。 |
| `ReminderTitle` | `string` | `"No problem"` | 点击 **Maybe later** 后的提醒标题。 |
| `ReminderDescription` | `Func<string, string, string>` | `—` | 结合 `Unit` 与 `ResetsOn` 生成的提醒状态副标题。 |
| `MeterLabel` | `Func<string, string>` | `—` | 结合 `Unit` 生成用量条左侧标题（如 `"AI credits this month"`）。 |
| `MeterCount` | `Func<string, string, string>` | `—` | 格式化显示在用量条右侧的 `Used / Limit` 计数。 |
| `MeterValue` | `Func<string, string, string, string>` | `—` | 格式化进度条无障碍 `aria-valuetext` 朗读文本。 |
| `LimitReached` | `string` | `"Limit reached"` | `Used >= Limit` 时用量条下方显示的状态文本。 |
| `Left` | `Func<string, string, string>` | `—` | 未达上限时用量条下方显示的剩余额度文本（如 `"20 AI credits left"`）。 |
| `ResetsOn` | `Func<string, string>` | `—` | 用量条右侧显示的配额重置日期说明。 |
| `PlanLimit` | `Func<string, string>` | `—` | 升级后用量条右侧显示的套餐上限说明。 |
| `PerMonth` | `string` | `"/ month"` | 显示在滚动价格数字后的周期后缀。 |
| `BilledYearly` | `Func<string, string>` | `—` | 年付价格下方的总计说明（如 `"$228 billed yearly"`）。 |
| `BilledMonthly` | `string` | `"Billed monthly"` | 月付价格下方的计费说明。 |

### `UpgradePromptLimit`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | `Success` 新额度列表中展示的资源项名称。 |
| `Value` | `string` | `—` | 等宽对齐的新配额数值（如 `"2,000 / month"`）。 |
| `Mark` | `SvgDocument?` | `null` | 显示在 `Value` 旁的可选 `24 × 24` 描边图标。 |
| `MarkColor` | `Color?` | `null` | 可选图标显式着色覆盖。 |

### `UpgradePromptPlan`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 套餐名称（如 `"Pro"`、`"Team"`）。 |
| `MonthlyPrice` | `decimal` | `—` | 按月订阅时的每月单价。 |
| `YearlyPrice` | `decimal` | `—` | 按年订阅时折合每月的单价。 |
| `NewLimit` | `double` | `—` | 升级到该套餐后解锁的新配额上限。 |
| `Features` | `IReadOnlyList<UpgradePromptFeature>` | `—` | `Offer` 状态下展示的最多三项核心解锁权益。 |
| `CurrencySymbol` | `string` | `"$"` | 价格里程表前缀显示的货币符号。 |
| `Limits` | `IReadOnlyList<UpgradePromptLimit>?` | `null` | `Success` 状态下展示的新额度清单（为 `null` 时自动推导）。 |
| `Currency` | `string?` | `null` | 可选 ISO 货币代码（如 `"USD"`）。 |
| `Limit` | `double` | `—` | `NewLimit` 的兼容别名属性。 |
| `EffectiveCurrency` | `string` | `"USD"` | 综合 `Currency` 与 `CurrencySymbol` 解析出的 ISO 货币代码。 |

### `UpgradePromptSelection`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Plan` | `UpgradePromptPlan` | `—` | 当前选中的 `UpgradePromptPlan`。 |
| `Interval` | `UpgradePromptInterval` | `—` | 当前选中的计费周期（`Monthly` 或 `Yearly`）。 |
| `Amount` | `decimal` | `—` | 当前周期的应付金额（仅作确认文案展示，服务端请按方案与周期重新核价）。 |
| `Currency` | `string` | `—` | 解析后的 ISO 4217 货币代码。 |

### `UpgradePromptState`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Offer` | `0` | 初始报价态：展示当前上限、价格/周期切换、解锁列表与升级按钮。 |
| `Processing` | `1` | 异步升级进行中：升级按钮显示旋转圈，周期切换与 Maybe later 禁用。 |
| `Error` | `2` | `UpgradeHandler` 抛出异常：计费说明槽显示错误消息并提供 **Try again**。 |
| `Success` | `3` | 升级完成：用量条落至 `NewLimit`，展示新额度清单与 **Continue**。 |
| `Reminder` | `4` | 点击 **Maybe later** 后的温和提醒态，展示重置日期与 **See Pro again**。 |

## 相关组件

- [Trial banner](/arc/trial-banner)：持续展示试用倒计时与到期损失的横幅、卡片与胶囊。
- [Billing toggle](/arc/billing-toggle)：独立的按月/按年计费周期切换器。
- [Billing price](/arc/billing-price)：带计费周期格式的动态价格显示组件。
- [Usage meter](/arc/usage-meter)：用于设置与账单页的用量进度条。
- [Plan comparison](/arc/plan-comparison)：适合定价页的多档位套餐对比矩阵。

## 源码

- `src/AwA.Arc.Special.Growth/Ai/UpgradePrompt.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
