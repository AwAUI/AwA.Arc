---
title: "斜率图"
summary: "双期前后对比斜率图，支持聚簇中心防碰撞标签布局、肘形引导线、方向性语义着色与排名变化徽章。"
---

<Demo name="Conversion rate by channel" />

## 何时使用

`SlopeChart` 在同一条共享垂直数值刻度上比较 3 至 10 个条目在前后两个时间点（`StartLabel` 与 `EndLabel`）之间的变化。每一项以一条连线直观呈现升降斜率，搭配自动避让防碰撞的两侧标签、可选排名升降徽章（`IsRankVisible`）与中点差值胶囊，让读者一眼看清幅度变化与排名交错。

- **各获客渠道的季度转化率对比（`Q1` 对比 `Q2`）**：使用 `HighlightKey="search"` 突出核心主线渠道，其余渠道退为温和中性色，同时在右侧显示 `"up 2 to rank 1"` 等排名变化。
- **产品采纳率或改版前后对照**：不设置 `HighlightKey` 时，`SlopeColorMode.Auto`（或显式 `Directional`）会自动将上升项染为 `Success`、下降项染为 `Danger`、持平项保持中性，点击任意线条即可锁定聚光展示。
- **端点高度接近的密集数据集**：当多条序列起点或终点相距仅数像素时，聚簇中心算法 `SlopeLabelLayout.Relax` 会自动拉开标签间距并用三段式肘形引导线准确连回端点。
- **双期竞争或团队评审**：在切换不同对比期时保持 `SlopeItem.Key` 稳定，所有线条、圆点与排名数字将平滑过渡。

## 何时不用

- **三个及以上时间点**：需要展示连续多期时间序列趋势时，请使用[折线图](/arc/line-chart)。
- **无前后对照的单期数值，或超过 10 个条目**：请使用[柱状图](/arc/bar-chart)。
- **单一整体按比例拆分为多个部分**：请使用[环形图](/arc/donut-chart)或[分段条形图](/arc/split-bar)。
- **展示每组大量观测样本的完整分布**：请使用[山脊图](/arc/ridgeline)。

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

<SlopeChart Label="各渠道转化率"
            StartLabel="Q1"
            EndLabel="Q2"
            HighlightKey="search"
            ValueFormatter="@(v => $"{v:0.0}%")"
            ChangeFormatter="@((d, _) => $"{(d >= 0 ? "+" : "−")}{Math.Abs(d):0.0} pts")"
            Items="@_channels"
            ActiveKey="@_activeKey.Value"
            OnActiveChanged="@((key, _) => _activeKey.Value = key)" />

@code {
    readonly SlopeItem[] _channels = SlopeChartDemo.ChannelQ1Q2;
    readonly State<string?> _activeKey = new(null);
}
```

### C# 代码用法

```csharp
var chart = new SlopeChart
{
    Title = "季度套件采纳率 (%)",
    Description = "悬停预览 · 点击或按 Enter 锁定",
    StartLabel = "Q1 2026",
    EndLabel = "Q4 2026",
    ColorMode = SlopeColorMode.Directional,
    ValueFormatter = v => $"{v:0}%",
    Items = SlopeChartDemo.PackageAdoption,
    OnActiveChanged = (key, item) => Console.WriteLine($"{key}: {item.Start} -> {item.End}"),
};
```

## 示例

### 方向性差值着色与点击锁定

未指定 `HighlightKey` 时，`Auto` 模式下 `SlopeChart` 会将上升斜率着为语义成功色 `Success`，下降着为危险色 `Danger`，持平保持中性色；点击任意线条或标签（或按 `Enter`/`Space`）即可锁定聚光与中点差值胶囊。

<Demo name="Directional delta coloring & click pinning" />

### 聚簇中心防碰撞避让与肘形引导线

即使五个系列在起点或终点处挤在几个像素之内，聚簇中心 `SlopeLabelLayout.Relax` 仍能按 `LabelGap`（20 px）优雅拉开所有标签，并通过清晰的三段式肘形引导线准确回指对应端点圆点。

<Demo name="Cluster-centered collision relaxation & elbow leaders" />

## 结构与状态

`SlopeChart` 基于保留式 `DrawingSurface` 完成自绘，动画与交互期间零 DOM 重建：

1. **列标题**（`StartLabel`、`EndLabel`）：居中显示在两条 1 px 垂直数值轴上方的时期名称。
2. **斜率连线与端点圆点**：2 px 圆头连线与带表面色描边的 4 px 端点圆点（支持 `Auto`、`Directional`、`Neutral` 色彩模式；`HighlightKey` 会以 `Series1` 突出主线）。
3. **防碰撞侧边标签与肘形引导线**（`LabelGap` 默认 20 px）：起点列展示 `Label` 与格式化 `Start` 数值；终点列展示 `End` 数值及可选排名变化徽章（`IsRankVisible`）。
4. **中点差值胶囊与提示卡**（`ShowDeltaPill`）：聚光高亮某项时，在线段中点显示紧凑差值胶囊，并伴随弹簧滑移提示卡显示前后数值、差值与排名变化。

### 组合与通用外壳属性

所有 AwA.Arc 控件均支持 AwAUI 的通用组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **首次进入**：`AnimateReveal = true` 时，线条按轻微错落节奏从起点向终点逐条绘出，圆点与标签随线段落位出现。
- **数据集切换**：只要 `SlopeItem.Key` 保持稳定，所有线条、端点、标签与引导线通过共享 4D 形变弹簧平滑滑向新斜率，排名数字同步按升降方向滚动。
- **聚光与提示框**：悬停、点击锁定或键盘聚焦会将目标线条置顶并淡化其余线条，提示框沿弹簧平滑滑移至中点。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放错落绘入、4D 形变弹簧与数字滚动；**Reduced** 与 **Off** 立即落位最终斜率与标签。所有计时由 `UIClock` 驱动。

## 无障碍与键盘

- 图表画布暴露 `role="img"`、`aria-label`（取自 `Label` 或 `Title`）以及绑定到 `Summary` 的 `aria-description`（按 `End` 值降序汇总各项）。
- `Reading` 播报包含前后双数值、格式化差值与排名升降（例如 `"up 1 to rank 1"`），确保排名变化不单纯依赖颜色或箭头符号传递。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 移入或移出图表焦点（首次进入优先朗读结束值最高的一项）。 |
| `ArrowDown` / `ArrowRight` | 按结束值降序移动到下一项。 |
| `ArrowUp` / `ArrowLeft` | 按结束值降序移动到上一项。 |
| `Home` / `End` | 跳至结束值最高或最低的一项。 |
| `Enter` / `Space` | 锁定或取消锁定当前聚焦项的聚光状态。 |
| `Escape` | 清除已锁定的聚光状态与当前读数。 |

## 响应式与性能说明

- **响应式**：宽度低于 `NarrowBreakpoint`（默认 440 px）时，侧边标签列自动收窄并采用更紧凑字号，完整名称保留在提示卡与 `Summary` 中；`PlotHeight` 为 `NaN` 时自动按 `max(200, Items.Count * RowPitch)` 计算高度。
- **性能**：聚簇防碰撞布局与 4D 弹簧插值均在 `DrawingSurface.PaintSurface` 内直接运算，全程零 DOM 重建。

## API 参考

`SlopeChart` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ActiveKey` | `string?` | `null` | 可选受控的当前激活/聚光项键。 |
| `AnimateReveal` | `bool` | `true` | 在 `Full` 动效模式下，首次挂载时播放从左到右错落入场动画。 |
| `ColorMode` | `SlopeColorMode` | `Auto` | 色彩模式：`Auto`（默认方向性着色，设置 `HighlightKey` 时自动转为中性陪衬）、`Directional` 或 `Neutral`。 |
| `Description` | `string?` | `null` | 显示在 `Title` 下方的可选副标题。 |
| `EmptyLabel` | `string` | `"No data"` | 无数据时显示的占位文案。 |
| `EndLabel` | `string` | `"After"` | 第二个对比时期的列标题。 |
| `Height` | `float` | `160` | 可选显式图表高度（逻辑像素）；未设置时依据 `PlotHeight` 或条目数自动计算。 |
| `HighlightKey` | `string?` | `null` | 以 `Series1` 强调色突出显示指定主线项；在 `Auto` 模式下其余项柔和退为中性墨色。 |
| `IsRankVisible` | `bool` | `true` | 是否在结束数值旁显示排名升降箭头与滚动名次变化。 |
| `Label` | `string?` | `null` | 无障碍图表名称（如 `"Conversion rate by channel"`），未设置时回退到 `Title`。 |
| `LabelGap` | `double` | `20` | 每列防碰撞标签之间的最小垂直间距（逻辑像素）。 |
| `NarrowBreakpoint` | `double` | `440` | 触发缩小标签字号与收窄边栏的宽度断点。 |
| `PlotHeight` | `double` | `NaN (auto)` | 显式绘图区高度（逻辑像素，`NaN` 时自动计算 `max(200, Items.Count * RowPitch)`）。 |
| `RowPitch` | `double` | `44` | `PlotHeight` 自动计算时为每个条目分配的垂直像素高度。 |
| `ShowCard` | `bool` | `false` | 即使 `Title` 和 `Description` 为空，也强制外层包裹 Arc 表面卡片。 |
| `ShowDeltaPill` | `bool` | `true` | 是否在聚光斜线的中点绘制紧凑差值胶囊。 |
| `StartLabel` | `string` | `"Before"` | 第一个对比时期的列标题。 |
| `Title` | `string?` | `null` | 可选卡片主标题（设置后自动包裹卡片框）。 |
| `Width` | `float` | `560` | 可选显式宽度（逻辑像素）；无约束时回退 560 px，通常填满容器。 |
| `Items` | `IReadOnlyList<SlopeItem>` | `[]` | 前后对比项列表（`Key`、`Label`、`Start`、`End` 与可选 `Color`）。 |
| `ChangeFormatter` | `Func<double, SlopeItem, string>?` | `null` | 提示框、差值胶囊与无障碍播报中前后差值的自定义格式化委托。 |
| `FormatValue` | `Func<double, string>?` | `null` | `ValueFormatter` 的向后兼容别名。 |
| `OnActiveChanged` | `Action<string, SlopeItem>?` | `null` | 悬停、点击锁定或键盘导航切换当前激活项时触发。 |
| `ValueFormatter` | `Func<double, string>?` | `null` | 列数值、提示框与播报的自定义格式化委托（优先于 `FormatValue`）。 |
| `Class` | `string?` | `null` | 合并到组件根节点的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |
| `CurrentActiveKey` | `string?` | `—` | 只读属性，返回当前聚光高亮项的键（无则 null）。 |
| `Data` | `IReadOnlyList<SlopeItem>` | `—` | 只读属性，返回当前绘制的归一化条目列表。 |
| `PinnedKey` | `string?` | `—` | 只读属性，返回当前通过点击或 `Enter` 锁定的条目键（无则 null）。 |
| `PlotHeightResolved` | `double` | `—` | 只读属性，返回解析后的绘图区实际高度（不含顶部 28 px 列标题栏）。 |
| `Reading` | `string?` | `—` | 只读属性，返回当前激活项的数值、差值与排名无障碍文本。 |
| `Summary` | `string` | `—` | 只读属性，按 `End` 值降序概括所有条目的无障碍摘要文本。 |

## 配套类型

### `SlopeColorMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Auto` | `0` | 默认使用方向性语义色（`Success`/`Danger`/`Neutral`），设置 `HighlightKey` 时自动切换为中性陪衬加 `Series1`。 |
| `Directional` | `1` | 按前后变化方向语义着色（上升 `Success`、下降 `Danger`、持平 `Neutral`）。 |
| `Neutral` | `2` | 非高亮线条统一使用温和中性墨色，聚光时提亮为 `Foreground`。 |

### `SlopeItem`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | 跨数据集过渡时保持线段身份的稳定标识。 |
| `Label` | `string` | `—` | 显示在起点列、提示卡与摘要中的条目名称。 |
| `Start` | `double` | `—` | 绘制在第一根垂直轴（`StartLabel`）上的初始数值。 |
| `End` | `double` | `—` | 绘制在第二根垂直轴（`EndLabel`）上的结束数值。 |
| `Color` | `Color?` | `—` | 可选显式线条与圆点颜色，覆盖默认 `ColorMode`。 |

## 相关组件

- [折线图](/arc/line-chart)：适合沿连续时间轴对比三个及以上时间点。
- [柱状图](/arc/bar-chart)：适合单期数值对比或条目数超过十项的列表。
- [山脊图](/arc/ridgeline)：用于对比各组大量样本分布而非成对端点。
- [环形图](/arc/donut-chart)：展示单一整体划分为若干占比扇区的构成。

## 源码

- `src/AwA.Arc.Charts/Charts/SlopeChart.cs`
- NuGet 包：`AwAUI.Arc`
