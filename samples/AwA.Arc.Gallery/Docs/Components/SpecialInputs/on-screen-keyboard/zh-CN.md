---
title: "屏幕键盘"
summary: "不抢占输入焦点的触控虚拟键盘，内置 QWERTY、数字、带符号数字与纯数字 PIN 预设，并支持自定义多页布局。"
---

<Demo name="Interactive touch keyboard & preset switcher" />

## 何时使用

`OnScreenKeyboard` 在 AwAUI 界面内直接渲染触控友好的虚拟键盘，并将字符输入或控制键（`Backspace`、`Enter`、`Tab`、`ArrowLeft`、`ArrowRight`）精准派发给当前聚焦的输入控件——或指定的 `Target` / `TargetElement`——同时通过 `TabIndex = -1` 与拦截 `PointerDown` 默认行为确保绝不抢走原有输入框焦点。

- **自助服务终端与 POS 收银机**：在系统虚拟键盘不可用或被禁用的触屏设备上输入姓名、邮箱或订单备注。
- **工业 HMI 与嵌入式工控面板**：使用 `Numeric` 或 `SignedNumeric` 键盘快速输入设定值、批次号或正负校准参数。
- **门禁 PIN 码与验证码输入**：配合 `Digits` 预设并监听 `OnKeyInvoked`，将按下的数字直接写入掩码圆点状态，避免明文暴露在文本框中。
- **自定义多页专用小键盘**：通过 `OnScreenKeyboardLayout` 定义十六进制面板、单位快捷键盘或特定语种字符布局，并用 `Page` 键自由切换页面。

## 何时不用

- **配备实体键盘或可靠系统软键盘的设备**：常规桌面端或移动端浏览器已有原生输入法、联想词与语音输入，再叠加屏幕键盘会浪费宝贵屏幕空间。
- **从已知的少数选项中挑选**：请优先使用 [选择器](/arc/select)、[分段控件](/arc/segmented-control) 或 [组合框](/arc/combobox)，点选远快于逐字输入。
- **在连续区间内调节数值**：若无需字符键入，请使用 [滑块](/arc/slider) 或 [数字输入框](/arc/number-field) 的步进按钮。
- **录入实体键盘组合快捷键**：请使用 [快捷键录入](/arc/shortcut-recorder) 来捕获修饰键与物理按键组合。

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

<div class="flex flex-col gap-3 max-w-xl">
    <Input Placeholder="先点击此处聚焦，再用下方屏幕键盘输入..." />
    <OnScreenKeyboard Preset="OnScreenKeyboardPreset.Qwerty"
                      OnKeyInvoked="(key, text) => LogKey(key, text)" />
</div>
```

### C# 组件写法

```csharp
using AwA.Arc;

var inputRef = new Ref<Element>();

var input = new AwA.Arc.Input
{
    Ref = inputRef,
    Placeholder = "请输入核销码",
};

var keyboard = new OnScreenKeyboard
{
    Preset = OnScreenKeyboardPreset.Qwerty,
    Target = inputRef,
    OnKeyInvoked = (key, text) => Console.WriteLine($"{key.Kind}: {text ?? key.Label}"),
    OnHideRequested = () => Console.WriteLine("收起键盘"),
};
```

### 内置预设与数字/PIN 键盘

`Preset` 通过 `OnScreenKeyboardLayout.FromPreset` 选择四种内置布局：
- **`Qwerty`**：三页式英文全键盘（`"letters"`、`"symbols"`、`"more"`），含 Shift/大写锁定、退格、`123`/`ABC`/`#+=` 切页、空格、高亮 `Return` 与 `Hide` 收起键。
- **`Numeric`**：4 行数字小键盘，含小数点、`Backspace`、左右光标移动键与高亮 `Enter`。
- **`SignedNumeric`**：在底部补充 `-` 负号键，适合输入正负数值。
- **`Digits`**：紧凑的 3×4 PIN 密码键盘，仅包含 `0–9`、`Backspace` 与 `Enter`。

<Demo name="Numeric keypad & PIN entry" />

### Shift、大写锁定与多页切换

轻点一次 `Shift` 会将 `ShiftState` 从 `Off` 切换为单次 `On`（输入下一个字符或切换页面后自动恢复 `Off`）；在 450 ms 内连续轻点两次则进入大写锁定 `Locked`，直到再次点击为止。可使用 `CurrentPage` / `CurrentPageChanged` 与 `ShiftState` / `ShiftStateChanged` 进行受控状态管理。

### 自定义布局与定向目标

通过 `OnScreenKeyboardLayout`、`OnScreenKeyboardPage` 和 `OnScreenKeyboardKey` 自由编排按键行（支持使用 `OnScreenKeyboardKeyKind.Spacer` 占位留白以及 `IsAccent = true` 强调确认键）。配置 `Target`（`Ref<Element>`）或 `TargetElement` 可将所有按键定向派发至特定控件，即使焦点曾离开也能自动恢复聚焦并写入。

### 禁用状态

设置 `Disabled="true"` 后所有按键透明度降至 40% 并屏蔽点击，阻止任何字符或控制键派发，适合在校验 PIN 或等待硬件就绪时锁定键盘。

<Demo name="Disabled state" />

### 组合与通用属性

所有 AwA.Arc 控件均支持通用组合钩子：`Class` 合并键盘托盘的样式类，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **按键反馈**：按键在按压时触发 `active:scale-95` 缩放及 `transition-colors` 背景过渡，不引入额外的每帧定时器开销。
- **动效等级**：容器与主题过渡效果遵循 `ArcThemeManager.MotionLevel`。

## 无障碍与键盘

- **不抢占焦点设计**：每个虚拟按键均设置了 `TabIndex = -1` 并在 `PointerDown` 中调用 `e.PreventDefault()`，确保触控敲击时目标输入框的光标与选区不被打断。
- **语义角色与 ARIA**：根容器具有 `role="group"` 与 `aria-label="On-screen keyboard"`；`Shift` 按键额外提供 `aria-pressed="true" | "false"` 与 `data-shift` 状态属性。
- **事件派发顺序**：按键首先触发 `OnKeyInvoked`，随后通过 `Root.Input.DispatchTextInput`（`Text`/`Space`）或 `Root.Input.DispatchKey`（`Backspace`/`Enter`/`Tab`/`Left`/`Right`）派发至目标元素，最后触发 `OnKeyDispatched`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Left` / `Right`（虚拟键） | 派发 `ArrowLeft` / `ArrowRight` 按键事件（Shift 激活时附带 Shift 修饰符以扩展选区）。 |
| `Backspace`（虚拟键） | 派发 `Backspace` 按键事件，删除光标前字符或当前选区。 |
| `Enter`（虚拟键） | 派发 `Enter` 按键事件，插入换行或提交单行输入框。 |
| `Tab`（虚拟键） | 派发 `Tab`（或 `Shift+Tab`）按键事件，将焦点移动到下一个控件。 |
| `Tab` / `Shift+Tab`（实体键盘） | 在周边表单控件之间切换焦点，自动跳过不可聚焦的虚拟按键。 |

## API 参考

`OnScreenKeyboard` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CurrentPage` | `string?` | `null` | 受控的当前页名称（如 `"letters"`、`"symbols"`、`"more"`）。 |
| `Disabled` | `bool` | `false` | 禁用所有虚拟按键并降低对比度。 |
| `Layout` | `OnScreenKeyboardLayout?` | `null` | 覆盖 `Preset` 的自定义多页按键布局。 |
| `Preset` | `OnScreenKeyboardPreset` | `Qwerty` | 内置布局预设（`Qwerty`、`Numeric`、`SignedNumeric` 或 `Digits`）。 |
| `ShiftState` | `OnScreenKeyboardShiftState?` | `Off` | 受控 Shift / 大写锁定状态（`Off`、`On` 或 `Locked`）。 |
| `Target` | `Ref<Element>?` | `null` | 接收合成文本与按键事件的显式目标元素引用。 |
| `TargetElement` | `Element?` | `null` | 接收合成文本与按键事件的显式目标元素实例。 |
| `CurrentPageChanged` | `Action<string>?` | `null` | 当前活动页变更时触发的回调。 |
| `OnHideRequested` | `Action?` | `null` | 按下 `Hide` 收起键时触发。 |
| `OnKeyDispatched` | `Action<OnScreenKeyboardKey, string?>?` | `null` | 按键事件派发至目标元素后立即触发的回调。 |
| `OnKeyInvoked` | `Action<OnScreenKeyboardKey, string?>?` | `null` | 每次按下虚拟按键时触发的回调，携带键定义与解析文本。 |
| `ShiftStateChanged` | `Action<OnScreenKeyboardShiftState>?` | `null` | Shift 状态变更时触发的回调。 |
| `Class` | `string?` | `null` | 合并到键盘面板根节点的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |

## 配套类型

### `OnScreenKeyboardKey` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Kind` | `OnScreenKeyboardKeyKind` | `—` | 按下该键时执行的动作类型。 |
| `Label` | `string` | `—` | 键帽上显示的文字标签。 |
| `Text` | `string?` | `null` | 非 Shift 状态下由 `Text` 或 `Space` 键派发的文本。 |
| `ShiftText` | `string?` | `null` | Shift 激活时显示并派发的替代字符。 |
| `TargetPage` | `string?` | `null` | `Page` 切页键跳转的目标页面名称。 |
| `Width` | `double` | `1.0` | 按键在当前行中的相对弹性宽度权重。 |
| `IsAccent` | `bool` | `false` | 是否使用主题强调色样式渲染（如 `Return`/`Enter` 键）。 |

### `OnScreenKeyboardKeyKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Text` | `0` | 派发字符文本（`Text`，或 Shift 激活时的 `ShiftText`/大写字符）。 |
| `Space` | `1` | 派发单个空格字符（`" "`）。 |
| `Backspace` | `2` | 派发 `Backspace` 控制键事件以向后删除。 |
| `Enter` | `3` | 派发 `Enter` 控制键事件以换行或提交。 |
| `Tab` | `4` | 派发 `Tab`（或 `Shift+Tab`）控制键事件以移动焦点。 |
| `Shift` | `5` | 切换单次 Shift 或双击锁定大写（`Locked`）。 |
| `Left` | `6` | 派发 `ArrowLeft` 控制键事件将光标左移。 |
| `Right` | `7` | 派发 `ArrowRight` 控制键事件将光标右移。 |
| `Page` | `8` | 切换到 `TargetPage` 指定的键盘页。 |
| `Hide` | `9` | 触发 `OnHideRequested` 通知宿主隐藏键盘。 |
| `Custom` | `10` | 仅触发 `OnKeyInvoked`，不派发字符或控制键。 |
| `Spacer` | `11` | 渲染宽度为 `Width` 的空白占位间隔，不生成按钮。 |

### `OnScreenKeyboardLayout` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Pages` | `IReadOnlyList<OnScreenKeyboardPage>` | `—` | 有序的键盘页面集合，默认显示第一页。 |

### `OnScreenKeyboardPage` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 供 `Page` 按键和 `CurrentPage` 引用的页面唯一名称。 |
| `Rows` | `IReadOnlyList<IReadOnlyList<OnScreenKeyboardKey>>` | `—` | 从上到下排列的按键行列表。 |

### `OnScreenKeyboardPreset` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Qwerty` | `0` | 完整英文全键盘布局，包含 `"letters"`、`"symbols"` 与 `"more"` 三页。 |
| `Numeric` | `1` | 4 行数字键盘，含小数点、`Backspace`、光标箭头与 `Enter`。 |
| `SignedNumeric` | `2` | 在数字键盘基础上增加 `-` 负号键，适用于正负数输入。 |
| `Digits` | `3` | 紧凑 3×4 PIN 密码键盘，仅含 `0–9`、`Backspace` 与 `Enter`。 |

### `OnScreenKeyboardShiftState` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Off` | `0` | 小写 / 未激活 Shift 状态。 |
| `On` | `1` | 单次 Shift 状态，作用于下一次按键或页面输入。 |
| `Locked` | `2` | 大写锁定状态，直至再次点击 Shift 取消。 |

## 相关组件

- [数字输入框](/arc/number-field)：带 +/- 步进按钮、上下限钳制与键盘方向键步进的数字框。
- [验证码输入框](/arc/otp-input)：分段式一次性验证码输入组件，适合搭配 `Digits` 预设使用。
- [快捷键录入](/arc/shortcut-recorder)：捕获物理键盘修饰键组合并渲染 Arc Kbd 键帽徽章。
- [文本输入框](/arc/input)：接收屏幕键盘派发字符的标准单行文本输入框。
- [选择器](/arc/select)：在已知选项集合中选择值而非逐字输入的下拉选择器。

## 源码

- `src/AwA.Arc.Primitives/SpecialInputs/OnScreenKeyboard.cs`
- NuGet 包：`AwAUI.Arc`
