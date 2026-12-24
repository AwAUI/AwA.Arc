---
title: "风玫瑰图"
summary: "气象极坐标频率风玫瑰图，支持按风速区间堆叠花瓣、中心静风圆盘、百分比/计数径向刻度与扇区点选。"
---

<Demo name="Harbour station, hourly wind in 2025" />

## 何时使用

`WindRoseChart` 用于将方位频率与强度分层叠加呈现在极坐标罗盘上。每个方位扇区绘制为一片花瓣，花瓣总长度代表风从该方位吹来的频率，由内向外按风速区间（`WindRoseBin`）逐层堆叠，而无风向的静风读数则汇总在中心的静风圆盘（`Calm`）中。

- **气象气候与场址风能研究**：分析气象站全年、季度或单月每小时风况，服务于机场跑道选向、风电场规划、港口通航或建筑通风研究（可直接使用 `WindRoseBinning.Bin` 对原始 `(Direction, Speed)` 观测数据分箱）。
- **扩散分析与环境安全**：评估烟尘、异味、噪声或泄漏物在多数时段内的飘散主导方向与风速等级。
- **海浪、航运与方位流量玫瑰**：在 4 至 72 个扇区（`SectorCount`）上对比涌浪方位与浪高、车流航向与速度区间。
- **季节对比与扇区下钻**：在单根阻尼弹簧上播放 1–12 月风玫瑰演变（`Live month-by-month playback`），或开启 `IsSelectionEnabled` 点选任意扇区查看精确角度范围、占比、小时数与主导风速段。

## 何时不用

- **每个维度只有一个数值而无需多层堆叠**：请使用 [雷达图（Radar chart）](/arc/radar-chart)。
- **风速或风向随连续时间的变化**：请使用 [折线图（Line chart）](/arc/line-chart) 或 [实时数据流（Realtime stream）](/arc/realtime-stream)。
- **需要精确并排比较离散数值大小**：不同角度上的径向花瓣不如直柱易于精确目测，请使用 [柱状图（Bar chart）](/arc/bar-chart)。
- **缺乏首尾循环顺序的普通分类**：请使用 [柱状图（Bar chart）](/arc/bar-chart) 或 [旭日图（Sunburst）](/arc/sunburst-chart)。
- **需要展示两个循环维度的二维分布**（如星期几 × 小时）：请使用 [活动热力图（Activity heatmap）](/arc/activity-heatmap)。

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

<WindRoseChart Label="Harbour station, hourly wind in 2025"
               SectorCount="16"
               RadialAxis="WindRoseRadialAxis.Percent"
               Rows="@_windRows"
               Calm="@_calmCount"
               IsSelectionEnabled="true"
               ShowLegend="true"
               OnSelectionChanged="@HandleSectorSelected" />
```

### 命令式 C# 用法

```csharp
// 将原始 (directionDegrees, speedMps) 观测数据分箱到 16 个罗盘扇区：
var binned = WindRoseBinning.Bin(observations, sectorCount: 16);

var chart = new WindRoseChart
{
    Label = "Harbour station, hourly wind in 2025",
    SectorCount = 16,
    RadialAxis = WindRoseRadialAxis.Percent,
    Rows = binned.Rows,
    Calm = binned.Calm,
    Unit = "m/s",
    IsSelectionEnabled = true,
    OnSelectionChanged = e => UpdateSectorPanel(e.NewItem),
};
```

## 示例

### 扇区分辨率（8 / 16 / 32 方位）

将同一份 8,760 条小时观测数据重分箱为 8、16 或 32 个罗盘扇区（`SectorCount`）。每个新花瓣会从覆盖该方位的旧扇区弹簧生长变形，同时外围方位标签自动稀疏防碰撞并保留正北/正东/正南/正西。

<Demo name="Sector resolution (8 / 16 / 32 points)" />

### 百分比与计数径向轴

在 `WindRoseRadialAxis.Percent`（含静风在内的观测占比）与 `WindRoseRadialAxis.Count`（原始小时计数）之间切换 `RadialAxis`，同心刻度环与花瓣会平滑缩放至新比例尺。

<Demo name="Percent vs Count radial axis" />

### 自定义风速区间、节（kn）与固定环刻度

自定义蒲福风级风格的 `Bins`（`WindRoseBin`）与显式配色，传入文本罗盘方向行（`"N"`..`"NW"`），配合 `Unit = "kn"` 以及固定的 `RadialMaximum = 30` / `RadialStep = 10`。

<Demo name="Custom speed bins, knots & fixed rings" />

### 扇区选择与方位读数

设置 `IsSelectionEnabled = true`，点击、轻触或按 `Enter` 即可用 2 px 前景色外框高亮选中花瓣（`SelectedIndex` / `OnSelectionChanged`），并输出角度范围、占比、小时数与众数风速区间。

<Demo name="Sector selection & directional readout" />

### 逐月实时播放

在一至十二月间循环切换 `Rows` 与 `Calm`，在单根阻尼弹簧上观察冬季偏北阵风与夏季西南海风在 16×6 片花瓣间的动态演替。

<Demo name="Live month-by-month playback" />

### 紧凑布局与空状态

当宽度低于 `360 px` 时，`WindRoseChart` 自动将标签间距收紧至 `CompactLabelGap`（`6 px`）并进一步稀疏方位标签；当观测数据与 `Calm` 均为空时，居中显示 `EmptyLabel` 并隐藏图例。

<Demo name="Compact & empty states" />

## 结构与状态

### 结构

1. **方位花瓣**：`SectorCount`（4–72）个扇区从 `StartAngle`（默认 `0°` 正北）起按 `SweepDirection`（默认顺时针）排布，内部由中心向外按风速区间逐层堆叠。
2. **同心频率刻度环**：自动选取整洁步长（`1, 2, 2.5 或 5 × 10ⁿ`，最多 5 环）或固定 `RadialMaximum` / `RadialStep`，沿扇区边界以表面色胶囊标注刻度值。
3. **中心静风圆盘（`HoleRatio`、`Calm`）**：显示静风读数的占比或数量（当 `RadialAxis` 为 `Percent` 时计入 100% 分母）。
4. **罗盘或角度标签**：`4`、`8`、`16`、`32` 扇区自动匹配本地化罗盘缩写，其他扇区数显示度数，或通过 `DirectionLabels` 自定义，并自动执行碰撞稀疏。
5. **交互式风速图例（`ShowLegend` / `IsLegendVisible`）**：使用顺序 OKLab 明度色带（或自定义 `WindRoseBin.Color`），支持悬停高亮对应风速层以及点击筛选隐藏指定风速区间。
6. **防遮挡 8 候选位提示框**：展示方位名称、总占比/计数以及各风速区间明细，自动选择不遮挡当前花瓣的最佳位置。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根容器，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。所有事件均为标准 C# 委托回调（`Action`、`Action<T>`）。

### 设计令牌

该组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

### 最佳实践

- 优先选择 `8` 或 `16` 个扇区搭配 `4` 至 `7` 个升序风速区间，兼顾方位分辨率与图例可读性。
- 将静风观测保留在 `Calm` 中而非强行归入正北；切换 `SectorCount` 时应使用 `WindRoseBinning.Bin` 对原始读数重新分箱，避免 `NNE` 等中间方向落错扇区。
- 在同一页面并排比较不同季节或气象站的风玫瑰图时，固定相同的 `Bins` 与 `RadialMaximum`。

## 动效

- **弹簧绽放与扇区重塑变形**：启用 `AnimateOnMount` 时花瓣从静风圆盘向外弹性生长；切换 `Rows`、`RadialAxis` 或 `SectorCount` 时每片花瓣平滑飞向新长度与新角度（切换扇区数时新花瓣由覆盖该方位的旧花瓣生长而来）。
- **聚光高亮与滑行提示框**：悬停或方向键遍历淡退非活跃扇区，并由 `UIClock` 驱动提示框在 `DrawingSurface` 上平滑跟随，每帧零 DOM 重建。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用绽放、变形与滑行动画；**Reduced** 立即落定几何并保留短暂入场淡入；**Off** 立即切换。

## 无障碍与键盘

- **语义角色**：风玫瑰画布使用 `role="group"`，以 `Label` 和当前扇区读数（`Reading`）作为 `aria-label`，并提供汇总静风占比与所有方位总计的 `Summary`。
- **非纯色提示**：风速区间在图例、提示框与读数中均有明确量程文字，且默认配色按明度递增排列；图例开关均带有 `aria-pressed`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` | 聚焦风玫瑰图（读取已选中或首个扇区），随后依次经过各风速图例开关。 |
| `ArrowRight` / `ArrowDown` | 顺时针读取屏幕上的下一个方位扇区。 |
| `ArrowLeft` / `ArrowUp` | 逆时针读取屏幕上的上一个方位扇区。 |
| `Home` / `End` | 跳转至第一个或最后一个方位扇区。 |
| `Enter` 或 `Space` | 触发 `OnItemInvoked`（开启 `IsSelectionEnabled` 时同时切换 `SelectedIndex`），或切换聚焦的图例风速区间。 |
| `Escape` | 清除当前扇区读数；若无活跃读数则清除 `SelectedIndex`。 |

## API 参考

`WindRoseChart` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ActiveIndex` | `int` | `-1` | 受控的当前读取扇区索引；`-1` 表示未激活。 |
| `AnimateOnMount` | `bool` | `true` | 启用动效时首次挂载是否从静风圆盘向外弹性绽放。 |
| `Calm` | `double` | `0` | 静风观测计数或百分比，显示在中心静风圆盘内并计入 100% 分母。 |
| `CompactLabelGap` | `double` | `6` | 宽度低于 `360 px` 时外环与方位标签之间的径向像素间隙。 |
| `Description` | `string?` | `null` | 渲染在 `Title` 下方的可选副标题说明。 |
| `EmptyLabel` | `string` | `"No data"` | 无正观测数据且无静风读数时居中的提示文案。 |
| `Frameless` | `bool` | `false` | 为 `true` 时省略外层卡片边框、背景与阴影以便无缝嵌入。 |
| `HoleRatio` | `double` | `0.18` | 中心静风圆盘半径占外环半径的比例。 |
| `IsLegendVisible` | `bool?` | `null` | `ShowLegend` 的官方 Arc 别名。 |
| `IsSelectionEnabled` | `bool` | `false` | 是否启用点击/轻触/`Enter` 扇区点选（以 2 px 前景色外框标出）。 |
| `Label` | `string?` | `null` | 面向辅助技术的图表无障碍名称（回退至 `Title` 或 `"Wind rose"`）。 |
| `LabelGap` | `double` | `10` | 外环与外围方位标签之间的径向像素间距。 |
| `LegendGap` | `double` | `14` | 风玫瑰与下方图例之间的垂直像素间距。 |
| `RadialAxis` | `WindRoseRadialAxis` | `Percent` | 径向刻度模式：全部观测占比（含静风）`Percent` 或原始计数 `Count`。 |
| `RadialMaximum` | `double` | `NaN` | 外环固定最大值（`NaN` 表示自动选取 `RadialStep` 的整洁倍数）。 |
| `RadialStep` | `double` | `NaN` | 环间固定步长（`NaN` 表示自动按 `1, 2, 2.5 或 5 × 10ⁿ` 选取，最多 5 环）。 |
| `SectorCount` | `int` | `16` | 方位扇区数量（`4..72`）；`4`、`8`、`16`、`32` 自动匹配罗盘方位缩写。 |
| `SectorFill` | `double` | `0.84` | 每片花瓣在其扇区角度槽位内的填充比例（`0..1`）。 |
| `SegmentCorner` | `double` | `2` | 堆叠风速区间带的圆角像素半径。 |
| `SegmentGap` | `double` | `2` | 花瓣内相邻风速区间带之间的径向像素间隙。 |
| `SelectedIndex` | `int` | `-1` | 受控的已选中扇区索引（无则为 `-1`）。 |
| `ShowLegend` | `bool` | `true` | 是否在玫瑰图下方显示交互式风速图例（设置 `IsLegendVisible` 时优先后者）。 |
| `Size` | `float` | `320` | 最大逻辑像素直径；空间不足时自动缩小避免方位标签被裁切。 |
| `StartAngle` | `double` | `0` | 扇区 0（正北）中心相对于 12 点钟顺时针方向的屏幕起始角度（度）。 |
| `SweepDirection` | `WindRoseSweepDirection` | `Clockwise` | 扇区绕中心扫掠的方向（`Clockwise` 或 `CounterClockwise`）。 |
| `Title` | `string?` | `null` | 显示在图表上方的可选可见标题。 |
| `TooltipGap` | `double` | `12` | 悬停花瓣与浮动提示框之间的像素间隙。 |
| `Unit` | `string` | `"m/s"` | 追加在自动生成风速区间标签后的单位文本。 |
| `Bins` | `IReadOnlyList<WindRoseBin>?` | `Default (0.5..10)` | 从内到外排列的风速区间定义（含 `Minimum`、可选 `Label` 与可选 `Color`）。 |
| `DirectionLabels` | `IReadOnlyList<string>?` | `null` | 从扇区 0 起逐扇区覆盖的自定义方位标签列表。 |
| `Records` | `IReadOnlyList<WindRoseRecord>?` | `null` | 可选的长格式方位记录 `(Direction, Bin, Value)`，会与 `Rows` 合并累加。 |
| `Rows` | `IReadOnlyList<WindRoseRow>` | `[]` | 宽格式方位行列表：每个方位一行，包含各风速区间对应的数值。 |
| `OnActiveIndexChanged` | `Action<int, int, WindRoseSector>?` | `null` | 悬停或键盘遍历改变 `(sectorIndex, binIndex, sector)` 时触发。 |
| `OnItemInvoked` | `Action<WindRoseItemInvokedEventArgs>?` | `null` | 通过点击、轻触、`Enter` 或 `Space` 选择扇区时触发。 |
| `OnSectorSelected` | `Action<WindRoseSector>?` | `null` | 扇区选中或取消选中时的兼容回调。 |
| `OnSelectionChanged` | `Action<WindRoseSelectionChangedEventArgs>?` | `null` | `CurrentSelectedIndex` 变化时触发。 |
| `ValueFormatter` | `Func<double, string>?` | `null` | 格式化环刻度、静风中心、提示框与无障碍读数中的数值。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的额外未匹配属性。 |
| `AnimatedMaximum` | `double` | `0` | 只读的当前插值后外环刻度最大值。 |
| `BinDimValue` | `double` | `0` | 只读的高亮单个风速区间时的归一化淡退进度（`0..1`）。 |
| `BinLabels` | `IReadOnlyList<string>` | `[]` | 只读的由内向外排序的已解析风速区间标签列表。 |
| `BuildCount` | `int` | `0` | 用于诊断的只读 `Build()` 调用次数。 |
| `CalmRadius` | `double` | `0` | 只读的中心静风圆盘计算逻辑像素半径。 |
| `CurrentActiveBin` | `int` | `-1` | 只读的当前悬停风速区间索引（无或键盘模式下为 `-1`）。 |
| `CurrentActiveIndex` | `int` | `-1` | 只读的当前读取扇区索引（无则为 `-1`）。 |
| `CurrentSelectedIndex` | `int` | `-1` | 只读的当前已选中扇区索引（无则为 `-1`）。 |
| `DimValue` | `double` | `0` | 只读的非活跃扇区归一化淡退进度（`0..1`）。 |
| `HighlightedBin` | `int` | `-1` | 只读的当前通过图例悬停或聚焦聚光的风速区间索引。 |
| `IsCompact` | `bool` | `false` | 只读标志，指示紧凑宽度模式（`<360 px`）是否生效。 |
| `IsEmpty` | `bool` | `true` | 只读标志，指示总观测数与静风数量是否均为零。 |
| `IsMorphing` | `bool` | `false` | 只读标志，指示花瓣或刻度环弹簧是否正在动画中。 |
| `IsMotionRunning` | `bool` | `false` | 只读标志，指示 `UIClock` 动画循环是否处于运行状态。 |
| `IsTooltipOpen` | `bool` | `false` | 只读标志，指示浮动明细提示框当前是否打开。 |
| `LabelStep` | `int` | `1` | 只读的碰撞稀疏后方位标签显示步长（`1`、`2`、`4` 或 `8`）。 |
| `Labels` | `IReadOnlyList<string>` | `[]` | 只读的围绕风玫瑰图的已解析方位标签列表。 |
| `Model` | `WindRoseModel` | `—` | 只读的扇区与风速区间聚合计算模型。 |
| `Reading` | `string?` | `null` | 只读的当前激活扇区无障碍读数（无则为 `null`）。 |
| `RebuildCount` | `int` | `0` | 只读的玫瑰图几何/模型重建次数。 |
| `RevealFadeValue` | `double` | `1` | 只读的入场淡入归一化进度（`0..1`）。 |
| `RingValues` | `IReadOnlyList<double>` | `[]` | 只读的同心刻度环数值数组。 |
| `RoseCenter` | `Point` | `default` | 只读的风玫瑰图圆心逻辑像素坐标。 |
| `RoseRadius` | `double` | `0` | 只读的风玫瑰图外环逻辑像素半径。 |
| `Sectors` | `IReadOnlyList<WindRoseSector>` | `[]` | 只读的已解析方位扇区描述列表，含总计、占比与角度边界。 |
| `Summary` | `string` | `""` | 只读的包含静风占比及每个方位总计的无障碍摘要。 |
| `TooltipLines` | `IReadOnlyList<string>` | `[]` | 只读的当前浮动提示框文本行列表。 |
| `TooltipPresence` | `double` | `0` | 只读的提示框淡入存在度进度（`0..1`）。 |
| `TooltipRect` | `Rect` | `default` | 只读的浮动提示框包围盒矩形。 |

## 配套类型

### `WindRoseBin` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Minimum` | `double` | `0` | 该风速区间的包含性下限（下一区间的 `Minimum` 即为其上限）。 |
| `Label` | `string?` | `null` | 显示在图例与提示框中的自定义标签（为 `null` 时结合 `Unit` 自动生成）。 |
| `Color` | `Color?` | `null` | 覆盖顺序 OKLab 速度渐变色的可选显式颜色。 |

### `WindRoseItemInvokedEventArgs` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Index` | `int` | `0` | 被激活方位扇区的零基索引。 |
| `Item` | `WindRoseSector` | `—` | 被激活方位对应的解析 `WindRoseSector` 描述对象。 |
| `Bin` | `int` | `-1` | 指针所在风速区间的零基索引（键盘触发时为 `-1`）。 |

### `WindRoseModel` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `SectorCount` | `int` | `0` | 模型中的方位扇区数量。 |
| `BinCount` | `int` | `0` | 模型中的风速区间数量。 |
| `Raw` | `double[]` | `[]` | 扁平化 `[sector * BinCount + bin]` 原始计数或数量数组。 |
| `Display` | `double[]` | `[]` | 按 `RadialAxis` 转换为百分比或计数后的展示数组。 |
| `Top` | `double[]` | `[]` | 每个 `[sector, bin]` 堆叠后的外缘累计值。 |
| `SectorTotals` | `double[]` | `[]` | 每个方位的原始观测总量。 |
| `SectorStacks` | `double[]` | `[]` | 经图例风速筛选后的每个方位可见堆叠总高度。 |
| `BinTotals` | `double[]` | `[]` | 可见风速区间各自在全图中的汇总值。 |
| `UnfilteredBinTotals` | `double[]` | `[]` | 图例筛选前各风速区间的原始汇总值。 |
| `Calm` | `double` | `0` | 原始静风数值。 |
| `CalmDisplay` | `double` | `0` | 按当前 `RadialAxis` 单位（百分比或计数）表示的静风值。 |
| `Total` | `double` | `0` | 所有扇区与 `Calm` 的总和。 |
| `MaxStack` | `double` | `0` | 所有扇区中最大的可见花瓣堆叠高度。 |
| `Maximum` | `double` | `0` | 解析后的外环刻度最大值。 |
| `Step` | `double` | `0` | 解析后的同心刻度环步长。 |
| `IsPercent` | `bool` | `true` | `RadialAxis` 为 `Percent` 时为 `true`。 |
| `IsEmpty` | `bool` | `true` | 总观测量与静风量均为零时为 `true`。 |

### `WindRoseRadialAxis` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Percent` | `0` | 占包含静风在内的全部观测读数的百分比（默认）。 |
| `Count` | `1` | 按原始提供的数量或计数绘制。 |

### `WindRoseRecord` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Direction` | `object?` | `null` | 罗盘度数数值或文本方向名称（如 `"SW"`）。 |
| `Bin` | `int` | `0` | 对应 `Bins` 的零基风速区间索引。 |
| `Value` | `double` | `0` | 计入该方位与风速区间的观测计数或数量。 |

### `WindRoseRow` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Direction` | `double` | `0` | 从正北顺时针计量的罗盘方位角度（`0..360`）。 |
| `Values` | `IReadOnlyList<double>` | `[]` | 由内到外按风速区间排列的数值集合（支持 `params double[]` 构造）。 |
| `DirectionText` | `string?` | `null` | 可选文本方位（如 `"NNE"`、`"SW"`、自定义标签或 `"225°"`），设置时优先于 `Direction`。 |

### `WindRoseSector` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Index` | `int` | `0` | 从扇区 0 顺时针排列的零基扇区索引。 |
| `Label` | `string` | `—` | 该扇区的本地化罗盘缩写或度数标签。 |
| `Direction` | `double` | `0` | 该扇区的中心方位角度（度）。 |
| `From` | `double` | `0` | 该扇区的起始角度边界（度）。 |
| `To` | `double` | `0` | 该扇区的结束角度边界（度）。 |
| `Values` | `IReadOnlyList<double>` | `[]` | 该扇区内各风速区间的展示数值列表。 |
| `Total` | `double` | `0` | 该扇区的总频率或总计数。 |
| `Share` | `double` | `0` | 落入该扇区的观测占全部观测的比例（`0..1`）。 |

### `WindRoseSelectionChangedEventArgs` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `OldIndex` | `int` | `-1` | 此前选中的扇区索引（无则为 `-1`）。 |
| `NewIndex` | `int` | `-1` | 新选中的扇区索引（清除时为 `-1`）。 |
| `OldItem` | `WindRoseSector?` | `null` | 此前选中的 `WindRoseSector`，无则为 `null`。 |
| `NewItem` | `WindRoseSector?` | `null` | 新选中的 `WindRoseSector`，无则为 `null`。 |

### `WindRoseSweepDirection` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Clockwise` | `0` | 扇区按顺时针方向排布（默认，与罗盘一致）。 |
| `CounterClockwise` | `1` | 扇区按逆时针方向排布。 |

## 相关组件

- [雷达图（Radar chart）](/arc/radar-chart)：每个维度只有一个数值的多系列对比网。
- [柱状图（Bar chart）](/arc/bar-chart)：需要精确比较且无环形顺序的线性柱图。
- [旭日图（Sunburst）](/arc/sunburst-chart)：多层级同心圆环嵌套占比图。
- [实时数据流（Realtime stream）](/arc/realtime-stream)：随连续时间滚动的风速/遥测流图。
- [活动热力图（Activity heatmap）](/arc/activity-heatmap)：展示两个循环维度交叉分布的网格热力图。

## 源码

- `src/AwA.Arc.AdvancedCharts/WindRoseChart.cs`
- NuGet 包：`AwAUI.Arc.AdvancedCharts`
