---
title: "Observability trace"
summary: "随扫描游标逐行展开的分布式链路瀑布图，在联动服务拓扑图中同步点亮调用节点，并高亮慢调用瓶颈与错误徽标。"
---

<Demo name="Checkout request" />

## 何时使用

`ObservabilityTrace` 动态演示单次分布式请求如何在微服务间扇出调用。扫描游标在时间轴上推进（`Speed = 1` 下历时 `4.6s`），每个 `TraceSpan` 在各自起始时刻滑入并随执行伸长，结束后转为中性色，同时标题栏右侧实时累加总耗时；瀑布图旁的分层服务拓扑图会随三次贝塞尔连线上的请求数据包同步点亮对应 `TraceService` 节点。扫描完成后，耗时瓶颈 Span（显式标记 `Slow = true` 或自动选取自身耗时最高者）及其上游服务路径会以 `--arc-accent` 高亮，失败 Span（`Error` 或 `Failed`）则以 `--arc-danger` 标红并附带错误徽标与节点警示圆点。

- **可观测性与 APM 产品页**：向用户直观展现分布式链路追踪如何将瀑布图延迟瓶颈与上下游服务拓扑关联起来。
- **故障复盘与系统架构文档**：无需静态截图即可动态还原结账、鉴权或搜索链路中的慢查询或 `503` 下游故障。
- **微服务新人引导**：帮助团队成员快速理解网关根请求如何逐层扇出至子 Span 与各依赖服务。

## 何时不用

- **检索与分析线上真实链路日志**：`ObservabilityTrace` 基于 `UIClock` 循环播放示意故事；生产环境可搜索、分页的链路明细请使用 [Table](/arc/table)、[Data grid](/arc/data-grid) 或 [Timeline](/arc/timeline)。
- **多阶段批处理数据管线**：若重点在于吞吐量与记录流转而非请求级父子延迟瀑布，请使用 [Data flow](/arc/data-flow)。
- **多区域可用性与历史停机面板**：服务健康历史与区域切换状态请使用 [Uptime status](/arc/uptime-status) 或 [Multi-region failover](/arc/multi-region-failover)。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题与 Special 视觉组件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

未传入 `Spans` 时，`ObservabilityTrace` 默认播放内置的 7 段结账追踪链路（`GET /checkout`，总耗时 `842 ms`，横跨 `Gateway`、`Auth`、`Checkout`、`Inventory`、`Postgres`、`Payments` 与 `Email`），并将 `payments.charge`（`520 ms`）高亮为慢调用、`email.send`（`503`）标记为失败。

```xml
@using AwA.Arc.Special

<ObservabilityTrace Title="POST /checkout"
                    Speed="1.2"
                    Caption="Follow the playhead through checkout." />
```

在 C# 中传入自定义 `Spans`（包含 `StartMs`、`DurationMs` 与 `ParentId` 的 `TraceSpan`）、`Services`（支持首字母、SVG 路径/内联标签、图片 URL 或自定义 `IconContent` 的 `TraceService`）及展示参数：

```csharp
using AwA.Arc.Special;

var trace = new ObservabilityTrace
{
    Title = "GET /search",
    Paused = false,
    Spans =
    [
        new("root", "GET /search", "api", 0, 180),
        new("auth", "session.check", "auth", 8, 22, ParentId: "root"),
        new("query", "index.lookup", "search", 32, 140, ParentId: "root", Slow: true),
        new("cache", "redis.get", "cache", 40, 18, ParentId: "query", Error: "TIMEOUT"),
    ],
    Services =
    [
        new("api", "API Gateway"),
        new("auth", "Auth"),
        new("search", "Search"),
        new("cache", "Redis"),
    ],
};
```

## 示例

### 紧凑瀑布图

设置 `HideMap = true` 可隐藏服务拓扑图让瀑布图占满全宽，配合 `Paused = true` 即可定格展示已完成解析的调用树。

<Demo name="Compact waterfall" />

### 结构与服务图标

1. **标题栏**：左侧显示 `Title`（默认取根 Span 的 `Name`）及 Span/服务数量统计（`MetaText`），右侧以等宽数字实时累加毫秒耗时。
2. **瀑布图舞台**：绘制四等分时间刻度轴（`0 ms`、中点、总时长）、带树形缩进引导线的 Span 行、随游标生长的耗时条、尾部毫秒数、慢瓶颈 `"Slow <duration>"` 胶囊及失败错误徽标。
3. **服务拓扑图**：将 `Services` 按调用深度最多排列为 5 列（`HideMap = false`）。每个 `TraceService` 支持自动首字母、SVG 路径/内联 `<svg>`、图片路径或通过 `IconContent` 传入任意 AwAUI `Node`。
4. **鼠标悬停检视（仅限鼠标）**：鼠标悬停在任意 Span 行或服务节点上时，双方同步联动高亮，播放速率通过弹簧平滑降至 `0.5×`，并弹出浮动详情胶囊（默认 `Service · Duration` 或自定义 `TraceService.Detail`）。

### 组合属性与设计令牌

所有 AwA.Arc 控件均支持标准的 AwAUI 组合挂钩：`Class` 合并根节点工具类，`Style` 追加内联样式，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。

组件引用的设计令牌包括：`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`。

## 响应式行为

- **宽布局（`≥ 640px`，`BreakpointWide`）**：服务拓扑图位于瀑布图右侧栏（占总宽 `32%`，钳制在 `210px–300px`），行高 `30px`，左侧保留独立 Span 名称列（`LabelColW`）。
- **窄布局（`< 640px`）**：服务拓扑图移至瀑布图下方；每行增高至 `44px` 并将名称置于全宽进度条轨道上方；小于 `480px` 时卡片内边距从 `20px` 收紧至 `14px`。

## 动效

- **循环节奏（`Speed = 1` 时总长 `9.5s`）**：包含 `4.6s` 缓动游标扫描（服务连线数据包飞行 `0.5s`）、`3.5s` 静止展示慢调用与错误高亮，以及 `1.4s` 自上而下交错退场后重新循环。
- **智能调度**：通过 `UIClock` 在单一 `DrawingSurface` 上绘制，零 DOM 重建；当 `Paused = true`、`Speed = 0`、组件滚出视口或宿主窗口最小化/切入后台时自动停止渲染循环。
- **减弱动效**：遵循 `ArcThemeManager.MotionLevel` 与 `MotionLevelOverride`；在 `Reduced` 或 `Off` 模式下，直接打开为扫描完成并高亮瓶颈/错误的静态帧。

## 无障碍与键盘

- 根容器使用 `role="figure"`，绘图区域使用 `role="img"` 并自动生成完整的 `aria-label`（可通过 `Label` 自定义），概括请求名称、总耗时、涉及服务、慢调用 Span 与失败详情。
- `ObservabilityTrace` 本身为纯展示型动态图解，不含可聚焦交互控件，建议通过页面标题或 `Caption` 为键盘用户补充上下文说明。
- 失败 Span 同时以危险色、明确错误文本徽标（`Error` 或 `Labels.Error`）与服务节点红点标出；慢调用 Span 同时配有强调色与 `"Slow <duration>"` 文本胶囊。

## API 参考

`ObservabilityTrace` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Accent` | `Color?` | `null` | 游标、运行中 Span、数据包与慢调用高亮颜色（默认取 `--arc-accent`）。 |
| `Caption` | `string?` | `null` | 显示在图表面板下方的可选说明文本。 |
| `HideMap` | `bool` | `false` | 是否隐藏服务拓扑图，仅展示全宽瀑布图。 |
| `Label` | `string?` | `null` | 自定义无障碍 `aria-label`；为 `null` 时根据 Span 与服务自动生成。 |
| `Labels` | `ObservabilityTraceLabels` | `ObservabilityTraceLabels` | 慢调用前缀、默认错误徽标及标题栏计数单位的本地化文本。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 按实例覆盖主题动效等级（`Full`、`Reduced` 或 `Off`）。 |
| `Paused` | `bool` | `false` | 暂停播放，并通过弹簧平滑减速定格。 |
| `Speed` | `double` | `1` | 播放速度倍率（`0..8`；设为 `0` 时定格在已完成链路画面）。 |
| `Title` | `string?` | `null` | 卡片标题栏显示的请求名称（默认取根 Span 的 `Name`）。 |
| `Services` | `IReadOnlyList<TraceService>?` | `null` | 服务拓扑图节点元数据；`Spans` 为 `null` 时默认使用 7 个结账服务。 |
| `Spans` | `IReadOnlyList<TraceSpan>?` | `null` | 包含 `StartMs` 与 `DurationMs` 的 Span 列表；默认使用 7 段结账追踪链路。 |
| `CaptionContent` | `Node?` | `null` | 可选的富文本 AwAUI `Node` 底部说明，设置后替代 `Caption`。 |
| `Class` | `string?` | `null` | 合并到根 `figure` 元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |
| `Style` | `string?` | `null` | 附加到根 `figure` 元素的内联样式声明。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整动效：包含游标扫描、数据包飞行及交错退场循环。 |
| `Reduced` | `1` | 减弱动效：静态展示已完成的链路剖析画面，不循环播放。 |
| `Off` | `2` | 关闭动效：静态展示已完成的链路剖析画面。 |

### `ObservabilityTraceLabels` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Slow` | `string` | `"Slow"` | 慢调用徽标中显示在耗时前的前缀文本。 |
| `Error` | `string` | `"Error"` | 当 `TraceSpan.Failed` 为 `true` 且未提供 `Error` 文本时使用的默认错误徽标。 |
| `Spans` | `string` | `"spans"` | 标题栏 Span 数量后的单位文本。 |
| `Services` | `string` | `"services"` | 标题栏服务数量后的单位文本。 |

### `TraceService` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 与 `TraceSpan.Service` 对应的服务唯一标识符。 |
| `Label` | `string` | `—` | 显示在服务节点下方的简短名称。 |
| `Icon` | `string?` | `null` | 节点图标，支持 SVG path 数据、内联 `<svg>` 或图片 URL/资源路径。 |
| `Color` | `Color?` | `null` | 服务图标及瀑布图对应圆点的自定义着色。 |
| `Detail` | `string?` | `null` | 自定义悬停提示文本，覆盖默认的 Span 数与耗时汇总。 |
| `IconContent` | `Node?` | `null` | 替代 `Icon` 渲染在服务节点中心的自定义 AwAUI `Node`（`16×16`）。 |

### `TraceSpan` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 供子 Span 的 `ParentId` 引用的唯一 Span 标识符。 |
| `Name` | `string` | `—` | 瀑布图行中展示的操作名称（如 `"payments.charge"`）。 |
| `Service` | `string` | `—` | 执行该 Span 的服务 ID（对应 `TraceService.Id`）。 |
| `StartMs` | `double` | `—` | 相对于链路起点的开始偏移时间（毫秒）。 |
| `DurationMs` | `double` | `—` | 执行持续时长（毫秒）。 |
| `ParentId` | `string?` | `null` | 调用方父 Span 的 `Id`，根 Span 为 `null`。 |
| `Error` | `string?` | `null` | 简短错误徽标文本（如 `"503"`）；非 `null` 即视为失败 Span。 |
| `Slow` | `bool` | `false` | 显式将该 Span 标为瓶颈高亮；未设置时自动选取自身净耗时最长者。 |
| `Failed` | `bool` | `false` | 在未提供 `Error` 文本时以 `Labels.Error` 将该 Span 标为失败。 |
| `IsFailed` | `bool` | `—` | 只读计算属性，当 `Failed` 为 `true` 或 `Error` 非 `null` 时返回 `true`。 |

## 相关组件

- [Data flow](/arc/data-flow)：展示多阶段数据处理管线的动态流向图。
- [Timeline](/arc/timeline)：按时间顺序展示真实已完成事件与时间戳的时间线组件。
- [Multi-region failover](/arc/multi-region-failover)：演示跨区域故障转移与流量切换的示意图。
- [Uptime status](/arc/uptime-status)：展示服务可用性历史条与实时状态的面板组件。
- [Agent loop](/arc/agent-loop)：智能体收集上下文、行动与验证的循环图解。
- [DNS resolution](/arc/dns-resolution)：递归 DNS 解析数据包流向图解。

## 源码

- `src/AwA.Arc.Special.Visuals/Illustrations/ObservabilityTrace.cs`
- NuGet 包：`AwAUI.Arc.Special`
