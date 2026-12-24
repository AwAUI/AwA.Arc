---
title: "生成统计条"
summary: "流式模型回复的实时遥测条：跟踪首字延迟（TTFT）、带平滑迷你折线的生成速度、输出 token 数与费用，并可展开查看延迟条与逐项费用明细。"
---

<Demo name="Live simulated generation telemetry" />

## 何时使用

`GenerationStats` 实时度量单次语言模型响应从发出请求到流式完成的全过程。头部展示模型徽标、截断后的模型名称、交叉淡化的状态指示器（`Idle`、`Waiting`、`Streaming`、`Done in 4.18s`、`Stopped at 1.90s` 或 `Failed`）与 **Details** 展开按钮；四个细线分隔的单元格以等宽数字（`tnum`）依次显示 **First token**、**Speed**（配 56 × 20 EMA 平滑迷你折线）、**Output** 与 **Cost**。展开 **Details** 后可查看两段式延迟比例条、六行 token/单价/费用明细表、可选脚注（`Note`）及 AOT 安全的 JSON 复制按钮。

- **聊天回复底部**：使用 `Variant="GenerationStatsVariant.Inline"` 紧贴助手消息下方展示首字延迟、速度、输出 token 与花费，需要时可向下展开完整明细面板。
- **模型 Playground 与评测运行器**：直观对比不同模型在首字响应、吞吐速度及提示词缓存命中后的单次成本。
- **调试与可观测面板**：核对未缓存输入、缓存命中、推理 token 占比，并通过 `OnCopyJson` 一键导出结构化 JSON 遥测数据。

## 何时不用

- **会话上下文窗口容量占比**：需要展示系统提示、文件与对话轮次占用了多少上下文预算时，请使用 [Context window](/arc/context-window)。
- **多请求或跨天累计花费**：请使用图表或表格；本组件专注单次模型调用的即时指标。
- **多步骤工具调用与智能体执行轨迹**：请使用 [Agent status](/arc/agent-status) 或 [Agent timeline](/arc/agent-timeline)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc.Special.Ai

<GenerationStats Model="@_model"
                 Pricing="@_pricing"
                 Usage="@_usage"
                 Status="@_status"
                 Variant="GenerationStatsVariant.Card"
                 IsExpanded="false"
                 OnCopyJson="@HandleCopyJson"
                 OnRetry="@HandleRetry" />
```

### C# 编程式用法

```csharp
@using AwA.Arc.Special.Ai

var started = DateTimeOffset.Now;
var stats = new GenerationStats
{
    Model = new GenerationModel("Claude Sonnet 4", provider: "anthropic", id: "claude-sonnet-4"),
    Pricing = new GenerationPricing(input: 3.00, output: 15.00, cachedInput: 0.30),
    StartedAt = started,
    Usage = new GenerationUsage { InputTokens = 3_682, CachedTokens = 2_816 },
    Status = GenerationStatus.Waiting,
    OnRetry = () => RetryLastPrompt(),
    OnCopyJson = json => Clipboard.SetText(json),
};

// 收到首个 token 时：
stats.Usage = stats.Usage! with { Ttft = DateTimeOffset.Now - started, OutputTokens = 1 };
stats.Status = GenerationStatus.Streaming;

// 每次流式分块到达时更新 OutputTokens：
stats.Usage = stats.Usage! with { OutputTokens = outputSoFar };

// 流式完成时：
stats.Usage = stats.Usage! with { Duration = DateTimeOffset.Now - started };
stats.Status = GenerationStatus.Done;
```

当 `Status` 为 `null` 且保持默认 `Simulation` 时，组件会自动播放内置多轮模拟流（`GenerationStatsSimulation`），包含一次模拟失败与重试演示，并在移出视口或展开明细时自动暂停。一旦设置了 `Status`，即立即切换为宿主传入的实时数据；若同时将 `Status` 与 `Simulation` 设为 `null`，则以静置的 `Idle` 短横线状态呈现。

### 结构组成

1. **头部**：模型徽标（`GenerationModel.Mark` 或首字母圆角徽章）、不折行的截断模型名称、状态图标与文字以及 **Details** 展开按钮。
2. **四格指标区**：**First token**、**Speed**（`56 × 20` EMA 平滑折线，每 `160 ms` 采样并在达到 `48` 点时折叠保留全貌）、**Output** 与 **Cost**，彼此以细线分隔。
3. **错误行**：当 `Status` 为 `Error` 时展开，显示 `ErrorText` 及可选的 **Retry** 按钮（`AllowsRetry`）。
4. **明细面板**：包含两段式延迟比例条（`First token`、`Generation`、`Total`）、固定列宽 token 明细表（`Input`、`Cached input`、`Output`、`Reasoning`、`Total` 及其单价与费用）、可选 `Note` 脚注与 **Copy JSON** 按钮。

### 速度与费用计算

流式期间，速度按分块到达时自首字起经过的生成时间动态计算，完成后定格为 `OutputTokens / 生成耗时`；若后端直接返回吞吐率或序列，可通过 `Usage.TokensPerSecond` 或 `SpeedSamples` 传入。费用按 `Pricing`（每百万 token 美元价格）计算：未缓存输入按 `Input`、缓存命中部分按 `CachedInput`（未设则按 `Input`）、输出与推理 token 按 `Output` 计费；若直接传入 `Usage.CostUsd` 且省略 `Pricing`，则隐藏单价列。

## 示例

### 展开的延迟条与 Token 明细

展开 **Details**（`IsExpanded="true"`）会以 `0.26 s` 临界阻尼弹簧平滑展开明细面板，展示首字与生成阶段的延迟比例条，以及支持 AOT 缩进 JSON 导出的 6 行明细表（`OnCopyJson`）。

<Demo name="Expanded latency bar and token breakdown" />

### 聊天消息下方的内联统计条

设置 `Variant="GenerationStatsVariant.Inline"` 会移除卡片边框，转为贴合聊天回复底部的一行柔和文本（如 `"412ms to first token · 88 tok/s · 284 tokens · $0.0049"`），宽度不足时优雅换行而不出现横向滚动，点击 **Details** 在下方展开 `14 px` 圆角明细面板。

<Demo name="Inline strip under a chat message" />

### 生命周期状态：Waiting、Stopped 与带重试的 Error

| `GenerationStatus` | 头部状态指示 | 指标格表现 |
| --- | --- | --- |
| `Idle` | `"Idle"` | 全部显示短横线（`—`） |
| `Waiting` | 四分之一圆弧加载圈与 `"Waiting"` | First token 自 `StartedAt` 起实时跳动计时 |
| `Streaming` | 强调色加载圈与 `"Streaming"` | 输出 token、速度与费用实时递增，折线同步绘出 |
| `Done` / `Complete` | 自绘制对勾（`330 ms`）与 `"Done in 4.18s"` | 定格为最终精确数值 |
| `Stopped` | 停止方块与 `"Stopped at 1.90s"` | 保留停止前已到达的指标计数 |
| `Error` | 警示图标与 `"Failed"` | 保留已到达计数，并在下方展开错误行与 Retry |

<Demo name="Lifecycle states: Waiting, Stopped, and Error with Retry" />

### 响应式断点：窄屏（2×2 网格）与紧凑模式（< 440 px）

断点基于组件自身宽度（可通过 `ContainerWidthOverride` 固定）：低于 `600 px` 时，四个单元格自动重排为 `2 × 2` 十字细线网格，为速度折线保留充足宽度；低于 `440 px` 时，**Details** 收起为纯图标折叠箭头（无障碍名称仍保留 `"Show details"` / `"Hide details"`），同时明细表隐藏 `Rate` 单价列。

<Demo name="Responsive breakpoints: Narrow (2×2 grid) & Compact (< 440 px)" />

### 组合与外壳属性

所有 AwA.Arc 控件均共享 AwAUI 组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。事件采用标准 C# 委托回调（`OnCopyJson`、`OnDetailsToggled`、`OnReady`、`OnRetry`）。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

所有保留的 `DrawingSurface` 图层均通过单一 `UIClock` 帧循环更新，每帧零 DOM 重建，并在指标定格后自动停止循环：

| 变化 | `Full`（完整） | `Reduced`（减弱） | `Off`（关闭） |
| --- | --- | --- | --- |
| 等宽数值过渡 | `100 ms` 线性滑动，带单调宽度预留防抖动 | 立即切换 | 立即切换 |
| 状态图标与文字 | 交叉淡化（旧 `100 ms` 淡出，新 `160 ms` 淡入且上移 `2 px`）；对勾 `330 ms` 描出 | 短交叉淡化；对勾完整显示 | 立即切换 |
| Waiting / Streaming 加载圈 | 每 `800 ms` 旋转一圈 | 静止圆弧配合 `1.8 s` 透明度呼吸 | 静止圆弧 |
| 明细面板与错误行 | `0.26 s` 临界阻尼高度弹簧，内容 `160 ms` 淡入，箭头同步旋转 | 立即展开/收起 | 立即展开/收起 |
| 模拟运行 | 位于屏幕上时循环播放，展开明细时驻留 | 停在首个定格运行 | 停在首个定格运行 |

## 无障碍与键盘

- 外层作为具名分组（`"{model} stats"`），每个单元格和明细行均提供完整可读标签（如 `"First token, 412ms"`、`"Input: Tokens 866, Rate $2.00 per million tokens, Cost $0.0017"`）。
- **Details** 暴露 `aria-expanded`，即使在 `< 440 px` 下折叠为纯图标仍保留 `"Show details"` / `"Hide details"` 标签。
- 礼貌型实时区域（`aria-live="polite"`、`aria-atomic`）在完成、停止或失败时播报结果摘要，避免在流式输出期间频繁播报数字；装饰性延迟条标记为 `aria-hidden="true"`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 依次在 **Details**、**Retry**（仅 `Error` 时）以及展开明细内的 **Copy JSON** 按钮之间移动焦点。 |
| `Enter` / `Space` | 展开/收起 **Details**、触发失败重试或复制 JSON 遥测数据。 |

## API 参考

`GenerationStats` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AllowsRetry` | `bool` | `true` | 是否在错误行中显示 Retry 重试按钮。 |
| `AutoPlay` | `bool` | `true` | 当 `Status` 为 `null` 时是否在挂载后自动播放模拟运行。 |
| `ContainerWidthOverride` | `double?` | `null` | 可选固定宽度覆盖值，用于测试 `600 px` / `440 px` 断点布局。 |
| `ErrorText` | `string?` | `null` | 当 `Status` 为 `Error` 时在错误行展示的失败原因。 |
| `IsExpanded` | `bool` | `false` | 控制延迟条与 token 明细表是否处于展开状态。 |
| `IsPaused` | `bool` | `false` | 暂停模拟进度与帧时钟，不留任何活跃计时器。 |
| `Labels` | `GenerationStatsLabels` | `Default` | 全部可见文案、单位及读屏播报格式化回调。 |
| `Model` | `GenerationModel?` | `null` | 模型名称、服务商标识、API id 与可选自定义 `SvgDocument` 徽标。 |
| `ModelName` | `string` | `"Claude Sonnet 4"` | 未设置 `Model` 时回退显示的模型名称。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 单实例覆盖 `Full` / `Reduced` / `Off` 动效行为。 |
| `Note` | `object?` | `null` | 显示在 Copy JSON 按钮旁的脚注文本或 `Node`。 |
| `Pricing` | `GenerationPricing?` | `null` | 每百万 token 的美元单价（`Input`、`CachedInput`、`Output`）；为 `null` 时隐藏 Rate 列。 |
| `Simulation` | `GenerationStatsSimulation?` | `CreateDefault()` | 确定性多轮流式模拟；设为 `null` 可呈现静置 `Idle` 状态。 |
| `StartedAt` | `DateTimeOffset?` | `null` | 请求发出时间戳，用于实时计算等待首字时长与总延迟。 |
| `Status` | `GenerationStatus?` | `null` | 请求生命周期阶段（`Idle`、`Waiting`、`Streaming`、`Done`、`Stopped`、`Error`）；为 `null` 时播放 `Simulation`。 |
| `Usage` | `GenerationUsage?` | `null` | token 用量（`Input`、`Cached`、`Output`、`Reasoning`）、TTFT、总耗时、速度与费用。 |
| `Variant` | `GenerationStatsVariant` | `Card` | 布局形态：带边框四格 `Card` 或聊天消息下方的紧凑 `Inline` 条。 |
| `SpeedSamples` | `IReadOnlyList<double>?` | `null` | 显式传入的吞吐速度折线采样序列，覆盖内置 `160 ms` EMA 采样。 |
| `Clock` | `Func<DateTimeOffset>?` | `null` | 可选实时时钟委托，用于确定性测试 TTFT 与耗时计算。 |
| `OnCopyJson` | `Action<string>?` | `null` | 点击复制按钮时触发，传入 AOT 安全的格式化 JSON 字符串。 |
| `OnDetailsToggled` | `Action<bool>?` | `null` | 用户展开或收起 Details 明细面板时触发。 |
| `OnReady` | `Action<GenerationStats>?` | `null` | 组件挂载完成时触发，传入组件实例。 |
| `OnRetry` | `Action?` | `null` | 用户在失败行点击 Retry 时触发。 |
| `Class` | `string?` | `null` | 合并到组件根节点的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配属性字典。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整等宽数字滚动、弹簧展开、旋转加载圈与自绘制对勾。 |
| `Reduced` | `1` | 减弱动效：呼吸透明度加载圈、短交叉淡化，数字与高度立即切换。 |
| `Off` | `2` | 关闭动效：静态图标与即时数值更新，不启动空闲循环。 |

### `GenerationModel` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 展示在头部与无障碍分组名中的模型名称。 |
| `Provider` | `string?` | `—` | 写入复制 JSON 中的服务商键名；为 `null` 或空时省略。 |
| `Id` | `string?` | `—` | 写入复制 JSON 中的 API 模型标识。 |
| `Mark` | `SvgDocument?` | `—` | 可选 24 × 24 描边 SVG 徽标；为 `null` 时绘制圆角首字母徽章。 |
| `MarkColor` | `Color?` | `—` | `Mark` 的可选着色；为 `null` 时使用次级前景色。 |

### `GenerationPricing` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Input` | `double` | `—` | 未缓存输入每百万 token 的美元单价。 |
| `CachedInput` | `double?` | `—` | 缓存读取输入每百万 token 的美元单价；为 `null` 时按 `Input` 计费。 |
| `Output` | `double` | `—` | 输出与推理每百万 token 的美元单价。 |
| `InputPerMillion` | `double` | `—` | `Input` 的兼容别名。 |
| `CachedInputPerMillion` | `double` | `—` | `CachedInput` 的兼容别名（未设时默认取 `Input`）。 |
| `OutputPerMillion` | `double` | `—` | `Output` 的兼容别名。 |

### `GenerationStatsLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Group` | `Func<string, string>` | `—` | 根据模型名称生成统计条无障碍组名（如 `"{model} stats"`）。 |
| `UnknownModel` | `string` | `—` | 未提供模型名称时的回退占位文案。 |
| `Idle` | `string` | `—` | 请求尚未发出时的头部状态词。 |
| `Waiting` | `string` | `—` | 等待首个 token 期间的头部状态词。 |
| `Streaming` | `string` | `—` | 流式输出期间的头部状态词。 |
| `DoneIn` | `Func<string, string>` | `—` | 根据总耗时格式化完成状态文案（如 `"Done in 4.18s"`）。 |
| `Done` | `string` | `—` | 总耗时未知时的完成状态词。 |
| `StoppedAt` | `Func<string, string>` | `—` | 根据已耗时格式化中止状态文案（如 `"Stopped at 1.90s"`）。 |
| `Stopped` | `string` | `—` | 已耗时未知时的中止状态词。 |
| `Failed` | `string` | `—` | 请求失败时的头部状态词。 |
| `DefaultError` | `string` | `—` | `ErrorText` 为空时展示的默认错误原因。 |
| `FirstToken` | `string` | `—` | 首字延迟单元格标题。 |
| `Speed` | `string` | `—` | 生成速度单元格标题。 |
| `Output` | `string` | `—` | 输出 token 单元格标题。 |
| `Cost` | `string` | `—` | 费用单元格标题。 |
| `SpeedUnit` | `string` | `—` | 速度数值后缀单位（`"tok/s"`）。 |
| `ToFirstToken` | `string` | `—` | `Inline` 模式下首字延迟后的说明词（`"to first token"`）。 |
| `TokensUnit` | `string` | `—` | `Inline` 模式下输出计数后的单位词（`"tokens"`）。 |
| `Currency` | `string` | `—` | 费用金额前的货币符号（`"$"`）。 |
| `NoValue` | `string` | `—` | 尚无数据时单元格显示的占位符（`"—"`）。 |

### `GenerationStatsRun` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Model` | `GenerationModel?` | `—` | 该轮模拟运行所属的模型元数据。 |
| `Pricing` | `GenerationPricing?` | `—` | 用于计算单价列与费用的价格配置。 |
| `InputTokens` | `long` | `—` | 提示输入总 token 数（含缓存命中部分）。 |
| `CachedTokens` | `long` | `—` | 从提示词缓存读取的输入 token 数。 |
| `OutputTokens` | `long` | `—` | 本轮最终输出 token 数（不含推理 token）。 |
| `ReasoningTokens` | `long` | `—` | 推理思考 token 数；为 `0` 时明细表不展示该行。 |
| `TimeToFirstToken` | `TimeSpan` | `—` | 模拟从请求发出到首字到达的延迟。 |
| `PeakTokensPerSecond` | `double` | `—` | 流式输出爬升后的峰值速度（tokens/sec）。 |
| `FailAtTokens` | `long?` | `—` | 首次尝试在输出达到该 token 数时模拟失败；为 `null` 则不失败。 |
| `ErrorText` | `string?` | `—` | 触发 `FailAtTokens` 时显示的错误原因文本。 |

### `GenerationStatsSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Runs` | `IReadOnlyList<GenerationStatsRun>` | `—` | 按顺序播放的模拟运行列表；重新赋值会从第 0 项重启。 |
| `Loop` | `bool` | `—` | 是否在 `Runs` 之间持续循环播放（默认 `true`）。 |
| `Hold` | `bool` | `—` | 为 `true` 时停留在当前已落定或失败的运行上（展开明细时自动开启）。 |
| `Now` | `DateTimeOffset` | `—` | 模拟内部推进的虚拟时钟时间。 |
| `Run` | `GenerationStatsRun` | `—` | 当前屏幕正在播放的 `GenerationStatsRun`。 |
| `Index` | `int` | `—` | 当前运行在 `Runs` 中的从 0 开始索引。 |
| `Status` | `GenerationStatus` | `—` | 当前模拟所处的 `GenerationStatus`。 |
| `StartedAt` | `DateTimeOffset?` | `—` | 当前模拟运行的虚拟发起时间。 |
| `Usage` | `GenerationUsage` | `—` | 当前模拟累计的 `GenerationUsage` 快照。 |
| `Error` | `string?` | `—` | 若当前模拟运行失败时的错误信息。 |

### `GenerationStatsVariant` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Card` | `0` | 带边框的四格遥测卡片，适用于开发面板与评测视图。 |
| `Inline` | `1` | 紧贴聊天回复下方的单行自动换行精简条。 |

### `GenerationStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 尚未发起请求，全部指标显示短横线。 |
| `Waiting` | `1` | 请求已发出并等待首个 token，首字延迟实时递增。 |
| `Streaming` | `2` | token 流式到达中，输出、速度、费用与迷你折线同步更新。 |
| `Done` | `3` | 响应完成，所有指标定格在精确数值（`"Done in 4.18s"`）。 |
| `Complete` | `3` | `Done` 的兼容别名。 |
| `Error` | `4` | 请求失败，展开显示 `ErrorText` 与 Retry 按钮的错误行。 |
| `Stopped` | `5` | 用户中止响应（`"Stopped at 1.90s"`），保留已到达的计数。 |

### `GenerationUsage` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `InputTokens` | `long?` | `—` | 提示输入总 token 数（含缓存命中部分）。 |
| `CachedTokens` | `long?` | `—` | 按 `Pricing.CachedInput` 计费的缓存命中 token 数。 |
| `OutputTokens` | `long?` | `—` | 截至目前的输出 token 数（不含推理 token）。 |
| `ReasoningTokens` | `long?` | `—` | 按输出费率计费的推理 token 数。 |
| `Ttft` | `TimeSpan?` | `—` | 从发出请求到收到首个 token 的耗时。 |
| `Duration` | `TimeSpan?` | `—` | 从发出请求到最后一个 token 的总耗时。 |
| `TokensPerSecond` | `double?` | `—` | 服务商直接报告的速度；为 `null` 时按输出 token 与生成耗时计算。 |
| `CostUsd` | `double?` | `—` | 服务商直接报告的总费用（美元）；为 `null` 时根据 `Pricing` 计算。 |
| `TimeToFirstTokenMs` | `double?` | `—` | `Ttft` 的毫秒兼容别名。 |
| `DurationMs` | `double?` | `—` | `Duration` 的毫秒兼容别名。 |

## 相关组件

- [Context window](/arc/context-window)：以 200 格矩阵展示单次会话上下文窗口预算占用。
- [Agent status](/arc/agent-status)：紧凑的实时智能体活动状态胶囊。
- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数与结果卡片。
- [Agent timeline](/arc/agent-timeline)：按时间轴展示智能体各步骤延迟与 token 消耗。

## 源码

- `src/AwA.Arc.Special.Ai.Ops/Ai/GenerationStats.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
