---
title: "竞速条形图"
summary: "动态排行榜竞速条形图，支持弹簧平滑换位超车、播放/暂停/倍速控制与连续时期时间轴拖动。"
---

<Demo name="Rooftop solar installations by district" />

## 何时使用

`RaceBarChart` 用于讲述“谁在何时反超领先”的动态排名变化。每个时期生成一份新排名，数值在时期之间连续插值，而名次交替则通过欠阻尼弹簧让条形平滑上下超越——配合播放/暂停、倍速切换与连续时间轴拖动，将枯燥的多期汇总表转化为直观的演进叙事。

- **区域累计采纳或销售总量**：追踪各地区或市场在 6–12 个月内的拉锯与反超（可通过 `HighlightId` 以加粗前景色突出核心关注对象）。
- **有升有降的周期排行榜**：展示非累计周度指标（如节目收听量或周活跃贡献者），让竞争者在前 `BarCount` 名门槛内外自由进出。
- **产品线或团队里程碑对比**：将 `Groups`（前 4 组映射为图例色系）与外部 `FrameIndex` 控制按钮（首期 / 上一期 / 下一期 / 末期）结合使用。
- **数据故事开场与年度回顾**：支持自动连播或由访客自行拖动时间轴检视任意时期。

## 何时不用

- **只需要展示单一时间点的排名对比**：请使用 [柱状图（Bar chart）](/arc/bar-chart)，让读者无需等待即可直接比较。
- **需要同时查阅每一期的精确数字**：请使用 [表格（Table）](/arc/table) 或 [数据网格（Data grid）](/arc/data-grid)。
- **需要同屏比较所有对象的完整变化斜率**：请使用 [折线图（Line chart）](/arc/line-chart)。
- **关注整体总量及其各组成部分随时间的演化**：请使用 [流图（Streamgraph）](/arc/streamgraph)。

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

<RaceBarChart Label="Rooftop solar installations by district, cumulative"
              BarCount="8"
              HighlightId="larkfield"
              IsAutoPlay="true"
              IsLooping="true"
              ShowSpeedControl="true"
              Groups="@_groups"
              Items="@_items"
              Frames="@_frames"
              FrameChanged="@HandleFrameChanged" />
```

### 命令式 C# 用法

```csharp
var chart = new RaceBarChart
{
    Label = "Rooftop solar installations by district, cumulative",
    BarCount = 8,
    HighlightId = "larkfield",
    IsAutoPlay = false,
    IsLooping = true,
    FrameDuration = TimeSpan.FromMilliseconds(1200),
    ShowSpeedControl = true,
    Groups =
    [
        new RaceBarGroup("north", "North coast"),
        new RaceBarGroup("inland", "Inland"),
    ],
    Items =
    [
        new RaceBarItem("larkfield", "Larkfield", "inland"),
        new RaceBarItem("marrow", "Marrow Bay", "north"),
    ],
    Frames =
    [
        new RaceBarFrame("Jan", new Dictionary<string, double> { ["larkfield"] = 20, ["marrow"] = 120 }),
        new RaceBarFrame("Feb", new Dictionary<string, double> { ["larkfield"] = 50, ["marrow"] = 260 }),
    ],
    ValueFormatter = v => v.ToString("N0"),
    FrameChanged = e => UpdateLeaderBadge(e.Period, e.Leader),
};
```

## 示例

### 起伏波动的数值

帧数据不必是累计值：传入各期独立数值即可让参与者在排名前 `BarCount` 阈值上下自由升降并循环播放。未设置 `Groups` 时所有条形统一采用 `Series1` 配色。

<Demo name="Rising and falling values" />

### 受控时间轴

通过外部的“首期 / 上一期 / 下一期 / 末期”按钮驱动 `FrameIndex`，同时监听 `FrameChanged` 实时追踪当期领跑者，并搭配自定义 `ValueFormatter` 与 `TickFormatter`。

<Demo name="Controlled timeline" />

### 窄屏布局与空状态

当宽度低于 `NarrowWidth`（`400 px`）时，项目名称自动移入条形内部并根据亮度自动切换深浅文字对比度（短条形则顺移至末端外侧），大号时期水印缩小一档字号，时间轴首尾文字自动隐藏。当 `Items` 或 `Frames` 为空时，居中展示 `EmptyLabel`。

<Demo name="Narrow layout & empty state" />

## 结构与状态

### 结构

1. **分类图例**：设置 `Groups` 时显示在坐标轴上方（前 4 组映射 `Series1..4` 色相）。
2. **数值轴与自适应刻度**：采用临界阻尼域缩放与交叉淡化网格线，约每 `TickSpacing`（`84 px`）排布一个整洁刻度。
3. **弹簧排名条形**：高 `BarHeight`（`28 px`）、间距 `BarGap`（`6 px`），显示标签与等宽滚动数字；匹配 `HighlightId` 的条目以加粗前景色突出显示。
4. **滚动时期水印**：位于右下方条形背后的大号淡色时期文字。
5. **播放控制与时间轴拖动条**：自绘连续时期拖动条（`TimelineHeight = 36 px`），配合播放/暂停/重播按钮及可选 `ShowSpeedControl` 倍速胶囊（`0.5×` / `1×` / `1.5×` / `2×`）。
6. **聚光灯提示框**：悬停或键盘遍历行时淡退其余条形，并浮动展示包含名称、时期、格式化数值与当前名次的 3 行提示框。

### 命令式播放与数据规则

- 调用 `Play()`、`Pause()` 与 `Replay()` 可在代码中控制播放状态，或通过 `FrameIndex` 与 `IsPlaying` 进行受控绑定。
- 数值相等时保持 `Items` 原始声明顺序，确保并列不闪烁且回拖结果一致。非有限数值计为 `0`，负值绘制为空条形。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根容器，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。所有事件均为标准 C# 委托回调（`Action`、`Action<T>`）。

### 设计令牌

该组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

### 最佳实践

- 将 `BarCount`（`MaxBars`）控制在 5 到 12 条之间，确保观众能够轻松跟上名次更替。
- 使用简短、长度均衡的 `Period` / `PeriodLabel`（如 `"Mar"` 或 `"Q2 2026"`），因为它们会以大号背景水印渲染。
- 将 `FrameDuration`（`StepIntervalMs`）保持在 `600–1000 ms` 以上，保证滚动数字和超越轨迹清晰可读。

## 动效

- **逐条弹簧超车**：条形长度在时期之间连续插值，名次上下切换则沿欠阻尼弹簧滑动，中途切换 `FrameIndex` 时保留运动速度。
- **临界阻尼域与滑块**：横轴刻度域、刻度淡入淡出与时间轴滑块均由 `UIClock` 驱动并在 `DrawingSurface` 上直接重绘，每帧零 DOM 重建。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用连续插值与弹簧换位；**Reduced** 按时期逐帧步进且不自动连播；**Off** 立即落定。

## 无障碍与键盘

- **语义角色**：绘图区使用 `role="group"`，提供 `aria-label`（`AccessibleName`）、`aria-description` 与实时播报文本（`LiveText`）。
- **时间轴滑块**：拖动条暴露 `aria-roledescription`、`aria-valuemin`、`aria-valuemax`、`aria-valuenow` 与 `aria-valuetext`（`TimelineValueText`）。
- 每根条形同时展示名称与格式化数值，名次与大小从不单纯依赖颜色区分。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在绘图区、播放按钮、倍速切换（开启时）与时间轴拖动条之间移动焦点。 |
| `Space` 或 `Enter` | 播放或暂停（位于最后一期时从头重播）。 |
| `ArrowLeft` / `ArrowRight` | 向后或向前步进一个时期，并暂停当前自动播放。 |
| `ArrowUp` / `ArrowDown` | 按名次上下移动高亮焦点并打开对应条形的提示框。 |
| `Home` / `End` | 跳转至第一个或最后一个时期帧。 |
| `Escape` | 清除当前条形高亮与提示框。 |

## API 参考

`RaceBarChart` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `false` | `IsAutoPlay` 的兼容别名。 |
| `AxisHeight` | `double` | `26` | 顶部数值轴与刻度标签预留的像素高度。 |
| `BarCount` | `int?` | `null` | 同屏显示的最大排名条形数（优先于 `MaxBars`）。 |
| `BarGap` | `double` | `6` | 相邻条形之间的垂直像素间距。 |
| `BarHeight` | `double` | `28` | 每根排名条形的像素高度。 |
| `BarRadius` | `double` | `6` | 条形圆角像素半径。 |
| `DefaultFrameIndex` | `int` | `0` | 非受控模式下初始展示的时期索引。 |
| `Description` | `string?` | `null` | 渲染在 `Title` 下方的可选副标题说明。 |
| `EmptyLabel` | `string` | `"No data yet"` | `Items` 或 `Frames` 为空时居中展示的占位文本。 |
| `FrameDuration` | `TimeSpan?` | `null` | 播放时每个时期的持续时长（优先于 `StepIntervalMs`）。 |
| `FrameIndex` | `int?` | `null` | 受控时期索引；改变时会平滑插值过渡到目标帧。 |
| `Frameless` | `bool` | `false` | 为 `true` 时省略默认卡片表面、边框与内边距。 |
| `HighlightId` | `string?` | `null` | 以加粗前景色突出显示名称和数值的条目 ID。 |
| `IsAutoPlay` | `bool?` | `null` | 在 `Full` 动效下是否自动开始播放（优先于 `AutoPlay`）。 |
| `IsLooping` | `bool?` | `null` | 播完最后一期后是否循环回到第一期（优先于 `Loop`）。 |
| `IsPlaying` | `bool?` | `null` | 受控播放状态标志；在末期启动时将从第一期重播。 |
| `Label` | `string?` | `null` | 描述排行主题的无障碍图表名称。 |
| `Loop` | `bool` | `false` | `IsLooping` 的兼容别名。 |
| `MaxBars` | `int` | `8` | `BarCount` 的兼容别名。 |
| `NameColumnWidth` | `double` | `132` | 宽屏布局下左侧标签列预留的像素宽度。 |
| `NarrowWidth` | `double` | `400` | 触发条形内标签与紧凑排版模式的宽度阈值（像素）。 |
| `ShowSpeedControl` | `bool` | `false` | 是否在时间轴旁显示紧凑播放倍速胶囊（`0.5×` / `1×` / `1.5×` / `2×`）。 |
| `SpeedMultiplier` | `double` | `1` | 播放倍速因子（限制在 `[0.25, 4.0]`）。 |
| `StepIntervalMs` | `int` | `1400` | 播放时每期毫秒数（`FrameDuration` 的兼容别名）。 |
| `TickSpacing` | `double` | `84` | 横轴整洁刻度的目标像素间距。 |
| `TimelineHeight` | `double` | `36` | 交互式时间轴拖动带高度（像素）。 |
| `Title` | `string?` | `null` | 显示在图表上方的可选可见标题。 |
| `Unit` | `string?` | `null` | 未配置自定义格式化器时追加的可选单位后缀。 |
| `Frames` | `IReadOnlyList<RaceBarFrame>` | `[]` | 按时间顺序排列的时期帧列表，包含 `Period` / `PeriodLabel` 及各条目数值。 |
| `Groups` | `IReadOnlyList<RaceBarGroup>?` | `null` | 可选分组定义：前 4 组映射 `Series1..4` 色相并展示图例。 |
| `Items` | `IReadOnlyList<RaceBarItem>?` | `null` | 参与排名的条目列表；为 `null` 时从 `Frames` 自动提取。 |
| `FormatTick` | `Func<double, string>?` | `null` | `TickFormatter` 的兼容别名。 |
| `FormatValue` | `Func<double, string>?` | `null` | `ValueFormatter` 的兼容别名。 |
| `FrameChanged` | `Action<RaceBarFrameChangedEventArgs>?` | `null` | 通过播放、步进、拖动或 `FrameIndex` 切换时期时触发。 |
| `OnFrameIndexChanged` | `Action<int>?` | `null` | 携带最新时期索引的便捷回调。 |
| `OnPlayingChanged` | `Action<bool>?` | `null` | 携带最新播放状态的便捷回调。 |
| `PlayingChanged` | `Action<RaceBarPlayingChangedEventArgs>?` | `null` | 播放开始或停止时触发。 |
| `TickFormatter` | `Func<double, string>?` | `null` | 格式化横轴刻度文本（未设置时回退至 `ValueFormatter`）。 |
| `ValueFormatter` | `Func<double, string>?` | `null` | 格式化条形数值与提示框读数（默认输出紧凑数字）。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的额外未匹配属性。 |
| `AccessibleName` | `string` | `""` | 只读的图表区域解析无障碍名称。 |
| `BuildCount` | `int` | `0` | 用于诊断的只读 `Build()` 调用次数。 |
| `CurrentDomain` | `double` | `0` | 只读的当前插值后横轴上界域值。 |
| `CurrentFrameIndex` | `int` | `0` | 只读的当前激活时期帧索引。 |
| `CurrentIsPlaying` | `bool` | `false` | 只读的当前有效播放状态。 |
| `CurrentPeriod` | `string` | `""` | 只读的当前展示时期标签。 |
| `CurrentPosition` | `double` | `0` | 只读的播放或拖动过程中的连续小数帧位置。 |
| `CurrentThumb` | `double` | `0` | 只读的弹簧平滑时间轴滑块位置（`0..1`）。 |
| `CurrentTickStep` | `double` | `0` | 只读的当前横轴整洁刻度步长间隔。 |
| `IsAnimating` | `bool` | `false` | 只读标志，指示 `UIClock` 动画循环是否正在运行。 |
| `IsNarrow` | `bool` | `false` | 只读标志，指示当前宽度是否小于等于 `NarrowWidth`。 |
| `IsSettled` | `bool` | `true` | 只读标志，指示所有条形弹簧与播放是否已静止稳定。 |
| `IsTooltipOpen` | `bool` | `false` | 只读标志，指示行聚光灯提示框当前是否可见。 |
| `LegendCount` | `int` | `0` | 只读的已渲染分类图例项数量。 |
| `LiveText` | `string` | `""` | 只读的用于时期与高亮播报的无障碍实时区域文本。 |
| `ReadingItemId` | `string?` | `null` | 只读的当前悬停或键盘聚焦条形 ID（无则为 `null`）。 |
| `TickValues` | `IReadOnlyList<double>` | `[]` | 只读的当前横轴展示的刻度数值集合。 |
| `TimelineValueText` | `string` | `""` | 只读的时间轴滑块 `aria-valuetext` 文本。 |
| `TooltipLines` | `IReadOnlyList<string>` | `[]` | 只读的当前浮动提示框文本行列表。 |
| `TooltipPresence` | `double` | `0` | 只读的提示框淡入存在度进度（`0..1`）。 |

## 配套类型

### `RaceBarEntry` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 跨时期帧匹配的稳定参赛条目标识。 |
| `Label` | `string` | `—` | 绘制在条形旁或条形内的显示名称。 |
| `Value` | `double` | `0` | 当前时期的数值（负值绘制为空条形，非有限数值计为 `0`）。 |
| `Color` | `Color?` | `null` | 该条目的可选显式颜色覆盖。 |
| `Group` | `string?` | `null` | 决定条形色相与图例归属的可选 `RaceBarGroup.Id`。 |

### `RaceBarFrame` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `PeriodLabel` | `string` | `—` | 时期展示名称（如 `"Mar"` 或 `"Q2 2026"`）。 |
| `Entries` | `IReadOnlyList<RaceBarEntry>` | `[]` | 该时期各条目数值列表（也支持直接从 `IDictionary<string, double>` 构造）。 |
| `Period` | `string` | `—` | 与 `PeriodLabel` 一致的规范时期标签属性。 |

### `RaceBarFrameChangedEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `PreviousIndex` | `int` | `0` | 变更前展示时期的零基索引。 |
| `Index` | `int` | `0` | 当前展示时期的零基索引。 |
| `Period` | `string` | `—` | 当前展示时期的标签名称。 |
| `Leader` | `RaceBarItem?` | `null` | 当前时期排名第一的条目（无数据时为 `null`）。 |

### `RaceBarGroup` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 供 `RaceBarItem.Group` 引用的唯一分组标识。 |
| `Label` | `string` | `—` | 显示在图表图例中的分组名称。 |
| `Color` | `Color?` | `null` | 覆盖默认 `Series1..4` 调色板的可选显式颜色。 |

### `RaceBarItem` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 与各帧条目 ID 匹配的稳定唯一标识。 |
| `Label` | `string` | `—` | 绘制在条形旁或条形内的显示名称。 |
| `Group` | `string?` | `null` | 决定条形色相的可选 `RaceBarGroup.Id`，无则为 `null`。 |
| `Color` | `Color?` | `null` | 该条目的可选显式覆盖颜色。 |

### `RaceBarPlayingChangedEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `IsPlaying` | `bool` | `false` | 开始播放时为 `true`，暂停或播放结束时为 `false`。 |
| `Index` | `int` | `0` | 播放状态变更瞬间所处的时期索引。 |

## 相关组件

- [柱状图（Bar chart）](/arc/bar-chart)：用于单一时间截面的静态排名对比。
- [折线图（Line chart）](/arc/line-chart)：同屏对比各对象随时间变化的完整轨迹。
- [流图（Streamgraph）](/arc/streamgraph)：展示总量及其堆叠分层随时间的演变。
- [数据网格（Data grid）](/arc/data-grid)：以表格形式精确检索每一期与每一对象的原始数值。

## 源码

- `src/AwA.Arc.AdvancedCharts/RaceBarChart.cs`
- NuGet 包：`AwAUI.Arc.AdvancedCharts`
