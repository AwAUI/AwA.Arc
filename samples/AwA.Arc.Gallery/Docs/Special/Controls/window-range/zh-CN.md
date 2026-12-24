---
title: "Window range"
summary: "叠在实时单调面积图上的可移动、可调宽时间窗口选择器：支持边缘拖拽缩放、甩动惯性滑行、滚轮缩放与数字滚动读数。"
---

<Demo name="WindowRange" />

## 何时使用

`WindowRange` 用于在保持完整数据轮廓可见的前提下，从一组时序序列中截取所需区间（例如分析报表的日期范围）。窗口内部的数据以全色高亮渲染，窗口外部自动淡出，用户在松手前即可清晰看到纳入范围的趋势走向。你可以拖拽左右边缘把手缩放窗口、在框内拖动并甩动触发惯性滑行、点击窗口外侧让其滑行对齐、滚动鼠标滚轮围绕指针缩放/平移，或通过三个支持键盘的无障碍滑块手柄精确微调。

- **分析报表的时间区间选择**：按天展示会话数、注册量或营收趋势，在滑动窗口时实时联动更新上方汇总指标。
- **固定时长周期对比**：将 7 天或 30 天窗口沿用量或延迟曲线滑动，快速定位峰值周。
- **详细图表或表格上方的概览缩略条**：用紧凑面积图控制下方主视图的数据切片。

## 何时不用

- **从日历精确选取跨月/跨年的特定日期**：请使用[日期范围选择器 (Date range picker)](/arc/date-range-picker)。
- **需要缩放带事件标记的大型多序列图表**：请使用[刷选图表 (Brush chart)](/arc/brush-chart)。
- **背后没有数据序列的纯数值区间**：请使用[滑块 (Slider)](/arc/slider)；若需展示数值分布直方图，请使用[区间直方图滑块 (Range histogram slider)](/arc/range-histogram-slider)。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Visuals 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

通过 `Data` 传入序列数值（每个步长对应一个数值），并通过 `ValueFormatter` 与 `SpanFormatter` 格式化域索引与跨度。默认 `Minimum` 为 `0`，`Maximum` 为 `Data.Count - 1`。

```xml
@using AwA.Arc.Special

<WindowRange Label="报表范围"
             Data="@dailySessions"
             Start="@windowStart"
             End="@windowEnd"
             MinSpan="6"
             IsLive="true"
             ValueFormatter="@FormatDay"
             SpanFormatter="@(span => $"共 {span + 1:N0} 天")"
             OnValueChanged="@OnRangePreview"
             OnValueCommitted="@OnRangeCommitted" />
```

### C# 代码用法

```csharp
using System.Globalization;
using AwA.Arc.Special;

var firstDay = new DateTime(2026, 3, 2);

var range = new WindowRange
{
    Label = "Report range",
    Data = dailySessions,
    Start = 150,
    End = 181,
    MinSpan = 6,
    MaxSpan = 90,
    IsLive = true,
    ValueFormatter = index => firstDay.AddDays(index).ToString("MMM d", CultureInfo.InvariantCulture),
    SpanFormatter = span => $"{span + 1:N0} days",
    Ticks =
    [
        new WindowRangeTick(30, "Apr"),
        new WindowRangeTick(60, "May"),
        new WindowRangeTick(91, "Jun"),
    ],
    OnValueChanged = (start, end) => UpdateLiveTotals(start, end),
    OnValueCommitted = (start, end) => FetchReport(start, end),
};
```

### 快捷预设、步长吸附与实时数据

- **快捷范围**：通过 `OnReady` 获取实例后调用 `SetRange(start, end)`，起止两端会同时改变并触发一次 `OnValueChanged`，选框沿 `GlideSpring` 滑行到位且读数逐位滚动切换。
- **范围限制与步长**：起止两端都会从 `Minimum` 起吸附到 `Step`（默认 `1`）；`MinSpan` 与 `MaxSpan` 限制窗口允许的最窄与最宽跨度；方向键按 `Step` 步进，`Shift+方向键` 与 `PageUp`/`PageDown` 按 `LargeStep`（默认定义域的十分之一）步进。
- **实时数据更新**：更新 `Data`（或直接调用 `SetData(...)` 实现零 DOM 重建刷新）时，若新旧数据点数相同，折线与面积会在原地形变过渡；开启 `IsLive="true"` 后最新数据点会持续发出脉动光环（仅在最新点仍活跃变化时开启）。

## 结构与状态

1. **单调面积图**：窗口内以全色渲染、窗口外自动淡出（`ChartHeight` 默认 112 px，限制在 64–240 px），下方渲染可选 `Ticks` 坐标刻度。
2. **窗口选框与边沿把手**：可整体平移的选框与左右伸缩把手（把手在视觉边缘外侧 14 px 内均可命中，方便触控抓取）。
3. **滚动读数行**：左侧起止读数、中间可选跨度读数（`ShowSpan="true"`）与右侧结束读数。
4. **禁用状态**（`Disabled="true"`）：降低对比度并禁用指针、滚轮与键盘交互，同时保留原有布局尺寸。

### 内容准则

控制 `Ticks` 密度以避免窄容器下刻度文字重叠（例如仅标注月初刻度）。`SpanFormatter` 收到的参数为 `end - start`，若需显示包含首尾两端的总天数，请在格式化时加 1（`$"{span + 1:N0} days"`）。

### 组合与通用属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **直接拖拽与橡皮筋越界阻尼**：拖动把手或选框时 1:1 跟随指针；超出定义域边界时窗口最多让出 18 px、边缘把手超出跨度限制时最多让出 10 px，松手后沿弹簧弹回。
- **惯性甩动滑行**：松开平移手势时保留释放速度，预计在 ~0.2 s 落点吸附到步长网格并按弹簧减速停稳；滑行途中再次按住可立即刹停。
- **数字滚动与实时脉冲**：通过按键或 `SetRange` 变更范围时，变化的数字位（及整词月份）沿数值增减方向滚动切换；`IsLive` 开启时最新数据点每 2.4 s 发出一圈扩散光环。
- 遵循 `ArcThemeManager.MotionLevel`（及 `MotionLevelOverride`）：**Full** 播放惯性滑行、握把拉伸、数字滚动、图表形变与实时脉冲；**Reduced** 与 **Off** 立即到位且关闭滑行、拉伸与脉冲。全程零每帧 DOM 重建。

## 无障碍与键盘

- 渲染为以 `Label` 命名的 `role="group"`，内部包含三个 `role="slider"` 滑块（`"{Label}, start"`、`"{Label}, window"`、`"{Label}, end"`），分别暴露经 `ValueFormatter` 格式化的 `aria-valuemin`、`aria-valuemax`、`aria-valuenow` 与 `aria-valuetext`。
- 装饰性图表区域与视觉读数对辅助技术隐藏；键盘聚焦时在对应把手或整个选框外侧绘制焦点环。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在起点把手、窗口整体与终点把手三个滑块之间切换焦点 |
| `ArrowRight` / `ArrowUp` | 将聚焦的把手或整个窗口向前移动一个 `Step` |
| `ArrowLeft` / `ArrowDown` | 将聚焦的把手或整个窗口向后移动一个 `Step` |
| `Shift+方向键`、`PageUp` / `PageDown` | 按 `LargeStep` 大步移动 |
| `Home` / `End` | 将窗口移动到定义域两端，或在 `MinSpan` / `MaxSpan` 允许范围内移至边缘极值 |

## API 参考

`WindowRange` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Accent` | `Color?` | `null` | 可选同时覆盖选框与面积图线条的单一主题色。 |
| `ChartHeight` | `float` | `112` | 图表绘图区高度（逻辑像素，限制在 `[64, 240]`）。 |
| `Disabled` | `bool` | `false` | 禁用指针、滚轮与键盘交互并降低视觉对比度。 |
| `End` | `double?` | `null` | 窗口结束值（定义域单位）；`null` 时默认为 `Maximum`。 |
| `IsLive` | `bool` | `false` | 是否在最新数据点上持续展示实时脉冲光环。 |
| `Label` | `string` | `"Date range"` | 组无障碍名称及起点/窗口/终点三个滑块的名称前缀。 |
| `LargeStep` | `double?` | `null` | `PageUp`/`PageDown` 与 `Shift+方向键` 步长；`null` 时默认为定义域长度的十分之一。 |
| `MaxSpan` | `double?` | `null` | 允许的最大窗口跨度（`end - start`）；`null` 时默认不超出整个定义域。 |
| `Maximum` | `double?` | `null` | 定义域终点；`null` 时默认为 `Minimum + Math.Max(count - 1, 0)`。 |
| `MinSpan` | `double?` | `null` | 允许的最小窗口跨度（`end - start`）；`null` 时默认为一个 `Step`。 |
| `Minimum` | `double` | `0` | 定义域起点。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选实例级动效等级覆盖。 |
| `ShowSpan` | `bool` | `true` | 是否在起止读数中间显示窗口跨度长度。 |
| `Start` | `double?` | `null` | 窗口起始值（定义域单位）；`null` 时默认从最后四分之一处开始。 |
| `Step` | `double` | `1` | 两端对齐吸附的步长间隔（从 `Minimum` 起算）。 |
| `Data` | `IReadOnlyList<double>?` | `null` | 从 `Minimum` 到 `Maximum` 均匀分布的序列数值。 |
| `Ticks` | `IEnumerable<WindowRangeTick>?` | `null` | 图表下方显示的水平轴刻度标签集合。 |
| `OnReady` | `Action<WindowRange>?` | `null` | 挂载后触发，便于调用 `SetRange(start, end)` 或 `SetData(data)`。 |
| `OnValueChanged` | `Action<double, double>?` | `null` | 窗口每次变化（拖拽、惯性滑行、按键、滚轮或 `SetRange`）时实时触发。 |
| `OnValueCommitted` | `Action<double, double>?` | `null` | 拖拽、甩动滑行、滚轮缩放或按键操作停稳后触发一次。 |
| `SpanFormatter` | `Func<double, string>?` | `null` | 根据 `end - start` 格式化中间跨度读数文本。 |
| `ValueFormatter` | `Func<double, string>?` | `null` | 格式化起止读数文本及无障碍滑块描述。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `WindowEnd` | `double` | `只读` | 经过默认值、步长吸附与跨度限制后的当前窗口结束值。 |
| `WindowStart` | `double` | `只读` | 经过默认值、步长吸附与跨度限制后的当前窗口起始值。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理、甩动惯性滑行、橡皮筋边界、滚动数字、图形形变与实时脉冲。 |
| `Reduced` | `1` | 选框、读数与图表立即切换到位，不播放滑行、拉伸与脉冲。 |
| `Off` | `2` | 关闭所有动效，数值与画面立即更新。 |

### `WindowRangeTick` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `double` | `—` | 刻度在水平轴上对应的定义域位置。 |
| `Label` | `string` | `—` | 在 `Value` 位置下方绘制的简短刻度文本。 |

## 相关组件

- [日期范围选择器 (Date range picker)](/arc/date-range-picker)：通过日历弹层选取跨月或跨年的精确日期。
- [刷选图表 (Brush chart)](/arc/brush-chart)：带事件标记与详细视图联动的大型图表缩放器。
- [区间直方图滑块 (Range histogram slider)](/arc/range-histogram-slider)：叠在分箱频率分布直方图上的数值区间滑块。
- [滑块 (Slider)](/arc/slider)：不带图表序列背景的通用区间滑块。

## 源码

- `src/AwA.Arc.Special.Visuals/Sliders/WindowRange.cs`
- NuGet 包：`AwAUI.Arc.Special`
