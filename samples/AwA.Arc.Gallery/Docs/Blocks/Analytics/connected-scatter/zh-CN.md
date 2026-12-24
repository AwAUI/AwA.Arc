---
title: "连接散点图"
summary: "将两个联动指标在 12 个月内的演变绘制为一条连续轨迹：可拖动滑块或按月回放观察行进方向，同步更新 X/Y 指标读数与健康目标区状态，并支持在多组指标轨迹间切换。"
---

<Demo name="Connected scatter" />

## 何时使用

`ConnectedScatter` 用于展现两个彼此关联的指标如何随时间同步变化。它不像普通折线图那样把两个指标拆成两条各自独立的曲线，而是把每个月绘制为坐标点 `(XValue, YValue)`，按时间顺序串联为一条带渐进轨迹、高亮当前节点以及 `TargetY` 健康阈值填充区的路径。

- **Rule of 40 与 SaaS 经营效率**：将 `YoY ARR Growth (%)` 放在横轴、`FCF Margin (%)` 放在纵轴，并以 `18%` 为健康基准线，清晰观察增长与现金流利润率何时跨入目标区间。
- **单位经济模型跟踪**：切换至 `Unit Economics`（`CAC Payback` 对 `Net Retention`），追踪获客回收周期缩短与净收入留存率提升在 12 个月内的协同变化。
- **按月讲述业务演进**：点击 `Play` 以每 `420 ms` 步进一个月的节奏自动回放轨迹，或使用底部 `Slider` 与 `←` / `→` 按钮逐月定位，顶部三张指标卡会实时联动重算。

## 何时不用

- **仅观察单一指标随时间的变化**：当横轴本身就是时间而非第二个业务指标时，请使用 [折线图](/arc/line-chart)、[指标探索器](/arc/metric-explorer) 或 [收入探索器](/arc/revenue-explorer)。
- **单变量时间轴回放**：若只需回放单条时间序列曲线而不涉及 X/Y 耦合关系，请使用 [折线回放](/arc/line-replay)。
- **无时间先后顺序的散点分布**：请使用 [柱状图](/arc/bar-chart) 或 [蜂群图](/arc/beeswarm)。

## 用法

安装 `AwAUI.Arc.Blocks.Analytics`，并在应用启动时注册 Arc 主题令牌与分析区块控件：

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Blocks

<ConnectedScatter Title="增长与现金流效率轨迹"
                  Subtitle="拖动滑块或点击播放，追踪 12 个月内两项核心经营指标如何协同跨入健康区间。"
                  Class="w-full" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var trajectory = new ConnectedScatter
{
    Title = "增长与现金流效率轨迹",
    Subtitle = "拖动滑块或点击播放，追踪 12 个月内两项核心经营指标如何协同跨入健康区间。",
    Class = "w-full",
};
```

## 结构与状态

### 顶部切换器、读数磁贴与绘图分层

1. **页眉栏**：显示 `Title`、`Subtitle` 与右上角 `SegmentedControl`，用于在 `"Rule of 40"`（`saas`）和 `"Unit Economics"`（`cac`）轨迹间切换。切换系列时会自动暂停回放并将当前节点定位到最后一个月。
2. **联动读数磁贴**：三张 `KpiTile` 分别展示当前月份的 `XLabel` 数值及相对首月变化、`YLabel` 数值及相对首月变化，以及目标区域状态（当 `YValue >= TargetY` 时显示 `"Healthy"`，否则显示 `"Below target"`）。
3. **轨迹绘图画布（`DrawingSurface`）**（`580f × 270f`，`style="width: 100%; height: 270px;"`）：
   - **健康目标区**：在 `TargetY` 上方绘制 `0.10` 不透明度的 `--arc-success` 浅绿区域，并配虚线目标基准线。
   - **背景幽灵轨迹**：以柔和边框色（`0.7` 不透明度）画出完整的 12 个月轮廓，便于在拖动回看时保留全局参考。
   - **激活轨迹与节点**：从首月到 `headIdx` 的线段按时间由浅入深渐变透明度（`0.35` 至 `1.0`），历史节点绘为空心圆环，当前头部节点带外圈光晕并在处于健康区时转为 `--arc-success`。
4. **回放与进度条栏**：包含 `Play` / `Pause` 切换按钮（停在末尾时点击会从第 1 个月重新开始）、`←` / `→` 步进按钮、覆盖全周期的 `Slider` 以及当前月份轮廓 `Badge`。

### 计时器生命周期

自动回放通过 `UseEffect` 在 `Root.Clock` 上调度每 `420 ms` 触发一次的定时器，并在 `OnUnmount()`、暂停、手动拖动滑块或切换系列时立即释放计时器。

### 组合与通用属性

`ConnectedScatter` 支持标准 AwA.Arc 组合属性：`Class` 会将 Tailwind/Arc 工具类合并至外层容器，`Rest` 通过 `[CaptureUnmatchedAttributes]` 将未匹配属性透传至根元素。

### 设计令牌

本区块及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-subtle`、`--arc-danger`、`--arc-focus-ring`、`--arc-foreground`、`--arc-series-1`、`--arc-success`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-text-muted`、`--arc-text-secondary`

## 动效

- 回放时以每 `420 ms` 一个月的节奏推进当前头部节点并触发 `DrawingSurface` 重绘（`PaintVersion` 绑定至 `headIdx` 与当前系列），按钮与磁贴则应用 `.arc-block-pill` 与 `.arc-analytics-surface` 过渡效果。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用按钮和表面状态过渡；**Reduced** 收敛为 `120ms` 淡入淡出；**Off** 立即应用状态更新。

## 无障碍与键盘

- `Play` / `Pause` 按钮、`←` / `→` 步进按钮、页眉 `SegmentedControl` 以及 `Slider` 均支持键盘聚焦，并显示清晰的 `focus-visible:ring-2 focus-visible:ring-focus-ring` 焦点环。
- 是否达标始终通过明确文字（`"Healthy"` / `"Below target"`）与带符号变化值呈现在读数卡中，不依赖颜色单独传递信息。
- 内置礼貌实时播报区域 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在切换轨迹系列时向屏幕阅读器播报当前所选系列名称。

## API 参考

`ConnectedScatter` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Connected scatter trajectory"` | 页眉栏显示的主标题。 |
| `Subtitle` | `string` | `"Track two coupled metrics across 12 months. Scrub or play to trace how efficiency and growth move together."` | 显示在主标题下方的辅助说明文本。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `ConnectedScatterSeries` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 轨迹系列的唯一标识，与页眉 `SegmentedControl` 选项对应。 |
| `Name` | `string` | `—` | 显示在系列切换器中的名称。 |
| `XLabel` | `string` | `—` | 横轴指标名称，同时显示在第一张读数卡与图表底部坐标标签中。 |
| `YLabel` | `string` | `—` | 纵轴指标名称，同时显示在第二张读数卡与图表顶部坐标标签中。 |
| `XUnit` | `string` | `—` | 附加在 X 轴数值后的单位后缀（如 `"%"` 或 `" mo"`）。 |
| `YUnit` | `string` | `—` | 附加在 Y 轴数值后的单位后缀（如 `"%"`）。 |
| `TargetY` | `double` | `—` | 纵轴健康目标阈值，大于等于该值的区域着为健康目标区。 |
| `Points` | `IReadOnlyList<ConnectedScatterPoint>` | `—` | 按时间顺序排列的月度 `(XValue, YValue)` 坐标点列表。 |

### `ConnectedScatterPoint` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Month` | `string` | `—` | 月份标签（如 `"Aug 25"` 或 `"Jul 26"`）。 |
| `XValue` | `double` | `—` | 绘制在横轴上的指标数值。 |
| `YValue` | `double` | `—` | 绘制在纵轴上的指标数值。 |

## 相关组件

- [折线回放](/arc/line-replay)：支持播放/暂停与时间轴拖动的单系列折线回放组件。
- [指标探索器](/arc/metric-explorer)：带时间窗口切换与上期对比的多指标卡片分析面板。
- [收入探索器](/arc/revenue-explorer)：包含时间范围预设与十字线读数的月度经常性收入堆叠图。
- [KPI 下钻](/arc/kpi-drilldown)：可展开趋势图与维度拆解的核心 KPI 卡片组。

## 源码

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/ConnectedScatter.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Analytics`
