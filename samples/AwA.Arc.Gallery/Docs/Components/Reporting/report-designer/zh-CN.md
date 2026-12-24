---
title: "报表设计器"
summary: "可视化分区与元素报表设计器，支持网格吸附拖拽缩放、属性检查器、套打偏移校准、撤销/重做快照、JSON 存取与即时预览。"
---

<Demo name="Visual band & element designer" />

## 何时使用

`ReportDesigner` 为基于分区（Band）的 `ReportDefinition` 报表定义与物理套打模板 `PrintTemplateDefinition` 提供完整的可视化编排工作台。用户可以在毫米级画布上添加结构分区、拖拽和缩放元素并按网格吸附、在右侧属性检查器修改坐标与表达式、校准物理套打的 X/Y 偏移与缩放、通过 NativeAOT 安全的 JSON 快照执行撤销/重做，并一键切换至内置的 [Report viewer](/arc/report-viewer) 实时预览分页效果。

- **自助式业务报表设计**：让财务、物流或运营人员直观设计发票、发运单和分组汇总报表，无需手写 JSON。
- **预印纸张套打模板校准**：绑定包含扫描底图（`BackgroundImageBase64`）的 `PrintTemplateDefinition`，以 `±0.5 mm` 步长微调 `OffsetXMm`、`OffsetYMm` 与 `ScaleX`/`ScaleY`，让动态字段精准落印在预印单据格位上。
- **多层级结构分区编排**：通过左侧边栏统一管理 `ReportHeader`、`PageHeader`、`GroupHeader`、`Detail`、`GroupFooter`、`PageFooter`、`ReportFooter`、`Subreport` 与 `CrossTab` 交叉透视分区。
- **NativeAOT 零反射持久化**：借助 `ReportJsonContext` 源生成上下文执行 `SaveJson()`、`LoadJson()` 与 `OnJsonSaved`，确保零反射裁剪安全。

## 何时不用

- **仅需只读预览、打印或导出报表**：最终用户只需翻页、调整打印设置或导出 PDF/HTML/CSV/XLSX 时，请直接使用 [Report viewer](/arc/report-viewer)。
- **浏览器/桌面内的交互式数据表格分析**：需要实时排序、筛选与单元格编辑时，请使用 [Data grid](/arc/data-grid) 或 [Pivot grid](/arc/pivot-grid)。
- **展示外部已生成的静态 PDF 文件**：无需版面设计能力时，请使用 [PDF viewer](/arc/pdf-viewer)。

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

<ReportDesigner Report="@_report"
                DataSource="@_sampleData"
                GridSizeMm="2.0"
                SnapToGrid="true"
                OnReportChanged="SaveDraft"
                OnJsonSaved="PersistJson"
                Class="h-[640px] w-full" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Reporting;

ArcReportingControls.Register();

var designer = new ReportDesigner
{
    Class = "h-[640px] w-full",
    Report = ReportDefinition.CreateDefault("发运汇总单"),
    DataSource = sampleDataSource,
    GridSizeMm = 2.0,
    SnapToGrid = true,
    OnReportChanged = updated => SaveDraft(updated),
    OnJsonSaved = json => PersistTemplateJson(json),
};
```

### 工作区结构与功能分区

1. **顶部工具栏（`arc-designer-toolbar`）**：包含当前模式标题（`Report Designer` 或 `Print Template Designer`）、`Undo`/`Redo` 按钮（最多保留 `100` 步历史快照）、`Snap` / `Grid` / `Overlay` 开关、画布缩放（`30%` 至 `250%`）、`Save JSON` / `Load JSON` 抽屉开关以及 `Preview` / `Back to Design` 预览切换按钮。
2. **左侧工具箱与分区大纲**：提供元素工具箱（`Text`、`Field`、`Image`、`Line`、`Rect`、`CheckBox`、`Barcode`、`Table`）及分区列表与添加入口（覆盖 `ReportHeader`、`Detail`、`GroupHeader`、`CrossTab`、`Subreport` 等全部分区类型）。
3. **毫米级设计画布**：按物理毫米比例呈现纸张边界、对齐网格、可选扫描底图叠加层，以及支持拖拽移动和角落缩放的元素选框（开启 `IsSnapToGrid` 时按 `GridSizeMm` 自动吸附）。
4. **右侧检查器与套打校准面板（`arc-designer-calibration`）**：编辑当前选中分区或元素的几何位置、表达式、颜色属性，以及 `PrintTemplateDefinition` 的 `OffsetXMm` / `OffsetYMm` / `ScaleX` / `ScaleY` 校准参数。
5. **JSON 抽屉（`arc-designer-json-drawer`）与状态栏（`arc-designer-status`）**：可展开的 AOT 安全 JSON 编辑抽屉（`Generate` / `Apply` / `Close`）以及 `role="status"` 状态栏，展示操作反馈及分区数、撤销/重做栈深度。

### 命令式编辑 API 与外壳属性

`ReportDesigner` 提供完整的命令式控制方法（`Undo()`、`Redo()`、`SelectBand(bandId)`、`SelectElement(bandId, elementId)`、`AddElement(kind, bandId)`、`AddBand(kind)`、`MoveElement(...)`、`ResizeElement(...)`、`DeleteSelected()`、`UpdateCalibration(...)`、`TogglePreview()`、`ToggleSnapToGrid()`、`SaveJson()` 与 `LoadJson(json)`），并通过 `Class` 和 `Rest`（`[CaptureUnmatchedAttributes]`）支持根节点定制。

### 最佳实践

- **传入具有代表性的 `DataSource`**：提供真实样例数据，以便点击 `Preview` 时立即检验分页、分组与交叉表效果。
- **安心使用变更回调中的克隆实例**：`OnReportChanged` 与 `OnTemplateChanged` 回传的是深拷贝后的克隆对象，外部保存逻辑不会污染设计器内部撤销历史。
- **物理套打保持 `ShowBackgroundOnPrint = false`**：底图仅在设计与预览阶段用于对位参考，避免实际打印时重复印在预印纸张上。

## 动效

- 画布上的拖拽移动与边角缩放采用即时、高精度的毫米坐标反馈，不使用会产生位置过冲的弹簧物理，确保对齐操作准确干脆。
- 内嵌的 `ReportViewer` 预览与工具栏控件遵循全局 `ArcThemeManager.MotionLevel` 与 `--arc-focus-ring` 焦点指示。

## 无障碍与键盘

- **应用区域与工具栏语义**：根节点声明 `role="application"`、`tabindex="0"` 与 `aria-label`（取自 `AccessibleLabel`，默认 `"Report designer"`），顶部栏使用 `role="toolbar"`，底部状态栏使用 `role="status"`。
- **按钮状态反馈**：工具栏与校准切换按钮均提供明确的 `aria-label` 与 `aria-pressed="true"|"false"`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Ctrl+Z` / `Cmd+Z` | 撤销上一步修改（`Undo()`）。 |
| `Ctrl+Shift+Z` / `Cmd+Shift+Z` 或 `Ctrl+Y` | 重做上一步撤销的修改（`Redo()`）。 |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown` | 按 `GridSizeMm`（默认 `2.0 mm`）微调当前选中元素位置；按住 `Shift` 时按 `0.5 mm` 精细微调。 |
| `Delete` / `Backspace` | 删除当前选中的元素，或删除当前选中的分区（至少保留一个分区）。 |

## API 参考

`ReportDesigner` 的公开属性、只读状态与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Report` | `ReportDefinition?` | `null` | 未传入 `Template` 时绑定的初始报表定义。 |
| `Template` | `PrintTemplateDefinition?` | `null` | 包含纸张设置、套打校准偏移与内嵌 `ReportDefinition` 的套打模板。 |
| `DataSource` | `ReportDataSource?` | `null` | 切换实时预览时绑定的零反射样例数据源。 |
| `GridSizeMm` | `double` | `2.0` | 网格吸附及方向键微调步长（毫米，需 `> 0.1`）。 |
| `SnapToGrid` | `bool` | `true` | 挂载时初始化的网格吸附开关状态。 |
| `AccessibleLabel` | `string?` | `null` | `application` 根容器的无障碍标签（默认 `"Report designer"`）。 |
| `OnReportChanged` | `Action<ReportDefinition>?` | `null` | 发生编辑或撤销/重做时触发，回传克隆后的 `ReportDefinition`。 |
| `OnTemplateChanged` | `Action<PrintTemplateDefinition>?` | `null` | 编辑套打模板时触发，回传克隆后的 `PrintTemplateDefinition`。 |
| `OnJsonSaved` | `Action<string>?` | `null` | 调用 `SaveJson()` 时触发并回传序列化后的 JSON 字符串。 |
| `Class` | `string?` | `null` | 合并到根工作区容器的附加 Tailwind/Arc 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至根元素的未匹配属性字典。 |
| `CurrentReport` | `ReportDefinition` | `ReportDefinition.CreateDefault("Sales Report")` | 只读属性，返回当前工作中的 `ReportDefinition`。 |
| `CurrentTemplate` | `PrintTemplateDefinition?` | `null` | 只读属性，返回当前工作中的 `PrintTemplateDefinition`（若有）。 |
| `IsPreviewMode` | `bool` | `false` | 只读属性，表示当前是否处于内置 `ReportViewer` 预览模式。 |
| `IsSnapToGrid` | `bool` | `true` | 只读属性，当前网格吸附是否开启。 |
| `SelectedBandId` | `string?` | `null` | 只读属性，当前选中分区的 ID。 |
| `SelectedElementId` | `string?` | `null` | 只读属性，当前选中元素的 ID。 |
| `CanUndo` | `bool` | `false` | 只读属性，是否存在可撤销的历史快照。 |
| `CanRedo` | `bool` | `false` | 只读属性，是否存在可重做的历史快照。 |
| `StatusMessage` | `string` | `""` | 只读属性，底部状态栏显示的最新状态文本。 |

## 配套类型

### `ReportDefinition`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | 10 位 GUID | 报表定义的唯一标识。 |
| `Name` | `string` | `"Untitled Report"` | 报表内部名称或目录标识名。 |
| `Title` | `string` | `"Report"` | 报表渲染与导出时使用的显示标题。 |
| `Author` | `string?` | `null` | 可选作者元数据。 |
| `Description` | `string?` | `null` | 可选模板说明文本。 |
| `Version` | `string` | `"1.0"` | 报表模板版本号字符串。 |
| `Unit` | `ReportUnit` | `Millimeter` | 布局坐标与尺寸使用的度量单位。 |
| `PageSettings` | `ReportPageSettings` | `new()` | 纸张规格、方向、页边距与页眉/页脚高度配置。 |
| `Bands` | `List<ReportBand>` | `[]` | 构成报表结构的有序分区集合。 |
| `Parameters` | `Dictionary<string, string>` | `{}` | 大小写不敏感的默认报表参数字典。 |

### `PrintTemplateDefinition`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | 10 位 GUID | 套打模板的唯一标识。 |
| `Name` | `string` | `"Print Template"` | 套打模板显示名称。 |
| `Description` | `string?` | `null` | 可选物理单据用途说明。 |
| `Version` | `string` | `"1.0"` | 模板版本号字符串。 |
| `PageSettings` | `ReportPageSettings` | `new()` | 与内嵌 `Report` 同步的物理纸张配置。 |
| `OffsetXMm` | `double` | `0` | 物理打印水平校准偏移量（毫米）。 |
| `OffsetYMm` | `double` | `0` | 物理打印垂直校准偏移量（毫米）。 |
| `ScaleX` | `double` | `1.0` | 水平打印缩放补偿系数（`0.5`–`1.5`）。 |
| `ScaleY` | `double` | `1.0` | 垂直打印缩放补偿系数（`0.5`–`1.5`）。 |
| `BackgroundImageBase64` | `string?` | `null` | 可选扫描预印表单底图的 Base64 编码字符串。 |
| `BackgroundImageMimeType` | `string` | `"image/png"` | 底图 MIME 类型。 |
| `BackgroundImageOpacity` | `double` | `0.45` | 预览时扫描底图的不透明度（`0..1`）。 |
| `ShowBackgroundOnPreview` | `bool` | `true` | 是否在设计与预览时显示扫描底图辅助对位。 |
| `ShowBackgroundOnPrint` | `bool` | `false` | 套打场景默认 `false`，防止把辅助底图重复打印到预印纸张上。 |
| `GridSizeMm` | `double` | `5.0` | 画布对齐网格间距（毫米）。 |
| `SnapToGrid` | `bool` | `true` | 拖拽和调整尺寸时是否吸附到网格。 |
| `ShowGrid` | `bool` | `true` | 是否在设计画布上显示毫米对齐网格。 |
| `ShowCalibrationCrosshairs` | `bool` | `true` | 校准预览时是否绘制十字准星标记。 |
| `DetailRegionStartYMm` | `double` | `0` | 预印表单动态明细区域起始 Y 坐标（毫米）。 |
| `DetailRegionHeightMm` | `double` | `0` | 预印表单动态明细区域预留高度（毫米）。 |

### `ReportBand`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | 10 位 GUID | 分区唯一标识。 |
| `Name` | `string` | `""` | 分区大纲中显示的名称。 |
| `Kind` | `ReportBandKind` | `Detail` | 分区类型（`ReportHeader`、`Detail`、`GroupHeader`、`CrossTab` 等）。 |
| `HeightMm` | `double` | `12.0` | 分区高度（毫米）。 |
| `Visible` | `bool` | `true` | 控制分页渲染时该分区是否可见。 |
| `KeepTogether` | `bool` | `false` | 尽量避免分区内部元素跨页拆分。 |
| `PageBreakBefore` | `bool` | `false` | 渲染该分区前强制换页。 |
| `PageBreakAfter` | `bool` | `false` | 渲染该分区后强制换页。 |
| `GroupExpression` | `string?` | `null` | 用于 `GroupHeader`/`GroupFooter` 的分组键表达式。 |
| `GroupLevel` | `int` | `0` | 多级分组的嵌套层级（从零开始）。 |
| `RepeatOnEveryPage` | `bool` | `false` | 分组跨页时是否在每页顶部重复打印组头。 |
| `SortAscending` | `bool?` | `null` | 按分组键升序（`true`）、降序（`false`）排序，或保持原序（`null`）。 |
| `BackgroundColor` | `string?` | `null` | 可选分区带十六进制背景填充色。 |
| `BorderColor` | `string?` | `null` | 可选分区带十六进制边框颜色。 |
| `BorderWidthMm` | `double` | `0` | 分区边框宽度（毫米）。 |
| `Elements` | `List<ReportElement>` | `[]` | 分区内放置的可视元素集合（文本、字段、条码、表格等）。 |
| `SubreportDefinition` | `ReportDefinition?` | `null` | 当 `Kind` 为 `Subreport` 时嵌套渲染的子报表定义。 |
| `SubreportDataKey` | `string?` | `null` | 为子报表分区解析子数据集的数据键名。 |
| `CrossTab` | `CrossTabDefinition?` | `null` | 当 `Kind` 为 `CrossTab` 时使用的交叉透视表配置。 |

### `CrossTabDefinition`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `RowField` | `string` | `""` | 提供透视行表头的数据字段名。 |
| `ColumnField` | `string` | `""` | 提供透视列表头的数据字段名。 |
| `ValueField` | `string` | `""` | 在交叉单元格中参与聚合的数值字段名。 |
| `Aggregate` | `CrossTabAggregate` | `Sum` | 聚合函数（`Sum`、`Count`、`Avg`、`Min` 或 `Max`）。 |
| `DataKey` | `string?` | `null` | 可选子数据集键名；为空时对当前分区数据行聚合。 |
| `ShowRowTotals` | `bool` | `true` | 是否在每行右侧显示行汇总列。 |
| `ShowColumnTotals` | `bool` | `true` | 是否在底部显示列汇总行。 |
| `ShowGrandTotal` | `bool` | `true` | 是否显示右下角总计单元格。 |
| `CornerLabel` | `string` | `""` | 透视表左上角单元格显示的标题。 |
| `TotalLabel` | `string` | `"Total"` | 行/列汇总标题使用的文案。 |
| `Format` | `string?` | `null` | 可选 .NET 数字格式字符串（如 `"N2"`）。 |
| `RowHeaderWidthMm` | `double` | `36.0` | 行表头列宽度（毫米）。 |
| `ColumnWidthMm` | `double` | `24.0` | 每个动态数据列的宽度（毫米）。 |
| `RowHeightMm` | `double` | `7.5` | 交叉表每行高度（毫米）。 |
| `HeaderBackgroundColor` | `string` | `"#EEF2F7"` | 表头单元格十六进制背景色。 |
| `TotalBackgroundColor` | `string` | `"#F4F6F9"` | 汇总单元格十六进制背景色。 |
| `BorderColor` | `string` | `"#CBD5E1"` | 网格边框十六进制颜色。 |
| `FontSizePt` | `double` | `8.5` | 单元格字号（磅）。 |

### `ReportDataSource`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Rows` | `IReadOnlyList<IReportRow>` | `[]` | 零反射主数据行集合（`DictionaryReportRow` 或 `TypedReportRow<T>`）。 |
| `SubDatasets` | `IReadOnlyDictionary<string, ReportDataSource>` | `{}` | 供 `Table`、`Subreport` 和 `CrossTab` 使用的命名子数据集。 |
| `Parameters` | `IReadOnlyDictionary<string, object?>` | `{}` | 可在分区表达式中引用的报表级参数字典。 |

### `ReportPageSettings`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `PaperSize` | `ReportPaperSize` | `A4` | 物理纸张尺寸预设（`A4`、`A3`、`A5`、`Letter`、`Legal` 或 `Custom`）。 |
| `Orientation` | `ReportOrientation` | `Portrait` | 页面方向（`Portrait` 纵向或 `Landscape` 横向）。 |
| `CustomWidthMm` | `double` | `210.0` | 当 `PaperSize` 为 `Custom` 时的自定义纸宽（毫米）。 |
| `CustomHeightMm` | `double` | `297.0` | 当 `PaperSize` 为 `Custom` 时的自定义纸高（毫米）。 |
| `Margins` | `ReportMargins` | 四边 `10 mm` | 上、右、下、左页边距（毫米）。 |
| `PageHeaderHeightMm` | `double` | `0` | 可选页眉区域预留高度（毫米）。 |
| `PageFooterHeightMm` | `double` | `0` | 可选页脚区域预留高度（毫米）。 |

### `ReportMargins`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `TopMm` | `double` | `10.0` | 上页边距（毫米）。 |
| `RightMm` | `double` | `10.0` | 右页边距（毫米）。 |
| `BottomMm` | `double` | `10.0` | 下页边距（毫米）。 |
| `LeftMm` | `double` | `10.0` | 左页边距（毫米）。 |

### `ReportBandKind`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `ReportHeader` | `0` | 报表头，仅在报表首页顶部渲染一次。 |
| `PageHeader` | `1` | 页眉，在每一页顶部重复渲染。 |
| `GroupHeader` | `2` | 分组头，当 `GroupExpression` 分组键切换时渲染。 |
| `Detail` | `3` | 明细区，针对 `ReportDataSource.Rows` 中的每条数据重复渲染。 |
| `GroupFooter` | `4` | 分组尾，在分组结束时渲染（适合小计）。 |
| `PageFooter` | `5` | 页脚，在每一页底部重复渲染（适合页码）。 |
| `ReportFooter` | `6` | 报表尾，在所有明细与分组结束后渲染一次。 |
| `Subreport` | `7` | 子报表区，嵌入绑定到子数据集的嵌套 `ReportDefinition`。 |
| `CrossTab` | `8` | 交叉透视表区，渲染动态行列聚合矩阵。 |

### `ReportPaperSize`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `A4` | `0` | ISO A4（`210 × 297 mm`）。 |
| `A3` | `1` | ISO A3（`297 × 420 mm`）。 |
| `A5` | `2` | ISO A5（`148 × 210 mm`）。 |
| `Letter` | `3` | 美式信纸 Letter（`215.9 × 279.4 mm`）。 |
| `Legal` | `4` | 美式法律用纸 Legal（`215.9 × 355.6 mm`）。 |
| `Custom` | `5` | 通过 `CustomWidthMm` 与 `CustomHeightMm` 自定义纸张大小。 |

### `ReportOrientation`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Portrait` | `0` | 纵向页面（标准纸张下宽小于等于高）。 |
| `Landscape` | `1` | 横向页面（互换纸张宽高）。 |

### `ReportUnit`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Millimeter` | `0` | 坐标与尺寸以物理毫米为单位（默认）。 |
| `Point` | `1` | 坐标与尺寸以排版磅值（`72 pt = 1 inch`）为单位。 |

## 相关组件

- [Report viewer](/arc/report-viewer)：支持分页导航、缩放适配、打印设置与 PDF/HTML/CSV/XLSX 导出的多页报表预览器。
- [Invoice studio](/arc/invoice-studio)：开箱即用的发票编辑与账单预览复合区块。
- [PDF viewer](/arc/pdf-viewer)：用于查看静态 PDF 文档的专用阅读器。
- [Data grid](/arc/data-grid)：支持实时排序、筛选与行内编辑的交互式数据表格。

## 源码

- `src/AwA.Arc.Reporting/UI/ReportDesigner.cs`
- NuGet 包：`AwAUI.Arc.Reporting`
