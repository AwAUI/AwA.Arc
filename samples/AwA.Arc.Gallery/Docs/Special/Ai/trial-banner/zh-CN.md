---
title: "试用横幅"
summary: "试用期状态横幅、侧边栏卡片与顶部胶囊：配有倒计时圆环、到期权益损失说明、稍后提醒菜单以及异步 AddPaymentHandler 结账流程。"
---

<Demo name="Interactive Playground" />

## 何时使用

`TrialBanner` 向处于免费试用期的工作区清晰传达剩余天数、到期后将失去的权益以及一键绑定付款方式的升级入口。由 `0.24 s` 临界阻尼弹簧驱动的倒计时圆环贯穿 `Banner`、`Card` 与 `Pill` 三种形态，并随 `Active`、`Warning`（最后 `WarnAt` 天）、`Expired`（锁形图标）与 `Upgraded`（成功对勾）四阶段平滑演进。

- **SaaS 工作区试用提醒**：在应用顶部放置低打扰横幅（`Banner`），或在侧边栏底部放置权益清单卡片（`Card`）。
- **明确展示到期影响**：通过 `LossSummary` 或 `Features`（`TrialFeature` 列表）配合 `WarnAt` 阈值，让团队清楚过期后哪些能力会被停用。
- **高密度顶栏状态展示**：直接以 `30 px` 高的 `Pill` 胶囊挂载在页眉中，或由横幅关闭/稍后提醒后自动折叠为胶囊，点击弹出完整卡片。

## 何时不用

- **操作被额度上限硬性拦截时的付费墙**：请使用 [Upgrade prompt](/arc/upgrade-prompt) 或 [Dialog](/arc/dialog)。
- **通用系统公告或版本更新通知**：请使用 [Alert](/arc/alert) 或 [Toast](/arc/toast)。
- **点数、Token 或席位用量进度展示**：请使用 [Usage meter](/arc/usage-meter) 或 [Context window](/arc/context-window)。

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

在 `.awaui` 标记中设置 `Plan`、`Workspace`、`DaysLeft`（或 `EndsAt`）、`TrialDays`、`WarnAt` 与 `LossSummary`：

```xml
@using AwA.Arc.Special.Ai

<TrialBanner
    Variant="TrialBannerVariant.Banner"
    Plan="Pro"
    Workspace="Northwind"
    DaysLeft="4"
    TrialDays="14"
    WarnAt="5"
    LossSummary="SAML SSO and 14 seats"
    IsSnoozable="true"
    IsDismissible="true" />
```

### C# 代码与异步结账接入

绑定 `AddPaymentHandler` 打开你的支付/计费门户流程：任务返回即转入 `TrialStatus.Upgraded` 状态，抛出异常则进入 `Failed` 状态并展示 **Try again** 重试按钮：

```csharp
using AwA.Arc.Special.Ai;

var banner = new TrialBanner
{
    Variant = TrialBannerVariant.Card,
    Plan = "Pro",
    Workspace = "Northwind",
    DaysLeft = trial.DaysLeft,
    EndsAt = trial.EndsAt,
    TrialDays = 14,
    WarnAt = 5,
    AddPaymentHandler = async ct =>
    {
        await billingService.AddPaymentMethodAsync(ct);
    },
    OnComparePlans = () => navigation.GoTo("/pricing"),
    OnSnoozed = args => preferences.SetSnoozeUntil(args.Until),
    OnDismiss = () => preferences.DismissTrialBanner(),
    OnUpgraded = () => workspaceStore.RefreshSubscription(),
};
```

## 示例

### 四个生命周期阶段

对比展示完整试用生命周期：`Active` 使用强调色；进入最后 `WarnAt` 天的 `Warning` 阶段切换为暖色警告底色并点名到期日；`Expired`（`DaysLeft <= 0`）将圆环替换为锁形图标并冻结特性；`Upgraded` 以成功绿色圆环与对勾显示并切换为 **Manage billing**。

<Demo name="Four Lifecycle Stages" />

### 异步结账与错误恢复

配置 `AddPaymentHandler` 接入真实结账流程。执行期间按钮显示加载旋转圈与 `"Opening checkout…"`；成功返回后进入已升级态，抛出异常时提示失败原因并提供 **Try again** 按钮与礼貌实时播报。

<Demo name="Async Checkout & Error Recovery" />

### 胶囊变体与弹出卡片

以 `30 px` 高的顶栏胶囊（`TrialBannerVariant.Pill`）配合 `18 px` 倒计时圆环紧凑展示；点击胶囊直接在下方锚定弹出 `300 px` 宽的完整权益卡片。

<Demo name="Pill Variant & Popover Card" />

## 结构与状态

1. **倒计时圆环**：在 `Banner`（`32 px`）、`Card`（`44 px`）或 `Pill`（`18 px`）上由保留式 `DrawingSurface` 绘制 `DaysLeft / TrialDays` 进度弧（`Expired` 时绘制锁形，`Upgraded` 时绘制对勾）。
2. **文案与权益清单**：`Banner` 显示交叉淡化的两行提示文案；`Card` 与 `Pill` 弹出层展示副标题及 `TrialFeature` 特性清单，其图标会在过期时变为锁形、升级后变为绿色对勾。
3. **操作与工具按钮**：包括 **Compare plans**（`OnComparePlans`）、主按钮（**Add payment method** / **Manage billing** / **Try again**），以及 **Snooze**（`Tomorrow`、`3 days`、`Until warning`）和 **Dismiss** 图标按钮（`IsSnoozable`、`IsDismissible`）。
4. **折叠行为**：关闭或设置稍后提醒后，`Banner` 或 `Card` 可折叠为顶栏 `Pill`（`CollapseTo.Pill`）或完全隐藏（`CollapseTo.None`）。

### 天数计算与 `TimeProvider`

当显式传入 `DaysLeft` 时优先采用该值（`<= 0` 即为 `Expired`）；若 `DaysLeft` 为 `null` 且设置了 `EndsAt`，则基于 `TimeProvider` 按本地日历天自动倒数（跨午夜时可调用 `NotifyMidnight()` 刷新）。若两者均为 `null` 且未升级，组件显示 `"No trial in progress"` 空环与无操作按钮状态。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。回调均采用标准 C# 委托（`Action`、`Action<T>`）。

### 设计令牌

本组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

所有动画运行在单个 `UIClock` 循环中，静止或卸载时零计时器、零逐帧 DOM 重建，并遵循 `ArcThemeManager.MotionLevel`（或 `MotionLevelOverride`）：

| 变化 | 完整 (`Full`) | 减弱 (`Reduced`) | 关闭 (`Off`) |
| --- | --- | --- | --- |
| 倒计时圆环弧度与色调 | `0.24 s` 无回弹临界阻尼弧长弹簧；`160 ms` 色调渐变 | 立即完成 | 立即完成 |
| 文案与圆环中心图标切换 | `100 ms` 淡出后 `160 ms` 淡入并上升 `2 px` | 立即替换 | 立即替换 |
| 关闭 / 稍后提醒 / 重新展开 | 横幅/卡片与胶囊之间执行 `0.33 s` 无回弹表面变形 | 立即切换 | 立即切换 |
| 主按钮与胶囊宽度变化 | 沿弹簧平滑自适应测量宽度 | 立即调整 | 立即调整 |

## 无障碍与键盘

- 横幅与卡片声明 `role="region"` 并由 `Labels.Region(Plan)` 命名（如 `"Pro trial"`），装饰性圆环移出 Tab 焦点序，剩余天数始终在文本中完整朗读。
- 稍后提醒下拉菜单使用 `role="menu"` 与 `role="menuitem"`；`AddPaymentHandler` 运行期间主按钮自动设置 `aria-busy="true"`。
- 状态表达不依赖单一颜色：`Warning` 在文案中写明结束星期几，`Expired` 显示锁形图标，`Upgraded` 显示对勾图标。
- 礼貌实时区域（`role="status"`、`aria-live="polite"`）播报结账结果、稍后提醒日期、关闭动作及模拟提示。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在 **Compare plans**、**Add payment method** / **Manage billing**、**Snooze**、**Dismiss** 或折叠后的 **Pill** 按钮间移动焦点。 |
| `Enter` / `Space` | 激活当前按钮、展开稍后提醒菜单或切换胶囊弹出卡片。 |
| `ArrowUp` / `ArrowDown` | 在打开的稍后提醒菜单选项间上下移动。 |
| `Escape` | 关闭打开的稍后提醒菜单或胶囊弹出卡片。 |

## 响应式与性能说明

- **响应式断点**：`Banner` 根据自身行宽响应布局（可通过 `CompactWidthOverride` 测试）。低于 `600 px`（`CompactBelow`）时，操作按钮换至文案下方并与左边缘对齐，同时预留两行副标题高度防止内容跳动；`Card` 上限为 `340 px` 宽，`Pill` 始终保持 `30 px` 高度。
- **零空闲计时器**：组件静止或卸载后无后台帧循环运行，仅在模拟结账或短时模拟提示（`NoteDuration`）期间调度定时器。

## API 参考

`TrialBanner` 的公共属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CollapseTo` | `TrialBannerCollapse` | `Pill` | 关闭或稍后提醒后的折叠方式：收起为 `Pill` 胶囊或彻底隐藏（`None`）。 |
| `CompactWidthOverride` | `double?` | `null` | 用于测试 `< 600 px` 紧凑横幅布局的显式宽度覆盖（px）。 |
| `DaysLeft` | `int?` | `4` | 剩余整天数（`<= 0` 显示为 `Expired`）；为 `null` 时依据 `EndsAt` 计算。 |
| `EndsAt` | `DateTimeOffset?` | `null` | 试用结束时间戳；用于日期文案以及 `DaysLeft` 为 `null` 时的天数计算。 |
| `IsCollapsed` | `bool` | `false` | 初始是否处于关闭或稍后提醒后的折叠状态。 |
| `IsDismissible` | `bool` | `true` | 是否在 Banner 与 Card 形态中显示关闭按钮。 |
| `IsSnoozable` | `bool` | `true` | 是否在 Banner 与 Card 形态中显示稍后提醒菜单按钮。 |
| `IsUpgraded` | `bool` | `false` | 初始是否处于已登记付款方式的升级状态。 |
| `Labels` | `TrialBannerLabels` | `Default` | 文案、日期、星期、稍后提醒选项与实时播报的本地化表。 |
| `LossSummary` | `string` | `""` | 横幅第二行展示的简短权益损失说明（如 `"SAML SSO and 14 seats"`）。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 单实例动效覆盖（`Full` / `Reduced` / `Off`）；为 `null` 时跟随 `ArcThemeManager`。 |
| `NoteDuration` | `TimeSpan` | `2400 ms` | 模拟 Compare plans / Manage billing 提示自动清除的时长。 |
| `Plan` | `string` | `"Pro"` | 当前试用的订阅方案名称（用于文案与区域无障碍名称）。 |
| `SimulatedBillingDuration` | `TimeSpan` | `900 ms` | 未提供 `AddPaymentHandler` 时模拟结账的持续时间。 |
| `TimeProvider` | `TimeProvider` | `TimeProvider.System` | 根据 `EndsAt` 计算本地日历天数与稍后提醒截止日的时钟提供器。 |
| `TrialDays` | `int` | `14` | 试用期总天数，用作倒计时圆环的分母。 |
| `Variant` | `TrialBannerVariant` | `Card` | 展示形态（`Banner`、`Card` 或 `Pill`）。 |
| `WarnAt` | `int` | `5` | 剩余天数低于等于该值时切换为 `Warning` 警告色调。 |
| `Workspace` | `string` | `"Arc Studio"` | 在 `Expired` 与 `Upgraded` 文案中引用的工作区名称。 |
| `Features` | `IReadOnlyList<TrialFeature>?` | `DefaultFeatures` | `Card` 与 `Pill` 弹出卡片中列出的权益条目。 |
| `AddPaymentHandler` | `Func<CancellationToken, Task>?` | `null` | 异步结账处理器；成功返回进入 `Upgraded`，抛出异常显示错误与重试按钮。 |
| `OnAddPayment` | `Action?` | `null` | 用户触发 **Add payment method** 时调用。 |
| `OnComparePlans` | `Action?` | `null` | 点击 **Compare plans** 时调用；为 `null` 时展示简短模拟提示。 |
| `OnDismiss` | `Action?` | `null` | 用户关闭横幅时调用。 |
| `OnManageBilling` | `Action?` | `null` | 已升级状态下点击 **Manage billing** 时调用。 |
| `OnReady` | `Action<TrialBanner>?` | `null` | 组件挂载完成后触发一次，传出当前 `TrialBanner` 实例。 |
| `OnSnoozeDays` | `Action<int>?` | `null` | 传出所选稍后提醒天数的回调（`1`、`3` 或距警告期的天数）。 |
| `OnSnoozed` | `Action<TrialSnoozedEventArgs>?` | `null` | 选择稍后提醒选项时触发，提供选项枚举与本地午夜截止时间戳 `Until`。 |
| `OnUpgraded` | `Action?` | `null` | 试用状态成功切换至 `TrialStatus.Upgraded` 时触发。 |
| `Class` | `string?` | `null` | 合并到根元素的额外 CSS 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至渲染根节点的未匹配属性集合。 |
| `Announcement` | `string?` | `null` | 只读属性，返回最新一条实时区域播报文本。 |
| `HasTrial` | `bool` | `true` | 只读属性，表示是否配置了 `DaysLeft`、`EndsAt` 或 `IsUpgraded`。 |
| `IsPopoverOpen` | `bool` | `false` | 只读属性，表示 `Pill` 形态的卡片弹出层当前是否打开。 |
| `IsSnoozeMenuOpen` | `bool` | `false` | 只读属性，表示稍后提醒下拉菜单当前是否打开。 |
| `Status` | `TrialStatus` | `Warning` | 只读属性，返回解析后的当前试用状态（`Active`、`Warning`、`Expired`、`Upgraded`）。 |

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整倒计时圆环弹簧、文案交叉淡化与 `0.33 s` 形态变形。 |
| `Reduced` | `1` | 减弱动效：立即完成更新，取消弹簧与位移动画。 |
| `Off` | `2` | 关闭动效：所有状态与形态切换立即完成。 |

### `TrialBannerCollapse`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Pill` | `0` | 折叠为 `30 px` 高的顶栏胶囊，点击可在弹出层打开卡片。 |
| `None` | `1` | 关闭或稍后提醒后不渲染任何内容。 |

### `TrialBannerLabels`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Days` | `Func<int, string>` | `—` | 格式化天数文本（如 `"1 day"`、`"9 days"`）。 |
| `Date` | `Func<DateOnly, string>` | `—` | 格式化结束日期（如 `"Nov 5"`）。 |
| `Weekday` | `Func<DateOnly, string>` | `—` | 格式化 2–6 天后的星期名称（如 `"Thursday"`）。 |
| `EndsToday` | `string` | `"today"` | 当天到期时警告文案中的到期日短语。 |
| `EndsTomorrow` | `string` | `"tomorrow"` | 次日到期时警告文案中的到期日短语。 |
| `Region` | `Func<string, string>` | `—` | 根据 `Plan` 生成 `role="region"` 无障碍区域名称。 |
| `EmptyTitle` | `string` | `"No trial in progress"` | 未配置天数或结束日期时的标题与无障碍名称。 |
| `EmptyPill` | `string` | `"No trial"` | 无有效试用时胶囊上显示的文案。 |
| `DefaultWorkspace` | `string` | `"your workspace"` | `Workspace` 为空时的回退工作区称呼。 |
| `ActiveTitle` | `Func<string, string, string>` | `—` | `Active` 状态下横幅第一行标题（`"9 days left in your Pro trial"`）。 |
| `ActiveDetail` | `Func<string, string, string>` | `—` | `Active` 状态下横幅第二行详情（含损失说明与结束日期）。 |
| `WarningTitle` | `Func<string, string, string>` | `—` | `Warning` 状态下横幅第一行标题（`"Your Pro trial ends Thursday"`）。 |
| `WarningDetail` | `Func<int, string, string>` | `—` | `Warning` 状态下横幅第二行详情（`0` 表示不足一天）。 |
| `ExpiredTitle` | `Func<string, string>` | `—` | `Expired` 状态下横幅第一行标题。 |
| `ExpiredDetail` | `Func<string, string, string>` | `—` | `Expired` 状态下提及工作区与已停用权益的第二行详情。 |
| `UpgradedTitle` | `Func<string, string>` | `—` | `Upgraded` 状态下横幅第一行标题。 |
| `UpgradedDetail` | `Func<string, string, string>` | `—` | `Upgraded` 状态下提及工作区与已保留方案的第二行详情。 |
| `CardActive` | `Func<string, string, string>` | `—` | `Active` 状态下卡片副标题（`"9 days left · ends Nov 5"`）。 |
| `CardWarning` | `Func<string, string, string>` | `—` | `Warning` 状态下卡片副标题（`"Ends Thursday, Nov 5"`）。 |
| `CardExpired` | `Func<string, string>` | `—` | `Expired` 状态下卡片副标题。 |

### `TrialBannerVariant`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Banner` | `0` | 适合置于应用顶部的细横幅，含圆环、两行文案与操作按钮。 |
| `Card` | `1` | 适合放在侧边栏的卡片（最宽 `340 px`），展示将失去的 `Features` 列表。 |
| `Pill` | `2` | 紧凑 `30 px` 顶栏胶囊，点击后在锚定弹出层中展示 `Card`。 |

### `TrialFeature`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 在卡片/弹出层清单中展示的权益名称。 |
| `Detail` | `string?` | `null` | `Label` 旁展示的可选浅色补充说明。 |
| `Id` | `string?` | `null` | 权益条目的可选稳定标识 ID。 |
| `Icon` | `SvgDocument?` | `null` | 显示在 `Label` 前的可选 `14 px` 图标。 |

### `TrialSnoozeOption`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Tomorrow` | `0` | 暂缓至本地时间明天零点。 |
| `ThreeDays` | `1` | 暂缓三天（仅在剩余超过 3 天时提供）。 |
| `UntilWarning` | `2` | 暂缓至警告期第一天（仅在 `Active` 阶段提供）。 |

### `TrialSnoozedEventArgs`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Option` | `TrialSnoozeOption` | `—` | 从稍后提醒菜单中选中的选项。 |
| `Until` | `DateTimeOffset` | `—` | 本地午夜截止时间戳，供宿主持久化暂缓状态。 |

### `TrialStatus`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Active` | `0` | 剩余天数大于 `WarnAt`：强调色倒计时圆环与天数文案。 |
| `Warning` | `1` | 进入最后 `WarnAt` 天：警告色调并在文案中指明结束日期。 |
| `Expired` | `2` | 试用已过期（`DaysLeft <= 0`）：锁形图标并说明已冻结的权益。 |
| `Upgraded` | `3` | 已绑定付款方式：成功对勾圆环并显示 **Manage billing**。 |

## 相关组件

- [Upgrade prompt](/arc/upgrade-prompt)：额度耗尽时触发的上下文升级提示卡片。
- [Usage meter](/arc/usage-meter)：额度、点数与席位用量指示器。
- [Context window](/arc/context-window)：模型上下文窗口 Token 预算占用条。
- [Agent status](/arc/agent-status)：展示智能体实时运行状态的紧凑顶部胶囊。
- [Billing toggle](/arc/billing-toggle)：定价页常用的按月/按年计费周期切换器。

## 源码

- `src/AwA.Arc.Special.Growth/Ai/TrialBanner.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
