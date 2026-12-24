---
title: "富文本查看器"
summary: "轻量级只读渲染器，支持 RichTextDocument、Markdown、HTML 与 JSON 输入，零编辑引擎开销。"
---

<Demo name="Read-only Markdown rendering" />

## 何时使用

`RichTextViewer` 用于只需阅读、划词选择、复制代码块以及点击链接的场景。它在架构上**零分配**任何编辑基础设施——不创建 `RichTextEditorEngine`、`RichTextEditorSurface`、`TextInputClient`、光标闪烁计时器或撤销栈——非常适合高密度动态列表、预览卡片和只读详情面板。

- **只读展示 `RichTextEditor` 产出的文档**：直接将 `Document` 绑定到 `RichTextDocument` 快照（或通过 `RichTextJsonConverter` 序列化的 `Json`），在极低内存开销下保持与编辑器完全一致的排版还原度。
- **发布说明、帮助文章与知识库页面**：直接传入 `Markdown` 或 `Html` 字符串，并通过 `OnLinkClick` 与 `OnCodeCopy` 接入宿主路由和剪贴板。
- **多卡片列表或并排对比视图**：在同一页面挂载数十个只读文档卡片，无需为每个条目创建输入法客户端与光标计时器。
- **审计记录与已锁定审批备注**：以 `role="article"` 与 `aria-readonly="true"` 语义安全展示不可篡改的富文本记录。

## 何时不用

- **需要工具栏排版、光标与撤销重做的所见即所得富文本编辑**：使用 [富文本编辑器](/arc/rich-text-editor)。
- **需要逐词元流式输出 AI 回复、原生 SVG Mermaid 图表或 RaTeX 数学公式**：使用 [Markdown](/arc/markdown)。
- **需要行号、缩略图与 LSP 语言服务的源码编辑**：使用 [代码编辑器](/arc/code-editor)。
- **仅展示单段带语法高亮与复制按钮的代码**：使用 [代码块](/arc/code-block)。

## 用法

安装 `AwAUI.Arc.RichTextEditor` 并在应用启动时注册 Arc 主题令牌与富文本控件：

```bash
dotnet add package AwAUI.Arc.RichTextEditor
```

```csharp
ArcTheme.Register();
AwA.Arc.RichTextEditor.ArcRichTextEditorControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc.RichTextEditor

<RichTextViewer Markdown="@_releaseNotes"
                ShowCodeCopyButton="true"
                OnCodeCopy="@CopySnippet"
                OnLinkClick="@OpenUrl" />
```

### C# 命令式用法

```csharp
using AwA.Arc.RichTextEditor;

var viewer = new RichTextViewer
{
    Markdown = """
        # 版本说明 — 0.3.0-preview.5

        `RichTextViewer` 支持以零编辑引擎开销渲染 **RichTextDocument**、**Markdown**、**HTML** 或 **JSON**。
        """,
    ShowCodeCopyButton = true,
    OnCodeCopy = code => CopyToClipboard(code),
    OnLinkClick = url => OpenLink(url),
};
```

### 输入优先级与缓存机制

`RichTextViewer` 按严格优先级解析 `ResolvedDocument`：

1. `Document`（`RichTextDocument?`）——直接渲染结构化文档，无需转换。
2. `Markdown`（`string?`）——通过 `RichTextMarkdownConverter.FromMarkdown` 解析。
3. `Html`（`string?`）——通过 `RichTextHtmlConverter.FromHtml` 解析。
4. `Json`（`string?`）——通过 `RichTextJsonConverter.TryFromJson` 解析。

解析结果按源字符串键值缓存，输入未变时不会重复解析；已解码的内联位图会在组件卸载（`OnUnmount()`）时自动释放。

### 支持的块级与行内元素

- **标题**（`Heading1`、`Heading2`、`Heading3`），自动输出 `role="heading"` 与 `aria-level`（`1..3`）。
- **段落、引用块与分割线**（`Paragraph`、`BlockQuote`、`HorizontalRule`），支持文本对齐（`Start`、`Center`、`End`）及缩进层级（`IndentLevel`）。
- **列表**（`BulletListItem`、`OrderedListItem`、`TaskListItem`），支持多级嵌套与自动序号计算。
- **代码块**（`CodeBlock`），带语言标签头部及可选复制按钮（`ShowCodeCopyButton`、`OnCodeCopy`）。
- **表格与图片**（`Table`、`Image`），具备规范的表格与图片无障碍语义角色。

### 设计令牌

该组件及其样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- `RichTextViewer` 不运行持续动画或光标闪烁计时器；代码块复制按钮与链接悬停遵循主题标准颜色过渡。

## 无障碍与键盘

- **语义角色**：`article`（根容器标记 `aria-readonly="true"`）、`heading`（含 `aria-level`）、`separator`、`img`、`link`、`table`。
- **ARIA 属性**：`aria-hidden`、`aria-label`、`aria-level`、`aria-readonly`。
- 文档根容器启用 `select-text`，键盘与指针用户均可自由选中并复制正文文本。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在文档内可交互链接与代码块复制按钮之间移动焦点。 |
| `Enter` / `Space` | 触发聚焦的链接（`OnLinkClick`）或复制对应代码块（`OnCodeCopy`）。 |

## API 参考

`RichTextViewer` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Document` | `RichTextDocument?` | `null` | 结构化富文本文档（优先级高于 `Markdown`、`Html` 与 `Json`）。 |
| `Html` | `string?` | `null` | 当 `Document` 与 `Markdown` 为 null 时解析的 HTML 字符串。 |
| `Json` | `string?` | `null` | 当更高优先级输入均为 null 时通过 `RichTextJsonConverter` 解析的 JSON 字符串。 |
| `Markdown` | `string?` | `null` | 当 `Document` 为 null 时解析的 Markdown 字符串。 |
| `ShowCodeCopyButton` | `bool` | `true` | 是否在代码块顶部栏显示复制按钮。 |
| `OnCodeCopy` | `Action<string>?` | `null` | 点击代码块复制按钮时触发，传入代码文本。 |
| `OnLinkClick` | `Action<string>?` | `null` | 点击文档内链接时触发，传入目标链接地址。 |
| `Class` | `string?` | `null` | 合并到查看器根元素的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配属性集合。 |
| `ResolvedDocument` | `RichTextDocument` | `只读` | 当前解析生效的只读 `RichTextDocument` 快照。 |

## 配套类型

### `RichTextAlignment`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Start` | `0` | 块内容向起始边对齐（LTR 布局下为左对齐）。 |
| `Center` | `1` | 块内容水平居中对齐。 |
| `End` | `2` | 块内容向结束边对齐（LTR 布局下为右对齐）。 |

### `RichTextBlock`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用作列表协调键的稳定块标识符。 |
| `Kind` | `RichTextBlockKind` | `—` | 块类型（段落、标题、引用、列表项、代码块、分割线、表格或图片）。 |
| `Runs` | `ImmutableArray<RichTextRun>` | `—` | 该块包含的带样式行内文本片段集合。 |
| `Language` | `string?` | `null` | 当 `Kind` 为 `CodeBlock` 时的可选代码语言标识。 |
| `IsChecked` | `bool` | `false` | 当 `Kind` 为 `TaskListItem` 时的勾选完成状态。 |
| `IndentLevel` | `int` | `0` | 从零开始的缩进层级（每级渲染为 `24 px` 左边距）。 |
| `Alignment` | `RichTextAlignment` | `Start` | 应用于该块的水平对齐方式。 |
| `TableRows` | `ImmutableArray<RichTextTableRow>` | `—` | 当 `Kind` 为 `Table` 时的行列矩阵数据。 |
| `ImageSrc` | `string?` | `null` | 当 `Kind` 为 `Image` 时的图片源地址或 Data URI。 |
| `ImageAlt` | `string?` | `null` | 当 `Kind` 为 `Image` 时的图片替代文本。 |
| `PlainText` | `string` | `—` | 块内全部行内片段拼接后的纯文本内容。 |
| `Length` | `int` | `—` | 块内行内文本片段的 UTF-16 字符长度（原子块与表格为 `0`）。 |
| `IsListItem` | `bool` | `—` | 是否为无序、有序或任务列表项。 |
| `IsHeading` | `bool` | `—` | 是否为 `Heading1`、`Heading2` 或 `Heading3` 标题块。 |
| `IsAtomic` | `bool` | `—` | 是否为 `HorizontalRule`、`Table` 或 `Image` 等非文本原子块。 |
| `IsTextual` | `bool` | `—` | 是否为包含行内 `Runs` 的文本类块。 |
| `IsEmpty` | `bool` | `—` | 块是否不包含任何文本或原子载荷。 |

### `RichTextBlockKind`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Paragraph` | `0` | 标准正文段落块。 |
| `Heading1` | `1` | 一级标题块（`aria-level="1"`）。 |
| `Heading2` | `2` | 二级标题块（`aria-level="2"`）。 |
| `Heading3` | `3` | 三级标题块（`aria-level="3"`）。 |
| `BlockQuote` | `4` | 带左侧强调边框的缩进引用块。 |
| `BulletListItem` | `5` | 无序项目符号列表项。 |
| `OrderedListItem` | `6` | 自动编号的有序列表项。 |
| `TaskListItem` | `7` | 根据 `IsChecked` 渲染勾选状态的任务清单项。 |
| `CodeBlock` | `8` | 带可选语言头与复制按钮的等宽代码块。 |
| `HorizontalRule` | `9` | 通栏水平分割线（`role="separator"`）。 |
| `Table` | `10` | 基于 `TableRows` 渲染的结构化表格。 |
| `Image` | `11` | 基于 `ImageSrc` 与 `ImageAlt` 渲染的嵌入式图片块。 |

### `RichTextDocument`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Blocks` | `ImmutableArray<RichTextBlock>` | `—` | 文档包含的有序块列表。 |
| `BlockCount` | `int` | `—` | `Blocks` 中的块总数。 |
| `PlainText` | `string` | `—` | 所有块以换行符拼接后的纯文本表示。 |
| `WordCount` | `int` | `—` | 跨所有块统计的按空白分隔词数。 |
| `CharacterCount` | `int` | `—` | 所有块文本的总 UTF-16 字符数。 |

## 相关组件

- [富文本编辑器](/arc/rich-text-editor)：用于创建并编辑 `RichTextDocument` 的全功能所见即所得编辑器。
- [Markdown](/arc/markdown)：基于 StreamMark 的流式 Markdown 查看器，支持 Mermaid 图表与 RaTeX 公式。
- [代码块](/arc/code-block)：带复制按钮的独立语法高亮代码块。
- [附件面板](/arc/attachment-panel)：带内联文档预览的多文件附件管理器。

## 源码

- `src/AwA.Arc.RichTextEditor/Components/RichTextViewer.cs`
- NuGet 包：`AwAUI.Arc.RichTextEditor`
