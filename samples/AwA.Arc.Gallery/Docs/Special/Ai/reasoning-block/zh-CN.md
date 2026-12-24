---
title: "思维链推理块 Reasoning block"
summary: "AI 回复中的可折叠思维链区块：思考期间头部逐秒计时并在下方流式预览最新两行推理，完成后收起为耗时摘要，点击可沿着细线轨道展开完整分步思考过程。"
---

<Demo name="Live streaming chain-of-thought" />

## 何时使用

`ReasoningBlock` 用于呈现 AI 回复中的“思考过程”。模型思考期间，头部带有微光效果的 `"Thinking"` 标签实时计时，最新流出的词汇在下方固定高度的两行预览框内平滑滚动；思考结束后，卡片折叠为 `"Thought for 7s"` 摘要行，用户点击即可沿着垂直细线轨道展开带标题的完整分步推理，并在页脚提供状态说明与 Copy → Check 一键复制按钮——既突出最终答案，又让推理过程触手可及。

- **带推理能力的聊天回复**：放在正式回答上方展示实时思考进度，同时不把回答挤出视口。
- **智能体执行日志**：逐轮记录模型如何梳理约束条件、检索结果与边界情况。
- **恢复历史会话消息**：历史消息保持折叠状态并保留原始思考耗时（`Elapsed` / `ElapsedSeconds`）。
- **审计与复核界面**：允许审核人员按需展开结构化 `Steps` 或 Markdown 分段 `Reasoning`。

## 何时不用

- **展示智能体调用的具体工具与入参/出参**：请使用 [Tool call](/arc/tool-call)；推理块用于呈现纯文本思考，而非工具载荷。
- **可编辑的多步执行计划清单**：请使用 [Agent plan](/arc/agent-plan)。
- **仅需单行忙碌状态且无推理内容可展开**：请使用 [Text shimmer](/arc/text-shimmer) 或 [Agent status](/arc/agent-status)。
- **不应向终端用户暴露的内部草稿**：仅传入允许用户阅读的推理内容。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题 Token 与智能体控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiAgentsControls.Register();
// 在你的 UIRoot 挂载时：
ArcTheme.Attach(root);
```

设置 `Status`（`Thinking`、`Done`、`Stopped`、`Error` 或 `Idle`）并传入不断增长的 `Reasoning` 字符串（空行分段，`#` / `**Heading**` 或 `## Heading` 开启新步骤；未闭合的流式标题会被暂缓显示，避免闪烁原始星号），或者直接传入结构化 `Steps` 集合。若设置 `AutoPlay="false"` 且未提供数据，组件渲染为 `"Thought process"` 空状态且不可展开。

```xml
@using AwA.Arc.Special.Ai

<ReasoningBlock Status="ReasoningStatus.Done"
                Elapsed="TimeSpan.FromSeconds(7)"
                AllowsStop="true"
                Steps="@_steps"
                OnCopied="@(text => LogCopied(text))" />
```

```csharp
// 流式接入模型推理输出：
var block = new ReasoningBlock
{
    Status = ReasoningStatus.Thinking,
    AllowsStop = true,
    OnStop = () =>
    {
        _cts.Cancel();
        block.Status = ReasoningStatus.Stopped;
    },
    OnRetry = () => RestartTurn(),
};

// 随 token 增量更新：
block.Reasoning = accumulatedThinking;

// 正式答案开始输出时切换状态：
block.Status = ReasoningStatus.Done;
```

### 结构

1. **头部行（`44 px`）**：整行作为单个切换按钮，包含 18 px 标志图标（默认为强调色 `Sparkles`，`Error` 时切换为危险色 `CircleAlert`）、微光/交叉淡化主标签（`"Thinking"`、`"Thought"`、`"Thought process"`、`"Stopped"`、`"Thinking interrupted"`）、等宽时长（`"for 7s"`、`"after 4s"`）、行内 `Stop` / `Retry` / 可选 `Replay` 胶囊按钮以及 16 px 弹簧旋转箭头。
2. **实时预览区（思考中且折叠时 `40 px`）**：固定两行底对齐容器，以 140 ms 块淡入与 0.24 秒无回弹换行上滑呈现最新推理片段。
3. **展开轨道主体**：16 px 宽的 1 px 垂直细线轨道配 7 px 空心圆点，承载加粗步骤标题、多段落正文字体，并在失败时于末尾内联展示 `ErrorText`。
4. **页脚（`Done` / `Stopped` 时 `32 px`）**：状态图标与文字（`"Done"` 或 `"Stopped"`），以及 1.9 秒停留的 Copy → Check 形变复制按钮。

### 已完成的轨道与页脚

展开后的已完成推理块展示垂直细线轨道（首尾圆点精确对齐行中心）、标题下的分段正文以及包含 Copy → Check 按钮的 32 px 页脚。

<Demo name="Settled multi-step rail & footer" />

### 已停止、错误与空状态

`ReasoningStatus.Stopped` 保留已流式输出的部分推理并显示 `"Stopped after 4s"` 与方形停止标记；`ReasoningStatus.Error` 切换为危险色警示图标、显示 `Retry` 按钮并在末尾内联展示错误原因（无页脚）；设置 `AutoPlay="false"` 且无数据时显示 `"Thought process"` 空状态。

<Demo name="Stopped, Error & Empty states" />

### 精简行内样式与本地化

使用 `Variant="ReasoningBlockVariant.Plain"` 可去掉外边框与左右内边距，使组件无缝嵌入助手消息气泡中；替换 `Labels`（`ReasoningBlockLabels`）即可本地化全部状态词、时间格式化函数（`Duration`、`After`）以及无障碍播报文案。

<Demo name="Plain inline variant & localization" />

### 模拟播放、自动折叠与设计 Token

原型演示可配置 `ReasoningBlockSimulation`（或留空数据并保持 `AutoPlay="true"`），以每 45 ms 三个词的速度流式播放并支持 `simulation.Restart()` 重播。开启 `AutoCollapse="true"` 后，思考完成经过 `AutoCollapseDelay`（默认 `450 ms`）会自动折叠已展开的抽屉。

`ReasoningBlock` 使用 `--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim` 与 `--arc-surface`，并支持 `Class` 与 `Rest`。

## 动效

所有头部文本切换、微光扫描、预览换行滑动、主体高度弹簧与 Copy → Check 形变均由单个 `UIClock` 循环驱动，零逐帧 DOM 重建：

| 变化 | 完整（Full） | 减弱（Reduced） | 关闭（Off） |
| --- | --- | --- | --- |
| `"Thinking"` 标签 | 每 1.8 秒扫过一次柔和微光 | 静止标签 | 静止标签 |
| 头部标签切换（`"Thinking"` → `"Thought"`） | 上升交叉淡化（100 ms 淡出 / 160 ms 淡入并上移 2 px） | 130 ms 交叉淡化 | 立即切换 |
| 两行预览出现与换行 | 0.26 秒高度弹簧 + 0.24 秒换行上滑 + 140 ms 分块淡入 | 立即切换 | 立即切换 |
| 展开步骤轨道 | 0.26 秒临界阻尼弹簧 + 逐步骤淡入 | 立即切换 | 立即切换 |
| 折叠箭头与复制形变 | 弹簧旋转与 1.9 秒 Copy → Check 形变 | 立即切换 | 立即切换 |

## 无障碍与键盘

- **展开切换按钮**：44 px 头部按钮暴露 `aria-expanded`，并完整朗读标签、耗时与操作提示（如 `"Thought for 7s, Show reasoning"`）。
- **非纯色状态区分**：`Stopped` 与 `Error` 状态均搭配专属图标（方形 / 警示圆圈）与文字说明（`"Stopped after 4s"`、`"Thinking interrupted"`）。
- **实时播报**：通过 `aria-live` 区域礼貌播报状态变化、`"Copied"` 确认与失败消息，避免打断当前阅读。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` | 依次经过 44 px 头部切换按钮、出现时的 `Stop` / `Retry` / `Replay` 按钮以及展开后页脚的复制按钮。 |
| `Enter` / `Space` | 在头部按钮上展开或收起推理轨道，或在功能按钮上触发 `Stop`、`Retry`、`Replay` 或 `Copy`。 |

## API 参考

`ReasoningBlock` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AllowsStop` | `bool` | `true` | 思考期间显示 `Stop` 胶囊按钮并在点击时触发 `OnStop`。 |
| `AutoCollapse` | `bool` | `false` | 为 `true` 时，思考完成后等待 `AutoCollapseDelay` 自动收起已展开的抽屉。 |
| `AutoCollapseDelay` | `TimeSpan` | `450 ms` | `AutoCollapse` 收起已稳定抽屉前的延迟时间。 |
| `AutoPlay` | `bool` | `true` | 当 `Status`、`Simulation`、`Steps`、`Reasoning` 与 `Elapsed` 均未设置时挂载后自动播放内置 4 步模拟；设为 `false` 显示空状态。 |
| `Elapsed` | `TimeSpan?` | `null` | 显式思考耗时；为 `null` 时思考期间实时计时并在结束后保留读数。 |
| `ElapsedSeconds` | `double?` | `null` | 以秒为单位的显式耗时（`Elapsed` 的向后兼容别名）。 |
| `ErrorText` | `string?` | `null` | `Status` 为 `Error` 时在推理末尾渲染的错误原因文本。 |
| `IsExpanded` | `bool` | `false` | 控制完整推理轨道主体是否处于展开状态。 |
| `Labels` | `ReasoningBlockLabels` | `Default` | 全部可见文案、时长格式化函数与屏幕阅读器标签配置表。 |
| `Mark` | `SvgDocument?` | `null` | 头部左侧 18 px 可选图标（默认使用 `Sparkles`）。 |
| `MarkColor` | `Color?` | `null` | 可选自定义图标颜色（默认使用主题 `Accent`，`Error` 时切换为 `Danger`）。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 实例级 `Full` / `Reduced` / `Off` 动效策略覆盖。 |
| `Reasoning` | `string?` | `null` | 不断增长的单个推理字符串；空行分隔段落，`**Heading**` 或 `## Heading` 开启新步骤。 |
| `ShowReplay` | `bool` | `false` | 推理稳定后是否在头部显示可选的 `Replay` 重播按钮。 |
| `Simulation` | `ReasoningBlockSimulation?` | `null` | 无自有数据时播放的确定性模拟（每 45 ms 输出 3 个词）。 |
| `Status` | `ReasoningStatus?` | `null` | 显式生命周期状态（`Idle`、`Thinking`、`Done`、`Stopped` 或 `Error`）。 |
| `Variant` | `ReasoningBlockVariant` | `Card` | 外观密度：`Card`（16 px 圆角卡片）、`Plain`（无边框贴合气泡）或 `Minimal`。 |
| `Steps` | `IReadOnlyList<ReasoningStep>?` | `null` | 渲染在 16 px 垂直细线轨道上的结构化思考步骤列表。 |
| `OnCopied` | `Action<string>?` | `null` | 用户从页脚复制纯文本推理内容时触发。 |
| `OnExpandedChanged` | `Action<bool>?` | `null` | 抽屉展开或收起时触发。 |
| `OnReady` | `Action<ReasoningBlock>?` | `null` | 组件挂载后回调，传入当前实例。 |
| `OnRetry` | `Action?` | `null` | 用户点击 `Retry` 或 `Replay` 时触发。 |
| `OnStop` | `Action?` | `null` | 用户在思考期间点击 `Stop` 时触发。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配特性集合。 |
| `ActiveSimulation` | `ReasoningBlockSimulation?` | `null` | 只读属性，返回当前驱动该块的模拟对象；使用自有数据或空状态时为 `null`。 |
| `DisplayedLabel` | `string` | `"Thought process"` | 只读属性，返回头部主词（`"Thinking"`、`"Thought"`、`"Thought process"`、`"Stopped"`、`"Thinking interrupted"` 或 `"Reasoning ready"`）。 |
| `DisplayedSeconds` | `long?` | `null` | 只读属性，返回头部显示的整秒数；未知耗时时为 `null`。 |
| `DisplayedStatus` | `ReasoningStatus` | `Done` | 只读属性，返回当前实际呈现的状态。 |
| `DisplayedTime` | `string` | `""` | 只读属性，返回主词后的时长短语；隐藏时为空字符串。 |
| `HasOwnData` | `bool` | `false` | 只读属性，指示是否显式传入了 `Steps`、`Reasoning`、`Status` 或 `Elapsed`。 |
| `IsSimulating` | `bool` | `false` | 只读属性，指示当前是否由模拟数据驱动播放。 |
| `ToggleAccessibleName` | `string` | `Derived` | 只读属性，返回头部切换按钮的无障碍名称。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整高度弹簧、微光扫描、分块淡入与上升交叉淡化。 |
| `Reduced` | `1` | 减弱动效：短时淡入淡出，禁用微光、高度弹簧与换行滑动。 |
| `Off` | `2` | 关闭动效：面板、标签与折叠箭头立即切换。 |

### `ReasoningBlockLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Thinking` | `string` | `—` | 模型思考期间显示的头部主标签。 |
| `Thought` | `string` | `—` | 思考完成且已知耗时时的头部主标签（`"Thought for 7s"`）。 |
| `ThoughtProcess` | `string` | `—` | 未知耗时或空状态下的头部主标签。 |
| `Stopped` | `string` | `—` | 用户主动停止后的头部主标签（`"Stopped after 4s"`）。 |
| `Interrupted` | `string` | `—` | 思考失败时的头部主标签。 |
| `Ready` | `string` | `—` | `Status` 显式设为 `Idle` 时的头部主标签。 |
| `Duration` | `Func<long, string>` | `—` | `Thinking`/`Thought` 后的时长格式化函数（`"for 7s"`、`"for 1m 5s"`）。 |
| `After` | `Func<long, string>` | `—` | `Stopped` 后的时长格式化函数（`"after 4s"`）。 |
| `Done` | `string` | `—` | 已完成块页脚中的状态文字。 |
| `StoppedStatus` | `string` | `—` | 已停止块页脚中的状态文字。 |
| `Stop` | `string` | `—` | 思考期间 `Stop` 按钮文案。 |
| `Retry` | `string` | `—` | 失败后 `Retry` 按钮文案。 |
| `Replay` | `string` | `—` | 完成后可选 `Replay` 按钮文案。 |
| `CopyReasoning` | `string` | `—` | 页脚复制按钮的无障碍名称。 |
| `Copied` | `string` | `—` | 复制成功后的屏幕阅读器播报。 |
| `CopyFailed` | `string` | `—` | 复制失败时的屏幕阅读器播报。 |
| `Show` | `string` | `—` | 折叠状态下头部按钮的无障碍操作提示后缀。 |
| `Hide` | `string` | `—` | 展开状态下头部按钮的无障碍操作提示后缀。 |
| `ErrorFallback` | `string` | `—` | `ErrorText` 为空时使用的兜底错误提示。 |

### `ReasoningBlockSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Reasoning` | `string?` | `—` | 按每 45 ms 三个词流式播放的推理脚本（支持空行分段与 `**Heading**` / `## Heading`）。 |
| `Status` | `ReasoningStatus` | `—` | 模拟脚本当前的播放状态。 |
| `Text` | `string` | `—` | 截至当前播放进度已流出的推理文本。 |
| `Elapsed` | `TimeSpan` | `—` | 模拟播放期间累计的思考耗时。 |
| `HasStarted` | `bool` | `—` | 模拟播放启动后为 `true`。 |
| `IsPlaying` | `bool` | `—` | 正在逐词流式输出期间为 `true`。 |

### `ReasoningBlockVariant` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Card` | `0` | 带边框与 16 px 圆角的标准表面卡片。 |
| `Minimal` | `1` | 低调着色的轻量化内联面板样式。 |
| `Plain` | `2` | 无边框、无左右内边距，直接贴合嵌入消息气泡中。 |

### `ReasoningStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 思考尚未开始前的就绪状态。 |
| `Thinking` | `1` | 思考中：标签微光、秒数计时且预览流式滚动。 |
| `Done` | `2` | 已完成：显示 `"Thought for 7s"`，支持展开完整轨道与复制页脚。 |
| `Error` | `3` | 失败：显示 `"Thinking interrupted"`、重试按钮与内联 `ErrorText`。 |
| `Stopped` | `4` | 用户中止：显示 `"Stopped after 4s"` 并保留已流出的推理内容。 |

### `ReasoningStep` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Heading` | `string?` | `—` | 轨道圆点旁以中等字重显示的简短步骤标题。 |
| `Text` | `string?` | `—` | 步骤正文内容（支持多段落换行文本）。 |
| `HasHeading` | `bool` | `—` | 当 `Heading` 非空时为 `true`。 |

## 相关组件

- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数与输出卡片。
- [Agent plan](/arc/agent-plan)：可交互勾选和执行的智能体步骤计划清单。
- [Agent status](/arc/agent-status)：紧凑的实时智能体运行状态胶囊。
- [Agent timeline](/arc/agent-timeline)：按时间顺序记录智能体步骤、耗时与 token 的追踪视图。
- [Text shimmer](/arc/text-shimmer)：适用于简单忙碌提示的轻量微光状态文字。

## 源码

- `src/AwA.Arc.Special.Ai.Agents/Ai/ReasoningBlock.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
