---
title: "二维热力图"
summary: "支持密集或稀疏数据的通用二维分类矩阵热力图，提供顺序/发散/OKLCH 色阶、图例区间筛选与 SVG/PNG 导出。"
---

<Demo name="Service latency matrix" />

## 何时使用

`Heatmap` 用于按任意行类别（`YLabels`）和列类别（`XLabels`）展示二维数值矩阵，在 OKLab 色彩空间中将数值映射为感知均匀的颜色梯度，支持对比度自适应单元格文字、缺失值占位标识、图例区间交互筛选，以及通过 `IChartExportable` 导出独立 SVG 与纯 C# PNG 图片。

- **微服务延迟或错误率矩阵**：以服务名为行、星期或时段为列展示 P95 延迟，快速锁定高耗时瓶颈，并用 `MissingValueLabel` 清晰区分未采样单元格（`null` / `NaN`）。
- **预算与预测偏差分析**：启用 `HeatmapColorScale.Diverging` 并将 `CenterValue` 设为 `0`，围绕零值对称高亮各部门各季度的正负偏差。
- **队列留存或相关性矩阵**：传入密集 `Values` 矩阵或稀疏 `Cells` 覆盖项，并开启 `ShowCellValues = true`，文字墨色会依据背景明度自动反色以保证可读性。
- **区间筛选与点击下钻**：点击图例色阶带可过滤高亮特定数值区间，悬停或选中单元格时通过 `OnCellSelected` 与 `FormatTooltip` 读取 `(RowLabel, ColumnLabel, Value)` 上下文。

## 何时不用

- **按全年日历查看每日活动节奏**：请使用[活动热力图](/arc/activity-heatmap)，它专为 7 行星期 × 周列日历贡献矩阵设计。
- **少量类别间精确比较绝对数值大小**：对长度的判断远比色块深浅精确，请使用[柱状图](/arc/bar-chart)。
- **需要排序、过滤或混排多种列类型的数据表**：请使用[数据网格](/arc/data-grid)或[表格](/arc/table)。
- **多指标随时间的连续曲线走势**：请使用[折线图](/arc/line-chart)或[刷选图表](/arc/brush-chart)。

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

<Heatmap Title="P95 Latency (ms)"
         Description="核心服务一周延迟分布"
         XLabels="@_days"
         YLabels="@_services"
         Values="@_latency"
         ColorScale="HeatmapColorScale.Sequential"
         ShowCellValues="true"
         FormatValue="@(v => $"{v:0}")"
         OnCellSelected="@HandleCellSelected" />

@code {
    readonly string[] _days = ["Mon", "Tue", "Wed", "Thu", "Fri"];
    readonly string[] _services = ["API", "Auth", "Billing"];
    readonly IReadOnlyList<double?>[] _latency =
    [
        [42.0, 48.0, 55.0, 61.0, 58.0],
        [18.0, 19.0, 21.0, 24.0, 22.0],
        [74.0, 88.0, 92.0, 110.0, null],
    ];

    void HandleCellSelected(HeatmapCellInfo info) { }
}
```

### C# 代码用法

```csharp
var heatmap = new Heatmap
{
    Title = "Budget Variance (%)",
    XLabels = ["Q1", "Q2", "Q3", "Q4"],
    YLabels = ["R&D", "Cloud", "Sales"],
    Values =
    [
        [-6.2, 2.4, 4.1, -1.5],
        [8.5, 5.0, -3.2, -7.4],
        [1.2, -4.8, 3.6, 6.9],
    ],
    ColorScale = HeatmapColorScale.Diverging,
    CenterValue = 0.0,
    ShowCellValues = true,
    FormatValue = v => $"{v:+0.0;-0.0;0}%",
};
```

## 示例

### 发散型偏差色阶

使用 `HeatmapColorScale.Diverging` 并设置 `CenterValue = 0`，围绕中性零值对称呈现正负偏差；也可根据需要通过 `LowColor`、`MidColor` 和 `HighColor` 自定义色阶端点。

<Demo name="Diverging variance scale" />

## 结构与状态

`Heatmap` 基于 AwAUI 的保留式 `DrawingSurface`（`PaintSurface`）绘制矩阵、坐标轴、图例与悬浮提示：

1. **标题与卡片外框**（`Title`、`Description`、`ShowCard`）：设置 `Title` 或 `Description` 时默认以卡片外框包裹矩阵。
2. **行列分类标签**（`ShowColumnLabels`、`ShowRowLabels`）：`XLabels` 显示在矩阵顶部，`YLabels` 对齐在左侧边栏。
3. **矩阵单元格**（`CellHeight`、`CellGap`、`CellRadius`）：支持 `Sequential`、`Diverging`、`ThemePalette`（主题 `Series1..Series4`）或自定义 `Palette` 渐变色阶（长度 >= 2）。缺失单元格（`null` / `NaN`）使用 `MissingColor` 并显示 `MissingValueLabel`。
4. **对比度自适应格内数值**（`ShowCellValues`、`FormatValue`）：在单元格中央绘制格式化数值，并依据底色亮度自动切换浅色或深色文字。
5. **交互式色阶图例与提示框**（`ShowLegend`、`ShowTooltip`、`FormatTooltip`）：底部区间色阶支持悬停预览与点击固定区间筛选，网格悬停或键盘聚焦时弹出读数卡片。

### 密集矩阵与稀疏数据

支持传入二维数组 `Values`（`Values[row][col]`）或稀疏列表 `Cells`（`IReadOnlyList<HeatmapCell>`）；两者同时传入时，`Cells` 会叠加覆盖对应行列坐标及自定义 `Label`。

### 组合与通用外壳属性

所有 AwA.Arc 控件均支持 AwAUI 的通用组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 悬停单元格、键盘方向键移动与点击图例区间时，均通过 `InvalidatePaint` 直接重绘 `DrawingSurface`，零 DOM 重建。
- 全部色阶在 OKLab 色彩空间中进行插值，确保亮色与暗色主题下均具备一致的视觉对比度与感知均匀性。

## 无障碍与键盘

- 矩阵画布暴露 `role="grid"`、`aria-label`（取自 `Label`、`Title` 或 `"Heatmap"`）、`aria-rowcount`、`aria-colcount` 与 `aria-description`；图例区间按钮在固定筛选时暴露 `aria-pressed`。
- 缺失单元格会明确播报 `MissingValueLabel`（默认 `"No data"`），避免屏幕阅读器用户将空缺误认为 0。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在矩阵网格与交互式图例区间按钮之间移动焦点。 |
| `ArrowUp` / `ArrowDown` | 在矩阵中向上或向下移动一行。 |
| `ArrowLeft` / `ArrowRight` | 在矩阵中向左或向右移动一列。 |
| `PageUp` / `PageDown` | 向上或向下跳跃 5 行。 |
| `Home` / `End` | 跳至当前行的首列或末列（配合 `Ctrl`/`Cmd` 跳至 `(0, 0)` 或右下角末格）。 |
| `Enter` / `Space` | 选中当前聚焦单元格并触发 `OnCellSelected`（或在图例上固定/取消区间筛选）。 |
| `Escape` | 关闭当前提示框并清除悬停或固定的图例区间筛选。 |

## 响应式与性能说明

- **响应式**：保持 `Width = 0` 时矩阵列宽自动按容器宽度均分拉伸，同时维持设定的 `CellHeight`（默认 36 px）与 `CellGap`（默认 2 px）。
- **性能**：网格几何布局（`MatrixLayout`）与色阶采样点仅在数据或容器尺寸变化时计算一次；同时实现 `IChartExportable` 接口，可直接将当前矩阵模型导出为独立 SVG 或纯 C# PNG 图片。

## API 参考

`Heatmap` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CellGap` | `float` | `2` | 相邻单元格之间的间距（逻辑像素）。 |
| `CellHeight` | `float` | `36` | 每个矩阵单元格的目标高度（逻辑像素）。 |
| `CellRadius` | `float` | `4` | 矩阵单元格圆角半径（逻辑像素）。 |
| `CenterValue` | `double?` | `null` | `Diverging` 模式下的可选中点数值（域跨越零时默认取 `0`）。 |
| `ColorScale` | `HeatmapColorScale` | `Sequential` | 色彩映射模式：`Sequential`、`Diverging` 或 `ThemePalette`。 |
| `Description` | `string?` | `null` | 显示在 `Title` 下方的可选副标题。 |
| `EmptyLabel` | `string` | `"No data"` | 矩阵没有有效行列时显示的占位文本。 |
| `HighColor` | `Color?` | `null` | 可选高端值颜色覆盖。 |
| `Label` | `string?` | `null` | 网格的无障碍名称（默认回退至 `Title` 或 `"Heatmap"`）。 |
| `LowColor` | `Color?` | `null` | 可选低端值颜色覆盖。 |
| `MaxValue` | `double?` | `null` | 可选色域显式上限。 |
| `MidColor` | `Color?` | `null` | 可选中点颜色覆盖（用于 `Diverging` 模式）。 |
| `MinValue` | `double?` | `null` | 可选色域显式下限。 |
| `MissingColor` | `Color?` | `null` | 缺失值（`null` / `NaN`）单元格的可选填充色。 |
| `MissingValueLabel` | `string` | `"No data"` | 缺失值在提示框与无障碍播报中的显示文案。 |
| `SelectedCell` | `ValueTuple<int, int>?` | `null` | 受控选中的 `(Row, Column)` 单元格坐标。 |
| `ShowCard` | `bool?` | `null` | 是否包裹外层卡片容器；设置 `Title` 或 `Description` 时默认为 `true`。 |
| `ShowCellValues` | `bool` | `false` | 是否在单元格内绘制对比度自适应的格式化数值。 |
| `ShowColumnLabels` | `bool` | `true` | 是否在矩阵上方显示 X 轴列标签。 |
| `ShowLegend` | `bool` | `true` | 是否在矩阵下方显示可交互色阶图例条。 |
| `ShowRowLabels` | `bool` | `true` | 是否在矩阵左侧显示 Y 轴行标签。 |
| `ShowTooltip` | `bool` | `true` | 是否显示悬停/聚焦时的悬浮读数卡片。 |
| `Title` | `string?` | `null` | 显示在热力图上方的可选卡片标题。 |
| `Width` | `float` | `0` | 可选固定宽度（逻辑像素）；`0` 表示填充容器宽度。 |
| `Cells` | `IReadOnlyList<HeatmapCell>?` | `null` | 稀疏单元格列表，支持局部数值或自定义标签覆盖。 |
| `Palette` | `IReadOnlyList<Color>?` | `null` | 可选自定义色阶停靠色（长度 >= 2 时覆盖预设色阶）。 |
| `Values` | `IReadOnlyList<IReadOnlyList<double?>>?` | `null` | 密集二维数值矩阵（`Values[row][col]`，`null`/`NaN` 视作缺失）。 |
| `XLabels` | `IReadOnlyList<string>` | `[]` | 列（X 轴）分类标签列表。 |
| `YLabels` | `IReadOnlyList<string>` | `[]` | 行（Y 轴）分类标签列表。 |
| `FormatTooltip` | `Func<HeatmapCellInfo, string>?` | `null` | 可选自定义提示框格式化委托，接收 `HeatmapCellInfo`。 |
| `FormatValue` | `Func<double, string>?` | `null` | 可选数值格式化委托，作用于格内数值与图例刻度。 |
| `OnCellHovered` | `Action<HeatmapCellInfo?>?` | `null` | 悬停或键盘聚焦单元格变化时触发（清除时传入 `null`）。 |
| `OnCellSelected` | `Action<HeatmapCellInfo>?` | `null` | 用户通过点击、`Enter` 或 `Space` 选中单元格时触发。 |
| `Class` | `string?` | `null` | 合并到组件根节点的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |
| `CurrentSelectedCell` | `ValueTuple<int, int>?` | `—` | 只读属性，返回当前选中的 `(Row, Column)` 坐标。 |
| `FocusedCell` | `ValueTuple<int, int>?` | `—` | 只读属性，返回当前键盘聚焦的 `(Row, Column)` 坐标。 |
| `HighlightedBand` | `int?` | `—` | 只读属性，返回当前悬停或固定高亮的图例区间索引。 |
| `HoveredCell` | `ValueTuple<int, int>?` | `—` | 只读属性，返回当前指针悬停的 `(Row, Column)` 坐标。 |
| `IsTooltipOpen` | `bool` | `—` | 只读属性，指示单元格提示框当前是否处于打开状态。 |
| `Model` | `HeatmapModel` | `—` | 只读属性，返回构建后的二维矩阵数据模型。 |
| `PinnedBand` | `int?` | `—` | 只读属性，返回当前固定的图例筛选区间索引（未固定时为 null）。 |
| `Reading` | `string?` | `—` | 只读属性，返回当前激活单元格的无障碍朗读文本。 |
| `TooltipPrimary` | `string?` | `—` | 只读属性，返回当前提示框的主标题内容。 |
| `TooltipSecondary` | `string?` | `—` | 只读属性，返回当前提示框的次级行列标签内容。 |

## 配套类型

### `HeatmapCell`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Row` | `int` | `—` | 在 `YLabels` 中对应的从零行索引。 |
| `Column` | `int` | `—` | 在 `XLabels` 中对应的从零列索引。 |
| `Value` | `double?` | `—` | 该单元格的数值（`null` 表示缺失）。 |
| `Label` | `string?` | `—` | 可选自定义单元格标签，覆盖默认格式化数字显示。 |

### `HeatmapCellInfo`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Row` | `int` | `—` | 被检视单元格的从零行索引。 |
| `Column` | `int` | `—` | 被检视单元格的从零列索引。 |
| `RowLabel` | `string` | `—` | 对应的 `YLabels[Row]` 行分类名称。 |
| `ColumnLabel` | `string` | `—` | 对应的 `XLabels[Column]` 列分类名称。 |
| `Value` | `double?` | `—` | 单元格数值，缺失时为 null。 |
| `Normalized` | `double?` | `—` | 在当前色域中的归一化比例（`0..1`），缺失时为 null。 |
| `CustomLabel` | `string?` | `—` | 通过 `HeatmapCell.Label` 提供的可选自定义标签。 |

### `HeatmapColorScale`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Sequential` | `0` | 感知均匀的单向 OKLab 渐变，从浅中性色过渡到高饱和强调色。 |
| `Diverging` | `1` | 以 `CenterValue`（域跨零时默认 `0`）为中心的三段式 OKLab 发散色阶。 |
| `ThemePalette` | `2` | 基于当前主题 `Series1..Series4`（或 `Palette`）构建的多停靠点 OKLab 色阶。 |

### `HeatmapModel`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `XLabels` | `IReadOnlyList<string>` | `—` | 归一化后的列分类标签列表。 |
| `YLabels` | `IReadOnlyList<string>` | `—` | 归一化后的行分类标签列表。 |
| `Columns` | `int` | `—` | 矩阵总列数。 |
| `Rows` | `int` | `—` | 矩阵总行数。 |
| `Min` | `double` | `—` | 当前色域解析出的下限值。 |
| `Max` | `double` | `—` | 当前色域解析出的上限值。 |
| `Center` | `double` | `—` | `Diverging` 插值使用的中点数值。 |
| `HasValues` | `bool` | `—` | 矩阵中是否至少包含一个有限数值。 |
| `Scale` | `HeatmapColorScale` | `—` | 模型当前使用的色阶模式。 |

## 相关组件

- [活动热力图](/arc/activity-heatmap)：GitHub 风格的 7 行日历矩阵，适合展示跨周与跨月的每日计数。
- [柱状图](/arc/bar-chart)：在同一基线上精确对比离散分类数值。
- [数据网格](/arc/data-grid)：支持排序、筛选与多列格式化的交互式数据表格。
- [折线图](/arc/line-chart)：带图例开关的多系列连续时间趋势图。

## 源码

- `src/AwA.Arc.Charts/Charts/Heatmap.cs`
- NuGet 包：`AwAUI.Arc`
