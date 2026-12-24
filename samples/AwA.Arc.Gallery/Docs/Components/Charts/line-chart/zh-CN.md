---
title: "折线图"
summary: "支持单调三次曲线/折线/阶梯线、图例交互聚光、虚线对比与范围弹簧形变的多系列折线图。"
---

<Demo name="Signups over time" />

## 何时使用

`LineChart` 沿有序分类或时间点绘制 1 至 4 条连续指标曲线，支持悬停与键盘滑查每个时间点的精确数值。当切换 7 天、30 天与 90 天等范围时，只要保持每条 `LineSeries.Key` 稳定，所有曲线就会在共享的 241 点网格上重采样并从当前形态平滑形变过渡，同时 Y 轴刻度随新值域通过弹簧自适应缩放。

- **带时间窗口切换的注册数或营收趋势**：将 `"This period"` 主曲线与虚线 `"Previous"` 对比曲线（`IsDashed = true`）同框对比，直接看出本期相对于上期的涨跌幅度。
- **延迟或错误率波动监控**：使用 `ChartCurve.Linear` 与 `Unit="ms"`，使尖峰保持真实高度而不被平滑曲线削峰。
- **SLA 目标线与配置阶跃变化**：结合 `ChartCurve.Step` 阶梯线与固定的 `YMinimum` / `YMaximum` 边界，准确表达在下次变更前持续保持不变的水平状态。
- **多渠道走势对比与图例筛选**：悬停任意图例胶囊即可聚光高亮对应曲线并淡化其余系列，点击胶囊可将该系列平滑压平至基线并重算 Y 轴刻度。

## 何时不用

- **紧邻单个数字的紧凑趋势**：KPI 卡片或表格单元格内的无轴趋势请使用[迷你趋势图](/arc/sparkline)。
- **离散分类或无顺序的时段对比**：请使用[柱状图](/arc/bar-chart)，避免在无关类别间暗示连续插值关系。
- **高频实时追加的流式遥测**：请使用[实时流图](/arc/realtime-stream)。
- **需要概览缩略条缩放的长历史数据**：点数达数百上千且需框选窗口时，请使用[刷选图表](/arc/brush-chart)。
- **关注各成分之和随时间流逝的占比变化**：请使用[河流图](/arc/streamgraph)。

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

<LineChart Label="注册趋势"
           Unit="users"
           CategoryLabel="Date"
           Curve="ChartCurve.Smooth"
           Labels="@_labels"
           Series="@_series"
           HiddenSeries="@_hidden.Value"
           OnHiddenSeriesChanged="@(keys => _hidden.Value = keys)" />

@code {
    readonly (string[] Labels, LineSeries[] Series) _data = LineChartDemo.BuildSignupsData(30);
    string[] _labels => _data.Labels;
    LineSeries[] _series => _data.Series;
    readonly State<IReadOnlyList<string>> _hidden = new(Array.Empty<string>());
}
```

### C# 代码用法

```csharp
var chart = new LineChart
{
    Label = "API 可用性",
    Curve = ChartCurve.Step,
    YMinimum = 98.5,
    YMaximum = 100.0,
    ShowDots = true,
    Labels = ["v1.0", "v1.2", "v1.4", "v2.0", "v2.4", "v3.0"],
    Series =
    [
        new LineSeries("Uptime %", [99.1, 99.1, 99.4, 99.6, 99.85, 99.95]) { Key = "uptime" },
        new LineSeries("SLA Target", [99.5, 99.5, 99.5, 99.5, 99.5, 99.5]) { Key = "sla", IsDashed = true, HasArea = false },
    ],
    TickFormatter = v => $"{v:0.0}%",
};
```

## 示例

### 多系列对比与图例聚光

悬停或聚焦任意图例胶囊即可聚光高亮对应曲线并淡化其余系列，全程零 DOM 重建；点击胶囊可将对应曲线平滑折叠至基线并自适应重算坐标轴。

<Demo name="Multi-series comparison & legend spotlight" />

### 曲线模式与固定值域

在 Fritsch–Carlson 单调三次曲线 `Smooth`（永不过冲极值）、锐利折线 `Linear` 与水平转垂直阶梯线 `Step` 之间切换，配合显式 `YMinimum` / `YMaximum` 与静态节点圆点 `ShowDots`。

<Demo name="Curve modes & fixed domain" />

## 结构与状态

`LineChart` 基于保留式 `DrawingSurface` 完成全部绘制，动画期间零 DOM 重建：

1. **图例栏**（`ShowLegend`）：位于绘图区上方的交互式系列开关胶囊，支持悬停聚光（`HighlightedSeriesKey`）与点击隐藏/恢复（`HiddenSeries` / `OnHiddenSeriesChanged`）。
2. **绘图区与曲线**（`Height` / `PlotHeight` 默认 220 px，`Curve`）：绘制 `Smooth`、`Linear` 或 `Step` 路径（实线 2 px，`IsDashed` 对比线为 1.75 px `4 5` 虚线），以及可选垂直渐变面积填充（`ShowArea` / `HasArea`）。
3. **数值轴与网格线**（`ShowYAxis`、`ShowGrid`、`YMinimum`、`YMaximum`）：右侧 48 px 边距刻度槽，支持自定义 `TickFormatter`（默认 `1.2K` / `3.4M` 紧凑格式）。
4. **分类轴**（`ShowXAxis`）：绘图区下方 26 px 高的右锚定无重叠日期/分类标签行。
5. **十字准线、数据点与提示卡**（`ShowDots`、`ShowTooltip`）：活动索引处的竖向准线、带发光外环的数据点以及沿弹簧跟随的多系列悬浮提示卡。
6. **加载与空状态**（`IsLoading`、`EmptyLabel`）：加载新数据时使现有线条柔和呼吸淡化（空数据时渲染呼吸骨架占位），无数据时居中显示 `EmptyLabel`。

### 组合与通用外壳属性

所有 AwA.Arc 控件均支持 AwAUI 的通用组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **首次进入**：`AnimateReveal = true` 时，曲线与面积填充在 840 ms 内从左至右像画笔一样逐渐绘出。
- **范围切换**：各系列在共享的 241 点网格上重新采样并从当前形态平滑形变，网格线与坐标轴刻度同步通过弹簧过渡。
- **准线与加载呼吸**：十字准线与悬浮提示卡沿弹簧在索引间平滑移动；`IsLoading = true` 时启用柔和呼吸脉动，离开视口时自动暂停。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放绘入、形变与弹簧动画；**Reduced** 跳过位移绘制与加载脉动；**Off** 立即跳转。所有计时由 `UIClock` 驱动。

## 无障碍与键盘

- 绘图区宿主暴露包含方向键操作提示的 `aria-label`（键盘聚焦时 `ActiveIndex` 默认落在最新数据点），每次移动同步更新 `Announcement`。
- 图例开关胶囊暴露 `aria-pressed` 指示显示/隐藏状态，装饰性色块标记 `aria-hidden="true"`，确保同时通过名称与线型而非单纯颜色区分系列。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在图例开关胶囊与绘图区之间切换焦点（进入绘图区默认聚焦最新数据点）。 |
| `ArrowLeft` / `ArrowDown` | 向左移动到上一个数据点。 |
| `ArrowRight` / `ArrowUp` | 向右移动到下一个数据点。 |
| `PageUp` / `PageDown` | 向前或向后跳跃约六分之一的数据点跨度。 |
| `Home` / `End` | 跳至第一个或最后一个数据点。 |
| `Enter` / `Space` | 在图例胶囊上切换该系列的显示或隐藏状态。 |
| `Escape` | 释放当前十字准线并隐藏悬浮提示卡。 |

## 响应式与性能说明

- **响应式**：保持 `Width = 0` 即可自适应父容器宽度；右锚定的分类轴标签会在不同屏宽下自动抽稀避让。
- **性能**：241 点重采样与矢量路径构建均在预分配缓冲区上执行，在 `DrawingSurface.PaintSurface` 内一次完成绘制，确保 60 fps 流畅滑查与形变且零 DOM 重建。

## API 参考

`LineChart` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AnimateReveal` | `bool` | `true` | 在 `Full` 动效模式下，挂载时播放 840 ms 从左到右画笔绘出动画。 |
| `CategoryLabel` | `string` | `"Date"` | 用于无障碍播报的可选分类轴名词。 |
| `Curve` | `ChartCurve` | `Smooth` | 插值曲线模式：`Smooth`（单调三次）、`Linear`（直线）或 `Step`（阶梯）。 |
| `Description` | `string?` | `null` | 显示在 `Title` 下方的可选副标题。 |
| `EmptyLabel` | `string` | `"No data for this range"` | 图表无数据时显示的提示文案。 |
| `Height` | `float` | `220` | 绘图区高度（逻辑像素）。 |
| `IsLoading` | `bool` | `false` | 数据加载时使现有曲线淡化呼吸（无数据时显示呼吸骨架）。 |
| `Label` | `string?` | `null` | 无障碍图表名称（默认回退至 `Title` 或 `"Line chart"`）。 |
| `PlotHeight` | `float` | `220` | `Height` 的别名属性。 |
| `ShowArea` | `bool` | `true` | 是否在实线系列下方绘制垂直渐变面积填充（`IsDashed` 系列默认不绘制）。 |
| `ShowDots` | `bool` | `false` | 除悬停圆点外，是否在静止状态下也绘制数据顶点小圆点。 |
| `ShowFrame` | `bool?` | `null` | 设置 `Title` 或 `Description` 时默认包裹边框卡片；设为 `false` 强制无边框嵌入。 |
| `ShowGrid` | `bool` | `true` | 是否绘制与整洁刻度对齐的像素级水平网格线。 |
| `ShowLegend` | `bool` | `true` | 是否在绘图区上方显示交互式系列图例开关胶囊。 |
| `ShowTooltip` | `bool` | `true` | 悬停或聚焦时是否显示弹簧滑移的多系列提示卡。 |
| `ShowXAxis` | `bool` | `true` | 是否在绘图区下方显示右锚定无碰撞分类标签行。 |
| `ShowYAxis` | `bool` | `true` | 是否在右侧 48 px 边距槽内显示紧凑数值刻度。 |
| `Title` | `string?` | `null` | 显示在图例与绘图区上方的可选主标题。 |
| `Unit` | `string?` | `null` | 附加在提示行与无障碍播报中的计量单位（如 `"users"`、`"ms"`）。 |
| `Width` | `float` | `0 (auto)` | 可选固定宽度（逻辑像素）；`0` 表示自适应容器宽度。 |
| `YMaximum` | `double?` | `null` | 固定 Y 轴上限（默认取数据之上的下一个整洁刻度）。 |
| `YMinimum` | `double?` | `null` | 固定 Y 轴下限（默认为 0，含负值时取数据最小值）。 |
| `HiddenSeries` | `IReadOnlyList<string>?` | `null` | 可选受控隐藏系列键列表。 |
| `Labels` | `IReadOnlyList<string>?` | `null` | 与各数据点索引对齐的分类或日期标签列表。 |
| `Series` | `IReadOnlyList<LineSeries>` | `[]` | 命名数值系列列表（含 `Name`、`Values` 及可选 `Color`、`Key`、`IsDashed`、`HasArea`）。 |
| `FormatValue` | `Func<double, string>?` | `null` | 悬浮提示框数值与屏幕阅读器播报的自定义格式化委托。 |
| `OnActiveIndexChanged` | `Action<int?>?` | `null` | 指针或键盘滑查切换当前活动索引时触发（释放时传入 `null`）。 |
| `OnHiddenSeriesChanged` | `Action<IReadOnlyList<string>>?` | `null` | 图例切换导致隐藏系列集合变化时触发。 |
| `TickFormatter` | `Func<double, string>?` | `null` | 数值轴刻度标签自定义格式化委托（默认使用 `1.2K` / `3.4M` 紧凑格式）。 |
| `Class` | `string?` | `null` | 合并到组件根节点的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |
| `ActiveIndex` | `int?` | `—` | 只读属性，返回当前滑查的活动点索引（静止时为 null）。 |
| `Announcement` | `string` | `—` | 只读属性，返回包含当前标签与各可见系列数值的无障碍状态文本。 |
| `HighlightedSeriesKey` | `string?` | `—` | 只读属性，返回当前因悬停或聚焦图例胶囊而被聚光高亮的系列键。 |
| `IsMotionRunning` | `bool` | `—` | 只读属性，指示入场绘出、形变或准线弹簧是否仍在运动。 |

## 配套类型

### `ChartCurve`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Smooth` | `0` | 不会超出数据极值的 Fritsch–Carlson 单调三次平滑曲线（默认）。 |
| `Linear` | `1` | 直接连接相邻观测点的折线段。 |
| `Step` | `2` | 保持当前值直至下一个索引的水平转垂直阶梯线。 |

### `LineSeries`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 显示在图例与悬浮提示卡中的系列名称。 |
| `Values` | `IReadOnlyList<double>` | `—` | 与 `Labels` 对齐的数值序列。 |
| `Color` | `Color?` | `—` | 可选显式描边/填充颜色，覆盖主题调色板。 |
| `Key` | `string?` | `—` | 跨范围切换时保持曲线身份的稳定键（默认回退为 `Name`）。 |
| `IsDashed` | `bool` | `—` | 是否以 `1.75 px` `4 5` 虚线对比样式绘制并默认省略面积填充。 |
| `HasArea` | `bool?` | `—` | 覆盖该系列是否绘制垂直渐变面积填充（`null` 跟随 `ShowArea`）。 |

## 相关组件

- [迷你趋势图](/arc/sparkline)：适合 KPI 卡片与表格行内的无坐标轴紧凑趋势线。
- [刷选图表](/arc/brush-chart)：带概览缩略条与事件标注的高密度长序列缩放图表。
- [实时流图](/arc/realtime-stream)：适合高频实时追加监控指标的流式折线图。
- [柱状图](/arc/bar-chart)：在共享基线上比较离散时段或类别数值。
- [河流图](/arc/streamgraph)：沿共享时间轴展示各构成层的流动堆叠变化。

## 源码

- `src/AwA.Arc.Charts/Charts/LineChart.cs`
- NuGet 包：`AwAUI.Arc`
