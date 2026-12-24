---
title: "树表格"
summary: "支持缩进参考线、级联三态复选框、保层级排序、异步懒加载子行与视口虚拟化的可折叠层级树表格。"
---

<Demo name="Hierarchical tree-grid with guides, tri-state selection & search" />

## 何时使用

`TreeTable` 将多列结构化记录与可展开的树形层级融为一体。父行可在同一套列网格内展开或收起子行，1 px 垂直缩进参考线实时高亮当前活动分支，排序仅在各父节点内部重排兄弟行而不破坏层级，同时支持通过 `TreeTableAggregateKind` 自动向上汇总子行数值。

- **云资源支出与季度预算汇总**：按部门、团队和服务拆分层级，搭配右对齐等宽数字、`Compact` 斑马纹与 `Sum` / `Avg` / `Custom` 子树汇总。
- **代码仓库与构件浏览**：在树形路径列旁展示负责人、文件数与代码行数，支持图标、徽标及保留祖先路径的实时搜索（`ShowSearch="true"`）。
- **按需加载的大型层级树**：为尚未加载子节点的行设置 `HasChildren: true` 并提供 `LoadChildrenAsync`，展开时自动展示加载占位与失败重试行。
- **层级批量勾选操作**：开启 `Selectable="true"` 与 `CascadeSelection="true"`，勾选父行会自动级联选中所有子孙行，部分选中时呈现半选态。

## 何时不用

- **无多列字段的纯导航树**：使用 [树视图](/arc/tree-view)，提供轻量单列、文件类型色调、拖拽移动与右键上下文菜单。
- **无嵌套关系的扁平记录**：使用 [数据表格](/arc/table)，避免第一列多余的缩进与展开箭头开销。
- **电子表格式单元格编辑或公式计算**：使用 [数据网格](/arc/data-grid) 或 [电子表格](/arc/spreadsheet)。
- **自由排版的可折叠说明区块**：使用 [手风琴](/arc/accordion)。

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

<TreeTable Caption="Cloud spend by team"
           Columns="@_columns"
           Rows="@_rows"
           Selectable="true"
           ShowGuides="true"
           ShowSearch="true"
           DefaultExpandedIds="@(new[] { "platform", "data" })"
           SelectedIds="@_selectedIds.Value"
           SelectedIdsChanged="@(ids => _selectedIds.Value = ids)" />
```

### 命令式 C# 用法

```csharp
var treeTable = new TreeTable
{
    Caption = "Repository overview",
    Columns =
    [
        new TreeTableColumn("name", "Path", Sortable: true),
        new TreeTableColumn("owner", "Owner", Sortable: true, Width: "120px"),
        new TreeTableColumn("loc", "LOC", AlignRight: true, Sortable: true, Width: "96px", Aggregate: TreeTableAggregateKind.Sum),
    ],
    Rows = rootRows,
    Selectable = true,
    ShowGuides = true,
    DefaultExpandedIds = ["src"],
    OnRowActivated = row => OpenDetails(row.Id),
};
```

### 结构剖析

1. **可选搜索栏**（`ShowSearch`、`SearchPlaceholder`、`FilterQuery`）：位于粘性表头上方的即时过滤栏，匹配子节点时自动保留其完整祖先链路。
2. **粘性表头**：`Regular` 密度高 `40 px`（`Compact` 高 `32 px`），包含表头全选三态复选框（`Selectable`）、全部展开/收起切换按钮及可点击排序列头。
3. **树形主列与缩进参考线**（`ShowGuides`）：每级缩进 `20 px`（`Regular`）或 `16 px`（`Compact`），绘制 1 px 垂直缩进参考线；悬停或聚焦行时自动高亮当前所属分支路径（`ActiveBranchId`）。
4. **三态复选框与异步加载行**：支持级联选择（`CascadeSelection`）；当 `LoadChildrenAsync` 进行中或失败时，父行下方自动渲染加载行或带重试按钮的错误行（`RetryLoadChildrenAsync`）。

### 2,000 节点视口虚拟化（c5af74c8 窗口化）

当 `Virtualized="true"` 且展开后的可见行数超过 `VirtualizationThreshold`（默认 `40`）或设置了 `ViewportHeight` 时，`TreeTable` 会维护缓存的扁平投影索引，并仅实例化当前视口及上下 `Overscan`（`4` 行）缓冲范围内的 DOM 行，滚动、悬停与聚焦全程零树遍历。

<Demo name="2,000-node virtualized viewport (c5af74c8 windowing)" />

### 条纹季度预算汇总（紧凑密度）

将 `Density="TreeTableDensity.Compact"`（`32 px` 行高）与 `Striped="true"` 及 `TreeTableAggregateKind`（`Sum`、`Avg`、`Min`、`Max`、`Count` 或通过 `AggregateReducer` 自定义 `Custom`）组合，即可呈现高密度财务汇总报表。

<Demo name="Striped quarterly budget rollup (Compact density)" />

```csharp
new TreeTable
{
    Striped = true,
    Density = TreeTableDensity.Compact,
    Caption = "FY26 Operating Budget by Division ($K)",
    Columns = budgetColumns,
    Rows = budgetRows,
};
```

### 全局只读与单行禁用

- **`ReadOnly="true"`**：组件级只读模式，仅禁用勾选切换，同时保留展开/收起、排序、搜索与键盘导航。
- **`TreeTableRow.Disabled="true"`**：仅禁用特定行记录，其余兄弟与父子节点仍可正常交互。

### 组合与通用属性

所有 AwA.Arc 控件均支持统一的 AwAUI 组合挂钩：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件采用标准 C# 委托回调（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **排序 FLIP 滑移**：在 `ArcMotionLevel.Full` 下切换排序状态时，`RowFlipAnimator` 会驱动留存行在所属分支内部平滑滑入新位置。
- **手风琴展开/收起**：在非虚拟化且 `ArcMotionLevel.Full` 模式下展开父节点时，新显露的子行通过 `RowAccordionAnimator` 以 `18 ms` 错峰和 `-4 px` 横向滑入呈现；进入虚拟化模式后自动取消手风琴计时器以保证 O(1) 渲染开销。
- 遵循 `ArcThemeManager.MotionLevel`（或 `MotionLevelOverride`）：**Full** 播放 FLIP 与手风琴弹簧动画，**Reduced** 退化为无空间位移的短淡入淡出，**Off** 立即直达目标状态。

## 无障碍与键盘

- **ARIA 属性**：暴露 `aria-colcount`、`aria-rowcount`、`aria-readonly`、`aria-label`，并为装饰性缩进参考线与图标标记 `aria-hidden="true"`。
- **焦点与分支状态**：键盘导航与展开/收起期间持续维护 `FocusedRowId` 与 `ActiveBranchId`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowDown` / `ArrowUp` | 移至上一行或下一行可见记录。 |
| `ArrowRight` | 展开已收起的父行；若已展开，则进入其第一个子行。 |
| `ArrowLeft` | 收起已展开的父行；若已收起或为叶子行，则跳回其父行。 |
| `Home` / `End` | 跳至第一行或最后一行可见记录。 |
| `PageDown` / `PageUp` | 向上或向下移动 10 行可见记录。 |
| `*` | 展开当前聚焦行同层级的所有未展开兄弟节点。 |
| `Enter` | 触发当前聚焦行的 `OnRowActivated` 回调。 |
| `Space` | 切换聚焦行的复选框选中状态（需 `Selectable && !ReadOnly && !row.Disabled`）。 |
| `Ctrl+A` / `Cmd+A` | 切换全选或清空选择（需 `Selectable && !ReadOnly`）。 |

## API 参考

`TreeTable` 的公共属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Caption` | `string?` | `null` | 可选表格无障碍标题与 `aria-label`。 |
| `CascadeSelection` | `bool` | `true` | 勾选父行时级联至所有后代，并自动计算祖先的半选状态。 |
| `Density` | `TreeTableDensity?` | `null` | `Regular`（`44 px` 行高）或 `Compact`（`32 px` 行高）；为 null 时跟随主题密度。 |
| `EmptyMessage` | `string` | `"No rows to display."` | `Rows` 为空或搜索无匹配行时显示的提示消息。 |
| `FilterQuery` | `string?` | `null` | 受控搜索关键字，过滤时保留匹配后代及其完整祖先路径。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 覆盖主题动效级别（`Full`、`Reduced`、`Off`）。 |
| `Overscan` | `int` | `4` | 在可见视口窗口上下额外渲染的缓冲行数。 |
| `ReadOnly` | `bool` | `false` | 控件级只读模式（区别于单行 `Disabled`），禁用勾选同时保持展开与导航可用。 |
| `SearchPlaceholder` | `string` | `"Filter rows..."` | 内置搜索输入框的占位文本。 |
| `Selectable` | `bool` | `false` | 是否在表头及每行显示三态选择复选框。 |
| `ShowGuides` | `bool` | `true` | 是否绘制 1 px 层级缩进参考线并高亮活动分支。 |
| `ShowSearch` | `bool` | `false` | 是否在粘性表头上方显示内置搜索过滤栏。 |
| `SortDirection` | `TreeTableSortDirection?` | `null` | 受控模式下的当前排序方向。 |
| `SortKey` | `string?` | `null` | 受控模式下的当前排序列键。 |
| `Striped` | `bool` | `false` | 是否交替渲染基于 OKLCH 混合的柔和斑马纹。 |
| `ViewportHeight` | `double?` | `null` | 显式指定的滚动视口高度（px）；超过 `VirtualizationThreshold` 且为 null 时自动采用 `440 px`。 |
| `VirtualizationThreshold` | `int` | `40` | `ViewportHeight` 为 null 时自动激活虚拟化的可见行数阈值。 |
| `Virtualized` | `bool` | `true` | 是否启用视口行窗口化，使大型树仅实例化可见行。 |
| `Columns` | `IReadOnlyList<TreeTableColumn>` | `[]` | 列定义集合，支持排序、固定宽度、右对齐及子树聚合汇总。 |
| `DefaultExpandedIds` | `IReadOnlyCollection<string>?` | `null` | 非受控模式下初始展开的行 ID 集合。 |
| `ExpandedIds` | `IReadOnlyCollection<string>?` | `null` | 受控展开行 ID 集合；为 null 时由组件内部管理展开状态。 |
| `Rows` | `IReadOnlyList<TreeTableRow>` | `[]` | 根级层级行集合，支持嵌套 `Children`、`Icon`、`Badge`、`HasChildren` 与 `Disabled`。 |
| `SelectedIds` | `IReadOnlyCollection<string>?` | `null` | 受控已选行 ID 集合。 |
| `ExpandedIdsChanged` | `Action<IReadOnlyList<string>>?` | `null` | 行展开或收起时触发的回调。 |
| `FilterQueryChanged` | `Action<string>?` | `null` | 搜索关键字变化时触发的回调。 |
| `LoadChildrenAsync` | `Func<TreeTableRow, CancellationToken, Task<IReadOnlyList<TreeTableRow>>>?` | `null` | 展开 `HasChildren` 为 true 且尚未加载子行的节点时触发的异步加载委托。 |
| `OnReady` | `Action<TreeTable>?` | `null` | 挂载后回调一次，传入组件实例以便外部命令式调用或检查。 |
| `OnRowActivated` | `Action<TreeTableRow>?` | `null` | 点击行或按 `Enter` 激活行时触发。 |
| `SelectedIdsChanged` | `Action<IReadOnlyList<string>>?` | `null` | 选中集合变化时触发。 |
| `SortChanged` | `Action<string?, TreeTableSortDirection>?` | `null` | 点击可排序列头时触发。 |
| `Class` | `string?` | `null` | 合并到外层容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根渲染元素的未匹配属性字典。 |
| `ActiveBranchId` | `string?` | `null` | 只读属性，当前高亮垂直缩进参考线的分支 ID。 |
| `BuildCount` | `int` | `0` | 只读属性，`Build()` 累计执行次数，用于性能验证。 |
| `FocusedRowId` | `string?` | `null` | 只读属性，当前键盘聚焦的行 ID。 |
| `HasActiveAnimationTimer` | `bool` | `false` | 只读属性，指示排序 FLIP 或展开/收起手风琴动画是否处于活动状态。 |
| `IsVirtualized` | `bool` | `false` | 只读属性，指示当前渲染是否已激活视口虚拟化。 |
| `ProjectionCount` | `int` | `0` | 只读属性，树扁平化与排序投影累计执行次数。 |
| `RealizedFirstIndex` | `int` | `0` | 只读属性，当前视口窗口中第一个实例化行的索引。 |
| `RealizedLastIndex` | `int` | `0` | 只读属性，当前视口窗口中最后一个实例化行的索引。 |
| `RealizedRowCount` | `int` | `0` | 只读属性，最近一次构建中实际挂载的 DOM 行数。 |
| `TotalVisibleRowCount` | `int` | `0` | 只读属性，当前树状态下展平后的总可见行数。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整的排序 FLIP 滑移与展开/收起手风琴弹簧动效。 |
| `Reduced` | `1` | 减弱动效：保留快速淡入淡出，禁用高度与位移动画。 |
| `Off` | `2` | 禁用所有动画计时器，状态变更立即生效。 |

### `TreeTableAggregateKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 不启用自动子树汇总，显示行自身的单元格值。 |
| `Sum` | `1` | 将所有后代叶子节点的数值求和汇总至父行。 |
| `Avg` | `2` | 计算后代叶子节点的数值平均值汇总至父行。 |
| `Min` | `3` | 取后代叶子节点中的最小值汇总至父行。 |
| `Max` | `4` | 取后代叶子节点中的最大值汇总至父行。 |
| `Count` | `5` | 统计每个父节点包含的后代节点数量。 |
| `Custom` | `6` | 调用 `TreeTableColumn.AggregateReducer` 自定义父行汇总文本。 |

### `TreeTableColumn` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | 单元格字典键名及排序标识。 |
| `Header` | `string` | `—` | 表头显示名称。 |
| `AlignRight` | `bool` | `false` | 是否右对齐表头与单元格内容（适合金额、计数列）。 |
| `Sortable` | `bool` | `false` | 是否允许点击表头执行保层级兄弟节点排序。 |
| `Width` | `string?` | `null` | 可选固定 CSS 列宽（例如 `"96px"`）。 |
| `Aggregate` | `TreeTableAggregateKind` | `TreeTableAggregateKind.None` | 应用于父行单元格的子树汇总函数。 |
| `AggregateFormat` | `string?` | `null` | 汇总数值的可选格式化字符串。 |
| `AggregateReducer` | `Func<IReadOnlyList<TreeTableRow>, string>?` | `null` | 当 `Aggregate` 为 `Custom` 时调用的自定义归约器。 |

### `TreeTableDensity` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Regular` | `0` | 标准行几何尺寸（44 px 行高、40 px 表头、20 px 缩进）。 |
| `Compact` | `1` | 紧凑行几何尺寸（32 px 行高、32 px 表头、16 px 缩进）。 |

### `TreeTableRow` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 稳定唯一行标识，用于展开状态、选中追踪与 FLIP 动画。 |
| `Cells` | `IReadOnlyDictionary<string, string>` | `—` | 列键到单元格文本值的映射字典。 |
| `Children` | `IReadOnlyList<TreeTableRow>?` | `null` | 可选嵌套子行列表。 |
| `Icon` | `SvgDocument?` | `null` | 可选树形主列前置图标。 |
| `Badge` | `string?` | `null` | 可选树形主列尾部胶囊徽标。 |
| `Disabled` | `bool` | `false` | 禁用当前行的勾选切换与激活交互。 |
| `HasChildren` | `bool` | `false` | 标记该行支持在首次展开时通过 `LoadChildrenAsync` 异步加载子行。 |

### `TreeTableSortDirection` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 未排序；保持各父节点内原有的子行顺序。 |
| `Ascending` | `1` | 在每个分支内部按升序排列兄弟行。 |
| `Descending` | `2` | 在每个分支内部按降序排列兄弟行。 |

## 相关组件

- [数据表格](/arc/table)：带粘性表头、多选与 5,000+ 行虚拟化的扁平数据表格。
- [树视图](/arc/tree-view)：带文件类型着色、拖拽重排与上下文菜单的单列导航树。
- [筛选工具栏](/arc/filter-toolbar)：集筛选标签、两步菜单与搜索框于一体的工具栏。
- [数据网格](/arc/data-grid)：支持冻结列与行内编辑的电子表格式网格。

## 源码

- `src/AwA.Arc.Tables/Tables/TreeTable.cs`
- NuGet 包：`AwAUI.Arc`
