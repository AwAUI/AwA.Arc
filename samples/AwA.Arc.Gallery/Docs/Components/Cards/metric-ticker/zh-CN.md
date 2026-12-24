---
title: "指标行情条"
summary: "横向 KPI 实时遥测条，支持可点击指标单元格、涨跌语义胶囊、悬停暂停与基于 UIClock 的可选自动轮播。"
---

<Demo name="Interactive KPI telemetry strip" />

## 何时使用

`MetricTicker` 将多个实时核心指标收拢到一条带有细分割线的横向遥测带（`Role.Region`）中。每个 `MetricTickerItem` 都会渲染为一个可点击按钮单元格，依次呈现指标名称、`tabular-nums` 等宽数值以及涨跌胶囊（根据 `Change` 自动决定颜色与箭头，也支持通过 `ChangeText` 自定义变化标签）。开启 `AutoRotate` 后，`MetricTicker` 会通过 `UIClock` 定时推进起始偏移，并借助零重建 2D FLIP 动画将重排后的单元格平滑滑入位置。

- **页面顶部状态栏与监控条**：在控制台或仪表盘顶部横向排布 `"ARR"`、`"P99 Latency"`、`"Error Rate"`、`"Active Users"` 与 `"Cache Hit"`，不挤占下方主图表空间。
- **可交互指标下钻**：通过 `OnItemClick` 响应单元格点击或键盘激活，弹出详情提示、切换图表序列或高亮当前排查指标。
- **支持悬停暂停的轮播大屏**：在运维大屏或实时看板上启用 `AutoRotate="true"`，同时保持默认的 `PauseOnHover="true"`，鼠标移入即可暂停滚动以便细读数值。
- **基点与自定义单位变化标签**：通过 `ChangeText` 覆盖默认百分比格式（例如 `"+2 bps"`、`"+22 vs last wk"`、`"+1.8 pts"`），同时保留数值型 `Change` 驱动涨跌配色。

## 何时不用

- **突出单个核心数值并附带说明与底部折线**：请使用 [指标卡（Metric card）](/arc/metric-card)，提供更大字号的主数字与独立 `Footer` 插槽。
- **需要观察长周期历史曲线走势**：请使用 [迷你折线图（Sparkline）](/arc/sparkline) 或 [折线图（Line chart）](/arc/line-chart)；行情条仅呈现最新读数与单次变化。
- **展示同一总量的各组成部分占比**：请使用 [分段比例条（Split bar）](/arc/split-bar)。
- **需要立即处理的异常或告警通知**：请使用 [警告提示（Alert）](/arc/alert) 或 [轻提示（Toast）](/arc/toast)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件样式：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<MetricTicker Items="@metrics"
              AutoRotate="true"
              IntervalMs="3000"
              PauseOnHover="true"
              OnItemClick="@InspectMetric" />

@code {
    IReadOnlyList<MetricTickerItem> metrics =>
    [
        new("arr", "ARR", "$4.82M", +12.4),
        new("p99", "P99 Latency", "24ms", -8.1),
        new("err", "Error Rate", "0.02%", -0.4),
        new("dau", "Active Users", "84.2k", +5.7),
    ];

    void InspectMetric(MetricTickerItem item)
    {
        // 打开指标详情抽屉或切换当前选中项
    }
}
```

### C# 组件用法

```csharp
using AwA.Arc;

var ticker = new MetricTicker
{
    AutoRotate = true,
    IntervalMs = 2800,
    PauseOnHover = true,
    Items =
    [
        new("arr", "ARR", "$4.82M", +12.4),
        new("p99", "P99 Latency", "24ms", -8.1),
        new("err", "Error Rate", "0.02%", -0.4),
        new("dau", "Active Users", "84.2k", +5.7),
        new("hit", "Cache Hit", "96.4%", +1.9),
    ],
    OnItemClick = item => InspectMetric(item),
};
```

### 结构组成

`MetricTicker` 渲染一个可横向滚动的面板容器（`flex w-full items-center gap-1 overflow-x-auto rounded-panel border border-border bg-surface px-2 py-1.5 shadow-resting divide-x divide-border-subtle`），带有 `Role.Region` 与 `AriaLabel="Metric ticker"`：

1. **指标单元格（`data-slot="arc-metric-ticker-cell"`）**：每个 `MetricTickerItem` 渲染为一个 `<button type="button">`（带有 `data-item-id="{item.Id}"`），具备悬停高亮（`hover:bg-surface-muted/70`）与键盘焦点环。
2. **指标名称（`Label`）**：紧凑次级文本（`text-xs font-medium text-secondary`）。
3. **指标数值（`Value`）**：半粗体等宽数字（`text-sm font-semibold tabular-nums text-foreground`）。
4. **变化胶囊**：圆角胶囊（`rounded-pill px-2 py-0.5 text-[11px] font-medium`），当 `Change > 0` 时显示 `ArcIcons.TrendingUp` 与成功色，当 `Change < 0` 时显示 `ArcIcons.TrendingDown` 与危险色，当 `Change == 0` 时显示中性背景且不带箭头。

### 自动轮播与 `PauseOnHover`

`AutoRotate` 默认为 `false`，避免在页面静止时产生不必要的后台定时器。当 `AutoRotate="true"` 且 `Items.Count > 1` 时，`MetricTicker` 会通过 `UIClock` 按 `Math.Max(300, IntervalMs)` 毫秒的间隔递增 `data-offset`。当 `PauseOnHover="true"`（默认值）时，指针悬停会将 `data-paused` 设为 `"true"` 并挂起计时器，指针移出后恢复。

## 示例

### 自定义变化标签

当需要展示基点、绝对增量或百分点变化时，可在 `MetricTickerItem` 中设置 `ChangeText` 覆盖默认百分比格式，同时保留数值型 `Change` 驱动胶囊颜色与箭头方向。

<Demo name="Custom delta labels" />

```xml
@using AwA.Arc

<MetricTicker Items="@customDeltas" class="w-full max-w-[600px]" />

@code {
    IReadOnlyList<MetricTickerItem> customDeltas =>
    [
        new("uptime", "Global SLO", "99.99%", +0.02, "+2 bps"),
        new("deploys", "Weekly deploys", "148", +18.0, "+22 vs last wk"),
        new("cache", "Edge cache hit", "94.6%", +1.8, "+1.8 pts"),
    ];
}
```

```csharp
var customTicker = new MetricTicker
{
    Class = "w-full max-w-[600px]",
    Items =
    [
        new("uptime", "Global SLO", "99.99%", +0.02, "+2 bps"),
        new("deploys", "Weekly deploys", "148", +18.0, "+22 vs last wk"),
        new("cache", "Edge cache hit", "94.6%", +1.8, "+1.8 pts"),
    ],
};
```

## 设计令牌

`MetricTicker` 引用的主要令牌：

`--arc-background`、`--arc-surface`、`--arc-surface-muted`、`--arc-foreground`、`--arc-secondary`、`--arc-border`、`--arc-border-subtle`、`--arc-success`、`--arc-success-subtle`、`--arc-danger`、`--arc-danger-subtle`、`--arc-focus-ring`、`--arc-shadow-resting`、`--arc-radius-panel`、`--arc-radius-control`、`--arc-radius-pill`

## 动效

- 基于 `LayoutFlipAnimator`（`ArcMotionPresets.Smooth`）与 `MetricTickerItem.Id` 键追踪实现零重建 2D FLIP 布局过渡，轮播重排时单元格平滑滑入新位置。
- 所有轮播定时均通过 AwAUI 的 `UIClock` 调度，并在 `OnUnmount` 时自动释放，确保桌面端、浏览器与无头测试中的时序一致。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用 `UIClock` 轮播与 2D FLIP 平滑位移；**Reduced** 保留步进切换但取消空间 FLIP 滑动；**Off** 停止自动轮播并立即落位。

## 无障碍与键盘

- 根容器使用 `Role.Region` 与默认 `AriaLabel="Metric ticker"`（若同一页面包含多个行情条，可通过 `Rest` 传入自定义 `aria-label`）。
- 每个指标单元格均渲染为原生 `<button type="button">`，具备 `focus-visible:ring-2 focus-visible:ring-focus-ring`，支持 `Tab` / `Shift+Tab` 切换焦点及 `Enter` / `Space` 触发 `OnItemClick`。
- 趋势箭头 SVG 均带有 `aria-hidden="true"` 与 `pointer-events-none`，`Change` / `ChangeText` 保留明确的正负号（`"+"` / `"-"`），确保变化方向不依赖颜色单独传达。
- 基于 OKLCH 主题令牌构建，在浅色、深色与高对比度外观下维持清晰对比度。

## API 参考

`MetricTicker` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<MetricTickerItem>` | `[]` | 行情条中横向渲染的指标项集合。 |
| `AutoRotate` | `bool` | `false` | 当 `Items.Count > 1` 且动效未设为 `Off` 时，通过 `UIClock` 自动轮播指标顺序。 |
| `IntervalMs` | `int` | `3000` | 启用 `AutoRotate` 时的轮播间隔（毫秒，内部最小限制为 `300` ms）。 |
| `PauseOnHover` | `bool` | `true` | 指针悬停在行情条上方时是否暂停自动轮播。 |
| `OnItemClick` | `Action<MetricTickerItem>?` | `null` | 点击或键盘激活某项指标单元格时触发的回调，参数为对应的 `MetricTickerItem`。 |
| `Class` | `string?` | `null` | 合并到行情条根容器上的附加 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配的附加属性并转发到根元素（如自定义 `aria-label`）。 |

## 配套类型

### `MetricTickerItem`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 稳定键名，用于 FLIP 布局追踪与单元格的 `data-item-id` 属性。 |
| `Label` | `string` | `—` | 单元格前部显示的简短指标名称。 |
| `Value` | `string` | `—` | 经过格式化的核心数值，以 `tabular-nums` 等宽字体渲染。 |
| `Change` | `double` | `0.0` | 数值型涨跌幅，用于决定胶囊配色、箭头方向以及 `ChangeText` 为空时的默认百分比格式。 |
| `ChangeText` | `string?` | `null` | 可选的自定义变化标签文本（如 `"+2 bps"`），设置后覆盖自动生成的百分比文本。 |

## 相关组件

- [指标卡（Metric card）](/arc/metric-card)：突出单个核心指标的展示卡片，带趋势胶囊、图标徽章与底部插槽。
- [卡片（Card）](/arc/card)：提供 `CardHeader`、`CardTitle`、`CardDescription`、`CardContent` 与 `CardFooter` 插槽的模块化容器。
- [迷你折线图（Sparkline）](/arc/sparkline)：呈现近期时间序列波动的紧凑内联趋势线。
- [分段比例条（Split bar）](/arc/split-bar)：展示同一总量下各部分比例分布的横向条形图。
- [实时访客（Live visitors）](/arc/live-visitors)：用于分析页面的实时在线访客摘要卡片。

## 源码

- `src/AwA.Arc.Primitives/Cards/MetricTicker.cs`
- NuGet 包：`AwAUI.Arc`
