---
title: "活动地形"
summary: "把一周逐小时的活动呈现为三维地形：可旋转、缩放、悬停查看某小时数值、点击飞入单根柱子、压平为热力图，并在下方同步读取总量、高峰时段与最繁忙的一天。"
---

<Demo name="Activity terrain" />

## 何时使用

`ActivityTerrain` 将完整一周 7×24 小时（周一 `00:00` 至周日 `23:00`）渲染为立于网格底面上的 168 根三维柱体。每根柱子的高度与 OKLab 色彩强度共同编码每小时的活动量，使早晨爬坡、午间回落、周末低谷和突发异常峰一眼可见。悬停柱子时会将其抬起，投射十字准星带与 X 射线虚线顶框，并跟随显示包含 24 小时迷你直方图的浮层详情卡；点击柱子可将镜头飞入该小时，下方摘要栏同步计算每周总计、周环比变化、三大高峰时段以及最繁忙的一天。

- **产品分析总览**：按周展示每小时的访问量、注册或搜索流量，快速识别高峰使用窗口与低影响的维护时段。
- **工程与 CI 遥测**：对比每小时的构建、部署与合并次数，观察交付节奏与周五晚间是否保持平稳。
- **值班与故障排查**：将 `Tone` 设为 `ActivityTerrainTone.Danger` 并配合 `HigherIsBetter = false`，让异常高峰在地形与周环比徽章中同时以危险红凸显。
- **客服与运营排班**：结合摘要区的高峰时段按钮与工作时间占比，按真实需求对齐班次安排。

## 何时不用

- **跨数月或全年的按天日历**：`ActivityTerrain` 固定为 7 天 × 24 小时；需要按天查看全年密度请使用 [Activity heatmap](/arc/activity-heatmap)。
- **需要精确对比的分类数值**：透视投影会让远端柱子视觉缩小；当精确比对单值比观察周节奏更重要时，请改用 [Bar chart](/arc/bar-chart) 或 [Table](/arc/table)。
- **紧凑型 KPI 磁贴**：三维舞台需要空间供旋转和拾取；密集仪表板卡片请使用 [Metric card](/arc/metric-card) 搭配 [Sparkline](/arc/sparkline)。
- **含负值或比率的任意时序序列**：柱高从零开始且代表非负小时计数；比率或正负波动指标请使用 [Line chart](/arc/line-chart)。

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

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<ActivityTerrain Title="Weekly rhythm"
                 Subtitle="Hourly visits, builds and incidents for Mar 2 to 8, 2026, server time."
                 InitialViewMode="perspective"
                 InitialMetricId="visits"
                 PlayIntro="true" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var terrain = new ActivityTerrain
{
    Title = "Support desk rhythm",
    Subtitle = "Hourly tickets and live chats across the week.",
    Metrics =
    [
        new ActivityTerrainMetric(
            Id: "tickets",
            Label: "Tickets",
            Unit: "tickets",
            Days: weekSeries,
            Tone: ActivityTerrainTone.Accent,
            HigherIsBetter: false,
            PreviousValues: lastWeekValues),
    ],
    InitialMetricId = "tickets",
    PlayIntro = true,
};
```

### 示例

#### 热力图视图

通过 `InitialViewMode="top"` 直接以俯视热力图启动，将全部 168 根柱体压平为高对比度 7×24 色块网格；也可随时通过工具栏分段开关或 `SetViewMode("perspective")` 切回三维透视。

<Demo name="Heat map" />

#### 事故与告警

使用 `ActivityTerrainTone.Danger` 与 `HigherIsBetter: false`，使上升的告警计数在地形色阶与周环比徽章中均呈现为警示红色。

<Demo name="Incidents" />

#### 实时数据刷新

在运行时替换 `Metrics`（或 `Days`）并调用 `RefreshData()`，168 根柱体将以对角波浪节奏同步过渡高度与 OKLab 颜色。

<Demo name="Live data" />

#### 窄容器适配

设置 `CompactLayout = true` 后，工具栏切换器会自动换行堆叠、默认偏航角切为 50°、舞台高度收紧为 `280px`，并将三栏摘要切换为单列堆叠。

<Demo name="Narrow container" />

### 结构与状态

1. **标题与工具栏**：显示 `Title`、`Subtitle`、多指标分段切换器（在未传入 `Days` 且 `Metrics` 多于一项时显示）以及 `Perspective` / `Top view` 视图切换器。
2. **三维舞台（`DrawingSurface`）**：基于针孔透视相机（`ShowpieceOrbitCamera`）与画家算法深度排序绘制，在相机和柱体静止时自动复用保留模式 `DisplayList` 缓存，并绘制底面十字准星带、X 射线虚线顶框与反色坐标轴胶囊标签。
3. **弹簧跟随详情卡与重置按钮**：悬停或聚焦任意小时时，详情卡沿弹簧（`CardFollow`）平滑跟随，展示时段（`HH:00 to HH+1:00`）、当前值、上周对比、当日占比与 24 小时迷你直方图；只要相机离开静止姿态或锁定了某个小时，右上角即出现 `"↺ Reset view"` 按钮。
4. **图例与操作提示**：展示从 `"Fewer"` 到 `"More"` 的 6 级 OKLab 色块刻度及手势提示 `"Drag to orbit · Click a bar to fly in · ⌘/Ctrl + scroll to zoom"`。
5. **摘要栏**：展示本周总量与带箭头的周环比、3 个可点击飞入的高峰时段按钮（触发 `SelectCell`），以及最繁忙的一天和工作时段占比。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **入场俯冲（`PlayIntro = true`）**：在 `ArcMotionLevel.Full` 下挂载时，镜头从高俯角俯冲落位，同时 168 根柱体从 `Monday 00:00` 至 `Sunday 23:00` 沿对角波浪依次升起。
- **指标切换与数据刷新波浪**：调用 `SetMetric` 或 `RefreshData()` 时，每根柱体的高度与 OKLab L/a/b 颜色通道按对角延迟触发弹簧过渡；在 `"perspective"` 与 `"top"` 之间切换时，镜头俯仰角与柱高会平滑同步形变。
- **相机惯性与悬停响应**：拖拽旋转支持释放惯性滑行及 `10°`–`84°` 俯仰橡皮筋回弹；点击柱子会飞入聚焦（缩放 `≥ 1.5×`）；悬停时目标柱抬升、非十字准星单元柔化淡出，详情卡以弹簧跟随。
- **减弱与关闭模式**：遵循 `MotionLevel` 与 `ArcThemeManager.MotionLevel`。在 **Reduced** 或 **Off** 模式下跳过入场波浪与镜头飞行，视图、指标与高亮状态直接切换就位。

## 无障碍与键盘

- `DrawingSurface` 舞台具备独立键盘焦点（`tabindex="0"`），并与工具栏 `SegmentedControl`、`"↺ Reset view"` 按钮及高峰时段行共同组成完整 Tab 导航链路。
- 视图切换、指标切换与视角重置会同步更新内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`），便于辅助技术实时播报状态变更。
- 数值信息不依赖单一颜色传达：详情卡完整展示数字、周环比与当天占比，摘要栏则以文本和数字列出高峰时段与最繁忙日期。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | 在当前周内按小时向前或向后移动高亮单元格。 |
| `ArrowUp` / `ArrowDown` | 在相邻日期的同一小时之间上下移动高亮单元格。 |
| `Shift + ArrowLeft` / `ArrowRight` | 水平步进调整相机旋转偏航角。 |
| `Shift + ArrowUp` / `ArrowDown` | 垂直步进调整相机俯仰倾角。 |
| `Enter` / `Space` | 飞入当前高亮柱体并聚焦该小时（`SelectCell`）。 |
| `+` / `=` / `-` | 放大或缩小三维地形视角。 |
| `0` / `Home` | 将旋转角、俯仰角、缩放和选中状态重置为默认静止视角。 |
| `Escape` | 若已聚焦单根柱子则退出回到整周视图（`ShowWeek`），否则重置相机视角。 |

## API 参考

`ActivityTerrain` 的公开属性与方法（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Weekly rhythm"` | 显示在区块顶部的主标题。 |
| `Subtitle` | `string` | `"Hourly visits, builds and incidents for Mar 2 to 8, 2026, server time."` | 显示在主标题下方的说明文字。 |
| `Days` | `IReadOnlyList<ActivityDaySeries>?` | `null` | 可选的单个自定义 7×24 数据集；设置后将隐藏多指标切换栏。 |
| `Metrics` | `IReadOnlyList<ActivityTerrainMetric>` | `DefaultMetrics (3)` | 内置或自定义的 7×24 周指标集合（默认包含 Visits、Builds、Incidents）。 |
| `InitialMetricId` | `string?` | `first metric` | 未设置 `Days` 时挂载后默认选中的指标 `Id`。 |
| `InitialViewMode` | `string` | `"perspective"` | 初始视图模式：`"perspective"`（三维）或 `"top"`（俯视热力图）。 |
| `PlayIntro` | `bool` | `false` | 挂载时是否播放相机俯冲与对角柱体升起入场动画。 |
| `CompactLayout` | `bool` | `false` | 开启紧凑模式：舞台高度 `280px`、默认偏航 `50°`、摘要单列堆叠。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 为当前组件实例覆盖全局 `ArcThemeManager.MotionLevel`。 |
| `OnReady` | `Action<ActivityTerrain>?` | `null` | 挂载就绪回调，便于宿主获取实例引用并调用命令式方法。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |
| `ActiveViewMode` | `string` | `"perspective"` | 只读属性，返回当前激活的视图模式（`"perspective"` 或 `"top"`）。 |
| `ActiveMetricId` | `string` | `""` | 只读属性，返回当前激活的指标标识符。 |
| `ActiveOrbitDeg` | `double` | rest yaw | 只读属性，返回当前相机的方位偏航角度（单位：度）。 |
| `ActiveDayIndex` | `int` | `2` | 只读属性，返回当前聚焦或高亮的星期索引（`0`–`6`），默认 `2`。 |
| `ActiveHourIndex` | `int` | `14` | 只读属性，返回当前聚焦或高亮的小时索引（`0`–`23`），默认 `14`。 |

### 命令式方法

| 方法 | 签名 | 说明 |
| --- | --- | --- |
| `SetOrbit` | `void SetOrbit(double degrees)` | 通过弹簧平滑将三维地形相机的方位角旋转至 `degrees`。 |
| `SetViewMode` | `void SetViewMode(string mode)` | 在 `"perspective"` 与 `"top"` 之间切换（也兼容 `"3d"` / `"heatmap"`）。 |
| `SetMetric` | `void SetMetric(string metricId)` | 切换激活指标并触发对角波浪柱体形变动画。 |
| `RefreshData` | `void RefreshData()` | 重新读取 `Metrics` 或 `Days` 并以波浪形变刷新全部 168 根柱体。 |
| `ReplayIntro` | `void ReplayIntro()` | 重新播放相机俯冲与柱体对角升起入场动画。 |
| `SelectCell` | `void SelectCell(int day, int hour, bool flyTo = true)` | 高亮指定日期与小时单元格，并可选将相机飞入聚焦。 |
| `ShowWeek` | `void ShowWeek()` | 清除单柱聚焦并平滑将镜头退回整周全局视野。 |
| `ResetView` | `void ResetView()` | 重置聚焦、高亮以及相机偏航、俯仰和缩放至默认静止姿态。 |

## 配套类型

### `ActivityDaySeries`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Day` | `string` | `—` | 星期显示名称（例如 `"Monday"`）。 |
| `Hours` | `IReadOnlyList<double>` | `—` | 该日从 `00:00` 到 `23:00` 的 24 个小时数值。 |

### `ActivityTerrainMetric`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 指标唯一标识，用于 `InitialMetricId` 或 `SetMetric`。 |
| `Label` | `string` | `—` | 显示在工具栏分段切换器及周总计标题中的名称。 |
| `Unit` | `string` | `—` | 摘要栏数值后附加的单位文本（例如 `"visits"`）。 |
| `Days` | `IReadOnlyList<ActivityDaySeries>` | `—` | 本周 7 天每天 24 小时的完整序列数据。 |
| `Tone` | `ActivityTerrainTone` | `ActivityTerrainTone.Accent` | 应用于三维柱体与图例色阶的 OKLab 色调。 |
| `HigherIsBetter` | `bool` | `true` | 决定周环比上升显示为绿色正向（`true`）还是红色告警（`false`）。 |
| `PreviousValues` | `double[]?` | `null` | 可选的上一周 168 项扁平数组，用于计算周环比与悬停对比。 |

### `ActivityTerrainTone`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Accent` | `0` | 使用当前主题 `--arc-accent` 色阶，适合常规活跃度指标。 |
| `Neutral` | `1` | 使用中性灰度色阶，适合次级或基准流量序列。 |
| `Success` | `2` | 使用语义成功色阶，适合正向吞吐或完成率指标。 |
| `Warning` | `3` | 使用语义警示色阶，适合高负载或延迟升高指标。 |
| `Danger` | `4` | 使用语义危险色阶，适合故障、报错与紧急告警指标。 |

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整物理弹簧、对角波浪动画与相机平滑过渡。 |
| `Reduced` | `1` | 减弱动效：跳过空间入场波浪与镜头飞行，直接更新目标状态。 |
| `Off` | `2` | 关闭动效：柱体高度、颜色与相机姿态全部瞬时就位。 |

## 相关组件

- [Activity heatmap](/arc/activity-heatmap)：按日呈现全年活动密度的日历热力图。
- [Revenue globe](/arc/revenue-globe)：带有大圆支付弧线与 24 小时 UTC 回放的全球营收地球。
- [Customer galaxy](/arc/customer-galaxy)：按 MRR 缩放、按健康度着色的 2,400 客户星系与簇群浏览器。
- [Semantic zoom](/arc/semantic-zoom)：支持 1×–53× 连续缩放的组织架构地图与任务清单。
- [Layout morph](/arc/layout-morph)：同一组卡片在网格、瀑布流、列表、扇形堆叠、三维轮播与螺旋间飞跃切换。
- [Exploded view](/arc/exploded-view)：可分层拆解并逐层聚焦的三维界面结构展示区块。

## 源码

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/ActivityTerrain.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Analytics`
