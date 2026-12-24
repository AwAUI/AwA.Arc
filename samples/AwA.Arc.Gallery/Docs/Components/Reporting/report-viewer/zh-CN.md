---
title: "报表预览器"
summary: "多页分区报表预览组件，支持缩放与适应页面、预印表单套打底图校准、可折叠打印设置以及 PDF/HTML/CSV/XLSX 导出。"
---

<Demo name="Multi-page report previewer" />

## 何时使用

`ReportViewer` 用于渲染并预览分页后的 `ReportDefinition`、`PrintTemplateDefinition` 或已生成的 `RenderedReport` 文档。内部通过高清晰矢量画布 `ReportPageCanvas` 呈现页面内容，提供页码跳转、缩放与适宽/适页控制、套打背景底图开关与校准微调、可折叠打印设置面板，以及纯 C# 实现的 PDF、HTML、CSV 和 XLSX 导出能力。

- **业务单据与对账单分页预览**：传入 `ReportDefinition` 与零反射数据源 `ReportDataSource`（`FromDictionaries` 或 `FromTyped`），在打印或下载前分页检查输出效果。
- **预印纸张套打（`套打`）对齐校验**：传入 `PrintTemplateDefinition` 后，可通过工具栏切换 `Overlay` 底图显示、开启 `ShowCalibrationCrosshairs` 校准准星，并在 `Page Setup` 面板中以 `±0.5 mm` 步长微调 `OffsetXMm` / `OffsetYMm`。
- **一键多格式导出**：绑定 `OnExport`（接收 `byte[]`）或 `OnExportText`（接收 HTML/CSV 文本），或从代码直接调用 `ExportPdf()`、`ExportHtml()`、`ExportCsv()` 与 `ExportXlsx()`。
- **异步加载与异常展示**：拉取数据时设置 `Loading="true"` 显示加载状态，接口出错时通过 `ErrorMessage` 呈现 `role="alert"` 错误视图。

## 何时不用

- **交互式设计报表版面与增删字段**：需要拖拽元素、调整分区高度或编辑 JSON 定义时，请使用 [Report designer](/arc/report-designer)。
- **直接阅读外部静态 PDF 文件**：无需依赖 `AwA.Arc.Reporting` 分区引擎的现成 PDF 文档，请使用 [PDF viewer](/arc/pdf-viewer)。
- **在线筛选、排序与行内编辑数据**：需要交互式数据分析而非打印分页预览时，请使用 [Data grid](/arc/data-grid) 或 [Pivot grid](/arc/pivot-grid)。

## 用法

安装 `AwAUI.Arc.Reporting`，并在应用启动时注册 Arc 主题令牌与报表控件：

```bash
dotnet add package AwAUI.Arc.Reporting
```

```csharp
ArcTheme.Register();
AwA.Arc.Reporting.ArcReportingControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Reporting

<ReportViewer Report="@_report"
              DataSource="@_dataSource"
              InitialZoom="0.85"
              ShowToolbar="true"
              ShowPrintSettings="false"
              OnExport="HandleExport"
              OnPrint="HandlePrint"
              Class="h-[520px] w-full" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Reporting;

ArcReportingControls.Register();

var viewer = new ReportViewer
{
    Class = "h-[520px] w-full",
    Report = reportDefinition,
    DataSource = dataSource,
    InitialZoom = 0.85,
    ViewportHeightPx = 460.0,
    OnExport = (format, bytes) => SaveExportedFile(format, bytes),
    OnPrint = rendered => PrintDocument(rendered),
};
```

### 结构与运行状态

1. **顶部工具栏（`arc-report-toolbar`）**：可通过 `ShowToolbar` 显隐，包含上一页/页码输入/下一页导航、缩放控制（`-`、百分比、`+`、`Fit W` 适宽、`Fit P` 适页）、套打底图开关 `Overlay`（存在 `Template` 或 `BackgroundForm` 时出现）、`Page Setup` 开关、`Export` 下拉菜单（`role="menu"`，支持 PDF/HTML/CSV/XLSX）以及配置了 `OnPrint` 后出现的 `Print` 主按钮。
2. **主预览画布区**：通过 `ReportPageCanvas` 渲染当前页，并在相应状态下自动切换为 **加载中**（`arc-report-loading`，`role="status"`）、**错误提示**（`arc-report-error`，`role="alert"`）或 **空状态**（`arc-report-empty`）。
3. **打印设置侧边栏（`arc-report-print-settings`）**：由 `Page Setup` 按钮或 `ShowPrintSettings="true"` 打开，提供纸张预设（`A4`、`A3`、`A5`、`Letter`、`Legal`）、页面方向（`Portrait` / `Landscape`）、边距读数以及套打 `OffsetXMm` / `OffsetYMm` `±0.5 mm` 微调按钮。
4. **底部状态栏（`arc-report-status`）**：以 `role="status"` 展示操作结果反馈（例如导出文件字节数）。

### 命令式控制与外壳属性

代码中可直接调用 `GoToPage(page)`、`NextPage()`、`PreviousPage()`、`SetZoom(zoom)`、`FitWidth()`、`FitPage()`、`ToggleBackgroundForm()`、`TogglePrintSettings()`、`ApplyPageSettings(settings)`、`ApplyCalibrationOffsets(xMm, yMm)`、`Refresh()` 以及 `ExportPdf()` / `ExportHtml()` / `ExportCsv()` / `ExportXlsx()`；根节点支持 `Class` 与 `Rest`（`[CaptureUnmatchedAttributes]`）。

### 最佳实践

- **在后台任务与预览器间共享时直接传入 `RenderedReport`**：可先通过 `ReportEngine.Render(...)` 预先分页并传入 `RenderedReport`，避免重复渲染开销。
- **根据容器高度设置 `ViewportWidthPx` 与 `ViewportHeightPx`**：未显式传参调用 `FitWidth()` 与 `FitPage()` 时，组件会依据这两个视口尺寸计算最佳缩放比例。
- **利用套打模式校验预印纸张**：将 `ShowCalibrationCrosshairs` 与 `Template` 配合使用，打印导出 PDF 时会按 `ShowBackgroundOnPrint` 自动决定是否保留底图。

## 动效

- `ReportViewer` 保持翻页、缩放与校准微调的即时清晰响应，避免多余位移动画影响对位判断。
- 工具栏按钮、下拉菜单与打印设置开关遵循全局 `ArcThemeManager.MotionLevel` 并提供清晰的 `--arc-focus-ring` 焦点指示。

## 无障碍与键盘

- **ARIA 角色与属性**：根节点挂载 `role="region"`、`tabindex="0"` 与 `aria-label`（取自 `AccessibleLabel`，默认 `"Report viewer"`）；工具栏为 `role="toolbar"`；导出菜单为 `role="menu"` / `role="menuitem"`（配合 `aria-haspopup="menu"` 与 `aria-expanded`）；切换按钮使用 `aria-pressed`；加载与错误视图分别使用 `role="status"` 与 `role="alert"`。

### 键盘交互

当焦点位于预览器容器内时：

| 按键 | 操作 |
| --- | --- |
| `ArrowRight` / `PageDown` | 切换至下一页（`NextPage()`）。 |
| `ArrowLeft` / `PageUp` | 切换至上一页（`PreviousPage()`）。 |
| `Home` | 跳转至第 `1` 页。 |
| `End` | 跳转至最后一页（`TotalPages`）。 |
| `+` / `=` | 放大显示比例 `+15%`（最高 `300%`）。 |
| `-` | 缩小显示比例 `-15%`（最低 `25%`）。 |
| `Escape` | 关闭打开的导出菜单，或收起打印设置侧边栏。 |

## API 参考

`ReportViewer` 的公开属性、只读状态与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Report` | `ReportDefinition?` | `null` | 当 `RenderedReport` 与 `Template` 为 `null` 时由引擎渲染的报表定义。 |
| `Template` | `PrintTemplateDefinition?` | `null` | 以套打校准预览模式渲染的打印模板。 |
| `DataSource` | `ReportDataSource?` | `null` | 绑定到分区表达式的零反射表格式数据源。 |
| `RenderedReport` | `RenderedReport?` | `null` | 可选的预渲染分页文档对象（优先级高于 `Report` 与 `Template`）。 |
| `Loading` | `bool` | `false` | 为 `true` 时显示加载中状态面板。 |
| `ErrorMessage` | `string?` | `null` | 非空时显示带错误文本的警告面板。 |
| `ShowToolbar` | `bool` | `true` | 是否显示顶部翻页、缩放与导出工具栏。 |
| `ShowPrintSettings` | `bool` | `false` | 挂载时是否默认展开打印设置侧边栏。 |
| `ShowCalibrationCrosshairs` | `bool` | `false` | 是否强制在渲染页面上显示校准十字准星。 |
| `InitialZoom` | `double` | `0.85` | 挂载时的初始缩放比例（限制在 `0.25` 到 `3.0` 之间）。 |
| `ViewportWidthPx` | `double` | `960` | 供 `FitWidth()` 与 `FitPage()` 计算用的默认视口宽度（像素）。 |
| `ViewportHeightPx` | `double` | `680` | 供 `FitPage()` 计算用的默认视口高度（像素）。 |
| `AccessibleLabel` | `string?` | `null` | `region` 根容器的无障碍名称（默认 `"Report viewer"`）。 |
| `OnExport` | `Action<ReportExportFormat, byte[]>?` | `null` | 导出 PDF、HTML、CSV 或 XLSX 后触发并传入格式与字节数组。 |
| `OnExportText` | `Action<ReportExportFormat, string>?` | `null` | 导出 HTML 或 CSV 后触发并传入格式与文本内容。 |
| `OnPageChanged` | `Action<int>?` | `null` | 翻页后触发并传入新的页码（从 1 开始）。 |
| `OnPrint` | `Action<RenderedReport>?` | `null` | 设置后显示 `Print` 按钮，点击时传入当前 `RenderedReport`。 |
| `Class` | `string?` | `null` | 合并到根容器上的附加 Tailwind/Arc 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至根元素的未匹配属性字典。 |
| `CurrentPageIndex` | `int` | `0` | 只读属性，当前页的从零开始索引。 |
| `CurrentPageNumber` | `int` | `1` | 只读属性，当前页的从 1 开始页码。 |
| `TotalPages` | `int` | `0` | 只读属性，当前文档总页数。 |
| `CurrentZoom` | `double` | `0.85` | 只读属性，当前缩放倍率（`0.25`–`3.0`）。 |
| `IsBackgroundVisible` | `bool` | `true` | 只读属性，预印套打底图当前是否可见。 |
| `IsExportMenuOpen` | `bool` | `false` | 只读属性，导出下拉菜单当前是否展开。 |
| `IsPrintSettingsOpen` | `bool` | `false` | 只读属性，打印设置侧边栏当前是否展开。 |
| `StatusNote` | `string` | `""` | 只读属性，底部状态栏显示的最新消息。 |

## 配套类型

### `ReportExportFormat`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Pdf` | `0` | 纯 C# 生成的 PDF 1.4 多页矢量文档（`.pdf`）。 |
| `Html` | `1` | 自包含的响应式 HTML 报表文档（`.html`）。 |
| `Csv` | `2` | 逗号分隔的表格数据导出（`.csv`）。 |
| `Xlsx` | `3` | OpenXML Excel 工作簿导出（`.xlsx`）。 |

### `RenderedReport`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | 渲染时捕获的报表标题。 |
| `Author` | `string?` | `null` | 来自 `ReportDefinition` 的可选作者信息。 |
| `GeneratedAt` | `DateTimeOffset` | `—` | 报表分页生成的时间戳。 |
| `PageSettings` | `ReportPageSettings` | `—` | 渲染所采用的纸张尺寸、方向与页边距配置。 |
| `Pages` | `IReadOnlyList<RenderedPage>` | `[]` | 包含矢量图元的不可变分页集合。 |
| `TotalPages` | `int` | `Pages.Count` | 计算得到的总页数。 |
| `Warnings` | `IReadOnlyList<string>` | `[]` | 渲染过程中产生的非致命诊断警告列表。 |
| `OffsetXMm` | `double` | `0` | 已应用的水平校准偏移量（毫米）。 |
| `OffsetYMm` | `double` | `0` | 已应用的垂直校准偏移量（毫米）。 |
| `ScaleX` | `double` | `1.0` | 已应用的水平缩放补偿系数。 |
| `ScaleY` | `double` | `1.0` | 已应用的垂直缩放补偿系数。 |
| `BackgroundForm` | `RenderedBackgroundForm?` | `null` | 用于预览或 PDF 导出的可选预印背景底图。 |
| `CalibrationPreview` | `bool` | `false` | 指示当前文档是否处于套打校准预览模式。 |

### `RenderedPage`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `PageNumber` | `int` | `—` | 在 `RenderedReport.Pages` 中从 1 开始的页码。 |
| `WidthMm` | `double` | `—` | 物理页面宽度（毫米，已考虑横纵向）。 |
| `HeightMm` | `double` | `—` | 物理页面高度（毫米，已考虑横纵向）。 |
| `Margins` | `ReportMargins` | `—` | 应用的页边距（毫米）。 |
| `Primitives` | `IReadOnlyList<RenderedPrimitive>` | `[]` | 定位后的文本、线条、矩形、复选框、图片与条码图元。 |
| `RowsOnPage` | `IReadOnlyList<IReportRow>` | `[]` | 落在当前页的数据行集合。 |
| `HasCalibrationCrosshairs` | `bool` | `false` | 控制本页是否绘制校准十字准星。 |
| `BackgroundForm` | `RenderedBackgroundForm?` | `null` | 附加到本页的预印背景底图配置。 |

### `RenderedBackgroundForm`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Base64` | `string?` | `null` | Base64 编码的背景引导图数据。 |
| `Bytes` | `byte[]?` | `null` | 可选原始图片字节数组。 |
| `MimeType` | `string` | `"image/png"` | 背景引导图 MIME 类型。 |
| `Opacity` | `double` | `0.45` | 预览透明度（`0..1`）。 |
| `ShowOnPreview` | `bool` | `true` | 控制预览阶段是否显示底图。 |
| `ShowOnPrint` | `bool` | `false` | 控制打印或 PDF 导出时是否嵌入底图。 |

### `ReportDefinition`、`PrintTemplateDefinition`、`ReportBand`、`CrossTabDefinition`、`ReportDataSource`、`ReportMargins`、`ReportBandKind`、`ReportOrientation`

这些结构与配置类型的完整成员说明请参见 [Report designer 配套类型](/arc/report-designer#配套类型)。

## 相关组件

- [Report designer](/arc/report-designer)：可视化分区与元素报表设计器，支持网格吸附、套打校准、撤销/重做与 JSON 读写。
- [PDF viewer](/arc/pdf-viewer)：用于阅读外部静态 PDF 文档的专用预览器。
- [Invoice studio](/arc/invoice-studio)：集成发票编辑与账单预览的复合区块。
- [Data grid](/arc/data-grid)：支持交互式排序、筛选与编辑的数据表格。

## 源码

- `src/AwA.Arc.Reporting/UI/ReportViewer.cs`
- NuGet 包：`AwAUI.Arc.Reporting`
