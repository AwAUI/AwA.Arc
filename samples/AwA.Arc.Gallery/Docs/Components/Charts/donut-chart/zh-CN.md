---
title: "环形图"
summary: "带中心指标读数、自动合并“其他”小项与同步交互图例的分段圆环图。"
---

<Demo name="Visits by source" />

## 何时使用

`DonutChart` 展示单一整体如何划分为两到六个组成部分。圆环让人一眼看清比例构成，同步的 `DonutChartLegend` 图例列出每一项的精确数值与占比，圆环中心则在静止时显示总计、悬停或固定时切换为对应扇区读数。

- **营销概览中的访问来源**：直观呈现周访问量在 Search、Direct、Social、Email 等渠道间的占比，低于 `GroupBelow` 阈值的小份额自动折叠进 `Other`，避免出现难以辨认的细条。
- **财务支出分类审阅**：将月度开支按人力、云主机、营销与软件拆解，启用 `LegendAction="DonutLegendAction.Select"` 后可在图例中固定某一类别并持续对比中心占比。
- **管理控制台中的存储占用**：展示各项目的空间份额，管理员可通过图例切换隐藏某项（`DonutLegendAction.Toggle`），观察剩余分区的比例重算。
- **支持面板中的工单状态占比**：在切换本月与本季度数据时，现有扇区直接沿圆弧平滑形变到新角度，无需重建圆环。

## 何时不用

- **超过六类或需要精确排名对比**：类别较多或需要精确比较长度时，请使用[柱状图](/arc/bar-chart)。
- **单一指标对照阈值或配额上限**：请使用[仪表盘](/arc/gauge)展示区间阈值，或使用[用量表](/arc/usage-meter)展示配额消耗。
- **展示构成比例随时间的变化**：需要查看各份额跨周期走势时，请使用[河流图](/arc/streamgraph)或[折线图](/arc/line-chart)。
- **按百分格点计数的占比对比**：请使用[华夫饼图](/arc/waffle-chart)，以百格单元直观数出百分比。
- **需要下钻浏览的多层嵌套构成**：请使用[矩形树图](/arc/treemap)。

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

<DonutChart Label="按来源统计访问量"
            TotalLabel="Total"
            Unit="visits"
            Data="@_sources"
            HiddenKeys="@_hiddenKeys.Value"
            OnHiddenKeysChanged="@(keys => _hiddenKeys.Value = keys)" />

@code {
    readonly ChartDatum[] _sources = DonutChartDemo.VisitsBySource;
    readonly State<IReadOnlyList<string>> _hiddenKeys = new(Array.Empty<string>());
}
```

### C# 代码用法

```csharp
var donut = new DonutChart
{
    Label = "按类别统计支出",
    TotalLabel = "Total",
    Unit = "USD",
    LegendAction = DonutLegendAction.Select,
    ActiveKey = "cloud",
    ValueFormatter = v => $"${v:#,##0}",
    Data =
    [
        new ChartDatum("Salaries", 9800),
        new ChartDatum("Cloud hosting", 4120),
        new ChartDatum("Marketing", 2250),
        new ChartDatum("Software", 1350),
        new ChartDatum("Office", 640),
        new ChartDatum("Travel", 380),
    ],
    OnActiveKeyChanged = key => Console.WriteLine($"Pinned slice: {key}"),
};
```

## 示例

### 选择模式（固定扇区）

将 `LegendAction` 设为 `DonutLegendAction.Select` 后，点击图例行或圆环扇区即可固定 `ActiveKey`，同时悬停其他条目仍可平滑预览而不清除固定状态。

<Demo name="Select mode (pinned slice)" />

### 纯圆环模式

隐藏图例（`ShowLegend = false`）并覆盖 `CenterValue` / `CenterLabel` 以构建紧凑配额环；纯圆环依然支持方向键、`Enter` 与 `Escape` 键盘导航。

<Demo name="Ring only" />

### 空状态

当不存在任何正值数据时，`DonutChart` 呈现柔和的静音灰底圆环，并在正中央居中显示可自定义的 `EmptyLabel`。

<Demo name="Empty state" />

## 结构与状态

`DonutChart` 在保留式 `DrawingSurface` 上完成自绘，入场、悬停外扩与图例切换期间 `BuildCount` 保持恒定且零 DOM 重建：

1. **圆环本体**（`Size` / `Diameter` 默认 208 px，`Thickness` / `RingThickness` 默认 24 px）：带平行间隙与圆角倒角的扇环分段，在窄容器中按比例缩小。
2. **中心读数区**：三行等高信息——静止时展示 `TotalLabel`、格式化总量（或 `CenterValue` / `CenterLabel` 覆盖）以及 `Unit`；悬停或固定扇区时通过滚轮过渡切换为扇区标签、数值及占比（极小正占比显示 `"<1%"`）。
3. **同步图例**（`ShowLegend`）：容器宽度 `>= 460 px` 时并排显示在右侧，窄于该宽度时堆叠在圆环下方；支持 `Toggle` 显示/隐藏（禁止隐藏最后一个可见分段）与 `Select` 固定模式。
4. **自动“其他”分组**（`GroupBelow` 默认 0.04、`MaxSegments` 默认 6、`OtherLabel` 默认 `"Other"`）：当至少有两项低于比例阈值或超出最大段数时合并为 `Other`，并在提示与播报中列出具体 `Members`。

### 组合与通用外壳属性

所有 AwA.Arc 控件均支持 AwAUI 的通用组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **首次进入**：`AnimateOnMount = true` 时，各扇区从 12 点钟方向按错落弹簧顺时针扫出。
- **数据集与显隐切换**：已有扇区从当前起止角度平滑形变到新位置，新增扇区展开出现，隐藏扇区平滑收缩归零。
- **悬停与聚焦外扩**：当前激活扇区沿径向向外弹出（+4 px 外移与 +2 px 增厚）并轻微淡化其余扇区，中心读数同步滚动切换。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放扫入、径向外扩与数字滚动；**Reduced** 与 **Off** 立即落位于最终角度与文本。所有计时由 `UIClock` 驱动。

## 无障碍与键盘

- 当 `ShowLegend = false` 时，圆环画布暴露 `role="group"`、`aria-roledescription="donut chart"` 及方向键探索提示 `aria-label`。
- 当 `ShowLegend = true` 时，每一行图例均可键盘聚焦并包含标签、数值、占比与隐藏/选中状态，同时提供完整的无障碍 `Summary` 与 `DataTableText`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在图例行之间切换焦点（隐藏图例时直接聚焦圆环画布）。 |
| `ArrowDown` / `ArrowRight` | 移动到下一个可见图例行或圆环扇区（到末尾回绕）。 |
| `ArrowUp` / `ArrowLeft` | 移动到上一个可见图例行或圆环扇区（到开头回绕）。 |
| `Home` / `End` | 跳至第一个或最后一个可见扇区。 |
| `Enter` / `Space` | 在 `Toggle` 模式下切换显隐（保留最后一项不可隐藏）；在 `Select` 模式下固定或取消 `ActiveKey`。 |
| `Escape` | 清除悬停/聚焦预览并解除已固定的扇区。 |

## 响应式与性能说明

- **响应式**：`DonutChart` 测量自身宽度，在 `>= 460 px` 时左右并排展示圆环与图例，低于 `460 px` 时自动将图例堆叠到圆环下方，并在窄卡片内等比缩小圆环尺寸。
- **性能**：极坐标扇环命中测试与圆弧路径绘制均在 `DrawingSurface.PaintSurface` 中直接执行，全程零 DOM 重建与多余堆内存分配。

## API 参考

`DonutChart` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ActiveKey` | `string?` | `null` | 受控或初始固定的扇区键。 |
| `AnimateOnMount` | `bool` | `true` | 在 `Full` 动效模式下，挂载时播放错落弹簧扫出动画。 |
| `CenterLabel` | `string?` | `null` | 静止时的中心标题（非空时覆盖 `TotalLabel`）。 |
| `CenterValue` | `string?` | `null` | 无激活扇区时中心数字的可选自定义覆盖文本。 |
| `Diameter` | `double` | `208` | `Size` 的别名属性。 |
| `EmptyLabel` | `string` | `"No data yet"` | 无正值数据时居中显示的占位文案。 |
| `Frameless` | `bool` | `false` | 为 true 时省略外层默认卡片边框、背景与阴影，便于无缝嵌入。 |
| `GroupBelow` | `double` | `0.04` | 占比低于该阈值的项在满足至少两项时自动合并进 `"Other"`。 |
| `Label` | `string?` | `null` | 用于 ARIA 标签与 `Summary` 的无障碍图表名称。 |
| `LegendAction` | `DonutLegendAction` | `Toggle` | 点击图例行时的行为：切换显隐（`Toggle`）或固定选中（`Select`）。 |
| `MaxSegments` | `int` | `6` | 最大绘制扇区数（含 `"Other"`）。 |
| `OtherLabel` | `string` | `"Other"` | 合并小项分段的显示标签。 |
| `RingThickness` | `double` | `24` | `Thickness` 的别名属性。 |
| `ShowLegend` | `bool` | `true` | 是否显示同步交互式 `DonutChartLegend` 图例。 |
| `ShowTooltip` | `bool` | `true` | 悬停扇区时是否在圆环中心显示实时读数预览。 |
| `Size` | `float` | `208` | 圆环外径（逻辑像素）。 |
| `Thickness` | `float` | `24` | 圆环环带厚度（逻辑像素）。 |
| `TotalLabel` | `string` | `"Total"` | 静止状态下显示在总计数字上方的标签。 |
| `Unit` | `string?` | `null` | 显示在中心总计下方及屏幕阅读器播报中的单位名词。 |
| `Data` | `IReadOnlyList<ChartDatum>` | `[]` | 圆环分段数据集合（标签、数值与可选自定义颜色）。 |
| `HiddenKeys` | `IReadOnlyList<string>?` | `null` | 受控或初始隐藏的扇区键列表。 |
| `OnActiveKeyChanged` | `Action<string>?` | `null` | 固定选中的扇区键发生改变时触发。 |
| `OnHiddenKeysChanged` | `Action<IReadOnlyList<string>>?` | `null` | 图例切换显示或隐藏扇区时触发。 |
| `OnSliceClick` | `Action<DonutChartSlice>?` | `null` | 点击圆环上的某个扇区时触发。 |
| `ValueFormatter` | `Func<double, string>?` | `null` | 中心读数与图例数值的自定义格式化委托（默认 `en-US` 千分位分组）。 |
| `Class` | `string?` | `null` | 合并到根容器的附加 Tailwind CSS 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |
| `Announcement` | `string?` | `—` | 只读属性，返回当前激活或切换扇区的无障碍状态播报句子。 |
| `BuildCount` | `int` | `—` | 诊断计数，记录 `Build()` 执行次数（悬停、外扩与重排期间保持不变）。 |
| `CenterLabelText` | `string` | `—` | 只读属性，返回当前圆环中心首行解析后的标签文本。 |
| `CenterMetaText` | `string` | `—` | 只读属性，返回当前圆环中心底部的单位或占比文本。 |
| `CenterValueText` | `string` | `—` | 只读属性，返回当前圆环中心显示的格式化数值文本。 |
| `CurrentActiveKey` | `string?` | `—` | 只读属性，返回当前固定或激活的扇区键。 |
| `CurrentHiddenKeys` | `IReadOnlyList<string>` | `—` | 只读属性，返回当前已隐藏的扇区键列表。 |
| `CurrentKey` | `string?` | `—` | 只读属性，返回当前悬停或键盘聚焦的扇区键。 |
| `DataTableText` | `string` | `—` | 只读属性，返回制表符分隔的可见扇区、数值与占比文本表。 |
| `IsAnimating` | `bool` | `—` | 只读属性，指示圆弧或中心读数弹簧是否仍在运动中。 |
| `LegendBuildCount` | `int` | `—` | 诊断计数，记录 `DonutChartLegend` 重建次数。 |
| `LegendPaintCount` | `int` | `—` | 诊断计数，记录 `DonutChartLegend` 重绘次数。 |
| `PaintCount` | `int` | `—` | 诊断计数，记录圆环 `DrawingSurface` 重绘次数。 |
| `Slices` | `IReadOnlyList<DonutChartSlice>` | `—` | 只读属性，返回经过 `"Other"` 合并与隐藏过滤后的可见扇区列表。 |
| `Summary` | `string` | `—` | 只读属性，返回列举总量与各扇区占比的无障碍摘要。 |
| `Total` | `double` | `—` | 只读属性，返回所有可见正值扇区的总和。 |

## 配套类型

### `ChartDatum`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 显示在图例、中心读数与提示中的分段名称。 |
| `Value` | `double` | `—` | 分段的正数数值（零或负数会被忽略）。 |
| `Color` | `Color?` | `—` | 可选显式颜色，覆盖主题调色板。 |

### `DonutChartSlice`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | 标识该扇区的稳定键（对应 `ActiveKey` 与 `HiddenKeys`）。 |
| `Label` | `string` | `—` | 显示在图例与中心读数区的名称。 |
| `Value` | `double` | `—` | 该扇区聚合后的正数值。 |
| `Color` | `Color?` | `—` | 解析或显式指定的扇区颜色。 |
| `DataIndex` | `int` | `—` | 在源 `Data` 集合中的从零索引（合并后的 `"Other"` 为 `-1`）。 |
| `Members` | `IReadOnlyList<DonutSliceMember>?` | `—` | 当扇区为合并的 `"Other"` 时，包含的原始子项列表。 |

### `DonutLegendAction`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Toggle` | `0` | 显示或隐藏对应扇区，其余扇区沿圆环平滑重新分配。 |
| `Select` | `1` | 将对应扇区固定或取消固定为当前选中项（`ActiveKey`）。 |

### `DonutSliceMember`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | 被合并子数据项的稳定键。 |
| `Label` | `string` | `—` | 被合并子数据项的显示名称。 |
| `Value` | `double` | `—` | 被合并子数据项的数值。 |

## 相关组件

- [柱状图](/arc/bar-chart)：当分类超过六个或需要精确比较绝对数值时使用。
- [分段条形图](/arc/split-bar)：仅占 44 px 高度的单行 100% 比例构成条。
- [华夫饼图](/arc/waffle-chart)：以 100 个单元格直观数出占比份额。
- [矩形树图](/arc/treemap)：支持层级下钻的方形化面积树图。
- [仪表盘](/arc/gauge)：展示单个读数在已知区间及阈值范围内的位置。

## 源码

- `src/AwA.Arc.Charts/Charts/DonutChart.cs`
- NuGet 包：`AwAUI.Arc`
