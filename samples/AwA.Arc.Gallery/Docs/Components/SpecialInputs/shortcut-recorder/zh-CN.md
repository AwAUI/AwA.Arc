---
title: "快捷键录入"
summary: "点击即可录制的键盘快捷键控件，支持跨平台键帽展示、实时修饰键预览、冲突检测确认与系统保留快捷键警示。"
---

<Demo name="Interactive ShortcutRecorder" />

## 何时使用

`ShortcutRecorder` 让用户通过直接按下物理组合键来设置快捷键，而无需手动拼写按键名称。控件会根据目标平台渲染对应的键帽徽章（macOS 的 `⌃ ⌥ ⇧ ⌘` 符号或 Windows/Linux 的 `Ctrl Alt Shift Win` 标签），校验修饰键要求，检测与已有 `Bindings` 或浏览器/操作系统保留键的冲突，并提供内联的「仍然使用」/「取消」确认以及一键恢复默认（`ResetValue` / `ResetShortcut`）能力。

- **桌面与生产力应用的快捷键偏好设置**：让用户在设置页中重映射「命令面板」或「打开文件」，通过 `Bindings` 实时捕获冲突并借助 `OnValueChanged.Replaced` 自动解除被替换命令的旧绑定。
- **开发者工具、IDE 与查询控制台**：基于 `PhysicalKey` 一致捕获物理按键组合（例如 `⌥K` 稳定记录为 `Alt+K`），并在运行时通过 `ShortcutFormatter.Matches` 精确匹配按键事件。
- **实时速查表与帮助面板**：使用 `FormattedShortcut`（`"⌘⇧K"` / `"Ctrl+Shift+K"`）和 `SpokenShortcut`（`"Command Shift K"`）动态展示当前生效的快捷键。
- **一键还原默认键位**：设置 `ResetValue` 或 `ResetShortcut`，当当前值与默认值不同时自动显示复位按钮。

## 何时不用

- **仅用于菜单或提示中的只读快捷键标签**：请使用 [键盘按键](/arc/kbd) 展示不可编辑的静态键帽。
- **按名称搜索并执行操作**：请使用 [命令面板](/arc/command-palette)，不依赖用户记忆或重新绑定快捷键。
- **纯触控设备界面**：无实体键盘无法录入修饰组合键，应改用按钮或 [选择器](/arc/select)。
- **普通文本或宏名称输入**：请使用 [文本输入框](/arc/input) 或 [搜索框](/arc/search-field)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时执行：
ArcTheme.Attach(root);
```

### `.awaui` 声明式写法

```xml
@using AwA.Arc

<ShortcutRecorder Label="命令面板"
                  DefaultShortcut="mod+k"
                  ResetShortcut="mod+k"
                  Description="在应用任意界面按下即可呼出命令面板。" />
```

### C# 组件写法

```csharp
using AwA.Arc;

var platform = ShortcutFormatter.CurrentPlatform;

var recorder = new ShortcutRecorder
{
    Label = "全局搜索",
    Value = ShortcutFormatter.Parse("mod+shift+f", platform),
    ResetValue = ShortcutFormatter.Parse("mod+shift+f", platform),
    Bindings =
    [
        new ShortcutBinding("mod+k", "命令面板", platform),
        new ShortcutBinding("mod+s", "保存", platform),
    ],
    OnValueChanged = change =>
    {
        if (change.Replaced is { } replaced)
        {
            Console.WriteLine($"已从「{replaced.Label}」重新分配为 {change.NewShortcut}");
        }
    },
};
```

### 结构

1. **字段标签**（`data-slot="arc-shortcut-label"`）：位于外框上方的可选可见标签；将 `IsLabelVisible` 设为 `false` 可仅向辅助技术保留标签。
2. **录入外框**（`data-slot="arc-shortcut-recorder"`）：圆角表单外壳，录制时亮起强调色焦点环，存在待确认冲突时显示警告色边框。
3. **录制胶囊与实时键帽**：可聚焦按钮区域，录制中显示呼吸指示灯与 `RecordingPlaceholder`（`"Press keys"`），按住修饰键时实时亮起预览键帽，平时展示已录入键帽或 `Placeholder`（`"Record shortcut"`）。
4. **重置与清除按钮**：位于右侧的操作图标按钮（`data-slot="arc-shortcut-reset"` 与 `data-slot="arc-shortcut-clear"`），在非录制状态下当值与默认值不同或非空时显示。
5. **状态消息行**（`data-slot="arc-shortcut-message"`）：位于外框下方的单槽消息行，按优先级依次展示：冲突提示（带警告圆点及 `UseAnywayText`/`CancelText` 按钮）、缺少修饰键提示、`RecordingHint` 或 `Description`。

### 多键位联动与冲突处理

通过 `Bindings` 传入当前应用已占用的快捷键列表。若用户录入了已被占用的组合键，或录入了浏览/系统保留组合键（如 `mod+W`、`mod+C`、`mod+V`，可通过 `IsReservedWarningEnabled` 控制），组件会进入待确认冲突状态并触发轻微晃动，在下方显示「仍然使用」和「取消」按钮。点击「仍然使用」将提交新快捷键并在 `OnValueChanged.Replaced` 中返回被顶替的绑定，方便宿主同步解绑原操作。

<Demo name="Keybindings settings studio" />

### 平台键帽规范与修饰键约束

`Platform` 控制键帽展示风格及 `"mod"` 修饰符映射：`ShortcutPlatform.Mac` 渲染 `⌃ ⌥ ⇧ ⌘` 符号并将 `mod` 解析为 Command（`Meta`）；`ShortcutPlatform.Other` 渲染 `Ctrl Alt Shift Win` 文字标签并将 `mod` 解析为 `Control`。留空（`null`）时通过 `ShortcutFormatter.CurrentPlatform` 自动识别运行平台。若允许单键快捷键，可将 `IsModifierRequired` 设为 `false`（`F1–F24` 功能键始终允许单独录入）。

<Demo name="Platform keycap conventions" />

### 组合与通用属性

所有 AwA.Arc 控件均支持通用组合钩子：`Class` 合并根节点样式类，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`OnReady` 回调暴露组件实例以调用 `StartRecording()`、`StopRecording()`、`Clear()`、`Reset()`、`ConfirmConflict()` 与 `CancelConflict()`。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-md`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **指示灯呼吸、错峰弹入与拒止晃动**：均通过 `ShortcutRecorderAnimator` 结合 `SetStyleOverride` / `SetVisualOverride` 命令式驱动，实现零逐帧 DOM 重建，且在停止录制、动画落定或卸载后零残留定时器。
- **提交落定态**：成功录入后 `IsSettled` 会在 `Full` 与 `Reduced` 模式下保持 700 ms（`SettleHoldMs`）的按下高亮反馈。
- **动效等级响应**：遵循 `MotionLevel` 覆盖或 `ArcThemeManager.MotionLevel`：**Full** 播放录制指示灯呼吸脉冲、35 ms 间隔键帽弹入与冲突弹簧晃动；**Reduced** 移除空间晃动与错峰延迟，改用轻量淡变；**Off** 立即切换且不启动定时器。

## 无障碍与键盘

- **ARIA 属性与实时播报**：录制中设置 `aria-pressed`，按钮的 `aria-label` 自动拼接 `Label` 与 `SpokenShortcut`，`aria-description` 关联消息行内容，并通过隐藏的 `aria-live="polite"`（`aria-atomic="true"`）实时区域（`data-slot="arc-shortcut-live"`）播报开始/取消录制、成功设置、修饰键提示与冲突警示。
- **隐藏可见标签**：当表格列头或外层标题已标明操作名称时，可设置 `IsLabelVisible="false"` 隐藏视觉标签同时保留读屏器名称。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Enter` / `Space`（空闲态） | 聚焦并开始录制新的组合键。 |
| 修饰键 + 按键（录制态） | 按 `PhysicalKey` 捕获物理组合键，执行修饰键与冲突检查后提交或提示确认。 |
| `Escape`（录制态） | 取消本次录制并保留原有快捷键。 |
| `Backspace` / `Delete` | 清除当前已录入的快捷键（录制态或空闲聚焦态均可触发）。 |
| `Tab` / `Shift+Tab` | 退出录制且不录入 `Tab`，将焦点移向下一个控件（或进入冲突确认按钮）。 |

## API 参考

`ShortcutRecorder` 的公开属性、回调与运行时只读状态：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CancelText` | `string` | `"Cancel"` | 保留原有快捷键的冲突操作文案。 |
| `ClearText` | `string` | `"Clear shortcut"` | 清除图标按钮的无障碍名称。 |
| `DefaultShortcut` | `string` | `""` | 非受控模式下的初始快捷键字符串。 |
| `DefaultValue` | `KeyGesture?` | `null` | 非受控模式下的初始强类型手势。 |
| `Description` | `string?` | `null` | 当无录制提示、修饰键提醒或冲突时显示在框下的辅助文案。 |
| `Disabled` | `bool` | `false` | 禁用交互与快捷键录制。 |
| `IsLabelVisible` | `bool` | `true` | 为 `false` 时隐藏可见标签，仅保留给辅助技术朗读。 |
| `IsModifierRequired` | `bool` | `true` | 是否要求包含 `⌘`、`Ctrl` 或 `⌥`/`Alt`（`F1–F24` 始终允许）。 |
| `IsReservedWarningEnabled` | `bool` | `true` | 是否对浏览器/系统保留快捷键（如 `mod+W`、`mod+C`、`mod+V`）发出警示。 |
| `Label` | `string?` | `null` | 可选字段标签及无障碍名称前缀。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选动效等级覆盖（`Full`、`Reduced`、`Off`）。 |
| `Placeholder` | `string?` | `"Record shortcut"` | 未设置快捷键时显示的占位文案。 |
| `Platform` | `ShortcutPlatform?` | `null` | 指定键帽平台规范（`Mac` 或 `Other`）；为 `null` 时自动检测宿主系统。 |
| `RecordingHint` | `string` | `"Esc to cancel, Backspace to clear"` | 录制中显示在输入框下方的操作提示。 |
| `RecordingPlaceholder` | `string` | `"Press keys"` | 录制中且尚未按下修饰键时显示的提示文本。 |
| `ResetShortcut` | `string?` | `null` | `ResetValue` 的便捷字符串形式（如 `"mod+k"`）。 |
| `ResetValue` | `KeyGesture?` | `null` | 点击重置按钮时恢复的默认手势。 |
| `Shortcut` | `string?` | `null` | 向后兼容的受控快捷键字符串（如 `"Cmd+K"`）。 |
| `UseAnywayText` | `string` | `"Use anyway"` | 确认采用冲突快捷键的操作文案。 |
| `Value` | `KeyGesture?` | `null` | 受控强类型快捷键手势。 |
| `Bindings` | `IReadOnlyList<ShortcutBinding>?` | `null` | 已占用的快捷键列表；撞键时提示「仍然使用」/「取消」。 |
| `OnReady` | `Action<ShortcutRecorder>?` | `null` | 组件首次挂载完成时触发的实例回调。 |
| `OnValueChanged` | `Action<ShortcutRecorderValueChange>?` | `null` | 包含新旧手势、规范字符串及被替换绑定 `Replaced` 的详细变更回调。 |
| `ShortcutChanged` | `Action<string>?` | `null` | 以规范快捷键字符串触发的回调（清空时为空串）。 |
| `ValueChanged` | `Action<KeyGesture?>?` | `null` | 录制的 `KeyGesture` 变化时触发的回调。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `ActiveCaps` | `IReadOnlyList<ShortcutKeyCap>` | `not extracted` | 只读当前展示的键帽列表（含录制中实时修饰键、冲突预览或当前值）。 |
| `CurrentGesture` | `KeyGesture?` | `not extracted` | 只读当前录制的 `KeyGesture`。 |
| `CurrentShortcut` | `string` | `not extracted` | 只读规范化快捷键字符串（清空时为空串）。 |
| `EffectivePlatform` | `ShortcutPlatform` | `not extracted` | 只读实际生效的 `ShortcutPlatform`。 |
| `FormattedShortcut` | `string` | `not extracted` | 只读平台格式化展示字符串（如 `"⌘⇧K"` 或 `"Ctrl+Shift+K"`）。 |
| `HasPendingConflict` | `bool` | `not extracted` | 只读状态，指示是否有冲突正等待用户确认。 |
| `IsBreathing` | `bool` | `not extracted` | 只读状态，指示录制指示灯是否正在呼吸闪烁。 |
| `IsRecording` | `bool` | `not extracted` | 只读状态，指示录入器是否正在监听按键。 |
| `IsSettled` | `bool` | `not extracted` | 只读状态，提交后的 700 ms 高亮保持期内为 `true`。 |
| `IsShaking` | `bool` | `not extracted` | 只读状态，指示冲突/错误晃动弹簧是否正在运行。 |
| `LastAnnouncement` | `string` | `not extracted` | 只读最近一次实时区域播报文本。 |
| `MessageText` | `string?` | `not extracted` | 只读当前显示在框下的提示消息。 |
| `Palette` | `ShortcutRecorderPalette` | `not extracted` | 只读当前解析的亮/暗色 OKLCH 调色板。 |
| `SpokenShortcut` | `string` | `not extracted` | 只读供无障碍朗读的快捷键描述（如 `"Command Shift K"`）。 |
| `SubtreeStats` | `ShortcutRecorderSubtreeStats` | `not extracted` | 只读性能与动画遥测快照。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理效果、呼吸指示灯与错峰键帽弹入动画。 |
| `Reduced` | `1` | 减弱动效：短时淡变，移除位移晃动与错峰延迟。 |
| `Off` | `2` | 关闭动效：状态立即切换，不调度动画定时器。 |

### `ShortcutBinding` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Gesture` | `KeyGesture?` | `null` | 已绑定的按键组合。 |
| `Label` | `string` | `""` | 冲突提示中展示的所属操作名称（如 `"Already used by Save"`）。 |

### `ShortcutKeyCap` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 键帽上显示的符号或名称（如 `"⌘"`、`"Ctrl"`、`"K"`）。 |
| `Id` | `string` | `—` | 稳定的物理按键标识（如 `"meta"`、`"ctrl"`、`"k"`、`"enter"`）。 |
| `Spoken` | `string` | `—` | 供辅助技术朗读的完整键名（如 `"Command"`、`"Control"`、`"K"`）。 |

### `ShortcutPlatform` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Mac` | `0` | Apple 键盘规范：展示 `⌃ ⌥ ⇧ ⌘` 符号，`"mod"` 解析为 Command（`Meta`）。 |
| `Other` | `1` | Windows/Linux 键盘规范：展示 `Ctrl Alt Shift Win` 标签，`"mod"` 解析为 `Control`。 |

### `ShortcutRecorderPalette` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `IsDark` | `bool` | `—` | 当前解析的主题调色板是否为暗色模式。 |
| `Foreground` | `Color` | `—` | 主文字与聚焦描边颜色。 |
| `TextSecondary` | `Color` | `—` | 次要标签与操作图标颜色。 |
| `TextMuted` | `Color` | `—` | 占位符与辅助提示文字颜色。 |
| `Surface` | `Color` | `—` | 静止态外框表面背景色。 |
| `SurfaceRaised` | `Color` | `—` | 抬升层级表面色。 |
| `SurfaceMuted` | `Color` | `—` | 禁用状态使用的柔和背景色。 |
| `Border` | `Color` | `—` | 静止态外框边框色。 |
| `BorderStrong` | `Color` | `—` | 悬停或激活态外框边框色。 |
| `Accent` | `Color` | `—` | 录制焦点环与呼吸指示灯的强调色。 |
| `AccentSubtle` | `Color` | `—` | 录制状态表面的浅色强调底色。 |
| `AccentStrong` | `Color` | `—` | 高对比度强调色。 |
| `Warning` | `Color` | `—` | 冲突与修饰键提醒使用的语义警告色。 |
| `KeyCapEdge` | `Color` | `—` | 静止态键帽边框颜色。 |
| `KeyCapFill` | `Color` | `—` | 静止态键帽填充背景色。 |
| `KeyCapInk` | `Color` | `—` | 静止态键帽文字/图标颜色。 |
| `KeyCapPressedEdge` | `Color` | `—` | 录制实时预览时按住键帽的边框色。 |
| `KeyCapPressedFill` | `Color` | `—` | 录制实时预览时按住键帽的填充色。 |
| `KeyCapPressedInk` | `Color` | `—` | 录制实时预览时按住键帽的文字色。 |
| `KeyCapWarningEdge` | `Color` | `—` | 发生待确认冲突时键帽高亮边框色。 |

### `ShortcutRecorderSubtreeStats` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ActiveKeyCaps` | `int` | `—` | 当前展示的键帽徽章数量。 |
| `IsRecording` | `bool` | `—` | 是否正在录制组合键。 |
| `HasPendingConflict` | `bool` | `—` | 是否有待用户确认的键位冲突。 |
| `ActiveAnimationTimers` | `int` | `—` | 当前处于调度中的动画或落定定时器数量。 |
| `ImperativeFrames` | `int` | `—` | 未触发 DOM 重建的命令式动画累计执行帧数。 |
| `DomBuilds` | `int` | `—` | 组件实例累计执行的 `Build()` 次数。 |

### `ShortcutRecorderValueChange` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `OldValue` | `KeyGesture?` | `—` | 变更前的 `KeyGesture`，未设置时为 `null`。 |
| `NewValue` | `KeyGesture?` | `—` | 变更后的 `KeyGesture`，清空时为 `null`。 |
| `OldShortcut` | `string` | `—` | `OldValue` 的规范字符串形式。 |
| `NewShortcut` | `string` | `—` | `NewValue` 的规范字符串形式。 |
| `Replaced` | `ShortcutBinding?` | `—` | 通过「仍然使用」顶替掉的原绑定对象，其余情况为 `null`。 |

## 相关组件

- [键盘按键](/arc/kbd)：用于在菜单或工具提示中展示不可编辑快捷键的静态键帽徽章。
- [命令面板](/arc/command-palette)：通过快捷键唤起的可搜索命令启动面板。
- [文本输入框](/arc/input)：适合宏名称、备注等非按键语义文本的单行输入框。
- [屏幕键盘](/arc/on-screen-keyboard)：适用于无实体键盘终端与自助机的虚拟触控键盘。

## 源码

- `src/AwA.Arc.Primitives/SpecialInputs/ShortcutRecorder.cs`
- NuGet 包：`AwAUI.Arc`
