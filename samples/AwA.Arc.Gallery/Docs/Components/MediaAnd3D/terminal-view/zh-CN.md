---
title: "终端"
summary: "高性能 VT100/ANSI/xterm 终端模拟器，支持 SGR 真彩色、ASCII GlyphRun 合批、Unicode/CJK 宽字符整形、OSC 超链接、Shell 集成、输入法联动与行级缓存绘制。"
---

<Demo name="VT100 / xterm Terminal Emulator" />

## 何时使用

`TerminalView` 在 AwAUI 的保留式 `DrawingSurface` 上渲染完整的 VT100/ANSI/xterm 终端网格，可接入任意 `ITerminalBackend`（默认内置纯托管 `ManagedVtBackend`，也可桥接真实 PTY 进程）。它支持 16/256/TrueColor 真彩色 SGR 属性、ASCII `GlyphRun` 批量合批与完整 Unicode/CJK 宽字符整形、矢量制表符自定义绘制、备用屏幕缓冲、回滚搜索、文本选择、系统输入法光标跟踪以及 OSC 2 / 8 / 52 / 133 协议。

- **IDE 与开发者工作台窗格**：设置 `ShowBorder="false"` 与 `FillContainer="true"`，将交互式 Shell、REPL 或构建日志终端无缝嵌入 `DockLayout` 或 `ResizablePanels`。
- **运维与 SSH 远程控制台**：通过 `OnData` 将编码后的按键字节流发送至 PTY/SSH，使用 `OnLinkClick` 处理 OSC 8 可点击超链接，并通过 OSC 133 `OnShellCommand` 跟踪每条命令的执行阶段与退出码。
- **CI 日志与 CLI 仪表盘**：向 `ManagedVtBackend` 喂入 ANSI 输出流，呈现锐利的矢量制表符表格、波浪下划线以及零闪烁的 `TerminalRowCache` 局部重绘。
- **中文/日文/韩文终端输入**：通过 `TextInputClient`（`ITextInputClient`）让系统输入法候选框精确跟随当前光标单元格。

## 何时不用

- **仅用于演示打字机动画或静态命令回放**：请使用[打字机终端](/arc/typewriter-terminal)或[代码块](/arc/code-block)。
- **需要语法高亮与行号的代码文件编辑**：请使用[代码编辑器](/arc/code-editor)。
- **带筛选、排序列的结构化日志检索表**：请使用[表格](/arc/table)或[数据网格](/arc/data-grid)。

## 用法

安装 `AwAUI.Arc.Terminal`，并在应用启动时注册 Arc 主题令牌与终端控件：

```bash
dotnet add package AwAUI.Arc.Terminal
```

```csharp
ArcTheme.Register();
AwA.Arc.Terminal.ArcTerminalControls.Register();
// 在 UIRoot 挂载时附加主题：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Terminal

<TerminalView Backend="@_vt"
              ShowHeader="true"
              ShowBorder="true"
              FontSize="13"
              LineHeight="1.25"
              Width="760"
              Height="340"
              OnData="@SendBytesToPty"
              OnLinkClick="@OpenTerminalLink" />
```

### C# 编程使用

创建 `ManagedVtBackend`（或自定义 `ITerminalBackend`），喂入 VT/ANSI 转义序列，订阅 `OnData`、`OnViewportSizeChanged`、`OnShellCommand` 与 `OnClipboardRequested`，并可调用剪贴板或输入法控制方法：

```csharp
using AwA.Arc.Terminal;

var vt = new ManagedVtBackend(columns: 78, rows: 16);
vt.Feed("\x1b]2;AwA Terminal\x07\x1b[32mPASS\x1b[0m Ready\r\n");

var terminal = new TerminalView
{
    Backend = vt,
    ShowHeader = true,
    EnableClipboardShortcuts = true,
    AllowOsc52ClipboardWrite = true,
    Width = 760f,
    Height = 340f,
    OnData = bytes => WriteToPty(bytes),
    OnViewportSizeChanged = (cols, rows) => ResizePty(cols, rows),
    OnTitleChanged = title => UpdatePaneTitle(title),
    OnShellCommand = ev => TrackCommandPhase(ev.Phase, ev.ExitCode),
};
```

### 结构与状态

1. **可选标题栏（`ShowHeader`）**：展示终端后端通过 OSC 2 控制序列更新的窗口标题与状态栏装饰。
2. **保留式终端网格表面**：绘制单元格背景、选区高亮、搜索高亮、矢量制表符（`CustomGlyphs`）、文本行、下划线/删除线、多种形态光标（`CursorBarWidth`、`CursorBlink`、`UnfocusedCursorStyle`）以及 `ImeCompositionText` 预编辑预览。
3. **容器外框（`ShowBorder` 与 `FillContainer`）**：`ShowBorder="true"`（默认）使用圆角面板边框包裹终端；在 IDE 停靠窗格中可将 `ShowBorder="false"` 与 `FillContainer="true"` 组合使用，实现齐平无边框填充。

### 组合与外壳属性

`TerminalView` 将 `Class` 合并到根容器，并通过 `Rest` 透传未匹配属性；同时公开 `ActiveBackend`、`Metrics`、`RowCache`、`TextInputClient` 与 `IsImeComposing` 供程序化集成与诊断。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

光标闪烁行为遵循 `CursorBlink`（`Off`、`On` 或 `Program`）；借助行级脏检查缓存，终端在流式输出期间仅重绘发生变化的行，不触发外层布局跳动，并在所有 `ArcThemeManager.MotionLevel` 设置下保持响应。

## 无障碍与键盘

- **自动对比度保障**：设置 `MinimumContrastRatio`（例如 `4.5`），组件会在渲染前自动微调 ANSI 前景色亮度以确保文本相对背景满足最小可读对比度。
- **原生输入法与键盘协议编码**：`TextInputClient` 使操作系统输入法候选窗精确贴合光标所在行；`OnSurfaceKeyDown`/`OnSurfaceKeyUp` 负责生成标准 VT、Win32 输入模式与 Kitty 键盘协议序列。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Cmd+C`（macOS）/ `Ctrl+Shift+C`（Windows/Linux） | 开启 `EnableClipboardShortcuts` 时调用 `CopySelectionAsync()` 复制当前选区文本。 |
| `Cmd+V`（macOS）/ `Ctrl+Shift+V`（Windows/Linux） | 开启 `EnableClipboardShortcuts` 时调用 `PasteFromClipboardAsync()` 粘贴剪贴板内容。 |
| 可打印字符 / `Ctrl` / `Alt` / 导航键 | 编码为 VT/xterm/Kitty 字节序列并通过 `OnData` 回调输出。 |
| 输入法组合键 | 经由 `TextInputClient`（`UpdateImeComposition` / `CommitImeText`）处理，避免重复发送按键。 |

## 响应式与性能

- **行级脏检查与 GlyphRun 合批**：`TerminalRowCache` 通过行哈希跳过未变化行；连续 ASCII 字符自动合批为 `GlyphRun` 绘制，并使用 `[ThreadStatic]` 缓冲消除逐帧内存分配。
- **自适应网格尺寸重算**：当 `FillContainer="true"`（或 `Width`/`Height` 设为 `<= 0` / `NaN`）时，组件根据容器尺寸与真实字体 `CellMetrics` 自动换算 `(cols, rows)` 并触发 `OnViewportSizeChanged`。

## API 参考

`TerminalView` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AllowOsc52ClipboardWrite` | `bool` | `true` | 为 `true` 时自动将 OSC 52 剪贴板写入载荷写入 `PlatformServices.Clipboard`。 |
| `Backend` | `ITerminalBackend?` | `null` | 终端后端引擎（如 `ManagedVtBackend` 或 PTY 桥接实现）；留空则内部自动创建。 |
| `BoldIsBright` | `bool` | `false` | 启用后将粗体标准色文本映射为高亮 ANSI 调色板索引（`8–15`）。 |
| `CursorBarWidth` | `float` | `2` | 竖线型光标的逻辑像素线宽。 |
| `CursorBlink` | `TerminalCursorBlink` | `TerminalCursorBlink.Program` | 光标闪烁策略（`Off`、`On` 或由 VT `DECSET` 控制）。 |
| `CursorTextColor` | `Color?` | `null` | 可选的覆盖颜色，用于绘制实心块状光标下的字符文本。 |
| `CustomGlyphs` | `bool` | `true` | 使用矢量几何图形精确绘制制表符、方块元素与 Powerline 符号。 |
| `EnableClipboardShortcuts` | `bool` | `true` | 启用内置剪贴板快捷键（macOS 为 `Cmd+C`/`Cmd+V`，Windows/Linux 为 `Ctrl+Shift+C`/`Ctrl+Shift+V`）。 |
| `FillContainer` | `bool` | `false` | 动态撑满父容器尺寸并根据可用空间重算终端行列数。 |
| `FontFamily` | `string` | `"ui-monospace, SFMono-Regular, Menlo, monospace"` | 用于测量 `CellMetrics` 与字形排版的等宽字体栈。 |
| `FontSize` | `float` | `13` | 终端字体的逻辑像素字号。 |
| `ForwardBackendOutput` | `bool` | `false` | 是否将外部注入的 `Backend.OutputReady` 协议响应字节转发给 `OnData`。 |
| `Height` | `float` | `400` | 显式终端高度（设备无关像素，开启 `FillContainer` 时忽略）。 |
| `ImeCompositionText` | `string?` | `null` | 可选的外部传入 IME 预编辑组合文本，渲染在光标位置。 |
| `IsFocused` | `bool` | `true` | 控制在无原生焦点时的聚焦/失焦光标外观表现。 |
| `LineHeight` | `double` | `1.25` | 行高倍数，用于结合字体度量计算单元格行高 `CellHeight`。 |
| `LinkForeground` | `Color?` | `null` | 指针悬停在 OSC 8 超链接上时使用的自定义高亮文本色。 |
| `MinimumContrastRatio` | `double` | `1` | 强制保障前景文字与单元格背景之间的最小 WCAG 对比度（`1.0–21.0`）。 |
| `Padding` | `float` | `8` | 终端字符网格四周的内边距（逻辑像素）。 |
| `ShowBorder` | `bool` | `true` | 是否在外层包裹圆角面板边框；嵌入 IDE 面板时可设为 `false`。 |
| `ShowHeader` | `bool` | `false` | 是否显示包含 OSC 2 终端标题与状态指示的顶部标题栏。 |
| `TextBlink` | `bool` | `true` | 是否启用 SGR 闪烁文本属性渲染。 |
| `UnfocusedCursorStyle` | `TerminalUnfocusedCursorStyle` | `TerminalUnfocusedCursorStyle.Hollow` | 终端失去焦点时的光标渲染样式（`None`、`Hollow` 或 `Solid`）。 |
| `Width` | `float` | `720` | 显式终端宽度（设备无关像素，开启 `FillContainer` 时忽略）。 |
| `HoveredLink` | `IReadOnlyList<CellSpan>?` | `null` | 当前指针悬停的 OSC 8 超链接单元格跨度列表。 |
| `OnBell` | `Action?` | `null` | 后端收到 ASCII 响铃控制符（`\x07`）时触发。 |
| `OnClipboardRequested` | `Action<TerminalClipboardRequest>?` | `null` | 后端收到 OSC 52 剪贴板写入或查询请求时触发。 |
| `OnData` | `Action<byte[]>?` | `null` | 接收编码后的 VT 按键、粘贴内容及输入法提交字节流的回调。 |
| `OnLinkClick` | `Action<string>?` | `null` | 用户点击 OSC 8 超链接时触发，传入目标 URI 字符串。 |
| `OnShellCommand` | `Action<TerminalShellCommandEvent>?` | `null` | 收到 OSC 133 Shell 集成标记（`A`/`B`/`C`/`D`）时触发。 |
| `OnTitleChanged` | `Action<string>?` | `null` | 收到 OSC 0/2 标题序列更新终端标题时触发。 |
| `OnViewportSizeChanged` | `Action<int, int>?` | `null` | 测量得到的终端网格尺寸 `(cols, rows)` 变化时触发。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `ActiveBackend` | `ITerminalBackend` | `—` | 只读的当前生效后端（优先返回 `Backend`，否则返回组件自建的 `ManagedVtBackend`）。 |
| `IsImeComposing` | `bool` | `false` | 只读标志，表示当前是否处于系统输入法预编辑组合状态。 |
| `Metrics` | `CellMetrics` | `—` | 只读的当前等宽字符单元格度量与基线偏移。 |
| `RowCache` | `TerminalRowCache` | `—` | 最小化软件/GPU 重绘开销的行级脏检查缓存实例。 |
| `TextInputClient` | `ITextInputClient` | `—` | 只读的绑定到终端表面的原生 IME 文本输入桥接器。 |

## 配套类型

### `CellMetrics`（结构体）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CellWidth` | `float` | `—` | 单个等宽字符列单元格的逻辑像素宽度。 |
| `CellHeight` | `float` | `—` | 单行终端单元格的逻辑像素高度。 |
| `Baseline` | `float` | `—` | 单元格顶部到文本排版基线的距离。 |
| `UnderlineY` | `float` | `—` | SGR 下划线绘制的垂直偏移位置。 |
| `StrikethroughY` | `float` | `—` | SGR 删除线绘制的垂直偏移位置。 |
| `StrokeThickness` | `float` | `—` | 下划线、删除线与矢量制表符的默认描边粗细。 |

### `CellSpan`（结构体）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Row` | `int` | `—` | 单元格跨度所在的从 0 开始行索引。 |
| `StartColumn` | `int` | `—` | 跨度起始列索引。 |
| `EndColumn` | `int` | `—` | 跨度结束列索引。 |

### `TerminalClipboardRequest`（结构体）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Selection` | `string` | `—` | OSC 52 序列指定的剪贴板目标（如 `"c"` 或 `"p"`）。 |
| `Text` | `string?` | `—` | 当 `IsQuery` 为 `false` 时，从 Base64 解码出的待写入 UTF-8 文本。 |
| `IsQuery` | `bool` | `—` | 为 `true` 时表示远端程序发起了剪贴板读取查询（`?`）而非写入。 |

### `TerminalCursorBlink`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Off` | `0` | 始终禁用光标闪烁，忽略 VT 控制序列请求。 |
| `On` | `1` | 始终保持光标闪烁开启。 |
| `Program` | `2` | 跟随 VT `DECSET 12` 控制序列决定是否闪烁（默认）。 |

### `TerminalRowCache`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Hits` | `long` | `0` | 命中行缓存而跳过重绘的累计次数。 |
| `Misses` | `long` | `0` | 因内容或样式变更而需要重绘的行次数。 |
| `Count` | `int` | `0` | 当前缓存中保留的行条目数量。 |

### `TerminalShellCommandEvent`（结构体）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Phase` | `TerminalShellCommandPhase` | `—` | OSC 133 命令生命周期阶段（`A`、`B`、`C` 或 `D`）。 |
| `ExitCode` | `int?` | `—` | 在 `CommandFinished`（`OSC 133;D`）阶段报告的可选进程退出码。 |
| `RawPayload` | `string?` | `—` | OSC 133 控制序列携带的原始参数字符串。 |

### `TerminalShellCommandPhase`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `PromptStart` | `0` | Shell 提示符开始输出（`OSC 133;A`）。 |
| `CommandStart` | `1` | 提示符结束，用户命令输入开始（`OSC 133;B`）。 |
| `CommandExecuted` | `2` | 用户按下回车，命令开始执行并流式输出（`OSC 133;C`）。 |
| `CommandFinished` | `3` | 命令执行结束并附带可选 `ExitCode`（`OSC 133;D`）。 |

### `TerminalUnfocusedCursorStyle`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 终端失去焦点时完全隐藏光标。 |
| `Hollow` | `1` | 终端失去焦点时显示空心线框光标（默认）。 |
| `Solid` | `2` | 终端失去焦点时仍保持实心块状光标显示。 |

## 相关组件

- [打字机终端](/arc/typewriter-terminal)：适合产品演示与脚本化输出回放的动画终端组件。
- [代码编辑器](/arc/code-editor)：带语法高亮的源代码编辑缓冲区。
- [代码块](/arc/code-block)：带一键复制触发器的只读代码片段容器。
- [PDF 查看器](/arc/pdf-viewer)：支持搜索、目录大纲与文本选择的多页 PDF 查看器。

## 源码

- `src/AwA.Arc.Terminal/Rendering/TerminalView.cs`
- NuGet 包：`AwAUI.Arc.Terminal`
