---
title: "Agent loop"
summary: "智能体收集上下文、调用工具并验证结果，沿循环反复推进直至任务完成。"
---

<Demo name="AgentLoop" />

## 何时使用

`AgentLoop` 演示具备工具调用能力的 AI 智能体如何运作：它先收集上下文，再通过工具执行操作，随后检查结果，并在验证未通过时再次进入下一轮循环。一个带渐变彗星尾迹的亮点沿环形轨道顺时针经过模型周围的三个站点；上下文块在环旁堆叠，工具调用从环中落入行动泳道并给出结果，检查则决定通过还是继续重试。它是根据你传入的迭代数据播放的讲解插图，并非真实服务的实时遥测日志，也不会发起外部请求。

- **智能体产品页与功能文档**：直观展示助手为何需要多轮迭代来排查失败构建或分拣工单，而非一次性盲目作答。
- **讲解失败与重试机制**：在同一循环中组合失败的工具调用（`AgentLoopCallStatus.Error`）与范围更小的重试调用，或以失败的检查配重试说明，解释智能体如何根据错误反馈自我修正。
- **内部智能体平台引导**：放在工具开发文档旁，帮助工程师理解上下文块、工具结果和验证检查如何回流到下一轮模型推理。
- **落地页与技术演讲**：开箱即用的自包含插图，进入视野自动播放，基于 `DrawingSurface` 以 60fps 流畅绘制，并在结束时停在清晰的摘要画面。
- **已完成运行的静态回顾**：在减弱动效下或调用 `JumpToEnd()` 后，卡片直接呈现完整上下文堆栈、最终工具卡片与结束摘要。

## 何时不用

- **流式展示真实智能体的实时步骤**：请使用 [Chat thread](/arc/chat-thread) 或 [Timeline](/arc/timeline) 展示真实消息与工具输出；`AgentLoop` 仅按 `Iterations` 构建固定时间线。
- **对话记录中的单次工具调用**：直接在聊天或日志行内展示即可，环形循环至少需要两轮以上迭代才具有演示价值。
- **在多条候选思路间搜索与剪枝**：请使用 [Reasoning tree](/arc/reasoning-tree)，它专门用于对分支思路打分、剪枝并绘出最优路径。
- **监控真实的上下文窗口用量**：这里的 token 总数仅汇总演示故事中的上下文块；真实配额与上下文占用请使用 [Context window](/arc/context-window) 或 [Usage meter](/arc/usage-meter)。
- **报告生产任务实时状态**：请使用 [Alert](/arc/alert)、[Badge](/arc/badge) 或 [Table](/arc/table)。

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

未设置 `Iterations` 时，`AgentLoop` 会播放内置的三轮分拣示例（`AgentLoopDefaults`），由 `Nimbus Pro 3` 驱动并在 `Done` 状态收尾。

```xml
@using AwA.Arc.Special

<AgentLoop Title="Nightly build triage"
           Task="Find out why the nightly export dropped rows."
           Summary="Narrowed the query window and verified all 4,200 rows exported." />
```

在 C# 中传入自定义 `Iterations`、`Model` 与回调，即可构建专属场景或接入外部播放控件：

```csharp
using AwA.Arc;
using AwA.Arc.Special;

var loop = new AgentLoop
{
    Title = "Build fix",
    Task = "Fix the failing nightly build and tell #builds.",
    Summary = "The build cache key had changed. Clearing it fixed the build.",
    Model = new AgentLoopModel("Quill 2 Mini", ArcIcons.Sparkles),
    Iterations =
    [
        new AgentLoopIteration(
            new AgentLoopContext("Build log", "Stage 3 of 7 failed", 2900, ArcIcons.Terminal),
            [new AgentLoopCall("CI", "Read pipeline run", "Cache key changed", AgentLoopCallStatus.Ok, ArcIcons.GitBranch)],
            new AgentLoopCheck(false, "Fix not applied yet")),
        new AgentLoopIteration(
            new AgentLoopContext("Pipeline file", "build.yml, 62 lines", 1700, ArcIcons.FileCode),
            [
                new AgentLoopCall("CI", "Clear cache and rerun", "Build passed in 4m 05s", AgentLoopCallStatus.Ok, ArcIcons.GitBranch),
                new AgentLoopCall("Chat", "Post update", "Posted in #builds", AgentLoopCallStatus.Ok, ArcIcons.MessageCircle),
            ],
            new AgentLoopCheck(true, "Build green, team told")),
    ],
    OnStationChanged = (index, station) => Console.WriteLine($"Loop {index + 1}: {station}"),
    OnFinished = phase => Console.WriteLine($"Ended in {phase}"),
};
```

### 结构

1. **标题栏**：左侧显示 `Title`（默认 `"Agent loop"`），右侧显示带图标的阶段状态（`Ready`、`Running`、`Paused`、`Done` 或 `Stopped`）。下方预留两行说明文字：就绪或运行中显示 `Task`，结束后切换为 `Summary`。
2. **环形轨道与方向箭头**：1.5px 轨道上分布三个顺时针小箭头（最大半径 94px，在窄列下自动缩小以保证下方站点标签不截断）。
3. **三个站点**：顶部 12 点钟方向为 `Gather`（收集上下文），右下为 `Act`（采取行动），左下为 `Verify`（验证）。空闲站点呈弱化色，当前站点以 `--arc-accent` 填充并带外环，已访问站点保留强调色描边。
4. **光点与彗星拖尾**：高亮光点在站点间顺时针缓动，拖动一条渐变拖尾；拖尾在行程中段最长，到达站点时消散。
5. **环心区域**：显示 `Model` 的图标与名称（`HideModel` 为 `true` 时隐藏），下方显示状态文字（`Ready`、当前轮次计数或结束语如 `"Done in 3 loops"`）。
6. **连线与泳道**：`Act` 与 `Verify` 下方引出短连线，连接显示工具调用与验证检查的标签块；首个标签块落地前以虚线占位。
7. **上下文堆栈**：顶部显示累计 token 总数（1,000 以下为整数，以上格式化为一位小数加 `K`），并为每轮迭代预留固定槽位，避免播放期间卡片高度跳动。
8. **页脚控件**：左侧为播放/暂停、单步前进和重新开始按钮，右侧为 `0.5×` / `1×` / `2×` 速度分段开关（`AreControlsVisible` 为 `false` 时隐藏整行）。

### 时序与运行中止

在 `Speed = 1` 下，从 `Ready` 停留 `0.22s` 后开始首轮。每轮在 `Gather` 停留 `0.85s`，耗时 `0.7s` 移动至 `Act`，首条工具调用占用 `1.35s`（同轮每增加一条调用增加 `1.15s`，每轮最多展示 3 条），耗时 `0.5s` 前往 `Verify`，在 `Verify` 停留 `0.95s`，最后 `0.7s` 返回 `Gather`。工具调用在到达 `0.1s` 后落下，先显示 `0.75s` 的 `"Calling"` 状态再揭晓结果（若 `Status = AgentLoopCallStatus.Error` 则显示错误叉号）。

当最后一轮迭代的 `Verify` 检查为 `Passed = false` 时，运行进入 `AgentLoopPhase.Stopped`：环形轨道保持中性色而不闭合成强调色，环心与说明文字会概括已执行的轮次及中止原因。

### 播放控制与外部驱动

通过 `OnReady` 获取组件实例后，可在代码中调用 `Play()`、`Pause()`、`StepForward()`、`Restart()`、`SetSpeed(double)` 与 `JumpToEnd()`。`StepForward()` 会以至少 `2.5×` 的速度推进到下一个关键节拍（新加入的上下文块、每条工具结果、每次验证检查或结束状态）并暂停。将 `IsLooping` 设为 `true` 可在结束 4 秒后自动重播。

### 组合属性与设计令牌

所有 AwA.Arc 控件均支持标准的 AwAUI 组合挂钩：`Class` 合并根节点工具类，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。

组件引用的设计令牌包括：`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`。

## 响应式行为

`AgentLoop` 按卡片自身容器宽度（默认上限 `744px`，或通过 `Width` 固定）而非窗口宽度自适应布局：

- **宽布局（`≥ 640px`，`WideBreakpoint`）**：上下文堆栈以 `264px` 宽度并排显示在环形图右侧，环下保留两条独立泳道。
- **双栏堆叠（`460px–639px`，`TwoColumnBreakpoint`）**：上下文堆栈移至环形图下方，每行两列排布。
- **单栏堆叠（`< 460px`）**：上下文块按单列纵向堆叠。
- **紧凑环形区（`< 400px` / `< 360px` / `< 270px`）**：低于 `400px`（`SpeedLabelBreakpoint`）隐藏 `"Speed"` 文字标签；低于 `360px`（`CompactBreakpoint`）站点标签隐藏图标并将两条泳道合并为一条，仅展示最新工具调用或检查；低于 `270px`（`LowStationsBreakpoint`）下方两站点角度调整至 `140°` 与 `220°`，卡片内边距由 `24px` 收紧为 `16px`。

## 动效

- 基于 AwAUI 的 `UIClock` 驱动时间线，并在单一 `DrawingSurface` 上完成逐帧绘制，零 DOM 重建。
- 遵循 `ArcThemeManager.MotionLevel`（可通过 `MotionLevelOverride` 按实例覆盖）：**Full** 播放光点彗星拖尾、弹簧下落标签块、计数动画与 `760ms` 顺时针闭环；**Reduced** 与 **Off** 打开即停在已完成状态，重播或单步时直接原地切换站点，不绘制拖尾与下落弹簧。

## 无障碍与键盘

- 阶段状态（`Ready`、`Running`、`Paused`、`Done`、`Stopped`）、工具调用结果（`Ok` 对勾与 `Error` 叉号）及验证结论均同时配有图标与文本，不依赖单一颜色传达信息。
- 礼貌型实时区域（polite live region）仅在用户单步或暂停时播报当前节拍与最终摘要，自动播放期间保持静默。
- 若将卡片置于无标题的自定义区域中，可通过 `Rest` 传入描述性的 `aria-label`。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在播放/暂停、单步前进、重新开始和速度分段控件之间移动焦点 |
| `Enter` / `Space` | 激活当前聚焦的控制按钮 |
| `ArrowLeft` / `ArrowRight` | 在速度控件上循环切换 `0.5×`、`1×` 与 `2×` |
| `Home` / `End` | 在速度控件上直接跳至 `0.5×` 或 `2×` |

## API 参考

`AgentLoop` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AreControlsVisible` | `bool` | `true` | 是否显示页脚的播放与速度控制栏。 |
| `AutoPlay` | `bool` | `true` | 在 Full 动效下挂载后是否自动开始播放。 |
| `HideModel` | `bool` | `false` | 为 `true` 时隐藏环心处的模型图标与名称。 |
| `IsLooping` | `bool` | `false` | 结束后等待 4 秒是否自动重新开始循环播放。 |
| `Labels` | `AgentLoopLabels` | `AgentLoopLabels` | 站点名称、阶段文本、占位符与摘要文案的本地化集合。 |
| `Model` | `AgentLoopModel?` | `null` | 结构化模型描述（名称、SVG 图标与可选着色），设置后覆盖 `ModelName`。 |
| `ModelName` | `string` | `"Nimbus Pro 3"` | 未设置 `Model` 时在环心显示的模型名称。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 按实例覆盖主题动效等级（例如设为 `ArcMotionLevel.Reduced`）。 |
| `PlaybackLabels` | `AgentLoopPlaybackLabels` | `AgentLoopPlaybackLabels` | 播放、暂停、重播、单步与重启按钮的文本和无障碍标签。 |
| `Speed` | `double` | `1` | 故事时钟倍率（`0` 到 `4`）。 |
| `Summary` | `string?` | `null` | 运行结束后的摘要文案；为 `null` 时显示示例或自动生成的完成/中止摘要。 |
| `Task` | `string?` | `null` | 就绪、运行或暂停时显示的顶部任务说明；为 `null` 时使用内置示例任务。 |
| `Title` | `string` | `"Agent loop"` | 卡片标题栏文本。 |
| `Width` | `float?` | `null` | 可选的固定卡片像素宽度（如 `340` 用于演示窄布局）；默认自适应最大 `744px`。 |
| `Iterations` | `IReadOnlyList<AgentLoopIteration>?` | `null` | 自定义循环迭代列表；`null` 播放内置 3 轮示例，空列表显示静止空卡片。 |
| `OnFinished` | `Action<AgentLoopPhase>?` | `null` | 运行到达结束状态（`Done` 或 `Stopped`）时触发。 |
| `OnPlayingChanged` | `Action<bool>?` | `null` | `IsPlaying` 状态变化时触发。 |
| `OnReady` | `Action<AgentLoop>?` | `null` | 组件挂载完成时触发并传出当前实例，便于命令式控制播放。 |
| `OnStationChanged` | `Action<int, AgentLoopStation>?` | `null` | 光点抵达站点时触发，参数为 `(从零开始的轮次索引, 站点)`。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |
| `ActiveStation` | `AgentLoopStation?` | `—` | 只读属性，当前光点所处的站点。 |
| `CanStep` | `bool` | `—` | 只读属性，指示当前是否可通过 `StepForward()` 单步推进。 |
| `CurrentLoop` | `int` | `—` | 只读属性，当前循环轮次索引。 |
| `HoveredStation` | `AgentLoopStation?` | `—` | 只读属性，当前指针悬停的站点。 |
| `IsFinished` | `bool` | `—` | 只读属性，运行是否已进入 `Done` 或 `Stopped`。 |
| `IsPlaying` | `bool` | `—` | 只读属性，当前是否正在播放。 |
| `IsStepping` | `bool` | `—` | 只读属性，是否正在执行单步节拍播放。 |
| `Phase` | `AgentLoopPhase` | `—` | 只读属性，当前生命周期阶段（`Ready`、`Running`、`Paused`、`Done` 或 `Stopped`）。 |
| `StoryTime` | `double` | `—` | 只读属性，当前故事时钟秒数。 |
| `TotalTokens` | `long` | `—` | 只读属性，目前已收集上下文的累计 token 数。 |

## 配套类型

### `AgentLoopCall` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Tool` | `string` | `—` | 所调用工具的简短名称（如 `"CI"`、`"Warehouse"`）。 |
| `Action` | `string` | `—` | 调用期间显示的简短动作描述。 |
| `Result` | `string` | `—` | 调用完成后的结果摘要或失败原因。 |
| `Status` | `AgentLoopCallStatus` | `Ok` | 调用结果状态（`Pending`、`Ok` 或 `Error`）。 |
| `Mark` | `SvgDocument?` | `null` | 可选的 24×24 SVG 图标，显示在工具卡片左侧。 |

### `AgentLoopCallStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Pending` | `0` | 调用进行中，显示旋转加载指示。 |
| `Ok` | `1` | 调用成功，显示对勾标记。 |
| `Success` | `1` | `Ok` 的兼容别名。 |
| `Error` | `2` | 调用失败，显示叉号并以 `Result` 作为错误原因。 |

### `AgentLoopCheck` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Passed` | `bool` | `—` | 验证是否通过；为 `false` 时触发下一轮循环或在末轮进入 `Stopped`。 |
| `Note` | `string` | `—` | 显示在 Verify 泳道卡片上的简短说明。 |

### `AgentLoopContext` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 上下文块的简短标题（建议 1–3 个词）。 |
| `Detail` | `string?` | `—` | 显示在标题下方的单行详情说明。 |
| `Tokens` | `int` | `—` | 该上下文块计入堆栈总量的 token 数。 |
| `Mark` | `SvgDocument?` | `null` | 可选的 24×24 SVG 图标。 |

### `AgentLoopIteration` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ContextTitle` | `string` | `—` | 本轮开头收集的上下文块标题。 |
| `ContextDetail` | `string` | `—` | 上下文块的详情文本。 |
| `Tokens` | `int` | `—` | 本轮上下文块贡献的 token 数。 |
| `Calls` | `IReadOnlyList<AgentLoopCall>` | `—` | 在 Act 站点执行的一至三条工具调用。 |
| `CheckPassed` | `bool` | `—` | Verify 站点检查是否通过。 |
| `CheckNote` | `string` | `—` | 显示在 Verify 卡片中的检查说明。 |
| `ContextMark` | `SvgDocument?` | `null` | 可选的上下文块 24×24 SVG 图标。 |
| `Gather` | `AgentLoopContext` | `—` | 结构化的 `AgentLoopContext` 视图。 |
| `Verify` | `AgentLoopCheck` | `—` | 结构化的 `AgentLoopCheck` 视图。 |

### `AgentLoopLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Gather` | `string` | `"Gather context"` | 12 点钟方向站点标签。 |
| `Act` | `string` | `"Take action"` | 右下角站点标签。 |
| `Verify` | `string` | `"Verify"` | 左下角站点标签。 |
| `Ready` | `string` | `"Ready"` | 首个节拍开始前的状态文案。 |
| `Running` | `string` | `"Running"` | 自动播放或单步期间的状态文案。 |
| `Paused` | `string` | `"Paused"` | 暂停时的状态文案。 |
| `Done` | `string` | `"Done"` | 末轮检查通过时的状态文案。 |
| `Stopped` | `string` | `"Stopped"` | 末轮检查失败时的状态文案。 |
| `LoopCounter` | `Func<int, string>` | `—` | 环心实时轮次计数格式化函数。 |
| `DoneIn` | `Func<int, string>` | `—` | 环心完整结束语格式化函数。 |
| `DoneInShort` | `Func<int, string>` | `—` | 窄环布局下使用的简短结束语格式化函数。 |
| `StoppedAfter` | `Func<int, string>` | `—` | 环心完整中止语格式化函数。 |
| `StoppedAfterShort` | `Func<int, string>` | `—` | 窄环布局下使用的简短中止语格式化函数。 |
| `ChecksPlaceholder` | `string` | `—` | Verify 泳道在首条检查出现前的占位文字。 |
| `CallsPlaceholder` | `string` | `—` | Act 泳道在首条调用出现前的占位文字。 |
| `LanePlaceholder` | `string` | `—` | 紧凑模式下合并泳道的占位文字。 |
| `Context` | `string` | `"Context"` | 上下文堆栈区域的标题。 |
| `Tokens` | `Func<string, string>` | `—` | 将 token 数量与单位拼接为无障碍朗读文本的函数。 |
| `TokensUnit` | `string` | `"tokens"` | 无障碍朗读中跟在 token 数量后的单位文本。 |
| `ContextPlaceholder` | `string` | `—` | 尚未填充的上下文槽位占位文字。 |

### `AgentLoopModel` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 显示在环中心的模型名称。 |
| `Mark` | `SvgDocument?` | `null` | 显示在模型名称上方的 24×24 SVG 图标。 |
| `MarkColor` | `Color?` | `null` | 可选的 `Mark` 着色覆盖值。 |

### `AgentLoopPhase` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Ready` | `0` | 尚未开始播放或 `Iterations` 为空时的静止阶段。 |
| `Running` | `1` | 正在自动播放或单步执行。 |
| `Paused` | `2` | 暂停在两个节拍之间。 |
| `Done` | `3` | 最后一次检查通过，环形轨道闭合着色并显示结束摘要。 |
| `Stopped` | `4` | 最后一次检查失败，轨道保持中性色并显示中止摘要。 |

### `AgentLoopPlaybackLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Play` | `string` | `"Play"` | 播放按钮文本与提示。 |
| `Pause` | `string` | `"Pause"` | 暂停按钮文本与提示。 |
| `Replay` | `string` | `"Play again"` | 运行结束后播放按钮的重播文案。 |
| `Step` | `string` | `"Next step"` | 单步前进按钮文本与提示。 |
| `Restart` | `string` | `"Restart"` | 重新开始按钮文本与提示。 |

### `AgentLoopStation` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Gather` | `0` | 收集上下文：向堆栈加入一个上下文块（12 点钟方向）。 |
| `GatherContext` | `0` | `Gather` 的向后兼容别名。 |
| `Act` | `1` | 采取行动：一至三条工具调用落入行动泳道并解析（右下角）。 |
| `TakeAction` | `1` | `Act` 的向后兼容别名。 |
| `Verify` | `2` | 验证：检查通过或触发下一轮循环（左下角）。 |

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整动效：包含弹簧动画、光点拖尾与闭环过渡。 |
| `Reduced` | `1` | 减弱动效：打开即呈完成态，站点切换原地生效无拖尾。 |
| `Off` | `2` | 关闭动效：所有状态变化立即生效，不播放任何过渡。 |

## 相关组件

- [Reasoning tree](/arc/reasoning-tree)：对树状候选思路打分、剪枝并高亮获胜路径的思维树插图。
- [Prompt cache](/arc/prompt-cache)：展示共享前缀缓存命中与首字延迟收益的交互图解。
- [Speculative decoding](/arc/speculative-decoding)：草稿模型与目标模型并行验证的推测解码图解。
- [Mixture of experts](/arc/mixture-of-experts)：稀疏混合专家路由与负载均衡图解。
- [Chat thread](/arc/chat-thread)：逐条渲染真实智能体消息与工具调用的对话流组件。
- [Timeline](/arc/timeline)：按时间顺序展示已完成真实步骤与耗时记录的时间线组件。

## 源码

- `src/AwA.Arc.Special.Visuals/Illustrations/AgentLoop.cs`
- NuGet 包：`AwAUI.Arc.Special`
