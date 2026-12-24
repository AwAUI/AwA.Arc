---
title: "代码编辑器"
summary: "完整 Monaco 架构代码编辑器，内置 89 种 Monarch 语言、5 层自绘视口、输入法组合、多光标、代码折叠、缩略图、查找替换、代码片段与 LSP 集成。"
---

<Demo name="Preview" />

点击编辑器即可开始输入。方向键、`Home`、`End` 与 `PageUp`/`PageDown` 移动光标，配合 `Shift` 扩展选区，`Tab` 与 `Shift+Tab` 增减缩进，按 `Ctrl+Z`（macOS 为 `Cmd+Z`）撤销编辑。

## 何时使用

`CodeEditor` 将完整的 Monaco 架构编辑引擎引入 AwAUI，底层基于 Piece Tree（`TextModel`）文本缓冲区与带有 ASCII `GlyphRun` 快速路径的 5 层自绘视口。

- **IDE 编辑窗格、脚本控制台与查询编辑器**：以完整的 Monarch 语法高亮、括号自动闭合与彩虹括号配对着色来编写 C#、TypeScript、SQL、Python、JSON、YAML 或 Shell 脚本。
- **大型源码文件**：Piece Tree 缓冲区可在极低内存开销下打开并流畅编辑数兆字节的文件，且仅绘制当前可见行。
- **接入语言服务器（LSP）的智能工作流**：结合代码操作、符号重命名、悬停文档、内联提示（Inlay Hints）、CodeLens、语义令牌与跨文件跳转（`OnNavigateLocation`、`OnPeekLocations`、`OnShowReferences`）。
- **嵌入式配置或模板面板**：设置 `Borderless = true` 可无缝嵌入标签页或分栏容器，也可开启 `UseVsCodeDarkModernPalette = true` 直接使用 VS Code Dark Modern 表面调色板。

## 何时不用

- **并排或内联对比两个版本的文本差异**：使用 [差异编辑器](/arc/diff-editor)。
- **仅展示代码并提供一键复制按钮**：使用 [代码块](/arc/code-block)。
- **表单中的普通单行或多行文本输入**：使用 [输入框](/arc/input) 或 [多行文本框](/arc/textarea)。
- **渲染格式化文档或流式 AI 回复**：使用 [Markdown](/arc/markdown) 或 [富文本查看器](/arc/rich-text-viewer)。
- **带实时求值与函数挑选器的表格公式输入**：使用 [公式编辑器](/arc/formula-editor)。

## 用法

安装 `AwAUI.Arc.Editor.Controls` 并在应用启动时注册 Arc 主题令牌与编辑器控件：

```bash
dotnet add package AwAUI.Arc.Editor.Controls
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcEditorControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc

<div class="h-[320px] w-full">
    <CodeEditor Text="@_source.Value"
                LanguageId="typescript"
                TabSize="2"
                ShowMinimap="true"
                ShowIndentGuides="true"
                OnTextChanged="@(next => _source.Value = next)" />
</div>
```

### C# 命令式用法

```csharp
using AwA.Arc;
using AwA.Arc.Editor;

CodeEditor? editorRef = null;

var editor = new CodeEditor
{
    Text = sourceCode,
    LanguageId = "csharp",
    ShowLineNumbers = true,
    ShowMinimap = true,
    ShowIndentGuides = true,
    OnReady = e => editorRef = e,
    OnTextChanged = next => SaveSource(next),
};
```

### 语言与语法高亮

`LanguageId` 支持通过语言 ID 或显示名称指定 89 种内置 Monarch 语言（如 `"csharp"`、`"typescript"`、`"javascript"`、`"python"`、`"json"`、`"html"`、`"css"`、`"sql"`、`"yaml"`、`"markdown"`、`"rust"`、`"go"`、`"cpp"` 或 `"plaintext"`）。设置 `LanguageId` 会同时启用词法着色、注释切换、自动闭合符号与缩进规则。屏幕可见行会立即着色，长文档的其余行在空闲时段后台完成分词。开启 `BracketPairColorizationEnabled` 后，嵌套括号会按深度呈彩虹着色，孤立的右括号会高亮报警。

### 编程控制光标、选区与代码片段

通过 `OnReady` 获取 `CodeEditor` 实例后，可用代码驱动光标、选区、滚动定位、撤销分段、查找替换和 VS Code 风格代码片段（`$1`、`${2:default}`、`${1|one,two|}`、`$0`）：

```csharp
using AwA.Arc.Editor;

// 行号与列号均以 1 为起始，按 UTF-16 代码单元计数
editor.SetPosition(new TextPosition(12, 5));
editor.SetSelection(new TextSelection(3, 1, 3, 20));
editor.RevealLineInCenterIfOutsideViewport(120);

// 撤销分段与查找替换面板
editor.PushUndoStop();
editor.ShowFind();        // 或 ShowFindReplace()
editor.InsertSnippet("for (var ${1:i} = 0; $1 < ${2:count}; $1++)\n{\n\t$0\n}");
```

### 语言服务与宿主集成

`CodeEditor` 为多编辑器工作台提供完整的宿主钩子：

- `ExternalCommandHandler` 与 `ExternalWorkspaceEditHandler` 可将代码操作命令和跨文件符号重命名交由宿主工作区执行。
- `OnNavigateLocation`、`OnPeekLocations` 与 `OnShowReferences` 用于拦截转到定义/声明/类型定义/实现、速览定义以及查找引用。
- 通过 `new CodeEditor(document)` 传入共享 `EditorDocument`，即可让多个编辑器视图绑定同一份底层 `TextModel`。

### 结构与状态

`CodeEditor` 视口由五层保留绘制层（背景、选区、文本、装饰与光标）以及行号边栏、缩略图和概览标尺构成，当主题令牌或显示 DPI 改变时自动重绘。

- **只读模式（`IsReadOnly`）**：阻止文本编辑与 `ShowFindReplace()`，同时保留光标移动、选区复制、查找（`ShowFind()`）与代码折叠。
- **无边框模式（`Borderless`）**：移除外层圆角边框与表面容器样式，便于贴合嵌入分栏或 IDE 标签槽中。
- **VS Code Dark Modern 调色板（`UseVsCodeDarkModernPalette`）**：将编辑器背景、行号栏、选区与缩进线切换为 VS Code Dark Modern 配色（`#1F1F1F` 背景）。

### 设计令牌

该组件及其样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 插入点光标依据 `CursorBlinking`（`"blink"`、`"smooth"`、`"phase"`、`"expand"` 或 `"solid"`）闪烁，并在连续键入期间短暂保持常亮以确保清晰可见。
- 启用 `CursorSmoothCaretAnimation`（`"off"`、`"explicit"`、`"on"`）与 `SmoothScrolling` 后，光标移动和滚轮滚动会以平滑过渡执行。

## 无障碍与键盘

- **语义角色**：`textbox`。
- **ARIA 属性**：`aria-multiline`。
- `AccessibilityPageSize`（默认 `500`，范围 `1..10000`）控制每次暴露给屏幕阅读器的无障碍分页行数。
- 建议在编辑器旁配置可见标签，或通过 `Rest` 传入描述性的 `aria-label`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| 方向键、`Home`、`End`、`PageUp`、`PageDown` | 移动光标（配合 `Shift` 选择；`Ctrl`/`Cmd`+`Home`/`End` 跳至文件首尾）。 |
| `Ctrl+A`（`Cmd+A`） | 全选文档内容。 |
| `Tab` / `Shift+Tab` | 增减缩进（按 `Ctrl+M` 切换 Tab 焦点模式后可跳出焦点）。 |
| `Ctrl+Z` / `Ctrl+Y` 或 `Ctrl+Shift+Z` | 撤销 / 重做编辑步骤。 |
| `Ctrl+F` / `Ctrl+H` | 打开查找 / 查找替换面板（`F3` / `Shift+F3` 跳转上下匹配项）。 |
| `Ctrl+D` / `Ctrl+Shift+L` | 添加下一个匹配项 / 选中当前词汇的所有匹配项。 |
| `Ctrl+Alt+Up` / `Ctrl+Alt+Down` | 在上方或下方添加多光标。 |
| `Alt+Up` / `Alt+Down` | 上下移动当前行（`Shift+Alt+Up`/`Down` 复制当前行）。 |
| `Ctrl+/` / `Shift+Alt+A` | 切换行注释 / 块注释。 |
| `Ctrl+Shift+[` / `Ctrl+Shift+]` | 折叠或展开当前代码块。 |
| `Ctrl+Space` / `Ctrl+Shift+Space` | 触发自动补全 / 参数签名提示。 |
| `F12` / `Shift+F12` / `Alt+F12` | 转到定义 / 查找引用 / 速览定义。 |
| `F2` / `Ctrl+.` | 重命名符号 / 打开快速修复与代码操作菜单。 |
| `F8` / `Shift+F8` | 跳转至下一个或上一个诊断问题。 |

## API 参考

`CodeEditor` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AcceptSuggestionOnEnter` | `string` | `"on"` | 按 Enter 是否接受当前补全建议：`"on"`、`"smart"` 或 `"off"`。 |
| `AccessibilityPageSize` | `int` | `500` | 暴露给屏幕阅读器的每页行数（`1..10000`）。 |
| `Borderless` | `bool` | `false` | 省略外层圆角面板边框与表面样式，方便无缝嵌入 IDE 标签窗格。 |
| `BracketPairColorizationEnabled` | `bool` | `true` | 是否对嵌套配对括号启用彩虹着色。 |
| `ColorDecorators` | `bool` | `true` | 是否在颜色字面量前绘制内联色块并支持取色器修改。 |
| `CursorBlinking` | `string` | `"blink"` | 光标闪烁模式：`"blink"`、`"smooth"`、`"phase"`、`"expand"` 或 `"solid"`。 |
| `CursorSmoothCaretAnimation` | `string` | `"off"` | 平滑光标位置动画：`"off"`、`"explicit"`（点击/导航）或 `"on"`（所有移动）。 |
| `CursorStyle` | `string` | `"line"` | 光标绘制样式：`"line"`、`"block"`、`"underline"`、`"line-thin"`、`"block-outline"` 或 `"underline-thin"`。 |
| `FindAutoFindInSelection` | `string` | `"never"` | 打开查找时是否自动限定在选区内：`"never"`、`"always"` 或 `"multiline"`。 |
| `FindSeedSearchStringFromSelection` | `string` | `"always"` | 打开查找时从选区填充搜索词的策略：`"never"`、`"always"` 或 `"selection"`。 |
| `FontSize` | `double` | `13.5` | 等宽编辑器字号（逻辑像素）。 |
| `FormatOnPaste` | `bool` | `false` | 粘贴内容时是否自动调用格式化器。 |
| `FormatOnType` | `bool` | `false` | 输入触发字符时是否自动格式化。 |
| `HoverDelayMs` | `int` | `300` | 鼠标悬停后弹出提示框的延迟毫秒数（`0..2000`）。 |
| `HoverEnabled` | `bool` | `true` | 是否启用鼠标悬停文档提示。 |
| `InlineStyle` | `string?` | `null` | 应用于编辑器根元素的可选行内 CSS 样式。 |
| `InsertSpaces` | `bool` | `true` | 按 `Tab` 时插入空格而非制表符。 |
| `IsReadOnly` | `bool` | `false` | 阻止编辑，同时保留光标选区、查找和导航能力。 |
| `LanguageId` | `string` | `"plaintext"` | Monarch 语言 ID 或显示名称（内置 89 种语言）。 |
| `LineHeightPx` | `double` | `0` | 显式行高像素值（`0` 表示按 `FontSize` 自动计算；正数限制在 `10..120`）。 |
| `LineNumbersMode` | `string` | `"on"` | 行号显示模式：`"on"`、`"off"` 或 `"relative"`。 |
| `LinkedEditing` | `bool` | `false` | 是否启用关联选区同步编辑（如成对 HTML/XML 标签名）。 |
| `MinimapMaxColumn` | `int` | `120` | 缩略图绘制的最大列数（`40..240`）。 |
| `MinimapRenderCharacters` | `bool` | `true` | 为 true 时在缩略图中绘制按词法着色的字符行，否则绘制色块。 |
| `MinimapScale` | `int` | `1` | 缩略图字符与行高缩放倍率（`1..3`）。 |
| `MinimapShowSlider` | `string` | `"always"` | 缩略图视口滑块显示时机：`"always"` 或 `"mouseover"`。 |
| `QuickSuggestions` | `bool` | `true` | 输入标识符时是否自动弹出补全建议。 |
| `RenderWhitespace` | `string` | `"selection"` | 空白符渲染策略：`"none"`、`"boundary"`、`"selection"`、`"trailing"` 或 `"all"`。 |
| `SemanticHighlighting` | `bool` | `true` | 当语言服务提供语义令牌时是否启用语义高亮。 |
| `ShowCodeLens` | `bool` | `true` | 是否在声明上方显示内联 CodeLens 注释。 |
| `ShowGlyphMargin` | `bool` | `false` | 是否显示左侧断点/诊断图标边栏。 |
| `ShowIndentGuides` | `bool` | `true` | 是否绘制缩进参考线并高亮当前作用域线。 |
| `ShowLineNumbers` | `bool` | `true` | 是否在边栏显示行号（与 `LineNumbersMode` 同步）。 |
| `ShowMinimap` | `bool` | `true` | 是否在右侧显示交互式代码缩略图。 |
| `SmoothScrolling` | `bool` | `false` | 是否对滚轮滚动和定位跳转启用平滑滚动动画。 |
| `StickyScroll` | `bool` | `true` | 滚动经过类、函数等作用域时是否将起始行吸顶固定。 |
| `StickyScrollMaxLineCount` | `int` | `5` | 吸顶固定显示的最大作用域行数。 |
| `SuggestOnTriggerCharacters` | `bool` | `true` | 输入语言触发字符时是否自动弹出补全提示。 |
| `TabSize` | `int` | `4` | 制表符宽度与单级缩进空格数。 |
| `Text` | `string` | `""` | 与 Piece Tree `TextModel` 同步的文档文本内容。 |
| `UseVsCodeDarkModernPalette` | `bool` | `false` | 启用 VS Code Dark Modern 表面调色板（`#1F1F1F` 背景）并激活暗色令牌主题。 |
| `WordWrap` | `bool` | `false` | 是否在视口边界处自动折行显示长行。 |
| `FontFamily` | `IReadOnlyList<string>?` | `null` | 自定义等宽字体回退列表。 |
| `ExternalCommandHandler` | `Func<CodeEditorCommand, CancellationToken, Task<bool>>?` | `null` | 代码操作附带命令的宿主执行委托。 |
| `ExternalWorkspaceEditHandler` | `Func<CodeEditorWorkspaceEdit, string, CancellationToken, Task<bool>>?` | `null` | 代码操作或符号重命名产生的跨文件工作区编辑宿主处理委托。 |
| `OnCursorPositionChanged` | `Action<CodeEditorCursorPositionChangedEventArgs>?` | `null` | 主光标或次光标位置变化后触发。 |
| `OnCursorSelectionChanged` | `Action<CodeEditorCursorSelectionChangedEventArgs>?` | `null` | 光标选区变化后触发。 |
| `OnNavigateLocation` | `Func<CodeEditorLocationLink, Task<bool>>?` | `null` | 转到定义/声明/实现时的宿主导航回调；返回 false 则回退到同文件跳转。 |
| `OnPeekLocations` | `Func<string, TextPosition, IReadOnlyList<CodeEditorLocationLink>, Task<bool>>?` | `null` | 速览定义或查找引用时的宿主展示回调；返回 false 则使用内置速览浮层。 |
| `OnReady` | `Action<CodeEditor>?` | `null` | 编辑器挂载完成并可进行命令式操作时触发。 |
| `OnShowReferences` | `Func<string, IReadOnlyList<CodeEditorLocationLink>, Task<bool>>?` | `null` | 查找引用收集到目标位置时通知宿主工作台填充引用面板。 |
| `OnTextChanged` | `Action<string>?` | `null` | 文档文本内容变化后触发。 |
| `OnUndoRedoStateChanged` | `Action?` | `null` | `CanUndo` 或 `CanRedo` 状态改变时触发。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `BreakpointMarkers` | `IReadOnlyList<CodeEditorBreakpointMarker>` | `只读` | 当前注册在边栏中的断点标记列表。 |
| `CanRedo` | `bool` | `只读` | 重做栈中是否存在可重做的编辑步骤。 |
| `CanUndo` | `bool` | `只读` | 撤销栈中是否存在可撤销的编辑步骤。 |
| `CodeLensCount` | `int` | `只读` | 当前文档中的 CodeLens 条目数量。 |
| `CursorCount` | `int` | `只读` | 当前活动光标数量（含主光标与多光标）。 |
| `DebugFrameMarker` | `CodeEditorDebugFrameMarker?` | `只读` | 当前调试器执行栈帧行标记（若已设置）。 |
| `Document` | `EditorDocument?` | `只读` | 构造函数传入的可选共享 `EditorDocument`。 |
| `HasSemanticTokens` | `bool` | `只读` | 当前模型是否已应用语义高亮令牌。 |
| `HasTextFocus` | `bool` | `只读` | 编辑器视口当前是否拥有文本输入焦点。 |
| `HoverContentMarkdown` | `string` | `只读` | 悬停提示框当前显示的 Markdown 内容。 |
| `InlayHintCount` | `int` | `只读` | 当前文档中的内联提示数量。 |
| `IsCodeActionOpen` | `bool` | `只读` | 代码操作菜单浮层是否处于打开状态。 |
| `IsHoverOpen` | `bool` | `只读` | 悬停文档浮层是否处于打开状态。 |
| `IsImeComposing` | `bool` | `只读` | 输入法是否正在进行组字输入。 |
| `IsInSnippetMode` | `bool` | `只读` | 是否处于代码片段制表位跳转模式。 |
| `IsParameterHintsOpen` | `bool` | `只读` | 函数参数签名提示浮层是否处于打开状态。 |
| `IsRenameOpen` | `bool` | `只读` | 内联符号重命名输入框是否处于打开状态。 |
| `IsSuggestOpen` | `bool` | `只读` | 自动补全建议弹窗是否处于打开状态。 |
| `SelectedSuggestion` | `CodeEditorCompletionItem?` | `只读` | 补全弹窗打开时当前高亮选中的补全项。 |

## 配套类型

### `CodeEditorBreakpointMarker`（struct）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `LineNumber` | `int` | `—` | 绘制断点标记的 1-based 行号。 |
| `State` | `CodeEditorBreakpointVisualState` | `—` | 决定边栏断点图标形态与颜色的视觉状态。 |
| `Tooltip` | `string?` | `null` | 鼠标悬停断点标记时显示的可选提示文本。 |

### `CodeEditorBreakpointVisualState`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Verified` | `0` | 已绑定到可执行代码的实心激活断点。 |
| `Unverified` | `1` | 尚未被调试器绑定的空心未验证断点。 |
| `Disabled` | `2` | 已禁用、执行时不会命中的灰显断点。 |
| `Conditional` | `3` | 附带条件表达式或命中次数的条件断点。 |
| `Logpoint` | `4` | 命中时仅输出日志而不暂停执行的菱形日志断点。 |

### `CodeEditorCommand`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 派发给 `ExternalCommandHandler` 的命令标识符。 |
| `Title` | `string` | `—` | 在代码操作或 CodeLens 中显示的可读标题。 |
| `Arguments` | `IReadOnlyList<object>?` | `null` | 传递给命令处理程序的可选位置参数列表。 |

### `CodeEditorCompletionItem`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 在补全列表中显示的主文本。 |
| `InsertText` | `string?` | `null` | 接受补全时插入的文本或片段（未指定时回退到 `Label`）。 |
| `Kind` | `CodeEditorCompletionKind` | `—` | 显示在补全项左侧的符号类型图标。 |
| `Detail` | `string?` | `null` | 显示在 `Label` 旁的类型或签名摘要。 |
| `Documentation` | `string?` | `null` | 显示在详情面板中的 Markdown 或纯文本说明。 |
| `SortText` | `string?` | `null` | 覆盖 `Label` 的可选排序键。 |
| `FilterText` | `string?` | `null` | 用于与用户输入前缀匹配的可选过滤文本。 |
| `Preselect` | `bool` | `false` | 为 true 时将此项作为补全弹窗的初始默认选中项。 |
| `ReplaceRange` | `TextRange?` | `null` | 接受补全时显式替换的文档字符范围。 |
| `IsSnippet` | `bool` | `false` | 为 true 时按带制表位的 VS Code 代码片段语法解析 `InsertText`。 |
| `SourceTag` | `string` | `—` | 用于标识提供者来源的标签文本。 |

### `CodeEditorCompletionKind`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Method` | `0` | 实例或静态方法成员。 |
| `Function` | `1` | 独立函数或委托。 |
| `Constructor` | `2` | 类型构造函数。 |
| `Field` | `3` | 类或结构体字段。 |
| `Variable` | `4` | 局部变量或参数。 |
| `Class` | `5` | 类声明。 |
| `Struct` | `6` | 值类型结构体声明。 |
| `Interface` | `7` | 接口契约声明。 |
| `Module` | `8` | 命名空间或模块容器。 |
| `Property` | `9` | 对象属性访问器。 |
| `Event` | `10` | 事件成员。 |
| `Operator` | `11` | 语言运算符符号。 |
| `Unit` | `12` | 单位或度量常量。 |
| `Value` | `13` | 字面量或计算值建议。 |
| `Constant` | `14` | 不可变常量值。 |
| `Enum` | `15` | 枚举类型声明。 |
| `EnumMember` | `16` | 枚举成员值。 |
| `Keyword` | `17` | 语言保留关键字。 |
| `Text` | `18` | 来自缓冲区词汇的纯文本补全。 |
| `Color` | `19` | 颜色字面量或色板令牌补全。 |
| `File` | `20` | 文件路径补全。 |
| `Reference` | `21` | 符号或跨文件引用补全。 |
| `Folder` | `22` | 目录路径补全。 |
| `TypeParameter` | `23` | 泛型类型参数。 |
| `Snippet` | `24` | 多行或参数化代码片段。 |

### `CodeEditorCursorChangeReason`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `NotSet` | `0` | 未指定的变化来源。 |
| `ContentFlush` | `1` | 因整份文档文本被替换而重置光标。 |
| `RecoverFromMarkers` | `2` | 编辑批次后从追踪标记恢复光标位置。 |
| `Explicit` | `3` | 通过键盘、鼠标或 `SetPosition`/`SetSelection` 显式移动。 |
| `Paste` | `4` | 粘贴剪贴板内容后光标跟随移动。 |
| `Undo` | `5` | 执行撤销操作后恢复光标。 |
| `Redo` | `6` | 执行重做操作后恢复光标。 |

### `CodeEditorCursorPositionChangedEventArgs`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Position` | `TextPosition` | `—` | 变更后的 1-based 主光标位置。 |
| `SecondaryPositions` | `IReadOnlyList<TextPosition>` | `—` | 其他多光标的位置列表。 |
| `Source` | `string` | `—` | 触发来源标识（如 `"keyboard"`、`"mouse"` 或 `"api"`）。 |
| `Reason` | `CodeEditorCursorChangeReason` | `—` | 说明光标移动原因的语义枚举。 |

### `CodeEditorCursorSelectionChangedEventArgs`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Selection` | `TextSelection` | `—` | 变更后的主选区范围（锚点 + 活动光标）。 |
| `SecondarySelections` | `IReadOnlyList<TextSelection>` | `—` | 其他多光标选区列表。 |
| `OldSelections` | `IReadOnlyList<TextSelection>?` | `null` | 变更前的旧选区列表。 |
| `Source` | `string` | `—` | 触发来源标识（如 `"keyboard"`、`"mouse"` 或 `"api"`）。 |
| `Reason` | `CodeEditorCursorChangeReason` | `—` | 说明选区变更原因的语义枚举。 |

### `CodeEditorDebugFrameMarker`（struct）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `LineNumber` | `int` | `—` | 调试器活动栈帧所在的 1-based 行号。 |
| `IsTopFrame` | `bool` | `—` | 是否为栈顶当前执行帧（true 显示黄色箭头，false 为调用方帧）。 |

### `CodeEditorDocumentTextEdits`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DocumentUri` | `Uri` | `—` | 接收编辑的目标文档 URI。 |
| `Version` | `int?` | `null` | 用于乐观并发校验的可选预期文档版本号。 |
| `Edits` | `IReadOnlyList<CodeEditorTextEdit>` | `—` | 要应用到 `DocumentUri` 的有序文本编辑列表。 |

### `CodeEditorLocationLink`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Uri` | `Uri` | `—` | 跳转或速览的目标文档 URI。 |
| `Range` | `TextRange` | `—` | 目标文档中符号的完整范围。 |
| `OriginSelectionRange` | `TextRange?` | `null` | 触发导航的源符号范围。 |
| `TargetSelectionRange` | `TextRange?` | `null` | 跳转落地后精准选中的目标标识符范围。 |

### `CodeEditorResourceOperation`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Kind` | `CodeEditorResourceOperationKind` | `—` | 资源文件操作类型（创建、重命名或删除）。 |
| `Uri` | `Uri?` | `null` | 创建或删除操作的目标 URI。 |
| `OldUri` | `Uri?` | `null` | 重命名操作的源 URI。 |
| `NewUri` | `Uri?` | `null` | 重命名操作的目标 URI。 |

## 相关组件

- [差异编辑器](/arc/diff-editor)：支持并排/内联视图、代码块回退和 `F7` 导航的代码对比编辑器。
- [公式编辑器](/arc/formula-editor)：基于 `CodeEditor` 构建的 Excel 风格公式编辑器，带实时求值与函数挑选器。
- [代码块](/arc/code-block)：带语法高亮与复制按钮的只读代码展示块。
- [Markdown](/arc/markdown)：支持 89 种 Monarch 语言着色的流式 Markdown 查看器。
- [多行文本框](/arc/textarea)：面向表单的纯文本多行输入框。

## 源码

- `src/AwA.Arc.Editor.Controls/CodeEditor/CodeEditor.cs`
- NuGet 包：`AwAUI.Arc.Editor.Controls`
