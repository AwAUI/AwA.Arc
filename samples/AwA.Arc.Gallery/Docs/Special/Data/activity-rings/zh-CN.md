---
title: "活动圆环"
summary: "用于展示每日目标的同心进度圆环。每个圆环从 12 点方向顺时针随弹簧填充，达标合拢后可继续绕圈最多四圈，并支持悬停聚焦高亮与滚动数字图例。"
---

<Demo name="ActivityRings" />

## 何时使用

`ActivityRings` 以一组从外到内排列的同心圆环同时展示多个每日目标。每个圆环从 12 点钟方向随弹簧顺时针填充，达到目标时合拢；超过 100% 后继续绕圈（最多四圈），新的一圈覆盖在上一圈上方并在头部前沿投下弧形阴影，让超额完成一目了然。数值更新时圆环从当前位置平滑过渡；鼠标悬停或键盘聚焦任意圆环或图例行时，对应圆环会提升亮度、其余圆环柔和变暗，并在圆环中央显示实时数值读数。

- **日常健康与运动目标**：活动消耗热量、锻炼分钟数、站立小时数、步数或饮水打卡。
- **习惯追踪与连续打卡**：隐藏图例（`IsLegendVisible="false"`）并排放置多个小圆环，快速概览一整周的完成情况。
- **允许超额的业务指标**：销售额、学习时长或资源利用率等超出 100% 仍有直观展示意义的场景。

## 何时不用

- **需要精确对比多个数值**：圆环偏重趋势与完成感；若用户需要横向比较精确大小，请使用柱状图或 [Metric card](/arc/metric-card)。
- **目标数量超过四个**：内圈直径过小会难以分辨，请改用进度条列表或 [Usage meter](/arc/usage-meter)。
- **单一指标或硬性配额上限**：使用 [Gauge](/arc/gauge)、[Progress ring](/arc/progress-ring) 或 [Donut chart](/arc/donut-chart) 更简洁。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Visuals 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Special

<ActivityRings Label="今日目标"
               Rings="@(new ActivityRing[]
               {
                   new("活动", 380, 520, "kcal"),
                   new("锻炼", 22, 30, "min"),
                   new("站立", 9, 12, "hr")
               })" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

var rings = new ActivityRings
{
    Label = "今日目标",
    Rings =
    [
        new ActivityRing("活动", 380, 520, "kcal"),
        new ActivityRing("锻炼", 22, 30, "min"),
        new ActivityRing("站立", 9, 12, "hr"),
    ],
    OnGoalReached = ring => Console.WriteLine($"{ring.Label} 已达标！"),
};
```

每个 `ActivityRing` 通过 `Value / Goal` 计算进度（限制在 `[0, 4]` 圈范围内）。未指定 `Color` 时按顺序使用当前主题的系列颜色；`EndColor` 可选覆盖圆弧前沿的渐变色（默认自动基于 OKLCH 推导出高亮尾色）。

### 超额绕圈与重播

圆环在达标后最多可继续绕满四圈（`ActivityRings.MaxProgress`），上层圆弧前缘的弧形投影严格裁切在轨道内。挂载后当某个圆环首次达到或超过 100% 时，会触发 `OnGoalReached` 并更新礼貌型实时播报文本 `Announcement`。可通过调用 `Replay()` 或递增 `ReplayToken` 让圆环从零重新错峰填充。

### 不带图例的紧凑圆环

将 `IsLegendVisible` 设为 `false`，并调小 `Diameter`（例如 `48`）、`RingThickness`（`5`）和 `RingGap`（`1.5`），即可用于周历打卡或紧凑仪表卡片。当 `RingThickness < 10` 时，起点方向箭头（`ShowStartArrows`）会自动隐藏。

### 组合与外壳属性

`ActivityRings` 支持 AwAUI 通用组合属性：`Class` 用于合并根容器上的 Tailwind/Arc 工具类，`Rest` 转发未匹配特性。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 首次显示或触发 `Replay()` 时，圆环按 `RingStagger`（默认间隔 90 ms）从外到内依次以弹簧（`FillDuration` 900 ms、`FillBounce` 0.18）顺时针填满，图例数字同步向上滚动。
- 后续数值变更从当前角度继续平滑过渡，中途再次变化时保留速度。
- 全部圆弧、起点箭头、悬停高亮与图例小圆环均通过 `DrawingSurface` + `InvalidatePaint()` 绘制，每帧零 DOM 重建。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用弹簧填充、错峰入场与滚动数字；**Reduced** 与 **Off** 直接显示目标数值与圆弧。

| 变化 | Full | Reduced | Off |
| --- | --- | --- | --- |
| 首次显示 / `Replay()` | 圆环按顺序错峰弹簧填满 | 立即显示目标值 | 立即显示目标值 |
| 数值更新 | 从当前位置平滑弹簧过渡 | 直接跳至新数值 | 直接跳至新数值 |
| 图例数字 | 滚动递增/递减 | 立即切换 | 立即切换 |

## 无障碍与键盘

- 根容器暴露 `role="image"`、`aria-label`（取自 `Label`）以及由 `Describe()` 生成的 `aria-description`（例如 `"Move: 380 of 520 kcal, 73 percent."`）。
- 隐藏的实时区域（`role="status"`、`aria-live="polite"`）会在圆环达标时播报 `{ring.Label} {GoalReachedText}`。
- 当 `IsLegendVisible` 为 `true` 时，每一行图例均可键盘聚焦（`Tab` / `Shift+Tab`，`tabindex="0"`）；聚焦或悬停图例行或圆环会更新 `FocusedIndex` / `HoveredIndex`、触发 `OnHoveredIndexChanged`，并展示中心指标读数。

## 响应式表现

- 空间充足时按 `Diameter`（默认 168 px，范围 `[20, 512]`）渲染，容器更窄时会自动缩放以适应。
- 根容器采用可换行弹性布局（`inline-flex flex-wrap items-center justify-center`），横向空间不足时图例会自动折行到圆环下方，过长的目标名称以省略号截断。

## API 参考

`ActivityRings` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Rings` | `IReadOnlyList<ActivityRing>?` | `null` | 从外到内排列的同心圆环列表；为 null 或空时默认展示 Move、Exercise 与 Stand。 |
| `Label` | `string` | `"Activity"` | 整组活动圆环的无障碍名称。 |
| `IsLegendVisible` | `bool` | `true` | 是否在圆环旁显示包含目标名称和滚动数值的图例。 |
| `Diameter` | `float` | `168` | 圆环外径逻辑像素（限制在 `[20, 512]`）。 |
| `RingThickness` | `float` | `15` | 每个圆环的描边粗细（限制在 `[1.5, 48]`）。 |
| `RingGap` | `float` | `3` | 相邻圆环之间的径向间距（限制在 `[0, 24]`）。 |
| `LegendSpacing` | `float` | `24` | 圆环画布与图例之间的间距（限制在 `[4, 64]`）。 |
| `ShowStartArrows` | `bool` | `true` | 当 `RingThickness >= 10` 时是否在 12 点起点处绘制方向箭头。 |
| `FillDuration` | `TimeSpan` | `900 ms` | 圆环填充弹簧的视觉时长。 |
| `FillBounce` | `double` | `0.18` | 弹簧回弹系数，范围 `[0, 0.9]`。 |
| `RingStagger` | `TimeSpan` | `90 ms` | 首次显示或 `Replay()` 时各圆环之间的错峰延迟。 |
| `GoalReachedText` | `string` | `"goal reached"` | 圆环合拢达标时跟在名称后的播报后缀。 |
| `ReplayToken` | `int` | `0` | 递增此令牌即可声明式触发 `Replay()`，无需组件引用。 |
| `OnGoalReached` | `Action<ActivityRing>?` | `null` | 当圆环在挂载后从低于目标变为达到或超过 100% 时调用。 |
| `OnHoveredIndexChanged` | `Action<int?>?` | `null` | 当悬停或聚焦的圆环索引变化时调用（清除时为 `null`）。 |
| `HoveredIndex` | `int?` | `—` | 当前鼠标悬停的圆环索引（只读，无悬停时为 `null`）。 |
| `FocusedIndex` | `int?` | `—` | 当前键盘聚焦的圆环索引（只读，无聚焦时为 `null`）。 |
| `Announcement` | `string?` | `—` | 最近一次圆环达标生成的礼貌型实时播报文本（只读）。 |
| `Class` | `string?` | `null` | 合并到根容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配特性集合。 |

## 配套类型

### `ActivityRing`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 显示在图例和无障碍描述中的目标短名称。 |
| `Value` | `double` | `—` | 当前已完成的进度数值。 |
| `Goal` | `double` | `100.0` | 代表 100%（一满圈）的目标数值。 |
| `Unit` | `string?` | `null` | 可选单位后缀，如 `"kcal"`、`"min"` 或 `"hr"`。 |
| `Color` | `Color?` | `null` | 可选基础颜色；为 null 时按索引使用主题系列颜色。 |
| `EndColor` | `Color?` | `null` | 可选前沿扫光渐变终点色；为 null 时在 OKLCH 色彩空间自动推导亮色。 |
| `Progress` | `double` | `—` | 计算属性，归一化进度（`Value / Goal`），限制在 `[0, ActivityRings.MaxProgress]`。 |

## 相关组件

- [Booking pill](/arc/booking-pill)：集成地点、日期范围与人数选择的紧凑预订搜索栏。
- [Date reel](/arc/date-reel)：具有惯性阻尼与圆柱透视的滚轮日期选择器。
- [Gauge](/arc/gauge)：展示单一刻度数值的径向仪表盘。
- [Usage meter](/arc/usage-meter)：带硬性上限的线性配额进度条。

## 源码

- `src/AwA.Arc.Special.Visuals/Data/ActivityRings.cs`
- NuGet 包：`AwAUI.Arc.Special`
