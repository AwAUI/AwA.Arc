---
title: "多区域故障转移"
summary: "带有 6 实例区域平台、抛物线请求弧线、健康探测和 6 步交互进度条的 2.5D 等距全局负载均衡演示。"
---

<Demo name="2.5D isometric failover stage" />

## 何时使用

`MultiRegionFailover` 通过分层的 2.5D 等距舞台展示全局负载均衡器如何持续探测各区域健康状态：当主区域连续三次 `GET /healthz` 探针失败并逐步降级时，负载均衡器将其移出轮询并将 100% 流量平滑切换至健康备用区域；待主区域恢复并通过 `200 OK` 探测后，再通过慢启动重新平衡回 50/50 流量分配。适合用于可靠性架构文档、值班演练页面与多活部署说明。

- **全球 API 可靠性说明页**：向客户解释为什么即使 `us-east-1` 发生故障，核心支付或 API 请求依然保持零错误可用，并直观展示流量权重与健康探针。
- **值班工程师故障演练**：将 `IsAutomatic` 设为 `false`，配合演练按钮调用 `FailRegion(0)` 和 `RecoverRegion(0)`（或直接点击主区域等距平台），在页面内复现真实故障转移状态机。
- **多区域拓扑对比文档**：通过 `Regions`、`PrimaryRegionLabel`、`SecondaryRegionLabel`、`Hostname`、`RequestsPerSecond` 与 `LatencyMs` 贴合实际生产区域配置。
- **数据驻留与灾备文档**：清晰指明主区域下线后由哪一个备用区域接管全部流量。

## 何时不用

- **展示线上实时故障公告**：请使用 [提示框](/arc/alert) 或 [徽标](/arc/badge) 配合真实监控状态。`MultiRegionFailover` 播放的是确定性状态机演示，不应替代生产告警系统。
- **绘制真实可用性、p99 延迟或错误率曲线**：请使用 [折线图](/arc/line-chart) 或 [仪表盘](/arc/gauge) 呈现真实采样数据。
- **同时查看十余个区域或节点的健康明细**：当需要排序、筛选大量端点状态时，请使用 [数据网格](/arc/data-grid) 或 [表格](/arc/table)。
- **需要运维人员逐步确认的执行清单**：请使用 [步骤条](/arc/stepper) 承载必须由人工确认才推进的运维手册。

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

默认情况下 `IsAutomatic` 和 `Controls` 均为 `true`，舞台会在 `21` 秒循环周期内自动依次演示全部 6 个阶段（`Balanced → Degrade → Fail over → One region → Recover → Rebalance`，每阶段 `3.5s`）。

```xml
@using AwA.Arc

<MultiRegionFailover Hostname="api.acme.dev"
                     RequestsPerSecond="12000"
                     LatencyMs="38"
                     Controls="true"
                     Speed="1" />
```

```csharp
var failover = new MultiRegionFailover
{
    Hostname = "edge.northwind.cloud",
    RequestsPerSecond = 24_000,
    LatencyMs = 29,
    Regions = ["us-west-2", "ap-northeast-1"],
    PrimaryRegionLabel = "US West",
    SecondaryRegionLabel = "Tokyo",
    PrimaryRegionChanged = code => Console.WriteLine($"当前主区域：{code}"),
};
```

### 结构

1. **用户端平台**（左侧等距平台）：沿带地面投影的 3D 抛物线弧发出 15 个池化请求圆点，并在负载均衡器底座下方展示 `Hostname`。
2. **全局负载均衡器底座**（中央双层等距台）：集成圆形权重表盘与流量分配条，实时显示两个区域的流量占比。
3. **双区域 6 实例等距平台**（右上为主区域，右下为备用区域）：每个平台包含 6 个等距实例方块，请求到达时产生脉冲闪烁；主区域降级时实例方块逐个（`1..6`）转红失效，恢复时再逐个亮起。
4. **移动健康检查探针**：在降级、故障转移、单区承载与恢复阶段（第 `1`–`4` 步），`GET /healthz` 与 `200 OK` 状态胶囊会沿主区域弧线移动。
5. **6 步交互进度条与解说词**（`Controls`）：底部提供 6 步快速跳转栏（`Balanced`、`Degrade`、`Fail over`、`One region`、`Recover`、`Rebalance`）、内置播放/暂停按钮及阶段解说文字。

### 自定义区域与减弱动效快照

可通过 `Regions`（如 `["us-west-2", "ap-northeast-1"]`）、`PrimaryRegionLabel`、`SecondaryRegionLabel`、`RequestsPerSecond`（`500`–`500,000`）和 `LatencyMs`（`5`–`500`）定制域名与基线流量。在 `Reduced` 或 `Off` 动效下，舞台直接停留在已收敛的故障转移静态画面，读者仍可通过点击进度条查看各阶段稳态画面。

<Demo name="Custom regions & reduced-motion failover frame" />

### 交互式故障演练与编程控制

- **直接点击平台或进度条**：点击底部的任意 6 步标签可调用 `GoToStep(i)` 直接跳转；点击右上角主区域等距平台可在 `FailRegion(0)` 与 `RecoverRegion(0)` 之间切换。
- **手动演练模式**：将 `IsAutomatic` 设为 `false`，舞台将保持均衡流量，直到显式调用 `FailRegion(regionIndex)` 或 `RecoverRegion(regionIndex)`。
- **事件回调**：主区域切换时触发 `PrimaryRegionChanged`（参数为新主区域代码，如 `"eu-west-1"`）与 `PrimaryRegionIndexChanged`（参数为 0 基索引）。可通过 `GetRegionHealth(int)` 查询 `RegionHealth`（`Healthy`、`Degraded`、`Down`、`Recovering`）。

### 组合与外壳属性

`MultiRegionFailover` 继承自 `Illustration`，支持 `Class`、`Rest`、`Ref`、`Labels`（`MultiRegionFailoverLabels`）、`IsCaptionVisible` 与 `MotionLevelOverride`。

### 设计令牌

本组件引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **21 秒 6 阶段周期**：`Balanced`（`0`–`3.5s`）、`Degrade`（`3.5`–`7.0s`，实例 `1..6` 逐个失效且连续 3 次健康检查失败）、`Fail over`（`7.0`–`10.5s`，三次缓动将主区域权重从 `50%` 平滑切至 `0%`）、`One region`（`10.5`–`14.0s`，备用区域 0 错误承载 100% 流量）、`Recover`（`14.0`–`17.5s`，连续通过 3 次 `200 OK` 探针）和 `Rebalance`（`17.5`–`21.0s`，慢启动将权重从 `0%` 平滑拉回 `50%`）。
- **悬停阻尼减速**：指针悬停任一等距平台时，请求流速率通过临界阻尼弹簧（`omega = 9.0`）放缓至 `0.35×`，并在上方弹出节点详情标签。
- **减弱 / 关闭动效**：关闭 `UIClock` 连续循环并展示稳态故障转移静态帧，仍保留 `GoToStep` 与进度条点击切换能力。

## 无障碍与键盘

- 根容器设置了 `role="region"`、`tabindex="0"`、`aria-label`（由 `Label` 控制）以及与 `CurrentCaption` 同步的 `aria-description`。
- **键盘交互**：

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 将焦点移入或移出插图舞台。 |
| `ArrowLeft` / `ArrowRight` | 在 6 个故障转移阶段之间前后切换（支持首尾循环）。 |
| `Home` / `End` | 直接跳转至第 `0` 步（`Balanced`）或第 `5` 步（`Rebalance`）。 |
| `Space` / `Enter` | 播放或暂停故事（`Play` / `Pause`）。 |
| `R` | 将舞台重置回均衡初始状态（第 `0` 步）。 |

## API 参考

`MultiRegionFailover` 的公开属性、事件与方法：

| 属性 / 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Hostname` | `string` | `"api.acme.dev"` | 显示在负载均衡器底座下方的域名。 |
| `RequestsPerSecond` | `double` | `12000` | 全球用户每秒总请求数（`500`–`500,000`）。 |
| `LatencyMs` | `double` | `38` | 50/50 均衡分流下的主区域 p50 基准延迟毫秒数（`5`–`500`）。 |
| `Regions` | `IReadOnlyList<string>?` | `us-east-1, eu-west-1` | 显示在等距区域平台上的区域代码列表（2 或 3 项）。 |
| `PrimaryRegionLabel` | `string?` | `自动推导` | 主区域友好显示名称覆盖（如 `"US East"`）。 |
| `SecondaryRegionLabel` | `string?` | `自动推导` | 备用区域友好显示名称覆盖（如 `"EU West"`）。 |
| `IsAutomatic` | `bool` | `true` | 是否自动循环演示 6 个阶段；设为 `false` 时仅响应手动演练调用。 |
| `Controls` | `bool` | `true` | 是否显示底部 6 步交互进度条与播放/暂停按钮。 |
| `Labels` | `MultiRegionFailoverLabels` | `MultiRegionFailoverLabels` | 节点名称、健康状态、步骤名称与解说词本地化配置。 |
| `AccentColor` | `Color?` | `主题强调色` | 可选强调色覆盖。 |
| `Title` / `Badge` / `Caption` | `string?` | `null` | 可选标题、徽标与静态说明覆盖。 |
| `Label` | `string?` | `DefaultAccessibleLabel` | 面向屏幕阅读器的 `aria-label` 描述。 |
| `CanvasWidth` / `CanvasHeight` | `float` | `560 / 220` | 请求的逻辑尺寸（舞台按 `960 × 616` 比例自适应缩放）。 |
| `DefaultPlaying` / `IsPlaying` / `Paused` | `bool / bool?` | `true / null / null` | 非受控初始播放状态及受控播放/暂停属性。 |
| `Speed` | `double` | `1` | 播放速度倍率（`0.25`–`4.0`）。 |
| `ShowControls` / `IsCaptionVisible` / `IsPlaybackButtonVisible` | `bool` | `true` | 控制说明行与控制条显示状态。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 实例级动效等级覆盖（`Full`、`Reduced`、`Off`）。 |
| `PrimaryRegionChanged` | `Action<string>?` | `null` | 流量切换至新主区域时触发的回调（传入区域代码）。 |
| `PrimaryRegionIndexChanged` | `event EventHandler<int>?` | `—` | 主区域变更时触发的标准事件（传入 0 基区域索引）。 |
| `IsPlayingChanged` | `Action<bool>?` | `null` | 播放状态变更回调。 |
| `OnStepChanged` / `StepChanged` | `Action / event` | `null` | 当前阶段（`0`–`5`）变更时触发。 |
| `OnPaint` | `Action<DrawingContext, Rect, float, IllustrationPalette>?` | `null` | 基类 `Illustration` 自定义绘制回调。 |
| `Class` / `Rest` | `string? / AttributeDictionary?` | `null` | 额外工具类与透传属性字典。 |
| `PrimaryRegion` / `TrafficRegion` | `int` | `0 / 0` | 当前主区域与活跃流量区域的只读索引。 |
| `ActivePrimaryName` | `string` | `只读` | 当前承担主流量区域的区域代码。 |
| `Step` / `StepCount` | `int` | `0 / 6` | 当前阶段索引（`0`–`5`）与总阶段数（`6`）。 |
| `CurrentCaption` | `string` | `只读` | 当前阶段的解说文字。 |
| `CurrentlyPlaying` / `IsAnimating` / `IsPoster` | `bool` | `只读` | 播放状态、定时器状态与静态海报模式标记。 |
| `HoveredNodeId` | `string?` | `只读` | 当前悬停平台标识（`"users"`、`"balancer"`、`"primary"`、`"secondary"`），未悬停为 `null`。 |
| `PacketCount` / `SceneNodeCount` / `BuildCount` / `PaintCount` | `int` | `只读` | 活跃请求数与构建/绘制诊断计数。 |
| `GoToStep(int)` / `FailRegion(int)` / `RecoverRegion(int)` / `GetRegionHealth(int)` | `方法` | `—` | 跳转阶段、触发区域故障/恢复演练及查询 `RegionHealth`。 |

## 配套类型

### `RegionHealth` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Healthy` | `0` | 所有实例通过健康探测并正常承载流量。 |
| `Degraded` | `1` | 实例逐个失效，`GET /healthz` 探针开始报错。 |
| `Down` | `2` | 区域全部失效并被全局负载均衡器移出轮询。 |
| `Recovering` | `3` | 区域重新通过 `200 OK` 探针，正在执行慢启动回切。 |

### `MultiRegionFailoverLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Users` / `UsersDetail` / `UsersHover` | `string` | `"Users"` / `"Worldwide"` / `"Every request goes to one hostname"` | 用户端平台的标签、副标题与悬停提示。 |
| `Balancer` / `BalancerDetail` / `BalancerHover` | `string` | `"Load balancer"` / `"api.acme.dev"` / `"Checks each region..."` | 负载均衡器底座的标签、副标题与悬停提示。 |
| `PrimaryHover` / `SecondaryHover` | `string` | `"Six instances in Virginia"` / `"Six instances in Ireland..."` | 主备区域平台的悬停详情标签。 |
| `Healthy` / `NoErrors` / `OutOfRotation` / `Recovering` | `string` | `"Healthy"` / `"No errors"` / `"Out of rotation"` / `"Recovering"` | 区域平台上的健康状态胶囊文案。 |
| `StepBalanced` / `StepDegrade` / `StepFailOver` / `StepOneRegion` / `StepRecover` / `StepRebalance` | `string` | `"Balanced"` … `"Rebalance"` | 底部 6 步进度条的阶段按钮文字。 |
| `BalancedCaption` / `FailOverCaption` / `RebalanceCaption` | `Func<string, string, string>` | 本地化模板 | 接收 `(primaryName, secondaryName)` 的动态解说格式化器。 |
| `DegradeCaption` / `OneRegionCaption` / `RecoverCaption` | `Func<string, string>` | 本地化模板 | 接收单个区域显示名称的动态解说格式化器。 |
| `Summary` | `string` | `"A global load balancer detects..."` | 减弱动效静态画面下的汇总说明文字。 |

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整 2.5D 抛物线请求弧线、健康探针与悬停减速弹簧。 |
| `Reduced` | `1` | 减弱动效：呈现稳态故障转移静态画面，进度条仍支持交互点击。 |
| `Off` | `2` | 关闭动效：静态展示并停用连续定时器。 |

## 相关组件

- [插图宿主](/arc/illustration)：用于自定义 Arc 动态架构图的可复用保留模式 `DrawingSurface` 宿主。
- [数据流](/arc/data-flow)：事件源沿曲线发出空心圆点进入 Transform 核心并扇出到目标端。
- [支付流程](/arc/payment-flow)：双轨银行卡授权与次日结算示意图，含实时手续费扣除演示。
- [向量搜索](/arc/vector-search)：倾斜 2.5D 嵌入空间平面、主题聚类、图索引跳转与 Top-K 检索排行演示。

## 源码

- `src/AwA.Arc.Extras/Illustrations/MultiRegionFailover.cs`
- NuGet 包：`AwAUI.Arc`
