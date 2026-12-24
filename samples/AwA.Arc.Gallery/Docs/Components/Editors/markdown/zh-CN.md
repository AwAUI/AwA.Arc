---
title: "Markdown"
summary: "基于 StreamMark 的流式 Markdown 查看器，支持 GFM、统一 diff、89 种语言 Monarch 语法高亮、原生 SVG Mermaid 图表与 RaTeX 数学公式。"
---

<Demo name="Streaming Reveal Playground" />

## 何时使用

`Markdown` 通过 `StreamMark` 将格式化 Markdown 文本、表格、提示块、统一 diff、围栏代码块、Mermaid 图表与 LaTeX 公式直接绘制到 AwAUI 的原生绘图与文本表面上。它既支持静态文档（`Text`），也支持通过 `Stream` 或 `Append` / `Complete` 逐词元流式输出 AI 回复，并可配置揭示特效与输出节奏。

- **流式 AI 助手回复**：在令牌到达时调用 `Append(chunk)`，结束时调用 `Complete()`，结合 `StreamReveal`（`Fade`、`SoftEdge`、`Decode`、`PixelTrail`、`BlurIn` 或 `Rise`）与 `ShowStreamCaret`，在不重解析已完成区块的前提下流畅浮现新文本。
- **版本发布说明、更新日志与应用内帮助**：传入静态 `Text`，即可渲染标题、交互式任务列表（`IsTaskInteractionEnabled`）、表格、GitHub 风格提示块以及自动折叠长代码的语法高亮块。
- **包含图表与数学公式的技术文档**：在 `Services` 中装配 `MermaidPlugin` 与 `RaTeXPlugin`，零 SkiaSharp 依赖即可渲染原生 SVG 流程图与数学公式。
- **集成目录与检索的文档阅读器**：调用 `GetOutline()`、`ScrollToAnchor(...)`、`Find(...)` 与 `CopySelectionAsync(...)`，轻松在文档外围搭建目录大纲、搜索栏或复制操作。

## 何时不用

- **完整的所见即所得富文本编辑**：使用 [富文本编辑器](/arc/rich-text-editor)。
- **零流式与图表插件开销的 `RichTextDocument`、HTML 或 JSON 轻量只读展示**：使用 [富文本查看器](/arc/rich-text-viewer)。
- **仅展示单段带复制按钮的语法高亮代码**：使用 [代码块](/arc/code-block)；需要编辑源码时使用 [代码编辑器](/arc/code-editor)。
- **需要排序或筛选的结构化数据表**：使用 [表格](/arc/table) 或 [数据网格](/arc/data-grid) 代替 Markdown 表格。

## 用法

安装 `AwAUI.Arc.Markdown` 并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc.Markdown
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc
@using StreamMark.AwAUI.Extensions
@using StreamMark.Mermaid
@using StreamMark.RaTeX

<Markdown Text="@_releaseNotes"
          FontSize="14"
          BlockSpacing="12"
          UseMonarchHighlighting="true"
          OpensLinks="true"
          Services="@_markdownServices"
          OnLinkClicked="@HandleLinkClick" />
```

### 结合流式揭示效果的 C# 用法

```csharp
using AwA.Arc;
using StreamMark.AwAUI.Rendering;
using StreamMark.Core.Pacing;

var stream = new MarkdownStream(
    reveal: StreamRevealOptions.SoftEdge(
        edgeChars: 18,
        tint: 0.85,
        hueDegrees: 140,
        unit: StreamRevealUnit.Letter,
        charsPerSecond: 110));

var viewer = new Markdown
{
    Stream = stream,
    ShowStreamCaret = true,
};

stream.Push("# 流式回复\n\n");
stream.Push("每个词元都会直接绘制在 AwAUI 原生 `DrawingContext` 上平滑呈现。");
stream.Complete();
```

### 完整 Markdown 预览

通过 `Services` 注册 `MermaidPlugin` 与 `RaTeXPlugin`，配合 `Markdown.DefaultServices`（或 `UseMonarchHighlighting = true`），即可在同一视图中渲染 GFM 表格、提示块、统一 diff、89 种语言 Monarch 语法着色、原生 SVG Mermaid 图表以及 RaTeX 数学公式。

<Demo name="Full Markdown Preview" />

### 流式输出（`Append` / `Complete` 与 `Stream`）

在 UI 线程上可以直接调用 `markdown.Append(chunk)` 推送文本片段，并在结束时调用 `markdown.Complete()`。`Markdown` 会自动创建并管理内部 `MarkdownStream`，并在节奏队列全部呈现前将 `IsStreaming` 保持为 `true`。若由后台线程推送数据，可自行创建 `MarkdownStream` 绑定到 `Stream`，并在工作线程调用 `stream.Push(...)`。

- `StreamReveal`：配置揭示效果（`Fade`、`SoftEdge`、`Decode`、`PixelTrail`、`BlurIn`、`Rise`）、节奏单位（`Letter`、`Word`、`Phrase`）和输出速率（`CharsPerSecond`）。
- `IsPaced`：设为 `false` 时，追加的文本片段将作为一个批次立即显示，不做节奏拆分。
- `RevealFadeDuration` 与 `RevealFadeInReducedMotion`：自定义淡入时长或控制减弱动效下的淡入行为。
- `RefreshMarkdown(string?)`：更新静态 `Text` 并尽可能保留当前阅读滚动锚点。

### 宿主导航、检索与选区

当 `IsDocumentReady` 为 `true`（通过 `OnDocumentReady` / `DocumentReady` 通知）后，宿主可通过以下公开方法控制文档：

- **大纲与锚点跳转**：`GetOutline()`、`ScrollToPoint(TextPoint)`、`ScrollToBlock(int)`、`ScrollToAnchor(string?)`、`CaptureAnchor()` 与 `RestoreAnchor(ReadingAnchor)`。
- **全文查找**：`Find(query, matchCase)`、`FindNext()`、`FindPrevious()`、`FindAt(index)` 与 `ClearSearch()`，配合 `MatchCount`、`CurrentMatchIndex` 与 `OnSearchChanged`。
- **文本选择与复制**：`SelectAll()`、`GetSelectedText()`、`GetSelectedMarkdown()`、`CopySelectionAsync(asMarkdown)`、`HasSelection` 与 `OnSelectionChanged`。

### 链接与交互任务项

- `OpensLinks`（默认 `true`）：未拦截时自动通过宿主启动器打开安全 URL；订阅 `OnLinkClicked` / `LinkClicked` 并标记已处理可在应用内自定义跳转。
- `IsTaskInteractionEnabled`：使 `- [ ]` / `- [x]` 任务复选框可点击交互，并触发 `OnTaskToggleRequested` / `TaskToggleRequested`。

### 设计令牌

`Markdown` 通过 `MarkdownArcStyle` 将 StreamMark 样式直接映射到当前激活的 `ArcThemeManager.Tokens`，使标题、引用、行内代码、代码块、提示块与文本选区自动跟随浅色/深色主题切换。

## 动效

- 流式输出节奏与揭示特效（`Fade`、`SoftEdge`、`Decode`、`PixelTrail`、`BlurIn`、`Rise`）遵守 `ArcThemeManager.MotionLevel`：**Full** 播放配置的揭示时长（默认淡入 `260 ms`），**Reduced** 缩短淡入（`140 ms` 或当 `RevealFadeInReducedMotion = false` 时关闭淡入），**Off** 则立即显示全部文本。

## 无障碍与键盘

- **文本选择与复制**：渲染文本支持通过 `SelectAll()` 与 `CopySelectionAsync()` 选中并复制；即使在语法高亮的代码块内，底层字符依然完整保留给辅助技术读取。
- **链接可辨识度**：链接同时带有下划线与强调色令牌，不单独依赖颜色区分。
- **流式状态播报**：可在视图外部结合 `IsStreaming` 向屏幕阅读器播报当前回复是否仍在生成中。

## API 参考

`Markdown` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `BlockSpacing` | `double` | `12` | 相邻 Markdown 块之间的垂直间距（像素）。 |
| `FontSize` | `double` | `14` | 基础正文字号（逻辑像素）。 |
| `ImageBaseUri` | `string?` | `null` | 用于解析相对图片路径的基准 URI。 |
| `ImageMaxSize` | `Size?` | `null` | 内嵌图片的最大显示尺寸限制。 |
| `InlineStyle` | `string?` | `null` | 应用于查看器根元素的可选行内 CSS 样式。 |
| `IsPaced` | `bool` | `true` | 是否对 `Append()` 流启用逐字/词节奏控制。 |
| `IsTaskInteractionEnabled` | `bool` | `false` | 是否允许用户点击切换 GFM 任务列表复选框。 |
| `LineHeight` | `double` | `NaN` | 显式行高覆盖值（为 `NaN` 时按 `Leading` 与 `FontSize` 自动计算）。 |
| `OpensLinks` | `bool` | `true` | 事件未被拦截时是否自动通过宿主启动器打开安全链接。 |
| `RevealFadeDuration` | `TimeSpan?` | `null` | `Append()` 增量片段的可选淡入时长覆盖。 |
| `RevealFadeInReducedMotion` | `bool` | `true` | 控制减弱动效模式下是否保留揭示淡入效果。 |
| `Services` | `MarkdownServices?` | `null` | StreamMark 插件集合（`MermaidPlugin`、`RaTeXPlugin`、`MarkdownHighlightPlugin`）及链接/图片策略。 |
| `ShowStreamCaret` | `bool` | `true` | 流式输出末尾是否显示呼吸光标。 |
| `Stream` | `MarkdownStream?` | `null` | 带节奏与揭示动效的实时增量文档流。 |
| `StreamReveal` | `StreamRevealOptions?` | `null` | 配置 `Append()` 流的揭示效果、节奏单位（`Letter`、`Word`、`Phrase`）和速率。 |
| `StyleOverride` | `MarkdownStyle?` | `null` | 可选的自定义 StreamMark 样式覆盖。 |
| `Text` | `string?` | `""` | 要渲染的静态 Markdown 源文本。 |
| `UseMonarchHighlighting` | `bool` | `true` | 是否对围栏代码块启用内置 89 种语言 Monarch 语法着色。 |
| `FontFamily` | `IReadOnlyList<string>?` | `null` | 自定义正文字体回退列表。 |
| `MonospaceFontFamily` | `IReadOnlyList<string>?` | `null` | 代码片段与代码块使用的自定义等宽字体列表。 |
| `Leading` | `double` | `1.6` | 当 `LineHeight` 为 `NaN` 时使用的行高倍数。 |
| `OnDocumentReady` | `Action?` | `null` | 文档快照解析完成、可执行大纲/查找/滚动查询时触发。 |
| `OnLinkClicked` | `Action<LinkClickedEventArgs>?` | `null` | 点击文档内链接时触发。 |
| `OnReady` | `Action<Markdown>?` | `null` | 组件首次挂载完成后触发，传出 `Markdown` 实例。 |
| `OnSearchChanged` | `Action?` | `null` | `Find` 匹配数量或当前命中索引变化时触发。 |
| `OnSelectionChanged` | `Action?` | `null` | 文档内文本选区变化时触发。 |
| `OnTaskToggleRequested` | `Action<TaskToggleRequestedEventArgs>?` | `null` | 开启 `IsTaskInteractionEnabled` 且点击任务复选框时触发。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `CurrentMatchIndex` | `int` | `只读` | 当前高亮搜索匹配项的从零开始索引（无匹配时为 `-1`）。 |
| `HasSelection` | `bool` | `只读` | 查看器内当前是否存在已选中文本。 |
| `IsDocumentReady` | `bool` | `只读` | 当前 `Text` 或 `Stream` 快照是否已完成解析与布局。 |
| `IsStreaming` | `bool` | `只读` | 活动流或节奏队列是否仍在输出中。 |
| `MatchCount` | `int` | `只读` | 当前搜索关键词命中的总匹配数。 |
| `View` | `MarkdownView?` | `只读` | 底层 StreamMark `MarkdownView` 实例。 |

## 相关组件

- [聊天会话](/arc/chat-thread)：在消息气泡中集成流式 `Markdown` 渲染、表情回应与输入区的会话组件。
- [富文本查看器](/arc/rich-text-viewer)：面向 `RichTextDocument`、Markdown、HTML 与 JSON 的轻量只读渲染器。
- [代码块](/arc/code-block)：带复制按钮的独立语法高亮代码块。
- [代码编辑器](/arc/code-editor)：内置 89 种 Monarch 语言的完整源码编辑器。
- [滚动区域](/arc/scroll-area)：用于承载长篇渲染 Markdown 文档的滚动容器。

## 源码

- `src/AwA.Arc.Markdown/Markdown.cs`
- NuGet 包：`AwAUI.Arc.Markdown`
