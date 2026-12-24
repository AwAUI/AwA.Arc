---
title: "折线回放"
summary: "重放一天的数据演变：随着时钟推进逐步绘出折线，到达你标记的里程碑时自动解锁事件卡片，支持暂停、拖动到任意时刻或切换倍速。"
---

<Demo name="Line replay" />

## 何时使用

`LineReplay` 适合展示“时间先后本身就是叙事主线”的时序指标。随着播放头沿 `Values` 与 `TimeLabels` 推进，折线和面积填充会在全天虚线轮廓上方逐步展开；每当播放头跨过某个 `ReplayMilestone` 的 `PointIndex`，对应的事件卡片便从锁定态（`"Upcoming"`）解锁为 `"Revealed"`，直观呈现事件诱因与后续走势的因果关系。

- **上线发布日流量复盘**：回放 24 小时请求量变化，展示博文发布、自动扩容与恢复稳态的完整过程。
- **故障事后复盘**：带领团队按时间顺序回看从告警触发、切流止损到指标回落的全程变化。
- **可交互的数据叙事**：读者可以随时播放/暂停、通过 `Slider` 拖动到任意时刻、切换 `1×` / `2×` / `4×` 倍速，或点击里程碑卡片直接跳转。

## 何时不用

- **直接并排对比多组序列**：无需按时间回放、希望同时查看多条曲线走势时，请使用 [小倍数折线图（Small multiples）](/arc/small-multiples) 或 [折线图（Line chart）](/arc/line-chart)。
- **表格行内或 KPI 磁贴中的紧凑趋势线**：请使用 [迷你折线图（Sparkline）](/arc/sparkline)。
- **需要精确查表对比数值**：请使用 [表格（Table）](/arc/table) 或 [数据网格（Data grid）](/arc/data-grid)。

## 用法

安装 `AwAUI.Arc.Blocks.Analytics`，并在应用启动时注册一次 Arc 主题令牌与分析区块控件：

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Blocks

<LineReplay Title="Launch day traffic replay"
            Subtitle="Watch 24 hours of live requests unfold. Milestones reveal automatically as the playhead crosses them."
            Values="@_hourlyRequests"
            TimeLabels="@_hourLabels"
            Milestones="@_launchMilestones" />
```

### 命令式 C# 用法

```csharp
var replay = new LineReplay
{
    Title = "Incident #412 traffic replay",
    Subtitle = "Request throughput from initial spike through edge failover.",
    Values = [1200, 1450, 2900, 4800, 5100, 3400, 2100, 1950],
    TimeLabels = ["08:00", "09:00", "10:00", "11:00", "12:00", "13:00", "14:00", "15:00"],
    Milestones =
    [
        new ReplayMilestone(2, "10:00", "Traffic spike detected", "Ingress doubled within 12 minutes.", BlockStatusTone.Warning),
        new ReplayMilestone(4, "12:00", "Failover activated", "Secondary region absorbed 60% of load.", BlockStatusTone.Accent),
        new ReplayMilestone(6, "14:00", "Latency stabilized", "Error rate returned below 0.05%.", BlockStatusTone.Success),
    ],
};
```

## 结构与状态

### 结构组成

1. **顶部标题栏（`BlockParts.HeaderBar`）**：展示 `Title`、`Subtitle`、当前时刻徽章（`"{currentTime} UTC"`，播放时带状态圆点），以及 `1×` / `2×` / `4×` 速度选择器（`SegmentedControl`）。
2. **KPI 指标概览行**：三张 `BlockParts.KpiTile` 卡片实时展示当前时刻吞吐量（`Current throughput`，单位 `req/s`）、截至当前的最大峰值（`Peak so far` 及已回放小时数）与已解锁里程碑计数（`Milestones reached`）。
3. **折线画布（`DrawingSurface`）**：绘制 4 条水平参考网格线、完整序列的虚线轮廓、播放头之前的半透明面积与 `2.5 px` 实线、已到达里程碑的虚线竖桩与语义色圆点，以及当前播放头竖线和高亮圆点。
4. **播放控制条**：包含 `"Play"` / `"Pause"` 按钮、`"Restart"` 重置按钮、连续时间 `Slider`（`0` 到 `Values.Count - 1`）以及等宽字体显示的实时吞吐读数。
5. **里程碑卡片网格**：`PointIndex <= playhead` 的卡片显示为高亮实线边框并揭晓 `Title`、`Detail` 与 `"Revealed"` 状态；尚未到达的卡片显示虚线锁定状态（`"Milestone locked"`）。点击任意卡片会暂停播放并将播放头跳转至该里程碑。

### 倍速播放与跳转行为

- 当播放头已处于末尾时点击 `"Play"`，会自动倒回至索引 `0` 并重新播放。
- `1×`、`2×` 与 `4×` 倍速分别以 `420 ms`、`220 ms` 与 `110 ms` 的周期通过 `Root.Clock` 步进播放头。
- 拖动 `Slider`、点击 `"Restart"` 或点击任意里程碑卡片均会暂停自动播放，并即时同步画布、KPI 磁贴与卡片解锁状态。

### 组合与外壳属性

`LineReplay` 支持 AwAUI 外壳规范：`Class` 将额外工具类合并至 `BlockParts.Shell`（`arc-block-line-replay`），`Rest` 透传未匹配属性。

### 设计令牌

该组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **时钟步进回放**：播放期间通过 `Root.Clock` 按 `420 ms`（`1×`）、`220 ms`（`2×`）或 `110 ms`（`4×`）调度下一帧位置，并递增 `PaintVersion` 驱动 `DrawingSurface` 重绘折线与解锁节点。
- **拖拽与跳转**：拖动滑块或点击里程碑卡片立即定位，无需等待定时器；组件卸载时自动清理时钟句柄。

## 无障碍与键盘

- **实时播报区**：通过 `BlockAnnouncer` 在调整倍速（`"Playback speed set to 2x"`）、重置时间轴与跳转里程碑时向屏幕阅读器播报状态。
- **文本数值同步**：画布中的所有关键读数均同步呈现在 KPI 磁贴、控制条 `req/s` 文本及里程碑卡片中，触控和读屏用户无需悬停即可获取完整信息。
- **多维度状态标识**：里程碑同时使用 `BlockStatusTone` 色彩和 `"Revealed"` / `"Upcoming"` 文字徽标加以区分。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在倍速 `SegmentedControl`、`"Play"` / `"Pause"`、`"Restart"` 与时间轴 `Slider` 之间移动焦点。 |
| `Left` / `Right`（位于 `Slider` 或倍速 `SegmentedControl`） | 向前/向后单步移动播放头，或切换 `1×` / `2×` / `4×` 播放速度。 |
| `Enter` / `Space` | 切换播放/暂停或触发重新开始。 |

## API 参考

`LineReplay` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Launch day traffic replay"` | 显示在区块顶部栏的主标题文本。 |
| `Subtitle` | `string` | `"Watch 24 hours of live requests unfold. Milestones reveal automatically as the playhead crosses them."` | 标题下方的补充说明文本。 |
| `Values` | `IReadOnlyList<double>` | `DefaultValues`（24 项） | 沿时间轴绘制的数值序列。 |
| `TimeLabels` | `IReadOnlyList<string>` | `DefaultLabels`（24 项） | 与 `Values` 按索引对应的时刻标签（缺少时回退为 `"{index}:00"`）。 |
| `Milestones` | `IReadOnlyList<ReplayMilestone>` | `DefaultMilestones`（4 项） | 绑定到指定 `PointIndex` 的事件里程碑列表，随播放头经过自动解锁。 |
| `Class` | `string?` | `null` | 合并到组件外壳的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `BlockStatusTone` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Neutral` | `0` | 中性灰阶样式，用于常规提示性节点。 |
| `Accent` | `1` | 主题强调色样式，适合流量爬坡或关键发布节点。 |
| `Success` | `2` | 成功绿色样式，适合上线完成、恢复稳态等正向里程碑。 |
| `Warning` | `3` | 警告琥珀色样式，适合自动扩容或阈值预警节点。 |
| `Danger` | `4` | 危险红色样式，适合故障告警或服务异常事件。 |

### `ReplayMilestone` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `PointIndex` | `int` | `—` | 里程碑在 `Values` 中的从零开始索引，决定图表标点位置与解锁时机。 |
| `TimeLabel` | `string` | `—` | 显示在里程碑徽标与未解锁提示中的时刻文本。 |
| `Title` | `string` | `—` | 播放头到达 `PointIndex` 后在卡片中揭晓的事件标题。 |
| `Detail` | `string` | `—` | 卡片解锁后展示的事件详情说明。 |
| `Tone` | `BlockStatusTone` | `—` | 控制图表竖桩圆点与卡片徽标颜色的语义色调。 |

## 相关组件

- [小倍数折线图（Small multiples）](/arc/small-multiples)：带共享/独立 Y 轴切换、排序与全局十字准线的同步小型折线图网格。
- [折线图（Line chart）](/arc/line-chart)：用于在单张坐标系内直接对比多条折线序列的基础图表。
- [迷你折线图（Sparkline）](/arc/sparkline)：适合嵌入 KPI 磁贴或表格行内的紧凑趋势图。

## 源码

- `src/AwA.Arc.Blocks.Analytics/Blocks/LineCharts/LineReplay.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Analytics`
