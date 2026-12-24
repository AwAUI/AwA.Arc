---
title: "蜂群图"
summary: "确定性无重叠散点分布图，支持线性与对数刻度、按属性分组行、弹簧流动过渡与水平拖选刷选。"
---

<Demo name="Customer accounts distribution" />

## 何时使用

`Beeswarm` 用于展示数值分布的真实形态，而不会把个体记录掩盖在直方图柱体或箱线汇总背后。每条记录都准确落在横轴对应数值上，并围绕所在行的中轴线对称紧密排布、互不重叠。聚簇、多峰空隙与离群值一目了然，每个圆点都可直接悬停、键盘聚焦、点击或范围刷选。

- **客户与账户组合分析**：按月经常性收入（对数刻度）、活跃席位或健康度绘制 30 至 400 个账户，随时切换 `Metric` 观察视角，让每个圆点沿可打断弹簧平滑流向新坐标。
- **跨群体对比延迟、耗时或评分分布**：通过 `GroupBy` 与 `GroupOrder` 将蜂群拆分为多个水平分组行（如地区、套餐或环境），在共享横轴上直观对比各组中位数与离散度。
- **交互式范围刷选**：在绘图区水平拖动刷选一段数值区间，在摘要栏实时查看选中数量与中位数，并联动过滤下游数据。
- **服务端点或 SLA 离群点排查**：将 `BeeswarmScale.Log` 与 `BeeswarmItem.Size` 组合，使圆点面积映射请求量级，并配合垂直 `ReferenceValue` 目标参考线标出阈值。

## 何时不用

- **数千条极高密度记录**：当圆点半径缩至 `MinDotRadius` 且各行仍然饱和时，单点检视会失去清晰度；请改用 [区间直方图滑块（Range histogram slider）](/arc/range-histogram-slider) 或 [柱状图（Bar chart）](/arc/bar-chart)。
- **连续时间序列趋势**：请使用 [折线图（Line chart）](/arc/line-chart) 或 [流图（Streamgraph）](/arc/streamgraph)。
- **两个连续数值变量的相关性**：蜂群图的纵坐标仅用于防重叠排布，不代表第二个数值维度。
- **整体与部分层级占比**：请使用 [环形图（Donut chart）](/arc/donut-chart)、[旭日图（Sunburst）](/arc/sunburst-chart) 或 [矩形树图（Treemap）](/arc/treemap)。
- **需要精确查阅、排序与编辑多列字段**：可将 `Beeswarm` 与 [数据网格（Data grid）](/arc/data-grid) 搭配使用，或在以表格单元格为主时直接使用 `Data grid`。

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

<Beeswarm Label="Customer accounts distribution"
          PlotHeight="300"
          Categories="@_categories"
          Metrics="@_metrics"
          MetricKey="@_activeMetric"
          GroupBy="@_activeGroup"
          GroupOrder="@_groupOrder"
          Items="@_accounts"
          ShowReferenceLine="true"
          ShowMedian="true"
          IsLegendVisible="true"
          OnBrushChanged="@HandleBrushChanged"
          OnItemInvokedDetail="@HandleDotInvoked" />
```

### 命令式 C# 用法

```csharp
var chart = new Beeswarm
{
    Label = "Customer accounts distribution",
    PlotHeight = 300,
    Categories =
    [
        new BeeswarmCategory("enterprise", "Enterprise"),
        new BeeswarmCategory("growth", "Growth"),
        new BeeswarmCategory("starter", "Starter"),
    ],
    Metrics =
    [
        new BeeswarmMetric("mrr", "Monthly recurring revenue", BeeswarmScale.Log, v => $"${v:N0}"),
        new BeeswarmMetric("seats", "Active seats", BeeswarmScale.Linear, v => $"{v:N0} seats"),
    ],
    MetricKey = "mrr",
    GroupBy = "region",
    ReferenceValue = 5_000,
    ReferenceLabel = "Target",
    Items = accounts,
    OnBrushChanged = (range, items) => UpdateFilteredCohort(range, items),
};
```

## 示例

### 分组队列与目标参考线

通过 `GroupBy` 与 `GroupOrder` 将蜂群拆分为有序的水平分组行，同时用 `ReferenceValue` 与 `ReferenceLabel` 在所有分组上锚定一条垂直虚线目标参考线，并展示每组的中位数刻度。

<Demo name="Grouped cohorts & target reference line" />

### 面积编码与对数延迟异常值

将 `BeeswarmScale.Log` 与 `BeeswarmItem.Size` 结合使用，让圆点面积按负载体量等比例缩放，同时在跨越多个数量级的横轴上依然保持零重叠。

<Demo name="Area size encoding & logarithmic latency outliers" />

## 结构与状态

### 结构

1. **实时摘要行（`IsSummaryVisible`）**：静止时显示可见条目数与中位数；激活刷选后显示选中数量、区间范围、占比以及可点击的 `Clear` 清除胶囊。可通过 `Summarize` 自定义文本。
2. **无重叠圆点行**：每个可见条目位于精确横坐标并围绕行中轴线对称排布，按分类顺序取 `Series1..4` 配色（除非在 `BeeswarmCategory.Color` 中显式指定）。行内拥挤时，圆点半径会自动从 `DotRadius`（`5 px`）向 `MinDotRadius`（`1.4 px`）缩放。
3. **垂直参考线（`ShowReferenceLine`）**：贯穿所有行的虚线参考线——默认标注可见条目的中位数，或通过 `ReferenceValue` 与 `ReferenceLabel` 指定固定参考线。
4. **范围刷选遮罩**：在绘图区水平拖动生成的着色区间选区，左右两侧带有可拖动调整宽度的手柄（`BrushHandleWidth`）。
5. **横轴与刻度**：支持线性（`BeeswarmScale.Linear`）和以 10 为底的对数刻度（`BeeswarmScale.Log`），依次使用当前指标的 `TickFormatter` 或图表的 `TickFormatter` / `ValueFormatter` 格式化。
6. **交互式分类图例（`IsLegendVisible` / `ShowLegend`）**：位于横轴下方的分类切换胶囊，悬停或聚焦时临时隔离该分类（`IsolateCategory`），点击时隐藏或恢复该分类（`ToggleCategory`）。

### 多指标视角、刷选与命令式控制

- 为每个 `BeeswarmItem` 设置稳定的 `Id`、按指标键索引的 `Values` 字典，以及按 `GroupBy` 键索引的 `Groups` 字典。切换 `Metric` / `MetricKey` 或 `GroupBy` 时，所有匹配的圆点都会沿各自弹簧流动到新位置，并因横轴单位变化而自动清除当前刷选。
- 可通过 `Brush`（或 `BrushStart` / `BrushEnd`）受控管理刷选区间，或命令式调用 `SetBrush(range)` 与 `ClearBrush()`。随时可读取 `BrushedItems`、`ActiveBrush`、`CurrentPlacement`、`Summary`、`ActiveIndex`、`IsolatedCategory` 与 `IsSpringAnimating`。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根容器，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。所有事件均为标准 C# 委托回调（`Action`、`Action<T>`）。

### 设计令牌

该组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

### 最佳实践

- 为每条 `BeeswarmItem` 分配稳定的 `Id`，这样切换 `Metric`、`GroupBy` 或 `HiddenCategories` 时现有圆点才能平滑飞向新位置而非生硬重排。
- 当正数数据跨越多个数量级（如 MRR 或长尾延迟）时，优先使用 `BeeswarmScale.Log`。
- 将 `GroupBy` 分组基数控制在 2–6 行以内，并通过 `GroupOrder` 保持稳定的业务排序。
- 设置语义清晰的 `Label`（例如 `"Customer accounts distribution"`）以便辅助技术播报。

## 动效

- 首次进入视口以及每次切换 `Metric`、`GroupBy` 或 `HiddenCategories` 时，圆点在 `0.16 s` 自左向右波次中沿可打断弹簧（`s_flowSpring`，`0.44 s`）流向新坐标，被隐藏的点则原地缩小消失。
- 浮动提示框沿 `ArcMotionPresets.Snappy` 在圆点间平滑滑行跟随。
- 所有矢量、排版、刷选、提示框与弹簧动画均由 AwAUI 的 `UIClock` 驱动并直接绘制在 `DrawingSurface` 上，通过 `InvalidatePaint` 刷新，每帧零 DOM 重建。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放波次弹簧，**Reduced** 立即落位并保留短淡入，**Off** 立即更新。

## 无障碍与键盘

- **语义角色**：绘图区使用 `role="group"`，以 `Label`（或 `Title`）作为 `aria-label`，并通过 `aria-live="polite"` 播报激活圆点与摘要计数。
- **交互图例**：每个分类开关按钮都带有 `aria-pressed` 并支持键盘切换；刷选时会淡退未选中圆点并绘制清晰边界手柄，不单纯依赖颜色区分选区。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` | 聚焦绘图区当前/最小值圆点，随后依次移经各个分类图例开关。 |
| `ArrowLeft` / `ArrowRight` | 按横轴数值升序移至上一个或下一个圆点。 |
| `ArrowUp` / `ArrowDown` | 移至相邻行中横坐标最接近的圆点（未分组时上下寻找临近点）。 |
| `Shift` + `ArrowLeft` / `ArrowRight` / `Home` / `End` | 从锚点圆点创建或扩展水平范围刷选。 |
| `Home` / `End` | 跳转至最小值或最大值可见圆点。 |
| `Enter` 或 `Space` | 激活当前圆点（触发 `OnItemInvoked` / `OnItemInvokedDetail`），或切换聚焦的图例分类。 |
| `Escape` | 清除当前高亮圆点与任何激活的水平范围刷选。 |

## API 参考

`Beeswarm` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AxisHeight` | `float` | `28` | 绘图区下方为横轴与刻度标签预留的像素高度。 |
| `Brush` | `BeeswarmRange?` | `null` | 受控水平刷选区间（使用当前指标单位）；`null` 表示未受控或已清除。 |
| `BrushEnd` | `double?` | `null` | 受控刷选区间的上界（当前指标单位）。 |
| `BrushHandleWidth` | `float` | `6` | 刷选区左右调整手柄的视觉宽度（像素）。 |
| `BrushStart` | `double?` | `null` | 受控刷选区间的下界（当前指标单位）。 |
| `Description` | `string?` | `null` | 渲染在 `Title` 下方的可选卡片副标题。 |
| `DotGap` | `float` | `1.5` | 相邻圆点之间的最小像素间隙。 |
| `DotRadius` | `float` | `5` | 圆点最大像素半径；行内密集时自动缩窄以适配行高。 |
| `EmptyLabel` | `string` | `"Nothing to show"` | 无可见条目或所有分类均被隐藏时显示的提示文案。 |
| `GroupBy` | `string?` | `null` | 用于将蜂群拆分为水平分组行的 `BeeswarmItem.Groups` 属性键。 |
| `HeaderGap` | `float` | `10` | 摘要行与绘图区之间、横轴与图例之间的像素间距。 |
| `Height` | `float` | `240` | 绘图区高度（像素，未显式设置 `PlotHeight` 时的兼容别名）。 |
| `HitRadius` | `float` | `24` | 指针拾取最近圆点的最大像素半径。 |
| `IsLegendVisible` | `bool` | `true` | `ShowLegend` 的官方 Arc 别名。 |
| `IsSummaryVisible` | `bool` | `true` | 是否在绘图区上方显示实时摘要读数。 |
| `Label` | `string?` | `null` | 面向辅助技术的图表名称（如 `"Customer accounts distribution"`）。 |
| `Metric` | `BeeswarmMetric?` | `null` | 横轴当前激活的指标定义。 |
| `MetricKey` | `string?` | `null` | 从 `Metrics` 中按字符串键选择指标（设置时优先于 `Metric`）。 |
| `MinDotRadius` | `float` | `1.4` | 排布高密度点群时的最小圆点像素半径。 |
| `PlotHeight` | `double?` | `240` | 所有行共享的绘图区逻辑像素高度。 |
| `ReferenceLabel` | `string?` | `null` | 垂直参考线的可选标题（默认显示 `"Median"` 或 `"Ref"`）。 |
| `ReferenceValue` | `double?` | `null` | 垂直参考线的显式数值（当前指标单位）；为 `null` 时使用可见项中位数。 |
| `RowGap` | `float` | `12` | 分组行之间的垂直像素间距。 |
| `Scale` | `BeeswarmScale` | `Linear` | 当前指标未指定刻度时的回退横轴刻度（`Linear` 或 `Log`）。 |
| `ShowLegend` | `bool` | `true` | 是否在横轴下方显示交互式分类图例开关。 |
| `ShowMedian` | `bool` | `true` | 是否显示总体中位数参考线及分组模式下的每行中位数刻度。 |
| `ShowReferenceLine` | `bool` | `true` | 是否绘制贯穿绘图区的垂直虚线参考线。 |
| `Title` | `string?` | `null` | 显示在图表上方的可选卡片标题。 |
| `TooltipGap` | `float` | `12` | 激活圆点与其浮动提示框之间的像素间距。 |
| `Unit` | `string` | `""` | 未提供指标专属格式化器时追加的单位后缀。 |
| `Width` | `float` | `520` | 显式图表像素宽度；未设置时自动铺满容器宽度。 |
| `Categories` | `IReadOnlyList<BeeswarmCategory>?` | `null` | 控制图例顺序与 `Series1..4` 圆点配色的分类定义。 |
| `GroupOrder` | `IDictionary<string, IReadOnlyList<string>>?` | `null` | 每个 `GroupBy` 属性的优先行排序；未列出值按出现顺序追加。 |
| `HiddenCategories` | `IReadOnlyList<string>?` | `null` | 受控的已隐藏分类键列表。 |
| `Items` | `IReadOnlyList<BeeswarmItem>` | `[]` | 绘制为无重叠圆点的数据项；稳定的 `Id` 支持跨指标/分组弹簧流动。 |
| `Metrics` | `IReadOnlyList<BeeswarmMetric>?` | `null` | 横轴可切换的指标定义列表，各自可配置 `Linear`/`Log` 刻度与格式化器。 |
| `FormatValue` | `Func<double, string>?` | `null` | `ValueFormatter` 的兼容别名。 |
| `OnActiveItemChanged` | `Action<BeeswarmItemEventArgs>?` | `null` | 悬停或键盘聚焦的圆点变化或清除时触发。 |
| `OnBrushChanged` | `Action<BeeswarmRange?, IReadOnlyList<BeeswarmItem>>?` | `null` | 创建、调整、平移或清除水平刷选区间时实时触发。 |
| `OnHiddenCategoriesChanged` | `Action<IReadOnlyList<string>>?` | `null` | 通过图例或 `ToggleCategory` 隐藏或恢复分类时触发。 |
| `OnItemInvoked` | `Action<BeeswarmItem?>?` | `null` | 点击、按 `Enter` 或 `Space` 激活圆点时触发（单参数回调）。 |
| `OnItemInvokedDetail` | `Action<BeeswarmItemEventArgs>?` | `null` | 激活圆点时触发并携带完整元数据（`Item`、`Value`、`Category`、`Row`）。 |
| `Summarize` | `Func<IReadOnlyList<BeeswarmItem>, bool, string>?` | `null` | 自定义绘图区上方实时摘要行的格式化委托。 |
| `TickFormatter` | `Func<double, string>?` | `null` | 当前指标未定义刻度格式化器时使用的回退横轴刻度格式化委托。 |
| `ValueFormatter` | `Func<double, string>?` | `null` | 当前指标未定义值格式化器时使用的回退数值格式化委托。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的额外未匹配属性。 |
| `ActiveBrush` | `BeeswarmRange?` | `null` | 只读的当前刷选区间（当前指标单位），未刷选时为 `null`。 |
| `ActiveIndex` | `int` | `-1` | 只读的当前悬停或聚焦圆点在升序排列中的索引（无则为 `-1`）。 |
| `BrushedItems` | `IReadOnlyList<BeeswarmItem>` | `[]` | 只读的当前被刷选条目列表（按值升序）。 |
| `CurrentPlacement` | `BeeswarmPlacement?` | `null` | 只读的确定性布局计算快照（首次布局前为 `null`）。 |
| `IsSpringAnimating` | `bool` | `false` | 只读标志，指示圆点或提示框弹簧是否正在运行。 |
| `IsolatedCategory` | `string?` | `null` | 只读的当前通过图例悬停或聚焦隔离的分类键。 |
| `Summary` | `string` | `""` | 显示在绘图区上方并暴露给辅助技术的只读实时摘要文本。 |

## 配套类型

### `BeeswarmCategory` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | 与 `BeeswarmItem.Category` 匹配的分类标识符。 |
| `Label` | `string` | `—` | 图例、提示框与辅助播报中显示的分类名称。 |
| `Color` | `Color?` | `null` | 覆盖默认 `Series1..4` 调色板的可选显式颜色。 |

### `BeeswarmDotPlacement` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `StableKey` | `string` | `—` | 用于跨指标和分组弹簧追踪圆点身份的唯一键。 |
| `Item` | `BeeswarmItem` | `—` | 该圆点对应的源 `BeeswarmItem`。 |
| `Value` | `double` | `0` | 绘制在横轴上的解析数值。 |
| `X` | `float` | `0` | 计算得到的逻辑像素横坐标中心。 |
| `Y` | `float` | `0` | 计算得到的逻辑像素纵坐标中心。 |
| `OffsetY` | `float` | `0` | 相对所在行中轴线的对称垂直排布偏移量。 |
| `Radius` | `float` | `0` | 经拥挤自适应后的有效圆点逻辑像素半径。 |
| `CategoryIndex` | `int` | `0` | 该圆点解析后的分类/调色板索引。 |
| `RowIndex` | `int` | `0` | 所属分组行的零基索引（未分组时为 `0`）。 |
| `OrderIndex` | `int` | `0` | 按横轴数值升序排列后的零基序号。 |

### `BeeswarmItem` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 稳定唯一标识，使指标、分组或数据变更时圆点沿弹簧平滑过渡。 |
| `Label` | `string` | `—` | 显示在提示框并播报给辅助技术的条目名称。 |
| `Category` | `string` | `—` | 匹配 `BeeswarmCategory.Key` 的分类键。 |
| `Value` | `double` | `0` | 未指定 `Metric` 或 `Values` 中缺少对应键时使用的直接数值。 |
| `Size` | `double?` | `null` | 可选的正数值，用于按面积编码圆点大小并保持零重叠。 |
| `Group` | `string?` | `null` | `GroupBy` 为 `null` 时使用的直接行分组名称。 |
| `Values` | `IDictionary<string, double>` | `{}` | 按 `BeeswarmMetric.Key` 索引的多指标数值字典。 |
| `Groups` | `IDictionary<string, string>` | `{}` | 按 `GroupBy` 属性键索引的分组标签字典。 |

### `BeeswarmItemEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Item` | `BeeswarmItem?` | `null` | 激活或触发的数据项（清除选择时为 `null`）。 |
| `Value` | `double` | `0` | 当前指标下解析得到的数值。 |
| `Category` | `string?` | `null` | 激活项所属分类键。 |
| `Row` | `string?` | `null` | 分组模式下的所在行标签，未分组时为 `null`。 |

### `BeeswarmMetric` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | 与 `BeeswarmItem.Values` 和 `MetricKey` 匹配的唯一指标键。 |
| `Label` | `string` | `—` | 提示框与指标选择器中展示的名称。 |
| `Scale` | `BeeswarmScale` | `Linear` | 横轴刻度类型（`Linear` 或 `Log`）。 |
| `Unit` | `string?` | `null` | 未提供 `ValueFormatter` 时使用的可选单位后缀。 |
| `ValueFormatter` | `Func<double, string>?` | `null` | 用于提示框、摘要和无障碍读数的数值格式化委托。 |
| `TickFormatter` | `Func<double, string>?` | `null` | 可选横轴刻度标签格式化委托；未提供时回退至 `ValueFormatter` 或紧凑数字。 |

### `BeeswarmPlacement` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Dots` | `BeeswarmDotPlacement[]` | `[]` | 按横轴升序排列的无碰撞圆点布局结果。 |
| `Rows` | `BeeswarmRowPlacement[]` | `[]` | 计算得到的水平行带与各行统计信息。 |
| `Categories` | `BeeswarmCategory[]` | `[]` | 按图例顺序排列的分类配置。 |
| `ResolvedCategories` | `BeeswarmResolvedCategory[]` | `[]` | 包含计数、隐藏状态与调色板索引的解析分类。 |
| `Ticks` | `BeeswarmTick[]` | `[]` | 计算得到的横轴刻度位置与数值。 |
| `Scale` | `BeeswarmScale` | `Linear` | 本次布局实际使用的刻度类型。 |
| `DomainMin` | `double` | `0` | 横轴绘制的最小数值域下界。 |
| `DomainMax` | `double` | `0` | 横轴绘制的最大数值域上界。 |
| `LogMin` | `double` | `0` | `Scale` 为 `Log` 时的以 10 为底对数下界。 |
| `LogMax` | `double` | `0` | `Scale` 为 `Log` 时的以 10 为底对数上界。 |
| `PlotLeft` | `float` | `0` | 绘图区左边界像素坐标。 |
| `PlotRight` | `float` | `0` | 绘图区右边界像素坐标。 |
| `PlotTop` | `float` | `0` | 绘图区上边界像素坐标。 |
| `PlotBottom` | `float` | `0` | 绘图区下边界像素坐标。 |
| `RowLabelWidth` | `float` | `0` | 为行标签预留的左侧宽度（紧凑标题模式下为 `0`）。 |
| `CompactRowHeaders` | `bool` | `false` | 宽度低于 `420 px` 且行标签置于每行上方时为 `true`。 |
| `BaseRadius` | `float` | `5` | 适配最密集行后的基准圆点半径。 |
| `EffectiveGap` | `float` | `1.5` | 实际生效的点间间隙（逻辑像素）。 |
| `HasSizeEncoding` | `bool` | `false` | 至少有一个可见项提供了 `BeeswarmItem.Size` 时为 `true`。 |
| `Stats` | `BeeswarmStats` | `default` | 全部可见圆点的汇总统计结果。 |

### `BeeswarmRange` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Start` | `double` | `0` | 刷选区间下界（当前指标单位）。 |
| `End` | `double` | `0` | 刷选区间上界（当前指标单位）。 |
| `Span` | `double` | `0` | 刷选区间跨度（`End - Start`）。 |

### `BeeswarmResolvedCategory` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | 分类唯一标识键。 |
| `Label` | `string` | `—` | 图例胶囊上显示的分类名称。 |
| `FixedColor` | `Color?` | `null` | `BeeswarmCategory` 上指定的显式覆盖颜色。 |
| `PaletteIndex` | `int` | `0` | 调色板槽位索引（`0..3` 对应 `Series1..4`）。 |
| `TotalCount` | `int` | `0` | 属于该分类的条目总数。 |
| `VisibleCount` | `int` | `0` | 该分类当前可见条目数。 |
| `IsHidden` | `bool` | `false` | 在 `HiddenCategories` 中被关闭时为 `true`。 |

### `BeeswarmRowPlacement` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 分组行带的显示名称。 |
| `Index` | `int` | `0` | 零基行带索引。 |
| `Top` | `float` | `0` | 行带顶部像素坐标。 |
| `Bottom` | `float` | `0` | 行带底部像素坐标。 |
| `CenterY` | `float` | `0` | 圆点围绕排布的垂直中心线坐标。 |
| `Count` | `int` | `0` | 该行内可见圆点数量。 |
| `Median` | `double` | `0` | 该行内圆点的指标中位数。 |
| `Key` | `string` | `—` | 该行对应的原始分组属性值。 |
| `Mean` | `double` | `0` | 该行内圆点的指标算术平均值。 |
| `DotIndices` | `int[]` | `[]` | 属于该行的圆点在 `BeeswarmPlacement.Dots` 中的索引数组。 |

### `BeeswarmScale` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Linear` | `0` | 与原始指标数值成正比的线性刻度。 |
| `Log` | `1` | 适用于跨越多个数量级正数的以 10 为底对数刻度。 |

### `BeeswarmStats` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Count` | `int` | `0` | 可见条目总数。 |
| `Sum` | `double` | `0` | 可见条目数值总和。 |
| `Mean` | `double` | `0` | 可见条目算术平均值。 |
| `Median` | `double` | `0` | 可见条目中位数。 |
| `Min` | `double` | `0` | 可见条目最小值。 |
| `Max` | `double` | `0` | 可见条目最大值。 |

### `BeeswarmTick` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | 当前指标单位下的刻度数值。 |
| `X` | `float` | `0` | 刻度线的水平像素位置。 |

## 相关组件

- [区间直方图滑块（Range histogram slider）](/arc/range-histogram-slider)：用聚合柱状直方图筛选大样本数值分布。
- [山脊图（Ridgeline）](/arc/ridgeline)：按群体堆叠的平滑密度曲线对比。
- [弦图（Chord diagram）](/arc/chord-diagram)：环形呈现封闭分组集合之间的双向流量矩阵。
- [数据网格（Data grid）](/arc/data-grid)：虚拟化电子表格，用于精确查阅、筛选与排序完整属性列。

## 源码

- `src/AwA.Arc.AdvancedCharts/Beeswarm.cs`
- NuGet 包：`AwAUI.Arc.AdvancedCharts`
