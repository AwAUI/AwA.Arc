---
title: "河流图"
summary: "支持 Wiggle/Silhouette/Zero 基线模式、161 点跨范围形变、直接内联标签与分层隔离的堆叠河流图。"
---

<Demo name="Support tickets by topic" />

## 何时使用

`Streamgraph` 将总量随时间变化的内部构成绘制为沿共享时间轴流动的堆叠带状层。每个 `StreamSeries` 占据其中一层，让读者一眼同时感知总体规模膨胀与各分支比例起伏；悬停或使用方向键即可隔离单独一层，逐周检视精确读数。

- **运营评审中按主题统计的工单流**：将 `Billing`、`Login`、`Performance`、`Integrations` 与 `Mobile` 按 12、26 或 52 周堆叠，版本发布后性能工单层的膨胀趋势一目了然。
- **按获客渠道统计的流量流向**：追踪搜索、社交、邮件、推荐与直接访问在推广期间的消长，通过交互图例一键隐藏干扰层。
- **SaaS 按套餐分层的 MRR 演变**：使用 `StreamOffset.Silhouette` 或 `StreamOffset.Zero` 直观呈现 Starter、Growth 与 Enterprise 层级收入的升级浪潮。
- **商品品类的季节性需求波动**：开启 `ShowDirectLabels = true` 后，较宽层会自动在最厚位置渲染带表面色光晕的直接标签。

## 何时不用

- **需要同一基线上精确对比两条曲线绝对值**：请使用[折线图](/arc/line-chart)。
- **数据包含负值（如净流入或盈亏）**：堆叠层要求非负数值，请使用[折线图](/arc/line-chart)。
- **少量离散季度或地区数值对比**：请使用[柱状图](/arc/bar-chart)。
- **仅展示某一静态时刻的整体构成占比**：请使用[环形图](/arc/donut-chart)或[分段条形图](/arc/split-bar)。
- **对比多个分组的观测样本密度分布**：请使用[山脊图](/arc/ridgeline)。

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

<Streamgraph Label="按主题统计的支持工单"
             Unit="tickets"
             CategoryLabel="Week"
             Offset="StreamOffset.Wiggle"
             ShowDirectLabels="true"
             Labels="@_labels"
             Series="@_series"
             HiddenSeries="@_hidden.Value"
             OnHiddenSeriesChanged="@(keys => _hidden.Value = keys)" />

@code {
    readonly (string[] Labels, StreamSeries[] Series) _data = StreamgraphDemo.BuildTopicsData(26);
    string[] _labels => _data.Labels;
    StreamSeries[] _series => _data.Series;
    readonly State<IReadOnlyList<string>> _hidden = new(Array.Empty<string>());
}
```

### C# 代码用法

```csharp
var stream = new Streamgraph
{
    Title = "各套餐月度经常性收入 ($K)",
    Unit = "k",
    Offset = StreamOffset.Silhouette,
    AnimateReveal = true,
    FormatValue = v => $"${v:0}K",
    Labels = ["Jan", "Feb", "Mar", "Apr", "May", "Jun"],
    Series =
    [
        new StreamSeries("enterprise", "Enterprise", [42, 46, 51, 56, 62, 68]),
        new StreamSeries("growth", "Growth", [34, 38, 41, 44, 48, 52]),
        new StreamSeries("starter", "Starter", [26, 28, 30, 29, 32, 34]),
    ],
};
```

## 示例

### 基线堆叠模式对比

对比 Byron & Wattenberg `StreamOffset.Wiggle`（最小斜率方差且水平校准）、`StreamOffset.Silhouette`（围绕水平中线对称居中）与 `StreamOffset.Zero`（从底部零基线按声明顺序堆叠）。

<Demo name="Baseline stacking modes" />

### 直接标签、自定义格式与膨胀入场

当层厚度达到 `>= 19 px` 时，图层名称会带表面色光晕直接标注在最宽处；开启 `AnimateReveal = true` 可重播 0.9 秒中心细线向外膨胀的入场动画，并配合 `FormatValue` 自定义数值格式。

<Demo name="Direct labels, custom formatting & reveal swell" />

## 结构与状态

`Streamgraph` 基于保留式 `DrawingSurface` 完成自绘，动画期间零 DOM 重建：

1. **图例栏**（`ShowLegend`）：位于绘图区上方的方形色块胶囊，支持悬停预览隔离（`ActiveSeriesKey`）与点击显隐切换（`HiddenSeries` / `OnHiddenSeriesChanged`）。
2. **堆叠流层**（`Height` / `PlotHeight` 默认 260 px、`Offset`）：绘制 3 至 8 条非负 `StreamSeries`，相邻层之间保留 2 px 表面色间隙，按由内向外（`Wiggle`/`Silhouette`）或自下而上（`Zero`）方式堆叠。
3. **直接内联标签**（`ShowDirectLabels`）：在厚度 `>= 19 px` 且空间充足的流层最宽处绘制带光晕的层名称。
4. **十字准线与悬浮提示卡**：滑查时 1 px 准线与多行提示卡沿弹簧跟随，高亮当前隔离层并显示可见总计。
5. **时间/分类轴**（`ShowXAxis`）：绘图区下方 26 px 高的无碰撞刻度行，始终确保最新日期标签可见。

### 组合与通用外壳属性

所有 AwA.Arc 控件均支持 AwAUI 的通用组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **首次进入**：`AnimateReveal = true` 时，河流从中心细线沿 0.9 秒无过冲长弹簧向外膨胀成形。
- **范围与层切换**：任意长度的时间范围都在共享 161 点单调三次网格上重采样并平滑形变；被隐藏的层平稳收缩为零，相邻层自然合拢填补空位。
- **隔离与滑查**：悬停或键盘定位时柔和淡化非当前层，十字准线与提示框沿弹簧跟随移动。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放中心膨胀、161 点形变与物理弹簧；**Reduced** 立即落位各层路径并保留短促淡入过渡；**Off** 立即跳转。所有计时由 `UIClock` 驱动。

## 无障碍与键盘

- 绘图区宿主暴露包含左右切时、上下切层提示的 `aria-label`，并实时更新包含当前周、隔离层数值、可见层数与总量的 `Announcement`。
- 图例切换按钮暴露 `aria-pressed` 反映显示/隐藏状态，装饰性色块标记 `aria-hidden="true"`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在图例切换按钮与河流绘图区之间移动焦点。 |
| `ArrowLeft` / `ArrowRight` | 向左或向右移动滑查游标一个时间步长（静止时按 `ArrowRight` 落在最新点）。 |
| `ArrowUp` / `ArrowDown` | 在当前时间步长内按系列顺序上下切换隔离高亮层。 |
| `PageUp` / `PageDown` | 向前或向后跳跃约六分之一的跨度。 |
| `Home` / `End` | 跳至第一个或最后一个分类时间点。 |
| `Enter` / `Space` | 在图例按钮上显示或隐藏对应流层。 |
| `Escape` | 清除当前滑查游标与流层隔离状态。 |

## 响应式与性能说明

- **响应式**：保持 `Width = 0` 即可自适应容器宽度；过窄流层（`< 19 px`）会自动隐藏直接标签，完整信息保留在图例与悬浮提示框中。
- **性能**：161 点单调三次重采样仅在数据变更时计算一次，3 至 8 层流图在 `DrawingSurface.PaintSurface` 内以 60 fps 流畅渲染且零 DOM 重建。

## API 参考

`Streamgraph` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AnimateReveal` | `bool` | `false` | 为 true 时挂载播放从中心细线向外膨胀的 `0.9 s` 弹簧入场动画。 |
| `CategoryLabel` | `string?` | `null` | 可选分类轴名称（如 `"Week"`）。 |
| `Description` | `string?` | `null` | 显示在 `Title` 下方的可选副标题。 |
| `EmptyLabel` | `string` | `"No data"` | 无数据时显示的占位文案。 |
| `Height` | `float` | `260` | 河流绘图区高度（逻辑像素）。 |
| `Label` | `string?` | `null` | 面向辅助技术的无障碍图表名称。 |
| `Offset` | `StreamOffset` | `Wiggle` | 基线堆叠求解器：`Wiggle`（Byron & Wattenberg 平整摆动）、`Silhouette`（对称居中）或 `Zero`（平底零基线）。 |
| `PlotHeight` | `float` | `260` | `Height` 的别名属性。 |
| `ShowDirectLabels` | `bool` | `true` | 是否在厚度 `>= 19 px` 的流层最宽处绘制带光晕的直接名称。 |
| `ShowFrame` | `bool?` | `null` | 设置 `Title` 或 `Description` 时默认包裹卡片边框；设为 `false` 强制无框渲染。 |
| `ShowLegend` | `bool` | `true` | 是否在绘图区上方显示带方形色块的交互式图例开关。 |
| `ShowXAxis` | `bool` | `true` | 是否在绘图区下方显示 26 px 高的无碰撞分类轴标签行。 |
| `Title` | `string?` | `null` | 显示在图例与绘图区上方的可选主标题。 |
| `Unit` | `string?` | `null` | 附加在悬浮提示框与播报中的计量单位（如 `"tickets"`）。 |
| `Width` | `float` | `0 (auto)` | 可选固定宽度（逻辑像素）；`0` 表示自适应容器宽度。 |
| `HiddenSeries` | `IReadOnlyList<string>?` | `null` | 可选受控隐藏流层键列表；隐藏层平稳收缩至零。 |
| `Labels` | `IReadOnlyList<string>?` | `null` | 与 `Series` 各索引对齐的时间或分类标签列表。 |
| `Series` | `IReadOnlyList<StreamSeries>` | `[]` | 沿水平轴堆叠的数值系列列表（含 `Key`、`Name`、`Values` 与可选 `Color`）。 |
| `FormatValue` | `Func<double, string>?` | `null` | 提示框与播报数值的可选自定义格式化委托。 |
| `OnActiveIndexChanged` | `Action<int?, string>?` | `null` | 滑查时间索引或当前隔离层键变更时触发。 |
| `OnHiddenSeriesChanged` | `Action<IReadOnlyList<string>>?` | `null` | 图例切换导致隐藏系列集合变化时触发。 |
| `Class` | `string?` | `null` | 合并到组件根节点的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |
| `ActiveIndex` | `int?` | `—` | 只读属性，返回当前滑查的分类索引（静止时为 null）。 |
| `ActiveSeriesKey` | `string?` | `—` | 只读属性，返回当前隔离或预览高亮的流层 `Key`（无则 null）。 |
| `Announcement` | `string` | `—` | 只读属性，返回描述当前周、隔离层及可见总量的无障碍文本。 |
| `IsMotionRunning` | `bool` | `—` | 只读属性，指示膨胀、形变或准线弹簧是否仍在运动中。 |

## 配套类型

### `StreamOffset`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Wiggle` | `0` | 最小化各层斜率波动（Byron & Wattenberg 算法）并保持水平平衡。 |
| `Silhouette` | `1` | 将整体堆叠围绕水平中线对称居中排布。 |
| `Zero` | `2` | 从底部平直零基线按声明顺序向上堆叠。 |

### `StreamSeries`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | 跨数据集更新与 `HiddenSeries` 中保持层身份的稳定标识。 |
| `Name` | `string` | `—` | 显示在图例、直接标签与悬浮提示中的名称。 |
| `Values` | `IReadOnlyList<double>` | `—` | 与 `Labels` 对齐的非负数值序列。 |
| `Color` | `Color?` | `—` | 可选显式颜色，覆盖主题调色板。 |

## 相关组件

- [折线图](/arc/line-chart)：适合在共享零基线上对比各序列精确轨迹或绘制含负值的数据。
- [柱状图](/arc/bar-chart)：适合对比少数离散周期或分类数值。
- [山脊图](/arc/ridgeline)：用于对比多组样本的密度分布。
- [环形图](/arc/donut-chart)：展示单一静态时刻下整体各部分的构成占比。

## 源码

- `src/AwA.Arc.Charts/Charts/Streamgraph.cs`
- NuGet 包：`AwAUI.Arc`
