---
title: "Prompt cache"
summary: "共享相同提示词前缀的连续请求直接命中 KV 缓存而无需重复计算，直观呈现 Token 用量、输入成本与首字延迟的累计节省。"
---

<Demo name="PromptCache" />

## 何时使用

`PromptCache` 通过一段简短的模拟对话故事讲解提示词前缀缓存（Prompt Caching）。一轮最多四个请求共享同一个稳定前缀（工具模式、系统指令、参考文档或历史对话），并各自在末尾追加一条新消息。首条请求会完整处理所有分段并将前缀写入右侧缓存面板，此时存活时间（TTL）圆环注满并开始倒计时；后续请求则在一道光带掠过中直接读取缓存前缀、仅处理新增消息并刷新 TTL 圆环。图中价格、token 数与首字时间（TTFT）估值均作教学示意，而非真实线上缓存监控。

- **API 与 SDK 文档**：在用户编写代码前直观阐明缓存断点与前缀顺序为何影响费用和延迟。
- **定价与计费说明页面**：结合自定义单价（`InputPrice`、`CacheWritePrice`、`CacheReadPrice`）与 TTL 倒计时，算清三档计费模型的成本差额。
- **AI 产品新人引导**：借助前缀编辑开关（`ChangeSegmentId`）证明改动靠前分段会使后续前缀全部失效，而在末尾追加消息则几乎零开销。
- **工程博客与技术演讲**：在十秒循环动画中突出缓存命中带来的首字加速比（TTFT speedup）和整轮成本降幅。

## 何时不用

- **监控真实生产环境的缓存命中率**：请使用 [Line chart](/arc/line-chart) 或 [Bar chart](/arc/bar-chart) 绑定实际遥测数据。
- **展示真实配额消耗比例**：请使用 [Usage meter](/arc/usage-meter) 展示真实计费或速率配额占用。
- **检索逐条真实请求日志与费用账单**：请使用 [Data grid](/arc/data-grid) 展示明细表格。
- **讲解其他推理加速机制**：草稿-验证加速请使用 [Speculative decoding](/arc/speculative-decoding)，智能体多轮工具循环请使用 [Agent loop](/arc/agent-loop)。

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

未配置 `Segments` 与 `Requests` 时，`PromptCache` 默认播放内置货运客服助手故事（`Nimbus 4 Pro`、5 分钟 TTL、四个问题共享 `45.5K` token 前缀）。

```xml
@using AwA.Arc.Special

<PromptCache Title="Review bot cache"
             TtlSeconds="3600"
             ChangeSegmentId="style" />
```

在 C# 中传入自定义 `Segments`、`Requests`、`Model`、`Pricing`、`FirstTokenEstimator` 与结果回调：

```csharp
using AwA.Arc;
using AwA.Arc.Special;

var cache = new PromptCache
{
    Title = "Review bot cache",
    TtlSeconds = 3600,
    ChangeSegmentId = "style",
    Model = new PromptCacheModel("Quill 2 Mini", ArcIcons.Sparkles),
    Pricing = new PromptCachePricing
    {
        InputPrice = 1.20,
        CacheWritePrice = 2.40,
        CacheReadPrice = 0.12,
    },
    Segments =
    [
        new("repo", "Repository map", 7_400),
        new("style", "Style guide", 1_800),
        new("diff", "Open diff", 21_500),
    ],
    Requests =
    [
        new("Flag any unchecked null returns in the parser", 140, 0),
        new("Suggest a clearer name for the retry helper", 90, 64),
        new("Does the new migration need a rollback step?", 210, 118),
    ],
    FirstTokenEstimator = (processed, cached) => 0.25 + processed / 60_000.0 + cached / 900_000.0,
    OnRequestResult = r => Console.WriteLine($"#{r.Index + 1} {r.Kind}: ${r.Cost:0.0000} (vs ${r.UncachedCost:0.0000})"),
    OnExpired = () => Console.WriteLine("Cache expired."),
};
```

### 结构与计费公式

1. **标题栏**：展示 `Title`、`Model` 图标与名称（`HideModel = true` 可隐藏）、TTL 时长说明（如 `"5-minute cache"`）及播放/暂停、单步发送、重启按钮（`AreControlsVisible`）。
2. **图例与请求列表**：分段条采用平方根比例缩放，使 200 token 的消息在数万 token 知识库旁依然清晰可见；每行展示发送模拟时刻、命中状态、处理 token 数、输入费用与首字时间（`TTFT`）。
3. **缓存面板**：包含持续倒计时的 TTL 圆环（`Empty`、`Writing`、`Reading`、倒计时或 `Expired`）、已缓存前缀条、缓存 token 总数与三档单价。
4. **页脚统计与失效开关**：对比本轮总费用与无缓存基线、展示命中请求平均 TTFT 加速比，并提供修改 `ChangeSegmentId` 的测试开关（设为 `null` 或不匹配任何分段 ID 时隐藏开关）。

设前缀 token 数为 `P`、新消息 token 数为 `m`：

- **冷写入（`Write`）**：读取 `0`、写入 `P`、处理 `P + m`，费用为 `P × 写入价 + m × 输入价`。
- **全命中（`Hit`）**：读取 `P`、写入 `0`、仅处理 `m`，费用为 `P × 读取价 + m × 输入价` 并重置 TTL。
- **分段 `k` 处部分命中（`Partial`）**：读取 `k` 之前的分段，从 `k` 起重新处理并写入，同时在断裂处升起黄色警示线。

### 播放控制、单步与命令式操作

通过 `OnReady` 获取组件实例后，可调用 `Play()`、`Pause()`、`StepForward()`、`Restart()`、`SetSpeed(double)`、`SetChangeArmed(bool)`、`AdvanceStory(double)` 与 `JumpToEnd()`。`StepForward()` 会暂停故事并精确发送下一个请求；`Restart()` 会清空缓存并保留当前的播放/暂停状态。

### 组合属性与设计令牌

所有 AwA.Arc 控件均支持标准的 AwAUI 组合挂钩：`Class` 合并根节点工具类，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。

组件引用的设计令牌包括：`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`。

## 响应式行为

`PromptCache` 依据卡片自身内容区宽度（`PromptCacheWidthMode`，默认上限 `744px`，或通过 `Width` 固定）切换布局：

- **宽布局（内容宽 `≥ 660px`）**：缓存面板与请求列表左右并排。
- **窄布局（内容宽 `480px–659px`）**：缓存面板上移为请求列表上方的横向条带，分段仍可飞入缓存面板。
- **紧凑布局（内容宽 `< 480px`）**：每条请求拆分为三行（标题与状态、分段进度条、三列等宽指标），统计区纵向堆叠且编辑开关撑满全宽；低于 `260px` 时播放控制按钮折行至标题下方。

## 动效

- 由 `UIClock` 驱动并在单一 `DrawingSurface` 上绘制，零 DOM 重建（Full 模式下每轮约 `10s`，含 `1.1s` 分段扫入、`460ms` 缓出飞入写入、`520ms` 缓存读取光带、`420ms` 数字滚动以及 `4.2s` 加速倒计时过期）。
- 遵循 `ArcThemeManager.MotionLevel` 与 `MotionLevelOverride`。在 **Reduced** 或 **Off** 模式下，卡片打开即停在已完成一轮的状态；手动播放或单步仍可原地推进，跳过扫入、光带与飞行动画。

## 无障碍与键盘

- 卡片以 `Title` 命名并标明为示例价格模拟；每条请求均合成完整的无障碍句子，顺序包含时间戳、消息、命中类型、缓存/处理 token 数、成本与首字时间。
- 礼貌型实时区域仅在用户手动单步、拨动失效开关、暂停或重启时播报，自动循环期间保持静默。
- 所有状态均配有图标、文本徽标与实心/浅色填充轮廓差异，不依赖单一颜色区分。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在播放/暂停、发送下一请求、重新开始与前缀编辑开关间移动焦点 |
| `Enter` / `Space` | 激活当前聚焦的控制按钮或切换前缀失效开关 |

## API 参考

`PromptCache` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AreControlsVisible` | `bool` | `true` | 是否显示标题栏的播放/暂停、单步与重启按钮。 |
| `AutoPlay` | `bool` | `true` | Full 动效下挂载后是否自动开始播放。 |
| `ChangeSegmentId` | `string?` | `"rules"` | 底部编辑开关所修改并使之失效的分段 ID（设为 `null` 则隐藏开关）。 |
| `HideModel` | `bool` | `false` | 为 `true` 时隐藏标题栏中的模型图标与名称。 |
| `IsChangeArmed` | `bool` | `false` | 前缀失效开关的初始或受控开启状态。 |
| `IsLooping` | `bool` | `true` | 缓存过期后是否自动开启新一轮演示。 |
| `Labels` | `PromptCacheLabels` | `PromptCacheLabels` | 标题、列名、缓存状态与结果文案的本地化对象。 |
| `Model` | `PromptCacheModel?` | `null` | 结构化模型描述（名称、SVG 图标与着色），设置后覆盖 `ModelName`。 |
| `ModelName` | `string` | `"Nimbus 4 Pro"` | 未设置 `Model` 时标题栏显示的模型名称。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 按实例覆盖主题动效等级（如 `ArcMotionLevel.Reduced`）。 |
| `PlaybackLabels` | `PromptCachePlaybackLabels` | `PromptCachePlaybackLabels` | 播放、暂停、重播、单步与重启按钮的文本集合。 |
| `Pricing` | `PromptCachePricing?` | `null` | 每百万 token 价格配置（为 `null` 时使用 `$3.00` / `$3.75` / `$0.30`）。 |
| `Speed` | `double` | `1` | 故事时钟倍率（`0..4`）。 |
| `Title` | `string` | `"Prompt cache"` | 卡片标题及无障碍分组名称。 |
| `Ttl` | `double?` | `null` | `TtlSeconds` 的可选别名属性。 |
| `TtlSeconds` | `double` | `300` | 每次使用后模拟缓存的存活时间（秒）。 |
| `Width` | `float?` | `null` | 可选固定卡片像素宽度（如 `420` 用于演示窄布局）。 |
| `Requests` | `IReadOnlyList<PromptCacheRequest>?` | `null` | 每轮最多 4 条请求；为 `null` 或空时使用内置 4 问示例。 |
| `Segments` | `IReadOnlyList<PromptCacheSegment>?` | `null` | 按提示词顺序排列的稳定前缀分段；为 `null` 或空时使用内置 4 段示例。 |
| `FirstTokenEstimator` | `PromptCacheFirstTokenEstimator?` | `null` | 自定义首字时间估算器 `(processedTokens, cachedTokens) => seconds`。 |
| `OnChangeArmedChanged` | `Action<bool>?` | `null` | 编辑开关被拨动或在请求消耗后自动复位时触发。 |
| `OnExpired` | `Action?` | `null` | 模拟缓存 TTL 到期清空时触发。 |
| `OnPlayingChanged` | `Action<bool>?` | `null` | `IsPlaying` 状态变化时触发。 |
| `OnReady` | `Action<PromptCache>?` | `null` | 挂载完成时触发并传出当前实例，便于命令式控制。 |
| `OnRequestCompleted` | `Action<int, PromptCacheState, double>?` | `null` | 兼容旧版的请求完成回调 `(requestIndex, state, costDollars)`。 |
| `OnRequestResult` | `Action<PromptCacheResult>?` | `null` | 请求完成回调，传出完整的 `PromptCacheResult` 结算详情。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |
| `CacheState` | `PromptCacheState` | `—` | 只读属性，当前缓存面板所处的状态。 |
| `CanStep` | `bool` | `—` | 只读属性，指示当前是否可执行 `StepForward()`。 |
| `Caption` | `string` | `—` | 只读属性，当前显示的底部解释句。 |
| `ChangeArmed` | `bool` | `—` | 只读属性，下一次请求是否已开启前缀失效修改。 |
| `HoveredRow` | `int` | `—` | 只读属性，当前悬停的请求行索引（无则为 `-1`）。 |
| `HoveredSegment` | `int` | `—` | 只读属性，当前悬停的前缀分段索引（无则为 `-1`）。 |
| `IsFinished` | `bool` | `—` | 只读属性，本轮是否已播放结束。 |
| `IsLow` | `bool` | `—` | 只读属性，TTL 圆环是否进入最后 1 分钟警示状态。 |
| `IsPlaying` | `bool` | `—` | 只读属性，当前是否正在播放。 |
| `IsStepping` | `bool` | `—` | 只读属性，是否正在单步执行请求。 |
| `Results` | `IReadOnlyList<PromptCacheResult>` | `—` | 只读属性，本轮已完成请求的结算结果列表。 |
| `RingShown` | `double` | `—` | 只读属性，圆环当前绘制的归一化 TTL 剩余比例（`0..1`）。 |
| `SimulatedTime` | `double` | `—` | 只读属性，模拟业务时钟流逝秒数。 |
| `StoryTime` | `double` | `—` | 只读属性，动画时间轴当前秒数。 |
| `WidthMode` | `PromptCacheWidthMode` | `—` | 只读属性，当前生效的响应式宽度档位（`Wide`、`Narrow` 或 `Compact`）。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整动效：包含分段扫入、飞入缓存面板、读取光带与数字滚动。 |
| `Reduced` | `1` | 减弱动效：打开即停在完成一轮状态，单步切换原地生效。 |
| `Off` | `2` | 关闭动效：所有状态与数值变化瞬时完成。 |

### `PromptCacheLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CardName` | `Func<string, string>` | `—` | 接收 `Title` 生成分组无障碍名称的格式化函数。 |
| `TtlNote` | `Func<double, string>` | `—` | 标题栏 TTL 时长说明格式化函数（如 `"5-minute cache"`）。 |
| `LegendName` | `string` | `—` | 前缀分段图例组的无障碍名称。 |
| `MessageLabel` | `string` | `"Message"` | 图例中未缓存新消息段的标签。 |
| `ProcessedKey` | `string` | `"Processed"` | 说明实心已处理填充的图例键名。 |
| `CachedKey` | `string` | `"Cached"` | 说明浅色已缓存填充的图例键名。 |
| `ProcessedColumn` | `string` | `"Processed"` | 已处理 token 数列标题。 |
| `CostColumn` | `string` | `"Input cost"` | 输入费用列标题。 |
| `FirstTokenColumn` | `string` | `"First token"` | 首字延迟列标题。 |
| `RequestsName` | `string` | `—` | 请求列表区域的无障碍名称。 |
| `RequestTitle` | `Func<int, string>` | `—` | 请求行标题格式化函数（如 `"Request 1"`）。 |
| `Processing` | `string` | `"Processing"` | 正在处理未缓存分段时的行状态文本。 |
| `ReadingCache` | `string` | `"Reading cache"` | 读取光带掠过缓存分段时的行状态文本。 |
| `CacheWrite` | `string` | `"Cache write"` | 冷写入或过期重写完成时的状态标签。 |
| `CacheHit` | `string` | `"Cache hit"` | 完整前缀命中的状态标签。 |
| `PartialHit` | `string` | `"Partial hit"` | 分段修改导致中途部分命中的状态标签。 |
| `CacheName` | `string` | `"Cache"` | 缓存面板标题。 |
| `Empty` | `string` | `"Empty"` | 尚未写入前缀时的缓存面板状态。 |
| `Writing` | `string` | `"Writing"` | 正在向缓存面板写入前缀时的状态。 |
| `Reading` | `string` | `"Reading"` | 正在从缓存面板读取前缀时的状态。 |

### `PromptCacheModel` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 显示在卡片标题栏的模型名称。 |
| `Mark` | `SvgDocument?` | `null` | 显示在模型名称旁的可选 24×24 SVG 图标。 |
| `MarkColor` | `Color?` | `null` | 可选的图标着色覆盖值。 |

### `PromptCachePlaybackLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Play` | `string` | `"Play"` | 播放按钮文本与提示。 |
| `Pause` | `string` | `"Pause"` | 暂停按钮文本与提示。 |
| `Replay` | `string` | `"Play again"` | 本轮结束后的重播按钮文本。 |
| `Step` | `string` | `"Next request"` | 发送下一条请求的单步按钮文本。 |
| `Restart` | `string` | `"Restart"` | 重新开始按钮文本与提示。 |

### `PromptCachePricing` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `InputPrice` | `double` | `3.0` | 每百万未缓存输入 token 价格（美元）。 |
| `CacheWritePrice` | `double` | `3.75` | 每百万写入缓存 token 价格（美元）。 |
| `CacheReadPrice` | `double` | `0.3` | 每百万从缓存读取 token 价格（美元）。 |

### `PromptCacheRequest` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Prompt` | `string` | `—` | 请求携带的新用户消息文本。 |
| `Tokens` | `int` | `—` | 新消息占用的 token 数量。 |
| `DelaySeconds` | `double` | `—` | 距离上一条请求的模拟时间间隔（秒）。 |
| `Message` | `string?` | `null` | 可选的消息展示覆盖文本。 |
| `Gap` | `double` | `0` | 模拟时间间隔的别名属性，对应 `DelaySeconds`。 |

### `PromptCacheRequestKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Write` | `0` | 缓存为空或已过期，处理全部提示词并将前缀写入缓存。 |
| `Hit` | `1` | 前缀完全命中，仅需处理新增消息。 |
| `Partial` | `2` | 某个分段被修改导致匹配中断，此前分段读取缓存、此后分段重算并重写。 |

### `PromptCacheResult` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Index` | `int` | `—` | 本轮中从零开始的请求索引。 |
| `Time` | `double` | `—` | 请求发送时距离本轮开始的模拟秒数。 |
| `Kind` | `PromptCacheRequestKind` | `—` | 命中类型（`Write`、`Hit` 或 `Partial`）。 |
| `BreakIndex` | `int?` | `null` | 部分命中时首个不匹配分段的从零索引，其余情况为 `null`。 |
| `BreakSegmentId` | `string?` | `null` | 部分命中时首个不匹配分段的 ID，其余情况为 `null`。 |
| `CachedTokens` | `int` | `—` | 从缓存读取的 token 数量。 |
| `WrittenTokens` | `int` | `—` | 新写入缓存的 token 数量。 |
| `ProcessedTokens` | `int` | `—` | 实际需要计算的 token 数量（新写入部分加新消息）。 |
| `Cost` | `double` | `—` | 启用缓存后的输入费用（美元）。 |
| `UncachedCost` | `double` | `—` | 不使用缓存时相同提示词的输入费用（美元）。 |
| `FirstToken` | `double` | `—` | 启用缓存后的首字时间估值（秒）。 |
| `UncachedFirstToken` | `double` | `—` | 不使用缓存时的首字时间估值（秒）。 |
| `IsChanged` | `bool` | `—` | 本次请求是否因触发了前缀修改开关而执行。 |
| `IsCold` | `bool` | `—` | 本次请求发送前缓存是否为空或已过期。 |
| `Message` | `string?` | `null` | 本次请求对应的用户消息文本。 |

### `PromptCacheRowText` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Number` | `int` | `—` | 行标题中从 `1` 开始的请求序号。 |
| `Time` | `string` | `—` | 格式化后的模拟发送时间文本。 |
| `Message` | `string?` | `null` | 请求消息预览文本。 |
| `Outcome` | `string` | `—` | 格式化后的缓存命中结果标签。 |
| `CachedTokens` | `string` | `—` | 格式化后的缓存读取 token 数。 |
| `ProcessedTokens` | `string` | `—` | 格式化后的实际计算 token 数。 |
| `Cost` | `string` | `—` | 格式化后的输入美元费用。 |
| `FirstToken` | `string` | `—` | 格式化后的首字延迟文本。 |

### `PromptCacheSegment` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 供 `ChangeSegmentId` 匹配的稳定分段标识符。 |
| `Label` | `string` | `—` | 图例与失效开关中显示的简短分段名称。 |
| `Tokens` | `int` | `—` | 该前缀分段的 token 数量。 |
| `Color` | `Color?` | `null` | 可选自定义分段颜色（默认依次取图表系列色 `3, 2, 4, 1`）。 |

### `PromptCacheState` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Empty` | `0` | 尚未向缓存写入任何前缀。 |
| `Writing` | `1` | 正在将前缀分段写入缓存。 |
| `Reading` | `2` | 正在从缓存读取已存储的前缀。 |
| `Warm` | `3` | 前缀处于温热可用状态，TTL 圆环持续倒计时。 |
| `Expired` | `4` | 缓存 TTL 到期，下一请求需重新冷写入。 |
| `Cold` | `5` | 旧版兼容枚举别名，对应冷写入结果。 |
| `Hit` | `6` | 旧版兼容枚举别名，对应全前缀命中结果。 |
| `Invalidated` | `7` | 旧版兼容枚举别名，对应部分命中与前缀失效结果。 |

### `PromptCacheWidthMode` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Wide` | `0` | 内容宽度 `≥ 660px`：缓存面板并排显示在请求右侧。 |
| `Narrow` | `1` | 内容宽度 `480px–659px`：缓存面板折至请求上方。 |
| `Compact` | `2` | 内容宽度 `< 480px`：三行请求卡片与纵向堆叠统计区。 |

## 相关组件

- [Speculative decoding](/arc/speculative-decoding)：草稿模型与目标模型并行验证的推测解码加速图解。
- [Agent loop](/arc/agent-loop)：展示智能体收集上下文、行动与验证的循环图解。
- [Data flow](/arc/data-flow)：展示事件流经处理管线各阶段的动态流向图。
- [Line chart](/arc/line-chart)：绘制真实缓存命中率或延迟随时间变化的折线图。
- [Usage meter](/arc/usage-meter)：展示真实 token 或计费配额占用的用量条组件。

## 源码

- `src/AwA.Arc.Special.Visuals/Illustrations/PromptCache.cs`
- NuGet 包：`AwAUI.Arc.Special`
