---
title: "数据表格"
summary: "电子表格式数据网格，支持万行级虚拟滚动、矩形范围选择、填充柄、分类型原位编辑、多列排序、表达式筛选、分组与滚动合计。"
---

<Demo name="Preview" />

## 何时使用

`DataGrid`（位于 `AwA.Arc.AdvancedCharts`）是一款面向高密度、可就地编辑数据的电子表格式工作台。它集成了解索与批量操作工具栏、列显隐与列头菜单、逐列表达式筛选、固定左侧边栏与固定列、带填充柄的矩形范围选择、分类型原位编辑与撤销/重做、分组折叠以及底部粘性合计行。

- **续约管线与 CRM 控制台**：流畅驾驭上万行客户记录（`PageSize = 0` 开启虚拟滚动），配合固定 `Account` 列、`Select` 阶段下拉、货币类型 `ARR` 汇总以及通过 `OnBulkExport` 触发 CSV 导出。
- **预算与预测工作表**：原位编辑数字、货币和百分比单元格，通过右下角填充柄或 `Ctrl+D` 向下填充，使用 `Ctrl+C` 复制制表符分隔（TSV）选区，并随时撤销或重做更改。
- **财务分录与运营对账**：通过列头菜单按地区或分类分组，输入表达式筛选（如 `>10000` 或 `!Closed`），并在底部状态栏实时查看选中区域的计数、求和与均值统计。

## 何时不用

- **仅需轻量排序或行选择的只读表格**：如果不需要选区、原位编辑或填充柄，请使用 [表格（Table）](/arc/table)。
- **具有父子嵌套层级的树形表格**：请使用 [树形表格（Tree table）](/arc/tree-table) 或 [树形视图（Tree view）](/arc/tree-view)，而非扁平值分组。
- **编辑单个选中对象的属性面板**：请使用 [属性网格（Property grid）](/arc/property-grid) 或结构化 [表单（Form）](/arc/form)。
- **包含富文本、图片或可拖拽排序的列表卡片**：请使用 [卡片（Card）](/arc/card) 或 [可重排列表（Reorderable list）](/arc/reorderable-list)。

## 用法

安装 `AwAUI.Arc.AdvancedCharts`，并在应用启动时注册一次 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc.AdvancedCharts
```

```csharp
ArcTheme.Register();
AwA.Arc.AdvancedCharts.ArcAdvancedChartsControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.AdvancedCharts

<DataGrid Title="Renewals"
          PageSize="0"
          MaxHeight="420"
          DefaultDensity="DataGridDensity.Standard"
          ShowReset="true"
          ShowTotals="true"
          ShowSelectionStats="true"
          Columns="@_columns"
          Rows="@_rows"
          OnBulkExport="@HandleBulkExport"
          OnRowClick="@HandleRowClick" />
```

### 命令式 C# 用法

```csharp
var columns = new DataGridColumn[]
{
    new("account", "Account", DataGridAlign.Left, Width: 192f, MinWidth: 120f, Pinned: true, Type: DataGridColumnType.Text),
    new("stage", "Stage", DataGridAlign.Left, Width: 132f, Type: DataGridColumnType.Select, Options: ["Discovery", "Proposal", "Negotiation", "Closed won"]),
    new("arr", "ARR", DataGridAlign.Right, Numeric: true, Width: 124f, Type: DataGridColumnType.Currency),
    new("health", "Health", DataGridAlign.Right, Numeric: true, IsPercent: true, Width: 96f, Type: DataGridColumnType.Percent),
    new("renews", "Renews", DataGridAlign.Right, Width: 124f, Type: DataGridColumnType.Date),
};

var grid = new DataGrid
{
    Title = "Renewals",
    PageSize = 0,
    MaxHeight = 420f,
    ShowReset = true,
    Columns = columns,
    Rows = renewalRows,
    OnBulkExport = selectedRows => ExportCsv(selectedRows),
};
```

## 结构与状态

### 结构

1. **顶部工具栏**：包含 `Title`、全文搜索框（`SearchPlaceholder`）、筛选行开关、列显隐菜单、行密度选择器（`Compact` 32 px、`Standard` 40 px、`Comfortable` 48 px）、可选 `ShowReset` 重置按钮，以及勾选行后出现的批量导出操作（`OnBulkExport`）。
2. **粘性表头与列头菜单**：展示每列 `Header`、可拖拽调整列宽的右边缘手柄、多列排序指示（`Shift+Click` 追加排序键），以及提供分组（`Group by`）、固定（`Pinned`）与隐藏功能的列头菜单。
3. **可选逐列筛选行**：支持对文本、数字、货币、百分比、下拉选项与日期列输入表达式筛选条件。
4. **固定左侧边栏与固定列**：显示可选行号（`ShowRowNumbers`）与多选框（`Selectable`），其后紧跟设置 `Pinned: true` 的固定列，横向滚动时保持锚定。
5. **电子表格选区、活动单元格与填充柄**：拖动或 `Shift+Click` / `Shift+方向键` 框选矩形区域；拖动右下角填充柄或按 `Ctrl+D` 向下填充序列；双击或按 `Enter` / `F2` 按 `DataGridColumnType` 原位编辑。
6. **粘性合计行与状态栏**：`ShowTotals` 在底部固定展示各数值列滚动合计；`ShowSelectionStats` 实时显示当前选区坐标及 `Count`、`Sum`、`Avg` 与撤销提示。

### 虚拟滚动与传统分页

- 将 `PageSize` 设为 `0`（默认）即可在 `MaxHeight` 视口内启用虚拟滚动，通过缓存筛选结果与合计值使 10,000+ 行滚动保持 O(可见行) 开销。
- 将 `PageSize` 设为大于 `0` 的数值时，切换为经典分页浏览模式。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根容器，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。所有事件均为标准 C# 委托回调（`Action`、`Action<T>`）。

### 设计令牌

该组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-on`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`

### 最佳实践

- 为每一条 `DataGridRow` 提供稳定且唯一的 `Id`，确保在排序、筛选和编辑闪烁反馈期间行状态与勾选框不会错位。
- 固定主标识列（`Pinned: true`），并将 `Numeric` 列设为 `DataGridAlign.Right` 右对齐，让金额与百分比在纵向扫读时整齐对齐。
- 对计算列或只读列设置 `Editable: false`，使原位编辑、`Delete`/`Backspace` 清除与填充柄自动跳过这些列。

## 动效

- 活动单元格焦点框与矩形选区覆盖层沿 `ArcMotionPresets.Snappy` 弹簧平滑过渡，编辑或填充后的单元格会短暂高亮闪烁提示变更。
- 行重排与筛选过渡由 `RowFlipAnimator` 驱动，并遵循 `ArcThemeManager.MotionLevel`（**Full**、**Reduced** 与 **Off**）。

## 无障碍与键盘

- **语义角色**：表格主体使用 `role="grid"` 与 `aria-label`，装饰性列宽拖拽手柄与覆盖层带有 `aria-hidden`。
- **键盘优先体验**：无需指针即可完成方向导航、`Shift` 扩展选区、原位编辑、剪贴板复制、向下填充以及多步撤销/重做。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowUp` / `ArrowDown` / `ArrowLeft` / `ArrowRight` | 在行与可见列之间移动活动单元格光标（配合 `Shift` 扩展矩形选区范围）。 |
| `Enter` 或 `F2` | 当当前列 `Editable` 为 `true` 时打开活动单元格的原位编辑器。 |
| `Escape` | 关闭打开的列头菜单、取消原位编辑、收起多格选区或清空行勾选。 |
| `Delete` 或 `Backspace` | 清空当前选区内所有可编辑单元格的内容（记为一次可撤销步骤）。 |
| `Ctrl+C` / `Cmd+C` | 将选定单元格范围以制表符分隔文本（TSV）格式复制到剪贴板。 |
| `Ctrl+D` / `Cmd+D` | 将选区首行的值向下填充至整个选定范围。 |
| `Ctrl+Z` / `Cmd+Z` | 撤销最近一次单元格编辑、清空、填充或删行操作。 |
| `Ctrl+Y` 或 `Ctrl+Shift+Z` | 重做上一次被撤销的更改。 |

## API 参考

`DataGrid` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultDensity` | `DataGridDensity` | `Standard` | 初始行高密度预设（`Compact`、`Standard` 或 `Comfortable`）。 |
| `MaxHeight` | `float` | `400` | 虚拟滚动视口的最大像素高度。 |
| `PageSize` | `int` | `0` | 设为 `0` 启用虚拟滚动；大于 `0` 时启用传统分页模式。 |
| `SearchPlaceholder` | `string` | `"Search"` | 工具栏搜索框的占位提示文本。 |
| `Selectable` | `bool` | `true` | 是否在粘性左侧边栏中启用行多选复选框。 |
| `ShowReset` | `bool` | `false` | 是否在工具栏显示重置按钮以恢复初始筛选、排序与布局。 |
| `ShowRowNumbers` | `bool` | `true` | 是否在粘性左侧边栏显示从 1 开始的行号。 |
| `ShowSelectionStats` | `bool` | `true` | 是否在底部状态栏显示当前选区坐标及实时 `Count`、`Sum`、`Avg` 统计。 |
| `ShowTotals` | `bool` | `true` | 是否在表格底部显示粘性滚动合计行。 |
| `Title` | `string?` | `null` | 显示在工具栏中的可选表格标题。 |
| `Columns` | `IReadOnlyList<DataGridColumn>` | `[]` | 列定义列表，指定键名、标题、类型、宽度、固定与下拉选项。 |
| `Rows` | `IReadOnlyList<DataGridRow>` | `[]` | 以 `Id` 为键、以列 `Key` 映射字符串单元格值的行记录列表。 |
| `OnBulkExport` | `Action<IReadOnlyList<DataGridRow>>?` | `null` | 从工具栏触发批量导出时携带已勾选行集合调用。 |
| `OnRowClick` | `Action<DataGridRow>?` | `null` | 点击某一行时触发。 |
| `Class` | `string?` | `null` | 合并到组件根容器的额外 Tailwind/Arc 工具类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的额外未匹配属性。 |

## 配套类型

### `DataGridAlign` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Left` | `0` | 表头与单元格内容左对齐（文本与选择列默认）。 |
| `Center` | `1` | 表头与单元格内容水平居中对齐。 |
| `Right` | `2` | 表头与单元格内容右对齐（推荐用于数值、货币与百分比列）。 |

### `DataGridColumn` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | 与 `DataGridRow.Cells` 匹配的字段键名。 |
| `Header` | `string` | `—` | 粘性表头行中展示的列标题文本。 |
| `Align` | `DataGridAlign` | `Left` | 列标题与单元格内容的水平对齐方式。 |
| `Sortable` | `bool` | `true` | 是否允许点击（或 `Shift+点击`）表头按此列排序。 |
| `Numeric` | `bool` | `false` | 标记为数值列，用于数值排序和底部滚动合计计算。 |
| `IsBadge` | `bool` | `false` | 是否将单元格值渲染为紧凑胶囊徽标样式。 |
| `WidthClass` | `string?` | `null` | 可选的 Tailwind 宽度类覆盖。 |
| `Editable` | `bool` | `true` | 是否允许对该列单元格执行原位编辑、清除与填充柄更新。 |
| `IsPercent` | `bool` | `false` | 按百分比格式解析并聚合列数值。 |
| `Type` | `DataGridColumnType` | `Text` | 决定格式化与原位编辑器的列类型（`Text`、`Number`、`Currency`、`Percent`、`Select`、`Date`）。 |
| `Width` | `float` | `140` | 初始列宽像素值（限制在 `MinWidth` 与 `560` 之间）。 |
| `MinWidth` | `float` | `72` | 拖拽调整列宽时的最小像素宽度。 |
| `Pinned` | `bool` | `false` | 横向滚动时是否将该列固定在左侧边缘。 |
| `Options` | `IReadOnlyList<string>?` | `null` | 当 `Type` 为 `DataGridColumnType.Select` 时的可选下拉列表项。 |

### `DataGridColumnType` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Text` | `0` | 常规纯文本列，使用标准行内文本输入框编辑。 |
| `Number` | `1` | 数值列，支持按数值大小排序、合计与小数输入。 |
| `Currency` | `2` | 货币格式数值列，参与合计行与选区统计聚合。 |
| `Percent` | `3` | 百分比列，支持百分数解析与均值/汇总统计。 |
| `Select` | `4` | 枚举选择列，通过 `DataGridColumn.Options` 提供的下拉菜单编辑。 |
| `Date` | `5` | 日期列，支持按时间顺序排序与格式化日期展示。 |

### `DataGridDensity` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Compact` | `0` | 紧凑的 32 px 行高，适合单屏浏览更多记录。 |
| `Standard` | `1` | 均衡的 40 px 行高（默认）。 |
| `Comfortable` | `2` | 宽松的 48 px 行高，提供更充裕的垂直呼吸空间。 |

### `DataGridRow` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 唯一且稳定的行标识符，用于编辑跟踪、行选择与虚拟列表键值。 |
| `Cells` | `IReadOnlyDictionary<string, string>` | `—` | 按 `DataGridColumn.Key` 索引的字符串单元格值字典。 |

## 相关组件

- [表格（Table）](/arc/table)：面向只读展示或简单行选择的轻量级结构化表格。
- [树形表格（Tree table）](/arc/tree-table)：支持层级展开折叠的树形表格。
- [属性网格（Property grid）](/arc/property-grid)：用于编辑单个对象属性的键值对检查器。
- [蜂群图（Beeswarm）](/arc/beeswarm)：在下钻至表格明细前直观探索个体分布形态。

## 源码

- `src/AwA.Arc.AdvancedCharts/DataGrid.cs`
- NuGet 包：`AwAUI.Arc.AdvancedCharts`
