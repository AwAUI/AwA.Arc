---
title: "迷你趋势图"
summary: "紧凑内联矢量趋势图，支持单调三次/直线/阶梯曲线、渐变面积填充、参考目标线与交互式滑查。"
---

<Demo name="Interactive KPI sparklines" />

## 何时使用

`Sparkline` 将无坐标轴的紧凑趋势曲线与可选的 KPI 标题区（`Label`、`Value`、`Change`）结合在一起，仅占用一个指标单元格或卡片区块的体积即可回答“指标近期走势如何”，让读者无需跳转完整图表即可判断涨跌斜率、极值与 SLA 目标线。

- **高管概览中的营收、流失与队列卡片**：将 `$48.2K` 与 `+4.1%` 搭配 `Tone = ChartTone.Success`（流失率用 `Danger`、积压队列用 `Warning`），在第一时间同时传递趋势形态与业务好坏。
- **带参考目标线的 SLA 延迟监控**：无需标题头，直接叠加 `ReferenceValue` + `ReferenceLabel`（如 `"SLA 180 ms"`）、`ShowMinMax = true` 极值标记与 `ShowTooltip = true` 悬浮气泡。
- **高密度服务监控表与自选列表**：在多行表格中关闭 `IsInteractive = false` 与 `ShowArea = false`，移除冗余 Tab 焦点与指针开销，同时保持预缓存 `VectorPath` 曲线绘制。
- **卡片内历史点回溯**：悬停或使用方向键沿线滑动，即可让 `Value` 与 `Change` 平滑滚动切换为历史点的数值和 `PointLabels` 日期。

## 何时不用

- **需要并排对比离散时段数值**：请使用带数值轴基线的[柱状图](/arc/bar-chart)。
- **仅展示当前数字与涨跌幅而无历史序列**：请使用[指标卡片](/arc/metric-card)或[动画计数器](/arc/animated-counter)。
- **需要坐标轴、图例开关与多系列叠加**：请使用[折线图](/arc/line-chart)。
- **需要拖拽窗口缩放的数千点长历史序列**：请使用[刷选图表](/arc/brush-chart)。
- **衡量单一读数在固定配额或范围中的位置**：请使用[仪表盘](/arc/gauge)。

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

<Sparkline Label="Revenue"
           Value="$48.2K"
           Change="+4.1%"
           Tone="ChartTone.Success"
           Curve="ChartCurve.Smooth"
           Values="@_values"
           PointLabels="@_labels"
           FormatValue="@(v => $"${v:0.0}K")"
           Width="0"
           Height="52"
           AnimateOnMount="true" />

@code {
    readonly (string[] Labels, double[] Values) _series = SparklineDemo.BuildSeries(14, 42.0, 9.5, seed: 101, drift: 0.45);
    string[] _labels => _series.Labels;
    double[] _values => _series.Values;
}
```

### C# 代码用法

```csharp
var sparkline = new Sparkline
{
    Values = latencyMs,
    PointLabels = hours,
    Tone = ChartTone.Warning,
    ReferenceValue = 180.0,
    ReferenceLabel = "SLA 180 ms",
    ShowMinMax = true,
    ShowTooltip = true,
    FormatValue = v => $"{v:0} ms",
    Width = 0f,
    Height = 56f,
};
```

## 示例

### 参考目标线、极值点与悬浮气泡

将虚线 `ReferenceValue` 参考阈值与 `ShowMinMax` 极值高亮、内联 `ShowTooltip` 悬浮读数胶囊组合，适合无标题栏的 SLA 或延迟监控卡片。

<Demo name="Reference target, extrema & tooltip pill" />

### 高密度表格趋势列

在密集表格或监控列表中将 `IsInteractive` 设为 `false`，移除焦点停靠点与指针事件开销，同时保留缓存的 `VectorPath` 渲染与零空闲计时器。

<Demo name="Dense table sparklines" />

## 结构与状态

`Sparkline` 基于保留式 `DrawingSurface` 与缓存 `VectorPath` 路径绘制，动画期间零 DOM 重建：

1. **标题与附注区**（`Label`、`Value`、`Change`）：左侧显示指标名称，右侧显示静止主数值 `Value` 与语义色调附注 `Change`。滑查时，主数值与附注平滑滚动为当前点格式化值及 `PointLabels` 日期标签。
2. **趋势曲线与面积填充**（`Curve`、`StrokeWidth` 默认 2.5 px、`ShowArea`）：绘制 `Smooth`、`Linear` 或 `Step` 曲线，配合 9% 垂直渐变填充与 1 px 底部基线（`ShowBaseline`）。
3. **参考线与极值标记**（`ReferenceValue`、`ReferenceLabel`、`ShowMinMax`）：绘制可选水平虚线目标阈值，并高亮曲线最小值与最大值顶点。
4. **终点发光点与滑查游标**（`ShowEndDot`、`ShowTooltip`）：静止时在末点绘制发光圆点，滑查时放大为游标手柄并自动淡化游标后方的未来线段。

### 语义色调与归一化范围

通过 `Tone`（`Accent`、`Success`、`Warning`、`Danger`）表达指标业务方向，或用 `StrokeColor` / `Color` 直接指定颜色；多张迷你趋势图需要共用同一纵轴量纲对比时，固定 `YMinimum` 与 `YMaximum`。

### 组合与通用外壳属性

所有 AwA.Arc 控件均支持 AwAUI 的通用组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **首次进入**：`AnimateOnMount = true` 时，曲线在 840 ms 内从左向右绘出，末点随路径落定而淡入。
- **数据刷新**：`Values` 更新后在共享 161 点网格上重新采样，曲线从现有形状通过弹簧平滑形变到新形态，避免清零重画。
- **滑查交互**：游标在观测点间沿弹簧跳动跟随，未来轨迹线段平滑淡化，终点圆点同步缩放反馈。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放绘入、161 点形变与物理弹簧；**Reduced** 直接切换曲线与游标位置；**Off** 立即跳转。动效结束后所有 `UIClock` 计时器自动停止。

## 无障碍与键盘

- 可交互迷你趋势图暴露 `aria-label`（合并 `Label`、静止 `Value` 与 `Change`）以及随游标移动实时更新的 `aria-valuetext`（`Announcement`）。
- 关闭 `IsInteractive = false` 时移除 Tab 焦点停靠与指针监听，但保留只读 `aria-label` 摘要文本。
- 建议在 `Change` 中始终保留 `+`/`−` 正负号，避免仅靠 `Tone` 颜色传达涨跌。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 移入或移出趋势图绘图区（仅当 `IsInteractive = true` 时）。 |
| `ArrowLeft` / `ArrowDown` | 向左移动到上一个观测点。 |
| `ArrowRight` / `ArrowUp` | 向右移动到下一个观测点。 |
| `PageUp` / `PageDown` | 向前或向后跳跃约六分之一的样本点数。 |
| `Home` / `End` | 跳至第一个或最后一个观测点。 |
| `Escape` | 结束滑查并恢复静止 `Value` 与 `Change` 文案。 |

## 响应式与性能说明

- **响应式**：在响应式卡片或网格中将 `Width` 设为 `0` 即可自动撑满容器宽度，同时维持 `Height`（默认 36 px，KPI 卡片常用 52 px）。
- **性能**：`VectorPath` 几何路径预先缓存且静止期零后台计时器运行，在密集表格中同时挂载数百个 `IsInteractive = false` 迷你图依然轻快流畅。

## API 参考

`Sparkline` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AnimateOnMount` | `bool` | `false` | 在 `Full` 动效模式下，挂载时播放 840 ms 从左向右画笔绘入动画。 |
| `Change` | `string?` | `null` | 静止状态下的右侧附注（如 `"+4.1%"`），滑查时切换为当前点标签。 |
| `Color` | `Color?` | `null` | `StrokeColor` 的便捷别名。 |
| `Curve` | `ChartCurve` | `Smooth` | 插值模式：`Smooth`（单调三次）、`Linear`（折线）或 `Step`（阶梯）。 |
| `Height` | `float` | `36` | 绘图区高度（逻辑像素）。 |
| `IsInteractive` | `bool` | `true` | 是否启用指针与键盘滑查；高密度表格中可关闭以移除焦点与事件开销。 |
| `Label` | `string?` | `null` | 显示在绘图区左上方的主标题标签（如 `"Revenue"`）。 |
| `ReferenceColor` | `Color?` | `null` | 虚线参考线的可选颜色覆盖。 |
| `ReferenceLabel` | `string?` | `null` | 显示在 `ReferenceValue` 旁的紧凑文字标签。 |
| `ReferenceValue` | `double?` | `null` | 可选水平虚线参考/目标阈值。 |
| `ShowArea` | `bool` | `true` | 是否在曲线下方绘制半透明垂直渐变面积填充。 |
| `ShowBaseline` | `bool` | `true` | 是否在绘图区底部绘制 1 px 细基线。 |
| `ShowEndDot` | `bool` | `true` | 是否在最新观测点绘制发光圆点（滑查时切换为游标手柄）。 |
| `ShowMinMax` | `bool` | `false` | 是否高亮标出曲线上的最小值与最大值顶点。 |
| `ShowTooltip` | `bool` | `false` | 滑查时是否在游标手柄上方显示紧凑数值胶囊。 |
| `StrokeColor` | `Color?` | `null` | 可选显式描边与强调色覆盖，优先级高于 `Tone`。 |
| `StrokeWidth` | `float` | `2.5` | 曲线描边线宽（逻辑像素）。 |
| `Tone` | `ChartTone` | `Accent` | 决定曲线、填充、圆点与静止附注的语义色调（`Accent`、`Success`、`Warning`、`Danger`）。 |
| `Value` | `string?` | `null` | 静止状态下的主数值文本（如 `"$48.2K"`），滑查时滚动切换为当前点数值。 |
| `Width` | `float` | `140` | 固定宽度（逻辑像素）；设为 `0` 时自适应父容器宽度。 |
| `YMaximum` | `double?` | `null` | 垂直归一化映射的可选固定上限。 |
| `YMinimum` | `double?` | `null` | 垂直归一化映射的可选固定下限。 |
| `PointLabels` | `IReadOnlyList<string>?` | `null` | 与 `Values` 对应的逐点标签（如日期），滑查时显示在附注或气泡中。 |
| `Values` | `IReadOnlyList<double>` | `[]` | 按水平顺序排列的观测数值列表。 |
| `FormatValue` | `Func<double, string>?` | `null` | 滑查数值自定义格式化委托（默认 `#,##0.###`）。 |
| `OnActiveIndexChanged` | `Action<int?>?` | `null` | 当前滑查点索引变更时触发（释放时传入 `null`）。 |
| `OnScrubChanged` | `Action<int?, double?>?` | `null` | 滑查期间同时回调当前索引与数值（释放时均传入 `null`）。 |
| `Class` | `string?` | `null` | 合并到组件根节点的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |
| `ActiveIndex` | `int?` | `—` | 只读属性，返回当前滑查的观测点索引（静止时为 null）。 |
| `ActiveValue` | `double?` | `—` | 只读属性，返回当前滑查点的数值（静止时为 null）。 |
| `Announcement` | `string` | `—` | 只读属性，返回合并了标题、数值与点标签的无障碍播报文本。 |
| `IsMotionRunning` | `bool` | `—` | 只读属性，指示入场绘入、形变或游标弹簧是否仍在运行。 |

## 配套类型

### `ChartCurve`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Smooth` | `0` | 不会超出局部极值的 Fritsch–Carlson 单调三次平滑曲线（默认）。 |
| `Linear` | `1` | 直接连接相邻观测点的直线段。 |
| `Step` | `2` | 保持当前值直至下一个索引的阶梯折线。 |

### `ChartTone`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Accent` | `0` | 用于中性趋势的主题强调色（默认）。 |
| `Success` | `1` | 表示正向或健康走势的语义成功色（如营收增长、可用率提升）。 |
| `Warning` | `2` | 表示需关注的警示色调（如队列积压增长、延迟升高）。 |
| `Danger` | `3` | 表示恶化或告警走势的语义危险色（如错误率或流失率上升）。 |

## 相关组件

- [折线图](/arc/line-chart)：带坐标轴、图例开关与范围形变的多系列趋势图。
- [指标卡片](/arc/metric-card)：将核心数值、涨跌幅徽章与迷你趋势组合的 KPI 卡片。
- [柱状图](/arc/bar-chart)：在共享基线上对比离散周期或分类数值。
- [刷选图表](/arc/brush-chart)：带概览缩略条的高密度长周期缩放图表。
- [仪表盘](/arc/gauge)：对照阈值区间展示单一读数的径向圆弧表盘。

## 源码

- `src/AwA.Arc.Charts/Charts/Sparkline.cs`
- NuGet 包：`AwAUI.Arc`
