---
title: "实时访客"
summary: "实时在线访客监控卡片：支持按数位独立滚动的里程表总人数、预烘焙点阵世界地图脉冲、弹簧重排热门页面与实时转化动态流。"
---

<Demo name="Realtime visitors card" />

## 何时使用

`LiveVisitors` 用一张高性能数据卡片回答“此刻谁在线上”。顶部包含脉动实时状态点、暂停开关与 `36 px` 按数位独立滚动的在线人数；中部基于跨帧缓存的 `90 × 34` Natural Earth 点阵世界地图（`DisplayList`）实时闪烁访客脉冲与带 2 秒城市标注的转化光环；下方并排展示自动弹簧重排的 **Top pages** 热门页面柱状图与带国家代码徽标、城市和动态相对时间的 **Signups and upgrades** 转化流水。

- **官网与产品发布日**：同屏实时观测当前在线人数、最繁忙页面以及注册/升级转化动态。
- **增长与运维看板**：通过 `Connection` 状态（`Live`、`Connecting`、`Reconnecting`、`Offline`）直观反映实时流健康度而不丢失画面结构。
- **WebSocket / SSE 实时流集成**：既可通过 `Count` / `Pages` / `Visitors` / `Events` 全量投喂快照，也可调用 `PushVisitor` 与 `PushEvent` 增量推送单条到达事件。

## 何时不用

- **按小时、天或周统计的历史流量趋势**：请使用带坐标轴的折线图或面积图。
- **精确地理区域分布统计或分国家明细表**：点阵地图仅用于实时动态氛围展示，精细地理分析请使用地图或数据表。
- **仅需展示单个汇总 KPI**：请使用 [Metric card](/arc/metric-card)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialGrowthControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc.Special.Ai

<LiveVisitors Count="@_onlineCount"
              Pages="@_topPages"
              Visitors="@_recentPings"
              Events="@_conversions"
              Connection="@_connection"
              MaxPages="4"
              MaxEvents="4"
              OnPausedChanged="@HandlePausedChanged" />
```

### C# 编程式用法

```csharp
@using AwA.Arc.Special.Ai

var card = new LiveVisitors
{
    MaxPages = 4,
    MaxEvents = 4,
    OnPausedChanged = paused => streamClient.SetPaused(paused),
};

// 从实时分析源更新快照：
card.Count = snapshot.Online;
card.Pages = snapshot.Pages.Select(p => new LiveVisitorsPage(p.Path, p.Visitors)).ToArray();
card.Visitors = snapshot.Arrivals
    .Select(a => new LiveVisitorsPing(a.Id, a.Latitude, a.Longitude))
    .ToArray();
card.Events = snapshot.Conversions
    .Select(c => new LiveVisitorsEvent(c.Id, c.Label, c.City, c.CountryCode, c.At))
    .ToArray();
card.Connection = socket.IsOpen ? LiveVisitorsConnection.Live : LiveVisitorsConnection.Reconnecting;
```

未设置 `Count`（`null`）时，卡片会在可见且未暂停期间自动推进内置 `LiveVisitorsSimulation` 种子流量模拟；一旦赋予 `Count`，即切换为宿主真实数据；若同时将 `Simulation` 设为 `null`，则会显示 `"No data"` 及等尺寸占位条。

### 结构组成

1. **页眉**：脉动状态圆点、交叉淡化状态词（`Live`、`Paused`、`Connecting`、`Reconnecting`、`Offline` 或 `No data`）与暂停/恢复开关（`IsPauseVisible`）。
2. **里程表计数**：`36 px` 等宽数字按位独立滚动（`280 ms` ease-out），后接复数形式 `Labels.People` 描述。
3. **点阵世界地图**：缓存的 `90 × 34` Natural Earth 点阵（北纬 `80°N` 至南纬 `56°S`），绘制普通访客（`Visit`）与高强调转化脉冲（`Signup` / `Upgrade` / `Event`），支持悬停高亮。
4. **热门页面与转化动态**：默认各显示 `4` 条（`MaxPages` / `MaxEvents`），包含比例条、国家代码徽标（或可选 `Flag` 位图）与每秒自动更新的相对时间。

## 示例

### 交互式实时访客与转化推送

当后端逐条推送单次事件而非全量快照时，可直接调用 `PushVisitor(latitude, longitude, kind)` 或 `PushEvent(conversion)`。推送的访客脉冲会在地图上泛起波纹并在 `6 秒`后自然淡出；带经纬度的转化事件会触发更强的光环，并在地图上显示 `2 秒`城市胶囊标签。

<Demo name="Interactive push arrivals & conversions" />

### 连接状态与空状态

`LiveVisitorsConnection` 可在网络波动时保持布局几何零跳动：`Connecting` 在计数与列表位置展示圆角占位条；`Reconnecting` 与 `Offline` 保留最后一次快照并切换为警告/危险圆点；未设置 `Count` 且 `Simulation = null` 时显示 `"No data"`。

<Demo name="Connection & empty states" />

### 紧凑窄屏布局（< 520 px）

卡片最大宽度 `640 px` 并按自身宽度响应：低于 `520 px`（`IsNarrow`）时，内边距收紧至 `16 px`，**Top pages** 与 **Signups and upgrades** 转为上下堆叠，路由路径和城市名称在右侧省略截断，确保右对齐数字与时间戳始终对齐。

<Demo name="Compact narrow layout (< 520 px)" />

### 动效等级合规（Reduced 与 Off）

在 `ArcMotionLevel.Reduced` 下，人数跳变立即到位，列表行改用交叉淡化而取消上下滑动，同时关闭圆点脉冲环与到达扩散环，仅保留 `280 ms` 条形缓动与 `2 s` 城市标注；在 `ArcMotionLevel.Off` 下所有更新瞬间完成。

<Demo name="Motion compliance (Reduced & Off)" />

### 组合与外壳属性

所有 AwA.Arc 控件均共享 AwAUI 组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。事件采用标准 C# 委托回调（`OnPausedChanged`、`OnReady`、`PausedChanged`）。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

所有保留的 `DrawingSurface` 图层通过单一 `UIClock` 帧循环更新，每帧零 DOM 重建，并在暂停或离屏时彻底停钟：

| 变化 | `Full`（完整） | `Reduced`（减弱） | `Off`（关闭） |
| --- | --- | --- | --- |
| 里程表人数 | 各位数字独立滚轮滚动（`280 ms`，ease-out），新增高位展开出现 | 立即变更 | 立即变更 |
| 访客与转化脉冲 | 圆点淡入并扩散 `900 ms` 光环；转化展示 `2 s` 城市标签 | 圆点与城市标签淡入 | 立即出现（标签仍在 `2 s` 后移除） |
| 列表重排 | 行高位置以 `0.28 s` 无回弹弹簧滑动，新行 `160 ms` 淡入 | 行交叉淡化，无滑动 | 立即切换 |
| 页面柱条与状态词 | 柱条 `280 ms` 缓动；状态词预留宽度交叉淡化（`100/160 ms`） | 柱条缓动；短交叉淡化 | 立即切换 |
| 实时状态脉冲 | 连接且可见时每 `1.6 s` 发出 `2.6×` 扩散光环 | 静止圆点 | 静止圆点 |

## 无障碍与键盘

- 卡片作为具名区域（`Labels.Title`，`"Live visitors"`）呈现，在线人数以完整文本读出一次（`"128 people on the site now"`），滚动数字条本身对屏幕阅读器隐藏且不频繁播报数值变化。
- 每个页面行朗读为清晰短句（`"/pricing, 24 people"`），每个事件行将 ISO 两位国家代码展开为完整国家名称与口语化时间（`"Signed up, Berlin, Germany, 12 seconds ago"`）。
- 装饰性点阵世界地图标记为 `aria-hidden="true"`，状态圆点旁恒配状态文字，礼貌型实时区域播报暂停/恢复操作及模拟流提示。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 将焦点移至页眉的 **Pause** / **Resume** 切换按钮（`aria-pressed`）。 |
| `Enter` / `Space` | 暂停或恢复实时更新，并触发 `OnPausedChanged`。 |

## API 参考

`LiveVisitors` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | 挂载后是否自动推进内置模拟或动画循环。 |
| `Connection` | `LiveVisitorsConnection` | `Live` | 数据流连接状态（`Live`/`Connected`、`Connecting`、`Reconnecting`、`Offline`）。 |
| `Count` | `int?` | `null (simulated)` | 显式在线人数；一旦赋值即由模拟模式切换为宿主真实数据模式。 |
| `IsPauseVisible` | `bool` | `true` | 是否在页眉显示暂停/恢复切换按钮。 |
| `IsPaused` | `bool` | `false` | 暂停期间冻结最后一份快照并停止 `UIClock` 循环。 |
| `Labels` | `LiveVisitorsLabels` | `Default` | 标题、状态词、相对时间与读屏整句的完整本地化配置。 |
| `MaxEvents` | `int` | `4` | 最多展示的转化动态行数（`1..12`）。 |
| `MaxPages` | `int` | `4` | 最多展示的热门页面行数（`1..12`）。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null (theme)` | 单实例覆盖 `Full` / `Reduced` / `Off` 动效等级。 |
| `Simulation` | `LiveVisitorsSimulation?` | `CreateDefault()` | 确定性种子流量模拟；设为 `null` 可展示空白 `"No data"` 卡片。 |
| `Events` | `IReadOnlyList<LiveVisitorsEvent>?` | `null` | 显式传入的转化动态事件列表（最新在前）。 |
| `Pages` | `IReadOnlyList<LiveVisitorsPage>?` | `null` | 显式传入的热门活跃页面列表（按人数降序、路径次序）。 |
| `Visitors` | `IReadOnlyList<LiveVisitorsPing>?` | `null` | 绘制在点阵世界地图上的最近到达访客脉冲窗口列表。 |
| `OnPausedChanged` | `Action<bool>?` | `null` | 用户点击暂停/恢复按钮切换状态时触发。 |
| `OnReady` | `Action<LiveVisitors>?` | `null` | 组件挂载完成时触发，便于命令式推送脉冲或检查状态。 |
| `Class` | `string?` | `null` | 合并到组件根节点的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配属性字典。 |
| `AnnouncementHistory` | `IReadOnlyList<string>` | `只读` | 卡片已发出的礼貌型实时区域播报历史记录。 |
| `BuildCount` | `int` | `只读` | `Build` 调用次数统计（动画期间保持恒定）。 |
| `DisplayedCount` | `int` | `只读` | 里程表当前展示的整数在线人数。 |
| `DisplayedStatus` | `string` | `只读` | 状态圆点旁当前显示的状态文本。 |
| `IsEmpty` | `bool` | `只读` | 当前是否既无实时数据也无模拟数据。 |
| `IsLoopActive` | `bool` | `只读` | `UIClock` 动画循环当前是否处于运行状态。 |
| `IsNarrow` | `bool` | `只读` | 当前是否激活 `< 520 px` 上下堆叠窄屏布局。 |
| `IsSimulated` | `bool` | `只读` | 当前是否由内置流量模拟驱动展示。 |
| `LastAnnouncement` | `string` | `只读` | 最近一次实时区域播报的文本。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整数字滚动、脉冲扩散环、`0.28 s` 列表滑动与实时状态脉冲。 |
| `Reduced` | `1` | 减弱动效：保留柱条缓动、淡入与城市标注，关闭数字滚动、扩散环与行滑动。 |
| `Off` | `2` | 关闭动效：人数、脉冲、柱条与状态词立即更新。 |

### `LiveVisitorsConnection` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Live` | `0` | 已连接：状态显示 `Live` 且圆点脉动。 |
| `Connected` | `0` | `Live` 的兼容别名。 |
| `Reconnecting` | `1` | 连接中断：保留最后一份数据并显示警告圆点与 `Reconnecting`。 |
| `Offline` | `2` | 数据流离线：保留最后一份数据并显示危险圆点与 `Offline`。 |
| `Connecting` | `3` | 尚未连通：在计数和列表区域显示等尺寸占位骨架条。 |

### `LiveVisitorsEvent` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 跨更新识别事件行的稳定唯一标识，用于动画追踪。 |
| `Label` | `string` | `—` | 简短的过去时转化描述（如 `"Signed up"`、`"Upgraded to Pro"`）。 |
| `City` | `string` | `—` | 展示在动态列表和地图 `2 s` 标签中的城市名称。 |
| `Country` | `string` | `—` | ISO 3166 两位国家代码（如 `"DE"`），界面显示代码徽标并在读屏时展开全称。 |
| `Ago` | `string` | `—` | 未设置 `At` 时使用的静态相对时间文本。 |
| `At` | `DateTimeOffset` | `—` | 事件发生时间戳；卡片每秒自动刷新相对时间。 |
| `Latitude` | `double?` | `—` | 可选纬度（`80°N` 至 `56°S`），用于在地图上标记该次转化。 |
| `Longitude` | `double?` | `—` | 可选经度，用于在地图上标记该次转化。 |
| `Kind` | `LiveVisitorsPingKind` | `—` | 地图脉冲视觉级别（`Visit`、`Signup`、`Upgrade` 或 `Event`）。 |
| `Flag` | `Bitmap?` | `—` | 可选装饰性国旗位图，替代默认两位国家代码徽标。 |

### `LiveVisitorsLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | 卡片无障碍标题（`"Live visitors"`）。 |
| `Live` | `string` | `—` | 已连接状态标签词。 |
| `Paused` | `string` | `—` | 已暂停状态标签词。 |
| `Connecting` | `string` | `—` | 连接中状态标签词。 |
| `Reconnecting` | `string` | `—` | 重连中状态标签词。 |
| `Offline` | `string` | `—` | 离线状态标签词。 |
| `NoData` | `string` | `—` | 既无实时数据也无模拟时的状态词。 |
| `People` | `Func<int, string>` | `—` | 在线人数后的复数说明后缀（如 `"people on the site now"`）。 |
| `PagesHeading` | `string` | `—` | 热门页面列表小标题。 |
| `EventsHeading` | `string` | `—` | 转化动态列表小标题。 |
| `NoPages` | `string` | `—` | 暂无活跃页面时的空列表提示。 |
| `NoEvents` | `string` | `—` | 尚无转化记录时的空列表提示。 |
| `Pause` | `string` | `—` | 实时状态时暂停按钮的无障碍名称与提示。 |
| `Resume` | `string` | `—` | 暂停状态时恢复按钮的无障碍名称与提示。 |
| `PausedAnnouncement` | `string` | `—` | 暂停更新时礼貌型实时区域播报文本。 |
| `ResumedAnnouncement` | `string` | `—` | 恢复更新时礼貌型实时区域播报文本。 |
| `SimulatedAnnouncement` | `string` | `—` | 播放内置模拟流量流时的播报说明。 |
| `PageSentence` | `Func<string, int, string>` | `—` | 格式化页面行的读屏文本（如 `"/pricing, 24 people"`）。 |
| `Ago` | `Func<TimeSpan, string>` | `—` | 格式化动态右侧的简短相对时间（`"now"`、`"12s"`、`"3m"`、`"2h"`）。 |
| `AgoSpoken` | `Func<TimeSpan, string>` | `—` | 格式化读屏用的口语化相对时间（`"12 seconds ago"`）。 |

### `LiveVisitorsPage` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Path` | `string` | `—` | 页面路由路径（如 `"/pricing"`），作为跨快照动画的稳定行标识。 |
| `Visitors` | `int` | `—` | 当前停留在页面的活跃访客数。 |

### `LiveVisitorsPing` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 跨快照更新的稳定脉冲标识。 |
| `City` | `string` | `—` | 悬停或转化标签显示的可选城市名。 |
| `Lat` | `double` | `—` | 纬度（北纬为正，限制在 `80°N..56°S` 地图范围内）。 |
| `Lon` | `double` | `—` | 经度（东经为正）。 |
| `Latitude` | `double` | `—` | `Lat` 的兼容别名。 |
| `Longitude` | `double` | `—` | `Lon` 的兼容别名。 |
| `Kind` | `LiveVisitorsPingKind` | `—` | 脉冲视觉类别（普通访问或转化事件）。 |
| `Age` | `float` | `—` | 可选初始归一化生命周期进度（`0..1`）。 |

### `LiveVisitorsPingKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Visit` | `0` | 普通访客到达圆点及单层柔和扩散光环。 |
| `Signup` | `1` | 注册转化脉冲（更大圆点、更强光环及 `2 s` 城市标签）。 |
| `Upgrade` | `2` | 升级转化脉冲（更大圆点、更强光环及 `2 s` 城市标签）。 |
| `Event` | `3` | 通用转化事件脉冲（更大圆点与更强光环）。 |

### `LiveVisitorsSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Cities` | `IReadOnlyList<LiveVisitorsSimulationCity>` | `—` | 带权重采样的模拟访客来源城市列表。 |
| `SitePages` | `IReadOnlyList<LiveVisitorsSimulationPage>` | `—` | 带权重分配的模拟站点页面列表。 |
| `Conversions` | `IReadOnlyList<LiveVisitorsSimulationConversion>` | `—` | 带权重的模拟转化事件文案列表。 |
| `TypicalCount` | `int` | `—` | 基准在线人数，模拟期间在其 `±15%` 区间内自然波动。 |
| `Seed` | `int` | `—` | 控制确定性流量生成的随机种子。 |
| `Time` | `double` | `—` | 模拟推进的当前时钟时间（秒）。 |
| `Count` | `int` | `—` | 当前模拟生成的在线人数。 |
| `Pages` | `IReadOnlyList<LiveVisitorsPage>` | `—` | 当前按人数降序排列的模拟活跃页面列表。 |
| `Visitors` | `IReadOnlyList<LiveVisitorsPing>` | `—` | 最近 6 秒内的模拟访客到达脉冲（最新在前）。 |
| `Events` | `IReadOnlyList<LiveVisitorsEvent>` | `—` | 近期模拟生成的转化事件列表（最新在前）。 |

### `LiveVisitorsSimulationCity` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 展示在动态与地图标注中的城市名。 |
| `Country` | `string` | `—` | ISO 3166 两位国家代码（如 `"DE"`）。 |
| `Latitude` | `double` | `—` | 城市纬度（北纬为正）。 |
| `Longitude` | `double` | `—` | 城市经度（东经为正）。 |
| `Weight` | `int` | `—` | 在所有配置城市中的相对流量权重。 |

### `LiveVisitorsSimulationConversion` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 过去时转化动作描述（如 `"Signed up"`）。 |
| `Weight` | `int` | `—` | 在所有配置转化类型中的相对出现权重。 |

### `LiveVisitorsSimulationPage` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Path` | `string` | `—` | 模拟路由路径（如 `"/pricing"`）。 |
| `Weight` | `int` | `—` | 在所有配置页面中的相对访问占比权重。 |

## 相关组件

- [Metric card](/arc/metric-card)：用于展示单一 KPI 指标的紧凑卡片。
- [Agent status](/arc/agent-status)：紧凑的实时智能体活动状态胶囊。
- [Context window](/arc/context-window)：另一款自带实时模拟推演的 200 格预算卡片。
- [Agent timeline](/arc/agent-timeline)：带滚动计数器的智能体执行轨迹回放。

## 源码

- `src/AwA.Arc.Special.Growth/Ai/LiveVisitors.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
