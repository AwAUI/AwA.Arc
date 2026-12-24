---
title: "透视表"
summary: "零反射的多维数据透视表控件，支持交互式字段区配置器、多层行/列小计与总计、Top N 排名筛选、单元格下钻明细以及支持取消和重试的异步远程 OLAP 数据源。"
---

<Demo name="Multi-dimension pivot table" />

## 何时使用

`PivotGrid` 通过强类型委托（`PivotField.Dimension<TRow>` / `PivotField.Measure<TRow>`）或字典行（`IDictionary<string, object?>`）在行（Rows）、列（Columns）、值（Values）和筛选（Filters）四个区域上完成多维聚合，全程不依赖运行时反射，100% 兼容 NativeAOT。用户可在顶部配置器（`ShowConfigurator`）中拖拽或步进调整字段所在区域、折叠/展开多层维度节点、应用 `TopN` 排名过滤、点击任意汇总单元格通过 `OnDrillDown` 下钻明细，或挂载 `IPivotRemoteSource` 对接服务端 OLAP 引擎。

- **营收、成本与毛利交叉分析**：将 `Region` → `Country` 放入行维度、`Quarter` 放入列维度，并搭配 `Sum`、`Average`、`Count`、`Min`、`Max` 或 `DistinctCount` 度量及 `NumberFormat` 数字格式。
- **自助式 BI 字段透视**：开启 `ShowConfigurator = true` 让业务人员自由在 `Unused`、`Rows`、`Columns`、`Values` 与 `Filters` 之间调换字段，或调用命令切换排序与聚合方式。
- **下钻明细审计**：响应 `OnDrillDown` 获取任意明细格、小计或总计背后的原始事实行（`PivotDrillDownArgs.MatchingRows`），在抽屉或表格中联动展示。
- **异步远程 OLAP 查询**：接入 `IPivotRemoteSource` 后，组件自动发起异步 `PivotRemoteRequest`、在连续改动条件时取消过期请求，并提供内置加载态与错误重试横幅。

## 何时不用

- **开箱即用的自助透视分析工作台区块**：需要带预设数据集与完整页面外壳的复合区块时，请使用[透视分析构造器](/arc/pivot-builder)。
- **扁平明细记录浏览、列排序与行编辑**：不需要交叉维度聚合时，请使用[数据表格](/arc/data-grid)。
- **已有固定父子汇总数据的树形报表**：请使用[树形表格](/arc/tree-table)。

## 用法

安装 `AwAUI.Arc.Planning`，并在应用启动时注册一次 Arc 主题令牌与规划套件样式：

```bash
dotnet add package AwAUI.Arc.Planning
```

```csharp
ArcTheme.Register();
AwA.Arc.Planning.ArcPlanningControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc.Planning

<PivotGrid Fields="@_fields"
           Rows="@_sales"
           ShowConfigurator="true"
           OnDrillDown="@HandleDrillDown"
           OnFieldsChange="@HandleFieldsChange" />

@code {
    sealed record SaleRow(string Region, string Country, string Quarter, double Revenue);

    readonly SaleRow[] _sales =
    [
        new("Americas", "US", "Q1", 120_000),
        new("Americas", "US", "Q2", 155_000),
        new("EMEA", "UK", "Q1", 95_000),
        new("APAC", "Japan", "Q1", 68_000),
    ];

    readonly PivotField[] _fields =
    [
        PivotField.Dimension<SaleRow>("region", "大区", r => r.Region, PivotZone.Rows),
        PivotField.Dimension<SaleRow>("country", "国家", r => r.Country, PivotZone.Rows),
        PivotField.Dimension<SaleRow>("quarter", "季度", r => r.Quarter, PivotZone.Columns),
        PivotField.Measure<SaleRow>("revenue", "营收", r => r.Revenue, PivotAggregate.Sum, "N0"),
    ];

    void HandleDrillDown(PivotDrillDownArgs args) { }
    void HandleFieldsChange(IReadOnlyList<PivotField> updated) { }
}
```

### C# 代码用法

```csharp
using AwA.Arc.Planning;

var pivot = new PivotGrid
{
    Fields = fields,
    Rows = salesRows,
    TopN = new PivotTopNFilter("country", "revenue", Count: 5, Ascending: false),
    ShowConfigurator = true,
    OnDrillDown = args =>
    {
        Console.WriteLine($"[{string.Join(" / ", args.RowPath)}] x [{string.Join(" / ", args.ColumnPath)}] = {args.Value}（共 {args.MatchingRows.Count} 条明细）");
    },
};
```

## 结构与状态

`PivotGrid` 在 `arc-pivot-grid` 根容器中由上方的字段区域配置器与下方的透视矩阵表组成：

1. **字段区配置器（`ShowConfigurator`）**：展示 `Unused`、`Rows`、`Columns`、`Values` 和 `Filters` 五个拖放区（`[data-slot="arc-pivot-zone"]`）。每个字段胶囊（`[data-slot="arc-pivot-field-chip"]`）既支持指针拖拽，也带有无障碍 `→` 按钮顺次流转区域；`Values` 区内的度量胶囊还会附加当前聚合函数名称。
2. **透视矩阵（`role="grid"`）**：呈现带折叠/展开按钮（`+`/`−`）的多级列表头、按深度缩进（`10 + Depth * 14` px）的行表头、小计行/列、高亮着色的总计行/列（`bg-accent-subtle`），以及采用等宽数字排版的可点击下钻单元格按钮（`role="gridcell"`）。

### 交互状态

- **加载中（`IsLoading`）**：使用 `RemoteSource` 发起异步查询时显示居中的加载提示（`[data-slot="arc-pivot-loading"]`，`role="status"`）`"Loading pivot data..."`；快速连续调整字段或筛选条件时会自动取消尚未返回的旧请求。
- **错误状态（`ErrorMessage`）**：远程查询失败（非主动取消）时显示内联 `role="alert"` 错误横幅（`[data-slot="arc-pivot-error"]`），并附带绑定 `RefreshRemoteAsync()` 的 **Retry** 按钮（`[data-slot="arc-pivot-retry"]`）。
- **维度路径折叠**：点击行或列节点的折叠按钮会隐藏下属子成员，同时保留父节点小计数值。

### 组合与通用外壳属性

所有 AwA.Arc 控件均支持 AwAUI 的通用组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

`PivotGrid` 与 `AwAUI.Arc.Planning` 引用的语义令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-danger`、`--arc-danger-subtle`、`--arc-focus-ring`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`

## 动效

- 工具栏按钮、字段胶囊与下钻单元格遵循 `ArcThemeManager.MotionLevel`，在 **Reduced** 与 **Off** 模式下由 `arc-planning.css` 关闭 CSS 过渡。
- 矩阵结果、加载提示与错误横幅在 `PivotResult` 返回后直接切换。

## 无障碍与键盘

- **语义角色**：外层容器暴露 `role="region"`（`aria-label` 取自 `AriaLabel`），矩阵容器暴露 `role="grid"` 配合 `role="row"` 与 `role="gridcell"` 按钮，加载状态暴露 `role="status"`，远程错误暴露 `role="alert"`。
- **实时播报**：字段区域切换、远程数据加载完成与远程错误提示均通过 `[data-slot="arc-planning-announcer"]`（`role="status"`、`aria-live="polite"`）播报。
- **无障碍标签**：区域流转按钮带有 `"Move {Label} to next zone"` 的 `aria-label`，行/列折叠按钮带有 `"Expand {Label}"` / `"Collapse {Label}"` 的 `aria-label`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在配置器字段流转按钮、行/列折叠按钮以及透视矩阵 `gridcell` 单元格之间移动焦点。 |
| `Enter` / `Space` | 将字段移动到下一区域、折叠/展开行或列子树、在聚焦单元格上触发 `OnDrillDown`，或激活错误横幅中的 **Retry** 按钮。 |

## 响应式与性能说明

- **响应式**：配置器五个区域框采用弹性换行布局（`min-w-[120px] flex-1 flex-wrap`），矩阵表格包裹在 `overflow-x-auto` 容器内且数值列保持 `min-w-[92px]` 最小宽度，确保窄屏下横向滚动而不折断数字。
- **性能**：`PivotField.Dimension<TRow>` 与 `PivotField.Measure<TRow>` 绑定编译期强类型委托读取属性，零运行时反射；`PlanningJsonContext` 支持 `PivotConfigurationSnapshot` 的 AOT 安全序列化；远程请求通过递增序列号与 `CancellationTokenSource` 丢弃过期响应。

## API 参考

`PivotGrid` 的公开属性、只读状态与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Fields` | `IReadOnlyList<PivotField>?` | `null` | 分配到 `Rows`、`Columns`、`Values`、`Filters` 或 `Unused` 区域的维度与度量字段列表。 |
| `Rows` | `IReadOnlyList<object>?` | `null` | 本地零反射聚合使用的强类型记录或 `IDictionary<string, object?>` 行集合。 |
| `TopN` | `PivotTopNFilter?` | `null` | 可选的按度量指标排名的 Top N / Bottom N 筛选条件。 |
| `RemoteSource` | `IPivotRemoteSource?` | `null` | 可选异步远程 OLAP 数据源，支持取消、加载态与重试。 |
| `ShowConfigurator` | `bool` | `true` | 是否在透视表上方显示交互式五区字段配置器。 |
| `AriaLabel` | `string` | `"Pivot grid"` | 暴露在根 `region` 上的无障碍名称。 |
| `OnDrillDown` | `Action<PivotDrillDownArgs>?` | `null` | 点击数据、小计或总计单元格时触发（本地模式下填充 `MatchingRows`）。 |
| `OnFieldsChange` | `Action<IReadOnlyList<PivotField>>?` | `null` | 字段移动区域、切换排序方向或循环切换聚合方式时触发。 |
| `OnTopNChange` | `Action<PivotTopNFilter?>?` | `null` | 调用 `SetTopN()` 更新或清除 Top N 筛选时触发。 |
| `CurrentResult` | `PivotResult?` | `—` | 只读：最近一次计算或远程返回的 `PivotResult` 矩阵结果。 |
| `IsLoading` | `bool` | `false` | 只读：指示 `RemoteSource` 异步查询是否正在进行。 |
| `ErrorMessage` | `string?` | `null` | 只读：最近一次失败的远程查询错误信息。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的附加 Tailwind / Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配属性并透传到渲染的根元素。 |

## 配套类型

### `PivotAggregate` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Sum` | `0` | 对匹配行中的数值求和。 |
| `Average` | `1` | 计算非空数值的算术平均值。 |
| `Count` | `2` | 统计落入当前单元格切片的源数据行数。 |
| `Min` | `3` | 取当前单元格切片中的最小数值。 |
| `Max` | `4` | 取当前单元格切片中的最大数值。 |
| `DistinctCount` | `5` | 统计当前单元格切片中格式化后的不重复值个数。 |

### `PivotZone` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Unused` | `0` | 暂存字段区，不参与当前透视分组或计算。 |
| `Rows` | `1` | 沿垂直行轴进行分组与层级嵌套。 |
| `Columns` | `2` | 沿水平列轴进行分组与层级嵌套。 |
| `Values` | `3` | 作为数值度量列在每个交叉单元格中聚合计算。 |
| `Filters` | `4` | 根据 `IncludedMembers` 或 `MinValue` / `MaxValue` 过滤源数据，不生成轴表头。 |

### `PivotSortDirection` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 保持维度成员在源数据中的首次出现顺序。 |
| `Ascending` | `1` | 按字母或数值升序排列维度成员（`A–Z`）。 |
| `Descending` | `2` | 按字母或数值降序排列维度成员（`Z–A`）。 |

### `PivotField` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | 字段键名（当 `Getter` 为 `null` 时也用于字典键查找）。 |
| `Label` | `string` | `—` | 显示在配置器胶囊与度量表头中的标签名称。 |
| `Zone` | `PivotZone` | `PivotZone.Unused` | 字段所属区域（`Unused`、`Rows`、`Columns`、`Values`、`Filters`）。 |
| `Aggregate` | `PivotAggregate` | `PivotAggregate.Sum` | 处于 `PivotZone.Values` 时采用的聚合函数。 |
| `NumberFormat` | `string?` | `null` | 标准 .NET 数字格式字符串（如 `"N0"`、`"C2"`）。 |
| `Getter` | `Func<object, object?>?` | `null` | 零反射原始值读取委托。 |
| `NumericGetter` | `Func<object, double?>?` | `null` | 供度量聚合使用的强类型数值读取委托。 |
| `SortDirection` | `PivotSortDirection` | `PivotSortDirection.None` | 维度成员表头的排序方向。 |
| `IncludedMembers` | `IReadOnlySet<string>?` | `null` | 过滤保留的维度成员白名单集合。 |
| `MinValue` | `double?` | `null` | 数值字段过滤的可选下限（含）。 |
| `MaxValue` | `double?` | `null` | 数值字段过滤的可选上限（含）。 |

### `PivotTopNFilter` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DimensionKey` | `string` | `—` | 参与排名筛选的维度字段 `Key`。 |
| `MeasureKey` | `string` | `—` | 作为排名依据的度量字段 `Key`。 |
| `Count` | `int` | `—` | 保留的排名成员数量。 |
| `Ascending` | `bool` | `false` | `false` 保留最大值前 N 名（Top N）；`true` 保留最小值前 N 名（Bottom N）。 |

### `PivotAxisNode` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `PathKey` | `string` | `—` | 用于跟踪折叠状态的规范化路径键值。 |
| `Label` | `string` | `—` | 当前成员、小计或总计节点的显示文本。 |
| `Path` | `IReadOnlyList<string>` | `—` | 从根到当前节点的维度路径片段列表。 |
| `Depth` | `int` | `—` | 轴层级中从零开始的缩进深度。 |
| `IsSubtotal` | `bool` | `—` | 是否为父级小计节点。 |
| `IsGrandTotal` | `bool` | `—` | 是否为全局总计节点。 |
| `HasChildren` | `bool` | `—` | 该节点是否包含下级子成员。 |
| `IsCollapsed` | `bool` | `—` | 该节点的子成员当前是否处于折叠状态。 |

### `PivotResult` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Rows` | `IReadOnlyList<PivotAxisNode>` | `—` | 包含小计与总计在内的有序行轴节点列表。 |
| `Columns` | `IReadOnlyList<PivotAxisNode>` | `—` | 包含小计与总计在内的有序列轴节点列表。 |
| `MeasureFields` | `IReadOnlyList<PivotField>` | `—` | 当前位于 `PivotZone.Values` 的度量字段列表。 |
| `Values` | `double?[,]` | `—` | 原始聚合数值二维数组，按 `[rowIndex, colIndex * measureCount + measureIndex]` 索引。 |
| `FormattedValues` | `string?[,]` | `—` | 与 `Values` 同维度的格式化显示文本二维数组。 |
| `FilteredRowCount` | `int` | `—` | 经过筛选器与 Top N 过滤后剩余的源数据行数。 |
| `TotalRowCount` | `int` | `—` | 过滤前的源数据总行数。 |

### `PivotDrillDownArgs` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `RowPath` | `IReadOnlyList<string>` | `—` | 被点击行的维度路径（总计行为空列表 `[]`）。 |
| `ColumnPath` | `IReadOnlyList<string>` | `—` | 被点击列的维度路径（总计列为空列表 `[]`）。 |
| `MeasureKey` | `string` | `—` | 度量字段键名（未配置 `Values` 度量时为 `"__count__"`）。 |
| `Value` | `double?` | `—` | 被点击单元格的原始聚合数值。 |
| `MatchingRows` | `IReadOnlyList<object>` | `—` | 构成该单元格结果的底层源数据行集合（远程模式下为空）。 |

## 相关组件

- [Pivot builder](/arc/pivot-builder)：内置示例数据集与分析工具栏的自助透视构建区块。
- [Data grid](/arc/data-grid)：面向明细记录浏览、排序与行内编辑的高性能数据表格。
- [Tree table](/arc/tree-table)：展示预汇总父子层级数据的树形表格。
- [Dashboard host](/arc/dashboard-host)：支持全局筛选总线的可拖拽仪表盘宿主容器。

## 源码

- `src/AwA.Arc.Planning/Pivot/PivotGrid.cs`
- `src/AwA.Arc.Planning/Pivot/PivotModels.cs`
- `src/AwA.Arc.Planning/Pivot/PivotEngine.cs`
- NuGet 包：`AwAUI.Arc.Planning`
