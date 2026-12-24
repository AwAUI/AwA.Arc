---
title: "雷达图"
summary: "多系列多边形蛛网雷达图，支持弹簧绽放展开、轮廓变形、交互式系列隔离与图例显隐切换。"
---

<Demo name="Staff engineer panel scores" />

## 何时使用

`RadarChart` 用于在同一张径向度量网上同时对比两到三个对象在五到八个独立维度上的均衡度。每个系列绘制为带有专属 2 px 线型（实线、虚线、点线）、半透明填充与顶点圆点的闭合多边形，既能一眼看出强弱项与能力轮廓，也能沿各轴扫过读取精确数值。

- **技能评估与面试评审**：横向对比候选人在系统设计、交付、排障、指导、写作与产品感上的评分（如 `Maya` 对比 `Theo` / `Ines` / `Kofi`），切换候选人时轮廓在微回弹弹簧上平滑变形。
- **多维度产品参数对比**：为每个 `RadarAxis` 指定独立 `Maximum`（30 h 续航、256 GB 存储、300 ppi 屏幕），并通过 `ValueFormatter(value, axis)` 动态附加对应单位。
- **迁移前后架构复盘**：同时评估迁移前后的可靠性、延迟、成本与研发效率。
- **均衡度检查**：图形轮廓直接传达结论——越饱满代表各维度越均衡，尖刺状则代表专长突出。

## 何时不用

- **超过约 4 个重叠对象**：多边形会彼此遮挡；请使用分组 [柱状图（Bar chart）](/arc/bar-chart) 或 [小倍数图（Small multiples）](/arc/small-multiples)。
- **需要精确排名单一维度**：不同角度上的径向长度不易精确对比；请使用 [柱状图（Bar chart）](/arc/bar-chart)。
- **随连续时间变化的趋势**：请使用 [折线图（Line chart）](/arc/line-chart)。
- **整体与部分占比**：雷达图各轴彼此独立、相加无意义；请使用 [环形图（Donut chart）](/arc/donut-chart)。
- **含负值或有天然先后顺序的度量**：各轴从圆心的 `0` 出发；负值或前后两期对比请使用 [斜率图（Slope chart）](/arc/slope-chart) 或 [柱状图（Bar chart）](/arc/bar-chart)。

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

<RadarChart Label="Staff engineer panel scores"
            GridShape="RadarGridShape.Circle"
            Rings="4"
            FillOpacity="0.18"
            AxisDefinitions="@_axes"
            Series="@_series"
            ActiveAxis="@_activeAxis"
            ShowLegend="true"
            ShowTooltip="true"
            ActiveAxisChanged="@HandleAxisChanged" />
```

### 命令式 C# 用法

```csharp
var axes = new RadarAxis[]
{
    new("battery", "Battery life", 30),
    new("storage", "Storage", 256),
    new("screen", "Screen sharpness", 300),
    new("pen", "Pen response", 100),
    new("value", "Value for money", 10),
};

var chart = new RadarChart
{
    Label = "Tablet hardware comparison",
    GridShape = RadarGridShape.Polygon,
    Rings = 5,
    FillOpacity = 0.28,
    AxisDefinitions = axes,
    Series =
    [
        new RadarSeries("fernpad", "Fernpad 2", new Dictionary<string, double>
        {
            ["battery"] = 26, ["storage"] = 64, ["screen"] = 226, ["pen"] = 82, ["value"] = 8.1,
        }),
        new RadarSeries("quillbox", "Quillbox Air", new Dictionary<string, double>
        {
            ["battery"] = 14, ["storage"] = 128, ["screen"] = 264, ["pen"] = 94, ["value"] = 6.4,
        }),
    ],
    ValueFormatter = (val, axis) => axis.Key == "storage" ? $"{val:0} GB" : $"{val:0.#}",
};
```

## 示例

### 多边形网格与高饱和填充

将 `GridShape` 设为 `RadarGridShape.Polygon` 绘制顶点落在各轴上的同心多边形，搭配 `Rings = 5`、`FillOpacity = 0.32` 与 `Maximum = 10`。

<Demo name="Polygonal grid & stronger fills" />

### 单轴独立刻度与自定义单位

在 `RadarAxis` 上配置各轴专属的 `Maximum`，并传入感知坐标轴的 `ValueFormatter(value, axis)`，使浮动对比提示框正确显示不同量纲单位（`30 h`、`256 GB`、`300 ppi`）。

<Demo name="Per-axis scales & custom units" />

### 紧凑布局与空状态

当宽度低于 `360 px` 时，`RadarChart` 会自动将标签间距收紧至 `CompactLabelGap`（`6 px`），并将外围轴标签自动折为两行。当坐标轴少于 3 条或没有系列数据时，居中展示 `EmptyLabel` 并隐藏图例。

<Demo name="Compact & empty states" />

## 结构与状态

### 结构

1. **同心网（`Rings`、`GridShape`）**：以 12 点钟为起点顺时针分布的辐射轴与同心圆环（`RadarGridShape.Circle`）或同心多边形（`RadarGridShape.Polygon`）。
2. **自动对齐的外围轴标签**：绘制在最外环之外（受 `LabelGap` / `CompactLabelGap` 与 `LabelWidth` / `CompactLabelWidth` 控制），窄屏时自动换行。
3. **系列多边形与线型标识**：半透明填充多边形（`FillOpacity`），搭配清晰的 2 px 实线、虚线与点线轮廓及顶点圆点，无需仅靠颜色即可区分各系列。
4. **滑行轴高亮与对比提示框**：扫过或聚焦某条轴时点亮该辐射轴并沿轮廓滑行顶点标记，同时展开不遮挡图形的多系列对比提示框（`ShowTooltip`）。
5. **交互式图例（`ShowLegend` / `IsLegendVisible`）**：展示每个系列的线型图例与名称；悬停可隔离突出该系列（`ForwardSeriesKey`），点击则切换其显隐。

### 刻度裁剪、缺失值与 SVG 导出

- 每条轴从圆心 `0` 映射至 `RadarAxis.Maximum`（未设置时回退到 `Maximum` / `MaxValue`，默认 `100`）。超出上限的值在视觉上贴合最外环，提示框仍读出原始值；`NaN` 或缺失项落在圆心并显示为缺失占位。
- 可调用 `ExportSvg(width, height)` 导出遵循当前主题令牌的矢量 SVG，并可读取 `Summary`、`Reading`、`WebCenter`、`WebRadius`、`IsCompact`、`IsEmpty`、`IsMorphing` 与 `BuildCount`。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根容器，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。所有事件均为标准 C# 委托回调（`Action`、`Action<T>`）。

### 设计令牌

该组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

### 最佳实践

- 将系列数控制在 2–3 个、轴数控制在 5–8 条，保持多边形重叠区域清晰易读。
- 将语义相近的维度排在相邻辐射轴上，因为相邻轴顺序会直接塑造多边形轮廓。
- 保持所有轴的评价极性一致（如数值越高越好），并在跨量纲比较时通过 `ValueFormatter` 明确单位。

## 动效

- **弹簧绽放与轮廓变形**：`AnimateOnMount` 为 `true` 时，图表初次显现会从圆心向外舒展绽放；替换 `Series` 时各顶点在微回弹弹簧上平滑变形到新数值。
- **滑行标记与提示框**：顶点圆点沿多边形轮廓移动，提示框在各轴之间平滑滑行，全部由 `UIClock` 驱动并在 `DrawingSurface` 上直接重绘，每帧零 DOM 重建。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用绽放、变形与滑行动画；**Reduced** 使用无位移动画的短淡入；**Off** 立即落定。

## 无障碍与键盘

- **语义角色**：蛛网区域暴露 `role="group"`，将 `Label` 与当前轴读数（`Reading`）合并写入 `aria-label`，并提供包含全量各轴读数的 `Summary`。
- **线型图例开关**：每个图例胶囊暴露 `aria-pressed`，并将颜色与线型样式及文字标签绑定，不依赖颜色单独区分对象。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` | 聚焦雷达网（播报首条轴），随后依次经过各图例开关按钮。 |
| `ArrowRight` / `ArrowDown` | 顺时针切换至下一条轴并更新 `Reading`。 |
| `ArrowLeft` / `ArrowUp` | 逆时针切换至上一条轴。 |
| `Home` / `End` | 跳转至第一条或最后一条轴。 |
| `Enter` 或 `Space` | 切换当前聚焦图例系列的显示或隐藏状态。 |
| `Escape` | 清除当前轴读数高亮与提示框。 |

## API 参考

`RadarChart` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ActiveAxis` | `string?` | `null` | 受控的当前读取轴键名；`null` 表示非受控或已清除。 |
| `AnimateOnMount` | `bool` | `true` | 启用动效时首次挂载是否从中心向外绽放展开。 |
| `CompactLabelGap` | `double` | `6` | 宽度低于 `360 px` 时外环与轴标签之间的径向像素间隙。 |
| `CompactLabelWidth` | `double` | `68` | 紧凑布局模式下轴标签的最大像素宽度。 |
| `Description` | `string?` | `null` | 渲染在 `Title` 下方的可选副标题说明。 |
| `EmptyLabel` | `string` | `"No data"` | 轴数少于 3 条或无系列数据时居中显示的文案。 |
| `FillOpacity` | `double` | `0.18` | 每个系列多边形的填充不透明度（`0..1`）。 |
| `Frameless` | `bool` | `false` | 为 `true` 时省略外层卡片边框与背景以便嵌入自定义容器。 |
| `GridShape` | `RadarGridShape` | `Circle` | 网格形态：`Circle` 同心圆（默认）或顶点对齐各轴的 `Polygon` 同心多边形。 |
| `IsLegendVisible` | `bool?` | `null` | `ShowLegend` 的官方 Arc 别名。 |
| `Label` | `string?` | `null` | 辅助技术播报的无障碍图表名称。 |
| `LabelGap` | `double` | `12` | 外环与外围轴标签之间的径向像素间距。 |
| `LabelWidth` | `double` | `112` | 为外围轴标签预留的最大像素宽度。 |
| `LegendGap` | `double` | `14` | 雷达网与下方图例之间的垂直像素间距。 |
| `LineKeyWidth` | `double` | `22` | 图例与提示框中线型样例的像素宽度。 |
| `MarkerRadius` | `double` | `4` | 激活轴上顶点圆点的像素半径。 |
| `MaxValue` | `double` | `100` | 外环默认最大值（会被 `Maximum` 或 `RadarAxis.Maximum` 覆盖）。 |
| `Maximum` | `double?` | `null` | `MaxValue` 的官方 Arc 别名，当单轴未指定 `Maximum` 时生效。 |
| `Rings` | `int` | `4` | 同心网格环的圈数。 |
| `ShowLegend` | `bool` | `true` | 是否在雷达网下方显示带线型的交互式图例（设置 `IsLegendVisible` 时优先后者）。 |
| `ShowTooltip` | `bool` | `true` | 悬停或聚焦轴时是否显示多系列对比浮动提示框。 |
| `Size` | `float` | `320` | 雷达网最大逻辑像素直径；空间不足时自动缩小避免外围标签被裁切。 |
| `StrokeThickness` | `double` | `2` | 每个系列多边形轮廓线的像素粗细。 |
| `Title` | `string?` | `null` | 显示在图表上方的可选可见标题。 |
| `TooltipGap` | `double` | `10` | 悬停辐射轴/标签与浮动提示框之间的像素间隙。 |
| `Axes` | `IReadOnlyList<string>` | `[]` | 从顶部顺时针排列的简单轴标签字符串（设置 `AxisDefinitions` 时后者优先）。 |
| `AxisDefinitions` | `IReadOnlyList<RadarAxis>?` | `null` | 带稳定 `Key`、显示 `Label` 与可选单轴 `Maximum` 的正式轴定义。 |
| `Series` | `IReadOnlyList<RadarSeries>` | `[]` | 按绘制、配色与线型顺序排列的系列列表；替换同位置系列将在弹簧上变形。 |
| `ActiveAxisChanged` | `Action<RadarChartActiveAxisChangedEventArgs>?` | `null` | 当前读取轴变化时触发。 |
| `FormatValue` | `Func<double, string>?` | `null` | 简单数值格式化委托（设置 `ValueFormatter` 时后者优先）。 |
| `OnActiveAxisChanged` | `Action<string?, RadarAxis?>?` | `null` | 当前读取轴变化时携带 `(key, axis)` 的便捷回调。 |
| `ValueFormatter` | `Func<double, RadarAxis, string>?` | `null` | 感知轴定义的格式化委托，同时接收原始数值与所属 `RadarAxis`。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的额外未匹配属性。 |
| `ActiveAxisIndex` | `int` | `-1` | 只读的当前激活轴零基索引（无则为 `-1`）。 |
| `AxisPositionValue` | `double` | `0` | 只读的激活辐射轴标记插值位置。 |
| `BuildCount` | `int` | `0` | 用于诊断的只读 `Build()` 调用次数。 |
| `CurrentActiveAxis` | `string?` | `null` | 只读的当前激活轴键名（无则为 `null`）。 |
| `CurrentLabelGap` | `double` | `12` | 只读的考虑紧凑模式后实际生效的标签间距。 |
| `DimValue` | `double` | `0` | 只读的隔离图例系列时的归一化淡退进度（`0..1`）。 |
| `ForwardSeriesKey` | `string?` | `null` | 只读的当前通过图例悬停或聚焦置前的系列键名。 |
| `IsCompact` | `bool` | `false` | 只读标志，指示紧凑窄屏布局（`<360 px`）是否生效。 |
| `IsEmpty` | `bool` | `true` | 只读标志，指示轴数少于 3 条或无系列数据。 |
| `IsMorphing` | `bool` | `false` | 只读标志，指示系列顶点或展开弹簧是否正在动画中。 |
| `IsMotionRunning` | `bool` | `false` | 只读标志，指示 `UIClock` 动画循环是否处于激活状态。 |
| `IsTooltipOpen` | `bool` | `false` | 只读标志，指示对比提示框当前是否打开。 |
| `MarkerFadeValue` | `double` | `0` | 只读的激活轴顶点标记归一化透明度（`0..1`）。 |
| `MorphValue` | `double` | `1` | 只读的顶点变形归一化进度（`0..1`）。 |
| `Reading` | `string?` | `null` | 只读的当前激活轴无障碍读数文本（清除时为 `null`）。 |
| `RevealFadeValue` | `double` | `1` | 只读的初始绽放过程中的淡入进度。 |
| `Summary` | `string` | `""` | 只读的完整无障碍摘要，列出每个系列在每条轴上的数值。 |
| `TooltipLines` | `IReadOnlyList<string>` | `[]` | 只读的当前浮动提示框格式化文本行。 |
| `TooltipPresence` | `double` | `0` | 只读的提示框淡入存在度进度（`0..1`）。 |
| `TooltipRect` | `Rect` | `default` | 只读的浮动提示框包围盒矩形。 |
| `UnfoldValue` | `double` | `1` | 只读的由中心向外绽放的归一化进度（`0..1`）。 |
| `WebCenter` | `Point` | `default` | 只读的雷达网圆心坐标。 |
| `WebRadius` | `double` | `0` | 只读的雷达网外环逻辑像素半径。 |
| `WebRect` | `Rect` | `default` | 只读的雷达网包围盒矩形。 |

## 配套类型

### `RadarAxis` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | 供 `ActiveAxis` 与 `RadarSeries.AxisValues` 引用的稳定轴标识。 |
| `Label` | `string` | `—` | 显示在辐射轴末端外侧的轴标签文本。 |
| `Maximum` | `double?` | `null` | 可选单轴外环最大值（未设置时回退到图表 `Maximum`）。 |

### `RadarChartActiveAxisChangedEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string?` | `null` | 当前读取轴的键名；清除时为 `null`。 |
| `Axis` | `RadarAxis?` | `null` | 当前读取的 `RadarAxis`；清除时为 `null`。 |
| `AxisIndex` | `int` | `-1` | 当前读取轴的零基索引；清除时为 `-1`。 |

### `RadarGridShape` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Circle` | `0` | 同心圆形网格环（默认）。 |
| `Polygon` | `1` | 顶点落在每条辐射轴上的同心多边形网格环。 |

### `RadarSeries` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 稳定系列标识，用于在数据更新时保留弹簧变形效果。 |
| `Label` | `string` | `—` | 显示在图例与对比提示框中的对象名称。 |
| `Values` | `IReadOnlyList<double>` | `[]` | 按轴顺序排列的原始数值列表（`NaN` 表示缺失值）。 |
| `Color` | `Color?` | `null` | 覆盖默认系列调色板槽位的可选显式颜色。 |
| `AxisValues` | `IReadOnlyDictionary<string, double>?` | `null` | 按轴键名索引的可选数值字典（通过键值对构造时自动填充）。 |
| `Key` | `string` | `—` | 与 `Id` 匹配的规范系列键名。 |

## 相关组件

- [柱状图（Bar chart）](/arc/bar-chart)：单一度量下的精确数值对比与排序。
- [折线图（Line chart）](/arc/line-chart)：跨连续时间区间的多系列趋势对比。
- [斜率图（Slope chart）](/arc/slope-chart)：跨多个项目对比前后两个时间点。
- [环形图（Donut chart）](/arc/donut-chart)：展示整体与部分占比关系。
- [弦图（Chord diagram）](/arc/chord-diagram)：环形展示封闭分组间的双向流动关系。

## 源码

- `src/AwA.Arc.AdvancedCharts/RadarChart.cs`
- NuGet 包：`AwAUI.Arc.AdvancedCharts`
