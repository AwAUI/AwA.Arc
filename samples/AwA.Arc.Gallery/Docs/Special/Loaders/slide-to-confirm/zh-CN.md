---
title: "滑动确认"
summary: "需横向滑到底才能触发操作的防误触滑块：液态填充带延迟拉丝跟随滑块，提前松手弹性回弹，滑过阈值后轨道收缩为转圈并对勾确认。"
---

<Demo name="SlideToConfirm" />

## 何时使用

`SlideToConfirm` 要求用户沿圆角轨道完成一次明确的水平拖动后才执行操作。向右拖动白色滑块时，液态填充以较软的弹簧在后方追赶——快速拉动时拉出细颈，减速时追上合拢——同时轨道边缘在按压处像薄膜一样向外微鼓。未达到 `Threshold`（默认 `0.9`）前松手，滑块会弹回起点；越过阈值后松手，轨道向终点收拢为圆，执行 `ConfirmAction` 期间显示旋转转圈与 `PendingLabel`，完成后箭头形变为对勾并显示 `ConfirmedLabel`。若操作失败，轨道在危险色下显示 `ErrorLabel` 直至下一次滑动。

- **移动端优先界面上的支付、转账与签批**：绝不能因一次误触屏幕而立即转出资金或提交不可逆操作。
- **自助终端或现场作业控制**：如远程解锁门禁、开始班次或启动设备运行。
- **需要明确肢体确认、但无需弹窗说明后果的重要常规操作**。

## 何时不用

- **桌面端为主的高危破坏性确认**：鼠标按住或开关保护更自然，请使用 [按住确认](/arc/hold-to-confirm) 或 [待发开关](/arc/arming-switch)。
- **必须先让用户阅读风险条款的操作**：请使用 [对话框](/arc/dialog)。
- **容易撤销的普通操作**：请使用 [按钮](/arc/button) 并配合可撤销 [提示条](/arc/toast)。
- **工具栏中与其他按钮并排的内联确认**：请使用 [变形确认](/arc/confirm-morph)。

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

设置轨道提示文案 `Label`、等待与确认文案（`PendingLabel`、`ConfirmedLabel`、`ErrorLabel`），以及异步工作 `ConfirmAction`（`Func<Task>?`）或同步校验 `OnConfirm`（`Func<bool>?`）。`ConfirmAction` 执行期间控件进入 `Pending`；完成后进入 `Confirmed`；抛出异常（或 `OnConfirm` 返回 `false`）则退回并进入 `Error`。两者均为 `null` 时滑动完成即直接确认。

### 声明式 `.awaui`

```xml
@using AwA.Arc.Special

<SlideToConfirm Label="Slide to pay $86"
                PendingLabel="Paying"
                ConfirmedLabel="Paid to Noor"
                ErrorLabel="Not paid, slide to retry"
                Threshold="0.9"
                ResetAfter="@TimeSpan.FromSeconds(2.6)"
                ConfirmAction="@SendPaymentAsync" />
```

### 编程式 C#

```csharp
using AwA.Arc.Special;

var paySlider = new SlideToConfirm
{
    Label = "Slide to pay $86",
    PendingLabel = "Paying",
    ConfirmedLabel = "Paid to Noor",
    ErrorLabel = "Not paid, slide to retry",
    Threshold = 0.9,
    ResetAfter = TimeSpan.FromSeconds(2.6),
    ConfirmAction = () => payments.SendAsync(order),
    OnStateTransition = (oldState, newState, error) =>
    {
        if (newState == SlideToConfirmState.Error && error is not null)
        {
            log.Warn(error);
        }
    },
};
```

### 状态、阈值与强调色

| 状态 | 屏幕呈现 |
| --- | --- |
| `Idle` | 滑块停在起点并带向右箭头，轨道内居中显示 `Label` |
| `Dragging` | 指针拖住滑块，或按住 `Space` / `Enter` 自动滑动中 |
| `Pending` | 轨道收缩为终点圆圈，滑块上旋转等待圈，旁侧显示 `PendingLabel` |
| `Confirmed` | 填充色圆圈中显示对勾与 `ConfirmedLabel` |
| `Error` | 轨道展开回到起点，以危险色显示 `ErrorLabel` 直到下次滑动 |

`Threshold`（夹紧至 `0.5..1.0`，默认 `0.9`）规定松手时至少要到达的轨道比例。在 `Full` 动效且无人触碰的 `Idle` 状态下，开启 `IsHintEnabled = true` 会每隔数秒向右轻推滑块再收回，直观提示可滑动特性。`AccentColor` 可覆盖液态填充与成功圆颜色（默认取主题 `ControlFill`）；通过 `OnReady` 可在代码中调用 `Confirm()` 与 `Reset()`。

### 内容准则

- **Label**：简短的动宾短语，即使在 `200 px` 最小宽度下也能清晰放置于滑块旁（`"Slide to pay $86"`、`"Slide to unlock"`）。
- **PendingLabel**：单个进行时动词（`"Paying"`、`"Unlocking"`）。
- **ConfirmedLabel**：简明结果文案（`"Paid to Noor"`、`"Unlocked"`）。
- **ErrorLabel**：点明失败原因并提示再次滑动重试（`"Door offline, slide to retry"`）。

### 最佳实践

- 让 `ConfirmAction` 返回真实的异步 `Task`，保证 `Pending` 与 `Error` 如实反映后台状态。
- 保持 `Threshold` 处于 `0.9` 左右的高位，防止随手轻划误触发。
- 可重复执行的操作（开门、启动任务）可设置 `ResetAfter` 自动复位；一次性回执（支付完成）则留空保持 `Confirmed`。

## 动效

- 滑块通过较硬弹簧跟随指针并保留甩手速度；液态尾部以较软弹簧追随，快速拖动时在两者间形成约 15% 间距的细颈，提前松手时尾部越过回弹滑块并被吸收。
- 按压瞬间滑块微胀并沿欠阻尼弹簧把轨道边缘像薄膜般向外推开；高速拖动时滑块沿移动方向最多拉伸至 `1.36 : 1`。
- 确认时轨道在约 600 ms 内从左侧收进滑块、切换为转圈；成功时约 130 ms 转为强调色并在 250 ms 内将箭头三顶点滑变折叠为对勾；`Reset()` 则逆向展开复位。
- 遵循 `ArcThemeManager.MotionLevel`（或 `MotionLevelOverride`）：**Full** 播放完整弹簧、液态拉丝、边缘薄膜鼓胀与空闲轻推；**Reduced** 1:1 直线跟随，取消液态滞后、拉伸与轻推，仍保留按住 `Space`/`Enter` 平滑滑动；**Off** 立即跳变所有状态。

## 无障碍与键盘

- 可聚焦 `<button>` 暴露 `role="slider"`、`aria-label`（`Label`）、`aria-valuemin="0"`、`aria-valuemax="100"`、`aria-valuenow`（`0..100`）、`aria-valuetext`（`"N percent"`、`PendingLabel` 或 `ConfirmedLabel`），并在禁用、`Pending` 或 `Confirmed` 期间设置 `aria-disabled="true"`。
- 结果从不只靠颜色表达：箭头会形变为对勾并伴随 `ConfirmedLabel`，失败时则由 `ErrorLabel` 替换轨道说明。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 移入或移出滑块焦点。 |
| `ArrowRight` / `ArrowUp` | 滑块向右移动 10%（不会自动确认）。 |
| `ArrowLeft` / `ArrowDown` | 滑块向左移动 10%。 |
| `PageUp` / `PageDown` | 滑块前进或后退 25%（对齐到最近 10%）。 |
| `Home` | 滑块立即回到起点（`0%`）。 |
| `End` | 跳至终点并立即确认。 |
| 按住 `Space` 或 `Enter` | 平滑滑向终点并在到达后确认；提前松开则弹回起点。 |

## 响应式与性能说明

- 轨道高度随宽度自适应：`360 px` 以下高 `56 px`（13 px 文字），`360 px` 及以上高 `64 px`（15 px 文字），最小宽度 `200 px`。
- 触控设备上（`touch-none`）仅水平滑动会牵引滑块，垂直滑动仍正常滚动页面。
- 所有视觉效果均在单个 `DrawingSurface` 上由 `UIClock` 驱动绘制，全程零每帧 DOM 重建。

## API 参考

`SlideToConfirm` 的公开属性、回调、方法与只读状态：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `"Slide to confirm"` | 轨道说明文本及滑块的 `aria-label`。 |
| `PendingLabel` | `string` | `"Processing"` | `ConfirmAction` 运行期间显示在转圈旁的文本。 |
| `ConfirmedLabel` | `string` | `"Confirmed"` | 确认成功后显示在对勾旁的文本。 |
| `ErrorLabel` | `string` | `"Didn't go through, slide to retry"` | 失败后以危险色显示的提示文案，直至下一次滑动开始。 |
| `Threshold` | `double` | `0.9` | 松手触发确认所需的最小轨道推进比例（`0.5..1.0`）。 |
| `ResetAfter` | `TimeSpan?` | `null` | 确认成功后自动恢复为 `Idle` 的延迟；`null` 保持确认直到调用 `Reset()`。 |
| `ResetAfterMs` | `int?` | `null` | `ResetAfter` 的毫秒别名属性（`null` 或 `<= 0` 关闭自动复位）。 |
| `IsHintEnabled` | `bool` | `true` | 在 `Full` 动效且无人触碰的 `Idle` 状态下，每隔几秒轻推滑块提示可拖动。 |
| `Disabled` | `bool` | `false` | 禁用交互并以 52% 不透明度渲染。 |
| `IsEnabled` | `bool` | `true` | 启用或禁用交互（与 `Disabled` 共同生效）。 |
| `AccentColor` | `Color?` | `null` | 液态填充与成功圆颜色；`null` 使用主题 `ControlFill`。 |
| `Width` | `double?` | `null` | 可选固定轨道宽度（逻辑像素，最小 `200 px`）。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选的实例级动效等级覆盖。 |
| `ConfirmAction` | `Func<Task>?` | `null` | 滑动完成后执行的异步工作；抛出异常进入 `Error`。 |
| `OnConfirm` | `Func<bool>?` | `null` | 当 `ConfirmAction` 为 `null` 时使用的同步校验回调（`true` 成功，`false` 失败）。 |
| `OnConfirmed` | `Action?` | `null` | 滑动完成（或 `OnConfirm` 返回 `true`）时触发。 |
| `OnStateChanged` | `Action<SlideToConfirmState>?` | `null` | `State` 变更时触发。 |
| `OnStateTransition` | `Action<SlideToConfirmState, SlideToConfirmState, Exception?>?` | `null` | 状态迁移时触发，传入 `(oldState, newState, error)`。 |
| `OnReady` | `Action<SlideToConfirm>?` | `null` | 组件挂载时触发，便于调用 `Confirm()` 或 `Reset()`。 |
| `Class` | `string?` | `null` | 合并到根节点上的 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的其余未匹配属性。 |
| `State` | `SlideToConfirmState` | `Idle` | 只读当前滑动与确认状态。 |
| `Progress` | `double` | `0` | 只读滑块当前沿轨道的进度（`0..1`）。 |
| `LastError` | `Exception?` | `null` | 只读处于 `Error` 状态时 `ConfirmAction` 抛出的异常。 |

公开方法：`Confirm()` 与 `Reset()`。

## 配套类型

### `SlideToConfirmState`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 静止等待滑动（提前松手回弹期间亦为此状态）。 |
| `Dragging` | `1` | 指针正按住滑块，或按住 `Space` / `Enter` 自动滑动中。 |
| `Pending` | `2` | 滑动已完成，`ConfirmAction` 异步任务执行中。 |
| `Confirmed` | `3` | 操作成功：显示对勾与 `ConfirmedLabel`。 |
| `Error` | `4` | 操作失败：`ErrorLabel` 替换轨道文案直至下一次滑动。 |

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧跟随、液态拉丝颈部、轨道薄膜鼓胀、空闲轻推与形变过渡。 |
| `Reduced` | `1` | 减弱动效：1:1 直接拖动无液态滞后与拉伸，保留按住 `Space`/`Enter` 平滑滑动。 |
| `Off` | `2` | 关闭动效，滑块、确认与复位状态立即切换。 |

## 相关组件

- [按住确认](/arc/hold-to-confirm)：更契合桌面鼠标长按操作习惯的按住确认按钮。
- [变形确认](/arc/confirm-morph)：原位展开为确认提示的内联按钮。
- [待发开关](/arc/arming-switch)：适用于关键高危操作的带护盖、拨杆与按住指示灯开关。
- [弹性滑块](/arc/elastic-slider)：可越过两端弹性拉伸的数值调节滑块。

## 源码

- `src/AwA.Arc.Special.Motion/Loaders/SlideToConfirm.cs`
- NuGet 包：`AwAUI.Arc.Special`
