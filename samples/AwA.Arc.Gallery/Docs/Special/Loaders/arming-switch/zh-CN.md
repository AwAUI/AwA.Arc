---
title: "待发开关"
summary: "用于高风险操作的驾驶舱风格带护盖安全开关：掀起半透明护盖，把镀铬拨杆扳过中点直到弹到位、指示灯亮起，再按住指示灯执行操作。"
---

<Demo name="ArmingSwitch" />

## 何时使用

`ArmingSwitch` 将单个高风险操作转化为一套明确的触觉仪式。采用 3D 透视投影的拉丝铝面板上，在可翻开的半透明安全护盖下方设有一根镀铬拨杆，旁边是一枚带环形按住进度条的宝石指示灯。沿铰链掀起或拖动护盖，将拨杆向上扳动直到过中点弹簧将其甩到位、指示灯闪烁亮起，再按住指示灯直到圆环填满。异步操作执行期间指示灯脉动、圆环旋转；成功后指示灯变绿并有一道金属反光扫过面板，开启 `IsAutoSafeEnabled` 时护盖会在 1.15 秒后自动落下，在落下途中把拨杆推回安全位。任何时候合上护盖都会让已待发的开关回到安全状态，与真实物理面板一致。

- **生产发布、数据库迁移与不可逆切换**：绝不能因一次误点或误按回车而触发。
- **设置中的危险区域**：单个带保护的控件承载整个决策，且页面有空间从容展示这一确认流程。
- **关键发布时刻或产品展示页面**：直观传达系统对待破坏性操作的严谨态度。

## 何时不用

- **密集工具栏或表格行内的紧凑确认**：请使用 [按住确认](/arc/hold-to-confirm) 或 [滑动确认](/arc/slide-to-confirm)。
- **与其他按钮并排的内联破坏性按钮**：请使用 [变形确认](/arc/confirm-morph) 或 [碎裂按钮](/arc/shatter-button)。
- **需要用户明确输入目标名称以防误删的场景**：请打开要求校验资源标识符的 [对话框](/arc/dialog)。
- **可随时来回切换的常规开关设置**：请使用 [开关](/arc/switch)。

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

通过 `Title` 命名操作，用 `Description` 说明影响范围，并提供 `ConfirmAction`（`Func<Task<bool>>?`）或 `OnConfirm`（`Func<bool>?`）。`ConfirmAction` 运行期间状态为 `Running`；返回 `true` 进入 `Done`，返回 `false` 或抛出异常进入 `Failed`，且开关保持待发状态以便重试。两者均为 `null` 时，按住完成即直接成功。

### 声明式 `.awaui`

```xml
@using AwA.Arc.Special

<ArmingSwitch Title="Purge the archive"
              Description="cold-storage, 1.2 TB in 18 buckets"
              HoldLabel="Hold to purge"
              RunningStatusText="Purging"
              DoneStatusText="Purged"
              ArmedHint="Press and hold the lamp to purge the archive."
              DoneHint="Archive purged. This cannot be undone."
              HoldDuration="@TimeSpan.FromMilliseconds(1800)"
              ConfirmAction="@PurgeArchiveAsync" />
```

### 编程式 C#

```csharp
using AwA.Arc.Special;

var purgeSwitch = new ArmingSwitch
{
    Title = "Purge the archive",
    Description = "cold-storage, 1.2 TB in 18 buckets",
    HoldLabel = "Hold to purge",
    RunningStatusText = "Purging",
    DoneStatusText = "Purged",
    ArmedHint = "Press and hold the lamp to purge the archive.",
    DoneHint = "Archive purged. This cannot be undone.",
    HoldDuration = TimeSpan.FromMilliseconds(1800),
    CoverColor = Color.FromRgb(0xDF, 0x3E, 0x36),
    AccentColor = Color.FromRgb(0xE5, 0x48, 0x4D),
    ConfirmAction = async () =>
    {
        var result = await storage.PurgeAsync(archive.Id);
        return result.Succeeded;
    },
    StatusChanged = e =>
    {
        if (e.NewStatus == ArmingSwitchStatus.Failed && e.Error is not null)
        {
            log.Warn(e.Error);
        }
    },
};
```

### 状态与代码驱动

| 状态 | 显示内容 |
| --- | --- |
| `Safe` | 护盖合上、拨杆处于安全位、指示灯熄灭、就绪灯规律闪烁 |
| `Open` | 安全护盖已翻起，可向上扳动拨杆 |
| `Armed` | 拨杆已扳上、指示灯亮起琥珀色并缓慢呼吸；按住指示灯开始填充圆环 |
| `Running` | `ConfirmAction` 执行期间，圆环旋转且指示灯脉动 |
| `Done` | 指示灯变绿；启用 `IsAutoSafeEnabled` 时护盖在 1.15 秒后落下并将拨杆推回 `Safe` |
| `Failed` | 指示灯闪红、面板抖动、红色圆环排空；开关保持待发，再次按住即可重试 |

标题旁的状态胶囊将图标与状态文本配对，面板下方的提示行说明下一步操作；可通过 `SafeStatusText`…`FailedStatusText` 与 `SafeHint`…`FailedHint` 按状态自定义文案。`StatusChanged` 报告每次状态迁移及失败时的异常，`OnCoverOpenChanged` 与 `OnArmedChanged` 分别跟踪护盖与拨杆状态，`OnConfirmed` 在按住完成且操作尚未启动前触发。

可通过 `OpenCover()`、`CloseCover()`、`Arm()` 和 `MakeSafe()` 在代码中驱动状态机。设置 `IsLocked = true` 会保持三个部件可聚焦但拒绝一切操作：尝试操作时护盖会晃动并播报 `"The switch is locked."`。

### 强调色、护盖色与组合属性

默认情况下，按住圆环使用 `--arc-accent`，半透明 3D 护盖基于该强调色自动限制明度区间，以保证在浅色与深色外观下均清晰通透。可通过 `AccentColor` 与 `CoverColor` 单独指定颜色（例如为删除操作使用安全红）。与其他 AwA.Arc 控件一致，根节点支持 `Class` 与 `Rest` 属性透传。

本组件及其样式表引用的设计令牌：`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`。

### 内容准则

- **Title**：描述动作本身而非产品名，例如 `"Ship to production"`、`"Purge the archive"`。
- **Description**：用一行交代确切作用范围：服务与版本、区域或数据规模。
- **HoldLabel**：以 `"Hold to"` 加动词开头，同时作为指示灯的 `aria-label`。
- **状态文字与提示**：用于发布以外的流程时请同步修改，使状态胶囊（`"Purging"`）与底部提示（`"Purging 18 cold-storage buckets."`）语义一致。

### 最佳实践

- 它提供的是操作阻力而非权限校验——请在 `ConfirmAction` 内部执行服务端鉴权，未通过时返回 `false`。
- 返回真实的异步 `Task<bool>`，确保 `Running` 状态如实反映执行进度。
- 一次性危险操作建议开启 `IsAutoSafeEnabled`；仅当需要连续多次触发时再将其关闭。

## 动效

- 单一 `UIClock` 帧循环以 240 Hz 子步弹簧驱动所有部件，全程零 DOM 重建，静止或离开屏幕时自动休眠。
- 悬停时面板朝指针轻微倾斜，固定光源让拉丝纹路、盖板反光与投影随角度实时滑动。
- 拖动护盖时盖沿紧跟指针，超过上限呈橡皮筋阻尼并在松手时保留速度；悬停或聚焦时盖板轻抬 5°。
- 拨杆在越过中点前 1:1 跟随指针，越过后由过中点弹簧在约 65 ms 内甩到位。待发时指示灯模拟灯丝两次闪烁后进入呼吸；按住时镜片下压并填充圆环；成功时绿灯配金属扫光，失败时红灯闪烁并带动面板抖动。
- 遵循 `ArcThemeManager.MotionLevel`（或实例级 `MotionLevel`）：**Full** 播放完整弹簧、倾斜、灯丝闪烁与扫光；**Reduced** 直接切换姿态并使用简单淡变与线性进度填充；**Off** 立即到位，但仍保留定时按住保护机制。

## 无障碍与键盘

- 根节点暴露 `role="group"`，以 `Title` 作为 `aria-label`。三个真实可聚焦命中区域叠加在 `DrawingSurface` 画布上方，按逻辑顺序参与 Tab 导航（护盖 → 开关 → 指示灯）。
- 护盖按钮实时同步 `aria-expanded` 与 `aria-label`（`"Lift the safety cover"` / `"Close the safety cover"`）；拨杆暴露 `role="switch"`、`aria-label`（`"{ArmLabel} switch"`）和 `aria-checked`；指示灯以 `HoldLabel` 作为 `aria-label`。
- 每个部件均将 `aria-description` 设为 `CurrentHint`。`"Lift the cover first."` 或 `"The switch is locked."` 等拒绝提示会临时替换提示行约 1.9 秒，并写入 `Announcements` 与礼貌型 `aria-live` 区域。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 依次在护盖、拨杆和指示灯之间切换焦点。 |
| 护盖上的 `Enter` / `Space` | 掀起或合上护盖（合上会让已待发的拨杆回到 `Safe`）。 |
| 护盖上的 `ArrowUp` / `ArrowDown` | 掀起（`ArrowUp`）或合上（`ArrowDown`）护盖。 |
| 拨杆上的 `Enter` / `Space` | 待发或复位拨杆；护盖未掀开时拨杆会轻撞盖板并提示先掀开护盖。 |
| 拨杆上的 `ArrowUp` / `ArrowDown` | 待发（`ArrowUp`）或复位（`ArrowDown`）拨杆。 |
| 在指示灯上按住 `Enter` 或 `Space` | 在 `HoldDuration` 内填满圆环并执行 `ConfirmAction`；提前松开则排空圆环。 |
| `Escape` | 取消当前按住、合上护盖并复位拨杆（`Running` 期间忽略）。 |

## 响应式与性能说明

- 面板按比例绘制，最大宽度 560 px，护盖、拨杆、指示灯、螺丝与刻字在任意 DPI 下保持清晰，刻字字号不低于 9 px。
- 宽度达到 720 px 时标题、状态胶囊与提示列于面板旁；低于 720 px 改为上下堆叠，低于 420 px 收紧内边距。
- 所有帧更新均通过 `DrawingSurfaceElement.InvalidatePaint()` 完成，无每帧 DOM 重建。

## API 参考

`ArmingSwitch` 的公开属性、回调与只读状态：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Release to production"` | 显示的主标题，同时作为分组的 `aria-label`。 |
| `Description` | `string` | `""` | 标题下方的可选单行说明文字。 |
| `ArmLabel` | `string` | `"Arm"` | 面板上待发位刻字，以及拨杆无障碍名称前缀。 |
| `SafeLabel` | `string` | `"Safe"` | 面板上安全位刻字。 |
| `HoldLabel` | `string` | `"Hold to release"` | 指示灯旁刻字，同时作为按住按钮的无障碍名称。 |
| `ReadyLabel` | `string` | `"Ready"` | 就绪指示灯旁刻字。 |
| `SafeStatusText` | `string` | `"Safe"` | `Safe` 状态下的胶囊文本。 |
| `OpenStatusText` | `string` | `"Cover up"` | `Open` 状态下的胶囊文本。 |
| `ArmedStatusText` | `string` | `"Armed"` | `Armed` 状态下的胶囊文本。 |
| `RunningStatusText` | `string` | `"Running"` | `Running` 状态下的胶囊文本。 |
| `DoneStatusText` | `string` | `"Done"` | `Done` 状态下的胶囊文本。 |
| `FailedStatusText` | `string` | `"Failed"` | `Failed` 状态下的胶囊文本。 |
| `SafeHint` | `string` | `"Lift the cover to start."` | `Safe` 状态下的底部提示文本。 |
| `OpenHint` | `string` | `"Flip the switch up to arm it."` | `Open` 状态下的底部提示文本。 |
| `ArmedHint` | `string` | `"Press and hold the lamp to run it."` | `Armed` 状态下的底部提示文本。 |
| `RunningHint` | `string` | `"Running the action."` | `Running` 状态下的底部提示文本。 |
| `DoneHint` | `string` | `"Finished. Lift the cover to run it again."` | `Done` 状态下的底部提示文本。 |
| `FailedHint` | `string` | `"It did not go through. Hold the lamp to try again."` | `Failed` 状态下的底部提示文本。 |
| `HoldDuration` | `TimeSpan` | `1200 ms` | 按住指示灯所需时长（限制在 `300 ms..6000 ms`，默认 `1200 ms`）。 |
| `HoldDurationMs` | `int` | `1200` | `HoldDuration` 的毫秒别名属性。 |
| `IsAutoSafeEnabled` | `bool` | `true` | 成功后 1.15 秒自动落下护盖并将开关推回 `Safe`。 |
| `IsLocked` | `bool` | `false` | 锁定护盖、拨杆与指示灯但保留可聚焦性；尝试操作会晃动护盖并拒绝。 |
| `AccentColor` | `Color?` | `null` | 按住圆环的可选颜色；`null` 时使用主题强调色。 |
| `CoverColor` | `Color?` | `null` | 半透明 3D 护盖及其投影的可选颜色；`null` 时从主题强调色派生。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的实例级动效等级覆盖；`null` 时跟随 `ArcThemeManager`。 |
| `ConfirmAction` | `Func<Task<bool>>?` | `null` | 按住完成后执行的异步操作。`true` 进入 `Done`；`false` 或异常进入 `Failed`；`null` 立即成功。 |
| `OnConfirm` | `Func<bool>?` | `null` | 当 `ConfirmAction` 为 `null` 时使用的同步确认回调。 |
| `OnConfirmed` | `Action?` | `null` | 按住完成时、执行 `ConfirmAction` 前触发。 |
| `OnStatusChanged` | `Action<ArmingSwitchStatus>?` | `null` | 状态变化后触发，传入新的 `ArmingSwitchStatus`。 |
| `StatusChanged` | `Action<ArmingSwitchStatusChangedEventArgs>?` | `null` | 状态变化后触发，传入旧状态、新状态与异常信息。 |
| `OnCoverOpenChanged` | `Action<bool>?` | `null` | 护盖掀起或合上时触发。 |
| `OnArmedChanged` | `Action<bool>?` | `null` | 拨杆扳至待发或回到安全位时触发。 |
| `OnReady` | `Action<ArmingSwitch>?` | `null` | 组件挂载完成时触发，便于调用 `OpenCover()`、`CloseCover()`、`Arm()` 或 `MakeSafe()`。 |
| `Class` | `string?` | `null` | 合并到根节点上的 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的其余未匹配属性。 |
| `Status` | `ArmingSwitchStatus` | `Safe` | 只读当前状态。 |
| `IsCoverOpen` | `bool` | `false` | 只读护盖是否掀起。 |
| `IsArmed` | `bool` | `false` | 只读拨杆是否已待发。 |
| `IsRunning` | `bool` | `false` | 只读 `ConfirmAction` 是否正在运行。 |
| `CurrentHint` | `string` | `"Lift the cover to start."` | 只读当前提示文本或临时拒绝消息。 |
| `LastError` | `Exception?` | `null` | 只读最近一次失败的 `ConfirmAction` 异常。 |
| `Announcements` | `IReadOnlyList<string>` | `[]` | 只读无障碍播报记录列表。 |

## 配套类型

### `ArmingSwitchStatus`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Safe` | `0` | 护盖合上，开关处于安全状态。 |
| `Open` | `1` | 护盖已掀起，开关仍处于安全状态。 |
| `Armed` | `2` | 拨杆已向上扳到位且指示灯亮起：按住指示灯即可执行操作。 |
| `Running` | `3` | 按住完成，`ConfirmAction` 正在运行。 |
| `Done` | `4` | 操作成功。指示灯保持绿色，直到护盖落下或再次掀起。 |
| `Failed` | `5` | 操作失败。开关保持待发，再次按住指示灯可重试。 |

### `ArmingSwitchStatusChangedEventArgs`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `OldStatus` | `ArmingSwitchStatus` | `—` | 迁移前的状态。 |
| `NewStatus` | `ArmingSwitchStatus` | `—` | 迁移后的状态。 |
| `Error` | `Exception?` | `—` | 迁移至 `Failed` 时 `ConfirmAction` 抛出的异常，否则为 `null`。 |

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理、3D 倾斜、灯丝闪烁与扫光动画。 |
| `Reduced` | `1` | 减弱动效：直接切换姿态并使用简单淡变，无弹簧与抖动。 |
| `Off` | `2` | 关闭动效，状态切换立即到位，同时保留定时按住保护。 |

## 相关组件

- [按住确认](/arc/hold-to-confirm)：用于破坏性操作的紧凑按住确认按钮。
- [滑动确认](/arc/slide-to-confirm)：用于常规重要操作的水平滑动确认轨道。
- [挂锁开关](/arc/padlock-toggle)：用于可逆隐私与安全状态的拉丝钢挂锁开关。
- [变形确认](/arc/confirm-morph)：在原位展开为确认提示的破坏性按钮。

## 源码

- `src/AwA.Arc.Special.Motion/Loaders/ArmingSwitch.cs`
- NuGet 包：`AwAUI.Arc.Special`
