---
title: "庆祝按钮"
summary: "面向里程碑操作的高光按钮：任务成功时从胶囊边缘喷射多形状彩纸，按钮轻弹，标签平滑形变为对勾与成功文案。"
---

<Demo name="CelebrateButton" />

## 何时使用

`CelebrateButton` 是一枚高 40 px 的强调色胶囊按钮，用于标记值得庆祝的完成时刻。按下后运行异步 `Action`，按钮显示 14 px 旋转圆环与 `PendingLabel`；任务成功时，44 片多形状彩纸（彩带、方块、圆片与小三角）从胶囊轮廓四周发射，在溢出式 `DrawingSurface`（`ClipToBounds = false`）上以弹道重力、空气阻力、横向飘动与 3D 余弦翻滚飞散，同时胶囊轻弹至 `1.07×` 并回落，文字穿过 2 px 模糊与垂直漂移切换为 16 px 对勾和 `SuccessLabel`，宽度通过弹簧平滑适配。若任务失败则显示 `ErrorLabel` 且不放彩纸，再次点击即可重试；等待 `ResetAfter`（2.4 秒）后恢复至 `Idle`。

- **完成重要里程碑**：发布站点、发版上线、完成团队初始化配置或发出首张账单。
- **新手引导关键节点**：用克制而愉悦的即时反馈鼓励用户迈出下一步。
- **产品演示与发布页**：把成功那一刻打造为页面焦点。

## 何时不用

- **日常保存与常规表单提交**：请使用自带加载态的 [按钮](/arc/button)。
- **破坏性或不可逆操作确认**：请使用 [按住确认](/arc/hold-to-confirm)、[变形确认](/arc/confirm-morph) 或 [待发开关](/arc/arming-switch)。
- **密集工具栏或表格行**：彩纸会飞出按钮边界并遮挡周围控件。
- **同一视图中放置多个**：只有稀缺时，庆祝时刻才具有仪式感。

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

配置静止标签 `Label`（或自定义 `Content`）、可选的 `PendingLabel` 与 `SuccessLabel`，以及 `Action`（`Func<Task>?`）。`Action` 执行期间按钮处于 `Pending`；完成后喷射彩纸并进入 `Success`；抛出异常则进入 `Error`（无彩纸）以便用户再次点击重试。未提供 `Action` 时，点击后直接进入 `Success`。

### 声明式 `.awaui`

```xml
@using AwA.Arc.Special

<CelebrateButton Label="Ship release"
                 PendingLabel="Shipping"
                 SuccessLabel="Shipped"
                 ErrorLabel="Try again"
                 Action="@ShipReleaseAsync" />
```

### 编程式 C#

```csharp
using AwA.Arc.Special;

var shipButton = new CelebrateButton
{
    Label = "Ship release",
    PendingLabel = "Shipping",
    SuccessLabel = "Shipped",
    Action = () => releases.ShipAsync(build),
    OnStatusChange = e =>
    {
        if (e.NewStatus == CelebrateButtonStatus.Error && e.Error is not null)
        {
            log.Warn(e.Error);
        }
    },
};
```

### 状态与受控模式

| 状态 | 显示内容 | 点击行为 |
| --- | --- | --- |
| `Idle` | 静止时的 `Content` 或 `Label` | 响应点击，先触发 `OnTrigger` 再执行 `Action` |
| `Pending` | 14 px 旋转圆环与 `PendingLabel`（未设则复用 `Label`） | 忽略点击（`aria-disabled="true"`） |
| `Success` | 彩纸迸发后显示 16 px 对勾与 `SuccessLabel`（`"Done"`） | 忽略点击，直到 `ResetAfter` 到期或调用 `Reset()` |
| `Error` | 显示 `ErrorLabel`（`"Try again"`），不喷射彩纸 | 响应点击，重试执行 `Action` |

当流程由外部状态驱动时（例如表单提交完成），可通过 `Status` 受控切换：将 `Status` 设为 `CelebrateButtonStatus.Success` 同样会触发彩纸迸发。`OnStatusChanged` 与 `OnStatusChange` 报告每次状态变化（包含 `ResetAfter` 到期自动复位；设为 `<= 0` 则持续保持直到调用 `Reset()`）。通过 `OnReady` 获取实例后，还可调用 `Celebrate()` 在不改变状态的前提下手动播放彩纸。

### 彩纸配色与飞散范围

每次迸发发射 `ParticleCount` 片彩纸（默认 `44`，同屏上限夹紧至 `0..180`），并受 `Cooldown`（默认 `1.2 s`）冷却节流。默认从当前主题强调色的三种明度、亮黄色与前景墨色组成五色加权调色板；传入 `ConfettiColors` 可替换为均匀采样的自定义配色，设置 `Seed` 可复现确定性发射轨迹。彩纸最远可达按钮上方 190 px、左右 150 px、下方 110 px，请预留空间或由外层容器裁剪。

### 内容准则

- **Label / Content**：简短动词短语标明里程碑，如 `"Ship release"`、`"Launch beta"`、`"Finish setup"`。
- **PendingLabel**：对应进行时，如 `"Shipping"`、`"Publishing"`。
- **SuccessLabel**：一两个词的结果反馈，如 `"Shipped"`、`"Published"`、`"All set"`。
- **ErrorLabel**：简短的重试提示，如 `"Try again"`、`"Retry upload"`。

### 最佳实践

- 让 `Action` 返回真实异步 `Task`，确保等待与错误状态如实反映。
- 让 `Label`、`PendingLabel` 与 `SuccessLabel` 长度相近，使宽度弹簧变化柔和自然。
- 仅用于真正有意义的里程碑，避免每次常规保存都触发庆祝。

## 动效

- 按下时按钮在 100 ms 缓出曲线内缩放到 `0.96`，松开后恢复 `1.0`。
- 状态切换时旧标签经过 2 px 模糊与 4 px 垂直位移淡出，新标签滑入，同时胶囊宽度通过临界阻尼弹簧平滑过渡。
- 进入 `Success` 时按钮在 130 ms 内轻弹至 `1.07×` 并在 330 ms 内回落，44 片彩纸以 260–600 px/s 初速度飞出、3D 翻滚飘落，并在 1.1–1.45 秒寿命的最后 350 ms 淡出。
- 遵循 `ArcThemeManager.MotionLevel`（或 `MotionLevelOverride`）：**Full** 播放按压缩放、模糊切换、弹性宽度、弹跳与彩纸；**Reduced** 以 100 ms 交叉淡变和旋转环透明度呼吸替代，不播放弹跳与彩纸；**Off** 立即切换状态。

## 无障碍与键盘

- 触发器为原生 `<button type="button">`，支持 `Tab` 聚焦与 `Enter` / `Space` 激活。`aria-label` 自动匹配当前显示文本（除非通过 `Rest["aria-label"]` 显式覆盖）。
- `Disabled` 或 `Pending` 期间设置 `aria-disabled="true"` 并屏蔽点击。
- 隐藏的 `aria-live="polite"` 区域会播报 `SuccessLabel` 与 `ErrorLabel`，同时对勾图标与文本替换确保不依赖颜色或彩纸传达结果。
- 彩纸画布设置 `aria-hidden="true"` 与 `pointer-events: none`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` | 移入或移出按钮焦点。 |
| `Enter` / `Space` | 执行 `Action`（或在 `Error` 下重试；`Pending`、`Success` 与 `Disabled` 下忽略）。 |

## 响应式与性能说明

- 固定 40 px 胶囊高度与 20 px 水平内边距，宽度随当前标签自适应。
- 彩纸粒子与等待转圈均在 `DrawingSurface` 上通过 `UIClock` 驱动绘制，零每帧 DOM 重建；最后一片彩纸淡出后帧循环自动停止。

## API 参考

`CelebrateButton` 的公开属性、回调与只读状态：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `"Ship release"` | 未提供 `Content` 时静止态显示的按钮文字。 |
| `Content` | `Node?` | `null` | 可选的自定义静止态内容节点；为空时回退至 `Label`。 |
| `PendingLabel` | `string?` | `null` | `Action` 运行期间显示在转圈旁的文本；为 `null` 时复用 `Label`。 |
| `SuccessLabel` | `string` | `"Done"` | 成功时显示在对勾旁的文本，并触发礼貌播报。 |
| `ErrorLabel` | `string` | `"Try again"` | 失败时显示的文本并触发播报；再次点击可重试 `Action`。 |
| `Action` | `Func<Task>?` | `null` | 点击后执行的异步任务；为 `null` 时直接进入 `Success`。 |
| `Status` | `CelebrateButtonStatus?` | `null` | 可选的受控状态；设为 `Success` 时触发彩纸迸发。 |
| `ParticleCount` | `int` | `44` | 每次迸发发射的彩纸数量（夹紧至 `0..180`）。 |
| `ResetAfter` | `TimeSpan?` | `null` | 可选复位延迟覆盖（`<= 0` 时停留在 `Success`/`Error` 直到调用 `Reset()`）。 |
| `ResetAfterMs` | `int` | `2400` | `ResetAfter` 为 `null` 时的毫秒级复位延迟。 |
| `Cooldown` | `TimeSpan` | `1200 ms` | 两次彩纸迸发之间的最短冷却时间。 |
| `ConfettiColors` | `IReadOnlyList<Color>?` | `null` | 可选自定义彩纸调色板；为 `null` 时使用主题五色加权调色板。 |
| `Disabled` | `bool` | `false` | 禁用交互并将按钮透明度降至 `0.52`。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选的实例级动效等级覆盖。 |
| `Seed` | `int?` | `null` | 可选随机数种子，用于可复现的彩纸发射。 |
| `OnTrigger` | `Action?` | `null` | 每次接受点击时最先触发（在 `Action` 执行前）。 |
| `OnStatusChanged` | `Action<CelebrateButtonStatus>?` | `null` | 每次状态变更时触发，传入新状态。 |
| `OnStatusChange` | `Action<CelebrateButtonStatusChangedEventArgs>?` | `null` | 每次状态变更时触发，传入旧状态、新状态及异常信息。 |
| `OnReady` | `Action<CelebrateButton>?` | `null` | 组件挂载时触发，便于调用 `Celebrate()` 或 `Reset()`。 |
| `Class` | `string?` | `null` | 合并到外层容器的 Tailwind 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的其余未匹配属性。 |
| `CurrentStatus` | `CelebrateButtonStatus` | `Idle` | 只读当前有效状态（`Status ?? internalStatus`）。 |

## 配套类型

### `CelebrateButtonStatus`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 静止状态，显示 `Content` 或 `Label`，点击执行 `Action`。 |
| `Pending` | `1` | `Action` 运行中：显示转圈与 `PendingLabel` 并忽略点击。 |
| `Success` | `2` | 操作成功：喷射彩纸并显示对勾与 `SuccessLabel`。 |
| `Error` | `3` | 操作失败：显示 `ErrorLabel` 且无彩纸，再次点击重试。 |

### `CelebrateButtonStatusChangedEventArgs`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `OldStatus` | `CelebrateButtonStatus` | `—` | 变更前的状态。 |
| `NewStatus` | `CelebrateButtonStatus` | `—` | 变更后的状态。 |
| `Error` | `Exception?` | `—` | 迁移至 `Error` 时 `Action` 抛出的异常，否则为 `null`。 |

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整按压缩放、模糊切换、宽度弹簧、弹跳与彩纸物理动效。 |
| `Reduced` | `1` | 减弱动效：100 ms 标签淡变与呼吸转圈，无彩纸与弹跳。 |
| `Off` | `2` | 关闭动效，立即切换状态且不发射彩纸。 |

## 相关组件

- [按钮](/arc/button)：适用于日常保存与提交、自带加载态的标准按钮。
- [变形确认](/arc/confirm-morph)：在原位展开为确认步骤的破坏性操作按钮。
- [滑动确认](/arc/slide-to-confirm)：用于支付或转账等场景的水平滑动确认控件。
- [反馈变形](/arc/feedback-morph)：由胶囊展开为心情评分表单并收拢为致谢胶囊的组件。

## 源码

- `src/AwA.Arc.Special.Motion/Loaders/CelebrateButton.cs`
- NuGet 包：`AwAUI.Arc.Special`
