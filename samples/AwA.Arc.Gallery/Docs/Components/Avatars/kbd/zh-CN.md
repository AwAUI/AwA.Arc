---
title: "键盘快捷键徽标"
summary: "以原生 <kbd> 键帽绘制按键与组合快捷键（macOS 显示 ⌘，Windows/Linux 显示 Ctrl），支持实时按键下沉监听（Listen）与热键触发回调（OnTrigger）。"
---

<Demo name="Listen for a shortcut" />

## 何时使用

`Kbd` 将单个按键或组合快捷键渲染为带有发丝底边阴影的原生 `<kbd>` 键帽。设置 `Keys="mod+shift+p"` 可自动适配 macOS（`⌘`、`⇧`、`P`）或 Windows/Linux（`Ctrl`、`Shift`、`P`）；开启 `Listen="true"` 后，用户在窗口内按下对应按键时键帽会同步下沉，并在组合完全匹配时触发 `OnTrigger`。

- **菜单项与命令面板提示**：在操作旁展示符合当前操作系统的快捷键提示（`"mod+k"`、`"mod+shift+p"`），无需手动编写平台分支判断。
- **交互式新手引导与快捷键练习**：启用 `Listen="true"` 让用户在练习快捷键时看到键帽实体下沉反馈，并通过 `OnTrigger` 完成引导步骤。
- **行内正文与大号引导区提示**：通过 `ControlSize.Small`（18 px，适合正文混排）、`ControlSize.Medium`（22 px，适合菜单与列表）和 `ControlSize.Large`（28 px，适合主视觉引导）匹配不同排版密度。
- **点击联动反馈**：当用户通过鼠标点击触发某项操作时，短暂将对应提示的 `Pressed` 设为 `true`，强化快捷键记忆。

## 何时不用

- **允许用户录制并保存自定义快捷键**：请使用 [快捷键录制器](/arc/shortcut-recorder)。
- **需要展示完整多行可点击软键盘**：请使用 [键帽键盘](/arc/keycap-keyboard) 或 [屏幕键盘](/arc/on-screen-keyboard)。
- **作为独立的点击触发按钮**：`Kbd` 默认设置 `pointer-events-none` 且不参与焦点导航；若需点击触发请将其放在 [按钮](/arc/button) 或菜单项内部。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

使用 `+` 分隔的按键串传入 `Keys`（`mod` 会自动映射为 macOS 上的 Command 或 PC 上的 Control），或通过 `Text` 渲染字面量自定义键帽：

```xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-4">
    <Kbd Keys="mod+k" Size="@ControlSize.Medium" />
    <Kbd Keys="shift+k" Listen="true" OnTrigger="@(_ => OpenSearch())" />
    <Kbd Text="Esc" Listen="true" Size="@ControlSize.Small" />
</div>
```

### 编程式 C# 用法

```csharp
using AwA.Arc;

var shortcutHint = new Kbd
{
    Keys = "mod+shift+p",
    Platform = KbdPlatform.Auto,
    Size = ControlSize.Medium,
};

var liveChord = new Kbd
{
    Keys = "shift+k",
    Listen = true,
    OnTrigger = _ => TriggerCommandPalette(),
};
```

## 示例

### 平台习惯对照

通过将 `Platform` 显式设为 `KbdPlatform.Mac` 或 `KbdPlatform.Pc`，可以在文档或设置页并排展示不同平台下的按键表示（`Auto` 默认跟随 `Shortcuts.UseMacConventions`）。

<Demo name="Platform conventions" />

## 结构与状态

1. **外层 `<kbd>` 容器**（`data-platform`、`data-pressed`）：单个按键或 `Text` 直接输出一枚 `<kbd>`；多键组合则以 `inline-flex flex-nowrap items-baseline gap-[3px]` 包裹每一枚嵌套键帽（`data-slot="arc-kbd-cap"`）。
2. **符号与读屏文本**：每个按键渲染可见的 `<span aria-hidden="true">` 符号（如 `⌘`、`⌥`、`⇧`、`↵` 或 `Ctrl`），同时配对 `sr-only` 的完整可读名称（`"Command"`、`"Shift"`、`"Return"`）。
3. **发丝底边与按下态**：静息状态下键帽下方带有 `1 px`（`Small`/`Medium`）或 `2 px`（`Large`）的 `--arc-border-strong` 立体底边；当 `Pressed` 为 `true` 或 `Listen` 检测到按键按下时，键帽向下落到底边上并略微加深表面颜色。

### 变体与尺寸

| 尺寸 | 键帽高度 / 最小宽度 | 圆角 | 字号 | 底边厚度 |
| --- | --- | --- | --- | --- |
| `ControlSize.Small` | 18 px（`h-[18px] min-w-[18px]`） | `4px` | `10px` | 1 px |
| `ControlSize.Medium` | 22 px（`h-[22px] min-w-[22px]`） | `5px` | `11px` | 1 px |
| `ControlSize.Large` | 28 px（`h-[28px] min-w-[28px]`） | `7px` | `13px` | 2 px |

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 合并类名到外层 `<kbd>`，`Style` 追加内联样式，`Rest` 透传未匹配属性，`Children` 可在未设置 `Keys` 与 `KeyList` 时传入自定义键帽内容。

### 设计令牌

本组件及其键帽样式引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`

## 动效

触发按下态（`Pressed="true"` 或 `Listen="true"` 按住按键）时，键帽在 `50 ms` 内垂直下沉（`translateY(ledgePx)`）并收起底边阴影，松开后在 `260 ms` 内沿 `--ease-arc-spring` 曲线回弹。遵循 `ArcThemeManager.MotionLevel`（或 `MotionLevelOverride`）：**Reduced** 保留底边阴影与颜色过渡但取消垂直位移，**Off** 立即切换状态。

## 无障碍与键盘

- **原生 `<kbd>` 语义**：使用原生 `<kbd>` 标签，并对 `⌘`、`⇧`、`↵` 等简写符号标记 `aria-hidden="true"`，同时提供 `sr-only` 完整读屏名称（如 `"Command Shift P"`）。
- **输入焦点保护**：当 `Listen="true"` 监听不含命令修饰键（`Meta`、`Control`、`Alt`）的普通单键时，若当前焦点位于 `input`、`textarea`、`select` 或 `contenteditable` 元素中，将自动保持静默以避免干扰打字。
- **自动抬起保护**：由于 macOS 在按住 Command 组合键期间可能会丢失部分按键抬起事件，组件会在最后一次按键按下后自动定时释放键帽状态（组合键 `170 ms`、纯修饰键 `420 ms`），并在窗口失活或切入后台时立即重置。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `mod`（`⌘` / `Ctrl`）、`alt`、`shift`、`ctrl` | 当 `Listen="true"` 且修饰键被按住时，对应的修饰键键帽同步下沉。 |
| 任意组合键（`Keys`、`KeyList` 或 `Text`） | 匹配按键下沉，完整组合键精准匹配时触发 `OnTrigger`（自动忽略长按重复事件）。 |

## 响应式与性能说明

- **零布局抖动**：键帽按下与回弹仅过渡 `transform`、`box-shadow`、`background-color` 与 `border-color`，不会触发布局重排，菜单或行内文字位置保持稳定。

## API 参考

`Kbd` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Keys` | `string?` | `null` | 以 `+` 分隔的组合快捷键（如 `"mod+shift+p"`）；`mod` 自动对应 Command 或 Control。 |
| `Listen` | `bool` | `false` | 为 `true` 时监听窗口内按键并在匹配按键按下时使键帽同步下沉。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选的实例级动效覆盖（默认跟随 `ArcThemeManager.MotionLevel`）。 |
| `Platform` | `KbdPlatform` | `KbdPlatform.Auto` | 指定 `Mac` 或 `Pc` 键帽符号，或设为 `Auto` 自动跟随系统习惯。 |
| `Pressed` | `bool` | `false` | 强制所有键帽进入按下态（例如点击按钮后的短暂联动反馈）。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 键帽高度预设：`Small`（18 px）、`Medium`（22 px）或 `Large`（28 px）。 |
| `Text` | `string?` | `null` | 未设置 `Keys` 与 `KeyList` 时按字面渲染的单枚键帽文本（同样支持 `Listen`）。 |
| `KeyList` | `IReadOnlyList<string>?` | `null` | 以有序按键名列表指定的快捷键（如 `["mod", "enter"]`，优先级高于 `Keys`）。 |
| `OnTrigger` | `Action<KeyEvent>?` | `null` | 开启 `Listen` 且按键组合精准匹配时在 key-down 时触发的回调。 |
| `Children` | `NodeList?` | `null` | 未设置 `Keys` 与 `KeyList` 时传入单枚键帽的自定义子节点内容。 |
| `Class` | `string?` | `null` | 合并到外层 `<kbd>` 元素上的附加 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到外层 `<kbd>` 元素的未匹配属性集合。 |
| `Style` | `string?` | `null` | 追加到外层 `<kbd>` 元素上的内联 CSS 样式。 |

## 配套类型

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整启用弹簧按压位移、阴影收起与颜色过渡。 |
| `Reduced` | `1` | 保留阴影与颜色过渡，取消垂直下沉位移。 |
| `Off` | `2` | 禁用所有过渡，按下与释放状态立即切换。 |

### `ControlSize`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 18 px 紧凑键帽，适合嵌入正文段落中。 |
| `Medium` | `1` | 22 px 标准键帽，适合菜单与快捷键列表（默认）。 |
| `Large` | `2` | 28 px 醒目键帽，适合大号引导提示与展示区。 |

### `KbdPlatform`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Auto` | `0` | macOS 下显示 Apple 符号，其余平台显示 PC 键名（跟随 `Shortcuts.UseMacConventions`）。 |
| `Mac` | `1` | 强制使用 Apple 符号（`⌘`、`⌥`、`⇧`、`⌃`、`↵`）。 |
| `Pc` | `2` | 强制使用 Windows/Linux 键名标签（`Ctrl`、`Alt`、`Shift`、`Enter`）。 |

## 相关组件

- [快捷键录制器](/arc/shortcut-recorder)：捕获并保存用户自定义快捷键组合的交互输入控件。
- [键帽键盘](/arc/keycap-keyboard)：支持交互的完整可视化多键位键盘布局。
- [命令面板](/arc/command-palette)：常与 `Kbd` 快捷键提示配合使用的命令搜索框。
- [按钮](/arc/button)：可在尾部内嵌 `Kbd` 提示的操作触发按钮。

## 源码

- `src/AwA.Arc.Primitives/Avatars/Kbd.cs`
- NuGet 包：`AwAUI.Arc`
