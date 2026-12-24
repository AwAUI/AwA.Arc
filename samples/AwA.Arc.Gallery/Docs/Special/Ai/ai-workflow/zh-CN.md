---
title: "AI workflow"
summary: "多阶段 AI 自动化工作流卡片：将触发器、AI 处理步骤、条件分支与外部应用动作串联在一条垂直轨道上，支持内联输出预览、搜索式添加步骤菜单以及实时或模拟测试运行。"
---

<Demo name="Interactive AI workflow card" />

## 何时使用

`AiWorkflow` 在一条 1 px 细线轨道上组织并演示包含应用触发器、模型处理步骤、条件分支与下游应用动作的轻量自动化流。点击测试运行时，一枚 5 px 的强调色圆点沿连接线从上一步滑向下一步，当前步骤显示微光活动描述，完成后以弹簧动画展开结构化输出预览（邮件、置信度标签、路由、消息、工单记录或流式草稿），并支持分支标签页切换、搜索式添加步骤以及出错后就地 `Retry` 恢复。

- **自动化与集成配置页**：让用户在卡片内直观组合触发器、一两个 AI 步骤、分支及应用动作并即时试跑。
- **产品引导与能力演示**：清晰展示 AI 分类或起草能力如何嵌入团队现有软件链路。
- **流程调试与结果校验**：无需打开大型画布编辑器即可核查每一步耗时与产出预览。

## 何时不用

- **包含循环、多路汇合的大型自由节点图**：流程结构超出单一线性轨道加末尾分支时，请使用 [Workflow canvas](/arc/workflow-canvas)。
- **开放式智能体运行与单次工具调用**：追踪自主智能体执行或工具参数时，请使用 [Agent status](/arc/agent-status) 或 [Tool call](/arc/tool-call)。
- **由人类审批的可编辑智能体计划**：智能体先起草步骤清单供确认再执行时，请使用 [Agent plan](/arc/agent-plan)。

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

在 `.awaui` 标记中配置 `<AiWorkflow>` 的标题、描述以及编辑/自动播放开关：

```xml
@using AwA.Arc.Special.Ai

<AiWorkflow
    Title="Escalate urgent support email"
    Description="Runs on every new email to support@example.com"
    IsEditable="true"
    AutoPlay="false" />
```

在 C# 中定义 `Steps`（`Trigger`、`Ai`、`Action` 以及可选的末尾 `Branch` 及其 `Paths`），提供用于添加菜单的 `Catalog`，并可选接入 `RunStep` 实现真实异步运行：

```csharp
var workflow = new AiWorkflow
{
    Title = "Escalate urgent support email",
    Description = "Runs on every new email to support@example.com",
    AutoPlay = false,
    Steps =
    [
        new AiWorkflowStep { Id = "mail", Kind = AiWorkflowStepKind.Trigger, App = AiWorkflowApp.Mail, Title = "New email", Detail = "support@example.com" },
        new AiWorkflowStep { Id = "classify", Kind = AiWorkflowStepKind.Ai, App = AiWorkflowApp.Ai, Title = "Classify with Claude Sonnet 5.5", Activity = "Reading the email" },
        new AiWorkflowStep { Id = "issue", Kind = AiWorkflowStepKind.Action, App = AiWorkflowApp.Tracker, Title = "Create issue", Detail = "Support team" },
    ],
    RunStep = async (step, ctx) =>
    {
        using var response = await http.PostAsync($"/api/workflows/test/{step.Id}", null, ctx.Cancellation);
        response.EnsureSuccessStatusCode();
        return new AiWorkflowTextOutput { Text = await response.Content.ReadAsStringAsync(ctx.Cancellation) };
    },
    OnRunCompletedDetail = ev => LogRun(ev.Status, ev.Duration, ev.FailedStepId),
    OnStepsChangedDetail = ev => SyncSteps(ev.Kind, ev.Steps),
};
```

当 `Steps` 为 `null` 时，`AiWorkflow` 会播放 `Simulation`（默认 `AiWorkflowSimulation.CreateDefault()`），并在未接入 `RunStep` 时显示 `"Simulated"` 徽标。

### 结构

1. **页眉栏**：工作流 `Title`、`Description`、可选 `"Simulated"` 徽标（`RunStep` 为 `null` 时显示）、`Add step` 按钮（`IsEditable="true"` 时显示）与 `Test run` / `Stop` 按钮。
2. **垂直轨道与步骤行**：沿 1 px 细线排列的 32 px 步骤行（`< 480 px` 窄屏模式自动增高至 44 px），包含 20 px 应用图标方块、标题、交叉淡化/微光详情或活动行、固定 72 px（窄屏 64 px）状态槽（含 450°/s 旋转器）以及悬停/聚焦显示的删除按钮（触发器不可删除）。
3. **内联输出预览**：步骤完成后以弹簧展开对应输出卡片（`AiWorkflowEmailOutput`、`AiWorkflowLabelOutput`、`AiWorkflowRouteOutput`、`AiWorkflowMessageOutput`、`AiWorkflowRecordOutput`、`AiWorkflowTextOutput`），失败时显示内联错误块与 `Retry`。
4. **分支路径标签页**：带滑动背景胶囊的 `radiogroup` 切换器（100 ms / 160 ms 交叉淡化 + 0.22 秒高度弹簧），未选中分支中的步骤标为 `Skipped`。
5. **页脚栏**：显示就绪状态、总通过耗时（`"Passed in 2.4s"`）或当前执行进度。

### 真实异步执行器与失败重试恢复

<Demo name="Real async runner & failure Retry recovery" />

通过 `RunStep`（`AiWorkflowStepRunner`）接入真实后端执行逻辑后，`"Simulated"` 徽标会自动隐藏。任一步骤抛出异常都会让运行停在该节点，展开带异常详情的内联错误块与 `Retry` 按钮；点击重试将保留前面步骤的已有输出并从失败节点继续。宿主代码也可调用 `StartRun()`、`StopRun()`、`Retry()`、`GetStepStatus(id)`、`GetStepOutput(id)`、`AddStep(item)`、`RemoveStep(id)`、`MoveStep(id, delta)` 与 `OpenAddMenu()`。

### 窄屏响应式卡片 (< 480 px)

<Demo name="Narrow responsive card (< 480 px)" />

`AiWorkflow` 按自身容器宽度自适应（最大 640 px）。宽度低于 480 px 时，页眉按钮整齐折行至标题下方，卡片内边距收紧，状态槽从 72 px 收窄至 64 px，步骤行高度扩充至 44 px 并将详情行堆叠到标题下方——全程命令式更新、零 DOM 重建。

### 空状态触发器选择器与加载骨架屏

<Demo name="Empty trigger picker & loading skeleton" />

当 `Simulation = null` 且 `Steps` 为空列表时，卡片直接列出目录中的可用触发器供用户挑选起点（若 `Catalog` 也为空则提示 `"No steps yet"`）；设置 `IsLoading = true` 会渲染三行骨架占位，同时禁用 `Test run` 并隐藏页脚。

### 组合与外壳属性

`AiWorkflow` 支持 AwAUI 标准组合钩子：`Class` 将工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **连接圆点与轨道填充**：步骤推进前停顿 220 ms，随后 5 px 强调色圆点在 240 ms 内沿连接线滑至下一步并填满轨道。
- **输出与错误弹簧**：内联输出预览、错误/重试块、增删步骤行以及分支路径切换均由 0.22 秒无回弹临界阻尼弹簧平滑驱动。
- **流式理由与草稿**：`AiWorkflowLabelOutput` 理由与 `AiWorkflowTextOutput` 草稿按每 34 ms 写入 5 个词、伴随分段淡入的节奏在预测量边界内展开。
- **主题与时钟规范**：遵守 `ArcThemeManager.MotionLevel`（`Full`、`Reduced`、`Off`）及 `MotionLevelOverride`，由 AwAUI `UIClock` 驱动。

## 无障碍与键盘

- **步骤组合名称与分支单选组**：分支路径标签页构成游走焦点的 `role="radiogroup"`（维护 `aria-checked`），每行步骤提供包含标题、应用名与状态的组合标签（`StepName`）。
- **礼貌型实时播报**：运行开始、各步结果、失败原因、增删步骤与完成汇总均通过 `aria-live="polite"`（`aria-atomic="true"`）播报，模拟运行自动附加 `"Simulated, nothing was sent."`。
- **添加步骤命令菜单**：支持按标题、应用或详情实时过滤搜索，配合键盘方向高亮导航以及搜索框为空时的 `1`–`9` 数字快捷添加。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在 `Test run`/`Stop`、`Add step`、各行删除按钮、分支标签页以及失败步骤上的 `Retry` 之间移动焦点。 |
| `ArrowLeft` / `ArrowRight` / `Home` / `End`（分支标签页） | 在 `radiogroup` 内切换不同的分支路径。 |
| `ArrowUp` / `ArrowDown`（添加菜单内） | 在筛选后的目录条目间上下移动高亮项。 |
| `Enter` / `Space` | 启动或停止运行、打开添加菜单、添加当前高亮条目、移除步骤或重试失败步骤。 |
| `1`–`9`（添加菜单内） | 搜索输入框为空时，按数字序号快速添加对应条目。 |
| `Escape` | 关闭添加步骤菜单并将焦点归还给 `Add step` 按钮。 |

## API 参考

`AiWorkflow` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `false` | 可见时是否自动循环播放模拟运行，直到首次用户交互为止。 |
| `Description` | `string?` | `"Runs on every new email to support@example.com"` | 标题下方的说明副标题；为 `null` 时使用模拟流描述。 |
| `IsEditable` | `bool` | `true` | 是否显示 `Add step` 按钮与各步骤删除按钮（触发器不可删除）。 |
| `IsLoading` | `bool` | `false` | 是否显示三行骨架占位并禁用 `Test run` 与 `Add step`。 |
| `Labels` | `AiWorkflowLabels` | `Default` | 按钮、状态、时长格式化与无障碍播报的本地化配置表。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | 单实例动效级别覆盖（`Full` / `Reduced` / `Off`）。 |
| `Simulation` | `AiWorkflowSimulation?` | `CreateDefault()` | `Steps` 为 `null` 时播放的内置分支模拟；设为 `null` 展示空状态。 |
| `Title` | `string?` | `"Escalate urgent support email"` | 页眉工作流名称；为 `null` 时使用模拟流名称。 |
| `Catalog` | `IReadOnlyList<AiWorkflowCatalogItem>?` | `Simulation catalog` | 用于空状态触发器选择器与 `Add step` 搜索菜单的目录项列表。 |
| `Steps` | `IReadOnlyList<AiWorkflowStep>?` | `null` | 有序步骤列表（`Branch` 置于顶层末尾）；空列表展示触发器选择器。 |
| `OnReady` | `Action<AiWorkflow>?` | `null` | 组件挂载完成后触发一次，传入实例引用。 |
| `OnRunCompleted` | `Action?` | `null` | 测试运行结束时触发的简写回调。 |
| `OnRunCompletedDetail` | `Action<AiWorkflowRunCompletedEvent>?` | `null` | 测试运行结束时触发的详细回调，附带状态、总耗时、输出字典与失败步骤 ID。 |
| `OnStepsChanged` | `Action<IReadOnlyList<AiWorkflowStep>>?` | `null` | 添加、删除或重排步骤时触发的简写回调。 |
| `OnStepsChangedDetail` | `Action<AiWorkflowStepsChangedEvent>?` | `null` | 步骤列表变更时触发的详细回调，附带变更类型与受影响步骤。 |
| `RunStep` | `AiWorkflowStepRunner?` | `null` | 实际执行每个步骤的异步委托；为 `null` 时运行内置模拟并显示 `"Simulated"` 徽标。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `IsRunning` | `bool` | `false` | 工作流测试运行是否正在执行中的只读标志。 |

## 配套类型

### `AiWorkflowApp` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 简短应用标识（`"mail"`、`"ai"`、`"tracker"` 等），用于匹配内置应用图标。 |
| `Name` | `string` | `—` | 随步骤标题与状态一并朗读的应用显示名称。 |
| `Mark` | `SvgDocument?` | `null` | 绘制在 20 px 方框内的 24×24 描边 SVG 图标。 |
| `IsAccent` | `bool` | `false` | 是否使用主题强调色绘制 `Mark`（常用于 AI 模型步骤）。 |

### `AiWorkflowBranchPath` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 与 `AiWorkflowRouteOutput` 匹配的唯一分支路径 ID。 |
| `Label` | `string` | `—` | 显示在分支切换标签页上的名称（如 `"Urgent"`）。 |
| `Steps` | `List<AiWorkflowStep>` | `—` | 选择该分支路径时按序执行的步骤列表。 |

### `AiWorkflowCatalogItem` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Kind` | `AiWorkflowStepKind` | `—` | 步骤类型（`Trigger`、`Ai`、`Action` 或 `Branch`）。 |
| `App` | `AiWorkflowApp?` | `null` | 所属应用身份（图标、名称与 `IsAccent` 标志）。 |
| `Title` | `string` | `—` | 菜单及添加后的步骤行标题。 |
| `Detail` | `string?` | `null` | 标题旁或下方的次级说明行。 |
| `Activity` | `string?` | `null` | 运行中替换详情行并闪烁微光的活动短语。 |
| `Output` | `AiWorkflowOutput?` | `null` | 模拟运行完成后展示的结构化输出预览。 |
| `Duration` | `TimeSpan?` | `null` | 该目录条目在模拟运行中的耗时。 |
| `Error` | `string?` | `null` | 可选模拟首次失败消息（点击 `Retry` 后通过）。 |
| `Paths` | `List<AiWorkflowBranchPath>` | `[]` | 当 `Kind` 为 `Branch` 时预置的分支路径列表。 |

### `AiWorkflowChangeKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Added` | `0` | 从 `Add step` 菜单或空状态触发器选择器添加了步骤。 |
| `Removed` | `1` | 通过行内删除按钮移除了步骤。 |
| `Reordered` | `2` | 在步骤列表中调整了步骤顺序。 |

### `AiWorkflowLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `TestRun` | `string` | `"Test run"` | 页眉主运行按钮文本。 |
| `Stop` | `string` | `"Stop"` | 运行进行中页眉停止按钮文本。 |
| `Retry` | `string` | `"Retry"` | 失败步骤行内重试按钮文本。 |
| `AddStep` | `string` | `"Add step"` | 打开目录菜单的添加步骤按钮文本。 |
| `SearchPlaceholder` | `string` | `"Search steps…"` | 添加步骤菜单搜索框占位符。 |
| `NoMatches` | `string` | `"No matching steps"` | 搜索过滤无匹配条目时的提示文本。 |
| `MenuName` | `string` | `"Add workflow step"` | 添加步骤命令菜单的无障碍名称。 |
| `ChooseTrigger` | `string` | `"Choose a trigger to start"` | 空状态下存在可选触发器时的引导标题。 |
| `NoSteps` | `string` | `"No steps yet"` | 既无步骤也无可用触发器时的空状态文案。 |
| `Remove` | `Func<string, string>` | `—` | 行删除按钮无障碍名称格式化函数（`"Remove Create issue"`）。 |
| `Running` | `string` | `"Running"` | 运行中步骤的状态标签。 |
| `Failed` | `string` | `"Failed"` | 失败步骤的状态标签。 |
| `Skipped` | `string` | `"Skipped"` | 未选中分支路径上步骤的状态标签。 |
| `Duration` | `Func<TimeSpan, string>` | `—` | 单步耗时格式化函数（如 `"700ms"`、`"1.2s"`）。 |
| `DoneSpoken` | `Func<TimeSpan?, string>` | `—` | 供屏幕阅读器朗读的步骤完成提示格式化函数。 |
| `NotRun` | `string` | `"Not run"` | 尚未执行的空闲步骤无障碍状态词。 |
| `StepName` | `Func<string, string, string, string>` | `—` | 组合标题、应用名与状态的步骤无障碍名称格式化函数。 |
| `Simulated` | `string` | `"Simulated"` | 未接入 `RunStep` 时的页眉徽标与播报前缀。 |
| `Ready` | `string` | `"Ready"` | 运行开始前页脚的就绪状态文案。 |
| `Passed` | `Func<TimeSpan, string>` | `—` | 全部步骤通过后页脚总耗时格式化函数。 |

### `AiWorkflowOutput` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Summary` | `string` | `—` | 用于无障碍实时播报的单行纯文本输出摘要。 |

### `AiWorkflowRunCompletedEvent` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Status` | `AiWorkflowRunStatus` | `—` | 运行最终结果（`Passed` 或 `Failed`）。 |
| `Duration` | `TimeSpan` | `—` | 本次测试运行总耗时。 |
| `Outputs` | `IReadOnlyDictionary<string, AiWorkflowOutput>` | `—` | 按步骤 ID 索引的本次运行输出字典。 |
| `FailedStepId` | `string?` | `null` | `Status` 为 `Failed` 时失败步骤的 ID。 |

### `AiWorkflowRunStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Passed` | `0` | 所走路径上的全部步骤均顺利完成。 |
| `Failed` | `1` | 运行在某失败步骤处中止，展示错误信息与 `Retry`。 |

### `AiWorkflowSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string?` | `null` | 组件未设 `Title` 时使用的模拟工作流名称。 |
| `Description` | `string?` | `null` | 组件未设 `Description` 时使用的模拟副标题。 |
| `Steps` | `IList<AiWorkflowStep>?` | `null` | 含 `Output`、`EstimatedDuration` 与可选 `Error` 的模拟步骤序列。 |
| `Catalog` | `IList<AiWorkflowCatalogItem>?` | `null` | 组件未设 `Catalog` 时供添加菜单使用的模拟目录项。 |

### `AiWorkflowStep` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于输出索引、状态查询与执行器上下文的稳定步骤 ID。 |
| `Kind` | `AiWorkflowStepKind` | `—` | 步骤角色（`Trigger`、`Ai`、`Action` 或 `Branch`）。 |
| `Title` | `string` | `—` | 显示在应用图标旁的步骤标题。 |
| `AppName` | `string` | `""` | 省略 `App` 时使用的应用名称简写。 |
| `OutputPreview` | `string?` | `null` | 省略 `Output` 时使用的纯文本输出预览简写。 |
| `Duration` | `string?` | `null` | 显式覆盖的格式化耗时字符串。 |
| `Status` | `AiWorkflowStepStatus` | `Idle` | 当前步骤状态（`Idle`、`Running`、`Done`、`Failed`、`Skipped`）。 |
| `App` | `AiWorkflowApp?` | `null` | 所属应用身份（图标、显示名与 `IsAccent`）。 |
| `Detail` | `string?` | `null` | 标题旁或下方的次级说明文本。 |
| `Activity` | `string?` | `null` | 步骤运行中替换详情并闪烁的活动描述。 |
| `Output` | `AiWorkflowOutput?` | `null` | 完成后展开的结构化内联输出（邮件、标签、路由、消息、记录或文本）。 |
| `EstimatedDuration` | `TimeSpan?` | `null` | 模拟运行单步耗时（未设且 `Duration` 为空时默认 `600 ms`）。 |
| `Error` | `string?` | `null` | 模拟首次尝试失败的错误消息，`Retry` 时自动清除。 |
| `Paths` | `List<AiWorkflowBranchPath>` | `[]` | `Kind` 为 `Branch` 时的条件分支路径集合。 |

### `AiWorkflowStepKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Trigger` | `0` | 启动工作流的入口触发器（固定居首且不可移除）。 |
| `Ai` | `1` | AI 模型处理步骤（如分类、摘要、提取或起草）。 |
| `Action` | `2` | 外部应用执行动作（如发消息、建工单或写表格）。 |
| `Branch` | `3` | 条件路由步骤，置于顶层末尾并选择一条 `AiWorkflowBranchPath`。 |

### `AiWorkflowStepStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 尚未执行或等待运行。 |
| `Running` | `1` | 正在执行中，显示旋转指示器与微光活动文案。 |
| `Done` | `2` | 已顺利完成，显示耗时与内联输出预览。 |
| `Failed` | `3` | 执行失败，显示错误原因与 `Retry` 按钮。 |
| `Skipped` | `4` | 属于本次运行未选中的分支路径。 |

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整连接圆点滑动、0.22 秒弹簧输出预览、分段淡入与标签页切换滑块。 |
| `Reduced` | `1` | 减弱动效：立即填充轨道与高度落位，配合短交叉淡化且无微光。 |
| `Off` | `2` | 立即切换状态，无动画也无活动计时器。 |

## 相关组件

- [Workflow canvas](/arc/workflow-canvas)：适用于复杂多分支、循环与汇合的自由节点画布。
- [Agent plan](/arc/agent-plan)：可编辑、可分步执行的智能体审批计划清单。
- [Agent status](/arc/agent-status)：单一运行中智能体的紧凑实时状态胶囊。
- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数与结果卡片。

## 源码

- `src/AwA.Arc.Special.Ai.Agents/Ai/AiWorkflow.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
