---
title: "Agent status"
summary: "紧凑型可展开智能体实时状态胶囊：24 px 旋转进度光球、滚动微光活动标签、行内 Approve/Deny 与 Retry 操作，以及带分段进度条的浮动面板。"
---

<Demo name="Live expandable agent status pill" />

## 何时使用

`AgentStatus` 用最克制的占位回答"智能体是否仍在工作、此刻正在做什么"。它是一枚适合放在页眉、标题栏或输入框上方的 40 px 胶囊：左侧 24 px 光球在运行中围绕智能体图标旋转，中间显示带图标的当前活动与实时计数（如 `"8 of 12"`），右侧展示等宽数字耗时计时器。点击胶囊即可就地展开浮动详情面板，查看最近步骤、3 px 分段进度条以及 `Pause`、`Resume`、`Stop`、`Approve`、`Deny`、`Retry` 和 `Open run` 等操作，且不会推挤下方任何页面布局。

- **页眉或工具栏实时状态指示**：一目了然地呈现后台任务进度与耗时，无需用长日志占满界面。
- **行内人工审批关卡**：当智能体需要确认命令、发布或外发操作时，`NeedsInput`（`WaitingApproval`）会在胶囊内直接呈现 `Deny` 与 `Approve`。
- **就地失败恢复**：`Failed` 状态会将光球圆环闭合为红色叉号，展示错误摘要并提供行内 `Retry` 按钮。
- **多智能体并行界面**：不同页眉槽位可各自放置独立胶囊；处于空闲状态的胶囊不占用任何动画帧。

## 何时不用

- **完整工具调用入参与输出日志**：用户需要逐条审查工具调用参数与返回值时，请使用 [Chat thread](/arc/chat-thread) 中的 [Tool call](/arc/tool-call)；`AgentStatus` 面板仅保留最近 `MaxSteps`（默认 5）条步骤。
- **运行前由用户编辑确认的计划**：需要增删、改名或重排步骤后再执行时，请使用 [Agent plan](/arc/agent-plan)。
- **跨多个子智能体的时间轴对比**：需要沿共享时间轴查看并行工作与交接链路时，请使用 [Agent timeline](/arc/agent-timeline)。
- **仅需一行闪烁加载文案**：不需要计时器与控制按钮时，请使用 [Text shimmer](/arc/text-shimmer)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiAgentsControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

在 `.awaui` 标记中配置 `<AgentStatus>` 的名称、允许的操作集合以及面板对齐方式：

```xml
@using AwA.Arc.Special.Ai

<AgentStatus
    AgentName="Coding agent"
    ModelName="claude-sonnet"
    Status="AgentStatusRunState.Working"
    Actions="AgentStatusActions.All"
    PanelAlignment="AgentStatusPanelAlignment.Center" />
```

在 C# 中由宿主事件流驱动 `Status`、`CurrentActivity`、`Steps` 与 `StartedAt`，并响应各动作回调（`OnApprove`、`OnDeny`、`OnPause`、`OnResume`、`OnStop`、`OnRetry`、`OnOpenRun`）：

```csharp
var status = new AgentStatus
{
    Agent = new AgentStatusModel("Coding agent", ArcIcons.Sparkles),
    Status = AgentStatusRunState.Working,
    CurrentActivity = new AgentStatusActivity("Checking specs", ArcIcons.Search, ProgressValue: 8, ProgressTotal: 12),
    StartedAt = run.StartedAt,
    Steps =
    [
        new AgentStatusStep("scan", "Scanned 9 modules", AgentStatusStepState.Done, Icon: ArcIcons.Search)
        {
            Duration = TimeSpan.FromMilliseconds(1917),
        },
        new AgentStatusStep("check", "Checking specs", AgentStatusStepState.Active, Icon: ArcIcons.Search)
        {
            StartedAt = DateTimeOffset.UtcNow,
        },
    ],
    OnPause = () => agent.Pause(run.Id),
    OnApprove = () => agent.Approve(run.Id),
    OnRetry = () => agent.Retry(run.Id),
};
```

未提供宿主 `Status`、`CurrentActivity`、`Steps` 与 `StartedAt` 时，可传入 `AgentRunSimulation`（例如 `AgentRunSimulation.CreateCoding()` 或 `CreateResearch()`）在挂载后自动回放预设脚本。

### 结构

1. **24 px 实时光球**：在 1.5 px 圆环中央绘制 12 px 智能体图标——`Idle`/`Stopped` 无圆环，`Working` 为 86.4° 旋转弧，`NeedsInput` 切换为脉冲 Accent 圆点，`Done`/`Failed` 闭合圆环并绘制对勾或叉号。
2. **滚动活动标签**：16 px 图标配合单行 14 px 文本，运行中带有 2.4 秒微光扫过；新活动从下方 12 px 滚入，计数（`"8 of 12"`）原地刷新数字，超出宽度的右侧边缘在 24 px 内柔和淡出。
3. **等宽数字计时器**：以 `"2:20"` 格式展示累计活跃时长，自动剔除暂停与失败停滞时间。
4. **行内操作按钮**：`NeedsInput` 时显示 `Deny`/`Approve`，`Failed` 时显示 `Retry`，保持 30 px 高度嵌于胶囊内部。
5. **浮动展开面板**：从胶囊处平滑展开（`PanelAlignment` 支持 `Start`、`Center`、`End`，最小宽 384 px），包含页眉计数（`"Step 3 of 6"`）、3 px 分段进度条、最近 `MaxSteps` 条可换行步骤与页脚按钮（`Pause`/`Resume`、`Stop`、`Approve`/`Deny`、`Retry`、`Open run`）。

### 全部七种生命周期状态

<Demo name="All seven lifecycle states" />

七种生命周期状态均通过圆环几何形状、状态图标与明确文案共同表达，不依赖单一颜色传达语义：

| 状态 | 光球与图标 | 胶囊标签 | 计时器 | 可用操作 |
| --- | --- | --- | --- | --- |
| `Idle` | 仅显示图标，无圆环 | 次要文字色 `"Ready"` | 隐藏 | 面板内 `OpenRun` |
| `Working`（`Running`） | 轨道配 86.4° 短弧以 400°/s 旋转 | 闪烁活动文案 + 图标 | 计时中 | 面板内 `Pause`、`Stop`、`OpenRun` |
| `NeedsInput`（`WaitingApproval`） | 强调色圆点伴随 900 ms 脉冲 | 主文字色请求描述 | 继续计时 | 行内与面板内 `Deny`、`Approve` |
| `Paused` | 圆弧冻结变灰，图标变暗 | 暂停图标 + `"Paused"` | 冻结 | 面板内 `Resume`、`Stop`、`OpenRun` |
| `Done`（`Completed`） | 成功色闭合圆环 + 描边对勾 | `"Done in … · {Outcome}"` | 隐藏 | 面板内 `OpenRun` |
| `Failed` | 危险色闭合圆环 + 描边叉号 | 错误原因文本 | 隐藏 | 行内与面板内 `Retry` |
| `Stopped` | 无圆环，显示小方块 | `"Stopped after …"` | 隐藏 | 面板内 `OpenRun` |

运行结束（`Done` 或 `Stopped`）后，胶囊会在 `SettleAfter`（默认 4 秒；设为 `null` 则一直保留结果）后自动回落为 `"Ready"` 并触发 `OnSettled`。

### 展开面板与分段进度条

<Demo name="Expanded panel & segmented progress" />

点击胶囊、设置 `DefaultExpanded = true`、绑定 `IsExpanded`，或在代码中调用 `Expand()`、`Collapse()` 与 `Toggle()` 均可打开浮动面板。`Steps` 中的每一步（包含 `Pending` 步骤）都对应进度条中的一个 3 px 分段，每段以 480 ms 从左向右平滑填满；列表则平滑上滑，始终展示最新的 `MaxSteps` 条非待定步骤。

通过 `Actions`（`AgentStatusActions` 位掩码）可只开放宿主真正支持的操作（例如 `AgentStatusActions.Approve | AgentStatusActions.Deny | AgentStatusActions.OpenRun`）。

### 紧凑模式 (< 400 px 容器)

<Demo name="Compact mode (< 400 px container)" />

当容器宽度小于 400 px 时，行内 `Approve`、`Deny` 与 `Retry` 按钮自动折叠为带无障碍标签的 30 px 纯图标胶囊，计时器退让以保证请求文案清晰可读，面板内 `Open run` 同步转为 36 px 图标按钮，全程零 DOM 重建。

### 组合与外壳属性

`AgentStatus` 支持 AwAUI 标准组合钩子：`Class` 将工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **光球与圆环物理**：工作中 86.4° 弧线以 400°/s 旋转并在 `Paused` 时原位冻结；`NeedsInput` 弹出 Accent 圆点并触发单次 900 ms 脉冲；`Done` 与 `Failed` 用 440 ms 闭合圆环并随后描边绘制对勾或叉号。
- **滚动标签与弹簧面板**：新活动文案从下方 180 ms 滚入、旧文案 140 ms 向上滚出；浮动面板从胶囊占位处以无回弹弹簧同时展开宽高（圆角从 20 过渡到 22 px，内容延迟 200 ms 淡入）。
- **分段进度与步骤滑入**：进度段以 480 ms 补间填充，新增步骤以弹簧上移并淡入。
- **主题与调度器规范**：遵守 `ArcThemeManager.MotionLevel`（`Full`、`Reduced`、`Off`）及 `MotionLevelOverride`，支持传入 `IAgentStatusScheduler`（如 `AgentStatusManualScheduler`）配合 `UIClock` 实现确定性测试。

## 无障碍与键盘

- **展开触发与进度语义**：胶囊按钮暴露 `aria-expanded`，展开面板提供带区域名称与 `aria-valuemin`/`aria-valuemax`/`aria-valuenow`/`aria-valuetext` 值的进度条；紧凑模式下的纯图标按钮仍保留完整 `aria-label`。
- **礼貌型实时播报**：活动切换、最终结果与 `Notice` 均通过 `aria-live="polite"` 播报，同时过滤高频计数与计时跳动，避免读屏器被刷屏。
- **焦点连续性**：页脚切换角色的同一按钮（如 `Pause` → `Resume`、`Approve` → `Pause`）原地保留焦点；收起面板时焦点安全返回到胶囊。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在状态胶囊、行内操作按钮（`Deny`、`Approve`、`Retry`）及展开面板页脚操作间移动焦点。 |
| `Enter` / `Space` | 胶囊获焦时展开或收起面板；操作按钮获焦时触发对应操作。 |
| `Escape` | 在展开面板内部任意位置按下时关闭面板，并将焦点归还至胶囊。 |

## API 参考

`AgentStatus` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Actions` | `AgentStatusActions` | `All` | 控制允许显示哪些操作按钮的位掩码（`Pause`、`Resume`、`Stop`、`Approve`、`Deny`、`Retry`、`OpenRun`）。 |
| `Activity` | `string?` | `null` | 兼容用活动标题字符串；需要图标和实时计数时请使用 `CurrentActivity`。 |
| `Agent` | `AgentStatusModel?` | `null` | 智能体身份（名称、可选 24×24 SVG `Mark`、可选 `MarkColor`）。 |
| `AgentName` | `string` | `"Agent"` | 兼容用智能体名称简写；自定义图标和色彩请优先使用 `Agent`。 |
| `CurrentActivity` | `AgentStatusActivity?` | `null` | 结构化当前活动（标签、可选 24×24 图标、可选 `ProgressValue`/`ProgressTotal`）。 |
| `DefaultExpanded` | `bool` | `false` | 初次挂载时面板是否默认展开。 |
| `EndedAt` | `DateTimeOffset?` | `null` | 运行结束时间戳；未设置时取观察到 `Completed` 或 `Stopped` 的时刻。 |
| `IsExpanded` | `bool?` | `null` | 受控展开状态；留空则由内置状态与 `Expand()`/`Collapse()`/`Toggle()` 管理。 |
| `Labels` | `AgentStatusLabels` | `Default` | 状态文案、按钮文本、计数格式与播报语句的完整本地化配置表。 |
| `MaxSteps` | `int` | `5` | 面板最多显示的最近非待定步骤条数（最小为 1）。 |
| `ModelName` | `string` | `"claude-sonnet"` | 显示在面板页眉元信息中的模型名称。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | 单实例动效级别覆盖（`Full` / `Reduced` / `Off`）。 |
| `Notice` | `string?` | `null` | 每次更新时附加到状态实时区域播报一次的提示文本。 |
| `PanelAlignment` | `AgentStatusPanelAlignment` | `Center` | 展开面板相对胶囊的水平对齐基准（`Start`、`Center`、`End`）。 |
| `Scheduler` | `IAgentStatusScheduler?` | `null` | 可选调度器，便于单元测试传入 `AgentStatusManualScheduler`；实时界面使用 `UIClock`。 |
| `SettleAfter` | `TimeSpan?` | `4 s` | `Done`/`Stopped` 后回落到 `Ready` 的等待时长；设为 `null` 则一直保留结果。 |
| `Simulation` | `AgentRunSimulation?` | `null` | 可选脚本模拟（`CreateCoding`、`CreateResearch`），无宿主数据时驱动胶囊。 |
| `StartedAt` | `DateTimeOffset?` | `null` | 实时计时器起点时间戳（自动扣除暂停和失败时段）。 |
| `Status` | `AgentStatusRunState?` | `null` | 受控运行状态（`Idle`、`Working`、`Paused`、`NeedsInput`、`Done`、`Failed`、`Stopped`）。 |
| `Steps` | `IReadOnlyList<AgentStatusStep>?` | `null` | 全部有序步骤列表（含 `Pending` 以供分段进度条计算总数）。 |
| `OnAction` | `Action<AgentStatusActionEvent>?` | `null` | 任意操作按钮被触发时的统一回调。 |
| `OnApprove` | `Action?` | `null` | 点击 `Approve` 时触发。 |
| `OnDeny` | `Action?` | `null` | 点击 `Deny` 时触发。 |
| `OnExpandedChanged` | `Action<bool>?` | `null` | 面板展开或收起时触发。 |
| `OnOpenRun` | `Action?` | `null` | 点击 `Open run` 时触发。 |
| `OnPause` | `Action?` | `null` | 点击 `Pause` 时触发。 |
| `OnReady` | `Action<AgentStatus>?` | `null` | 组件挂载完成后触发一次，传入实例引用。 |
| `OnResume` | `Action?` | `null` | 点击 `Resume` 时触发。 |
| `OnRetry` | `Action?` | `null` | 点击 `Retry` 时触发。 |
| `OnSettled` | `Action?` | `null` | 结束运行在 `SettleAfter` 后回落到 `Idle` 时触发。 |
| `OnStatusChanged` | `Action<AgentStatusRunState>?` | `null` | 有效运行状态发生变化时触发。 |
| `OnStop` | `Action?` | `null` | 点击 `Stop` 时触发。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |

## 配套类型

### `AgentRunScenario` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 简短场景标识符（如 `"coding"`）。 |
| `Agent` | `AgentStatusModel` | `—` | 展示在胶囊与面板中的模拟智能体身份。 |
| `Steps` | `IReadOnlyList<AgentRunScenarioStep>` | `—` | 按序执行的场景步骤，包含进行中/完成文案、耗时、审批与失败配置。 |
| `Outcome` | `string` | `—` | 跟在 `"Done in …"` 后的完成结果文案（如 `"5 files touched"`）。 |
| `DeniedOutcome` | `string?` | `null` | 审批被拒绝时使用的结果文案；为 `null` 时使用 `Outcome`。 |
| `StoppedStepLabel` | `string` | `—` | 运行被停止时当前进行中步骤展示的文案。 |
| `ApprovedNotice` | `string` | `—` | 批准操作后播报的礼貌通知。 |
| `DeniedNotice` | `string` | `—` | 拒绝操作后播报的礼貌通知。 |
| `PausedNotice` | `string` | `—` | 暂停操作后播报的礼貌通知。 |
| `ResumedNotice` | `string` | `—` | 恢复操作后播报的礼貌通知。 |
| `RetryNotice` | `string` | `—` | 重试操作后播报的礼貌通知。 |
| `StoppedNotice` | `string` | `—` | 停止操作后播报的礼貌通知。 |
| `OpenRunNotice` | `string` | `—` | 点击 `Open run` 后播报的礼貌通知。 |

### `AgentRunScenarioStep` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 稳定的场景步骤标识符。 |
| `ActiveLabel` | `string` | `—` | 运行期间的现在时文案（如 `"Scanning 9 modules"`）。 |
| `DoneLabel` | `string` | `—` | 完成后的过去时文案（如 `"Scanned 9 modules"`）。 |
| `Icon` | `SvgDocument?` | `null` | 可选 24×24 描边 SVG 图标，绘制在标签前 16 px 位置。 |
| `Duration` | `TimeSpan` | `—` | 模拟步骤完成耗时，保留一位小数（如 `"1.9s"`）。 |
| `ProgressTotal` | `int?` | `null` | 可选总计数，用于运行期间实时递进 `"k of total"`。 |
| `ProgressInterval` | `TimeSpan` | `—` | 模拟进度计数每次递增的时间间隔。 |
| `Request` | `string?` | `null` | 步骤需要人工审批前在胶囊上显示的请求文案；为 `null` 表示无需审批。 |
| `WaitingLabel` | `string?` | `null` | 等待人工审批期间的步骤展示文案。 |
| `SkippedLabel` | `string?` | `null` | 审批被拒绝后该步骤的跳过展示文案。 |
| `FailAtProgress` | `int?` | `null` | 首次执行触发失败演示的计数点，用于测试 `Retry`。 |
| `Failure` | `string?` | `null` | 触发失败时胶囊上展示的错误标题。 |
| `FailedLabel` | `string?` | `null` | 触发失败后步骤列表展示的错误文案。 |
| `RetryDuration` | `TimeSpan` | `—` | 重试成功所用的模拟耗时。 |

### `AgentRunSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Scenario` | `AgentRunScenario` | `—` | 待回放场景；切换为不同场景时会在 `StartDelay` 后重新开始。 |
| `StartDelay` | `TimeSpan` | `0.9 s` | 首次启动或切换场景前停留在 `Ready` 的延迟时间。 |
| `ReplayDelay` | `TimeSpan` | `0.5 s` | 调用 `Replay()` 后重新开始前的 `Ready` 延迟时间。 |
| `Scheduler` | `IAgentStatusScheduler` | `—` | 驱动模拟步骤推进的时间调度器。 |
| `Agent` | `AgentStatusModel` | `—` | 当前生效的模拟智能体身份。 |
| `Status` | `AgentStatusRunState` | `Idle` | 当前模拟运行状态。 |
| `Activity` | `AgentStatusActivity?` | `null` | 当前模拟活动、审批请求、结果或错误信息。 |
| `Steps` | `IReadOnlyList<AgentStatusStep>` | `[]` | 当前模拟步骤列表快照。 |
| `StartedAt` | `DateTimeOffset?` | `null` | 当前模拟运行开始工作的时间戳。 |
| `EndedAt` | `DateTimeOffset?` | `null` | 当前模拟运行结束的时间戳。 |
| `Notice` | `string?` | `null` | 最近一次动作发出的实时区域通知。 |
| `IsStarted` | `bool` | `false` | 模拟是否已经启动。 |

### `AgentStatusActionEvent` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Action` | `AgentStatusActions` | `—` | 用户触发的具体按钮操作。 |
| `State` | `AgentStatusRunState` | `—` | 操作触发时所处的运行状态。 |

### `AgentStatusActions` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 隐藏所有操作按钮。 |
| `Pause` | `1` | 运行中在面板内显示 `Pause`。 |
| `Resume` | `2` | 暂停时在面板内显示 `Resume`。 |
| `Stop` | `4` | 运行中或暂停时在面板内显示 `Stop`。 |
| `Approve` | `8` | 需要输入时在行内与面板内显示 `Approve`。 |
| `Deny` | `16` | 需要输入时在行内与面板内显示 `Deny`。 |
| `Retry` | `32` | 失败后在行内与面板内显示 `Retry`。 |
| `OpenRun` | `64` | 全状态在面板页脚显示 `Open run`。 |
| `All` | `127` | 启用全部操作按钮。 |

### `AgentStatusActivity` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 显示在胶囊中的现在时活动文案。 |
| `Icon` | `SvgDocument?` | `null` | 可选 24×24 描边 SVG 图标，绘制在标签前 16 px 位置。 |
| `ProgressValue` | `int?` | `null` | 当前进度分子，仅原地替换数字而不滚动整行文案。 |
| `ProgressTotal` | `int?` | `null` | 可选进度分母，用于拼接 `"k of total"`。 |
| `HasProgress` | `bool` | `computed` | 当 `ProgressValue` 与 `ProgressTotal` 均存在时为 `true`。 |

### `AgentStatusLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultAgentName` | `string` | `"Agent"` | 未设置 `Agent` 与 `AgentName` 时的默认名称。 |
| `Ready` | `string` | `"Ready"` | 空闲及完成回落后的默认状态文案。 |
| `Paused` | `string` | `"Paused"` | 暂停时的胶囊文案。 |
| `Working` | `string` | `"Working"` | 未提供 `CurrentActivity` 时的默认运行文案。 |
| `NeedsInput` | `string` | `"Needs approval"` | 需要审批但未提供请求文案时的默认提示。 |
| `Failed` | `string` | `"Failed"` | 失败且未提供错误文案时的默认提示。 |
| `DoneIn` | `Func<string, string, string>` | `—` | 完成标题格式化函数（`"Done in 2m 23s · 5 files touched"`）。 |
| `DoneInSpoken` | `Func<string, string, string>` | `—` | 完成时供屏幕阅读器朗读的格式化函数。 |
| `StoppedAfter` | `Func<string, string>` | `—` | 停止标题格式化函数（`"Stopped after 7s"`）。 |
| `StoppedAfterSpoken` | `Func<string, string>` | `—` | 停止时供屏幕阅读器朗读的格式化函数。 |
| `Count` | `Func<int, int, string>` | `—` | 活动计数格式化函数（`"8 of 12"`）。 |
| `StepOf` | `Func<int, int, string>` | `—` | 面板实时步骤计数格式化函数（`"Step 3 of 6"`）。 |
| `StepsFinished` | `Func<int, int, string>` | `—` | 面板结束步骤计数格式化函数（`"6 of 6 steps"`）。 |
| `ProgressValueText` | `Func<int, int, string>` | `—` | 进度条 `aria-valuetext` 格式化函数（`"4 of 6 steps finished"`）。 |
| `RunProgress` | `string` | `"Run progress"` | 分段进度条的无障碍名称。 |
| `RunDetails` | `Func<string, string>` | `—` | 展开面板无障碍名称格式化函数（`"Research agent run details"`）。 |
| `EmptyPanel` | `Func<string, string>` | `—` | 尚无步骤时面板内的空状态占位格式化函数。 |
| `PillName` | `Func<string, string, string, string>` | `—` | 胶囊无障碍名称格式化函数，组合智能体、活动与耗时。 |
| `Announcement` | `Func<string, string, string, string>` | `—` | 礼貌型实时区域播报格式化函数。 |
| `Pause` | `string` | `"Pause"` | Pause 按钮文本。 |

### `AgentStatusModel` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 显示在面板和播报中的智能体名称。 |
| `Mark` | `SvgDocument?` | `null` | 可选 24×24 描边 SVG 标记，绘制在 24 px 光球中央。 |
| `MarkColor` | `Color?` | `null` | 应用于光球与标记的可选自定义颜色。 |

### `AgentStatusPanelAlignment` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Start` | `0` | 展开面板左边缘与胶囊左边缘对齐。 |
| `Center` | `1` | 展开面板以胶囊水平中心为轴对称展开。 |
| `End` | `2` | 展开面板右边缘与胶囊右边缘对齐。 |

### `AgentStatusRunState` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 未在运行；胶囊显示智能体标记与 `"Ready"`。 |
| `Running` | `1` | 智能体正在运行；光球旋转、活动文本微光闪烁、计时器走时。 |
| `Working` | `1` | `Running` 的别名。 |
| `Paused` | `2` | 运行暂停；光环与计时器冻结，显示 `"Paused"`。 |
| `WaitingApproval` | `3` | 等待人工审批，显示强调色圆点与行内 `Approve`/`Deny`。 |
| `NeedsInput` | `3` | `WaitingApproval` 的别名。 |
| `Completed` | `4` | 运行成功结束；闭合成功圆环与对勾，显示 `"Done in …"`。 |
| `Done` | `4` | `Completed` 的别名。 |
| `Failed` | `5` | 运行失败；闭合危险圆环与叉号，显示失败原因与 `Retry`。 |
| `Stopped` | `6` | 运行提前中止；显示方块图标与 `"Stopped after …"`。 |

### `AgentStatusStep` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 跨状态更新保持稳定的步骤 ID。 |
| `Label` | `string` | `—` | 步骤描述文本（运行中用现在时，完成后用过去时）。 |
| `State` | `AgentStatusStepState` | `—` | 当前步骤执行状态。 |
| `Detail` | `string?` | `null` | 关联在步骤上的可选补充说明。 |
| `Icon` | `SvgDocument?` | `null` | 可选 24×24 描边 SVG 图标，绘制在标签前 16 px 位置。 |
| `StartedAt` | `DateTimeOffset?` | `null` | 活动或等待步骤的开始时间戳，用于实时计算整秒耗时。 |
| `Duration` | `TimeSpan?` | `null` | 已完成步骤的最终耗时，保留一位小数（`"1.9s"`）。 |

### `AgentStatusStepState` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Pending` | `0` | 尚未开始；计入分段进度条总数但不列在列表中。 |
| `Active` | `1` | 正在执行；标签带微光闪烁，耗时按秒实时递增。 |
| `Done` | `2` | 已顺利完成；存在 `Duration` 时在右侧显示耗时。 |
| `Waiting` | `3` | 等待人工审批；图标采用强调色并持续计时。 |
| `Failed` | `4` | 步骤失败；显示危险图标且不显示耗时。 |
| `Skipped` | `5` | 已跳过或被拒绝；以弱化文字色显示且无耗时。 |

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整旋转光球、滚动标签过渡、弹簧面板展开与微光效果。 |
| `Reduced` | `1` | 减弱动效：静止圆环与对勾姿态配合原地淡入淡出。 |
| `Off` | `2` | 立即切换状态，无动画也无活动计时器。 |

## 相关组件

- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数与结果卡片。
- [Agent plan](/arc/agent-plan)：可编辑、可分步执行的智能体计划清单。
- [Agent timeline](/arc/agent-timeline)：按时间轴记录多智能体步骤、耗时与 token 的甘特图。
- [Context window](/arc/context-window)：可视化系统提示、用户输入与历史上下文占用配额的仪表。
- [Text shimmer](/arc/text-shimmer)：不带计时器与操作按钮的轻量微光状态文本。

## 源码

- `src/AwA.Arc.Special.Ai.Agents/Ai/AgentStatus.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
