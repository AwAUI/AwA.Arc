---
title: "服务商状态面板 Provider status"
summary: "上游 AI 服务商实时健康状态卡片：展示图标加文字的健康度、p50 中位延迟、支持逐日提示的 30/90 天分段可用率条、可展开故障时间线以及带倒计时环的自动刷新。"
---

<Demo name="Live upstream AI provider status" />

## 何时使用

`ProviderStatus` 用于展示产品所路由到的上游 AI 推理服务商的实时健康状况。每一行依次显示服务商标志或首字母徽标、图标与文字并用的健康状态、等宽字体的中位（`p50`）延迟，以及支持指针滑动与键盘方向键逐日查看提示的 30/90 天分段可用率条。存在故障或刚恢复事件的行可展开为按时间倒序排列的故障时间线（含受影响区域与状态页链接），标题栏汇总整体健康状态并展示刷新倒计时环。

- **工作区设置与运维仪表板**：实时监控 OpenAI、Anthropic、Google 及备用推理网关的可用性与延迟。
- **向用户或支持人员解释 AI 功能降级**：在应用内原地展示上游事件进展，无需跳转外部网页。
- **路由与容灾配置页**：帮助运维人员在调整模型路由策略前确认当前健康的服务商节点。

## 何时不用

- **面向公众的多服务完整状态门户**（含邮件订阅与组件树）：请构建独立状态页，本组件是一张聚焦状态卡片。
- **聊天页眉中单次对话的运行状态**：请使用 [Agent status](/arc/agent-status) 或 [Status dot](/arc/status-dot)。
- **需要分析详细 p50/p95/p99 连续延迟曲线**：请使用 [Line chart](/arc/line-chart)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题 Token 与 AI 运维控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();
// 在你的 UIRoot 挂载时：
ArcTheme.Attach(root);
```

传入初始 `Providers` 列表，并通过 `RefreshHandler` 请求你自己的后端状态聚合接口（避免直接从客户端轮询各厂商状态页）。返回新列表时按 `Id` 原地更新行；若 `RefreshHandler` 抛出异常，卡片会保留上次已知结果并在标题区显示错误信息，同时将重试倒计时上限控制在 `MaxRetryDelay`（`10 s`）。

```xml
@using AwA.Arc.Special.Ai

<ProviderStatus Title="AI providers"
                HistoryDays="30"
                Providers="@_providers"
                RefreshHandler="@FetchProviderStatusAsync"
                Footnote="Median latency over the last 5 minutes."
                OnIncidentOpened="@((_, incident) => OpenStatusUrl(incident.Url))" />
```

```csharp
var statusCard = new ProviderStatus
{
    Title = "AI providers",
    HistoryDays = 30,
    RefreshInterval = TimeSpan.FromSeconds(30),
    Providers = await statusApi.GetProvidersAsync(),
    RefreshHandler = async ct =>
    {
        using var response = await http.GetAsync("/api/provider-status", ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<ProviderStatusItem>>(ct);
    },
    OnExpandedChanged = id => Log($"Expanded incident: {id}"),
    OnIncidentOpened = (item, incident) => OpenBrowser(incident.Url),
};
```

### 90 天可用率历史与交互刷新

将 `HistoryDays` 设为 `90`（支持 `7` 到 `180` 天范围），即可在单个保留式 `DrawingSurface` 中查看完整一季度的每日可用率刻度。点击刷新按钮或调用 `CheckNow()` 时，会通过 `CancellationToken` 取消尚未完成的旧请求；请求失败时保留现有行数据，倒计时切换为 `"Retry in Xs"`（最长 10 秒）。

<Demo name="90-day uptime history & interactive refresh" />

### 窄宽响应式卡片（< 560 px）

`ProviderStatus` 依据自身宽度而非窗口宽度自适应布局。当宽度低于 `NarrowWidth`（`560 px`）时，每行自动折为清晰的两行：第一行左侧为标志、名称及下方 `p50` 延迟，右侧为状态与折叠箭头；第二行为占满整行的分段可用率条与百分比。过长名称与 `Detail` 会以省略号截断，在 `360 px` 宽度下依然整洁无横向滚动。

<Demo name="Narrow responsive card (< 560 px)" />

### 加载骨架屏、错误与空状态

首次加载时设置 `IsLoading="true"`，可渲染与真实行几何完全一致的脉动骨架行。通过 `ErrorText` 可显式展示标题错误；将 `Providers`、`RefreshHandler` 与 `Simulation` 全部设为 `null` 时，则呈现干净的 `"No providers"` 空状态。

<Demo name="Loading skeleton, error & empty states" />

### 故障抽屉与内置模拟

当 `ProviderStatusItem` 带有 `Incident` 时，整行头部变为可展开按钮，揭示按时间倒序排列的阶段时间线、可选 `AffectedRegions` 与状态页链接。原型阶段将 `Providers` 与 `RefreshHandler` 留空即可自动播放内置 11 步 `ProviderStatusSimulation`（支持通过 `Fails = true` 模拟检查失败步骤）。通过 `Labels` 可本地化所有文案与格式化函数（`Summary`、`NextCheck`、`RetryIn`、`HistoryColumnForDays`）。

### 组合属性与设计 Token

`ProviderStatus` 支持 `Class` 与 `Rest`，其保留式绘制层消费以下设计 Token：`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim` 与 `--arc-surface`。

## 动效

所有倒计时环、交叉淡化、OKLab 刻度重着色、故障抽屉弹簧及悬浮日期提示均由单个 `UIClock` 循环驱动，零逐帧 DOM 重建：

| 变化 | 完整（Full） | 减弱（Reduced） | 关闭（Off） |
| --- | --- | --- | --- |
| 健康度、延迟、可用率与汇总变化 | 预留单元内交叉淡化（100 ms 淡出 / 160 ms 淡入并上移 2 px） | 交叉淡化，无位移 | 立即切换 |
| 故障时间线抽屉 | 0.24 秒无回弹高度弹簧 + 箭头旋转 + 内容淡入 | 立即切换 | 立即切换 |
| 每日刻度健康度变化 | 240 ms OKLab 平滑颜色插值 | 240 ms 颜色过渡 | 立即切换 |
| 刷新倒计时环 | 线性排空，每秒更新一次读数 | 相同 | 相同 |
| 检查中指示与骨架屏 | 旋转加载圈 + `"Checking"` 微光 / 脉冲骨架 | 静止文字与静止骨架 | 静止文字与静止骨架 |

## 无障碍与键盘

- **列表与行命名**：卡片暴露带标题的区域，每行播报服务商名称与健康度；带事件的行作为整行展开按钮，暴露 `aria-expanded` 与故障标题。
- **单焦点停靠可用率条**：每个 30/90 天可用率条仅占用一个 Tab 停靠点，避免数十个刻度淹没焦点顺序；通过左右方向键可逐日浏览并在 `aria-live="polite"` 区域朗读当日详情。
- **非纯色状态表达**：每种健康度同时配备图标与文字（`Operational`、`Degraded`、`Outage`），逐日提示同样包含日期、健康状态、可用率百分比与事件说明。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` | 依次经过手动刷新按钮、各可展开故障行以及各可用率条。 |
| `Enter` / `Space` | 触发立即刷新，或在故障行上展开/收起故障时间线抽屉。 |
| `ArrowLeft` / `ArrowRight` | 在聚焦的可用率条上将日期提示向前或向后移动一天。 |
| `Home` / `End` | 在聚焦的可用率条上跳至窗口最早一天或 `Today`。 |
| `Escape` | 关闭当前浮动的每日详情提示框。 |

## API 参考

`ProviderStatus` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | 是否自动推进刷新倒计时（默认 `true`）。 |
| `ErrorText` | `string?` | `null` | 显示在头部的显式错误消息（会覆盖瞬时刷新错误）。 |
| `ExpandedId` | `string?` | `null` | 当前展开故障与区域时间线抽屉的服务商 ID。 |
| `Footnote` | `object?` | `null` | 列表下方脚注（`string` 或 `Node`）；播放模拟且未设置时自动显示示例数据说明。 |
| `HistoryDays` | `int` | `30` | 分段可用率条显示的每日刻度数量（支持 `30` 或 `90`，钳制于 `7..180`）。 |
| `IsLoading` | `bool` | `false` | 首次加载时显示与真实行几何一致的脉动骨架行。 |
| `Labels` | `ProviderStatusLabels` | `Default` | 状态、列标题、倒计时、提示框与屏幕阅读器播报的完整本地化配置表。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 实例级 `Full` / `Reduced` / `Off` 动效策略覆盖。 |
| `Notice` | `string?` | `null` | 每次值变化时触发的一次性屏幕阅读器播报。 |
| `RefreshInterval` | `TimeSpan?` | `30s` | 自动检查周期（`Simulation` 时为 `8s`）；设为 `null` 可隐藏倒计时并保留手动刷新。 |
| `Simulation` | `ProviderStatusSimulation?` | `CreateDefault()` | 内置 11 步、6 家服务商状态演示故事；显式设为 `null` 可显示 `"No providers"` 空状态。 |
| `Title` | `string` | `"AI providers"` | 显示在整体健康灯标旁的卡片标题。 |
| `Providers` | `IReadOnlyList<ProviderStatusItem>?` | `null (simulated)` | 显式传入的上游 AI 服务商列表；留空且无 `RefreshHandler` 时播放 `Simulation`。 |
| `OnExpandedChanged` | `Action<string?>?` | `null` | 服务商故障抽屉展开或收起时触发。 |
| `OnIncidentOpened` | `Action<ProviderStatusItem, ProviderStatusIncident>?` | `null` | 点击展开故障中 Status page 链接时触发。 |
| `OnReady` | `Action<ProviderStatus>?` | `null` | 组件挂载完成后的可选回调，返回当前实例。 |
| `OnRefresh` | `Action?` | `null` | 用户点击刷新按钮或调用 `CheckNow()` 时触发。 |
| `RefreshHandler` | `Func<CancellationToken, Task<IReadOnlyList<ProviderStatusItem>?>>?` | `null` | 倒计时或手动刷新触发的异步状态获取回调；新请求会取消旧请求，重试间隔上限 `10 s`。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配特性集合。 |
| `IsChecking` | `bool` | `false` | 只读属性，指示当前是否正在执行刷新检查。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整抽屉弹簧、240 ms OKLab 刻度过渡、微光与交叉淡化。 |
| `Reduced` | `1` | 减弱动效：无垂直位移的交叉淡化，静止微光与骨架屏。 |
| `Off` | `2` | 关闭动效：抽屉、颜色与数值切换立即到位。 |

### `ProviderStatusDay` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Date` | `DateOnly` | `—` | 统计日期（UTC）；为 `DateOnly.MinValue` 时按顺序配合 `DateLabel` 对齐。 |
| `DateLabel` | `string?` | `—` | 可选的预格式化日期文本（如 `"Day 1"` 或 `"Oct 28"`）。 |
| `Uptime` | `double?` | `—` | 当日可用率百分比（`0` 到 `100`）；无数据时为 `null`。 |
| `Health` | `ProviderStatusHealth?` | `—` | 当日健康度；为 `null` 时按 `Uptime` 推导（`< 99.9` 为降级，`< 99` 为中断）。 |
| `Note` | `string?` | `—` | 显示在日期悬浮/聚焦提示框中的事件说明。 |
| `IncidentCount` | `int` | `—` | 当日记录的事件数量（大于 `0` 时在提示框中展示）。 |
| `IncidentDuration` | `string?` | `—` | 可选的当日故障持续时长描述（如 `"38 min"`）。 |

### `ProviderStatusHealth` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Operational` | `0` | 运行正常：绿色对勾图标与文本标签。 |
| `Degraded` | `1` | 延迟升高或部分错误：警告三角图标与文本标签。 |
| `Outage` | `2` | 服务中断：危险叉号图标与文本标签。 |

### `ProviderStatusIncident` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 标识该故障事件的稳定键。 |
| `Title` | `string` | `—` | 简短的故障标题（如 `"Elevated error rates"`）。 |
| `Updates` | `IReadOnlyList<ProviderStatusUpdate>` | `—` | 事件进度更新列表（卡片按最新优先展示）。 |
| `Url` | `Uri?` | `—` | 服务商官方状态页链接；未处理 `OnIncidentOpened` 时直接打开该链接。 |
| `AffectedRegions` | `IReadOnlyList<string>?` | `—` | 可选的受影响推理区域列表（如 `"us-east-1"`），显示在展开抽屉内。 |

### `ProviderStatusItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于跨刷新匹配和复用行的稳定标识。 |
| `Name` | `string` | `—` | 服务商显示名称。 |
| `Mark` | `SvgDocument?` | `—` | 可选 24 × 24 描边 SVG 标志；为 `null` 时在着色方块中显示名称首字母。 |
| `MarkColor` | `Color?` | `—` | 可选标志或首字母方块底色。 |
| `Detail` | `string?` | `—` | 名称下方的简短副标题（如所调用的模型名称）。 |
| `Region` | `string?` | `—` | 展开详情中展示的可选主推理区域。 |
| `Health` | `ProviderStatusHealth` | `—` | 服务商当前整体健康状态。 |
| `LatencyMs` | `double?` | `—` | 中位延迟毫秒数（如 `412 ms` 或 `1.92 s`）；为 `null` 时显示短横线。 |
| `Days` | `IReadOnlyList<ProviderStatusDay>` | `—` | 按时间从旧到新排列的每日历史；展示末尾 `HistoryDays` 天直至 Today。 |
| `Incident` | `ProviderStatusIncident?` | `—` | 进行中或刚解决的故障；存在时该行可点击展开。 |

### `ProviderStatusLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Operational` | `string` | `—` | `ProviderStatusHealth.Operational` 状态文本。 |
| `Degraded` | `string` | `—` | `ProviderStatusHealth.Degraded` 状态文本。 |
| `Outage` | `string` | `—` | `ProviderStatusHealth.Outage` 状态文本。 |
| `NoData` | `string` | `—` | 当 `Uptime` 为 `null` 时的日期提示文本。 |
| `Today` | `string` | `—` | 可用率窗口最后一天的日期标签。 |
| `Investigating` | `string` | `—` | 故障阶段 `Investigating` 的显示文本。 |
| `Identified` | `string` | `—` | 故障阶段 `Identified` 的显示文本。 |
| `Monitoring` | `string` | `—` | 故障阶段 `Monitoring` 的显示文本。 |
| `Resolved` | `string` | `—` | 故障阶段 `Resolved` 的显示文本。 |
| `ProviderColumn` | `string` | `—` | 宽布局下服务商列的表头。 |
| `StatusColumn` | `string` | `—` | 宽布局下健康状态列的表头。 |
| `LatencyColumn` | `string` | `—` | 宽布局下中位延迟列的表头。 |
| `HistoryColumn` | `string` | `—` | 宽布局下默认 30 天可用率条列的表头。 |
| `HistoryColumnForDays` | `Func<int, string>?` | `—` | 自定义 `HistoryDays` 天数列标题格式化函数（如 `"90-day uptime"`）。 |
| `UptimeColumn` | `string` | `—` | 宽布局下平均可用率百分比列的表头。 |
| `Summary` | `Func<int, int, int, string>` | `—` | 头部汇总文案格式化函数（传入正常、降级与中断数量）。 |
| `NextCheck` | `Func<int, string>` | `—` | 宽布局倒计时格式化函数（`"Next check in 6s"`）。 |
| `NextCheckShort` | `Func<int, string>` | `—` | 窄布局紧凑倒计时格式化函数（`"6s"`）。 |
| `RetryIn` | `Func<int, string>` | `—` | 检查失败后的重试倒计时格式化函数（`"Retry in 6s"`）。 |
| `Checking` | `string` | `—` | 正在执行刷新检查时显示的状态文本。 |

### `ProviderStatusSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Steps` | `IReadOnlyList<ProviderStatusSimulationStep>` | `—` | 模拟检查步骤序列（`Steps[0]` 在挂载时立即显示）。 |
| `Interval` | `TimeSpan` | `—` | 模拟检查之间的间隔时间（默认 `8 s`）。 |
| `CheckDelay` | `TimeSpan` | `—` | 每次模拟检查的延迟耗时（默认 `900 ms`）。 |
| `Check` | `int` | `—` | 启动以来已执行的模拟检查次数。 |
| `Current` | `IReadOnlyList<ProviderStatusItem>` | `—` | 最近一次成功模拟步骤返回的服务商列表。 |

### `ProviderStatusSimulationStep` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Providers` | `IReadOnlyList<ProviderStatusItem>` | `—` | 该步骤成功时返回的服务商条目。 |
| `Fails` | `bool` | `—` | 为 `true` 时模拟检查失败并保留上一步结果。 |

## 相关组件

- [Agent status](/arc/agent-status)：展示单次智能体运行实时状态的紧凑胶囊。
- [Uptime status](/arc/uptime-status)：通用服务可用性状态条。
- [Provider keys](/arc/provider-keys)：面向 BYOK 产品的上游 AI 服务商密钥保险库。
- [Tool call](/arc/tool-call)：可展开的智能体工具调用参数与输出卡片。
- [Tooltip](/arc/tooltip)：悬浮辅助说明浮层。

## 源码

- `src/AwA.Arc.Special.Ai.Ops/Ai/ProviderStatus.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
