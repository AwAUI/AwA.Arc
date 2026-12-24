---
title: "PDF 查看器"
summary: "功能完整的 PDF 文档查看器，支持缩略图与目录大纲侧栏、单页/连续排版、NFKC 全文整词搜索与高亮、文本选择、缩放旋转、密码提示及安全链接策略。"
---

<Demo name="Interactive PDF Document Viewer" />

## 何时使用

`PdfViewer` 用于在应用内部打开并渲染 PDF 文档（`PdfDocument`，可接入原生 PDFium 后端或用于测试预览的 `SimulatedPdfDocument`），提供顶部工具栏、可折叠缩略图/目录大纲侧栏、支持 NFKC 归一化与整词匹配的全文搜索高亮、跨行文本选择、`0°/90°/180°/270°` 旋转、视口适应模式、加密文档密码输入以及安全外链策略（`PdfLinkPolicy`）。

- **合同、发票与财务系统**：多页浏览 PDF 文档，使用 `FitWidth` / `FitPage` 快速适配视口，并支持选中复制关键文本（`SelectedText`）。
- **技术手册与长篇规范**：通过可折叠的 `Outline` 目录树或 `Thumbnails` 页面缩略图快速跳转章节，并用全文检索定位关键词。
- **受密码保护的加密 PDF**：通过 `PdfErrorKind.PasswordRequired` 展示内置密码表单，并通过 `OnPasswordSubmit` 回调校验解锁。
- **不可信外部 PDF 审阅**：借助 `PdfLinkPolicy` 在内部页间安全跳转，并仅对 `http`、`https`、`mailto` 等白名单协议触发 `OnExternalLinkClick`。

## 何时不用

- **仅需展示位图扫描件或自定义矢量 `IPageSource` 页面，不需要 PDF 目录与全文检索**：请使用主包 `AwAUI.Arc` 中的[页面查看器](/arc/page-viewer)。
- **需要在文档页面上绘制矩形、多边形、点标记或印章水印**：请使用[图像标注器](/arc/image-annotator)。
- **需要随窄屏容器自动折行的流式文本排版**：请使用 [Markdown](/arc/markdown) 或[富文本查看器](/arc/rich-text-viewer)。

## 用法

安装 `AwAUI.Arc.Pdf`，并在应用启动时注册 Arc 主题令牌与 PDF 控件：

```bash
dotnet add package AwAUI.Arc.Pdf
```

```csharp
ArcTheme.Register();
AwA.Arc.Pdf.ArcPdfControls.Register();
// 在 UIRoot 挂载时附加主题：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Pdf

<PdfViewer Document="@_document"
           DefaultLayoutMode="PdfLayoutMode.Continuous"
           ShowToolbar="true"
           ShowSidebar="true"
           Width="920"
           Height="640"
           OnPageChanged="@(p => UpdatePageStatus(p))"
           OnExternalLinkClick="@(uri => ConfirmAndOpen(uri))" />
```

### C# 编程使用

传入 `PdfDocument`（或 `PdfSource`），可通过 `GoToPage`、`SetZoom`、`SetLayoutMode`、`FitWidth`、`FitPage`、`RotateClockwise`、`SearchAsync`、`NextMatch` 和 `PreviousMatch` 等命令式方法控制阅读器，并监听 `OnPasswordSubmit` 与 `OnSelectionChanged`：

```csharp
using AwA.Arc.Pdf;

var doc = new SimulatedPdfDocument(pageCount: 6);

var viewer = new PdfViewer
{
    Document = doc,
    DefaultLayoutMode = PdfLayoutMode.Single,
    ShowToolbar = true,
    ShowSidebar = true,
    Width = 760f,
    Height = 520f,
    OnPageChanged = pageIndex => Console.WriteLine($"第 {pageIndex + 1} 页"),
    OnExternalLinkClick = uri => OpenExternalBrowser(uri),
    OnPasswordSubmit = pwd => UnlockDocument(pwd),
    OnSelectionChanged = text => CopyOrInspect(text),
};
```

### 结构与状态

1. **工具栏（`arc-pdf-toolbar`）**：提供侧栏折叠开关、文档标题、`Prev`/页码读数/`Next`、`Single` 与 `Continuous` 布局切换、缩放 `−`/百分比/`+`、`Fit Width`、`Fit Page`、`Rotate` 顺时针旋转与 `Find` 搜索开关。
2. **搜索栏（`arc-pdf-search-bar`）**：展开在工具栏下方，包含实时搜索输入框、匹配计数（`1 / N`）以及 `Prev` / `Next` 跳转按钮。
3. **导航侧栏（`arc-pdf-sidebar`）**：`200 px` 宽的可折叠面板，可在已渲染缩略图（`Thumbnails`，最多缓存 24 页预览）与可点击的目录大纲（`Outline`）页签之间切换。
4. **舞台与纸张画布**：在保留式 `DrawingSurface` 上渲染白纸页面（明暗主题下均保持白纸呈现），叠加搜索命中高亮、文字选区高亮与可点击链接区域。
5. **密码与错误状态**：当 `ErrorKind="PdfErrorKind.PasswordRequired"` 时显示绑定 `OnPasswordSubmit` 的密码表单；其他 `PdfErrorKind` 状态则呈现清晰的错误提示页。

### 组合与外壳属性

`PdfViewer` 通过 `TailwindMerge.Cn` 将 `Class` 合并到外层容器，并通过 `Rest` 转发未匹配属性，同时在根节点同步 `data-page`、`data-page-count`、`data-layout` 与 `data-fit-mode` 状态属性。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

翻页、缩放档位调整、侧栏折叠与搜索命中高亮均即时响应，不附加晃动位移动画，确保在各种 `ArcThemeManager.MotionLevel` 设置下审阅长篇文档时干脆利落。

## 无障碍与键盘

- **ARIA 属性**：布局模式与适应模式按钮均标有 `aria-pressed="true"` / `"false"`；展示具名 PDF 文档时建议通过 `Rest` 为根元素补充描述性 `aria-label`。
- **键盘导航**：工具栏按钮、侧栏缩略图/目录条目、搜索输入框与密码表单均参与标准 `Tab` / `Shift+Tab` 焦点顺序。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在工具栏按钮、侧栏页签/列表项、搜索框与密码表单之间移动焦点。 |
| `Enter` / `Space` | 激活当前获得焦点的工具栏按钮、缩略图瓦片或目录大纲条目。 |
| `Enter` | 在搜索框或密码输入框聚焦时提交检索关键词或密码。 |

## 响应式与性能

- **有界位图缓存**：连续滚动模式按 `(PageIndex, Width, Height, Rotation)` 元组最多缓存 `24` 张（`MaxCachedContinuousPages`）已渲染页面位图，淘汰或组件卸载时自动释放底层图像内存。
- **尺寸边界钳制**：`Width` 钳制在 `320–2400` px 之间，`Height` 钳制在 `240–1600` px 之间。

## API 参考

`PdfViewer` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultLayoutMode` | `PdfLayoutMode` | `PdfLayoutMode.Single` | 初始页面布局模式（`Single` 单页或 `Continuous` 连续滚动）。 |
| `Document` | `PdfDocument?` | `null` | 已打开的 `PdfDocument` 实例（如 `SimulatedPdfDocument` 或原生 PDFium 文档）。 |
| `ErrorKind` | `PdfErrorKind?` | `null` | 可选错误状态类型，用于展示失败覆盖层或 `PasswordRequired` 密码表单。 |
| `ErrorMessage` | `string?` | `null` | 与 `ErrorKind` 配合展示的可读错误说明文本。 |
| `Height` | `float` | `640` | 查看器整体高度（设备无关像素，钳制范围 `240–1600`）。 |
| `ShowSidebar` | `bool` | `true` | 是否启用可折叠的缩略图/目录大纲侧边栏。 |
| `ShowToolbar` | `bool` | `true` | 是否显示顶部翻页、布局、缩放、旋转与搜索工具栏。 |
| `Source` | `PdfSource?` | `null` | 描述 PDF 来源的对象（文件、字节、流或 URI），用于标题回退展示。 |
| `Width` | `float` | `920` | 查看器整体宽度（设备无关像素，钳制范围 `320–2400`）。 |
| `OnExternalLinkClick` | `Action<Uri>?` | `null` | 点击通过 `PdfLinkPolicy` 安全校验的外部链接（`http`、`https`、`mailto`）时触发。 |
| `OnPageChanged` | `Action<int>?` | `null` | 当前页索引（从 0 开始）变化时触发。 |
| `OnPasswordSubmit` | `Action<string>?` | `null` | 在 `PasswordRequired` 表单提交密码时触发。 |
| `OnSelectionChanged` | `Action<string>?` | `null` | 文本选区发生变化时触发，传入当前 `SelectedText`。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `ActiveMatchIndex` | `int` | `-1` | 只读的当前激活搜索结果在 `SearchMatches` 中的索引（从 0 开始）。 |
| `CurrentFitMode` | `PdfFitMode` | `PdfFitMode.FitPage` | 只读的当前视口适应模式（`Custom`、`FitWidth` 或 `FitPage`）。 |
| `CurrentLayoutMode` | `PdfLayoutMode` | `PdfLayoutMode.Single` | 只读的当前页面布局模式（`Single` 或 `Continuous`）。 |
| `CurrentPageIndex` | `int` | `0` | 只读的当前页索引（从 0 开始）。 |
| `CurrentZoom` | `double` | `1` | 只读的当前缩放倍率（`0.25–4.0`）。 |
| `Outline` | `IReadOnlyList<PdfOutlineItem>` | `[]` | 只读的从 `Document` 中提取的树形目录大纲列表。 |
| `RotationDegrees` | `int` | `0` | 只读的页面顺时针旋转角度（`0`、`90`、`180` 或 `270`）。 |
| `SearchMatches` | `IReadOnlyList<PdfSearchMatch>` | `[]` | 只读的最近一次 `SearchAsync` 返回的全文匹配项列表。 |
| `SelectedText` | `string` | `""` | 只读的当前页面上用户选中的文本内容。 |

## 配套类型

### `PdfDestination`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `PageIndex` | `int` | `—` | PDF 文档内部跳转目标的从 0 开始页码索引。 |
| `PointInPage` | `Point?` | `—` | 目标页面内的可选定位坐标点。 |

### `PdfDocument`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `PageCount` | `int` | `—` | 已打开 PDF 文档的总页数。 |
| `Info` | `PdfDocumentInfo` | `—` | 文档元信息记录（标题、作者、主题、关键词与时间）。 |

### `PdfDocumentInfo`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string?` | `—` | 文档标题，存在时优先显示在顶部工具栏中。 |
| `Author` | `string?` | `—` | 文档作者元信息。 |
| `Subject` | `string?` | `—` | 文档主题摘要元信息。 |
| `Keywords` | `string?` | `—` | 文档关键词列表文本。 |
| `Creator` | `string?` | `—` | 最初创建该文档内容的应用程序名称。 |
| `Producer` | `string?` | `—` | 生成该 PDF 文件的转换器或库名称。 |
| `Created` | `DateTimeOffset?` | `—` | 元数据中记录的文档创建时间。 |
| `Modified` | `DateTimeOffset?` | `—` | 元数据中记录的最后修改时间。 |

### `PdfErrorKind`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `BackendUnavailable` | `0` | 当前平台尚未注册或找不到可用的 PDF 渲染后端。 |
| `NotFound` | `1` | 找不到目标 PDF 本地文件或远程资源。 |
| `Network` | `2` | 拉取远程 PDF 数据时发生网络传输错误。 |
| `Corrupt` | `3` | PDF 文件头、交叉引用表或内容流损坏无法解析。 |
| `Unsupported` | `4` | PDF 使用了暂不支持的加密方式或格式特性。 |
| `PasswordRequired` | `5` | 文档已加密，需要通过 `OnPasswordSubmit` 提供打开密码。 |
| `Aborted` | `6` | 文档加载过程在完成前被取消。 |

### `PdfFitMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Custom` | `0` | 使用调用方显式指定的缩放倍率。 |
| `FitWidth` | `1` | 按页面宽度等比缩放以填满舞台宽度。 |
| `FitPage` | `2` | 等比缩放使整页完整显示在舞台视口范围内。 |

### `PdfLayoutMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Single` | `0` | 在视口中央仅展示当前一页。 |
| `Continuous` | `1` | 将所有页面垂直排列在可滚动的连续视口中。 |

### `PdfOutlineItem`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | 显示在目录大纲侧栏中的书签或章节标题。 |
| `Destination` | `PdfDestination?` | `—` | 点击该目录项后跳转的目标页面与坐标。 |
| `Children` | `IReadOnlyList<PdfOutlineItem>` | `—` | 该条目下嵌套的子目录项集合。 |

### `PdfSearchMatch`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `PageIndex` | `int` | `—` | 命中结果所在的从 0 开始页码索引。 |
| `Start` | `int` | `—` | 命中子串在该页提取文本中的起始字符偏移。 |
| `Length` | `int` | `—` | 命中子串的字符长度。 |
| `Rects` | `Rect[]` | `—` | 覆盖单行或跨行命中文本的高亮矩形数组。 |
| `Bounds` | `Rect` | `—` | 包围整处命中区域的联合边界矩形。 |

### `PdfSource`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Kind` | `PdfSourceKind` | `—` | 来源类型（`File`、`Bytes`、`Stream` 或 `Uri`）。 |
| `FilePath` | `string?` | `—` | `Kind` 为 `File` 时的本地文件路径。 |
| `Bytes` | `ReadOnlyMemory<byte>` | `—` | `Kind` 为 `Bytes` 时的内存字节缓冲区。 |
| `OpenStream` | `Func<Stream>?` | `—` | `Kind` 为 `Stream` 时的可读流工厂委托。 |
| `Uri` | `Uri?` | `—` | `Kind` 为 `Uri` 时的远程或应用内资源地址。 |
| `DisplayName` | `string?` | `—` | 当 `PdfDocumentInfo.Title` 缺失时用于工具栏展示的回退名称。 |

### `PdfSourceKind`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `File` | `0` | 从本地文件系统路径打开 PDF。 |
| `Bytes` | `1` | 从内存 `ReadOnlyMemory<byte>` 缓冲区加载 PDF。 |
| `Stream` | `2` | 通过调用方提供的 `Func<Stream>` 委托读取 PDF。 |
| `Uri` | `3` | 通过 HTTP、HTTPS 或应用资源 `Uri` 加载 PDF。 |

## 相关组件

- [页面查看器](/arc/page-viewer)：不依赖原生 PDF 库的多页位图与 `IPageSource` 文档查看器。
- [图像标注器](/arc/image-annotator)：支持 OCR 联动、多边形标注与印章图层的文档工作台。
- [Markdown](/arc/markdown)：适合流式重排文本与技术文档的渲染组件。
- [终端](/arc/terminal-view)：高性能 VT100/xterm 终端模拟器。

## 源码

- `src/AwA.Arc.Pdf/Viewer/PdfViewer.cs`
- NuGet 包：`AwAUI.Arc.Pdf`
