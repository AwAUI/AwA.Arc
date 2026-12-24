---
title: "Agent plan"
summary: "可编辑的智能体分步执行计划清单：草稿阶段支持原地改名、拖拽重排、增删步骤与流式追加建议，批准后转换为实时执行追踪视图。"
---

<Demo name="Interactive agent execution plan" />

## 何时使用

`AgentPlan` 是智能体在"提出执行计划"与"执行完毕"之间呈现的结构化任务卡片。处于 `Draft` 状态时，用户可以审查每一步并自由调整：原地修改标题、拖拽或键盘重排顺序、删除或新增步骤，或者点击 `Keep planning` 请智能体再补充一步。点击批准后计划锁定，同一张卡片立即切换为实时执行清单，展示矢量状态图标、各步耗时、可折叠的活动轨迹、失败恢复按钮（`Retry` / `Skip`）以及最终汇总摘要。

- **人机协同审批的编程与运维智能体**：由智能体提出 4–8 步计划，用户在执行前编辑确认，批准前不触发任何实际操作。
- **跟踪多步任务的侧边栏或对话内卡片**：高亮当前执行步骤与实时活动行，已完成的步骤自动收起为静默状态并保留单步耗时。
- **需要中途故障恢复的长任务**：步骤出错时就地展示失败原因与 `Retry` / `Skip` 选项，而不是把错误埋在原始日志里。
- **交互原型与产品文档展示**：通过 `AgentPlanSimulation` 零后端驱动草稿编辑、运行中插入步骤、失败重试与完成摘要全流程。

## 何时不用

- **完整工具调用入参与输出日志**：用户需要查看每次工具请求的完整参数和返回载荷时，请使用 [Chat thread](/arc/chat-thread) 或 [Tool call](/arc/tool-call)。
- **运行中途逐项确认高风险操作**：`AgentPlan` 用于开跑前一次性批准计划；单次高危操作审批请使用 [Agent status](/arc/agent-status)（`WaitingApproval`）或 [Agent approvals](/arc/agent-approvals)。
- **多个智能体的并行时间轴回放**：需要按时间轴展示多智能体并行与交接关系时，请使用 [Agent timeline](/arc/agent-timeline)。
- **由人类手动勾选的引导清单**：`AgentPlan` 的步骤归属于智能体，由执行状态驱动而非用户手动打勾。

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

在 `.awaui` 标记中配置 `<AgentPlan>` 的目标描述、模型名称与初始状态：

```xml
@using AwA.Arc.Special.Ai

<AgentPlan
    Goal="Add full-text search to the help center"
    ModelName="GPT-6.1 Sol"
    Status="AgentPlanStatus.Draft"
    CanKeepPlanning="true" />
```

在 C# 中传入 `Steps`，并绑定草稿与执行回调（`OnApproved`、`OnChanged`、`OnKeepPlanningRequested`、`OnPauseChanged`、`OnStepAction`、`OnStartOverRequested`）：

```csharp
var plan = new AgentPlan
{
    Goal = "Add full-text search to the help center",
    Model = new AgentPlanModel("GPT-6.1 Sol", ArcIcons.Sparkles),
    Steps =
    [
        new AgentPlanStep("scan", "Index existing help center articles"),
        new AgentPlanStep("query", "Wire prefix search endpoint and ranking"),
        new AgentPlanStep("test", "Run integration suite and verify latency"),
    ],
    OnApproved = approvedSteps =>
    {
        plan.Status = AgentPlanStatus.Running;
        orchestrator.Start(approvedSteps);
    },
    OnStepAction = action => orchestrator.HandleStepAction(action.Step, action.Kind),
    OnPauseChanged = paused =>
        plan.Status = paused ? AgentPlanStatus.Paused : AgentPlanStatus.Running,
};
```

### 结构

1. **页眉栏**：可选模型标志（`AgentPlanModel.Mark`）、等宽数字滚动的 `"Plan · N steps"`、`Goal` 副标题，以及右侧在草稿阶段显示的模型名称或运行期间的 `"M of N"` 进度计数。
2. **进度细线**：位于页眉底边的 2 px Accent 细线，随已完成/已跳过比例以弹簧动画推进（草稿阶段隐藏）。
3. **步骤列表**：带编号的有序步骤行，包含固定前导列（草稿为拖拽手柄，运行时为矢量状态标志）、可原地编辑或只读的标题、可选智能体来源注释（`Suggested`、`Added by the agent`）、可折叠过去时 `Activities`、失败内联块（`Retry` / `Skip`）与固定尾随列（草稿为删除按钮，完成后为耗时或 `"Skipped"`）。
4. **添加步骤行**：草稿阶段底部提供 `Add step` 按钮，点击后追加空步骤并自动聚焦其标题输入框。
5. **页脚栏**：草稿阶段显示 `Keep planning` 与 `Approve plan`；运行中显示状态与 `Pause`/`Resume`；完成后显示加粗的 `"Done in …"`、流式 `Summary` 与 `Start over`。

### 受控宿主与实时遥测

<Demo name="Controlled host with live telemetry" />

显式设置 `Status` 后，`AgentPlan` 进入受控模式——组件通过回调上报每一次用户意图，而不会私自更改运行状态或步骤执行态：

| 回调 | 触发时机 | 宿主典型处理 |
| --- | --- | --- |
| `OnApproved` | 点击 `Approve plan` | 接收去空白且非空的有序步骤列表；启动智能体并将 `Status` 设为 `Running`。 |
| `OnChanged` | 草稿发生修改（`Rename`、`Move`、`Remove`、`Add`、`SuggestionStreamed`） | 根据 `AgentPlanChange.Kind` 与 `Steps` 同步宿主草稿副本。 |
| `OnKeepPlanningRequested` | 点击 `Keep planning` | 置 `IsPlanning = true`，向后端请求建议步骤后调用 `StreamSuggestion(step)`。 |
| `OnPauseChanged` | 点击 `Pause`（`true`）或 `Resume`（`false`） | 暂停或恢复智能体运行，并更新 `Status`（`Paused` / `Running`）。 |
| `OnStepAction` | 在失败步骤点击 `Retry` 或 `Skip` | 重试或跳过该步骤，并更新步骤的 `State` 与 `Error`。 |
| `OnStartOverRequested` | 完成后点击 `Start over` | 将步骤重置为 `Pending`，并将 `Status` 设回 `Draft`。 |

运行时若步骤失败，请先设置 `Error` 再将 `State` 设为 `AgentPlanStepState.Failed`，以便无障碍播报完整读出失败原因；运行途中由智能体动态插入的步骤请设置 `NoteKind = AgentPlanNoteKind.AddedByAgent` 以触发柔和的 8% 强调色底纹。实例上还提供 `Approve()`、`Pause()`、`Resume()`、`Retry(step)`、`Skip(step)`、`KeepPlanning()`、`StartOver()`、`AddStep()`、`StreamSuggestion(step, index)`、`RenameStep(id, title)`、`MoveStep(id, delta)` 与 `RemoveStep(id)` 等命令式方法。

### 窄屏响应式卡片 (< 420 px)

<Demo name="Narrow responsive card (< 420 px)" />

`AgentPlan` 按自身宽度自适应（最大 560 px）。低于 420 px 时，页眉、列表与页脚内边距自动收紧，草稿页脚中的 `Keep planning` 与 `Approve plan` 按钮会自动扩展为等宽两列，全程零 DOM 重建；同时步骤标题自动换行而左右固定列保持对齐。

### 完成摘要与空草稿状态

<Demo name="Done summary & empty draft states" />

所有步骤结束后，`TotalDuration` 仅汇总 `Done` 状态步骤的耗时（自动排除 `Skipped` 与 `Failed` 步骤）并展示在页脚 `"Done in …"` 前缀中，随后逐词流式呈现 `Summary`。当 `Simulation = null` 且未传入 `Steps` 时，卡片渲染干净的空草稿提示（`"Nothing is planned yet. Add a step, or let the agent keep planning."`），并在存在至少一个步骤前禁用 `Approve plan`。

### 组合与外壳属性

`AgentPlan` 支持 AwAUI 标准组合钩子：`Class` 将工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **临界阻尼布局弹簧**：行插入、删除、拖拽落位、活动行展开、失败提示块展开、进度细线推进与页脚高度变化均由无回弹弹簧（约 260 ms）平滑驱动。
- **六种矢量状态图标**：待定空心圆环、进行中 450°/s 四分之一弧旋转指示器（`Reduced` 下改为透明度呼吸）、暂停双竖杠圆环、完成绿盘延迟 45 ms 后用 200 ms 描边绘制的对勾、失败红盘感叹号以及跳过虚线圆环。
- **微光、流式与底纹过渡**：活动步骤标题带有 1.8 秒钟形微光并在完成后以 240 ms 在 OKLab 空间沉降为次要文字色；`Keep planning` 建议按词块流式写入，运行中插入的 `AddedByAgent` 步骤以 8% Accent 底纹突出显示后缓缓淡出。
- **动效规范**：遵守 `ArcThemeManager.MotionLevel`（`Full`、`Reduced`、`Off`）及 `MotionLevelOverride`，全部帧步进通过 AwAUI `UIClock` 驱动。

## 无障碍与键盘

- **进度条与状态播报语义**：运行期间页眉进度条暴露 `role="progressbar"`（含 `aria-valuemin`、`aria-valuemax`、`aria-valuenow` 与如 `"2 of 6 steps finished"` 的 `aria-valuetext`），同时礼貌型 `role="status"` 实时区域（`aria-live="polite"`、`aria-atomic="true"`）会播报草稿修改、批准、单步完成、中途插入、失败、重试、跳过、暂停/继续以及最终摘要。
- **非纯色状态区分**：六种步骤状态均配有独特图形标志与明确的文字标签（`Pending`、`Active`、`Done`、`Failed`、`Skipped`）。
- **可预测的焦点接力**：执行动作时焦点自动跟随——点击 `Add step` 聚焦新标题，点击 `Approve plan` 聚焦 `Pause`，步骤失败时聚焦 `Retry`，重试或跳过后归还给 `Pause`，完成后移至 `Start over`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 依次经过每个草稿步骤的拖拽手柄、标题输入区与删除按钮，以及页脚按钮（`Add step`、`Keep planning`、`Approve plan`、`Pause`/`Resume`、`Retry`/`Skip`、`Start over`）。 |
| `Alt+ArrowUp` / `Alt+ArrowDown` | 在步骤标题内将当前步骤上移或下移一位，并保留光标位置。 |
| `ArrowUp` / `ArrowDown` | 在聚焦拖拽手柄时上移或下移该步骤一位。 |
| `Enter` | 提交原地改名并保持焦点在输入框内，或激活当前焦点按钮。 |
| `Escape` | 撤销自聚焦或上次提交以来未保存的标题修改。 |
| `Backspace` | 在空白步骤标题内按退格键删除该步骤，并将焦点移至相邻步骤。 |

## API 参考

`AgentPlan` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CanKeepPlanning` | `bool` | `true` | 是否启用 `Keep planning` 按钮；智能体无更多建议时设为 `false`。 |
| `Goal` | `string?` | `null` | 显示在页眉下方并纳入卡片无障碍名称的计划目标。 |
| `IsPlanning` | `bool` | `false` | 等待 `Keep planning` 返回建议步骤时在按钮中显示加载旋转器。 |
| `Labels` | `AgentPlanLabels` | `Default` | 标题、计数、按钮、时长格式与无障碍播报的本地化文案表。 |
| `Model` | `AgentPlanModel?` | `null` | 用于页眉和智能体注释的模型身份（名称、可选 24×24 SVG `Mark` 与 `MarkColor`）。 |
| `ModelName` | `string` | `""` | 草稿页眉显示的模型名称简写；需要自定义图标和颜色时请优先使用 `Model`。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | 单实例动效级别覆盖（`Full` / `Reduced` / `Off`）。 |
| `Simulation` | `AgentPlanSimulation?` | `CreateDefault()` | 事件驱动的 6 步模拟流程，含运行中插步与失败恢复；设为 `null` 显示空白草稿。 |
| `Status` | `AgentPlanStatus?` | `null` | 受控生命周期状态（`Draft`、`Running`、`Paused`、`Completed`/`Done`、`Failed`）；留空由模拟驱动。 |
| `Summary` | `string?` | `null` | 计划完成后跟在 `"Done in …"` 后流式显示的一行总结。 |
| `Steps` | `IReadOnlyList<AgentPlanStep>?` | `null` | 有序步骤列表，包含状态、活动记录、注释、错误信息与耗时。 |
| `OnApproved` | `Action<IReadOnlyList<AgentPlanStep>>?` | `null` | 点击 `Approve plan` 时触发，传入去除空白且非空的步骤列表。 |
| `OnChanged` | `Action<AgentPlanChange>?` | `null` | 草稿发生改名、移动、删除、添加或建议流式完成时触发。 |
| `OnKeepPlanningRequested` | `Action?` | `null` | 点击 `Keep planning` 请求补充步骤时触发。 |
| `OnPauseChanged` | `Action<bool>?` | `null` | 点击 `Pause`（`true`）或 `Resume`（`false`）时触发。 |
| `OnReady` | `Action<AgentPlan>?` | `null` | 组件挂载完成后触发一次，传入当前 `AgentPlan` 实例。 |
| `OnStartOverRequested` | `Action?` | `null` | 完成后点击 `Start over` 重置计划时触发。 |
| `OnStatusChanged` | `Action<AgentPlanStatus>?` | `null` | `CurrentStatus` 发生切换时触发。 |
| `OnStepAction` | `Action<AgentPlanStepAction>?` | `null` | 在失败步骤点击 `Retry` 或 `Skip` 时触发。 |
| `OnStepRemoved` | `Action<AgentPlanStep>?` | `null` | 草稿阶段移除步骤时触发。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `CurrentStatus` | `AgentPlanStatus` | `Draft` | 当前实际状态（来自 `Status`、模拟状态或非受控状态）。 |
| `CurrentSteps` | `IReadOnlyList<AgentPlanStep>` | `[]` | 当前计划中展示的只读步骤列表。 |
| `EffectiveGoal` | `string?` | `computed` | 来自 `Goal` 或当前 `Simulation` 的有效目标文本。 |
| `EffectiveModel` | `AgentPlanModel?` | `computed` | 页眉与智能体注释中当前生效的模型身份。 |
| `EffectiveSummary` | `string?` | `computed` | 来自 `Summary` 或当前 `Simulation` 的有效完成总结。 |
| `Progress` | `double` | `0` | 基于 `Done` 与 `Skipped` 步骤比例计算的只读进度 `[0, 1]`。 |
| `TotalDuration` | `TimeSpan` | `TimeSpan.Zero` | 所有 `Done` 步骤耗时之和（排除 `Skipped` 与 `Failed` 步骤）。 |

## 配套类型

### `AgentPlanChange` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Steps` | `IReadOnlyList<AgentPlanStep>` | `—` | 变更后的有序草稿步骤列表。 |
| `Kind` | `AgentPlanChangeKind` | `—` | 草稿变更类型（`Rename`、`Move`、`Remove`、`Add` 或 `SuggestionStreamed`）。 |
| `Step` | `AgentPlanStep?` | `null` | 受该次变更影响的具体步骤。 |

### `AgentPlanChangeKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Rename` | `0` | 步骤标题在按 `Enter` 或失焦时保存了修改。 |
| `Move` | `1` | 通过指针拖拽或键盘快捷键调整了步骤位置。 |
| `Remove` | `2` | 通过删除按钮或清空标题删除了步骤。 |
| `Add` | `3` | 点击 `Add step` 在末尾追加了新空白步骤。 |
| `SuggestionStreamed` | `4` | 建议步骤流式输出完成并变为可编辑状态。 |

### `AgentPlanLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Plan"` | 页眉开头的加粗标题词。 |
| `HeadingSeparator` | `string` | `" · "` | `Heading` 与步骤数量之间的分隔符。 |
| `StepCount` | `Func<int, string>` | `—` | 步骤数量格式化函数（如 `"6 steps"`、`"1 step"`）。 |
| `Position` | `Func<int, int, string>` | `—` | 页眉右侧运行位置计数格式化函数（`"3 of 6"`）。 |
| `PlanName` | `Func<string, string, string>` | `—` | 结合模型名与目标生成卡片无障碍名称的函数。 |
| `StepsName` | `string` | `"Plan steps"` | 步骤有序列表的无障碍名称。 |
| `ActivityName` | `string` | `"Step activity"` | 单步活动行容器的无障碍名称。 |
| `TitlePlaceholder` | `string` | `"Describe this step"` | 空草稿步骤标题的占位提示文本。 |
| `TitleName` | `Func<int, string>` | `—` | 步骤标题输入框的无障碍名称格式化函数（`"Step 3"`）。 |
| `MoveName` | `Func<int, string, string>` | `—` | 拖拽手柄无障碍名称格式化函数（`"Move step 3: …"`）。 |
| `RemoveName` | `Func<int, string, string>` | `—` | 删除按钮无障碍名称格式化函数（`"Remove step 3: …"`）。 |
| `EditHint` | `string` | `—` | 说明 `Alt+Up/Down` 与 `Escape` 编辑快捷键的隐藏提示。 |
| `EmptyPlan` | `string` | `—` | 草稿没有任何步骤时显示的引导文案。 |
| `AddStep` | `string` | `"Add step"` | 追加草稿步骤按钮文本。 |
| `KeepPlanning` | `string` | `"Keep planning"` | 请求智能体补充建议步骤的按钮文本。 |
| `Approve` | `string` | `"Approve plan"` | 锁定草稿并启动执行的按钮文本。 |
| `Pause` | `string` | `"Pause"` | 运行时页脚暂停按钮文本。 |
| `Resume` | `string` | `"Resume"` | 暂停时页脚恢复按钮文本。 |
| `Retry` | `string` | `"Retry"` | 失败步骤重试按钮文本。 |
| `Skip` | `string` | `"Skip"` | 失败步骤跳过按钮文本。 |

### `AgentPlanModel` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 显示在草稿页眉及无障碍名称中的模型名称。 |
| `Mark` | `SvgDocument?` | `null` | 可选 24×24 描边 SVG 标志，绘制在页眉与智能体注释前。 |
| `MarkColor` | `Color?` | `null` | 应用于 `Mark` 的可选自定义颜色。 |

### `AgentPlanNoteKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 普通 `Note` 或 `Detail` 文本，不带模型图标前缀。 |
| `Suggested` | `1` | 规划阶段由 `Keep planning` 建议的步骤，带图标与 `"Suggested"` 标记。 |
| `AddedByAgent` | `2` | 运行途中由智能体插入的步骤，带图标、`"Added by the agent"` 标记与 Accent 底纹。 |

### `AgentPlanScriptedStep` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 关联对应 `AgentPlanStepScript` 的稳定步骤 ID。 |
| `Title` | `string` | `—` | 模拟草稿中展示的初始步骤指令文本。 |
| `Script` | `AgentPlanStepScript` | `—` | 预设的活动行序列、时长、可选失败及运行中插步配置。 |

### `AgentPlanSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Steps` | `IReadOnlyList<AgentPlanScriptedStep>` | `—` | 模拟草稿中显示的初始脚本步骤列表。 |
| `Suggestions` | `IReadOnlyList<AgentPlanScriptedStep>` | `—` | 点击 `Keep planning` 时依次流式输出的建议步骤队列。 |
| `GenericScript` | `AgentPlanStepScript?` | `null` | 用于用户手动新增且无专属脚本步骤的通用执行脚本。 |
| `Goal` | `string?` | `null` | 模拟计划的页眉目标描述。 |
| `Model` | `AgentPlanModel?` | `null` | 模拟计划的页眉模型身份。 |
| `Summary` | `string?` | `null` | 模拟完成后跟在 `"Done in …"` 后流式出现的摘要。 |
| `Status` | `AgentPlanStatus` | `Draft` | 模拟状态机当前所处生命周期阶段。 |
| `IsAttached` | `bool` | `false` | 该模拟实例当前是否已挂载到 `AgentPlan`。 |
| `CanKeepPlanning` | `bool` | `true` | 模拟队列中是否仍有剩余可建议的步骤。 |
| `IsWaiting` | `bool` | `false` | 模拟是否正暂停等待用户决策（例如 `Retry` / `Skip`）。 |

### `AgentPlanStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Draft` | `0` | 可编辑草稿态，批准前可改名、重排、删除或添加步骤。 |
| `Running` | `1` | 计划已批准，智能体正按步骤推进执行。 |
| `Paused` | `2` | 运行已暂停，可通过 `Resume` 继续。 |
| `Completed` | `3` | 全部步骤已完成或跳过，页脚展示 `TotalDuration` 与 `Summary`。 |
| `Failed` | `4` | 因某一步骤失败而中止，等待 `Retry` 或 `Skip`。 |
| `Done` | `3` | `Completed` 的别名。 |

### `AgentPlanStep` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 在重命名与重排间保持稳定的步骤标识符。 |
| `Title` | `string` | `—` | 步骤标题 / 操作指令文本。 |
| `Detail` | `string?` | `null` | 未设置 `Note` 时作为备选显示的补充说明。 |
| `State` | `AgentPlanStepState` | `Pending` | 步骤执行状态（`Pending`、`Active`、`Done`、`Failed`、`Skipped`）。 |
| `Duration` | `string?` | `null` | 当 `Elapsed` 未设置且步骤完成时右侧显示的格式化耗时字符串。 |
| `Activities` | `IReadOnlyList<string>?` | `null` | 步骤处于 `Active` 或 `Failed` 时展示的过去时短活动行，完成后折叠。 |
| `Note` | `string?` | `null` | 标题下方的可选说明；为空时回退至 `NoteKind` 默认文案或 `Detail`。 |
| `NoteKind` | `AgentPlanNoteKind` | `None` | 步骤来源类型（`None`、`Suggested` 或 `AddedByAgent`）。 |
| `Error` | `string?` | `null` | `State` 为 `Failed` 时紧随 `"Failed"` 显示的错误原因。 |
| `Elapsed` | `TimeSpan?` | `null` | 结构化步骤耗时，计入 `TotalDuration` 并格式化显示在右侧。 |

### `AgentPlanStepAction` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Kind` | `AgentPlanStepActionKind` | `—` | 用户选择的恢复动作（`Retry` 或 `Skip`）。 |
| `Step` | `AgentPlanStep` | `—` | 该动作所针对的失败步骤。 |

### `AgentPlanStepActionKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Retry` | `0` | 重新执行失败的步骤。 |
| `Skip` | `1` | 跳过失败的步骤并继续执行下一步。 |

### `AgentPlanStepScript` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Activities` | `IReadOnlyList<string>` | `—` | 步骤运行期间依次发出的过去时活动行列表。 |
| `Duration` | `TimeSpan` | `—` | 模拟步骤完成时显示的耗时。 |
| `FailureReason` | `string?` | `null` | 设置后首次执行会在最后一条活动行后以此消息失败，并等待 `Retry` 或 `Skip`。 |
| `RetryActivities` | `IReadOnlyList<string>` | `[]` | 失败步骤被重试时追加展示的活动行列表。 |
| `RetryDuration` | `TimeSpan?` | `null` | 重试成功后显示的耗时（为 `null` 时回退到 `Duration`）。 |
| `Inserts` | `AgentPlanScriptedStep?` | `null` | 运行期间由智能体在此步骤后动态插入的新步骤。 |
| `InsertAfterActivity` | `int` | `0` | 触发 `Inserts` 插入的从零开始的活动行索引。 |

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧布局、描边对勾绘制、微光与底纹高亮动画。 |
| `Reduced` | `1` | 减弱动效：旋转器改为透明度呼吸与快速淡入淡出，无空间位移。 |
| `Off` | `2` | 立即切换状态，无动画也无活动计时器。 |

## 相关组件

- [Agent status](/arc/agent-status)：紧凑型实时智能体活动状态胶囊。
- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数与结果卡片。
- [Agent timeline](/arc/agent-timeline)：按时间轴记录多智能体步骤、耗时与 token 的甘特图。
- [Context window](/arc/context-window)：可视化系统提示、用户输入与历史上下文占用配额的仪表。
- [Reasoning block](/arc/reasoning-block)：可折叠的思维链推理过程展示块。

## 源码

- `src/AwA.Arc.Special.Ai.Agents/Ai/AgentPlan.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
