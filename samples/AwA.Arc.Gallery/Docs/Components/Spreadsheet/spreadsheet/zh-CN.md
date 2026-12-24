---
title: "电子表格"
summary: "支持 Excel 兼容公式引擎、依赖图重算、循环引用检测、合并单元格、冻结窗格、撤销重做以及 XLSX/CSV/TSV 和 JSON 快照导入导出的多工作表电子表格。"
---

<Demo name="Calculable multi-sheet workbook" />

## 何时使用

`AwA.Arc.Spreadsheet.Spreadsheet` 是面向 AwAUI 的全功能类 Excel 多工作表电子表格控件。它基于 `SpreadsheetWorkbook` 构建，将稀疏单元格存储和带依赖图追踪的公式引擎（支持 `=SUM(B2:B4)`、循环引用检测与可注入 `TodayProvider`），与虚拟化网格视口、粘性冻结窗格、合并单元格、行高列宽拖拽调整、相对引用偏移的复制/剪切/粘贴与填充柄、完整撤销/重做历史，以及零依赖 OOXML `.xlsx`、CSV、TSV 和 AOT 安全的 JSON 导入导出融为一体。

- **财务建模、预算表与报价计算器**：搭建多工作表联动模型，修改上游参数后依赖单元格自动重算，并在状态栏实时查看选区的 `Count`、`Sum` 与 `Avg`。
- **运营数据编辑与批量导入导出**：在应用内直接编辑二维数据表，并通过宿主回调（`OnImportRequested`、`OnExportXlsx`、`OnExportCsv`、`OnExportTsv`、`OnExportJson`）完成 `.xlsx`、CSV/TSV 或 JSON 工作簿快照的无损往返。
- **审计级只读报表展示**：冻结标题行列（`SetFreezePanes`）、合并分组横幅（`MergeCells`），并开启工作表或全局 `ReadOnly` 锁定编辑，同时保留选区浏览与复制能力。

## 何时不用

- **以排序、筛选为主的业务记录列表**：请使用 [数据表格](/arc/data-grid) 或 [表格](/arc/table)，它们更适合展示强类型业务行记录而非自由单元格公式。
- **无需工作表标签与公式引擎的轻量表格**：请使用 [轻量电子表格网格](/arc/spreadsheet-grid)。
- **仅需编辑单条公式表达式**：请使用 [公式编辑器](/arc/formula-editor) 作为独立表达式输入框。

## 用法

安装 `AwAUI.Arc.Spreadsheet`，并在应用启动时注册 Arc 主题令牌与电子表格控件：

```bash
dotnet add package AwAUI.Arc.Spreadsheet
```

```csharp
ArcTheme.Register();
AwA.Arc.Spreadsheet.ArcSpreadsheetControls.Register();
// 在 UIRoot 挂载时执行：
ArcTheme.Attach(root);
```

### `.awaui` 声明式写法

```xml
@using AwA.Arc.Spreadsheet

<Spreadsheet Workbook="@_workbook"
             Height="460"
             ShowToolbar="true"
             ShowFormulaBar="true"
             ShowSheetTabs="true"
             ShowStatusBar="true" />
```

### C# 组件写法

```csharp
using AwA.Arc.Spreadsheet;

ArcSpreadsheetControls.Register();

var wb = new SpreadsheetWorkbook("Q4 Budget");
var sheet = wb.ActiveSheet;
sheet.SetFreezePanes(1, 1);
wb.SetCellInput("A1", "Category");
wb.SetCellInput("B1", "Planned");
wb.SetCellInput("C1", "Actual");
wb.SetCellInput("D1", "Variance");
wb.SetCellInput("A2", "R&D");
wb.SetCellInput("B2", "12000");
wb.SetCellInput("C2", "11400");
wb.SetCellInput("D2", "=C2-B2");
wb.AddSheet("Assumptions", switchTo: false);

var grid = new Spreadsheet
{
    Workbook = wb,
    Height = 460f,
    OnWorkbookChanged = evt => Console.WriteLine($"{evt.Reason}: {evt.AffectedCells} cell(s)"),
    OnExportXlsx = bytes => File.WriteAllBytes("budget.xlsx", bytes),
};
```

### 结构

1. **工具栏**（`ShowToolbar`）：提供撤销/重做、剪切/复制/粘贴、粗体/斜体/下划线、左/中/右对齐、16 色文字与背景填充调色板、合并/取消合并单元格、冻结/取消冻结窗格，以及导入与导出（`XLSX`、`CSV`、`TSV`、`JSON`）菜单。
2. **公式栏**（`ShowFormulaBar`）：包含用于输入 A1 坐标跳转的名称框（`data-slot="arc-spreadsheet-namebox"`）、`fx` 徽章及公式/原始输入编辑框（`data-slot="arc-spreadsheet-formula-input"`）。
3. **虚拟化网格视口**：带拖拽调整手柄的粘性行列标题、粘性冻结窗格、合并单元格渲染、矩形选区覆盖层以及右下角自动填充柄。
4. **工作表标签栏**（`ShowSheetTabs`）：新建工作表（`+`）按钮、工作表标签（双击当前标签可内联重命名，多于 1 个工作表时支持点击 `×` 删除）及可选顶部 `TabColor` 色条。
5. **状态栏**（`ShowStatusBar`，`data-slot="arc-spreadsheet-statusbar"`）：显示当前活动单元格地址、选区统计（`Count`、`Sum`、`Avg`）、冻结徽标、`Read-only` 徽标与操作状态消息。

### 剪贴板、文件互操作与命令式操作

通过 `ReadSystemClipboard` / `WriteSystemClipboard`（或 `OnCopyText` / `OnPasteTextRequested`）对接系统剪贴板，通过 `OnImportRequested`、`OnExportXlsx`、`OnExportCsv`、`OnExportTsv`、`OnExportJson` 对接文件保存对话框。组件同时提供完整的命令式 API（`Undo()`、`Redo()`、`Copy()`、`Cut()`、`Paste()`、`FillDown()`、`ToggleMerge()`、`ToggleFreezeAtActive()`、`ExportXlsxBytes()`、`ImportXlsxBytes()`、`ExportCsv()`、`ImportCsv()`、`ExportTsv()`、`ImportTsv()`、`ExportJson()`）。

### 交互状态

- **只读模式（`ReadOnly` 或 `SpreadsheetSheet.ReadOnly`）**：保留单元格选中、键盘导航与复制功能，但屏蔽单元格编辑、工具栏样式变更、工作表删除及填充柄拖拽。
- **单元格级只读与合并锚点**：编辑会自动定位到合并区域左上角锚点（`ResolveAnchor`），并尊重单个单元格的 `ReadOnly` 锁定状态。

### 组合与通用属性

所有 AwA.Arc 控件均支持通用组合钩子：`Class` 合并根节点样式类，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **即时网格虚拟化与轻量按钮反馈**：滚动、选区拖拽、行列宽调整与单元格编辑均同步响应，避免弹簧延迟干扰高密度数据录入；工具栏按钮采用轻量的 `transition-colors` 悬停过渡。

## 无障碍与键盘

- **语义角色与 ARIA**：工作簿容器暴露 `role="region"` 与 `aria-label`（`AriaLabel`）；工具栏按钮均包含语义 `aria-label` 与 `aria-pressed` 激活状态；名称框和公式栏分别标注 `"Active cell address"` 与 `"Formula bar"`。
- **完整键盘导航**：支持方向键移动、`Shift` 扩展选区、`Ctrl/Cmd` 跳转边界、`F2` 或直接键入可见字符进入内联编辑，以及常用电子表格快捷键。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowUp` / `Down` / `Left` / `Right` | 移动活动单元格（配合 `Shift` 扩展选区；配合 `Ctrl`/`Cmd` 沿已填充边界跳转）。 |
| `Tab` / `Shift+Tab` | 向右或向左移动活动单元格（编辑中则提交并移动）。 |
| `Enter` / `Shift+Enter` | 向下或向上移动活动单元格（编辑中则提交并移动）。 |
| `Home` / `End` / `PageUp` / `PageDown` | 跳转到行/表边界或按页滚动。 |
| `F2` 或可打印字符 | 在当前活动单元格进入内联编辑模式。 |
| `Delete` / `Backspace` | 清空当前选区单元格内容（非只读时）。 |
| `Escape` | 关闭打开的颜色/导出浮层、取消当前编辑，或将选区收拢至活动单元格。 |
| `Ctrl`/`Cmd` + `Z` / `Y` / `Shift+Z` | 撤销或重做最近一次工作簿命令。 |
| `Ctrl`/`Cmd` + `C` / `X` / `V` | 复制、剪切或粘贴选区（支持公式相对引用自动偏移）。 |
| `Ctrl`/`Cmd` + `D` | 向下填充选中区域（`FillDown`）。 |
| `Ctrl`/`Cmd` + `B` / `I` / `U` | 切换选区的粗体、斜体或下划线样式。 |
| `Ctrl`/`Cmd` + `A` | 全选当前工作表。 |

## API 参考

`AwA.Arc.Spreadsheet.Spreadsheet` 的公开属性、回调与运行时只读状态：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AriaLabel` | `string` | `"Spreadsheet"` | 工作簿区域的无障碍标签。 |
| `Culture` | `CultureInfo?` | `null` | CSV/TSV 导入导出格式化使用的区域文化（默认 `InvariantCulture`）。 |
| `Height` | `float` | `520f` | 控件逻辑像素高度。 |
| `ReadOnly` | `bool` | `false` | 禁止编辑，同时保留选区导航与复制能力。 |
| `ShowFormulaBar` | `bool` | `true` | 控制是否显示单元格地址名称框与公式栏。 |
| `ShowSheetTabs` | `bool` | `true` | 控制是否显示底部工作表标签栏。 |
| `ShowStatusBar` | `bool` | `true` | 控制是否显示底部状态栏与选区统计信息。 |
| `ShowToolbar` | `bool` | `true` | 控制是否显示格式与导入导出工具栏。 |
| `ViewportWidth` | `double` | `0`（`Auto`） | 可选显式网格视口像素宽度，用于确定性横向虚拟化。 |
| `Workbook` | `SpreadsheetWorkbook?` | `Internal` | 外部绑定的工作簿模型，承载工作表、公式、合并区域与撤销历史。 |
| `OnCopyText` | `Action<string>?` | `null` | 执行复制或剪切时触发，传入生成的 TSV 剪贴板文本。 |
| `OnExportCsv` | `Action<string>?` | `null` | 导出 CSV 时触发，传入生成的 CSV 文本。 |
| `OnExportJson` | `Action<string>?` | `null` | 导出 JSON 快照时触发，传入 AOT 安全的 JSON 字符串。 |
| `OnExportTsv` | `Action<string>?` | `null` | 导出 TSV 时触发，传入生成的 TSV 文本。 |
| `OnExportXlsx` | `Action<byte[]>?` | `null` | 导出 XLSX 时触发，传入 OOXML `.xlsx` 文件字节数组。 |
| `OnImportRequested` | `Action?` | `null` | 点击工具栏「Import」按钮时触发。 |
| `OnPasteTextRequested` | `Func<string?>?` | `null` | 调用 `Paste()` 时的备用剪贴板文本读取回调。 |
| `OnSelectionChanged` | `Action<SpreadsheetSelection>?` | `null` | 活动单元格或选区范围变更时触发。 |
| `OnWorkbookChanged` | `Action<SpreadsheetChangeEvent>?` | `null` | 绑定的工作簿发生变更或重算后触发。 |
| `ReadSystemClipboard` | `Func<string?>?` | `null` | 粘贴时用于读取系统剪贴板文本的宿主钩子。 |
| `WriteSystemClipboard` | `Action<string>?` | `null` | 复制或剪切时用于写入系统剪贴板文本的宿主钩子。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `ActiveSheet` | `SpreadsheetSheet` | `not extracted` | 只读当前活动工作表（`ActiveWorkbook.ActiveSheet`）。 |
| `ActiveWorkbook` | `SpreadsheetWorkbook` | `not extracted` | 只读当前生效的工作簿实例（外部 `Workbook` 或内部默认实例）。 |
| `CanRedo` | `bool` | `not extracted` | 只读状态，指示当前是否可执行 `Redo()`。 |
| `CanUndo` | `bool` | `not extracted` | 只读状态，指示当前是否可执行 `Undo()`。 |
| `IsEditing` | `bool` | `not extracted` | 只读状态，指示单元格或公式栏是否正处于编辑状态。 |
| `Selection` | `SpreadsheetSelection` | `not extracted` | 只读当前选区状态（包含 `ActiveCell`、`AnchorCell` 与 `Range`）。 |

## 配套类型

### `SpreadsheetAddress` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Row` | `int` | `—` | 从 0 开始的行索引。 |
| `Column` | `int` | `—` | 从 0 开始的列索引。 |
| `IsValid` | `bool` | `—` | 当 `Row >= 0` 且 `Column >= 0` 时为 `true`。 |

### `SpreadsheetChangeEvent` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Reason` | `SpreadsheetChangeReason` | `—` | 触发本次工作簿变更的操作类型。 |
| `SheetId` | `string?` | `—` | 受影响工作表的唯一标识，工作簿级事件时为 `null`。 |
| `AffectedCells` | `int` | `—` | 本次操作修改或重算的单元格数量。 |

### `SpreadsheetChangeReason` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Edit` | `0` | 交互或代码修改了单元格内容或公式。 |
| `Paste` | `1` | 通过粘贴填充了单元格区域。 |
| `Cut` | `2` | 通过剪切复制并清空了原区域。 |
| `Clear` | `3` | 清空了选区内容。 |
| `Fill` | `4` | 通过向下填充或拖拽填充柄填充了区域。 |
| `Style` | `5` | 更新了单元格字体、对齐或颜色样式。 |
| `Merge` | `6` | 将选区合并为跨行跨列区域。 |
| `Unmerge` | `7` | 取消单元格合并并拆分为独立单元格。 |
| `Resize` | `8` | 调整了列宽或行高。 |
| `Freeze` | `9` | 更新了冻结行或冻结列数量。 |
| `Sheet` | `10` | 新增、删除、重命名或切换了工作表。 |
| `Recalculate` | `11` | 公式依赖图完成重新计算。 |
| `Undo` | `12` | 撤销了上一条工作簿命令。 |
| `Redo` | `13` | 重做了被撤销的工作簿命令。 |
| `Import` | `14` | 从 XLSX/CSV/TSV/JSON 导入了工作簿或工作表数据。 |

### `SpreadsheetHistory` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `MaxEntries` | `int` | `—` | 撤销栈允许保留的最大历史记录条数。 |
| `UndoCount` | `int` | `—` | 当前可撤销的命令数量。 |
| `RedoCount` | `int` | `—` | 当前可重做的命令数量。 |
| `CanUndo` | `bool` | `—` | 是否存在可撤销命令。 |
| `CanRedo` | `bool` | `—` | 是否存在可重做命令。 |
| `NextUndoDescription` | `string?` | `—` | 下一条待撤销命令的可读描述。 |
| `NextRedoDescription` | `string?` | `—` | 下一条待重做命令的可读描述。 |

### `SpreadsheetRange` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Start` | `SpreadsheetAddress` | `—` | 选区的起始锚点单元格地址。 |
| `End` | `SpreadsheetAddress` | `—` | 选区的对角结束单元格地址。 |
| `MinRow` | `int` | `—` | 规范化后的最小行索引（上边界）。 |
| `MaxRow` | `int` | `—` | 规范化后的最大行索引（下边界）。 |
| `MinColumn` | `int` | `—` | 规范化后的最小列索引（左边界）。 |
| `MaxColumn` | `int` | `—` | 规范化后的最大列索引（右边界）。 |
| `RowCount` | `int` | `—` | 选区跨越的总行数（`MaxRow - MinRow + 1`）。 |
| `ColumnCount` | `int` | `—` | 选区跨越的总列数（`MaxColumn - MinColumn + 1`）。 |
| `CellCount` | `long` | `—` | 规范化选区内包含的单元格总数。 |
| `IsSingleCell` | `bool` | `—` | 当 `RowCount == 1` 且 `ColumnCount == 1` 时为 `true`。 |

### `SpreadsheetSelection` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ActiveCell` | `SpreadsheetAddress` | `—` | 当前聚焦的单元格地址（键盘输入与公式栏操作的目标）。 |
| `AnchorCell` | `SpreadsheetAddress` | `—` | 当前矩形选区的起始锚点单元格。 |
| `Range` | `SpreadsheetRange` | `—` | 规范化后的矩形选区范围。 |

### `SpreadsheetSheet` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 工作表唯一稳定标识。 |
| `Name` | `string` | `—` | 显示在标签栏上的工作表名称。 |
| `ReadOnly` | `bool` | `—` | 锁定当前工作表的编辑能力，同时保留选中与只读浏览。 |
| `TabColor` | `string?` | `—` | 可选工作表标签顶部强调色条的 CSS 颜色值。 |
| `GridLinesVisible` | `bool` | `—` | 控制是否绘制单元格网格线。 |
| `DefaultColumnWidth` | `double` | `—` | 未自定义列宽时的默认逻辑像素宽度。 |
| `DefaultRowHeight` | `double` | `—` | 未自定义行高时的默认逻辑像素高度。 |
| `FrozenRows` | `int` | `—` | 顶部粘性冻结表头行数。 |
| `FrozenColumns` | `int` | `—` | 左侧粘性冻结表头列数。 |
| `PopulatedCellCount` | `int` | `—` | 稀疏单元格模型中已填充的非空单元格数量。 |
| `MergedRanges` | `IReadOnlyList<SpreadsheetMergeRange>` | `—` | 当前工作表上的合并单元格区域列表。 |
| `ColumnWidths` | `IReadOnlyDictionary<int, double>` | `—` | 按 0 起始列索引存储的自定义列宽字典。 |
| `RowHeights` | `IReadOnlyDictionary<int, double>` | `—` | 按 0 起始行索引存储的自定义行高字典。 |
| `RowCount` | `int` | `—` | 可见网格行数（至少为 `DefaultSheetRows`，随内容自动扩展）。 |
| `ColumnCount` | `int` | `—` | 可见网格列数（至少为 `DefaultSheetColumns`，随内容自动扩展）。 |

### `SpreadsheetSheetCellRef` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `SheetName` | `string` | `—` | 所引用单元格所属的工作表名称。 |
| `Row` | `int` | `—` | 从 0 开始的行索引。 |
| `Column` | `int` | `—` | 从 0 开始的列索引。 |
| `Address` | `SpreadsheetAddress` | `—` | 对应 `(Row, Column)` 的 `SpreadsheetAddress`。 |

### `SpreadsheetWorkbook` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Sheets` | `IReadOnlyList<SpreadsheetSheet>` | `—` | 工作簿中包含的有序工作表列表。 |
| `History` | `SpreadsheetHistory` | `—` | 管理工作簿编辑操作的撤销/重做历史栈。 |
| `Version` | `int` | `—` | 每次发生变更时单调递增的版本号。 |
| `ActiveSheetIndex` | `int` | `—` | 当前活动工作表的 0 起始索引。 |
| `ActiveSheet` | `SpreadsheetSheet` | `—` | 当前活动 `SpreadsheetSheet` 实例。 |
| `TodayProvider` | `Func<DateTime>` | `—` | 供 `TODAY()` 公式函数使用的可注入时钟委托（默认返回本地日期）。 |
| `LastRecalculatedCount` | `int` | `—` | 最近一次重算过程中求值的公式单元格数量。 |
| `LastRecalculatedCells` | `IReadOnlyList<SpreadsheetSheetCellRef>` | `—` | 最近一次重算过程中实际求值的单元格引用列表。 |

## 相关组件

- [数据表格](/arc/data-grid)：支持排序、筛选与行选择的虚拟化结构化数据表格。
- [轻量电子表格网格](/arc/spreadsheet-grid)：不含多工作表外壳与公式栏的轻量电子表格视图。
- [公式编辑器](/arc/formula-editor)：面向独立公式输入的语法感知表达式编辑框。
- [表格](/arc/table)：适合静态或简单二维数据展示的轻量级语义表格基元。

## 源码

- `src/AwA.Arc.Spreadsheet/UI/Spreadsheet.cs`
- NuGet 包：`AwAUI.Arc.Spreadsheet`
