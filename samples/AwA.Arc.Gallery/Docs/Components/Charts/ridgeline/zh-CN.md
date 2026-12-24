---
title: "山脊图"
summary: "带 Silverman 核密度带宽、中位数 OKLab 着色、Q1–Q3 悬浮透镜与弹簧形变的重叠分布山脊图。"
---

<Demo name="Distributions by month" />

## 何时使用

`Ridgeline` 用于在同一数值域上并排比较四组及以上分布的形态、离散度、偏态与多峰特征。每个 `RidgelineSeries` 基于高斯核密度估计（KDE）在共享的 96 点网格上采样，数据集切换时所有曲线原地平滑形变；悬停或键盘导航会将对应山脊向上抬起，展示其中位数线、Q1–Q3 四分位区间阴影以及累积百分位游标。

- **按月气温或能源需求分布**：在固定 `−5°C` 至 `35°C` 值域上对比不同城市（如 `Zurich` 与 `Lisbon`）全年月度最高温分布，切换数据集时坐标轴保持稳定。
- **跨地区服务响应时间分布**：清晰揭露被单一中位数掩盖的双峰长尾（例如亚太区在 250 ms 附近存在的第二批慢请求峰）。
- **订单金额或工单解决时长分群**：直观比较不同客群或团队的长尾拖尾程度与峰值集中度。
- **纯粹多峰形态对比**：关闭中位数着色（`IsTinted = false`）并微调 `Overlap` 与 `Bandwidth`，在不暗示排序关系的前提下观察精细的多峰结构。

## 何时不用

- **每组只需比较一个汇总均值或总量**：请使用[柱状图](/arc/bar-chart)。
- **每组有效样本不足约 20 个**：样本过少时 KDE 曲线噪声较大，建议改用[柱状图](/arc/bar-chart)或[表格](/arc/table)呈现汇总指标。
- **展示单个指标随时间推移的走势**：横轴为时间而非观测值大小时，请使用[折线图](/arc/line-chart)。
- **按日历星期与周次查看每日频次**：请使用[活动热力图](/arc/activity-heatmap)。
- **展示单一整体划分为若干占比份额**：请使用[环形图](/arc/donut-chart)。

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

<Ridgeline Label="苏黎世每日最高气温"
           Unit="°C"
           DomainMinimum="-5"
           DomainMaximum="35"
           Series="@_months"
           ActiveId="@_activeId.Value"
           OnActiveChanged="@((id, _) => _activeId.Value = id)" />

@code {
    readonly RidgelineSeries[] _months = RidgelineDemo.ZurichHighs;
    readonly State<string?> _activeId = new(null);
}
```

### C# 代码用法

```csharp
var ridgeline = new Ridgeline
{
    Label = "各地区响应时间",
    IsTinted = false,
    RowHeight = 36,
    Overlap = 1.8,
    DomainMinimum = 0,
    DomainMaximum = 400,
    ValueFormatter = v => $"{v:0} ms",
    Series = RidgelineDemo.RegionResponseTimes,
    OnActiveChanged = (id, series) => Console.WriteLine($"{id}: {series?.Values.Count ?? 0} samples"),
};
```

## 示例

### 无着色模式

当各分组权重相同、关注重点是分布形状本身时关闭中位数着色（`IsTinted = false`）——此处展示三个地区的响应时间分布，其中慢请求长尾形成明显第二峰。

<Demo name="Untinted" />

### 重叠度、带宽与中位数参考线

调节垂直重叠系数 `Overlap`、开关 `ShowMedian` 参考线，或手动覆盖 Silverman 经验带宽 `Bandwidth` 以洞察精细的多峰分布细节。

<Demo name="Overlap, bandwidth & median guides" />

## 结构与状态

`Ridgeline` 在保留式 `DrawingSurface` 上自绘所有分布山脊，动画期间零 DOM 重建：

1. **行标签列**（`RidgelineSeries.Label`）：绘制在左侧边栏（宽 52 px，容器窄于 420 px 时收窄至 36 px），空间不足时自动省略截断。
2. **高斯核密度曲线**（`Series`、`Overlap`、`RowHeight`、`Bandwidth`）：所有组在共享 96 点值域网格上通过 Silverman 法则（或显式 `Bandwidth`）计算密度；最高峰向上方延伸 `Overlap × RowHeight`。
3. **中位数 OKLab 着色与色阶**（`IsTinted`、`ShowMedian`）：按每组中位数在 OKLab 中着色，并在坐标轴下方右对齐展示 5 档 `"Median"` 色阶。
4. **抬起透镜与读数游标**（`Lift` 默认 6 px）：悬停或聚焦某条山脊时将其向上抬起副本，高亮其 Q1–Q3 四分位中间区间、标出中位数，并沿游标 `CursorValue` 实时报告累积百分位数。
5. **悬浮提示与数值轴**（`AxisHeight` 28 px、`TickSpacing` 72 px）：按 `ValueFormatter` / `Unit` 格式化坐标轴刻度，并配合弹簧滑移提示卡显示中位数、四分位区间、极值与游标百分位。

### 数据格式要点

请在 `RidgelineSeries.Values` 中传入原始有限观测值（非有限值会被跳过，请勿传入预分箱直方图），并确保 `Id` 在 `Series` 内唯一，以便数据集切换时同组山脊平稳形变。若需切换城市或对比周次，建议固定 `DomainMinimum` 与 `DomainMaximum` 以稳住坐标轴。

### 组合与通用外壳属性

所有 AwA.Arc 控件均支持 AwAUI 的通用组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **首次进入**：挂载时山脊行自上而下依次滚入呈现。
- **数据集与值域形变**：当 `Series` 或值域边界变更时，每条曲线在共享 96 点网格上重新采样并通过 0.7 秒平滑弹簧膨胀、滑移或分裂过渡。
- **山脊抬起与提示卡**：悬停或键盘选中某条山脊时向上抬起 `Lift` 像素，悬浮提示卡在画布边界内通过弹簧平滑滑移跟随。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放逐行入场、0.7 秒曲线形变与提示框弹簧；**Reduced** 与 **Off** 立即落位最终曲线与抬起状态。所有计时由 `UIClock` 驱动。

## 无障碍与键盘

- 画布暴露 `role="img"`、`aria-label`（取自 `Label` 或 `Title`）以及绑定到 `Summary` 的 `aria-description`（列举每条山脊的中位数、四分位区间、极值范围与样本量）。
- 切换山脊或移动游标时实时更新 `Reading`，播报当前分组统计量与累积百分位。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 移入或移出山脊图焦点（无有效观测值时自动跳过）。 |
| `ArrowUp` / `ArrowDown` | 抬起上一条或下一条山脊（静止状态下首次按键抬起第一条）。 |
| `ArrowLeft` / `ArrowRight` | 沿当前激活山脊的数值轴按一个刻度步长左右移动读数游标。 |
| `Home` / `End` | 抬起堆叠中的第一条或最后一条山脊。 |
| `Escape` | 放下抬起的山脊并清除读数游标。 |

## 响应式与性能说明

- **响应式**：容器宽度低于 420 px 时，左侧行标签边栏由 52 px 自动收窄为 36 px 并带省略号裁剪；提示框最小宽度为 170 px 且始终约束在绘图区之内。
- **性能**：高斯 KDE 核密度计算仅在 `Series` 或值域变化时执行一次；形变与游标滑查期间仅做轻量 96 点插值并在 `DrawingSurface.PaintSurface` 中一次绘制，零 DOM 重建。

## API 参考

`Ridgeline` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ActiveId` | `string?` | `null` | 可选受控的当前抬起山脊 `Id`。 |
| `AxisHeight` | `double` | `28` | 最末行下方预留给 X 轴刻度与标签的高度（逻辑像素）。 |
| `Bandwidth` | `double?` | `Auto (Silverman)` | 值单位下的手动高斯核带宽；为 null 时按系列自动应用 Silverman 规则。 |
| `Description` | `string?` | `null` | 显示在 `Title` 下方的可选副标题。 |
| `DomainMaximum` | `double` | `NaN` | 固定数值轴上限（`NaN` 表示由数据自动计算）。 |
| `DomainMinimum` | `double` | `NaN` | 固定数值轴下限（`NaN` 表示自动计算并预留 2.5 倍带宽余量）。 |
| `EmptyLabel` | `string` | `"No data yet"` | 所有系列均无有限观测值时居中显示的占位文本。 |
| `Height` | `float` | `160` | 可选显式高度（逻辑像素）；未设置时按行数、重叠度、坐标轴与色阶自动计算。 |
| `IsTinted` | `bool` | `true` | 是否按中位数在 OKLab 中着色，并在右下角显示 5 档中位数色阶。 |
| `Label` | `string?` | `null` | 无障碍图表名称（如 `"Daily highs in Zurich"`），未设置时回退到 `Title`。 |
| `Lift` | `double` | `6` | 悬停或键盘选中山脊向上抬起的偏移量（像素）。 |
| `Overlap` | `double` | `2.4` | 最高密度峰向上侵入上方行高的倍数。 |
| `RowHeight` | `double` | `30` | 每行山脊的垂直行高（逻辑像素）。 |
| `ShowCard` | `bool` | `false` | 即使 `Title` 和 `Description` 为空，也强制外层包裹 Arc 表面卡片。 |
| `ShowMedian` | `bool` | `true` | 是否在静止与抬起的山脊上绘制垂直中位数参考线。 |
| `TickSpacing` | `double` | `72` | X 轴相邻刻度之间的期望像素间距。 |
| `Title` | `string?` | `null` | 可选卡片主标题。 |
| `Unit` | `string?` | `null` | 附加在默认格式化数值后的单位后缀（如 `"°C"`）。 |
| `Width` | `float` | `560` | 可选显式宽度（逻辑像素）；无约束时回退 560 px，通常自动填满容器。 |
| `Series` | `IReadOnlyList<RidgelineSeries>` | `[]` | 从上到下按高斯核密度曲线绘制的原始观测值分组列表。 |
| `FormatValue` | `Func<double, string>?` | `null` | `ValueFormatter` 的向后兼容别名。 |
| `OnActiveChanged` | `Action<string, RidgelineSeries>?` | `null` | 当前激活/抬起的山脊发生切换时触发。 |
| `ValueFormatter` | `Func<double, string>?` | `null` | 坐标轴刻度、提示卡与无障碍文本的自定义格式化委托（优先于 `FormatValue`）。 |
| `Class` | `string?` | `null` | 合并到组件根节点的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |
| `CurrentActiveId` | `string?` | `—` | 只读属性，返回当前实际抬起山脊的 `Id`（无则 null）。 |
| `CursorValue` | `double?` | `—` | 只读属性，返回当前读数游标对应的 X 轴数值（未激活时为 null）。 |
| `Domain` | `ValueTuple<double, double>` | `—` | 只读属性，返回当前解析后的 `(Min, Max)` 数值轴边界。 |
| `IsMorphing` | `bool` | `—` | 只读属性，指示数据集或值域形变弹簧是否正在运行。 |
| `Reading` | `string?` | `—` | 只读属性，返回当前抬起山脊及游标累积百分位的实时无障碍文本。 |
| `Summary` | `string` | `—` | 只读属性，列举每条山脊的中位数、四分位区间、极值范围与样本数量。 |

## 配套类型

### `RidgelineSeries`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 跨数据集更新时匹配并形变同一条山脊的唯一标识。 |
| `Label` | `string` | `—` | 显示在左侧行边栏、提示框与摘要中的分组名称。 |
| `Values` | `IReadOnlyList<double>` | `—` | 用于计算高斯 KDE 密度曲线的原始有限数值观测序列。 |
| `Color` | `Color?` | `—` | 可选显式填充/描边颜色，覆盖默认 OKLab 中位数着色。 |

## 相关组件

- [柱状图](/arc/bar-chart)：每组只需比较一个汇总数值而非完整分布时使用。
- [折线图](/arc/line-chart)：沿时间轴追踪连续指标变化。
- [河流图](/arc/streamgraph)：展示各堆叠层总量随时间流逝的变化。
- [活动热力图](/arc/activity-heatmap)：按 7 行日历网格检视每日计数。

## 源码

- `src/AwA.Arc.Charts/Charts/Ridgeline.cs`
- NuGet 包：`AwAUI.Arc`
