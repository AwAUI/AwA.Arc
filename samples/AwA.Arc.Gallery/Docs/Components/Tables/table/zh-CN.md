---
title: "数据表格"
summary: "支持排序与 FLIP 平滑重排、列对齐、斑马纹、悬停高亮与行选择的数据表格。"
---

<Demo name="Interactive Playground" />

## 何时使用

`Table` 用于清晰展示结构化记录集合（如订单、账单、用户目录、日志与 API 属性表）。

- **可排序业务列表**：点击列头自动完成升/降序切换，行顺序以 FLIP 动效平滑过渡。
- **大数据集浏览**：支持虚拟化滚动渲染数千行记录而保持低内存占用。

## 何时不用

- **需要展开/折叠树形层级记录**：使用 [Tree table](/arc/tree-table)。
- **需要冻结列、分组、行内公式编辑与 XLSX 导出**：使用 [DataGrid (Spreadsheet)](/arc/spreadsheet-grid) 或 [Spreadsheet](/arc/spreadsheet)。
- **需要多维透视分析**：使用 [Pivot grid](/arc/pivot-grid)。

## 用法

```bash
dotnet add package AwAUI.Arc
```

```csharp
new Table
{
    Columns = [new TableColumn("Name", "name", Sortable: true)],
    Rows = rows,
    Hoverable = true,
};
```

## API 参考

Public properties and callbacks on `Table`:

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Bordered` | `bool` | `false` | Adds vertical cell dividers between columns. |
| `Caption` | `string` | `"Data table"` | Accessible table caption / aria-label. |
| `ClearSelectionLabel` | `string` | `"Clear selection"` | Label of the Clear selection button in the footer. |
| `DefaultSortDirection` | `TableSortDirection` | `TableSortDirection.Ascending` | Initial uncontrolled sort direction used with DefaultSortKey (defaults to Ascending). |
| `DefaultSortKey` | `string?` | `null` | Initial uncontrolled sort column key applied once on first build (matching official Arc `defaultSort`). |
| `Density` | `TableDensity` | `TableDensity.Default` | Row and header density preset (Default / Compact / Comfortable). |
| `EmptyText` | `string` | `"No rows to display."` | Message shown when there are no visible rows. |
| `EstimatedRowHeight` | `double?` | `null` | Optional fixed row height override used by the virtualizer. |
| `FilterQuery` | `string?` | `null` | Optional substring filter applied across row IDs and cell values (cached in view index). |
| `Hoverable` | `bool` | `true` | Highlights rows on pointer hover (default `true`). |
| `IsLoading` | `bool` | `false` | Displays a loading skeleton (when empty) or a loading veil over existing rows. |
| `IsSortClearable` | `bool` | `true` | When true (default), a third click on a sorted column clears the sort; when false, toggles Asc/Desc. |
| `ItemNameOne` | `string` | `"row"` | Singular item noun in the footer count line (default `"row"`). |
| `ItemNameOther` | `string` | `"rows"` | Plural item noun in the footer count line (default `"rows"`). |
| `LoadingMessage` | `string` | `"Loading rows"` | Label shown alongside the loading indicator. |
| `MaxHeight` | `double?` | `null` | Optional fixed viewport height (in logical pixels) for internal vertical scrolling. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance with zero idle timers. |
| `OverscanRows` | `int` | `6` | Number of overscan rows materialized above and below the visible viewport. |
| `ResizableColumns` | `bool` | `false` | Enables pointer-drag column resizing on headers. |
| `SelectAllLabel` | `string` | `"Select all rows"` | Accessible name of the Select-All checkbox in the header. |
| `Selectable` | `bool` | `false` | Enables the checkbox column, multi-select, Shift-click range selection, and footer count/Clear bar. |
| `SelectedIndex` | `int?` | `null` | Controlled single-selected source row index. |
| `SelectedNoun` | `string` | `"selected"` | Noun used when rows are selected in the footer count line (default `"selected"`). |
| `SelectionMode` | `TableSelectionMode?` | `null` | Explicit selection mode override. Defaults to Multiple when Selectable is true, else Single when SelectedIndex or SelectedIndexChanged is set. |
| `SelectsOnRowClick` | `bool` | `true` | When true (default), clicking anywhere on a row toggles selection; when false, only the checkbox does. |
| `ShowFooter` | `bool?` | `null` | Controls footer visibility. Null shows the footer automatically when Selectable is true or Footer is provided. |
| `SkeletonRows` | `int` | `5` | Number of skeleton placeholder rows rendered when loading with no data. |
| `SortDirection` | `TableSortDirection?` | `null` | Controlled active sort direction. |
| `SortKey` | `string?` | `null` | Controlled active sort column key. |
| `StickyHeader` | `bool` | `true` | Keeps the header pinned above the scrollable table body (default `true`). |
| `Striped` | `bool` | `false` | Alternates subtle OKLCH zebra shading across visible rows. |
| `Virtualize` | `bool?` | `null` | Controls viewport row virtualization. Null enables virtualization automatically above VirtualizationThreshold rows. |
| `Columns` | `IReadOnlyList<TableColumn>` | `[]` | Column definitions supporting Alignment, Width, MinWidth, Sortable, Resizable, IsNumeric, and custom Comparer. |
| `Rows` | `IReadOnlyList<TableRow>` | `[]` | Row records with stable Id, string Cells, optional custom Node CellNodes, and Disabled flag. |
| `SelectedIds` | `IReadOnlyCollection<string>?` | `null` | Controlled set of selected row IDs for multi-select mode. |
| `Footer` | `Node?` | `null` | Optional custom footer summary or pagination node rendered inside the footer bar. |
| `FilterPredicate` | `Func<TableRow, bool>?` | `null` | Optional predicate filter applied before sorting (cached in view index). |
| `OnReady` | `Action<Table>?` | `null` | Optional callback invoked once after the first build with this Table instance. |
| `OnRowActivated` | `Action<TableRow, int>?` | `null` | Invoked when a row is activated via Enter or double-click (passes row and original source index). |
| `SelectedIdsChanged` | `Action<IReadOnlyList<string>>?` | `null` | Invoked whenever the multi-selection changes, passing selected row IDs in display order. |
| `SelectedIndexChanged` | `Action<int>?` | `null` | Invoked when a row is selected in single-select mode (passes the original source index). |
| `SortChanged` | `Action<string, TableSortDirection>?` | `null` | Invoked when the user changes sort column or direction. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the outer table container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveSortDirection` | `TableSortDirection` | `not extracted` | Read-only active sort direction state exposed by the component. |
| `ActiveSortKey` | `string?` | `not extracted` | Read-only active sort key state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `FocusedDisplayIndex` | `int` | `not extracted` | Read-only focused display index state exposed by the component. |
| `HasActiveAnimationTimer` | `bool` | `not extracted` | Read-only has active animation timer state exposed by the component. |
| `IsVirtualized` | `bool` | `not extracted` | Read-only is virtualized state exposed by the component. |
| `SelectedCount` | `int` | `not extracted` | Number of currently selected rows. |
| `TotalRowCount` | `int` | `not extracted` | Read-only total row count state exposed by the component. |
| `VisibleEndIndex` | `int` | `not extracted` | Read-only visible end index state exposed by the component. |
| `VisibleRowCount` | `int` | `not extracted` | Read-only visible row count state exposed by the component. |
| `VisibleStartIndex` | `int` | `not extracted` | Read-only visible start index state exposed by the component. |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `TableColumn` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Header` | `string` | `—` | Text data supplied by the consuming application. |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `AlignRight` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Sortable` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Alignment` | `TableColumnAlignment?` | `—` | Structured data supplied by the consuming application. |
| `Width` | `string?` | `—` | Text data supplied by the consuming application. |
| `MinWidth` | `double?` | `—` | Structured data supplied by the consuming application. |
| `Resizable` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsNumeric` | `bool?` | `—` | Structured data supplied by the consuming application. |
| `Comparer` | `Func<string, string, int>?` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `EffectiveAlignment` | `TableColumnAlignment` | `—` | Structured data supplied by the consuming application. |

### `TableColumnAlignment` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Left` | `0` |  |
| `Center` | `1` |  |
| `Right` | `2` |  |

### `TableDensity` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Default` | `0` | Standard Arc density (44px header, 52px rows, 16px inline padding). |
| `Compact` | `1` | Compact Arc density (34px header, 36px rows, 12px inline padding). |
| `Comfortable` | `2` | Comfortable density (48px header, 56px rows, 18px inline padding). |

### `TableRow` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Cells` | `IReadOnlyDictionary<string, string>` | `—` | Collection data supplied by the consuming application. |
| `CellNodes` | `IReadOnlyDictionary<string, Node>?` | `—` | Collection data supplied by the consuming application. |
| `Disabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `TableSelectionMode` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | Rows preserve their original source order. |
| `Single` | `1` |  |
| `Multiple` | `2` |  |

### `TableSortDirection` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | Rows preserve their original source order. |
| `Ascending` | `1` |  |
| `Descending` | `2` |  |

## 源码

- `src/AwA.Arc.Tables/Tables/Table.cs`
- NuGet 包：`AwAUI.Arc`
