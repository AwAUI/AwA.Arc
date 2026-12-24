---
title: "数据网格（电子表格）"
summary: "虚拟化电子表格级 DataGrid，支持万行级双向滚动、左右冻结列与上下冻结行、多级分组表头、嵌套分组聚合、行内编辑、智能序列填充、正则查找替换与 AOT 安全的 CSV/TSV/JSON/XLSX/HTML/PDF 导出。"
---

<Demo name="Virtualized Spreadsheet DataGrid" />

## 何时使用

`AwA.Arc.DataGrid.DataGrid` 是一款面向高密度业务台账、财务报表与万行级可编辑数据集打造的电子表格级交互网格。它将行/列双向视口虚拟化与类 Excel 选区交互结合在一起，开箱支持拖柄序列填充、多选区剪贴板（`TSV`/`CSV`/`HTML`）、表头复合筛选弹窗、嵌套分组与页脚聚合、条件格式、主从详情展开以及服务端分页。

- **企业营收台账与财务模型**：借助左右冻结列（`PinSide`）、多级分组表头（`ColumnGroups`）、行内 `=` 公式重算与底部 `Sum`/`Avg`/`Min`/`Max`/`Count` 汇总行管理海量账目。
- **批量电子表格录入**：双击或按 `Enter` 编辑各类型单元格（`Text`、`Number`、`Currency`、`Percent`、`Date`、`DateTime`、`Select`、`Boolean`、`Lookup`、`Masked`），支持拖拽填充柄、从 Excel 粘贴 TSV 区域以及 `Ctrl+Z`/`Ctrl+Y` 撤销重做。
- **交互式数据分析与 BI 探索**：将列头拖入分组面板构建多级嵌套分组并开启 `ShowGroupFooters`，组合 AND/OR 条件筛选器，并通过 `ConditionalFormatRules` 叠加数据条、色阶与图标集。
- **多视图与服务端分页数据集**：通过工具栏切换 `Table`、`Card`、`Tile` 与 `Layout` 视图（`ShowViewSwitcher`），接入 `IDataGridRemoteSource` 实现远程分页，并通过 `DataGridExporter` 导出筛选结果或选中范围。

## 何时不用

- **数百行以内的轻量只读表格**：如果只需语义化展示、排序与行操作而不需要单元格选区与公式编辑，请使用 [表格](/arc/table)。
- **需要按树形缩进展开的父子层级数据**：请使用 [树形表格](/arc/tree-table)。
- **展示单个对象的键值属性检查器**：请使用 [属性网格](/arc/property-grid)。
- **支持自由拖拽行/列维度的多维交叉透视表**：请使用 [透视网格](/arc/pivot-grid) 与 [透视构建器](/arc/pivot-builder)。

## 用法

安装 `AwAUI.Arc.DataGrid`，并在应用启动时注册 Arc 主题令牌与数据网格控件：

```bash
dotnet add package AwAUI.Arc.DataGrid
```

```csharp
ArcTheme.Register();
AwA.Arc.DataGrid.ArcDataGridControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

在 `@using AwA.Arc.DataGrid` 下将 `DataGridStore`（或直接传入 `Columns` 与 `Rows`）绑定到 `<DataGrid />`：

```xml
@using AwA.Arc.DataGrid

<DataGrid Store="@_store"
          Title="Enterprise ARR Ledger"
          Height="460"
          ShowToolbar="true"
          ShowTotals="true"
          ShowStatusBar="true"
          ShowGroupPanel="true"
          Striped="true"
          OnCellsChanged="@HandleCellsChanged"
          OnSelectionChanged="@HandleSelectionChanged" />
```

### 编程式 C# 用法

构造 `DataGridColumn` 与 `DataGridRow` 并填入 `DataGridStore`，按需配置条件格式规则或自定义 `CellTemplate` / `CellEditorTemplate`：

```csharp
using AwA.Arc.DataGrid;

var columns = new[]
{
    new DataGridColumn("account", "Account") { Width = 180, PinSide = DataGridPinSide.Left, Editable = true },
    new DataGridColumn("region", "Region") { Width = 110, ColumnType = DataGridColumnType.Select, SelectOptions = ["NA", "EMEA", "APAC"] },
    new DataGridColumn("seats", "Seats") { Width = 90, ColumnType = DataGridColumnType.Number, Editable = true, Aggregate = DataGridAggregate.Sum },
    new DataGridColumn("arr", "ARR") { Width = 130, ColumnType = DataGridColumnType.Currency, CurrencySymbol = "$", Decimals = 0, Aggregate = DataGridAggregate.Sum },
};

var store = new DataGridStore(columns, rows);

var grid = new AwA.Arc.DataGrid.DataGrid
{
    Store = store,
    Title = "Enterprise ARR Ledger",
    ShowToolbar = true,
    ShowTotals = true,
    ShowStatusBar = true,
    AllowAddRow = true,
    Height = 460f,
    OnExportText = (format, payload) => SaveExport(format, payload),
};
```

### 筛选、分组、校验与导出

- **筛选与查找**：表头筛选弹窗结合了值勾选列表与类型感知的条件运算符（支持 `AND`/`OR` 组合），底部展示激活筛选芯片并保留筛选历史预设；按 `Ctrl+F` 可打开支持正则表达式的查找与替换栏。
- **数据校验**：为列配置 `DataGridColumn.Validator` 或 `ValidationRules` 并开启 `ShowValidationErrors="true"`，即可高亮错误单元格并在底部展示可点击定位的校验错误摘要面板。
- **主从详情展开**：传入 `DetailRowBuilder`、`DetailTabs` 或 `DetailAsyncLoader`，可在任意数据行下方展开自定义详情内容、选项卡或异步懒加载子表。
- **导出与布局持久化**：支持通过工具栏或 `DataGridExporter` 导出 `CSV`、`TSV`、`JSON`、OOXML `.xlsx`、`HTML` 与 `PDF`（按 `Ctrl+P` 打开打印预览），并通过 `OnLayoutChanged` 与 `SetLayoutState` 保存或还原 AOT 安全的 JSON 布局状态。

## 结构与状态

1. **工具栏**（`ShowToolbar`）：集成搜索框、筛选行开关、分组面板开关、列选择器、紧凑度切换、视图模式切换（`ShowViewSwitcher`）、撤销/重做按钮与导出菜单。
2. **拖放分组面板**（`ShowGroupPanel` 或拖拽列头时显示）：支持拖拽列芯片形成多级嵌套分组，并可开启 `ShowGroupFooters` 分组汇总行。
3. **双向虚拟化视口**：包含左右冻结列区、上下冻结行区、可选多级 `ColumnGroups` 表头、行号列（`ShowRowNumbers`）与复选框列（`ShowCheckboxes`），中心区域采用过扫描缓冲（`overscanRows: 6`、`overscanColumns: 2`）。
4. **激活筛选芯片与校验摘要条**：位于表格底部，实时展示当前过滤条件及校验错误汇总。
5. **状态栏**（`data-slot="arc-datagrid-statusbar"`）：展示选中单元格坐标、选区 `Count` / `Sum` / `Avg` 实时统计、远程分页控件（设置 `RemoteSource` 时）与快捷 `Undo (N)` 按钮。

### 交互状态

- **加载中（`IsLoading` 或远程 `DataGridLoadState.Loading`）**：在视口区展示加载遮罩并抑制冲突编辑。
- **错误状态（`ErrorMessage` 或远程 `DataGridLoadState.Error`）**：显示错误提示与重试按钮，触发 `OnRetry` 或重新加载 `RemoteSource`。
- **行内编辑与序列填充**：支持矩形区域选区、填充柄拖拽以及 `Ctrl+D` 向下填充。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根容器，`Rest` 通过 `[CaptureUnmatchedAttributes]` 透传未匹配属性。

### 设计令牌

本组件及其包样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

`DataGrid` 通过 `RowFlipAnimator` 平滑过渡排序或重排后的行位置，并对变更单元格播放短暂高亮提示，同时确保高频虚拟滚动不产生多余的布局抖动。动效遵循 `ArcThemeManager.MotionLevel`。

## 无障碍与键盘

- 非行内编辑状态下，视口直接响应电子表格键盘导航（方向键、`Tab`/`Shift+Tab`）、区域扩展选择（`Shift` + 方向键）以及常用快捷操作。
- 同一页面嵌入多个数据网格时，建议设置明确的 `Title` 或通过 `Rest` 传入 `aria-label`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowUp` / `ArrowDown` / `ArrowLeft` / `ArrowRight` | 在单元格间移动焦点（按住 `Shift` 扩展选区；按住 `Ctrl` / `⌘` 跳转边缘）。 |
| `Tab` / `Shift+Tab` | 在单元格间横向移动并在行尾自动换行。 |
| `Ctrl+Z` / `Ctrl+Shift+Z`（或 `Ctrl+Y`） | 撤销或重做单元格编辑、粘贴、清除与填充操作。 |
| `Ctrl+C` / `Ctrl+X` / `Ctrl+V` | 复制、剪切或粘贴多区域 TSV/CSV/HTML 数据。 |
| `Ctrl+D` | 将选区首行的值向下填充至整个选中区域。 |
| `Ctrl+A` | 全选当前所有可见行和列。 |
| `Ctrl+F` / `Ctrl+P` | 打开查找与替换栏或打印预览弹窗。 |

## 响应式与性能说明

- **行/列双向虚拟化**：`DataGridViewportLayout` 同时裁剪垂直行窗口和水平中心列窗口（`LastCenterColumnWindow`），并支持固定行高及 `AutoRowHeight`/展开详情行的可变行高计算；在无头或首帧测量前可通过 `ViewportWidth` 显式指定视口宽度。
- **NativeAOT 安全**：布局状态快照与 `DataGridExporter` 的 CSV/TSV/JSON/XLSX 导出器均不依赖运行时反射。

## API 参考

`AwA.Arc.DataGrid.DataGrid` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AllowAddRow` | `bool` | `false` | 允许通过工具栏或 `NewRowFactory` 在网格中新增行。 |
| `AutoRowHeight` | `bool` | `false` | 为多行自动换行文本单元格动态计算行高。 |
| `Culture` | `CultureInfo?` | `null` | 用于数字、货币、日期格式化与筛选条件解析的区域设置。 |
| `DefaultDensity` | `DataGridDensity` | `DataGridDensity.Standard` | 非受控模式下的默认行高紧凑度预设。 |
| `DefaultFilterRowMode` | `DataGridFilterRowMode` | `DataGridFilterRowMode.Live` | 默认筛选行触发模式（实时筛选或手动提交）。 |
| `DefaultViewMode` | `DataGridViewMode` | `DataGridViewMode.Table` | 默认视图模式（`Table`、`Card`、`Tile` 或 `Layout`）。 |
| `DetailRowHeight` | `float` | `160` | 展开主从详情行时预留的默认高度（像素）。 |
| `ErrorMessage` | `string?` | `null` | 显式错误提示文案，非空时显示错误覆盖层与重试按钮。 |
| `Height` | `float` | `460` | 网格主体视口高度（设备无关像素）。 |
| `IsLoading` | `bool` | `false` | 显示加载遮罩并在加载期间禁用正常修改操作。 |
| `PageSize` | `int` | `50` | 启用 `RemoteSource` 时每页请求的数据行数。 |
| `PrintOptions` | `DataGridPrintOptions?` | `null` | 默认打印及 PDF 导出参数配置。 |
| `RemoteSource` | `IDataGridRemoteSource?` | `null` | 可选的服务端分页、排序、筛选与汇总数据源。 |
| `SearchPlaceholder` | `string` | `"Search..."` | 工具栏搜索框的占位提示文本。 |
| `ShowCheckboxes` | `bool` | `true` | 是否在行首沟槽显示行多选复选框。 |
| `ShowGroupFooters` | `bool` | `false` | 为 true 时在每个展开的分组下方渲染汇总页脚行。 |
| `ShowGroupPanel` | `bool` | `false` | 为 true 时始终在顶部显示拖放分组面板条。 |
| `ShowRowNumbers` | `bool` | `true` | 是否在行首沟槽显示从 1 开始的行号。 |
| `ShowStatusBar` | `bool` | `true` | 是否显示底部选区坐标、统计与撤销状态栏。 |
| `ShowToolbar` | `bool` | `true` | 显示搜索、筛选、分组、紧凑度与导出工具栏。 |
| `ShowTotals` | `bool` | `true` | 显示底部列聚合汇总行（`Sum`/`Avg`/`Min`/`Max`/`Count`）。 |
| `ShowValidationErrors` | `bool` | `false` | 高亮校验失败单元格并启用校验错误摘要条。 |
| `ShowViewSwitcher` | `bool` | `true` | 在工具栏中显示 `Table`/`Card`/`Tile`/`Layout` 视图切换器。 |
| `Store` | `DataGridStore?` | `null` | 绑定的列/行数据仓库，内置校验、撤销/重做、TSV 粘贴与填充序列。 |
| `Striped` | `bool` | `false` | 是否启用隔行斑马纹背景。 |
| `Title` | `string?` | `null` | 展示在网格顶栏的主标题。 |
| `ViewportWidth` | `double` | `0` | 可选的显式视口宽度（像素），用于确定性的水平列虚拟化裁剪。 |
| `ColumnGroups` | `IReadOnlyList<DataGridColumnGroup>?` | `null` | 可选的多级分组表头定义。 |
| `Columns` | `IReadOnlyList<DataGridColumn>?` | `null` | 未提供 `Store` 时使用的列定义列表。 |
| `ConditionalFormatRules` | `IReadOnlyList<DataGridConditionalFormatRule>?` | `null` | 条件格式规则列表（单元格/整行样式、数据条、色阶、图标集）。 |
| `DetailTabs` | `IReadOnlyList<DataGridDetailTab>?` | `null` | 展开主从详情行内展示的选项卡配置列表。 |
| `Rows` | `IReadOnlyList<DataGridRow>?` | `null` | 未提供 `Store` 时使用的行记录列表。 |
| `CardTemplate` | `Func<DataGridRow, DataGridView, Node>?` | `null` | `ViewMode` 为 `Card` 时使用的自定义卡片节点模板。 |
| `DetailAsyncLoader` | `Func<DataGridRow, CancellationToken, Task<Node>>?` | `null` | 主从详情行展开时异步加载内容的委托。 |
| `DetailRowBuilder` | `Func<DataGridRow, Node>?` | `null` | 主从详情行展开时同步构建详情节点的委托。 |
| `LayoutTemplate` | `Func<DataGridRow, DataGridView, Node>?` | `null` | `ViewMode` 为 `Layout` 时使用的自定义布局模板。 |
| `NewRowFactory` | `Func<DataGridStore, DataGridRow>?` | `null` | 开启 `AllowAddRow` 新增行时生成默认行对象的工厂函数。 |
| `OnCellsChanged` | `Action<IReadOnlyList<DataGridCellChange>, DataGridChangeReason>?` | `null` | 单元格通过编辑、粘贴、剪切、清空、填充、替换或撤销/重做发生变更时触发。 |
| `OnExportPdf` | `Action<byte[]>?` | `null` | 导出 PDF 成功生成字节流时触发的回调。 |
| `OnExportText` | `Action<DataGridExportFormat, string>?` | `null` | 导出 `CSV`、`TSV`、`JSON` 或 `HTML` 文本时触发的回调。 |
| `OnExportXlsx` | `Action<byte[]>?` | `null` | 导出 OOXML `.xlsx` 字节流时触发的回调。 |
| `OnLayoutChanged` | `Action<DataGridLayoutState>?` | `null` | 列顺序、宽度、冻结、分组、排序或紧凑度改变时触发的回调。 |
| `OnPrintRequested` | `Action<DataGridPrintOptions>?` | `null` | 用户在打印预览弹窗中触发打印时调用的回调。 |
| `OnRetry` | `Action?` | `null` | 本地错误状态下用户点击重试按钮时触发的回调。 |
| `OnRowClick` | `Action<DataGridRow>?` | `null` | 点击网格行时触发的回调。 |
| `OnSelectionChanged` | `Action<DataGridSelection>?` | `null` | 当前单元格、选区范围或勾选行发生变化时触发的回调。 |
| `TileTemplate` | `Func<DataGridRow, DataGridView, Node>?` | `null` | `ViewMode` 为 `Tile` 时使用的自定义磁贴节点模板。 |
| `Class` | `string?` | `null` | 合并到组件根节点的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性集合。 |
| `ActiveStore` | `DataGridStore` | `已解析仓库` | 只读属性，返回当前生效的 `DataGridStore`（外部绑定或内部创建）。 |
| `CanRedo` | `bool` | `false` | 只读属性，指示当前是否可执行 `Redo()`。 |
| `CanUndo` | `bool` | `false` | 只读属性，指示当前是否可执行 `Undo()`。 |
| `CurrentLayout` | `DataGridViewportLayout` | `Empty` | 只读属性，返回当前计算出的行/列视口裁剪布局。 |
| `CurrentView` | `DataGridView` | `Empty` | 只读属性，返回经过筛选、排序与分组投影后的视图数据。 |
| `FindController` | `DataGridFindController` | `实例` | 只读属性，管理查找与替换高亮状态的控制器。 |
| `LastCenterColumnWindow` | `ValueTuple<int, int, double, double>` | `(0, -1, 0, 0)` | 只读属性，记录最近一次计算的中心列虚拟化窗口 `(FirstCenter, LastCenter, LeftSpacer, RightSpacer)`。 |
| `Selection` | `DataGridSelection` | `实例` | 只读属性，暴露当前活动单元格、单元格范围与行勾选状态。 |
| `ViewMode` | `DataGridViewMode` | `Table` | 只读属性，返回当前激活的视图模式（`Table`、`Card`、`Tile`、`Layout`）。 |

## 配套类型

### `DataGridAggregate`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 不为该列计算汇总聚合值。 |
| `Sum` | `1` | 对可见行或分组内的数值求和。 |
| `Avg` | `2` | 计算数值列的算术平均值。 |
| `Min` | `3` | 计算列中的最小值。 |
| `Max` | `4` | 计算列中的最大值。 |
| `Count` | `5` | 统计列中非空单元格的数量。 |
| `Custom` | `6` | 交由自定义 `DataGridAggregateDefinition` 计算聚合结果。 |

### `DataGridAlign`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Left` | `0` | 单元格内容与表头左对齐。 |
| `Center` | `1` | 单元格内容与表头水平居中对齐。 |
| `Right` | `2` | 单元格内容与表头右对齐（数值列默认行为）。 |

### `DataGridCellAddress`（struct）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Row` | `int` | `—` | 从零开始的展示行索引。 |
| `Column` | `int` | `—` | 从零开始的可见列索引。 |

### `DataGridCellChange`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `RowId` | `string` | `—` | 发生变更的行标识符。 |
| `ColumnKey` | `string` | `—` | 发生变更的列键名。 |
| `OldValue` | `object?` | `—` | 变更前的单元格值。 |
| `NewValue` | `object?` | `—` | 变更后的单元格值。 |

### `DataGridCellError`（struct）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `RowId` | `string` | `—` | 存在校验错误的行标识符。 |
| `ColumnKey` | `string` | `—` | 存在校验错误的列键名。 |
| `Message` | `string` | `—` | 展示给用户的校验错误提示信息。 |

### `DataGridCellFormat`（struct）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Type` | `DataGridColumnType` | `—` | 决定格式化规则的列数据类型。 |
| `Decimals` | `int` | `—` | 格式化数值时保留的小数位数。 |
| `CurrencySymbol` | `string` | `—` | `Currency` 列使用的货币前缀符号。 |
| `FormatString` | `string?` | `—` | 可选的 .NET 格式字符串（例如 `"N2"` 或 `"yyyy-MM-dd"`）。 |
| `IsNumeric` | `bool` | `—` | 格式化后的列是否代表数值量。 |

### `DataGridCellRange`（struct）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Row0` | `int` | `—` | 选区起始锚点行索引。 |
| `Column0` | `int` | `—` | 选区起始锚点列索引。 |
| `Row1` | `int` | `—` | 选区结束焦点行索引。 |
| `Column1` | `int` | `—` | 选区结束焦点列索引。 |
| `MinRow` | `int` | `—` | 归一化后的最上方行索引。 |
| `MaxRow` | `int` | `—` | 归一化后的最下方行索引。 |
| `MinColumn` | `int` | `—` | 归一化后的最左侧列索引。 |
| `MaxColumn` | `int` | `—` | 归一化后的最右侧列索引。 |
| `RowCount` | `int` | `—` | 归一化选区跨越的总行数。 |
| `ColumnCount` | `int` | `—` | 归一化选区跨越的总列数。 |
| `CellCount` | `int` | `—` | 选区包含的单元格总数（`RowCount * ColumnCount`）。 |
| `IsSingleCell` | `bool` | `—` | 选区仅覆盖单个单元格时为 true。 |

### `DataGridChangeReason`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Edit` | `0` | 来自行内单元格编辑器的提交。 |
| `Paste` | `1` | 来自剪贴板粘贴的数据写入。 |
| `Cut` | `2` | 剪贴板剪切操作触发的清空。 |
| `Clear` | `3` | 通过 `Delete` 或编程方式清空单元格。 |
| `Fill` | `4` | 通过填充柄拖拽或 `Ctrl+D` 向下填充写入。 |
| `RowAdd` | `5` | 插入新行引入的变更。 |
| `RowDelete` | `6` | 删除一行或多行触发的变更。 |
| `Replace` | `7` | 通过查找与替换操作批量修改。 |
| `Undo` | `8` | 撤销事务回滚产生的变更。 |
| `Redo` | `9` | 重做事务重新应用产生的变更。 |

### `DataGridColumn`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | 对应行数据字典键的唯一列标识符。 |
| `Header` | `string` | `—` | 列头展示文本。 |
| `ColumnType` | `DataGridColumnType` | `—` | 控制格式化、排序、筛选与编辑器的列值类型。 |
| `Width` | `double` | `—` | 列初始或首选宽度（像素）。 |
| `MinWidth` | `double` | `—` | 拖拽调整列宽时允许的最小像素宽度。 |
| `MaxWidth` | `double` | `—` | 拖拽调整列宽时允许的最大像素宽度。 |
| `PinSide` | `DataGridPinSide` | `—` | 水平冻结停靠侧（`None`、`Left` 或 `Right`）。 |
| `Sortable` | `bool` | `—` | 点击列头是否触发按该列排序。 |
| `Filterable` | `bool` | `—` | 该列是否参与筛选行与表头筛选弹窗过滤。 |
| `Editable` | `bool` | `—` | 是否允许行内编辑、粘贴、清空与填充该列单元格。 |
| `Hidden` | `bool` | `—` | 默认是否隐藏该列。 |
| `Align` | `DataGridAlign?` | `—` | 显式对齐方式；为 `null` 时数值右对齐、布尔居中、其余左对齐。 |
| `Format` | `string?` | `—` | 可选格式化串（如 `"N2"`、`"C2"`、`"P1"`、`"yyyy-MM-dd"`）。 |
| `Decimals` | `int` | `—` | 未指定显式数值格式串时使用的小数位数。 |
| `CurrencySymbol` | `string` | `—` | `Currency` 列使用的货币符号。 |
| `SelectOptions` | `IReadOnlyList<string>?` | `—` | `Select` 列允许选择的枚举候选项列表。 |
| `Aggregate` | `DataGridAggregate` | `—` | 在汇总行与分组表头行展示的聚合函数。 |
| `Validator` | `Func<object, DataGridValidationResult>?` | `—` | 提交该列单元格修改前调用的同步校验函数。 |
| `ValidationRules` | `IReadOnlyList<DataGridValidationRule>?` | `—` | 与 `Validator` 一同求值的声明式校验规则集合。 |
| `Band` | `string?` | `—` | 用于多级分组表头的表头分组路径（如 `"Sales"` 或 `"Sales/Q1"`）。 |

### `DataGridColumnGroup`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 分组表头的唯一标识符。 |
| `Header` | `string` | `—` | 横跨子列的分组表头标题文本。 |
| `ColumnKeys` | `IReadOnlyList<string>` | `—` | 直接归属该分组表头的列键列表。 |
| `Children` | `IReadOnlyList<DataGridColumnGroup>?` | `—` | 用于多层级嵌套分组表头的子分组集合。 |

### `DataGridColumnType`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Text` | `0` | 单行纯文本类型。 |
| `Number` | `1` | 按数值格式化与排序的标量数值。 |
| `Currency` | `2` | 带 `CurrencySymbol` 前缀的货币金额。 |
| `Percent` | `3` | 以百分比形式展示的比例数值。 |
| `Boolean` | `4` | 渲染为交互式复选框或开关的布尔值。 |
| `Date` | `5` | 不含时分秒的日历日期。 |
| `Select` | `6` | 从 `SelectOptions` 中选出的枚举字符串。 |
| `Badge` | `7` | 以语义化药丸徽标呈现的分类状态。 |
| `DateTime` | `8` | 同时展示日期与时间的时间戳。 |
| `MultilineText` | `9` | 支持 `AutoRowHeight` 自动撑高的多行折行文本。 |
| `Image` | `10` | 根据 URI 或资源路径解析渲染的缩略图。 |
| `Sparkline` | `11` | 在单元格内直接绘制的迷你趋势折线。 |
| `Lookup` | `12` | 根据关联引用集解析显示的外键查找值。 |
| `Masked` | `13` | 按掩码格式约束与显示的文本（如电话、税号或编码）。 |

### `DataGridConditionalFormatRule`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于开关切换和状态持久化的规则唯一标识符。 |
| `Name` | `string` | `—` | 显示在条件格式菜单中的规则名称。 |
| `ColumnKey` | `string` | `—` | 目标列键；当 `RowLevel` 为 true 时可为空以作用于整行。 |
| `RuleType` | `DataGridConditionalRuleType` | `—` | 规则求值方式（数值比较、公式表达式、前 N 项、重复项等）。 |
| `VisualType` | `DataGridConditionalVisualType` | `—` | 视觉呈现形式（单元格样式、数据条、色阶或图标集）。 |
| `Priority` | `int` | `—` | 求值优先级（数值越小越优先）。 |
| `Enabled` | `bool` | `—` | 该条件格式规则当前是否启用。 |
| `Operator` | `DataGridFilterOperator` | `—` | 基于规则的条件比较运算符。 |
| `Value` | `string?` | `—` | 主比较阈值或目标匹配值。 |
| `ValueTo` | `string?` | `—` | 用于 `Between` 等区间运算符的上限值。 |
| `Expression` | `string?` | `—` | 使用表达式规则时针对每行求值的公式文本。 |
| `TextPattern` | `string?` | `—` | 用于匹配文本单元格的子串或正则表达式模式。 |
| `TopNCount` | `int` | `—` | Top/Bottom N 规则中的排名数量或百分比阈值。 |
| `TopNIsPercent` | `bool` | `—` | 为 true 时将 `TopNCount` 解释为百分比而非绝对条数。 |
| `TopNBottom` | `bool` | `—` | 为 true 时筛选底部 N 项而非顶部 N 项。 |
| `Predicate` | `Func<object, DataGridRow, bool>?` | `—` | 编程式自定义条件谓词 `(cellValue, row) => bool`。 |
| `RowLevel` | `bool` | `—` | 为 true 时将命中样式应用到整行所有单元格。 |
| `BackgroundCss` | `string?` | `—` | 规则命中时应用的背景色 CSS 类或令牌。 |
| `ForegroundCss` | `string?` | `—` | 规则命中时应用的文字前景色 CSS 类或令牌。 |
| `FontWeight` | `string?` | `—` | 规则命中时应用的可选字重覆写。 |

## 相关组件

- [表格](/arc/table)：面向较小只读数据集的轻量语义化表格。
- [树形表格](/arc/tree-table)：支持父子层级展开折叠的树形数据网格。
- [属性网格](/arc/property-grid)：面向单对象属性编辑的键值检查器。
- [透视网格](/arc/pivot-grid)：支持多维交叉汇总的数据透视表格。
- [停靠布局](/arc/dock-layout)：常用于承载 `DataGrid` 文档窗格的 IDE 级停靠工作区。

## 源码

- `src/AwA.Arc.DataGrid/UI/DataGrid.cs`
- NuGet 包：`AwAUI.Arc.DataGrid`
