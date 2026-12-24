---
title: "Undo toast"
summary: "用于可撤回操作的悬浮提示条：带 28 px 矢量倒计时圆环、悬停/聚焦自动暂停、Ctrl/Cmd+Z 快捷键、滑动关闭物理效果及“已恢复”形变确认。"
---

<Demo name="UndoToast" />

## 何时使用

`UndoToast` 让用户的操作立即生效，同时在几秒内保留一条便捷的撤回通道。它会以过去时展示刚刚发生的操作（如 `"Conversation archived"`）、一个倒数整秒的 28 px 矢量圆环、**撤销**按钮和关闭按钮。只要指针悬停在提示条上或键盘焦点进入内部，倒计时会自动暂停（圆环同步变暗），移开后再无缝继续；提示显示期间还支持全局 `Ctrl+Z` / `Cmd+Z` 快捷撤回（自动避让正在聚焦的文本输入框）以及带橡皮筋回弹的水平/向下滑动关闭。

- **归档、移动或批量标记消息**：行项目立刻移除，点击撤销即可原位恢复。
- **从看板、播放列表或购物车中删除条目**：不打断正常操作流程，同时消除误触焦虑。
- **低成本可逆批量操作**：如 `"12 messages marked as read"` 或 `"3 files moved to Archive"`。

## 何时不用

- **不可逆的高危操作**（如永久删除或正式外发消息）：请先使用[确认浮层 (Confirm popover)](/arc/confirm-popover)或[对话框 (Dialog)](/arc/dialog)二次确认。
- **无需撤回能力的普通状态提示**：请使用[轻提示 (Toast)](/arc/toast)或[提示卡片 (Toast card)](/arc/toast-card)。
- **需要同时堆叠多条通知**：单个 `UndoToast` 只承载最近一次可撤回操作（新调用会以 `Replaced` 替换旧条）；多条通知队列请使用[轻提示 (Toast)](/arc/toast)。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Surfaces 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Special

<UndoToast DefaultOpen="false"
           Duration="@TimeSpan.FromSeconds(5)"
           IsCountdownVisible="true"
           IsShortcutEnabled="true"
           ShowUndoConfirmation="true"
           OnReady="@HandleToastReady"
           OnUndo="@RestoreArchivedThread" />
```

### C# 代码用法与 `ShowAsync`

```csharp
using AwA.Arc.Special;

UndoToast? toast = null;

var view = new UndoToast
{
    DefaultOpen = false,
    Duration = TimeSpan.FromSeconds(5),
    OnReady = instance => toast = instance,
};

async Task ArchiveThreadAsync(ThreadItem thread, int index)
{
    inbox.RemoveAt(index);
    if (toast is not null && await toast.ShowAsync("对话已归档"))
    {
        inbox.Insert(index, thread);
        return;
    }

    await apiClient.ArchiveAsync(thread.Id);
}
```

### 倒计时、原地替换与确认形变

- **倒计时与自动暂停**：`Duration` 默认 5 秒（设 `IsCountdownVisible="false"` 可隐藏 28 px 圆环同时保留后台计时；设 `ShowProgressBar="true"` 可在底部增加与倒计时同步的细进度条）。指针悬停、焦点在内部或手指拖动期间均不消耗倒计时。
- **原地替换**：在提示条仍打开时再次调用 `Show(...)` 或 `ShowAsync(...)`，提示条外壳留在原位，上一次待处理任务以 `UndoToastCloseReason.Replaced` 结束（即保留生效），并重新开始新文案与圆环倒计时。
- **撤回确认形变**：开启 `ShowUndoConfirmation="true"`（默认）时，点击撤销或触发快捷键会先将按钮平顺过渡为对勾 + `"Restored"` 确认态，随后优雅退场。

## 结构与状态

1. **倒计时圆环**（`IsCountdownVisible`）：`DrawingSurface` 绘制的 28 px 矢量圆环，顺时针消耗并在圆心显示等宽剩余秒数。
2. **操作说明**（`Message`）：过去时描述文案，在 280–416 px 宽度内最多两行并支持省略号截断。
3. **撤销按钮**（`UndoText`）：强调色幽灵按钮，点击后形变为对勾 + `"Restored"` 确认文本。
4. **关闭按钮**：28 px 圆形 `X` 按钮，点击后以 `UndoToastCloseReason.Dismissed` 立即关闭并保留操作。

### 关闭原因（`UndoToastCloseReason`）

| 枚举值 | 触发条件 | 后续动作 |
| --- | --- | --- |
| `Undone` | 撤销按钮、`Ctrl+Z` / `Cmd+Z` 或 `Undo()` | 撤回操作（`ShowAsync` 返回 `true`） |
| `TimedOut` | 倒计时归零结束 | 确认保留操作（`ShowAsync` 返回 `false`） |
| `Dismissed` | 关闭按钮、`Escape`、滑动关闭、`Dismiss()` 或 `IsOpen = false` | 确认保留操作（`ShowAsync` 返回 `false`） |
| `Replaced` | 打开期间再次调用 `Show()` / `ShowAsync()` | 原先操作保留生效（`ShowAsync` 返回 `false`） |
| `Programmatic` | 调用 `Close()` | 代码主动关闭 |

### 内容准则

`Message` 采用“对象在前 + 已完成状态”的简洁表述（如 `"对话已归档"`、`"3 个文件已移至归档"`），`UndoText` 保持简短动词（`"撤销"` / `"Undo"`）。

### 组合与通用属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **入场与退场**：从下方 16 px、96% 缩放及轻微模糊处沿弹簧升起并在 240 ms 内淡入；退场时下沉 8 px 缩至 97% 并在 180 ms 内淡出。退场中途再次调用 `Show()` 会从当前位置平滑反向恢复。
- **暂停与滑动关闭**：暂停时倒计时圆环在 160 ms 内从 100% 平滑降至 50% 不透明度；开启 `IsSwipeToDismissEnabled` 后支持水平/向下拖拽的橡皮筋阻尼与速度甩出。
- 遵循 `ArcThemeManager.MotionLevel`（及 `MotionLevel`）：**Full** 播放弹簧入退场、模糊、滑动物理与确认形变；**Reduced** 仅做 120 ms 纯透明度淡入淡出；**Off** 立即显隐但倒计时照常运行。全程零每帧 DOM 重建。

## 无障碍与键盘

- 表面容器设置 `role="status"`、`aria-live="polite"`、`aria-label`（内容为 `Message`），并通过 `aria-description` 提示平台撤销快捷键（`"Press Ctrl+Z to undo"` 或 `"Press ⌘Z to undo"`）。
- 撤销按钮名称自动拼接操作消息（`"Undo: Conversation archived"`），关闭按钮为 `"Dismiss"`；装饰性倒计时圆环设置 `aria-hidden="true"`，避免每秒重复打扰屏幕阅读器。
- 焦点在提示条内部期间倒计时自动暂停，保障键盘用户拥有充裕的操作时间。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在提示表面、撤销按钮与关闭按钮间移动焦点 |
| `Enter` / `Space` | 激活聚焦的撤销或关闭按钮 |
| `Escape`（焦点在提示内） | 关闭提示条并保留原操作（`UndoToastCloseReason.Dismissed`） |
| `Ctrl+Z` / `Cmd+Z`（显示期间全局生效） | 撤销当前操作（若当前聚焦在文本输入框则不拦截） |

## API 参考

`UndoToast` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AutoStart` | `bool` | `true` | 显示期间是否自动推进倒计时。 |
| `DefaultOpen` | `bool` | `true` | `IsOpen` 为 `null` 时的初始显示状态；配合 `Show()` / `ShowAsync()` 驱动时请设为 `false`。 |
| `Duration` | `TimeSpan` | `5s` | 允许撤销的倒计时长（悬停、聚焦或拖拽期间暂停计时）。 |
| `IsCountdownVisible` | `bool` | `true` | 是否显示带居中整秒数字的 28 px 矢量倒计时圆环。 |
| `IsOpen` | `bool?` | `null` | 受控显示状态；留 `null` 用于非受控或 `ShowAsync()` 命令式调用。 |
| `IsShortcutEnabled` | `bool` | `true` | 打开期间是否监听全局 `Ctrl+Z` / `Cmd+Z` 撤销快捷键（自动避让文本输入框）。 |
| `IsSwipeToDismissEnabled` | `bool` | `true` | 是否启用带橡皮筋物理阻尼的水平/向下滑动关闭手势。 |
| `Labels` | `UndoToastLabels` | `UndoToastLabels` | 本地化无障碍文本与确认态文案配置。 |
| `MaxToastWidth` | `double` | `416` | 提示条最大宽度（逻辑像素）。 |
| `Message` | `string` | `"Conversation archived"` | 默认操作摘要文本（建议使用过去时）。 |
| `MinToastWidth` | `double` | `280` | 提示条最小宽度（逻辑像素）。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选实例级动效等级覆盖。 |
| `ReopenText` | `string` | `"Trigger toast"` | 当 `ShowReopenTrigger` 为 `true` 时关闭状态下重开胶囊按钮的标签。 |
| `ShowProgressBar` | `bool` | `false` | 是否在底部绘制与倒计时同步的细进度发丝线。 |
| `ShowReopenTrigger` | `bool` | `false` | 关闭后是否保留紧凑的重开触发按钮；默认 `false` 完全折叠不占空间。 |
| `ShowUndoConfirmation` | `bool` | `true` | 撤销后退场前是否短暂播放对勾 + `"Restored"` 确认形变。 |
| `UndoCommand` | `ICommand?` | `null` | 撤销时执行的可选 `ICommand`。 |
| `UndoCommandParameter` | `object?` | `null` | 传递给 `UndoCommand` 的参数。 |
| `UndoText` | `string` | `"Undo"` | 撤销按钮标签文本。 |
| `OnClosed` | `Action<UndoToastCloseReason>?` | `null` | 关闭时触发，传入关闭原因枚举。 |
| `OnClosedDetailed` | `Action<UndoToastClosedEventArgs>?` | `null` | 关闭时触发，传入含原因与消息文本的完整参数。 |
| `OnReady` | `Action<UndoToast>?` | `null` | 挂载后触发，便于持有实例调用 `Show()`、`ShowAsync()`、`Undo()`、`Dismiss()` 或 `Close()`。 |
| `OnUndo` | `Action?` | `null` | 执行撤销时触发。 |
| `Class` | `string?` | `null` | 合并到外层容器的额外 CSS 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `DisplaySeconds` | `int` | `只读` | 圆环中心当前显示的整秒倒计时数值。 |
| `IsPaused` | `bool` | `只读` | 因悬停、内部聚焦或拖动而处于暂停状态时为 `true`。 |
| `IsShowing` | `bool` | `只读` | 当前是否正在展示可撤销提示。 |
| `Progress` | `double` | `只读` | 当前倒计时线性已过比例（`[0, 1]`）。 |
| `Remaining` | `TimeSpan` | `只读` | 剩余可撤销时间（关闭时为 `TimeSpan.Zero`）。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧入退场、模糊淡化、滑动物理与确认形变动画。 |
| `Reduced` | `1` | 仅保留短时透明度淡入淡出，无位移缩放或甩出动效。 |
| `Off` | `2` | 关闭过渡动画，立即显隐，倒计时逻辑照常运行。 |

### `UndoToastCloseReason` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `TimedOut` | `0` | 倒计时自然结束，操作保留生效（`Timeout` 为其别名）。 |
| `Timeout` | `0` | `TimedOut` 的向后兼容别名。 |
| `Undone` | `1` | 由撤销按钮、`Ctrl/Cmd+Z` 或 `Undo()` 触发，需撤回该操作。 |
| `Dismissed` | `2` | 由关闭按钮、`Escape`、滑动关闭、`Dismiss()` 或 `IsOpen = false` 关闭，操作保留。 |
| `Replaced` | `3` | 被新的 `Show()` / `ShowAsync()` 调用原地替换，前一条操作保留生效。 |
| `Programmatic` | `4` | 由 `Close()` 以编程方式关闭。 |

### `UndoToastClosedEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Reason` | `UndoToastCloseReason` | `—` | 关闭原因；仅当为 `Undone` 时表示需要撤回原操作。 |
| `Message` | `string?` | `null` | 提示条展示的操作摘要文本。 |
| `IsUndone` | `bool` | `计算属性` | `Reason == UndoToastCloseReason.Undone` 时为 `true`。 |
| `ReasonName` | `string` | `计算属性` | 规范化原因名称（`"TimedOut"`、`"Undone"`、`"Dismissed"`、`"Replaced"`、`"Programmatic"`）。 |

### `UndoToastLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Dismiss` | `string` | `"Dismiss"` | 关闭按钮的无障碍名称。 |
| `UndoName` | `Func<string, string, string>` | `"Undo: {1}"` | 结合按钮文本与操作摘要生成撤销按钮无障碍名称的委托。 |
| `ShortcutHint` | `Func<string, string>` | `"Press {0} to undo"` | 提示表面的快捷键无障碍描述生成委托。 |
| `Restored` | `string` | `"Restored"` | 开启确认形变时，点击撤销后短暂显示的确认文案。 |

## 相关组件

- [确认浮层 (Confirm popover)](/arc/confirm-popover)：不可逆危险操作的锚定二次确认浮层。
- [轻提示 (Toast)](/arc/toast)：无需撤销倒计时的轻量通知。
- [提示卡片 (Toast card)](/arc/toast-card)：结构化富文本通知卡片。

## 源码

- `src/AwA.Arc.Special.Surfaces/Messages/UndoToast.cs`
- NuGet 包：`AwAUI.Arc.Special`
