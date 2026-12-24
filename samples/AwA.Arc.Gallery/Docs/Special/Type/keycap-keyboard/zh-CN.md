---
title: "机械键帽键盘"
summary: "造型立体的 3D 机械键帽键盘：打字或点击时键帽会真实陷下并在底座亮起柔光，支持上方实时文字区、快捷键高亮与修饰键标签绑定。"
---

<Demo name="KeycapKeyboard" />

## 何时使用

`KeycapKeyboard` 绘制了一块带有立体外壳、内凹键帽面与高光细节的机械键盘，并在上方提供可选的实时打字显示区。无论是真实键盘敲击还是鼠标/触控/键盘焦点触发，对应的键帽都会压入底座并在周围投射柔和光晕，同时把字符写入 `Value`。内置紧凑型 60% 美式布局与纯字母布局，也支持通过 `Rows` 自由拼装宏键盘和快捷键速查板。

- **键盘优先产品与开发者工具的落地页**：放在首页或空状态区域，让访客一敲键盘就能获得即时触感反馈。
- **快捷键教学与新手引导**：利用 `Shortcut` 高亮目标组合键，并通过 `Bindings` 在按住修饰键时把功能标签印在对应键帽上。
- **紧凑宏键盘（Macro pad）**：用 `Rows` 搭建只有几个大尺寸按键的小面板，搭配外部状态展示触发自定义命令。

## 何时不用

- **常规表单或密码输入**：`KeycapKeyboard` 是展示与教学型趣味控件而非文本编辑器；真实业务输入请使用 [Input](/arc/input)，且切勿在含密码输入框的页面开启窗口级按键监听。
- **录制用户自定义快捷键**：需要捕获并保存快捷键组合时，请使用 [Shortcut recorder](/arc/shortcut-recorder)。
- **无需用户输入、自动演示 CLI 会话**：请使用 [Typewriter terminal](/arc/typewriter-terminal)。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与特殊动效控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Special

<KeycapKeyboard Tracking="KeycapTracking.Window"
                Placeholder="Press any key to try it"
                MaxBoardWidth="760" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

var keyboard = new KeycapKeyboard
{
    Layout = KeycapLayout.Compact,
    Tracking = KeycapTracking.Window,
    Placeholder = "Press any key to try it",
    Shortcut = "Ctrl+Shift+P",
    Bindings =
    [
        new("Ctrl+C", "Copy"),
        new("Ctrl+V", "Paste"),
        new("Ctrl+S", "Save"),
    ],
    OnKeyInvokedDetail = args => Console.WriteLine($"{args.KeyName} ({args.Modifiers})"),
    OnValueChanged = text => Console.WriteLine($"Typed: {text}"),
};
```

### 布局与自定义按键行

- **紧凑 60% 键盘（`KeycapLayout.Compact`）**：默认布局，包含数字、字母、标点、`Delete`、`Tab`、`Caps`、`Return`（强调色键）、左右 `Shift` 以及修饰键。设置 `ShowsFunctionRow="true"` 可在顶部增加 `Esc` 与 `F1`–`F12` 功能行；通过 `Platform`（`Mac`、`Windows` 或 `Auto`）切换修饰键文字与排列顺序（`ctrl/opt/cmd` 或 `ctrl/win/alt`）。
- **纯字母键盘（`KeycapLayout.Letters`）**：三行字母配合 `Shift`、`Delete` 与强调色空格键。
- **自定义按键行（`Rows`）**：传入非空 `IReadOnlyList<KeycapRow>` 后将覆盖 `Layout`。每行使用空格分隔的键名令牌——支持单个字符或 `"space"`、`"backspace"`、`"enter"`、`"shift"`、`"tab"`、`"caps"`。如果在外部自行渲染 `CurrentValue`，可设置 `ShowsText="false"` 隐藏内置文字区。

### 按键监听、快捷键与绑定提示

- **监听范围（`Tracking`）**：`WhenFocused`（默认）仅在文字区或任一键帽拥有焦点时响应真实键盘；`Window` 通过 `UIRoot.Input.PreviewKeyDown` 监听整个窗口的按键（会自动跳过 `InputElement` 文本框内容输入，并原样放行含 `Ctrl`/`Alt`/`Meta` 的组合键）；`None` 仅响应指针点击、`Tab` + `Enter`/`Space` 激活以及 `Shortcut` 高亮。
- **快捷键与动态绑定标签**：`Shortcut`（如 `"Ctrl+Shift+P"` 或 `"⌘K"`）会将对应组合键点亮为强调色。配置 `Bindings` 后，每当当前按住的 `ActiveModifiers` 与某条 `KeycapBinding` 匹配时，对应键帽表面会印出其小字功能 `Label`；存在 `Bindings` 时点击修饰键会锁定至下次按键。
- **受控与命令式接口**：可通过 `Value` 和 `ActiveModifiers` 进行受控绑定，或调用 `Invoke(PhysicalKey)` 与 `Clear()`。键帽按美式键盘物理位置（`PhysicalKey`）匹配按键，因此无论系统切换何种输入布局都会点亮对应物理键帽并打出系统实际字符。

### 结构与状态

1. **打字显示覆盖层（`arc-keycap-keyboard-text`）**：由 `ShowsText` 控制的可选只读双行文本区域，支持滚轮翻看历史、空闲闪烁光标与占位提示语。
2. **底板与键帽画布（`arc-keycap-keyboard-surface`）**：`DrawingSurface` 统一绘制底板、键帽槽阴影、立体裙边与顶面凹弧、角标/居中字符、键下光晕以及绑定副标题。
3. **热区覆盖按钮（`arc-keycap-keyboard-key`）**：与每个键帽矩形精确对齐的透明 `<button>` 节点，承载指针捕获、悬停状态与键盘焦点。
4. **禁用与不可点击状态**：`IsDisabled="true"` 会屏蔽所有指针与键盘交互并将整体降至 50% 不透明度；`IsClickable="false"` 会禁止点击与聚焦单个键帽，但真实按键敲击仍会点亮对应键帽。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **键帽行程与柔光余晖**：按下时键帽在 `35 ms` 内下沉 `92%` 行程（锁定的修饰键下沉 `50%`），松开后 `200 ms` 回弹。键帽下方底板立即亮起柔光并在 `700 ms` 内逐渐消散，快速连打会留下流动的光迹；边缘染色与字符高亮分别在 `600 ms` 和 `400 ms` 内淡出。
- **输入文字显现**：新键入字符以 `150 ms` 模糊淡入（初始模糊 `2 px`）效果出现。打字期间光标保持常亮，停止输入 `600 ms` 后恢复 `530 ms` 半周期闪烁。
- **布局切换变形**：切换 `Layout` 或 `Rows` 时，底座会按 `440 ms` 临界阻尼弹簧平滑过渡宽高，新按键行在 `200 ms` 内淡入。
- **`MotionLevel` 适配**：支持通过 `MotionLevel` 或 `ArcThemeManager.MotionLevel` 控制：**Full** 播放全部下沉回弹、光晕、文字模糊淡入与底板变形；**Reduced** 移除物理下沉位移与底板变形，同时保留即时的光晕、着色与字符切换；**Off** 立即跳变所有状态。

## 无障碍与键盘

- **语义角色**：根容器暴露 `role="group"` 并由 `Label` 提供 `aria-label`（默认 `"Keyboard"`）。打字显示覆盖层暴露 `role="textbox"`、`aria-readonly="true"` 与 `aria-label="Text typed so far"`，视觉渲染画布标记为 `aria-hidden="true"`。
- **可聚焦键帽**：每个可交互键帽都是独立 `<button>`，通过 `aria-label` 暴露可读名称（如 `"Space"`、`"Delete"`、`"Return"`、`"Shift"` 或字符标签）。仅键盘导航聚焦时绘制 `2 px` 焦点环，指针点击不显示焦点环。

### 键盘操作

| 按键 | 操作 |
| --- | --- |
| 任意可打印键 | 将字符追加到 `Value`（如已锁定 `Shift` 则输入上档字符），并在按住期间压下对应物理键帽。 |
| `Backspace` | 删除 `Value` 末尾字符或代理对。 |
| `Enter` | 在键盘组或文本框聚焦时向 `Value` 插入换行。 |
| `Tab` | 在打字区与可点击键帽之间顺序移动焦点（同时点亮 `Tab` 键帽）。 |
| `Enter` / `Space`（聚焦键帽时） | 像按钮一样按下当前聚焦的键帽（修饰键会切换锁定状态）。 |

## 响应式与性能说明

- **键单位等比缩放**：所有几何参数（键距、行程、圆角、字号）均以单一键单位计算，在 `MaxBoardWidth`（默认 `760 px`）内随容器宽度自适应增长至最高 `54 px`（受 `KeySize` 上限约束），保证最宽一行始终完整容纳。
- **零节点重建帧循环**：键帽位移、光晕衰减、新字模糊淡入及底板弹簧形变均通过 `UIClock` 调度并调用 `InvalidatePaint` 重绘，全过程零 DOM 节点重建。

## API 参考

`KeycapKeyboard` 的公开属性、回调与方法（继承自 `AwAUI.UI.Component`）：

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | 可选强调色覆盖，用于强调键、光晕、按下着色及光标。 |
| `ActiveModifiers` | `KeyModifiers?` | `null` | 可选的受控激活修饰键；为 `null` 时由真实按键与点击锁定共同决定。 |
| `IsClickable` | `bool` | `true` | 是否允许鼠标点击与键盘聚焦单个键帽；为 `false` 时真实按键仍可点亮键帽。 |
| `IsDisabled` | `bool` | `false` | 禁用指针与键盘交互并将整个键盘降至 50% 不透明度。 |
| `KeySize` | `double?` | `null` | 最大键单位尺寸（逻辑 px），空间不足时自动缩小（默认上限 `54 px`）。 |
| `Label` | `string` | `"Keyboard"` | 键盘的无障碍名称。 |
| `Layout` | `KeycapLayout` | `KeycapLayout.Compact` | 内置键盘布局（`Compact` 60% 或 `Letters`）；设置非空 `Rows` 时被替代。 |
| `MaxBoardWidth` | `double` | `760` | 键盘最大宽度（逻辑 px）。 |
| `MaxLength` | `int` | `280` | 保留的最大字符数，超出时从开头截断；设为 `0` 或负数则不限制。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的单实例动效覆盖（默认跟随主题 `MotionLevel`）。 |
| `Placeholder` | `string` | `"Type something"` | `CurrentValue` 为空时在文字显示区呈现的占位文本。 |
| `Platform` | `KeycapPlatform` | `KeycapPlatform.Mac` | 修饰键的文字标签与排序（`Mac`、`Windows` 或 `Auto`）。 |
| `Shortcut` | `string?` | `null` | 以强调色高亮显示的快捷键组合（如 `"Ctrl+Shift+P"` 或 `"⌘K"`）。 |
| `ShowsFunctionRow` | `bool` | `false` | 是否在紧凑键盘顶部增加 `Esc` 与 `F1`–`F12` 功能行。 |
| `ShowsText` | `bool` | `true` | 是否显示键盘上方的只读输入文字区。 |
| `Tracking` | `KeycapTracking` | `KeycapTracking.WhenFocused` | 真实按键监听范围（`None`、`WhenFocused` 或 `Window`）。 |
| `Value` | `string?` | `null` | 可选的受控输入文本；为 `null` 时由组件内部自行管理。 |
| `Bindings` | `IReadOnlyList<KeycapBinding>?` | `null` | 当对应修饰键按住时在键帽上印出短标签的快捷键绑定列表。 |
| `Rows` | `IReadOnlyList<KeycapRow>?` | `null` | 替代 `Layout` 的自定义空格分隔按键行列表。 |
| `ControllerRef` | `Action<KeycapKeyboard>?` | `null` | 挂载后回调组件实例，便于外部命令式操作。 |
| `OnActiveModifiersChanged` | `Action<KeyModifiers>?` | `null` | 有效激活修饰键集合变化时触发。 |
| `OnKeyInvoked` | `Action<string>?` | `null` | 非修饰键被触发时回调键名字符串。 |
| `OnKeyInvokedDetail` | `Action<KeycapKeyInvokedEventArgs>?` | `null` | 非修饰键被触发时回调物理键、修饰键与匹配绑定详情。 |
| `OnValueChanged` | `Action<string>?` | `null` | 输入文本发生改变时回调最新文本。 |
| `OnValueChangedDetail` | `Action<KeycapKeyboardValueChangedEventArgs>?` | `null` | 输入文本改变时回调 `OldValue` 与 `NewValue`。 |
| `Class` | `string?` | `null` | 附加到外层容器的自定义 CSS 类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性字典。 |
| `CurrentModifiers` | `KeyModifiers` | `KeyModifiers.None` | 只读：当前生效的修饰键组合（`ActiveModifiers ?? (_sticky \| _physical)`）。 |
| `CurrentValue` | `string` | `""` | 只读：经 `MaxLength` 截断后的当前展示文本。 |
| `IsMac` | `bool` | `true` | 只读：当前是否采用 Mac 修饰键标签（`ctrl`、`opt`、`cmd`）。 |
| `Invoke(PhysicalKey key)` | `void` | `—` | 命令式模拟点击某个物理按键（修饰键切换锁定，其余键输入或触发）。 |
| `Clear()` | `void` | `—` | 清空已输入文本并触发变更回调。 |

## 配套类型

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整的按键行程、光晕消散、文字模糊淡入与底板弹簧变形。 |
| `Reduced` | `1` | 取消键帽下沉位移与底板变形，保留即时光晕与字符反馈。 |
| `Off` | `2` | 关闭动效，所有状态切换立即完成。 |

### `KeycapBinding`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Gesture` | `string?` | `null` | 快捷键写法，如 `"Ctrl+S"`、`"Cmd+Shift+P"` 或 `"⌘K"`。 |
| `Label` | `string?` | `null` | 修饰键满足时印在对应键帽上的简短功能说明。 |
| `Modifiers` | `KeyModifiers` | `KeyModifiers.None` | 从 `Gesture` 解析出的修饰键标志位。 |
| `Key` | `PhysicalKey` | `PhysicalKey.Unknown` | 从 `Gesture` 解析出的美式键盘物理键位。 |

### `KeycapKeyInvokedEventArgs`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `PhysicalKey` | `—` | 对应的美式物理键位（未映射的自定义按键为 `PhysicalKey.Unknown`）。 |
| `KeyName` | `string` | `—` | 按键展示名称（如 `"K"`、`"Return"`、`"Space"`）。 |
| `Modifiers` | `KeyModifiers` | `—` | 触发该键时生效的修饰键。 |
| `Binding` | `KeycapBinding?` | `null` | `Bindings` 中与 `Key` 和 `Modifiers` 匹配的绑定项（若无则为 `null`）。 |

### `KeycapKeyboardValueChangedEventArgs`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `OldValue` | `string` | `—` | 变更前的文本内容。 |
| `NewValue` | `string` | `—` | 变更并应用 `MaxLength` 截断后的新文本。 |

### `KeycapLayout`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Compact` | `0` | 60% 美式紧凑键盘，含数字、字母、标点、`Delete`、`Tab`、`Caps`、`Return`、双 `Shift` 与修饰键。 |
| `Letters` | `1` | 三行字母区配合 `Shift`、`Delete` 与强调色空格键。 |

### `KeycapPlatform`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Auto` | `0` | 在 macOS / iOS 上使用 Mac 标签，其余平台使用 Windows 标签。 |
| `Windows` | `1` | 从左到右依次显示 `ctrl`、`win` 和 `alt`。 |
| `Mac` | `2` | 从左到右依次显示 `ctrl`、`opt` 和 `cmd`。 |

### `KeycapRow`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Keys` | `string?` | `null` | 空格分隔的键名令牌：单字符或 `"space"`、`"backspace"`、`"enter"`、`"shift"`、`"tab"`、`"caps"`。 |
| `IsEnabled` | `bool` | `true` | 该行按键是否允许指针点击或键盘聚焦（真实按键仍可点亮）。 |
| `IsVisible` | `bool` | `true` | 该行是否参与布局渲染并响应点亮。 |

### `KeycapTracking`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 仅响应指针点击、`Tab` + `Enter`/`Space` 以及 `Shortcut` 高亮。 |
| `WhenFocused` | `1` | 当文本区或任一键帽获得键盘焦点时镜像真实按键。 |
| `Window` | `2` | 监听窗口内任意位置的按键，但跳过 `InputElement` 文本框与系统快捷键。 |

## 相关组件

- [Code magic move](/arc/code-magic-move)：演示代码片段版本演进的魔法移动动画块。
- [Shortcut recorder](/arc/shortcut-recorder)：专用于录制与保存用户自定义快捷键的控件。
- [Kbd](/arc/kbd)：适合正文与菜单使用的静态行内按键徽章。
- [Sand text](/arc/sand-text)：粒子倾泻与交互挖掘的动态沙粒文字画布。
- [Typewriter terminal](/arc/typewriter-terminal)：按脚本逐字输出命令与结果的终端播放窗口。

## 源码

- `src/AwA.Arc.Special.Motion/Type/KeycapKeyboard.cs`
- NuGet 包：`AwAUI.Arc.Special`
