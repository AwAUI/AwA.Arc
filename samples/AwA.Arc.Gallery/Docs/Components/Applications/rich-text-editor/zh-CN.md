---
title: "富文本编辑器"
summary: "基于直接绘制画布的所见即所得块级富文本编辑器，内置浮动选区工具栏、斜杠命令、Monarch 语法高亮代码块、交互式表格、查找替换与 Markdown/HTML 双向转换。"
---

<Demo name="WYSIWYG Canvas Rich Text Editor" />

## 何时使用

`RichTextEditor` 是一款基于单块保留式 `DrawingSurface`（`RichTextEditorSurface`）绘制、由不可变 `RichTextEditorEngine` 驱动的块级所见即所得编辑器。它开箱支持行内样式、多级标题、嵌套列表、待办清单、引用块、Monarch 语法高亮代码块、可调整列宽的交互式表格、斜杠命令（`/`）、查找替换以及 Markdown/HTML 双向序列化。

- **发布说明与技术变更日志**：工程师可直接键入 `# `、`- `、`[] ` 或围栏代码块 ```` ``` ````，并将标准 Markdown 导出至发布流水线。
- **知识库与 Docs 风格文档撰写**：关闭顶部工具栏（`ShowToolbar="false"`），即可获得极简的左槽块手柄、选区浮动气泡栏和 `/` 命令菜单体验。
- **协作评论、故障复盘与公告草稿**：混合使用富文本行内标记、引用提示与日志代码块；发布后设置 `ReadOnly="true"`，允许读者选中复制而不可篡改。
- **Markdown/HTML 双向同步与字数统计**：绑定 `Markdown` 或 `Html` 属性并监听 `OnContentChanged` / `OnMarkdownChanged`，实现实时预览、自动保存与字数统计。

## 何时不用

- **无需排版与块结构的纯多行输入**：请使用轻量级的 [多行文本框](/arc/textarea)。
- **在输入框内提及人员或标签**：请使用支持自动补全与存储的 [提及输入框](/arc/mention-input)。
- **卡片标题或表格单元格内的单行原地重命名**：请使用 [行内编辑](/arc/inline-edit)。
- **纯代码展示与复制**：展示只读源代码清单时请使用 [代码块](/arc/code-block)。
- **静态展示 Markdown 或富文本内容**：无需编辑交互时请使用 [Markdown](/arc/markdown) 或 [富文本查看器](/arc/rich-text-viewer)。

## 用法

安装 `AwAUI.Arc.RichTextEditor`，并在应用启动时注册 Arc 主题令牌与富文本编辑器控件：

```bash
dotnet add package AwAUI.Arc.RichTextEditor
```

```csharp
ArcTheme.Register();
AwA.Arc.RichTextEditor.ArcRichTextEditorControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

绑定 `Markdown` 或 `Html`，并根据场景开关 `ShowToolbar`、`ShowFloatingToolbar`、`ShowBlockHandles` 与 `ShowStatusBar`：

```xml
@using AwA.Arc.RichTextEditor

<RichTextEditor Markdown="@_draftMarkdown"
                ShowToolbar="true"
                ShowFloatingToolbar="true"
                ShowBlockHandles="true"
                ShowStatusBar="true"
                Placeholder="输入 '/' 调出命令，或直接开始写作..."
                OnMarkdownChanged="@(md => _draftMarkdown = md)" />
```

### 编程式 C# 用法

直接实例化 `RichTextEditor`，或访问 `Engine`（`RichTextEditorEngine`）以执行无头编辑命令、撤销/重做、查找替换与格式转换：

```csharp
using AwA.Arc.RichTextEditor;

var editor = new RichTextEditor
{
    Markdown = "# Release Notes\n\nBuilt with **AwAUI** and *Arc* tokens.",
    ShowToolbar = true,
    ShowFloatingToolbar = true,
    ShowBlockHandles = true,
    ShowStatusBar = true,
    OnContentChanged = args => SyncPreview(args.Markdown, args.Html),
    OnCodeCopy = code => CopyToClipboard(code),
};
```

## 示例

### Docs 风格极简编辑面（浮动工具栏 + 斜杠命令）

隐藏顶部工具栏（`ShowToolbar="false"`）和底部状态栏（`ShowStatusBar="false"`），打造干净的 Docs 写作界面：选中文字弹出浮动格式气泡，悬停任意块显示左侧拖拽/转换手柄，或输入 `/` 与 Markdown 前缀（`# `、`- `、`[] `、`> `、```` ``` ````）。

<Demo name="Docs-style minimal surface (floating toolbar + slash commands)" />

### 只读渲染文档

设置 `ReadOnly = true` 后隐藏所有编辑工具栏与手柄，用于展示带语法高亮代码块与表格的只读文档，同时保留文本选择与复制能力。

<Demo name="Read-only rendered document" />

## 结构与状态

1. **顶部格式工具栏**（`ShowToolbar`）：可选栏位，包含块类型切换、行内格式按钮、文字/高亮颜色选择器、对齐方式、链接按钮及撤销/重做。
2. **书写画布**（`data-slot="arc-rte-surface"`）：单块保留式 `DrawingSurface`，直接绘制块级排版、列表符号、任务复选框、引用竖条、代码高亮、表格网格线、光标与选区，避免逐帧 DOM 重建。
3. **左侧槽块手柄**（`ShowBlockHandles`）：鼠标悬停时显示于块左侧，支持打开块转换、上移/下移和删除菜单。
4. **选区浮动气泡工具栏**（`ShowFloatingToolbar`）：选中非空文本时锚定在选区上方显示（当斜杠菜单、链接输入条或块手柄菜单打开时自动让位）。
5. **斜杠菜单、链接条与查找替换栏**：由 `/`、`Ctrl+K`、`Ctrl+F` 或 `Ctrl+H` 唤起的瞬态浮层，按 `Escape` 收起。
6. **底部状态栏**（`ShowStatusBar`）：展示当前光标所在块类型（`Paragraph`、`Heading 1`、`Code Block` 等）及等宽字数/字符数/块数统计。

### 交互状态

- **只读模式（`ReadOnly="true"`）**：隐藏顶部工具栏、块手柄与浮动工具栏，设置 `aria-readonly="true"` 并阻止内容修改，但保留文本选择、复制与 `Ctrl+F` 查找。
- **空文档占位符**：当初始段落为空时，在光标处以弱化颜色展示 `Placeholder`（默认 `"Type '/' for commands, or start writing..."`）。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到外层容器，`Rest` 通过 `[CaptureUnmatchedAttributes]` 透传未匹配属性。

### 设计令牌

本组件及其包样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

`RichTextEditor` 仅在画布脏区域重绘以保持零延迟键入，并通过保留元素样式覆写（`SetStyleOverride`）平滑驱动左侧块手柄跟随，不引发组件树重建。各类弹出工具栏与菜单遵循 `ArcThemeManager.MotionLevel`（**Full**、**Reduced**、**Off**）。

## 无障碍与键盘

- **语义角色与 ARIA**：外层容器标注 `role="region"` 与 `aria-label="Rich text editor"`；书写画布标注 `role="textbox"`、`aria-multiline="true"` 与 `aria-readonly`。
- 同页存在多个编辑器实例时，请通过 `Rest` 传入各自的 `aria-label` 进行区分。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Ctrl+B` / `Ctrl+I` / `Ctrl+U` | 切换选中区域或光标处的加粗、斜体或下划线样式（macOS 下使用 `⌘`）。 |
| `Ctrl+Shift+X` / `Ctrl+E` | 切换删除线或行内代码样式。 |
| `Ctrl+F` | 打开编辑器内置查找栏。 |
| `Ctrl+Z` / `Ctrl+Shift+Z`（或 `Ctrl+Y`） | 撤销或重做上一次不可变文档事务。 |
| `Ctrl+A` / `Ctrl+C` / `Ctrl+X` / `Ctrl+V` | 全选、复制、剪切或粘贴富文本 HTML 与纯文本片段。 |
| `Enter` / `Shift+Enter` | 拆分当前块（在空列表项或引用末尾回车退出），或在非代码块内插入软换行（`Shift+Enter`）。 |
| `Tab` / `Shift+Tab` | 增加或减少列表项缩进；在 `CodeBlock` 内插入两个空格。 |
| `/` | 在光标处打开斜杠命令菜单，快速插入或转换块类型。 |
| `Escape` | 关闭当前打开的斜杠菜单、块菜单、颜色面板、代码语言选择、链接栏或查找栏，并将焦点归还画布。 |

## 响应式与性能说明

- **零逐帧 DOM 重建**：`RichTextEditorSurface` 直接在单块 `DrawingSurface` 上完成排版测量与绘制，并集成原生 IME（`TextInputClient`），长文档下依然保持流畅输入与滚动。
- **自适应容器宽度**：编辑器根容器采用 `w-full` 布局，文本行随可用宽度自动折行，代码块与宽表格可独立承载横向内容。

## API 参考

`RichTextEditor` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Document` | `RichTextDocument?` | `null` | 受控或初始不可变结构化文档对象。 |
| `Html` | `string?` | `null` | 通过 `RichTextHtmlConverter` 转换的初始或同步 HTML 内容（`Document` 与 `Markdown` 为 `null` 时生效）。 |
| `Markdown` | `string?` | `null` | 通过 `RichTextMarkdownConverter` 转换的初始或同步 Markdown 内容（`Document` 为 `null` 时生效）。 |
| `Placeholder` | `string?` | `"Type '/' for commands, or start writing..."` | 空段落中显示的占位提示文本。 |
| `ReadOnly` | `bool` | `false` | 禁用编辑交互并隐藏所有编辑工具栏与手柄。 |
| `ShowBlockHandles` | `bool` | `true` | 显示左侧槽悬停块手柄，用于转换、重排或删除块。 |
| `ShowFloatingToolbar` | `bool` | `true` | 选中文本时显示锚定在选区上方的浮动格式气泡工具栏。 |
| `ShowStatusBar` | `bool` | `true` | 显示当前块类型以及等宽字数、字符数和块数统计。 |
| `ShowToolbar` | `bool` | `true` | 显示顶部的格式、颜色、对齐与块类型工具栏。 |
| `OnCodeCopy` | `Action<string>?` | `null` | 点击代码块复制按钮时触发的回调。 |
| `OnContentChanged` | `Action<RichTextContentChangedEventArgs>?` | `null` | 每次文档变更时触发，携带 `Document`、`PlainText`、`Markdown` 和 `Html`。 |
| `OnMarkdownChanged` | `Action<string>?` | `null` | 内容变更时触发的便捷回调，直接传入序列化后的 Markdown 字符串。 |
| `Class` | `string?` | `null` | 合并到编辑器根外壳上的附加 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性集合。 |
| `Engine` | `RichTextEditorEngine` | `随实例创建` | 底层无头编辑引擎，提供撤销/重做、查找/替换、剪贴板与表格变更命令。 |

## 配套类型

### `RichTextAlignment`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Start` | `0` | 将块文本对齐到阅读起始边（LTR 下为左对齐）。 |
| `Center` | `1` | 将块文本在书写区域内水平居中对齐。 |
| `End` | `2` | 将块文本对齐到阅读结束边（LTR 下为右对齐）。 |

### `RichTextBlock`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 块实例在编辑过程中的稳定唯一标识符。 |
| `Kind` | `RichTextBlockKind` | `—` | 块结构类型（`Paragraph`、`Heading1`、`CodeBlock`、`Table` 等）。 |
| `Runs` | `ImmutableArray<RichTextRun>` | `—` | 块内带行内样式的文本片段集合。 |
| `Language` | `string?` | `—` | `CodeBlock` 的代码语言标识（如 `"csharp"`、`"bash"`）。 |
| `IsChecked` | `bool` | `—` | `TaskListItem` 待办列表项的勾选完成状态。 |
| `IndentLevel` | `int` | `—` | 列表项从零开始的嵌套缩进层级。 |
| `Alignment` | `RichTextAlignment` | `—` | 块的水平对齐方式。 |
| `TableRows` | `ImmutableArray<RichTextTableRow>` | `—` | `Table` 块的行与单元格矩阵数据。 |
| `ImageSrc` | `string?` | `—` | `Image` 块的图像地址或路径。 |
| `ImageAlt` | `string?` | `—` | `Image` 块的替代文本描述。 |
| `PlainText` | `string` | `—` | 该块的纯文本内容。 |
| `Length` | `int` | `—` | 块内行内文本片段的 UTF-16 字符长度（原子块/表格为 `0`）。 |
| `IsListItem` | `bool` | `—` | 为无序、有序或待办列表项时为 true。 |
| `IsHeading` | `bool` | `—` | 为 `Heading1`、`Heading2` 或 `Heading3` 时为 true。 |
| `IsAtomic` | `bool` | `—` | 为不可拆分内部字符的原子块（`HorizontalRule`、`Image`）时为 true。 |
| `IsTextual` | `bool` | `—` | 当块包含可编辑的行内文本片段时为 true。 |
| `IsEmpty` | `bool` | `—` | 当块既无文字也无原子内容时为 true。 |

### `RichTextBlockKind`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Paragraph` | `0` | 标准正文段落块。 |
| `Heading1` | `1` | 一级标题块（`# `）。 |
| `Heading2` | `2` | 二级标题块（`## `）。 |
| `Heading3` | `3` | 三级标题块（`### `）。 |
| `BlockQuote` | `4` | 带前导竖线的缩进引用块（`> `）。 |
| `BulletListItem` | `5` | 无序项目符号列表项（`- `）。 |
| `OrderedListItem` | `6` | 有序数字编号列表项（`1. `）。 |
| `TaskListItem` | `7` | 带可切换 `IsChecked` 复选框的待办列表项（`[] `）。 |
| `CodeBlock` | `8` | 支持语法高亮与一键复制的围栏代码块（` ``` `）。 |
| `HorizontalRule` | `9` | 通栏水平分隔线（`---`）。 |
| `Table` | `10` | 支持多行多列编辑与调整宽度的表格块。 |
| `Image` | `11` | 携带 `ImageSrc` 与 `ImageAlt` 的独立图片块。 |

### `RichTextContentChangedEventArgs`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Document` | `RichTextDocument` | `—` | 更新后的不可变 `RichTextDocument` 文档快照。 |
| `PlainText` | `string` | `—` | 文档拼接后的纯文本表示。 |
| `Markdown` | `string` | `—` | 由 `RichTextMarkdownConverter` 序列化生成的 Markdown 文本。 |
| `Html` | `string` | `—` | 由 `RichTextHtmlConverter` 生成的净化 HTML 文本。 |

### `RichTextDocument`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Blocks` | `ImmutableArray<RichTextBlock>` | `—` | 组成文档的有序不可变块数组。 |
| `BlockCount` | `int` | `—` | `Blocks` 中的块总数。 |
| `PlainText` | `string` | `—` | 以换行符连接所有块得到的纯文本。 |
| `WordCount` | `int` | `—` | 统计全篇块文本中按空白分隔的词数。 |
| `CharacterCount` | `int` | `—` | 统计全篇块文本的总字符数。 |

## 相关组件

- [多行文本框](/arc/textarea)：无工具栏或块结构的纯多行文本输入框。
- [代码块](/arc/code-block)：带复制按钮的只读语法高亮代码展示组件。
- [Markdown](/arc/markdown)：用于展示智能体回复或帮助文章的静态 Markdown 渲染器。
- [富文本查看器](/arc/rich-text-viewer)：只读富文本文档展示组件。
- [提及输入框](/arc/mention-input)：支持行内 `@提及` 与 `#标签` 自动补全的文本输入控件。

## 源码

- `src/AwA.Arc.RichTextEditor/Components/RichTextEditor.cs`
- NuGet 包：`AwAUI.Arc.RichTextEditor`
