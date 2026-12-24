---
title: "柱状图"
summary: "支持单系列均值标题、多系列分组/堆叠、横向柱状图及范围平滑形变的自绘柱状图。"
---

<Demo name="Active minutes & range zoom" />

## 何时使用

`BarChart` 用于在共享基线上比较不同日期、周期、类别或分层之间的离散数量。在单系列标题模式（开启 `ShowHeadline` 并设置 `Period`）下，静止状态显示周期均值与虚线均值参考线；当指针悬停或键盘滑动查看某根柱子时，标题平滑切换为该柱子的精确数值。在多系列模式（`Series`）下，支持并排分组（`Grouped`）与累计堆叠（`Stacked`）以及交互式图例胶囊。

- **产品分析中的每日活跃分钟数**：对比 7 天、14 天或 30 天的每日活跃表现，并以虚线均线标出正常基线，逐根查看高峰与低谷。
- **按套餐分层的多系列月度营收**：并排或堆叠对比 Enterprise、Growth 与 Self-serve 营收，点击图例胶囊即可收起某一系列并让坐标轴平滑重算刻度。
- **接口延迟排行或长标签分类对比**：当类别名称较长（如服务端点名）时切换 `Orientation = BarChartOrientation.Horizontal`，搭配 `ShowValueLabels` 在柱端直接标出数值。
- **工程迭代部署或每日工单量**：每个周期各自独立立足于基线，避免折线图暗示不存在的连续插值趋势。
- **紧凑型单系列指标卡片**：直接传入 `Data`（`IReadOnlyList<ChartDatum>`）并开启 `ColorByCategory`，即可快速渲染按 `Series1–4` 循环着色的紧凑卡片。

## 何时不用

- **多数据点的连续时间趋势**：需要平滑或折线轨迹时请使用[折线图](/arc/line-chart)。
- **需要概览缩略条缩放的长历史时间序列**：点数较多且需拖拽窗口缩放时请使用[刷选图表](/arc/brush-chart)。
- **紧邻单个数字的紧凑趋势线**：表格行或 KPI 卡片内请嵌入[迷你趋势图](/arc/sparkline)。
- **全年 365 天的日历强度矩阵**：按周与星期看连续打卡节奏时请使用[活动热力图](/arc/activity-heatmap)。
- **展示整体的百分比构成占比**：请使用[环形图](/arc/donut-chart)或[分段条形图](/arc/split-bar)。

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

<BarChart Label="活跃分钟数"
          Period="@_period"
          Unit="min"
          CategoryLabel="Day"
          ShowHeadline="true"
          ShowAverage="true"
          Keys="@_keys"
          Data="@_weekData"
          OnActiveChanged="@HandleBarScrub" />

@code {
    readonly (string Period, string[] Keys, ChartDatum[] Data) _model = BarChartDemo.BuildActiveMinutesData(7);
    string _period => _model.Period;
    string[] _keys => _model.Keys;
    ChartDatum[] _weekData => _model.Data;

    void HandleBarScrub(int? index, string label) { }
}
```

### C# 代码用法

```csharp
var chart = new BarChart
{
    Title = "按套餐月度营收 ($K)",
    Unit = "k",
    Mode = BarChartMode.Grouped,
    Labels = ["Jan", "Feb", "Mar", "Apr", "May", "Jun"],
    Series =
    [
        new BarSeries("enterprise", "Enterprise", [68, 74, 82, 91, 98, 112]),
        new BarSeries("growth", "Growth", [44, 52, 56, 61, 67, 74]),
        new BarSeries("self-serve", "Self-serve", [28, 31, 34, 38, 41, 46]),
    ],
};
```

## 示例

### 多系列分组与堆叠

使用 `BarChartMode.Grouped` 并排比较多个 `BarSeries`，或切换为 `BarChartMode.Stacked` 累计堆叠。悬停图例胶囊可聚光高亮对应系列，点击胶囊可平滑折叠系列并重算数值轴。

<Demo name="Multi-series grouped & stacked" />

### 横向柱状图

设置 `Orientation = BarChartOrientation.Horizontal` 用于排行榜与长标签分类对比，左侧自然排布类目名称，右侧搭配 `ShowValueLabels = true` 数值标签与垂直均值参考线。

<Demo name="Horizontal bar chart" />

### 紧凑单系列卡片

使用简明 `Data`（`ChartDatum`）集合并开启 `ColorByCategory = true`，按 `Series1–4` 循环着色且可省略网格线。

<Demo name="Compact single-series card" />

## 结构与状态

`BarChart` 在 AwAUI 的保留式 `DrawingSurface`（`PaintSurface`）上完成全部渲染，动画期间零 DOM 重建：

1. **标题读数区**（`ShowHeadline`）：静止时显示 `AverageLabel`（默认 `"Daily average"`）与滚动均值，滑查某根柱子时切换为 `ValueLabel`（默认 `"Total"`）与该柱数值，下方显示 `Period` 或当前柱子的完整标签。当 `Period` 非空时默认自动开启。
2. **柱形绘图区**：顶部/末端带圆角（`CornerRadius` 默认 4 px），柱宽上限为 `MaxBarWidth`（28 px），容器变宽时自动拉开柱间距而不使柱体臃肿。
3. **均值参考线**（`ShowAverage`）：按数据平均值绘制虚线参考线及 `"Avg ..."` 边距标签，并与相邻数值刻度自动避让防重叠。
4. **数值轴与网格线**（`ShowYAxis`、`ShowGrid`、`DashedGrid`）：采用 `1–2–5` 整洁刻度步长，支持固定 `YMaximum` 与 `TickFormatter`。
5. **分类轴**（`ShowXAxis` / `ShowLabels`）：智能跳过碰撞标签，对齐每根柱子或分组。
6. **图例与悬浮卡片**（`ShowLegend`、`ShowTooltip`）：多系列模式下提供可切换的图例胶囊，悬停或键盘聚焦时显示随弹簧滑移的悬浮读数卡片。

### 基于稳定键的范围形变

切换 7 天、14 天、30 天等范围时，传入与 `Data` 对齐的 `Keys`（或在多系列中保持 `BarSeries.Key` 稳定）。相同键的柱子会平滑形变至新高度和新槽位，新增柱子从基线长出，移除柱子平稳收起。

### 组合与通用外壳属性

所有 AwA.Arc 控件均支持 AwAUI 的通用组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **首次进入**：`AnimateOnMount = true` 时，柱子从左到右按错落弹簧依次生长。
- **范围与图例切换**：保留柱子、坐标轴上限、均值线及存在度轨道通过弹簧平滑形变，被隐藏的系列平稳塌缩至基线。
- **滑查与提示框**：十字准线位置与悬浮提示卡片沿弹簧平稳跟随当前柱子，全程零 DOM 重建。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放入场波浪与物理弹簧；**Reduced** 直接落位柱形并做短淡入切换；**Off** 立即跳转。所有计时由 `UIClock` 统一驱动。

## 无障碍与键盘

- 暴露 `aria-label`（取自 `Label`、`Title` 或 `"Bar chart"`），以及自动生成的 `Summary` 句子（包含平均值、最高值与最低值）和制表符分隔的 `DataTableText` 数据表文本。
- 多系列图例胶囊暴露 `aria-pressed` 表示显示/隐藏状态，装饰性色块标记 `aria-hidden="true"`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在图例开关胶囊（可见时）与绘图区之间切换焦点（进入绘图区默认定位到最新一根柱子）。 |
| `ArrowLeft` / `ArrowUp` | 向前移动游标至上一根柱子（静止状态下首次按键定位到最新柱子）。 |
| `ArrowRight` / `ArrowDown` | 向后移动游标至下一根柱子（静止状态下首次按键定位到最新柱子）。 |
| `PageUp` / `PageDown` | 按多柱步长向前或向后跳跃浏览。 |
| `Home` / `End` | 直接跳转至第一根或最后一根柱子。 |
| `Escape` | 结束滑查并将标题读数恢复为均值。 |

## 响应式与性能说明

- **响应式**：保持 `Width = 0` 即可自适应父容器宽度；柱厚上限锁定 `MaxBarWidth`（28 px），类别轴标签在窄屏下自动抽稀防止重叠。
- **性能**：所有归一化数据缓冲区、弹簧数组与 `TextLayout` 均预先分配并复用，每帧仅执行一次 `DrawingSurface` 绘制，零额外堆内存抖动。

## API 参考

`BarChart` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AnimateOnMount` | `bool` | `true` | 在 `Full` 动效模式下，首次挂载时播放从左到右错落生长动画。 |
| `AverageLabel` | `string` | `"Daily average"` | 静止状态下显示在均值上方的标题文案。 |
| `CategoryLabel` | `string` | `"Day"` | 用于摘要与数据表的类别轴名词。 |
| `ColorByCategory` | `bool` | `false` | 单系列模式下是否按类别循环使用 `Series1–4` 色板（默认统一使用主题强调色）。 |
| `CornerRadius` | `float` | `4` | 柱子前端圆角半径（逻辑像素）。 |
| `DashedGrid` | `bool` | `false` | 是否使用 3 px 虚线绘制网格线（默认细实线）。 |
| `Description` | `string?` | `null` | 显示在 `Title` 下方的可选副标题。 |
| `EmptyLabel` | `string` | `"No data"` | 无数据或所有系列均被隐藏时显示的提示文案。 |
| `Height` | `float` | `220` | 绘图区高度（逻辑像素）。 |
| `Label` | `string?` | `null` | 无障碍图表名称（如 `"Active minutes"`）。 |
| `MaxBarWidth` | `float` | `28` | 单根柱子的最大厚度（逻辑像素）。 |
| `Mode` | `BarChartMode` | `Grouped` | 多系列布局模式：`Grouped`（分组并排）或 `Stacked`（累计堆叠）。 |
| `Orientation` | `BarChartOrientation` | `Vertical` | 图表方向：`Vertical`（垂直柱）或 `Horizontal`（横向条）。 |
| `Period` | `string?` | `null` | 显示在标题下方的周期范围描述（如 `"Sep 15–21, 2026"`）。 |
| `PlotHeight` | `float` | `220` | `Height` 的别名属性。 |
| `ShowAverage` | `bool?` | `auto` | 是否绘制虚线均值参考线与 `"Avg ..."` 边距标签。 |
| `ShowFrame` | `bool?` | `null` | 控制是否包裹外层面板边框与阴影（默认 `true`）。 |
| `ShowGrid` | `bool` | `true` | 是否在柱体后方绘制网格线。 |
| `ShowHeadline` | `bool?` | `null` | 是否显示均值/当前值标题区（默认 `null`，`Period` 非空时自动显示）。 |
| `ShowLabels` | `bool` | `true` | 是否显示分类轴标签（`ShowXAxis` 的别名）。 |
| `ShowLegend` | `bool?` | `auto` | 多系列模式下是否显示可交互的图例切换胶囊。 |
| `ShowTooltip` | `bool` | `true` | 是否显示沿弹簧滑移的悬浮读数提示框。 |
| `ShowValueLabels` | `bool` | `false` | 是否在垂直柱顶部或横向柱末端直接绘制数值标签。 |
| `ShowXAxis` | `bool` | `true` | 是否显示分类轴标签（`ShowLabels` 的别名）。 |
| `ShowYAxis` | `bool` | `true` | 是否显示 `1–2–5` 整洁步长数值轴刻度。 |
| `Title` | `string?` | `null` | 显示在图表上方的可选主标题。 |
| `Unit` | `string?` | `null` | 附加在标题、提示框与播报中的计量单位（如 `"min"`、`"ms"`）。 |
| `ValueLabel` | `string` | `"Total"` | 滑查具体柱子时标题区显示的前缀标签。 |
| `Width` | `float` | `0` | 可选固定绘图区宽度（逻辑像素）；`0` 表示自适应容器宽度。 |
| `YMaximum` | `double?` | `null` | 固定数值轴上限；为 null 时自动取数据之上的下一个 `1–2–5` 整洁刻度。 |
| `Data` | `IReadOnlyList<ChartDatum>` | `[]` | 单系列带标签数值数据（便捷模式）。 |
| `HiddenSeries` | `IReadOnlyList<string>?` | `null` | 多系列模式下受控的隐藏系列键列表。 |
| `Keys` | `IReadOnlyList<string>?` | `null` | 用于跨周期平滑形变的可选稳定分类键集合。 |
| `Labels` | `IReadOnlyList<string>?` | `null` | 与 `Series` 索引对齐的分类轴标签集合。 |
| `Series` | `IReadOnlyList<BarSeries>?` | `null` | 多系列数据集（包含 `Key`、`Name`、`Values` 与可选 `Color`）。 |
| `FormatValue` | `Func<double, string>?` | `null` | 可选自定义数值格式化委托，作用于数值标签、标题与提示框。 |
| `OnActiveChanged` | `Action<int?, string>?` | `null` | 指针悬停或键盘导航切换当前激活柱子时触发。 |
| `OnHiddenSeriesChanged` | `Action<IReadOnlyList<string>>?` | `null` | 点击图例修改隐藏系列集合时触发。 |
| `TickFormatter` | `Func<double, string>?` | `null` | 可选数值轴刻度格式化委托（默认回退到 `FormatValue`）。 |
| `Class` | `string?` | `null` | 合并到组件根节点的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |
| `ActiveIndex` | `int?` | `—` | 只读属性，返回当前滑查的分类索引（静止时为 null）。 |
| `ActiveSeriesKey` | `string?` | `—` | 只读属性，返回多系列模式下当前激活或预览的系列键。 |
| `Announcement` | `string` | `—` | 只读属性，返回当前激活柱子的无障碍状态播报文本。 |
| `Average` | `double` | `—` | 只读属性，返回当前可见数值的算术平均值。 |
| `DataTableText` | `string` | `—` | 只读属性，返回制表符分隔的完整类别与数值文本表。 |
| `IsMotionRunning` | `bool` | `—` | 只读属性，指示柱形或坐标轴弹簧是否仍在运动中。 |
| `Summary` | `string` | `—` | 只读属性，返回概括均值、峰值与谷值的无障碍摘要。 |

## 配套类型

### `BarChartMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Grouped` | `0` | 在每个分类槽位内并排放置各系列柱子。 |
| `Stacked` | `1` | 沿数值轴方向将各系列柱子累计堆叠。 |

### `BarChartOrientation`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Vertical` | `0` | 分类沿水平轴排列，柱子从底部基线向上生长。 |
| `Horizontal` | `1` | 分类沿垂直轴排列，柱子从左侧基线向右生长。 |

### `BarSeries`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | 在数据更新与 `HiddenSeries` 中保持身份的稳定系列键。 |
| `Name` | `string` | `—` | 显示在图例与提示框中的系列名称。 |
| `Values` | `IReadOnlyList<double>` | `—` | 与 `Labels` 或分类索引对齐的数值序列。 |
| `Color` | `Color?` | `—` | 可选显式系列颜色，覆盖默认主题色板。 |

### `ChartDatum`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 显示在坐标轴与提示框中的分类标签。 |
| `Value` | `double` | `—` | 该分类对应的数值大小。 |
| `Color` | `Color?` | `—` | 可选显式柱体颜色，覆盖主题强调色或 `Series1–4`。 |

## 相关组件

- [折线图](/arc/line-chart)：适合跨有序时间点展示多系列连续折线与面积趋势。
- [迷你趋势图](/arc/sparkline)：嵌在 KPI 卡片或表格单元格中的紧凑趋势线。
- [活动热力图](/arc/activity-heatmap)：按 7 行日历矩阵呈现数月或全年的每日活跃节奏。
- [环形图](/arc/donut-chart)：展示单一整体划分为若干占比扇区的构成关系。
- [分段条形图](/arc/split-bar)：支持悬停加宽与图例开关的单行 100% 比例构成条。

## 源码

- `src/AwA.Arc.Charts/Charts/BarChart.cs`
- NuGet 包：`AwAUI.Arc`
