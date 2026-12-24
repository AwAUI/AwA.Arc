---
title: "数据流"
summary: "事件源沿曲线发出空心圆点进入 Transform 核心，变形为实心强调色方块后扇出到各个目标端。"
---

<Demo name="Sources → Transform core → Destinations" />

## 何时使用

`DataFlow` 用于形象地展示记录如何在数据摄取与转换管线中流动：左侧的上游数据源发出空心圆点，进入中央带旋转虚线环和实时计数器的处理核心变形为实心强调色方块，再扇出到右侧的下游目标端。它是一幅概念示意图，而非实时监控工具，适合放置在架构说明、产品引导页以及尚未接入真实流量时的空状态页面。

- **分析或 ETL 产品的首次引导页**：在用户尚未接入首个数据源之前，先直观展示事件从应用、数据库 CDC 变更流或 Webhook 汇聚到转换核心与数仓的全貌。
- **数据平台架构文档**：配合正文讲解原始记录如何经过校验、去重与富化，再分别进入全量数仓、实时指标仪表板以及按比例过滤后的告警频道。
- **管线控制台的空状态**：替代冰冷的空白表格，告诉用户整个摄取拓扑已就绪，正在等待首批记录到达。
- **演示按比例分流与告警降噪**：通过目标端的 `Share` 比例（如 Slack 告警默认的 `0.34`），直观对比“全量落盘”与“仅异常触达”的差异。

## 何时不用

- **绘制随时间变化的真实吞吐量或指标曲线**：请使用 [折线图](/arc/line-chart) 或 [柱状图](/arc/bar-chart)。`DataFlow` 中的数字是固定节奏的演示读数，不代表真实监控采集值。
- **需要用户手动推进的多步配置向导**：请使用 [步骤条](/arc/stepper)，让操作员通过上一步/下一步控制进度。
- **展示生产环境中任务的真实健康状态或失败告警**：请使用 [提示框](/arc/alert)、[徽标](/arc/badge) 或 [时间轴](/arc/timeline) 来反馈实际任务状态与事故记录。
- **同一屏幕放置大量正在播放的动画插图**：每幅播放中的插图都会逐帧重绘画布；同一视图建议只保留一到两幅动画，其余通过 `MotionLevelOverride="ArcMotionLevel.Reduced"` 切换为静态海报帧。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与扩展控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// 在 UIRoot 挂载时附加主题：
ArcTheme.Attach(root);
```

控件挂载后默认自动播放（`DefaultPlaying = true`）。无需传入任何数据即可呈现默认的三源三目标拓扑（`App`、`Database`、`Events` → `Transform` → `Warehouse`、`Dashboard`、`Alerts`）。

```xml
@using AwA.Arc

<DataFlow Title="事件摄取管道"
          EventsPerSecond="18"
          Speed="1"
          Paused="false" />
```

```csharp
var flow = new DataFlow
{
    Sources =
    [
        new("结账", "Stripe", "银行卡扣款与退款", IllustrationBrandMark.Stripe),
        new("Postgres", "Supabase", "通过 CDC 捕获行变更", IllustrationBrandMark.Supabase),
        new("Webhooks", "合作方 API", "带签名的 HTTP 推送", IllustrationBrandMark.Webhook),
    ],
    Core = new DataFlowCore("Enrich", "校验、去重并富化每条记录", "events", 48_210),
    Destinations =
    [
        new("数据仓库", "全量记录", "完整存储用于分析", 1.0, IllustrationBrandMark.Warehouse),
        new("实时指标", "Live KPIs", "每分钟聚合滚动", 1.0, IllustrationBrandMark.Dashboard),
        new("异常告警", "Slack", "仅异常记录进入 #data-alerts", 0.34, IllustrationBrandMark.Slack),
    ],
};
```

### 结构

1. **来源列**（`Sources`，左侧）：一到四张 `166 × 62` 逻辑像素的卡片，包含品牌/图标标记（`IllustrationBrandMark`）、标题（`Name`）、副标题（`Detail`）以及右侧输出端口。默认为 `App`、`Database` 和 `Events`。
2. **输入曲线路径**：三次贝塞尔曲线，将源端发出的空心圆点及渐隐拖尾引导至中央核心。
3. **处理核心**（`Core`，中央）：`86 × 86` 的圆角方块，内部有随记录进入而加速的旋转虚线环、扩散波纹与方块变形徽标，下方显示实时递增的处理计数（`ProcessedCount` / `RowsStored`）。
4. **输出曲线路径**：从核心扇出到各目标端的三次贝塞尔曲线，经过转换的记录以实心强调色方块（`AccentColor`）沿路径移动。
5. **目标端列**（`Destinations`，右侧）：一到四张消费端卡片（默认为 `Warehouse`、`Dashboard`、`Alerts`）。每个目标可通过 `Share`（`0`–`1`）按比例抽稀接收的数据包（`Alerts` 默认为 `0.34`）。
6. **悬停详情标签**：鼠标悬停任意源节点、核心或目标节点时，流程速率会通过临界阻尼弹簧平滑放缓，高亮当前路径并淡化其余路径，同时在节点上方弹出 `HoverDetail` 标签。
7. **底部说明与播放控制**：可通过 `IsCaptionVisible`、`IsPlaybackButtonVisible`、`ShowControls` 与 `Label` 控制显示与无障碍描述。

### 自定义数据源、核心与目标端

`Sources` 与 `Destinations` 各自最多支持 4 项（超过 4 项取前 4 项，为空时回退为 `DefaultSources` 和 `DefaultDestinations`）。`Core` 用于配置核心标签、悬停说明、计数单位词（`CountLabel`）和初始计数（`CountStart`）。

<Demo name="Custom pipeline & reduced-motion poster" />

### 吞吐速率、抽稀比例与播放控制

- `EventsPerSecond`（限制在 `1`–`60`，默认 `18`）在 6.6 秒循环周期内缩放记录发送频率。
- `FilterRatio`（`0`–`0.5`，默认 `0.14`）在使用默认目标端时调节 `Alerts` 的抽稀幅度。
- 可通过 `IsPlaying` / `Paused` 与 `Speed`（`0.25`–`4.0`）进行声明式控制，或调用 `Play()`、`Pause()`、`TogglePlay()`、`SetSpeed(double)` 与 `Restart()` 进行命令式控制。
- `Step`（`0`–`2`，对应 `StepCount = 3`：摄入、转换、扇出）与 `OnStepChanged` / `StepChanged` 用于监听步骤切换。

### 减弱动效

当全局动效级别或 `MotionLevelOverride` 设为 `Reduced` 或 `Off` 时，`DataFlow` 会立即停止时钟并渲染静态稳态海报：所有连线保持点亮，每条输入曲线上静止停留一个空心圆点，每条输出曲线上静止停留一个实心强调色方块，说明文字展示 `Labels.Summary`。

### 组合与外壳属性

`DataFlow` 继承自 `Illustration`，支持 `Class`（合并到根容器）、`Rest`（透传未匹配属性）、`Ref` 以及用于完整本地化的 `Labels`（`DataFlowLabels`）。

### 设计令牌

本组件引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **循环与变形**：在 `1×` 速度下每 `6.6s` 为一个完整周期——空心圆点经 `1.45s` 进入核心，在核心经历 `0.55s` 转换窗口（同时加快虚线环旋转并触发扩散波纹），再以实心强调色方块经 `1.55s` 扇出至目标端。
- **悬停阻尼弹簧**：指针悬停任一节点时，速率缩放系数通过临界阻尼弹簧（`omega = 9.0`）从 `1.0` 平滑降至 `0.36`，移开后回弹至 `1.0`。
- **减弱 / 关闭动效**：立即冻结为静态海报帧，不调度任何 `UIClock` 帧定时器。

## 无障碍与键盘

- 根节点暴露 `role="region"`、`tabindex="0"`、`aria-label`（由 `Label` 控制，默认为 `"Data flow illustration from sources through Transform core to destinations"`），以及与 `CurrentCaption` 同步的 `aria-description`。
- **键盘交互**：

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 将焦点移入或移出插图容器。 |
| `Space` 或 `Enter` | 播放或暂停动画（`Play` / `Pause`）。 |
| `R` | 重置流水线循环并把计数器恢复到 `Core.CountStart`。 |

## API 参考

`DataFlow` 的公开属性、回调与方法：

| 属性 / 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Sources` | `IReadOnlyList<DataFlowSource>?` | `DefaultSources` | 左侧数据源节点（1–4 项，默认 `App`、`Database`、`Events`）。 |
| `Destinations` | `IReadOnlyList<DataFlowDestination>?` | `DefaultDestinations` | 右侧目标端节点（1–4 项，默认 `Warehouse`、`Dashboard`、`Alerts`，其中 `Alerts` 默认 `Share: 0.34`）。 |
| `Core` | `DataFlowCore` | `Transform / 12,480 processed` | 中央处理核心的标签、悬停详情、计数词及起始计数值。 |
| `EventsPerSecond` | `double` | `18` | 事件速率倍率提示，限制在 `1`–`60`（`18` 对应 `1×` 节奏）。 |
| `FilterRatio` | `double` | `0.14` | 未传入自定义 `Destinations` 时用于调整默认 `Alerts` 抽稀比例的参数（`0`–`0.5`）。 |
| `AccentColor` | `Color?` | `主题强调色` | 处理后的实心方块、输出轨迹与高亮状态颜色。 |
| `Labels` | `DataFlowLabels` | `DataFlowLabels` | 本地化文案、指标格式化器与步骤说明。 |
| `Title` | `string?` | `null` | 可选标题文本。 |
| `Badge` | `string?` | `null` | 可选徽标文本。 |
| `Caption` | `string?` | `null` | 可选静态说明文字，设置后覆盖动态步骤说明。 |
| `Label` | `string?` | `DefaultAccessibleLabel` | 供屏幕阅读器识别的 `aria-label` 名称。 |
| `CanvasWidth` | `float` | `560` | 请求的逻辑画布宽度（舞台按 `880 × 340` 比例缩放）。 |
| `CanvasHeight` | `float` | `220` | 请求的逻辑画布高度（未显式指定时自动匹配 `340`）。 |
| `DefaultPlaying` | `bool` | `true` | 非受控模式下的初始播放状态。 |
| `IsPlaying` | `bool?` | `null` | 受控播放状态。 |
| `Paused` | `bool?` | `null` | 受控暂停别名（`true` 表示暂停）。 |
| `Speed` | `double` | `1` | 播放速度倍率（`0.25`–`4.0`）。 |
| `ShowControls` | `bool` | `true` | 是否显示控制项。 |
| `IsCaptionVisible` | `bool` | `true` | 是否显示说明文字。 |
| `IsPlaybackButtonVisible` | `bool` | `true` | 是否显示播放/暂停按钮。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 实例级动效等级覆盖（`Full`、`Reduced` 或 `Off`）。 |
| `IsPlayingChanged` | `Action<bool>?` | `null` | 播放或暂停状态变化时触发的回调。 |
| `OnStepChanged` | `Action<int, string>?` | `null` | 步骤索引（`0`–`2`）变化时触发的回调。 |
| `StepChanged` | `event EventHandler<IllustrationStepChangedEventArgs>?` | `—` | 步骤切换时触发的标准 .NET 事件。 |
| `OnPaint` | `Action<DrawingContext, Rect, float, IllustrationPalette>?` | `null` | 基类 `Illustration` 的自定义绘制回调（内置场景下不使用）。 |
| `Class` | `string?` | `null` | 合并到根元素的额外 Tailwind / Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配 HTML/UI 属性字典。 |
| `ProcessedCount` | `long` | `只读` | 核心下方显示的实时已处理记录数。 |
| `RowsStored` | `long` | `只读` | `ProcessedCount` 的兼容别名，表示累计存储行数。 |
| `EventsFiltered` | `long` | `只读` | 部分目标端抽稀过滤掉的累计记录数。 |
| `DashboardUpdates` | `long` | `只读` | 累计仪表板指标更新次数（`312 + updates`）。 |
| `Step` / `StepCount` | `int` | `0 / 3` | 当前 0 基步骤索引与总步骤数（`3`）。 |
| `CurrentCaption` | `string` | `只读` | 当前显示的说明文字。 |
| `CurrentlyPlaying` / `IsAnimating` / `IsPoster` | `bool` | `只读` | 有效播放状态、定时器运行状态与静态海报模式标记。 |
| `HoveredNodeId` | `string?` | `只读` | 当前悬停节点标识（如 `source-0`、`core`、`dest-0`），未悬停时为 `null`。 |
| `PacketCount` / `SceneNodeCount` / `BuildCount` / `PaintCount` | `int` | `只读` | 当前活跃数据包数与构建/绘制诊断计数。 |
| `Play()` / `Pause()` / `TogglePlay()` / `Restart()` / `SetSpeed(double)` | `方法` | `—` | 命令式播放控制方法。 |

## 配套类型

### `DataFlowSource` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 源节点卡片的主标题。 |
| `Detail` | `string?` | `null` | 标题下方的可选副标题。 |
| `HoverDetail` | `string?` | `null` | 指针悬停时在卡片上方显示的详情标签。 |
| `Mark` | `IllustrationBrandMark` | `None` | 卡片左侧显示的品牌或系统图标。 |
| `Title` | `string` | `Name` | `Name` 的别名属性。 |
| `Meta` | `string?` | `Detail` | `Detail` 的别名属性。 |

### `DataFlowDestination` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 目标节点卡片的主标题。 |
| `Meta` | `string?` | `null` | 标题下方的可选副标题。 |
| `HoverDetail` | `string?` | `null` | 指针悬停时在卡片上方显示的详情标签。 |
| `Share` | `double` | `1.0` | 路由到该目标端的记录比例（`0.0`–`1.0`；例如 `0.34` 约每 3 条接收 1 条）。 |
| `Mark` | `IllustrationBrandMark` | `None` | 卡片左侧显示的品牌或系统图标。 |

### `DataFlowCore` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `"Transform"` | 中央核心下方显示的主标签。 |
| `HoverDetail` | `string?` | `"Validates, dedupes and enriches each record"` | 悬停核心时上方弹出的说明标签。 |
| `CountLabel` | `string` | `"processed"` | 核心下方计数值后拼接的单位词。 |
| `CountStart` | `long` | `12480` | 动画开始前 `ProcessedCount` 的起始计数。 |

### `DataFlowLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Stream` / `StreamDetail` | `string` | `"Event stream"` / `"buffered"` | 事件流阶段的本地化标题与副标题。 |
| `Transform` / `TransformDetail` | `string` | `"Transform"` / `"Validates, dedupes and enriches each record"` | 默认核心名称与悬停描述。 |
| `Warehouse` / `WarehouseDetail` | `string` | `"Warehouse"` / `"Every record"` | 主仓库目标的本地化标题与副标题。 |
| `Realtime` / `RealtimeDetail` | `string` | `"Dashboard"` / `"Live metrics"` | 实时指标目标的本地化标题与副标题。 |
| `ProcessedWord` | `string` | `"processed"` | 已处理数量词的本地化文本。 |
| `EventsPerSecond` | `Func<int, string>` | `n => $"{n} events/s"` | 每秒事件数格式化回调。 |
| `Rows` / `Updates` | `Func<long, string>` | `"{0:N0} processed"` / `"{0:N0} updates"` | 累计行数与更新次数的格式化回调。 |
| `Ingest` | `Func<int, string>` | `"Raw records leave {0} sources..."` | 第 0 步摄入说明文案格式化回调（接收源数量）。 |
| `TransformStep` | `string` | `"In the processing core..."` | 第 1 步转换说明文案。 |
| `StoreStep` | `string` | `"Processed records fan out..."` | 第 2 步扇出存储说明文案。 |
| `Summary` | `string` | `"Raw records leave sources..."` | 静态海报/减弱动效模式下显示的汇总说明文案。 |

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整物理弹簧、数据包流动与过渡动效。 |
| `Reduced` | `1` | 减弱动效：停止时钟并渲染静态稳态海报帧。 |
| `Off` | `2` | 关闭动效：立即渲染静态海报帧，不调度定时器。 |

### `IllustrationBrandMark` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 未指定时回退到按位置决定的默认图标。 |
| `AppWindow` | `1` | 应用窗口图标。 |
| `Supabase` | `2` | Supabase 闪电标记。 |
| `Stripe` | `3` | Stripe 品牌标记。 |
| `Warehouse` | `4` | 数据仓库堆叠图标。 |
| `Dashboard` | `5` | 实时指标仪表板图标。 |
| `Slack` | `6` | Slack 频道标记。 |
| `Mastercard` | `7` | Mastercard 双圆标记。 |
| `Bank` | `8` | 银行建筑图标。 |
| `Store` | `9` | 商店门面图标。 |
| `NfcTap` | `10` | NFC 非接触支付波纹图标。 |
| `Cloudflare` | `11` | Cloudflare 云标记。 |
| `GitHub` | `12` | GitHub 标记。 |
| `Notion` | `13` | Notion 文档方块标记。 |
| `Linear` | `14` | Linear 斜线标记。 |
| `Database` | `15` | 圆柱体数据库图标。 |
| `Webhook` | `16` | Webhook 节点图标。 |
| `Server` | `17` | 服务器机架图标。 |

## 相关组件

- [插图宿主](/arc/illustration)：面向自定义 Arc 架构示意图的可复用保留模式 `DrawingSurface` 宿主。
- [多区域故障转移](/arc/multi-region-failover)：带 6 实例区域平台、健康探测与 6 步进度条的 2.5D 等距全局负载均衡演示。
- [支付流程](/arc/payment-flow)：双轨银行卡授权与次日结算示意图，含实时手续费扣除演示。
- [向量搜索](/arc/vector-search)：倾斜 2.5D 嵌入空间平面、主题聚类、图索引跳转与 Top-K 检索排行演示。

## 源码

- `src/AwA.Arc.Extras/Illustrations/DataFlow.cs`
- NuGet 包：`AwAUI.Arc`
