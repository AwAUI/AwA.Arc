---
title: "打字机终端"
summary: "一个自动演出脚本的终端窗口：按真人节奏在提示符后逐字敲入命令，逐行打印彩色输出，并在等待时光标规律闪烁。"
---

<Demo name="TypewriterTerminal" />

## 何时使用

`TypewriterTerminal` 渲染一个带标题栏的终端窗口并按预设脚本演出整个命令行会话。每条命令都会在 `Prompt` 提示符后以略带起伏的真人敲击节奏逐字打出，停顿 `CommandDelay`（模拟按下 `Enter`）后逐行输出程序结果，同时支持语义色调（`Tone`）、分段富样式（`TypewriterTerminalSpan`）或标准 ANSI SGR 转义序列。输入或等待位置绘制有方块（`Block`）、竖线（`Bar`）或下划线（`Underline`）光标，标题栏可选显示重播、复制命令以及播放/倍速控制按钮。

- **文档页与产品页的安装及快速上手区块**：直观展示输入命令与随之产生的终端反馈。
- **CLI 工具发布说明与更新日志**：用一段十几秒的完整交互输出讲清一次构建、测试或部署过程。
- **开发者工具主视觉插画**：无需嵌入视频文件，即可在页面上呈现清晰锐利、跟随暗黑/浅色主题变化的动态终端演示。

## 何时不用

- **需要接收真实用户输入的可交互命令行**：本组件仅播放预设脚本；展示真实输出流请使用 [Terminal view](/arc/terminal-view)。
- **需要用户手动框选复制的多行指令**：动态播放过程中文本不可框选；请开启 `ShowsCopy="true"` 或搭配 [Code block](/arc/code-block) / [Install snippet](/arc/install-snippet) 使用。
- **上百行的超长日志**：每一行都在 `DrawingSurface` 上排版绘制，建议把脚本控制在几十行以内。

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

<TypewriterTerminal Title="~/projects/lantern"
                    IsLooping="true"
                    ShowsCopy="true"
                    MaxWidth="560"
                    Lines="@_lines" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

TypewriterTerminal? terminal = null;

var player = new TypewriterTerminal
{
    Title = "~/projects/lantern",
    Prompt = "$",
    IsLooping = true,
    ShowsCopy = true,
    ShowsControls = true,
    CaretStyle = TypewriterTerminalCaretStyle.Block,
    Lines =
    [
        TypewriterTerminalLine.Command("lantern init my-site"),
        TypewriterTerminalLine.Output("Creating a new site in ./my-site", TypewriterTerminalTone.Muted),
        TypewriterTerminalLine.Output("Ready in 2.3s", TypewriterTerminalTone.Success, TimeSpan.FromSeconds(0.9)),
        TypewriterTerminalLine.FromSpans(
        [
            new("  Local: ", TypewriterTerminalTone.Muted),
            new("http://localhost:4321", TypewriterTerminalTone.Accent, Bold: true),
        ]),
    ],
    ControllerRef = t => terminal = t,
    OnLineCompleted = (index, line) => Console.WriteLine($"Line {index}: {line.Text}"),
    OnCompleted = () => Console.WriteLine("Script finished"),
};
```

### 脚本行、语义色调与分段高亮

`Lines` 接收 `IReadOnlyList<TypewriterTerminalLine>`。可通过 `TypewriterTerminalLine.Command(text, pause)` 创建在 `Prompt` 后逐字输入的命令行，或用 `TypewriterTerminalLine.Output(text, tone, pause)` 创建整行输出的结果行。`TypewriterTerminalTone` 支持 `Default`、`Muted`、`Accent`、`Success`、`Warning` 与 `Danger`。若同一行需要混合多种颜色、粗体或弱化耗时信息，可使用 `TypewriterTerminalLine.FromSpans(...)` 传入 `TypewriterTerminalSpan` 列表，或直接在 `Text` 中内嵌 ANSI SGR 色彩转义序列。

### 节奏、滚动高度与标题栏操作

- **节奏控制**：`TypingSpeed` 设置每秒输入字符数（默认 `28`，受 `SpeedMultiplier` 缩放）；`CommandDelay`（默认 `450 ms`）为命令敲完到首行输出间的等待；`OutputDelay`（默认 `90 ms`）为相邻输出行间的间隔；开启 `IsLooping` 后会在末尾停留 `LoopDelay`（默认 `3 秒`）再重新播放。
- **窗口高度与滚动**：未指定 `Height` 时窗口预留完整脚本高度，避免播放时页面跳动；指定 `Height` 后内容区会开启纵向滚动，并自动跟随当前输入/输出行滚动到底部。
- **标题栏按钮**：`ShowsReplay`（默认 `true`）在非循环脚本播完后展示重播按钮（`ReplayText`）；`ShowsCopy` 显示一键复制命令按钮（触发 `OnCopied` 并仅复制命令行）；`ShowsControls` 显示内联播放/暂停与 `0.5×` / `1×` / `2×` 倍速切换按钮。
- **命令式控制**：设置 `AutoPlay="false"` 后，可通过 `ControllerRef` 调用 `Play()`、`Pause()`、`Restart()`（别名 `Replay()`）、`Complete()` 与 `CopyCommands()`。

### 结构与状态

1. **标题栏（`arc-typewriter-terminal-titlebar`）**：左侧为三个 `11 px` macOS 风格圆点（`aria-hidden="true"`），中间展示等宽字体 `Title`，右侧放置可选的播放控制、倍速、复制与重播按钮。
2. **滚动屏幕画布（`arc-typewriter-terminal-scroll` / `arc-typewriter-terminal-screen`）**：`DrawingSurface` 按脚本哈希一次性完成 `13 px` 等宽字体排版（行距 `1.65`），绘制提示符、已输入命令片段、多色调输出文本及当前光标。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-warning`

## 动效

- **拟人化打字节奏**：每条命令先显示 `Prompt`，等待 `0.5 秒`（`CommandLead`）后按 `TypingSpeed × SpeedMultiplier` 逐字键入，每次按键间隔在平均间隔的 `0.55×` 至 `1.45×` 之间自然波动；输出行则整行直接出现，模拟真实终端输出。
- **光标行为**：敲键期间与最后一次按键后 `0.5 秒` 内光标保持常亮，等待时按 `1.06 秒` 周期闪烁；非循环脚本播完停留在末尾提示符后，光标持续闪烁 `12 秒`（`IdleBlinkSeconds`）即转为常亮以停止请求重绘帧。
- **`MotionLevel` 适配**：支持 `MotionLevel` 或 `ArcThemeManager.MotionLevel`：**Full** 播放逐字键入与光标闪烁；**Reduced** 在每步到时后整条显示命令且光标保持常亮；**Off** 立即显示全部脚本内容（`Complete()`）。

## 无障碍与键盘

- **语义角色与完整记录**：根容器（`TabIndex="0"`）暴露 `role="group"`、`aria-label="{Title}"` 与包含提示符的完整脚本 `aria-description="{Transcript}"`。内部 `DrawingSurface` 暴露 `role="document"` 与 `aria-label="{Transcript}"`，让屏幕阅读器无需等待动画即可一次读完整个会话。
- **装饰与按钮分离**：标题栏三色圆点标记 `aria-hidden="true"`；重播、复制、播放/暂停与倍速按钮均为原生 `<button>` 并附带明确的 `aria-label`。

### 键盘操作

| 按键 | 操作 |
| --- | --- |
| `Tab` | 在终端根容器与标题栏可见操作按钮之间移动焦点。 |
| `Space` | 焦点位于终端根容器时，暂停或继续播放脚本。 |
| `End` / `Enter` | 立即显示全部脚本行（`Complete()`）。 |
| `Home` | 从第 0 行重新开始播放（`Restart()`）。 |

## 响应式与性能说明

- **缓存排版与零重建绘制**：`TypewriterTerminalPainter` 按脚本内容与主题调色盘缓存每行 `TextLayout`，输入命令时仅在光标处裁剪绘制，播放全程无每帧重新排版与节点重建。
- **窄屏适配**：`13 px` 等宽文本会在可用宽度内自动折行（命令行折行后与提示符后方对齐）；建议保持命令简短，或设置 `Height` 让移动端页面更加紧凑。

## API 参考

`TypewriterTerminal` 的公开属性、回调与方法（继承自 `AwAUI.UI.Component`）：

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | 挂载后是否自动播放；设为 `false` 时需手动调用 `Play()`。 |
| `CaretColor` | `Color?` | `null` | 可选的光标颜色覆盖（默认使用 `TextSecondary`）。 |
| `CaretStyle` | `TypewriterTerminalCaretStyle` | `TypewriterTerminalCaretStyle.Block` | 光标形状（`Block`、`Bar` 或 `Underline`）。 |
| `CommandDelay` | `TimeSpan` | `450 ms` | 命令最后一个字符敲完到首行输出出现之间的停顿（模拟回车）。 |
| `Height` | `double?` | `null` | 可选固定终端窗口高度（逻辑 px），设定后启用自动滚动跟随最新行。 |
| `IsLooping` | `bool` | `false` | 播完是否在末尾停留 `LoopDelay` 后循环重播。 |
| `LoopDelay` | `TimeSpan` | `3 s` | 循环模式下播完后重新开始前的停留时长。 |
| `MaxWidth` | `double?` | `null` | 可选终端最大宽度（逻辑 px）。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选单实例动效覆盖（默认遵循当前 Arc 主题动效级别）。 |
| `OutputDelay` | `TimeSpan` | `90 ms` | 相邻两条输出行之间的停顿时长。 |
| `Prompt` | `string` | `"$"` | 每条命令前绘制的提示符（后接一个空格）。 |
| `ReplayText` | `string` | `"Replay"` | 标题栏重播按钮的显示文案与 `aria-label`。 |
| `ShowsControls` | `bool` | `false` | 是否在标题栏显示播放/暂停及倍速控制按钮。 |
| `ShowsCopy` | `bool` | `false` | 是否在标题栏显示一键复制命令按钮。 |
| `ShowsReplay` | `bool` | `true` | 非循环脚本播完后是否在标题栏显示重播按钮。 |
| `SpeedMultiplier` | `double` | `1.0` | 应用于 `TypingSpeed` 的播放倍速（`0.1`–`10.0`）。 |
| `Title` | `string?` | `"Terminal"` | 窗口标题栏文字及根节点 `aria-label`。 |
| `TypingSpeed` | `double` | `28` | 平均打字速度（字符/秒）。 |
| `Lines` | `IReadOnlyList<TypewriterTerminalLine>?` | `null` | 按顺序执行的命令行与输出行脚本（为 `null` 时使用内置 7 行 `lantern` 示例）。 |
| `ControllerRef` | `Action<TypewriterTerminal>?` | `null` | 挂载后回传组件实例，用于外部命令式控制。 |
| `OnCompleted` | `Action?` | `null` | 最后一行输出完成后触发。 |
| `OnCopied` | `Action<string>?` | `null` | 点击复制按钮或调用 `CopyCommands()` 时触发，参数为复制的文本。 |
| `OnLineCompleted` | `Action<int, TypewriterTerminalLine>?` | `null` | 每条命令敲完或每行输出显示时触发，回调行索引与行数据。 |
| `Class` | `string?` | `null` | 附加到外层终端窗口的自定义 CSS 类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性字典。 |
| `CommandTranscript` | `string` | `""` | 只读：仅包含命令行、以换行符拼接的文本（不含输出）。 |
| `CompletedLines` | `int` | `0` | 只读：已完成播放的行数。 |
| `CurrentChars` | `int` | `0` | 只读：当前正在输入的命令已打出的字符数。 |
| `IsCaretShown` | `bool` | `true` | 只读：当前闪烁/常亮周期下光标是否处于可见状态。 |
| `IsFinished` | `bool` | `false` | 只读：是否已播完全部脚本行。 |
| `IsPlaying` | `bool` | `false` | 只读：脚本当前是否处于播放状态。 |
| `Transcript` | `string` | `""` | 只读：包含提示符在内的完整纯文本会话记录。 |
| `Play()` | `void` | `—` | 从当前位置继续播放；若非循环脚本已播完则自动重置重播。 |
| `Pause()` | `void` | `—` | 在当前字符位置暂停并停止帧循环。 |
| `Restart()` / `Replay()` | `void` | `—` | 重置到第 0 行并立即开始播放。 |
| `Complete()` | `void` | `—` | 立即显示全部脚本行，并在未完成时触发 `OnCompleted`。 |
| `CopyCommands()` | `void` | `—` | 复制 `CommandTranscript`（无命令行时复制 `Transcript`）并触发 `OnCopied`。 |

## 配套类型

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 逐字输入命令行与光标规律闪烁。 |
| `Reduced` | `1` | 到时后整条显示命令，光标保持常亮。 |
| `Off` | `2` | 关闭动效，立即显示完整脚本内容。 |

### `TypewriterTerminalCaretStyle`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Block` | `0` | 经典实心终端方块光标（默认）。 |
| `Bar` | `1` | `2 px` 宽竖线光标。 |
| `Underline` | `2` | `2 px` 高下划线光标。 |

### `TypewriterTerminalLine`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | 命令行或输出行文本（支持 ANSI SGR 转义序列）。 |
| `Kind` | `TypewriterTerminalLineKind` | `TypewriterTerminalLineKind.Output` | 区分在 `Prompt` 后逐字输入（`Command`）或整行输出（`Output`）。 |
| `Tone` | `TypewriterTerminalTone` | `TypewriterTerminalTone.Default` | 整行应用的语义色彩基调。 |
| `Pause` | `TimeSpan` | `default` | 该行开始前额外插入的等待时长。 |
| `Spans` | `IReadOnlyList<TypewriterTerminalSpan>?` | `null` | 可选分段样式列表；非空时覆盖单色 `Text` 渲染。 |
| `Command(text, pause)` | `static TypewriterTerminalLine` | `—` | 创建一条在 `Prompt` 后逐字输入的命令行。 |
| `Output(text, tone, pause)` | `static TypewriterTerminalLine` | `—` | 创建一条按指定 `TypewriterTerminalTone` 着色的输出行。 |
| `FromSpans(spans, kind, pause)` | `static TypewriterTerminalLine` | `—` | 由多段 `TypewriterTerminalSpan` 组合成混合样式行。 |

### `TypewriterTerminalLineKind`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Command` | `0` | 在 `Prompt` 后逐字符模拟输入。 |
| `Output` | `1` | 作为程序标准输出整行打印。 |

### `TypewriterTerminalSpan`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | 该文本片段的内容。 |
| `Tone` | `TypewriterTerminalTone` | `TypewriterTerminalTone.Default` | 该片段应用的语义色调。 |
| `Bold` | `bool` | `false` | 是否以粗体渲染该片段。 |
| `Dim` | `bool` | `false` | 是否降低不透明度以弱化显示耗时等辅助信息。 |

### `TypewriterTerminalTone`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Default` | `0` | 终端主前景色。 |
| `Muted` | `1` | 柔和弱化色，适合进度信息、参数与注释。 |
| `Accent` | `2` | 主题强调色，适合链接、命令与高亮信息。 |
| `Success` | `3` | 语义成功色，用于通过检查与完成状态。 |
| `Warning` | `4` | 语义警告色，用于跳过提示或注意事项。 |
| `Danger` | `5` | 语义危险色，用于报错与失败结果。 |

## 相关组件

- [Code block](/arc/code-block)：支持一键复制的静态语法高亮代码卡片。
- [Install snippet](/arc/install-snippet)：分步骤引导并可一键复制包安装指令的代码组件。
- [Terminal view](/arc/terminal-view)：用于展示真实交互终端与持续输出流的视图组件。
- [Code magic move](/arc/code-magic-move)：在不同代码版本间平滑移动词元的演示代码块。
- [Keycap keyboard](/arc/keycap-keyboard)：会随真实按键和点击陷下发光的 3D 机械键帽键盘。
- [Sand text](/arc/sand-text)：粒子倾泻与交互挖掘的动态沙粒文字画布。

## 源码

- `src/AwA.Arc.Special.Motion/Type/TypewriterTerminal.cs`
- NuGet 包：`AwAUI.Arc.Special`
