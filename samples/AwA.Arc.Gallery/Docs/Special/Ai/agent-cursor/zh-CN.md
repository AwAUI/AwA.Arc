---
title: "Agent cursor"
summary: "实时协作式 AI 文档光标：带名称标签的智能体光标在文档中选区、改写、插入并修正错词，同时协作者光标同步跟随阅读，支持暂停、接管实时编辑以及底部浮动审阅栏。"
---

<Demo name="Autonomous collaborative AI cursor" />

## 何时使用

`AgentCursor` 展示 AI 智能体像同事一样编辑结构化文档的过程。它带有名称标签的光标从页眉头像中滑出，沿二次贝塞尔弧线飞向目标段落，拖动选中文本并流式写入改写内容，插入新的小标题，并用波浪下划线标记后修正拼写错误；同时一位人类协作者的光标在旁同步阅读。每处改动都会保持智能体的颜色着色，直到用户在底部浮动审阅栏中接受或撤销；用户也可以随时暂停，或直接点击文档接管并进行键盘实时编辑。

- **协作式 AI 写作界面**：在人类读者身旁流式呈现结构化改写、章节插入与错词修正，并通过一次操作统一接受或撤销。
- **人机协同接管编辑**：允许用户在智能体运行期间暂停，点击任意文档块进入实时键盘编辑（Take-over），完成后再交还控制权。
- **异步编辑拉取流程**：将 `Run` 委托绑定到后端接口，在等待返回 `AgentCursorEdit` 列表期间让光标阅读文档，并支持取消与失败重试。
- **产品导览与引导页**：通过内置的 `AgentCursorSimulation` 零后端开箱播放循环协作演示。

## 何时不用

- **自由多轮对话与问答**：如果交互以对话轮次为主而非文档原地改写，请使用 [Chat thread](/arc/chat-thread) 或 [AI chat](/arc/ai-chat)。
- **完整的富文本排版编辑器**：需要完整格式工具栏或长篇多页编辑时，请使用 [Rich text editor](/arc/rich-text-editor)；`AgentCursor` 面向五到十个块的简短文档摘录。
- **源码行内或分栏差异审阅**：需要带行号与语法高亮的补丁审阅时，请使用 [Code suggestion](/arc/code-suggestion) 或 [Diff editor](/arc/diff-editor)。
- **多步骤任务状态与工具执行追踪**：跟踪总体进度或工具调用时，请使用 [Agent status](/arc/agent-status) 或 [Agent plan](/arc/agent-plan)。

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

在 `.awaui` 标记中配置 `<AgentCursor>` 的播放、协作者与动效参数：

```xml
@using AwA.Arc.Special.Ai

<AgentCursor
    AutoPlay="false"
    IsCollaboratorVisible="true"
    ShowPlaybackControls="true"
    MotionLevelOverride="ArcMotionLevel.Full" />
```

在 C# 中传入带稳定 ID 的 `Blocks`（标题、小标题与段落），并指定 `Edits` 或异步 `Run` 委托，同时处理 `OnAccepted`、`OnUndoneDocument` 与 `OnDocumentEdited`：

```csharp
var cursor = new AgentCursor
{
    Meta = "Maya Ortiz · Target date Nov 14",
    Blocks =
    [
        new AgentCursorBlock("title", AgentCursorBlockKind.Title, "Weekly update"),
        new AgentCursorBlock("shipped", AgentCursorBlockKind.Paragraph, "This week the team shipped the new onboarding flow."),
    ],
    Edits =
    [
        AgentCursorEdit.Rewrite("shipped", "We shipped the new onboarding flow.", "Making it shorter"),
        AgentCursorEdit.Insert("shipped", AgentCursorBlockKind.Heading, "Next week"),
    ],
    OnAccepted = updated => SaveDocument(updated),
    OnDocumentEdited = edited => SyncDraft(edited),
    OnUndoneDocument = restored => RestoreDocument(restored),
};
```

当 `Blocks`、`Edits` 和 `Run` 均未设置时，组件播放 `Simulation`（默认为 `AgentCursorSimulation.CreateDefault()`）。将 `Simulation` 显式设为 `null` 且不提供宿主数据时，会渲染一份干净的空文档。

### 结构

1. **页眉栏**：重叠的智能体头像（以其颜色的柔和底色承载 `Mark`）与协作者姓名首字母头像、工作时带微光的交叉淡化状态行，以及交互式页眉控制按钮（`Pause`/`Resume`、`Take over` 与 `Ask`/`Stop`/`Run again`/`Retry`）。
2. **文档画布**：基于保留模式的 `DrawingSurface`（`AgentCursorDocumentEngine`），绘制标题、可选弱化 `Meta` 行、小标题和段落，包含圆角逐行拖选扫过效果、改动着色、二次贝塞尔波浪错词标记与闪烁光标。
3. **跨卡片光标覆盖层**：在 `AgentColor` 中渲染带自适应亮度标签胶囊的智能体箭头，沿二次贝塞尔弧线飞行，并在靠近右边缘时自动将标签翻转到左侧。
4. **协作者光标**：带有同事姓名首字母与名字的第二个箭头，在阅读时轻微漂移。
5. **浮动审阅栏**：从底部上升 8 px 浮出的胶囊工具栏，显示待审阅改动计数（宽卡片显示 `"3 changes by Claude Opus 5.5"`，紧凑模式显示 `"3 changes"`）、`Undo` 与 `Accept changes`。

### 交互式接管、暂停与异步运行宿主

<Demo name="Interactive Take-over, Pause & Async Run host" />

通过 `Run` 接入异步后端拉取编辑步骤。等待返回期间，智能体光标会在文档间巡回阅读；按下 `Stop` 会取消 `CancellationToken`，若任务失败则进入 `AgentCursorPhase.Error` 并显示 `Retry` 按钮。

```csharp
var cursor = new AgentCursor
{
    Blocks = blocks,
    Run = async ct => await FetchAgentEditsAsync(ct),
    OnPhaseTransition = change => LogTransition(change.OldPhase, change.Phase),
    OnAccepted = updated => Persist(updated),
    OnDocumentEdited = edited => SyncManualEdit(edited),
};
```

开启 `ShowPlaybackControls` 后，用户可在读取或编辑途中点击 `Pause` / `Resume` 暂停或恢复，或点击 `Take over`（直接点击文档表面也可触发）进入带有闪烁插入符的实时键盘编辑模式（`IsTakenOver == true`）。代码中可随时调用 `Ask()`、`Replay()`、`Stop()`、`Pause()`、`Resume()`、`TogglePause()`、`TakeOver()`、`HandBack()`、`Accept()` 或 `Undo()`，并通过 `CurrentDocument()` 读取当前文档快照。

### 审阅、接受、撤销与模拟循环

已完成的编辑保持着色并计入 `PendingChanges`。调用 `Accept()`（或点击 `Accept changes`）清除着色并以更新后的 `IReadOnlyList<AgentCursorBlock>` 触发 `OnAccepted`。调用 `Undo()` 恢复原文、以 0.24 秒弹簧收起插入块，并触发 `OnUndone` 与 `OnUndoneDocument`。按下 `Stop` 会保留已完成编辑供审阅，并回退未完成的那一步。

启用 `Simulation` 且 `AutoPlay="true"` 时，协作者会在审阅态短暂停顿后接受改动并在 `ArcMotionLevel.Full` 下重新开始循环；指针悬停或焦点位于卡片内部时会自动暂停自动接受计时，避免操作被打断。

### 窄屏响应式卡片 (< 480 px)

<Demo name="Compact responsive card (< 480 px)" />

卡片会按自身舞台宽度自适应（最大 680 px，也可通过 `ContainerWidthOverride` 固定测试宽度）。宽度低于 480 px（`IsCompact == true`）时，文档左右内边距收紧，页眉中的 `Pause` 与 `Take over` 让位，底部浮动审阅栏自动省略 `"by …"` 署名（仅保留 `"3 changes"`），全程零 DOM 重建。

### 组合与外壳属性

`AgentCursor` 支持 AwAUI 标准组合钩子：`Class` 将工具类合并到根节点，`Rest` 透传未匹配属性（如 `data-*` 或 ARIA 属性），`Ref` 暴露已挂载的 `Element`。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **光标飞行**：在 `Full` 动效下，光标沿二次贝塞尔弧线飞行 280–600 ms（随距离缩放），并由保持速度的弹簧跟随；`Reduced` 与 `Off` 下直接跳至目标位置。
- **头像进出**：光标在 200 ms 内从页眉头像中缩放淡出或收回。
- **文本流式与高度弹簧**：旧文本在 110 ms 内淡出，改写内容按 3–6 个词分段流式写入并配合 140 ms 逐段字形淡入（零文本重排），块高度以无回弹的 0.24 秒弹簧平滑跟随。
- **状态行与审阅栏**：状态文字交叉淡化（100 ms 淡出 / 160 ms 淡入），忙碌时带有 OKLCH 微光；底部审阅栏在 200 ms 内上升 8 px 并淡入。
- **主题与时钟规范**：遵守 `ArcThemeManager.MotionLevel`（`Full`、`Reduced`、`Off`）及 `MotionLevelOverride`，并通过 AwAUI 的 `UIClock` 驱动帧步进。

## 无障碍与键盘

- **礼貌型实时播报**：内置 `role="status"` 区域（`aria-live="polite"`、`aria-atomic="true"`），按步骤播报阅读状态、编辑描述、就绪数量、接受/撤销结果、暂停/接管切换与错误信息；处于模拟状态时自动附加 `AgentCursorLabels.Simulated`（`"Simulated, nothing was saved"`）。
- **装饰层隔离**：光标覆盖层标记 `aria-hidden="true"`，使光标与着色从辅助技术树中隐藏，而文档保持可访问与可交互。
- **焦点安全**：键盘焦点或指针停留在卡片内时，循环模拟不会自动结束审阅态。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在页眉控制按钮（`Pause`、`Take over`、`Ask`/`Stop`/`Run again`/`Retry`）、文档区域以及审阅栏按钮（`Undo`、`Accept changes`）之间移动焦点。 |
| `Enter` / `Space` | 激活当前获得焦点的页眉或审阅栏按钮。 |
| `ArrowLeft` / `ArrowRight` / `Home` / `End` | 在接管实时编辑模式下移动块内文本插入符。 |
| `ArrowUp` / `ArrowDown` | 在接管模式下跨文档块移动插入符。 |
| `Backspace` / `Delete` | 在接管模式下删除插入符前后的字符。 |

## API 参考

`AgentCursor` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Agent` | `AgentCursorAgent?` | `null` | 智能体身份（名称、24×24 SVG 标记、光标与着色颜色）。为 `null` 时使用模拟智能体。 |
| `AgentName` | `string` | `"Claude Opus 5.5"` | 智能体显示名称（显式设置时覆盖 `Agent.Name`）。 |
| `AutoPlay` | `bool` | `true` | 挂载后自动开始运行；设为 `false` 时页眉显示 `Ask` 按钮。 |
| `Collaborator` | `AgentCursorCollaborator?` | `null` | 人类协作者，显示姓名首字母头像与伴随阅读光标。 |
| `CollaboratorName` | `string` | `"Maya Ortiz"` | 协作者显示名称。 |
| `ContainerWidthOverride` | `double?` | `null` | 可选的容器逻辑像素宽度覆盖值，用于响应式测试。 |
| `IsCollaboratorVisible` | `bool` | `true` | 是否显示协作者光标与页眉头像。 |
| `IsSimulated` | `bool?` | `null` | 是否在无障碍播报末尾附加 `"Simulated, nothing was saved"`；为 `null` 时跟随 `PlayingSimulation`。 |
| `Labels` | `AgentCursorLabels` | `Default` | 组件使用的全部本地化文案与格式化函数。 |
| `Loop` | `bool?` | `null` | 在 `Full` 动效下接受后是否循环重放；为 `null` 时仅在播放 `Simulation` 时循环。 |
| `Meta` | `string?` | `"Maya Ortiz · Target date Nov 14"` | 标题下方的弱化元信息行（负责人/目标日期）；为 `null` 时使用模拟元信息。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | 单实例动效级别覆盖（`Full` / `Reduced` / `Off`）。 |
| `ShowPlaybackControls` | `bool` | `true` | 是否在页眉显示交互式 `Pause`/`Resume` 与 `Take over` 控制按钮。 |
| `Simulation` | `AgentCursorSimulation?` | `CreateDefault()` | 内置循环演示会话；设为 `null` 可展示空白文档。 |
| `Speed` | `double` | `1` | 光标飞行、流式输出与停顿的倍速系数（必须大于 0）。 |
| `Blocks` | `IReadOnlyList<AgentCursorBlock>?` | `null` | 带稳定 ID 的文档块（`Title`、`Heading`、`Paragraph`）；宿主数据优先于 `Simulation`。 |
| `Edits` | `IReadOnlyList<AgentCursorEdit>?` | `null` | 按序执行的编辑列表（`Rewrite`、`Insert`、`Fix`）；设置 `Run` 时忽略。 |
| `OnAccepted` | `Action<IReadOnlyList<AgentCursorBlock>>?` | `null` | 改动被接受时触发，传入更新后的文档块列表。 |
| `OnDocumentEdited` | `Action<IReadOnlyList<AgentCursorBlock>>?` | `null` | 用户在接管模式下直接编辑文档文本时触发。 |
| `OnPhaseChanged` | `Action<AgentCursorPhase>?` | `null` | `Phase` 变化时触发的回调。 |
| `OnPhaseTransition` | `Action<AgentCursorPhaseChange>?` | `null` | `Phase` 变化时同时提供 `OldPhase` 与 `Phase` 的回调。 |
| `OnReady` | `Action<AgentCursor>?` | `null` | 挂载完成后触发一次，传入当前组件实例。 |
| `OnUndone` | `Action?` | `null` | 改动被撤销时触发。 |
| `OnUndoneDocument` | `Action<IReadOnlyList<AgentCursorBlock>>?` | `null` | 改动被撤销时触发，传入恢复后的文档块列表。 |
| `Run` | `Func<CancellationToken, Task<IReadOnlyList<AgentCursorEdit>>>?` | `null` | 异步拉取编辑步骤的委托；按下 `Stop` 时自动取消，失败时显示 `Retry`。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `EffectiveLoop` | `bool` | `computed` | 综合 `Loop`、`PlayingSimulation` 与 `EffectiveMotionLevel` 的只读循环状态。 |
| `EffectiveMotionLevel` | `ArcMotionLevel` | `computed` | 当前生效的动效级别（`MotionLevelOverride` 或主题级别）。 |
| `EffectiveSimulated` | `bool` | `computed` | 播报是否标记为模拟的只读状态。 |
| `IsCompact` | `bool` | `false` | 舞台宽度低于 480 px 时的只读紧凑状态。 |
| `IsPaused` | `bool` | `false` | 用户暂停运行时的只读暂停状态。 |
| `IsPlaying` | `bool` | `false` | 是否正在执行编辑脚本的只读标志。 |
| `IsReviewBarShown` | `bool` | `false` | 底部浮动审阅栏是否显示的只读标志。 |
| `IsTakenOver` | `bool` | `false` | 是否处于用户接管实时键盘编辑状态的只读标志。 |
| `PendingChanges` | `int` | `0` | 等待接受或撤销的待处理编辑数量。 |
| `Phase` | `AgentCursorPhase` | `Idle` | 当前生命周期阶段的只读属性。 |
| `PlayingSimulation` | `AgentCursorSimulation?` | `CreateDefault()` | 未传入宿主 `Blocks`、`Edits` 或 `Run` 时实际播放的模拟对象。 |
| `StatusShimmers` | `bool` | `false` | 页眉状态文字是否正在闪烁微光的只读标志。 |
| `StatusText` | `string` | `""` | 当前页眉状态文本。 |
| `TeammateShown` | `bool` | `true` | 是否显示协作者光标与头像的只读标志。 |

## 配套类型

### `AgentCursorAgent` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 显示在智能体光标胶囊与状态文案中的名称。 |
| `Mark` | `SvgDocument?` | `null` | 可选的 24×24 描边 SVG 标记，绘制在页眉头像内。 |
| `MarkColor` | `Color?` | `null` | 光标箭头、拖选扫过效果与改动高亮的自定义颜色。 |

### `AgentCursorBlock` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 跨运行定位编辑目标的稳定块标识符。 |
| `Kind` | `AgentCursorBlockKind` | `—` | 文档块类型（`Title`、`Heading` 或 `Paragraph`）。 |
| `Text` | `string` | `—` | 文档块的纯文本内容。 |

### `AgentCursorBlockKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Title` | `0` | 文档主标题块。 |
| `Heading` | `1` | 章节小标题块。 |
| `Paragraph` | `2` | 正文段落块。 |

### `AgentCursorCollaborator` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 协作者全名；自动提取首字母与名字用于头像和光标标签。 |
| `Color` | `Color?` | `null` | 可选的协作者光标与头像颜色，默认使用主题 `Series2` 色。 |

### `AgentCursorEdit` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `BlockId` | `string` | `—` | 目标块 ID（`Rewrite`、`Insert` 的前序块或 `Fix` 所在块）。 |
| `Kind` | `AgentCursorEditKind` | `—` | 编辑操作类型（`Rewrite`、`Insert` 或 `Fix`）。 |
| `NewText` | `string` | `—` | 替换或新插入的文本内容。 |
| `Note` | `string?` | `null` | 可选的编辑说明文字，用于状态行显示。 |
| `InsertKind` | `AgentCursorBlockKind` | `Paragraph` | `Insert` 操作创建的新块类型。 |
| `NewBlockId` | `string?` | `null` | 新插入块的 ID；留空时自动生成。 |
| `Word` | `string?` | `null` | `Fix` 编辑匹配的完整单词，将先显示波浪下划线。 |
| `Replacement` | `string?` | `null` | `Fix` 编辑用于替换的正确单词。 |
| `Text` | `string` | `""` | 对应 `NewText` 的文本便捷属性。 |
| `Description` | `string?` | `null` | 在页眉状态与无障碍实时区域中播报的简短描述。 |

### `AgentCursorEditKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Rewrite` | `0` | 拖动选中整块并流式写入新文本。 |
| `Insert` | `1` | 在目标块之后以高度弹簧展开并插入新块。 |
| `Fix` | `2` | 先用波浪下划线标记单个词，再将其替换为目标词。 |

### `AgentCursorLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Agent` | `string` | `"Agent"` | 未设置智能体名称时的默认名称。 |
| `Idle` | `Func<string, string>` | `—` | 空闲状态格式化函数，接收智能体名称（如 `"Agent can edit this doc"`）。 |
| `Reading` | `Func<string, string>` | `—` | 阅读状态格式化函数，接收智能体名称（如 `"Agent is reading"`）。 |
| `Rewriting` | `string` | `"Rewriting"` | 无自定义描述时 `Rewrite` 的默认状态文案。 |
| `AddingHeading` | `string` | `"Adding heading"` | 无自定义描述时插入小标题的默认状态文案。 |
| `AddingParagraph` | `string` | `"Adding paragraph"` | 无自定义描述时插入段落的默认状态文案。 |
| `FixingTypo` | `string` | `"Fixing typo"` | 无自定义描述时错词修正的默认状态文案。 |
| `Ready` | `Func<int, string>` | `—` | 审阅就绪状态格式化函数，接收待审阅计数（如 `"3 edits ready"`）。 |
| `Accepted` | `string` | `"Changes accepted"` | 用户接受改动后的状态文案。 |
| `AcceptedBy` | `Func<string, string>` | `—` | 协作者接受改动后的状态格式化函数（如 `"Maya accepted the changes"`）。 |
| `Reverted` | `string` | `"Changes undone"` | 撤销改动后的状态文案。 |
| `Stopped` | `string` | `"Stopped"` | 停止运行后的状态文案。 |
| `Paused` | `string` | `"Paused"` | 暂停运行期间的状态文案。 |
| `TakenOver` | `string` | `"Editing directly"` | 用户接管直接编辑期间的状态文案。 |
| `Empty` | `string` | `"No changes needed"` | 智能体未返回任何编辑时的状态文案。 |
| `Error` | `string` | `"Couldn't load edits"` | `Run` 失败时的状态文案。 |
| `Changes` | `Func<int, string>` | `—` | 审阅栏计数格式化函数（如 `"3 changes"`）。 |
| `By` | `Func<string, string>` | `—` | 宽卡片审阅栏的署名后缀（如 `"by Claude Opus 5.5"`）。 |
| `Undo` | `string` | `"Undo"` | 审阅栏撤销按钮文本。 |
| `Accept` | `string` | `"Accept changes"` | 审阅栏接受按钮文本。 |

### `AgentCursorPhase` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 尚未开始；`AutoPlay="false"` 时页眉提供 `Ask` 按钮。 |
| `Thinking` | `1` | 智能体光标在文档间阅读，同时等待 `Run` 返回编辑结果。 |
| `Editing` | `2` | 智能体光标按顺序在各目标块上执行编辑。 |
| `Review` | `3` | 编辑已完成并保持着色，等待在审阅栏中接受或撤销。 |
| `Accepted` | `4` | 待审阅改动已被接受并提交到文档。 |
| `Undone` | `5` | 改动已被撤销，文档恢复原状且插入块收起。 |
| `Stopped` | `6` | 用户提前停止运行；已完成编辑保留供审阅。 |
| `Empty` | `7` | 智能体没有需要修改的内容。 |
| `Error` | `8` | 获取编辑失败；页眉提供 `Retry` 按钮。 |
| `Reverted` | `5` | `Undone` 的兼容别名。 |

### `AgentCursorPhaseChange` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `OldPhase` | `AgentCursorPhase` | `—` | 转换前的生命周期阶段。 |
| `Phase` | `AgentCursorPhase` | `—` | 转换后的生命周期阶段。 |

### `AgentCursorSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Blocks` | `IReadOnlyList<AgentCursorBlock>?` | `—` | 模拟文档块列表（`Title`、`Heading`、`Paragraph`）。 |
| `Edits` | `IReadOnlyList<AgentCursorEdit>?` | `—` | 按序播放的模拟编辑列表（`Rewrite`、`Insert`、`Fix`）。 |
| `Agent` | `AgentCursorAgent?` | `—` | 模拟智能体的名称、图标与光标颜色。 |
| `Collaborator` | `AgentCursorCollaborator?` | `—` | 同步阅读并在循环时自动接受的模拟协作者。 |
| `Meta` | `string?` | `—` | 显示在文档标题下方的弱化元信息行。 |

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理、弧线光标飞行、分段淡入与高度过渡。 |
| `Reduced` | `1` | 减弱动效：短交叉淡化与瞬间光标跳转，无空间位移。 |
| `Off` | `2` | 立即切换状态，无动画也无活动计时器。 |

## 相关组件

- [Agent status](/arc/agent-status)：紧凑型实时智能体活动状态胶囊。
- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数与结果卡片。
- [Agent plan](/arc/agent-plan)：可编辑、可分步执行的智能体计划清单。
- [Agent timeline](/arc/agent-timeline)：按时间轴记录智能体步骤、耗时与 token 的甘特图。
- [Code suggestion](/arc/code-suggestion)：支持逐块接受与拒绝的行内 AI 代码差异审阅卡片。

## 源码

- `src/AwA.Arc.Special.Ai.Agents/Ai/AgentCursor.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
