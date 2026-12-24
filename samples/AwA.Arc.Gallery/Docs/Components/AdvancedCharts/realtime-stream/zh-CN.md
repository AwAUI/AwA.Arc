---
title: "实时数据流"
summary: "由 UIClock 驱动的实时滚动遥测面积图，支持播放/暂停控制、悬停定格检视、异常菱形标记与当前/均值/峰值统计。"
---

<Demo name="Service latency" />

## 何时使用

`RealtimeStream` 用于实时呈现持续到达的遥测指标。最新读数从右侧进入，曲线滞后一个 `Interval` 向左平滑滚动；值班人员可随时点击暂停，或直接悬停与键盘聚焦来定格查看精确时间戳和异常标记，而新数据仍在后台继续缓冲。

- **服务延迟与健康监控**：监测结账 API p95 延迟、错误率或吞吐量，并在曲线上通过 `RealtimeStreamPoint.Anomaly` 标记发布事件与重试高峰。
- **任务队列与工作池深度**：配合固定 `Minimum` / `Maximum` 坐标轴与水平 `Threshold` 警戒线（如 `"Backlog 420"`），让折线高度全天候保持一致的容量含义。
- **传感器与设备遥测**：每秒持续接收温度、压力或湿度读数，并在下方展示 `Current` / `Average` / `Peak` 统计条（`ShowStats`）。
- **多流 SLA 对比**：在主曲线背后叠加次要 `ExtraSeries`（如 p50 对比 p95），并用 `ThresholdBandMin` / `ThresholdBandMax` 标出健康目标区间带。

## 何时不用

- **已完成的完整历史序列回溯与对比**：请使用 [折线图（Line chart）](/arc/line-chart)。
- **需要大跨度缩放到局部区间的密集长序列**：请使用 [刷选图表（Brush chart）](/arc/brush-chart)。
- **表格单元格或指标卡内的微型趋势**：请使用 [迷你折线图（Sparkline）](/arc/sparkline)。
- **只展示当前单个数值而无需走势**：请使用 [仪表盘（Gauge）](/arc/gauge) 或 [动态数字（Animated counter）](/arc/animated-counter)。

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

<RealtimeStream Label="Larkspur checkout API, p95 latency"
                Unit=" ms"
                WindowDuration="@_window"
                Interval="@_interval"
                Threshold="250"
                ThresholdLabel="SLA 250 ms"
                Points="@_points"
                IsPaused="@_isPaused"
                IsPausedChanged="@HandlePausedChanged"
                ShowStats="true" />
```

### 命令式 C# 用法

```csharp
var stream = new RealtimeStream
{
    Label = "Thumbnail render queue",
    Unit = " jobs",
    Minimum = 0,
    Maximum = 500,
    Threshold = 420,
    ThresholdLabel = "Backlog 420",
    WindowDuration = TimeSpan.FromSeconds(60),
    Interval = TimeSpan.FromMilliseconds(500),
    PlotHeight = 160,
    Points = queuePoints,
    OnPausedChanged = e => LogHoldState(e.IsPaused, e.Reason),
};

// 零分配增量追加单条读数：
stream.Append(DateTimeOffset.UtcNow, 184);
stream.Append(DateTimeOffset.UtcNow.AddMilliseconds(500), 438, "Retry burst");
```

## 示例

### 固定刻度的队列深度

将 `Points` 绑定到每 500 ms 更新一次的 `ObservableCollection<RealtimeStreamPoint>`，在 60 秒窗口内固定 `Minimum = 0`、`Maximum = 500`，并在 `420` 处绘制积压警戒线 `Threshold`。

<Demo name="Queue depth with fixed scale" />

### 受控暂停与悬停行为

当图表置于工作光标下或大屏看板上时，可将 `IsPauseOnHover` 设为 `false`，并将 `IsPaused` / `IsPausedChanged` 双向绑定至 [开关（Switch）](/arc/switch)，同时通过 `OnPausedChanged` 监听 `Request`、`Pointer` 与 `Keyboard` 原因。

<Demo name="Controlled pause & hover behavior" />

### 多序列 SLA 区间带与空状态

在共享时间轴上对比主曲线与 `ExtraSeries`（如 p95 与 p50）并叠加 `ThresholdBandMin` / `ThresholdBandMax` 目标带；将 `UseBuiltInFeed` 设为 `false` 可在首条读数到来前显示柔和的 `EmptyLabel`（`"Waiting for data"`）。

<Demo name="Multi-series SLA band & empty state" />

## 结构与状态

### 结构

1. **页头与实时读数**：显示 `Label`、以滚动数字呈现的最新值（配置 `ValueFormatter` 时显示格式化文本）及 `Unit`，以及 Live/Paused 状态切换按钮。
2. **绘图区与面积填充**：支持 Fritsch-Carlson 单调三次样条曲线（`SmoothCurve = true`，避免尖峰过冲）或最小-最大抽稀折线，并可叠加 `ExtraSeries`、目标带与警戒线 `Threshold`。
3. **时间轴与数值轴**：动态缓动或固定（`Minimum` / `Maximum`）的纵轴网格线，以及随曲线左移且在窄屏下自动稀疏的 `TimeFormatter` 时间标签。
4. **异常标记与十字线提示框**：带有非空 `Anomaly` 文本的点会弹出菱形标记与防重叠文字胶囊；悬停或键盘步进时展开十字准线提示框，显示精确时间、数值与异常说明。
5. **底部统计条（`ShowStats`）**：以等宽数字展示当前窗口的 `Current`、`Average` 与 `Peak`。

### 喂数方式与定格行为

- 高频流优先调用 `Append(DateTimeOffset time, double value, string? anomaly = null)` 实现零额外集合分配；也可将 `Points` 绑定到 `ObservableCollection<RealtimeStreamPoint>`。早于最新时间的乱序点与非有限数值会被自动忽略，实时运行超过两个窗口的历史会自动裁剪以保持内存恒定。
- 若希望等待外部真实推送而非演示波形，请设置 `UseBuiltInFeed = false`。
- 指针悬停（`IsPauseOnHover = true`）、触摸、键盘聚焦或设置 `IsPaused = true` 均会定格视图（`IsHeld = true`），期间到达的新点仍会保留并更新页头。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根容器，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。所有事件均为标准 C# 委托回调（`Action`、`Action<T>`）。

### 设计令牌

该组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

### 最佳实践

- 将 `Interval` 设为接近实际采样周期，使前端圆点能够匀速前行而不会频繁停顿等待下一条读数。
- 当绝对容量上限具有业务意义（如 `0..100%` 或队列容量）时固定 `Minimum` 与 `Maximum`；若更关注相对波形波动，则留空 `null` 让纵轴自适应。
- 仅在真正需要关注的事件上设置 `Anomaly`，避免大量标记互相遮挡。

## 动效

- **60 fps 连续滚动**：`UIClock` 以屏幕刷新率平移缓存几何、缓动纵轴范围并滚动页头数字，全部直接在 `DrawingSurface` 上执行，每帧零 DOM 重建。
- **恢复实时滑回**：离开悬停、焦点或取消 `IsPaused` 时，视图平滑滑回最新前沿。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用连续滚动、缓动与过冲标记；**Reduced** 与 **Off** 在新读数到达时直接原位重绘。

## 无障碍与键盘

- **语义角色**：绘图区使用 `role="group"`，以 `Label` 与 `Summary` 作为 `aria-label`；Live/Paused 按钮暴露 `aria-pressed` 与状态名称。
- **无障碍播报**：新到达的 `Anomaly` 异常点通过 `Spoken` / `SpokenSink` 礼貌播报一次；状态同时结合圆点/暂停图标与菱形/文字胶囊，不单纯依赖颜色表达。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 聚焦绘图区（定格视图并读取最新可见点）或在状态按钮间切换。 |
| `ArrowLeft` / `ArrowRight` | 在窗口内读取上一个或下一个已记录采样点。 |
| `PageUp` / `PageDown` | 向后或向前跳转 10 个采样点。 |
| `Home` / `End` | 跳转至窗口内最早或最新的可见点。 |
| `Space` 或 `Enter` | 暂停或恢复数据流滚动。 |
| `Escape` | 清除十字线读数并恢复实时跟随。 |

## API 参考

`RealtimeStream` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AutoStart` | `bool` | `true` | 兼容旧版自动启动标志；设为 `false` 时初始暂停。 |
| `Capacity` | `int` | `36` | 内置模拟数据的初始样本容量（兼容属性）。 |
| `Description` | `string?` | `null` | 渲染在 `Title` 下方的可选副标题。 |
| `EmptyLabel` | `string` | `"Waiting for data"` | 首条读数到达前居中的空状态提示文本。 |
| `Frameless` | `bool` | `false` | 为 `true` 时移除外层卡片边框与内边距以便无缝嵌入。 |
| `Gutter` | `double` | `44` | 宽屏布局下左侧纵轴标签预留宽度（像素）。 |
| `Height` | `float?` | `null` | 逻辑像素绘图高度兼容属性；大于 `0` 时覆盖 `PlotHeight`。 |
| `Interval` | `TimeSpan` | `1 s` | 预期采样间隔；视图会滞后最新读数该时长以保持连续滚动。 |
| `IntervalMs` | `int?` | `null` | 毫秒级采样间隔兼容属性；大于 `0` 时覆盖 `Interval`。 |
| `IsPauseOnHover` | `bool` | `true` | 指针悬停在绘图区上方时是否自动定格视图。 |
| `IsPaused` | `bool` | `false` | 是否手动暂停视图滚动（期间新到达的读数仍会继续缓冲）。 |
| `Label` | `string?` | `null` | 显示在数值上方并播报给辅助技术的指标名称。 |
| `LineThickness` | `double` | `2` | 主遥测曲线的像素描边粗细。 |
| `LiveLabel` | `string` | `"Live"` | 处于实时跟随状态时按钮显示的文本。 |
| `MarkerRadius` | `double` | `6` | 异常菱形标记的像素半径。 |
| `Maximum` | `double?` | `null` | 纵轴固定上限（`null` 表示自动跟随可见数据）。 |
| `Minimum` | `double?` | `null` | 纵轴固定下限（`null` 表示自动跟随可见数据）。 |
| `NarrowGutter` | `double` | `32` | 窄屏布局（`<420 px`）下左侧纵轴槽位宽度（像素）。 |
| `PauseOnHover` | `bool` | `true` | `IsPauseOnHover` 的兼容别名。 |
| `PausedLabel` | `string` | `"Paused"` | 处于定格状态时按钮显示的文本。 |
| `PlotHeight` | `double` | `200` | 不含 26 px 时间轴的绘图区逻辑像素高度。 |
| `ShowStats` | `bool` | `true` | 是否在绘图区下方显示 `Current` / `Average` / `Peak` 统计条。 |
| `SmoothCurve` | `bool` | `true` | 绘制 Fritsch-Carlson 单调三次样条（`true`）或抽稀折线（`false`）。 |
| `StrokeColor` | `Color?` | `null` | 可选的显式主曲线颜色（默认使用 `Series1`）。 |
| `Threshold` | `double?` | `null` | 可选水平警戒阈值线；越线时前沿圆点转为危险色。 |
| `ThresholdBandMax` | `double?` | `null` | 可选半透明健康目标区间带的上界。 |
| `ThresholdBandMin` | `double?` | `null` | 可选半透明健康目标区间带的下界。 |
| `ThresholdLabel` | `string?` | `null` | 显示在 `Threshold` 旁的可选胶囊标签（如 `"SLA 250 ms"`）。 |
| `TimeAxisHeight` | `double` | `26` | 绘图区下方为滚动时间刻度预留的像素高度。 |
| `TimeLabelGap` | `double` | `28` | 时间轴刻度标签之间的最小水平像素间距。 |
| `Title` | `string?` | `null` | 未设置 `Label` 时回退使用的兼容标题属性。 |
| `Unit` | `string` | `""` | 追加在数值后的单位后缀（如 `" ms"` 或 `"%"`）。 |
| `UseBuiltInFeed` | `bool?` | `null` | 当 `Points` 为 `null` 且尚未调用 `Append` 时是否启用内置模拟；设为 `false` 则保持等待空状态。 |
| `WindowDuration` | `TimeSpan` | `30 s` | 横轴单屏展示的时间窗口总长度。 |
| `WindowMs` | `int?` | `null` | 毫秒级窗口时长兼容属性；大于 `0` 时覆盖 `WindowDuration`。 |
| `ExtraSeries` | `IReadOnlyList<RealtimeStreamSeries>?` | `null` | 绘制在主曲线后方的可选次要对比流，并同步显示在提示框中。 |
| `InitialSamples` | `IReadOnlyList<double>?` | `null` | 内置模拟模式下的可选初始样本列表。 |
| `Points` | `IEnumerable<RealtimeStreamPoint>?` | `null` | 按时间升序排列的读数集合；支持监听 `INotifyCollectionChanged` 增量追加。 |
| `Clock` | `Func<long>?` | `null` | 供单元测试使用的可选确定性时钟委托（返回 ticks）。 |
| `IsPausedChanged` | `Action<bool>?` | `null` | 通过状态按钮或键盘切换 `IsPaused` 时触发。 |
| `OnPausedChanged` | `Action<RealtimeStreamPausedChangedEventArgs>?` | `null` | 视图定格或恢复状态变化时携带 `(IsPaused, Reason)` 触发。 |
| `SampleGenerator` | `Func<int, double>?` | `null` | 内置模拟模式的自定义采样生成委托。 |
| `SpokenSink` | `Action<string>?` | `null` | 接收无障碍实时区域播报文本的回调接收器。 |
| `TimeFormatter` | `Func<DateTimeOffset, string>?` | `null` | 自定义时间轴格式化委托（默认 `HH:mm:ss`）。 |
| `ValueFormatter` | `Func<double, string>?` | `null` | 自定义数值格式化委托（设置后页头改用文本而非滚动数字）。 |
| `Class` | `string?` | `null` | 合并到组件根容器的额外 Tailwind/Arc 工具类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的额外未匹配属性。 |
| `AxisHigh` | `double` | `0` | 只读的当前缓动后纵轴上限。 |
| `AxisLow` | `double` | `0` | 只读的当前缓动后纵轴下限。 |
| `BuildCount` | `int` | `0` | 用于诊断的只读 `Build()` 调用次数。 |
| `CursorIndex` | `int` | `-1` | 只读的十字线或键盘光标所在样本索引（无则为 `-1`）。 |
| `DroppedCount` | `long` | `0` | 只读的被忽略乱序或非有限样本计数。 |
| `GeometryBuilds` | `int` | `0` | 只读的曲线几何重建次数。 |
| `HeadTicks` | `long` | `0` | 只读的当前视口右边缘时间戳（ticks）。 |
| `IsEmpty` | `bool` | `true` | 只读标志，指示是否尚未收到任何样本。 |
| `IsGliding` | `bool` | `false` | 只读标志，指示恢复后是否正在平滑滑回最新边缘。 |
| `IsHeld` | `bool` | `false` | 只读标志，指示视图当前是否因手动、指针或键盘处于定格状态。 |
| `IsLoopRunning` | `bool` | `false` | 只读标志，指示 `UIClock` 滚动动画循环是否正在运行。 |
| `LastTicks` | `long` | `0` | 只读的最新已记录样本的时间戳（ticks）。 |
| `LeadingValue` | `double` | `0` | 只读的曲线右前沿插值数值。 |
| `MarkerCount` | `int` | `0` | 只读的当前可见窗口内异常标记数量。 |
| `OffsetTicks` | `long` | `0` | 只读的定格滞后于实时边缘的时间偏移（ticks）。 |
| `PointCount` | `int` | `0` | 只读的当前流缓冲区内保留的样本数量。 |
| `Spoken` | `string?` | `null` | 只读的最近一次无障碍实时区域播报文本。 |
| `Summary` | `string` | `""` | 只读的数据流与可见统计指标无障碍摘要。 |
| `TargetHigh` | `double` | `0` | 只读的缓动前目标纵轴上限。 |
| `TargetLow` | `double` | `0` | 只读的缓动前目标纵轴下限。 |
| `TimeStepSeconds` | `double` | `0` | 只读的计算后时间轴刻度间隔（秒）。 |
| `TooltipOpacity` | `double` | `0` | 只读的提示框归一化透明度进度（`0..1`）。 |
| `VisibleRange` | `(int, int)` | `(0, 0)` | 只读的当前窗口内可见样本索引范围切片。 |
| `WindowTicks` | `long` | `0` | 只读的当前可见时间窗口长度（ticks）。 |

## 配套类型

### `RealtimeStreamHoldReason` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Request` | `0` | 通过状态按钮、`Space`/`Enter` 或代码修改了 `IsPaused`。 |
| `Pointer` | `1` | 指针移入或移出绘图区（`IsPauseOnHover`），或触摸开始/结束。 |
| `Keyboard` | `2` | 键盘焦点移入或移出绘图区，或按下 `Escape` 恢复实时跟随。 |

### `RealtimeStreamPausedChangedEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `IsPaused` | `bool` | `false` | 视图处于定格静止时为 `true`；恢复跟随实时流时为 `false`。 |
| `Reason` | `RealtimeStreamHoldReason` | `Request` | 引发定格状态变化的触发原因。 |

### `RealtimeStreamPoint` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Time` | `DateTimeOffset` | `—` | 采集读数的时间戳（应按升序到达）。 |
| `Value` | `double` | `0` | 采集到的数值。 |
| `Anomaly` | `string?` | `null` | 系统标记的可选异常说明文本；非空时在曲线上弹出菱形标记与胶囊标签。 |

### `RealtimeStreamSeries` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | 次要对比数据流的唯一标识。 |
| `Label` | `string` | `—` | 在对比提示框中显示的系列名称。 |
| `Points` | `IEnumerable<RealtimeStreamPoint>?` | `null` | 该次要流按时间排序的读数集合。 |
| `Color` | `Color?` | `null` | 覆盖默认次要系列配色方案的可选显式线条颜色。 |

## 相关组件

- [折线图（Line chart）](/arc/line-chart)：用于完整历史时间序列的多曲线对比探索。
- [刷选图表（Brush chart）](/arc/brush-chart)：支持区间缩放与拖选的长历史序列图。
- [迷你折线图（Sparkline）](/arc/sparkline)：嵌在表格行或指标卡中的极简趋势线。
- [仪表盘（Gauge）](/arc/gauge)：展示单一当前值相对阈值区间的位置。
- [动态数字（Animated counter）](/arc/animated-counter)：无需坐标轴的纯滚动数值读数。

## 源码

- `src/AwA.Arc.AdvancedCharts/RealtimeStream.cs`
- NuGet 包：`AwAUI.Arc.AdvancedCharts`
