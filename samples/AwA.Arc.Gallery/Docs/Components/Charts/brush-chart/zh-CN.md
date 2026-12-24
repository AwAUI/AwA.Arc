---
title: "刷选图表"
summary: "带概览缩略条的焦距+全景时间序列图表，支持拖拽刷选窗口、事件标注、像素分桶抽稀与弹簧缩放。"
---

<Demo name="Daily active users with density crossfade" />

## 何时使用

`BrushChart` 将高细节主绘图区与底部的全景概览条组合在一起，让读者在不丢失全局历史上下文的前提下，对数百至上万个带时间戳的数据点进行平移、手柄调窗、滚轮缩放或快速预设切换。在高密度单系列数据且开启 `EnableDensitySmoothing = true` 时，缩放到全局视角会自动将原始折线交叉淡化为 7 点移动平均线与高低范围带；放大局部后则还原每个尖峰与 `ChartAnnotation` 事件标记。

- **SaaS 后台的每日活跃用户回顾**：浏览整年会话走势，将刷选窗口收窄到产品发布或调价前后的几周，同时在底部概览条中保持全年位置可见。
- **故障复盘时间线**：绘制数月内 P99、P95、P50 接口延迟，并用 `ChartAnnotation` 标注容灾切换与缓存上线节点，将因果关系对齐查看。
- **高频遥测监控浏览**：以 60 fps 流畅缩放 10,000+ 个五分钟级 CPU 或吞吐量采样点，像素分桶极值抽稀会完整保留每一次突发毛刺。
- **账单页面的计量用量探索**：通过顶部 `Presets`（如 `14D`、`30D`、`90D`、`All`）快速切换周期，并监听 `OnRangeChanged` 同步更新汇总数据。

## 何时不用

- **几周以内的短序列或含负值的曲线**：无需概览缩放条且需要显式 `YMinimum`/`YMaximum` 或虚线对比时，请使用[折线图](/arc/line-chart)。
- **KPI 卡片或表格单元格内的轻量趋势**：请使用[迷你趋势图](/arc/sparkline)。
- **随时间变化的构成堆叠层**：需要展示各分量之和随时间流逝的占比变化时，请使用[河流图](/arc/streamgraph)。
- **离散时段的数值对比**：按周或按月对比柱高时，请使用[柱状图](/arc/bar-chart)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册一次主题令牌与图表控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcChartsControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc

<BrushChart Title="每日活跃用户"
            Unit="users"
            PlotHeight="240"
            OverviewHeight="52"
            Series="@_series"
            Annotations="@_annotations"
            Presets="@_presets"
            Range="@_range.Value"
            OnRangeChanged="@(r => _range.Value = r)" />

@code {
    readonly (BrushSeries[] Series, ChartAnnotation[] Annotations) _data = BrushChartDemo.BuildDailyActiveUsersData();
    BrushSeries[] _series => _data.Series;
    ChartAnnotation[] _annotations => _data.Annotations;
    readonly BrushTimePreset[] _presets = [BrushTimePreset.Days(14), BrushTimePreset.Days(30), BrushTimePreset.Days(90), BrushTimePreset.All()];
    readonly State<ChartTimeRange?> _range = new(null);
}
```

### C# 代码用法

```csharp
var chart = new BrushChart
{
    Title = "API 延迟分位数",
    Unit = "ms",
    CurveMode = BrushCurveMode.Smooth,
    EnableDensitySmoothing = false,
    Series = latencySeries,
    Annotations = annotations,
    Presets = [BrushTimePreset.Days(14), BrushTimePreset.Days(30), BrushTimePreset.All()],
    OnRangeChanged = range => Console.WriteLine($"{range.Start:yyyy-MM-dd} -> {range.End:yyyy-MM-dd}"),
};
```

## 示例

### 多系列延迟分位数与曲线模式

同时对比多个关联 `BrushSeries`，支持 Fritsch–Carlson 单调三次贝塞尔平滑曲线（`BrushCurveMode.Smooth`）或锐利折线段（`BrushCurveMode.Linear`），配合弹簧自适应 Y 轴整洁刻度与多行聚焦提示卡。

<Demo name="Multi-series latency percentiles & curve modes" />

### 10,000 点遥测数据与像素分桶抽稀

像素分桶（min/max）抽稀算法将实际绘制顶点控制在绘图区宽度的 2 倍以内，同时完整保留每一次峰值冲高与谷值下探——窗口拖拽、手柄缩放和指针锚定滚轮缩放全程保持 60 fps 且零 DOM 重建。

<Demo name="10,000-point telemetry with pixel-bucket decimation" />

## 结构与状态

`BrushChart` 将主聚焦图与概览缩略条均绘制在保留式 `DrawingSurface` 画布上：

1. **头部、预设与重置**（`Title`、`Presets`、`ShowResetButton`）：展示可选标题与描述、快速 `BrushTimePreset` 范围按钮，以及在 `IsZoomed` 为 true 时显示的 **Reset** 按钮。
2. **主聚焦绘图区**（`Height` / `PlotHeight` 默认 240 px）：绘制曲线（`Smooth` 或 `Linear`）及垂直渐变面积填充（`ShowArea`）；在密集单系列缩远视角下平滑切换为 7 点均线与高低包络带。
3. **数值轴与网格线**（`ShowGrid`、`TickFormatter`）：右侧 44 px 边距刻度槽，上限刻度随当前可见窗口最高点通过弹簧平滑伸缩。
4. **日期轴与事件标注**（`Annotations`）：自适应日期刻度（天、周、月、年）以及防冲突的竖线事件标注，悬停或滑查时显示事件详情。
5. **概览缩略条与刷选手柄**（`ShowOverview`、`OverviewHeight` 默认 52 px）：渲染完整历史序列、窗口外暗化遮罩、可拖拽窗口以及左右调节抓手（受 `MinSpan` 最小跨度约束，默认 7 天或 4%）。

### 手势与直接操作

- 拖动概览窗口中间区域可平移时间窗口；拖动左右抓手可调整跨度（受 `MinSpan` 保护）。
- 在空白轨道拖动可框选新窗口，点击空白轨道可将当前窗口居中对齐到点击位置，双击画布或点击 **Reset** 恢复全范围。
- 在任意画布上滚动鼠标滚轮（`EnableWheelZoom = true`）即可以指针位置为锚点缩放；按住 `Shift+滚轮` 或横向滚动可平移窗口。

### 组合与通用外壳属性

所有 AwA.Arc 控件均支持 AwAUI 的通用组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **指针与拖拽**：所有动效等级下，拖拽窗口或手柄均与指针保持 1:1 实时跟随。
- **预设、`Range` 与重置**：通过代码赋值 `Range` 或点击预设按钮时，刷选窗口与数值轴上限通过解析物理弹簧平滑滑动过渡。
- **十字准线与密度交叉淡化**：滑查时十字准线与悬浮提示框沿弹簧跟手移动，7 点均线与包络带随缩放密度平滑交叉淡化。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放入场揭示（`AnimateReveal`）、窗口弹簧与坐标轴弹簧；**Reduced** 与 **Off** 在保留 1:1 指针拖拽的同时立即跳转窗口与坐标轴范围。所有计时由 `UIClock` 驱动。

## 无障碍与键盘

- 主绘图区与概览条均暴露各自的 `aria-label` 描述与实时滑查/窗口文本（`Announcement`、`WindowText`、`Summary`）。
- `Annotations` 在提示框和屏幕阅读器播报中均带有文字标签与说明，确保事件不依赖颜色单独传递。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在头部预设/重置按钮、主聚焦绘图区与概览刷选条之间切换焦点。 |
| `ArrowLeft` / `ArrowRight` | 在主绘图区：向前或向后移动十字准线一个数据点。在概览条：平移窗口 10%（按住 `Shift` 平移 50%）。 |
| `ArrowUp` / `ArrowDown` | 在概览条：向前或向后平移窗口。 |
| `+` / `-` | 在概览条：围绕中心放大或缩小刷选窗口。 |
| `PageUp` / `PageDown` | 在主绘图区：按可见点数的约 1/8 跨度跳转；在概览条：平移半个窗口宽度。 |
| `Home` / `End` | 在主绘图区：跳至当前可见首点或末点；在概览条：将窗口移至全序列起点或终点。 |
| `Escape` / `0` | 在主绘图区：清除十字准线。在概览条：将刷选窗口重置为完整时间范围。 |

## 响应式与性能说明

- **响应式**：保持 `Width = 0` 即可自适应容器宽度；日期轴刻度随当前窗口跨度与宽度在天、周、月、年之间自动切换。
- **性能**：`Series` 在数据变更时仅排序与建索引一次，概览路径按宽度缓存；像素分桶 min/max 抽稀将主图渲染顶点数严格限制在绘图区宽度的 2 倍以内，确保上万点数据滑查流畅且零 DOM 重建。

## API 参考

`BrushChart` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AnimateReveal` | `bool` | `false` | 在 `Full` 动效模式下，首次挂载时播放从左到右裁剪揭示动画。 |
| `CurveMode` | `BrushCurveMode` | `Smooth` | Fritsch–Carlson 单调三次曲线（`Smooth`）或直线段（`Linear`）。 |
| `Description` | `string?` | `null` | 显示在 `Title` 下方的可选副标题。 |
| `EmptyLabel` | `string` | `"No data yet"` | 数据点少于 2 个时显示的空状态提示文本。 |
| `EnableDensitySmoothing` | `bool` | `true` | 在高密度单系列缩远视角下交叉淡化出 7 点移动平均线与高低区间带。 |
| `EnableWheelZoom` | `bool` | `true` | 是否启用指针锚定的鼠标滚轮缩放以及 `Shift+滚轮` / 横向滚动平移。 |
| `Height` | `float` | `240` | 主聚焦绘图区高度（逻辑像素）。 |
| `InitialEndFraction` | `double` | `1` | 当 `Range` 为 null 时，挂载初始窗口的归一化终点（`0..1`）。 |
| `InitialStartFraction` | `double` | `0` | 当 `Range` 为 null 时，挂载初始窗口的归一化起点（`0..1`）。 |
| `Label` | `string?` | `null` | 面向辅助技术的图表名称（默认回退至 `Title` 或 `"Brush chart"`）。 |
| `MinSpan` | `TimeSpan?` | `Auto (7d / 4%)` | 手柄调整、滚轮缩放或键盘缩窄时允许的最小窗口跨度。 |
| `OverviewHeight` | `float` | `52` | 底部概览缩略条高度（逻辑像素）。 |
| `PlotHeight` | `float` | `240` | `Height` 的别名属性。 |
| `Range` | `ChartTimeRange?` | `null` | 可选受控可见时间范围；变化时窗口通过弹簧平滑滑动。 |
| `ShowArea` | `bool` | `true` | 是否在曲线下方绘制垂直渐变面积填充。 |
| `ShowFrame` | `bool?` | `null` | 控制是否渲染外层卡片边框与阴影（默认 `true`）。 |
| `ShowGrid` | `bool` | `true` | 是否在绘图区后方绘制 Y 轴水平网格线。 |
| `ShowLegend` | `bool?` | `null` | 是否在主绘图区上方显示紧凑系列图例（多系列时默认 `true`）。 |
| `ShowOverview` | `bool` | `true` | 是否在日期轴下方显示可交互的概览刷选条。 |
| `ShowResetButton` | `bool` | `true` | 是否在图表头部显示 `Reset` 缩放重置按钮。 |
| `Title` | `string?` | `null` | 显示在图表上方的主标题。 |
| `Unit` | `string?` | `null` | 附加在提示数值与屏幕阅读器播报后的计量单位。 |
| `Width` | `float` | `0` | 可选固定宽度（逻辑像素）；`0` 表示自适应容器宽度。 |
| `Annotations` | `IReadOnlyList<ChartAnnotation>?` | `null` | 垂直事件标注列表，含防冲突内联标签与悬浮详情卡片。 |
| `Presets` | `IReadOnlyList<BrushTimePreset>?` | `null` | 头部可选快捷时间预设按钮列表（如 `14D`、`30D`、`90D`、`All`）。 |
| `Series` | `IReadOnlyList<BrushSeries>` | `[]` | 同时渲染在主图与概览条中的一个或多个带时间戳数值序列。 |
| `DateFormatter` | `Func<DateTimeOffset, string>?` | `null` | 可选提示框与播报日期格式化委托（默认 `"ddd, MMM d, yyyy"`）。 |
| `OnActiveIndexChanged` | `Action<int?>?` | `null` | 指针或键盘滑查改变当前数据点索引时触发。 |
| `OnRangeChanged` | `Action<ChartTimeRange>?` | `null` | 通过拖拽、手柄、滚轮、预设、重置或键盘改变可见窗口时触发。 |
| `TickFormatter` | `Func<double, string>?` | `null` | 可选 Y 轴数值刻度格式化委托（默认使用 `1.2K` 等紧凑格式）。 |
| `ValueFormatter` | `Func<double, string>?` | `null` | 可选提示框数值格式化委托。 |
| `Class` | `string?` | `null` | 合并到组件根节点的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |
| `ActiveIndex` | `int?` | `—` | 只读属性，返回当前十字准线所在数据点索引（静止时为 null）。 |
| `Announcement` | `string` | `—` | 只读属性，返回当前滑查数据点与事件标注的无障碍播报文本。 |
| `CurrentRange` | `ChartTimeRange` | `—` | 只读属性，返回主绘图区当前解析出的可见 `ChartTimeRange`。 |
| `IsEmptySeries` | `bool` | `—` | 只读属性，指示所有系列中有效有限点数是否少于 2 个。 |
| `IsMotionRunning` | `bool` | `—` | 只读属性，指示窗口、坐标轴或提示框弹簧是否仍在运动。 |
| `IsZoomed` | `bool` | `—` | 只读属性，指示当前可见范围是否窄于完整序列跨度。 |
| `Summary` | `string` | `—` | 只读属性，返回包含图表名称与可见区间信息的无障碍摘要句子。 |
| `VisibleRange` | `ChartTimeRange` | `—` | 只读属性，`CurrentRange` 的可见范围别名。 |
| `WindowText` | `string` | `—` | 只读属性，返回当前刷选窗口的起止日期跨度格式化文本。 |

## 配套类型

### `BrushCurveMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Smooth` | `0` | 不会超出局部极值的 Fritsch–Carlson 单调三次贝塞尔平滑曲线。 |
| `Linear` | `1` | 直接连接相邻观测点的折线段。 |

### `BrushPoint`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Date` | `DateTimeOffset` | `—` | 观测点对应的时间戳。 |
| `Value` | `double` | `—` | 该时间戳上的观测数值。 |

### `BrushSeries`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 显示在图例与多系列提示框中的系列名称。 |
| `Points` | `IReadOnlyList<BrushPoint>` | `—` | 同时绘制在主图与概览条中的时间戳序列点集。 |
| `Color` | `Color?` | `—` | 可选显式系列颜色，覆盖主题调色板。 |

### `BrushTimePreset`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 预设按钮显示文本（如 `"30D"`、`"All"`）。 |
| `Span` | `TimeSpan?` | `—` | 从序列末点回溯的时间跨度（用于固定时长预设）。 |
| `StartFraction` | `double?` | `—` | 按比例定义预设时的可选归一化起点（`0..1`）。 |
| `EndFraction` | `double?` | `—` | 按比例定义预设时的可选归一化终点（`0..1`）。 |

### `ChartAnnotation`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Date` | `DateTimeOffset` | `—` | 垂直事件标记所处的时间戳。 |
| `Label` | `string` | `—` | 空间允许时直接绘制在标记旁的简短事件名称。 |
| `Description` | `string?` | `—` | 显示在提示框与屏幕阅读器播报中的可选详细说明。 |

### `ChartTimeRange`（结构体）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Start` | `DateTimeOffset` | `—` | 当前可见刷选窗口的起始时间戳（含）。 |
| `End` | `DateTimeOffset` | `—` | 当前可见刷选窗口的结束时间戳（含）。 |
| `Span` | `TimeSpan` | `—` | 计算得出的 `End - Start` 窗口时长。 |

## 相关组件

- [折线图](/arc/line-chart)：适合无需概览刷选条的较短时间序列与多系列对比。
- [迷你趋势图](/arc/sparkline)：适合 KPI 卡片与表格行内的紧凑无轴趋势线。
- [河流图](/arc/streamgraph)：展示总量内部各成分随时间变化的流动堆叠。
- [柱状图](/arc/bar-chart)：在共享基线上比较离散时段或类别数值。

## 源码

- `src/AwA.Arc.Charts/Charts/BrushChart.cs`
- NuGet 包：`AwAUI.Arc`
