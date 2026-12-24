---
title: "数据表格"
summary: "支持粘性表头、自然/数值三态排序、FLIP 行平滑重排、单选/多选与 5,000+ 行 O(1) 虚拟化的高性能数据表格。"
---

<Demo name="Interactive Playground" />

## 何时使用

`Table` 用于展示具有统一列结构的结构化记录集合，支持排序、多选、列宽调整与高密度浏览。它提供吸顶粘性表头、带 FLIP 动效的自然/数值三态排序、单选与多选模式（包含表头全选半选状态和 `Shift+点击` 连续范围选择）、加载骨架屏、三种密度预设以及超过 60 行自动启用的视口虚拟化。

- **发票、订单与账单明细**：按开票日期、金额（`IsNumeric: true`）或状态排序，并通过复选框批量选中记录执行导出或重发操作。
- **管理后台项目与用户目录**：在 `Table` 上方组合 [筛选工具栏](/arc/filter-toolbar) 通过 `FilterQuery` 或 `FilterPredicate` 缩小数据集，再利用复选框列（`Selectable="true"`）进行批量管理。
- **监控日志与任务历史**：在限定 `MaxHeight` 视口中流畅滚动数千条记录，并通过 `TableRow.CellNodes` 在单元格内嵌状态徽标或操作节点。
- **主从详情视图**：使用 `SelectionMode="TableSelectionMode.Single"` 或 `OnRowActivated`，点击或按 `Enter` 打开当前行详情抽屉。

## 何时不用

- **带有父子缩进与可展开子行的层级数据**：使用 [树表格](/arc/tree-table)，支持缩进参考线、级联三态复选框与子树汇总。
- **由用户手动拖拽决定先后顺序的列表**：使用 [可排序列表](/arc/reorderable-list)，列排序无法表达人工定义的任意顺位。
- **需要冻结列、分组统计、公式编辑或 XLSX 导出的电子表格**：使用 [数据网格](/arc/data-grid) 或 [电子表格](/arc/spreadsheet)。
- **多维交叉透视汇总**：使用 [透视网格](/arc/pivot-grid)。
- **按时间轴流式呈现的事件流**：使用 [时间线](/arc/timeline)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与表格控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcTablesControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<Table Caption="Projects"
       Columns="@_columns"
       Rows="@_rows"
       Selectable="true"
       Hoverable="true"
       Striped="true"
       DefaultSortKey="score"
       DefaultSortDirection="@TableSortDirection.Descending"
       SelectedIds="@_selected.Value"
       SelectedIdsChanged="@(ids => _selected.Value = ids)" />
```

### 命令式 C# 用法

```csharp
var table = new Table
{
    Caption = "Projects",
    Columns =
    [
        new TableColumn("Project", "name", MinWidth: 160, Resizable: true),
        new TableColumn("Owner", "owner", MinWidth: 120, Resizable: true),
        new TableColumn("Score", "score", AlignRight: true, IsNumeric: true, Width: "96px"),
    ],
    Rows =
    [
        new TableRow("aurora", new Dictionary<string, string> { ["name"] = "Aurora redesign", ["owner"] = "Emma", ["score"] = "92" }),
        new TableRow("billing", new Dictionary<string, string> { ["name"] = "Billing migration", ["owner"] = "Noah", ["score"] = "86" }),
    ],
    Selectable = true,
    Hoverable = true,
    DefaultSortKey = "score",
    DefaultSortDirection = TableSortDirection.Descending,
    OnRowActivated = (row, idx) => OpenProject(row.Id),
};
```

### 结构剖析

1. **表头行**（`StickyHeader`）：固定悬浮在表体上方（`Default` 密度高 `44 px`、`Compact` 高 `34 px`、`Comfortable` 高 `48 px`）。可排序列头渲染排序触发按钮与方向箭头；开启 `ResizableColumns` 或 `TableColumn.Resizable` 时在列边界提供拖拽调整手柄。
2. **选择列**（`Selectable`、`SelectAllLabel`）：位于行首（`Default` 宽 `44 px`，`Compact` 宽 `36 px`），表头渲染三态全选复选框（`aria-checked` 自动反映全选、未选与部分选中的 `mixed` 状态）。
3. **数据行与单元格**：按密度预设固定行高（`52 px` / `36 px` / `56 px`）。`AlignRight` 或 `IsNumeric` 为 `true` 的列自动右对齐；若 `TableRow.CellNodes` 中存在对应列键的自定义 `Node`，将优先渲染该节点。
4. **加载与空状态**（`IsLoading`、`SkeletonRows`、`EmptyText`）：无数据加载时渲染 `SkeletonRows` 行骨架占位；已有数据时加载会在表体上方覆盖带 `LoadingMessage` 的半透明遮罩；过滤后无匹配行时显示 `EmptyText`。
5. **页脚汇总栏**（`ShowFooter`、`Footer`、`ClearSelectionLabel`）：在 `Selectable` 为 `true` 或提供 `Footer` 时自动显示，使用 `ItemNameOne`、`ItemNameOther` 与 `SelectedNoun` 统计总行数和已选行数，并提供一键清除选择按钮与自定义页脚插槽（可嵌入 [分页器](/arc/pagination)）。

### 5,000 行虚拟化数据集

当可见行数超过 `60` 行（`TableTokens.VirtualizationThreshold`）且 `Virtualize` 为 `null` 或 `true` 时，`Table` 会自动激活 O(1) 视口窗口化（默认视口高度 `420 px`、`OverscanRows = 6`）。DOM 中始终只实例化视口及上下缓冲行，排序与过滤均在缓存的 `TableViewIndex` 上完成。

<Demo name="5,000-Row Virtualized Dataset" />

### 排序、过滤与选择模式

- **三态排序**：点击可排序列头依次切换 `Ascending` → `Descending` → `None`（当 `IsSortClearable` 为 `true` 时第三次点击恢复原始顺序；为 `false` 时仅在升/降序之间切换）。启用 `IsNumeric` 时按数值比较，并支持通过 `TableColumn.Comparer` 传入自定义排序比较器。
- **索引缓存过滤**：设置 `FilterQuery` 可跨行 ID 与单元格文本执行子串匹配，或配合 `FilterPredicate` 对接 [筛选工具栏](/arc/filter-toolbar) 的复杂筛选逻辑。
- **选择模式**：`Selectable="true"` 默认启用 `TableSelectionMode.Multiple`（支持 `Shift+点击` 连续范围选择与 `SelectsOnRowClick`）；设置 `SelectedIndex` 或 `SelectedIndexChanged` 时默认启用 `TableSelectionMode.Single`；也可通过 `SelectionMode` 显式覆盖。

### 组合与通用属性

所有 AwA.Arc 控件均支持统一的 AwAUI 组合挂钩：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件采用标准 C# 委托回调（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-on`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`

## 动效

- **FLIP 排序滑移**：切换排序列或方向时，`RowFlipAnimator` 会捕获重排前位置并让留存行平滑滑入新位置。
- **零空闲计时器**：`HasActiveAnimationTimer` 仅在排序 FLIP 过渡进行期间为 `true`，动画落定后立即归零。
- 遵循 `ArcThemeManager.MotionLevel`（及 `MotionLevelOverride`）：**Full** 播放 FLIP 弹簧滑移，**Reduced** 退化为无位移淡入淡出，**Off** 立即直达最终排序位置。

## 无障碍与键盘

- **语义角色**：列头标记 `role="columnheader"` 与 `aria-sort`（`ascending`、`descending`、`none`）；表格整体与各行暴露 `aria-rowcount`、`aria-colcount` 与 `aria-rowindex`。
- **ARIA 状态**：复选框暴露 `aria-checked`（表头部分选中时为 `"mixed"`），行暴露 `aria-selected` 与 `aria-disabled`，加载状态设置 `aria-busy="true"`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowDown` / `ArrowUp` | 将焦点移至上一行或下一行可见记录并滚动入视口。 |
| `Home` / `End` | 跳转焦点至第一行或最后一行。 |
| `PageDown` / `PageUp` | 向上或向下移动一屏高度的焦点位置。 |
| `Space` | 切换当前聚焦行的选中状态（多选模式下 `Shift+Space` 支持范围连选）。 |
| `Enter` | 触发聚焦行的 `OnRowActivated`；未提供回调时切换选中状态。 |
| `Ctrl+A` / `Cmd+A` | 在 `TableSelectionMode.Multiple` 模式下选中全部未禁用的可见行。 |
| `Escape` | 当存在选中行时清空当前选择。 |

## API 参考

`Table` 的公共属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Bordered` | `bool` | `false` | 是否在列与列之间绘制垂直单元格分割线。 |
| `Caption` | `string` | `"Data table"` | 无障碍表格标题与 `aria-label`。 |
| `ClearSelectionLabel` | `string` | `"Clear selection"` | 页脚「清除选择」按钮文本。 |
| `DefaultSortDirection` | `TableSortDirection` | `TableSortDirection.Ascending` | 搭配 `DefaultSortKey` 使用的初始非受控排序方向。 |
| `DefaultSortKey` | `string?` | `null` | 首次构建时应用的初始非受控排序列键。 |
| `Density` | `TableDensity` | `TableDensity.Default` | 行与表头密度预设（`Default` / `Compact` / `Comfortable`）。 |
| `EmptyText` | `string` | `"No rows to display."` | 无可见数据行时显示的空状态提示文本。 |
| `EstimatedRowHeight` | `double?` | `null` | 供虚拟化器使用的可选固定行高覆盖值。 |
| `FilterQuery` | `string?` | `null` | 跨行 ID 与单元格内容的可选子串过滤关键字（在视图索引中缓存）。 |
| `Hoverable` | `bool` | `true` | 鼠标悬停时是否高亮整行。 |
| `IsLoading` | `bool` | `false` | 空数据时显示加载骨架屏，已有数据时在表体上方显示加载遮罩。 |
| `IsSortClearable` | `bool` | `true` | 为 true 时第三次点击排序列会清除排序；为 false 时仅在升/降序间切换。 |
| `ItemNameOne` | `string` | `"row"` | 页脚计数文案中的单数项目名词。 |
| `ItemNameOther` | `string` | `"rows"` | 页脚计数文案中的复数项目名词。 |
| `LoadingMessage` | `string` | `"Loading rows"` | 加载指示器旁显示的提示文本。 |
| `MaxHeight` | `double?` | `null` | 可选内部纵向滚动视口固定高度（逻辑像素）。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 实例级动效级别覆盖（`Full` / `Reduced` / `Off`），为 null 时跟随主题设置。 |
| `OverscanRows` | `int` | `6` | 可见视口上下额外渲染的缓冲行数。 |
| `ResizableColumns` | `bool` | `false` | 是否允许在表头通过指针拖拽调整列宽。 |
| `SelectAllLabel` | `string` | `"Select all rows"` | 表头全选复选框的无障碍名称。 |
| `Selectable` | `bool` | `false` | 启用复选框列、多选、`Shift+点击`范围选择以及页脚计数栏。 |
| `SelectedIndex` | `int?` | `null` | 单选模式下受控的源数据行索引。 |
| `SelectedNoun` | `string` | `"selected"` | 页脚统计已选数量时使用的名词文本。 |
| `SelectionMode` | `TableSelectionMode?` | `null` | 显式覆盖选择模式（`Selectable` 为 true 时默认 `Multiple`，设单选回调时默认 `Single`）。 |
| `SelectsOnRowClick` | `bool` | `true` | 为 true 时点击行任意位置即可切换选中；为 false 时仅点击复选框生效。 |
| `ShowFooter` | `bool?` | `null` | 控制页脚显示；为 null 时在启用 `Selectable` 或提供 `Footer` 时自动显示。 |
| `SkeletonRows` | `int` | `5` | 空表加载状态下渲染的骨架占位行数。 |
| `SortDirection` | `TableSortDirection?` | `null` | 受控模式下的当前排序方向。 |
| `SortKey` | `string?` | `null` | 受控模式下的当前排序列键。 |
| `StickyHeader` | `bool` | `true` | 是否在滚动表体上方保持表头吸顶固定。 |
| `Striped` | `bool` | `false` | 是否在可见行之间交替显示 OKLCH 斑马纹背景。 |
| `Virtualize` | `bool?` | `null` | 控制视口行虚拟化；为 null 时超过 60 行自动启用。 |
| `Columns` | `IReadOnlyList<TableColumn>` | `[]` | 列定义集合，支持对齐方式、宽度、排序、调宽、数值模式及自定义比较器。 |
| `Rows` | `IReadOnlyList<TableRow>` | `[]` | 行记录集合，包含稳定 `Id`、`Cells`、可选 `CellNodes` 及 `Disabled` 状态。 |
| `SelectedIds` | `IReadOnlyCollection<string>?` | `null` | 多选模式下受控的已选行 ID 集合。 |
| `Footer` | `Node?` | `null` | 渲染在页脚栏内的自定义汇总或分页节点。 |
| `FilterPredicate` | `Func<TableRow, bool>?` | `null` | 排序前执行的可选行谓词过滤函数。 |
| `OnReady` | `Action<Table>?` | `null` | 首次构建挂载后回调一次，传入当前 `Table` 实例。 |
| `OnRowActivated` | `Action<TableRow, int>?` | `null` | 按下 `Enter` 或双击激活行时触发，传入行记录与原始源索引。 |
| `SelectedIdsChanged` | `Action<IReadOnlyList<string>>?` | `null` | 多选状态变化时触发，按当前显示顺序传入已选行 ID 列表。 |
| `SelectedIndexChanged` | `Action<int>?` | `null` | 单选模式下选中行变化时触发，传入原始源索引。 |
| `SortChanged` | `Action<string?, TableSortDirection>?` | `null` | 用户更改排序列或排序方向时触发。 |
| `Class` | `string?` | `null` | 合并到表格外层容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根渲染元素的未匹配属性字典。 |
| `ActiveSortDirection` | `TableSortDirection` | `TableSortDirection.None` | 只读属性，当前生效的排序方向。 |
| `ActiveSortKey` | `string?` | `null` | 只读属性，当前生效的排序列键。 |
| `BuildCount` | `int` | `0` | 只读属性，`Build()` 累计执行次数。 |
| `FocusedDisplayIndex` | `int` | `-1` | 只读属性，当前键盘聚焦的显示行索引（无焦点时为 `-1`）。 |
| `HasActiveAnimationTimer` | `bool` | `false` | 只读属性，指示排序 FLIP 动画是否正在运行。 |
| `IsVirtualized` | `bool` | `false` | 只读属性，指示当前渲染是否处于视口虚拟化模式。 |
| `SelectedCount` | `int` | `0` | 只读属性，当前已选中的行数。 |
| `TotalRowCount` | `int` | `0` | 只读属性，过滤后的总行数。 |
| `VisibleEndIndex` | `int` | `0` | 只读属性，当前渲染窗口的结束行索引（不含）。 |
| `VisibleRowCount` | `int` | `0` | 只读属性，当前实际挂载在 DOM 中的行数。 |
| `VisibleStartIndex` | `int` | `0` | 只读属性，当前渲染窗口的起始行索引（含）。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整的弹簧物理效果与 FLIP 行滑移动画。 |
| `Reduced` | `1` | 减弱动效：保留快速淡入淡出，禁用行位移动画。 |
| `Off` | `2` | 禁用所有动画计时器，排序与切换立即生效。 |

### `TableColumn` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Header` | `string` | `—` | 表头显示的列标题文字。 |
| `Key` | `string` | `—` | 用于索引 `TableRow.Cells` 与排序标识的列键。 |
| `AlignRight` | `bool` | `false` | 快捷右对齐标志，作用于表头与单元格内容。 |
| `Sortable` | `bool` | `true` | 是否允许点击该列表头触发排序。 |
| `Alignment` | `TableColumnAlignment?` | `null` | 显式水平对齐方式，优先级高于 `AlignRight` 与 `IsNumeric`。 |
| `Width` | `string?` | `null` | 可选 CSS 列宽（如 `"108px"` 或 `"20%"`）。 |
| `MinWidth` | `double?` | `null` | 最小列宽（逻辑像素），同时作为拖拽调宽的下限。 |
| `Resizable` | `bool` | `false` | 是否在该列表头右侧启用拖拽调宽手柄。 |
| `IsNumeric` | `bool?` | `null` | 标记数值列以启用数字排序比较，并在未设 `Alignment` 时自动右对齐。 |
| `Comparer` | `Func<string, string, int>?` | `null` | 自定义升序字符串比较器委托，用于特殊业务顺序。 |
| `EffectiveAlignment` | `TableColumnAlignment` | `—` | 计算属性，按 `Alignment` → `AlignRight` / `IsNumeric` 解析后的最终对齐方式。 |

### `TableColumnAlignment` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Left` | `0` | 表头与单元格内容左对齐。 |
| `Center` | `1` | 表头与单元格内容居中对齐。 |
| `Right` | `2` | 表头与单元格内容右对齐（数值列常用）。 |

### `TableDensity` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Default` | `0` | 标准 Arc 密度（44 px 表头、52 px 行高、16 px 水平内边距）。 |
| `Compact` | `1` | 紧凑 Arc 密度（34 px 表头、36 px 行高、12 px 水平内边距）。 |
| `Comfortable` | `2` | 舒展密度（48 px 表头、56 px 行高、18 px 水平内边距）。 |

### `TableRow` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 行记录稳定唯一标识，用于选中追踪与 FLIP 动画键值。 |
| `Cells` | `IReadOnlyDictionary<string, string>` | `—` | 列键到单元格格式化字符串值的映射字典。 |
| `CellNodes` | `IReadOnlyDictionary<string, Node>?` | `null` | 可选的列键到自定义 AwAUI `Node` 映射（如徽标或操作按钮）。 |
| `Disabled` | `bool` | `false` | 将当前行标记为禁用，阻止悬停交互与选择切换。 |

### `TableSelectionMode` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 禁用行选择；点击行不触发选择变化。 |
| `Single` | `1` | 单行选择模式，通过源行索引（`SelectedIndex`）跟踪选中项。 |
| `Multiple` | `2` | 多行复选框选择模式，支持全选复选框与 `Shift+点击`范围连选。 |

### `TableSortDirection` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 未排序；行保持过滤后的原始输入顺序。 |
| `Ascending` | `1` | 按当前列升序排列（`A → Z` / `0 → 9`）。 |
| `Descending` | `2` | 按当前列降序排列（`Z → A` / `9 → 0`）。 |

## 相关组件

- [树表格](/arc/tree-table)：支持层级展开、缩进参考线、三态复选框与子树汇总的树形表格。
- [可排序列表](/arc/reorderable-list)：支持拖拽手柄与键盘快捷键调整行顺序的列表组件。
- [筛选工具栏](/arc/filter-toolbar)：集筛选标签、两步菜单、搜索框与全部清除按钮于一体的工具栏。
- [文本筛选框](/arc/text-filter-box)：带字符串比较操作符切换的紧凑型文本筛选输入。
- [数字筛选框](/arc/number-filter-box)：支持单值比较与 `Between`（`a..b`）区间的数字筛选框。
- [数据网格](/arc/data-grid)：支持冻结列、分组与行内编辑的电子表格式网格。

## 源码

- `src/AwA.Arc.Tables/Tables/Table.cs`
- NuGet 包：`AwAUI.Arc`
